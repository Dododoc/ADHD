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
  cart   "front"(이 프레임의 시선 방향 앞) / "front_start"(시작 프레임 때 자리 그대로) / "none"(숨김) / {"pos":[x,y],"rot":도}
"""
import bpy, json, math, os
from mathutils import Vector

CART_OFFSET = (0.12, 0.8)        # 카메라에서 본 카트 원점 (오른쪽, 앞)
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
    off = Vector((CART_OFFSET[0] * math.cos(rot) - CART_OFFSET[1] * math.sin(rot), CART_OFFSET[0] * math.sin(rot) + CART_OFFSET[1] * math.cos(rot), 0))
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
    d.inputs["Color"].default_value = (0.55, 0.55, 0.55, 1); nt.links.new(d.outputs[0], o.inputs["Surface"])
    return m


def render_cuts(ids=None, pct=19, samples=8, out=None, grey=False):
    """out: 저장 폴더 (기본 Art/Renders/conti). grey=True면 회색 재질로 덮어 렌더하고 끝나면 반드시 되돌림 (파일에 남지 않게)."""
    vl = bpy.context.view_layer
    keep_ovr = vl.material_override
    if grey:
        vl.material_override = _clay()
    try:
        return _render_cuts(ids, pct, samples, out)
    finally:
        vl.material_override = keep_ovr if not grey else None


def _render_cuts(ids, pct, samples, out):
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
            cam.data.lens = cut["lens"]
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
            s.camera = cam
            s.render.filepath = os.path.join(out, f"{cut['id']}_{which}.png")
            bpy.ops.render.render(write_still=True)
            for o in hidden: o.hide_render = False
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
