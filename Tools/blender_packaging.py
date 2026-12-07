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
        # 삼겹살: 기와처럼 겹친 긴 슬라이스 5장. 한 장 = 살코기 · 비계 · 살코기 · 비계 띠, 끝은 둥글게, 살짝 물결
        # 11/28: 띠마다 둥근 막대로 만들면 진열장 확대(M15)에서 '연필 묶음'처럼 보였음 → 슬라이스 = 납작한 판 하나 + 위에 비계 줄무늬 두 줄
        for i in range(5):
            y = -0.044 + i * 0.022; z = 0.005 + i * 0.004; t = random.uniform(-3, 3); x0 = random.uniform(-0.003, 0.003)
            _part(P, f"s{i}", (0.172, 0.027, 0.006), (x0, y, z), _m("meat"), 0.0015, 1, (math.radians(-10), 0, math.radians(t)))
            ca, sa = math.cos(math.radians(-10)), math.sin(math.radians(-10))
            for j, yo in enumerate((-0.004, 0.008)):
                zz = z + 0.0032 + yo * sa
                _poly(P, f"f{i}{j}", [(x0 - 0.084, y + yo * ca - 0.002), (x0 + 0.084, y + yo * ca - 0.002), (x0 + 0.084, y + yo * ca + 0.002), (x0 - 0.084, y + yo * ca + 0.002)], zz, _m("fat"))
    else:
        # 목살: 두툼한 덩어리 3개, 가장자리에 비계 띠와 안쪽 마블링 조각
        for i, (x, w) in enumerate(((-0.055, 0.06), (0.005, 0.062), (0.064, 0.058))):
            _part(P, f"c{i}", (w, 0.1, 0.024), (x, 0.0, 0.013), _m("meat"), 0.01, 3, sphere=False)
            _part(P, f"e{i}", (w * 0.92, 0.012, 0.02), (x, 0.046, 0.012), _m("fat"), 0.005, 2)
            for k in range(2):                       # 마블링: 흰 네모 대신 가늘게 굽은 줄 두 개
                y0 = random.uniform(-0.03, 0.02); amp = random.uniform(0.004, 0.008); ph = random.uniform(0, 6)
                pts = [(x - w * 0.38 + w * 0.76 * t, y0 + amp * math.sin(t * 5 + ph)) for t in [j / 10 for j in range(11)]]
                _poly(P, f"mb{i}{k}", [(px, py - 0.0012) for px, py in pts] + [(px, py + 0.0012) for px, py in pts[::-1]], 0.0252, _m("fat"))
    # 11/28: 랩 반짝임 사선 두 줄과 바코드 줄이 생성 그림에서 '포장 위 이상한 막대'로 그려져 뺌.
    # 랩은 트레이 위를 덮는 얇은 투명 막(생성 도구가 비닐로 그림), 라벨은 무지 흰 칸 + 주황 가격 칸만.
    # 11/29: 상표가 z=0.031 고정이라 고기가 없는 구석 위 3cm에 떠 있었고, 생성 그림이 '떠 있는 카드'로 그림.
    # → 상표는 항상 고기 바로 위에 붙는다 (손에 들었을 때 오른쪽 아래). 삼겹살은 기울어진 슬라이스를 따라 10도, 목살은 덩어리 윗면에 평평하게.
    ly, lz, tilt = (-0.043, 0.0155, 10) if kind == "a" else (-0.028, 0.0262, 0)
    tr = math.radians(tilt)
    _part(P, "lab", (0.07, 0.04, 0.0015), (0.052, ly, lz), _m("label"), 0.004, 2, (tr, 0, 0))
    _part(P, "price", (0.03, 0.014, 0.0008), (0.065, ly - 0.007, lz - 0.007 * math.tan(tr) + 0.0013), _m("warm"), 0.002, 2, (tr, 0, 0))
    return _join(P, name)


def _poly(P, name, pts, z, mat):
    """앞면(+z) 위의 평평한 그림 조각 (2D 점 목록, 반시계)."""
    return _part(P, name, (0, 0, 0), (0, 0, 0), mat, verts=[(x, y, z) for x, y in pts])


