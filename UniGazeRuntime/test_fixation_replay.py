"""Replay regression tests. No camera, production session, or real user samples."""
import json
from pathlib import Path
from tempfile import TemporaryDirectory
from types import SimpleNamespace
import unittest
from unittest.mock import patch

from fixation_replay import compare, replay, robust_indices, save_visit
from test_fixation_validation import measurements
from unity_worker import UnityGazeWorker


def visit(root, groups, compare_flag=True):
    worker = UnityGazeWorker(root)
    adapter = SimpleNamespace(reset=lambda **kw: None)
    worker.model = adapter
    worker.reset_calibration()
    ids = []
    with patch('unity_worker.decode_jpeg', return_value=None), patch('unity_worker.time.monotonic') as clock:
        for p, group in enumerate(groups):
            for f, label, ear in group:
                i = len(ids)+1
                ids.append(i)
                clock.return_value = 100 + i*.09
                adapter.infer = lambda *a, **kw: dict(valid=True, reason='ok', calibrationFeatures=f,
                    exhibitionFeatures=f, diagnostics=dict(ear=ear, eyeMedianLuma=[24, 25], faceCount=1))
                worker.dispatch(dict(op='frame', jpeg='YWJj', id=i, point=p, target=label,
                                     naturalEyeCalibration=True))
    live = worker.dispatch(dict(op='fit', acceptedFrameIds=ids, compareFixations=compare_flag,
                                onePass=True, fixationValidation=True))
    return worker, live


class ReplayTests(unittest.TestCase):
    def test_replay_same_live_and_same_holdout(self):
        with TemporaryDirectory() as temp:
            root = Path(temp)
            worker, live = visit(root, measurements(12))
            self.assertEqual(live['gazeCoverage'], 'full')
            self.assertFalse(list(root.iterdir()))
            folder = save_visit(root, *worker.pending_replay)
            src = folder/'samples.json'
            self.assertNotIn('jpeg', src.read_text())
            self.assertNotIn('YWJj', src.read_text())
            self.assertEqual(json.loads(src.read_text())['frames'][0]['eyeMedianLuma'], [24, 25])
            report = json.loads((folder/'comparison.json').read_text())
            self.assertTrue(report['liveMatch'])
            self.assertEqual(len(report['paired']['ABC']['ids']), 36)
            for m in report['methods'].values():
                self.assertEqual(m['gazeCoverage'], 'full')
                self.assertEqual(m['targets'][0]['holdoutIds'], [9,10,11,12])
                self.assertEqual(m['targets'][0]['keptIds'], list(range(1,9)))
            self.assertEqual(report, replay(src))
            self.assertTrue((folder/'summary.md').exists())

    def test_recovered_training_does_not_change_live_map(self):
        with TemporaryDirectory() as temp:
            groups = measurements(12)
            for g in groups:
                g[6][0][1] += .25  # isolated spike just before training ends
            worker, live = visit(Path(temp), groups)
            self.assertEqual(live['fitIssue'], 'insufficient-settled-targets')
            folder = save_visit(Path(temp), *worker.pending_replay)
            report = replay(folder/'samples.json')
            self.assertTrue(report['liveMatch'])
            self.assertIsNone(report['methods']['A']['error'])
            self.assertEqual(report['paired']['AB']['ids'], [])
            self.assertEqual(len(report['paired']['BC']['ids']), 36)
            for k in 'BC':
                self.assertEqual(report['methods'][k]['validatedPoints'], 9)
                self.assertEqual(report['methods'][k]['targets'][0]['keptIds'], [1,2,3,4,5,6,8])
            self.assertFalse(worker.model.screen.frozen)

    def test_holdout_never_trains_and_bad_center_is_not_activated(self):
        with TemporaryDirectory() as temp:
            worker, _ = visit(Path(temp), measurements(12))
            folder = save_visit(Path(temp), *worker.pending_replay)
            data = json.loads((folder/'samples.json').read_text())
            for row in data['groups'][4][-4:]:
                row[0][1] += .145
            report = compare(data)
            self.assertFalse(report['liveMatch'])
            for m in report['methods'].values():
                self.assertEqual(m['targets'][4]['reason'], 'holdout')
                self.assertEqual(m['trainUsed'], 72)
                self.assertEqual(m['supportCells'], 0)
                self.assertEqual(m['validatedPoints'], 8)

    def test_time_and_direction_guards(self):
        def indices(values, variant=True, gap=False, blink=False):
            rows = [([v, 0.], [.1,.1] if blink and i == 3 else [.3,.3]) for i,v in enumerate(values)]
            times = [i*.1 + (.4 if gap and i >= 4 else 0) for i in range(8)]
            return robust_indices(rows, [.2,.2], list(range(8)), times, variant)
        self.assertEqual(indices([0]*8, gap=True)[1], 'fragmented')
        self.assertEqual(indices([0]*8, blink=True)[1], 'fragmented')
        self.assertEqual(indices([0]*4+[.045]*4)[1], 'drift')
        self.assertEqual(indices([.15]*2+[0]*6)[1], 'competing')
        self.assertEqual(indices([.15]*2+[0]*6, False)[0], list(range(2,8)))

    def test_no_save_outside_editor_comparison(self):
        with TemporaryDirectory() as temp:
            for root, flag in ((None, True), (Path(temp), False)):
                worker, _ = visit(root, measurements(9), flag)
                self.assertIsNone(worker.pending_replay)
                self.assertFalse(worker.replay_frames)
            self.assertFalse(list(Path(temp).iterdir()))

    def test_empty_still_reports_and_duplicate_ids_fail(self):
        with TemporaryDirectory() as temp:
            worker, _ = visit(Path(temp), measurements(0))
            folder = save_visit(Path(temp), *worker.pending_replay)
            src = folder/'samples.json'
            for r in replay(src)['methods'].values():
                self.assertEqual(r['fitIssue'], 'insufficient-sampled-targets')
                self.assertIsNone(r['error'])
            data = json.loads(src.read_text())
            data['ids'][0] = [42,42]
            data['groups'][0] = measurements(2)[0]
            with self.assertRaises(ValueError):
                compare(data)


if __name__ == '__main__':
    unittest.main()
