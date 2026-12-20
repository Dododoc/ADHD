"""Smoke test of the Unity NDJSON transport, real models, and a public face fixture."""

import base64
import json
from pathlib import Path
import subprocess
import sys
import unittest

import cv2
import numpy as np


ROOT = Path(__file__).resolve().parent


class UnityWorkerSmoke(unittest.TestCase):
    @unittest.skipUnless((ROOT / 'web/public/upstream-test-face.jpg').is_file(),
                         'Optional public face fixture is not distributed; run verify_runtime.py for model startup')
    def test_real_worker_process(self):
        face = base64.b64encode((ROOT / 'web/public/upstream-test-face.jpg').read_bytes()).decode()
        ok, image = cv2.imencode('.jpg', np.zeros((480, 640, 3), dtype=np.uint8))
        self.assertTrue(ok)
        blank = base64.b64encode(image).decode()
        commands = []

        def send(op, **args):
            index = len(commands)
            commands.append(dict(id=index, op=op, **args))
            return index

        send('init')
        before_fit = send('frame', jpeg=face)
        short_fit = send('fit')
        collects = []
        # The repeated public face should map to the average label. An asymmetric
        # synthetic grid catches swapped axes, a sign flip, or a missing intercept.
        for point in range(9):
            target = [[-.2, .1, .4][point % 3], [-.4, -.1, .2][point // 3]]
            for _ in range(6):
                collects.append(send('frame', jpeg=face, point=point, target=target))
        fitted = send('fit')
        tracked = send('frame', jpeg=face)
        frozen = send('frame', jpeg=face, point=0, target=[-.2, -.4])
        lost = send('frame', jpeg=blank)
        malformed = send('frame', jpeg='not-a-jpeg')
        recovered = send('frame', jpeg=face)
        reset = send('reset')
        fresh = send('frame', jpeg=face, point=0, target=[.2, -.2])
        send('reset')
        for _ in range(3):
            send('frame', jpeg=blank, point=2, target=[.35, -.3], naturalEyeCalibration=True)
        send('frame', jpeg=face, point=2, target=[.35, -.3], naturalEyeCalibration=True)
        dark_fit = send('fit', onePass=True, acceptedFrameIds=[])
        dark_track = send('frame', jpeg=blank)
        send('reset')
        empty_fit = send('fit', onePass=True, acceptedFrameIds=[])
        send('reset')
        ambient_face = send('frame', jpeg=face, point=0, target=[0., 0.],
                            naturalEyeCalibration=True, ambientLandmarks=True)
        ambient_black = send('frame', jpeg=blank, point=0, target=[0., 0.],
                             naturalEyeCalibration=True, ambientLandmarks=True)
        ambient_fit = send('fit', onePass=True, fixationValidation=True,
                           acceptedFrameIds=[ambient_face])
        ambient_track = send('frame', jpeg=face, ambientLandmarks=True)
        end = send('shutdown')

        completed = subprocess.run([sys.executable, '-u', str(ROOT / 'unity_worker.py')],
                                   input=b''.join((json.dumps(c) + '\n').encode() for c in commands),
                                   stdout=subprocess.PIPE, stderr=subprocess.PIPE, timeout=180,
                                   cwd=ROOT.parent)
        self.assertEqual(completed.returncode, 0, completed.stderr.decode(errors='replace'))
        replies = [json.loads(line) for line in completed.stdout.splitlines()]
        self.assertEqual([r['id'] for r in replies], list(range(len(commands))))
        errors = [r for r in replies if not r['ok']]
        self.assertEqual([r['id'] for r in errors], [short_fit, frozen, malformed], errors[:3])
        self.assertTrue(replies[before_fit]['valid'])
        self.assertFalse(replies[before_fit]['calibrated'])
        self.assertEqual([replies[i]['count'] for i in collects], list(range(1, 7)) * 9)
        self.assertTrue(replies[fitted]['calibrated'])
        for index in [tracked, recovered]:
            r = replies[index]
            self.assertTrue(r['valid'] and r['calibrated'] and r['hasHead'])
            self.assertAlmostEqual(r['x'], .1, places=4)
            self.assertAlmostEqual(r['y'], -.1, places=4)
            rotation = np.array(r['headRotation']).reshape(3, 3)
            np.testing.assert_allclose(rotation.T @ rotation, np.eye(3), atol=1e-6)
        self.assertFalse(replies[lost]['valid'])
        self.assertFalse(replies[lost]['hasHead'])
        self.assertEqual(replies[lost]['reason'], 'camera-exposure')
        self.assertFalse(replies[reset]['calibrated'])
        self.assertEqual(replies[fresh]['count'], 1)
        checks = replies[dark_fit]['targetChecks']
        self.assertEqual(len(checks), 9)
        self.assertEqual((checks[2]['attempts'], checks[2]['exposureFrames']), (4, 3))
        self.assertEqual(checks[2]['eyeMetered'], 1)
        self.assertTrue(0 < checks[2]['meanLeftLuma'] < 255 and 0 < checks[2]['meanRightLuma'] < 255)
        self.assertEqual((checks[2]['accepted'], checks[2]['checked']), (0, 0))
        self.assertTrue(all(c['attempts'] == 0 for i, c in enumerate(checks) if i != 2))
        self.assertFalse(replies[dark_track]['valid'])
        self.assertEqual(replies[dark_track]['reason'], 'no-validated-map')
        self.assertTrue(all(c['attempts'] == 0 for c in replies[empty_fit]['targetChecks']))
        self.assertTrue(replies[ambient_face]['calibrationCandidate'])
        self.assertFalse(replies[ambient_black]['calibrationCandidate'])
        self.assertEqual(replies[ambient_fit]['targetChecks'][0]['exposureDetail']['frame'], 1)
        self.assertEqual(replies[ambient_fit]['gazeCoverage'], 'none')
        self.assertFalse(replies[ambient_track]['valid'] or replies[ambient_track]['calibrated'])
        self.assertTrue(replies[end]['ok'])
        print(f"Real Unity pipe, {replies[0]['device']}: {len(replies)} ordered responses")


if __name__ == '__main__':
    unittest.main()
