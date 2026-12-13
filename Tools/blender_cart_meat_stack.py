"""카트 속 고기 네 팩을 두 더미로 눕혀 쌓기 (12/11).

M1-3w에서 네 팩이 비스듬히 서서 서로 뚫고 있었음 (xmeat · cartvar2_xmeat 16×12cm 겹침).
삼겹살 두 팩(cartvar_meat · cartvar2_meat)은 왼쪽 앞에, 목살 두 팩(cartvar_xmeat · cartvar2_xmeat)은 가운데에 길게 눕혀 둘째 팩을 위에 얹는다.
카트(PROP_cart) 로컬 좌표 기준. 빈 곳: 물티슈 · 호일(x 0~0.22, y 0.12~0.32), 컵 · 접시(y 0.7~), 쌈(x -0.17~0.07, y 0.56~).
넣는 동작(blender_previz.py)은 카트 속 물체의 지금 자리를 읽어 끝 자리를 맞추므로 따로 고칠 것 없음.

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_cart_meat_stack.py -- save
"""
import bpy, math, sys
from mathutils import Matrix, Vector

FLOOR = 0.49
# 이름: (가운데 x, y, 아래 z 위 띄움, z 회전 도, 살짝 기울기 도)
PLACE = {
    # PROP_cartvar_meat는 그대로 (blender_friend_rigged.py가 정한 자리 · K2f 친구가 떨어뜨린 고기가 그 자리에 맞춰 끝남).
    # 그 팩 위 z 0.571까지 → 둘째 삼겹살은 그 위에 얹음
    "PROP_cartvar2_meat":  (-0.123, 0.43, 0.075, 9.0, -3.0),
    "PROP_cartvar_xmeat":  (0.125, 0.47, 0.000, 90.0, 2.0),
    "PROP_cartvar2_xmeat": (0.120, 0.48, 0.062, 102.0, -2.0),
}


def mesh_box(o):
    vs = [v.co for v in o.data.vertices]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    return mn, mx


def restore_meat1():
    """12/11 첫 시도에서 옮겼던 PROP_cartvar_meat를 friend_rigged 자리로 되돌림 (카트 로컬 loc · rot, 부모 역행렬 단위)"""
    o = bpy.data.objects["PROP_cartvar_meat"]
    o.matrix_parent_inverse = Matrix(); o.rotation_mode = "XYZ"
    o.location = (-0.12310052, 0.42763677, 0.52946961); o.rotation_euler = (0.13962632, 0.0, 0.0)


def place():
    restore_meat1()
    for n, (x, y, lift, rz, tilt) in PLACE.items():
        o = bpy.data.objects[n]
        mn, mx = mesh_box(o)
        c = (mn + mx) / 2; half_z = (mx.z - mn.z) / 2
        # 팩의 가장 얇은 축이 z라고 봄 (눕힌 팩): 메시 가운데를 원점으로 옮긴 뒤 돌리고 자리로
        rot = Matrix.Rotation(math.radians(rz), 4, "Z") @ Matrix.Rotation(math.radians(tilt), 4, "X")
        want = Matrix.Translation((x, y, FLOOR + lift + half_z)) @ rot @ Matrix.Translation(-c)
        o.matrix_basis = o.matrix_parent_inverse.inverted() @ want
        print("MEAT", n, "center", (round(x, 3), round(y, 3), round(FLOOR + lift + half_z, 3)), "size", tuple(round(v, 3) for v in (mx - mn)), flush=True)


if __name__ == "__main__":
    place()
    if "save" in sys.argv:
        bpy.ops.wm.save_mainfile(); print("MEAT_SAVED", flush=True)
