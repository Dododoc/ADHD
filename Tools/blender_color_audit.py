"""색 점검 (12/7): 렌더에 보이는 물체 중 '기본 색'인 것을 찾는다. 파일은 바꾸지 않는다.

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_color_audit.py

기본 색으로 보는 것
- 재질이 없음 (블렌더 기본 회색)
- 재질 이름이 Material / Material.001 같은 기본 이름이고 툰 재질이 아님
- 툰 · 발광 재질이 아닌데 바탕색이 기본값(0.8 회색) 또는 흰색 그대로
- 그림 파일(무늬 · 사진)을 쓰는 재질 (단색 규칙과 다름)
결과: Art/Blender/layout/{장면}_color_audit.json
"""
import bpy, json, os


def kind(m):
    if m is None:
        return "no_material"
    nt = m.node_tree if m.use_nodes else None
    types = [n.type for n in nt.nodes] if nt else []
    if "TEX_IMAGE" in types:
        return "image_texture"
    if m.get("toon"):
        return "ok_toon"
    if "EMISSION" in types and "BSDF_PRINCIPLED" not in types:
        return "ok_emit"
    col = None
    for n in (nt.nodes if nt else []):
        if n.type in ("BSDF_PRINCIPLED", "BSDF_DIFFUSE") and not n.inputs[0].is_linked:
            col = tuple(round(v, 3) for v in n.inputs[0].default_value[:3]); break
    if col is None and not nt:
        col = tuple(round(v, 3) for v in m.diffuse_color[:3])
    if m.name.split(".")[0] in ("Material", "Material_default"):
        return "default_name"
    if col in ((0.8, 0.8, 0.8), (1.0, 1.0, 1.0)):
        return "default_colour"
    return "ok_other"


s = bpy.context.scene
res = {}
for o in s.objects:
    if o.type not in ("MESH", "CURVE", "FONT", "SURFACE", "META") or o.hide_render:
        continue
    slots = [sl.material for sl in o.material_slots] or [None]
    for m in slots:
        k = kind(m)
        if not k.startswith("ok"):
            res.setdefault(k, {}).setdefault(m.name if m else "(none)", []).append(o.name)
out = os.path.join(os.path.dirname(bpy.data.filepath), "..", "layout", f"{s.name}_color_audit.json")
json.dump(res, open(out, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("AUDIT", s.name, {k: (len(v), sum(len(x) for x in v.values())) for k, v in res.items()})
