"""움직임 참고 영상 (12/7): 완성 스타일 시작 그림과 함께 영상 모델에 넘기는 블렌더 영상.
경로 · 속도 · 멈추는 자리 · 배치만 전달한다 (손은 없음, 색은 블렌더 색). 파일은 저장하지 않는다.

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_ref_video.py -- S1-1
  blender -b ... --python Tools/blender_ref_video.py -- S0-1 test 0,30,60     (test: 적은 프레임만 렌더)

결과: Art/Video/ref/<컷>_frames/f_0000.png ...  →  ffmpeg로 Art/Video/ref/<컷>_ref.mp4
"""
import bpy, json, math, os, sys
from mathutils import Vector, Quaternion

exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "blender_cut_frames.py"), encoding="utf-8").read())

FPS = 24
EYE = 1.6


def _ease(t, a, b):
    """a~b 초 사이에 0→1 (부드럽게 시작하고 끝남)."""
    if t <= a: return 0.0
    if t >= b: return 1.0
    x = (t - a) / (b - a)
    return x * x * (3 - 2 * x)


def _recol(name, rgb, glow=0.0):
    """참고 영상에서만 물건 색을 또렷하게: 블렌더 색이 흐리면 모델이 다른 물건으로 읽는다 (분홍 주머니 → 손가방)."""
    m = bpy.data.materials.get(name)
    if not m: return
    for n in m.node_tree.nodes:
        if n.type == "BSDF_PRINCIPLED":
            n.inputs["Base Color"].default_value = (*rgb, 1)
            n.inputs["Emission Color"].default_value = (*rgb, 1); n.inputs["Emission Strength"].default_value = glow
        elif n.type in ("EMISSION", "BSDF_DIFFUSE") and not n.inputs["Color"].is_linked:
            n.inputs["Color"].default_value = (*rgb, 1)
        elif n.type == "VALTORGB":
            for e in n.color_ramp.elements: e.color = (*rgb, 1)


def _setup(cut_id):
    s = bpy.context.scene
    data = json.load(open(os.path.join(_root(), "Art", "Blender", "layout", f"{s.name}_cuts.json"), encoding="utf-8"))
    cut = next(c for c in data["cuts"] if c["id"] == cut_id)
    _state(cut.get("state", "pre"), cut.get("show", []))
    cd = bpy.data.cameras.new("CAM_ref"); cd.sensor_width = 36; cd.lens = cut["lens"]
    cam = bpy.data.objects.new("CAM_ref", cd); s.collection.objects.link(cam); s.camera = cam
    s.render.resolution_percentage = 50; s.eevee.taa_render_samples = 8
    _recol("TOON_mallow_bag", (0.95, 0.42, 0.58), 0.8); _recol("TOON_mallow_white", (1, 1, 1), 0.8); _recol("TOON_lantern_body", (0.03, 0.03, 0.04))
    return s, cut, cam


def _run(cut_id, sec, pose, only=None):
    """pose(i, t) 가 그 프레임의 장면을 놓는다. only: 렌더할 프레임 번호들 (시험용)."""
    s = bpy.context.scene
    out = os.path.join(_root(), "Art", "Video", "ref", cut_id + ("_test" if only else "_frames")); os.makedirs(out, exist_ok=True)
    n = int(FPS * sec)
    for i in range(n):
        pose(i, i / FPS)
        if only is None or i in only:
            bpy.context.view_layer.update()
            s.render.filepath = os.path.join(out, f"f_{i:04d}.png")
            bpy.ops.render.render(write_still=True)
    print("REF_DONE", cut_id, n, out)


def _show(prefix, on=True):
    for o in bpy.data.objects:
        if o.name.startswith(prefix): o.hide_render = not on


