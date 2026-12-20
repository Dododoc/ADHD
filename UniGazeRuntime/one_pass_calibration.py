"""Qualify continuous gaze from one nine-point pass; never synthesize a gaze position."""
import math

import numpy as np

from personal_eye_gate import PersonalEyeGate
from screen_curvature import CurvedScreenMap, _solve, choose_map
from unigaze_adapter import AngleScreenMap


TOLERANCE = np.array([.047, .085])


def _ray_coordinates(frames):
    """Intersect the measured face-origin gaze line with the camera's z=0 plane.

    Camera pitch/yaw convention matches UniGaze's pitchyaw_to_vector_numpy.
    Scale by UniGaze's nominal 600 mm distance for numerical conditioning.
    The nine screen labels calibrate the remaining 2D transform.
    """
    rows = np.atleast_2d(frames)
    if rows.shape[1] not in (5, 7):
        return None
    # Extended rows retain the original crop-based angles for the existing map.
    # Only the final two angles share the stable coordinate system of the origin.
    pitch, yaw = (rows[:, 5:7] if rows.shape[1] == 7 else rows[:, :2]).T
    inverse_depth = rows[:, 4]
    cos_yaw = np.cos(yaw)
    if (not np.isfinite(rows).all() or np.any(inverse_depth <= 0)
            or np.any(np.abs(np.cos(pitch) * cos_yaw) < .25)):
        return None
    ray_slopes = np.column_stack((np.tan(yaw), np.tan(pitch) / cos_yaw))
    return (rows[:, 2:4] - ray_slopes) / (600. * inverse_depth[:, None])


class RayScreenMap:
    frozen = True

    def __init__(self, centers, targets, poses, feature_count):
        self.solve = _solve(centers, targets, False)
        self.feature_count = feature_count
        # Outside the visitor's measured pose envelope the approximation is untested.
        margin = np.array([.04, .04, np.median(poses[:, 2]) * .12])
        low, high = np.percentile(poses, [5, 95], axis=0)
        self.pose_low, self.pose_high = low - margin, high + margin

    def coordinates(self, features):
        row = np.asarray(features, dtype=float)
        if (row.shape != (self.feature_count,) or np.any(row[2:5] < self.pose_low)
                or np.any(row[2:5] > self.pose_high)):
            return None
        coords = _ray_coordinates(row)
        return None if coords is None else coords[0]

    def predict(self, features):
        coords = self.coordinates(features)
        return None if coords is None else self.solve(coords)[0].tolist()

    def allows(self, features, position):
        return self.coordinates(features) is not None


def _fold_errors(rows, centers, targets, curved):
    errors = []
    for i, observed in enumerate(rows):
        keep = np.arange(len(targets)) != i
        solve = _solve(centers[keep], targets[keep], curved)
        delta = (solve(observed) - targets[i]) / TOLERANCE
        errors.append(np.mean(np.linalg.norm(delta, axis=1)))
    return np.array(errors)


def _try_ray_map(mapping, training_rows, targets, allow_legacy_ray):
    """Use eye/face origin only if it improves prediction of excluded targets."""
    widths = {len(f) for group in training_rows for f in group}
    if widths != {7} and not (allow_legacy_ray and widths == {5}):
        return None
    rows = [np.asarray(group) for group in training_rows]
    all_rows = np.concatenate(rows)
    rays = [_ray_coordinates(group) for group in rows]
    if any(r is None for r in rays):
        return None
    centers = np.array([np.median(r, axis=0) for r in rays])
    if np.linalg.svd(centers - centers.mean(0), compute_uv=False)[-1] < .025:
        return None
    angles = [group[:, :2] for group in rows]
    angle_centers = np.array([np.median(a, axis=0) for a in angles])
    baseline = _fold_errors(angles, angle_centers, targets, isinstance(mapping, CurvedScreenMap))
    if baseline.mean() <= .65:
        return None
    trial = _fold_errors(rays, centers, targets, False)
    if trial.mean() >= .8 * baseline.mean() or trial.max() >= baseline.max():
        return None
    return RayScreenMap(centers, targets, all_rows[:, 2:5], all_rows.shape[1]), centers


class OnePassAngleMap(AngleScreenMap):
    def predict(self, features):
        return super().predict(features[:5])


class AffineMap:
    frozen = True

    def __init__(self, angles, pixels):
        self.solve = _solve(angles, pixels, False)

    def predict(self, features):
        return self.solve(np.asarray(features)[:2])[0].tolist()


