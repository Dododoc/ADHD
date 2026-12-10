"""장난감 섬 손님(CHR_shopper_toy)이 북동쪽(+x +y 사이)을 보게 돌린다 (12/9).
새 컷 M5-2k는 섬 서쪽 안쪽에서 손님 쪽을 봐서 옆얼굴(눈 · 코 · 입)이 보였다.
북동쪽을 보면 M5-1(남쪽 허브) · M5-2k(서쪽) · K0l-2 · K0k-2(남서쪽) 어디서나 등 쪽이 보인다.
루트는 사람 메시(기본이 -y를 봄)를 180도 돌려 +y를 보던 빈 오브젝트. 135도 = 북동쪽.

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_shopper_face_fix.py
재질은 건드리지 않으므로 저장한다. 저장 뒤 .blend1은 지운다.
"""
import bpy, math, os

o = bpy.data.objects["CHR_shopper_toy"]
before = math.degrees(o.rotation_euler.z)
o.rotation_euler.z = math.radians(135.0)
print("SHOPPER_FACE", round(before, 1), "->", 135.0)
bpy.ops.wm.save_mainfile()
b1 = bpy.data.filepath + "1"
if os.path.exists(b1):
    os.remove(b1)
print("SHOPPER_SAVED")
