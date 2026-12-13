"""시작 장면용 마트 주차장 (낮). 차 안(조수석)에서 앞 유리와 옆 창으로 보이는 바깥.

BlenderMCP에서 camp_layout 파일을 연 뒤:
    exec(open(r"...\\Tools\\blender_parking_lot.py", encoding="utf-8").read()); build_all()

두 벌을 만든다 (둘 다 평소에는 렌더에서 숨김, 컷 파일의 show로 켠다).
    CARDAY2_  차가 주차 칸에 선 뒤의 바깥 (O-2 끝, O-4)
    CARDAY3_  5m 뒤에서 들어오는 중의 바깥 (O-2 시작): 같은 바깥을 +y로 5m 민 것
    CARDAYX_  차의 앞부분 (대시보드 윗면 · 보닛 · 룸미러). 앞 유리로 내다보는 컷에서 같이 켠다
좌표: 차 앞 = +y, 조수석 문 = +x. 우리 차는 x 28.96~30.64, 조수석 눈 (30, -30.32). 주차 칸 폭 2.4m.
기존 CARDAY_ (K3-1b 트렁크 장면, O-3)는 그대로 둔다.
"""
import bpy, bmesh, math
from mathutils import Vector

exec(open(__import__("os").path.join(__import__("os").path.dirname(bpy.data.filepath), "..", "..", "..", "Tools", "blender_toon_lib.py"), encoding="utf-8").read())

BAY = 2.4
X0 = 28.6          # 우리 칸의 왼쪽 선
ROW_Y = (-32.5, -27.5)     # 우리 줄의 칸 (앞 = -27.5)
OPP_Y = (-21.5, -16.5)     # 통로 건너 맞은편 줄
WALK_Y = -15.0             # 인도 가운데
MART_Y = -13.4             # 마트 정면


def _mats():
    return {
        "asphalt": toon("LOT_asphalt", "#8b8e98", "#7b7e89", "#6a6d78"), "line": toon("LOT_line", "#f1efe6"),
        "walk": toon("LOT_walk", "#cfc9bd"), "stop": toon("LOT_stop", "#e8c44a"),
        "wall": toon("LOT_wall", "#efe6d6"), "band": toon("LOT_band", "#d9532b"), "glass": toon("LOT_glass", "#8fc4d8", "#6fa9c2", "#4d86a3"),
        "frame": toon("LOT_frame", "#3b4252"), "canopy": toon("LOT_canopy", "#f6f1e6"), "poster_a": toon("LOT_poster_a", "#f2b84b"),
        "poster_b": toon("LOT_poster_b", "#7fb069"), "sign": toon("LOT_sign", "#fbf7ee"), "logo": toon("LOT_logo", "#d9532b"),
        "cartm": toon("LOT_cartm", "#b9bec8"), "carth": toon("LOT_carth", "#c8382c"),   # 카트: 철망(은회색) + 빨간 손잡이
        "trunk": toon("LOT_trunk", "#7a5a44"), "leaf": toon("LOT_leaf", "#6fa862", "#588d51", "#427443"), "hedge": toon("LOT_hedge", "#5f9a5a", "#4c8150", "#3a6945"),
        "pole": toon("LOT_pole", "#5a6070"), "far": toon("LOT_far", "#c9d3dc"), "sky": emit("LOT_sky", "#bfe1f3"), "cloud": emit("LOT_cloud", "#f4fbff"),
        "tire": toon("LOT_tire", "#2b2e36"), "carglass": toon("LOT_carglass", "#56677a", "#44546a", "#33415a"), "lamp_red": toon("LOT_lampred", "#c8382c"),
        "skin": toon("LOT_skin", "#e8b99a"),
    }


CAR_COLS = ["#e9e6df", "#b23a34", "#3f6fa3", "#aab2bd", "#40454f", "#d8b24a", "#5f8f7a"]


def _hide(o):
    o.hide_render = True
    o.hide_viewport = True
    return o


def _mesh(name, bm, mat, smooth=False):
    old = bpy.data.objects.get(name)
    if old:
        bpy.data.objects.remove(old, do_unlink=True)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(mat)
    for p in me.polygons:
        p.use_smooth = smooth
    o = bpy.data.objects.new(name, me); coll("SET").objects.link(o)
    return o


def _cyl(name, loc, r, depth, mat, axis="x", seg=12):
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=depth)
    o = _mesh(name, bm, mat); o.location = loc
    o.rotation_euler = (0, math.radians(90), 0) if axis == "x" else (math.radians(90), 0, 0) if axis == "y" else (0, 0, 0)
    return _hide(o)


def _ball(name, loc, r, mat, scale=(1, 1, 1), sub=1, smooth=False):
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
    o = _mesh(name, bm, mat, smooth); o.location = loc; o.scale = scale
    return _hide(o)


def _box(name, loc, size, mat, rot=(0, 0, 0)):
    return _hide(box(name, loc, size, mat, collection="SET", rot=rot))


