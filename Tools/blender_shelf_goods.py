"""진열 상품을 실제 형태로: 선반의 상품 600개가 공유하는 LIB_* 메쉬를 바꾸면 전부 한 번에 바뀐다.

BlenderMCP에서 exec(open(이 파일).read()) 뒤 rebuild_lib()
LIB_bottle_dark : 간장·소스 병 (돌림체: 어깨와 목, 뚜껑, 라벨)
LIB_bottle_off  : 페트 음료 (홈이 있는 몸통, 뚜껑, 라벨 띠)
LIB_jar         : 유리 병조림 (뚜껑, 라벨)
LIB_bag         : 과자 봉지 (볼록한 베개 모양, 위아래 접합부, 앞 그림)
LIB_box         : 시리얼·과자 상자 (둥근 모서리, 앞 그림 창)
LIB_box_warm    : 같은 상자, 다른 색
원점 = 바닥 가운데, 앞 = -x (선반 바깥쪽을 보게 진열됨). 기존 진열은 x방향 앞뒤로 놓였으므로 앞면을 ±x 양쪽에 둔다.
"""
import bpy, bmesh, math

exec(open(__import__("os").path.join(__import__("os").path.dirname(bpy.data.filepath), "..", "..", "..", "Tools", "blender_toon_lib.py"), encoding="utf-8").read())


def _lathe(bm, prof, seg, mi):
    """prof: [(r, z)] 아래에서 위로. 돌림체를 bm에 더한다."""
    rings = []
    for r, z in prof:
        rings.append([bm.verts.new((r * math.cos(2 * math.pi * i / seg), r * math.sin(2 * math.pi * i / seg), z)) for i in range(seg)])
    for a, b in zip(rings, rings[1:]):
        for i in range(seg):
            f = bm.faces.new((a[i], a[(i + 1) % seg], b[(i + 1) % seg], b[i])); f.material_index = mi; f.smooth = True
    f = bm.faces.new(rings[0][::-1]); f.material_index = mi
    f = bm.faces.new(rings[-1]); f.material_index = mi


def _box(bm, size, center, mi, smooth=False):
    r = bmesh.ops.create_cube(bm, size=1.0)
    for v in r["verts"]:
        v.co.x = v.co.x * size[0] + center[0]; v.co.y = v.co.y * size[1] + center[1]; v.co.z = v.co.z * size[2] + center[2]
    for f in bm.faces:
        if all(v in r["verts"] for v in f.verts):
            f.material_index = mi; f.smooth = smooth


def _set(name, bm, mats, bevel=0.0):
    me = bpy.data.meshes.get(name)
    if me is None:
        me = bpy.data.meshes.new(name)
    if bevel:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=2, affect="EDGES", clamp_overlap=True)
    # 재질 칸을 먼저 채운 뒤 메쉬를 쓴다: 나중에 materials.clear()를 하면 면마다 준 재질 번호가 모두 0으로 돌아가 라벨 · 뚜껑 색이 사라진다 (12/7에 발견)
    me.materials.clear()
    for m in mats:
        me.materials.append(m)
    bm.to_mesh(me); bm.free()
    return me


