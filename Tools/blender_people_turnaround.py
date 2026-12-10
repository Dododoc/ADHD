"""반복 인물의 앞 · 옆 · 뒤 렌더 (12/9, ChatGPT 인물 시트 카드의 첨부 그림).

실행: blender -b Art/Blender/{mart|camp}/{장소}_layout_v02.blend --python Tools/blender_people_turnaround.py -- CHR_friend CHR_staff_butcher ...
결과: Art/Concept/characters/blender/<이름>.png (한 장에 앞 · 3/4 · 옆 · 뒤 네 칸, 회색 배경)
저장하지 않는다 (다른 물체를 렌더에서만 숨기고 끝냄).
12/9: 장면 속 자세(숙임 · 손 뻗음)가 시트에 그대로 나와 이상해 보여서, 어른은 같은 옷 · 색으로 '선 자세' 복사본을 멀리 만들어 찍는다
(Tools/blender_people_rebuild.py). 아이(키 1.3m 미만, 나이 값을 모름)는 장면 그대로. --asis를 주면 모두 장면 그대로.
"""
import bpy, os, sys, re, math
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ASIS = "--asis" in argv; argv = [a for a in argv if not a.startswith("--")]
_rb_ns = {"__name__": "people_rebuild"}
exec(open(os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.dirname(bpy.data.filepath)))), "Tools", "blender_people_rebuild.py"), encoding="utf-8").read(), _rb_ns)
s = bpy.context.scene
root = os.path.dirname(os.path.dirname(os.path.dirname(os.path.dirname(bpy.data.filepath))))
out = os.path.join(root, "Art", "Concept", "characters", "blender"); os.makedirs(out, exist_ok=True)
PARTS = re.compile(r"_(skin|hair|top|shoes|pants|body|eyes?|brows?|lashes|teeth|tongue)(_.*)?$")

s.render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE_NEXT"
try: s.eevee.taa_render_samples = 16
except Exception: pass
s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = 512, 768, 100
s.render.film_transparent = False
s.view_settings.view_transform = "Standard"
w = bpy.data.worlds.new("TA_world"); w.use_nodes = True
bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND"); bg.inputs[0].default_value = (0.42, 0.42, 0.44, 1); bg.inputs[1].default_value = 1.0
s.world = w
for o in bpy.data.objects:
    if o.type == "LIGHT": o.hide_render = True
ld = bpy.data.lights.new("TA_key", "SUN"); ld.energy = 3.0
lk = bpy.data.objects.new("TA_key", ld); s.collection.objects.link(lk); lk.rotation_euler = (math.radians(50), 0, math.radians(30))
cd = bpy.data.cameras.new("TA_cam"); cd.lens = 50
cam = bpy.data.objects.new("TA_cam", cd); s.collection.objects.link(cam); s.camera = cam

for g0 in argv:
    g = g0
    if not ASIS and bpy.data.objects.get(g0) and bpy.data.objects[g0].scale[0] * 1.75 >= 1.3:
        _rb_ns["rebuild"](g0, pose="stand", new_name="TA_" + g0, at=(500.0, 500.0)); g = "TA_" + g0
        if any(c.name.endswith("_top_apron") for c in bpy.data.objects[g0].children):   # 12/10 직원 유니폼도 같이 (Tools/blender_staff_uniform.py)
            _un = {"__name__": "staff_uniform"}
            exec(open(os.path.join(root, "Tools", "blender_staff_uniform.py"), encoding="utf-8").read(), _un); _un["add_uniform"](g)
        bpy.context.view_layer.update()   # 새 물체의 matrix_world가 갱신돼야 카메라가 그쪽을 봄
    obs = [o for o in bpy.data.objects if o.type in ("MESH", "CURVE") and (o.name.startswith(g + "_") or o.name == g) and PARTS.search(o.name[len(g):] or "_x")]
    obs = [o for o in bpy.data.objects if o.type == "MESH" and o.name.startswith(g)] if not obs else obs
    if not obs: print("TA_MISS", g, flush=True); continue
    keep = set(obs) | {cam, lk}
    hidden = []
    for o in bpy.data.objects:
        if o not in keep and o.type in ("MESH", "CURVE", "FONT") and not o.hide_render:
            o.hide_render = True; hidden.append(o)
    for o in obs: o.hide_render = False
    pts = [o.matrix_world @ Vector(b) for o in obs for b in o.bound_box]
    c = Vector((sum(p.x for p in pts) / len(pts), sum(p.y for p in pts) / len(pts), 0)); z1 = max(p.z for p in pts); z0 = min(p.z for p in pts)
    r = bpy.data.objects.get(g) or obs[0].parent or obs[0]
    fwd = r.matrix_world.to_3x3() @ Vector((0, -1, 0)); fwd.z = 0; fwd = fwd.normalized() if fwd.length > 1e-6 else Vector((0, -1, 0))
    h = z1 - z0; dist = h * 2.0 + 0.6
    tiles = []
    for k, ang in enumerate((0, 45, 90, 180)):
        d = fwd.copy(); d.rotate(__import__("mathutils").Matrix.Rotation(math.radians(ang), 3, "Z"))
        cam.location = c + d * dist + Vector((0, 0, z0 + h * 0.55))
        cam.rotation_euler = ((c + Vector((0, 0, z0 + h * 0.5))) - cam.location).to_track_quat("-Z", "Y").to_euler()
        f = os.path.join(out, f"_{g0}_{k}.png"); s.render.filepath = f
        bpy.ops.render.render(write_still=True); tiles.append(f)
    for o in hidden: o.hide_render = False
    try:
        from PIL import Image   # Blender 파이썬에 없으면 네 칸 파일(_이름_0~3.png)을 남김 → 밖에서 합침
        ims = [Image.open(f) for f in tiles]; sheet = Image.new("RGB", (512 * 4, 768), (107, 107, 112))
        for i, im in enumerate(ims): sheet.paste(im.convert("RGB"), (i * 512, 0))
        sheet.save(os.path.join(out, f"{g0}.png"))
        for f in tiles: os.remove(f)
    except Exception as e:
        print("TA_PIL", e, flush=True)
    print("TA_DONE", g0, round(h, 2), flush=True)
