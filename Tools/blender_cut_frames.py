"""컷별 시작·끝 카메라를 좌표 파일에서 읽어 Blender에 놓고 구도 화면을 렌더한다.

BlenderMCP에서: exec(open('Tools/blender_cut_frames.py').read()) 뒤에
  render_cuts()                 # 열린 장면의 모든 컷
  render_cuts(ids=['M1-1'])     # 일부만
입력: Art/Blender/layout/{장면}_cuts.json   출력: Art/Renders/conti/{컷ID}_{start|end}.png (약 486x274)

프레임 값:
  pos    카메라 위치 [x, y, z]
  target 바라보는 점 [x, y, z] 또는 "phone"(카트 속 폰) / "cart"(카트 안 가운데)
  (컷 값) state "post" = 식사 후 배치 / show = 이 컷에서만 보일 물건 이름 목록
  held   손에 든 소품 [{"prop": 이름, "xyz": [오른쪽, 위, 앞], "rot": [x, y, z]}] (카메라 기준, m·도)
  chest  가슴 높이에 들고 고개를 숙여 봄 {"posture": "stand"|"sit"|"car", "items": [{"prop", "side", "up", "rot"}], "look": true}
         target은 몸이 향한 방향만 정함. look이 false면 target을 보고 물건은 가슴 높이에 둠
  hide   이 프레임에서 숨길 물건 이름 목록 (예: 손에 든 폰과 겹치는 카트 속 폰)
  show/hide (프레임 안에) 이 프레임에서만 켜고 끌 물건 이름 앞부분 목록
  cart_fwd 카트까지의 거리(m)를 이 프레임만 바꿈 (좁은 곳에서 카트가 선반에 겹칠 때)
  cart   "front"(이 프레임의 시선 방향 앞) / "front_start"(시작 프레임 때 자리 그대로) / "none"(숨김) / {"pos":[x,y],"rot":도}
"""
import bpy, json, math, os
from mathutils import Vector

CART_OFFSET = (0.12, float(os.environ.get("PREVIZ_CART_NEAR", "0.45")))        # 카메라에서 본 카트 원점 (오른쪽, 앞). 12/9: 0.8 → 0.45 (1인칭 팔이 손잡이에 닿는 거리)
CART_FWD_WALK = float(os.environ.get("PREVIZ_CART_FWD", "0.45"))   # 12/9: 1.35 → 0.45 (사용자 승인: 손이 닿는 실제 거리. 손잡이 · 손은 화면 바로 아래, 바구니 앞만 보임). 예전 설명: 앞을 보고 걷거나 서 있을 때의 카트 거리. 손잡이와 카트 속 상추가 화면 아래에 실제로 보이게 함 (12/4). 프레임의 "cart_fwd"로 바꿀 수 있음
PHONE_LOCAL = (-0.05, 0.7, 0.70)  # 카트 원점에서 본 폰
BASKET_LOCAL = (0.0, 0.5, 0.62)   # 카트 원점에서 본 바구니 안 가운데


def _root():
    return os.path.abspath(os.path.join(os.path.dirname(bpy.data.filepath), "..", "..", ".."))


def _cart_xf(frame, start_frame):
    """카트 원점 위치와 회전(라디안)을 돌려준다. 숨길 때는 None."""
    c = frame.get("cart", "front")
    if c == "none":
        return None
    if isinstance(c, dict):
        return Vector((c["pos"][0], c["pos"][1], 0)), math.radians(c.get("rot", 0))
    src = start_frame if c == "front_start" else frame
    p = Vector(src["pos"]); t = src["target"]
    if isinstance(t, str):            # 폰·카트를 보는 프레임은 정면(+y 또는 직전 진행 방향)을 본다고 본다
        heading = src.get("heading", 0.0)
    else:
        d = Vector(t) - p; heading = math.atan2(-d.x, d.y)
    rot = heading
    fwd = src.get("cart_fwd", CART_OFFSET[1] if (isinstance(t, str) or src.get("chest")) else CART_FWD_WALK)   # 카트를 내려다보거나 폰·물건을 가슴 높이에서 볼 때는 손잡이 바로 뒤에 선 거리
    right = src.get("cart_right", 0.0 if t == "cart" else CART_OFFSET[0])   # 카트 안을 내려다볼 때는 카트를 몸 정면에 둔다: 옆으로 비켜 있으면 시선이 틀어져 손잡이와 테두리가 기울어 보임 (12/7)
    off = Vector((right * math.cos(rot) - fwd * math.sin(rot), right * math.sin(rot) + fwd * math.cos(rot), 0))
    return Vector((p.x, p.y, 0)) + off, rot


