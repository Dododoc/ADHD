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
    bm.to_mesh(me); bm.free()
    me.materials.clear()
    for m in mats:
        me.materials.append(m)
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