def _cross(edges, offsets):
    return edges[:, 0] * offsets[:, 1] - edges[:, 1] * offsets[:, 0]


class SupportCell:
    def __init__(self, angles, low, high):
        self.angles = angles
        self.edges = np.roll(angles, -1, axis=0) - angles
        self.low, self.high = low, high
        bends = _cross(self.edges, np.roll(self.edges, -1, axis=0))
        self.convex = bool(np.all(bends > 1e-5) or np.all(bends < -1e-5))

    def contains(self, angles, position):
        if np.any(position < self.low) or np.any(position > self.high):
            return False
        cross = _cross(self.edges, angles - self.angles)
        return bool(np.all(cross >= -1e-8) or np.all(cross <= 1e-8))


class SupportedMap:
    frozen = True
    one_pass_complete = True

    def __init__(self, mapping, cells):
        self.mapping, self.cells = mapping, cells

    def predict(self, features):
        position = self.mapping.predict(features)
        if position is not None and self.allows(features, position):
            return position
        return None

    def allows(self, features, position):
        if features is None:
            return False
        coordinates = (self.mapping.coordinates(features) if isinstance(self.mapping, RayScreenMap)
                       else np.asarray(features)[:2])
        return coordinates is not None and any(
            cell.contains(coordinates, np.asarray(position)) for cell in self.cells)


def _fixation_quality(deltas):
    """Evaluate unfiltered coordinates, as used for actual choices in FlowFinal."""
    quality = dict(spreadX=0., spreadY=0., tailMisses=0, insideTolerance=0,
                   fixationStable=False)
    if not deltas:
        return quality
    offsets = np.asarray(deltas)
    bias = np.median(offsets, axis=0)
    spread = np.percentile(np.abs(offsets - bias), 90, axis=0)
    # A rare large error cannot be hidden by the median. This is a rejection
    # guard; the ordinary per-frame hit box stays at TOLERANCE on both axes.
    tail_misses = int(np.count_nonzero(np.any(np.abs(offsets) > 1.5 * TOLERANCE, axis=1)))
    inside = np.all(np.abs(offsets) <= TOLERANCE, axis=1)
    quality.update(spreadX=float(spread[0]), spreadY=float(spread[1]), tailMisses=tail_misses,
                   insideTolerance=int(np.count_nonzero(inside)),
                   fixationStable=bool(len(offsets) >= 3 and tail_misses == 0
                                       and np.all(np.abs(bias) <= TOLERANCE)
                                       and np.all(spread <= TOLERANCE)))
    return quality


