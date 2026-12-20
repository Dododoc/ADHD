from pathlib import Path
import unittest
from unittest.mock import patch

import cv2
import numpy as np

import unigaze_adapter as adapter
from gazelib.gaze.gaze_utils import vector_to_pitchyaw
from gazelib.label_transform import get_face_center_by_nose


class ExhibitionPoseTests(unittest.TestCase):
    def setUp(self):
        # The estimator uses six fixed 3D eye/nose points from this same model.
        model_path = Path(get_face_center_by_nose.__code__.co_filename).resolve().parents[1]
        self.face = np.loadtxt(model_path / 'data/face_model.txt')
        self.points = self.face[[20,23,26,29,15,19]].reshape(6,1,3)
        self.K = np.array([[800., 0, 320], [0, 800, 240], [0, 0, 1]])
        self.rvec = np.array([[.04], [.15], [-.06]])
        self.tvec = np.array([[8.], [4.], [610.]])
        self.rotation = cv2.Rodrigues(self.rvec)[0]
        self.observed, _ = cv2.projectPoints(self.points, self.rvec, self.tvec, self.K, np.zeros(5))
        self.gaze = np.array([[.12], [.05], [-.9915]])
        self.gaze /= np.linalg.norm(self.gaze)
        self.legacy = [*vector_to_pitchyaw(self.gaze.reshape(1,3))[0], .03, .02, .002]

    def call(self, measured=False, observed=None, head=None):
        return adapter.exhibition_observation(self.legacy, self.gaze, self.rotation if head is None else head,
                    self.face, self.points, self.observed if observed is None else observed, self.K,
                    (self.rvec, self.tvec) if measured else None)

    def test_recovers_known_fixed_camera_origin_and_keeps_primary_angles(self):
        feature = self.call()
        origin, _ = get_face_center_by_nose(self.rotation, self.tvec, self.face)
        x,y,z = origin.ravel()
        np.testing.assert_array_equal(feature[:2], self.legacy[:2])
        np.testing.assert_allclose(feature[2:5], [x/z, y/z, 1/z], atol=1e-8)
        np.testing.assert_allclose(feature[5:7], self.legacy[:2], atol=1e-8)

    def test_measured_camera_reuses_pose_without_network_or_second_solve(self):
        with patch('gazelib.gaze.normalize.estimateHeadPose', side_effect=AssertionError):
            self.assertEqual(len(self.call(measured=True)), 7)

    def test_inconsistent_reprojection_and_reversed_pose_return_angle_fallback(self):
        bad = self.observed.copy()
        bad[4:6] += [70, -110]
        self.assertIs(self.call(measured=True, observed=bad), self.legacy)
        reversed_head = cv2.Rodrigues(np.array([0., np.pi, 0.]))[0] @ self.rotation
        self.assertIs(self.call(measured=True, head=reversed_head), self.legacy)

    def test_transfers_gaze_with_relative_orientation(self):
        legacy_rotation = cv2.Rodrigues(np.array([.02, -.09, .01]))[0]
        result = self.call(head=legacy_rotation)
        expected = self.rotation @ legacy_rotation.T @ self.gaze
        np.testing.assert_allclose(result[5:7], vector_to_pitchyaw(expected.reshape(1,3))[0], atol=1e-8)


if __name__ == '__main__':
    unittest.main()
