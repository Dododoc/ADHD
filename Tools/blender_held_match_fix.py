"""손에 든 물건(HELD_*)을 진열품 · 카트 속 물건과 같은 모델 · 크기로 맞춤 (12/8 밤, 사용자: 고기를 집어 들 때 모양이 바뀜, 라면을 내려놓을 때 모양이 달라짐).
물체의 크기 · 메시 연결만 바꾸고 재질은 건드리지 않는다. 레이아웃 파일을 저장한다.

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_held_match_fix.py

  고기 두 팩: 진열품(PROP_showpkg_*)이 1.35배 → 손에 든 것 · 카트 속 것도 1.35배
  고양이 인형: 손에 든 것이 0.72배 → 진열품과 같은 1배
  블록 상자: 손에 든 것이 다른 모델(PKG_toybox) → 진열품(PROP_toy_box_2)과 같은 메시
집거나 넣는 순간의 자리 · 방향은 Tools/blender_previz.py(_held_pose)가 진열품 · 카트 속 물체에 맞춘다.
"""
import bpy

SHELF_MEAT = bpy.data.objects["PROP_showpkg_5"].matrix_world.to_scale().x


def main():
    out = []
    for n in ("HELD_meat_a_pkg", "HELD_meat_b_pkg", "PROP_cartvar_meat", "PROP_cartvar_xmeat"):
        o = bpy.data.objects[n]; o.scale = (SHELF_MEAT,) * 3; out.append((n, SHELF_MEAT))
    cd = bpy.data.objects["HELD_catdoll_model"]; shelf = bpy.data.objects["PROP_toy_cat"]
    cd.scale = (shelf.matrix_world.to_scale().x,) * 3; out.append(("HELD_catdoll_model", cd.scale.x))
    tb = bpy.data.objects["HELD_toybox_pkg"]; box = bpy.data.objects["PROP_toy_box_2"]
    if tb.data is not box.data:
        tb.data = box.data; out.append(("HELD_toybox_pkg", box.data.name))
    print("HELD_MATCH", out)
    bpy.ops.wm.save_mainfile()
    print("HELD_MATCH saved")


main()
