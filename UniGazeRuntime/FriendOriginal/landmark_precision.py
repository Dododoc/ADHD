"""Preserve FAN subpixel predictions through the image-coordinate transform.

face_alignment 1.5 truncates transformed coordinates to int32. Keep its heatmap
decoder and crop unchanged; only undo that last quantization. The stdio worker
is single-threaded. Restore the API hook even if detection raises.
"""
import numpy as np

def image_coordinates(points, center, scale, resolution):
    return ((np.asarray(points, dtype=np.float64) / resolution - .5)
            * (200.0 * scale) + np.asarray(center, dtype=np.float64))

def detect(model, rgb, mode='subpixel'):
    if mode == 'legacy-integer':
        return model.get_landmarks(rgb), None
    import face_alignment.api as api
    original = api.get_preds_fromhm
    legacy = []
    def decode(hm, center=None, scale=None):
        points, integer_points, scores = original(hm, center, scale)
        legacy.extend(integer_points)
        if center is None or scale is None:
            return points, integer_points, scores
        return points, image_coordinates(points, center, scale, hm.shape[2]).astype(np.float32), scores
    api.get_preds_fromhm = decode
    try:
        return model.get_landmarks(rgb), legacy
    finally:
        api.get_preds_fromhm = original
