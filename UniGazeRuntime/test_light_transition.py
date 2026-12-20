import unittest
from types import SimpleNamespace
from unittest.mock import patch

import numpy as np
from camera_exposure import reference_eye_light, match_dim_exposure
from unity_worker import UnityGazeWorker


class AmbientTransition(unittest.TestCase):
    def test_reference_requires_multiple_consistent_bright_targets(self):
        bright = [[160, 144]] * 5
        np.testing.assert_equal(reference_eye_light([bright]*9), [160, 144])
        self.assertIsNone(reference_eye_light([bright]*4))
        self.assertIsNone(reference_eye_light([bright]*4 + [[[42,39]]*6]*5))

    def test_light_transition_uses_unchanged_coordinates_and_returns_to_bright_input(self):
        ref = np.array([160.,144.])
        face = np.arange(60,dtype=np.uint8).reshape(4,5,3)
        dim = np.array([[16,40,60],[15,36,58]])
        matched, _ = match_dim_exposure(face,dim,ref)
        np.testing.assert_equal(matched,face*4)
        bright = dim*4
        self.assertIs(match_dim_exposure(face,bright,ref)[0],face)
        self.assertIs(match_dim_exposure(face,dim,None)[0],face)
        for unsafe in ([[1,3,6],[1,3,7]], [[16,40,60],[104,140,160]]):
            self.assertIs(match_dim_exposure(face,np.array(unsafe),ref)[0],face)

    def test_missing_map_retains_observed_exposure_without_a_coordinate(self):
        worker = UnityGazeWorker()
        model_result = dict(reason='eye-exposure',valid=False,
                            diagnostics=dict(rejectedEyeLevels=[[1,3,6],[1,4,8]]))
        worker.model = SimpleNamespace(screen=SimpleNamespace(frozen=False),infer=lambda *a, **k:model_result)
        worker.one_pass_complete = True
        with patch('unity_worker.decode_jpeg',return_value=None):
            response = worker.process_frame(dict(jpeg='AA==',meterTrackingLight=True))
        self.assertEqual(response['reason'],'no-validated-map')
        self.assertEqual(response['inputReason'],'eye-exposure')
        self.assertEqual((response['leftLuma'],response['rightLuma']),(3,4))
        self.assertFalse(response['valid'])
        self.assertNotIn('x',response)
