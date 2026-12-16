"""bob/<cut>.json → 발 디딤 시각. 위아래 흔들림을 1.1~3.2Hz로 거른 뒤, 카메라가 가장 낮은 순간(골)을 디딤으로 봄.
골끼리 간격 0.38~0.85초로 3개 넘게 이어진 줄만 걷기로 침 (제자리 돌기 · 고개 숙이기의 한 번 흔들림은 빠짐).
python detect.py → steps.json {cut: {"steps":[...], "amp":[...]}}"""
import json, os, glob
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
FPS = 24
def bandpass(y, lo=1.1, hi=3.2):
    n = len(y); pad = 48
    z = np.pad(y - np.linspace(y[0], y[-1], n), pad, mode="reflect")
    F = np.fft.rfft(z); f = np.fft.rfftfreq(len(z), 1 / FPS)
    g = np.clip((f - lo + 0.3) / 0.3, 0, 1) * np.clip((hi + 0.5 - f) / 0.5, 0, 1)
    return np.fft.irfft(F * g, len(z))[pad:pad + n]
def detect(t, y):
    b = bandpass(np.array(y))
    mins = [i for i in range(2, len(b) - 2) if b[i] < b[i - 1] and b[i] <= b[i + 1] and b[i] < b[i - 2] and b[i] <= b[i + 2]]
    maxs = [i for i in range(1, len(b) - 1) if b[i] > b[i - 1] and b[i] >= b[i + 1]]
    out = []
    for i in mins:
        L = [m for m in maxs if m < i and i - m < 20]; R = [m for m in maxs if m > i and m - i < 20]
        if not L or not R: continue
        amp = min(b[L[-1]], b[R[0]]) - b[i]
        # 부분 프레임: 포물선
        d = b[i - 1] - 2 * b[i] + b[i + 1]; off = 0.5 * (b[i - 1] - b[i + 1]) / d if d else 0
        out.append(((i + off) / FPS, amp))
    good = [(s, a) for s, a in out if a > 1.2]
    chains, cur = [], []
    for s, a in good:
        if cur and not (0.38 <= s - cur[-1][0] <= 0.85):
            chains.append(cur); cur = []
        cur.append((s, a))
    if cur: chains.append(cur)
    return [c for c in chains if len(c) >= 3], b
if __name__ == "__main__":
    res = {}
    for p in sorted(glob.glob(f"{HERE}/bob/*.json")):
        c = os.path.basename(p)[:-5]; d = json.load(open(p))
        ch, _ = detect(d["t"], d["y"])
        if ch: res[c] = [[round(s, 3) for s, _ in k] for k in ch]
    json.dump(res, open(f"{HERE}/steps.json", "w"), indent=0)
    for c, ch in res.items():
        print(c, " | ".join(f"{k[0]:.2f}-{k[-1]:.2f} ({len(k)}걸음, {np.mean(np.diff(k)):.2f}s)" for k in ch))
