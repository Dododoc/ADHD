"""가까이서 크게 보이는 포장을 실제 형태로 만든다 (평면 색, 둥근 모서리, 인쇄 무늬는 단순한 도형).

BlenderMCP에서 exec(open(이 파일).read()) 뒤
  build_packages()          LIB 컬렉션에 PKG_* 메쉬를 만든다 (렌더에서 숨김)
  attach_held()             손에 든 소품(HELD_meat_a/b, HELD_ramen, HELD_toybox, HELD_samplecup, HELD_can)을 PKG 메쉬로 바꾼다
  use_pkg(obj_prefix, pkg, loc, rot, coll, hidden)   장면의 물건(카트 속, 테이블 위)을 PKG 메쉬로 놓는다
좌표 규칙: 앞면 = +z (카메라 쪽), 위 = +y. 단위 m.
"""
import bpy, bmesh, math, random
from mathutils import Vector, Matrix

exec(open(__import__("os").path.join(__import__("os").path.dirname(bpy.data.filepath), "..", "..", "..", "Tools", "blender_toon_lib.py"), encoding="utf-8").read())

C = {"ink": "#0B0D14", "tray": "#EDEBE6", "tray_in": "#D9D6CE", "meat": "#D9796A", "meat_d": "#B65E52", "fat": "#F4D9CE",
     "label": "#F7F5EF", "warm": "#F2A65A", "warm_d": "#C8703A", "red": "#C23A2E", "film": "#FFFFFF", "grey": "#9A9EA6",
     "noodle": "#F2C97A", "soup": "#C8552F", "green": "#7E9B6E", "box": "#F2A65A", "box_side": "#C8703A", "window": "#2A2C33",
     "cup": "#F7F5EF", "cream": "#EDE3CF", "navy": "#26324F"}


def _m(key):
    return emit("PKG_" + key, C[key], 1.0)


def _part(parts, name, size, loc, mat, bevel=0.0, seg=3, rot=(0, 0, 0), sphere=False, cyl=False, verts=None):
    bm = bmesh.new()
    if sphere:
        bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=14, radius=0.5)
        for v in bm.verts:
            v.co.x *= size[0]; v.co.y *= size[1]; v.co.z *= size[2]
    elif cyl:
        bmesh.ops.create_cone(bm, cap_ends=True, segments=32, radius1=size[0] / 2, radius2=size[1] / 2, depth=size[2])
    elif verts:
        bm.faces.new([bm.verts.new(p) for p in verts])
    else:
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x *= size[0]; v.co.y *= size[1]; v.co.z *= size[2]
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    o.location = loc; o.rotation_euler = rot; me.materials.append(mat)
    for p in me.polygons:
        p.use_smooth = sphere or cyl
    if bevel:
        b = o.modifiers.new("B", "BEVEL"); b.width = bevel; b.segments = seg; b.limit_method = "NONE"
        for p in me.polygons:
            p.use_smooth = True
    parts.append(o)
    return o


def _join(parts, name):
    dg = bpy.context.evaluated_depsgraph_get()
    bm = bmesh.new(); mats = []
    for o in parts:
        ev = o.evaluated_get(dg); me = ev.to_mesh()
        mi = mats.index(o.data.materials[0]) if o.data.materials[0] in mats else (mats.append(o.data.materials[0]) or len(mats) - 1)
        me.transform(o.matrix_world)
        tmp = bmesh.new(); tmp.from_mesh(me)
        for f in tmp.faces:
            f.material_index = mi
        tmp.to_mesh(me); tmp.free()
        bm.from_mesh(me)
        ev.to_mesh_clear()
    for o in parts:
        bpy.data.objects.remove(o, do_unlink=True)
    old = bpy.data.meshes.get(name)
    if old:
        old.name = name + "_old"
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for m in mats:
        me.materials.append(m)
    return me


