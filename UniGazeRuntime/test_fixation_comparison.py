"""The paired editor experiment must never supply the visitor's screen coordinates."""
import unittest
from types import SimpleNamespace
from unittest.mock import patch

from test_fixation_validation import measurements
from one_pass_calibration import fit_one_pass
from unigaze_adapter import AngleScreenMap
from unity_worker import UnityGazeWorker


class ComparisonIsolation(unittest.TestCase):
    def make_visit(self, count):
        groups = measurements(count)
        worker = UnityGazeWorker()
        worker.model = SimpleNamespace(screen=AngleScreenMap())
        worker.uses_labeled_eyes = worker.one_pass_complete = False
        worker.capture_counts = [{} for _ in groups]
        worker.recent_point_ids = [[] for _ in groups]
        worker.calibration_frames = {
            10 + i * 100 + j: (i, *row)
            for i, group in enumerate(groups) for j, row in enumerate(group)
        }
        request = dict(op='fit', onePass=True, fixationValidation=True,
                       acceptedFrameIds=list(worker.calibration_frames), compareFixations=True)
        return worker, request

    def test_even_a_perfect_candidate_cannot_activate_an_unqualified_map(self):
        worker, request = self.make_visit(3)
        previous_map = worker.model.screen

        def run(groups, **options):
            if options.get('fixation_window_fallback'):
                self.assertEqual(options['observation_ids'][0], [10, 11, 12])
                self.assertEqual(len(groups[0]), 3)
                return fit_one_pass(measurements(12), fixation_validation=True)
            return fit_one_pass(groups, **options)

        with patch('one_pass_calibration.fit_one_pass', side_effect=run):
            metrics = worker.dispatch(request)
        self.assertEqual(metrics['gazeCoverage'], 'none')
        self.assertEqual(metrics['fixationComparison']['candidate']['coverage'], 'full')
        self.assertIs(worker.model.screen, previous_map)
        self.assertFalse(worker.model.screen.frozen)

    def test_comparison_failure_does_not_discard_a_valid_map(self):
        worker, request = self.make_visit(12)
        with patch('unity_worker.fixation_comparison', side_effect=ValueError('diagnostic failure')):
            metrics = worker.dispatch(request)
        self.assertEqual(metrics['gazeCoverage'], 'full')
        self.assertTrue(worker.model.screen.frozen)
        self.assertEqual(metrics['fixationComparisonError'], 'ValueError')

    def test_regular_sessions_do_not_run_a_second_fit(self):
        for enabled, enhanced in ((False, True), (True, False)):
            with self.subTest(enabled=enabled, enhanced=enhanced):
                worker, request = self.make_visit(12)
                request.update(compareFixations=enabled, fixationValidation=enhanced)
                with patch('unity_worker.fixation_comparison') as compare:
                    metrics = worker.dispatch(request)
                compare.assert_not_called()
                self.assertNotIn('fixationComparison', metrics)
