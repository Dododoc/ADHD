"""MA-6 · MA-6r의 폰 화면(HELD_phone_cat)을 사진첩 → 단톡방으로 바꾼다 (12/9, 사용자 결정 MA-6r 메모).
주차장 고양이는 보기만 하고 찍지 않았으므로, 친구가 단톡방에 올린 다른 고양이 사진을 본다.
화면: 위 대화방 이름 줄 · 친구 프로필 + 말풍선 · 고양이 사진 말풍선(가운데 큰 것) · 아래 말풍선 · 입력창. 읽히는 글자는 없다 (막대만).
재질은 있는 것(HELD_*)을 그대로 쓰고 폰 몸체 · 화면 바탕은 건드리지 않는다. 화면 조각(u*)만 지우고 다시 만든다.

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_phone_cat_chat.py
"""
import bpy, os

exec(open(os.path.join(os.path.dirname(bpy.data.filepath), "..", "..", "..", "Tools", "blender_toon_lib.py"), encoding="utf-8").read())

M = {k: bpy.data.materials["HELD_" + k] for k in ("ink", "screen", "warm", "grey", "dark", "warml")}
# (x, y, 폭, 높이, 재질): 화면 가운데 기준, 화면 크기 0.067 x 0.143
ITEMS = [
    (0, 0.062, 0.062, 0.009, "ink"),          # 대화방 이름 줄
    (-0.026, 0.044, 0.009, 0.009, "grey"),    # 친구 프로필
    (-0.006, 0.044, 0.026, 0.008, "grey"),    # 친구 말풍선
    (-0.002, 0.007, 0.046, 0.054, "warml"),   # 고양이 사진 (친구가 올린 것)
    (-0.002, -0.004, 0.022, 0.022, "dark"),   # 고양이 몸
    (-0.002, 0.015, 0.018, 0.015, "dark"),    # 머리
    (-0.008, 0.0245, 0.005, 0.006, "dark"),   # 귀
    (0.004, 0.0245, 0.005, 0.006, "dark"),
    (-0.006, 0.016, 0.003, 0.003, "warm"),    # 눈
    (0.002, 0.016, 0.003, 0.003, "warm"),
    (0.013, -0.006, 0.004, 0.02, "dark"),     # 꼬리
    (-0.008, -0.031, 0.034, 0.008, "grey"),   # 다른 친구 말풍선
    (0.016, -0.045, 0.026, 0.008, "warm"),    # 내 말풍선 (아까 보낸 것)
    (0, -0.063, 0.062, 0.009, "dark"),        # 입력창
]


def main():
    r = bpy.data.objects["HELD_phone_cat"]
    old = [o for o in r.children if o.name.startswith("HELD_phone_cat_u")]
    for o in old:
        bpy.data.objects.remove(o, do_unlink=True)
    for i, (x, y, w, h, m) in enumerate(ITEMS):
        z = 0.0074 if 4 <= i <= 10 else 0.0065   # 고양이는 사진 위에 (같은 높이면 겹쳐 흐릿하게 보임)
        o = box(f"HELD_phone_cat_u{i}", (x, y, z), (w, h, 0.001), M[m], "HELD")
        o.parent = r; o.visible_shadow = False; o.hide_render = True
    bpy.ops.wm.save_mainfile()
    print("PHONE_CAT_CHAT", len(old), "->", len(ITEMS))


main()