def meat_pack(name, kind):
    """kind 'a' = 삼겹살 (줄무늬 슬라이스 4장), 'b' = 목살 (두꺼운 덩어리 3개)"""
    P = []
    _part(P, "tray", (0.2, 0.14, 0.028), (0, 0, -0.014), _m("tray"), 0.008)
    _part(P, "well", (0.176, 0.116, 0.004), (0, 0, 0.0005), _m("tray_in"), 0.006)
    random.seed(3 if kind == "a" else 7)
    if kind == "a":
        for i in range(4):
            y = -0.038 + i * 0.026; z = 0.004 + i * 0.0045; t = math.radians(random.uniform(-4, 4))
            for j, (h, c) in enumerate(((0.009, "meat"), (0.005, "fat"), (0.008, "meat_d"), (0.006, "fat"))):
                _part(P, f"s{i}{j}", (0.168, h, 0.006), (random.uniform(-0.004, 0.004), y - 0.012 + sum((0.009, 0.005, 0.008, 0.006)[:j]) + h / 2, z),
                      _m(c), 0.0025, 2, (math.radians(-8), 0, t))
    else:
        for i, (x, w) in enumerate(((-0.055, 0.06), (0.005, 0.062), (0.064, 0.058))):
            _part(P, f"c{i}", (w, 0.1, 0.022), (x, 0.0, 0.012), _m("meat"), 0.009, 3, sphere=False)
            for k in range(3):
                _part(P, f"f{i}{k}", (random.uniform(0.012, 0.022), random.uniform(0.006, 0.012), 0.003),
                      (x + random.uniform(-0.018, 0.018), random.uniform(-0.03, 0.03), 0.0235), _m("fat"), 0.002, 2)
    # 랩의 반짝임 (사선 두 줄)
    for k, x in enumerate((-0.05, -0.03)):
        _part(P, f"gl{k}", (0.006, 0.12, 0.001), (x, 0.0, 0.03), _m("film"), 0, rot=(0, 0, math.radians(32)))
    # 라벨: 바코드, 가격 칸
    _part(P, "lab", (0.085, 0.042, 0.0015), (0.045, -0.042, 0.031), _m("label"), 0.002)
    for k in range(9):
        _part(P, f"bc{k}", (0.0018 if k % 3 else 0.003, 0.016, 0.0008), (0.012 + k * 0.0045, -0.05, 0.0325), _m("ink"))
    _part(P, "price", (0.028, 0.012, 0.0008), (0.068, -0.034, 0.0325), _m("warm"))
    _part(P, "name", (0.04, 0.005, 0.0008), (0.028, -0.031, 0.0325), _m("ink"))
    return _join(P, name)


def ramen_pack(name):
    """라면 5개 묶음: 비닐 안에 납작한 라면 봉지 모양, 앞면 그림(그릇·국물·면), 위 손잡이."""
    P = []
    _part(P, "body", (0.26, 0.19, 0.075), (0, 0, 0), _m("warm"), 0.028, 4)
    _part(P, "band", (0.262, 0.04, 0.079), (0, 0.06, 0.0), _m("red"), 0.028, 4)
    _part(P, "bowl", (0.1, 0.1, 0.004), (-0.03, -0.022, 0.039), _m("ink"), cyl=True)
    _part(P, "soup", (0.084, 0.084, 0.004), (-0.03, -0.022, 0.0405), _m("soup"), cyl=True)
    for k in range(5):
        _part(P, f"n{k}", (0.06, 0.006, 0.002), (-0.03, -0.04 + k * 0.009, 0.0425), _m("noodle"), 0.002, 2, (0, 0, math.radians(8 * (k % 2 * 2 - 1))))
    _part(P, "egg", (0.022, 0.022, 0.003), (-0.012, -0.006, 0.0435), _m("cream"), cyl=True)
    _part(P, "green", (0.018, 0.008, 0.002), (-0.045, -0.006, 0.0435), _m("green"), 0.002, 2)
    _part(P, "logo", (0.07, 0.03, 0.002), (0.072, 0.0, 0.039), _m("cream"), 0.006, 3)
    _part(P, "logo2", (0.05, 0.008, 0.001), (0.072, 0.0, 0.0405), _m("ink"))
    _part(P, "cnt", (0.03, 0.03, 0.002), (0.09, -0.06, 0.039), _m("cream"), cyl=True)
    _part(P, "cnt2", (0.012, 0.012, 0.001), (0.09, -0.06, 0.0405), _m("red"), cyl=True)
    # 비닐 이음매와 손잡이
    _part(P, "seal", (0.25, 0.012, 0.03), (0, 0.098, 0.0), _m("film"), 0.004, 2)
    _part(P, "handle", (0.08, 0.03, 0.006), (0, 0.112, 0.0), _m("film"), 0.008, 3)
    _part(P, "hole", (0.05, 0.012, 0.007), (0, 0.112, 0.0), _m("grey"), 0.005, 3)
    for k, x in enumerate((-0.09, 0.0)):
        _part(P, f"gl{k}", (0.005, 0.15, 0.001), (x, 0.0, 0.039), _m("film"), 0, rot=(0, 0, math.radians(28)))
    return _join(P, name)


