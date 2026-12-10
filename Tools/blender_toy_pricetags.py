"""장난감 섬의 모든 상자 위 선반 끝에 가격표를 붙인다 (12/9, 사용자 메모 M5-2 m_pricey: 가격표는 모든 장난감에 있어야 하고, 집을 때 사라졌다 나타나면 안 됨).
원래 있던 PROP_toy_pricetag(상자 2 위) 한 장을 본떠 상자마다 복제 (태그 · 막대 · 표시 세 조각). 글자는 없음 (가격 글자는 Unity가 얹음).
이미 있으면 지우고 다시 만든다. 레이아웃을 저장한다.
  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_toy_pricetags.py
"""
import bpy, os
from mathutils import Vector

SRC = ["PROP_toy_pricetag", "PROP_toy_pricetag_bar", "PROP_toy_pricetag_mark"]
for o in [o for o in bpy.data.objects if o.name.startswith("PROP_toy_pricetag_box")]:
    bpy.data.objects.remove(o, do_unlink=True)
src = [bpy.data.objects[n] for n in SRC]
def wb(o):
    cs = [o.matrix_world @ Vector(c) for c in o.bound_box]
    return [min(c[i] for c in cs) for i in range(3)], [max(c[i] for c in cs) for i in range(3)]
t0, t1 = wb(src[0]); tcx = (t0[0] + t1[0]) / 2; tz = t0[2]          # 원본 태그: 상자 2 가운데, 위 선반 끝 (z 0.50~0.57)
b0, b1 = wb(bpy.data.objects["PROP_toy_box_2"]); bcx = (b0[0] + b1[0]) / 2
dx0 = tcx - bcx
# 줄마다 위 선반 끝 높이: 0줄(바닥 선반) → 0.5, 1줄 → 0.95, 2줄 → 1.36 (위판 1.40 아래)
ROWZ = {0: 0.0, 1: 0.45, 2: 0.86}
n = 0
for o in bpy.data.objects:
    if not o.name.startswith("PROP_toy_box_") or o.name == "PROP_toy_box_2":
        continue
    a, b = wb(o); cx = (a[0] + b[0]) / 2
    row = 0 if a[2] < 0.3 else (1 if a[2] < 0.8 else 2)
    i = o.name.split("_")[-1]
    for s in src:
        c = s.copy(); c.name = f"PROP_toy_pricetag_box{i}_{s.name.split('_')[-1]}"
        for col in s.users_collection: col.objects.link(c)
        c.location = s.location + Vector((cx - bcx, 0, ROWZ[row]))
        n += 1
bpy.ops.wm.save_mainfile()
b1p = bpy.data.filepath + "1"
if os.path.exists(b1p): os.remove(b1p)
print("PRICETAGS", n)
