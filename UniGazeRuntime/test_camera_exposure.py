import unittest

import numpy as np

from camera_exposure import adapt_levels, clipped, detector_frame, eye_exposure, luminance_range


class CameraExposureTests(unittest.TestCase):
    def setUp(self):
        row = np.linspace(0, 255, 240, dtype=np.uint8)
        self.image = np.broadcast_to(row[None, :, None], (160, 240, 3)).copy()
        self.landmarks = np.zeros((68, 2))
        for index, x in ((36, 88), (42, 130)):
            self.landmarks[index:index + 6] = np.array(
                [(0, 0), (3, -2), (8, -2), (12, 0), (8, 2), (3, 2)]) + [x, 72]

    def test_ordinary_frame_is_untouched(self):
        self.assertIs(detector_frame(self.image), self.image)
        self.assertIs(adapt_levels(self.image, eye_exposure(self.image, self.landmarks)), self.image)

    def test_dark_and_bright_images_gain_eye_contrast(self):
        textured = self.image.copy()
        textured[70:73, 88:100] = textured[70:73, 130:142] = 16
        for frame in (textured // 5 + 4, 205 + textured // 6):
            level = eye_exposure(frame, self.landmarks)
            result = adapt_levels(frame, level)
            self.assertIsNotNone(detector_frame(frame))
            self.assertFalse(clipped(luminance_range(result)))
            self.assertGreater(float(np.ptp(result[70, 86:150])), float(np.ptp(frame[70, 86:150])))
            self.assertLess(abs(128 - eye_exposure(result, self.landmarks)[1]), abs(128 - level[1]))

    def test_black_white_and_local_glare_have_no_gaze(self):
        for value in (0, 16, 236, 255):
            self.assertIsNone(detector_frame(np.full_like(self.image, value)))
        for value in (0, 255):
            frame = self.image.copy()
            frame[50:85, 76:113] = value
            self.assertIsNotNone(detector_frame(frame))
            self.assertIsNone(eye_exposure(frame, self.landmarks))

    def test_one_clipped_background_does_not_hide_off_center_face(self):
        frame = self.image.copy()
        frame[:, :50] = frame[:, -50:] = 255
        self.assertIs(detector_frame(frame), frame)
        self.assertIsNotNone(eye_exposure(frame, self.landmarks))


if __name__ == '__main__':
    unittest.main()
