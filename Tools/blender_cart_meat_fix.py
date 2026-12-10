"""카트 속 고기 팩 자리 고치기 (12/9, 사용자 메모 M1-3w '고기가 튀어나와 있어'): 넉넉히 네 팩 중 PROP_cartvar2_meat가
카트 바구니 왼쪽 벽(x -0.28) 밖으로 17cm 나가 있었음 → 바구니 안 손잡이 쪽으로. 레이아웃을 저장한다.
  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_cart_meat_fix.py
"""
import bpy, os, math
from mathutils import Vector, Euler, Matrix
co = bpy.data.objects["PROP_cart"]
o = bpy.data.objects["PROP_cartvar2_meat"]
rel = Matrix.Translation((-0.13, 0.25, 0.62)) @ Euler((math.radians(55), 0, math.radians(8))).to_matrix().to_4x4()
o.matrix_parent_inverse = o.matrix_parent_inverse  # 그대로
o.matrix_basis = o.matrix_parent_inverse.inverted() @ rel
bpy.context.view_layer.update()
cs = [(o.matrix_parent_inverse @ o.matrix_basis) @ Vector(c) for c in o.bound_box]
print("MEATFIX", [round(min(c[i] for c in cs), 3) for i in range(3)], [round(max(c[i] for c in cs), 3) for i in range(3)])
bpy.ops.wm.save_mainfile()
b1p = bpy.data.filepath + "1"
if os.path.exists(b1p): os.remove(b1p)
