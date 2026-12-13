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
name = f"{scene}_render_{os.environ.get('BUNDLE_TAG', '1211')}"   # 12/12: BUNDLE_TAG로 날짜를 바꿈   # 12/10: 날짜를 붙여 예전 묶음과 섞이지 않게 (예전 것은 지움)
out = os.path.join(root, "Art", "Handoff", name)
os.makedirs(out, exist_ok=True)

cuts_path = os.path.join(os.path.dirname(bpy.data.filepath), f"{scene}_previz_cuts.json")
cuts = json.load(open(cuts_path, encoding="utf-8"))
t = bpy.data.texts.get("previz_cuts.json") or bpy.data.texts.new("previz_cuts.json")
t.clear(); t.write(json.dumps({"scene": scene, "cuts": cuts}, ensure_ascii=False, indent=1))

# 12/10: 렌더에서는 폰 화면을 끈 상태로 (목록은 Unity가 폰을 쓰는 동안만 위에 띄움). 묶음에만 적용, 프리비즈 원본은 그대로
off = bpy.data.materials.get("HELD_screen_off") or bpy.data.materials.new("HELD_screen_off")
off.use_nodes = True
bsdf = next(n for n in off.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
bsdf.inputs["Base Color"].default_value = (0.012, 0.013, 0.016, 1); bsdf.inputs["Roughness"].default_value = 0.25
off.diffuse_color = (0.012, 0.013, 0.016, 1)
n_off = 0
for r in [o for o in bpy.data.objects if o.name.startswith("HELD_phone") and o.parent is None]:
    for c in r.children:
        if c.name.endswith("_screen"):
            c.data = c.data.copy(); c.data.materials.clear(); c.data.materials.append(off); n_off += 1
        elif not c.name.endswith("_body"):
            c.location.z = 0.0   # 화면 위 글자 · 칸을 몸체 안으로 넣어 안 보이게
print("PHONE_SCREEN_OFF", n_off, flush=True)

bpy.ops.file.pack_all()
s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = 1280, 720, 100
blend = os.path.join(out, f"{scene}_previz_render.blend")
bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True, copy=True)

shutil.copy2(os.path.join(tools, "render_cuts.py"), os.path.join(out, "render_cuts.py"))
# 12/9: 장면 공통 틀(GPT_안내문_틀.md)의 __PLACE__ · __DIR__ · __N__ · __MIN__을 채움. 틀이 없으면 예전처럼 장면별 문서를 복사
tpl = os.path.join(tools, "GPT_안내문_틀.md")
doc = os.path.join(tools, f"GPT_안내문_{scene}.md")
if os.path.exists(tpl):
    body = open(tpl, encoding="utf-8").read()
    for k, v in {"__PLACE__": {"mart": "마트", "camp": "캠핑장"}.get(scene, scene), "__DIR__": name, "__N__": str(len(cuts)),
                 "__MIN__": str(round(sum(c["frames"] for c in cuts) / 24 / 60))}.items():
        body = body.replace(k, v)
    open(os.path.join(out, "GPT_안내문.md"), "w", encoding="utf-8").write(body)
elif os.path.exists(doc):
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
FRONT = {}   # 12/9: 이번에는 전체를 한 번에. 예전 앞부분 목록: {"mart": ["S0-1", "S0-2", "S1-1", "S1-3", "MA-1", "M1-1", "M1-2", "K0a-1", "K1-1a", "K2-1a", "K2a-1", "K3-1a"]}  # 12/8 밤 2차: K0-1 뺌, 카트를 보다 고개를 드는 K3-1a를 넣음
names = {c["cut"] for c in cuts}
front = [c for c in FRONT.get(scene, []) if c in names]
jobs = [("RENDER.bat", ""), ("TEST.bat", "--test")] + ([("FRONT.bat", " ".join(front))] if front else [])
fix = [c for c in os.environ.get("BUNDLE_FIX", "").split() if c in names]   # 12/12: 고친 컷만 렌더하는 FIX<날짜>.bat
if fix: jobs.append((f"FIX{os.environ.get('BUNDLE_TAG', '')}.bat", " ".join(fix)))
for fn, args in jobs:
    with open(os.path.join(out, fn), "w", encoding="ascii", newline="\r\n") as f:
        f.write(BAT.replace("__BLEND__", os.path.basename(blend)).replace("__ARGS__", args))

for f in os.listdir(out):   # Blender가 저장할 때 남기는 예전 파일(.blend1)은 넣지 않음
    if f.endswith(".blend1"): os.remove(os.path.join(out, f))
zp = shutil.make_archive(os.path.join(root, "Art", "Handoff", name), "zip", os.path.join(root, "Art", "Handoff"), name)
print("FIX", len(fix), "cuts", sum(c["frames"] for c in cuts if c["cut"] in fix), "frames", " ".join(fix), flush=True)
print("FRONT", len(front), "cuts", sum(c["frames"] for c in cuts if c["cut"] in front), "frames", " ".join(front), flush=True)
print("BUNDLE_DONE", out, zp, f"{os.path.getsize(zp) / 1e6:.1f}MB", len(cuts), "cuts", sum(c["frames"] for c in cuts), "frames", flush=True)