def s1_1(only=None):
    """통로를 6m 걸어 허브 앞에 멈춤. 몸은 걸음대로 움직이고 카트는 바퀴로 바닥을 구른다.

    카트가 카메라에 붙어 "들고 가는" 것처럼 보이지 않게 (12/7 사용자): 카트와 몸을 따로 움직인다.
    - 몸(카메라): 걸음마다 오르내리고(±2cm) 좌우로 실리고(±1.5cm) 앞뒤로 밀려간다(±2cm). 시선은 먼 곳에 고정
    - 카트: 높이는 바닥에 고정. 속도는 몸의 속도를 늦게 따라간다 (출발 때 팔이 접혔다 밀리고, 멈출 때 카트가 조금 더 굴러 팔이 펴짐)
      걸음과 다른 느린 박자로 좌우 · 방향이 조금 흔들리고, 바퀴가 구르고, 타일 줄눈을 넘는 잔떨림이 있다
    - 처음과 끝 프레임은 컷 파일의 자리와 같다 (끝 그림 M01에 맞음)
    """
    s, cut, cam = _setup("S1-1")
    sec, T0, T1, T2 = 7.0, 1.2, 5.3, 6.4            # 출발 끝, 감속 시작, 정지
    Y0, Y1 = cut["start"]["pos"][1], cut["end"]["pos"][1]
    def speed(t):
        if t < T0: return 0.5 - 0.5 * math.cos(math.pi * t / T0)
        if t < T1: return 1.0
        if t < T2: return 0.5 + 0.5 * math.cos(math.pi * (t - T1) / (T2 - T1))
        return 0.0
    n = int(FPS * sec); v = [speed(i / FPS) for i in range(n)]; k = (Y1 - Y0) / (sum(v) / FPS)
    # 카트 속도 = 몸 속도를 0.05초 늦게 따라감 (걷는 동안 팔이 6~7cm 접힘) (총 이동 거리는 같게 맞춤)
    TAU, sub = 0.05, 8; vc, c = [], 0.0
    for i in range(n):
        vc.append(c)
        for _ in range(sub): c += (v[i] - c) / TAU / (FPS * sub)
    kc = (Y1 - Y0) / (sum(vc) / FPS)
    cart = bpy.data.objects["PROP_cart"]; zc = cart.location.z
    fr0 = {"pos": [0, Y0, EYE], "target": [0, Y0 + 10, 0.195], "cart": "front"}
    xf0 = _cart_xf(fr0, fr0); CX, FWD, ROT0 = xf0[0].x, xf0[0].y - Y0, xf0[1]
    wheels = [(o, o.matrix_basis.copy()) for o in cart.children_recursive if o.name.startswith("PROP_cart_wheel_")]
    def rattle(t, seed):                            # 줄눈을 넘는 잔떨림: 초당 9번쯤 바뀌는 작은 값 (-1~1)
        q = t * 9.0 + seed; i0 = math.floor(q); f = q - i0; f = f * f * (3 - 2 * f)
        h = lambda x: math.sin(x * 12.9898 + 4.1) * 43758.5453 % 1.0 * 2 - 1
        return h(i0) * (1 - f) + h(i0 + 1) * f
    st = {"y": Y0, "yc": Y0, "p": 0.0}
    def pose(i, t):
        vi, ci = v[i], vc[i]; y, yc = st["y"], st["yc"]
        # 카트: 바닥 위. 좌우 6mm · 방향 0.5도가 느리게 흔들리고(속도에 비례), 잔떨림으로 앞뒤 · 좌우 기울기 0.12도
        wx = 0.006 * math.sin(2 * math.pi * t / 2.9 + 0.7) * ci
        wr = math.radians(0.5) * math.sin(2 * math.pi * t / 2.3 + 1.9) * ci
        cart.location = (CX + wx, yc + FWD, zc)
        cart.rotation_euler = (math.radians(0.12) * rattle(t, 3.0) * ci, math.radians(0.12) * rattle(t, 11.0) * ci, ROT0 + wr)
        ang = (yc - Y0) / 0.055                      # 바퀴 반지름 5.5cm
        for o, m0 in wheels:
            o.matrix_basis = m0 @ Quaternion((0, 0, 1), ang).to_matrix().to_4x4()
        # 몸: 초당 1.8걸음. 오르내림 ±2cm, 한 발씩 좌우 ±1.5cm, 걸음마다 앞뒤 ±2cm, 기울기 0.5도. 시선은 먼 곳에 둠
        st["p"] += 2 * math.pi * 0.9 / FPS * vi; p = st["p"]
        cx = 0.015 * math.sin(p) * vi; cy = y + 0.020 * math.sin(2 * p + 0.9) * vi; cz = EYE + 0.020 * math.cos(2 * p) * vi
        yaw = math.radians(1.0) * math.sin(2 * math.pi * t / 4.3) * vi
        tgt = Vector((-10 * math.tan(yaw), y + 10, 0.195 + 0.03 * math.sin(2 * p + 0.6) * vi))
        cam.location = Vector((cx, cy, cz))
        cam.rotation_euler = ((tgt - cam.location).to_track_quat("-Z", "Y") @ Quaternion((0, 0, 1), math.radians(0.5) * math.sin(p) * vi)).to_euler()
        if only is not None and i in only:
            print("CART", i, "body_y", round(y, 3), "cart-body", round(yc + FWD - cy, 3), "cam_z", round(cz, 3), "cart_x", round(CX + wx, 4))
        st["y"] = y + k * vi / FPS; st["yc"] = yc + kc * ci / FPS
    _run("S1-1", sec, pose, only)
    for o, m0 in wheels: o.matrix_basis = m0


