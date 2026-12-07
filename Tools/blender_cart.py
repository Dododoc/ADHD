"""마트 카트를 철망 카트에서 플라스틱 카트로 바꾼다 (12/6).

모양: 짙은 회색 플라스틱 마름모 격자 바구니 + 노란 앞 테두리 + 노란 뒤판(아이 좌석)과 손잡이 + 노란 파이프 받침.
손잡이는 양옆 노란 날개판에 꽂혀 있어 바구니와 한 몸으로 보인다.

mart_layout_v02.blend 에서:  exec(open('Tools/blender_cart.py', encoding='utf-8').read()); cart_plastic()
예전 철망 부품은 지우지 않고 숨김 묶음 CART_old 로 옮긴다 (렌더 스크립트가 카트 자식을 모두 켜기 때문에 부모에서 뗀다).
"""
import bpy, bmesh
from mathutils import Vector

OLD = ("PROP_cart_basket", "PROP_cart_cap_", "PROP_cart_handle", "PROP_cart_leg_", "PROP_cart_rail_", "PROP_cart_rim", "PROP_cart_tray")
NEW = "PROP_cart_p_"
Y0, Y1 = 0.10, 0.95          # 회색 바구니의 내 쪽 끝, 앞쪽 끝 (카트 기준 y)
WN, WF = 0.28, 0.22          # 반폭: 내 쪽, 앞쪽
ZB, ZTN, ZTF = 0.50, 0.96, 0.90
HY, HZ = -0.06, 1.02         # 손잡이


def _toon(name, rgb):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials["TOON_red"].copy(); m.name = name
    ramp = next(n for n in m.node_tree.nodes if n.type == "VALTORGB").color_ramp
    lum = lambda c: 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2]
    top = max(lum(e.color) for e in ramp.elements) or 1.0
    for e in ramp.elements:
        k = lum(e.color) / top
        e.color = (rgb[0] * k, rgb[1] * k, rgb[2] * k, 1)
    m.diffuse_color = (*rgb, 1)
    return m


def _add(o, cart):
    for c in cart.users_collection: c.objects.link(o)
    o.parent = cart
    return o


