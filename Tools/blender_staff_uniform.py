"""마트 직원 유니폼: 앞치마 (+ 정육 점원 위생모 · 계산원 · 시식 직원 이름표) (12/10).

직원이 손님과 같은 평상복이라 직원처럼 안 보였음 (사용자). 사람 메쉬(옷)의 앞면을 따라 앞치마 판을 만들고 뿌리에 붙인다.
이름은 <뿌리>_top_apron · <뿌리>_hair_cap · <뿌리>_top_badge (인물 렌더 · 숨김 규칙의 부위 이름에 맞춤).
사람은 로컬 -Y를 바라본다 (MPFB).

  다른 스크립트에서: exec(open("Tools/blender_staff_uniform.py").read()); add_uniform("CHR_staff_butcher")
  장면에 넣고 저장:  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_staff_uniform.py -- save
"""
import bpy, bmesh, sys
from mathutils import Vector

STAFF = {   # 앞치마 색 = 매장 유니폼 (남색), 정육 점원만 흰 위생모
    "CHR_staff_butcher": {"apron": "#27314A", "cap": "#EEEDE8", "badge": None, "bib_top": 0.80},   # 12/11: 쇼케이스 뒷벽(1.2m)에 가슴판이 다 가려져 흰 옷만 보였음 → 겨드랑이 높이까지
    "CHR_staff_cashier": {"apron": "#27314A", "cap": None, "badge": "#EEEDE8"},
    "CHR_staff_sample": {"apron": "#27314A", "cap": None, "badge": "#EEEDE8"},
}


_TL = {}


def _mat(name, hexcol, like=None):
    """매장 툰 재질과 같은 구성 (Tools/blender_toon_lib.py toon)"""
    if not _TL:
        import os
        _TL["__name__"] = "toon_lib"
        exec(open(os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.dirname(bpy.data.filepath)))), "Tools", "blender_toon_lib.py"), encoding="utf-8").read(), _TL)
    return bpy.data.materials.get(name) or _TL["toon"](name, hexcol)


def _part(root, key):
    for c in root.children_recursive:
        if c.type == "MESH" and f"_{key}" in c.name[len(root.name):] and not any(t in c.name for t in ("_apron", "_cap", "_badge")):
            return c
    return None


def _local_verts(root, ob):
    inv = root.matrix_world.inverted()
    return [inv @ (ob.matrix_world @ v.co) for v in ob.data.vertices]


def _grid_obj(name, root, rows, mat):
    """rows: 아래에서 위로 [ [Vector, ...] (같은 열 수) ] → 판 메쉬 (뿌리 로컬 좌표)"""
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    vs = [[bm.verts.new(p) for p in r] for r in rows]
    for i in range(len(vs) - 1):
        for j in range(len(vs[i]) - 1):
            bm.faces.new((vs[i][j], vs[i][j + 1], vs[i + 1][j + 1], vs[i + 1][j]))
    bm.normal_update(); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me)
    for col in root.users_collection: col.objects.link(ob)
    ob.parent = root; ob.matrix_parent_inverse.identity()
    me.materials.append(mat)
    sol = ob.modifiers.new("thick", "SOLIDIFY"); sol.thickness = 0.006; sol.offset = 1.0
    return ob


