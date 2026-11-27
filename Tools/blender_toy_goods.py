"""장난감 섬을 실제 형태로: 선반의 장난감 상자 4종(창 안에 장난감이 보임), 고양이 인형(눈 · 코 · 리본 · 택), 인형 코너(바구니 · 인형 · 안내판).

BlenderMCP에서 마트 파일을 연 뒤 exec(open(이 파일).read())
  rebuild_toy_shelf()   PROP_toy_box_* 21개의 메쉬를 종류별 상자로 바꾸고, 예전 그림 판(PROP_toyart_*)을 지운다
  catdoll()             PROP_toy_cat 메쉬(손에 든 HELD_catdoll_model과 공유)를 PROP_toy_cat_orig(Poly Haven 고양이, CC0)에서 다시 만들고 인형 표시를 더한다
  plush_corner()        섬 위 고양이 인형 뒤에 인형 바구니와 안내판, 인형 받침
상자 좌표 규칙은 blender_packaging.py와 같음: 앞면 = +z, 위 = +y. 선반에 놓을 때 x축으로 90도 돌려 앞면이 통로(-y)를 봄.
고양이 모델은 앞 = +x, 위 = +z. 원본을 가져오는 법은 make_cat_base() 참고.
"""
import bpy, bmesh, math
from mathutils import Vector, Matrix

exec(open(__import__("os").path.join(__import__("os").path.dirname(bpy.data.filepath), "..", "..", "..", "Tools", "blender_packaging.py"), encoding="utf-8").read())

C.update({"pink": "#E8A0A0", "toy_navy": "#26324F", "toy_green": "#7E9B6E", "toy_red": "#C23A2E", "robot": "#B9BDC4", "car": "#E2553F",
          "rabbit": "#F4EADB", "bear": "#C99866"})
BODY = {"block": ("#F2A65A", "#C8703A"), "plush": ("#3A4E7A", "#26324F"), "car": ("#7E9B6E", "#5A7550"), "robot": ("#C23A2E", "#8E2A22")}


def _body(kind):
    lit, side = BODY[kind]
    return toon(f"TOON_toy_{kind}", lit), emit(f"PKG_toyside_{kind}", side, 1.0)


