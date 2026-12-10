"""컷마다 화면에 보이는 사람 목록 (12/9, 인물 시트를 만들 '두 컷 이상 나오는 사람'을 고르려고).

실행: blender -b Art/Blender/previz/{mart|camp}_previz.blend --python Tools/blender_people_check.py
결과: Art/Renders/paths/{scene}_people.json
  people[이름] = {"cuts": {컷: {"sec": 보인 초, "max_h": 화면 높이 대비 최대 키(0~1), "front_sec": 얼굴이 카메라 쪽(정면 ±60도)인 초}}, "n_cuts": 컷 수}
보임 판정: 머리 · 가슴 · 무릎 세 점 중 하나라도 화면 안 · 카메라 앞에 있고, 카메라에서 그 점까지 가리는 물체가 없음 (자기 몸은 통과).
정면: 사람 뿌리(빈 객체 또는 몸 메시의 부모)의 -y가 앞 (blender_previz._actors와 같은 약속).
"""
import bpy, json, os, re, math
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view

s = bpy.context.scene
blend = bpy.data.filepath
scene = "mart" if "mart" in os.path.basename(blend) else "camp"
root = os.path.dirname(os.path.dirname(os.path.dirname(os.path.dirname(blend))))
cuts = json.load(open(os.path.join(os.path.dirname(blend), f"{scene}_previz_cuts.json"), encoding="utf-8"))

PAT = re.compile(r"^(CHR_[A-Za-z0-9]+(?:_[a-z]+[0-9]*)?|VAR_(?:friendnear|freach|fside|fsit)|CARDAY\d_man\d)")
PARTS = re.compile(r"_(skin|hair|top|shoes|pants|body|eyes?|brows?|lashes|teeth|tongue)(_.*)?$")


def group_of(name):
    if not PAT.match(name): return None
    g = PARTS.sub("", name)
    return g if g != name or name.startswith("CARDAY") else None


groups = {}
for o in bpy.data.objects:
    if o.type != "MESH": continue
    g = group_of(o.name)
    if g: groups.setdefault(g, []).append(o)
groups = {g: obs for g, obs in groups.items() if any("skin" in o.name for o in obs)}
print("GROUPS", sorted(groups), flush=True)


def root_of(g, obs):
    r = bpy.data.objects.get(g)
    if r: return r
    p = obs[0].parent
    return p if p else obs[0]


STEP = 6   # 0.25초
out = {}
cam = s.camera
for c in cuts:
    cid = c["cut"]
    for f in range(c["frame"], c["frame"] + c["frames"], STEP):
        s.frame_set(f)
        dg = bpy.context.evaluated_depsgraph_get()
        cam = s.camera
        co = cam.matrix_world.translation
        for g, obs in groups.items():
            vis = [o for o in obs if o.visible_get() and not o.hide_render]
            if not vis: continue
            pts = []
            for o in vis:
                ev = o.evaluated_get(dg)
                pts += [ev.matrix_world @ Vector(b) for b in ev.bound_box]
            z0 = min(p.z for p in pts); z1 = max(p.z for p in pts)
            cx = sum(p.x for p in pts) / len(pts); cy = sum(p.y for p in pts) / len(pts)
            if z1 - z0 < 0.3: continue
            head = Vector((cx, cy, z1 - 0.1)); chest = Vector((cx, cy, z0 + (z1 - z0) * 0.7)); knee = Vector((cx, cy, z0 + 0.45))
            seen = False
            names = {o.name for o in obs}
            for p in (head, chest, knee):
                v = world_to_camera_view(s, cam, p)
                if not (0 <= v.x <= 1 and 0 <= v.y <= 1 and v.z > 0.05): continue
                d = p - co; L = d.length
                hit, loc, n, i, ob, _ = s.ray_cast(dg, co, d.normalized(), distance=L)
                if not hit or ob.name in names or (loc - co).length > L - 0.15:
                    seen = True; break
            if not seen: continue
            top = world_to_camera_view(s, cam, Vector((cx, cy, z1))); bot = world_to_camera_view(s, cam, Vector((cx, cy, z0)))
            h = min(1.0, abs(top.y - bot.y)) if top.z > 0 and bot.z > 0 else 1.0
            r = root_of(g, obs)
            fwd = (r.matrix_world.to_3x3() @ Vector((0, -1, 0))); fwd.z = 0
            tc = co - Vector((cx, cy, co.z)); tc.z = 0
            front = fwd.length > 1e-6 and tc.length > 1e-6 and fwd.normalized().dot(tc.normalized()) > math.cos(math.radians(60))
            e = out.setdefault(g, {}).setdefault(cid, {"sec": 0.0, "max_h": 0.0, "front_sec": 0.0})
            e["sec"] += STEP / 24; e["max_h"] = max(e["max_h"], round(h, 2))
            if front: e["front_sec"] += STEP / 24
    print("PEOPLE_CUT", cid, flush=True)

res = {"scene": scene, "people": {}}
for g, cs in sorted(out.items()):
    cs = {k: {kk: round(vv, 2) for kk, vv in v.items()} for k, v in cs.items() if v["sec"] >= 0.5}
    if cs: res["people"][g] = {"n_cuts": len(cs), "cuts": cs}
p = os.path.join(root, "Art", "Renders", "paths", f"{scene}_people.json")
json.dump(res, open(p, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("PEOPLE_DONE", scene, {g: v["n_cuts"] for g, v in res["people"].items()}, flush=True)
