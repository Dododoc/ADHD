"""다 먹은 빈 시식 컵 (HELD_samplecup_e) (12/9, 사용자 결정 6번: 컵이 화면 아래 끝까지 올라와 기울었다가 빈 컵으로 내려옴).
HELD_samplecup의 메시(PKG_cup)를 복사해 국물 · 면 · 크림 재질 면을 지운다. 재질은 그대로 쓴다. 이미 있으면 아무것도 하지 않는다.

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_samplecup_empty.py
"""
import bpy, bmesh


def main():
    if bpy.data.objects.get("HELD_samplecup_e"):
        print("CUP_EMPTY already"); return
    src = bpy.data.objects["HELD_samplecup"]; ch = src.children[0]
    me = ch.data.copy(); me.name = "PKG_cup_empty"
    drop = {i for i, m in enumerate(me.materials) if m and m.name in ("PKG_soup", "PKG_noodle", "PKG_cream")}
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index in drop], context="FACES")
    bm.to_mesh(me); bm.free()
    r = src.copy(); r.name = "HELD_samplecup_e"
    for c in src.users_collection: c.objects.link(r)
    k = ch.copy(); k.data = me; k.name = "HELD_samplecup_e_pkg"
    for c in ch.users_collection: c.objects.link(k)
    k.parent = r; k.matrix_parent_inverse = ch.matrix_parent_inverse.copy()
    bpy.ops.wm.save_mainfile()
    print("CUP_EMPTY saved", len(me.polygons), "faces")


main()
