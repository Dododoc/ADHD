"""손에 드는 두 번째 고양이 캔(HELD_can2) (12/9, M6-2에서 캔 두 개를 양손에 집음).
HELD_can과 자식(HELD_can_pkg)을 같은 메시 · 재질로 복제한다. 이미 있으면 아무것도 하지 않는다. 재질은 건드리지 않는다.

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_held_can2.py
"""
import bpy


def main():
    if bpy.data.objects.get("HELD_can2"):
        print("HELD_CAN2 already"); return
    src = bpy.data.objects["HELD_can"]
    r = src.copy(); r.name = "HELD_can2"
    for c in src.users_collection: c.objects.link(r)
    for ch in src.children:
        k = ch.copy(); k.name = ch.name.replace("HELD_can", "HELD_can2", 1)
        for c in ch.users_collection: c.objects.link(k)
        k.parent = r; k.matrix_parent_inverse = ch.matrix_parent_inverse.copy()
    bpy.ops.wm.save_mainfile()
    print("HELD_CAN2 saved", [o.name for o in r.children])


main()
