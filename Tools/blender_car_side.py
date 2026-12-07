"""K3-1b(주차장에서 차에 타러 감)용: 우리 차의 오른쪽 옆면을 만든다. TRUNK_ 묶음에는 뒤쪽만 있어서 옆으로 돌아가면 속이 보였다 (12/5).

BlenderMCP에서 (camp_layout_v02.blend를 연 채로):
  exec(open('Tools/blender_car_side.py', encoding='utf-8').read()); build_car_side()
이름이 TRUNK_side2_로 시작하므로 컷의 show ["TRUNK_"]로 함께 켜진다. 다시 실행하면 지우고 새로 만든다.
차: x 28.9~30.7, 뒤 끝 y -31.9, 지붕 z 1.62. 앞은 +y.
"""
import bpy, math

P = "TRUNK_side2_"
X = 30.70          # 오른쪽 옆면의 바깥 x
Y0, Y1 = -31.9, -27.9   # 뒤 끝 ~ 앞 끝


def _mat(name, rgb):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    o = nt.nodes.new("ShaderNodeOutputMaterial"); e = nt.nodes.new("ShaderNodeEmission")
    e.inputs["Color"].default_value = (*rgb, 1); nt.links.new(e.outputs[0], o.inputs["Surface"])
    return m


def _box(name, lo, hi, mat):
    bpy.ops.mesh.primitive_cube_add(size=1)
    o = bpy.context.active_object; o.name = P + name
    o.location = [(a + b) / 2 for a, b in zip(lo, hi)]; o.scale = [abs(b - a) for a, b in zip(lo, hi)]
    o.data.materials.append(mat); o.hide_render = True
    return o


def _wheel(name, y, mat, hub):
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=0.33, depth=0.2, location=(X - 0.08, y, 0.33), rotation=(0, math.radians(90), 0))
    o = bpy.context.active_object; o.name = P + name; o.data.materials.append(mat); o.hide_render = True
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=0.17, depth=0.22, location=(X - 0.07, y, 0.33), rotation=(0, math.radians(90), 0))
    h = bpy.context.active_object; h.name = P + name + "_hub"; h.data.materials.append(hub); h.hide_render = True


def build_car_side():
    for o in [o for o in bpy.data.objects if o.name.startswith(P)]:
        bpy.data.objects.remove(o, do_unlink=True)
    body = bpy.data.materials.get("EMIT_trunk_body") or _mat("EMIT_trunk_body", (0.9, 0.9, 0.92))
    glass = _mat("EMIT_side2_glass", (0.16, 0.20, 0.28))
    dark = _mat("EMIT_side2_dark", (0.07, 0.07, 0.09))
    grey = _mat("EMIT_side2_hub", (0.62, 0.63, 0.66))
    seam = _mat("EMIT_side2_seam", (0.55, 0.56, 0.6))
    _box("lower", (X - 0.06, Y0, 0.30), (X, Y1, 1.02), body)              # 문 아래쪽 판
    _box("upper", (X - 0.10, Y0, 1.02), (X - 0.04, -28.75, 1.56), body)   # 창 둘레 (창은 그 위에 붙임)
    _box("hood", (X - 0.06, -28.75, 1.02), (X, Y1, 1.08), body)           # 보닛 옆
    _box("roof", (28.9, -31.2, 1.55), (X, -28.9, 1.62), body)             # 지붕을 앞까지
    _box("win_rear", (X - 0.045, -31.70, 1.10), (X - 0.03, -31.05, 1.50), glass)
    _box("win_door2", (X - 0.045, -30.92, 1.10), (X - 0.03, -30.02, 1.50), glass)
    _box("win_door1", (X - 0.045, -29.90, 1.10), (X - 0.03, -28.95, 1.50), glass)
    for n, y in (("seam0", -30.97), ("seam1", -29.96), ("seam2", -28.88)):
        _box(n, (X, y - 0.012, 0.36), (X + 0.004, y + 0.012, 1.52), seam)
    _box("handle2", (X, -30.22, 0.93), (X + 0.03, -30.06, 0.97), dark)
    _box("handle1", (X, -29.20, 0.93), (X + 0.03, -29.04, 0.97), dark)    # 조수석 문 손잡이
    _box("mirror", (X, -28.98, 1.06), (X + 0.20, -28.86, 1.18), body)
    _box("arch_r", (X - 0.02, -31.62, 0.30), (X + 0.01, -30.82, 0.70), dark)
    _box("arch_f", (X - 0.02, -28.92, 0.30), (X + 0.01, -28.12, 0.70), dark)
    _box("sill", (X - 0.05, Y0, 0.24), (X + 0.01, Y1, 0.31), dark)
    _box("front", (28.9, Y1 - 0.06, 0.30), (X, Y1, 1.08), body)
    _wheel("wheel_r", -31.22, dark, grey)
    _wheel("wheel_f", -28.52, dark, grey)
    return sorted(o.name for o in bpy.data.objects if o.name.startswith(P))
