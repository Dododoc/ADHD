# -*- coding: utf-8 -*-
"""12/17 사용자: 처음 일기장으로 들어갈 때 천천히, 글 읽을 시간을 → D-0만 다시 만듦 (opening_memo_1216.make_d0 재사용).
일기장 5초(120) + 곡선 줌 3초(72), 끝 1초 디졸브. 다른 컷(O-3 · S0-1 · S0-2)은 건드리지 않음.
되돌리기: Art/Video/A_1211/memo1216/D-0_fast4_24_before1217.mp4 · D-0_zoom_before1217.json으로 바꾸고 play_sources D-0 frames 96, flow.json diary.zoom D-0 · D-0_fade.
  python Tools/opening_d0_slow_1217.py"""
import json, os, shutil, subprocess, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import opening_memo_1216 as M
M.HOLD, M.ZOOM, M.DIS = 120, 72, 24
out_mp4 = os.path.join(M.OUT, "D-0_fast4_24.mp4"); out_zoom = os.path.join(M.OUT, "D-0_zoom.json")
for f in (out_mp4, out_zoom):
    b = f.replace(".mp4", "_before1217.mp4").replace(".json", "_before1217.json")
    if os.path.exists(f) and not os.path.exists(b): shutil.copy(f, b)
M.make_d0()
mani = json.load(open(M.MANI, encoding="utf-8"))
d0 = mani["cuts"]["D-0"]; d0["frames_before_1217"] = d0.get("frames"); d0["frames"] = M.HOLD + M.ZOOM
d0["note"] = "12/17 사용자: 일기장 5초(글 읽을 시간) + 곡선 줌 3초, 끝 1초 O-3 디졸브 (Tools/opening_d0_slow_1217.py). " + d0.get("note", "")
json.dump(mani, open(M.MANI, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
subprocess.run([sys.executable, os.path.join(M.ROOT, "Tools", "build_play.py")], check=True)
# flow.json: 줌 표만 바꿈 (build_flow 전체를 돌리면 폰 자리 표 일부가 빠짐)
fp = os.path.join(M.ROOT, "Assets", "_Project", "Data", "flow.json")
raw = open(fp, encoding="utf-8").read(); f = json.loads(raw); z = json.load(open(out_zoom, encoding="utf-8"))
f["diary"]["zoom"]["D-0"] = z["e"]; f["diary"]["zoom"]["D-0_fade"] = z["fade"]
open(fp, "w", encoding="utf-8").write(json.dumps(f, ensure_ascii=False, indent=2 if raw.startswith('{\n  "') else 1) + ("\n" if raw.endswith("\n") else ""))
print("D-0", M.HOLD + M.ZOOM, "프레임 · fade", z["fade"])
