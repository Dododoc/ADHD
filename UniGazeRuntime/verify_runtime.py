"""Exercise Unity's four real worker entry points without a camera or personal data."""
import base64
import json
import os
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parent


def main():
    import cv2
    import numpy as np
    ok, jpeg = cv2.imencode('.jpg', np.zeros((480, 640, 3), dtype=np.uint8))
    assert ok
    requests = [dict(id=0, op='init'), dict(id=1, op='frame', visitorTime=1.0, jpeg=base64.b64encode(jpeg).decode()),
                dict(id=2, op='shutdown')]
    environment = dict(os.environ, PYTHONIOENCODING='utf-8', UNIGAZE_LAPTOP_MODE='0',
                       HF_HUB_OFFLINE='1', PYTHONDONTWRITEBYTECODE='1')
    for entry in [('unity_worker.py',), ('FlowFinalOriginal/unity_worker.py',),
                  ('FriendOriginal/unity_worker.py',), ('flow_visitor.py', 'FriendOriginal')]:
        result = subprocess.run([sys.executable, '-B', '-u', *entry], cwd=ROOT, env=environment,
                                input=''.join(json.dumps(r) + '\n' for r in requests),
                                text=True, encoding='utf-8', capture_output=True, timeout=240)
        replies = [json.loads(line) for line in result.stdout.splitlines() if line.strip()]
        if result.returncode or len(replies) != 3 or any(not r.get('ok') for r in replies):
            raise RuntimeError(f'{entry}: {result.stdout}\n{result.stderr}')
        assert replies[0]['id'] == 0 and replies[1]['id'] == 1, replies
        print('PASS', ' '.join(entry), json.dumps(replies[0], ensure_ascii=False))


if __name__ == '__main__':
    main()
