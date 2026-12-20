"""Guarded B fit and read-only prediction for FlowFinal. No image or answer input."""
import math
import numpy as np

from fixation_replay import robust_indices
from one_pass_calibration import OnePassAngleMap, TOLERANCE, fit_one_pass
from personal_eye_gate import PersonalEyeGate
from screen_curvature import _solve


def _select(rows, reopen):
    # Identical to the offline B rule. No time, target or held-out coordinates.
    kept, _ = robust_indices(rows, reopen, None, None, False)
    return [rows[i][0] for i in kept]


def _affine(groups, audit):
    # Predict for diagnostics even when the live mapper rejected the validation set.
    # A never-fitted or degenerate model cannot supply a default centre.
    centers, labels = [], []
    model = OnePassAngleMap(minimum_samples=3)
    model.robust_centers = True
    for p, ids in enumerate(audit['kept']):
        if not ids:
            continue
        inputs = [groups[p][i] for i in ids]
        centers.append(np.median([x[:2] for x, _, _ in inputs], axis=0))
        labels.append(inputs[0][1])
        for x, target, _ in inputs:
            model.collect(p, x[:5], target)
    if len(centers) < 4:
        return None
    centers = np.asarray(centers)
    if np.linalg.svd(centers-centers.mean(0), compute_uv=False)[-1] < .025:
        return None
    if len(centers) == 9:
        model.fit()
        return model.predict
    solve = _solve(centers, np.asarray(labels), False)
    return lambda x: solve(x[:2])[0]


class WordProbe:
    """Never exposed as the adapter's screen or used to accumulate live dwell."""
    def __init__(self, groups, audit):
        self.predict = _affine(groups, audit)
        self.reopen = np.array(audit['reopen'])

    def observe(self, result):
        if self.predict is None:
            return dict(probeReason='no-fit')
        if not result.get('valid') or result.get('reason') != 'ok':
            return dict(probeReason=result.get('reason') or 'invalid')
        ear = np.asarray(result.get('diagnostics', {}).get('ear'), dtype=float)
        if ear.shape != (2,) or not np.all((ear >= self.reopen) & (ear <= .6)):
            return dict(probeReason='eye-gate')
        x = np.asarray(result.get('features'), dtype=float)
        if x.shape not in ((5,), (7,)) or not np.isfinite(x).all():
            return dict(probeReason='missing-angle')
        xy = np.asarray(self.predict(x), dtype=float)
        if xy.shape != (2,) or not np.isfinite(xy).all():
            return dict(probeReason='nonfinite')
        return dict(probeReason='ok', probeAvailable=True, probeX=float(xy[0]),
                    probeY=float(xy[1]), probePitch=float(x[0]), probeYaw=float(x[1]))


def _excluded_errors(groups, splits):
    """Cross-predict each whole location, including refitting its eye threshold.

    Train only on early data from the other 8 points. Check the median of the
    excluded fixation and both time halves. Never select the best subwindow.
    """
    early = [g[:n] for g,n in zip(groups, splits)]
    errors = []
    for omit, test in enumerate(groups):
        train = [g for i,g in enumerate(early) if i != omit]
        try:
            threshold = PersonalEyeGate().fit_natural(
                [[r[2] for r in g] for g in train], short_pass=True)['reopen']
        except ValueError:
            threshold = [.20,.20]
        centers = []
        for group in train:
            features = _select([(x,e) for x,_,e in group], threshold)
            if len(features) < 3:
                return None
            centers.append(np.median([x[:2] for x in features], axis=0))
        a = np.asarray(centers)
        if np.linalg.svd(a-a.mean(0), compute_uv=False)[-1] < .025:
            return None
        solve = _solve(a, np.array([g[0][1] for g in train]), False)
        middle = len(test)//2
        for window in (test, test[:middle], test[middle:]):
            x = [f[:2] for f,_,e in window if np.all(np.asarray(e) >= threshold)]
            if len(x) < max(3, math.ceil(len(window)*2/3)):
                return None
            errors.append(np.median(solve(np.array(x)), axis=0) - test[0][1])
    return np.asarray(errors)


def _qualified(groups, baseline, audit):
    # Same frames and eye threshold in both fits, ordinary raw-frame tests intact.
    if baseline.get('reopen') != audit['reopen'] or baseline.get('splits') != audit['splits']:
        return 'different-split'
    paired = []
    for old, new in zip(baseline['predictions'], audit['predictions']):
        if len(old) < 3 or [r[0] for r in old] != [r[0] for r in new]:
            return 'unpaired'
        paired.extend((a[2], b[2]) for a,b in zip(old,new))
    before, after = np.abs(np.asarray(paired)).transpose(1,0,2)
    if not (np.isfinite(before).all() and np.isfinite(after).all()):
        return 'nonfinite'
    hits = lambda x: np.all(x <= TOLERANCE,axis=1).sum()
    if (hits(after) <= hits(before) or
            not np.all(after.mean(0) < before.mean(0)) or
            np.any(np.percentile(after,90,axis=0) > np.percentile(before,90,axis=0))):
        return 'no-paired-gain'
    errors = _excluded_errors(groups, audit['splits'])
    if errors is None or not np.all(np.abs(errors) <= TOLERANCE):
        return 'excluded-position'
    return 'qualified'


def evaluate_candidate(groups, baseline, diagnostics):
    audit = {}
    mapping, eyes, meta = fit_one_pass(
        groups, allow_legacy_ray=False, fixation_validation=True, audit=audit,
        training_selector=lambda p, rows, reopen: _select(rows, reopen))
    probe = WordProbe(groups, audit) if diagnostics else None
    verdict = 'not-full'
    if (mapping is not None and meta['gazeCoverage']=='full' and
            meta['validatedPoints']==9 and meta['mappingMethod']=='angle-affine'):
        verdict = _qualified(groups, baseline, audit)
    info = dict(robustVerdict=verdict, robustPoints=meta['validatedPoints'],
                robustHits=meta['holdoutHits'], robustTotal=meta['holdoutTotal'])
    return (mapping, eyes, meta) if verdict=='qualified' else None, probe, info
