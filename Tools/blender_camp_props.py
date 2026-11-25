"""캠핑장 물건을 실제 형태로: 릴렉스 체어(둥근 파이프 프레임 + 처진 천 + 나무 팔걸이), 캠핑 랜턴.

BlenderMCP에서 exec(open(이 파일).read()) 뒤 relax_chair(name, x, y, face_deg, jacket=False), lantern(x, y, z)
의자 좌표: 원점 = 의자 가운데 바닥, 앉는 사람이 보는 방향 = +y (face_deg로 돌림).
"""
import bpy, bmesh, math
from mathutils import Vector

exec(open(__import__("os").path.join(__import__("os").path.dirname(bpy.data.filepath), "..", "..", "..", "Tools", "blender_toon_lib.py"), encoding="utf-8").read())


def _kill(prefix):
    for o in list(bpy.data.objects):
        if o.name == prefix or o.name.startswith(prefix + "_"):
            bpy.data.objects.remove(o, do_unlink=True)


def _tube(name, pts, r, mat, root, coll_name="PROP", closed=False):
    cu = bpy.data.curves.new(name, "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = r; cu.bevel_resolution = 4; cu.use_fill_caps = True
    sp = cu.splines.new("BEZIER"); sp.bezier_points.add(len(pts) - 1); sp.use_cyclic_u = closed
    for i, p in enumerate(pts):
        bp = sp.bezier_points[i]; bp.co = p; bp.handle_left_type = bp.handle_right_type = "AUTO"
    cu.materials.append(mat)
    o = bpy.data.objects.new(name, cu); coll(coll_name).objects.link(o); o.parent = root
    return o


def _sheet(name, grid, mat, root, coll_name="PROP", thick=0.012):
    """grid: 행마다 (x, y, z) 점 목록 — 처진 천."""
    bm = bmesh.new(); rows = [[bm.verts.new(p) for p in row] for row in grid]
    for a, b in zip(rows, rows[1:]):
        for i in range(len(a) - 1):
            bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(mat)
    for p in me.polygons:
        p.use_smooth = True
    o = bpy.data.objects.new(name, me); coll(coll_name).objects.link(o); o.parent = root
    s = o.modifiers.new("T", "SOLIDIFY"); s.thickness = thick
    sub = o.modifiers.new("S", "SUBSURF"); sub.levels = 1; sub.render_levels = 2
    return o


def _rbox(name, loc, size, mat, root, bevel=0.012, coll_name="PROP", rot=(0, 0, 0)):
    o = box(name, loc, size, mat, coll_name, rot); o.parent = root
    b = o.modifiers.new("B", "BEVEL"); b.width = bevel; b.segments = 3; b.limit_method = "NONE"
    for p in o.data.polygons:
        p.use_smooth = True
    return o


def relax_chair(name, x, y, face_deg, jacket=False, night=True):
    M = bpy.data.materials
    kw = dict(t_dark=0.02, t_lit=0.16) if night else {}
    frame = M.get("TOON_cdark") or toon("TOON_cdark", "#3A3D45", "#22242B", "#101218", **kw)
    cloth = M.get("TOON_canvas") or toon("TOON_canvas", "#DCC3A0", "#7E7163", "#24252D", **kw)
    wood = M.get("TOON_cwood") or toon("TOON_cwood", "#C99866", "#7A5B45", "#2A2420", **kw)
    full = "PROP_rchair_" + name
    _kill(full)
    root = bpy.data.objects.new(full, None); coll("PROP").objects.link(root)
    root.location = (x, y, 0); root.rotation_euler.z = math.radians(face_deg)
    p = full + "_"
    W = 0.27   # 반폭
    for sx in (-1, 1):
        X = W * sx
        # 옆 프레임: 앞다리 → 팔걸이 아래 → 뒷다리, 등받이 기둥 (둥근 꺾임)
        _tube(p + f"side{sx}", [(X, 0.26, 0.0), (X, 0.2, 0.3), (X, 0.0, 0.44), (X, -0.25, 0.36), (X, -0.33, 0.0)], 0.013, frame, root)
        _tube(p + f"back{sx}", [(X, -0.22, 0.3), (X, -0.3, 0.6), (X, -0.38, 0.92)], 0.012, frame, root)
        _rbox(p + f"arm{sx}", (X, 0.02, 0.5), (0.06, 0.5, 0.025), wood, root, 0.01)
        _tube(p + f"post{sx}", [(X, 0.2, 0.3), (X, 0.21, 0.49)], 0.01, frame, root)
    _tube(p + "crossf", [(-W, 0.22, 0.25), (0, 0.23, 0.26), (W, 0.22, 0.25)], 0.011, frame, root)
    _tube(p + "crossb", [(-W, -0.38, 0.92), (0, -0.39, 0.93), (W, -0.38, 0.92)], 0.011, frame, root)
    # 처진 좌판과 등받이 천
    seat = [[(u * (W - 0.01), v, 0.33 - 0.045 * math.sin(math.pi * (u + 1) / 2) * math.sin(math.pi * (v + 0.2) / 0.42))
             for u in [i / 5 - 1 for i in range(11)]] for v in [0.2 - j * 0.042 for j in range(11)]]
    _sheet(p + "seat", seat, cloth, root)
    back = [[(u * (W - 0.01), -0.24 - t * 0.14 - 0.02 * math.sin(math.pi * (u + 1) / 2), 0.36 + t * 0.55) for u in [i / 5 - 1 for i in range(11)]] for t in [j / 8 for j in range(9)]]
    _sheet(p + "back", back, cloth, root)
    if jacket:
        nav = M.get("TOON_navy_jacket") or toon("TOON_navy_jacket", "#3A4E7A", "#232F4C", "#131826", **kw)
        jk = [[(u * 0.25, -0.3 - t * 0.11 + 0.02, 0.5 + t * 0.42 + 0.02 * math.sin(u * 3)) for u in [i / 5 - 1 for i in range(11)]] for t in [j / 6 for j in range(7)]]
        _sheet(p + "jacket", jk, nav, root, thick=0.04)
        _tube(p + "sleeve", [(0.24, -0.33, 0.85), (0.3, -0.2, 0.6), (0.29, -0.05, 0.42)], 0.045, nav, root)
        _tube(p + "collar", [(-0.12, -0.44, 0.95), (0, -0.46, 0.97), (0.12, -0.44, 0.95)], 0.03, nav, root)
    return root


def lantern(x, y, z, name="PROP_lantern"):
    """캠핑 랜턴: 원통 유리(발광), 위 갓과 손잡이 고리, 아래 받침, 세로 살."""
    M = bpy.data.materials
    for o in list(bpy.data.objects):
        if o.name.startswith(("PROP_lantern_core", "PROP_lantern_top", "PROP_lantern_base", "PROP_lantern_bar", name + "_")):
            bpy.data.objects.remove(o, do_unlink=True)
    dark = M.get("TOON_cdark"); glow = M.get("EMIT_bulb") or emit("EMIT_bulb", "#FBE3C0", 1.0)
    root = bpy.data.objects.new(name + "_root", None); coll("PROP").objects.link(root); root.location = (x, y, z)

    def cyl(n, r1, r2, h, zc, mat, seg=28):
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r1, radius2=r2, depth=h)
        me = bpy.data.meshes.new(n); bm.to_mesh(me); bm.free(); me.materials.append(mat)
        for p in me.polygons:
            p.use_smooth = True
        o = bpy.data.objects.new(n, me); coll("PROP").objects.link(o); o.parent = root; o.location = (0, 0, zc); return o
    cyl(name + "_glass", 0.05, 0.05, 0.13, 0.0, glow)
    cyl(name + "_mantle", 0.022, 0.018, 0.05, -0.01, emit("EMIT_mantle", "#FFFFFF", 1.0))
    cyl(name + "_hood", 0.075, 0.03, 0.04, 0.085, dark); cyl(name + "_cap", 0.03, 0.022, 0.02, 0.112, dark)
    cyl(name + "_base", 0.065, 0.07, 0.05, -0.09, dark); cyl(name + "_knob", 0.012, 0.012, 0.02, -0.06, dark).location.x = 0.07
    for k in range(4):
        a = math.radians(45 + 90 * k)
        _tube(name + f"_bar{k}", [(0.054 * math.cos(a), 0.054 * math.sin(a), -0.065), (0.054 * math.cos(a), 0.054 * math.sin(a), 0.068)], 0.003, dark, root)
    _tube(name + "_bail", [(-0.06, 0, 0.09), (-0.05, 0, 0.16), (0, 0, 0.19), (0.05, 0, 0.16), (0.06, 0, 0.09)], 0.003, dark, root)
    for o in [root] + list(root.children):
        if o.name.endswith(("_glass", "_mantle")):
            o.visible_shadow = False
    return root
