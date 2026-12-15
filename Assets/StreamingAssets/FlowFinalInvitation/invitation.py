"""Stateless invitation gesture for the FlowFinal preview. No camera or file output.

Input is an upright JPEG prefixed by its uint32 little-endian size (0 ends).
Only READY, NEAR, CLEAR and NONE go to stdout. Unity owns timing and release.
Model provenance and licenses:
https://github.com/opencv/opencv_zoo/tree/main/models/palm_detection_mediapipe
https://github.com/opencv/opencv_zoo/tree/main/models/face_detection_yunet
"""

import math
from pathlib import Path
import struct
import sys

import cv2 as cv
import numpy as np


ROOT = Path(__file__).resolve().parent
SIDE = 192
PALM_MIN = 0.65
FACE_MIN = 0.80


def anchor_centres():
    # MediaPipe palm SSD has two boxes per 8px cell and six per 16px cell.
    grids = []
    for stride, repeats in ((8, 2), (16, 6)):
        pos = np.arange(stride / 2, SIDE, stride, dtype=np.float32)
        xy = np.stack(np.meshgrid(pos, pos), axis=-1).reshape(-1, 2)
        grids.append(np.repeat(xy, repeats, axis=0))
    return np.concatenate(grids)


def choose_face(rows, width, height):
    if rows is None:
        return None
    # A smaller passer-by should not steal the gesture. When two nearby faces
    # are comparable in size, wait instead of assigning either person's hand.
    faces = sorted(rows, key=lambda r: r[2] * r[3], reverse=True)
    face = faces[0]
    x, y, w, h = face[:4]
    cx = x + w / 2
    if (face[-1] < FACE_MIN or w < width * .095 or h < height * .16
            or abs(cx - width / 2) > .27 * width or y < 0 or y + h > 1.05 * height):
        return None
    if len(faces) > 1 and faces[1][2] * faces[1][3] > .42 * w * h:
        return None
    # YuNet returns both eyes followed by the nose. Require a frontal view.
    eyes = face[4:8].reshape(2, 2)
    eye_span = abs(eyes[1, 0] - eyes[0, 0])
    if (eye_span < .23 * w or abs(eyes[0, 1] - eyes[1, 1]) > .55 * eye_span
            or abs(face[8] - eyes[:, 0].mean()) > .56 * eye_span):
        return None
    return face


def by_head(hand, face, faces):
    x, y, w, h = face[:4]
    px, py, pw, ph = hand[:4]
    if not (.23 * w < min(pw, ph) and max(pw, ph) < .97 * w):
        return False
    dx, dy = abs(px - (x + .5 * w)) / w, (py - y) / h
    side = .40 <= dx <= 1.08 and -.45 <= dy <= .60
    crown = dx <= .60 and -.66 <= dy <= .06
    if not (side or crown):
        return False
    # Wrist and middle MCP are palm landmarks 0 and 2. A dangling hand is
    # not the invitation. Allow a sideways hand resting on the crown.
    wrist, middle = hand[4:6], hand[8:10]
    if wrist[1] < middle[1] - .31 * ph:
        return False
    for other in faces:
        if np.array_equal(other, face):
            continue
        ox, oy, ow, oh = other[:4]
        if abs(px - ox - ow / 2) < 1.25 * ow and oy - .72 * oh < py < oy + 1.4 * oh:
            return False
    return True


class Invitation:
    def __init__(self):
        cv.setNumThreads(2)
        self.face = cv.FaceDetectorYN.create(
            str(ROOT / "face_detection_yunet_2023mar.onnx"), "", (384, 224), .69, .35, 128)
        self.palm = cv.dnn.readNetFromONNX(str(ROOT / "palm_detection_mediapipe_2023feb.onnx"))
        self.outputs = self.palm.getUnconnectedOutLayersNames()
        self.centres = anchor_centres()
        self.logit = math.log(PALM_MIN / (1 - PALM_MIN))

    def palms(self, image, face):
        # Sample a square centred at eye level, including the space above the
        # forehead. This keeps the palm scale usable for distant visitors.
        x, y, w, h = face[:4]
        span = max(3.65 * w, 2.70 * h)
        scale = SIDE / span
        origin = np.array([x + .5 * w, y + .25 * h], np.float32) - span / 2
        transform = np.array([[scale, 0, -origin[0] * scale],
                              [0, scale, -origin[1] * scale]], np.float32)
        crop = cv.warpAffine(image, transform, (SIDE, SIDE))
        rgb = cv.cvtColor(crop, cv.COLOR_BGR2RGB)
        self.palm.setInput(rgb.astype(np.float32)[None, ...] / 255.0)
        outputs = {a.shape[-1]: a[0] for a in self.palm.forward(self.outputs)}
        scores = outputs[1][:, 0]
        selected = np.flatnonzero(scores >= self.logit)
        if not len(selected):
            return ()
        # Decode anchor-relative box centres and all seven landmark pairs.
        hands = outputs[18][selected].copy()
        offsets = self.centres[selected] / scale + origin
        hands /= scale
        hands[:, :2] += offsets
        hands[:, 4:].reshape(-1, 7, 2)[:] += offsets[:, None, :]
        boxes = hands[:, :4].copy()
        boxes[:, :2] -= boxes[:, 2:] * .5
        confidence = 1 / (1 + np.exp(-scores[selected]))
        keep = cv.dnn.NMSBoxes(boxes.tolist(), confidence.tolist(), PALM_MIN, .30)
        return hands[np.asarray(keep, dtype=int).reshape(-1)]

    def classify(self, image):
        if image is None or min(image.shape[:2]) < 64:
            return "NONE"
        height, width = image.shape[:2]
        scale = min(384 / width, 320 / height, 1.0)
        w, h = round(width * scale), round(height * scale)
        # Yunet accepts multiples of 32. Pad only right and bottom so the
        # original pixel origin is shared by the two detectors.
        small = cv.resize(image, (w, h), interpolation=cv.INTER_AREA)
        padded = cv.copyMakeBorder(small, 0, -h % 32, 0, -w % 32, cv.BORDER_CONSTANT)
        self.face.setInputSize(padded.shape[1::-1])
        _, faces = self.face.detect(padded)
        face = choose_face(faces, w, h)
        if face is None:
            return "NONE"
        faces[:, :14] /= scale
        for hand in self.palms(image, face):
            if by_head(hand, face, faces):
                return "NEAR"
        return "CLEAR"


def run():
    detector = Invitation()
    stream = sys.stdin.buffer
    print("READY", flush=True)
    while True:
        prefix = stream.read(4)
        if len(prefix) != 4:
            return
        size, = struct.unpack("<I", prefix)
        if size == 0 or size > 2 * 1024 * 1024:
            return
        data = stream.read(size)
        if len(data) != size:
            return
        try:
            frame = cv.imdecode(np.frombuffer(data, np.uint8), cv.IMREAD_COLOR | cv.IMREAD_IGNORE_ORIENTATION)
            result = detector.classify(frame)
        except cv.error:
            result = "NONE"
        finally:
            frame = data = None
        print(result, flush=True)


if __name__ == "__main__":
    run()
