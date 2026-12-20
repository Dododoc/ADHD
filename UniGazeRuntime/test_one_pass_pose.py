"""Synthetic camera-coordinate checks. No camera or model weights required."""
import unittest
from unittest.mock import patch

import numpy as np

from one_pass_calibration import RayScreenMap, fit_one_pass


def observation(target, origin):
    x, y = target
    ox, oy, z = origin
    # A stationary display on the virtual z=0 plane of this synthetic camera.
    dx, dy = (ox - 450*x)/z, (oy - 250*y)/z
    yaw = np.arctan(dx)
    return [np.arctan(dy*np.cos(yaw)), yaw, ox/z, oy/z, 1/z]


def scene(moving=True):
    groups = []
    for row in range(3):
        for col in range(3):
            target = [.35*(col-1), .30*(row-1)]
            records = []
            for dx in (-30, 26, -25, 32, -22, 31, -28, 29, -20):
                origin = (dx, dx*.65, 600+dx) if moving else (0., 0., 600.)
                records.append((observation(target, origin), target, [.30, .30]))
            groups.append(records)
    return groups


class OnePassPose(unittest.TestCase):
    def test_separate_camera_angles_are_used_for_ray_fitting_and_live_projection(self):
        def extended(f):
            # The original face crop is centered differently than the physical camera.
            return [f[0]+.12+f[2], f[1]-.06-f[3], *f[2:5], *f[:2]]
        groups = [[(extended(f), target, ear) for f, target, ear in group] for group in scene()]
        mapping, _, meta = fit_one_pass(groups, allow_legacy_ray=False)
        self.assertEqual((meta['mappingMethod'], meta['holdoutHits']), ('camera-plane-ray-affine',27))
        self.assertTrue(mapping.one_pass_complete)
        target = [-.12,.18]
        live = extended(observation(target, (20,-6,575)))
        np.testing.assert_allclose(mapping.predict(live), target, atol=.01)
        self.assertTrue(mapping.allows(live, target))
        self.assertIsNone(mapping.predict(live[:5]))
        self.assertFalse(mapping.allows(live[:5], target))

    def test_original_angle_route_accepts_both_widths_and_missing_second_pose(self):
        groups = [[(f+[.8,-.5], target, ear) for f, target, ear in group] for group in scene(False)]
        for group in groups:
            f, t, e = group[1]
            group[1] = f[:5], t, e
        mapping, _, meta = fit_one_pass(groups, allow_legacy_ray=False)
        self.assertEqual((meta['mappingMethod'], meta['holdoutHits']), ('angle-affine',27))
        self.assertTrue(mapping.one_pass_complete)
        target = [-.16,.21]
        live = observation(target, (0,0,600))
        np.testing.assert_allclose(mapping.predict(live), target, atol=.01)
        np.testing.assert_allclose(mapping.predict(live+[-.7,.4]), mapping.predict(live))

    def test_real_visitor_without_any_secondary_pose_never_uses_legacy_crop_as_a_ray(self):
        _, _, meta = fit_one_pass(scene(), allow_legacy_ray=False)
        self.assertEqual(meta['mappingMethod'], 'angle-affine')
        self.assertEqual(meta['gazeCoverage'], 'none')

    def test_extended_ray_cannot_validate_missing_pose_in_later_frames(self):
        groups = scene()
        for group in groups:
            for i in range(6):
                f,t,ear = group[i]
                group[i] = f+f[:2],t,ear
        mapping, _, meta = fit_one_pass(groups, allow_legacy_ray=False)
        self.assertIsNone(mapping)
        self.assertEqual(meta['mappingMethod'], 'camera-plane-ray-affine')
        self.assertEqual((meta['holdoutHits'],meta['holdoutTotal']), (0,27))
        self.assertTrue(all(c['checked']==0 for c in meta['targetChecks']))

    def test_geometric_fit_recovers_moving_viewer_at_unseen_positions(self):
        groups = scene()
        mapping, _, meta = fit_one_pass(groups)
        self.assertIsInstance(mapping, RayScreenMap)
        self.assertEqual(meta['gazeCoverage'], 'full')
        self.assertEqual(meta['mappingMethod'], 'camera-plane-ray-affine')
        self.assertEqual(meta['holdoutHits'], 27)
        for stats in meta['targetChecks']:
            self.assertEqual((stats['accepted'], stats['trainingOpen'], stats['checked'], stats['hits']),
                             (9, 6, 3, 3))
        for target in ([.17,-.11],[-.12,.18]):
            for origin in ((20, -6, 575), (-27, 11, 628)):
                np.testing.assert_allclose(mapping.predict(observation(target, origin)), target, atol=.01)
        with patch('one_pass_calibration._try_ray_map', return_value=None):
            _, _, baseline = fit_one_pass(groups)
        self.assertLess(baseline['holdoutHits'], meta['holdoutHits'])

    def test_reject_unseen_pose_without_a_position(self):
        mapping, _, _ = fit_one_pass(scene())
        for origin in ((300, 0, 600), (0, 0, 250), (0, 310, 600)):
            f = observation([0, 0], origin)
            self.assertIsNone(mapping.predict(f))
            self.assertFalse(mapping.allows(f, [0, 0]))
        self.assertIsNone(mapping.predict([0,.1,0,0,0]))

    def test_temporal_holdout_not_used_to_fit_or_choose(self):
        groups = scene()
        for group in groups:
            for index in range(6, 9):
                f, target, ear = group[index]
                group[index] = observation([target[0]+.13,target[1]], (6, 4, 606)), target, ear
        mapping, _, meta = fit_one_pass(groups)
        self.assertIsNone(mapping)
        self.assertEqual(meta['holdoutHits'], 0)
        self.assertEqual(meta['fitIssue'], 'heldout')
        self.assertEqual(meta['mappingMethod'], 'camera-plane-ray-affine')
        self.assertGreater(min(c['medianDx'] for c in meta['targetChecks']), .10)

    def test_local_ray_map_checks_both_measured_region_and_pose(self):
        groups = scene()
        for i in range(6, 9):
            f, target, ear = groups[8][i]
            groups[8][i] = observation([.31,.12], (10, 8, 605)), target, ear
        mapping, _, meta = fit_one_pass(groups)
        self.assertEqual(meta['gazeCoverage'], 'local')
        self.assertEqual(meta['supportCells'], 3)
        self.assertEqual(meta['mappingMethod'], 'camera-plane-ray-affine')
        self.assertIsNone(mapping.predict(observation([.25,.20], (5,0,600))))
        self.assertIsNone(mapping.predict(observation([-.16,-.10], (310,0,600))))
        np.testing.assert_allclose(mapping.predict(observation([-.16,-.1], (14, 3, 610))),
                                   [-.16,-.1], atol=.01)

    def test_good_static_angles_keep_the_original_model(self):
        _, _, meta = fit_one_pass(scene(False))
        self.assertEqual(meta['mappingMethod'], 'angle-affine')
        self.assertEqual(meta['gazeCoverage'], 'full')

    def test_head_motion_alone_with_degenerate_angles_rejects(self):
        groups = scene()
        for group in groups:
            for f, target, _ in group:
                f[:2] = [0., 0.]
                f[2:4] = target
        mapping, _, meta = fit_one_pass(groups)
        self.assertIsNone(mapping)
        self.assertEqual(meta['fitIssue'], 'inseparable-angles')
        self.assertTrue(all(c['checked']==0 and c['trainingOpen']==6 for c in meta['targetChecks']))

    def test_closed_holdout_counts_as_a_miss_and_has_no_coordinate(self):
        groups = scene()
        for group in groups:
            for i in range(6, 9):
                f,t,_ = group[i]
                group[i] = f,t,[.09,.09]
        mapping, _, meta = fit_one_pass(groups)
        self.assertIsNone(mapping)
        self.assertEqual((meta['holdoutHits'],meta['holdoutTotal']), (0,27))
        self.assertTrue(all(c['checked']==0 and c['medianDx']==0 for c in meta['targetChecks']))

    def test_empty_session_reports_each_target(self):
        mapping, _, meta = fit_one_pass([[] for _ in range(9)])
        self.assertIsNone(mapping)
        self.assertEqual(meta['fitIssue'], 'insufficient-open-targets')
        self.assertEqual(len(meta['targetChecks']), 9)
        self.assertTrue(all(dict(accepted=0,trainingOpen=0,heldOut=0,checked=0,hits=0,
                                 medianDx=0.,medianDy=0.)==c for c in meta['targetChecks']))


if __name__ == '__main__':
    unittest.main()
