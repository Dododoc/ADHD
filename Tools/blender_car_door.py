"""캠핑 장면의 내 차(마트 주차장, 조수석 = 오른쪽)에 열린 조수석 문을 만든다 (12/11 밤).

사용자: 마트 → 캠핑 이동이 끊김 (차에 다가가다 끊기고, 차 안에서 끊기고, 갑자기 캠핑장). → K3-1c 차에 탐 · K3-2s 잠듦 · K3-3 내림.
차 오른쪽 옆판(TRUNK_side2_*)은 앞뒤로 한 장이라 문만 열 수 없다. 그래서
  VAR_carside_front / VAR_carside_rear  옆판을 문 앞 · 뒤에서 잘라 낸 조각 (문 자리만 빈 옆판)
  VAR_cardoor_open                      문 한 장(바깥 판 + 창 + 안쪽 판)을 앞쪽 경첩에서 바깥으로 65도 연 것
을 만든다. 컷에서 TRUNK_side2_lower · upper · win_door2 · handle2 · CARV_door를 숨기고 이 셋을 켜면 문이 열린 차가 된다.
K3-3(캠핑장 입구)은 차 안(CARV_)만 옮겨 오므로 문도 move 접두어에 VAR_cardoor를 넣어 같이 옮긴다.

  blender -b Art/Blender/camp/camp_layout_v02.blend --python Tools/blender_car_door.py
다시 실행하면 같은 이름을 지우고 새로 만든다. 렌더에서는 꺼 둔다 (컷의 show로 켬).
"""
import bpy, bmesh, math
from mathutils import Matrix, Vector

Y_FRONT, Y_REAR = -29.28, -30.95      # 문 앞 · 뒤 끝 (경첩 = 앞)
X_HINGE = 30.69
OPEN_DEG = 45.0   # 12/11 밤 65 → 45 (사용자: 문이 너무 멀어 손이 안 닿겠음). 닫히는 움직임은 컷의 actors로 rz 45 → 0
PANELS = ["TRUNK_side2_lower", "TRUNK_side2_upper"]
DOOR_PARTS = ["TRUNK_side2_handle2", "CARV_door"]   # 12/12: 유리(TRUNK_side2_win_door2)는 뺌
WIN_Z = (1.10, 1.50)   # 12/12: 문 조각의 창 높이를 비움. 옆판 위쪽(TRUNK_side2_upper)은 z 1.02~1.56 속이 찬 상자라 차 안에서 문을 닫으면 창이 하얗게 막혔음 (K3-1c)

for o in [o for o in bpy.data.objects if o.name in ("VAR_carside_front", "VAR_carside_rear", "VAR_cardoor_open") or o.name.startswith("CARV_drv_")]:
    bpy.data.objects.remove(o, do_unlink=True)
col = bpy.data.objects["TRUNK_side2_lower"].users_collection[0]


def world_bm(names):
    """여러 메시를 월드 좌표로 합친 bmesh (재질은 이름 순서대로 붙임)"""
    bm = bmesh.new(); mats = []
    for n in names:
        o = bpy.data.objects[n]; me = o.data.copy(); me.transform(o.matrix_world)
        base = len(mats); mats += list(me.materials)
        for p in me.polygons: p.material_index += base
        bm.from_mesh(me); bpy.data.meshes.remove(me)
    return bm, mats


def cut(bm, y, keep_greater):
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    bmesh.ops.bisect_plane(bm, geom=geom, plane_co=(0, y, 0), plane_no=(0, 1, 0),
                           clear_inner=keep_greater, clear_outer=not keep_greater)


def make(name, bm, mats, mw=Matrix.Identity(4)):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    o = bpy.data.objects.new(name, me); col.objects.link(o)
    o.matrix_world = mw; o.hide_render = True; o.hide_viewport = True
    return o


bm, mats = world_bm(PANELS); cut(bm, Y_FRONT, True); make("VAR_carside_front", bm, mats)
bm, mats = world_bm(PANELS); cut(bm, Y_REAR, False); make("VAR_carside_rear", bm, mats)
bm, mats = world_bm(PANELS); cut(bm, Y_FRONT, False); cut(bm, Y_REAR, True)
def _slab(bb, co, no, keep_pos):
    bmesh.ops.bisect_plane(bb, geom=bb.verts[:] + bb.edges[:] + bb.faces[:], plane_co=co, plane_no=no,
                           clear_inner=keep_pos, clear_outer=not keep_pos)