# 12/6: 상자 두 개를 쌓은 차 → 옆모습을 가진 차 (경사진 보닛 · 앞 유리, 좁아지는 지붕, 창과 기둥, 바퀴 테두리, 미러).
# 세 종류: 0 세단 / 1 해치백 / 2 SUV.  값 = 몸통 옆모습 (y, z), 창 아랫줄 높이, 지붕 높이, 지붕의 뒤 · 앞 끝, 창 아랫줄의 뒤 · 앞 끝, 바퀴 반지름
CAR_KINDS = [
    dict(prof=[(-2.1, 0.34), (2.1, 0.34), (2.1, 0.64), (2.0, 0.80), (0.95, 0.93), (-1.5, 0.93), (-2.04, 0.86), (-2.1, 0.62)], belt=0.93, roof=1.42, top=(-0.85, 0.2), base=(-1.5, 0.95), r=0.33),
    dict(prof=[(-2.0, 0.34), (2.0, 0.34), (2.0, 0.64), (1.9, 0.80), (0.85, 0.93), (-1.92, 0.93), (-2.0, 0.7)], belt=0.93, roof=1.47, top=(-1.6, 0.15), base=(-1.92, 0.85), r=0.33),
    dict(prof=[(-2.15, 0.38), (2.15, 0.38), (2.15, 0.74), (2.05, 0.94), (0.9, 1.04), (-2.08, 1.04), (-2.15, 0.8)], belt=1.04, roof=1.70, top=(-1.9, 0.1), base=(-2.08, 0.8), r=0.37),
]


def _poly_obj(name, verts, faces, mat):
    bm = bmesh.new()
    vs = [bm.verts.new(v) for v in verts]
    for f in faces:
        bm.faces.new([vs[i] for i in f])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    return _hide(_mesh(name, bm, mat))


def _car(p, n, cx, cy, nose, colour, M):
    """nose = +1이면 앞이 +y, -1이면 -y. 길이 약 4.2, 폭 1.75."""
    K = CAR_KINDS[n % 3]
    body = toon(f"LOT_car_{colour[1:]}", colour)
    W = lambda x, y, z: (cx + x, cy + y * nose, z)
    hw = 0.875
    # 몸통: 옆모습을 폭만큼 밀어 냄
    pr = K["prof"]; m = len(pr)
    verts = [W(-hw, y, z) for y, z in pr] + [W(hw, y, z) for y, z in pr]
    faces = [list(range(m)), list(range(m, 2 * m))] + [[k, (k + 1) % m, m + (k + 1) % m, m + k] for k in range(m)]
    _poly_obj(f"{p}car{n}_body", verts, faces, body)
    # 지붕 칸: 위로 갈수록 좁아짐
    (b0, b1), (t0, t1), zb, zt = K["base"], K["top"], K["belt"], K["roof"]
    wb, wt = 0.83, 0.70
    cab = [W(-wb, b0, zb), W(wb, b0, zb), W(wb, b1, zb), W(-wb, b1, zb), W(-wt, t0, zt), W(wt, t0, zt), W(wt, t1, zt), W(-wt, t1, zt)]
    _poly_obj(f"{p}car{n}_cabin", cab, [[0, 1, 2, 3], [4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]], body)
    # 창: 지붕 칸의 네 면 위에 조금 띄운 판 (가장자리는 기둥으로 남김). 옆면은 앞문 · 뒷문 창 두 장
    cen = Vector(W(0, (b0 + b1) / 2, (zb + zt) / 2))
    gv, gf = [], []

    def patch(q, u0, u1, v0, v1):
        a, b, c, d = [Vector(x) for x in q]      # 아래 왼쪽, 아래 오른쪽, 위 오른쪽, 위 왼쪽
        P = lambda u, v: (a.lerp(b, u)).lerp(d.lerp(c, u), v)
        pts = [P(u0, v0), P(u1, v0), P(u1, v1), P(u0, v1)]
        nrm = (pts[1] - pts[0]).cross(pts[3] - pts[0]).normalized()
        if nrm.dot(pts[0] - cen) < 0:
            nrm = -nrm
        k = len(gv)
        gv.extend([tuple(x + nrm * 0.015) for x in pts]); gf.append([k, k + 1, k + 2, k + 3])

    patch((cab[3], cab[2], cab[6], cab[7]), 0.07, 0.93, 0.12, 0.9)      # 앞 유리
    patch((cab[1], cab[0], cab[4], cab[5]), 0.07, 0.93, 0.14, 0.9)      # 뒤 유리
    for q in ((cab[0], cab[3], cab[7], cab[4]), (cab[2], cab[1], cab[5], cab[6])):   # 왼쪽, 오른쪽
        patch(q, 0.07, 0.47, 0.14, 0.9); patch(q, 0.53, 0.93, 0.14, 0.9)
    _poly_obj(f"{p}car{n}_glass", gv, gf, M["carglass"])
    # 아래 테두리 · 범퍼 · 문 선 · 손잡이 · 미러 · 번호판 · 등
    L = pr[1][0]
    _box(f"{p}car{n}_sill", W(0, 0, pr[0][1] + 0.06), (1.78, 2 * L + 0.02, 0.12), M["frame"])
    _box(f"{p}car{n}_bumper_f", W(0, L + 0.03, 0.5), (1.72, 0.1, 0.2), M["frame"])
    _box(f"{p}car{n}_bumper_b", W(0, -L - 0.03, 0.5), (1.72, 0.1, 0.2), M["frame"])
    _box(f"{p}car{n}_plate_f", W(0, L + 0.085, 0.5), (0.46, 0.02, 0.12), M["sign"])
    _box(f"{p}car{n}_plate_b", W(0, -L - 0.085, 0.5), (0.46, 0.02, 0.12), M["sign"])
    ymid = (b0 + b1) / 2
    for sx in (-1, 1):
        _box(f"{p}car{n}_lamp_f{sx}", W(0.6 * sx, L + 0.01, zb - 0.2), (0.4, 0.05, 0.13), M["sign"])
        _box(f"{p}car{n}_lamp_b{sx}", W(0.62 * sx, -L - 0.01, zb - 0.16), (0.36, 0.05, 0.16), M["lamp_red"])
        for k, y in enumerate((b1 - 0.08, ymid, b0 + 0.25)):
            _box(f"{p}car{n}_seam{sx}{k}", W(0.878 * sx, y, (zb + 0.5) / 2), (0.012, 0.025, zb - 0.52), M["frame"])
        for k, y in enumerate((ymid + 0.18, b0 + 0.45)):
            _box(f"{p}car{n}_grip{sx}{k}", W(0.885 * sx, y, zb - 0.1), (0.02, 0.16, 0.035), M["frame"])
        _box(f"{p}car{n}_mirror{sx}", W(0.95 * sx, b1 - 0.22, zb + 0.07), (0.17, 0.09, 0.11), body)
        for sy in (-1, 1):
            wy = 1.32 * sy
            _cyl(f"{p}car{n}_arch{sx}{sy}", W(0.872 * sx, wy, K["r"] + 0.02), K["r"] + 0.08, 0.02, M["frame"], "x", seg=16)
            _cyl(f"{p}car{n}_wheel{sx}{sy}", W(0.8 * sx, wy, K["r"]), K["r"], 0.24, M["tire"], "x", seg=16)
            _cyl(f"{p}car{n}_hub{sx}{sy}", W(0.8 * sx, wy, K["r"]), K["r"] * 0.55, 0.26, M["cartm"], "x", seg=10)