def toy_pkg(name, kind, W, H, D=0.2):
    """kind: block(블록 집과 나무) / plush(토끼 인형) / car(장난감 차) / robot(로봇). 창 크기는 상자에 맞춰 늘어남."""
    P = []
    body, side = _body(kind)
    f = D / 2
    _part(P, "box", (W, H, D), (0, 0, 0), body, 0.005, 2)
    for sx in (-1, 1):
        _part(P, f"side{sx}", (0.004, H * 0.98, D * 0.98), (sx * (W / 2 + 0.0005), 0, 0), side)
    ww, wh = W * 0.72, H * 0.56
    wy = -H * 0.08
    _part(P, "frame", (ww + 0.02, wh + 0.02, 0.004), (0, wy, f), _m("cream"), 0.006, 2)
    _part(P, "win", (ww, wh, 0.004), (0, wy, f + 0.001), _m("window"), 0.004, 2)
    z = f + 0.004
    s = min(ww, wh)   # 창 안 장난감 크기 기준
    if kind == "block":
        _part(P, "house", (0, 0, 0), (0, 0, 0), _m("warm"), verts=[(-0.35 * ww, wy - 0.38 * wh, z), (0.15 * ww, wy - 0.38 * wh, z), (-0.1 * ww, wy + 0.3 * wh, z)])
        for k in range(4):
            _part(P, f"st{k}", (0.12 * s, 0.1 * s, 0.004), (-0.32 * ww + k * 0.15 * ww, wy - 0.42 * wh, z + 0.001), _m("cream"), 0.002, 2)
        _part(P, "tree", (0, 0, 0), (0, 0, 0), _m("green"), verts=[(0.18 * ww, wy - 0.38 * wh, z), (0.4 * ww, wy - 0.38 * wh, z), (0.29 * ww, wy + 0.15 * wh, z)])
        for k in range(4):
            _part(P, f"stud{k}", (0.07 * W, 0.07 * W, 0.008), (-0.34 * W + k * 0.09 * W, H * 0.36, f + 0.003), _m("cream"), cyl=True)
    elif kind == "plush":   # 토끼 인형: 몸, 머리, 긴 귀, 눈
        _part(P, "pbody", (0.5 * s, 0.42 * s, 0.01), (0, wy - 0.22 * wh, z), _m("rabbit"), sphere=True)
        _part(P, "phead", (0.42 * s, 0.38 * s, 0.012), (0, wy + 0.1 * wh, z + 0.002), _m("rabbit"), sphere=True)
        for sx in (-1, 1):
            _part(P, f"ear{sx}", (0.12 * s, 0.4 * s, 0.01), (sx * 0.09 * s, wy + 0.38 * wh, z), _m("rabbit"), sphere=True, rot=(0, 0, math.radians(-12 * sx)))
            _part(P, f"eye{sx}", (0.05 * s, 0.05 * s, 0.004), (sx * 0.08 * s, wy + 0.12 * wh, z + 0.009), _m("ink"), sphere=True)
        _part(P, "pnose", (0.05 * s, 0.035 * s, 0.004), (0, wy + 0.06 * wh, z + 0.009), _m("pink"), sphere=True)
    elif kind == "car":     # 장난감 차: 차체, 지붕, 창, 바퀴 둘
        _part(P, "cbody", (0.8 * ww, 0.26 * wh, 0.012), (0, wy - 0.12 * wh, z), _m("car"), 0.02, 3)
        _part(P, "cabin", (0.45 * ww, 0.24 * wh, 0.01), (-0.04 * ww, wy + 0.1 * wh, z), _m("car"), 0.02, 3)
        _part(P, "cwin", (0.34 * ww, 0.13 * wh, 0.004), (-0.04 * ww, wy + 0.11 * wh, z + 0.006), _m("cream"), 0.01, 2)
        for sx in (-1, 1):
            _part(P, f"wheel{sx}", (0.22 * wh, 0.22 * wh, 0.01), (sx * 0.24 * ww, wy - 0.27 * wh, z + 0.006), _m("ink"), cyl=True)
            _part(P, f"hub{sx}", (0.08 * wh, 0.08 * wh, 0.004), (sx * 0.24 * ww, wy - 0.27 * wh, z + 0.012), _m("grey"), cyl=True)
    elif kind == "robot":   # 로봇: 몸통, 머리, 안테나, 눈, 팔
        _part(P, "rbody", (0.42 * ww, 0.34 * wh, 0.012), (0, wy - 0.18 * wh, z), _m("robot"), 0.01, 2)
        _part(P, "rhead", (0.34 * ww, 0.2 * wh, 0.012), (0, wy + 0.13 * wh, z), _m("robot"), 0.01, 2)
        for sx in (-1, 1):
            _part(P, f"reye{sx}", (0.07 * ww, 0.07 * ww, 0.004), (sx * 0.07 * ww, wy + 0.14 * wh, z + 0.007), _m("warm"), cyl=True)
            _part(P, f"arm{sx}", (0.08 * ww, 0.28 * wh, 0.01), (sx * 0.28 * ww, wy - 0.18 * wh, z), _m("grey"), 0.008, 2)
        _part(P, "ant", (0.015 * ww, 0.1 * wh, 0.006), (0, wy + 0.28 * wh, z), _m("grey"))
        _part(P, "antb", (0.05 * ww, 0.05 * ww, 0.006), (0, wy + 0.34 * wh, z), _m("red"), sphere=True)
    # 로고 덩어리(글자 없음)와 연령 표시
    _part(P, "logo", (W * 0.34, H * 0.12, 0.003), (-W * 0.22, H * 0.38, f + 0.001), _m("red" if kind != "robot" else "cream"), 0.01, 3)
    _part(P, "logo2", (W * 0.22, H * 0.025, 0.001), (-W * 0.22, H * 0.38, f + 0.003), _m("cream" if kind != "robot" else "red"))
    _part(P, "age", (0.035, 0.035, 0.003), (W * 0.36, -H * 0.42, f + 0.001), _m("cream"), 0.014, 4)
    return _join(P, name)


def _shell(P, name, W, H, D, ww, wh, wy, R, mat_out, mat_in):
    """앞면에 ww x wh 창이 R 깊이로 파인 상자 (창 안 = 장난감이 들어가는 칸, 뒤판은 밝은 배경)."""
    f = D / 2
    bm = bmesh.new()
    def q(a, b, c, d):
        return bm.faces.new([bm.verts.new(p) for p in (a, b, c, d)])
    x0, x1, y0, y1 = -W / 2, W / 2, -H / 2, H / 2
    q((x0, y0, -f), (x0, y1, -f), (x1, y1, -f), (x1, y0, -f))                  # 뒤
    q((x0, y0, -f), (x1, y0, -f), (x1, y0, f), (x0, y0, f))                    # 아래
    q((x0, y1, -f), (x0, y1, f), (x1, y1, f), (x1, y1, -f))                    # 위
    q((x0, y0, -f), (x0, y0, f), (x0, y1, f), (x0, y1, -f))                    # 왼
    q((x1, y0, -f), (x1, y1, -f), (x1, y1, f), (x1, y0, f))                    # 오른
    a0, a1, b0, b1 = -ww / 2, ww / 2, wy - wh / 2, wy + wh / 2
    q((x0, y0, f), (x1, y0, f), (a1, b0, f), (a0, b0, f))                      # 앞 테두리 4쪽
    q((x1, y0, f), (x1, y1, f), (a1, b1, f), (a1, b0, f))
    q((x1, y1, f), (x0, y1, f), (a0, b1, f), (a1, b1, f))
    q((x0, y1, f), (x0, y0, f), (a0, b0, f), (a0, b1, f))
    me = bpy.data.meshes.new(name + "_out"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name + "_out", me); bpy.context.scene.collection.objects.link(o); me.materials.append(mat_out); P.append(o)
    bm = bmesh.new()
    zb = f - R
    q((a0, b0, zb), (a1, b0, zb), (a1, b1, zb), (a0, b1, zb))                 # 창 안 뒤판
    q((a0, b0, zb), (a0, b0, f), (a1, b0, f), (a1, b0, zb))                   # 창 안 네 벽
    q((a1, b0, zb), (a1, b0, f), (a1, b1, f), (a1, b1, zb))
    q((a1, b1, zb), (a1, b1, f), (a0, b1, f), (a0, b1, zb))
    q((a0, b1, zb), (a0, b1, f), (a0, b0, f), (a0, b0, zb))
    me = bpy.data.meshes.new(name + "_in"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name + "_in", me); bpy.context.scene.collection.objects.link(o); me.materials.append(mat_in); P.append(o)
    return zb


