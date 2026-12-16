# 12/16 준비(저장 안 함): E2-2 · E2-2b 렌더 때만 카메라에 '두리번' 고개 움직임을 더함.
# blender -b camp_previz_render.blend --python look_around_E2-2.py --python prev_cuts.py -- cuts.json out 50 E2-2
# 오른쪽 = 그릴 · 모닥불 쪽, 왼쪽 = 텐트 왼쪽 어두운 숲. 최소 저크 곡선, 정점 60도/초 이하, 좌우 합 62도.
import bpy, math, os
from mathutils import Matrix, Quaternion
STARTS = {"E2-2": 4992, "E2-2b": 5136}; N = 72
# (시작 초, 끝 초, 목표 yaw 도(+ 오른쪽), 목표 pitch 도(+ 위))
SEG = [(0.15, 0.95, 20, 2), (1.30, 2.30, -12, -2), (2.65, 3.0, -2, 0)]
def mj(x): x = min(max(x, 0), 1); return x**3 * (10 - 15*x + 6*x*x)
def off(t):
    y = p = 0.0; py = pp = 0.0
    for a, b, ty, tp in SEG:
        if t >= a: k = mj((t - a) / (b - a)); y = py + (ty - py) * k; p = pp + (tp - pp) * k
        py, pp = (ty, tp) if t >= b else (py, pp)
        if t < b: break
    return y, p
s = bpy.context.scene; c = s.camera
for name, f0 in STARTS.items():
    base = []
    for i in range(N):
        s.frame_set(f0 + i); base.append(c.matrix_world.copy())
    for i, M in enumerate(base):
        y, p = off(i / 24)
        loc = M.translation.copy()
        R = Matrix.Rotation(math.radians(-y), 4, 'Z') @ M.to_3x3().to_4x4()   # 오른쪽 = -Z
        R = R @ Matrix.Rotation(math.radians(p), 4, 'X')                          # 카메라 자기 X축으로 위아래
        c.rotation_quaternion = R.to_quaternion(); c.location = loc
        c.keyframe_insert("rotation_quaternion", frame=f0 + i); c.keyframe_insert("location", frame=f0 + i)
    print("LOOK_AROUND", name, f0, N, [tuple(round(v, 1) for v in off(t)) for t in (0.95, 2.3, 3.0)])
# 최대 각속도 점검
prev = off(0)[0]; vmax = 0
for i in range(1, 73):
    v = off(i / 24)[0]; vmax = max(vmax, abs(v - prev) * 24); prev = v
print("LOOK_VMAX_DEG_S", round(vmax, 1))
