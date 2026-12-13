"""캠핑 레이아웃 고치기 (12/12). 사용자: O-2 입구 앞에서 깜빡이는 물체, 차에 탈 때 장바구니 · 다리가 갑자기 생김, 내릴 때 다리가 차에 남음.
  blender -b Art/Blender/camp/camp_layout_v02.blend --python Tools/blender_camp_fix_1212.py
만드는 것 (다시 실행하면 지우고 새로 만듦, 모두 렌더에서 꺼 둠. 컷의 show로 켬)
  CARDAY2_/CARDAY3_door_mat  마트 입구 발판을 2.5cm 올림 (인도 윗면과 같은 높이라 프레임마다 깜빡였음)
  VAR_basket   무릎 위 장바구니(CAR_bag 묶음)의 복사. 빈 물체 VAR_basket(바닥 가운데)에 붙임 → 컷 값 prop_path로 몸 옆 → 무릎 위로 옮김
  VAR_legin    차 안 다리의 복사 (K3-1c: 앉으며 몸과 같이 들어옴, prop_path). VAR_legout과 따로 둠 (같은 물체에 actors와 prop_path 키를 같이 넣으면 서로 지움)
  VAR_legout   차 안 다리(CAR_leg 묶음)의 복사. 빈 물체 VAR_legout(엉덩이)에 붙임 → K3-3 actors로 문 쪽으로 돌려 내림
"""
import bpy
from mathutils import Matrix, Vector


def _wipe(prefix):
    for o in [o for o in bpy.data.objects if o.name.startswith(prefix)]:
        bpy.data.objects.remove(o, do_unlink=True)


def _group_copy(src_prefix, name, pivot):
    _wipe(name + "_"); _wipe(name)
    coll = bpy.data.collections.get("SET") or bpy.context.scene.collection
    e = bpy.data.objects.new(name, None); e.empty_display_size = 0.1; coll.objects.link(e)
    e.location = pivot; e.rotation_mode = "XYZ"; e.hide_render = True; e.hide_viewport = True
    bpy.context.view_layer.update()
    n = 0
    for o in [o for o in bpy.data.objects if o.name.startswith(src_prefix) and o.parent is None]:
        c = o.copy()
        if o.data: c.data = o.data   # 모양은 같이 씀
        c.name = name + "_" + o.name[len(src_prefix):].lstrip("_")
        for col in o.users_collection: col.objects.link(c)
        c.animation_data_clear()
        # 숨긴 물체는 matrix_world가 갱신되지 않아(0,0,0) 자리가 두 배로 밀렸음 (12/12) → 부모 역행렬을 피벗으로 직접 넣어 원래 location을 그대로 씀
        c.parent = e; c.matrix_parent_inverse = Matrix.Translation(Vector(pivot)).inverted()
        c.hide_render = True; c.hide_viewport = True; n += 1
        # 12/12: 자식도 같이 (CAR_bag_pack의 빨간 고기 CAR_bag_pack_meat가 빠져 K3-1c → K3-2에서 갑자기 생겼음)
        todo = [(o, c)]
        while todo:
            so, sc = todo.pop()
            for k in so.children:
                kc = k.copy()
                if k.data: kc.data = k.data
                kc.name = name + "_" + k.name[len(src_prefix):].lstrip("_")
                for col in k.users_collection: col.objects.link(kc)
                kc.animation_data_clear(); kc.parent = sc; kc.matrix_parent_inverse = k.matrix_parent_inverse.copy()
                kc.hide_render = True; kc.hide_viewport = True; n += 1; todo.append((k, kc))
    return n


def main():
    for p in ("CARDAY2_door_mat", "CARDAY3_door_mat"):
        o = bpy.data.objects.get(p)
        if o and o.location.z < 0.28: o.location.z += 0.025
    bpy.context.view_layer.update()
    nb = _group_copy("CAR_bag", "VAR_basket", Vector((30.0, -29.82, 0.70)))
    nl = _group_copy("CAR_leg", "VAR_legout", Vector((30.0, -30.25, 0.62)))
    ni = _group_copy("CAR_leg", "VAR_legin", Vector((30.0, -30.25, 0.62)))
    print("FIX1212 basket", nb, "legs", nl, ni)
    bpy.ops.wm.save_mainfile()


main()
