"""재생 영상(Art/Video/play/{컷}.mp4)을 프레임 단위로 고친다 (12/15, 크레딧 없음).

  python Tools/fix_play_frames_1215.py phone K1-1a K1-1m K1-1n   # 하얀 폰 화면 → 꺼진 검은 화면
  python Tools/fix_play_frames_1215.py smudge E6-2               # 아래쪽 얼룩(바닥에 남은 붉은 덩어리)을 주변 바닥으로 메움 (번짐 채우기)

- phone: 화면 아래 절반에서 밝고 색이 없는 픽셀 덩어리 중 세로로 긴 네모(폰 화면)를 찾아 검게 칠함 (가장자리 1~2px까지).
  Unity는 폰 화면이 꺼진 검은 화면이라고 보고 그 위에 UI를 얹는다 (memory: phone-screen-black).
- smudge: 아래 가장자리의 어두운 붉은 덩어리(바닥 점무늬보다 붉고 진한 것)를 찾아 바깥부터 이웃 평균으로 번져 채움.
- 고치기 전 파일은 Art/Video/play/_prev/{컷}.mp4 하나만 남김 (그 전 것은 덮어씀).
"""
import os, shutil, subprocess, sys
import numpy as np
from scipy import ndimage

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PLAY = os.path.join(ROOT, "Art", "Video", "play")


def inpaint(f, mask):
    """마스크 바깥 픽셀에서 안쪽으로 이웃 평균을 번져 채움 (OpenCV 없이)"""
    g = f.astype(np.float32); known = ~mask
    g[mask] = 0
    k = np.ones((3, 3), np.float32)
    acc_known = known.astype(np.float32)
    while not known.all():
        s = np.stack([ndimage.convolve(g[..., c] * acc_known, k, mode="nearest") for c in range(3)], -1)
        cnt = ndimage.convolve(acc_known, k, mode="nearest")
        grow = (~known) & (cnt > 0)
        if not grow.any(): break
        g[grow] = s[grow] / cnt[grow][:, None]
        known = known | grow; acc_known = known.astype(np.float32)
    for _ in range(6):   # 채운 곳만 살짝 고르게
        bl = np.stack([ndimage.uniform_filter(g[..., c], 5) for c in range(3)], -1)
        g[mask] = bl[mask]
    return np.clip(g, 0, 255).astype(np.uint8)


def read_frames(path, w, h):
    p = subprocess.Popen(["ffmpeg", "-v", "error", "-i", path, "-f", "rawvideo", "-pix_fmt", "bgr24", "-"], stdout=subprocess.PIPE)
    n = w * h * 3
    while True:
        b = p.stdout.read(n)
        if len(b) < n: break
        yield np.frombuffer(b, np.uint8).reshape(h, w, 3)
    p.wait()


def fix_phone(f):
    h, w = f.shape[:2]
    mn = f.min(axis=2).astype(int); spread = f.max(axis=2).astype(int) - mn
    m = (mn > 150) & (spread < 40)
    m[: int(h * 0.45)] = False
    lab, n = ndimage.label(m)
    best = None
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        ys, xs = sl; bh, bw = ys.stop - ys.start, xs.stop - xs.start
        if bw < w * 0.04 or bh < bw * 0.9: continue
        fill = (lab[sl] == i).mean()
        if fill < 0.75: continue
        if best is None or bh * bw > best[1]: best = (i, bh * bw)
    if best is None: return f, False
    mk = (lab == best[0])
    mk = ndimage.binary_fill_holes(mk)
    mk = ndimage.binary_dilation(mk, iterations=2)
    g = f.copy(); g[mk] = (14, 13, 13)
    # 테두리와 이어지게 아주 살짝 흐린 가장자리
    edge = ndimage.binary_dilation(mk, iterations=2) & ~mk
    g[edge] = (g[edge] * 0.5 + np.array([14, 13, 13]) * 0.5).astype(np.uint8)
    return g, True


def fix_smudge(f):
    h, w = f.shape[:2]
    b, g_, r = [f[..., i].astype(int) for i in range(3)]
    m = (r > 25) & (g_ < r * 0.35) & (b < r * 0.35)   # 바닥(55,32,35)보다 훨씬 붉고 진한 덩어리(40,6,2)
    m[: int(h * 0.8)] = False
    m = ndimage.binary_opening(m, iterations=1)
    lab, n = ndimage.label(m)
    keep = np.zeros_like(m)
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        if (lab[sl] == i).sum() >= 20: keep |= lab == i
    # 덩어리 안쪽의 밝은 무늬까지 감싸도록 넉넉히
    keep = ndimage.binary_closing(keep, iterations=6)
    keep = ndimage.binary_fill_holes(keep)
    keep = ndimage.binary_dilation(keep, iterations=5)
    if not keep.any(): return f, False
    return inpaint(f, keep), True


def run(mode, cut):
    src = os.path.join(PLAY, cut + ".mp4")
    prev = os.path.join(PLAY, "_prev"); os.makedirs(prev, exist_ok=True)
    bak = os.path.join(prev, cut + ".mp4")
    shutil.copy2(src, bak)
    out = subprocess.run(["ffprobe", "-v", "error", "-select_streams", "v:0", "-show_entries", "stream=width,height,r_frame_rate", "-of", "csv=p=0", bak],
                         capture_output=True, text=True).stdout.strip().split(",")
    w, h, fps = int(out[0]), int(out[1]), out[2]
    tmp = src + ".tmp.mp4"
    p = subprocess.Popen(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "bgr24", "-s", f"{w}x{h}", "-r", fps, "-i", "-",
                          "-an", "-c:v", "libx264", "-crf", "18", "-preset", "veryfast", "-pix_fmt", "yuv420p", "-movflags", "+faststart", tmp],
                         stdin=subprocess.PIPE)
    fn = fix_phone if mode == "phone" else fix_smudge
    hit = tot = 0
    for f in read_frames(bak, w, h):
        g, ok = fn(f); hit += ok; tot += 1
        p.stdin.write(g.tobytes())
    p.stdin.close(); p.wait()
    os.replace(tmp, src)
    print(f"{cut}: {hit}/{tot} 프레임 고침 (이전 파일 {bak})")


if __name__ == "__main__":
    mode = sys.argv[1]
    for c in sys.argv[2:]: run(mode, c)
