"""2D 리미티드 팔레트(시안2) 툰 재질 도구. BlenderMCP에서 exec(open(이 파일).read())로 불러 쓴다.

- toon(name, lit, mid=None, dark=None): 빛 받은 양에 따라 3단(어두움/중간/밝음) 색으로 끊어 칠하는 재질
- emit(name, color, strength): 광원(형광등, 전구, 불)용 발광 재질
- 색은 PAL의 HEX. 렌더 색 관리는 Standard(팔레트 HEX가 그대로 나오게).
"""
import bpy

PAL = {
    "ink": "#0B0D14",      # 남색 검정
    "dark": "#1E2129",
    "grey_d": "#3E424A",
    "grey": "#6E727A",
    "mid": "#8C918C",
    "light": "#BDBCB6",
    "off": "#EDEBE6",      # 미색 하이라이트
    "warm": "#F2A65A",     # 광원의 따뜻한 주황 (빛)
    "warm_d": "#C8703A",
    "warm_l": "#F8D2A8",
    "meat": "#E8907A",
    "meat_l": "#F6C9B8",
    "red": "#C23A2E",      # 카트 손잡이 같은 물건 고유색 (아주 작게만)
}

# 빛 받은 양(0~1) 경계: 이보다 작으면 어두움, 그 위는 중간, 그 위는 밝음
T_DARK, T_LIT = 0.06, 0.22


def hex_lin(h):
    h = h.lstrip("#")
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple((v / 12.92) if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4 for v in c) + (1.0,)


def col(c):
    return hex_lin(PAL.get(c, c)) if isinstance(c, str) else c


def mix_hex(a, b, t):
    a, b = col(a), col(b)
    return tuple(a[i] * (1 - t) + b[i] * t for i in range(3)) + (1.0,)


def toon(name, lit, mid=None, dark=None, t_dark=T_DARK, t_lit=T_LIT):
    lit = col(lit)
    mid = col(mid) if mid is not None else mix_hex(lit, "ink", 0.35)
    dark = col(dark) if dark is not None else mix_hex(lit, "ink", 0.72)
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); out.location = (900, 0)
    dif = nt.nodes.new("ShaderNodeBsdfDiffuse"); dif.location = (0, 0)
    dif.inputs["Color"].default_value = (1, 1, 1, 1)
    s2r = nt.nodes.new("ShaderNodeShaderToRGB"); s2r.location = (200, 0)
    bw = nt.nodes.new("ShaderNodeRGBToBW"); bw.location = (400, 0)
    ramp = nt.nodes.new("ShaderNodeValToRGB"); ramp.location = (550, 0)
    cr = ramp.color_ramp
    cr.interpolation = "CONSTANT"
    cr.elements[0].position = 0.0; cr.elements[0].color = dark
    cr.elements[1].position = t_dark; cr.elements[1].color = mid
    e = cr.elements.new(t_lit); e.color = lit
    em = nt.nodes.new("ShaderNodeEmission"); em.location = (750, 0)
    nt.links.new(dif.outputs[0], s2r.inputs[0])
    nt.links.new(s2r.outputs["Color"], bw.inputs[0])
    nt.links.new(bw.outputs[0], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], em.inputs["Color"])
    nt.links.new(em.outputs[0], out.inputs["Surface"])
    m.diffuse_color = lit
    m["toon"] = True
    return m


def emit(name, c, strength=1.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    em = nt.nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = col(c)
    em.inputs["Strength"].default_value = strength
    nt.links.new(em.outputs[0], out.inputs["Surface"])
    m.diffuse_color = col(c)
    return m


def setmat(ob, m):
    if ob.type not in ("MESH", "CURVE"):
        return
    ob.data.materials.clear()
    ob.data.materials.append(m)


def coll(name):
    c = bpy.data.collections.get(name)
    if c is None:
        c = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(c)
    return c


def box(name, loc, size, mat, collection="PROP", rot=(0, 0, 0)):
    """size = 전체 크기(m). 이미 있으면 지우고 다시 만든다."""
    old = bpy.data.objects.get(name)
    if old is not None:
        bpy.data.objects.remove(old, do_unlink=True)
    me = bpy.data.meshes.new(name)
    import bmesh
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= size[0]; v.co.y *= size[1]; v.co.z *= size[2]
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me)
    ob.location = loc
    ob.rotation_euler = rot
    coll(collection).objects.link(ob)
    me.materials.append(mat)
    return ob


def render_preview(path, cam="CAM_P1_hub", pct=25, samples=8):
    s = bpy.context.scene
    s.camera = bpy.data.objects[cam]
    keep = (s.render.resolution_percentage, s.eevee.taa_render_samples, s.render.filepath)
    s.render.resolution_percentage = pct
    s.eevee.taa_render_samples = samples
    s.render.filepath = path
    bpy.ops.render.render(write_still=True)
    s.render.resolution_percentage, s.eevee.taa_render_samples, s.render.filepath = keep
