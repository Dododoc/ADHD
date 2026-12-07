"""색 맞추기 3단계 (12/7): <장면>_palette.json의 색을 렌더 직전에 재질에 덮어씌운다. 블렌더 파일은 저장하지 않는다.
프리비즈 · 최종 렌더 스크립트가 exec로 불러 apply_palette()를 부른다.

- 툰 재질: 밝은 단의 색 = 표의 색, 중간 · 어두운 단은 그 색을 남색 검정 쪽으로 35% · 72% 섞은 색 (blender_toon_lib.toon과 같은 규칙)
- 바탕색만 있는 재질(Principled / Diffuse): 바탕색
- 발광 재질: 세기 1 이하(포장 · 하늘 같은 평면 색)만 바꾸고, 전등 · 불처럼 밝게 빛나는 것은 그대로
- 표에서 "use": false인 재질(고유색 · 자리 어긋남, Tools/palette_from_keyframes.py의 judge)은 그대로
"""
import bpy, json, os

_INK = (0.0033, 0.0040, 0.0070)


def _hex_lin(h):
    h = h.lstrip("#"); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [(v / 12.92) if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4 for v in c]


def _mix(a, t):
    return tuple(a[i] * (1 - t) + _INK[i] * t for i in range(3)) + (1.0,)


def apply_palette(path=None, only=None):
    s = bpy.context.scene
    path = path or os.path.abspath(os.path.join(os.path.dirname(bpy.data.filepath), "..", "layout", f"{s.name}_palette.json"))
    if not os.path.exists(path):
        print("PALETTE_MISSING", path); return 0
    pal = json.load(open(path, encoding="utf-8"))
    n = 0
    for name, v in pal.items():
        m = bpy.data.materials.get(name)
        if not m or not m.use_nodes or (only and name not in only) or not v.get("use", True):
            continue
        lit = _hex_lin(v["lit"]); nodes = m.node_tree.nodes
        ramp = next((x for x in nodes if x.type == "VALTORGB"), None)
        if m.get("toon") and ramp and len(ramp.color_ramp.elements) >= 3:
            el = ramp.color_ramp.elements
            el[0].color = _mix(lit, 0.72); el[1].color = _mix(lit, 0.35); el[-1].color = tuple(lit) + (1.0,)
            m.diffuse_color = tuple(lit) + (1.0,); n += 1; continue
        bsdf = next((x for x in nodes if x.type in ("BSDF_PRINCIPLED", "BSDF_DIFFUSE") and not x.inputs[0].is_linked), None)
        if bsdf:
            bsdf.inputs[0].default_value = tuple(lit) + (1.0,); m.diffuse_color = tuple(lit) + (1.0,); n += 1; continue
        em = next((x for x in nodes if x.type == "EMISSION" and not x.inputs["Color"].is_linked), None)
        if em and em.inputs["Strength"].default_value <= 1.0:
            em.inputs["Color"].default_value = tuple(lit) + (1.0,); n += 1
    print("PALETTE_APPLIED", s.name, n, "view", s.view_settings.view_transform, flush=True)
    return n
