import os
"""사람 마네킹을 기둥 사람으로 바꾸기 (12/11, 유튜브 프리비즈 방식).
12/11 저녁: 원기둥만으로는 영상 모델이 사람으로 안 읽음(K3-1 계산원이 노란 기둥 그대로 나옴) →
둥근 몸통(옷 색) + 목 + 피부색 머리 + 뒤통수 머리카락. 얼굴 쪽이 보여 어디를 보는지 알 수 있음. 팔 · 다리 · 자세는 없음.
  blender -b <in.blend> --python Tools/blender_pillars.py -- <out.blend>

왜: 렌더 속 사람이 자세가 있는 마네킹이라 영상 모델이 그 자세를 따라 굳음.
기둥(옷 색)은 자리 · 키만 알려 주고 자세가 없으므로, 행동은 프롬프트가 정한다.
- CHR_* 사람마다 메시를 렌더에서 숨기고, 같은 자리 · 키의 원기둥을 세움
- 기둥은 사람의 맨 위 오브젝트(빈 객체)에 붙여서 사람이 움직이면 같이 움직임
- 사람 메시의 보이기/숨기기 키(hide_render)가 있으면 기둥에 그대로 옮김
"""
import bpy, sys, bmesh, math
from mathutils import Vector, Matrix

out = sys.argv[sys.argv.index("--") + 1]
COL = {"staff": (0.95, 0.55, 0.20, 1), "friend": (0.25, 0.55, 0.35, 1), "shopper": (0.35, 0.45, 0.70, 1),
       "skin": (0.92, 0.72, 0.58, 1), "hair": (0.12, 0.08, 0.06, 1),
       # 12/13: 한 화면에 친구 셋이 같이 나오는 캠핑장 — 시트의 윗옷 색으로 누구인지 구분 (렌더의 친구 C 윗옷이 민수와 같은 남색이던 것도 여기서 바로잡힘)
       "minsu": (0.07, 0.11, 0.38, 1), "friend_b": (0.26, 0.38, 0.13, 1), "friend_c": (0.48, 0.07, 0.07, 1),
       # 12/13: 이웃 가족도 옷 색으로 — 연한 흰 원통(shopper 색이 조명에 바램)은 테이블 옆에서 물통 같은 물건으로 읽혀 사람으로 안 바뀌었음
       "nfam0_adult": (0.08, 0.32, 0.30, 1), "nfam0_kid": (0.30, 0.08, 0.45, 1), "nfam1_dad": (0.34, 0.19, 0.09, 1),
       "nfam1_mom": (0.45, 0.22, 0.34, 1), "nfam1_kid": (0.18, 0.22, 0.42, 1)}
mats = {}
for k, c in COL.items():
    m = bpy.data.materials.new("PILLAR_" + k); m.use_nodes = True
    bs = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bs.inputs[0].default_value = c; mats[k] = m
    for nm in ("Emission Color", "Emission"):
        if nm in bs.inputs: bs.inputs[nm].default_value = c
    if "Emission Strength" in bs.inputs: bs.inputs["Emission Strength"].default_value = 0.15 if k == "hair" else 0.6


def vis_curve(o):
    ad = o.animation_data
    if not ad or not ad.action: return None
    for fc in getattr(ad.action, "fcurves", []) or []:
        if fc.data_path == "hide_render": return fc
    try:
        from bpy_extras import anim_utils
        cb = anim_utils.action_get_channelbag_for_slot(ad.action, ad.action_slot)
        for fc in cb.fcurves:
            if fc.data_path == "hide_render": return fc
    except Exception:
        pass
    return None


def facing(root):
    """사람이 보는 방향(바닥 평면). 캐릭터는 로컬 -Y가 앞"""
    f = root.matrix_world.to_3x3() @ Vector((0, -1, 0)); f.z = 0
    return f.normalized() if f.length > 1e-4 else Vector((0, -1, 0))


def person_mesh(name, base, h, fwd, key):
    """바닥 가운데 base, 키 h. 몸통 = 둥근 원기둥(어깨까지), 목, 머리 구, 뒤통수 머리카락"""
    R, HR = 0.2, 0.115
    bm = bmesh.new()
    def add(geom_fn, mat_i, m):
        before = set(bm.faces)
        geom_fn(m)
        for f in bm.faces:
            if f not in before: f.material_index = mat_i
    sh = h - 2 * HR - 0.06                      # 어깨 높이
    add(lambda m: bmesh.ops.create_cone(bm, cap_ends=True, segments=24, radius1=R * 0.9, radius2=R, depth=sh - 0.1, matrix=m),
        0, Matrix.Translation((0, 0, (sh - 0.1) / 2)))
    add(lambda m: bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=8, radius=R, matrix=m),
        0, Matrix.Translation((0, 0, sh - 0.1)) @ Matrix.Diagonal((1, 1, 0.5, 1)))      # 둥근 어깨
    add(lambda m: bmesh.ops.create_cone(bm, cap_ends=True, segments=12, radius1=0.05, radius2=0.05, depth=0.12, matrix=m),
        1, Matrix.Translation((0, 0, sh + 0.02)))                                      # 목
    hc = h - HR
    add(lambda m: bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=12, radius=HR, matrix=m),
        1, Matrix.Translation((0, 0, hc)) @ Matrix.Diagonal((0.92, 1, 1.08, 1)))       # 머리
    add(lambda m: bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=12, radius=HR * 1.06, matrix=m),
        2, Matrix.Translation((0, 0.035, hc + 0.025)) @ Matrix.Diagonal((0.95, 0.95, 1.0, 1)))   # 머리카락: 뒤(+Y)로 밀어 얼굴(-Y)만 드러남
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for k in (key, "skin", "hair"): me.materials.append(mats[k])
    for poly in me.polygons: poly.use_smooth = True
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    ang = math.atan2(fwd.y, fwd.x) - math.atan2(-1, 0)   # 로컬 -Y를 fwd로
    o.matrix_world = Matrix.Translation(base) @ Matrix.Rotation(ang, 4, "Z")
    return o


