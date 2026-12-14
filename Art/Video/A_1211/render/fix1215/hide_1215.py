# 12/15 다시 뽑기용 렌더: 사람 기둥(HIDE_ROOTS, 쉼표) · 1인칭 몸(FP_body: 다리)을 렌더에서 숨김. 저장하지 않음.
# blender -b <blend> --python hide_1215.py --python ../../check/fix1212/prev_cuts.py -- <cuts.json> <out> 100 <cut>   (HIDE_ARMS=1 같이)
import bpy, os
n = 0
names = [r for r in os.environ.get("HIDE_ROOTS", "").split(",") if r] + ["FP_body"]
for r in names:
    o = bpy.data.objects.get(r)
    if not o: print("HIDE_MISSING", r); continue
    for x in [o] + list(o.children_recursive):
        if x.animation_data:
            try: x.animation_data_clear()
            except Exception: pass
        x.hide_render = True; n += 1
print("HIDE_1215", n, names)
