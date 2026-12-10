"""카트 속 물건이 철망 바구니 밖으로 튀어나오는지 검사하고, 튀어나온 것을 안으로 밀어 넣는다 (12/9).

바구니 안쪽 (PROP_cart_basket 정점에서 잼): 밑면 z 0.49에서 x ±0.235 · y 0.108~0.887, 위(z 0.98)로 갈수록 x ±0.28 · y 0~0.95로 넓어짐.
대상: 카트 자식 PROP_cartpre_* · PROP_cartgood_* · PROP_cartvar*_* (숨겨 둔 결과별 물건 포함).

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_cart_inside.py            검사만
  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_cart_inside.py -- --fix   좌우 · 앞뒤로 밀어 넣고 저장
같은 이름의 _c · _m · _t처럼 한 물건의 조각은 앞부분(예: PROP_cartvar_beer0)이 같으면 같이 움직인다.
"""
import bpy, sys
from collections import defaultdict

MARGIN = 0.004
LIFT = {"PROP_cartvar_beer_gift": 0.08}   # 보냉백: 왼쪽 벽 쪽은 쌈 봉지가 있어 안으로 밀면 겹침 → 쌈 위에 올려 둠


def bounds(z):
    t = max(0.0, min(1.0, (z - 0.49) / 0.49))
    return 0.235 + 0.045 * t, 0.108 * (1 - t), 0.887 + 0.063 * t


def rel(o, c):
    return o.matrix_parent_inverse @ o.matrix_basis if o.parent == c else c.matrix_world.inverted() @ o.matrix_world


def group_key(name):
    for suf in ("_c", "_m", "_t", "_b", "_cap", "_lab", "_handle", "_lid", "_end", "_sleeve", "_leaf", "_bag"):
        if name.endswith(suf): return name[: -len(suf)]
    return name


def scan(c):
    groups = defaultdict(list)
    for o in c.children:
        if o.type == "MESH" and o.name.startswith(("PROP_cartpre", "PROP_cartgood", "PROP_cartvar")):
            groups[group_key(o.name)].append(o)
    res = {}
    for k, objs in groups.items():
        dz = LIFT.get(k, 0.0)
        need = [0.0, 0.0]; worst = 0.0   # 밀어야 할 x, y
        for o in objs:
            m = rel(o, c)
            for v in o.data.vertices:
                p = m @ v.co; w, y0, y1 = bounds(p.z + dz)
                if p.x > w: need[0] = min(need[0], w - p.x)
                if p.x < -w: need[0] = max(need[0], -w - p.x)
                if p.y < y0: need[1] = max(need[1], y0 - p.y)
                if p.y > y1: need[1] = min(need[1], y1 - p.y)
                worst = max(worst, abs(p.x) - w, y0 - p.y, p.y - y1)
        res[k] = (objs, need, worst, dz)
    return res


c = bpy.data.objects["PROP_cart"]
fix = "--fix" in sys.argv
for k, (objs, need, worst, dz) in sorted(scan(c).items()):
    if worst > 0.003 or (fix and dz):
        print("OUT" if worst > 0.003 else "LIFT", k, f"{worst * 100:.1f}cm", "push", [round(v, 3) for v in need], flush=True)
        if fix:
            sx = need[0] + (MARGIN if need[0] > 0 else -MARGIN if need[0] < 0 else 0)
            sy = need[1] + (MARGIN if need[1] > 0 else -MARGIN if need[1] < 0 else 0)
            for o in objs:   # 부모(카트) 기준으로 옮김
                o.location.x += sx; o.location.y += sy; o.location.z += dz
            LIFT.pop(k, None)
if fix:
    bpy.context.view_layer.update()
    left = [k for k, v in scan(c).items() if v[2] > 0.003]
    print("INSIDE_LEFT", left)
    bpy.ops.wm.save_mainfile()
print("INSIDE_DONE")
