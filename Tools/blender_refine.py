"""저해상도 형태 다듬기. BlenderMCP에서 exec(open(이 파일).read()) 뒤 함수를 부른다.

bevel_props()      작은 물건(PROP·HELD·상품)의 모서리를 둥글리고 원통은 매끄럽게 → 실루엣이 읽힘
cat(name, loc, s, mat, coll_name, rot_z, pose)   둥근 몸통·머리·귀·꼬리로 된 고양이 (pose: "sit" / "loaf")
stain(name, loc, mat_dark, mat_hi, coll_name)    가장자리가 불규칙하고 튄 방울이 있는 바닥 얼룩
rag(name, loc, mat, coll_name)                    주름이 있는 행주
"""
import bpy, bmesh, math, random

exec(open(__import__("os").path.join(__import__("os").path.dirname(bpy.data.filepath), "..", "..", "..", "Tools", "blender_toon_lib.py"), encoding="utf-8").read())

SKIP = ("SET_wall", "SET_floor", "SET_ceiling", "SET_ground", "SET_tree", "SET_trunk", "SET_sky", "SET_star", "CAR_sky", "CARDAY_sky",
        "CARDAY_front", "SET_gondola", "SET_lightbar", "SET_beam", "SET_winS", "SET_tarp", "SET_tent", "SET_ntent", "FX_", "SET_butcher_wall")


def bevel_props(max_size=1.6):
    n = 0
    for o in bpy.data.objects:
        if o.type != "MESH" or o.name.startswith(SKIP) or o.name.startswith("CHR_"):
            continue
        dims = sorted(o.dimensions)
        if dims[-1] > max_size or dims[0] <= 0.0005:
            continue
        mod = o.modifiers.get("RND") or o.modifiers.new("RND", "BEVEL")
        mod.width = min(0.018, max(0.002, dims[0] * 0.22))
        mod.segments = 2; mod.limit_method = "ANGLE"; mod.angle_limit = math.radians(40)
        mod.harden_normals = False
        if not o.data.polygons or not o.data.polygons[0].use_smooth:
            for p in o.data.polygons:
                p.use_smooth = len(o.data.polygons) > 12   # 원통·구는 매끄럽게, 상자는 평면 그대로
        n += 1
    return n


def _ell(name, loc, size, mat, coll_name, parent=None, seg=(18, 12)):
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg[0], v_segments=seg[1], radius=0.5)
    for v in bm.verts:
        v.co.x *= size[0]; v.co.y *= size[1]; v.co.z *= size[2]
    for f in bm.faces:
        f.smooth = True
    bm.to_mesh(me); bm.free(); me.materials.append(mat)
    o = bpy.data.objects.new(name, me); coll(coll_name).objects.link(o); o.location = loc
    if parent:
        o.parent = parent
    return o


def _cone(name, loc, r, h, mat, coll_name, parent=None, rot=(0, 0, 0)):
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=r, radius2=0.002, depth=h)
    bm.to_mesh(me); bm.free(); me.materials.append(mat)
    o = bpy.data.objects.new(name, me); coll(coll_name).objects.link(o); o.location = loc; o.rotation_euler = rot
    if parent:
        o.parent = parent
    return o


