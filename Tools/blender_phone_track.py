"""전화 컷에서 손에 든 폰 화면의 자리를 프레임마다 뽑는다 (12/9).

왜: 12/8 밤에 공용 폰 근접 컷(K0-1)을 빼면서 Unity 통화 화면(LowerScreen의 callCut = "K0-1")이 한 번도 안 나오게 됨.
지금은 결과가 끝난 자리마다 다른 출발 컷(K0a-1 ~ K0m-2)에서 걸으며 폰을 든다. 그 폰 화면 위에 Unity가 통화 화면
(시계 3:39 · 부재중 전화 2통 · 민수)을 겹치려면 화면 네 귀퉁이가 영상 어디에 있는지 알아야 한다.

  blender -b Art/Blender/previz/mart_previz.blend --python Tools/blender_phone_track.py
결과: Art/Blender/previz/mart_phone_track.json
  {컷: [[t, cx, cy, w, h, rot], ...]}  t = 컷 안의 위치 0~1, cx · cy = 화면 가운데 (영상 0~1, 왼쪽 아래 (0,0)),
  w · h = 화면 폭 · 높이 (영상 폭 · 높이에 대한 비율), rot = 화면 세로축이 위쪽에서 돈 각도(도, 반시계 +).
  폰이 안 보이거나 화면이 뒤를 보면 그 프레임은 뺀다. build_flow.py가 flow.json의 phone_track으로 넣는다.
"""
import bpy, json, math, os
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Vector

CUTS = ("K0a-1", "K0b-1", "K0c-1", "K0d-1", "K0e-1", "K0f-1", "K0g-1", "K0h-1", "K0i-1", "K0j-1",
        "K0k-1", "K0k-1k", "K0k-2", "K0k-3", "K0l-1", "K0l-2", "K0m-1", "K0m-2", "K1-1", "K1-1a", "K1-1k", "K1-1m", "K1-1n")
STEP = 2      # 프레임 간격 (24fps → 12fps 표본, Unity가 사이를 이음)

sc = bpy.context.scene
root = os.path.dirname(os.path.dirname(os.path.dirname(os.path.dirname(bpy.data.filepath))))
name = os.path.basename(bpy.data.filepath).split("_")[0]
table = json.load(open(os.path.join(os.path.dirname(bpy.data.filepath), f"{name}_previz_cuts.json"), encoding="utf-8"))
rows = table if isinstance(table, list) else table.get("cuts", [])
span = {r["cut"]: (r["frame"], r["frames"]) for r in rows}
phones = [o for o in bpy.data.objects if o.name.startswith("HELD_phone") and o.parent is None]
# HELD 묶음은 뷰포트에서 꺼져 있어 스크립트에서는 위치가 계산되지 않음 (렌더만 계산). 뽑는 동안만 켬 (저장 안 함)
def _on(lc):
    lc.exclude = False; lc.hide_viewport = False; lc.collection.hide_viewport = False
    for ch in lc.children: _on(ch)
_on(bpy.context.view_layer.layer_collection)
for o in bpy.data.objects:
    if o.name.startswith("HELD_phone"): o.hide_viewport = False; o.hide_set(False)


def screen_of(root_obj):
    return next((c for c in root_obj.children_recursive if c.type == "MESH" and c.name.endswith("_screen")), None)


def corners(o):
    me = o.data; mw = o.matrix_world
    xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; z = max(v.co.z for v in me.vertices)
    x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
    return [mw @ Vector(p) for p in ((x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z))], mw.to_3x3() @ Vector((0, 0, 1))


out = {}
cam = sc.camera
aspect = sc.render.resolution_x / sc.render.resolution_y
for cut in CUTS:
    if cut not in span: continue
    f0, n = span[cut]; track = []
    for f in range(f0, f0 + n, STEP):
        sc.frame_set(f)
        for p in phones:
            if p.hide_render: continue
            s = screen_of(p)
            if s is None or s.hide_render: continue
            pts, nrm = corners(s)
            if nrm.dot(cam.matrix_world.translation - pts[0]) <= 0: continue    # 화면이 뒤를 봄
            uv = [world_to_camera_view(sc, cam, q) for q in pts]
            if any(q.z <= 0 for q in uv): continue
            if (pts[1] - pts[0]).length < 1e-4: continue                          # 크기 0으로 숨긴 폰
            c = sum((Vector((q.x, q.y)) for q in uv), Vector((0.0, 0.0))) / 4
            if not (-0.2 < c.x < 1.2 and -0.2 < c.y < 1.2): continue
            bl, br, tr, tl = (Vector((q.x * aspect, q.y)) for q in uv)          # 가로세로 같은 단위로
            w = ((br - bl).length + (tr - tl).length) / 2 / aspect
            h = ((tl - bl).length + (tr - br).length) / 2
            up = ((tl + tr) - (bl + br)) / 2
            rot = math.degrees(math.atan2(-up.x, up.y))
            track.append([round((f - f0) / n, 4), round(c.x, 4), round(c.y, 4), round(w, 4), round(h, 4), round(rot, 2)])
            break
    if track: out[cut] = track
    print("TRACK", cut, len(track), track[0] if track else None, track[-1] if track else None, flush=True)
dst = os.path.join(os.path.dirname(bpy.data.filepath), f"{name}_phone_track.json")
json.dump(out, open(dst, "w", encoding="utf-8"), separators=(",", ":"))
print("TRACK_DONE", dst, len(out))
