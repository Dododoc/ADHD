"""마트 레이아웃 고침 (12/10 점검). 한 번만 적용 (물체에 표시를 남김). 저장함.

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_mart_fix_1210.py

1. CHR_friend_bag: 친구에 붙일 때 부모 기준 변환 없이 붙어 자리가 두 번 더해짐 (-4.1, -29.2) → 계산대 친구 손 옆 (-2.2, -14.6, 0.52)로.
   친구가 나오는 모든 컷에서 켜져 장난감 벽 쪽에 떠 보일 수 있었음 (previz_check가 K2h-1에서 잡음)
2. CHR_staff_sample: 정육 쪽(165도)을 보고 서서 손님에게 등을 보임 → 손님 자리(-1.5, 3.9)를 봄 (직원은 앞모습 규칙)
"""
import bpy, math, os
from mathutils import Matrix

done = []
b = bpy.data.objects.get("CHR_friend_bag"); r = bpy.data.objects.get("CHR_friend")
if b and r and not b.get("fix1210"):
    want = b.location.copy()   # 지역 좌표에 들어 있던 값이 원래 의도한 장면 자리
    b.matrix_parent_inverse = r.matrix_world.inverted()
    b.location = want; b["fix1210"] = True; done.append("bag")
st = bpy.data.objects.get("CHR_staff_sample")
if st and not st.get("fix1210"):
    dx, dy = -1.5 - st.location.x, 3.9 - st.location.y
    st.rotation_euler.z = math.atan2(dx, -dy); st["fix1210"] = True; done.append(f"staff {math.degrees(st.rotation_euler.z):.0f}")
bpy.context.view_layer.update()
if b: print("BAG_WORLD", [round(v, 2) for v in b.matrix_world.translation])
bpy.ops.wm.save_mainfile()
b1 = bpy.data.filepath + "1"
if os.path.exists(b1): os.remove(b1)
print("MART_FIX_SAVED", done, flush=True)
