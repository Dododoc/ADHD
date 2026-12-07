"""라면 시식대 물건 자리 다시 잡기 (12/8 오후, 사용자 메모: 라면과 안내판이 겹침 · 직원 몸이 시식대에 끼어 있음).
물체를 옮기기만 하고 재질은 건드리지 않는다. 옮긴 뒤 시식대 위 물건끼리 겹치는지 출력하고 레이아웃 파일을 저장한다.

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_booth_layout_fix.py

시식대 윗판: x -3.25~-1.95, y 4.4~5.2 (손님은 -y 쪽)
  냄비 · 버너(왼쪽)  그대로
  시식 컵 4개(앞줄)  그대로 (M2-1b가 PROP_booth_cuppkg0을 집음)
  이젤 안내판        앞 오른쪽(라면 묶음 자리) → 뒷줄 가운데 (냄비와 라면 사이)
  라면 묶음 3개      → 뒷줄 오른쪽 (x -2.12, y 4.88). 컷 파일의 from도 같이 바꿈
  이쑤시개 통        → 앞 오른쪽 모서리
  직원               → 0.45m 뒤로 (카운터 밖, 냄비 쪽을 보는 옆 · 뒷모습 그대로)
"""
import bpy
from mathutils import Vector

MOVES = {   # 물체 이름 앞부분: 옮길 거리 (x, y, z)
    "PROP_booth_easel_": Vector((-0.24, 0.29, 0.0)),   # (처음 -0.30은 냄비 손잡이와 겹쳐 -0.24로)
    "PROP_booth_ramen_": Vector((0.12, 0.20, 0.0)),
    "PROP_booth_pick": Vector((0.25, -0.45, 0.0)),
}
STAFF = ("CHR_staff_sample", Vector((0.0, 0.45, 0.0)))


def _bb(o):
    ms = [o] + [c for c in o.children_recursive]
    pts = [m.matrix_world @ Vector(b) for m in ms if m.type == "MESH" for b in m.bound_box]
    return (min(p.x for p in pts), max(p.x for p in pts), min(p.y for p in pts), max(p.y for p in pts), min(p.z for p in pts), max(p.z for p in pts)) if pts else None


def main():
    if bpy.data.objects.get("PROP_booth_ramen_0") and bpy.data.objects["PROP_booth_ramen_0"].get("moved_1208"):
        print("BOOTH_FIX already"); return
    for o in bpy.data.objects:
        for pre, d in MOVES.items():
            if o.name.startswith(pre) and o.parent is None:
                o.location = o.location + d
    s = bpy.data.objects[STAFF[0]]; s.location = s.location + STAFF[1]
    bpy.data.objects["PROP_booth_ramen_0"]["moved_1208"] = 1
    bpy.context.view_layer.update()
    # 겹침 확인: 시식대 위 물건 묶음끼리 (같은 묶음 안은 빼고)
    groups = {"easel": "PROP_booth_easel_", "ramen": "PROP_booth_ramen_", "cup": "PROP_booth_cuppkg", "pick": "PROP_booth_pick",
              "pot": "PROP_booth_pot", "burner": "PROP_booth_burner", "staff": "CHR_staff_sample", "counter": "PROP_booth_counter"}
    box = {}
    for g, pre in groups.items():
        bbs = [_bb(o) for o in bpy.data.objects if o.name.startswith(pre) and o.parent is None and not o.hide_render]
        bbs = [b for b in bbs if b]
        box[g] = tuple(f(v[i] for v in bbs) for i, f in enumerate((min, max, min, max, min, max)))
        print("BOX", g, [round(v, 2) for v in box[g]])
    ks = list(box)
    for i in range(len(ks)):
        for j in range(i + 1, len(ks)):
            a, b = box[ks[i]], box[ks[j]]
            ov = [min(a[k + 1], b[k + 1]) - max(a[k], b[k]) for k in (0, 2, 4)]
            if all(v > 0.005 for v in ov) and "counter" not in (ks[i], ks[j]) or ("staff" in (ks[i], ks[j]) and all(v > 0.005 for v in ov)):
                print("OVERLAP", ks[i], ks[j], [round(v, 3) for v in ov])
    bpy.ops.wm.save_mainfile()
    print("BOOTH_FIX saved")


main()
