"""색 맞추기 1단계 (12/7): 확정된 그림(키 프레임 manifest)과 같은 카메라로 '재질 번호 그림'을 렌더한다.
화소 색 = 그 자리에 보이는 재질의 번호. 2단계(Tools/palette_from_keyframes.py)가 확정된 그림의 같은 화소 색을 재질별로 모은다.
파일은 저장하지 않는다 (재질을 잠시 바꾸므로 절대 저장 금지).

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_palette_ids.py
결과: Art/Renders/palette/<장면>/<컷>_<start|end>.png, Art/Renders/palette/<장면>/ids.json
"""
import bpy, json, os, sys

exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "blender_previz.py"), encoding="utf-8").read().split("def main():")[0])

STEP = 2   # 번호 칸 간격 (반올림 오차 흡수)


def _lin(v):
    return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4


def id_materials():
    names = {}
    for i, m in enumerate(sorted(bpy.data.materials, key=lambda m: m.name), 1):
        if m.is_grease_pencil:
            continue
        r, g = (i % 128) * STEP, (i // 128) * STEP
        m.use_nodes = True
        nt = m.node_tree; nt.nodes.clear()
        out = nt.nodes.new("ShaderNodeOutputMaterial"); em = nt.nodes.new("ShaderNodeEmission")
        em.inputs["Color"].default_value = (_lin(r / 255), _lin(g / 255), 0.0, 1.0); em.inputs["Strength"].default_value = 1.0
        nt.links.new(em.outputs[0], out.inputs["Surface"])
        try:
            m.surface_render_method = "DITHERED"   # 반투명 재질도 번호가 섞이지 않게
        except Exception:
            pass
        names[f"{r},{g}"] = m.name
    return names


def main():
    s = bpy.context.scene
    root = _root()
    man = json.load(open(os.path.join(root, "Art", "Renders", "keyframes", "manifest.json"), encoding="utf-8"))["frames"]
    cuts = {c["id"]: c for c in json.load(open(os.path.join(root, "Art", "Blender", "layout", f"{s.name}_cuts.json"), encoding="utf-8"))["cuts"]}
    out = os.path.join(root, "Art", "Renders", "palette", s.name); os.makedirs(out, exist_ok=True)
    names = id_materials()
    json.dump(names, open(os.path.join(out, "ids.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=0)
    if s.world:
        s.world.use_nodes = True
        for n in s.world.node_tree.nodes:
            if n.type == "BACKGROUND": n.inputs["Strength"].default_value = 0.0
    vs = s.view_settings; vs.view_transform = "Standard"; vs.look = "None"; vs.exposure = 0; vs.gamma = 1
    s.render.filter_size = 0.0; s.eevee.taa_render_samples = 1; s.render.dither_intensity = 0
    s.render.use_freestyle = False; s.render.use_compositing = False
    s.render.resolution_percentage = 25
    s.render.image_settings.file_format = "PNG"; s.render.image_settings.color_mode = "RGB"; s.render.image_settings.color_depth = "8"
    stage = Stage(s)
    n = 0
    for f in man:
        if f["scene"] != s.name or f["cut"] not in cuts:
            continue
        cut = cuts[f["cut"]]
        _state(cut.get("state", "pre"), cut.get("show", []))
        st = resolve(cut, f["which"])
        stage.put(st)
        s.render.filepath = os.path.join(out, f"{f['cut']}_{f['which']}.png")
        bpy.ops.render.render(write_still=True); n += 1
        print("ID", f["no"], f["cut"], f["which"], flush=True)
    print("IDS_DONE", s.name, n, flush=True)


main()
