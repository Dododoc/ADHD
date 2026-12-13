"""12/14 편집으로 걸음 반동 넣기 (처음·끝 그림으로 끼운 구간은 렌더가 없어 미끄러지듯 감).
  python add_walk_bob.py in.mp4 out.mp4 <걷기 시작 프레임> <걷기 끝 프레임> [한 걸음 프레임=13] [위아래 px 비율=0.013] [좌우 비율=0.008]
구간 안에서만 화면을 살짝 키우고(가장자리 안 보이게) 걸음 박자로 위아래 · 좌우 · 살짝 기울임. 양 끝 8프레임은 서서히.
"""
import sys, subprocess, math, json
import numpy as np
from PIL import Image
src, dst, a, b = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
STEP = float(sys.argv[5]) if len(sys.argv) > 5 else 13.0
BY = float(sys.argv[6]) if len(sys.argv) > 6 else 0.013
BX = float(sys.argv[7]) if len(sys.argv) > 7 else 0.008
w, h = map(int, subprocess.run(["ffprobe", "-v", "error", "-select_streams", "v", "-show_entries", "stream=width,height", "-of", "csv=p=0", src], capture_output=True, text=True).stdout.strip().split(","))
rd = subprocess.Popen(["ffmpeg", "-v", "error", "-i", src, "-f", "rawvideo", "-pix_fmt", "rgb24", "-"], stdout=subprocess.PIPE)
wr = subprocess.Popen(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{w}x{h}", "-r", "24", "-i", "-", "-c:v", "libx264", "-crf", "16", "-pix_fmt", "yuv420p", dst], stdin=subprocess.PIPE)
n = 0; ph = 0.0
while True:
    buf = rd.stdout.read(w * h * 3)
    if len(buf) < w * h * 3: break
    if a <= n <= b:
        env = min(1.0, (n - a) / 8.0, (b - n) / 8.0); ph += 2 * math.pi / STEP
        dy = -BY * h * env * (0.5 - 0.5 * math.cos(ph)) + BY * h * env * 0.5   # 발 디딜 때 내려감
        dx = BX * w * env * math.sin(ph / 2)
        rot = 0.35 * env * math.sin(ph / 2)
        z = 1 + env * (2 * max(BY * h, BX * w) / min(w, h) + 0.01)
        im = Image.frombytes("RGB", (w, h), buf)
        im = im.rotate(rot, resample=Image.BICUBIC, center=(w / 2 + dx, h / 2 + dy))
        cw, ch = w / z, h / z; cx, cy = w / 2 + dx, h / 2 + dy
        im = im.resize((w, h), Image.BICUBIC, box=(cx - cw / 2, cy - ch / 2, cx + cw / 2, cy + ch / 2))
        buf = im.tobytes()
    wr.stdin.write(buf); n += 1
wr.stdin.close(); wr.wait(); print("frames", n, "bob", a, b)