def s0_1(only=None):
    """통로에 서서 친구가 멀어지는 것을 보다가, 오른손으로 폰을 꺼내 가슴 높이에 들고 내려다봄. 카트는 움직이지 않는다."""
    s, cut, cam = _setup("S0-1")
    sec = 6.0
    pos = Vector(cut["start"]["pos"])
    fr0 = {"pos": list(pos), "target": [0, 4, 0.195], "cart": "front"}       # 새 M02는 M04(통로 그림)에서 만들었으므로 시작 시선도 M04와 같다
    cart = bpy.data.objects["PROP_cart"]; xf = _cart_xf(fr0, fr0)
    cart.location = (xf[0].x, xf[0].y, cart.location.z); cart.rotation_euler = (0, 0, xf[1])
    q0 = (Vector(fr0["target"]) - pos).to_track_quat("-Z", "Y")
    center = pos + Vector((0, 0.21, -0.15))                                   # 폰을 읽는 자리 (blender_cut_frames 의 chest 값)
    q1 = (center + Vector((0, 0, 0.03)) - pos).to_track_quat("-Z", "Y")
    friend = bpy.data.objects["CHR_friend"]; _show("CHR_friend")
    for o in bpy.data.objects:                                                # 폰 화면은 꺼진 채 (메모 줄은 숨김)
        if o.name.startswith("HELD_phone_memo_") and not o.name.endswith(("_body", "_screen")): o.hide_viewport = True
    # 친구: 통로 끝 왼쪽에서 앞으로 걷다가 왼쪽으로 돌아 선반 뒤로 사라짐 (0~3초)
    # 친구 모델은 회전 0일 때 -y(카메라 쪽)를 본다 → 멀어질 때 180도, 왼쪽(-x)으로 돌면 270도
    P = math.pi
    path = [(0.0, (-0.85, 3.0), P), (1.3, (-1.0, 4.4), P), (1.9, (-1.5, 4.9), P * 1.35), (3.2, (-4.2, 5.0), P * 1.5)]
    _recol("HELD_screen", (0.02, 0.02, 0.03))                                 # 폰 화면은 꺼진 검은 화면
    def at(t):
        for (ta, pa, ra), (tb, pb, rb) in zip(path, path[1:]):
            if t <= tb:
                u = (t - ta) / (tb - ta)
                return pa[0] + (pb[0] - pa[0]) * u, pa[1] + (pb[1] - pa[1]) * u, ra + (rb - ra) * u
        return (*path[-1][1], path[-1][2])
    def pose(i, t):
        x, y, r = at(t); friend.location = (x, y, 0); friend.rotation_euler = (0, 0, r)
        g = _ease(t, 2.0, 5.0)                                                # 시선이 내려감
        br = math.sin(2 * math.pi * t / 4.0) * (1 - _ease(t, 4.6, 5.2))       # 숨: 마지막에는 멈춤
        cam.location = pos + Vector((0.002 * br, 0, 0.003 * br))
        cam.rotation_euler = q0.slerp(q1, g).to_euler()
        bpy.context.view_layer.update()
        h = _ease(t, 2.0, 4.4)                                                # 폰이 주머니에서 올라옴 (화면 아래 → 가슴 높이)
        w = center + Vector((0.16 * (1 - h), -0.10 * (1 - h), -0.55 * (1 - h)))
        pc = cam.matrix_world.inverted() @ w
        _held(cam, [{"prop": "phone_memo", "xyz": [pc.x, pc.y, -pc.z], "rot": [-8, 0, 0]}])
        for o in bpy.data.objects:
            if o.name.startswith("HELD_phone_memo_") and not o.name.endswith(("_body", "_screen")): o.hide_render = True
    _run("S0-1", sec, pose, only)


