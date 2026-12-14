"""12/15 점검 모드(FlowTestMode) 녹화 분석: 클립마다 프레임별 아래 화면 밝기 · 앞 프레임과의 차이, 접촉 시트.
사용: python Tools/check_clips.py Art/Review/check_1215/clips"""
import json, os, subprocess, sys
import numpy as np
from PIL import Image
D = sys.argv[1]
FF = "ffmpeg"
out = {}
for f in sorted(os.listdir(D)):
    if not f.endswith(".mp4"): continue
    name = f[:-4]
    p = subprocess.run([FF, "-v", "error", "-i", os.path.join(D, f), "-vf", "scale=624:540", "-f", "rawvideo", "-pix_fmt", "rgb24", "-"], capture_output=True)
    a = np.frombuffer(p.stdout, np.uint8)
    n = a.size // (624 * 540 * 3)
    if n == 0: continue
    fr = a[: n * 624 * 540 * 3].reshape(n, 540, 624, 3).astype(np.float32)
    low = fr[:, 270:, 72:552]          # 아래 화면 16:9 영역
    lum = low.mean(axis=(1, 2, 3))
    diff = np.r_[0, np.abs(np.diff(low, axis=0)).mean(axis=(1, 2, 3))]
    out[name] = {"n": int(n), "lum": [round(float(x), 1) for x in lum], "diff": [round(float(x), 1) for x in diff]}
    step = max(1, n // 24)
    idx = list(range(0, n, step))[:24]
    th = [Image.fromarray(fr[i].astype(np.uint8)).resize((208, 180)) for i in idx]
    cols = 8; rows = (len(th) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * 208, rows * 180))
    for k, t in enumerate(th): sheet.paste(t, ((k % cols) * 208, (k // cols) * 180))
    sheet.save(os.path.join(D, name + "_sheet.jpg"), quality=80)
    # 가장 어두운 프레임 · 가장 크게 바뀐 프레임 · 가운데 프레임을 그림으로
    for tag, i in [("mid", n // 2), ("dark", int(lum.argmin())), ("jump", int(diff.argmax()))]:
        Image.fromarray(fr[i].astype(np.uint8)).save(os.path.join(D, f"{name}_{tag}.jpg"), quality=85)
    out[name].update(mid=n // 2, dark=int(lum.argmin()), jump=int(diff.argmax()))
json.dump(out, open(os.path.join(D, "_metrics.json"), "w"), indent=0)
print(len(out))
