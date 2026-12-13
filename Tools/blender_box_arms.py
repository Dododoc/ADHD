"""네모 팔 (12/11 시험): 1인칭 팔 · 손을 상자로 바꾼 렌더용 파일을 만든다.

손가락 모양을 영상 모델이 그대로 베끼는 문제 때문에, 손을 단순한 상자(소매 = 회색 상자, 손 = 살색 납작 상자)로 주고
손 모양은 Higgsfield 참조 모드의 손 시트 · 문장으로 그리게 하는 시험. 팔의 움직임(IK)은 그대로 쓴다.

  blender -b Art/Handoff/mart_render_1211/mart_previz_render.blend --python Tools/blender_box_arms.py -- <저장할 .blend> [--still 프레임 ...]
--still: 저장한 뒤 그 프레임들을 640x360 그림으로 (<저장 폴더>/still_<프레임>.png)
"""
import bpy, bmesh, os, sys

a = sys.argv[sys.argv.index("--") + 1:]
out = os.path.abspath(a[0])
stills = [int(x) for x in a[a.index("--still") + 1:]] if "--still" in a else []

rig = bpy.data.objects["FP_rig"]
for nm in ("FP_skin", "FP_sleeve"):
    o = bpy.data.objects.get(nm)
    if o: o.hide_render = True; o.hide_viewport = True
skin = bpy.data.materials.get("TOON_FP_skin"); sleeve = bpy.data.materials.get("TOON_FP_sleeve")
col = rig.users_collection[0]
B = rig.data.bones


def box(name, bone, y0, y1, w, t, mat):
    """뼈(bone)의 꼬리를 원점으로, 뼈 방향(y) y0..y1, 너비 w(z), 두께 t(x)인 상자를 뼈에 붙임 (뼈대 좌표 단위)"""
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    r = bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= t; v.co.z *= w; v.co.y = y0 + (v.co.y + 0.5) * (y1 - y0)
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); col.objects.link(ob)
    ob.parent = rig; ob.parent_type = "BONE"; ob.parent_bone = bone
    ob.matrix_parent_inverse.identity()
    me.materials.append(mat); ob.visible_shadow = False
    return ob


for s in ("L", "R"):
    la = B[f"lowerarm01.{s}"].length + B[f"lowerarm02.{s}"].length
    ua = B[f"upperarm01.{s}"].length + B[f"upperarm02.{s}"].length
    wl = B[f"wrist.{s}"].length
    box(f"FPBOX_upper_{s}", f"upperarm02.{s}", -ua, 0.0, 0.11, 0.11, sleeve)
    box(f"FPBOX_fore_{s}", f"lowerarm02.{s}", -la, 0.0, 0.095, 0.085, sleeve)
    box(f"FPBOX_hand_{s}", f"wrist.{s}", -wl, -wl + 0.13, 0.08, 0.035, skin)   # 손바닥 + 손가락을 한 판으로 (18cm는 폰 뒤로 너무 크게 삐져나옴 → 13cm)

bpy.ops.wm.save_as_mainfile(filepath=out, compress=True, copy=True)
print("BOX_SAVED", out, flush=True)

s = bpy.context.scene
if stills:
    s.render.resolution_percentage = 50; s.eevee.taa_render_samples = 8
    for f in stills:
        s.frame_set(f); s.render.filepath = os.path.join(os.path.dirname(out), f"still_{f}.png")
        bpy.ops.render.render(write_still=True)
    print("BOX_STILLS", len(stills), flush=True)
