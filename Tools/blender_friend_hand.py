"""친구 손(남색 패딩 소매 + 맨손)과 친구가 들고 오는 고기 팩을 마트 레이아웃에 둔다 (12/8 밤 2차).
사용자 결정: 계산대에서 친구가 고기를 가지러 뛰어갔다 와서, 친구 손이 고기 팩을 카트에 넣는 짧은 영상(K2f-1 · K2f-1m · K2f-1n).
움직임은 컷 값 actors(Tools/blender_previz.py)가 정한다. 여기서는 물체만 만들고 숨겨 둔다 (컷의 show가 켬).

  PROP_friendhand        빈 물체 (손바닥 가운데). 자식: _sleeve(소매, 로컬 -x 쪽으로 0.6m), _cuff(소매 끝), _hand(손)
  PROP_friendmeat        카트 속 고기(PROP_cartvar_meat)와 같은 메시 · 재질. 카트에 놓은 뒤 같은 자리라 다음 컷의 카트 속 고기와 이어짐

재질은 있는 것을 그대로 쓴다 (소매 = 친구 윗옷 TOON_CHR_friend_top, 손 = 사람 피부). 이미 있으면 아무것도 하지 않는다.
  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_friend_hand.py
"""
import bpy, bmesh, math
from mathutils import Matrix


def _mesh(name, build, mat):
    me = bpy.data.meshes.new(name); bm = bmesh.new(); build(bm); bm.to_mesh(me); bm.free()
    me.materials.append(mat)
    for p in me.polygons: p.use_smooth = True
    return me


def _meat_scale():
    """카트 속 고기의 실제 크기 (숨긴 물체는 matrix_world가 오래된 값일 수 있어 부모 관계로 계산)."""
    m = bpy.data.objects["PROP_cartvar_meat"]; c = m.parent
    return (c.matrix_basis @ m.matrix_parent_inverse @ m.matrix_basis).to_scale()


def main():
    if bpy.data.objects.get("PROP_friendhand"):
        fm = bpy.data.objects["PROP_friendmeat"]; sc = _meat_scale()
        if (fm.scale - sc).length > 1e-4:   # 12/8 밤 2차: 처음 만든 것은 크기를 안 맞췄음
            fm.scale = sc; bpy.ops.wm.save_mainfile(); print("FRIEND_HAND scale fixed", tuple(sc))
        else:
            print("FRIEND_HAND already")
        return
    top = bpy.data.materials["TOON_CHR_friend_top"]
    skin = bpy.data.materials["TOON_CHR_shopper_queue_skin"]
    meat = bpy.data.objects["PROP_cartvar_meat"]
    col = meat.users_collection[0] if meat.users_collection else bpy.context.scene.collection
    root = bpy.data.objects.new("PROP_friendhand", None); col.objects.link(root)
    root.empty_display_size = 0.05

    def sleeve(bm):   # 소매: 손목(-0.07)에서 어깨 쪽(-1.27)으로, 반지름 0.055 → 0.07. 화면 오른쪽 밖까지 이어지게 1.2m (끝이 화면 안에서 끊기지 않게)
        bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=0.07, radius2=0.055, depth=1.2)
        bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.radians(90), 3, "Y"))
        bmesh.ops.translate(bm, verts=bm.verts, vec=(-0.67, 0, 0))

    def cuff(bm):     # 소매 끝 (조금 두꺼운 띠)
        bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=0.06, radius2=0.06, depth=0.04)
        bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.radians(90), 3, "Y"))
        bmesh.ops.translate(bm, verts=bm.verts, vec=(-0.08, 0, 0))

    def hand(bm):     # 손: 손바닥이 아래를 보는 납작한 덩어리 (길이 0.17 x 폭 0.09 x 두께 0.035), 손가락 쪽(+x)이 조금 굽음
        bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=0.5)
        bmesh.ops.scale(bm, verts=bm.verts, vec=(0.17, 0.09, 0.035))
        for v in bm.verts:
            if v.co.x > 0.03:
                v.co.z -= (v.co.x - 0.03) * 0.35
        bmesh.ops.translate(bm, verts=bm.verts, vec=(0.07, 0, 0))   # 손목(소매 끝)에서 앞으로 나오게 (12/8 밤 2차: 소매 안에 묻혀 안 보였음)

    for nm, fn, m in (("PROP_friendhand_sleeve", sleeve, top), ("PROP_friendhand_cuff", cuff, top), ("PROP_friendhand_hand", hand, skin)):
        o = bpy.data.objects.new(nm, _mesh(nm, fn, m)); col.objects.link(o); o.parent = root
    fm = bpy.data.objects.new("PROP_friendmeat", meat.data); col.objects.link(fm)
    fm.rotation_mode = "XYZ"; fm.scale = _meat_scale()   # 카트 속 고기와 같은 크기 (카트 크기 1.35배를 따름)
    for o in [root, fm] + list(root.children):
        o.hide_render = True; o.hide_viewport = True
    root.location = (0, 0, -5); fm.location = (0, 0, -5)   # 쓰지 않을 때는 바닥 아래
    bpy.ops.wm.save_mainfile()
    print("FRIEND_HAND saved", [o.name for o in root.children], fm.name)


main()
