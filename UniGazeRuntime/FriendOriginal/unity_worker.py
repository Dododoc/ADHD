"""Local UniGaze worker for Unity. The parent process owns the camera and frame clock."""

import base64
import json
import math
import os
from pathlib import Path
import sys


# Bundled Python uses a fixed sys.path. Keep the archived modules local to this process.
ARCHIVE = Path(__file__).resolve().parent
ROOT = ARCHIVE.parent
for module in ('unigaze_adapter', 'personal_eye_gate', 'landmark_precision'):
    if not (ARCHIVE / (module + '.py')).is_file():
        raise ImportError('Missing friend comparison module: ' + module)
sys.path.insert(0, str(ARCHIVE))


class UnityGazeWorker:
    def __init__(self):
        self.model = None
        self.backend_name = None
        self.pair = None

    def reset_calibration(self):
        from unigaze_adapter import AngleScreenMap

        self.model.reset()
        self.model.screen = AngleScreenMap()
        self.eye_samples = []
        if self.pair is not None:
            self.pair.reset()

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
            if os.environ.get('UNIGAZE_EYE_PAIR')=='1' and not laptop_mode:
                from input_pair import InputPair
                self.pair=InputPair(model,ROOT)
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
            self.reset_calibration()
            return {}
        if op == 'fit':
            # Keep previously collected samples available if the solve fails.
            from unigaze_adapter import AngleScreenMap

            if self.model.screen.frozen:
                raise ValueError('Calibration already fitted')
            fitted = AngleScreenMap()
            fitted.samples = self.model.screen.samples
            fitted.fit()
            # Use only this visitor's accepted 9-point measurements. The gate
            # requires all nine groups and rejects unreliable open-eye baselines.
            if hasattr(self.model, 'eye_gate'):
                try:
                    self.model.eye_gate.fit(self.eye_samples)
                except ValueError:
                    pass  # Fall back to the fixed gate when the profile is unreliable.
            self.eye_samples.clear()
            self.model.screen = fitted
            if self.pair is not None:
                self.pair.reset()
            return {}
        if op != 'frame':
            raise ValueError('Unknown operation')
        return self.process_frame(request)

    def process_frame(self, request):
        point = request.get('point', -1)
        if type(point) is not int or not -1 <= point <= 8:
            raise ValueError('Expected point -1 or 0 through 8')
        screen = self.model.screen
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
        compare = self.pair is not None and (point>=0 or screen.frozen)
        result = self.model.infer(frame,share=self.pair) if compare else self.model.infer(frame)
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
        if (screen.frozen and result['reason'] == 'eyes-closed' and candidate
                and candidate['valid'] and candidate.get('raw') is not None):
            result = dict(result, valid=True, raw=candidate['raw'], reason='ok')
        response = {'valid': bool(result['valid']), 'reason': result['reason']}
        if compare:
            # Diagnostics never replace the archived response or any training row.
            response.update(self.pair.measure(frame, request, result))
        if response['valid'] or result['reason'] == 'eyes-closed':
            rotation_vector = result['diagnostics'].get('headRotationVector')
            if rotation_vector is not None:
                import numpy as np

                rotation, _ = self.model.cv2.Rodrigues(np.asarray(rotation_vector))
                if np.isfinite(rotation).all():
                    response.update(hasHead=True, headRotation=rotation.reshape(-1).tolist())
        if point >= 0:
            if response['valid']:
                screen.collect(point, result['features'], target)
                ears = result.get('diagnostics', {}).get('ear')
                if ears is not None:
                    self.eye_samples.append({'point': point, 'ear': ears})
            response['count'] = len(screen.samples.get(point, []))
        if response['valid'] and screen.frozen:
            x, y = result['raw']
            if not all(map(math.isfinite, (x, y))):
                return {'valid': False, 'reason': 'nonfinite'}
            response.update(x=x, y=y)
        # Mirror accepted predictions only. Neither the answer nor the comparison
        # preview can feed the calibration or alter the historical validity gate.
        angles = result.get('measuredAngles')
        if response['valid'] and angles is not None:
            response['inputPitchYaw'] = angles
        if os.environ.get('UNIGAZE_FRIEND_METRICS') == '1':
            details = result.get('diagnostics', {})
            response['measuredFaces'] = int(details.get('faceCount', -1))
            for key, field, count in (('faceInFrame','probeFace',3),('ear','measuredEar',2),
                                      ('origin','probeOrigin',3),('headRotationVector','probeRotation',3),
                                      ('normalizedHeadAngles','probeHead',2)):
                values = details.get(key)
                if values is not None and len(values)==count and all(math.isfinite(v) for v in values):
                    response[field] = list(map(float,values))
            if 'eyeLight' in details:
                left, right = details['eyeLight']
                response.update(meteredEyes=True,leftLuma=left,rightLuma=right)
        if point < 0 and screen.frozen:
            response['inputReason'] = response['probeReason'] = response['reason']
            if response['valid'] and angles is not None:
                response.update(probeAvailable=True, probeX=x, probeY=y,
                                probePitch=angles[0], probeYaw=angles[1])
            details = result.get('diagnostics', {})
            for name, field in [('headRotationVector','probeRotation'), ('normalizedHeadAngles','probeHead')]:
                values = details.get(name)
                if values is not None and all(math.isfinite(e) for e in values):
                    response[field] = list(map(float, values))
            if result.get('origin') is not None:
                response['probeOrigin'] = result['origin']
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


def main():
    # Reserve the pipe for protocol messages even if native libraries print at startup.
    with os.fdopen(os.dup(sys.stdout.fileno()), 'w', encoding='utf-8') as protocol:
        os.dup2(sys.stderr.fileno(), sys.stdout.fileno())
        worker = UnityGazeWorker()
        for line in sys.stdin.buffer:
            response, stop = worker.reply(line)
            protocol.write(json.dumps(response, allow_nan=False) + '\n')
            protocol.flush()
            if stop:
                break


if __name__ == '__main__':
    main()
