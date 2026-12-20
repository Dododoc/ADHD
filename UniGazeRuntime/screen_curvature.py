"""Optional continuous correction for repeatable curvature in the two gaze angles."""
import numpy as np


def _solve(angles, screen, curved):
    mean = angles.mean(0)
    scale = np.maximum(angles.std(0), .01)
    z = (angles - mean) / scale
    bounds = (z.min(0), z.max(0))

    def design(z):
        u, v = z[:, 0], z[:, 1]
        if not curved:
            return np.column_stack((np.ones(len(z)), u, v))
        # Outside the measured range, extrapolate only the linear terms.
        a, b = np.clip(z, *bounds).T
        return np.column_stack((np.ones(len(z)), u, v, a*a, a*b, b*b))

    x = design(z)
    ridge = np.diag([0., .1, .1] + ([.3, .3, .3] if curved else []))
    w = np.linalg.solve(x.T @ x + ridge, x.T @ screen)
    return lambda angles: design((np.atleast_2d(angles) - mean) / scale) @ w


class CurvedScreenMap:
    frozen = True

    def __init__(self, fit):
        self.fit_angles = fit

    def predict(self, features):
        return self.fit_angles(np.asarray(features)[:2])[0].tolist()


def choose_map(affine):
    """Leave out whole target locations on training frames; final frames stay unseen."""
    angles = np.array([np.median([f[:2] for f, _ in affine.samples[i]], axis=0)
                       for i in range(9)])
    screen = np.array([affine.samples[i][0][1] for i in range(9)])
    # Nearly coincident/collinear anchors cannot distinguish two screen axes.
    if np.linalg.svd(angles - angles.mean(0), compute_uv=False)[-1] < .025:
        return affine
    errors = []
    for curved in (False, True):
        misses = []
        for i in range(9):
            keep = np.arange(9) != i
            solve = _solve(angles[keep], screen[keep], curved)
            delta = (solve(angles[i])[0] - screen[i]) / [.047, .085]
            misses.append(np.linalg.norm(delta))
        errors.append(np.asarray(misses))
    linear, curved = errors
    if (linear.mean() <= .65 or curved.mean() >= .80 * linear.mean()
            or curved.max() >= linear.max()):
        return affine
    return CurvedScreenMap(_solve(angles, screen, True))
