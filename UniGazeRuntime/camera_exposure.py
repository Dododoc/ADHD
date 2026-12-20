"""Bounded photometric correction. All coordinates remain in original camera space."""
from functools import lru_cache

import cv2
import numpy as np


def luminance_range(region):
    """Percentiles over a small evenly sampled grid, before any correction."""
    height, width = region.shape[:2]
    step = max(1, max(height, width) // 72)
    gray = cv2.cvtColor(region[::step, ::step], cv2.COLOR_BGR2GRAY)
    counts = np.bincount(gray.ravel(), minlength=256).cumsum()
    return counts.searchsorted((counts[-1] - 1) * np.array([.05, .50, .95]), side='right')


def clipped(levels):
    low, _, high = levels
    return high <= 8 or low >= 248 or (high - low <= 3 and (high <= 28 or low >= 226))


@lru_cache(maxsize=128)
def _tone_table(gain_percent, offset):
    values = np.arange(256, dtype=np.float32) * (gain_percent / 100) + offset
    return np.clip(np.rint(values), 0, 255).astype(np.uint8)


def adapt_levels(bgr, levels):
    """Leave ordinary exposures byte-for-byte unchanged, limit gain on noisy inputs."""
    low, median, high = levels
    if 64 <= median <= 188:
        return bgr
    if median < 64:
        amount, target = min(1, (64 - median) / 42), 96
    else:
        amount, target = min(1, (median - 188) / 38), 161
    # Amplify a compressed tonal range, but do not stretch one dark sensor
    # count across dozens of output levels. Use equal gain for all channels.
    gain = 1 + amount * (np.clip(150 / max(1, high - low), 1, 4) - 1)
    gain_percent = round(100 * gain)
    offset = round(median + amount * (target - median) - median * (gain_percent / 100))
    return cv2.LUT(bgr, _tone_table(gain_percent, offset))


def detector_frame(bgr):
    height, width = bgr.shape[:2]
    # Meter the usual visitor position, without letting a window, lamp or
    # brightly illuminated backdrop determine the face exposure.
    center = bgr[height // 5:max(height // 5 + 1, 4 * height // 5),
                 width // 4:max(width // 4 + 1, 3 * width // 4)]
    levels = luminance_range(center)
    if clipped(levels) and clipped(luminance_range(bgr)):
        return None
    return adapt_levels(bgr, levels)


def eye_regions(bgr, landmarks, *, diagnostics=None):
    """Both raw eye regions must pass. Optional readings include rejected eyes."""
    height, width = bgr.shape[:2]
    eyes = []
    failures = []
    for side, eye in zip(('left', 'right'), (landmarks[36:42], landmarks[42:48])):
        left, top = eye.min(axis=0)
        right, bottom = eye.max(axis=0)
        # A margin of skin above and below makes the estimate less sensitive to
        # iris motion, eyelid opening, and landmark jitter between frames.
        margin = max(2, (right - left) * .24)
        x0, y0 = max(0, int(left - margin)), max(0, int(top - margin))
        x1, y1 = min(width, int(right + margin + 1)), min(height, int(bottom + margin + 1))
        levels = None if x1 <= x0 or y1 <= y0 else luminance_range(bgr[y0:y1, x0:x1])
        if levels is None or clipped(levels):
            if diagnostics is None:
                return None
            failures.append('region' if levels is None else side)
        eyes.append(levels)
    if diagnostics is not None and failures:
        # Left/right follow the existing 68-point ordering in image space.
        diagnostics['eyeExposureFailure'] = ('region' if 'region' in failures else
                                            'both' if len(failures) == 2 else failures[0])
        diagnostics['rejectedEyeLevels'] = [levels.tolist() if levels is not None else None
                                            for levels in eyes]
    return None if failures else np.asarray(eyes)


def eye_exposure(bgr, landmarks):
    eyes = eye_regions(bgr, landmarks)
    return None if eyes is None else eyes.mean(axis=0)


def reference_eye_light(groups):
    """Estimate each eye's ordinary brightness, weighting each 9-point target equally."""
    centers = [np.median(values, axis=0) for values in groups if len(values) >= 3]
    if len(centers) < 5:
        return None
    centers = np.asarray(centers)
    low, high = np.percentile(centers, [10, 90], axis=0)
    if np.any(low < 64) or np.any(high > 220) or np.any(high > low * 1.4):
        return None
    return np.median(centers, axis=0)


def match_dim_exposure(face, eyes, reference):
    """Scale only an observable, bilateral illumination drop relative to this visit."""
    if reference is None:
        return face, eyes
    medians = eyes[:, 1]
    if np.any(medians < 9) or np.any(eyes[:, 2] - eyes[:, 0] < 10):
        return face, eyes
    ratios = reference / medians
    if ratios.min() <= 1.5 or ratios.max() > 1.5 * ratios.min():
        return face, eyes
    # Fade in over the transition, then cap amplification of sensor noise.
    weight = min(1., (ratios.min() - 1.5) / .75)
    gain = 1 + weight * (min(8., float(np.median(ratios))) - 1)
    gain_percent = round(gain * 100)
    return cv2.LUT(face, _tone_table(gain_percent, 0)), np.minimum(255., eyes * (gain_percent / 100.))


def correct_face_light(face, warped_landmarks, eyes):
    """Lift a shadow along the measured interocular axis before the RGB network."""
    medians = eyes[:, 1]
    dark = int(np.argmin(medians))
    light = 1 - dark
    dim, bright = medians[dark], medians[light]
    # Avoid changing normal skin contrast and avoid turning near-black noise into
    # evidence of an eye. Completely clipped eyes are rejected on the raw frame.
    strength = np.clip((84 - dim) / 36, 0, 1) * np.clip((bright - dim - 24) / 36, 0, 1)
    if strength == 0 or dim < 10 or eyes[dark, 2] - eyes[dark, 0] < 10:
        return adapt_levels(face, eyes.mean(axis=0))

    centers = np.array([warped_landmarks[36:42].mean(axis=0),
                        warped_landmarks[42:48].mean(axis=0)], dtype=np.float32)
    axis = centers[dark] - centers[light]
    length_sq = float(axis @ axis)
    if length_sq < 16:
        return adapt_levels(face, eyes.mean(axis=0))
    y, x = np.ogrid[:face.shape[0], :face.shape[1]]
    along = ((x.astype(np.float32) - centers[light, 0]) * axis[0] +
             (y.astype(np.float32) - centers[light, 1]) * axis[1]) / length_sq
    along = np.clip(along, 0, 1)
    # Shadows attenuate the incident light multiplicatively. Interpolate that
    # transmission before inversion, so the middle of the face is not over-lifted.
    transmission = max(.25, dim / bright)
    trough = strength * (1 - transmission)
    field = 1 - trough * along * along * (3 - 2 * along)
    lifted = np.clip(np.rint(face / field[:, :, None]), 0, 255).astype(np.uint8)
    gain = 1 / (1 - trough)
    lifted_levels = (np.minimum(255, eyes[dark] * gain) + eyes[light]) * .5
    return adapt_levels(lifted, lifted_levels)
