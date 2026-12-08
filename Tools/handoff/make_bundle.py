"""팀원 PC 렌더 묶음 만들기 (12/8). 프리비즈 .blend에 컷 목록을 넣고 외부 파일을 모두 싸서, 렌더 스크립트 · 실행 파일과 함께 한 폴더 · zip으로 만든다.

  blender -b Art/Blender/previz/mart_previz.blend --python Tools/handoff/make_bundle.py
결과: Art/Handoff/<장면>_render/ (mart_previz_render.blend, render_cuts.py, RENDER.bat, TEST.bat, FRONT.bat(앞부분만), GPT_안내문.md)
      Art/Handoff/<장면>_render.zip
안내문은 Tools/handoff/GPT_안내문_<장면>.md를 복사한다 (사람 이름 · 연락처를 넣지 않는다).
"""
import bpy, json, os, shutil

s = bpy.context.scene
scene = os.path.basename(bpy.data.filepath).split("_previz")[0]
root = os.path.abspath(os.path.join(os.path.dirname(bpy.data.filepath), "..", "..", ".."))
tools = os.path.join(root, "Tools", "handoff")
name = f"{scene}_render"
out = os.path.join(root, "Art", "Handoff", name)
os.makedirs(out, exist_ok=True)

cuts_path = os.path.join(os.path.dirname(bpy.data.filepath), f"{scene}_previz_cuts.json")
cuts = json.load(open(cuts_path, encoding="utf-8"))
t = bpy.data.texts.get("previz_cuts.json") or bpy.data.texts.new("previz_cuts.json")
t.clear(); t.write(json.dumps({"scene": scene, "cuts": cuts}, ensure_ascii=False, indent=1))

bpy.ops.file.pack_all()
s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = 1920, 1080, 100
blend = os.path.join(out, f"{scene}_previz_render.blend")
bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True, copy=True)

shutil.copy2(os.path.join(tools, "render_cuts.py"), os.path.join(out, "render_cuts.py"))
doc = os.path.join(tools, f"GPT_안내문_{scene}.md")
if os.path.exists(doc):
    shutil.copy2(doc, os.path.join(out, "GPT_안내문.md"))
json.dump({"scene": scene, "cuts": cuts}, open(os.path.join(out, "previz_cuts.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)

BAT = r"""@echo off
setlocal
cd /d "%~dp0"
set "BLENDER="
for %%P in ("%~dp0blender\blender.exe" "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" "D:\Blender\blender.exe") do (
  if not defined BLENDER if exist %%P set "BLENDER=%%~P"
)
if not defined BLENDER (
  echo [ERROR] blender.exe not found.
  echo Put Blender 5.3 in the "blender" folder next to this file, or install it to C:\Program Files\Blender Foundation\Blender 5.3
  pause
  exit /b 1
)
echo Using: %BLENDER%
"%BLENDER%" -b "%~dp0__BLEND__" --python "%~dp0render_cuts.py" -- __ARGS__
echo.
echo Finished. Check the last lines above: ALL_DONE = all cuts done, NOT_DONE = run again.
pause
"""
# 앞부분 먼저 (12/8 밤, 사용자: 앞부분을 먼저 뽑아 스타일 입히기 테스트). 경로 1(고기 · 때깔) + 오프닝, 약 62초.
# 같은 renders/ 폴더에 쓰므로 나중에 RENDER.bat을 돌리면 이 컷들은 건너뜀.
FRONT = {"mart": ["S0-1", "S0-2", "S1-1", "S1-3", "MA-1", "M1-1", "M1-2", "K0a-1", "K0-1", "K1-1", "K2-1a", "K2a-1"]}
names = {c["cut"] for c in cuts}
front = [c for c in FRONT.get(scene, []) if c in names]
jobs = [("RENDER.bat", ""), ("TEST.bat", "--test")] + ([("FRONT.bat", " ".join(front))] if front else [])
for fn, args in jobs:
    with open(os.path.join(out, fn), "w", encoding="ascii", newline="\r\n") as f:
        f.write(BAT.replace("__BLEND__", os.path.basename(blend)).replace("__ARGS__", args))

for f in os.listdir(out):   # Blender가 저장할 때 남기는 예전 파일(.blend1)은 넣지 않음
    if f.endswith(".blend1"): os.remove(os.path.join(out, f))
zp = shutil.make_archive(os.path.join(root, "Art", "Handoff", name), "zip", os.path.join(root, "Art", "Handoff"), name)
print("FRONT", len(front), "cuts", sum(c["frames"] for c in cuts if c["cut"] in front), "frames", " ".join(front), flush=True)
print("BUNDLE_DONE", out, zp, f"{os.path.getsize(zp) / 1e6:.1f}MB", len(cuts), "cuts", sum(c["frames"] for c in cuts), "frames", flush=True)