def rebuild_lib():
    M = bpy.data.materials
    ink = M.get("TOON_ink"); off = M.get("TOON_off"); warm = M.get("TOON_warm"); warml = M.get("TOON_warm_l")
    dark = M.get("TOON_bottle_dark") or M.get("TOON_dark"); light = M.get("TOON_light")
    red = M.get("TOON_red") or warm
    # 간장·소스 병: 둥근 어깨와 가는 목
    bm = bmesh.new()
    _lathe(bm, [(0.0, 0.0), (0.038, 0.0), (0.042, 0.01), (0.042, 0.13), (0.036, 0.16), (0.017, 0.185), (0.015, 0.215), (0.0, 0.215)], 20, 0)
    _lathe(bm, [(0.0, 0.212), (0.018, 0.212), (0.018, 0.24), (0.0, 0.24)], 16, 1)
    _lathe(bm, [(0.0, 0.035), (0.0428, 0.035), (0.0428, 0.105), (0.0, 0.105)], 20, 2)
    _set("LIB_bottle_dark", bm, [dark, red, warml])
    # 페트 음료: 홈이 있는 몸통
    bm = bmesh.new()
    prof = [(0.0, 0.0), (0.034, 0.0), (0.037, 0.012)]
    for k in range(6):
        z = 0.02 + k * 0.022; prof += [(0.038, z), (0.034, z + 0.008), (0.038, z + 0.016)]
    prof += [(0.036, 0.16), (0.016, 0.205), (0.014, 0.215), (0.0, 0.215)]
    _lathe(bm, prof, 20, 0)
    _lathe(bm, [(0.0, 0.212), (0.016, 0.212), (0.016, 0.235), (0.0, 0.235)], 16, 1)
    _lathe(bm, [(0.0, 0.07), (0.0385, 0.07), (0.0385, 0.12), (0.0, 0.12)], 20, 2)
    _set("LIB_bottle_off", bm, [light, warm, off])
    # 병조림
    bm = bmesh.new()
    _lathe(bm, [(0.0, 0.0), (0.042, 0.0), (0.046, 0.01), (0.046, 0.11), (0.04, 0.122), (0.0, 0.122)], 20, 0)
    _lathe(bm, [(0.0, 0.12), (0.043, 0.12), (0.043, 0.148), (0.0, 0.148)], 20, 1)
    _lathe(bm, [(0.0, 0.03), (0.0465, 0.03), (0.0465, 0.09), (0.0, 0.09)], 20, 2)
    _set("LIB_jar", bm, [warml, ink, off])
    # 과자 봉지: 베개 모양 (가운데가 볼록, 위아래가 납작한 접합부)
    bm = bmesh.new()
    nx, nz = 6, 10; W, H, T = 0.13, 0.2, 0.06
    grid = {}
    for side in (-1, 1):
        for i in range(nx + 1):
            for j in range(nz + 1):
                u = i / nx * 2 - 1; v = j / nz
                puff = T / 2 * math.cos(u * math.pi / 2) * math.sin(v * math.pi) ** 0.6
                grid[(side, i, j)] = bm.verts.new((side * max(puff, 0.002), u * W / 2, 0.012 + v * (H - 0.024)))
    for side in (-1, 1):
        for i in range(nx):
            for j in range(nz):
                vs = [grid[(side, i, j)], grid[(side, i + 1, j)], grid[(side, i + 1, j + 1)], grid[(side, i, j + 1)]]
                f = bm.faces.new(vs if side > 0 else vs[::-1]); f.smooth = True
                f.material_index = 1 if (0.35 < j / nz < 0.75 and 2 <= i <= 4) else 0
    for i in range(nx):
        for j in (0, nz):
            f = bm.faces.new((grid[(-1, i, j)], grid[(-1, i + 1, j)], grid[(1, i + 1, j)], grid[(1, i, j)])); f.material_index = 0
    for j in range(nz):
        for i in (0, nx):
            f = bm.faces.new((grid[(-1, i, j)], grid[(-1, i, j + 1)], grid[(1, i, j + 1)], grid[(1, i, j)])); f.material_index = 0
    _box(bm, (0.012, W, 0.014), (0, 0, 0.007), 2); _box(bm, (0.012, W, 0.014), (0, 0, H - 0.007), 2)
    bm.normal_update()
    _set("LIB_bag", bm, [warm, off, warml])
    # 상자 2종: 둥근 모서리, 앞뒤 그림 창
    for name, body, art in (("LIB_box", off, warm), ("LIB_box_warm", warm, off)):
        bm = bmesh.new()
        _box(bm, (0.17, 0.16, 0.22), (0, 0, 0.11), 0)
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.004, segments=2, affect="EDGES", clamp_overlap=True)
        for sx in (-1, 1):
            _box(bm, (0.002, 0.11, 0.09), (sx * 0.0855, 0, 0.12), 1)
            _box(bm, (0.002, 0.12, 0.025), (sx * 0.0855, 0, 0.195), 2)
        _set(name, bm, [body, art, ink])
    return "ok"


