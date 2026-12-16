# 12/16 렌더 때만(저장 안 함): 컷 구간 카메라를 위아래로 일정 각도 돌림. CAM_PITCH="4656:96:5" (시작 프레임:프레임 수:도, + = 위로)
# 테이블 친구(E1-1) 의자 친구의 얼굴이 기대는 동안 화면 위로 잘리지 않게.
import bpy, math, os
from mathutils import Matrix
s = bpy.context.scene; c = s.camera
for spec in [x for x in os.environ.get("CAM_PITCH", "").split(",") if x]:
    f0, n, deg = spec.split(":"); f0, n, deg = int(f0), int(n), float(deg)
    base = []
    for i in range(n):
        s.frame_set(f0 + i); base.append(c.matrix_world.copy())
    c.rotation_mode = "QUATERNION"
    for i, M in enumerate(base):
        loc = M.translation.copy()
        R = M.to_3x3().to_4x4() @ Matrix.Rotation(math.radians(deg), 4, 'X')
        c.rotation_quaternion = R.to_quaternion(); c.location = loc
        c.keyframe_insert("rotation_quaternion", frame=f0 + i); c.keyframe_insert("location", frame=f0 + i)
    print("CAM_PITCH", f0, n, deg, "parent", c.parent.name if c.parent else None, "constraints", [x.type for x in c.constraints])
