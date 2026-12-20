"""Calibration protocol regressions. Uses synthetic measurements and no camera."""
import unittest
import json
from types import SimpleNamespace
from unittest.mock import patch

import numpy as np

from personal_eye_gate import PersonalEyeGate
from unigaze_adapter import AngleScreenMap
from unity_worker import UnityGazeWorker


class CalibrationProtocol(unittest.TestCase):
    def setUp(self):
        self.worker = UnityGazeWorker()
        self.model = SimpleNamespace()
        self.worker.model = self.model
        def reset_model(geometry, exhibition_pose):
            self.assertEqual(geometry, 'legacy-crop')
            self.assertTrue(exhibition_pose)
            self.model.eye_gate = PersonalEyeGate()
        self.model.reset = reset_model
        self.worker.reset_calibration()

    @staticmethod
    def labels(open_value=.18, closed_value=.07):
        return [
            {'label': label, 'ear': [v, v]}
            for label, v in [('open-center', open_value + .01),
                             ('open-down', open_value), ('closed', closed_value)]
            for _ in range(18)
        ]

    def test_labeled_eyes_reset_per_visitor(self):
        self.worker.dispatch({'op': 'fit-eyes', 'eyes': self.labels()})
        self.assertTrue(self.model.eye_gate.evaluate([.17, .17]))
        self.assertFalse(self.model.eye_gate.evaluate([.07, .07]))
        self.worker.dispatch({'op': 'reset'})
        self.assertIsNone(self.model.eye_gate.profile)
        self.assertFalse(self.worker.uses_labeled_eyes)
        with self.assertRaises(ValueError):
            self.worker.dispatch({'op': 'fit-eyes', 'eyes': self.labels(.16, .16)})

    def test_rejected_eyes_available_only_as_measurements(self):
        self.model.infer = lambda _: dict(valid=False, reason='eyes-closed',
                                          diagnostics={'ear': [.09, .10]})
        with patch('unity_worker.decode_jpeg', return_value=None):
            reply = self.worker.process_frame({'id': 3, 'jpeg': 'AA=='})
        self.assertTrue(reply['hasEyes'])
        self.assertFalse(reply['valid'])
        self.assertEqual(reply['leftEar'], .09)
        self.assertNotIn('x', reply)

    def test_fit_excludes_stale_ids_and_uses_median(self):
        self.worker.dispatch({'op': 'fit-eyes', 'eyes': self.labels()})
        ids = []
        for i in range(9):
            x, y = .35 * (i % 3 - 1), .30 * (i // 3 - 1)
            for j in range(9):
                fid = 9 * i + j
                features = [x if j < 7 else 20., y, 0., 0., 1.]
                self.worker.calibration_frames[fid] = (i, features, [x, y])
                if j < 8:
                    ids.append(fid)
        with self.assertRaises(ValueError):
            self.worker.dispatch({'op': 'fit', 'acceptedFrameIds': ids[:9]})
        self.assertFalse(self.model.screen.frozen)
        self.worker.dispatch({'op': 'fit', 'acceptedFrameIds': ids})
        self.assertIsInstance(self.model.screen, AngleScreenMap)
        self.assertEqual(len(self.model.screen.samples[1]), 8)
        np.testing.assert_allclose(self.model.screen.predict([.35, -.30, 0., 0., 1.]),
                                   [.35, -.30], atol=.02)
        self.assertFalse(self.worker.calibration_frames)

    def natural_frames(self, ear=.18):
        ids = []
        with patch('unity_worker.decode_jpeg', return_value=None):
            for point in range(9):
                target = [.35 * (point % 3 - 1), .30 * (point // 3 - 1)]
                for j in range(11):
                    frame_id = point * 11 + j
                    measured = ear if j != 1 else .151  # A partial blink during training.
                    features = [*target, 0., 0., 1.] if j != 10 else [10., 10., 0., 0., 1.]
                    def infer(_, *, natural_eye_calibration):
                        self.assertTrue(natural_eye_calibration)
                        return dict(valid=False, reason='eyes-closed', raw=None,
                                    calibrationFeatures=features, diagnostics={'ear': [measured, measured]})
                    self.model.infer = infer
                    reply = self.worker.process_frame(dict(id=frame_id, point=point, target=target,
                                                           naturalEyeCalibration=True, jpeg='AA=='))
                    self.assertTrue(reply['calibrationCandidate'])
                    self.assertFalse(reply['valid'])
                    self.assertNotIn('x', reply)
                    if j != 10:   # Unity dropped the last observation due to capture age.
                        ids.append(frame_id)
        return ids

    def test_narrow_eyes_natural_holdout_and_reset(self):
        ids = self.natural_frames()
        with self.assertRaises(ValueError):
            self.worker.dispatch({'op': 'fit', 'acceptedFrameIds': ids + ids[-1:]})
        metrics = self.worker.dispatch({'op': 'fit', 'acceptedFrameIds': ids})
        self.assertEqual(metrics, {'holdoutHits': 27, 'holdoutTotal': 27})
        self.assertEqual(len(self.model.screen.samples[0]), 6)
        self.assertTrue(self.model.eye_gate.evaluate([.18, .18]))
        self.assertFalse(self.model.eye_gate.evaluate([.14, .18]))
        self.assertFalse(self.model.eye_gate.evaluate([.154, .18]))
        self.assertTrue(self.model.eye_gate.evaluate([.18, .18]))
        self.worker.dispatch({'op': 'reset'})
        self.assertIsNone(self.model.eye_gate.profile)
        self.assertFalse(any(self.worker.natural_counts))

    def test_unreliable_natural_eye_profile_fails_closed(self):
        ids = self.natural_frames(.156)
        with self.assertRaisesRegex(ValueError, 'Unreliable open-eye'):
            self.worker.dispatch({'op': 'fit', 'acceptedFrameIds': ids})
        self.assertFalse(self.model.screen.frozen)
        self.assertIsNone(self.model.eye_gate.profile)

    def test_isolated_variable_lids_do_not_discard_nine_good_fixations(self):
        ids = self.natural_frames(.24)
        for j, frame_id in enumerate(ids[20:27]):
            p, f, target, _ = self.worker.calibration_frames[frame_id]
            self.worker.calibration_frames[frame_id] = (p, f, target, [.22 + j*.022]*2)
        self.worker.dispatch({'op': 'fit', 'acceptedFrameIds': ids})
        self.assertEqual(self.model.eye_gate.profile['stableTargets'], 8)
        self.assertTrue(self.model.screen.frozen)

    def test_variable_lids_can_use_existing_fixed_gate_when_holdout_passes(self):
        ids = self.natural_frames(.24)
        for p in range(9):
            for j, frame_id in enumerate(ids[10*p:10*p + 7]):
                _, f, target, _ = self.worker.calibration_frames[frame_id]
                self.worker.calibration_frames[frame_id] = (p, f, target, [.22 + j*.022]*2)
        metrics = self.worker.dispatch({'op': 'fit', 'acceptedFrameIds': ids})
        self.assertEqual(metrics['holdoutHits'], 27)
        self.assertIsNone(self.model.eye_gate.profile)

    def test_worker_rechecks_only_drifting_target_and_preserves_other_points(self):
        ids = self.natural_frames()
        good = self.worker.calibration_frames[ids[20]]
        for frame_id in ids[27:30]:
            p, _, target, ear = self.worker.calibration_frames[frame_id]
            self.worker.calibration_frames[frame_id] = p, [.20,.20,0,0,1], target, ear
        def fit(ids):
            return self.worker.reply(json.dumps({'id': 201, 'op': 'fit', 'acceptedFrameIds': ids}))[0]
        result = fit(ids)
        self.assertTrue(result['ok'])
        self.assertFalse(result['calibrated'])
        self.assertEqual(result['retryPoints'], [2])
        replacement = list(range(211, 221))
        for frame_id in replacement:
            self.worker.calibration_frames[frame_id] = good
        self.assertTrue(fit(ids[:20] + ids[30:] + replacement)['calibrated'])

    def test_repeatable_angle_curvature_checked_on_unseen_samples(self):
        from screen_curvature import CurvedScreenMap
        ids = self.natural_frames()
        for frame_id in ids:
            p, _, target, ear = self.worker.calibration_frames[frame_id]
            x,y = target
            self.worker.calibration_frames[frame_id] = p, [y, x+.80*y*y,0,0,1], target, ear
        result = self.worker.dispatch({'op': 'fit', 'acceptedFrameIds': ids})
        self.assertEqual(result['holdoutHits'], 27)
        self.assertIsInstance(self.model.screen, CurvedScreenMap)
        x,y = .15,-.17
        np.testing.assert_allclose(self.model.screen.predict([y, x+.80*y*y,0,0,1]), [x,y], atol=.025)

    def test_holdout_drift_fails_before_activation(self):
        ids = self.natural_frames()
        for i in ids[7:10]:
            point, _, target, ears = self.worker.calibration_frames[i]
            self.worker.calibration_frames[i] = point, [.2, .2, 0., 0., 1.], target, ears
        with self.assertRaisesRegex(ValueError, 'screen target 1'):
            self.worker.dispatch({'op': 'fit', 'acceptedFrameIds': ids})
        self.assertFalse(self.model.screen.frozen)
        self.assertIsNone(self.model.eye_gate.profile)

    def test_no_camera_training_override_in_tracking_or_pose_failure(self):
        with self.assertRaisesRegex(ValueError, 'limited to'):
            self.worker.process_frame(dict(id=1, point=-1, naturalEyeCalibration=True, jpeg='AA=='))
        self.model.infer = lambda _, **kw: dict(valid=False, reason='invalid-pose',
                                                diagnostics={'ear': [.18, .18]})
        with patch('unity_worker.decode_jpeg', return_value=None):
            response = self.worker.process_frame(dict(id=1, point=0, naturalEyeCalibration=True,
                                                      target=[0, 0], jpeg='AA=='))
        self.assertFalse(response['calibrationCandidate'])
        self.assertFalse(response['valid'])
        self.assertEqual(response['count'], 0)

    def test_one_pass_uses_same_exhibition_pose_for_fit_and_live_support(self):
        ordinary = [.03, .12, .01, .02, 1/600]
        exhibition = [.03, .12, .02, -.01, 1/620, .04, .13]
        self.model.infer = lambda _, **kw: dict(valid=True, reason='ok', diagnostics={'ear':[.3,.3]},
                                                raw=[.1,.1], features=ordinary, calibrationFeatures=ordinary,
                                                exhibitionFeatures=exhibition)
        with patch('unity_worker.decode_jpeg', return_value=None):
            sample = self.worker.process_frame(dict(id=1, point=0, naturalEyeCalibration=True,
                                                    target=[0,0], jpeg='AA=='))
            self.assertTrue(sample['calibrationCandidate'])
            self.assertEqual(self.worker.natural_groups(dict(acceptedFrameIds=[1]))[0][0][0], exhibition)
            self.worker.one_pass_complete = True
            self.model.screen = SimpleNamespace(frozen=True, allows=lambda f, xy: f == exhibition)
            self.assertTrue(self.worker.process_frame(dict(id=2,jpeg='AA=='))['valid'])

    def short_pass(self, skip=()):
        ids = self.natural_frames()
        keep = [frame_id for i, frame_id in enumerate(ids) if i % 10 < 6 and i//10 not in skip]
        return self.worker.reply(json.dumps({'id': 771, 'op': 'fit', 'onePass': True,
                                             'acceptedFrameIds': keep}))[0]

    def test_one_pass_original_six_samples_has_independent_holdout(self):
        result = self.short_pass()
        self.assertTrue(result['calibrated'])
        self.assertEqual(result['gazeCoverage'], 'full')
        self.assertEqual(result['holdoutTotal'], 18)
        self.assertTrue(self.model.eye_gate.evaluate([.18,.18]))
        self.assertFalse(self.model.eye_gate.evaluate([.11,.12]))

    def test_one_pass_missing_corner_limits_real_output_to_valid_cells(self):
        result = self.short_pass(skip=(8,))
        self.assertTrue(result['calibrated'])
        self.assertEqual(result['gazeCoverage'], 'local')
        self.assertEqual(result['supportCells'], 3)
        self.assertEqual(result['validatedPoints'], 8)
        with patch('unity_worker.decode_jpeg', return_value=None):
            for x, y, allowed in [(-.16,-.1,True), (.15,.13,False), (-.45,.05,False)]:
                self.model.infer = lambda _: dict(valid=True, reason='ok', diagnostics={}, features=[x,y,0,0,1],
                    raw=self.model.screen.predict([x,y,0,0,1]),
                    candidate={'valid': True, 'raw': [.2, .3]})
                observation = self.worker.process_frame(dict(id=872, jpeg='AA=='))
                self.assertEqual(observation['valid'], allowed)
                self.assertEqual('x' in observation, allowed)
                if not allowed:
                    self.assertEqual(observation['reason'], 'outside-validated-region')
            # A plausible legacy raw/candidate cannot bypass the final condition.
            self.model.infer = lambda _: dict(valid=True, reason='ok', diagnostics={},
                raw=[-.15,-.1], features=[.15,.13,0,0,1], candidate={'valid':True,'raw':[-.15,-.1]})
            r = self.worker.process_frame(dict(id=873, jpeg='AA=='))
            self.assertFalse(r['valid'])
            self.assertNotIn('x', r)

    def test_one_pass_snake_at_original_targets_and_missing_middle_row(self):
        for missing_middle in (False, True):
            self.worker.reset_calibration()
            ids = self.natural_frames(.24)
            keep = []
            for i, frame_id in enumerate(ids):
                p, _, _, ear = self.worker.calibration_frames[frame_id]
                y = (-.30, 0., .30)[p//3]
                x = (-.35, 0., .35)[(2-p%3) if p//3 == 1 else p%3]
                self.worker.calibration_frames[frame_id] = p, [y,-x,0,0,1], [x,y], ear
                if i%10 < 6 and (not missing_middle or p//3 != 1):
                    keep.append(frame_id)
            result = self.worker.reply(json.dumps(dict(id=881,op='fit',onePass=True,
                                                       acceptedFrameIds=keep)))[0]
            self.assertEqual(result['gazeCoverage'], 'none' if missing_middle else 'full')
            self.assertEqual(result['calibrated'], not missing_middle)

    def test_one_pass_ambiguous_or_unseen_sends_no_guessed_gaze(self):
        for empty in (True, False):
            self.worker.reset_calibration()
            accepted = [] if empty else self.natural_frames()
            if not empty:
                for k in accepted:
                    p, _, target, ear = self.worker.calibration_frames[k]
                    self.worker.calibration_frames[k] = p, [0,0,0,0,1], target, ear
            result = self.worker.reply(json.dumps({'id': 991, 'op': 'fit', 'onePass': True,
                                                   'acceptedFrameIds': accepted}))[0]
            self.assertTrue(result['ok'])
            self.assertFalse(result['calibrated'])
            self.assertEqual(result['reason'], 'no-validated-map')
            self.model.infer = lambda _: dict(valid=True, reason='ok', diagnostics={},
                                  raw=[.1,.2], candidate={'valid':True,'raw':[.1,.2]})
            with patch('unity_worker.decode_jpeg', return_value=None):
                r = self.worker.process_frame({'id': 999, 'jpeg':'AA=='})
            self.assertFalse(r['valid'])
            self.assertNotIn('x', r)

    def test_one_pass_excludes_confused_neighbor_region(self):
        ids = self.natural_frames()
        for frame_id in ids[84:86]:
            p, _, target, ear = self.worker.calibration_frames[frame_id]
            self.worker.calibration_frames[frame_id] = p, [-.17, -.17, 0,0,1], target, ear
        keep = [frame_id for i,frame_id in enumerate(ids) if i % 10 < 6]
        result = self.worker.dispatch({'op':'fit', 'onePass':True, 'acceptedFrameIds':keep})
        self.assertEqual(result['gazeCoverage'], 'local')
        self.assertIsNone(self.model.screen.predict([-.17, -.17, 0,0,1]))
        self.assertIsNone(self.model.screen.predict([.17, .17, 0,0,1]))
        self.assertIsNotNone(self.model.screen.predict([.17, -.17, 0,0,1]))

    def test_shadow_candidate_cannot_revive_closed_eyes_under_active_profile(self):
        self.worker.dispatch({'op': 'fit', 'acceptedFrameIds': self.natural_frames()})
        self.model.infer = lambda _: dict(valid=False, reason='eyes-closed', diagnostics={'ear': [.10,.11]},
                                           candidate={'valid': True, 'raw': [.2,.3]})
        with patch('unity_worker.decode_jpeg', return_value=None):
            reply = self.worker.process_frame(dict(id=201, jpeg='AA=='))
        self.assertFalse(reply['valid'])
        self.assertNotIn('x', reply)


if __name__ == '__main__':
    unittest.main()