def ramen_pack(name):
    """라면 5개 묶음: 가로로 긴 베개 모양 비닐 봉지, 양 끝 이음매 (손잡이 없음, 12/1).
    11/28: 앞면의 동그란 그릇 + 로고 칸이 'M' 글자처럼 보였음 → 옆에서 본 큰 그릇에 빨간 국물,
    젓가락으로 들어 올린 면, 김 세 줄, 오른쪽 위 고추 하나 (글자처럼 보이는 칸은 모두 뺌)."""
    P = []
    _part(P, "body", (0.26, 0.19, 0.075), (0, 0, 0), _m("warm"), 0.028, 4)
    _part(P, "band", (0.262, 0.04, 0.079), (0, 0.06, 0.0), _m("red"), 0.028, 4)
    zf = 0.0385; cx, cy = -0.01, -0.03
    bowl = [(cx + 0.062 * math.cos(t), cy - 0.04 * math.sin(t)) for t in [math.pi * k / 16 for k in range(17)]]
    _poly(P, "bowl", bowl, zf, _m("ink"))
    _poly(P, "bowlfoot", [(cx - 0.02, cy - 0.046), (cx + 0.02, cy - 0.046), (cx + 0.016, cy - 0.038), (cx - 0.016, cy - 0.038)], zf, _m("ink"))
    soup = [(cx + 0.06 * math.cos(t), cy + 0.011 * math.sin(t)) for t in [math.tau * k / 24 for k in range(24)]]
    _poly(P, "soup", soup, zf + 0.0008, _m("soup"))
    _poly(P, "egg", [(cx - 0.03 + 0.012 * math.cos(t), cy + 0.004 + 0.007 * math.sin(t)) for t in [math.tau * k / 16 for k in range(16)]], zf + 0.0016, _m("cream"))
    _poly(P, "yolk", [(cx - 0.03 + 0.005 * math.cos(t), cy + 0.004 + 0.003 * math.sin(t)) for t in [math.tau * k / 12 for k in range(12)]], zf + 0.0022, _m("warm"))
    for k, (x0, x1) in enumerate(((0.005, 0.03), (0.012, 0.036), (0.019, 0.041), (0.026, 0.047))):   # 들어 올린 면 가닥
        pts = []
        for i in range(9):
            v = i / 8; x = cx + x0 + (x1 - x0) * v + 0.003 * math.sin(v * 9 + k); y = cy + 0.004 + 0.062 * v
            pts.append((x, y))
        left = [(x - 0.0022, y) for x, y in pts]; right = [(x + 0.0022, y) for x, y in pts[::-1]]
        _poly(P, f"noodle{k}", left + right, zf + 0.0012, _m("noodle"))
    for k, dx in enumerate((0.0, 0.009)):                                                             # 젓가락
        a = (cx + 0.02 + dx, cy + 0.07); b = (cx + 0.085 + dx, cy + 0.04)
        _poly(P, f"chop{k}", [(a[0], a[1] + 0.002), (a[0], a[1] - 0.002), (b[0], b[1] - 0.0015), (b[0], b[1] + 0.0015)], zf + 0.0018, _m("cream"))
    for k, x in enumerate((-0.045, -0.025, -0.005)):                                                  # 김
        pts = [(cx + x + 0.004 * math.sin(i * 1.3), cy + 0.022 + i * 0.006) for i in range(7)]
        _poly(P, f"steam{k}", [(px - 0.0015, py) for px, py in pts] + [(px + 0.0015, py) for px, py in pts[::-1]], zf + 0.0008, _m("cream"))
    _poly(P, "chili", [(0.07, 0.022), (0.085, 0.028), (0.094, 0.02), (0.1, 0.004), (0.098, -0.008), (0.09, 0.006), (0.078, 0.016)], zf, _m("red"))
    _poly(P, "chili_top", [(0.066, 0.02), (0.072, 0.03), (0.08, 0.03), (0.076, 0.022)], zf + 0.0006, _m("green"))
    # 12/1: 위쪽 손잡이를 뺌 (생성 그림에서 가방 · 아이스박스처럼 보였음). 실제 멀티팩처럼 양 끝을 눌러 붙인 납작한 이음매만 둔다.
    for sx in (-1, 1):
        _part(P, f"seal{sx}", (0.016, 0.17, 0.004), (0.137 * sx, 0, 0.0), _m("warm"), 0.001, 1)
    return _join(P, name)


