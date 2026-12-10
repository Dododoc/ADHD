"""카트 속 고양이 캔맥주 두 캔 (12/9, 사용자 메모 K0m-1: 맥주를 담지 않았는데 마지막 카트에 맥주가 있음).
M6-2에서 냉장고의 캔(PROP_can_cat*)을 두 개 집고 K0m-1에서 카트에 넣는다. 넣은 캔과 똑같이 보이도록
냉장고 캔과 같은 메시(PKG_can) · 재질로 PROP_cartvar_cancat0 · 1을 만들어 카트(PROP_cart) 자식으로 둔다.
자리는 예전 맥주 칸(PROP_cartvar_beer0 · 1, 상자 조각)의 가운데. 숨겨 두고 컷의 show가 켠다. 이미 있으면 자리만 다시 잡는다.

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_cart_cans.py
"""
import bpy, math
from mathutils import Vector, Matrix


def _center(o):
    bb = [o.matrix_world @ Vector(c) for c in o.bound_box]
    return sum(bb, Vector()) / 8


def main():
    # 숨긴 물체 · 컬렉션은 평가되지 않아 월드 행렬이 낡은 값으로 남음 → 잠시 켜고 갱신한 뒤 계산 (12/9: 처음 만들 때 캔이 매장 원점에 놓였음)
    objs = [o for o in bpy.data.objects if o.name.startswith("PROP_cartvar")]
    hv = {o.name: o.hide_viewport for o in objs}
    for o in objs: o.hide_viewport = False
    bpy.context.view_layer.update()
    cart = bpy.data.objects["PROP_cart"]; src = bpy.data.objects["PROP_can_cat004"]
    old = [bpy.data.objects.get(f"PROP_cartvar_cancat{i}") for i in range(2)]
    off = _center(src) - src.matrix_world.translation          # 캔 원점 → 가운데
    for i, (ref, rz, dz) in enumerate((("PROP_cartvar_beer0_c", 0.0, 0.0), ("PROP_cartvar_beer1_c", 25.0, 0.0))):
        o = old[i]
        if o is None:
            o = bpy.data.objects.new(f"PROP_cartvar_cancat{i}", src.data)
            for c in bpy.data.objects[ref].users_collection: c.objects.link(o)
            hv[o.name] = True
        tgt = _center(bpy.data.objects[ref]) + Vector((0, 0, dz))
        mw = Matrix.Translation(tgt - off) @ Matrix.Rotation(math.radians(rz), 4, "Z") @ src.matrix_world.to_3x3().to_4x4()
        o.parent = cart; o.matrix_parent_inverse.identity(); o.matrix_basis = cart.matrix_world.inverted() @ mw
        o.hide_render = True
    bpy.context.view_layer.update()
    for i in range(2):
        o = bpy.data.objects[f"PROP_cartvar_cancat{i}"]; print("CAN", o.name, tuple(round(x, 3) for x in o.matrix_world.translation))
    for o in bpy.data.objects:
        if o.name in hv: o.hide_viewport = hv[o.name]
    bpy.ops.wm.save_mainfile()
    print("CART_CANS saved")


main()
