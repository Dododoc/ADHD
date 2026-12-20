"""Regression cases for the optional exhibition fixation check (no camera)."""
from types import SimpleNamespace
import unittest
from unittest.mock import patch

import numpy as np

from one_pass_calibration import _fixation_quality, _settled_training_frames, fit_one_pass
from unigaze_adapter import AngleScreenMap
from unity_worker import UnityGazeWorker


def measurements(count):
    groups = []
    for row in range(3):
        for column in range(3):
            target = [.35 * (column - 1), .3 * (row - 1)]
            groups.append([([*target, 0., 0., 1.], target, [.30, .30])
                           for _ in range(count)])
    return groups


def late_arrival():
    groups = measurements(9)
    groups[3:6] = reversed(groups[3:6])  # Same snake order as the artwork.
    prior = [0., 0.]
    for group in groups:
        for f, _, _ in group[:3]:
            f[:2] = prior
        prior = group[0][1]
    return groups


class FixationValidation(unittest.TestCase):
    def test_sparse_pass_identifies_short_targets_before_fixation_quality(self):
        # Fresh sample counts from a real Kiyo X pass. The last position alone
        # had enough observations to separate training from validation.
        counts = [0, 0, 4, 5, 2, 3, 2, 4, 8]
        groups = [group[:n] for group, n in zip(measurements(8), counts)]
        for trial, expected in ((True, 'insufficient-sampled-targets'),
                                (False, 'insufficient-open-targets')):
            mapping, _, report = fit_one_pass(groups, fixation_validation=trial)
            self.assertIsNone(mapping)
            self.assertEqual(report['gazeCoverage'], 'none')
            self.assertEqual(report['fitIssue'], expected)
            self.assertEqual([c['accepted'] for c in report['targetChecks']], counts)

    def test_sufficient_samples_but_too_few_open_positions_reports_open_gate(self):
        groups = measurements(8)
        for group in groups[3:]:
            for _, _, eyes in group:
                eyes[:] = [.01, .01]
        mapping, _, report = fit_one_pass(groups, fixation_validation=True)
        self.assertIsNone(mapping)
        self.assertEqual(report['fitIssue'], 'insufficient-open-targets')

    def test_late_arrival_does_not_move_the_fitted_map(self):
        groups = late_arrival()
        _, _, old = fit_one_pass(groups, allow_legacy_ray=False)
        mapping, _, new = fit_one_pass(groups, allow_legacy_ray=False, fixation_validation=True)
        self.assertEqual(new['gazeCoverage'], 'full')
        self.assertEqual(new['holdoutHits'], 27)
        self.assertLess(old['holdoutHits'], new['holdoutHits'])
        self.assertTrue(all(c['trainingUsed'] == 3 and c['trainingOpen'] == 6
                            for c in new['targetChecks']))
        np.testing.assert_allclose(mapping.predict([.24, -.21, 0., 0., 1.]), [.24, -.21], atol=.004)

    def test_unstable_training_is_rejected_even_with_clean_later_labels(self):
        groups = measurements(9)
        for group in groups:
            for i, (f, _, _) in enumerate(group[:6]):
                f[0] += .12 if i % 2 == 0 else -.12
        mapping, _, report = fit_one_pass(groups, fixation_validation=True)
        self.assertIsNone(mapping)
        self.assertEqual(report['fitIssue'], 'insufficient-settled-targets')
        self.assertTrue(all(c['trainingUsed'] == 0 for c in report['targetChecks']))

    def test_blink_does_not_join_short_training_fragments(self):
        group = measurements(5)[4]
        group[2][2][:] = [.05, .05]
        self.assertEqual(_settled_training_frames(group, np.array([.2, .2])), [])

    def test_eye_contrast_only_counts_metered_frames(self):
        worker = UnityGazeWorker()
        worker.model = SimpleNamespace(reset=lambda **_: None)
        worker.reset_calibration()
        observations = iter(({'eyeMedianLuma': [8, 4], 'eyeLumaSpan': [12, 7]},
                             {}, {'eyeMedianLuma': [28, 32], 'eyeLumaSpan': [24, 33]}))
        def infer(*_, **__):
            diagnostics = next(observations)
            return dict(valid=False, reason='eyes-closed' if diagnostics else 'eye-exposure',
                        diagnostics=diagnostics)
        worker.model.infer = infer
        with patch('unity_worker.decode_jpeg', return_value=None):
            for i in range(3):
                worker.process_frame(dict(id=i, point=0, target=[0., 0.],
                                          naturalEyeCalibration=True, jpeg='AA=='))
        check = worker.capture_counts[0]
        self.assertEqual((check['attempts'], check['contrastMetered']), (3, 2))
        self.assertEqual((check['meanLeftContrast'], check['meanRightContrast']), (18., 20.))

    def test_stable_holdout_accepts_without_adjusting_raw_position(self):
        result, _, report = fit_one_pass(measurements(8), fixation_validation=True)
        self.assertEqual(report['gazeCoverage'], 'full')
        for check in report['targetChecks']:
            self.assertTrue(check['fixationStable'])
            self.assertEqual((check['trainingOpen'], check['heldOut'], check['checked']), (5, 3, 3))
        np.testing.assert_allclose(result.predict([.113, -.124, 0., 0., 1.]), [.113, -.124], atol=.003)

    def test_insufficient_fresh_evidence_cannot_change_existing_baseline_mode(self):
        groups = measurements(6)
        for enhanced, expected in ((False, 'full'), (True, 'none')):
            worker = UnityGazeWorker()
            worker.model = SimpleNamespace(screen=AngleScreenMap())
            worker.uses_labeled_eyes = worker.one_pass_complete = False
            worker.capture_counts = [{} for _ in groups]
            worker.recent_point_ids = [[] for _ in groups]
            worker.calibration_frames = {
                index * 6 + j: (index, *observation)
                for index, group in enumerate(groups) for j, observation in enumerate(group)
            }
            request = dict(op='fit', onePass=True, acceptedFrameIds=list(worker.calibration_frames))
            if enhanced:
                request['fixationValidation'] = True
            report = worker.dispatch(request)
            self.assertEqual(report['gazeCoverage'], expected)

    def test_holdout_cannot_hide_large_jump_with_an_accurate_center(self):
        groups = measurements(9)
        bad_features, _, _ = groups[8][-1]
        bad_features[0] -= .14
        _, _, legacy = fit_one_pass(groups)
        self.assertEqual(legacy['gazeCoverage'], 'full')
        _, _, trial = fit_one_pass(groups, fixation_validation=True)
        self.assertNotEqual(trial['gazeCoverage'], 'full')
        point = trial['targetChecks'][8]
        self.assertEqual((point['hits'], point['tailMisses']), (2, 1))
        self.assertFalse(point['fixationStable'])

    def test_opposing_errors_and_blinks_are_rejected(self):
        offsets = [[-.044, 0.], [.044, 0.], [.043, 0.]]
        quality = _fixation_quality(offsets)
        self.assertEqual(quality['tailMisses'], 0)
        self.assertFalse(quality['fixationStable'])
        self.assertGreater(quality['spreadX'], .047)
        groups = measurements(7)
        for group in groups:
            group[-1][2][:] = [.07, .07]
        _, _, report = fit_one_pass(groups, fixation_validation=True)
        self.assertEqual(report['gazeCoverage'], 'none')
        self.assertTrue(all(c['checked'] == 2 and not c['fixationStable']
                            for c in report['targetChecks']))


if __name__ == '__main__':
    unittest.main()