# ───────────────────────── 12/7: 진열 상품 다듬기 (종류 · 색 배합 · 구역별 진열 · 가격표) ─────────────────────────
# 예전: 6종류가 두 가지 색으로 길게 늘어서 있어 그림에서 무늬 없는 상자의 반복으로 보였다 (사용자: 로우폴리이고 디자인이 단순함).
# 지금: 14종류 × 색 배합 2~4개 = 상품 40여 개. 통로를 1.4~2.4m 구역(음료 / 소스 · 통조림 / 과자 · 면 / 생활용품)으로 나누고,
#       한 상품을 0.35~0.7m 폭으로 진열한다. 낮은 단은 뒷줄도 채우고, 가끔 한 개가 빠져 있고, 단 앞턱에 가격표가 붙는다.
# 실행 (저장은 하지 않음. 저장은 부르는 쪽에서):  exec(open(이 파일).read()); restock()
import random

PK = {  # 포장 색 (캠핑장 그림의 탁한 색 쪽). 재질 이름은 TOON_pk_<이름>
    "terra": "#C8703A", "amber": "#F2A65A", "cream": "#EDEBE6", "sand": "#F8D2A8", "navy": "#2F3E5C", "teal": "#4F7C7A",
    "sage": "#93A27C", "mustard": "#D8A848", "wine": "#8E3D3A", "char": "#3E424A", "kraft": "#B89468", "sky": "#A9BCC6",
    "brown": "#5E4232", "clear": "#C9CEC9",
}


def _pk(name):
    return bpy.data.materials.get("TOON_pk_" + name) or toon("TOON_pk_" + name, PK[name])


def _lathe_at(bm, prof, seg, mi, oy=0.0):
    n0 = len(bm.verts)
    _lathe(bm, prof, seg, mi)
    bm.verts.ensure_lookup_table()
    for v in bm.verts[n0:]:
        v.co.y += oy


def _disc(bm, r, x, z, mi, seg=14, ry=None):
    """±x 면에 붙는 둥근 그림 (타원은 ry)."""
    ry = ry or r
    vs = [bm.verts.new((x, ry * math.cos(2 * math.pi * i / seg), z + r * math.sin(2 * math.pi * i / seg))) for i in range(seg)]
    f = bm.faces.new(vs if x > 0 else vs[::-1]); f.material_index = mi


def _bevel_all(bm, off):
    bmesh.ops.bevel(bm, geom=list(bm.edges), offset=off, segments=2, affect="EDGES", clamp_overlap=True)


def _pillow(bm, W, H, T, art=lambda u, v: False):
    """봉지: 가운데가 볼록하고 위아래가 납작한 접합부. 몸통 0, 앞 그림 1, 접합부 2."""
    nx, nz = 6, 10; grid = {}
    for side in (-1, 1):
        for i in range(nx + 1):
            for j in range(nz + 1):
                u = i / nx * 2 - 1; v = j / nz
                puff = T / 2 * math.cos(u * math.pi / 2) * math.sin(v * math.pi) ** 0.6
                grid[(side, i, j)] = bm.verts.new((side * max(puff, 0.002), u * W / 2, 0.012 + v * (H - 0.024)))
    for side in (-1, 1):
        for i in range(nx):
            for j in range(nz):
                vs = [grid[(side, i, j)], grid[(side, i + 1, j)], grid[(side, i + 1, j + 1)], grid[(side, i, j + 1)]]
                f = bm.faces.new(vs if side > 0 else vs[::-1]); f.smooth = True
                f.material_index = 1 if art((i + 0.5) / nx, (j + 0.5) / nz) else 0
    for i in range(nx):
        for j in (0, nz):
            bm.faces.new((grid[(-1, i, j)], grid[(-1, i + 1, j)], grid[(1, i + 1, j)], grid[(1, i, j)]))
    for j in range(nz):
        for i in (0, nx):
            bm.faces.new((grid[(-1, i, j)], grid[(-1, i, j + 1)], grid[(1, i, j + 1)], grid[(1, i, j)]))
    _box(bm, (0.012, W, 0.014), (0, 0, 0.007), 2); _box(bm, (0.012, W, 0.014), (0, 0, H - 0.007), 2)
    bm.normal_update()


