"""컷별 시작·끝 카메라를 좌표 파일에서 읽어 Blender에 놓고 구도 화면을 렌더한다.

BlenderMCP에서: exec(open('Tools/blender_cut_frames.py').read()) 뒤에
  render_cuts()                 # 열린 장면의 모든 컷
  render_cuts(ids=['M1-1'])     # 일부만
입력: Art/Blender/layout/{장면}_cuts.json   출력: Art/Renders/conti/{컷ID}_{start|end}.png (약 486x274)

프레임 값:
  pos    카메라 위치 [x, y, z]
  target 바라보는 점 [x, y, z] 또는 "phone"(카트 속 폰) / "cart"(카트 안 가운데)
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


def render_cuts(ids=None, pct=19, samples=8):
    s = bpy.context.scene
    root = _root()
    data = json.load(open(os.path.join(root, "Art", "Blender", "layout", f"{s.name}_cuts.json"), encoding="utf-8"))
    out = os.path.join(root, "Art", "Renders", "conti"); os.makedirs(out, exist_ok=True)
    cart = bpy.data.objects.get("PROP_cart")
    cart_home = (cart.location.copy(), cart.rotation_euler.copy()) if cart else None
    keep = (s.camera, s.render.resolution_percentage, s.eevee.taa_render_samples, s.render.filepath)
    s.render.resolution_percentage = pct; s.eevee.taa_render_samples = samples
    col = bpy.data.collections.get("CAM") or s.collection
    done = []
    for cut in data["cuts"]:
        if ids and cut["id"] not in ids:
            continue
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
                    if not o.name.startswith("PROP_phone_glow"):
                        o.hide_render = hide
                if xf:
                    cart.location = (xf[0].x, xf[0].y, cart_home[0].z); cart.rotation_euler = (0, 0, xf[1])
            t = fr["target"]
            if isinstance(t, str):
                base = xf if xf else (Vector((fr["pos"][0], fr["pos"][1], 0)), 0.0)
                t = _local(base[0], base[1], PHONE_LOCAL if t == "phone" else BASKET_LOCAL)
            cam.rotation_euler = (Vector(t) - cam.location).to_track_quat("-Z", "Y").to_euler()
            cam["note"] = cut.get("note", "")
            s.camera = cam
            s.render.filepath = os.path.join(out, f"{cut['id']}_{which}.png")
            bpy.ops.render.render(write_still=True)
        done.append(cut["id"])
    if cart:
        for o in [cart] + list(cart.children_recursive):
            if not o.name.startswith("PROP_phone_glow"):
                o.hide_render = False
        cart.location, cart.rotation_euler = cart_home
    s.camera, s.render.resolution_percentage, s.eevee.taa_render_samples, s.render.filepath = keep
    return done