def toy_box(name):
    """블록 장난감 상자: 앞 창(안에 블록 텐트가 보임), 위 걸이, 옆 띠, 로고, 연령 표시."""
    P = []
    W, H, D = 0.3, 0.22, 0.07
    _part(P, "box", (W, H, D), (0, 0, 0), _m("box"), 0.004, 2)
    _part(P, "frame", (0.2, 0.13, 0.004), (0.035, -0.02, D / 2), _m("cream"), 0.004, 2)
    _part(P, "win", (0.18, 0.11, 0.004), (0.035, -0.02, D / 2 + 0.001), _m("window"), 0.003, 2)
    # 11/28: 창 안 그림이 납작한 세모라 장난감으로 안 읽혔음 → 블록으로 조립한 자동차가 입체로 튀어나옴
    z0 = D / 2 + 0.003; ox, oy = 0.035, -0.045
    _part(P, "car_plate", (0.13, 0.01, 0.008), (ox, oy, z0 + 0.004), _m("red"), 0.0015, 2)
    _part(P, "car_body", (0.12, 0.026, 0.012), (ox, oy + 0.018, z0 + 0.006), _m("red"), 0.0015, 2)
    _part(P, "car_cab", (0.055, 0.03, 0.012), (ox - 0.01, oy + 0.046, z0 + 0.006), _m("cream"), 0.0015, 2)
    _part(P, "car_glass", (0.04, 0.018, 0.002), (ox - 0.01, oy + 0.048, z0 + 0.0125), _m("window"), 0.001, 1)
    for k, x in enumerate((-0.04, 0.04)):
        _part(P, f"wheel{k}", (0.03, 0.03, 0.01), (ox + x, oy - 0.002, z0 + 0.008), _m("ink"), cyl=True)
        _part(P, f"hub{k}", (0.012, 0.012, 0.003), (ox + x, oy - 0.002, z0 + 0.014), _m("grey"), cyl=True)
    for k in range(4):                                                   # 위 블록 돌기
        _part(P, f"cstud{k}", (0.009, 0.009, 0.006), (ox - 0.032 + k * 0.016, oy + 0.064, z0 + 0.006), _m("cream"), cyl=True, rot=(math.radians(90), 0, 0))
    for k in range(2):
        _part(P, f"bstud{k}", (0.009, 0.009, 0.006), (ox + 0.035 + k * 0.016, oy + 0.034, z0 + 0.006), _m("red"), cyl=True, rot=(math.radians(90), 0, 0))
    _part(P, "logo", (0.08, 0.045, 0.003), (-0.098, 0.066, D / 2 + 0.001), _m("red"), 0.008, 3)
    for k in range(3):                                                   # 로고 = 흰 돌기 3개 (글자 없음)
        _part(P, f"logostud{k}", (0.012, 0.012, 0.004), (-0.118 + k * 0.02, 0.066, D / 2 + 0.004), _m("cream"), cyl=True)
    _part(P, "age", (0.03, 0.03, 0.003), (-0.115, -0.075, D / 2 + 0.001), _m("cream"), cyl=False, bevel=0.012, seg=4)
    _part(P, "age2", (0.014, 0.01, 0.004), (-0.115, -0.075, D / 2 + 0.003), _m("red"), 0.001, 1)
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


def _wrap(P, name, pts, R, mat, lift=0.0004):
    """2D 그림(가로 = 둘레 길이 u, 세로 = 높이 v)을 반지름 R 원통(축 +y, 앞 +z) 표면에 감아 붙인다."""
    bm = bmesh.new()
    vs = [bm.verts.new((u, v, 0)) for u, v in pts]
    bm.faces.new(vs)
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    bmesh.ops.subdivide_edges(bm, edges=list(bm.edges), cuts=3, use_grid_fill=True)
    r = R + lift
    for v in bm.verts:
        u, h = v.co.x, v.co.y; t = u / r
        v.co = (r * math.sin(t), h, r * math.cos(t))
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); me.materials.append(mat)
    P.append(o)
    return o


def _circle(cx, cy, rx, ry, n=20):
    return [(cx + rx * math.cos(math.tau * k / n), cy + ry * math.sin(math.tau * k / n)) for k in range(n)]