def add_uniform(root_name, spec=None):
    root = bpy.data.objects[root_name]
    base = root_name[3:] if root_name.startswith("TA_") else root_name
    spec = spec or STAFF[base]
    for c in list(root.children):
        if any(t in c.name for t in ("_apron", "_cap", "_badge")): bpy.data.objects.remove(c, do_unlink=True)
    top, hair, skin = _part(root, "top"), _part(root, "hair"), _part(root, "skin")
    like = top.data.materials[0] if top and top.data.materials else None
    P = _local_verts(root, top)
    H = max(v.z for v in _local_verts(root, hair)) if hair else max(v.z for v in P) + 0.25

    def front(x, z, dx=0.03, dz=0.03, rowwide=False):
        c = [v.y for v in P if abs(v.z - z) < dz and (rowwide or abs(v.x - x) < dx)]
        return min(c) if c else None

    def half_width(z):
        c = [abs(v.x) for v in P if abs(v.z - z) < 0.03]
        return max(c) if c else 0.15

    # 앞치마: 허리 아래는 앞으로 평평하게 내려오는 치마 판, 허리 위는 가슴을 따라가는 턱받이
    z_lo, z_waist, z_top = 0.30 * H, 0.57 * H, spec.get("bib_top", 0.735) * H
    hip = half_width(0.52 * H) * 0.92; bib = half_width(0.68 * H) * 0.55
    rows = []; NC = 9; zs = []
    z = z_lo
    while z < z_top + 1e-4: zs.append(z); z += 0.03
    skirt_y = min(y for y in (front(0, zz, rowwide=True) for zz in zs if zz <= z_waist) if y is not None)
    for zz in zs:
        if zz <= z_waist:   # 치마: 위로 갈수록 몸 앞면, 아래는 그 자리에서 수직으로 (다리 사이로 꺼지지 않게)
            hw = hip; yw = front(0, zz, rowwide=True); y = min(skirt_y, yw if yw is not None else skirt_y) - 0.014
            rows.append([Vector((-hw + 2 * hw * j / (NC - 1), y, zz)) for j in range(NC)])
        else:
            t = (zz - z_waist) / max(1e-4, z_top - z_waist); hw = hip + (bib - hip) * min(1.0, t * 2.5)
            r = []
            for j in range(NC):
                x = -hw + 2 * hw * j / (NC - 1); y = front(x, zz)
                y = front(0, zz, rowwide=True) if y is None else y
                r.append(Vector((x, y - 0.014, zz)))
            rows.append(r)
    _grid_obj(root_name + "_top_apron", root, rows,
              _mat("TOON_staff_apron", spec["apron"], like))

    # 허리끈 + 뒤 매듭에서 늘어진 두 끈 (뒤 · 옆에서 봐도 앞치마로 읽히게, 12/10: K1-1은 계산원을 뒤쪽 옆에서 봄)
    import math
    zw = z_waist - 0.01; ring = []
    for k in range(25):
        a = 2 * math.pi * k / 24; d = Vector((math.cos(a), math.sin(a), 0))
        c = [v.x * d.x + v.y * d.y for v in P if abs(v.z - zw) < 0.03]
        r = (max(c) if c else 0.14) + 0.01
        ring.append(d * r)
    rows = [[Vector((p.x, p.y, zw - 0.014)) for p in ring], [Vector((p.x, p.y, zw + 0.014)) for p in ring]]
    amat = _mat("TOON_staff_apron", spec["apron"], like)
    _grid_obj(root_name + "_top_apron_band", root, rows, amat)
    yb = max(v.y for v in P if abs(v.z - zw) < 0.03 and abs(v.x) < 0.05) + 0.016
    for sx in (-1, 1):
        x0 = 0.012 * sx
        rows = [[Vector((x0 + 0.03 * sx - 0.011, yb, zw - 0.19)), Vector((x0 + 0.03 * sx + 0.011, yb, zw - 0.19))],
                [Vector((x0 - 0.011, yb, zw)), Vector((x0 + 0.011, yb, zw))]]
        _grid_obj(root_name + ("_top_apron_tieL" if sx < 0 else "_top_apron_tieR"), root, rows, amat)

    # 목끈: 턱받이 위 두 모서리에서 목 뒤로 도는 끈 (12/10 ChatGPT 인물 시트에 사용자가 넣은 목끈과 맞춤)
    K = _local_verts(root, skin) if skin else []
    z_neck = max(v.z for v in P) + 0.01
    pts = []

    def neck_pt(a):
        d = Vector((math.cos(a), math.sin(a), 0))
        c = [v.x * d.x + v.y * d.y for v in P + K if abs(v.z - z_neck) < 0.02]
        r = (max(c) if c else 0.06) + 0.008
        return Vector((d.x * r, d.y * r, z_neck))
    for sx in (1, -1):
        xc = sx * bib * 0.85; yc = (front(xc, z_top) or front(0, z_top, rowwide=True)) - 0.016
        zm = (z_top + z_neck) / 2; xm = xc * 0.75; ym = (front(xm, zm) or front(0, zm, rowwide=True)) - 0.014
        side = [Vector((xc, yc, z_top)), Vector((xm, ym, zm))]
        pts += side if sx > 0 else []
        if sx > 0:
            for k in range(13): pts.append(neck_pt(math.radians(-40 + 260 * k / 12)))
        else:
            pts += list(reversed(side))
    cu = bpy.data.curves.new(root_name + "_top_apron_neck", "CURVE"); cu.dimensions = "3D"
    cu.bevel_depth = 0.006; cu.bevel_resolution = 1
    sp = cu.splines.new("POLY"); sp.points.add(len(pts) - 1)
    for i, p in enumerate(pts): sp.points[i].co = (p.x, p.y, p.z, 1.0)
    cob = bpy.data.objects.new(root_name + "_top_apron_neck", cu)
    for col in root.users_collection: col.objects.link(cob)
    cob.parent = root; cob.matrix_parent_inverse.identity(); cu.materials.append(amat)

    if spec.get("badge"):   # 이름표: 왼쪽 가슴의 흰 사각형 (글자 없음)
        zb = 0.70 * H; xb = bib * 0.45; yb = (front(xb, zb) or front(0, zb, rowwide=True)) - 0.02
        w, h = 0.035, 0.018
        rows = [[Vector((xb - w, yb, zb - h)), Vector((xb + w, yb, zb - h))], [Vector((xb - w, yb, zb + h)), Vector((xb + w, yb, zb + h))]]
        _grid_obj(root_name + "_top_badge", root, rows, _mat("TOON_staff_badge", spec["badge"], like))

    if spec.get("cap") and hair:   # 위생모: 머리 위 원통
        HV = _local_verts(root, hair); top_z = max(v.z for v in HV)
        ring = [v for v in HV if v.z > top_z - 0.09]
        cx = sum(v.x for v in ring) / len(ring); cy = sum(v.y for v in ring) / len(ring)
        rad = max(((v.x - cx) ** 2 + (v.y - cy) ** 2) ** 0.5 for v in ring) * 1.04
        bpy.ops.mesh.primitive_cylinder_add(vertices=14, radius=rad, depth=0.11, location=(0, 0, 0))
        cap = bpy.context.active_object; cap.name = root_name + "_hair_cap"
        for col in list(cap.users_collection): col.objects.unlink(cap)
        for col in root.users_collection: col.objects.link(cap)
        cap.parent = root; cap.matrix_parent_inverse.identity()
        cap.location = (cx, cy, top_z - 0.035); cap.data.materials.append(_mat("TOON_staff_cap", spec["cap"], like))
    print("UNIFORM", root_name, "H", round(H, 2), "hip", round(hip, 2), flush=True)


if __name__ == "__main__" and "--apply" in sys.argv:   # 저장 없이 장면에만 (미리보기: 인물 렌더 스크립트 앞에 --python으로)
    for n in STAFF:
        if bpy.data.objects.get(n): add_uniform(n)

# 12/10: 정육 점원 · 계산원이 체험 내내 등만 보였음 (인물 점검 front_sec 0초). 직원은 앞모습(12/9 결정)이라 손님 쪽으로 돌림.
# 정육 점원 = 쇼케이스 너머 통로 쪽(-Y), 계산원 = 계산대와 들어오는 줄 사이(225도). 시식 직원은 이미 앞모습이 보임
FACE_DEG = {"CHR_staff_butcher": 0.0, "CHR_staff_cashier": 225.0}

if __name__ == "__main__" and "save" in sys.argv:
    import math
    for n in STAFF:
        if bpy.data.objects.get(n): add_uniform(n)
    for n, d in FACE_DEG.items():
        if bpy.data.objects.get(n): bpy.data.objects[n].rotation_euler.z = math.radians(d)
    bpy.ops.wm.save_mainfile()
    print("UNIFORM_SAVED", flush=True)
