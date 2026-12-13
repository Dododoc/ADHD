# 뽑기 전 자동 점검 (12/13) — 사람 눈 확인 전에 기계로 잡을 수 있는 것을 먼저 잡는다.
#   python Tools/preflight_check.py <unit_id> [start_image.png]
# 1) 프롬프트: 길이 한도, @ImageN 번호가 넣는 그림 수와 맞는지
# 2) 시작 그림: 네 가장자리에 걸린 연한 회색 덩어리(덜 바뀐 기둥 · 사람 조각) — 12/13 고기 굽기 뒷부분 81크레딧 사고
# 3) 렌더: 1초마다 큰 프레임 시트 + 시작 그림과 첫 프레임 나란히 (눈으로 확인)
import sys, json, re, subprocess, os
import numpy as np
from PIL import Image
from scipy import ndimage as nd

ROOT = "D:/Projects/ADHD/ADHD"
uid = sys.argv[1]
req = json.load(open(f"{ROOT}/Art/Video/A_1211/units/requests_camp.json", encoding="utf-8"))[uid]
out = f"{ROOT}/Art/Video/A_1211/check/preflight/{uid}"
os.makedirs(out, exist_ok=True)
bad = []

p = req["prompt"]
n_img = 1 + len(req["sheets"]) if req["sheets"] and req["sheets"][0] else len(req["sheets"])
used = sorted({int(x) for x in re.findall(r"@Image(\d+)", p)})
print(f"[prompt] {len(p)} chars, images given {len(req['sheets'])}, referenced {used}")
if len(p) > 4870: bad.append(f"prompt too long {len(p)}")
if used and max(used) > len(req["sheets"]): bad.append(f"@Image{max(used)} but only {len(req['sheets'])} images")
for k in range(1, len(req["sheets"]) + 1):
    if k not in used: bad.append(f"@Image{k} given but never named")

start = sys.argv[2] if len(sys.argv) > 2 else None
if start:
    a = np.asarray(Image.open(start).convert("RGB")).astype(int)
    H, W = a.shape[:2]; mx, mn = a.max(2), a.min(2)
    pale = (mx - mn < 32) & (mx > 90) & (a[..., 2] >= a[..., 0] - 20)
    lab, n = nd.label(pale)
    found = []
    for k in range(1, n + 1):
        ys, xs = np.nonzero(lab == k)
        if len(ys) < 60: continue
        if ys.min() <= 2 or ys.max() >= H - 3 or xs.min() <= 2 or xs.max() >= W - 3:
            found.append((int(xs.min()), int(ys.min()), int(xs.max()), int(ys.max()), len(ys)))
    print(f"[start] pale blobs touching edges: {found}")
    for i, (x0, y0, x1, y1, s) in enumerate(found):
        c = Image.fromarray(a.astype(np.uint8)).crop((max(0, x0 - 40), max(0, y0 - 40), min(W, x1 + 40), min(H, y1 + 40)))
        c.resize((c.width * 3, c.height * 3)).save(f"{out}/start_edge_{i}.png")
    if found: bad.append(f"start image: {len(found)} pale blob(s) on the edge -> look at start_edge_*.png")

r = f"{ROOT}/{req['render']}"
subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", r, "-vf", "fps=1,scale=640:-2,tile=3x4", "-frames:v", "1", "-update", "1", f"{out}/render_1s.png"])
if start:
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", start, "-i", r, "-filter_complex",
                    "[0]scale=640:360[a];[1]select='eq(n,0)',scale=640:360[b];[a][b]hstack", "-frames:v", "1", "-update", "1", f"{out}/start_vs_render0.png"])
print("[render]", r, "->", f"{out}/render_1s.png")
print("RESULT:", "OK" if not bad else "CHECK: " + " | ".join(bad))