def _tree(p, n, x, y, M, h=3.4):
    _box(f"{p}tree{n}_pot", (x, y, 0.3), (0.9, 0.9, 0.5), M["walk"])
    _cyl(f"{p}tree{n}_trunk", (x, y, 0.3 + h * 0.35), 0.09, h * 0.7, M["trunk"], "z", 8)
    _ball(f"{p}tree{n}_leaf0", (x, y, h * 0.86), 0.95, M["leaf"], (1, 1, 0.9))
    _ball(f"{p}tree{n}_leaf1", (x + 0.45, y + 0.1, h * 0.72), 0.65, M["leaf"])
    _ball(f"{p}tree{n}_leaf2", (x - 0.5, y - 0.1, h * 0.7), 0.6, M["leaf"])


def _person(p, n, x, y, top, M, face=1, turn=0, lean=0.0, arm=None, bag=False, walk=False):
    """멀리 있는 손님. face = +1이면 마트 쪽(+y)을 봄 = 우리에게 뒷모습.
    12/6: 문 앞에 차렷 자세로 서 있지 않게, 하는 일이 보이는 자세를 줌.
      turn = +1이면 +x(오른쪽)를 봄, -1이면 -x (옆모습) / lean = 몸을 뒤(+)나 앞(-)으로 기울임(도)
      arm = "fwd"(두 팔을 앞으로 뻗음: 카트를 잡음) | "up"(한 손을 들어 손짓) / bag = 한 손에 장바구니"""
    shirt = toon(f"LOT_shirt_{top[1:]}", top)
    fx, fy = (turn, 0) if turn else (0, face)                    # 보는 방향
    wide = (0.24, 0.42) if turn else (0.42, 0.24)
    rot = (math.radians(-lean * fy), math.radians(lean * fx), 0)
    off = math.sin(math.radians(lean)) * 0.5
    st = 20 if walk else 0                                       # 걷는 중: 두 다리가 앞뒤로 벌어짐
    _box(f"{p}man{n}_leg0", (x - 0.09 * abs(fy) - 0.07 * fx - 0.13 * fx * bool(walk), y - 0.09 * abs(fx) - 0.13 * fy * bool(walk), 0.42), (0.14, 0.16, 0.84), M["frame"],
         rot=(math.radians(st * fy), math.radians(-st * fx), 0))
    _box(f"{p}man{n}_leg1", (x + 0.09 * abs(fy) + 0.1 * fx, y + 0.09 * abs(fx) + 0.08 * fy, 0.42), (0.14, 0.16, 0.84), M["frame"],
         rot=(math.radians(-(st or 8) * fy), math.radians((st or 8) * fx), 0))                                    # 한쪽 다리에 체중
    bx, by = x - fx * off, y - fy * off
    _box(f"{p}man{n}_body", (bx, by, 1.15), (wide[0], wide[1], 0.62), shirt, rot=rot)
    hx, hy = x - fx * off * 1.6, y - fy * off * 1.6
    _ball(f"{p}man{n}_head", (hx, hy, 1.6), 0.13, M["skin"], sub=2, smooth=True)
    _ball(f"{p}man{n}_hair", (hx - 0.03 * fx, hy - 0.03 * fy, 1.64), 0.135, M["frame"], (1, 1, 0.85), sub=2, smooth=True)
    sx, sy = abs(fy), abs(fx)                                    # 어깨가 벌어지는 축
    if arm == "fwd":
        for k in (-1, 1):
            _box(f"{p}man{n}_arm{k}", (bx + 0.2 * k * sx + 0.24 * fx, by + 0.2 * k * sy + 0.24 * fy, 1.18), (0.09 + 0.4 * abs(fx), 0.09 + 0.4 * abs(fy), 0.09), shirt)
    else:
        _box(f"{p}man{n}_arm-1", (bx - 0.25 * sx, by - 0.25 * sy, 1.1), (0.09, 0.09, 0.56), shirt)
        if arm == "up":
            _box(f"{p}man{n}_arm1", (bx + 0.22 * sx + 0.16 * fx, by + 0.22 * sy + 0.16 * fy, 1.3), (0.09 + 0.26 * abs(fx), 0.09 + 0.26 * abs(fy), 0.09), shirt,
                 rot=(math.radians(-30 * fy), math.radians(30 * fx), 0))
        else:
            _box(f"{p}man{n}_arm1", (bx + 0.25 * sx, by + 0.25 * sy, 1.1), (0.09, 0.09, 0.56), shirt)
    if bag:
        _box(f"{p}man{n}_bag", (bx - 0.27 * sx, by - 0.27 * sy, 0.62), (0.26, 0.26, 0.34), M["sign"])


