"""장난감 섬 블록 상자 위 가격 카드 (12/9, 사용자 메모 M5-1: 가격표가 나와 있어야 비싸다는 생각이 들지 않을까).
M5-1 끝(장난감 섬 앞, 생각을 고르는 자리)에서 보이도록 가운데 선반 앞 가장자리, 집어 드는 블록 상자(PROP_toy_box_2) 바로 위에
흰 카드 + 주황 띠 가격 카드를 건다. 숫자는 넣지 않는다 (읽히는 글자 금지, Unity가 숫자를 얹음).
재질은 있는 것(PKG_label · TOON_fridge_tag)을 쓴다. 이미 있으면 아무것도 하지 않는다.

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_toy_pricepop.py
"""
import bpy, os

exec(open(os.path.join(os.path.dirname(bpy.data.filepath), "..", "..", "..", "Tools", "blender_toon_lib.py"), encoding="utf-8").read())


def main():
    if bpy.data.objects.get("PROP_toy_pricepop"):
        print("PRICEPOP already"); return
    white, orange = bpy.data.materials["PKG_label"], bpy.data.materials["TOON_fridge_tag"]
    box("PROP_toy_pricepop", (3.51, 12.205, 0.9), (0.30, 0.004, 0.17), white, "PROP")
    box("PROP_toy_pricepop_band", (3.51, 12.201, 0.845), (0.30, 0.002, 0.05), orange, "PROP")
    bpy.ops.wm.save_mainfile()
    print("PRICEPOP saved")


main()