# 상품 모양. 원점 = 바닥 가운데, 앞면 = ±x 양쪽. 재질 칸: 0 몸통, 1 라벨 · 그림, 2 뚜껑 · 띠
def _m_sauce(bm):      # 간장 · 소스 병
    _lathe(bm, [(0.0, 0.0), (0.038, 0.0), (0.042, 0.01), (0.042, 0.13), (0.036, 0.16), (0.017, 0.185), (0.015, 0.215), (0.0, 0.215)], 20, 0)
    _lathe(bm, [(0.0, 0.212), (0.018, 0.212), (0.018, 0.24), (0.0, 0.24)], 16, 2)
    _lathe(bm, [(0.0, 0.035), (0.0428, 0.035), (0.0428, 0.105), (0.0, 0.105)], 20, 1)


def _m_pet(bm):        # 페트 음료
    prof = [(0.0, 0.0), (0.034, 0.0), (0.037, 0.012)]
    for k in range(6):
        z = 0.02 + k * 0.022; prof += [(0.038, z), (0.034, z + 0.008), (0.038, z + 0.016)]
    prof += [(0.036, 0.16), (0.016, 0.205), (0.014, 0.215), (0.0, 0.215)]
    _lathe(bm, prof, 20, 0)
    _lathe(bm, [(0.0, 0.212), (0.016, 0.212), (0.016, 0.235), (0.0, 0.235)], 16, 2)
    _lathe(bm, [(0.0, 0.07), (0.0385, 0.07), (0.0385, 0.12), (0.0, 0.12)], 20, 1)


def _m_jar(bm):        # 병조림
    _lathe(bm, [(0.0, 0.0), (0.042, 0.0), (0.046, 0.01), (0.046, 0.11), (0.04, 0.122), (0.0, 0.122)], 20, 0)
    _lathe(bm, [(0.0, 0.12), (0.043, 0.12), (0.043, 0.148), (0.0, 0.148)], 20, 2)
    _lathe(bm, [(0.0, 0.03), (0.0465, 0.03), (0.0465, 0.09), (0.0, 0.09)], 20, 1)


def _m_can(bm):        # 음료 캔
    _lathe(bm, [(0.0, 0.0), (0.027, 0.0), (0.033, 0.008), (0.033, 0.108), (0.028, 0.118), (0.028, 0.121), (0.0, 0.119)], 18, 0)
    _lathe(bm, [(0.0, 0.02), (0.0336, 0.02), (0.0336, 0.098), (0.0, 0.098)], 18, 1)
    _lathe(bm, [(0.0, 0.052), (0.0341, 0.052), (0.0341, 0.066), (0.0, 0.066)], 18, 2)


def _m_tin(bm):        # 납작한 통조림
    _lathe(bm, [(0.0, 0.0), (0.043, 0.0), (0.044, 0.003), (0.044, 0.041), (0.043, 0.044), (0.040, 0.044), (0.040, 0.041), (0.0, 0.041)], 20, 0)
    _lathe(bm, [(0.0, 0.007), (0.0446, 0.007), (0.0446, 0.037), (0.0, 0.037)], 20, 1)


def _m_carton(bm):     # 우유 · 주스 팩 (지붕 모양 윗부분)
    _box(bm, (0.07, 0.07, 0.165), (0, 0, 0.0825), 0)
    a = [bm.verts.new(p) for p in ((-0.035, -0.035, 0.165), (0.035, -0.035, 0.165), (0.035, 0.035, 0.165), (-0.035, 0.035, 0.165))]
    r0, r1 = bm.verts.new((0, -0.035, 0.198)), bm.verts.new((0, 0.035, 0.198))
    for vs in ((a[1], a[2], r1, r0), (a[3], a[0], r0, r1), (a[0], a[1], r0), (a[2], a[3], r1)):
        bm.faces.new(vs)
    _box(bm, (0.004, 0.07, 0.014), (0, 0, 0.204), 2)
    for sx in (-1, 1):
        _box(bm, (0.002, 0.052, 0.06), (sx * 0.0355, 0, 0.095), 1)
        _box(bm, (0.002, 0.07, 0.016), (sx * 0.0355, 0, 0.03), 2)
    bm.normal_update()