def _cat(p, dy, M):
    """주차장 고양이: 기존 CARDAY_cat의 몸에 눈 · 코 · 입 · 수염 · 귀 안쪽 · 가슴 털을 붙임. 차를 올려다봄."""
    src = bpy.data.objects["CARDAY_cat"]
    name = p + "cat"
    old = bpy.data.objects.get(name)
    if old:
        for c in list(old.children):
            bpy.data.objects.remove(c, do_unlink=True)
        bpy.data.objects.remove(old, do_unlink=True)
    cat = bpy.data.objects.new(name, src.data); coll("SET").objects.link(cat)
    cat.location = (31.95, -29.8 + dy, 0.11)
    cat.rotation_euler = (0, 0, math.radians(196))   # 얼굴(+x)이 차(-x) 쪽을 봄
    cat.scale = (1.25, 1.25, 1.25)                   # 다 큰 고양이 크기 (앉은 키 35cm)
    _hide(cat)
    eye = toon("LOT_cat_eye", "#d8cf5a", "#c2b548", "#a89a3a"); pupil = toon("LOT_cat_pupil", "#15161c")
    nose = toon("LOT_cat_nose", "#e2909a"); white = toon("LOT_cat_white", "#eeeae2", "#d6d2ca", "#bcb8b2"); pink = toon("LOT_cat_pink", "#d99aa2")
    hx, hy = 0.0, 0.011   # 머리 가운데 (몸 좌표): 얼굴은 +x

    def part(n, loc, o):
        o.name = f"{p}cat_{n}"; o.parent = cat; o.location = loc
        return o

    # 주둥이 (밝은 털) · 코 · 입
    part("muzzle", (0.112, hy, 0.198), _ball("tmp", (0, 0, 0), 0.02, white, (0.7, 1.25, 0.8), sub=2, smooth=True))
    part("nose", (0.1265, hy, 0.207), _ball("tmp", (0, 0, 0), 0.0065, nose, (0.7, 1.3, 0.8), sub=2, smooth=True))
    part("mouth_v", (0.127, hy, 0.197), _box("tmp", (0, 0, 0), (0.002, 0.0022, 0.011), pupil))
    for s in (-1, 1):
        part(f"mouth{s}", (0.1255, hy + 0.007 * s, 0.1905), _box("tmp", (0, 0, 0), (0.002, 0.014, 0.0022), pupil, rot=(math.radians(-22 * s), 0, 0)))
        # 눈: 노란 홍채 + 세로 동공 + 흰 반짝임. 살짝 위를 봄
        part(f"eye{s}", (0.108, hy + 0.0255 * s, 0.229), _ball("tmp", (0, 0, 0), 0.0125, eye, (0.55, 1.0, 0.92), sub=2, smooth=True))
        part(f"pupil{s}", (0.1145, hy + 0.0255 * s, 0.2305), _ball("tmp", (0, 0, 0), 0.0085, pupil, (0.3, 0.5, 1.0), sub=2, smooth=True))
        part(f"glint{s}", (0.1165, hy + 0.0255 * s + 0.003, 0.2345), _ball("tmp", (0, 0, 0), 0.0025, white, sub=1, smooth=True))
        # 귀 안쪽
        part(f"ear{s}", (0.083, hy + 0.03 * s, 0.262), _ball("tmp", (0, 0, 0), 0.011, pink, (0.35, 0.8, 1.3), sub=1))
        # 수염 세 가닥
        for k, a in enumerate((-16, 0, 16)):
            part(f"whisker{s}{k}", (0.118, hy + (0.034 + 0.002 * k) * s, 0.199 + 0.003 * (k - 1)),
                 _box("tmp", (0, 0, 0), (0.0012, 0.046, 0.0012), white, rot=(math.radians(a * s), 0, math.radians(-14 * s))))
    # 가슴의 흰 털
    part("bib", (0.083, hy, 0.135), _ball("tmp", (0, 0, 0), 0.03, white, (0.55, 0.95, 1.35), sub=2, smooth=True))
    return cat


