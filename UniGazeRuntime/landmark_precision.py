"""Preserve FAN subpixel predictions through the image-coordinate transform.

face_alignment 1.5 truncates transformed coordinates to int32. Keep its heatmap
decoder and crop unchanged; only undo that last quantization. The stdio worker
is single-threaded. Restore the API hook even if detection raises.
"""
import os
import numpy as np

def image_coordinates(points, center, scale, resolution):
    return ((np.asarray(points, dtype=np.float64) / resolution - .5)
            * (200.0 * scale) + np.asarray(center, dtype=np.float64))

def refine_peaks(hm, fallback):
    """DARK-inspired local Taylor step on log heatmaps, in FAN pixel-centre units.

    No re-encoding, training or rescaling. Reject an edge, saddle, nonpositive
    neighbourhood or implausible displacement independently for each landmark.
    """
    base = np.asarray(fallback)
    maps = np.asarray(hm)
    if maps.ndim != 4 or base.shape != maps.shape[:2] + (2,):
        return base
    height, width = maps.shape[2:]
    if min(height, width) < 3 or not np.isfinite(base).all():
        return base
    # The default decoder returns centre + {-0.25, 0, +0.25}.
    x, y = np.floor(base).astype(int).reshape(-1, 2).T
    ok = (x > 0) & (x < width-1) & (y > 0) & (y < height-1)
    i = np.flatnonzero(ok)
    if not i.size:
        return base
    dx, dy = np.meshgrid([-1,0,1], [-1,0,1])
    patch = maps.reshape(-1,height,width)[i[:,None], y[i,None]+dy.ravel(), x[i,None]+dx.ravel()]
    usable = np.isfinite(patch).all(1) & (patch > 1.e-7).all(1)
    i = i[usable]
    if not i.size:
        return base
    tl,t,tr,l,c,r,bl,b,br = np.log(patch[usable].astype(float)).T
    gx, gy = (r-l)*.5, (b-t)*.5
    xx, yy, xy = l+r-2*c, t+b-2*c, (br-bl-tr+tl)*.25
    det = xx*yy-xy*xy
    valid = (xx < -1.e-4) & (yy < -1.e-4) & (det > 1.e-6)
    shift = np.column_stack([xy*gy-yy*gx, xy*gx-xx*gy])/np.where(valid,det,1.)[:,None]
    valid &= np.all(np.abs(shift) <= .75,axis=1)
    out = base.copy(order='C')
    out.reshape(-1,2)[i[valid]] = np.column_stack([x[i], y[i]])[valid]+.5+shift[valid]
    return out


def detect(model, rgb, mode='subpixel', *, boxes=None):
    def predict():
        if boxes is None:
            return model.get_landmarks(rgb)
        return model.get_landmarks_from_image(rgb, detected_faces=boxes)
    if mode == 'legacy-integer':
        return predict(), None
    import face_alignment.api as api
    original = api.get_preds_fromhm
    legacy = []
    def decode(hm, center=None, scale=None):
        points, integer_points, scores = original(hm, center, scale)
        legacy.extend(integer_points)
        if center is None or scale is None:
            return points, integer_points, scores
        if os.environ.get('UNIGAZE_COMPARE_PEAKS') == '1':
            points = refine_peaks(hm, points)
        return points, image_coordinates(points, center, scale, hm.shape[2]).astype(np.float32), scores
    api.get_preds_fromhm = decode
    try:
        return predict(), legacy
    finally:
        api.get_preds_fromhm = original


def ambient_face_landmarks(model, detector_rgb, bgr, ratio, mode, *, visitor=None):
    """Locate visitors at detector resolution, read eyelids from native camera pixels."""
    import cv2
    from camera_exposure import luminance_range

    boxes = model.face_detector.detect_from_image(detector_rgb.copy())
    count = len(boxes)
    if visitor is not None:
        index = visitor.select(boxes, detector_rgb.shape[1], detector_rgb.shape[0])
        if index is None:
            return None, None, ratio, count
        boxes = [boxes[index]]
    elif count != 1:
        return None, None, ratio, count
    height, width = bgr.shape[:2]
    box = np.asarray(boxes[0][:4], dtype=float) / ratio
    if box.shape != (4,) or not np.isfinite(box).all():
        return None, None, ratio, count
    x0, y0, x1, y1 = box
    left, top = max(0, int(x0)), max(0, int(y0))
    right, bottom = min(width, int(x1) + 1), min(height, int(y1) + 1)
    if right <= left or bottom <= top:
        return None, None, ratio, count
    levels = luminance_range(bgr[top:bottom, left:right])
    native = os.environ.get("UNIGAZE_COMPARE_NATIVE_FACE") == "1" and ratio < 1.
    if levels[1] >= 56 and not native:
        points, legacy = detect(model, detector_rgb, mode, boxes=boxes)
        return points, legacy, ratio, count

    # Leave generous context around FAN's own square crop. The detector has
    # already examined the entire field, including possible additional faces.
    dx, dy = x1 - x0, y1 - y0
    left, top = max(0, int(x0 - .7 * dx)), max(0, int(y0 - .8 * dy))
    right, bottom = min(width, int(x1 + .7 * dx) + 1), min(height, int(y1 + .7 * dy) + 1)
    origin = np.array([left, top])
    region = bgr[top:bottom, left:right]
    if levels[1] < 56:
        gain = min(12., 170 / max(12, int(levels[2]) - int(levels[0])))
        table = np.rint((np.arange(256) - levels[1]) * gain + 105).clip(0, 255).astype(np.uint8)
        region = cv2.LUT(region, table)
    else:
        # Match detector_frame's exposure curve while decoding the original pixel grid.
        from camera_exposure import adapt_levels
        region = adapt_levels(region, luminance_range(
            bgr[height//5:4*height//5, width//4:3*width//4]))
    fan_rgb = cv2.cvtColor(region, cv2.COLOR_BGR2RGB)
    local_box = box - np.tile(origin, 2)
    points, legacy = detect(model, fan_rgb, mode, boxes=[local_box])
    if points is not None:
        points = [p + origin for p in points]
    if legacy is not None:
        legacy = [p + origin for p in legacy]
    return points, legacy, 1., count