def _fcurve(o, path, index):
    ad = o.animation_data
    for fc in getattr(ad.action, "fcurves", []) or []:
        if fc.data_path == path and fc.array_index == index: return fc
    from bpy_extras import anim_utils
    cb = anim_utils.action_get_channelbag_for_slot(ad.action, ad.action_slot)
    return next(fc for fc in cb.fcurves if fc.data_path == path and fc.array_index == index)


def idle(p, i):
    """가만히 선 기둥이 굳은 사람으로 읽히지 않게 (12/11 밤, 사용자: 이대로면 정적으로 나옴).
    몸 방향이 천천히 ±12도 바뀌고(주위를 둘러봄), 무게중심이 2~3cm 옮겨 감. 사람마다 위상이 다름."""
    for path, idx, strength, scale in (("delta_rotation_euler", 2, 0.42, 55), ("delta_location", 0, 0.05, 40), ("delta_location", 1, 0.05, 47)):
        p.keyframe_insert(path, index=idx, frame=1)
        fc = _fcurve(p, path, idx)
        m = fc.modifiers.new("NOISE"); m.scale = scale; m.strength = strength; m.phase = 7.3 * i + idx * 3.1; m.blend_type = "REPLACE"


n = 0
def is_person(o):
    """CHR_* 사람, 또는 장면 변형용 VAR_* 중 몸(피부)이 있는 것 (12/11 캠핑장 VAR_fsit)"""
    if o.parent is not None: return False
    if o.name.startswith("CHR_"): return True
    return o.name.startswith("VAR_") and any("_skin" in k.name for k in o.children_recursive)


for root in [o for o in bpy.data.objects if is_person(o)]:
    fam = [root] + list(root.children_recursive)
    meshes = [x for x in fam if x.type in ("MESH", "CURVE")]
    # 자리 · 키 · 보이기 기준은 몸(피부 · 윗옷). 가방 같은 소품을 따르면 사람까지 사라지거나 커짐 (12/11 친구)
    body = [x for x in meshes if ("skin" in x.name or "top_1" in x.name)] or meshes
    pts = [x.matrix_world @ Vector(c) for x in body for c in x.bound_box]
    if not pts: continue
    lo = Vector([min(p[i] for p in pts) for i in range(3)]); hi = Vector([max(p[i] for p in pts) for i in range(3)])
    # 바닥 = 사람 메시 전체의 가장 낮은 곳 (12/11 저녁: 계산원 · 냉장고 손님은 윗옷 메시가 없어 피부만 재서 기둥이 0.95m 공중에 뜸)
    allp = [x.matrix_world @ Vector(c) for x in meshes for c in x.bound_box]
    lo.z = max(-0.05, min(p.z for p in allp))
    h = max(1.2, min(2.0, hi.z - lo.z))
    vc = next((vis_curve(x) for x in body if vis_curve(x)), None)
    base_hidden = all(x.hide_render for x in body)
    for x in meshes:
        if x.animation_data: x.animation_data.action = None   # 숨김 키 제거 후 항상 숨김
        x.hide_render = True
    key = "staff" if "staff" in root.name else ("friend" if ("friend" in root.name or root.name.startswith("VAR_f")) else "shopper")
    who = next((k for k in ("minsu", "friend_b", "friend_c", "nfam0_adult", "nfam0_kid", "nfam1_dad", "nfam1_mom", "nfam1_kid") if k in root.name), None)
    if who and who in os.environ.get("DROP", "").split(","):
        print("DROP", root.name, flush=True); continue   # 12/13: 친구 옆 이웃 두 명은 기둥을 두면 가스통처럼 남음 → 렌더에서 뺌 (DROP=nfam0_adult,nfam0_kid)
    if who:
        key = who
        if who in ("minsu", "friend_c"): h = max(h, 1.72)   # 숙인 자세로 잰 키(민수 1.47)가 그대로 사람 키가 되지 않게
    p = person_mesh("PILLAR_" + root.name.split("_", 1)[1], Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z)), h, facing(root), key)
    mw = p.matrix_world.copy(); p.parent = root; p.matrix_world = mw
    if vc:
        for kp in vc.keyframe_points:
            p.hide_render = bool(kp.co[1] > 0.5); p.keyframe_insert("hide_render", frame=kp.co[0])
            p.hide_viewport = p.hide_render; p.keyframe_insert("hide_viewport", frame=kp.co[0])
    else:
        p.hide_render = base_hidden
    idle(p, n)
    n += 1
    print("PILLAR", root.name, round(h, 2), "vis_keys" if vc else "static", flush=True)
bpy.ops.wm.save_as_mainfile(filepath=out)
print("PILLARS_DONE", n, out, flush=True)
