"""마트 색감 바꾸기 (12/10, 사용자 그림 Art/Concept/mart_tone/mart_tone_1210.jpg: 밝은 형광등 마트).
1) 천장 · 정육 윗벽 · 진열대 받침 · 계산대 몸통은 램프 · 전선 · 차양과 같은 짙은 재질을 써서 따로 밝힐 수 없었음 → 전용 재질(SPLIT)을 만들어 붙임 (레이아웃에 저장)
2) Tools/mart_tone_1210.json의 색을 Art/Blender/layout/mart_palette.json에 덮어씀 (src = tone_1210). 상품 색은 그대로
   주의: palette_from_keyframes.py를 다시 돌리면 덮어쓴 색이 사라지므로, 돌린 뒤 이 스크립트를 다시 실행

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_mart_tone.py -- --save
  (--save 없이: 레이아웃은 저장하지 않고 팔레트 파일도 안 바꿈. 시험용 함수 ceiling_material()만 씀)
"""
import bpy, json, os, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))


# 짙은 재질(TOON_ink · TOON_dark)을 램프 · 전선 · 차양 줄무늬와 같이 쓰던 큰 면: 전용 재질로 떼어 밝힘
SPLIT = {"TOON_ceiling": ("TOON_ink", ("SET_ceiling",)),
         "TOON_butcher_upper": ("TOON_ink", ("SET_butcher_header", "SET_butcher_post_")),
         "TOON_case_base": ("TOON_dark", ("SET_butcher_base", "SET_co_1_body", "SET_co_2_body", "SET_co_3_body", "SET_co_4_body"))}


def ceiling_material():
    n = 0
    for new, (src, pres) in SPLIT.items():
        m = bpy.data.materials.get(new)
        if not m:
            m = bpy.data.materials[src].copy(); m.name = new
        for o in bpy.data.objects:
            if o.type == "MESH" and o.name.startswith(pres):
                o.data.materials.clear(); o.data.materials.append(m); n += 1
    return n


def palette():
    tone = {k: v for k, v in json.load(open(os.path.join(ROOT, "Tools", "mart_tone_1210.json"), encoding="utf-8")).items() if not k.startswith("_")}
    p = os.path.join(ROOT, "Art", "Blender", "layout", "mart_palette.json")
    d = json.load(open(p, encoding="utf-8"))
    for k, v in tone.items():
        e = d.setdefault(k, {}); e["lit"] = v; e["src"] = "tone_1210"
    json.dump(d, open(p, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    return len(tone)


if __name__ == "__main__" and "--save" in sys.argv:
    ceiling_material()
    bpy.ops.wm.save_mainfile()
    b1 = bpy.data.filepath + "1"
    if os.path.exists(b1): os.remove(b1)
    print("TONE_SAVED", palette(), flush=True)