def _settled_training_frames(training, reopen):
    """Find the sustained final fixation within training, before the held-out period."""
    # A blink separates runs. Discard trailing closed samples, and never splice
    # nonconsecutive open fragments to manufacture a stable fixation.
    end = len(training)
    while end and not np.all(np.asarray(training[end - 1][2]) >= reopen):
        end -= 1
    start = end
    while start and np.all(np.asarray(training[start - 1][2]) >= reopen):
        start -= 1
    minimum = max(3, (len(training) + 1) // 2)
    if end - start < minimum:
        return []
    angles = np.array([f[:2] for f, _, _ in training[start:end]])
    terminal = angles[-3:]
    center = np.median(terminal, axis=0)
    # Window in raw UniGaze pitch/yaw (radians). Local median deviation adapts
    # to small jitter, within a bounded 1.5–3 degree radius on each axis.
    mad = np.median(np.abs(terminal - center), axis=0)
    radius = np.clip(3 * mad, np.deg2rad(1.5), np.deg2rad(3.))
    outside = np.flatnonzero(~np.all(np.abs(angles - center) <= radius, axis=1))
    if len(outside):
        start += int(outside[-1]) + 1
    if end - start < minimum:
        return []
    return [f for f, _, _ in training[start:end]]


def _window_before_terminal_outlier(training, reopen, observation_ids=None):
    """Recover one contiguous training fixation just before one stray observation.

    Only the original training partition reaches here. A terminal jump could
    also be the start of a real gaze shift. The future, untouched observations
    must still qualify this target with the normal screen-space checks.
    """
    if len(training) < 4:
        return []
    if not all(np.all(np.asarray(row[2]) >= reopen) for row in training[-2:]):
        return []
    candidate = _settled_training_frames(training[:-1], reopen)
    if len(candidate) < max(3, math.ceil(2 * len(training) / 3)):
        return []
    angles = np.asarray([row[0][:2] for row in training], dtype=float)
    if not np.isfinite(angles).all():
        return []
    start = len(training) - 1 - len(candidate)
    if observation_ids is not None and (
            len(observation_ids) != len(training) or np.any(np.diff(observation_ids[start:]) != 1)):
        return []
    window = angles[start:-1]
    center = np.median(window, axis=0)
    radius = np.deg2rad(1.5)
    if np.any(np.ptp(window, axis=0) > 2 * radius):
        return []
    half = len(window) // 2
    if np.any(np.abs(np.median(window[:half], axis=0) -
                     np.median(window[-half:], axis=0)) > radius):
        return []
    if np.all(np.abs(angles[-1] - center) <= 2 * radius):
        return []
    # A pair of consecutive open observations near a different direction
    # makes the earlier fixation ambiguous. Never choose between fixations
    # using a target label or select the window with the best held-out score.
    for index in range(1, start):
        pair = training[index - 1:index + 1]
        if not all(np.all(np.asarray(row[2]) >= reopen) for row in pair):
            continue
        directions = angles[index - 1:index + 1]
        if (np.all(np.abs(directions[1] - directions[0]) <= radius)
                and np.all(np.any(np.abs(directions - center) > 2 * radius, axis=1))):
            return []
    return candidate


def fit_one_pass(groups, *, allow_legacy_ray=True, fixation_validation=False,
                 fixation_window_fallback=False, observation_ids=None,
                 training_selector=None, audit=None):
    # Four early frames train at the original six-frame minimum. Both of the
    # two later frames must pass at that minimum. Never train on the holdout.
    holdout_minimum = 3 if fixation_validation else 2
    splits = [len(g) - max(holdout_minimum, len(g)//3)
              if len(g) >= 4 + holdout_minimum else 0 for g in groups]
    eyes = PersonalEyeGate()
    try:
        reopen = eyes.fit_natural([[r[2] for r in g[:n]] for g,n in zip(groups, splits)],
                                  short_pass=True)['reopen']
    except ValueError:
        reopen = [.20, .20]
    if audit is not None:
        audit.update(reopen=list(map(float, reopen)), splits=splits,
                     kept=[[] for _ in groups], predictions=[[] for _ in groups],
                     validated=[])
    checks = [dict(accepted=len(g), trainingOpen=0, heldOut=len(g)-n, checked=0,
                   hits=0, medianDx=0., medianDy=0.) for g, n in zip(groups, splits)]
    if fixation_validation:
        for check in checks:
            check.update(_fixation_quality([]))
            check.update(trainingUsed=0)
            if fixation_window_fallback:
                check['trainingWindowRecovered'] = False
    meta = dict(gazeCoverage='none', reason='no-validated-map', validatedPoints=0,
                supportCells=0, holdoutHits=0, holdoutTotal=0, targetChecks=checks,
                fitIssue='insufficient-open-targets', mappingMethod='none')
    training = OnePassAngleMap(minimum_samples=3)
    training.robust_centers = True
    training_rows = [[] for _ in groups]
    centers, labels = {}, {}
    open_qualified_targets = 0
    for p, (g, n) in enumerate(zip(groups, splits)):
        if g:
            labels[p] = tuple(g[0][1])
        early = g[:n]
        open_frames = [f for f, _, ear in early if np.all(np.asarray(ear) >= reopen)]
        checks[p]['trainingOpen'] = len(open_frames)
        if n == 0 or len(open_frames) < max(3, math.ceil(2*n/3)):
            continue
        open_qualified_targets += 1
        if fixation_validation:
            if training_selector is None:
                open_frames = _settled_training_frames(early, reopen)
            else:
                # Offline replay only. Never expose target coordinates or holdout to selection.
                open_frames = training_selector(p, [(f, ear) for f, _, ear in early], reopen)
            if not open_frames and fixation_window_fallback:
                ids = None if observation_ids is None else observation_ids[p][:n]
                open_frames = _window_before_terminal_outlier(early, reopen, ids)
                checks[p]['trainingWindowRecovered'] = bool(open_frames)
            checks[p]['trainingUsed'] = len(open_frames)
            if audit is not None:
                kept = {id(f) for f in open_frames}
                audit['kept'][p] = [i for i, row in enumerate(early) if id(row[0]) in kept]
            if not open_frames:
                continue
        centers[p] = np.median([f[:2] for f in open_frames], axis=0)
        training_rows[p] = open_frames
        for f in open_frames:
            training.collect(p, f[:5], labels[p])
    if len(centers) < 4:
        if fixation_validation:
            # Name the first gate that left fewer than four usable positions.
            # For a short group the open-eye and fixation tests never ran.
            if sum(n > 0 for n in splits) < 4:
                meta['fitIssue'] = 'insufficient-sampled-targets'
            elif open_qualified_targets >= 4:
                meta['fitIssue'] = 'insufficient-settled-targets'
        return None, eyes, meta
    angles = np.array(list(centers.values()))
    if np.linalg.svd(angles - angles.mean(0), compute_uv=False)[-1] < .025:
        meta['fitIssue'] = 'inseparable-angles'
        return None, eyes, meta
    if len(centers) == 9:
        training.fit()
        mapping = choose_map(training)
        ray_fit = _try_ray_map(mapping, training_rows, np.array([labels[i] for i in range(9)]),
                               allow_legacy_ray)
        if ray_fit is not None:
            mapping, ray_centers = ray_fit
            centers = dict(enumerate(ray_centers))
    else:
        mapping = AffineMap(angles, np.array([labels[p] for p in centers]))

    counts, totals, strong = {}, {}, set()
    uncertain = []
    meta['mappingMethod'] = ('camera-plane-ray-affine' if isinstance(mapping, RayScreenMap) else
                             'angle-quadratic' if isinstance(mapping, CurvedScreenMap) else 'angle-affine')
    for p, (g, n) in enumerate(zip(groups, splits)):
        holdout = g[n:]
        hits = 0
        deltas = []
        for j, (features, target, ear) in enumerate(holdout):
            if not np.all(np.asarray(ear) >= reopen):
                continue
            estimate = mapping.predict(features)
            if estimate is None or not np.isfinite(estimate).all():
                continue
            estimate = np.asarray(estimate)
            delta = estimate - target
            if audit is not None:
                audit['predictions'][p].append((n+j, estimate.tolist(), delta.tolist()))
            deltas.append(delta)
            if p in centers and np.all(np.abs(delta) <= TOLERANCE):
                hits += 1
            else:
                # A known mistake projected into a different cell must not make
                # that cell available later, even if all of its own corners pass.
                uncertain.append((p, estimate))
        if deltas:
            dx, dy = np.median(deltas, axis=0)
            checks[p].update(checked=len(deltas), hits=hits, medianDx=float(dx), medianDy=float(dy))
        totals[p], counts[p] = len(holdout), hits
        stable = True
        if fixation_validation:
            quality = _fixation_quality(deltas)
            checks[p].update(quality)
            stable = quality['fixationStable']
        if stable and p in centers and hits >= math.ceil(2*len(holdout)/3):
            strong.add(p)
    if audit is not None:
        audit['validated'] = sorted(strong)
    meta.update(holdoutHits=sum(counts.values()), holdoutTotal=sum(totals.values()),
                validatedPoints=len(strong))
    if len(strong) == 9 and meta['holdoutHits'] >= .8 * meta['holdoutTotal']:
        meta.update(gazeCoverage='full', reason='ok', fitIssue='ok', supportCells=4)
        mapping.one_pass_complete = True
        return mapping, eyes, meta

    xs = sorted(set(x for x,_ in labels.values()))
    ys = sorted(set(y for _,y in labels.values()))
    validated = {labels[p]: p for p in strong}
    cells = []
    for x0, x1 in zip(xs, xs[1:]):
        for y0, y1 in zip(ys, ys[1:]):
            # Never bridge a completely missing middle row or column.
            if x1-x0 > .5 or y1-y0 > .5:
                continue
            corners = [(x0,y0), (x1,y0), (x1,y1), (x0,y1)]
            if not all(c in validated for c in corners):
                continue
            ids = [validated[c] for c in corners]
            if sum(counts[p] for p in ids) < .8 * sum(totals[p] for p in ids):
                continue
            cell = SupportCell(np.array([centers[p] for p in ids]),
                               np.array([x0,y0]), np.array([x1,y1]))
            if not cell.convex:
                continue
            if any(p not in ids and np.all(q >= cell.low - TOLERANCE)
                   and np.all(q <= cell.high + TOLERANCE) for p, q in uncertain):
                continue
            cells.append(cell)
    if cells:
        meta.update(gazeCoverage='local', reason='partially-validated-map',
                    fitIssue='partial-heldout-support', supportCells=len(cells))
        return SupportedMap(mapping, cells), eyes, meta
    meta['fitIssue'] = 'heldout' if len(strong) < 4 else 'no-supported-region'
    return None, eyes, meta