def _mj(t, a, b):
    """a~b 초 사이에 0→1. 천천히 출발해 가운데에서 가장 빠르고 천천히 멈춘다 (사람 몸의 움직임: 속도가 종 모양, 가속도도 0에서 시작해 0으로 끝남)."""
    if t <= a: return 0.0
    if t >= b: return 1.0
    x = (t - a) / (b - a)
    return x * x * x * (10 - 15 * x + 6 * x * x)


def _follow(target, sec, w=8.0, z=0.7, sub=10):
    """목표 값(초 → 숫자들)을 무게가 있는 것처럼 뒤따르게 한다 (용수철 + 감쇠). 출발이 더 부드러워지고 도착해서 아주 조금 지나쳤다 자리 잡는다.
    프레임마다의 값 목록을 돌려준다. w: 따라가는 빠르기, z: 1 보다 작을수록 더 출렁임."""
    x = list(target(0.0)); v = [0.0] * len(x); out = []; dt = 1.0 / (FPS * sub)
    for i in range(int(FPS * sec)):
        out.append(tuple(x))
        for k in range(sub):
            g = target(i / FPS + (k + 1) * dt)
            for j in range(len(x)):
                v[j] += (w * w * (g[j] - x[j]) - 2 * z * w * v[j]) * dt
                x[j] += v[j] * dt
    return out


def _head(yaw, pitch, roll=0.0):
    """고개 방향: 좌우(yaw, 오른쪽 +) · 위아래(pitch, 위 +) · 기울임(roll) 을 따로 준다 (도).
    두 방향을 통째로 섞으면(slerp) 중간에 화면이 기울어 사람 고개가 아니라 떠다니는 카메라처럼 보인다."""
    y, p = math.radians(yaw), math.radians(pitch)
    d = Vector((math.sin(y) * math.cos(p), math.cos(y) * math.cos(p), math.sin(p)))
    return d.to_track_quat("-Z", "Y") @ Quaternion((0, 0, 1), math.radians(roll))


def _yp(v):
    return math.degrees(math.atan2(v.x, v.y)), math.degrees(math.atan2(v.z, math.hypot(v.x, v.y)))