def _logo(name, cx, y, z, size, ring_mat, text_mat, back_mat):
    """가상의 상표 omart: 굵은 주황 고리(o) + 소문자 mart. cx = 전체의 가운데, y = 붙는 면(보는 쪽은 -y), size = 글자 크기(m)."""
    for o in [o for o in bpy.data.objects if o.name.startswith(name)]:
        bpy.data.objects.remove(o, do_unlink=True)
    cu = bpy.data.curves.new(name + "_text", "FONT"); cu.body = "mart"; cu.size = size; cu.extrude = 0.02; cu.align_x = "LEFT"
    cu.materials.append(text_mat)
    t = bpy.data.objects.new(name + "_text", cu); coll("SET").objects.link(t)
    t.rotation_euler = (math.radians(90), 0, 0)
    bpy.context.view_layer.update()
    tw = t.dimensions.x
    r = size * 0.36; gap = size * 0.1
    x0 = cx - (2 * r + gap + tw) / 2
    base = z - size * 0.26                                   # 글자 밑줄
    t.location = (x0 + 2 * r + gap, y - 0.02, base); _hide(t)
    _cyl(name + "_ring", (x0 + r, y - 0.02, base + r - size * 0.02), r, 0.05, ring_mat, "y", 28)
    _cyl(name + "_ring_in", (x0 + r, y - 0.035, base + r - size * 0.02), r * 0.52, 0.05, back_mat, "y", 24)