def toy_pkg3d(name, kind, W, H, D=0.2):
    """11/28: 창 안 장난감이 납작한 그림이라 상자가 '아이콘 찍힌 판'으로 보였음 →
    창을 6cm 파내고 그 안에 입체 장난감(블록 집과 나무 / 토끼 인형 / 장난감 차 / 로봇)을 세움. 창 테두리는 크림색,
    위에 걸이, 왼쪽 위 로고는 블록 돌기 3개, 오른쪽 아래 연령 표시 (모두 글자 없음)."""
    P = []
    body, side = _body(kind)
    f = D / 2; R = 0.06
    ww, wh = W * 0.74, H * 0.58; wy = -H * 0.08
    zb = _shell(P, "shell", W, H, D, ww, wh, wy, R, body, _m("cream"))
    _part(P, "frame_t", (ww + 0.024, 0.012, 0.004), (0, wy + wh / 2 + 0.006, f + 0.002), _m("cream"), 0.003, 2)
    _part(P, "frame_b", (ww + 0.024, 0.012, 0.004), (0, wy - wh / 2 - 0.006, f + 0.002), _m("cream"), 0.003, 2)
    _part(P, "frame_l", (0.012, wh, 0.004), (-ww / 2 - 0.006, wy, f + 0.002), _m("cream"), 0.003, 2)
    _part(P, "frame_r", (0.012, wh, 0.004), (ww / 2 + 0.006, wy, f + 0.002), _m("cream"), 0.003, 2)
    s = min(ww, wh); zc = zb + R * 0.5; dep = R * 0.7          # 장난감 두께 기준
    yb = wy - wh / 2                                           # 창 바닥
    if kind == "block":
        _part(P, "plate", (ww * 0.9, 0.012, dep), (0, yb + 0.006, zc), _m("toy_green"), 0.002, 1)
        for k in range(6):
            _part(P, f"pst{k}", (0.012, 0.006, 0.012), (-ww * 0.38 + k * ww * 0.15, yb + 0.015, zc + dep * 0.3), _m("toy_green"), cyl=True, rot=(math.radians(90), 0, 0))
        hx = -ww * 0.14; hw = ww * 0.4
        for r in range(3):                                     # 벽돌 세 줄
            for c in range(3):
                _part(P, f"br{r}{c}", (hw / 3 - 0.002, wh * 0.11, dep * 0.8), (hx - hw / 3 + c * hw / 3 + (0.01 if r % 2 else 0), yb + 0.018 + wh * 0.055 + r * wh * 0.11, zc), _m("warm"), 0.002, 1)
        ry = yb + 0.018 + wh * 0.33
        _part(P, "roof", (0, 0, 0), (0, 0, 0), _m("toy_red"), verts=[(hx - hw * 0.62, ry, zc + dep * 0.42), (hx + hw * 0.62, ry, zc + dep * 0.42), (hx, ry + wh * 0.3, zc + dep * 0.42)])
        _part(P, "roof_b", (0, 0, 0), (0, 0, 0), _m("toy_red"), verts=[(hx - hw * 0.62, ry, zc - dep * 0.42), (hx + hw * 0.62, ry, zc - dep * 0.42), (hx, ry + wh * 0.3, zc - dep * 0.42)][::-1])
        _part(P, "door", (hw * 0.18, wh * 0.18, 0.004), (hx, yb + 0.018 + wh * 0.09, zc + dep * 0.42), _m("toy_navy"), 0.001, 1)
        tx = ww * 0.26
        _part(P, "trunk", (s * 0.06, wh * 0.12, s * 0.06), (tx, yb + 0.012 + wh * 0.06, zc), _m("bear"), 0.001, 1)
        for k, (w2, h2) in enumerate(((0.3, 0.12), (0.22, 0.12), (0.13, 0.12))):
            _part(P, f"leaf{k}", (s * w2, wh * h2, dep * 0.7), (tx, yb + 0.012 + wh * (0.18 + k * 0.12), zc), _m("toy_green"), 0.002, 1)
    elif kind == "plush":
        _part(P, "pbody", (0.46 * s, 0.4 * s, dep), (0, yb + 0.22 * s, zc), _m("rabbit"), sphere=True)
        _part(P, "phead", (0.4 * s, 0.36 * s, dep * 0.9), (0, yb + 0.55 * s, zc + 0.004), _m("rabbit"), sphere=True)
        for sx in (-1, 1):
            _part(P, f"ear{sx}", (0.11 * s, 0.38 * s, dep * 0.5), (sx * 0.09 * s, yb + 0.86 * s, zc), _m("rabbit"), sphere=True, rot=(0, 0, math.radians(-10 * sx)))
            _part(P, f"earin{sx}", (0.05 * s, 0.26 * s, 0.004), (sx * 0.09 * s, yb + 0.86 * s, zc + dep * 0.26), _m("pink"), sphere=True, rot=(0, 0, math.radians(-10 * sx)))
            _part(P, f"eye{sx}", (0.05 * s, 0.05 * s, 0.006), (sx * 0.075 * s, yb + 0.58 * s, zc + dep * 0.45), _m("ink"), sphere=True)
            _part(P, f"paw{sx}", (0.12 * s, 0.1 * s, dep * 0.6), (sx * 0.16 * s, yb + 0.05 * s, zc + dep * 0.2), _m("rabbit"), sphere=True)
        _part(P, "pnose", (0.05 * s, 0.035 * s, 0.006), (0, yb + 0.52 * s, zc + dep * 0.47), _m("pink"), sphere=True)
        _part(P, "bow", (0.16 * s, 0.06 * s, 0.01), (0, yb + 0.38 * s, zc + dep * 0.45), _m("toy_red"), 0.004, 2)
    elif kind == "car":
        cw = ww * 0.82; cy0 = yb + 0.012
        _part(P, "cbody", (cw, wh * 0.26, dep), (0, cy0 + wh * 0.2, zc), _m("car"), 0.012, 3)
        _part(P, "cabin", (cw * 0.5, wh * 0.24, dep * 0.85), (-cw * 0.06, cy0 + wh * 0.42, zc), _m("car"), 0.012, 3)
        _part(P, "cwin", (cw * 0.38, wh * 0.13, 0.004), (-cw * 0.06, cy0 + wh * 0.43, zc + dep * 0.43), _m("cream"), 0.004, 2)
        _part(P, "light", (cw * 0.06, wh * 0.05, 0.004), (cw * 0.45, cy0 + wh * 0.24, zc + dep * 0.5), _m("warm"), 0.002, 1)
        for sx in (-1, 1):
            _part(P, f"wheel{sx}", (wh * 0.24, wh * 0.24, dep * 1.05), (sx * cw * 0.3, cy0 + wh * 0.1, zc), _m("ink"), cyl=True)
            _part(P, f"hub{sx}", (wh * 0.1, wh * 0.1, 0.004), (sx * cw * 0.3, cy0 + wh * 0.1, zc + dep * 0.53), _m("grey"), cyl=True)
    elif kind == "robot":
        rw = ww * 0.42; y0 = yb + 0.01
        for sx in (-1, 1):
            _part(P, f"leg{sx}", (rw * 0.3, wh * 0.22, dep * 0.6), (sx * rw * 0.24, y0 + wh * 0.11, zc), _m("grey"), 0.004, 2)
            _part(P, f"arm{sx}", (rw * 0.2, wh * 0.3, dep * 0.5), (sx * rw * 0.66, y0 + wh * 0.42, zc), _m("grey"), 0.004, 2)
        _part(P, "rbody", (rw, wh * 0.3, dep * 0.8), (0, y0 + wh * 0.37, zc), _m("robot"), 0.006, 2)
        _part(P, "panel", (rw * 0.5, wh * 0.1, 0.004), (0, y0 + wh * 0.37, zc + dep * 0.41), _m("toy_navy"), 0.002, 1)
        _part(P, "rhead", (rw * 0.8, wh * 0.2, dep * 0.75), (0, y0 + wh * 0.64, zc), _m("robot"), 0.006, 2)
        for sx in (-1, 1):
            _part(P, f"reye{sx}", (rw * 0.14, rw * 0.14, 0.005), (sx * rw * 0.18, y0 + wh * 0.65, zc + dep * 0.39), _m("warm"), cyl=True)
        _part(P, "ant", (0.006, wh * 0.08, 0.006), (0, y0 + wh * 0.78, zc), _m("grey"))
        _part(P, "antb", (0.016, 0.016, 0.016), (0, y0 + wh * 0.83, zc), _m("red"), sphere=True)
    # 로고(블록 돌기 3개) · 연령 표시 · 걸이 · 옆면 색
    _part(P, "logo", (W * 0.3, H * 0.12, 0.004), (-W * 0.24, H * 0.38, f + 0.002), _m("red" if kind != "robot" else "toy_navy"), 0.01, 3)
    for k in range(3):
        _part(P, f"logostud{k}", (W * 0.05, W * 0.05, 0.006), (-W * 0.24 + (k - 1) * W * 0.07, H * 0.38, f + 0.005), _m("cream"), cyl=True)
    _part(P, "age", (0.035, 0.035, 0.004), (W * 0.36, -H * 0.43, f + 0.002), _m("cream"), 0.014, 4)
    _part(P, "age2", (0.014, 0.01, 0.004), (W * 0.36, -H * 0.43, f + 0.004), _m("red"), 0.001, 1)
    for sx in (-1, 1):
        _part(P, f"side{sx}", (0.004, H * 0.98, D * 0.98), (sx * (W / 2 + 0.0005), 0, 0), side)
    return _join(P, name)