def _m_cup(bm):        # 컵라면
    _lathe(bm, [(0.0, 0.0), (0.036, 0.0), (0.047, 0.1), (0.05, 0.104), (0.0, 0.104)], 20, 0)
    _lathe(bm, [(0.0, 0.03), (0.0399, 0.03), (0.0449, 0.075), (0.0, 0.075)], 20, 1)
    _lathe(bm, [(0.0, 0.103), (0.0508, 0.103), (0.0508, 0.111), (0.0, 0.111)], 20, 2)


def _m_slim(bm):       # 좁고 높은 상자 (면 · 차)
    _box(bm, (0.05, 0.09, 0.2), (0, 0, 0.1), 0); _bevel_all(bm, 0.003)
    for sx in (-1, 1):
        _box(bm, (0.002, 0.068, 0.075), (sx * 0.0255, 0, 0.125), 1)
        _box(bm, (0.002, 0.09, 0.02), (sx * 0.0255, 0, 0.04), 2)


def _m_flat(bm):       # 낮고 넓은 상자 (과자)
    _box(bm, (0.07, 0.2, 0.125), (0, 0, 0.0625), 0); _bevel_all(bm, 0.004)
    for sx in (-1, 1):
        _disc(bm, 0.04, sx * 0.0358, 0.066, 1, ry=0.07)
        _box(bm, (0.002, 0.2, 0.016), (sx * 0.0355, 0, 0.112), 2)


def _m_cereal(bm):     # 시리얼 상자
    _box(bm, (0.07, 0.16, 0.24), (0, 0, 0.12), 0); _bevel_all(bm, 0.004)
    for sx in (-1, 1):
        _disc(bm, 0.05, sx * 0.0358, 0.105, 1)
        _box(bm, (0.002, 0.13, 0.03), (sx * 0.0355, 0, 0.205), 2)


def _m_bag(bm):        # 과자 봉지
    _pillow(bm, 0.13, 0.2, 0.06, lambda u, v: 0.35 < v < 0.75 and 0.3 < u < 0.7)


def _m_pouch(bm):      # 세워 두는 지퍼 봉지
    _pillow(bm, 0.11, 0.17, 0.045, lambda u, v: False)
    for sx in (-1, 1):
        _disc(bm, 0.028, sx * 0.0235, 0.075, 1)
        _box(bm, (0.004, 0.11, 0.012), (sx * 0.004, 0, 0.142), 2)


def _m_jug(bm):        # 세제 통 (옆으로 치우친 목과 손잡이)
    _box(bm, (0.08, 0.125, 0.19), (0, 0, 0.095), 0); _bevel_all(bm, 0.012)
    _lathe_at(bm, [(0.0, 0.185), (0.02, 0.185), (0.017, 0.215), (0.0, 0.215)], 14, 0, oy=-0.03)
    _lathe_at(bm, [(0.0, 0.212), (0.022, 0.212), (0.022, 0.242), (0.0, 0.242)], 14, 2, oy=-0.03)
    _box(bm, (0.02, 0.05, 0.016), (0, 0.035, 0.212), 0); _box(bm, (0.02, 0.016, 0.03), (0, 0.054, 0.197), 0)
    for sx in (-1, 1):
        _box(bm, (0.002, 0.09, 0.085), (sx * 0.0405, 0, 0.09), 1)


def _m_pack(bm):       # 캔 6개 묶음
    _box(bm, (0.14, 0.21, 0.03), (0, 0, 0.015), 2)
    n0 = len(bm.verts)
    for ix in (-1, 1):
        for iy in (-1, 0, 1):
            k = len(bm.verts)
            _lathe(bm, [(0.0, 0.006), (0.032, 0.006), (0.032, 0.112), (0.027, 0.122), (0.0, 0.122)], 12, 0)
            _lathe(bm, [(0.0, 0.035), (0.0326, 0.035), (0.0326, 0.1), (0.0, 0.1)], 12, 1)
            bm.verts.ensure_lookup_table()
            for v in bm.verts[k:]:
                v.co.x += ix * 0.034; v.co.y += iy * 0.068