def can(name):
    """콜라보 캔 (세운 축 = +y, 앞 = +z). 355ml 크기 (지름 6.6cm, 높이 12.2cm).
    11/28: 원통 + 네모 두 개라 캔으로 안 보였음 → 어깨가 좁아지는 목, 테두리, 오목한 뚜껑과 따개 고리, 아래 모서리 깎임,
    몸통에 감긴 그림: 위 · 아래 남색 띠, 가운데 크림색 고양이 얼굴(귀 · 눈 · 코), 옆으로 작은 발자국."""
    P = []
    R = 0.033; X90 = (math.radians(90), 0, 0)
    _part(P, "body", (0.066, 0.066, 0.104), (0, -0.004, 0), _m("warm"), cyl=True, rot=X90)
    # cyl + X90 회전: size[0] 반지름이 위(+y), size[1]이 아래
    _part(P, "shoulder", (0.056, 0.066, 0.012), (0, 0.054, 0), _m("grey"), cyl=True, rot=X90)
    _part(P, "rim", (0.057, 0.057, 0.004), (0, 0.0615, 0), _m("grey"), 0.0015, 2, cyl=True, rot=X90)
    _part(P, "lid", (0.05, 0.05, 0.002), (0, 0.0605, 0), _m("cream"), cyl=True, rot=X90)
    _part(P, "tabring", (0.014, 0.0025, 0.024), (0.0, 0.0625, 0.006), _m("grey"), 0.005, 3)
    _part(P, "tabhole", (0.007, 0.003, 0.009), (0.0, 0.0628, 0.011), _m("ink"), 0.003, 2)
    _part(P, "base", (0.066, 0.058, 0.008), (0, -0.06, 0), _m("grey"), cyl=True, rot=X90)
    _part(P, "band_t", (0.0668, 0.0668, 0.016), (0, 0.04, 0), _m("navy"), cyl=True, rot=X90)
    _part(P, "band_b", (0.0668, 0.0668, 0.012), (0, -0.05, 0), _m("navy"), cyl=True, rot=X90)
    hy = -0.004
    _wrap(P, "face", _circle(0, hy, 0.019, 0.016, 28), R + 0.0005, _m("cream"))
    for sx in (-1, 1):
        _wrap(P, f"ear{sx}", [(0.006 * sx, hy + 0.01), (0.019 * sx, hy + 0.006), (0.016 * sx, hy + 0.025)][::sx], R + 0.0005, _m("cream"))
        _wrap(P, f"eye{sx}", _circle(0.007 * sx, hy + 0.002, 0.0028, 0.0038, 12), R + 0.001, _m("ink"))
        _wrap(P, f"paw{sx}", _circle(0.03 * sx, -0.032, 0.005, 0.0045, 12), R + 0.0005, _m("cream"))
    _wrap(P, "nose", [(-0.0025, hy - 0.004), (0.0025, hy - 0.004), (0.0, hy - 0.0075)][::-1], R + 0.001, _m("red"))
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


def refresh_meat():
    """고기 포장 두 개만 다시 만들고 장면의 모든 사용처를 새 메쉬로 바꾼다 (11/29 상표 위치)."""
    n = 0
    for name, kind in (("PKG_meat_a", "a"), ("PKG_meat_b", "b")):
        me = meat_pack(name, kind)
        for o in bpy.data.objects:
            if o.type == "MESH" and o.data.name == name + "_old":
                o.data = me; n += 1
        old = bpy.data.meshes.get(name + "_old")
        if old and old.users == 0:
            bpy.data.meshes.remove(old)
    return n


def refresh_ramen():
    """라면 묶음만 다시 만들고 장면의 모든 사용처를 새 메쉬로 바꾼다 (12/1 손잡이 삭제)."""
    me = ramen_pack("PKG_ramen"); n = 0
    for o in bpy.data.objects:
        if o.type == "MESH" and o.data.name == "PKG_ramen_old":
            o.data = me; n += 1
    old = bpy.data.meshes.get("PKG_ramen_old")
    if old and old.users == 0:
        bpy.data.meshes.remove(old)
    return n


def refresh_packages():
    """PKG 메쉬를 새 디자인으로 다시 만들고, 예전 메쉬(…_old)를 쓰던 장면 물건을 모두 새 메쉬로 바꾼다 (11/28)."""
    new = build_packages()
    n = 0
    for o in bpy.data.objects:
        if o.type == "MESH" and o.data.name.endswith("_old") and o.data.name[:-4] in new:
            o.data = new[o.data.name[:-4]]; n += 1
    for me in [m for m in bpy.data.meshes if m.name.endswith("_old") and m.users == 0]:
        bpy.data.meshes.remove(me)
    return n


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