def _local(pos, rot, loc):
    return Vector((pos.x + loc[0] * math.cos(rot) - loc[1] * math.sin(rot), pos.y + loc[0] * math.sin(rot) + loc[1] * math.cos(rot), loc[2]))


def _held(cam, items):
    """손에 든 소품을 카메라 기준 위치에 놓는다 (Tools/blender_held_props.py로 만든 HELD 컬렉션)."""
    from mathutils import Matrix, Euler
    hc = bpy.data.collections.get("HELD")
    if not hc:
        return
    for o in hc.objects:
        o.hide_render = True
    bpy.context.view_layer.update()
    for it in items:
        r = bpy.data.objects.get("HELD_" + it["prop"])
        if not r:
            continue
        x, y, d = it["xyz"]; rot = [math.radians(v) for v in it.get("rot", [0, 0, 0])]
        r.matrix_world = cam.matrix_world @ Matrix.Translation((x, y, -d)) @ Euler(rot, "XYZ").to_matrix().to_4x4()
        for o in [r] + list(r.children_recursive):
            o.hide_render = False


_SHOWN = []


def _state(state, show):
    """식사 전(pre)·후(post) 물건 묶음을 켜고 끄고, 이 컷에서만 보일 물건(show)을 켠다."""
    pre = bpy.data.collections.get("STATE_pre"); post = bpy.data.collections.get("STATE_post")
    if pre: pre.hide_render = (state == "post")
    if post: post.hide_render = (state != "post")
    for n in list(_SHOWN):
        o = bpy.data.objects.get(n)
        if o: o.hide_render = True
        _SHOWN.remove(n)
    for o in bpy.data.objects:      # 이름이 show의 어느 값으로 시작하면 켠다
        if show and o.name.startswith(tuple(show)):
            o.hide_render = False; _SHOWN.append(o.name)


def _clay():
    """회색 렌더용 재질 (A 방식의 이미지 생성 입력). 빛은 장면 조명 그대로."""
    m = bpy.data.materials.get("CLAY_grey") or bpy.data.materials.new("CLAY_grey")
    m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    o = nt.nodes.new("ShaderNodeOutputMaterial"); d = nt.nodes.new("ShaderNodeBsdfDiffuse")
    # 회색 0.55에 물체 색(object.color, 기본 흰색)을 곱한다: 카트만 물체 색을 어둡게 해서 밝은 바닥 위에서도 철사가 읽히게 함 (12/7)
    info = nt.nodes.new("ShaderNodeObjectInfo"); mul = nt.nodes.new("ShaderNodeMixRGB"); mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1.0
    mul.inputs[1].default_value = (0.55, 0.55, 0.55, 1); nt.links.new(info.outputs["Color"], mul.inputs[2])
    nt.links.new(mul.outputs[0], d.inputs["Color"]); nt.links.new(d.outputs[0], o.inputs["Surface"])
    return m


CART_GREY = 0.22   # 회색 렌더에서 카트 철사 · 테두리의 밝기 (다른 물체는 1)


def _cart_tint(v):
    cart = bpy.data.objects.get("PROP_cart")
    for ob in ([cart] + list(cart.children_recursive) if cart else []):
        if not ob.name.startswith(("PROP_phone_glow", "PROP_cartvar", "PROP_cartgood")):
            ob.color = (v, v, v, 1)


def render_cuts(ids=None, pct=19, samples=8, out=None, grey=False):
    """out: 저장 폴더 (기본 Art/Renders/conti). grey=True면 회색 재질로 덮어 렌더하고 끝나면 반드시 되돌림 (파일에 남지 않게)."""
    vl = bpy.context.view_layer
    keep_ovr = vl.material_override
    if grey:
        vl.material_override = _clay(); _cart_tint(CART_GREY)
    try:
        return _render_cuts(ids, pct, samples, out, grey)
    finally:
        if grey: _cart_tint(1.0)
        vl.material_override = keep_ovr if not grey else None