KINDS = {**{i: "block" for i in (2, 3, 9, 11, 13, 15, 20)}, **{i: "car" for i in (6, 10, 14, 19)}}


def rebuild_toy_shelf(D=0.2):
    done = {}
    for o in [o for o in bpy.data.objects if o.name.startswith("PROP_toyart")]:
        bpy.data.objects.remove(o, do_unlink=True)
    for o in sorted([o for o in bpy.data.objects if o.name.startswith("PROP_toy_box_")], key=lambda o: int(o.name.rsplit("_", 1)[1])):
        i = int(o.name.rsplit("_", 1)[1])
        W, H = round(o.dimensions.x, 2), round(o.dimensions.z, 2)
        if o.get("toy_wh"):
            W, H = o["toy_wh"]
        o["toy_wh"] = (W, H)
        kind = KINDS.get(i) or ("robot" if W <= 0.25 and H >= 0.3 else "plush")
        key = f"PKG_toy_{kind}_{int(W * 100)}x{int(H * 100)}"
        if key not in done:
            done[key] = toy_pkg3d(key, kind, W, H, D)
        old = o.data
        o.modifiers.clear(); o.data = done[key]
        if old.users == 0 and not old.name.startswith("PKG_"):
            bpy.data.meshes.remove(old)
        o.rotation_euler = (math.radians(90), 0, 0)
        o.location.y = 12.4 - 0.15 + D / 2
        o["toy_kind"] = kind
    return sorted(done)