def toy_box(name):
    """블록 장난감 상자: 앞 창(안에 블록 텐트가 보임), 위 걸이, 옆 띠, 로고, 연령 표시."""
    P = []
    W, H, D = 0.3, 0.22, 0.07
    _part(P, "box", (W, H, D), (0, 0, 0), _m("box"), 0.004, 2)
    _part(P, "frame", (0.2, 0.13, 0.004), (0.035, -0.02, D / 2), _m("cream"), 0.004, 2)
    _part(P, "win", (0.18, 0.11, 0.004), (0.035, -0.02, D / 2 + 0.001), _m("window"), 0.003, 2)
    # 창 안의 블록 텐트와 나무
    _part(P, "tent", None and 0 or (0.0, 0.0, 0.0), (0, 0, 0), _m("warm"), verts=[(-0.02, -0.068, D / 2 + 0.003), (0.09, -0.068, D / 2 + 0.003), (0.035, 0.02, D / 2 + 0.003)])
    for k in range(4):
        _part(P, f"st{k}", (0.012, 0.012, 0.004), (-0.012 + k * 0.03, -0.074, D / 2 + 0.004), _m("cream"), 0.002, 2)
    _part(P, "tree", (0.0, 0.0, 0.0), (0, 0, 0), _m("green"), verts=[(0.075, -0.06, D / 2 + 0.003), (0.115, -0.06, D / 2 + 0.003), (0.095, 0.0, D / 2 + 0.003)])
    _part(P, "logo", (0.08, 0.045, 0.003), (-0.098, 0.066, D / 2 + 0.001), _m("red"), 0.008, 3)
    _part(P, "logo2", (0.055, 0.008, 0.001), (-0.098, 0.066, D / 2 + 0.003), _m("cream"))
    _part(P, "age", (0.03, 0.03, 0.003), (-0.115, -0.075, D / 2 + 0.001), _m("cream"), cyl=False, bevel=0.012, seg=4)
    _part(P, "age2", (0.012, 0.006, 0.001), (-0.115, -0.075, D / 2 + 0.003), _m("ink"))
    for k in range(4):
        _part(P, f"stud{k}", (0.016, 0.016, 0.006), (-0.12 + k * 0.024, 0.02, D / 2 + 0.003), _m("cream"), cyl=True)
    _part(P, "side", (0.005, H, D), (W / 2 - 0.0025 + 0.0005, 0, 0), _m("box_side"), 0.002, 2)
    _part(P, "top", (W, 0.006, D), (0, H / 2, 0), _m("box_side"), 0.002, 2)
    _part(P, "hang", (0.07, 0.04, 0.004), (0, H / 2 + 0.02, 0), _m("cream"), 0.01, 3)
    _part(P, "hanghole", (0.03, 0.01, 0.005), (0, H / 2 + 0.024, 0), _m("ink"), 0.004, 3)
    return _join(P, name)


def sample_cup(name):
    """시식 종이컵 (위가 +z): 컵, 테두리, 국물과 면, 이쑤시개."""
    P = []
    _part(P, "cup", (0.045, 0.06, 0.06), (0, 0, -0.03), _m("cup"), cyl=True)
    _part(P, "rim", (0.064, 0.064, 0.004), (0, 0, 0.0), _m("cream"), 0.0015, 2, cyl=True)
    _part(P, "soup", (0.057, 0.057, 0.002), (0, 0, -0.003), _m("soup"), cyl=True)
    for k in range(5):
        _part(P, f"n{k}", (0.04, 0.004, 0.003), (0, -0.012 + k * 0.006, -0.0015), _m("noodle"), 0.0015, 2, (0, 0, math.radians(15 * (k % 2 * 2 - 1))))
    _part(P, "pick", (0.0035, 0.0035, 0.08), (0.01, 0.012, 0.02), _m("cream"), cyl=True, rot=(math.radians(25), math.radians(10), 0))
    return _join(P, name)


