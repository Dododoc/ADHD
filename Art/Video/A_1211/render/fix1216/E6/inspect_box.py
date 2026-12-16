import bpy
from mathutils import Vector
s=bpy.context.scene; c=s.camera
s.frame_set(6324+72)
cam=c.matrix_world.translation.copy()
print("CAMPOS", tuple(round(v,3) for v in cam), "fwd", tuple(round(v,3) for v in (c.matrix_world.to_3x3()@Vector((0,0,-1)))))
rows=[]
for o in bpy.data.objects:
    if o.type!='MESH' or o.hide_render: continue
    bb=[o.matrix_world@Vector(v) for v in o.bound_box]
    ctr=sum(bb,Vector())/8; d=(ctr-cam).length
    if d<2.5: rows.append((d,o.name,o.parent.name if o.parent else None,tuple(round(min(p[i] for p in bb),3) for i in range(3)),tuple(round(max(p[i] for p in bb),3) for i in range(3))))
for r in sorted(rows)[:40]: print("NEAR", round(r[0],2), r[1], r[2], r[3], r[4])
