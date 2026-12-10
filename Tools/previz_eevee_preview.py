"""전달 전 실제 렌더 엔진(Eevee) 미리보기 (12/10). 팀원 PC 렌더와 같은 설정(render_cuts.py)으로 컷마다 3장(10% · 50% · 90%)을 작게 렌더.
렌더 묶음과 같게 폰 화면을 끈다(make_bundle.py의 같은 부분을 그대로 실행). 파일은 저장하지 않는다.

  blender -b Art/Blender/previz/mart_previz.blend --python Tools/previz_eevee_preview.py [-- 컷 ...]
결과: Art/Video/previz/eevee/<장면>/<컷>_<0|1|2>.png  →  python Tools/contact_sheet.py로 묶음
"""
import bpy, json, os, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
s = bpy.context.scene
scene = os.path.basename(bpy.data.filepath).split("_previz")[0]
only = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
src = open(os.path.join(ROOT, "Tools", "handoff", "make_bundle.py"), encoding="utf-8").read()
exec("#" + src.split("# 12/10: 렌더에서는 폰 화면을")[1].split("bpy.ops.file.pack_all()")[0])
cuts = json.load(open(os.path.join(ROOT, "Art", "Blender", "previz", f"{scene}_previz_cuts.json"), encoding="utf-8"))
out = os.path.join(ROOT, "Art", "Video", "previz", "eevee", scene); os.makedirs(out, exist_ok=True)
r = s.render
r.resolution_x, r.resolution_y, r.resolution_percentage = 1280, 720, 50
r.use_motion_blur = False
s.eevee.taa_render_samples = 8
r.image_settings.media_type = "IMAGE"; r.image_settings.file_format = "PNG"
for c in cuts:
    if only and c["cut"] not in only: continue
    for k, u in enumerate((0.1, 0.5, 0.9)):
        s.frame_set(c["frame"] + int(round((c["frames"] - 1) * u)))
        r.filepath = os.path.join(out, f"{c['cut']}_{k}.png")
        bpy.ops.render.render(write_still=True)
    print("EEVEE_CUT", c["cut"], flush=True)
print("EEVEE_DONE", scene, flush=True)
