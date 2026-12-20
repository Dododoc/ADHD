import unittest
from unittest.mock import Mock

import numpy as np

from landmark_precision import ambient_face_landmarks


class TestAmbientLandmarks(unittest.TestCase):
    def setUp(self):
        self.model = Mock()
        self.small = np.full((100, 150, 3), 70, np.uint8)
        self.bgr = np.full((200, 300, 3), 135, np.uint8)
        self.box = np.array([60., 30., 90., 65., .99])
        self.model.face_detector.detect_from_image.return_value = [self.box]

    def test_one_native_crop_and_return_to_original_coordinates(self):
        self.bgr[:] = 11
        self.bgr[115:130,135:170]=32
        def predict(image, detected_faces):
            self.assertGreater(np.ptp(image), 21)
            box=detected_faces[0]
            # Ask the mock FAN for a landmark at the detected box center.
            return [np.tile((box[:2]+box[2:4])/2, (68, 1))]
        self.model.get_landmarks_from_image.side_effect=predict
        pts, legacy, ratio, count=ambient_face_landmarks(
            self.model, self.small, self.bgr, .5, 'legacy-integer')
        np.testing.assert_allclose(pts[0][0],[150.,95.])
        self.assertEqual((legacy,ratio,count),(None,1.,1))
        self.model.face_detector.detect_from_image.assert_called_once()
        self.model.get_landmarks_from_image.assert_called_once()

    def test_ordinary_light_reuses_detector_image(self):
        predicted = [np.zeros((68,2))]
        self.model.get_landmarks_from_image.return_value=predicted
        pts,_,ratio,_=ambient_face_landmarks(self.model,self.small,self.bgr,.5,'legacy-integer')
        self.assertIs(pts,predicted)
        self.assertEqual(ratio,.5)
        self.assertIs(self.model.get_landmarks_from_image.call_args.args[0],self.small)

    def test_multiple_visitors_do_not_get_cropped_to_one(self):
        self.model.face_detector.detect_from_image.return_value = [self.box,self.box+10]
        points,_,_,count=ambient_face_landmarks(self.model,self.small,self.bgr,.5,'subpixel')
        self.assertIsNone(points)
        self.assertEqual(count,2)
        self.model.get_landmarks_from_image.assert_not_called()

    def test_out_of_bounds_box_rejected(self):
        self.model.face_detector.detect_from_image.return_value=[np.array([-20.,-40.,-10.,-5.])]
        points,_,_,_=ambient_face_landmarks(self.model,self.small,self.bgr,.5,'legacy-integer')
        self.assertIsNone(points)
        self.model.get_landmarks_from_image.assert_not_called()
