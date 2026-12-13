"""컷마다 화면에 나오는 사람(기둥 사람) 목록 (12/11 저녁, 밤 2판).
  blender -b <기둥 렌더 blend> --python Tools/blender_people_in_cuts.py -- <장면>
결과: Art/Blender/previz/<장면>_people_in_cuts.json
  {컷: {"staff_butcher": {"frac": 보인 비율, "t0": 처음 보인 초, "t1": 마지막 초, "side": "left|center|right", "boxes": [[초, x0, y0, x1, y1], ...]}, ...}}
  상자는 화면 비율(0~1, 위가 0). 렌더 위에 이름표를 그려 확인할 때 씀 (Tools/people_check_sheets.py)

왜: K3-1 두 번째 생성에서 계산원을 문장 · 시트에서 빼먹어 계산원이 노란 기둥 그대로 나옴.
손으로 고르지 않고, 컷의 0.25초마다 PILLAR_* 의 몸 세 점 중 하나가 카메라 화면 안에 있고,
카메라에서 쏜 광선이 다른 물체에 막히지 않고, 숨겨지지 않았는지 잰다.
같은 색 기둥(손님 = 파랑)이 여럿이면 문장에서 화면 위치 · 나오는 때로 가른다 (렌더 색을 바꾸면 전부 다시 렌더해야 해서).
"""
import bpy, json, os, sys
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Vector

scene_name = sys.argv[sys.argv.index("--") + 1]
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
cuts = json.load(open(os.path.join(ROOT, "Art", "Blender", "previz", f"{scene_name}_previz_cuts.json"), encoding="utf-8"))
s = bpy.context.scene; cam = s.camera
FPS = s.render.fps / s.render.fps_base
pills = [o for o in bpy.data.objects if o.name.startswith("PILLAR_") and o.type == "MESH"]
out = {}
for c in cuts:
    f0, n = c["frame"], c["frames"]
    frames = list(range(f0, f0 + n, 6)) or [f0]
    rec = {}
    for f in frames:
        s.frame_set(f); dg = bpy.context.evaluated_depsgraph_get()
        cp = cam.matrix_world.translation
        for p in pills:
            if p.hide_render: continue
            pts = [p.matrix_world @ Vector(v) for v in p.bound_box]
            lo = Vector([min(q[i] for q in pts) for i in range(3)]); hi = Vector([max(q[i] for q in pts) for i in range(3)])
            ctr = (lo + hi) / 2
            if (ctr - cp).length > 22: continue
            ok = False
            for k in (0.35, 0.65, 0.92):
                q = Vector((ctr.x, ctr.y, lo.z + (hi.z - lo.z) * k))
                v = world_to_camera_view(s, cam, q)
                if v.z > 0.1 and -0.02 <= v.x <= 1.02 and -0.02 <= v.y <= 1.02:
                    d = q - cp
                    hit, _, _, _, obj, _ = s.ray_cast(dg, cp, d.normalized(), distance=d.length + 0.3)
                    if hit and obj is not None and obj.name == p.name:
                        ok = True; break
            if not ok: continue
            vs = [world_to_camera_view(s, cam, q) for q in pts]
            vs = [v for v in vs if v.z > 0.05]
            if not vs: continue
            x0 = max(0.0, min(v.x for v in vs)); x1 = min(1.0, max(v.x for v in vs))
            y0 = max(0.0, 1 - max(v.y for v in vs)); y1 = min(1.0, 1 - min(v.y for v in vs))
            r = rec.setdefault(p.name[7:], [])
            r.append([round((f - f0) / FPS, 2), round(x0, 3), round(y0, 3), round(x1, 3), round(y1, 3)])
    res = {}
    for nm, bx in sorted(rec.items()):
        cx = sum((b[1] + b[3]) / 2 for b in bx) / len(bx)
        res[nm] = {"frac": round(len(bx) / len(frames), 2), "t0": bx[0][0], "t1": bx[-1][0],
                   "side": "left" if cx < 0.38 else ("right" if cx > 0.62 else "center"), "boxes": bx}
    out[c["cut"]] = res
    print("PEOPLE", c["cut"], {k: (v["frac"], v["side"]) for k, v in res.items()}, flush=True)
dst = os.path.join(ROOT, "Art", "Blender", "previz", f"{scene_name}_people_in_cuts.json")
json.dump(out, open(dst, "w", encoding="utf-8"), ensure_ascii=False)
print("PEOPLE_DONE", len(out), dst, flush=True)
