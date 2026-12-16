# 12/16 접시 장면(E6-1+E6-2) '마시멜로' 안: 렌더 때만(저장 안 함) 아이스박스 뚜껑 위에 깨끗한 접시 더미 · 마시멜로 봉지 · 꼬치 둘.
# 봉지만 3.4~4.0초에 뚜껑에서 떠올라 화면 오른쪽 아래(눈에서 약 32cm)로 오고, 그 뒤 카메라에 붙어 따라옴 (팔은 렌더에 없음 — 손은 생성 모델이 그림).
# blender -b camp_previz_render.blend --python hide_1215.py --python props_E6_1216.py --python prev_cuts.py -- cuts.json out 100 E6-1+E6-2
import bpy, bmesh, math, os
from mathutils import Vector, Matrix, Quaternion
F0 = 6324; N = int(os.environ.get("E6_N", "144"))
s = bpy.context.scene; cam = s.camera
LID_Z = 0.45
PX, PY = float(os.environ.get("PLATE_X", "-1.10")), float(os.environ.get("PLATE_Y", "0.64"))
BX, BY = float(os.environ.get("BAG_X", "-1.33")), float(os.environ.get("BAG_Y", "0.64"))
def mat(name, rgb, rough=0.6):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*rgb, 1); b.inputs["Roughness"].default_value = rough
    return m
white = mat("E6_plate_white", (0.92, 0.92, 0.9), 0.35); bagm = mat("E6_bag_white", (0.96, 0.95, 0.93), 0.45); steel = mat("E6_skewer", (0.6, 0.6, 0.62), 0.3)
col = bpy.data.collections.new("E6_props_1216"); s.collection.children.link(col)
def add(obj, m):
    obj.data.materials.append(m); col.objects.link(obj); return obj
# 접시 5장
for i in range(5):
    me = bpy.data.meshes.new(f"E6_plate{i}"); bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=32, radius1=0.085, radius2=0.1, depth=0.012)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(f"E6_plate{i}", me); o.location = (PX, PY, LID_Z + 0.006 + i * 0.013); add(o, white)
# 꼬치 2개 (뚜껑 앞쪽 가장자리를 따라)
for i in range(2):
    me = bpy.data.meshes.new(f"E6_skewer{i}"); bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=8, radius1=0.004, radius2=0.004, depth=0.42)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(f"E6_skewer{i}", me); o.location = ((PX + BX) / 2 - 0.02, 0.575 + i * 0.022, LID_Z + 0.005)
    o.rotation_euler = (0, math.radians(90), math.radians(4 - 8 * i)); add(o, steel)
# 마시멜로 봉지: 둥근 베개 모양 + 묶은 윗부분
me = bpy.data.meshes.new("E6_bag"); bm = bmesh.new()
bmesh.ops.create_cube(bm, size=1.0)
bm.to_mesh(me); bm.free()
bag = bpy.data.objects.new("E6_bag", me); bag.scale = (0.15, 0.10, 0.12); add(bag, bagm)
sub = bag.modifiers.new("round", "SUBSURF"); sub.levels = 3; sub.render_levels = 3
me2 = bpy.data.meshes.new("E6_bag_tie"); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bm.to_mesh(me2); bm.free()
tie = bpy.data.objects.new("E6_bag_tie", me2); tie.scale = (0.05, 0.035, 0.05); tie.location = (0, 0, 0.62); tie.parent = bag; add(tie, bagm)
tie.modifiers.new("round", "SUBSURF").levels = 2
# 상자 쪽을 볼 때(1.0~4.0초) 고개를 조금 더 왼쪽 · 아래로: 뚜껑 위 접시 · 봉지가 화면 안에 들어오게 (돌아가는 곡선에 맞춰 더하고 뺌)
EXTRA_YAW, EXTRA_PITCH = float(os.environ.get("EXTRA_YAW", "12")), float(os.environ.get("EXTRA_PITCH", "-4"))
TA0, TA1, TB0, TB1 = 1.0, 2.3, 4.0, 5.25
def mj0(x): x = min(max(x, 0), 1); return x**3 * (10 - 15*x + 6*x*x)
def extra(t): return mj0((t - TA0) / (TA1 - TA0)) - mj0((t - TB0) / (TB1 - TB0))
if EXTRA_YAW or EXTRA_PITCH:
    base = []
    for i in range(N):
        s.frame_set(F0 + i); base.append(cam.matrix_world.copy())
    cam.rotation_mode = "QUATERNION"; yaws = []
    for i, M in enumerate(base):
        k = extra(i / 24); loc = M.translation.copy()
        R = Matrix.Rotation(math.radians(EXTRA_YAW * k), 4, 'Z') @ M.to_3x3().to_4x4() @ Matrix.Rotation(math.radians(EXTRA_PITCH * k), 4, 'X')
        cam.rotation_quaternion = R.to_quaternion(); cam.location = loc
        cam.keyframe_insert("rotation_quaternion", frame=F0 + i); cam.keyframe_insert("location", frame=F0 + i)
        f = R.to_3x3() @ Vector((0, 0, -1)); yaws.append(math.degrees(math.atan2(f.y, f.x)))
    vmax = max(abs(yaws[i] - yaws[i - 1]) * 24 for i in range(1, N)); span = max(yaws) - min(yaws)
    print("E6_CAM extra yaw", EXTRA_YAW, "pitch", EXTRA_PITCH, "yaw span", round(span, 1), "peak deg/s", round(vmax, 1))
LID_POS = Vector((BX, BY, LID_Z + 0.06))
HAND = Vector((float(os.environ.get("HX", "0.10")), float(os.environ.get("HY", "-0.08")), -0.29))  # 카메라 기준: 오른쪽 · 아래 · 앞(눈에서 약 0.32m)
T0, T1 = float(os.environ.get("GRAB_T0", "3.4")), float(os.environ.get("GRAB_T1", "4.0"))
def mj(x): x = min(max(x, 0), 1); return x**3 * (10 - 15*x + 6*x*x)
bag.rotation_mode = "QUATERNION"
q_lid = Quaternion((0, 0, 1), math.radians(35))
for i in range(N):
    f = F0 + i; t = i / 24; s.frame_set(f)
    M = cam.matrix_world; cq = M.to_quaternion()
    tgt = M @ HAND; q_hand = cq @ Quaternion((1, 0, 0), math.radians(-70))
    if t <= T0: p, q = LID_POS, q_lid
    else:
        k = mj((t - T0) / (T1 - T0)); lift = Vector((0, 0, 0.12 * math.sin(math.pi * min(k, 1))))
        p = LID_POS.lerp(tgt, k) + lift; q = q_lid.slerp(q_hand, k)
    bag.location = p; bag.rotation_quaternion = q
    bag.keyframe_insert("location", frame=f); bag.keyframe_insert("rotation_quaternion", frame=f)
s.frame_set(F0)
print("E6_PROPS plates", (PX, PY), "bag", (BX, BY), "grab", T0, T1, "hand", tuple(HAND))
