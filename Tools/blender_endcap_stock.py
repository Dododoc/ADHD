"""진열대 끝 행사 매대 채우기 (12/11).

PROP_endcap_promo_L · _R은 물건 없는 회색 상자(1.4×1.0×2.1m)라 M2-1m에서 시식대로 걸어갈 때 빈 회색 판이 크게 보였음.
- 끝면(+y, 허브 · 시식대 쪽): 선반 판 4단 + 진열 상품(blender_shelf_goods.py의 LIB2_* 메시를 같이 씀)
- (옆면 포스터는 껐음: 옆면엔 이미 통로 상품이 있음)
이미 있으면 지우고 다시 만든다 (이름 PROP_endcapgood_*, PROP_endcapshelf_*, PROP_endcapposter_*).

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_endcap_stock.py -- save
"""
import bpy, bmesh, math, random, sys

PREFIX = ("PROP_endcapgood", "PROP_endcapshelf", "PROP_endcapposter")
LEVELS = (0.12, 0.55, 0.98, 1.41)     # 선반 판 윗면
DEPTH = 0.32                           # 판이 상자 앞으로 나온 길이
KINDS = {   # 종류: (폭, 높이, 쌓는 수) — blender_shelf_goods.KINDS의 크기와 같게
    "pet": (0.075, 0.26, 1), "can": (0.068, 0.125, 2), "carton": (0.075, 0.24, 1), "pack": (0.215, 0.122, 2),
    "cup": (0.11, 0.085, 3), "bag": (0.17, 0.25, 1), "cereal": (0.2, 0.29, 1), "flat": (0.24, 0.08, 3),
}
SHELF_KINDS = (("pack", "can"), ("pet", "carton"), ("cup", "flat"), ("bag", "cereal"))   # 아래에서 위로


def _mat(name, rgb):
    m = bpy.data.materials.get(name)
    if m: return m
    src = bpy.data.materials.get("TOON_warm")
    m = src.copy() if src else bpy.data.materials.new(name)
    m.name = name
    if m.node_tree:
        for n in m.node_tree.nodes:
            for s in n.inputs:
                if s.type == "RGBA" and s.name.lower().startswith(("color", "base color")):
                    s.default_value = (*rgb, 1.0)
    m.diffuse_color = (*rgb, 1.0)
    return m


def _box_obj(name, size, loc, mat, col):
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co.x *= size[0]; v.co.y *= size[1]; v.co.z *= size[2]
    bm.to_mesh(me); bm.free(); me.materials.append(mat)
    o = bpy.data.objects.new(name, me); o.location = loc; col.objects.link(o)
    return o


def _mesh(kind, rnd):
    ms = sorted(m.name for m in bpy.data.meshes if m.name.startswith(f"LIB2_{kind}_"))
    return bpy.data.meshes[rnd.choice(ms)] if ms else None


def stock(seed=11):
    for o in [o for o in bpy.data.objects if o.name.startswith(PREFIX)]:
        bpy.data.objects.remove(o, do_unlink=True)
    rnd = random.Random(seed)
    shelf_mat = bpy.data.materials.get("TOON_shelf")
    n = 0
    for side in ("L", "R"):
        box = bpy.data.objects[f"PROP_endcap_promo_{side}"]
        col = box.users_collection[0]
        bb = [box.matrix_world @ __import__("mathutils").Vector(c) for c in box.bound_box]
        x0, x1 = min(p.x for p in bb), max(p.x for p in bb); y1 = max(p.y for p in bb)
        xc, w = (x0 + x1) / 2, (x1 - x0)
        for li, top in enumerate(LEVELS):
            _box_obj(f"PROP_endcapshelf_{side}{li}", (w - 0.04, DEPTH, 0.025), (xc, y1 + DEPTH / 2, top - 0.0125), shelf_mat, col)
            kinds = SHELF_KINDS[li]
            x = x0 + 0.05
            k_i = 0
            while True:
                kind = kinds[k_i % len(kinds)]; k_i += 1
                kw, kh, stack = KINDS[kind]
                # 한 종류를 3~5개 이어서 (행사 매대처럼 같은 물건이 줄지어)
                for _ in range(rnd.randint(3, 5)):
                    if x + kw > x1 - 0.05: break
                    me = _mesh(kind, rnd)
                    if me is None: break
                    for row in range(2):            # 앞줄 · 뒷줄
                        for L in range(stack):
                            o = bpy.data.objects.new(f"PROP_endcapgood_{side}", me)
                            o.location = (x + kw / 2, y1 + DEPTH - 0.06 - row * 0.13, top + 0.001 + L * kh)
                            round_ = kind in ("pet", "can", "cup")
                            o.rotation_euler = (0, 0, rnd.uniform(0, 6.28) if round_ else -math.pi / 2 + rnd.uniform(-0.04, 0.04))
                            col.objects.link(o); n += 1
                    x += kw + 0.01
                else:
                    x += 0.03
                    continue
                break
        if False:     # 통로 옆면(+x) 포스터: 12/11 시험에서 옆면엔 이미 통로 상품이 있어 포스터가 상품 뒤에 가려짐 → 끔
            px = x1 + 0.006; yc = (min(p.y for p in bb) + y1) / 2
            _box_obj("PROP_endcapposter_L_frame", (0.006, 0.86, 1.06), (px, yc, 1.25), _mat("TOON_poster_cream", (0.93, 0.89, 0.80)), col)
            _box_obj("PROP_endcapposter_L", (0.008, 0.78, 0.98), (px + 0.002, yc, 1.25), _mat("TOON_poster_orange", (0.93, 0.42, 0.12)), col)
            _box_obj("PROP_endcapposter_L_band", (0.01, 0.78, 0.16), (px + 0.004, yc, 0.86), _mat("TOON_poster_cream", (0.93, 0.89, 0.80)), col)
            src = bpy.data.objects.get("PROP_pop_burst")
            if src:
                b = bpy.data.objects.new("PROP_endcapposter_L_burst", src.data); col.objects.link(b)
                b.location = (px + 0.012, yc, 1.42); b.rotation_euler = (0, 0, math.pi / 2); b.scale = (1.4, 1.4, 1.4)
    print("ENDCAP goods", n, flush=True)


if __name__ == "__main__":
    stock()
    if "save" in sys.argv:
        bpy.ops.wm.save_mainfile(); print("ENDCAP_SAVED", flush=True)
