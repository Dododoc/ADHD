"""렌더 영상 속 폰 화면(흰 판 + 메모 줄)을 검게 칠한다 (12/14 S0-1). 생성 영상의 폰 화면은 늘 꺼진 검은 화면이어야 해서.

  python Tools/blacken_render_phone.py IN.mp4 OUT.mp4 [--lo 214 --hi 230]
화면 판 밝기(약 222)의 가장 큰 덩어리를 찾아, 줄마다 그 왼쪽 끝 ~ 오른쪽 끝을 (18,18,22)로 채운다 (메모 줄 포함).
"""
import argparse, subprocess, numpy as np
from scipy import ndimage

ap = argparse.ArgumentParser(); ap.add_argument("inp"); ap.add_argument("out")
ap.add_argument("--lo", type=int, default=214); ap.add_argument("--hi", type=int, default=230); ap.add_argument("--min", type=int, default=4000)
a = ap.parse_args()
W, H = map(int, subprocess.run(["ffprobe", "-v", "error", "-select_streams", "v", "-show_entries", "stream=width,height", "-of", "csv=p=0", a.inp], capture_output=True, text=True).stdout.strip().split(","))
fps = subprocess.run(["ffprobe", "-v", "error", "-select_streams", "v", "-show_entries", "stream=r_frame_rate", "-of", "csv=p=0", a.inp], capture_output=True, text=True).stdout.strip()
rd = subprocess.Popen(["ffmpeg", "-v", "error", "-i", a.inp, "-f", "rawvideo", "-pix_fmt", "rgb24", "-"], stdout=subprocess.PIPE)
wr = subprocess.Popen(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", fps, "-i", "-", "-c:v", "libx264", "-crf", "14", "-pix_fmt", "yuv420p", a.out], stdin=subprocess.PIPE)
n = hit = 0
while True:
    buf = rd.stdout.read(W * H * 3)
    if len(buf) < W * H * 3: break
    f = np.frombuffer(buf, np.uint8).reshape(H, W, 3).copy(); g = f.astype(int)
    m = (g.min(2) >= a.lo) & (g.max(2) <= a.hi) & (g.max(2) - g.min(2) <= 12)
    lab, k = ndimage.label(m)
    if k:
        sz = ndimage.sum(m, lab, range(1, k + 1)); i = int(np.argmax(sz)) + 1
        if sz[i - 1] >= a.min and ndimage.center_of_mass(lab == i)[0] > H * 0.4:
            blob = lab == i; ys = np.where(blob.any(1))[0]
            for y in ys:
                xs = np.where(blob[y])[0]; f[y, xs[0]:xs[-1] + 1] = (18, 18, 22)
            hit += 1
    wr.stdin.write(f.tobytes()); n += 1
wr.stdin.close(); wr.wait(); print(f"frames {n}, phone painted in {hit}")
