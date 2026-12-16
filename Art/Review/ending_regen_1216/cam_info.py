import bpy
s=bpy.context.scene; c=s.camera
print("CAM", c.name, "parent", c.parent.name if c.parent else None, "mode", c.rotation_mode, "constraints", [x.type for x in c.constraints], "anim", bool(c.animation_data and c.animation_data.action))
for f in (4992, 5030, 5063):
    s.frame_set(f); print("F", f, tuple(round(v,3) for v in c.matrix_world.translation), tuple(round(v,3) for v in c.matrix_world.to_euler()))
for n in ("CHR_friend_b","CHR_friend","CHR_friend_c","CHR_minsu"):
    o=bpy.data.objects.get(n); print("OBJ", n, bool(o), o and [ch.name for ch in o.children][:6])
print([o.name for o in bpy.data.objects if o.name.startswith(("CHR_","PILLAR_"))][:40])
