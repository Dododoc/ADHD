import unittest
from types import SimpleNamespace
from unittest.mock import patch

import numpy as np

from camera_exposure import eye_regions
from unity_worker import UnityGazeWorker


class AmbientMeterTests(unittest.TestCase):
    def setUp(self):
        self.image = np.full((80, 120, 3), 80, dtype=np.uint8)
        self.landmarks = np.zeros((68, 2))
        eye = np.array([(0, 0), (2, -2), (6, -2), (8, 0), (6, 2), (2, 2)])
        self.landmarks[36:42] = eye + [25, 32]
        self.landmarks[42:48] = eye + [80, 32]

    def test_same_gate_despite_metering_both_regions(self):
        for left, right, reason in ((0, 80, 'left'), (80, 255, 'right'),
                                    (0, 255, 'both'), (80, 80, None)):
            with self.subTest(left=left, right=right):
                self.image[:, :60], self.image[:, 60:] = left, right
                details = {}
                original = eye_regions(self.image, self.landmarks)
                enabled = eye_regions(self.image, self.landmarks, diagnostics=details)
                self.assertEqual(details.get('eyeExposureFailure'), reason)
                if reason:
                    self.assertIsNone(original)
                    self.assertIsNone(enabled)
                    self.assertEqual(details['rejectedEyeLevels'], [[left]*3, [right]*3])
                else:
                    np.testing.assert_array_equal(original, enabled)
                    self.assertEqual(details, {})

    def test_unavailable_roi_has_no_fabricated_measurement(self):
        self.landmarks[36:42] -= [100, 0]
        details = {}
        self.assertIsNone(eye_regions(self.image, self.landmarks, diagnostics=details))
        self.assertEqual(details, dict(eyeExposureFailure='region', rejectedEyeLevels=[None, [80]*3]))

    def test_protocol_reports_disjoint_causes_and_rejected_raw_levels(self):
        worker = UnityGazeWorker()
        worker.model = SimpleNamespace(reset=lambda **_: None)
        worker.reset_calibration()
        cases = iter([
            ('camera-exposure', {}),
            ('eye-exposure', dict(eyeExposureFailure='left', rejectedEyeLevels=[[0, 2, 5], [1, 15, 31]])),
            ('eye-exposure', dict(eyeExposureFailure='both', rejectedEyeLevels=[[0, 0, 2], [1, 3, 5]])),
            ('eye-exposure', dict(eyeExposureFailure='region', rejectedEyeLevels=[None, [2, 6, 12]])),
            ('eyes-closed', dict(eyeMedianLuma=[49, 53], eyeLumaSpan=[56, 71])),
            ('camera-exposure', {}),
        ])
        switches = []

        def infer(frame, *, natural_eye_calibration=False, ambient_landmarks=False):
            switches.append((natural_eye_calibration, ambient_landmarks))
            reason, details = next(cases)
            return dict(valid=False, reason=reason, diagnostics=details)

        worker.model.infer = infer
        with patch('unity_worker.decode_jpeg', return_value=None):
            for i in range(5):
                reply = worker.process_frame(dict(id=i, point=0, target=[0., 0.], jpeg='AA==',
                                                  naturalEyeCalibration=True, ambientLandmarks=True))
                self.assertFalse(reply['valid'] or reply['calibrationCandidate'])
            fit = worker.dispatch(dict(op='fit', onePass=True, fixationValidation=True, acceptedFrameIds=[]))
            live = worker.dispatch(dict(op='frame', point=-1, jpeg='AA==', ambientLandmarks=True))
        self.assertEqual(fit['gazeCoverage'], 'none')
        self.assertFalse(live['valid'])
        self.assertEqual(switches, [(True, True)]*5 + [(False, True)])
        counts = fit['targetChecks'][0]
        detail = counts['exposureDetail']
        self.assertEqual([detail[k] for k in ('frame', 'left', 'right', 'both', 'region')], [1, 1, 0, 1, 1])
        self.assertEqual((counts['attempts'], counts['exposureFrames'], counts['eyeMetered']), (5, 4, 1))
        self.assertEqual(detail['leftRejected'], dict(count=2, meanLuma=1., meanContrast=3.5))
        self.assertEqual(detail['rightRejected']['count'], 3)
        self.assertAlmostEqual(detail['rightRejected']['meanLuma'], 8.)
        self.assertAlmostEqual(detail['rightRejected']['meanContrast'], 44/3)
        self.assertEqual(counts['meanLeftLuma'], 49.)
        worker.reset_calibration()
        self.assertNotIn('exposureDetail', worker.capture_counts[0])


if __name__ == '__main__':
    unittest.main()
