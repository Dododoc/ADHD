"""조수석 실내를 곡면으로 다시 만든다 (차 안 컷 O-3, O-4, K3-2). 상자 대신 둥근 단면을 따라 뽑은 형태 + 서브디비전.

BlenderMCP에서 exec(open(이 파일).read()) 뒤 build_car(CX, CY). 좌표: 차 앞 = +y, 조수석 문 = +x.
"""
import bpy, bmesh, math
from mathutils import Vector

exec(open(__import__("os").path.join(__import__("os").path.dirname(bpy.data.filepath), "..", "..", "..", "Tools", "blender_toon_lib.py"), encoding="utf-8").read())


def _obj(name, bm, mat, sub=2, smooth=True, coll_name="SET"):
    old = bpy.data.objects.get(name)
    if old:
        bpy.data.objects.remove(old, do_unlink=True)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(mat)
    for p in me.polygons:
        p.use_smooth = smooth
    o = bpy.data.objects.new(name, me); coll(coll_name).objects.link(o)
    if sub:
        m = o.modifiers.new("SUB", "SUBSURF"); m.levels = sub; m.render_levels = sub
    return o


def rounded_box(name, center, size, mat, crease=0.0, sub=2, rot=(0, 0, 0), coll_name="SET"):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= size[0]; v.co.y *= size[1]; v.co.z *= size[2]
    o = _obj(name, bm, mat, sub, True, coll_name); o.location = center; o.rotation_euler = rot
    if crease:
        b = o.modifiers.new("BEV", "BEVEL"); b.width = crease; b.segments = 3
        o.modifiers.move(len(o.modifiers) - 1, 0)
    return o


def loft(name, profile, path, mat, sub=1, coll_name="SET"):
    """profile: 단면 점들 (u, v) — path의 각 점에서 (옆 = x축 방향 u, 위 = z축 v)로 놓는다. path: [(x, y, z, 폭배율)]"""
    bm = bmesh.new(); rings = []
    for (px, py, pz, k) in path:
        rings.append([bm.verts.new((px + u * k, py, pz + v)) for (u, v) in profile])
    n = len(profile)
    for a, b in zip(rings, rings[1:]):
        for i in range(n):
            bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1])
    return _obj(name, bm, mat, sub, True, coll_name)


