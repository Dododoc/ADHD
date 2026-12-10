"""구운 프리비즈 자동 점검 (12/10). 실제 키프레임 움직임을 따라가며 뚫림 · 튐 · 갑자기 나타남을 숫자로 잡는다. 파일은 저장하지 않는다.

  blender -b Art/Blender/previz/mart_previz.blend --python Tools/previz_check.py [-- 컷 ...]
결과: Art/Video/previz/check_<장면>.json, 줄마다 "CHECK <컷> <종류> ..." 출력

검사 (0.25초 = 6프레임 간격, JUMP · POP은 모든 프레임)
  CART_HIT     카트 몸체(바구니 · 손잡이 · 바퀴)가 장면 물건과 겹침 (바닥 · 카트 속 물건 · 든 물건 · 팔 제외)
  CART_PERSON  카트 몸체가 사람과 겹침
  PERSON_HIT   컷 안에서 움직이는 사람이 물건이나 다른 사람과 겹침 (가만히 앉은 사람과 의자는 검사 안 함)
  CAM_CLOSE    눈(카메라)에서 가장 가까운 물건이 CAM_MIN m 안 (사람 포함, 카트 · 든 물건 · 팔 제외)
  JUMP         한 프레임 사이 카메라 이동 > JUMP_M m 또는 회전 > JUMP_DEG 도 (컷 경계 제외)
  POP          컷 첫 프레임이 아닌 곳에서 사람(CHR_)이 켜지거나 꺼짐
"""
import bpy, json, math, os, sys
from mathutils import Vector, Quaternion
from mathutils.bvhtree import BVHTree
from bpy_extras import anim_utils
from bpy_extras.object_utils import world_to_camera_view

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
STEP = 6
CAM_MIN = 0.15
JUMP_M, JUMP_DEG = 0.12, 6.0
SKIP_PRE = ("HELD_", "FP_", "SET_floor", "SET_ceiling", "PROP_friendmeat", "PROP_friendhand")

s = bpy.context.scene
scene = os.path.basename(bpy.data.filepath).split("_previz")[0]
cuts = json.load(open(os.path.join(ROOT, "Art", "Blender", "previz", f"{scene}_previz_cuts.json"), encoding="utf-8"))
only = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
cam = s.camera
cart = bpy.data.objects.get("PROP_cart")
cart_body = [o for o in (cart.children_recursive if cart else []) if o.type == "MESH" and o.name.startswith("PROP_cart_")]
cart_fam = set([cart.name] + [o.name for o in cart.children_recursive]) if cart else set()


def top(o):
    while o.parent: o = o.parent
    return o


def fcurves(o):
    ad = o.animation_data
    if not ad or not ad.action: return []
    a = ad.action
    try:
        return list(a.fcurves)
    except AttributeError:
        cb = anim_utils.action_get_channelbag_for_slot(a, ad.action_slot)
        return list(cb.fcurves) if cb else []


_HIDDEN_COLL = None


def visible(o):
    global _HIDDEN_COLL
    if _HIDDEN_COLL is None:   # 묶음 숨김은 키가 없어 한 번만 계산 (users_collection은 매우 느림)
        _HIDDEN_COLL = set()
        for c in bpy.data.collections:
            if c.hide_render: _HIDDEN_COLL.update(x.name for x in c.all_objects)
    return not o.hide_render and o.name not in _HIDDEN_COLL


def aabb(vs):
    return (Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs))),
            Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs))))


def bb_hit(a, b, pad=0.0):
    return all(a[0][i] - pad <= b[1][i] and b[0][i] - pad <= a[1][i] for i in range(3))


_cache = {}
_bb = {}
MOVERS = set()   # 위치 · 회전 키가 있는 물체와 그 자식 (나머지는 한 번 잰 값을 계속 씀)


def _find_movers():
    for o in bpy.data.objects:
        if any(f.data_path in ("location", "rotation_euler", "rotation_quaternion", "scale") for f in fcurves(o)):
            MOVERS.add(o.name); MOVERS.update(c.name for c in o.children_recursive)


