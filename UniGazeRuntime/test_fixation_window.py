"""Ordered synthetic replays. Counts match a visit; the visitor's angles are unknown."""
import unittest

import numpy as np

from one_pass_calibration import _window_before_terminal_outlier, fit_one_pass


REOPEN = [.20, .20]
BRIGHT_VISIT_COUNTS = [12, 12, 13, 13, 11, 12, 13, 13, 13]


def replay():
    groups = []
    for index, count in enumerate(BRIGHT_VISIT_COUNTS):
        row, col = divmod(index, 3)
        label = [.18 + .32 * (col if row != 1 else 2 - col), .18 + .32 * row]
        observations = []
        for frame in range(count):
            jitter = np.sin(frame) * .002
            pitch, yaw = (np.array(label) - .5) * .75
            observations.append(([pitch + jitter, yaw - jitter, 0., 0., 1.], label, [.3, .3]))
        groups.append(observations)
    return groups


def early_count(group):
    return len(group) - max(3, len(group) // 3)


def inject_last_training_jump(groups, index):
    group = groups[index]
    group[early_count(group) - 1][0][0] += .13


class FixationWindow(unittest.TestCase):
    def test_recovers_contiguous_fixation_with_one_late_training_jump(self):
        groups = replay()
        for index in (4, 7):
            inject_last_training_jump(groups, index)
        _, _, old = fit_one_pass(groups, fixation_validation=True)
        _, _, new = fit_one_pass(groups, fixation_validation=True, fixation_window_fallback=True)
        self.assertTrue(all(old['targetChecks'][i]['trainingUsed'] == 0 for i in (4, 7)))
        recovered = [i for i, check in enumerate(new['targetChecks']) if check['trainingWindowRecovered']]
        self.assertEqual(recovered, [4, 7])
        self.assertEqual(new['gazeCoverage'], 'full')
        for index, check in enumerate(new['targetChecks']):
            self.assertEqual(check['heldOut'], old['targetChecks'][index]['heldOut'])
            self.assertEqual(check['insideTolerance'], check['heldOut'])
            self.assertEqual(check['trainingUsed'], early_count(groups[index]) - (index in recovered))

    def test_real_gaze_shift_in_holdout_is_never_hidden_or_retrained(self):
        groups = replay()
        inject_last_training_jump(groups, 4)
        group = groups[4]
        for features, _, _ in group[early_count(group):]:
            features[0] += .13
        _, _, report = fit_one_pass(groups, fixation_validation=True, fixation_window_fallback=True)
        result = report['targetChecks'][4]
        self.assertTrue(result['trainingWindowRecovered'])
        self.assertEqual((result['insideTolerance'], result['hits'], result['tailMisses']), (0, 0, 3))
        self.assertFalse(result['fixationStable'])
        self.assertNotEqual(report['gazeCoverage'], 'full')

    def test_in_box_holdouts_logged_for_target_that_cannot_train(self):
        groups = replay()
        group = groups[4]
        for i, (features, _, _) in enumerate(group[:early_count(group)]):
            features[0] += .14 if i % 2 else -.14
        _, _, report = fit_one_pass(groups, fixation_validation=True, fixation_window_fallback=True)
        check = report['targetChecks'][4]
        self.assertEqual((check['trainingUsed'], check['hits']), (0, 0))
        self.assertEqual((check['insideTolerance'], check['checked']), (3, 3))
        self.assertNotEqual(report['gazeCoverage'], 'full')

    def test_window_is_invariant_to_target_labels(self):
        groups = replay()
        inject_last_training_jump(groups, 1)
        training = groups[1][:early_count(groups[1])]
        other = [(features, [99.0 - i, -35.0], ears) for i, (features, _, ears) in enumerate(training)]
        self.assertEqual(_window_before_terminal_outlier(training, REOPEN),
                         _window_before_terminal_outlier(other, REOPEN))
        self.assertEqual(len(_window_before_terminal_outlier(other, REOPEN)), len(training) - 1)

    def test_window_cannot_join_a_blink_or_a_missing_observation(self):
        groups = replay()
        inject_last_training_jump(groups, 1)
        training = groups[1][:early_count(groups[1])]
        self.assertEqual(_window_before_terminal_outlier(training, REOPEN, [12,13,14,15,18,19,20,21]), [])
        training[4][2][0] = .05
        self.assertEqual(_window_before_terminal_outlier(training, REOPEN), [])

    def test_competing_fixations_or_drift_rejected(self):
        # Enough observations at one direction to meet two-thirds dominance,
        # plus a separate two-observation plateau and one final jump.
        for directions in ([.15,.15,0.,0.,0.,0.,0.,0.,.15],
                           [-.024,-.016,-.008,0.,.008,.016,.024,.15]):
            training = [([value, 0.], [.5, .5], [.3, .3]) for value in directions]
            self.assertEqual(_window_before_terminal_outlier(training, REOPEN), [])

    def test_sparse_observations_or_disabled_mode_do_not_change_acceptance(self):
        groups = [group[:4] for group in replay()]
        _, _, sparse = fit_one_pass(groups, fixation_validation=True, fixation_window_fallback=True)
        self.assertEqual(sparse['fitIssue'], 'insufficient-sampled-targets')
        self.assertTrue(all(c['insideTolerance'] == 0 for c in sparse['targetChecks']))
        groups = replay()
        inject_last_training_jump(groups, 2)
        _, _, original = fit_one_pass(groups)
        _, _, original_with_flag = fit_one_pass(groups, fixation_window_fallback=True)
        self.assertEqual(original, original_with_flag)


if __name__ == '__main__':
    unittest.main()
