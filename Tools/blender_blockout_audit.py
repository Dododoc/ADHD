"""밋밋한 블록아웃 물체 찾기 (12/8). 모든 컷의 시작 · 가운데 · 끝 화면에서 단순한 물체(꼭짓점 MAX_VERTS개 이하)가
화면을 얼마나 차지하는지 잰다. 밋밋한 면은 AI 스타일 단계에서 컷마다 다르게 채워질 수 있어 디테일을 넣어야 한다.
파일은 저장하지 않는다 (물체 색과 재질 덮개를 잠시 바꿈).

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_blockout_audit.py
결과: Art/Blender/layout/<장면>_blockout_audit.json  {물체: {"verts", "mat", "max_pct", "worst": "컷 start|mid|end", "cuts": [...]}}
      Art/Renders/blockout/<장면>/<컷>_<때>.png (물체 번호 그림, 표시용)
"""
import bpy, json, os
import numpy as np

exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "blender_previz.py"), encoding="utf-8").read().split("def main():")[0])

STEP = 2
MAX_VERTS = 24      # 상자 · 판 하나 정도
MIN_PCT = 1.0       # 화면의 1% 넘게 보이면 기록


def _lin(v):
    return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4


def setup():
    s = bpy.context.scene
    m = bpy.data.materials.new("AUDIT_objid"); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); em = nt.nodes.new("ShaderNodeEmission"); info = nt.nodes.new("ShaderNodeObjectInfo")
    nt.links.new(info.outputs["Color"], em.inputs["Color"]); nt.links.new(em.outputs[0], out.inputs["Surface"])
    bpy.context.view_layer.material_override = m
    names = {}
    objs = [o for o in bpy.data.objects if o.type in ("MESH", "CURVE", "FONT", "SURFACE", "META")]
    for i, o in enumerate(sorted(objs, key=lambda o: o.name), 1):
        r, g = (i % 128) * STEP, (i // 128) * STEP
        o.color = (_lin(r / 255), _lin(g / 255), 0.0, 1.0)
        names[(r // STEP) + (g // STEP) * 1000] = o.name
    if s.world:
        s.world.use_nodes = True
        for n in s.world.node_tree.nodes:
            if n.type == "BACKGROUND": n.inputs["Strength"].default_value = 0.0
    vs = s.view_settings; vs.view_transform = "Standard"; vs.look = "None"; vs.exposure = 0; vs.gamma = 1
    s.render.filter_size = 0.0; s.eevee.taa_render_samples = 1; s.render.dither_intensity = 0
    s.render.use_freestyle = False; s.render.use_compositing = False; s.render.resolution_percentage = 25
    s.render.image_settings.file_format = "PNG"; s.render.image_settings.color_mode = "RGB"; s.render.image_settings.color_depth = "8"
    return names


def main():
    s = bpy.context.scene; root = _root()
    cuts = json.load(open(os.path.join(root, "Art", "Blender", "layout", f"{s.name}_cuts.json"), encoding="utf-8"))["cuts"]
    names = setup()
    out = os.path.join(root, "Art", "Renders", "blockout", s.name); os.makedirs(out, exist_ok=True)
    stage = Stage(s)
    res = {}
    for cut in cuts:
        _state(cut.get("state", "pre"), cut.get("show", []))
        A, B = resolve(cut, "start"), resolve(cut, "end")
        sec = 4.0
        for when, t in (("start", 0.0), ("mid", sec / 2), ("end", sec)):
            stage.put(mix(A, B, t, sec, 0.0))
            p = os.path.join(out, f"{cut['id']}_{when}.png"); s.render.filepath = p
            bpy.ops.render.render(write_still=True)
            im = bpy.data.images.load(p, check_existing=False); im.colorspace_settings.name = "Non-Color"
            a = np.empty(len(im.pixels), np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im)
            a = np.round(a.reshape(-1, 4)[:, :2] * 255 / STEP).astype(np.int32)
            code = a[:, 0] + a[:, 1] * 1000
            u, c = np.unique(code, return_counts=True)
            for k, n in zip(u, c):
                name = names.get(int(k)); pct = 100.0 * n / len(code)
                if not name or pct < MIN_PCT: continue
                o = bpy.data.objects[name]
                nv = len(o.data.vertices) if o.type == "MESH" else 999
                if nv > MAX_VERTS: continue
                r = res.setdefault(name, {"verts": nv, "mat": o.active_material.name if o.active_material else None, "max_pct": 0, "worst": "", "cuts": []})
                if cut["id"] not in r["cuts"]: r["cuts"].append(cut["id"])
                if pct > r["max_pct"]: r["max_pct"] = round(pct, 1); r["worst"] = f"{cut['id']} {when}"
        print("AUDIT_CUT", cut["id"], flush=True)
    res = dict(sorted(res.items(), key=lambda kv: -kv[1]["max_pct"]))
    json.dump({"ids": {str(k): v for k, v in names.items()}, "objects": res}, open(os.path.join(root, "Art", "Blender", "layout", f"{s.name}_blockout_audit.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("AUDIT_DONE", s.name, len(res), flush=True)


main()