def s0_2(only=None):
    """폰을 내려 주머니에 넣으며 고개를 들고, 오른쪽 선반을 힐끗 봤다가 정면으로. 끝 화면은 S1-1 시작과 같다. 카트는 움직이지 않는다.
    1인칭으로 보이게 (12/7): 위아래와 좌우를 따로 움직이되 구간을 겹쳐 한 흐름으로(고개를 다 들기 전에 돌리기 시작), 모든 움직임은 천천히 출발해
    천천히 멈추고(_mj), 무게가 있는 것처럼 뒤따르며(_follow), 머무는 동안에도 같은 쪽으로 아주 느리게 흘러간다.
    돌리는 폭은 카트가 화면에 남는 만큼만(22도), 돌릴 때 눈 위치가 목을 축으로 조금 옮겨 가고 고개가 살짝 기운다."""
    s, cut, cam = _setup("S0-2")
    sec = 5.0
    pos = Vector(cut["start"]["pos"])
    fr1 = {"pos": list(pos), "target": cut["end"]["target"], "cart": "front"}
    cart = bpy.data.objects["PROP_cart"]; xf = _cart_xf(fr1, fr1)                 # S0-1 과 같은 자리 (S0-1 의 마지막 프레임에서 이어 뽑음)
    cart.location = (xf[0].x, xf[0].y, cart.location.z); cart.rotation_euler = (0, 0, xf[1])
    center = pos + Vector((0, 0.21, -0.15))
    y0, p0 = _yp(center + Vector((0, 0, 0.03)) - pos)                            # 폰을 내려다봄 (S0-1 의 끝)
    y1, p1 = _yp(Vector(fr1["target"]) - pos)                                    # 정면 (S1-1 의 시작)
    GLANCE, NECK = 20.0, 0.10                                                    # 힐끗 보는 각도, 눈에서 목 축까지의 거리 (m)
    _recol("HELD_screen", (0.02, 0.02, 0.03))
    def gaze(t):
        up = _mj(t, 0.35, 1.6)                                                   # 고개를 듦
        out, back = _mj(t, 1.1, 2.0), _mj(t, 2.7, 3.65)                          # 오른쪽으로 (다 들기 0.5초 전에 시작) / 정면으로
        drift = 2.0 * _mj(t, 1.8, 2.9) * (1 - back)                              # 머무는 동안 같은 쪽으로 느리게 더 감
        arc = -1.5 * math.sin(math.pi * out) - 1.0 * math.sin(math.pi * back)    # 돌릴 때 시선이 살짝 아래로 휘어 지나감
        return (y0 + (y1 - y0) * up + GLANCE * (out - back) + drift,
                p0 + (p1 - p0) * up + 4.0 * (out - back) + arc)
    track = _follow(gaze, sec)
    if only is not None:
        print("CURVE " + " ".join(f"{i / FPS:.2f}:{track[i][0]:.1f}/{track[i][1]:.1f}" for i in range(0, len(track), 3)))
    def pose(i, t):
        fin = _mj(t, 4.4, 4.95)                                                  # 끝은 그림과 정확히 맞춤 (남은 차이를 서서히 없앰)
        yaw = track[i][0] + (y1 - track[i][0]) * fin
        pitch = track[i][1] + (p1 - track[i][1]) * fin
        live = _mj(t, 0.3, 1.0) * (1 - _mj(t, 4.2, 4.9))                         # 처음과 끝은 흔들림 없음
        yaw += (0.35 * math.sin(1.9 * t + 0.7) + 0.2 * math.sin(4.3 * t)) * live
        pitch += (0.30 * math.sin(2.3 * t + 2.1) + 0.15 * math.sin(5.1 * t + 1.0)) * live
        br = math.sin(2 * math.pi * t / 4.0) * live
        yr = math.radians(yaw - y1)
        cam.location = pos + Vector((NECK * math.sin(yr) + 0.002 * br, -NECK * (1 - math.cos(yr)), 0.003 * br))
        cam.rotation_euler = _head(yaw, pitch, -0.07 * (yaw - y1)).to_euler()
        bpy.context.view_layer.update()
        h = 1 - _mj(t, 0.25, 1.6)                                                # 폰이 내려가 화면 아래로 사라짐
        w = center + Vector((0.16 * (1 - h), -0.10 * (1 - h), -0.55 * (1 - h)))
        pc = cam.matrix_world.inverted() @ w
        _held(cam, [{"prop": "phone_memo", "xyz": [pc.x, pc.y, -pc.z], "rot": [-8, 0, 0]}])
        for o in bpy.data.objects:
            if o.name.startswith("HELD_phone_memo_"):
                o.hide_render = h <= 0.001 or not o.name.endswith(("_body", "_screen"))
    _run("S0-2", sec, pose, only)


