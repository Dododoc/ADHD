import unittest

import numpy as np

from camera_exposure import adapt_levels, correct_face_light


class DirectionalExposureTests(unittest.TestCase):
    def setUp(self):
        self.face = np.full((100, 120, 3), [29, 31, 36], np.uint8)
        self.landmarks = np.zeros((68, 2), dtype=np.float32)
        self.landmarks[36:42] = [40, 48]
        self.landmarks[42:48] = [80, 45]

    def test_leaves_balanced_face_equal_to_deployed(self):
        for eyes in ([[50, 140, 200], [53, 150, 200]], [[7, 32, 47], [8, 31, 48]]):
            levels = np.array(eyes)
            result = correct_face_light(self.face, self.landmarks, levels)
            np.testing.assert_array_equal(result, adapt_levels(self.face, levels.mean(axis=0)))

    def test_lifts_shadow_and_keeps_lit_side_unchanged_in_either_orientation(self):
        for dark, light in ((36, 42), (42, 36)):
            levels = np.array([[12, 31, 52], [50, 143, 180]])
            if dark == 42:
                levels = levels[::-1]
            result = correct_face_light(self.face, self.landmarks, levels)
            for i in (dark, light):
                x, y = self.landmarks[i].astype(int)
                if i == dark:
                    self.assertTrue((result[y,x] > self.face[y,x]).all())
                    self.assertTrue((result[y,x] <= self.face[y,x].astype(float)*4).all())
                else:
                    np.testing.assert_array_equal(result[y,x], self.face[y,x])

    def test_no_directional_gain_on_flat_dark_region_or_degenerate_geometry(self):
        levels = np.array([[29, 31, 33], [50, 143, 180]])
        self.assertIs(correct_face_light(self.face, self.landmarks, levels), self.face)
        levels[0] = [12, 31, 52]
        self.landmarks[42:48] = self.landmarks[36:42]
        self.assertIs(correct_face_light(self.face, self.landmarks, levels), self.face)


if __name__ == '__main__':
    unittest.main()