def build_lot(p="CARDAY2_", dy=0.0):
    for o in [o for o in bpy.data.objects if o.name.startswith(p)]:
        bpy.data.objects.remove(o, do_unlink=True)
    M = _mats()
    Y = lambda y: y + dy
    _box(p + "ground", (30, Y(-27), 0.07), (44, 46, 0.08), M["asphalt"])
    # 주차 선: 우리 줄과 맞은편 줄, 바퀴 멈춤턱
    for k in range(-5, 7):
        x = X0 + BAY * k
        _box(f"{p}line_a{k}", (x, Y(-30.0), 0.115), (0.12, 5.0, 0.012), M["line"])
        _box(f"{p}line_b{k}", (x, Y(-19.0), 0.115), (0.12, 5.0, 0.012), M["line"])
        if k < 6:
            _box(f"{p}stop_a{k}", (x + BAY / 2, Y(-27.75), 0.17), (1.7, 0.16, 0.12), M["stop"])
            _box(f"{p}stop_b{k}", (x + BAY / 2, Y(-16.85), 0.17), (1.7, 0.16, 0.12), M["stop"])
    # 통로의 방향 화살표 (글자 아님)
    _box(p + "arrow_stem", (30.6, Y(-24.4), 0.115), (1.6, 0.16, 0.012), M["line"])
    _box(p + "arrow_h0", (29.95, Y(-24.2), 0.115), (0.6, 0.16, 0.012), M["line"], rot=(0, 0, math.radians(-38)))
    _box(p + "arrow_h1", (29.95, Y(-24.6), 0.115), (0.6, 0.16, 0.012), M["line"], rot=(0, 0, math.radians(38)))
    # 서 있는 차: 우리 줄 (오른쪽 옆 칸은 비어 있고 고양이가 앉아 있음), 맞은편 줄
    n = 0
    for k, c in ((-3, 4), (-1, 2), (3, 1), (5, 3)):   # 오른쪽 두 칸은 비어 있음
        _car(p, n, X0 + BAY * (k + 0.5), Y(-30.1), 1, CAR_COLS[c], M); n += 1
    for k, c in ((-4, 3), (-2, 5), (-1, 0), (1, 2), (3, 4), (4, 1)):
        _car(p, n, X0 + BAY * (k + 0.5), Y(-19.1), -1, CAR_COLS[c], M); n += 1
    # 인도 · 마트 정면 (12/6: 한국의 대형 마트처럼. 가상의 상표 "omart" = 주황 고리(o) + mart)
    _box(p + "walk", (30, Y(WALK_Y), 0.16), (44, 3.2, 0.18), M["walk"])
    _box(p + "mart_wall", (30, Y(MART_Y) + 0.3, 3.4), (36, 0.4, 6.8), M["wall"])
    _box(p + "mart_band", (30, Y(MART_Y) + 0.02, 6.55), (36, 0.2, 0.5), M["band"])           # 지붕 끝의 가는 띠
    _box(p + "mart_base", (30, Y(MART_Y) + 0.04, 0.55), (36, 0.16, 0.6), M["frame"])
    seam = toon("LOT_seam", "#d6ccb9")
    for i, x in enumerate(range(13, 48, 3)):                                               # 외장 패널의 세로 · 가로 이음선
        _box(f"{p}seam_v{i}", (x + 0.5, Y(MART_Y) + 0.08, 3.55), (0.05, 0.05, 5.5), seam)
    for i, z in enumerate((2.6, 4.4)):
        _box(f"{p}seam_h{i}", (30, Y(MART_Y) + 0.08, z), (36, 0.05, 0.05), seam)
    # 오른쪽: 어두운 유리 벽 (가로 · 세로 창틀)
    gx, gw = 41.2, 9.6
    _box(p + "curtain", (gx, Y(MART_Y) + 0.02, 3.55), (gw, 0.2, 4.9), M["carglass"])
    for i in range(7):
        _box(f"{p}curtain_h{i}", (gx, Y(MART_Y) - 0.06, 1.1 + 0.82 * i), (gw, 0.06, 0.05), M["frame"])
    for i in range(7):
        _box(f"{p}curtain_v{i}", (gx - gw / 2 + gw / 6 * i, Y(MART_Y) - 0.06, 3.55), (0.06, 0.06, 4.9), M["frame"])
    # 입구: 유리문 네 짝(주황 안전 띠) + 상자 모양 차양(주황 앞면, 가운데 남색 판에 상표)
    ex = 30.4
    fascia = toon("LOT_fascia", "#f29a2e"); navy = toon("LOT_navy", "#26324a"); white = toon("LOT_signwhite", "#fbf7ee")
    # 12/12: 유리 앞면(-13.44)이 받침 띠(mart_base) 앞면과 같은 평면이라 프레임마다 번갈아 보였음(O-2 깜빡임) → 유리를 2cm 앞으로
    _box(p + "door_glass", (ex, Y(MART_Y) + 0.01, 1.7), (6.4, 0.14, 3.0), M["glass"])
    for i in range(5):
        _box(f"{p}door_bar{i}", (ex - 3.2 + 1.6 * i, Y(MART_Y) - 0.03, 1.7), (0.1, 0.1, 3.0), M["frame"])
    _box(p + "door_top", (ex, Y(MART_Y) - 0.03, 3.25), (6.6, 0.12, 0.14), M["frame"])
    _box(p + "door_stripe", (ex, Y(MART_Y) - 0.07, 1.12), (6.3, 0.04, 0.12), fascia)   # 12/12: 앞면이 문틀(door_bar)과 같은 평면이었음 → 1cm 앞으로
    _box(p + "door_mat", (ex, Y(MART_Y) - 1.0, 0.285), (5.6, 1.6, 0.02), M["frame"])   # 12/12: 0.26이면 인도 윗면과 겹쳐 깜빡임 (O-2)
    _box(p + "canopy", (ex, Y(MART_Y) - 1.1, 3.78), (7.8, 2.4, 0.9), fascia)
    _box(p + "canopy_under", (ex, Y(MART_Y) - 1.1, 3.31), (7.5, 2.2, 0.04), M["canopy"])
    _box(p + "canopy_panel", (ex, Y(MART_Y) - 2.32, 3.78), (4.6, 0.06, 0.78), navy)
    for sx in (-1, 1):
        _cyl(f"{p}canopy_post{sx}", (ex + 3.6 * sx, Y(MART_Y) - 2.1, 1.75), 0.09, 3.2, M["cartm"], "z", 8)
    _logo(p + "logo_door", ex, Y(MART_Y) - 2.37, 3.78, 0.85, M["logo"], white, navy)
    # 왼쪽 벽 높이: 큰 상표 (남색 글자)
    _logo(p + "logo_wall", 22.6, Y(MART_Y) + 0.05, 5.15, 1.1, M["logo"], navy, M["wall"])
    # 왼쪽 정면 유리창과 그림 포스터 (글자 없음)
    for i, x in enumerate((17.5, 21.0, 24.5)):
        _box(f"{p}win{i}", (x, Y(MART_Y) + 0.03, 2.0), (2.9, 0.14, 2.3), M["glass"])
        _box(f"{p}win_frame{i}", (x, Y(MART_Y) - 0.02, 0.82), (3.0, 0.12, 0.1), M["frame"])
        _box(f"{p}poster{i}", (x - 0.55, Y(MART_Y) - 0.06, 2.0), (1.1, 0.05, 1.5), M["poster_a" if i % 2 == 0 else "poster_b"])
    # 입구 옆 과일 상자 진열 (귤 상자를 쌓아 둠)
    crate = toon("LOT_crate", "#b98a5a"); fruit = toon("LOT_fruit", "#f08a24")
    for i in range(4):
        for k in range(2 if i % 2 == 0 else 1):
            _box(f"{p}crate{i}_{k}", (34.9 + 0.62 * i, Y(MART_Y) - 0.75, 0.42 + 0.3 * k), (0.56, 0.42, 0.28), crate)
        top = 0.42 + 0.3 * ((2 if i % 2 == 0 else 1) - 1)
        _box(f"{p}crate{i}_fruit", (34.9 + 0.62 * i, Y(MART_Y) - 0.75, top + 0.16), (0.5, 0.36, 0.05), fruit)
    # 지붕 위 조명 기둥
    for i, x in enumerate((20.0, 40.0)):
        _cyl(f"{p}rooflamp{i}_pole", (x, Y(MART_Y) + 0.6, 7.5), 0.05, 1.4, M["pole"], "z", 8)
        _box(f"{p}rooflamp{i}_head", (x, Y(MART_Y) + 0.5, 8.2), (0.9, 0.2, 0.12), M["pole"])
    # 카트 보관대: 겹쳐 놓은 카트 한 줄
    for i in range(6):
        _box(f"{p}cart{i}", (24.2 + 0.32 * i, Y(WALK_Y) + 0.5, 0.78), (0.26, 0.62, 0.62), M["cartm"])
        _box(f"{p}cart_handle{i}", (24.2 + 0.32 * i, Y(WALK_Y) + 0.14, 1.12), (0.26, 0.05, 0.05), M["carth"])
    _box(p + "cart_roof", (25.0, Y(WALK_Y) + 0.45, 2.1), (2.6, 1.3, 0.1), M["canopy"])
    for sx in (-1, 1):
        _cyl(f"{p}cart_post{sx}", (25.0 + 1.2 * sx, Y(WALK_Y) - 0.1, 1.1), 0.045, 2.0, M["frame"], "z", 8)
    # 나무 · 가로등 · 손님
    for i, x in enumerate((19.5, 35.6, 41.0)):
        _tree(p, i, x, Y(WALK_Y) - 0.9, M)
    for i, x in enumerate((23.8, 38.2)):
        _cyl(f"{p}lamp{i}_pole", (x, Y(-24.5), 2.9), 0.07, 5.6, M["pole"], "z", 8)
        _box(f"{p}lamp{i}_head", (x, Y(-24.5), 5.72), (1.5, 0.22, 0.1), M["pole"])
    # 손님 (12/6): 문을 보고 차렷 자세로 서 있던 두 사람을 없앰. 입구 옆에 세우면 주차된 차에 가려 머리만 보이므로, 문 앞의 보이는 자리에서 걷게 함.
    #   ① 장을 다 보고 카트를 밀며 문에서 나오는 사람 (우리 쪽을 향해 걸음)  ② 빈 장바구니를 들고 문으로 들어가는 사람 (뒷모습, 걷는 중)
    #   차가 들어오는 6초 동안 두 사람도 걷는다: 시작 벌(dy != 0)과 끝 벌에서 자리가 다름.  (카트 보관대의 사람은 주차된 차에 가려 머리만 보여서 뺌)
    t = 0.0 if dy else 1.0
    # 12/6: 앞뒤로만 걸으면 15m 밖에서는 시작 · 끝 그림이 같아 보여 영상에서 멈춘 사람이 됨 → 옆으로도 움직여 자리가 눈에 띄게 다르게
    xa, ya = 30.85 - 0.25 * t, WALK_Y + 1.1 - 2.6 * t            # ① 문 바로 앞(오른쪽) → 인도 끝, 차 사이 틈의 오른쪽 (차에 가리지 않는 자리)
    _person(p, 0, xa, Y(ya), "#e0a23c", M, face=-1, lean=-5, arm="fwd", walk=True)
    _box(p + "man0_cart", (xa, Y(ya) - 0.75, 0.78), (0.5, 0.8, 0.62), M["cartm"])
    _box(p + "man0_cart_goods", (xa, Y(ya) - 0.75, 1.14), (0.42, 0.66, 0.16), M["sign"])
    _box(p + "man0_cart_handle", (xa, Y(ya) - 0.33, 1.12), (0.5, 0.05, 0.05), M["carth"])
    xb, yb = 29.2 + 0.7 * t, WALK_Y - 1.4 + 2.7 * t              # ② 인도 끝(왼쪽) → 문 바로 앞 (서로 길이 엇갈리지 않게 왼쪽으로만)
    _person(p, 1, xb, Y(yb), "#4f7fb5", M, face=1, walk=True, bag=True)
    # 오른쪽 끝: 화단 울타리와 먼 건물, 하늘
    _box(p + "hedge", (46.5, Y(-27), 0.7), (1.0, 46, 1.2), M["hedge"])
    for i, (y, h, w) in enumerate(((-36, 7, 6), (-29, 10, 5), (-22.5, 6, 7))):
        _box(f"{p}far{i}", (52, Y(y), h / 2), (3, w, h), M["far"])
    _box(p + "sky_front", (30, Y(-4), 14), (90, 0.1, 40), M["sky"])
    _box(p + "sky_right", (58, Y(-27), 14), (0.1, 70, 40), M["sky"])
    _box(p + "sky_left", (4, Y(-27), 14), (0.1, 70, 40), M["sky"])
    _box(p + "sky_back", (30, Y(-52), 14), (90, 0.1, 40), M["sky"])
    for i, (x, z, s) in enumerate(((18, 12.5, 1.0), (27, 14.5, 0.7), (41, 11.5, 1.2))):
        _ball(f"{p}cloud{i}", (x, Y(-4.6), z), 1.6 * s, M["cloud"], (2.4, 0.2, 0.7), sub=2, smooth=True)
    # 낮의 해 (회색 렌더와 툰 재질을 위해)
    for nm, e, rot in (("sun", 1.5, (math.radians(52), 0, math.radians(-150))), ("skyfill", 0.5, (math.radians(-35), 0, math.radians(20)))):
        old = bpy.data.objects.get(p + nm)
        if old:
            bpy.data.objects.remove(old, do_unlink=True)
        L = bpy.data.lights.new(p + nm, "SUN"); L.energy = e
        if hasattr(L, "use_shadow"):
            L.use_shadow = (nm == "sun")
        o = bpy.data.objects.new(p + nm, L); coll("LGT").objects.link(o); o.rotation_euler = rot; _hide(o)
    _cat(p, dy, M)
    return len([o for o in bpy.data.objects if o.name.startswith(p)])


