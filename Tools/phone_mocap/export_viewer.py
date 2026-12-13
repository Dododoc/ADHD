"""폰 촬영 화면에 띄울 3D 장면 내보내기 (12/11). 폰 크롬(three.js)이 이 장면을 직접 그리고, 폰 방향으로 카메라를 돌린다.

  blender -b Art/Blender/previz/mart_previz.blend --python Tools/phone_mocap/export_viewer.py

결과: Art/Mocap/viewer/static.glb (매장 · 사람, 카트 빼고), cart.glb (카트, 원점 기준), tracks.json (shots.json 컷마다 12fps 카메라 · 카트 자리)
좌표는 Blender 그대로(z 위) 적고, 바꾸는 것은 index.html이 한다. 파일은 저장하지 않는다.
"""
import bpy, json, os
from mathutils import Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(ROOT, "Art", "Mocap", "viewer"); os.makedirs(OUT, exist_ok=True)
s = bpy.context.scene
cuts = {c["cut"]: c for c in json.load(open(os.path.join(ROOT, "Art", "Blender", "previz", "mart_previz_cuts.json"), encoding="utf-8"))}
shots = json.load(open(os.path.join(HERE, "shots.json"), encoding="utf-8"))
cam = s.camera
cart = bpy.data.objects.get("PROP_cart")
cart_fam = set([cart] + list(cart.children_recursive)) if cart else set()

# 1) 컷마다 카메라 · 카트 자리 (12fps). 키프레임 곡선을 직접 읽음 (frame_set은 장면 전체를 계산해 82컷에 30분 넘게 걸림)
from bpy_extras import anim_utils
from mathutils import Euler, Quaternion, Vector

def curves(o):
    ad = o.animation_data if o else None
    if not ad or not ad.action or o.parent is not None or o.constraints:
        return None
    cb = anim_utils.action_get_channelbag_for_slot(ad.action, ad.action_slot)
    fc = {}
    for c in (cb.fcurves if cb else []):
        fc[(c.data_path, c.array_index)] = c
    return fc

def pose(o, fc, f):
    if fc is None:
        s.frame_set(f); m = o.matrix_world; return m.translation.copy(), m.to_quaternion()
    loc = Vector([fc[("location", i)].evaluate(f) if ("location", i) in fc else o.location[i] for i in range(3)])
    if o.rotation_mode == "QUATERNION":
        q = Quaternion([fc[("rotation_quaternion", i)].evaluate(f) if ("rotation_quaternion", i) in fc else o.rotation_quaternion[i] for i in range(4)]).normalized()
    else:
        q = Euler([fc[("rotation_euler", i)].evaluate(f) if ("rotation_euler", i) in fc else o.rotation_euler[i] for i in range(3)], o.rotation_mode).to_quaternion()
    return loc, q

cam_fc, cart_fc = curves(cam), curves(cart)
print("CURVES cam", cam_fc is not None, "cart", cart_fc is not None, flush=True)
tracks = {}
for sh in shots:
    c = cuts.get(sh["cut"])
    if not c: continue
    fr = []
    for f in range(c["frame"], c["frame"] + c["frames"], 2):
        p, q = pose(cam, cam_fc, f)
        row = {"t": round((f - c["frame"]) / 24, 4), "p": [round(v, 4) for v in p], "q": [round(v, 5) for v in (q.w, q.x, q.y, q.z)]}
        if cart:
            cp, cq = pose(cart, cart_fc, f)
            row["cp"] = [round(v, 4) for v in cp]; row["cq"] = [round(v, 5) for v in (cq.w, cq.x, cq.y, cq.z)]
        fr.append(row)
    tracks[sh["cut"]] = {"sec": c["frames"] / 24, "frames": fr}
    print("TRACK", sh["cut"], len(fr), flush=True)
json.dump(tracks, open(os.path.join(OUT, "tracks.json"), "w", encoding="utf-8"))

# 2) 장면: 첫 컷의 처음 프레임 모습으로
first = cuts[shots[0]["cut"]]; s.frame_set(first["frame"])
def visible(o):
    return o.type == "MESH" and not o.hide_render and o.visible_get() and not o.name.startswith(("HELD_", "FP_"))

# 툰 재질(Shader to RGB → 램프 → 발광)은 glTF로 안 읽혀 색이 빠지고 흰 발광만 남음 (12/11 폰에서 새하얗게 보임)
# → 내보내기 동안만 재질을 '뷰포트 색(diffuse_color) 하나짜리 기본 재질'로 바꿈. 파일은 저장하지 않음
for m in bpy.data.materials:
    if not m.use_nodes or not m.node_tree: continue
    nt = m.node_tree; col = tuple(m.diffuse_color)
    nt.nodes.clear()
    bs = nt.nodes.new("ShaderNodeBsdfPrincipled"); outn = nt.nodes.new("ShaderNodeOutputMaterial")
    bs.inputs[0].default_value = col
    for i in bs.inputs:
        if i.name == "Roughness": i.default_value = 0.9
    nt.links.new(bs.outputs[0], outn.inputs[0])
print("MATS flattened", flush=True)

bpy.ops.object.select_all(action="DESELECT")
for o in s.objects:
    if visible(o) and o not in cart_fam:
        o.select_set(True)
kw = dict(export_format="GLB", use_selection=True, export_apply=True, export_animations=False, export_skins=False,
          export_morph=False, export_cameras=False, export_lights=False, export_yup=True)
bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, "static.glb"), **kw)
print("STATIC", round(os.path.getsize(os.path.join(OUT, "static.glb")) / 1e6, 1), "MB", flush=True)

if cart:
    keep = cart.matrix_world.copy(); cart.matrix_world = Matrix.Identity(4); bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    for o in cart_fam:
        if o.type == "MESH" and not o.hide_render and not o.name.startswith("PROP_cartvar"):
            o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, "cart.glb"), **kw)
    cart.matrix_world = keep
    print("CART", round(os.path.getsize(os.path.join(OUT, "cart.glb")) / 1e6, 2), "MB", flush=True)
print("VIEWER_DONE", OUT, flush=True)