def _disc(bm, center, r, axis, mi, seg=20, depth=0.002):
    """axis 방향을 보는 납작한 원판."""
    res = bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=depth)
    q = Vector((0, 0, 1)).rotation_difference(Vector(axis).normalized())
    bmesh.ops.rotate(bm, verts=res["verts"], cent=(0, 0, 0), matrix=q.to_matrix())
    bmesh.ops.translate(bm, verts=res["verts"], vec=Vector(center))
    for fc in {fc for v in res["verts"] for fc in v.link_faces}:
        fc.material_index = mi; fc.smooth = True


def _surface_x(vs, y, z, tol=0.006):
    near = [v for v in vs if abs(v.y - y) < tol and abs(v.z - z) < tol]
    return max(v.x for v in near) if near else None


# 고양이 형태(Poly Haven "Concrete Cat Statue", CC0)를 앞 = +x, 위 = +z, 높이 0.22m로 맞춘 PROP_toy_cat_orig 기준 치수
CAT_GEO = {"head_y": 0.008, "eye_z": 0.181, "eye_dy": 0.0125, "eye_r": 0.0068, "nose_z": 0.166, "collar_z": 0.144, "collar_xcut": 0.0}


def catdoll(body_lit="#55555E", fat=1.12, g=CAT_GEO):
    """원본 고양이 형태를 통통하게(옆으로 fat배) 하고 인형 표시(눈 · 코 · 리본 · 택)를 붙인다. 색은 주차장 고양이와 같은 짙은 회색."""
    src = bpy.data.meshes["PROP_toy_cat_orig"]
    me = bpy.data.meshes["PROP_toy_cat"]
    bm = bmesh.new(); bm.from_mesh(src)
    for v in bm.verts:
        v.co.y = g["head_y"] + (v.co.y - g["head_y"]) * fat
    bm.verts.ensure_lookup_table()
    vs = [v.co.copy() for v in bm.verts]
    body = toon("TOON_catdoll", body_lit)
    mats = [body, emit("PKG_ink", C["ink"]), emit("PKG_film", C["film"]), emit("PKG_pink", C["pink"]), emit("PKG_red", C["red"]), emit("PKG_label", C["label"])]
    for fc in bm.faces:
        fc.material_index = 0
    hy = g["head_y"]
    # 눈: 크고 둥근 인형 눈 + 흰 반짝임 (얼굴 표면 바로 앞)
    ez, ey, er = g["eye_z"], g["eye_dy"] * fat, g["eye_r"]
    for sy in (-1, 1):
        x = _surface_x(vs, hy + sy * ey, ez) or 0.09
        _disc(bm, (x + 0.0015, hy + sy * ey, ez), er, (1, 0, 0), 1)
        _disc(bm, (x + 0.003, hy + sy * ey + er * 0.35, ez + er * 0.35), er * 0.3, (1, 0, 0), 2, 12, 0.001)
    nx = _surface_x(vs, hy, g["nose_z"]) or 0.095
    _disc(bm, (nx + 0.0015, hy, g["nose_z"]), 0.0042, (1, 0, 0), 3, 3)   # 세모 코
    # 목 리본: 목 단면을 재서 고리 크기를 맞춤 + 앞 매듭
    cz = g["collar_z"]
    sl = [v for v in vs if abs(v.z - cz) < 0.004 and v.x > g["collar_xcut"]]
    x0, x1 = min(v.x for v in sl), max(v.x for v in sl); y0, y1 = min(v.y for v in sl), max(v.y for v in sl)
    cx, cy, rx, ry, rr = (x0 + x1) / 2, (y0 + y1) / 2, (x1 - x0) / 2 + 0.003, (y1 - y0) / 2 + 0.003, 0.004
    ring = []
    for i in range(28):
        a = 2 * math.pi * i / 28
        c = Vector((cx + rx * math.cos(a), cy + ry * math.sin(a), cz - 0.005 * math.cos(a)))
        n = Vector((math.cos(a), math.sin(a), 0))
        ring.append([bm.verts.new(c + n * rr * math.cos(b) + Vector((0, 0, rr * math.sin(b)))) for b in [2 * math.pi * k / 6 for k in range(6)]])
    for i in range(28):
        a, b = ring[i], ring[(i + 1) % 28]
        for k in range(6):
            fc = bm.faces.new((a[k], b[k], b[(k + 1) % 6], a[(k + 1) % 6])); fc.material_index = 4; fc.smooth = True
    bx, bz = cx + rx + 0.003, cz - 0.005
    for sy in (-1, 1):
        tri = [bm.verts.new(p) for p in ((bx, cy, bz), (bx, cy + sy * 0.017, bz + 0.009), (bx, cy + sy * 0.017, bz - 0.01))]
        fc = bm.faces.new(tri if sy > 0 else tri[::-1]); fc.material_index = 4
    _disc(bm, (bx + 0.002, cy, bz), 0.0045, (1, 0, 0), 4, 12, 0.005)
    # 흰 택: 리본 옆에 매달린 종이
    tx, ty = cx + rx * 0.7, cy + ry * 0.75
    t = [bm.verts.new(p) for p in ((tx, ty, bz - 0.004), (tx, ty + 0.018, bz - 0.009), (tx + 0.002, ty + 0.015, bz - 0.032), (tx + 0.002, ty - 0.003, bz - 0.027))]
    fc = bm.faces.new(t); fc.material_index = 5
    bm.normal_update()
    me.materials.clear()   # 재질을 먼저 정한다 (to_mesh 뒤에 clear하면 면의 재질 번호가 지워짐)
    for m in mats:
        me.materials.append(m)
    bm.to_mesh(me); bm.free()
    return len(me.vertices)