top = bm.copy(); midF = bm.copy(); midR = bm.copy()
_slab(bm, (0, 0, WIN_Z[0]), (0, 0, 1), False)      # 창 아래
_slab(top, (0, 0, WIN_Z[1]), (0, 0, 1), True)      # 창 위
for bb, y, keep in ((midF, Y_FRONT - 0.06, True), (midR, Y_REAR + 0.06, False)):   # 창 앞뒤 기둥 6cm
    _slab(bb, (0, 0, WIN_Z[0]), (0, 0, 1), True); _slab(bb, (0, 0, WIN_Z[1]), (0, 0, 1), False); _slab(bb, (0, y, 0), (0, 1, 0), keep)
for bb in (top, midF, midR):
    _me = bpy.data.meshes.new("tmp_part"); bb.to_mesh(_me); bb.free(); bm.from_mesh(_me); bpy.data.meshes.remove(_me)
bm2, mats2 = world_bm(DOOR_PARTS)
me = bpy.data.meshes.new("tmp"); bm2.to_mesh(me); bm2.free()
for p in me.polygons: p.material_index += len(mats)
bm.from_mesh(me); bpy.data.meshes.remove(me)
# 경첩 원점으로 옮긴 뒤 열린 각도로 돌림
hinge = Vector((X_HINGE, Y_FRONT, 0))
bmesh.ops.translate(bm, verts=bm.verts, vec=-hinge)
door = make("VAR_cardoor_open", bm, mats + mats2,
            Matrix.Translation(hinge) @ Matrix.Rotation(math.radians(OPEN_DEG), 4, "Z"))

# --- 운전석 쪽 실내 (12/11 밤, 사용자: K3-3에서 왼쪽을 보면 뻥 뚫려 있음). 원래 실내(CARV_)는 조수석 절반(x 29.4~30.7)만 있었음.
# 문 쪽 판들은 차 가운데(x 29.8)로 뒤집어 왼쪽 벽에 붙이고, 좌석은 x 29.35로 옮김(조수석과 11cm 띄움). 이름이 CARV_라 K3-3 move에 같이 실려 감
CX = 29.8
MIRROR = ["CARV_door", "CARV_d_pad", "CARV_d_cap", "CARV_d_seam", "CARV_d_pocket", "CARV_d_pocket_in", "CARV_armrest", "CARV_pillarA",
          "CARV_pillarB", "CARV_wintop", "CARV_glass_edge", "CARV_d_corner", "CARV_roof", "CARV_windshield_top", "CARV_dash", "CAR_floor"]
for n in MIRROR:
    src = bpy.data.objects.get(n)
    if not src: continue
    me = src.data.copy(); me.transform(src.matrix_world)
    me.transform(Matrix.Translation((CX, 0, 0)) @ Matrix.Scale(-1, 4, (1, 0, 0)) @ Matrix.Translation((-CX, 0, 0)))
    me.flip_normals()
    o = bpy.data.objects.new("CARV_drv_" + n.split("_", 1)[1], me); col.objects.link(o)
for n in ("CARV_seat", "CARV_seatback"):
    src = bpy.data.objects[n]; o = src.copy(); o.data = src.data.copy(); o.name = "CARV_drv_" + n.split("_", 1)[1]
    col.objects.link(o); o.matrix_world = Matrix.Translation((-0.65, 0, 0)) @ src.matrix_world
# 운전대: 지름 38cm 고리, 운전석 앞 (x 29.35, y -29.5, z 0.95), 운전자 쪽으로 60도 기움
bpy.ops.mesh.primitive_torus_add(major_radius=0.19, minor_radius=0.018, location=(29.35, -29.52, 0.95), rotation=(math.radians(60), 0, 0))
w = bpy.context.active_object; w.name = "CARV_drv_wheel"
for c in w.users_collection: c.objects.unlink(w)
col.objects.link(w); w.data.materials.append(bpy.data.objects["CARV_seat"].active_material)
bpy.ops.mesh.primitive_cylinder_add(radius=0.03, depth=0.3, location=(29.35, -29.4, 0.86), rotation=(math.radians(60), 0, 0))
c2 = bpy.context.active_object; c2.name = "CARV_drv_column"
for c in c2.users_collection: c.objects.unlink(c2)
col.objects.link(c2); c2.data.materials.append(bpy.data.objects["CARV_seat"].active_material)
print("CARDRV", sorted(o.name for o in bpy.data.objects if o.name.startswith("CARV_drv_")), flush=True)
print("CARDOOR", [o.name for o in bpy.data.objects if o.name.startswith(("VAR_carside", "VAR_cardoor"))], flush=True)
bpy.ops.wm.save_mainfile()
print("CARDOOR_SAVED", flush=True)