def cat(name, loc, s, mat, coll_name="PROP", rot_z=0.0, pose="sit", eye=None):
    """원점 = 발밑. +y가 고양이의 앞. s = 크기 배율 (1 = 몸길이 약 40cm 성묘)."""
    for o in list(bpy.data.objects):
        if o.name == name or o.name.startswith(name + "_"):
            bpy.data.objects.remove(o, do_unlink=True)
    root = bpy.data.objects.new(name, None); coll(coll_name).objects.link(root)
    root.location = loc; root.rotation_euler.z = rot_z; root.scale = (s, s, s)
    if pose == "sit":
        _ell(name + "_body", (0, -0.02, 0.13), (0.2, 0.26, 0.28), mat, coll_name, root)
        _ell(name + "_chest", (0, 0.06, 0.17), (0.15, 0.12, 0.2), mat, coll_name, root)
        _ell(name + "_head", (0, 0.08, 0.33), (0.15, 0.13, 0.13), mat, coll_name, root)
        _ell(name + "_muzzle", (0, 0.135, 0.31), (0.07, 0.05, 0.05), mat, coll_name, root)
        for sx in (-1, 1):
            _cone(name + "_ear%d" % sx, (0.045 * sx, 0.07, 0.41), 0.035, 0.07, mat, coll_name, root, (0, math.radians(14 * sx), 0))
            _ell(name + "_paw%d" % sx, (0.04 * sx, 0.1, 0.02), (0.05, 0.08, 0.04), mat, coll_name, root)
            if eye:
                _ell(name + "_eye%d" % sx, (0.035 * sx, 0.137, 0.345), (0.022, 0.012, 0.026), eye, coll_name, root, (8, 6))
        # 꼬리: 몸 옆을 감싸는 곡선
        pts = [(0.1, -0.12, 0.03), (0.16, -0.02, 0.02), (0.15, 0.08, 0.02), (0.1, 0.14, 0.025)]
    else:
        _ell(name + "_body", (0, 0, 0.1), (0.2, 0.36, 0.2), mat, coll_name, root)
        _ell(name + "_head", (0, 0.2, 0.17), (0.15, 0.13, 0.13), mat, coll_name, root)
        for sx in (-1, 1):
            _cone(name + "_ear%d" % sx, (0.045 * sx, 0.2, 0.25), 0.035, 0.07, mat, coll_name, root, (0, math.radians(14 * sx), 0))
        pts = [(0.08, -0.18, 0.04), (0.14, -0.08, 0.03), (0.15, 0.05, 0.03)]
    cu = bpy.data.curves.new(name + "_tail", "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = 0.022; cu.bevel_resolution = 3
    sp = cu.splines.new("POLY"); sp.points.add(len(pts) - 1)
    for i, p in enumerate(pts):
        sp.points[i].co = (p[0], p[1], p[2], 1)
    cu.materials.append(mat)
    t = bpy.data.objects.new(name + "_tail", cu); coll(coll_name).objects.link(t); t.parent = root
    return root


def stain(name, loc, mat_dark, mat_hi, coll_name="PROP", seed=3, r=0.17):
    random.seed(seed)
    for o in list(bpy.data.objects):
        if o.name == name or o.name.startswith(name + "_"):
            bpy.data.objects.remove(o, do_unlink=True)

    def blob(n, cx, cy, rr, mat, z):
        me = bpy.data.meshes.new(n); bm = bmesh.new(); k = 28
        vs = []
        for i in range(k):
            a = 2 * math.pi * i / k
            w = rr * (1 + 0.22 * math.sin(3 * a + seed) + 0.12 * math.sin(7 * a + 1.3 * seed) + random.uniform(-0.06, 0.06))
            vs.append(bm.verts.new((cx + w * math.cos(a), cy + 0.78 * w * math.sin(a), 0)))
        bm.faces.new(vs); bm.to_mesh(me); bm.free(); me.materials.append(mat)
        o = bpy.data.objects.new(n, me); coll(coll_name).objects.link(o); o.location = (loc[0], loc[1], loc[2] + z); o.visible_shadow = False
        return o
    root = blob(name, 0, 0, r, mat_dark, 0.0)
    blob(name + "_hi", -0.04 * r / 0.17, 0.03 * r / 0.17, r * 0.32, mat_hi, 0.001)     # 번들거리는 부분
    for i in range(6):                                                                     # 튄 방울
        a = random.uniform(0, 2 * math.pi); dd = r * random.uniform(1.25, 1.9)
        blob(name + "_drop%d" % i, dd * math.cos(a), 0.8 * dd * math.sin(a), r * random.uniform(0.06, 0.13), mat_dark, 0.0)
    return root


def rag(name, loc, mat, coll_name="PROP", rot_z=0.4):
    old = bpy.data.objects.get(name)
    if old:
        bpy.data.objects.remove(old, do_unlink=True)
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=12, y_segments=10, size=0.12)
    for v in bm.verts:
        v.co.y *= 0.75
        v.co.z = 0.012 + 0.012 * math.sin(v.co.x * 48) * math.cos(v.co.y * 30) + (0.02 if v.co.x > 0.07 else 0)
    for f in bm.faces:
        f.smooth = True
    bm.to_mesh(me); bm.free(); me.materials.append(mat)
    o = bpy.data.objects.new(name, me); coll(coll_name).objects.link(o); o.location = loc; o.rotation_euler.z = rot_z
    sol = o.modifiers.new("THK", "SOLIDIFY"); sol.thickness = 0.006
    return o