def build_car(CX=30.0, CY=-30.0):
    M = bpy.data.materials
    trim = toon("TOON_car_trim", "#4A4D55", "#2C2E35", "#15161B", t_dark=0.02, t_lit=0.16)
    seatm = toon("TOON_car_seat", "#5E6168", "#373940", "#18191E", t_dark=0.02, t_lit=0.16)
    dashm = toon("TOON_car_dash", "#3A3D45", "#24262D", "#111216", t_dark=0.02, t_lit=0.16)
    glass = emit("EMIT_car_glassedge", "#1B1D24", 1.0)
    for o in list(bpy.data.objects):
        if o.name in ("CAR_door", "CAR_door_arm", "CAR_door_handle", "CAR_win_sill", "CAR_win_top", "CAR_pillar_a", "CAR_pillar_b", "CAR_dash",
                      "CAR_dash_vent", "CAR_glovebox", "CAR_seat", "CAR_mirror", "CAR_windshield_bar", "CAR_belt", "CAR_roof") or o.name.startswith("CARV_"):
            bpy.data.objects.remove(o, do_unlink=True)
    # 문 안쪽 판: 위로 갈수록 안쪽으로 기울고, 팔걸이가 튀어나옴
    door_prof = [(0.0, 0.0), (0.06, 0.0), (0.06, 0.28), (0.03, 0.48), (-0.02, 0.62), (-0.05, 0.62), (-0.05, 0.0)]
    loft("CARV_door", [(u, v) for u, v in door_prof], [(CX + 0.62, CY - 0.75 + i * 0.25, 0.28, 1.0) for i in range(7)], trim, 1)
    loft("CARV_armrest", [(0.0, 0.0), (-0.12, 0.0), (-0.13, 0.03), (-0.1, 0.06), (0.0, 0.06)], [(CX + 0.6, CY - 0.35 + i * 0.12, 0.7, 1.0) for i in range(6)], seatm, 2)
    rounded_box("CARV_handle", (CX + 0.57, CY + 0.38, 0.84), (0.03, 0.14, 0.04), M.get("TOON_cmetal") or trim, sub=2)
    rounded_box("CARV_speaker", (CX + 0.58, CY - 0.05, 0.45), (0.02, 0.22, 0.16), dashm, sub=3)
    # 창틀 (아래 턱, 위 테, 앞 A필러는 비스듬히, 뒤 B필러)
    rounded_box("CARV_sill", (CX + 0.61, CY - 0.1, 0.91), (0.12, 1.5, 0.05), trim, sub=2)
    rounded_box("CARV_wintop", (CX + 0.58, CY - 0.1, 1.5), (0.12, 1.55, 0.08), trim, sub=2)
    a = rounded_box("CARV_pillarA", (CX + 0.56, CY + 0.78, 1.22), (0.12, 0.09, 0.66), trim, sub=2); a.rotation_euler = (math.radians(-35), 0, 0)
    rounded_box("CARV_pillarB", (CX + 0.58, CY - 0.82, 1.2), (0.12, 0.14, 0.62), trim, sub=2)
    for i in range(3):   # 창 가장자리 고무 몰딩
        pass
    rounded_box("CARV_glass_edge", (CX + 0.62, CY - 0.1, 0.94), (0.02, 1.48, 0.012), glass, sub=0)
    # 대시보드: 둥근 앞판 + 글로브박스 + 송풍구
    dash_prof = [(-0.6, 0.0), (0.6, 0.0), (0.62, 0.18), (0.55, 0.28), (-0.55, 0.28), (-0.62, 0.18)]
    loft("CARV_dash", dash_prof, [(CX + 0.05, CY + 0.72 + i * 0.12, 0.72, 1.0 - 0.02 * i) for i in range(4)], dashm, 2)
    rounded_box("CARV_glovebox", (CX + 0.15, CY + 0.71, 0.8), (0.44, 0.02, 0.16), trim, sub=2)
    for k, x in enumerate((0.32, -0.25)):
        rounded_box(f"CARV_vent{k}", (CX + x, CY + 0.71, 0.93), (0.14, 0.02, 0.05), M.get("TOON_cink") or dashm, sub=1)
    rounded_box("CARV_windshield_top", (CX + 0.05, CY + 0.98, 1.55), (1.25, 0.06, 0.07), trim, sub=2)
    rounded_box("CARV_roof", (CX + 0.05, CY - 0.1, 1.62), (1.3, 2.1, 0.05), trim, sub=1)
    rounded_box("CARV_visor", (CX + 0.2, CY + 0.88, 1.56), (0.42, 0.16, 0.025), seatm, sub=2, rot=(math.radians(-12), 0, 0))
    # 좌석 쿠션과 등받이 (볼스터가 있는 단면)
    cush = [(-0.26, 0.0), (0.26, 0.0), (0.27, 0.09), (0.22, 0.12), (0.12, 0.08), (-0.12, 0.08), (-0.22, 0.12), (-0.27, 0.09)]
    loft("CARV_seat", cush, [(CX, CY - 0.5 + i * 0.12, 0.36 + 0.015 * i, 1.0) for i in range(5)], seatm, 2)
    back = [(-0.26, 0.0), (0.26, 0.0), (0.27, 0.1), (0.21, 0.13), (0.12, 0.07), (-0.12, 0.07), (-0.21, 0.13), (-0.27, 0.1)]
    bk = loft("CARV_seatback", [(u, v) for u, v in back], [(CX, CY - 0.56 - 0.02 * i, 0.46 + i * 0.13, 1.0 - 0.03 * i) for i in range(6)], seatm, 2)
    for o in (bk,):
        o.rotation_euler = (0, 0, 0)
    # 안전벨트: 어깨에서 허리로 내려오는 띠 (곡선)
    cu = bpy.data.curves.new("CARV_belt", "CURVE"); cu.dimensions = "3D"; cu.extrude = 0.025; cu.bevel_depth = 0.0
    sp = cu.splines.new("BEZIER"); pts = [(CX + 0.38, CY - 0.55, 1.12), (CX + 0.12, CY - 0.38, 0.92), (CX - 0.18, CY - 0.3, 0.62)]
    sp.bezier_points.add(len(pts) - 1)
    for i, p in enumerate(pts):
        bp = sp.bezier_points[i]; bp.co = p; bp.handle_left_type = bp.handle_right_type = "AUTO"; bp.tilt = math.radians(90)
    cu.materials.append(M.get("TOON_cink") or dashm)
    b = bpy.data.objects.new("CARV_belt", cu); coll("SET").objects.link(b)
    # 사이드미러 (둥근 몸체)
    rounded_box("CARV_mirror", (CX + 0.86, CY + 0.72, 1.1), (0.08, 0.2, 0.13), trim, sub=3)
    for o in bpy.data.objects:
        if o.name.startswith("CARV_"):
            o.visible_shadow = False
    return [o.name for o in bpy.data.objects if o.name.startswith("CARV_")]
