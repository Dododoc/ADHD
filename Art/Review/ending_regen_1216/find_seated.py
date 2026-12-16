import bpy
s=bpy.context.scene; s.frame_set(6330)
names=[o.name for o in bpy.data.objects if any(k in o.name.lower() for k in ("pillar","sit","seat","friend","chr_","person","ppl","guest"))]
print("NAMES", names)
cam=s.camera
for o in bpy.data.objects:
    if o.type=='MESH' and not o.hide_render and ("PILLAR" in o.name or "seat" in o.name.lower() or "sit" in o.name.lower()):
        print("VIS", o.name, tuple(round(v,2) for v in o.matrix_world.translation), o.parent.name if o.parent else None)
