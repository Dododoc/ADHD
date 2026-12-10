"""이음새 색 맞추기 (12/10): 한 컷의 색을 기준 컷에 맞추는 ffmpeg curves 값을 만든다.

평균만 곱하면 밝은 곳 · 어두운 곳의 대비(퍼짐)가 안 맞아 이음새가 "휙" 바뀐다.
그래서 채널(R · G · B)마다 히스토그램을 맞춘다: 이음새 앞뒤 몇 프레임의 밝기 분포를 같게 만드는 곡선.

  python Tools/seam_match.py <기준.mp4> <맞출.mp4> [--ref-at start|end] [--clip-at start|end] [--sec 0.5]
  → 맞출 컷에 걸 필터 문자열 한 줄 (curves=r='..':g='..':b='..')

기준은 바로 앞 컷이 아니라 "이미 맞춘 이웃 컷"이다. 가운데 컷을 다시 뽑으면 그 컷만 양옆에 맞추고,
뒤 컷들은 다시 맞추지 않는다 (색이 한 기준 룩(A안)에 모여 있으므로 연쇄로 번지지 않음).
"""
import subprocess, sys
import numpy as np

W, H = 192, 108


def frames(path, at, sec):
    args = ["ffmpeg", "-v", "error"]
    args += (["-sseof", f"-{sec}"] if at == "end" else ["-t", str(sec)])
    args += ["-i", path, "-vf", f"scale={W}:{H}", "-f", "rawvideo", "-pix_fmt", "rgb24", "-"]
    raw = subprocess.run(args, capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.uint8).reshape(-1, 3).astype(np.float64) / 255.0


def curve(src, dst, n=11):
    qs = np.linspace(0.0, 1.0, 41)
    xs, ys = np.quantile(src, qs), np.quantile(dst, qs)
    pts = {0.0: 0.0, 1.0: 1.0}
    for x, y in zip(xs, ys):
        if 0.0 < x < 1.0: pts[round(float(x), 4)] = float(y)
    ks = sorted(pts)
    # 점이 너무 많거나 뒤집히면 ffmpeg curves가 출렁임: n개로 줄이고 단조 증가로
    pick = [ks[0]] + [ks[int(i)] for i in np.linspace(1, len(ks) - 2, n - 2)] + [ks[-1]] if len(ks) > n else ks
    out, last = [], 0.0
    for x in dict.fromkeys(pick):
        y = max(last, min(1.0, pts[x])); out.append(f"{x:.4f}/{y:.4f}"); last = y
    return " ".join(out)


def main():
    a, opt, it = [], {}, iter(sys.argv[1:])
    for x in it:
        if x.startswith("--"): opt[x] = next(it)
        else: a.append(x)
    ref, clip = a[0], a[1]
    sec = float(opt.get("--sec", 0.5))
    R = frames(ref, opt.get("--ref-at", "start"), sec)
    C = frames(clip, opt.get("--clip-at", "end"), sec)
    parts = [f"{ch}='{curve(C[:, i], R[:, i])}'" for i, ch in enumerate("rgb")]
    print("curves=" + ":".join(parts))


if __name__ == "__main__":
    main()