def can(name):
    """콜라보 캔 (세운 축 = +y): 몸통, 위 뚜껑·따개, 띠, 캐릭터 실루엣 (둥근 머리와 귀)."""
    P = []
    _part(P, "body", (0.066, 0.066, 0.122), (0, 0, 0), _m("warm"), cyl=True, rot=(math.radians(90), 0, 0))
    _part(P, "neck", (0.058, 0.064, 0.01), (0, 0.065, 0), _m("grey"), cyl=True, rot=(math.radians(90), 0, 0))
    _part(P, "lid", (0.054, 0.054, 0.003), (0, 0.071, 0), _m("grey"), cyl=True, rot=(math.radians(90), 0, 0))
    _part(P, "tab", (0.014, 0.003, 0.022), (0.0, 0.073, 0.006), _m("cream"), 0.003, 2)
    _part(P, "band", (0.0672, 0.0672, 0.018), (0, -0.045, 0), _m("navy"), cyl=True, rot=(math.radians(90), 0, 0))
    _part(P, "head", (0.03, 0.026, 0.004), (0, 0.006, 0.033), _m("ink"), 0.012, 4)
    for sx in (-1, 1):
        _part(P, f"ear{sx}", (0.0, 0.0, 0.0), (0, 0, 0), _m("ink"), verts=[(0.006 * sx, 0.016, 0.0345), (0.016 * sx, 0.016, 0.0345), (0.013 * sx, 0.028, 0.0345)])
    _part(P, "body2", (0.034, 0.024, 0.004), (0, -0.018, 0.033), _m("ink"), 0.012, 4)
    return _join(P, name)


def build_packages():
    lib = bpy.data.collections.get("LIB") or bpy.data.collections.new("LIB")
    if lib.name not in [c.name for c in bpy.context.scene.collection.children_recursive]:
        bpy.context.scene.collection.children.link(lib)
    out = {}
    for name, fn in (("PKG_meat_a", lambda n: meat_pack(n, "a")), ("PKG_meat_b", lambda n: meat_pack(n, "b")), ("PKG_ramen", ramen_pack),
                     ("PKG_toybox", toy_box), ("PKG_cup", sample_cup), ("PKG_can", can)):
        out[name] = fn(name)
    return out


def attach_held():
    """HELD_*의 자식들을 PKG 메쉬 하나로 바꾼다 (위치·회전 규칙은 그대로)."""
    pairs = {"meat_a": "PKG_meat_a", "meat_b": "PKG_meat_b", "ramen": "PKG_ramen", "toybox": "PKG_toybox", "samplecup": "PKG_cup", "can": "PKG_can"}
    for held, pkg in pairs.items():
        r = bpy.data.objects.get("HELD_" + held)
        me = bpy.data.meshes.get(pkg)
        if r is None or me is None:
            continue
        for c in list(r.children):
            bpy.data.objects.remove(c, do_unlink=True)
        o = bpy.data.objects.new(f"HELD_{held}_pkg", me); coll("HELD").objects.link(o)
        o.parent = r; o.matrix_parent_inverse = Matrix.Identity(4); o.matrix_basis = Matrix.Identity(4)
        o.visible_shadow = False; o.hide_render = True
    return list(pairs)


def use_pkg(name, pkg, loc, rot, collection, hidden=True, parent=None):
    old = bpy.data.objects.get(name)
    if old:
        bpy.data.objects.remove(old, do_unlink=True)
    o = bpy.data.objects.new(name, bpy.data.meshes[pkg]); coll(collection).objects.link(o)
    o.location = loc; o.rotation_euler = rot
    if parent:
        mw = o.matrix_world.copy(); o.parent = parent; o.matrix_parent_inverse = parent.matrix_world.inverted()
    o.hide_render = hidden; o.hide_viewport = hidden
    return o
