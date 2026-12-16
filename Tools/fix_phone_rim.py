"""12/16 밤 사용자: "켜질 때 검은 화면에 흰 부분이 보여".
생성 영상 속 폰 화면은 검게 칠해졌지만 가장자리에 하얀 테두리(1~4화소)가 남아, 폰이 움직여 Unity 화면이 꺼져 있는 동안 보였음.
검은 화면 덩어리 둘레 몇 화소 안의 밝은 회색 · 흰 화소(살색 아님)만 검게 칠한다.

  python Tools/fix_phone_rim.py scan  <mp4> ...          흰 테두리 화소 수(프레임 최대 · 합)만 셈
  python Tools/fix_phone_rim.py fix   <in.mp4> <out.mp4>  고친 영상을 새 파일로 (원본은 그대로)
"""
import subprocess, sys
import numpy as np
from scipy import ndimage

RING = 5           # 검은 화면 둘레 몇 화소까지
MIN_SCREEN = 4000  # 이보다 작은 검은 덩어리는 폰 화면이 아님 (그림자 · 틈)


def probe(path):
    out = subprocess.run(["ffprobe", "-v", "error", "-select_streams", "v:0", "-show_entries", "stream=width,height,r_frame_rate",
                          "-of", "csv=p=0", path], capture_output=True, text=True).stdout.strip().split(",")
    return int(out[0]), int(out[1]), out[2]


def frames(path, w, h):
    p = subprocess.Popen(["ffmpeg", "-v", "error", "-i", path, "-f", "rawvideo", "-pix_fmt", "rgb24", "-"], stdout=subprocess.PIPE)
    n = w * h * 3
    while True:
        b = p.stdout.read(n)
        if len(b) < n: break
        yield np.frombuffer(b, np.uint8).reshape(h, w, 3).copy()


def rim(f):
    mx = f.max(2); mn = f.min(2)
    dark = mx < 34
    lab, k = ndimage.label(dark)
    if k == 0: return None
    area = ndimage.sum(dark, lab, range(1, k + 1))
    big = np.isin(lab, 1 + np.flatnonzero(area >= MIN_SCREEN))
    if not big.any(): return None
    big = ndimage.binary_fill_holes(big)
    ring = ndimage.binary_dilation(big, iterations=RING) & ~big
    r, b = f[..., 0].astype(int), f[..., 2].astype(int)
    lum = 0.299 * f[..., 0] + 0.587 * f[..., 1] + 0.114 * f[..., 2]
    white = (lum > 105) & ((mx.astype(int) - mn) < 45) & (r - b < 30)   # 밝고 무채색 (살색 · 주황은 빼고)
    return ring & white


def scan(paths):
    for path in paths:
        w, h, _ = probe(path); tot = 0; worst = (0, -1)
        for i, f in enumerate(frames(path, w, h)):
            m = rim(f); c = int(m.sum()) if m is not None else 0
            tot += c
            if c > worst[0]: worst = (c, i)
        print(f"{path}: 합 {tot}  최대 {worst[0]}화소 @프레임 {worst[1]}")


def fix(src, dst):
    w, h, fps = probe(src)
    enc = subprocess.Popen(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{w}x{h}", "-r", fps, "-i", "-",
                            "-c:v", "libx264", "-crf", "15", "-preset", "slow", "-pix_fmt", "yuv420p", dst], stdin=subprocess.PIPE)
    n = 0
    for f in frames(src, w, h):
        m = rim(f)
        if m is not None:
            m = ndimage.binary_dilation(m, iterations=1)   # 압축 번짐까지
            f[m] = (14, 14, 16)
            n += int(m.sum())
        enc.stdin.write(f.tobytes())
    enc.stdin.close(); enc.wait()
    print(f"{dst}: 칠한 화소 {n}")


if __name__ == "__main__":
    if sys.argv[1] == "scan": scan(sys.argv[2:])
    else: fix(sys.argv[2], sys.argv[3])
