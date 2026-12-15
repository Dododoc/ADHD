"""12/15 엔딩 점검(사용자 승인): E6 바닥의 붉은 얼룩(피처럼 보임) → 갈색(흘린 양념)으로 색만 바꾼다. 크레딧 없음.
  python Tools/recolor_stain_1215.py <입력.mp4> <출력.mp4> [--test 프레임번호 out.png]
마스크: 화면 아래 55%에서 색상 -18°~14°(빨강) · 채도 0.7 이상(바닥은 0.6 이하)인 픽셀(부드러운 가중치) → 색상 +16° · 채도 x0.85 · 밝기 x1.05.
바닥(채도 낮음) · 텐트/불(주황, 색상 20° 넘음)은 마스크에 안 걸림. 프레임마다 다시 잡아서 따라감.
"""
import subprocess, sys
import numpy as np

def probe(p):
    o = subprocess.check_output(["ffprobe", "-v", "error", "-select_streams", "v", "-show_entries", "stream=width,height", "-of", "csv=p=0", p]).decode().strip().split(",")
    return int(o[0]), int(o[1])

def smooth(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def fix(fr):
    f = fr.astype(np.float32) / 255; r, g, b = f[..., 0], f[..., 1], f[..., 2]
    mx = f.max(-1); mn = f.min(-1); d = mx - mn + 1e-6
    h = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    h = np.where(h > 180, h - 360, h)
    s = d / (mx + 1e-6); v = mx
    H = f.shape[0]
    w = smooth(s, 0.70, 0.84) * smooth(h, -24, -14) * (1 - smooth(h, 12, 18)) * smooth(v, 0.04, 0.08)
    w[: int(H * 0.45)] = 0
    w = w[..., None]
    h2 = (h + 16) % 360; s2 = s * 0.85; v2 = np.minimum(1, v * 1.05)
    c = v2 * s2; x = c * (1 - np.abs((h2 / 60) % 2 - 1)); m = v2 - c
    k = (h2 // 60).astype(int) % 6
    rr = np.choose(k, [c, x, 0 * c, 0 * c, x, c]); gg = np.choose(k, [x, c, c, x, 0 * c, 0 * c]); bb = np.choose(k, [0 * c, 0 * c, x, c, c, x])
    out = np.stack([rr + m, gg + m, bb + m], -1)
    res = f * (1 - w) + out * w
    return (np.clip(res, 0, 1) * 255 + 0.5).astype(np.uint8)

src, dst = sys.argv[1], sys.argv[2]
W, H = probe(src)
rd = subprocess.Popen(["ffmpeg", "-v", "error", "-i", src, "-f", "rawvideo", "-pix_fmt", "rgb24", "-"], stdout=subprocess.PIPE)
test = int(sys.argv[4]) if len(sys.argv) > 4 and sys.argv[3] == "--test" else None
wr = None if test is not None else subprocess.Popen(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", "24", "-i", "-",
                        "-c:v", "libx264", "-crf", "14", "-preset", "slow", "-pix_fmt", "yuv420p", dst], stdin=subprocess.PIPE)
i = 0
while True:
    buf = rd.stdout.read(W * H * 3)
    if len(buf) < W * H * 3: break
    fr = np.frombuffer(buf, np.uint8).reshape(H, W, 3)
    if test is not None:
        if i == test:
            subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{2*W}x{H}", "-i", "-", "-frames:v", "1", sys.argv[5]], input=np.concatenate([fr, fix(fr)], 1).tobytes())
            break
    else: wr.stdin.write(fix(fr).tobytes())
    i += 1
if wr: wr.stdin.close(); wr.wait()
print("프레임", i)
