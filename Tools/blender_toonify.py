"""가져온 모델(실제 형태)을 우리 2D 스타일로 바꾼다: 원래 색을 읽어 팔레트의 평면 3단 색으로 칠함.

BlenderMCP에서 exec(open(이 파일).read()) 뒤
  place(root_name, new_name, loc, rot_z_deg, size, collection, color=None, night=False)
    root_name : import_asset이 만든 맨 위 물체 이름 (예: "Sketchfab_model")
    size      : 가장 긴 변의 길이 (m)
    color     : 직접 정할 색(HEX). 없으면 원래 재질의 색(텍스처는 평균색)을 쓰고 우리 팔레트 쪽으로 채도를 낮춤
    night     : 캠핑장 밤 조명용 3단 경계
결과: 하나로 합친 메쉬, 매끄러운 면, 바닥에 놓임. 출처는 Docs/CREDITS.md에 직접 적는다.
"""
import bpy, colorsys, math
from mathutils import Vector

exec(open(__import__("os").path.join(__import__("os").path.dirname(bpy.data.filepath), "..", "..", "..", "Tools", "blender_toon_lib.py"), encoding="utf-8").read())


def _avg_image(img, step=97):
    px = img.pixels[:]
    n = len(px) // 4
    if n == 0:
        return None
    r = g = b = 0.0; k = 0
    for i in range(0, n, max(1, n // 4000)):
        r += px[i * 4]; g += px[i * 4 + 1]; b += px[i * 4 + 2]; k += 1
    return (r / k, g / k, b / k)


def _mat_color(m):
    if not m or not m.use_nodes:
        return tuple(m.diffuse_color[:3]) if m else (0.5, 0.5, 0.5)
    p = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
    if p is None:
        return tuple(m.diffuse_color[:3])
    inp = p.inputs["Base Color"]
    if inp.is_linked:
        src = inp.links[0].from_node
        while src and src.type != "TEX_IMAGE" and src.inputs and any(i.is_linked for i in src.inputs):
            src = next(i for i in src.inputs if i.is_linked).links[0].from_node
        if src and src.type == "TEX_IMAGE" and src.image:
            c = _avg_image(src.image)
            if c:
                return c
    return tuple(inp.default_value[:3])


def _to_hex(lin):
    def s(v):
        v = max(0.0, min(1.0, v))
        return v * 12.92 if v <= 0.0031308 else 1.055 * v ** (1 / 2.4) - 0.055
    return "#%02X%02X%02X" % tuple(int(round(s(v) * 255)) for v in lin)


def _soften(hexc, sat=0.55, val_min=0.18):
    r, g, b = (int(hexc[i:i + 2], 16) / 255 for i in (1, 3, 5))
    h, s, v = colorsys.rgb_to_hsv(r, g, b)
    r, g, b = colorsys.hsv_to_rgb(h, s * sat, max(v, val_min))
    return "#%02X%02X%02X" % (int(r * 255), int(g * 255), int(b * 255))


def place(root_name, new_name, loc, rot_z_deg, size, collection, color=None, night=False):
    root = bpy.data.objects[root_name]
    objs = [o for o in [root] + list(root.children_recursive) if o.type == "MESH"]
    # 재질별 색을 정한 뒤 새 툰 재질로
    cache = {}
    for o in objs:
        for sl in o.material_slots:
            m = sl.material
            if m is None or m.name in cache:
                continue
            hexc = color or _soften(_to_hex(_mat_color(m)))
            d = dict(t_dark=0.02, t_lit=0.16) if night else {}
            cache[m.name] = toon(f"TOON_{new_name}_{len(cache)}", hexc, **d)
        for sl in o.material_slots:
            if sl.material:
                sl.material = cache[sl.material.name]
        if not o.material_slots:
            o.data.materials.append(toon(f"TOON_{new_name}_x", color or "#8C918C"))
    # 하나로 합치기
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.hide_set(False); o.hide_viewport = False; o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    for o in objs:
        mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
    if len(objs) > 1:
        bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.rotation_mode = "XYZ"
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    for p in ob.data.polygons:
        p.use_smooth = True
    for o in list(bpy.data.objects):     # 빈 부모 정리
        if o.type == "EMPTY" and (o == root or o.name.startswith(root_name)) and not o.children:
            bpy.data.objects.remove(o, do_unlink=True)
    if root_name in bpy.data.objects and bpy.data.objects[root_name].type == "EMPTY":
        bpy.data.objects.remove(bpy.data.objects[root_name], do_unlink=True)
    # 크기, 바닥, 위치
    bb = [Vector(c) for c in ob.bound_box]
    dims = Vector((max(v.x for v in bb) - min(v.x for v in bb), max(v.y for v in bb) - min(v.y for v in bb), max(v.z for v in bb) - min(v.z for v in bb)))
    k = size / max(dims)
    ob.scale = (k, k, k); bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    bb = [Vector(c) for c in ob.bound_box]
    cx = (max(v.x for v in bb) + min(v.x for v in bb)) / 2; cy = (max(v.y for v in bb) + min(v.y for v in bb)) / 2; z0 = min(v.z for v in bb)
    ob.data.transform(__import__("mathutils").Matrix.Translation((-cx, -cy, -z0)))
    ob.name = new_name; ob.data.name = new_name
    for c in list(ob.users_collection):
        c.objects.unlink(ob)
    coll(collection).objects.link(ob)
    ob.rotation_mode = "XYZ"; ob.location = loc; ob.rotation_euler = (0, 0, math.radians(rot_z_deg))
    return ob


def held_from(model_name, held_name, face_axis=(1, 0, 0), scale=1.0):
    """가져온 모델로 손에 든 소품(HELD_*)을 만든다. face_axis = 모델에서 얼굴(앞)이 향하는 축.
    손에 든 소품의 규칙: 로컬 +z가 카메라 쪽, 로컬 +y가 화면 위쪽."""
    from mathutils import Matrix
    src = bpy.data.objects[model_name]
    r = bpy.data.objects.get("HELD_" + held_name)
    if r is None:
        r = bpy.data.objects.new("HELD_" + held_name, None); coll("HELD").objects.link(r)
    for c in list(r.children):
        bpy.data.objects.remove(c, do_unlink=True)
    f = Vector(face_axis).normalized(); up = Vector((0, 0, 1)); side = up.cross(f)
    R = Matrix(((side.x, side.y, side.z), (up.x, up.y, up.z), (f.x, f.y, f.z)))   # 모델 → 손 좌표
    o = bpy.data.objects.new(f"HELD_{held_name}_model", src.data); coll("HELD").objects.link(o)
    h = src.dimensions.z
    o.matrix_parent_inverse = Matrix.Identity(4)
    o.parent = r; o.matrix_basis = (R.to_4x4() @ Matrix.Translation((0, 0, -h / 2))) @ Matrix.Scale(scale, 4)
    o.visible_shadow = False; o.hide_render = True; r.hide_render = True
    return r
