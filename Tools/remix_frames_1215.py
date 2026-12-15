"""12/15 엔딩 점검(사용자 승인): 영상 프레임을 순서대로 골라 이어 붙인다 (거꾸로 · 빠르게, 크레딧 없음).
  python Tools/remix_frames_1215.py <입력.mp4> <출력.mp4> "72-95,95-36:2,36-95:2,96-119"
구간 a-b = a부터 b까지(둘 다 포함, a>b면 거꾸로), :n = n프레임마다 하나(빠르게).
E2-2 · E2-2b: 텐트 쪽을 본 뒤 그릴 쪽으로 빠르게 고개를 돌렸다가 다시 텐트로 → 두리번.
"""
import subprocess, sys
import numpy as np
src, dst, spec = sys.argv[1:4]
o = subprocess.check_output(["ffprobe", "-v", "error", "-select_streams", "v", "-show_entries", "stream=width,height", "-of", "csv=p=0", src]).decode().strip().split(",")
W, H = int(o[0]), int(o[1])
raw = subprocess.check_output(["ffmpeg", "-v", "error", "-i", src, "-f", "rawvideo", "-pix_fmt", "rgb24", "-"])
fr = np.frombuffer(raw, np.uint8).reshape(-1, H, W, 3)
order = []
for part in spec.split(","):
    rng, _, step = part.partition(":"); a, b = map(int, rng.split("-")); st = int(step or 1)
    seq = list(range(a, b + 1, st)) if a <= b else list(range(a, b - 1, -st))
    if order and seq and seq[0] == order[-1]: seq = seq[1:]   # 같은 프레임 두 번 안 넣음
    order += seq
order = [min(i, len(fr) - 1) for i in order]
p = subprocess.Popen(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", "24", "-i", "-",
                      "-c:v", "libx264", "-crf", "14", "-preset", "slow", "-pix_fmt", "yuv420p", dst], stdin=subprocess.PIPE)
p.stdin.write(fr[order].tobytes()); p.stdin.close(); p.wait()
print("프레임", len(order), "=", round(len(order) / 24, 2), "초")
