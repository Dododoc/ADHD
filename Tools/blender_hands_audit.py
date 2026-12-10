"""손 점검표 (12/10): 1인칭 손이 화면에 보이는 컷마다 한 장씩 렌더해 모아 본다. 파일은 저장하지 않는다.

왜: 영상 편집 모델은 렌더의 손 모양을 그대로 따른다 (S0-2: 폰 뒤로 편 손가락 두 개가 막대처럼 그대로 나옴).
뽑기 전에 손 자세(폰 쥐기 · 카트 잡기 · 물건 들기)가 어색한 컷을 한눈에 찾는다.

  blender -b Art/Blender/previz/mart_previz.blend --python Tools/blender_hands_audit.py [-- 컷ID ...]
  → Art/Video/previz/hands_audit/<컷>.png (480x270), hands_audit.json (컷 · 프레임 · 보이는 손)
  → python으로 묶음: Art/Video/previz/hands_audit/sheet_*.png
"""
import bpy, json, os, sys
from bpy_extras.object_utils import world_to_camera_view

s = bpy.context.scene
root = os.path.abspath(os.path.join(os.path.dirname(bpy.data.filepath), "..", "..", ".."))
scene = os.path.basename(bpy.data.filepath).split("_previz")[0]
cuts = json.load(open(os.path.join(os.path.dirname(bpy.data.filepath), f"{scene}_previz_cuts.json"), encoding="utf-8"))
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if argv: cuts = [c for c in cuts if c["cut"] in argv]
out = os.path.join(root, "Art", "Video", "previz", "hands_audit"); os.makedirs(out, exist_ok=True)

rig = bpy.data.objects["FP_rig"]
cam = s.camera
BONES = [b for b in ("wrist.L", "wrist.R", "finger3-3.L", "finger3-3.R", "thumb3.L", "thumb3.R") if b in rig.pose.bones] or ["wrist.L", "wrist.R"]


def visible_pts(f):
    s.frame_set(f)
    n = 0; sides = set()
    for b in BONES:
        p = rig.matrix_world @ rig.pose.bones[b].head
        v = world_to_camera_view(s, cam, p)
        if 0.02 < v.x < 0.98 and 0.0 < v.y < 0.98 and v.z > 0:
            n += 1; sides.add(b[-1])
    return n, sorted(sides)


r = s.render
r.resolution_x, r.resolution_y, r.resolution_percentage = 1920, 1080, 25
try: s.eevee.taa_render_samples = 8
except Exception: pass
r.image_settings.file_format = "PNG"

rows = []
for c in cuts:
    best = None
    for f in range(c["frame"], c["frame"] + c["frames"], 6):
        n, sides = visible_pts(f)
        if n and (best is None or n > best[1]): best = (f, n, sides)
    if not best: continue
    s.frame_set(best[0]); r.filepath = os.path.join(out, f"{c['cut']}.png")
    bpy.ops.render.render(write_still=True)
    rows.append({"cut": c["cut"], "frame": best[0], "pts": best[1], "sides": best[2]})
    print("HAND", c["cut"], best, flush=True)
json.dump(rows, open(os.path.join(out, "hands_audit.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("HANDS_AUDIT_DONE", len(rows), "of", len(cuts), flush=True)
