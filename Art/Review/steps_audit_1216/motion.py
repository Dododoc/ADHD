# -*- coding: utf-8 -*-
"""컷마다 카메라 움직임 재기 (OpenCV 없이 numpy 위상 상관).
6fps 프레임 → 이웃 프레임 사이 전체 이동(tx, ty px@320x180)과 블록 이동에서 맞춘 확대율 s(%/프레임, +면 앞으로 감).
python motion.py [cut ...]   → motion.json  (없으면 reach.json 전부)"""
import sys, os, json, subprocess
import numpy as np
from concurrent.futures import ThreadPoolExecutor
ROOT = "D:/Projects/ADHD/ADHD"
HERE = os.path.dirname(os.path.abspath(__file__))
W, H, FPS = 320, 180, 6

def frames(cut):
    o = subprocess.run(["ffmpeg", "-v", "error", "-i", f"{ROOT}/Art/Video/play/{cut}.mp4", "-vf", f"fps={FPS},scale={W}:{H},format=gray",
                        "-f", "rawvideo", "-"], capture_output=True).stdout
    return np.frombuffer(o, np.uint8).reshape(-1, H, W).astype(np.float32)

def pc(a, b):
    """b가 a에서 (dx, dy)만큼 옮겨졌을 때 (dx, dy)"""
    win = np.outer(np.hanning(a.shape[0]), np.hanning(a.shape[1]))
    A = np.fft.fft2((a - a.mean()) * win); B = np.fft.fft2((b - b.mean()) * win)
    R = B * np.conj(A); R /= np.abs(R) + 1e-6
    r = np.fft.ifft2(R).real
    y, x = np.unravel_index(np.argmax(r), r.shape)
    h, w = r.shape
    # 부분 픽셀
    def sub(m, c, p): return 0.5 * (m - p) / (m - 2 * c + p) if (m - 2 * c + p) != 0 else 0.0
    dx = x + sub(r[y, (x - 1) % w], r[y, x], r[y, (x + 1) % w]); dy = y + sub(r[(y - 1) % h, x], r[y, x], r[(y + 1) % h, x])
    if dx > w / 2: dx -= w
    if dy > h / 2: dy -= h
    return dx, dy, r.max()

def pair(a, b):
    gx, gy, _ = pc(a, b)
    # 블록 6x4: 각 블록 이동 → dx = tx + s*(x-cx), dy = ty + s*(y-cy)
    bw, bh = W // 6, H // 4
    rows = []
    for j in range(4):
        for i in range(6):
            sa = a[j * bh:(j + 1) * bh, i * bw:(i + 1) * bw]; sb = b[j * bh:(j + 1) * bh, i * bw:(i + 1) * bw]
            if sa.std() < 4: continue
            dx, dy, q = pc(sa, sb)
            if abs(dx) > bw / 3 or abs(dy) > bh / 3: continue
            rows.append(((i + .5) * bw - W / 2, (j + .5) * bh - H / 2, dx, dy))
    s = 0.0
    if len(rows) >= 6:
        X = np.array(rows)
        # 최소제곱: [1 0 x; 0 1 y] [tx ty s]
        M = np.zeros((2 * len(X), 3)); v = np.zeros(2 * len(X))
        M[0::2, 0] = 1; M[0::2, 2] = X[:, 0]; v[0::2] = X[:, 2]
        M[1::2, 1] = 1; M[1::2, 2] = X[:, 1]; v[1::2] = X[:, 3]
        sol = np.linalg.lstsq(M, v, rcond=None)[0]; s = sol[2] * 100
    diff = float(np.abs(a - b).mean())
    return gx, gy, s, diff

def run(cut):
    F = frames(cut)
    out = [pair(F[k], F[k + 1]) for k in range(len(F) - 1)]
    return cut, {"n": len(F), "tx": [round(x[0], 2) for x in out], "ty": [round(x[1], 2) for x in out],
                 "s": [round(x[2], 3) for x in out], "d": [round(x[3], 2) for x in out]}

if __name__ == "__main__":
    cuts = sys.argv[1:] or json.load(open(os.path.join(HERE, "reach.json")))
    res = {}
    with ThreadPoolExecutor(8) as ex:
        for c, r in ex.map(run, cuts): res[c] = r; print(c, r["n"], flush=True)
    path = os.path.join(HERE, "motion.json")
    old = json.load(open(path)) if os.path.exists(path) else {}
    old.update(res); json.dump(old, open(path, "w"))