# 이름: (모양, 폭 y, 깊이 x, 높이, 쌓는 층 수, 색 배합들 (몸통, 라벨, 뚜껑))
KINDS = {
    "sauce":  (_m_sauce, 0.086, 0.086, 0.24, 1, [("brown", "cream", "wine"), ("char", "mustard", "char"), ("wine", "sand", "cream"), ("brown", "sage", "mustard")]),
    "pet":    (_m_pet, 0.078, 0.078, 0.235, 1, [("clear", "teal", "cream"), ("clear", "terra", "terra"), ("sand", "sage", "sage"), ("clear", "navy", "navy")]),
    "jar":    (_m_jar, 0.094, 0.094, 0.148, 1, [("sand", "cream", "char"), ("wine", "cream", "mustard"), ("sage", "sand", "char")]),
    "can":    (_m_can, 0.068, 0.068, 0.121, 2, [("clear", "navy", "cream"), ("clear", "terra", "sand"), ("clear", "sage", "cream"), ("char", "mustard", "amber")]),
    "tin":    (_m_tin, 0.09, 0.09, 0.044, 3, [("clear", "teal", "cream"), ("clear", "wine", "cream"), ("clear", "mustard", "cream")]),
    "carton": (_m_carton, 0.072, 0.072, 0.21, 1, [("cream", "sky", "navy"), ("cream", "sage", "sage"), ("sand", "terra", "terra")]),
    "cup":    (_m_cup, 0.102, 0.102, 0.111, 2, [("cream", "terra", "sand"), ("cream", "wine", "char"), ("sand", "mustard", "cream")]),
    "slim":   (_m_slim, 0.094, 0.052, 0.2, 1, [("mustard", "cream", "char"), ("teal", "sand", "cream"), ("kraft", "cream", "wine")]),
    "flat":   (_m_flat, 0.205, 0.072, 0.125, 2, [("navy", "sand", "amber"), ("kraft", "cream", "wine"), ("wine", "sand", "cream")]),
    "cereal": (_m_cereal, 0.165, 0.072, 0.24, 1, [("amber", "cream", "wine"), ("cream", "terra", "navy"), ("sage", "sand", "cream"), ("sky", "cream", "navy")]),
    "bag":    (_m_bag, 0.134, 0.062, 0.2, 1, [("terra", "cream", "sand"), ("mustard", "char", "cream"), ("teal", "sand", "cream"), ("wine", "sand", "sand")]),
    "pouch":  (_m_pouch, 0.114, 0.048, 0.17, 1, [("kraft", "cream", "char"), ("sage", "cream", "cream"), ("navy", "amber", "cream")]),
    "jug":    (_m_jug, 0.13, 0.082, 0.242, 1, [("sky", "cream", "navy"), ("cream", "teal", "teal"), ("amber", "cream", "wine")]),
    "pack":   (_m_pack, 0.215, 0.142, 0.122, 1, [("clear", "navy", "kraft"), ("clear", "terra", "kraft")]),
}
ZONES = {  # 구역: 그 구역에 놓이는 종류와 비중
    "drink": {"pet": 4, "can": 4, "carton": 3, "pack": 2},
    "sauce": {"sauce": 4, "jar": 3, "tin": 3, "slim": 1},
    "snack": {"bag": 4, "pouch": 2, "flat": 3, "cereal": 3, "cup": 3},
    "home":  {"jug": 4, "slim": 2, "pouch": 1, "cereal": 1},
}
LEVELS = (0.15, 0.55, 0.95, 1.35, 1.75)      # 선반 판 윗면 높이
ROWS = {-1: (-8.4, 1.55), 1: (-8.4, 2.55)}   # 통로 왼쪽 · 오른쪽 선반의 y 범위
X_FRONT, X_BACK, X_LIP = 1.565, 1.695, 1.438


