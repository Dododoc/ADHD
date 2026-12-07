"""든 라면 묶음에 실제 크기의 두 손(과 소매)을 붙이고, 테이블에 놓는 추가 물건을 접시 · 그릇과 겹치지 않는 자리로 옮긴다 (12/7).

왜: 손을 그림 단계에서 프롬프트로만 넣었더니 라면 묶음(가로 29cm)을 잡은 손이 실제의 60%쯤으로 작게 그려졌다.
    렌더에 실제 크기의 손이 있으면 그림 도구가 그 크기를 따라 그린다. 다른 든 물건(폰 · 캔 · 집게)은 그대로 프롬프트로 넣는다.

사용 (camp_layout_v02.blend를 연 채로, BlenderMCP 또는 -b):
  exec(open('Tools/blender_held_hands.py', encoding='utf-8').read())
  build_ramen_hands()      # HELD_ramen의 자식으로 손 · 소매를 만든다 (다시 부르면 지우고 새로 만듦)
  place_table_variants()   # PROP_campvar_ramen · PROP_campvar_beer_0/1을 테이블 오른쪽 앞 빈자리로

주의: blender_packaging.attach_held()는 HELD_*의 자식을 모두 지우므로, 그 뒤에는 build_ramen_hands()를 다시 부른다.
좌표는 HELD_ramen 기준: x 오른쪽, y 봉지의 위쪽, z 봉지 앞면(카메라 쪽). 봉지 반 크기 0.145 × 0.095 × 0.04.
"""
import bpy, bmesh, math
from mathutils import Vector

exec(open(__import__("os").path.join(__import__("os").path.dirname(bpy.data.filepath), "..", "..", "..", "Tools", "blender_toon_lib.py"), encoding="utf-8").read())

HAND_TAG = "HELD_ramen_hand"
# 테이블 위 자리 (세계 좌표). 원래 자리는 접시 더미(-0.095~0.135, 2.105~2.335)와 김치 그릇(중심 -0.2, 2.0 · 반지름 0.1)에 박혀 있었음
TABLE_SPOTS = {
    "PROP_campvar_ramen": ((0.215, 1.95, 0.46), math.radians(90)),   # 눕혀서 긴 쪽이 안쪽으로: x 0.12~0.31, y 1.805~2.095
    "PROP_campvar_beer_0": ((0.16, 1.92, 0.48), 0.0),   # 카메라에서 볼 때 캔 · 뒤쪽 컵 · 캔이 나란히 서고 서로 가리지 않는 자리
    "PROP_campvar_beer_1": ((0.29, 1.90, 0.48), 0.0),
}


def _ell(name, loc, size, mat, parent, rot=(0, 0, 0)):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=14, radius=0.5)
    for v in bm.verts: v.co.x *= size[0]; v.co.y *= size[1]; v.co.z *= size[2]
    for f in bm.faces: f.smooth = True
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(mat)
    o = bpy.data.objects.new(name, me); coll("HELD").objects.link(o)
    o.parent = parent; o.location = loc; o.rotation_euler = rot; o.visible_shadow = False; o.hide_render = True
    return o


def _tube(name, a, b, r0, r1, mat, parent):
    """a에서 b까지 가는 원뿔대 (소매 · 손가락)."""
    a, b = Vector(a), Vector(b)
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=20, radius1=r0, radius2=r1, depth=(b - a).length)
    for f in bm.faces: f.smooth = True
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(mat)
    o = bpy.data.objects.new(name, me); coll("HELD").objects.link(o)
    o.parent = parent; o.location = (a + b) / 2; o.rotation_euler = (b - a).to_track_quat("Z", "Y").to_euler()
    o.visible_shadow = False; o.hide_render = True
    return o


def build_ramen_hands():
    r = bpy.data.objects["HELD_ramen"]
    for o in [o for o in r.children if o.name.startswith(HAND_TAG)]:
        bpy.data.objects.remove(o, do_unlink=True)
    skin = emit("HELD_skin", "#E2A882", 1.0); skin_d = emit("HELD_skin_d", "#C98B66", 1.0)
    sleeve = emit("HELD_sleeve", "#7E828B", 1.0); cuff = emit("HELD_cuff", "#6A6E77", 1.0)
    made = []
    for side, sx in (("R", 1), ("L", -1)):
        n = f"{HAND_TAG}_{side}_"
        ex = 0.145 * sx   # 봉지 옆 가장자리
        hy = 0.03         # 가운데보다 조금 위를 잡는다 (손목 · 소매 끝이 화면 안에 들어오게)
        # 손등 · 손바닥: 가장자리 바깥으로 감싸 쥔 덩어리 (폭 8.5cm 손의 옆모습)
        made.append(_ell(n + "palm", (ex + 0.024 * sx, hy - 0.02, 0.004), (0.062, 0.095, 0.085), skin, r, rot=(0, 0, math.radians(-10 * sx))))
        # 엄지: 앞면 위에 얹힘, 끝이 안쪽 위를 향함 (길이 6.5cm, 폭 2.4cm)
        made.append(_tube(n + "thumb", (ex + 0.012 * sx, hy - 0.034, 0.05), (ex - 0.048 * sx, hy + 0.006, 0.052), 0.0125, 0.0105, skin, r))
        made.append(_ell(n + "thumbtip", (ex - 0.05 * sx, hy + 0.0075, 0.052), (0.023, 0.026, 0.02), skin, r, rot=(0, 0, math.radians(-56 * sx))))
        made.append(_ell(n + "nail", (ex - 0.053 * sx, hy + 0.0095, 0.0605), (0.013, 0.015, 0.006), skin_d, r, rot=(0, 0, math.radians(-56 * sx))))
        made.append(_ell(n + "thenar", (ex + 0.014 * sx, hy - 0.045, 0.036), (0.05, 0.066, 0.044), skin, r, rot=(0, 0, math.radians(-30 * sx))))
        # 검지 옆면: 가장자리 위쪽으로 살짝 보이는 마디 (나머지 손가락은 봉지 뒤)
        made.append(_tube(n + "index", (ex + 0.03 * sx, hy + 0.012, -0.012), (ex - 0.012 * sx, hy + 0.052, -0.048), 0.0105, 0.009, skin, r))
        # 손목 → 소매: 아래 · 바깥 · 몸 쪽으로 (팔꿈치는 화면 밖)
        w0 = Vector((ex + 0.032 * sx, hy - 0.062, 0.012)); d = Vector((0.1 * sx, -0.39, 0.18)).normalized()
        made.append(_tube(n + "wrist", w0, w0 + d * 0.03, 0.03, 0.032, skin, r))
        made.append(_tube(n + "cuff", w0 + d * 0.022, w0 + d * 0.05, 0.044, 0.046, cuff, r))
        made.append(_tube(n + "sleeve", w0 + d * 0.045, w0 + d * 0.42, 0.046, 0.06, sleeve, r))
    return [o.name for o in made]


def place_table_variants():
    out = {}
    for name, (loc, yaw) in TABLE_SPOTS.items():
        o = bpy.data.objects[name]
        o.location = loc; o.rotation_euler = (0, 0, yaw)
        out[name] = loc
    bpy.context.view_layer.update()
    return out
