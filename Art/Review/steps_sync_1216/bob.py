"""컷 영상의 위아래 흔들림(걸음 반동)을 24fps로 재기. 위쪽 60%만 씀 (카트 · 손은 카메라와 같이 움직여서 뺌).
python bob.py CUT [CUT...] → bob/<cut>.json {t:[], y:[]}  (y = 그림이 아래로 밀린 누적 px@320x180, 카메라가 올라가면 +)"""
import sys, os, json, subprocess
import numpy as np
from concurrent.futures import ThreadPoolExecutor
ROOT = "D:/Projects/ADHD/ADHD"; HERE = os.path.dirname(os.path.abspath(__file__)); W, H = 320, 180
os.makedirs(f"{HERE}/bob", exist_ok=True)
def frames(cut):
    o = subprocess.run(["ffmpeg", "-v", "error", "-i", f"{ROOT}/Art/Video/play/{cut}.mp4", "-vf", f"fps=24,scale={W}:{H},format=gray", "-f", "rawvideo", "-"], capture_output=True).stdout
    return np.frombuffer(o, np.uint8).reshape(-1, H, W).astype(np.float32)
def pc(a, b):
    win = np.outer(np.hanning(a.shape[0]), np.hanning(a.shape[1]))
    A = np.fft.fft2((a - a.mean()) * win); B = np.fft.fft2((b - b.mean()) * win)
    R = B * np.conj(A); R /= np.abs(R) + 1e-6; r = np.fft.ifft2(R).real
    y, x = np.unravel_index(np.argmax(r), r.shape); h, w = r.shape
    def sub(m, c, p): d = m - 2 * c + p; return 0.5 * (m - p) / d if d != 0 else 0.0
    dx = x + sub(r[y, (x - 1) % w], r[y, x], r[y, (x + 1) % w]); dy = y + sub(r[(y - 1) % h, x], r[y, x], r[(y + 1) % h, x])
    if dx > w / 2: dx -= w
    if dy > h / 2: dy -= h
    return dx, dy
def one(cut):
    f = frames(cut); top = f[:, :int(H * 0.6), :]
    d = [pc(top[i], top[i + 1]) for i in range(len(f) - 1)]
    dy = np.array([0.0] + [v[1] for v in d]); dx = np.array([0.0] + [v[0] for v in d])
    json.dump({"t": [i / 24 for i in range(len(f))], "y": np.cumsum(dy).round(3).tolist(), "x": np.cumsum(dx).round(3).tolist()}, open(f"{HERE}/bob/{cut}.json", "w"))
    return cut
if __name__ == "__main__":
    with ThreadPoolExecutor(6) as ex:
        for c in ex.map(one, sys.argv[1:]): print(c)
