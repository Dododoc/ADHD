"""One geometric track for a supervised FlowFinal trial. No images or identity templates."""
import math


class VisitorTrack:
    # Starting values for the editor experiment, not measured accuracy thresholds.
    REQUIRED = 8
    MAX_STEP = .25
    MAX_LOSS = .65
    SIZE_LEAD = 1.15

    def __init__(self):
        self.last_time = self.seen = None
        self.anchor = self.previous = None
        self.recent = []
        self.count = 0
        self.locked = self.expired = self.confirming = False
        self.recheck_start = None
        self.recheck_seen = None
        self.record = {}

    def begin(self, at, phase, confirm=False):
        if not math.isfinite(at) or at < 0 or (self.last_time is not None and at <= self.last_time):
            raise ValueError('Expected increasing capture times')
        self.step = 0 if self.last_time is None else at - self.last_time
        self.last_time = at
        self.phase, self.confirm = phase, confirm
        self.record = dict(t=at, phase=phase, faces=[], selected=None, state='pending')

    @staticmethod
    def _box(box, width, height):
        # Full detector frame, top-left origin. Keep detection order even for unusable boxes.
        if len(box) < 4 or not all(math.isfinite(v) for v in box[:4]):
            return None
        x, y, r, b = map(float, box[:4])
        score = float(box[4]) if len(box) >= 5 and math.isfinite(box[4]) else None
        return [(x+r)/(2*width), (y+b)/(2*height), (r-x)/width, (b-y)/height, score]

    @staticmethod
    def _near(box, ref, drift=.28, scale=1.23):
        return (abs(box[0]-ref[0]) <= drift*ref[2] and abs(box[1]-ref[1]) <= drift*ref[3]
                and all(1/scale <= box[i]/ref[i] <= scale for i in (2, 3)))

    @staticmethod
    def _overlap(a, b):
        # Significant overlap of the smaller box is an occlusion, even at different scales.
        dims = [max(0., min(a[i+2], b[i+2], (a[i+2]+b[i+2])/2-abs(a[i]-b[i]))) for i in (0, 1)]
        return dims[0]*dims[1] > .20 * min(a[2]*a[3], b[2]*b[3])

    def _finish(self, state, index=None):
        self.record.update(state=state, selected=index, streak=self.count)
        return index

    def select(self, boxes, width, height):
        faces = [self._box(b, width, height) for b in boxes]
        self.record['faces'] = faces
        now = self.last_time
        if self.locked and not self.expired and not self.confirming and now-self.seen > self.MAX_LOSS:
            # A silent scene-load gap differs from observing someone leave. An operator
            # must confirm the same participant before resuming a suspended comparison.
            if self.phase == 'handoff' and self.step > self.MAX_LOSS and self.count >= self.REQUIRED:
                self.confirming = True
                self.recheck_start = self.recheck_seen = now
                self.count = 0
            else:
                self.expired = True
        if self.confirming and (now-self.recheck_start > 12 or now-self.recheck_seen > self.MAX_LOSS
                                or self.phase != 'handoff'):
            self.expired = True
        if self.expired:
            return self._finish('expired')
        if any(b is None or b[2] <= 0 or b[3] <= 0 for b in faces):
            self.count = 0
            return self._finish('invalid-box')
        if not self.locked:
            if self.phase not in ('ring', 'cue'):
                self.expired = True
                return self._finish('expired')
            if not faces:
                self.count = 0
                return self._finish('missing')
            i = max(range(len(faces)), key=lambda j: faces[j][2]*faces[j][3])
            b = faces[i]
            # A size advantage alone cannot identify the person who clicked.
            if abs(b[0]-.5) > .20 or not .15 <= b[1] <= .85 or b[2] < .08:
                self.count = 0
                return self._finish('off-seat')
            if any(j != i and (b[2]*b[3] < self.SIZE_LEAD**2 * other[2]*other[3]
                               or self._overlap(b, other)) for j, other in enumerate(faces)):
                self.count = 0
                return self._finish('ambiguous')
            # Test each consecutive eight-frame window. An old starting box can
            # expire without discarding newer observations that still agree.
            if not self.count or self.step > self.MAX_STEP or not self._near(b, self.previous):
                self.recent.clear()
            self.recent.append(b)
            self.recent = self.recent[-self.REQUIRED:]
            for j, first in enumerate(self.recent):
                if all(self._near(sample, first) for sample in self.recent[j+1:]):
                    self.count = len(self.recent) - j
                    self.anchor = first
                    break
            self.previous = b
            if self.count < self.REQUIRED:
                # Only the preview can inspect an uncommitted candidate for raw angles.
                return self._finish('acquiring', i)
            self.locked = True
            self.recent.clear()
        else:
            if self.step > self.MAX_STEP:
                self.count = 0
            recovering = self.count < self.REQUIRED or self.confirming
            matches = [j for j, b in enumerate(faces)
                       if self._near(b, self.previous, .16 if recovering else .28,
                                     1.15 if recovering else 1.23)
                       and self._near(b, self.anchor, 1., 1.55)]
            if len(matches) != 1:
                self.count = 0
                return self._finish('ambiguous' if len(matches) > 1 else 'missing')
            i = matches[0]
            b = faces[i]
            if any(j != i and self._overlap(b, other) for j, other in enumerate(faces)):
                self.count = 0
                return self._finish('ambiguous')
            self.count += 1
            if self.confirming:
                self.recheck_seen = now
                if self.count < self.REQUIRED or not self.confirm or self.phase != 'handoff':
                    return self._finish('confirm' if self.count >= self.REQUIRED else 'recheck')
                self.confirming = False
                self.record['operatorConfirmed'] = True
            elif self.count < 3:
                return self._finish('recovering')
            self.count = self.REQUIRED
            self.previous = b
        self.seen = now
        return self._finish('locked', i)

    def finish_frame(self, result):
        if self.record['state'] == 'pending':
            # Exposure rejection before the face detector still interrupts a streak.
            self.select([], 1, 1)
            self.record['detectorSkipped'] = True
        features = result.get('features') if result['valid'] else None
        self.record.update(inputReason=result['reason'],
                           pitchYawRad=features[:2] if features is not None else None)
        if self.record['state'] != 'locked':
            # Nothing from an ambiguous, acquiring or lost track reaches a map or probe.
            return dict(valid=False, reason='need-one-face' if result['reason'] != 'camera-exposure'
                        else 'camera-exposure', diagnostics=result['diagnostics'], raw=None,
                        durations=result.get('durations', {}))
        return result