def tree(o, dg):
    """세계 좌표 BVH와 AABB. 움직이지 않으면 재사용 (위치 · 뼈대 변형이 바뀌면 다시 만듦)."""
    deform = any(m.type == "ARMATURE" for m in o.modifiers)
    key = (o.name, tuple(round(v, 3) for row in o.matrix_world for v in row) if o.name in MOVERS else 0, s.frame_current if deform else 0)
    t = _cache.get(o.name)
    if t and t[0] == key: return t[1], t[2]
    oe = o.evaluated_get(dg); me = oe.to_mesh()
    mw = oe.matrix_world
    vs = [mw @ v.co for v in me.vertices]; ps = [tuple(p.vertices) for p in me.polygons]
    oe.to_mesh_clear()
    if not vs or not ps:
        _cache[o.name] = (key, None, None); return None, None
    bt = BVHTree.FromPolygons(vs, ps, all_triangles=False); bb = aabb(vs)
    _cache[o.name] = (key, bt, bb)
    return bt, bb


def bb_only(o):
    """정적 물체 AABB (후보 고르기용, 빠름)."""
    if o.name not in MOVERS and o.name in _bb: return _bb[o.name]
    vs = [o.matrix_world @ Vector(c) for c in o.bound_box]
    _bb[o.name] = aabb(vs); return _bb[o.name]


def in_view(p, pad=0.05):
    v = world_to_camera_view(s, cam, p)
    return v.z > 0 and -pad <= v.x <= 1 + pad and -pad <= v.y <= 1 + pad


def bb_in_view(bb):
    lo, hi = bb
    pts = [Vector((x, y, z)) for x in (lo.x, hi.x) for y in (lo.y, hi.y) for z in (lo.z, hi.z)] + [(lo + hi) / 2]
    return any(in_view(p, 0.0) for p in pts)


def overlap(a, b):
    return bool(a.overlap(b))