def _white(path):
    """저장된 렌더에서 거의 흰색인 화소의 비율."""
    import numpy as np
    im = bpy.data.images.load(path, check_existing=False); im.colorspace_settings.name = "Non-Color"
    a = np.empty(len(im.pixels), dtype=np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im)
    return float((a.reshape(-1, 4)[:, :3].min(axis=1) >= 0.98).mean())


def _render_cuts(ids, pct, samples, out, grey=False):
    s = bpy.context.scene
    root = _root()
    data = json.load(open(os.path.join(root, "Art", "Blender", "layout", f"{s.name}_cuts.json"), encoding="utf-8"))
    out = out or os.path.join(root, "Art", "Renders", "conti"); os.makedirs(out, exist_ok=True)
    cart = bpy.data.objects.get("PROP_cart")
    cart_home = (cart.location.copy(), cart.rotation_euler.copy()) if cart else None
    keep = (s.camera, s.render.resolution_percentage, s.eevee.taa_render_samples, s.render.filepath)
    s.render.resolution_percentage = pct; s.eevee.taa_render_samples = samples
    col = bpy.data.collections.get("CAM") or s.collection
    done = []
    for cut in data["cuts"]:
        if ids and cut["id"] not in ids:
            continue
        _state(cut.get("state", "pre"), cut.get("show", []))
        for which in ("start", "end"):
            fr = cut[which]
            name = f"CAM_{cut['id']}_{which}"
            cam = bpy.data.objects.get(name)
            if cam is None:
                cd = bpy.data.cameras.new(name); cd.sensor_width = 36
                cam = bpy.data.objects.new(name, cd); col.objects.link(cam)
            cam.data.lens = fr.get("lens", cut["lens"])   # 프레임에 lens가 있으면 그 프레임만 다른 렌즈 (앞 컷의 끝 그림을 그대로 이어받을 때)
            cam.location = Vector(fr["pos"])
            xf = _cart_xf(fr, cut["start"])
            if cart:
                hide = xf is None
                for o in [cart] + list(cart.children_recursive):
                    if not o.name.startswith(("PROP_phone_glow", "PROP_cartvar")):
                        o.hide_render = hide
                if xf:
                    cart.location = (xf[0].x, xf[0].y, cart_home[0].z); cart.rotation_euler = (0, 0, xf[1])
            t = fr["target"]
            if isinstance(t, str):
                base = xf if xf else (Vector((fr["pos"][0], fr["pos"][1], 0)), 0.0)
                t = _local(base[0], base[1], PHONE_LOCAL if t == "phone" else BASKET_LOCAL)
            items = list(fr.get("held", []))
            ch = fr.get("chest")
            if ch:
                # 가슴 높이에 들고 고개를 숙여 보는 자세. 앞으로 fwd, 눈에서 drop 아래, 옆으로 side (m)
                # 눈에서의 거리: 폰을 읽을 때 약 26cm, 물건을 살펴볼 때 약 33cm (앞으로 fwd, 아래로 drop)
                near = ch.get("near", any(str(it["prop"]).startswith("phone_") for it in ch["items"]))
                post = {("stand", True): (0.21, 0.15), ("sit", True): (0.21, 0.14), ("car", True): (0.20, 0.15),
                        ("stand", False): (0.27, 0.19), ("sit", False): (0.26, 0.18), ("car", False): (0.26, 0.18)}[(ch.get("posture", "stand"), bool(near))]
                post = (ch.get("fwd", post[0]), ch.get("drop", post[1]))   # 큰 물건은 더 멀리 들고 봄
                d = Vector(t) - cam.location; d.z = 0
                d = d.normalized() if d.length > 1e-6 else Vector((0, 1, 0))
                right = Vector((d.y, -d.x, 0))
                center = cam.location + d * post[0] - Vector((0, 0, post[1]))
                look = center + right * ch.get("look_side", 0.0) + Vector((0, 0, ch.get("look_up", 0.03)))   # 고개는 덜 숙이고 눈이 더 내려봄 → 물건은 화면 아래쪽
                if ch.get("look", True):
                    t = look
                cam.rotation_euler = (Vector(t) - cam.location).to_track_quat("-Z", "Y").to_euler()
                bpy.context.view_layer.update()
                inv = cam.matrix_world.inverted()
                for it in ch["items"]:
                    w = center + right * it.get("side", 0.0) + Vector((0, 0, it.get("up", 0.0)))
                    pc = inv @ w
                    items.append({"prop": it["prop"], "xyz": [pc.x, pc.y, -pc.z], "rot": it.get("rot", [-8, 0, 0])})
            else:
                cam.rotation_euler = (Vector(t) - cam.location).to_track_quat("-Z", "Y").to_euler()
            cam["note"] = cut.get("note", "")
            _held(cam, items)
            hidden = [o for o in bpy.data.objects if fr.get("hide") and o.name.startswith(tuple(fr["hide"])) and not o.hide_render]
            for o in hidden: o.hide_render = True
            shown_fr = [o for o in bpy.data.objects if fr.get("show") and o.name.startswith(tuple(fr["show"])) and o.hide_render]   # 이 프레임에서만 보일 물건
            for o in shown_fr: o.hide_render = False
            mv = fr.get("move")   # 이 프레임에서만 물체 묶음을 옮김 (차 세트를 캠핑장 입구에 세울 때). {"prefix": [...], "by": [x, y, z], "near": [x, y, 반경]}
            moved = []
            if mv:
                nr = mv.get("near")
                for o in bpy.data.objects:
                    if o.parent is None and (o.name.startswith(tuple(mv["prefix"])) or (nr and o.type == "LIGHT" and (Vector((o.location.x - nr[0], o.location.y - nr[1])).length <= nr[2]))):
                        moved.append((o, o.location.copy())); o.location = o.location + Vector(mv["by"])
                bpy.context.view_layer.update()
            _clk = bpy.data.objects.get("SET_clock_num") if fr.get("clock") else None   # 매장 시계 숫자를 이 프레임에서만 바꿈
            _clk_old = _clk.data.body if _clk else None
            if _clk: _clk.data.body = fr["clock"]
            s.camera = cam
            s.render.filepath = os.path.join(out, f"{cut['id']}_{which}.png")
            bpy.ops.render.render(write_still=True)
            if grey:   # 회색 렌더가 하얗게 날아가면(화면의 10% 넘게) 이 프레임만 노출을 낮춰 다시 렌더: 선이 안 보이면 그림 도구가 형태를 지어냄 (12/7)
                exp0 = s.view_settings.exposure
                for _ in range(4):
                    if _white(s.render.filepath) <= 0.10: break
                    s.view_settings.exposure -= 0.6
                    bpy.ops.render.render(write_still=True)
                s.view_settings.exposure = exp0
            for o in hidden: o.hide_render = False
            for o in shown_fr: o.hide_render = True
            for o, loc in moved: o.location = loc
            if _clk: _clk.data.body = _clk_old
        done.append(cut["id"])
    if cart:
        for o in [cart] + list(cart.children_recursive):
            if not o.name.startswith(("PROP_phone_glow", "PROP_cartvar")):
                o.hide_render = False
        cart.location, cart.rotation_euler = cart_home
    _state("pre", [])
    _held(None, [])
    s.camera, s.render.resolution_percentage, s.eevee.taa_render_samples, s.render.filepath = keep
    return done


def render_cuts_async(ids=None, pct=19, samples=8, done_name="_RENDER_DONE", out=None, grey=False):
    """MCP 호출이 막히지 않게 타이머로 한 컷씩 렌더한다. 끝나면 Art/Renders/conti/_RENDER_DONE 파일이 생긴다."""
    s = bpy.context.scene
    root = _root()
    data = json.load(open(os.path.join(root, "Art", "Blender", "layout", f"{s.name}_cuts.json"), encoding="utf-8"))
    todo = [c["id"] for c in data["cuts"] if not ids or c["id"] in ids]
    flag = os.path.join(root, "Art", "Renders", "conti", done_name)
    if os.path.exists(flag):
        os.remove(flag)
    state = {"i": 0}

    def tick():
        if state["i"] >= len(todo):
            bpy.context.view_layer.material_override = None   # 회색 덮개가 파일에 저장되지 않게
            bpy.ops.wm.save_mainfile()
            open(flag, "w").write(f"{s.name} {len(todo)}")
            return None
        render_cuts(ids=[todo[state["i"]]], pct=pct, samples=samples, out=out, grey=grey)
        state["i"] += 1
        return 0.05
    bpy.app.timers.register(tick, first_interval=0.2)
    return len(todo)
