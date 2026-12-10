"""자리 표시용 사람(마네킹)을 만든다. 위치·키·방향·자세만 정하는 용도이고, 이미지 생성 때 캐릭터 레퍼런스로 바꾼다.

BlenderMCP에서 exec(open(이 파일).read()) 뒤
  mannequin("staff_butcher", x, y, face_deg, h=1.72, role="staff", pose="stand")
face_deg: 0 = +y 방향을 봄 (허브 카메라에 등을 보임), 90 = -x 방향, -90 = +x 방향
role: None(손님) / "staff"(모자 + 앞치마)     pose: "stand" / "push"(카트 미는 팔) / "work"(두 팔을 앞으로 내밈)
"""
import bpy, bmesh, math

exec(open(__import__("os").path.join(__import__("os").path.dirname(bpy.data.filepath), "..", "..", "..", "Tools", "blender_toon_lib.py"), encoding="utf-8").read())


def _ell(name, loc, size, mat, root, rot=(0, 0, 0)):
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=0.5)
    for v in bm.verts:
        v.co.x *= size[0]; v.co.y *= size[1]; v.co.z *= size[2]
    for f in bm.faces:
        f.smooth = True
    bm.to_mesh(me); bm.free(); me.materials.append(mat)
    o = bpy.data.objects.new(name, me); coll("CHR").objects.link(o)
    o.location = loc; o.rotation_euler = rot; o.parent = root
    return o


def mannequin(name, x, y, face_deg, h=1.68, role=None, pose="stand"):
    old = bpy.data.objects.get("CHR_" + name)
    if old:
        for c in list(old.children_recursive):
            bpy.data.objects.remove(c, do_unlink=True)
        bpy.data.objects.remove(old, do_unlink=True)
    body = toon("TOON_mannequin", "#B4B6BB", "#74777E", "#3A3D45")
    dark = toon("TOON_mannequin_dark", "#4A4D55", "#2A2C33", "#14151A")
    light = toon("TOON_mannequin_light", "#EDEBE6", "#A9A8A3", "#55565A")
    root = bpy.data.objects.new("CHR_" + name, None); coll("CHR").objects.link(root)
    root.location = (x, y, 0); root.rotation_euler.z = math.radians(face_deg); k = h / 1.68; root.scale = (k, k, k)
    root["placeholder"] = "자리 표시용 사람. 이미지 생성 때 캐릭터로 바꿈"
    p = "CHR_%s_" % name; R = math.radians
    _ell(p + "head", (0, 0.01, 1.56), (0.19, 0.22, 0.25), body, root)
    _ell(p + "neck", (0, 0, 1.41), (0.1, 0.1, 0.14), body, root)
    _ell(p + "chest", (0, 0, 1.17), (0.4, 0.23, 0.5), body, root)
    _ell(p + "hips", (0, 0, 0.9), (0.36, 0.23, 0.34), body, root)
    for sx in (-1, 1):
        _ell(p + "thigh%d" % sx, (0.095 * sx, 0, 0.63), (0.17, 0.18, 0.5), body, root)
        _ell(p + "shin%d" % sx, (0.095 * sx, -0.005, 0.26), (0.13, 0.14, 0.48), body, root)
        _ell(p + "foot%d" % sx, (0.1 * sx, 0.05, 0.04), (0.1, 0.26, 0.08), dark, root)
        _ell(p + "shoulder%d" % sx, (0.2 * sx, 0, 1.36), (0.14, 0.14, 0.13), body, root)
        if pose == "stand":
            _ell(p + "arm%d" % sx, (0.235 * sx, 0, 1.19), (0.11, 0.12, 0.36), body, root, (0, R(-5 * sx), 0))
            _ell(p + "fore%d" % sx, (0.255 * sx, 0.02, 0.93), (0.09, 0.1, 0.32), body, root)
            _ell(p + "hand%d" % sx, (0.262 * sx, 0.035, 0.75), (0.07, 0.09, 0.14), body, root)
        else:   # push / work: 팔꿈치를 굽혀 두 팔을 앞으로
            fwd = 0.34 if pose == "push" else 0.26
            _ell(p + "arm%d" % sx, (0.235 * sx, 0.03, 1.2), (0.11, 0.12, 0.34), body, root, (R(-12), 0, 0))
            _ell(p + "fore%d" % sx, (0.23 * sx, 0.03 + fwd / 2, 1.04), (0.09, 0.32, 0.1), body, root, (R(8), 0, 0))
            _ell(p + "hand%d" % sx, (0.225 * sx, 0.05 + fwd, 1.04), (0.07, 0.13, 0.08), body, root)
    if role == "staff":
        _ell(p + "cap", (0, 0.0, 1.66), (0.2, 0.23, 0.1), light, root)
        b = box(p + "cap_brim", (0, 0.11, 1.635), (0.16, 0.1, 0.015), light, "CHR"); b.parent = root
        a = box(p + "apron", (0, 0.125, 0.98), (0.34, 0.012, 0.62), dark, "CHR"); a.parent = root
        s = box(p + "apron_tie", (0, -0.118, 1.1), (0.3, 0.012, 0.04), dark, "CHR"); s.parent = root
    else:
        _ell(p + "hair", (0, -0.025, 1.6), (0.2, 0.21, 0.2), dark, root)
    return root


def place_mart_people():
    """마트의 자리가 정해진 사람들. 허브 화면의 계기 물건을 가리지 않는 자리."""
    c = coll("CHR")
    for o in list(c.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    c.hide_render = False; c.hide_viewport = False
    mannequin("staff_butcher", -1.9, 9.42, 0, 1.72, "staff", "work")      # 정육 직원: 뒤 작업대를 보고 섬 (등)
    mannequin("staff_sample", -3.25, 4.95, -90, 1.62, "staff", "work")    # 시식 직원: 시식대 옆에서 불판 쪽을 봄 (옆모습)
    mannequin("staff_cashier", -0.38, -12.95, 90, 1.66, "staff", "work")  # 계산원: 스캐너 쪽을 봄 (옆모습)
    mannequin("shopper_wall", -4.0, 7.5, 90, 1.6)                          # 왼쪽 벽 진열을 보는 손님
    mannequin("shopper_toy", 5.35, 11.6, -45, 1.7)                         # 장난감 섬 오른쪽, 멀리 (등). 12/9: 11.2 → 11.6, K0k-3 카트가 돌 때 닿음. 12/9: 0 → -45(북동쪽), M5-2k에서 옆얼굴이 보였음 (blender_shopper_face_fix.py)
    mannequin("shopper_queue", 2.0, -10.7, 180, 1.74, None, "push")        # 계산대 줄 (등)
    mannequin("shopper_fridge", 8.05, 2.75, -90, 1.65)                     # 주류 냉장고 남쪽 끝 (옆모습). 12/9: 6.3(→5.9) → 2.75, M6에서 캔맥주 · 보냉백 탁자 앞을 가리고 카트와 겹쳤음
    return [o.name for o in c.objects if o.parent is None]