def build_products():
    """상품 메쉬를 만든다 (LIB2_<종류>_<번호>). 이미 있으면 다시 만들어 덮어쓴다."""
    out = {}
    for kind, (fn, w, d, h, stack, ways) in KINDS.items():
        for i, way in enumerate(ways):
            bm = bmesh.new(); fn(bm)
            out[(kind, i)] = _set(f"LIB2_{kind}_{i}", bm, [_pk(c) for c in way])
    return out


def restock(seed=7):
    """통로 양옆 선반의 상품을 전부 다시 놓는다. 같은 seed면 같은 결과."""
    rnd = random.Random(seed)
    meshes = build_products()
    col = bpy.data.collections["PROP_shelfgoods"]
    for o in list(col.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    tag_me = bpy.data.meshes.get("LIB2_pricetag")
    if tag_me is None:
        bm = bmesh.new(); _box(bm, (0.003, 0.05, 0.028), (0, 0, 0), 0); _box(bm, (0.0032, 0.018, 0.012), (0, -0.012, 0.004), 1)
        tag_me = _set("LIB2_pricetag", bm, [_pk("cream"), _pk("amber")])
    n = {"item": 0, "tag": 0}

    def put(me, x, y, z, yaw=0.0, name="PROP_good"):
        ob = bpy.data.objects.new(name, me); ob.location = (x, y, z); ob.rotation_euler = (0, 0, yaw); col.objects.link(ob)

    def pick(table, avoid):
        ks = [k for k in table if k != avoid] or list(table)
        return rnd.choices(ks, weights=[table[k] for k in ks])[0]

    for side, (y0, y1) in ROWS.items():
        # 구역 나누기
        zones, y, last = [], y0, None
        while y < y1 - 0.2:
            zn = pick({k: 1 for k in ZONES}, last); ln = rnd.uniform(1.4, 2.4)
            zones.append((y, min(y + ln, y1), zn)); y += ln; last = zn
        for li, top in enumerate(LEVELS):
            head = 0.33 if li < len(LEVELS) - 1 else 0.5              # 위 선반까지의 여유
            for za, zb, zn in zones:
                y, lastk = za + 0.03, None
                while y < zb - 0.05:
                    table = dict(ZONES[zn])
                    if li == 0:                                       # 맨 아래 단: 무겁고 큰 것
                        for k in ("pack", "jug", "cereal"):
                            if k in table: table[k] *= 3
                    if li >= 3:                                       # 높은 단: 묶음 · 통은 올리지 않음
                        for k in ("pack", "jug"):
                            table.pop(k, None)
                    kind = pick(table, lastk); lastk = kind
                    fn, w, d, h, stack, ways = KINDS[kind]
                    me = meshes[(kind, rnd.randrange(len(ways)))]
                    count = max(2, min(7, round(rnd.uniform(0.35, 0.7) / w)))
                    layers = min(stack, int(head / h)) if stack > 1 else 1
                    round_ = kind in ("sauce", "pet", "jar", "can", "tin", "cup")
                    put(tag_me, side * X_LIP, y + w / 2 + 0.01, top + 0.02, 0.0, "PROP_goodtag"); n["tag"] += 1
                    for c in range(count):
                        yc = y + w / 2
                        if yc + w / 2 > zb: break
                        gone = rnd.random() < 0.05                    # 누가 집어 간 자리
                        for L in range(layers):
                            if gone and L == layers - 1: continue
                            yaw = rnd.uniform(0, 6.28) if round_ else rnd.uniform(-0.05, 0.05)
                            put(me, side * (X_FRONT + (d - 0.07) * 0.3), yc + rnd.uniform(-0.003, 0.003), top + 0.001 + L * h, yaw); n["item"] += 1
                        if li <= 2 and d <= 0.11:                     # 낮은 단은 위에서 내려다보이므로 뒷줄도 채움
                            for L in range(layers):
                                put(me, side * X_BACK, yc, top + 0.001 + L * h, rnd.uniform(0, 6.28) if round_ else 0.0); n["item"] += 1
                        y += w + 0.008
                    y += 0.02
    return n
