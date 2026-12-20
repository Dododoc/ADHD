"""Local UniGaze worker for Unity. The parent process owns the camera and frame clock."""

import base64
import json
import math
import os
from pathlib import Path
import sys
import time
from collections import deque


ROOT = Path(__file__).resolve().parent


class RecheckTargets(ValueError):
    """Quality feedback for the current visitor; a protocol error is separate."""
    def __init__(self, message, points):
        super().__init__(message)
        self.points = list(points)


def fixation_comparison(groups, observation_ids, current, fitter):
    """Compare using the same nine targets in memory. Only return aggregate diagnostics."""
    def summary(result):
        checks = result['targetChecks']
        return dict(coverage=result['gazeCoverage'], issue=result['fitIssue'],
                    validated=result['validatedPoints'], cells=result['supportCells'],
                    hits=result['holdoutHits'], total=result['holdoutTotal'],
                    inTolerance=sum(p.get('insideTolerance', 0) for p in checks),
                    evaluated=sum(p['checked'] for p in checks),
                    recovered=[i for i, p in enumerate(checks, 1) if p.get('trainingWindowRecovered')])

    _, _, alternative = fitter(groups, allow_legacy_ray=False, fixation_validation=True,
                               fixation_window_fallback=True, observation_ids=observation_ids)
    return dict(current=summary(current), candidate=summary(alternative))


def record_exposure_detail(counts, reason, diagnostics):
    """Aggregate rejected input only. The existing eye meters summarize passing ROIs."""
    detail = counts.get('exposureDetail')
    if detail is None:
        detail = dict(frame=0, left=0, right=0, both=0, region=0,
                      leftRejected=dict(count=0, meanLuma=0., meanContrast=0.),
                      rightRejected=dict(count=0, meanLuma=0., meanContrast=0.))
        counts['exposureDetail'] = detail
    if reason == 'camera-exposure':
        detail['frame'] += 1
    elif reason == 'eye-exposure':
        detail[diagnostics['eyeExposureFailure']] += 1
        for side, levels in zip(('leftRejected', 'rightRejected'), diagnostics['rejectedEyeLevels']):
            if levels is not None:
                reading = detail[side]
                reading['count'] += 1
                low, median, high = levels
                reading['meanLuma'] += (median - reading['meanLuma']) / reading['count']
                reading['meanContrast'] += (high - low - reading['meanContrast']) / reading['count']


def comparison_diagnostics(details, decode_ms, infer_ms, ambient):
    """Numeric diagnostics only, independent of live map and decision validity."""
    def numeric(value, default=-1.):
        return float(value) if isinstance(value, (int, float)) and math.isfinite(value) else default

    flags = 0
    if (ambient and os.getenv('UNIGAZE_COMPARE_NATIVE_FACE') == '1'
            and details.get('landmarkScale') == 1. and details.get('faceInFrame')):
        flags |= 1
    if (os.getenv('UNIGAZE_COMPARE_PEAKS') == '1' and details.get('landmarkMode') == 'subpixel'
            and details.get('faceInFrame')):
        flags |= 2
    fields = dict(probeFlags=flags, probeTimes=[
        decode_ms, infer_ms, numeric(details.get('landmarkMs')), numeric(details.get('networkMs'))])
    for key, source, n in (('probeOrigin', 'origin', 3), ('probeRotation', 'headRotationVector', 3),
                           ('probeHead', 'normalizedHeadAngles', 2), ('probeFace', 'faceInFrame', 3)):
        v = details.get(source)
        if isinstance(v, (list, tuple)) and len(v) == n and all(
                isinstance(x, (float, int)) and math.isfinite(x) for x in v):
            if key == 'probeOrigin' and v[2] <= 0:
                continue
            fields[key] = list(map(float, v))
    return fields