def _brick(name, loc, studs=(4, 2), unit=0.08, h=0.096, mat=None):
    """큰 전시용 블록 하나 (돌기 studs[0] x studs[1]), loc = 바닥 가운데."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    W, D = studs[0] * unit, studs[1] * unit
    for v in bm.verts:
        v.co.x *= W - 0.003; v.co.y *= D - 0.003; v.co.z = (v.co.z + 0.5) * h
    for i in range(studs[0]):
        for j in range(studs[1]):
            r = bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=unit * 0.3, radius2=unit * 0.3, depth=unit * 0.22)
            bmesh.ops.translate(bm, verts=r["verts"], vec=(-W / 2 + unit * (i + 0.5), -D / 2 + unit * (j + 0.5), h + unit * 0.11))
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(mat)
    o = bpy.data.objects.new(name, me); coll("PROP").objects.link(o); o.location = loc
    b = o.modifiers.new("B", "BEVEL"); b.width = 0.004; b.segments = 1
    return o


def brick_display(cx=3.5, cy=13.0, top=1.44):
    """11/28: 섬 위 하얀 성(벽 · 탑 · 지붕)이 'U자 덩어리'로만 보였음 → 큰 블록(2x4, 돌기 8개)을 색별로 엇갈려 쌓은 전시.
    블록 장난감 코너라는 게 한눈에 읽힘."""
    for o in [o for o in bpy.data.objects if o.name.startswith(("PROP_toy_castle", "PROP_toy_keep", "PROP_toy_tower", "PROP_toy_roof",
                                                                  "PROP_toy_flag", "PROP_toy_brick"))]:
        bpy.data.objects.remove(o, do_unlink=True)
    cols = {"r": toon("TOON_brick_red", "#C23A2E"), "y": toon("TOON_brick_yellow", "#F2B84A"),
            "b": toon("TOON_brick_blue", "#3A4E7A"), "g": toon("TOON_brick_green", "#7E9B6E")}
    u, h = 0.08, 0.096
    rows = [[(-0.33, "r"), (0.0, "b"), (0.33, "y")], [(-0.165, "g"), (0.165, "r")], [(0.0, "y")]]
    n = 0
    for k, row in enumerate(rows):
        for x, c in row:
            o = _brick(f"PROP_toy_brick_{n}", (cx + x, cy, top + k * (h + u * 0.0)), (4, 2), u, h, cols[c]); n += 1
            o.rotation_euler.z = math.radians((-4, 3, -2)[k])
    o = _brick(f"PROP_toy_brick_{n}", (cx + 0.5, cy - 0.12, top), (2, 2), u, h, cols["g"]); o.rotation_euler.z = math.radians(25)
    return n + 1


def toy_wall(x0=1.6, x1=6.4, wall_y=15.0, top=2.5):
    """11/28: 섬 뒤 북쪽 벽이 비어 생성 그림에 그라데이션 벽이 생겼음 → 장난감 진열 벽.
    흰 타공판 + 선반 3단(장난감 상자) + 위 주황 띠와 색 삼각 깃발 + 벽을 비추는 조명."""
    for o in [o for o in bpy.data.objects if o.name.startswith(("PROP_twall", "LGT_twall"))]:
        bpy.data.objects.remove(o, do_unlink=True)
    peg = toon("TOON_twall_peg", "#EDEBE6"); band = toon("TOON_twall_band", "#F2A65A"); shelf = toon("TOON_twall_shelf", "#D9D6CE")
    flags = [toon(f"TOON_twall_flag{i}", c) for i, c in enumerate(("#C23A2E", "#F2B84A", "#3A4E7A", "#7E9B6E"))]
    W = x1 - x0; cx = (x0 + x1) / 2; y = wall_y - 0.03
    box("PROP_twall_peg", (cx, y, 0.35 + (top - 0.35) / 2), (W, 0.03, top - 0.35), peg, "PROP")
    box("PROP_twall_band", (cx, y - 0.02, top + 0.15), (W + 0.1, 0.04, 0.3), band, "PROP")
    pk = [m for m in bpy.data.meshes if m.name.startswith("PKG_toy_") and not m.name.endswith("_old")]
    n = 0
    for k, z in enumerate((0.55, 1.15, 1.75)):
        box(f"PROP_twall_shelf{k}", (cx, y - 0.17, z), (W - 0.1, 0.32, 0.025), shelf, "PROP")
        x = x0 + 0.2
        while x < x1 - 0.35:
            me = pk[n % len(pk)]; n += 1
            o = bpy.data.objects.new(f"PROP_twall_box{n:02d}", me); coll("PROP").objects.link(o)
            o.rotation_euler = (math.radians(90), 0, 0); o.scale = (0.85, 0.85, 0.85)
            bpy.context.view_layer.update()
            dw, dh = o.dimensions.x, o.dimensions.y            # 로컬 축 기준 (돌린 뒤 세로 = 로컬 y)
            if z + dh > top - 0.05 + (0 if k < 2 else 0.4):    # 맨 위 칸은 띠 아래까지
                pass
            o.location = (x + dw / 2, y - 0.16, z + 0.0125 + dh / 2)
            x += o.dimensions.x + 0.06
    for i in range(int(W / 0.22)):                       # 삼각 깃발 줄
        fx = x0 + 0.11 + i * 0.22
        me = bpy.data.meshes.new(f"PROP_twall_flag{i}")
        me.from_pydata([(-0.08, 0, 0), (0.08, 0, 0), (0, 0, -0.16)], [], [(0, 1, 2)]); me.materials.append(flags[i % 4])
        o = bpy.data.objects.new(f"PROP_twall_flag{i}", me); coll("PROP").objects.link(o); o.location = (fx, y - 0.06, top - 0.02 - 0.03 * math.sin(i * 0.9))
    ld = bpy.data.lights.new("LGT_twall", "AREA"); ld.energy = 120; ld.size = W; ld.size_y = 0.6; ld.shape = "RECTANGLE"
    lo = bpy.data.objects.new("LGT_twall", ld); coll("LGT").objects.link(lo); lo.location = (cx, y - 1.0, 3.2)
    lo.rotation_euler = (Vector((0, 1.0, -1.6))).to_track_quat("-Z", "Y").to_euler()
    return n


def plush_corner():
    """섬 위 오른쪽: 인형 받침(고양이), 뒤에 인형 바구니와 크림색 안내판(발바닥 그림, 글자 없음)."""
    for o in [o for o in bpy.data.objects if o.name.startswith("PROP_plush")]:
        bpy.data.objects.remove(o, do_unlink=True)
    top = 1.44
    cream = toon("TOON_plush_board", "#EDE3CF"); bin_m = toon("TOON_plush_bin", "#C99866")
    def rb(name, loc, size, mat, bev=0.01):
        o = box(name, loc, size, mat, "PROP"); b = o.modifiers.new("B", "BEVEL"); b.width = bev; b.segments = 3; b.limit_method = "NONE"
        for p in o.data.polygons: p.use_smooth = True
        return o
    def ball(name, loc, size, mat):
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=12, radius=0.5)
        for v in bm.verts: v.co.x *= size[0]; v.co.y *= size[1]; v.co.z *= size[2]
        me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(mat)
        for p in me.polygons: p.use_smooth = True
        o = bpy.data.objects.new(name, me); coll("PROP").objects.link(o); o.location = loc; return o
    # 받침
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=32, radius1=0.11, radius2=0.11, depth=0.05)
    me = bpy.data.meshes.new("PROP_plush_stand"); bm.to_mesh(me); bm.free(); me.materials.append(cream)
    st = bpy.data.objects.new("PROP_plush_stand", me); coll("PROP").objects.link(st); st.location = (4.4, 13.0, top + 0.025)
    cat = bpy.data.objects["PROP_toy_cat"]; cat.location = (4.4, 13.0, top + 0.05); cat.rotation_euler = (0, 0, math.radians(-80))
    # 안내판 + 발바닥 그림
    rb("PROP_plush_board", (4.62, 13.62, top + 0.33), (0.78, 0.03, 0.62), cream, 0.015)
    paw = emit("PKG_warm", C["warm"])
    for k, (dx, dz, r) in enumerate(((0, -0.05, 0.075), (-0.075, 0.05, 0.03), (-0.027, 0.09, 0.03), (0.027, 0.09, 0.03), (0.075, 0.05, 0.03))):
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=24, radius1=r, radius2=r, depth=0.004)
        me = bpy.data.meshes.new(f"PROP_plush_paw{k}"); bm.to_mesh(me); bm.free(); me.materials.append(paw)
        o = bpy.data.objects.new(me.name, me); coll("PROP").objects.link(o)
        o.location = (4.62 + 0.22 + dx, 13.604, top + 0.43 + dz); o.rotation_euler = (math.radians(90), 0, 0)
    # 바구니 (네 벽) + 인형들
    bx, by, bw, bd, bh = 4.66, 13.3, 0.62, 0.36, 0.15
    for n, loc, size in (("f", (bx, by - bd / 2, top + bh / 2), (bw, 0.02, bh)), ("b", (bx, by + bd / 2, top + bh / 2), (bw, 0.02, bh)),
                         ("l", (bx - bw / 2, by, top + bh / 2), (0.02, bd, bh)), ("r", (bx + bw / 2, by, top + bh / 2), (0.02, bd, bh))):
        rb(f"PROP_plush_bin_{n}", loc, size, bin_m, 0.006)
    kinds = (("rabbit", "#F4EADB", -0.2, 0.02), ("bear", "#C99866", -0.04, -0.05), ("rabbit", "#E8A0A0", 0.12, 0.04), ("bear", "#7E9B6E", 0.24, -0.04), ("bear", "#EDE3CF", 0.04, 0.09))
    for k, (kind, hexc, dx, dy) in enumerate(kinds):
        m = toon(f"TOON_plush_{k}", hexc)
        x, y = bx + dx, by + dy
        ball(f"PROP_plush_{k}_body", (x, y, top + 0.12), (0.14, 0.12, 0.15), m)
        ball(f"PROP_plush_{k}_head", (x, y - 0.01, top + 0.24), (0.12, 0.11, 0.11), m)
        for sx in (-1, 1):
            if kind == "rabbit":
                e = ball(f"PROP_plush_{k}_ear{sx}", (x + sx * 0.03, y, top + 0.33), (0.035, 0.025, 0.11), m); e.rotation_euler.y = math.radians(12 * sx)
            else:
                ball(f"PROP_plush_{k}_ear{sx}", (x + sx * 0.045, y, top + 0.29), (0.045, 0.03, 0.045), m)
            ball(f"PROP_plush_{k}_eye{sx}", (x + sx * 0.025, y - 0.064, top + 0.25), (0.016, 0.008, 0.016), emit("PKG_ink", C["ink"]))
    return "ok"


def make_cat_base(obj_name="concrete_cat_statue", mesh_name="PROP_toy_cat_orig", height=0.22, remove=True):
    """Poly Haven "Concrete Cat Statue"(CC0, import_asset polyhaven models 1k)를 기준 메쉬로: 앞(얼굴) = +x, 위 = +z,
    바닥 가운데 = 원점, 높이 height. 원본 모델은 얼굴이 -y를 보므로 z축으로 90도 돌림. 주차장 고양이는 height=0.28(실제 크기)."""
    o = bpy.data.objects[obj_name]
    me = o.data.copy(); me.transform(o.matrix_world); me.transform(Matrix.Rotation(math.radians(90), 4, "Z"))
    xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
    me.transform(Matrix.Translation((-(min(xs) + max(xs)) / 2, -(min(ys) + max(ys)) / 2, -min(zs))))
    me.transform(Matrix.Scale(height / (max(zs) - min(zs)), 4))
    old = bpy.data.meshes.get(mesh_name)
    if old:
        bpy.data.meshes.remove(old)
    me.name = mesh_name; me.use_fake_user = True; me.materials.clear()
    for p in me.polygons:
        p.use_smooth = True
    if remove:
        bpy.data.objects.remove(o, do_unlink=True)
    return mesh_name
