"""촬영 가이드 영상 (12/11): shots.json의 컷마다 프리비즈를 작게 렌더 → Art/Mocap/guide/<컷>/f_####.jpg (mp4는 make_guides.sh가 묶음)
  blender -b Art/Blender/previz/mart_previz.blend --python Tools/phone_mocap/render_guides.py [-- 컷 ...]
폰 녹화가 섞이지 않도록 PREVIZ_NO_MOCAP=1로 구운 장면에서 돌린다."""
import bpy, json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
s = bpy.context.scene
cuts = {c["cut"]: c for c in json.load(open(os.path.join(ROOT, "Art/Blender/previz/mart_previz_cuts.json"), encoding="utf-8"))}
want = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [x["cut"] for x in json.load(open(os.path.join(HERE, "shots.json"), encoding="utf-8"))]
r = s.render; r.resolution_x, r.resolution_y, r.resolution_percentage = 1280, 720, 50
try: s.eevee.taa_render_samples = 1
except Exception: pass
r.image_settings.file_format = "JPEG"
for cid in want:
    c = cuts.get(cid)
    if not c or os.path.exists(os.path.join(ROOT, "Art/Mocap/guide", cid + ".mp4")): print("SKIP", cid, flush=True); continue
    out = os.path.join(ROOT, "Art/Mocap/guide", cid); os.makedirs(out, exist_ok=True)
    s.frame_start = c["frame"]; s.frame_end = c["frame"] + c["frames"] - 1; r.filepath = out + "/f_"
    bpy.ops.render.render(animation=True); print("GUIDE", cid, c["frame"], flush=True)