def _tubes(name, lines, r, mat, cart):
    cu = bpy.data.curves.new(name, "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = r; cu.bevel_resolution = 1; cu.use_fill_caps = True
    for pts in lines:
        s = cu.splines.new("POLY"); s.points.add(len(pts) - 1)
        for p, q in zip(s.points, pts): p.co = (*q, 1)
    cu.materials.append(mat)
    return _add(bpy.data.objects.new(name, cu), cart)


def _plate(name, yz, x, th, mat, cart):
    """(y, z) 다각형을 x 방향으로 두께 th만큼 민 판."""
    bm = bmesh.new()
    a = [bm.verts.new((x - th / 2, y, z)) for y, z in yz]; b = [bm.verts.new((x + th / 2, y, z)) for y, z in yz]
    bm.faces.new(a); bm.faces.new(list(reversed(b)))
    n = len(yz)
    for i in range(n): bm.faces.new((a[i], b[i], b[(i + 1) % n], a[(i + 1) % n]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(mat)
    return _add(bpy.data.objects.new(name, me), cart)


def _lattice(A, B, C, D, nu, nv):
    """네 모서리 A(0,0) B(1,0) C(1,1) D(0,1) 사이의 마름모 격자 선분들."""
    A, B, C, D = map(Vector, (A, B, C, D))
    P = lambda u, v: tuple((A.lerp(B, u / nu)).lerp(D.lerp(C, u / nu), v / nv))
    out = []
    for c in range(-nv + 1, nu):
        t0, t1 = max(0, -c), min(nv, nu - c)
        if t1 > t0: out.append([P(c + t0, t0), P(c + t1, t1)])
    for c in range(1, nu + nv):
        t0, t1 = max(0, c - nu), min(nv, c)
        if t1 > t0: out.append([P(c - t0, t0), P(c - t1, t1)])
    return out


def cart_plastic():
    cart = bpy.data.objects["PROP_cart"]
    for o in [o for o in bpy.data.objects if o.name.startswith(NEW)]:
        bpy.data.objects.remove(o, do_unlink=True)
    old = bpy.data.collections.get("CART_old") or bpy.data.collections.new("CART_old")
    if old.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(old)
    old.hide_render = True; old.hide_viewport = True
    for o in [o for o in bpy.data.objects if o.name.startswith(OLD) and not o.name.startswith(NEW)]:
        o.parent = None
        for c in list(o.users_collection): c.objects.unlink(o)
        old.objects.link(o)

    grey = _toon("TOON_cart_grey", (0.24, 0.26, 0.29)); yel = _toon("TOON_cart_yellow", (0.95, 0.70, 0.16))
    zt = lambda y: ZTN + (ZTF - ZTN) * (y - Y0) / (Y1 - Y0)
    w = lambda y: WN + (WF - WN) * (y - Y0) / (Y1 - Y0)
    c = lambda s, y, z: (s * w(y), y, z)

    lat = []
    for s in (-1, 1):                                                   # 옆벽
        lat += _lattice(c(s, Y0, ZB), c(s, Y1, ZB), c(s, Y1, ZTF), c(s, Y0, ZTN), 12, 6)
    lat += _lattice(c(-1, Y1, ZB), c(1, Y1, ZB), c(1, Y1, ZTF), c(-1, Y1, ZTF), 6, 6)      # 앞벽
    lat += _lattice(c(-1, Y0, ZB), c(1, Y0, ZB), c(1, Y1, ZB), c(-1, Y1, ZB), 6, 10)       # 바닥
    _tubes(NEW + "lattice", lat, 0.006, grey, cart)

    frame = [[c(s, Y0, ZB), c(s, Y1, ZB)] for s in (-1, 1)] + [[c(-1, Y1, ZB), c(1, Y1, ZB)], [c(-1, Y0, ZB), c(1, Y0, ZB)]]
    frame += [[c(s, y, ZB), c(s, y, zt(y))] for s in (-1, 1) for y in (Y0, Y1)]             # 모서리 기둥
    ym = Y1 - 0.14
    frame += [[c(s, Y0, ZTN), c(s, ym, zt(ym))] for s in (-1, 1)]                           # 윗 테두리 (옆, 회색)
    _tubes(NEW + "frame", frame, 0.014, grey, cart)
    _tubes(NEW + "rim_front", [[c(-1, ym, zt(ym)), c(-1, Y1, ZTF), c(1, Y1, ZTF), c(1, ym, zt(ym))]], 0.02, yel, cart)   # 앞 테두리 (노랑)

    for s in (-1, 1):                                                   # 노란 날개판: 바구니 뒤 끝에서 손잡이까지
        _plate(NEW + f"wing_{s}", [(Y0 + 0.02, 0.58), (Y0 + 0.02, ZTN + 0.01), (HY, HZ + 0.025), (HY - 0.02, HZ - 0.03), (0.0, 0.74)], s * (WN + 0.005), 0.022, yel, cart)
        _plate(NEW + f"side_{s}", [(0.0, 0.62), (Y0 + 0.02, 0.62), (0.34, ZB), (0.16, 0.13), (0.03, 0.13)], s * 0.25, 0.028, grey, cart)   # 회색 옆판 (뒤 다리)
    _tubes(NEW + "handle", [[(-WN - 0.005, HY, HZ), (WN + 0.005, HY, HZ)]], 0.021, yel, cart)
    seat = _lattice((-WN + 0.02, 0.07, 0.60), (WN - 0.02, 0.07, 0.60), (WN - 0.02, -0.01, 0.99), (-WN + 0.02, -0.01, 0.99), 8, 5)
    _tubes(NEW + "seat", seat, 0.007, yel, cart)                        # 노란 뒤판 (아이 좌석 등받이)
    _tubes(NEW + "seat_frame", [[(-WN + 0.02, 0.07, 0.60), (WN - 0.02, 0.07, 0.60)], [(-WN + 0.02, -0.01, 0.99), (WN - 0.02, -0.01, 0.99)]], 0.014, yel, cart)

    base = []
    for s in (-1, 1):                                                   # 노란 파이프 받침
        base.append([(s * 0.22, 0.10, 0.14), (s * 0.20, 0.76, 0.14), (s * 0.19, 0.86, 0.20), (s * 0.19, 0.86, 0.34), (s * 0.19, 0.74, ZB)])
    base.append([(-0.21, 0.45, 0.14), (0.21, 0.45, 0.14)])
    _tubes(NEW + "base", base, 0.017, yel, cart)
    return [o.name for o in bpy.data.objects if o.name.startswith(NEW)]


def cart_wire():
    """플라스틱 카트를 접고 철망 카트로 되돌린다 (12/6 저녁, 사용자 결정). 손잡이만 고친다:
    빨간 막대가 바구니 뒤 테두리보다 11cm 위 · 13cm 뒤에 있고, 굵은 은색 팔 두 개가 테두리 모서리에서 비스듬히 올라와 막대 양 끝에 꽂힌다
    (붙어 있지도, 따로 놀지도 않게. 막대 폭 = 바구니 폭)."""
    cart = bpy.data.objects["PROP_cart"]
    for o in [o for o in bpy.data.objects if o.name.startswith(NEW)]:
        bpy.data.objects.remove(o, do_unlink=True)
    old = bpy.data.collections.get("CART_old")
    for o in (list(old.objects) if old else []):
        old.objects.unlink(o)
        for c in cart.users_collection: c.objects.link(o)
        o.parent = cart; o.matrix_parent_inverse.identity(); o.location = (0, 0, 0)
    # 사용자가 준 1인칭 카트 사진(Art/Concept/ref/cart_firstperson_ref.png)대로: 막대는 바구니보다 조금 넓고(반폭 0.345 > 0.28),
    # 양 끝에서 은색 팔이 앞 · 안쪽으로 비스듬히 내려가 바구니 뒤 모서리에 닿는다. 막대는 테두리보다 11cm 위, 19cm 뒤.
    W, WB, BY, BZ = 0.28, 0.345, -0.19, 1.09
    EY, EZ = -0.15, 1.075
    def poly(name, pts, r):
        cu = bpy.data.objects[name].data
        while cu.splines: cu.splines.remove(cu.splines[0])
        s = cu.splines.new("POLY"); s.points.add(len(pts) - 1)
        for p, q in zip(s.points, pts): p.co = (*q, 1)
        cu.bevel_depth = r; cu.use_fill_caps = True
    poly("PROP_cart_handle", [(-WB, EY, EZ), (-WB, BY, BZ), (WB, BY, BZ), (WB, EY, EZ)], 0.019)
    poly("PROP_cart_handle_arm_L", [(-W, 0.03, 0.98), (-WB, EY, EZ)], 0.015)
    poly("PROP_cart_handle_arm_R", [(W, 0.03, 0.98), (WB, EY, EZ)], 0.015)
    # 테두리와 손잡이 팔은 짙은 강철색: 바닥과 같은 밝은 회색이면 렌더에서 선이 안 읽혀 그림 도구가 구조를 놓친다 (12/6 밤)
    dark = _toon("TOON_cart_frame", (0.16, 0.18, 0.22))
    for n in ("PROP_cart_handle_arm_L", "PROP_cart_handle_arm_R", "PROP_cart_rim"):
        o = bpy.data.objects.get(n)
        if o: o.data.materials.clear(); o.data.materials.append(dark)
    return sorted(o.name for o in cart.children if o.name.startswith("PROP_cart_") and not o.name.startswith(("PROP_cartvar", "PROP_cartgood")))