def s0_12(only=None):
    """S0-1 + S0-2 를 한 번에 (11초, 12/7). 따로 뽑은 두 영상은 폰 · 색 · 카트 높이가 달라 이음매가 끊겨 보였다 → 한 영상으로 뽑아 6초에서 자른다.
    0~3.2초 친구가 멀어짐(눈이 조금 따라감) → 2.6초 오른손이 폰을 꺼내 얼굴 쪽으로 들어 올림 → 고개는 폰이 들어온 뒤 늦게 13도만 숙임
    (나머지는 눈이 내려다본다고 보고, 폰을 얼굴 가까이 든다: 화면 위쪽에 통로 끝이 남음) → 읽음 → 6.2초 폰을 내리며 고개를 들고
    오른쪽을 힐끗 봤다가 정면 (끝 화면 = S0-2 끝 = S1-1 시작). 고개를 움직이면 눈 위치도 목을 축으로 조금 옮겨 간다."""
    from mathutils import Matrix
    s, cut, cam = _setup("S0-1")
    sec = 11.0
    pos = Vector(cut["start"]["pos"])
    fr0 = {"pos": list(pos), "target": [0, 4, 0.195], "cart": "front"}           # 시작 시선 = 끝 시선 (M02 · M04 · S1-1 시작)
    cart = bpy.data.objects["PROP_cart"]; xf = _cart_xf(fr0, fr0)
    cart.location = (xf[0].x, xf[0].y, cart.location.z); cart.rotation_euler = (0, 0, xf[1])
    y1, p1 = _yp(Vector(fr0["target"]) - pos)                                    # 정면 (-8도)
    DIP, GLANCE = -13.0, 20.0                                                    # 고개를 숙이는 각도, 힐끗 보는 각도
    READ_PITCH, READ_DIST = -33.0, 0.36                                          # 폰 자리: 눈에서 33도 아래 · 36cm (숙이기 전에도 화면 아래에 위쪽 절반이 보임)
    rp = math.radians(READ_PITCH)
    center = pos + Vector((0.025, READ_DIST * math.cos(rp), READ_DIST * math.sin(rp)))
    POCKET = Vector((0.15, -0.16, -0.52))                                        # 폰이 출발하는 자리 (center 기준, 오른쪽 주머니)
    R_EYE = Vector((0, 0.08, 0.12))                                              # 목 축 → 눈
    friend = bpy.data.objects["CHR_friend"]; _show("CHR_friend")
    P = math.pi
    path = [(0.0, (-0.85, 3.0), P), (1.3, (-1.0, 4.4), P), (1.9, (-1.5, 4.9), P * 1.35), (3.2, (-4.2, 5.0), P * 1.5)]
    _recol("HELD_screen", (0.02, 0.02, 0.03))
    def at(t):
        for (ta, pa, ra), (tb, pb, rb) in zip(path, path[1:]):
            if t <= tb:
                u = (t - ta) / (tb - ta)
                return pa[0] + (pb[0] - pa[0]) * u, pa[1] + (pb[1] - pa[1]) * u, ra + (rb - ra) * u
        return (*path[-1][1], path[-1][2])
    def gaze(t):
        fy = -2.5 * _mj(t, 1.5, 2.9) * (1 - _mj(t, 3.0, 4.4))                    # 친구가 왼쪽으로 돌 때 눈 · 고개가 조금 따라감
        down = _mj(t, 2.7, 5.1)                                                  # 폰을 올리는 동안 고개도 천천히 같이 숙임 (12/9 사용자 메모 S0-1 3.1: 늦게 · 빠르게 숙여 딱딱했음, 3.3~4.9초 → 2.7~5.1초)
        up = _mj(t, 6.35, 7.6)
        out, back = _mj(t, 7.1, 8.0), _mj(t, 8.7, 9.65)
        drift = 2.0 * _mj(t, 7.8, 8.9) * (1 - back)
        arc = -1.5 * math.sin(math.pi * out) - 1.0 * math.sin(math.pi * back)
        read = -0.8 * _mj(t, 4.9, 6.2) * (1 - up)                                # 읽는 동안 아주 조금 더 내려감
        return (y1 + fy + 1.2 * down * (1 - up) + GLANCE * (out - back) + drift,
                p1 + DIP * down * (1 - up) + read + 4.0 * (out - back) + arc)
    track = _follow(gaze, sec, w=6.5, z=0.75)
    if only is not None:
        print("CURVE " + " ".join(f"{i / FPS:.2f}:{track[i][0]:.1f}/{track[i][1]:.1f}" for i in range(0, len(track), 6)))
    def pose(i, t):
        x, y, r = at(t); friend.location = (x, y, 0); friend.rotation_euler = (0, 0, r)
        fin = _mj(t, 10.4, 10.95)
        yaw = track[i][0] + (y1 - track[i][0]) * fin
        pitch = track[i][1] + (p1 - track[i][1]) * fin
        live = _mj(t, 0.2, 1.0) * (1 - _mj(t, 10.2, 10.9))                       # 처음과 끝은 흔들림 없음 (그림과 맞춤)
        yaw += (0.25 * math.sin(1.9 * t + 0.7) + 0.15 * math.sin(4.3 * t)) * live
        pitch += (0.22 * math.sin(2.3 * t + 2.1) + 0.12 * math.sin(5.1 * t + 1.0)) * live
        br = math.sin(2 * math.pi * t / 4.0) * live
        eye = Matrix.Rotation(-math.radians(yaw - y1), 3, "Z") @ Matrix.Rotation(math.radians(pitch - p1), 3, "X") @ R_EYE
        cam.location = pos - R_EYE + eye + Vector((0.002 * br, 0, 0.003 * br))
        cam.rotation_euler = _head(yaw, pitch, -0.07 * (yaw - y1)).to_euler()
        bpy.context.view_layer.update()
        h = _mj(t, 2.2, 4.4) * (1 - _mj(t, 6.2, 7.5))                            # 폰: 주머니 → 얼굴 앞 → 주머니 (12/9: 올리는 시간 1.7 → 2.2초)
        sh = 0.002 * math.sin(7.3 * t) * h                                       # 손 떨림 2mm
        w = center + POCKET * (1 - h) + Vector((sh, 0.05 * math.sin(math.pi * h), 0.6 * sh))
        pc = cam.matrix_world.inverted() @ w
        _held(cam, [{"prop": "phone_memo", "xyz": [pc.x, pc.y, -pc.z], "rot": [-14 - 30 * (1 - h), 0, 4 * (1 - h)]}])
        for o in bpy.data.objects:
            if o.name.startswith("HELD_phone_memo_"):
                o.hide_render = h <= 0.001 or not o.name.endswith(("_body", "_screen"))
    _run("S0-12", sec, pose, only)


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    fn = {"S1-1": s1_1, "S0-1": s0_1, "S0-2": s0_2, "S0-12": s0_12}[a[0]]
    fn(only=[int(x) for x in a[2].split(",")] if len(a) > 2 and a[1] == "test" else None)
