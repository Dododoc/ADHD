"""카트에 처음부터 담겨 있는 물건 (12/9, 사용자 승인).

왜: 결과 하나만 보고 친구 전화가 오면 "이거밖에 안 골랐는데 벌써?"가 됨. 첫 마트 장면(S0-1)부터 카트에 몇 가지가 이미 있으면
'들어온 지 좀 됐다'가 읽힌다 (차 안 O-4 → 통로 S0-1 사이의 장면 전환 동안 장을 봄). 메모(쌈 · 고기 · 음료)에 없는 캠핑 소모품만 넣는다.
음료는 넣지 않는다: M1 일기('고기만 고르다 음료를 빼먹었다')와 M6(음료를 집음)의 분기가 깨짐. 과자 · 마시멜로 · 맥주 · 라면도 분기 물건이라 뺌.
처음부터 계속 있는 물건이라 12/4 '카트에는 집은 것만'(집는 장면 없이 갑자기 생기지 않게)과 부딪히지 않는다.

자리 (카트 기준, 쌈 · 고기 · 라면 · 맥주 · 음료 자리와 겹치지 않게): 오른쪽 앞 바닥 = 종이접시 + 그 위 종이컵 줄,
손잡이 쪽 오른쪽 = 물티슈 + 그 앞 쿠킹 호일. 글자 없음. 12/9: 처음 자리는 철망이 아래로 좁아지는 것을 몰라 3~5cm 튀어나왔음.
캠핑 식탁에는 이미 같은 종이컵 3개 · 접시 더미 · 마트 봉지가 있어 따로 놓지 않음 (식탁 빈자리는 엎어 둔 폰 · 엔딩의 라면 · 캔 자리).

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_cart_prefill.py   (저장함. 다시 돌리면 지우고 새로 만듦)
"""
import bpy, bmesh, math, os
from mathutils import Matrix, Vector

_ROOT = os.path.abspath(os.path.join(os.path.dirname(bpy.data.filepath), "..", "..", ".."))
exec(open(os.path.join(_ROOT, "Tools", "blender_toon_lib.py"), encoding="utf-8").read())

PRE = "PROP_cartpre_"


def _box(name, size, loc, mat, rz=0.0):
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
    bm.to_mesh(me); bm.free()
    me.materials.append(mat)
    o = bpy.data.objects.new(name, me); return _place(o, loc, rz)


def _cyl(name, r, h, loc, mat, rot=(0, 0, 0), seg=16):
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=h)
    bm.to_mesh(me); bm.free()
    me.materials.append(mat)
    o = bpy.data.objects.new(name, me); o.rotation_euler = rot
    return _place(o, loc, rot[2])


def _place(o, loc, rz):
    cart = bpy.data.objects["PROP_cart"]
    coll("PROP").objects.link(o)
    o.parent = cart; o.matrix_parent_inverse = Matrix.Identity(4)
    o.location = loc
    if not any(o.rotation_euler): o.rotation_euler = (0, 0, rz)
    for p in o.data.polygons: p.use_smooth = False
    return o


def build():
    for o in list(bpy.data.objects):
        if o.name.startswith(PRE): bpy.data.objects.remove(o, do_unlink=True)
    white = toon("TOON_pre_cup", "#E9E4DA"); sleeve = toon("TOON_pre_sleeve", "#C9CED3")
    plate = toon("TOON_pre_plate", "#EFEAE0"); wipe = toon("TOON_pre_wipe", "#7FB7AE"); wipe_lid = toon("TOON_pre_wipelid", "#E9E4DA")
    foil = toon("TOON_pre_foil", "#5B7FB0"); foil_end = toon("TOON_pre_foilend", "#C9CED3")
    made = []
    # 철망 바구니 안쪽 (12/9 잼): 밑면 z 0.49에서 x ±0.235 · y 0.108~0.887, 위(z 0.98)로 갈수록 x ±0.28 · y 0~0.95. Tools/blender_cart_inside.py로 검사
    # 종이접시 묶음: 오른쪽 앞 바닥 (쌈 봉지 오른쪽)
    made.append(_cyl(PRE + "plates", 0.085, 0.04, (0.148, 0.79, 0.51), plate, seg=24))
    # 종이컵 줄: 접시 위에 앞뒤로 눕힘 (비닐 포장)
    made.append(_cyl(PRE + "cups", 0.045, 0.15, (0.155, 0.79, 0.577), white, rot=(math.radians(90), 0, 0)))
    made.append(_cyl(PRE + "cups_sleeve", 0.047, 0.11, (0.155, 0.79, 0.577), sleeve, rot=(math.radians(90), 0, 0)))
    # 물티슈: 손잡이 쪽 오른쪽 바닥
    made.append(_box(PRE + "wipes", (0.19, 0.12, 0.06), (0.12, 0.185, 0.52), wipe, rz=math.radians(4)))
    made.append(_box(PRE + "wipes_lid", (0.07, 0.045, 0.012), (0.12, 0.185, 0.556), wipe_lid, rz=math.radians(4)))
    # 쿠킹 호일: 물티슈 앞에 좌우로 눕힘 (음료 · 라면 자리 y 0.36~ 앞까지)
    made.append(_box(PRE + "foil", (0.21, 0.06, 0.06), (0.115, 0.29, 0.52), foil))
    made.append(_box(PRE + "foil_end", (0.02, 0.062, 0.062), (0.225, 0.29, 0.52), foil_end))
    print("PREFILL", [o.name for o in made], flush=True)
    return made


if __name__ == "__main__":
    build()
    bpy.ops.wm.save_mainfile()
    print("PREFILL_SAVED", bpy.data.filepath)