class UnityGazeWorker:
    def __init__(self, replay_root=None):
        self.model = None
        self.backend_name = None
        self.visitor = None
        self.calibration_luma = {}
        self.replay_root = replay_root
        self.replay_frames = deque(maxlen=9*512)
        self.pending_replay = None
        self.word_probe = None

    def reset_calibration(self, *, keep_visitor=False):
        from unigaze_adapter import AngleScreenMap
        if not keep_visitor:
            self.visitor = None
        self.replay_frames.clear()
        self.pending_replay = None
        self.word_probe = None

        # Preserve the trained model's original crop. A separate, stable
        # camera frame supplies head displacement only for the optional ray fit.
        self.model.reset(geometry='legacy-crop', exhibition_pose=True)
        self.model.screen = AngleScreenMap()
        self.eye_samples = []
        self.calibration_frames = {}
        self.calibration_luma = {}
        self.natural_counts = [0] * 9
        self.capture_counts = [dict(attempts=0, exposureFrames=0, noFaceFrames=0,
                                    multipleFaceFrames=0, blinkFrames=0, otherFrames=0,
                                    eyeMetered=0, meanLeftLuma=0., meanRightLuma=0.,
                                    contrastMetered=0, meanLeftContrast=0., meanRightContrast=0.)
                               for _ in range(9)]
        self.recent_point_ids = [deque() for _ in range(9)]
        self.uses_labeled_eyes = False
        self.one_pass_complete = False

    def initialize(self):
        if self.model is None:
            # Use the staged files even if another Torch installation configures
            # a different cache. A missing checkpoint should fail promptly at startup.
            cache = ROOT / '.cache' / 'torch'
            for name in ('2DFAN4-11f355bf06.pth.tar', 's3fd-619a316812.pth'):
                checkpoint = cache / 'hub' / 'checkpoints' / name
                if not checkpoint.is_file():
                    raise FileNotFoundError(f'Missing face-alignment checkpoint: {checkpoint}')
            os.environ['TORCH_HOME'] = str(cache)
            from unigaze_adapter import UniGazeAdapter

            model = UniGazeAdapter()
            laptop_mode = os.environ.get('UNIGAZE_LAPTOP_MODE') == '1'
            if laptop_mode:
                from laptop_inference.ov_backend import enable
                enable(model, ROOT / 'laptop_inference', detector_width=224, fan_stacks=1)
                self.backend_name = 'openvino-gpu'
            else:
                self.backend_name = model.device
            if model.device == 'cuda' and not laptop_mode:
                # SFD re-enables exhaustive cuDNN tuning on every batch. Override
                # just before its first convolution so new frame sizes don't
                # monopolize the same GPU as Unity during the live presentation.
                import torch

                def use_heuristics(module, inputs):
                    torch.backends.cudnn.benchmark = False

                detector = model.fa.face_detector.face_detector
                detector.register_forward_pre_hook(use_heuristics)
                torch.backends.cudnn.benchmark = False
            # Run first-use kernels before the game starts timing live frames.
            # This image is the public NASA fixture shipped with the module.
            fixture = ROOT / 'web' / 'public' / 'upstream-test-face.jpg'
            if fixture.is_file():
                image = decode_jpeg(fixture.read_bytes())
                # Warm the same detector aspect ratio as the acquired camera.
                # CUDA can otherwise stall on its first frame at a new shape.
                import numpy as np
                camera_width = int(os.environ.get('UNIGAZE_CAPTURE_WIDTH', '1280'))
                camera_height = int(os.environ.get('UNIGAZE_CAPTURE_HEIGHT', '720'))
                target_width = max(1, min(640, camera_width))
                target_height = max(1, min(1080, round(camera_height * target_width / max(1, camera_width))))
                height, width = image.shape[:2]
                scale = min(target_width / width, target_height / height)
                photo = model.cv2.resize(image, (max(1, round(width * scale)), max(1, round(height * scale))))
                height, width = photo.shape[:2]
                top, left = (target_height - height) // 2, (target_width - width) // 2
                image = np.zeros((target_height, target_width, 3), dtype=photo.dtype)
                image[top:top + height, left:left + width] = photo
                model.infer(image)
            self.model = model
            self.reset_calibration()

    def dispatch(self, request):
        op = request['op']
        if op == 'shutdown':
            return {}
        if op == 'init':
            self.initialize()
            return {'device': self.backend_name}
        if self.model is None:
            raise ValueError('Initialize worker first')
        if op == 'reset':
            # Only the explicit transition from the ring to the first point keeps the track.
            keep = request.get('keepVisitor') is True
            if keep and (self.visitor is None or not self.visitor.locked or self.visitor.expired
                         or self.visitor.phase not in ('ring', 'cue') or self.one_pass_complete):
                raise ValueError('Missing preview track')
            self.reset_calibration(keep_visitor=keep)
            return {}
        if op == 'fit-eyes':
            if self.model.screen.frozen or self.model.screen.samples or any(self.natural_counts):
                raise ValueError('Measure eyes before collecting screen targets')
            self.model.eye_gate.fit_labeled(request['eyes'])
            self.uses_labeled_eyes = True
            return {}
        if op == 'fit':
            # Keep previously collected samples available if the solve fails.
            from unigaze_adapter import AngleScreenMap

            if self.model.screen.frozen or self.one_pass_complete:
                raise ValueError('Calibration already fitted')
            if request.get('onePass') is True:
                if self.uses_labeled_eyes or self.model.screen.samples:
                    raise ValueError('One-pass fit requires ordinary exhibition targets')
                from one_pass_calibration import fit_one_pass
                enhanced = request.get('fixationValidation') is True
                compare = enhanced and request.get('compareFixations') is True
                observation_ids = [[] for _ in range(9)] if compare else None
                groups = self.natural_groups(request, observation_ids)
                baseline = {} if enhanced else None
                mapping, eyes, metrics = fit_one_pass(groups, allow_legacy_ray=False,
                                                      fixation_validation=enhanced, audit=baseline)
                # The editor keeps the original A control for live-vs-replay checks.
                # A new visitor never inherits another visitor's shadow coordinates.
                self.word_probe = None
                if enhanced and (compare or (metrics['gazeCoverage'] != 'full' and
                        metrics['mappingMethod'] != 'none' and
                        os.environ.get('UNIGAZE_ROBUST_RESCUE', '1') == '1')):
                    try:
                        from fixation_upgrade import evaluate_candidate
                        upgrade, self.word_probe, info = evaluate_candidate(groups, baseline, compare)
                        if not compare and upgrade is not None:
                            mapping, eyes, metrics = upgrade
                            metrics['mappingMethod'] = 'angle-affine-robust'
                        metrics.update(info)
                    except Exception as exc:
                        metrics['robustVerdict'] = 'error-' + type(exc).__name__
                        print('[UniGaze] robust fit:', exc, file=sys.stderr)
                if compare:
                    if self.replay_root is not None:
                        metrics['comparisonVisit'] = os.urandom(12).hex()
                        for observation in self.replay_frames:
                            observation['visit'] = metrics['comparisonVisit']
                        # Detach the numeric inputs. The replay starts only after the live reply.
                        self.pending_replay = (groups, observation_ids, list(self.replay_frames),
                                               metrics, self.backend_name)
                    try:
                        metrics['fixationComparison'] = fixation_comparison(groups, observation_ids, metrics, fit_one_pass)
                    except Exception as exc:
                        # The editor experiment cannot interrupt a completed production fit.
                        metrics['fixationComparisonError'] = type(exc).__name__
                for check, counts in zip(metrics['targetChecks'], self.capture_counts):
                    check.update(counts)
                if (mapping is not None and enhanced and self.calibration_luma
                        and os.environ.get('UNIGAZE_COMPARE_DIM_EXPOSURE') == '1'):
                    from camera_exposure import reference_eye_light
                    light_groups = [[] for _ in groups]
                    for frame_id in request.get('acceptedFrameIds', []):
                        if frame_id in self.calibration_luma:
                            point = self.calibration_frames[frame_id][0]
                            light_groups[point].append(self.calibration_luma[frame_id])
                    self.model.reference_eye_light = reference_eye_light(light_groups)
                self.calibration_luma.clear()
                self.replay_frames.clear()
                self.one_pass_complete = True
                self.calibration_frames.clear()
                for buffered in self.recent_point_ids:
                    buffered.clear()
                if mapping is not None:
                    self.model.screen, self.model.eye_gate = mapping, eyes
                return metrics
            if any(self.natural_counts):
                return self.fit_natural_points(request)
            if request.get('acceptedFrameIds') and not self.uses_labeled_eyes:
                raise ValueError('Fresh calibration frames are missing')
            fitted = AngleScreenMap()
            if self.uses_labeled_eyes:
                # Only the Unity client knows when each captured frame arrived.
                # Fit using precisely the samples acknowledged as fresh on the display.
                accepted = request.get('acceptedFrameIds') or []
                if len(accepted) != len(set(accepted)):
                    raise ValueError('Repeated calibration observation')
                for frame_id in accepted:
                    point, features, target = self.calibration_frames[frame_id]
                    fitted.collect(point, features, target)
                fitted.robust_centers = True
            else:
                fitted.samples = self.model.screen.samples
            fitted.fit()
            # Use only this visitor's accepted 9-point measurements. The gate
            # requires all nine groups and rejects unreliable open-eye baselines.
            if not self.uses_labeled_eyes and hasattr(self.model, 'eye_gate'):
                try:
                    self.model.eye_gate.fit(self.eye_samples)
                except ValueError:
                    pass  # Fall back to the fixed gate when the profile is unreliable.
            self.eye_samples.clear()
            self.calibration_frames.clear()
            self.model.screen = fitted
            return {}
        if op != 'frame':
            raise ValueError('Unknown operation')
        return self.process_frame(request)

    def natural_groups(self, request, observation_ids=None):
        accepted = request.get('acceptedFrameIds') or []
        if (any(type(i) is not int for i in accepted)
                or any(a >= b for a, b in zip(accepted, accepted[1:]))
                or any(i not in self.calibration_frames for i in accepted)):
            raise ValueError('Missing, duplicate or unordered fresh calibration observations')
        groups = [[] for _ in range(9)]
        for frame_id in accepted:
            point, features, target, eyes = self.calibration_frames[frame_id]
            groups[point].append((features, target, eyes))
            if observation_ids is not None:
                observation_ids[point].append(frame_id)
        return groups

    def fit_natural_points(self, request):
        """Fit eye and screen models on early samples; check later samples before activation."""
        import numpy as np
        from personal_eye_gate import PersonalEyeGate
        from screen_curvature import choose_map
        from unigaze_adapter import AngleScreenMap

        groups = self.natural_groups(request)
        if any(len(group) < 10 for group in groups):
            raise ValueError('Need ten fresh observations at each of the nine targets')
        # Final third of each fixation is held out. It does not train either model.
        splits = [len(group) - max(3, len(group) // 3) for group in groups]
        eyes = PersonalEyeGate()
        try:
            profile = eyes.fit_natural([[obs[2] for obs in group[:n]]
                                        for group, n in zip(groups, splits)])
            reopen = profile['reopen']
        except ValueError:
            # Unstable lids must not lower this visitor's threshold. The adapter's
            # unpersonalized gate already uses .20 for both eyes; leave it intact
            # and accept it only if the independent screen holdout also passes.
            reopen = [.20, .20]
        fitted = AngleScreenMap(minimum_samples=5)
        fitted.robust_centers = True
        weak = []
        for point, (group, n) in enumerate(zip(groups, splits)):
            for features, target, ear in group[:n]:
                if np.all(np.asarray(ear) >= reopen):
                    fitted.collect(point, features, target)
            if len(fitted.samples.get(point, [])) < max(5, math.ceil(n * 2 / 3)):
                weak.append(point)
        if weak:
            raise RecheckTargets('Unreliable open-eye training observations at screen targets '
                                 + ', '.join(str(p + 1) for p in weak), weak)
        fitted.fit()
        fitted = choose_map(fitted)

        # Same screen-coordinate tolerance as the visible check. Assessment
        # on the same nine fixations cannot establish absolute camera accuracy.
        totals, counts = [], []
        for point, (group, n) in enumerate(zip(groups, splits)):
            samples = group[n:]
            point_hits = 0
            for features, target, ear in samples:
                if not np.all(np.asarray(ear) >= reopen):
                    continue
                dx, dy = np.abs(np.asarray(fitted.predict(features)) - target)
                point_hits += int(dx <= .047 and dy <= .085)
            if point_hits < math.ceil(2 * len(samples) / 3):
                weak.append(point)
            counts.append(point_hits)
            totals.append(len(samples))
        if weak:
            raise RecheckTargets(f'Unstable calibration at screen target {weak[0] + 1}', weak)
        hits, total = sum(counts), sum(totals)
        if hits < math.ceil(.8 * total):
            weak = sorted((p for p in range(9) if counts[p] < totals[p]),
                          key=lambda p: counts[p] / totals[p])
            raise RecheckTargets('Screen calibration holdout consistency below 80 percent', weak)
        # Commit simultaneously; a failed visitor check can never enable gaze.
        self.model.eye_gate = eyes
        self.model.screen = fitted
        self.eye_samples.clear()
        self.calibration_frames.clear()
        for ids in self.recent_point_ids:
            ids.clear()
        return {'holdoutHits': hits, 'holdoutTotal': total}

    def process_frame(self, request):
        received = time.monotonic()
        point = request.get('point', -1)
        if type(point) is not int or not -1 <= point <= 8:
            raise ValueError('Expected point -1 or 0 through 8')
        if point >= 0 and self.one_pass_complete:
            raise ValueError('Calibration frozen')
        screen = self.model.screen
        natural = request.get('naturalEyeCalibration') is True
        if natural and (point < 0 or screen.frozen or self.uses_labeled_eyes or screen.samples):
            raise ValueError('Natural eye sampling is limited to a new nine-point calibration')
        if point >= 0 and any(self.natural_counts) and not natural:
            raise ValueError('Calibration protocol changed during collection')
        if point >= 0:
            if screen.frozen:
                raise ValueError('Calibration frozen')
            target = request.get('target')
            if (not isinstance(target, list) or len(target) != 2
                    or not all(type(v) in (float, int) and -.5 <= v <= .5 for v in target)):
                raise ValueError('Expected two centered target coordinates')
        encoded = request['jpeg']
        if not isinstance(encoded, str) or len(encoded) > 12 * 1024 * 1024:
            raise ValueError('Invalid frame payload')
        frame = decode_jpeg(base64.b64decode(encoded, validate=True))
        decoded = time.monotonic()
        ambient = request.get('ambientLandmarks') is True
        phase = request.get('visitorPhase')
        if phase:
            if not ambient or os.environ.get('UNIGAZE_LAPTOP_MODE') == '1':
                raise ValueError('Visitor comparison requires desktop ambient landmarks')
            if self.visitor is None:
                if phase not in ('ring', 'cue') or point >= 0 or self.one_pass_complete:
                    raise ValueError('Start visitor comparison in preview')
                from visitor_track import VisitorTrack
                self.visitor = VisitorTrack()
            if (phase not in ('ring', 'cue', 'flight', 'point', 'handoff', 'words') or
                    (phase == 'point') != (point >= 0) or (point >= 0 and not natural) or
                    (phase in ('handoff', 'words')) != self.one_pass_complete):
                raise ValueError('Inconsistent visitor phase')
            self.visitor.begin(request['visitorTime'], phase, request.get('confirmVisitor') is True)
            result = self.model.infer(frame, natural_eye_calibration=natural,
                                      ambient_landmarks=True, visitor=self.visitor)
            result = self.visitor.finish_frame(result)
        elif self.visitor is not None:
            raise ValueError('Visitor comparison was interrupted')
        elif ambient:
            result = self.model.infer(frame, natural_eye_calibration=natural, ambient_landmarks=True)
        else:
            result = self.model.infer(frame, natural_eye_calibration=True) if natural else self.model.infer(frame)
        inferred = time.monotonic()
        if natural:
            counts = self.capture_counts[point]
            counts['attempts'] += 1
            luma = result.get('diagnostics', {}).get('eyeMedianLuma')
            if luma is not None:
                counts['eyeMetered'] += 1
                for key, value in zip(('meanLeftLuma', 'meanRightLuma'), luma):
                    counts[key] += (value - counts[key]) / counts['eyeMetered']
            contrast = result.get('diagnostics', {}).get('eyeLumaSpan')
            if contrast is not None:
                counts['contrastMetered'] += 1
                for key, value in zip(('meanLeftContrast', 'meanRightContrast'), contrast):
                    counts[key] += (value - counts[key]) / counts['contrastMetered']
            reason = result['reason']
            if ambient:
                record_exposure_detail(counts, reason, result['diagnostics'])
            if reason in ('camera-exposure', 'eye-exposure'):
                counts['exposureFrames'] += 1
            elif reason == 'need-one-face':
                key = 'multipleFaceFrames' if result['diagnostics']['faceCount'] > 1 else 'noFaceFrames'
                counts[key] += 1
            elif reason == 'eyes-closed':
                counts['blinkFrames'] += 1
            elif reason != 'ok':
                counts['otherFrames'] += 1
        trace_path = os.environ.get('UNIGAZE_FRAME_DIAGNOSTICS')
        if trace_path and request.get('id', 0) <= 100:
            details = result.get('diagnostics', {})
            sample = {
                'id': request.get('id'), 'device': self.backend_name,
                'size': details.get('imageSize'), 'faces': details.get('faceCount'),
                'valid': bool(result['valid']), 'reason': result['reason'],
                'inferenceMs': round(result['durations']['total'], 1),
                'brightness': round(float(frame[::16, ::16].mean()), 1),
            }
            try:
                with open(trace_path, 'a', encoding='utf-8') as trace:
                    trace.write(json.dumps(sample) + '\n')
            except OSError:
                pass
        # The adapter still runs all face, landmark and pose checks. A borderline
        # lid opening must pass the calibrated close/reopen hysteresis.
        candidate = result.get('candidate')
        gate_profile = getattr(getattr(self.model, 'eye_gate', None), 'profile', None)
        if (not self.one_pass_complete and screen.frozen and gate_profile and not gate_profile.get('eligibleForInteraction')
                and result['reason'] == 'eyes-closed' and candidate
                and candidate['valid'] and candidate.get('raw') is not None):
            result = dict(result, valid=True, raw=candidate['raw'], reason='ok')
        response = {'valid': bool(result['valid']), 'reason': result['reason']}
        if phase:
            trace = self.visitor.record
            trace.update(id=request['id'], point=point+1, reason=result['reason'])
            response.update(visitorState=trace['state'], visitorTrace=json.dumps(
                trace, allow_nan=False, separators=(',', ':')))
        # The editor compares pursuit and fixation on the same clock. Do not expose
        # calibration-only features from closed eyes or mark the screen as valid.
        if os.environ.get('UNIGAZE_ANCHOR_METRICS') == '1' and result['valid'] and result['reason'] == 'ok':
            x = result.get('features')
            if x is not None and len(x) >= 2 and all(math.isfinite(v) for v in x[:2]):
                response['inputPitchYaw'] = [float(v) for v in x[:2]]
        if point < 0 and self.one_pass_complete and request.get('meterTrackingLight') is True:
            diagnostics = result['diagnostics']
            eye_luma = diagnostics.get('eyeMedianLuma')
            rejected = diagnostics.get('rejectedEyeLevels')
            if eye_luma is None and rejected and all(eye is not None for eye in rejected):
                eye_luma = [eye[1] for eye in rejected]
            response['inputReason'] = result['reason']
            response.update(comparison_diagnostics(diagnostics, 1000*(decoded-received),
                                                   1000*(inferred-decoded), ambient))
            if self.word_probe is not None:
                try:
                    response.update(self.word_probe.observe(result))
                except Exception:
                    response['probeReason'] = 'probe-error'
            if eye_luma is not None:
                response.update(meteredEyes=True, leftLuma=int(eye_luma[0]), rightLuma=int(eye_luma[1]))
        ears = result.get('diagnostics', {}).get('ear')
        has_eyes = (result['reason'] in ('ok', 'eyes-closed') and ears is not None
                    and len(ears) == 2 and all(math.isfinite(e) and 0 <= e <= .6 for e in ears))
        if has_eyes:
            response.update(hasEyes=True, leftEar=float(ears[0]), rightEar=float(ears[1]))
        if response['valid'] or result['reason'] == 'eyes-closed':
            rotation_vector = result['diagnostics'].get('headRotationVector')
            if rotation_vector is not None:
                import numpy as np

                rotation, _ = self.model.cv2.Rodrigues(np.asarray(rotation_vector))
                if np.isfinite(rotation).all():
                    response.update(hasHead=True, headRotation=rotation.reshape(-1).tolist())
        if point >= 0:
            if natural:
                features = result.get('calibrationFeatures')
                accepted = has_eyes and features is not None
                response['calibrationCandidate'] = accepted
                if accepted:
                    features = result.get('exhibitionFeatures', features)
                    frame_id = request['id']
                    if frame_id in self.calibration_frames:
                        raise ValueError('Repeated calibration observation')
                    # Keep other targets' accepted frames across a local recheck.
                    # Even in prolonged poor light a single target cannot grow
                    # the worker's observation buffer indefinitely.
                    recent = self.recent_point_ids[point]
                    if len(recent) >= 512:
                        oldest = recent.popleft()
                        del self.calibration_frames[oldest]
                        self.calibration_luma.pop(oldest, None)
                    recent.append(frame_id)
                    self.calibration_frames[frame_id] = (point, features, target, ears)
                    if ambient and response['valid'] and luma is not None:
                        self.calibration_luma[frame_id] = luma
                    self.natural_counts[point] += 1
                # Every counted ID must support both the eye and mapping fit.
                response['valid'] = response['valid'] and accepted
                response['count'] = self.natural_counts[point]
                if self.replay_root is not None:
                    diag = result.get('diagnostics') or {}
                    self.replay_frames.append(dict(
                        id=request.get('id'), point=point+1, received=received, target=target,
                        candidate=accepted, reason=result['reason'],
                        angles=result.get('calibrationFeatures'), **{k: diag.get(k) for k in (
                            'ear', 'faceCount', 'headRotationVector', 'origin', 'normalizedHeadAngles',
                            'eyeMedianLuma', 'eyeLumaSpan', 'rejectedEyeLevels', 'cropBox',
                            'faceInFrame', 'landmarkScale', 'landmarkMs', 'networkMs')}))
                return response
            if response['valid']:
                screen.collect(point, result['features'], target)
                if self.uses_labeled_eyes:
                    self.calibration_frames[request['id']] = (point, result['features'], target)
                elif has_eyes:
                    self.eye_samples.append({'point': point, 'ear': ears})
            response['count'] = len(screen.samples.get(point, []))
        if self.one_pass_complete and not screen.frozen:
            response.update(valid=False, hasHead=False, reason='no-validated-map')
        elif response['valid'] and screen.frozen:
            raw = result.get('raw')
            features = result.get('exhibitionFeatures', result.get('features'))
            if raw is None or (self.one_pass_complete and hasattr(screen, 'allows')
                               and not screen.allows(features, raw)):
                response.update(valid=False, hasHead=False, reason='outside-validated-region')
                return response
            x, y = raw
            if not all(map(math.isfinite, (x, y))):
                return {'valid': False, 'reason': 'nonfinite'}
            response.update(x=x, y=y)
        return response

    def reply(self, line):
        response = dict(id=-1, ok=False, calibrated=False, valid=False, hasHead=False,
                        headRotation=[], count=0,
                        x=0., y=0., reason='', error='')
        stop = False
        try:
            request = json.loads(line)
            if not isinstance(request, dict) or type(request.get('id')) is not int:
                raise ValueError('Expected a numeric request id')
            response['id'] = request['id']
            response.update(self.dispatch(request))
            response['ok'] = True
            stop = request['op'] == 'shutdown'
        except RecheckTargets as exc:
            response.update(ok=True, reason='recheck-targets', retryPoints=exc.points)
        except Exception as exc:
            response.update(error=str(exc) or type(exc).__name__, reason='worker-error')
        response['calibrated'] = self.model is not None and self.model.screen.frozen
        return response, stop


def decode_jpeg(payload):
    import cv2
    import numpy as np

    if not payload.startswith(b'\xff\xd8'):
        raise ValueError('Expected JPEG bytes')
    image = cv2.imdecode(np.frombuffer(payload, np.uint8), cv2.IMREAD_COLOR)
    if image is None:
        raise ValueError('Unreadable JPEG')
    return image


def write_replay(root, data):
    try:
        from fixation_replay import save_visit
        save_visit(root, *data)
    except Exception as exc:
        print('[UniGaze ABC] replay failed:', exc, file=sys.stderr)


def main():
    # Reserve the pipe for protocol messages even if native libraries print at startup.
    with os.fdopen(os.dup(sys.stdout.fileno()), 'w', encoding='utf-8') as protocol:
        os.dup2(sys.stderr.fileno(), sys.stdout.fileno())
        project = ROOT.parent
        history = project / 'Library' / 'FlowLiveGazeHistory' / 'ABC'
        worker = UnityGazeWorker(history if (project / 'Assets').is_dir() else None)
        for line in sys.stdin.buffer:
            response, stop = worker.reply(line)
            protocol.write(json.dumps(response, allow_nan=False) + '\n')
            protocol.flush()
            if worker.pending_replay is not None:
                data, worker.pending_replay = worker.pending_replay, None
                try:
                    from threading import Thread
                    Thread(target=write_replay, args=(worker.replay_root, data), daemon=True).start()
                except Exception as exc:
                    print('[UniGaze ABC] cannot start replay:', exc, file=sys.stderr)
            if stop:
                break


if __name__ == '__main__':
    main()
