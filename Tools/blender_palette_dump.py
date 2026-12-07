"""재질의 지금 색(툰: 밝은 단, 그 밖: 바탕색 · 발광색)을 Art/Blender/layout/<장면>_material_colors.json에 적는다. 파일은 바꾸지 않는다.
  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_palette_dump.py"""
import bpy, json, os
def hx(c):
    f = lambda v: max(0, min(255, round(((v * 12.92) if v <= 0.0031308 else (1.055 * v ** (1 / 2.4) - 0.055)) * 255)))
    return "#%02X%02X%02X" % (f(c[0]), f(c[1]), f(c[2]))
out = {}
for m in bpy.data.materials:
    if not m.use_nodes: out[m.name] = hx(m.diffuse_color); continue
    ns = m.node_tree.nodes
    ramp = next((x for x in ns if x.type == "VALTORGB"), None)
    if m.get("toon") and ramp: out[m.name] = hx(ramp.color_ramp.elements[-1].color); continue
    b = next((x for x in ns if x.type in ("BSDF_PRINCIPLED", "BSDF_DIFFUSE") and not x.inputs[0].is_linked), None)
    if b: out[m.name] = hx(b.inputs[0].default_value); continue
    e = next((x for x in ns if x.type == "EMISSION" and not x.inputs["Color"].is_linked), None)
    if e: out[m.name] = hx(e.inputs["Color"].default_value)
s = bpy.context.scene
json.dump(out, open(os.path.join(os.path.dirname(bpy.data.filepath), "..", "layout", f"{s.name}_material_colors.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=0)
print("DUMP", s.name, len(out))