def build_car_front(p="CARDAYX_"):
    """앞 유리로 내다볼 때 필요한 차의 앞부분 (차에 붙어 있으므로 밀지 않는다): 대시보드 윗면 · 보닛 · 앞 유리 위 테 · 룸미러."""
    for o in [o for o in bpy.data.objects if o.name.startswith(p)]:
        bpy.data.objects.remove(o, do_unlink=True)
    dash = bpy.data.materials.get("TOON_car_dash") or toon("TOON_car_dash", "#3A3D45", "#24262D", "#111216")
    trim = bpy.data.materials.get("TOON_car_trim") or toon("TOON_car_trim", "#4A4D55", "#2C2E35", "#15161B")
    ink = toon("LOT_ink", "#17181d"); white = toon("LOT_carwhite", "#f1eee8", "#d9d6d0", "#bdbab5")
    _box(p + "dash_top", (29.8, -28.93, 0.985), (1.76, 0.82, 0.07), dash, rot=(math.radians(-5), 0, 0))
    _box(p + "dash_block", (29.8, -28.9, 0.58), (1.76, 0.74, 0.8), dash)   # 대시보드 아래가 뚫려 바닥이 보이지 않게
    _box(p + "pillar_a", (30.6, -28.85, 1.29), (0.1, 0.11, 0.86), trim, rot=(math.radians(39), 0, 0))   # 곧은 A필러 (CARV_pillarA 대신)
    _box(p + "cowl", (29.8, -28.47, 0.97), (1.76, 0.14, 0.07), ink)
    _box(p + "wiper0", (29.45, -28.42, 1.01), (0.62, 0.03, 0.02), ink, rot=(0, 0, math.radians(6)))
    _box(p + "wiper1", (30.2, -28.42, 1.01), (0.62, 0.03, 0.02), ink, rot=(0, 0, math.radians(6)))
    _box(p + "hood", (29.8, -27.68, 0.91), (1.68, 1.5, 0.08), white, rot=(math.radians(-5), 0, 0))
    _box(p + "header", (29.8, -28.96, 1.69), (2.0, 0.4, 0.26), trim)
    _box(p + "rearview", (29.7, -29.0, 1.47), (0.25, 0.04, 0.08), ink)
    _box(p + "rearview_stem", (29.7, -28.97, 1.54), (0.03, 0.03, 0.08), ink)
    # 12/6: 평평한 판 하나이던 대시보드 · 보닛에 실제 차의 선을 넣음
    tilt = math.radians(-5); ztop = lambda y: 1.022 - 0.087 * (y + 28.93)      # 대시보드 윗면의 높이
    _box(p + "dash_lip", (29.8, -29.35, 0.975), (1.76, 0.12, 0.1), trim, rot=(math.radians(-38), 0, 0))          # 몸 쪽 모서리를 둥글게
    _box(p + "dash_slot", (29.8, -28.62, ztop(-28.62) + 0.004), (1.36, 0.06, 0.01), ink, rot=(tilt, 0, 0))      # 앞 유리 밑 송풍구
    for k in range(9):
        _box(f"{p}dash_slat{k}", (29.2 + 0.15 * k, -28.62, ztop(-28.62) + 0.008), (0.012, 0.06, 0.012), trim, rot=(tilt, 0, 0))
    for nm, loc, size in (("a", (30.12, -28.86, 0), (0.56, 0.012, 0.006)), ("b", (30.12, -29.14, 0), (0.56, 0.012, 0.006)),
                          ("c", (29.84, -29.0, 0), (0.012, 0.28, 0.006)), ("d", (30.4, -29.0, 0), (0.012, 0.28, 0.006))):   # 조수석 에어백 덮개의 이음선
        _box(p + "dash_seam_" + nm, (loc[0], loc[1], ztop(loc[1]) + 0.003), size, ink, rot=(tilt, 0, 0))
    _box(p + "dash_speaker", (29.15, -28.95, ztop(-28.95) + 0.003), (0.2, 0.2, 0.008), ink, rot=(tilt, 0, 0))    # 가운데 스피커 그릴
    for sx in (-1, 1):                                                                                          # 보닛 양쪽의 꺾인 면과 가운데 주름
        _box(f"{p}hood_side{sx}", (29.8 + 0.9 * sx, -27.68, 0.885), (0.2, 1.5, 0.08), white, rot=(tilt, math.radians(22 * sx), 0))
        _box(f"{p}hood_crease{sx}", (29.8 + 0.42 * sx, -27.68, 0.955), (0.02, 1.46, 0.012), toon("LOT_carwhite_line", "#cfccc6"), rot=(tilt, 0, 0))
    return len([o for o in bpy.data.objects if o.name.startswith(p)])


def build_all():
    a = build_lot("CARDAY2_", 0.0)
    b = build_lot("CARDAY3_", 5.0)
    c = build_car_front("CARDAYX_")
    return a, b, c