_find_movers()
meshes = [o for o in bpy.data.objects if o.type == "MESH"]
people_roots = {top(o).name for o in meshes if top(o).name.startswith("CHR_")}
results = []
for c in cuts:
    cid = c["cut"]
    if only and cid not in only: continue
    f0, n = c["frame"], c["frames"]
    issues = []

    def add(t, kind, what, hit=None):
        key = (kind, what)
        for it in issues:
            if (it["kind"], it["what"]) == key:
                it["t"][1] = t; it["n"] += 1
                if hit and hit not in it["hits"] and len(it["hits"]) < 4: it["hits"].append(hit)
                return
        issues.append({"kind": kind, "what": what, "t": [t, t], "n": 1, "hits": [hit] if hit else []})

    # JUMP: 카메라 키를 프레임마다
    fc = {(f.data_path, f.array_index): f for f in fcurves(cam)}
    prev = None
    for i in range(n):
        fr = f0 + i
        loc = Vector([fc[("location", j)].evaluate(fr) for j in range(3)]) if ("location", 0) in fc else None
        q = Quaternion([fc[("rotation_quaternion", j)].evaluate(fr) for j in range(4)]) if ("rotation_quaternion", 0) in fc else None
        if loc is not None and q is not None:
            q.normalize()
            if prev:
                dm = (loc - prev[0]).length; da = math.degrees(q.rotation_difference(prev[1]).angle)
                if da > 180: da = 360 - da
                if dm > JUMP_M or da > JUMP_DEG:
                    add(round(i / 24, 2), "JUMP", f"{dm:.2f}m {da:.1f}deg")
            prev = (loc, q)
    # POP: 사람 숨김 키가 컷 안쪽에서 바뀜
    for rn in people_roots:
        r = bpy.data.objects[rn]
        for o in [r] + list(r.children_recursive):
            for f in fcurves(o):
                if f.data_path != "hide_render": continue
                for k in f.keyframe_points:
                    fr = int(round(k.co.x))
                    if f0 < fr < f0 + n:
                        before = f.evaluate(fr - 1)
                        if (before > 0.5) != (k.co.y > 0.5):
                            add(round((fr - f0) / 24, 2), "POP", f"{rn} {'off' if k.co.y > 0.5 else 'on'}")
                break
    # 겹침 · 카메라 거리: 6프레임마다
    root_pos0 = {}
    for i in list(range(0, n, STEP)) + ([n - 1] if (n - 1) % STEP else []):
        fr = f0 + i; t = round(i / 24, 2)
        s.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
        vis = [o for o in meshes if visible(o)]
        stat, ppl = [], {}
        for o in vis:
            if o.name in cart_fam or o.name.startswith(SKIP_PRE): continue
            r = top(o)
            if r.name.startswith("CHR_"): ppl.setdefault(r.name, []).append(o)
            elif r.name not in cart_fam: stat.append(o)
        for rn in ppl:
            p = bpy.data.objects[rn].matrix_world.translation.copy()
            root_pos0.setdefault(rn, p)
        moving = {rn for rn in ppl if (bpy.data.objects[rn].matrix_world.translation - root_pos0[rn]).length > 0.02}
        sbb = {o.name: bb_only(o) for o in stat}
        # 카트
        cb = [o for o in cart_body if visible(o)]
        for co in cb:
            ct, cbb = tree(co, dg)
            if not ct: continue
            for o in stat:
                if bb_hit(cbb, sbb[o.name]):
                    st, _ = tree(o, dg)
                    if st and overlap(ct, st): add(t, "CART_HIT", "cart", top(o).name)
            for rn, parts in ppl.items():
                for o in parts:
                    pt, pbb = tree(o, dg)
                    if pt and bb_hit(cbb, pbb) and overlap(ct, pt): add(t, "CART_PERSON", rn, o.name.replace(rn + "_", "")); break
        # 움직이는 사람
        for rn in moving:
            for o in ppl[rn]:
                pt, pbb = tree(o, dg)
                if not pt: continue
                if not bb_in_view(pbb): continue   # 화면 밖에서 뚫는 것은 안 보임
                for so in stat:
                    if bb_hit(pbb, sbb[so.name]):
                        st, _ = tree(so, dg)
                        if st and overlap(pt, st): add(t, "PERSON_HIT", rn, top(so).name)
                for rn2, parts2 in ppl.items():
                    if rn2 == rn: continue
                    for o2 in parts2:
                        p2, b2 = tree(o2, dg)
                        if p2 and bb_hit(pbb, b2) and overlap(pt, p2): add(t, "PERSON_HIT", rn, rn2); break
        # 카메라 거리
        cp = cam.matrix_world.translation
        best = (9.0, None)
        near = [o for o in stat if bb_hit((cp, cp), sbb[o.name], CAM_MIN)] + \
               [o for parts in ppl.values() for o in parts if bb_hit((cp, cp), tree(o, dg)[1] or (Vector((9e9,) * 3), Vector((-9e9,) * 3)), CAM_MIN)]
        for o in near:
            bt, _ = tree(o, dg)
            if not bt: continue
            hit = bt.find_nearest(cp, CAM_MIN)
            if hit and hit[0] is not None and hit[3] < best[0]: best = (hit[3], top(o).name)
        if best[1]: add(t, "CAM_CLOSE", f"{best[1]} {best[0]:.2f}m")
    for it in issues:
        print("CHECK", cid, it["kind"], it["what"], f"t={it['t'][0]}-{it['t'][1]}s", f"x{it['n']}", ",".join(it["hits"]), flush=True)
    results.append({"cut": cid, "issues": issues})
    print("CHECK_CUT", cid, len(issues), flush=True)
out = os.path.join(ROOT, "Art", "Video", "previz", f"check_{scene}.json")
json.dump(results, open(out, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("CHECK_DONE", scene, sum(1 for r in results if r["issues"]), "cuts with issues", flush=True)
