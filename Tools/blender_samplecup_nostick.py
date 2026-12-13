"""라면 시식 컵의 이쑤시개 빼기 (12/11, 사용자 결정).

처음 콘티의 '이쑤시개 시식' 때 넣은 막대가 라면 컵(PKG_cup 메시)에 남아 있었음. 국물 · 면을 마시는 컵이라 막대는 뺌.
PKG_cup은 시식대 컵 4개(PROP_booth_cuppkg*)와 손에 든 컵(HELD_samplecup_pkg)이 같이 쓰므로 한 번에 다 빠짐.
막대 = 크림색(재질 1) 섬 중 높이가 있는 것 (z 0.05 이상까지 올라옴). 시식대의 이쑤시개 통(PROP_booth_pick)도 지움.

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_samplecup_nostick.py -- save
"""
import bpy, bmesh, sys

me = bpy.data.meshes["PKG_cup"]
bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
seen, kill = set(), []
for v in bm.verts:
    if v.index in seen: continue
    st, comp = [v], []; seen.add(v.index)
    while st:
        a = st.pop(); comp.append(a)
        for e in a.link_edges:
            b = e.other_vert(a)
            if b.index not in seen: seen.add(b.index); st.append(b)
    if max(c.co.z for c in comp) > 0.03:     # 컵 테두리(z 0) 위로 솟은 섬 = 막대
        kill += comp
bmesh.ops.delete(bm, geom=kill, context="VERTS")
bm.to_mesh(me); bm.free(); me.update()
print("STICK_REMOVED verts", len(kill), flush=True)
p = bpy.data.objects.get("PROP_booth_pick")
if p:
    bpy.data.objects.remove(p, do_unlink=True); print("PICK_HOLDER_REMOVED", flush=True)
if "save" in sys.argv:
    bpy.ops.wm.save_mainfile(); print("NOSTICK_SAVED", flush=True)
