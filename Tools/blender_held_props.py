"""손에 든 소품을 만든다 (손은 만들지 않는다. 이미지 생성 단계에서 프롬프트로 넣는다).

BlenderMCP에서 exec(open(이 파일).read()) 뒤 build_held() 를 한 번 부르면 HELD 컬렉션에 소품이 생긴다 (평소에는 렌더에서 숨김).
컷 좌표 파일에서 프레임마다 "held": [{"prop": "phone_memo", "xyz": [오른쪽, 위, 앞], "rot": [x, y, z]}] 로 카메라 기준 위치를 적는다.
소품: phone_memo / phone_notify / phone_call / phone_photo / meat_a / meat_b / tongs / sausage / mallow / toybox / can
"""
import bpy, bmesh, math

exec(open(__import__("os").path.join(__import__("os").path.dirname(bpy.data.filepath), "..", "..", "..", "Tools", "blender_toon_lib.py"), encoding="utf-8").read())


def build_held():
    c = coll("HELD"); c.hide_render = False
    for o in list(c.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    ink = emit("HELD_ink", "#0B0D14", 1.0); scr = emit("HELD_screen", "#E4E1DA", 1.0); warm = emit("HELD_warm", "#F2A65A", 1.0)
    grey = emit("HELD_grey", "#9A9EA6", 1.0); dark = emit("HELD_dark", "#3A3D45", 1.0); meat = emit("HELD_meat", "#E8907A", 1.0)
    fat = emit("HELD_fat", "#F6C9B8", 1.0); off = emit("HELD_off", "#EDE6D8", 1.0); metal = emit("HELD_metal", "#C9C8C3", 1.0); warml = emit("HELD_warml", "#F8D2A8", 1.0)

    def root(name):
        r = bpy.data.objects.new("HELD_" + name, None); c.objects.link(r); r.hide_render = True; return r

    def _mesh(r, n, loc, bm, mat, smooth=True):
        for f in bm.faces: f.smooth = smooth
        me = bpy.data.meshes.new(f"{r.name}_{n}"); bm.to_mesh(me); bm.free(); me.materials.append(mat)
        o = bpy.data.objects.new(f"{r.name}_{n}", me); c.objects.link(o); o.location = loc; o.parent = r; o.visible_shadow = False; o.hide_render = True
        return o

    def rnd(r, n, loc, rad, h, mat, axis="y"):
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=24, radius1=rad, radius2=rad, depth=h)
        o = _mesh(r, n, loc, bm, mat)
        if axis == "y": o.rotation_euler.x = math.radians(90)
        return o

    def ell(r, n, loc, size, mat):
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=18, v_segments=12, radius=0.5)
        for v in bm.verts: v.co.x *= size[0]; v.co.y *= size[1]; v.co.z *= size[2]
        return _mesh(r, n, loc, bm, mat)

    def ear(r, n, loc, mat, sx):
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=0.032, radius2=0.002, depth=0.06)
        o = _mesh(r, n, loc, bm, mat); o.rotation_euler = (math.radians(-90), 0, math.radians(-12 * sx)); return o

    def part(r, n, loc, size, mat):
        o = box(f"{r.name}_{n}", loc, size, mat, "HELD"); o.parent = r; o.visible_shadow = False; o.hide_render = True; return o

    def phone(name):
        r = root(name)
        part(r, "body", (0, 0, 0), (0.075, 0.155, 0.009), ink); part(r, "screen", (0, 0, 0.005), (0.067, 0.143, 0.002), scr)
        return r
    # 메모: 체크리스트 3줄 (쌈 ✓ · 고기 ☐ · 음료 ☐)
    r = phone("phone_memo"); part(r, "title", (-0.012, 0.052, 0.0065), (0.034, 0.008, 0.001), ink)
    for i, done in enumerate((True, False, False)):   # 쌈 ✓ · 고기 ☐ · 음료 ☐
        y = 0.028 - 0.026 * i
        part(r, f"box{i}", (-0.022, y, 0.0065), (0.012, 0.012, 0.001), warm if done else grey); part(r, f"line{i}", (0.008, y, 0.0065), (0.036, 0.006, 0.001), ink if not done else grey)
    # 알림: 카드 3장
    r = phone("phone_notify")
    for i in range(3):
        y = 0.036 - 0.036 * i
        part(r, f"card{i}", (0, y, 0.0065), (0.058, 0.028, 0.001), grey); part(r, f"dot{i}", (-0.02, y, 0.0072), (0.011, 0.011, 0.001), warm); part(r, f"txt{i}", (0.008, y, 0.0072), (0.03, 0.005, 0.001), ink)
    # 전화: 이름 자리 + 받기·끊기
    r = phone("phone_call"); part(r, "face", (0, 0.03, 0.0065), (0.03, 0.03, 0.001), grey); part(r, "name", (0, 0.004, 0.0065), (0.036, 0.007, 0.001), ink)
    part(r, "no", (-0.018, -0.045, 0.0065), (0.016, 0.016, 0.001), dark); part(r, "yes", (0.018, -0.045, 0.0065), (0.016, 0.016, 0.001), warm)
    # 사진: 큰 사진 + 아래 작은 사진 줄
    r = phone("phone_photo"); part(r, "pic", (0, 0.02, 0.0065), (0.062, 0.07, 0.001), warml); part(r, "tent", (0, 0.012, 0.0072), (0.03, 0.022, 0.001), dark)
    for i in range(4):
        part(r, f"th{i}", (-0.0225 + 0.015 * i, -0.04, 0.0065), (0.013, 0.013, 0.001), grey if i else warm)
    # 고기 팩 2종: a = 삼겹살(줄무늬), b = 목살(통살)
    for name, striped in (("meat_a", True), ("meat_b", False)):
        r = root(name); part(r, "tray", (0, 0, 0), (0.2, 0.14, 0.025), off); part(r, "meat", (0, 0.012, 0.016), (0.17, 0.085, 0.012), meat)
        if striped:
            for i in range(3): part(r, f"fat{i}", (0, -0.012 + 0.024 * i, 0.0225), (0.17, 0.008, 0.002), fat)
        else:
            part(r, "fat0", (-0.03, 0.02, 0.0225), (0.06, 0.02, 0.002), fat)
        part(r, "label", (0.03, -0.05, 0.014), (0.11, 0.028, 0.002), scr); part(r, "bar", (0.05, -0.05, 0.016), (0.05, 0.014, 0.001), ink); part(r, "price", (-0.005, -0.05, 0.016), (0.03, 0.01, 0.001), warm)
    # 집게: 손잡이 쪽이 원점, +Y 방향으로 뻗음
    r = root("tongs")
    for i, a in enumerate((-4, 4)):
        o = part(r, f"arm{i}", (0.012 * (1 if a > 0 else -1), 0.15, 0), (0.014, 0.3, 0.005), metal); o.rotation_euler.z = math.radians(-a)
    part(r, "hinge", (0, 0.0, 0), (0.03, 0.02, 0.012), dark)
    # 소시지 묶음, 마시멜로 봉지, 블록 장난감 상자, 콜라보 캔
    saus = emit("HELD_saus", "#C8703A", 1.0)
    r = root("sausage"); part(r, "tray", (0, 0, 0), (0.2, 0.13, 0.02), off)
    for i in range(5): part(r, f"s{i}", (-0.072 + 0.036 * i, 0.008, 0.02), (0.028, 0.1, 0.022), saus)
    part(r, "label", (0, -0.05, 0.012), (0.12, 0.022, 0.002), scr); part(r, "bar", (0.02, -0.05, 0.014), (0.05, 0.01, 0.001), ink)
    r = root("mallow"); part(r, "bag", (0, 0, 0), (0.17, 0.24, 0.06), off); part(r, "label", (0, 0.02, 0.031), (0.12, 0.09, 0.002), warml)
    for i in range(3): part(r, f"m{i}", (-0.04 + 0.04 * i, -0.06, 0.031), (0.028, 0.028, 0.002), scr)
    part(r, "top", (0, 0.125, 0), (0.17, 0.02, 0.012), grey)
    r = root("toybox"); part(r, "box", (0, 0, 0), (0.3, 0.22, 0.07), off); part(r, "band", (0, 0.08, 0.036), (0.29, 0.045, 0.002), ink)
    part(r, "tent", (0, -0.02, 0.036), (0.1, 0.08, 0.002), warm); part(r, "ground", (0, -0.075, 0.036), (0.22, 0.02, 0.002), grey)
    for i in range(4): part(r, f"stud{i}", (-0.09 + 0.06 * i, 0.08, 0.038), (0.02, 0.02, 0.002), scr)
    # 캔: 원통 (축 = 로컬 y), 위 뚜껑과 따개, 캐릭터 실루엣 라벨
    r = root("can")
    rnd(r, "body", (0, 0, 0), 0.033, 0.12, warm); rnd(r, "top", (0, 0.061, 0), 0.03, 0.004, metal); rnd(r, "neck", (0, 0.055, 0), 0.031, 0.01, metal)
    rnd(r, "band", (0, -0.042, 0), 0.0335, 0.016, scr); part(r, "tab", (0.008, 0.064, 0.006), (0.012, 0.002, 0.018), grey)
    rnd(r, "mark", (0, 0.004, 0.031), 0.012, 0.004, ink, axis="z"); part(r, "markear", (0, 0.02, 0.032), (0.022, 0.012, 0.003), ink)
    # 라면 묶음 (M2)
    r = root("ramen"); part(r, "bag", (0, 0, 0), (0.26, 0.2, 0.07), warm); part(r, "label", (0, 0.015, 0.036), (0.17, 0.1, 0.002), scr)
    part(r, "bowl", (0, 0.015, 0.038), (0.08, 0.05, 0.002), ink); part(r, "band", (0, -0.075, 0.036), (0.26, 0.03, 0.002), ink)
    # 시식 종이컵 (위에서 본 모습: 컵 입구가 카메라 쪽), 고양이 인형 (정면)
    noodle = emit("HELD_noodle", "#F2C97A", 1.0)
    r = root("samplecup"); part(r, "cup", (0, 0, -0.04), (0.075, 0.075, 0.08), off); part(r, "rim", (0, 0, 0.001), (0.082, 0.082, 0.004), scr)
    part(r, "noodle", (0, 0, 0.004), (0.06, 0.06, 0.004), noodle); part(r, "pick", (0.02, 0.03, 0.02), (0.004, 0.09, 0.004), warml)
    # 고양이 인형: 둥근 몸통·머리, 세모 귀, 흰 앞발, 눈·코 (정면이 카메라 쪽 = 로컬 +z)
    r = root("catdoll")
    ell(r, "body", (0, -0.06, 0), (0.17, 0.19, 0.11), grey); ell(r, "head", (0, 0.085, 0.012), (0.17, 0.14, 0.11), grey)
    for sx in (-1, 1):
        ear(r, f"ear{sx}", (0.052 * sx, 0.16, 0.012), grey, sx)
        ell(r, f"eye{sx}", (0.034 * sx, 0.095, 0.066), (0.02, 0.026, 0.006), ink); ell(r, f"paw{sx}", (0.045 * sx, -0.135, 0.04), (0.05, 0.045, 0.04), scr)
    ell(r, "nose", (0, 0.072, 0.067), (0.014, 0.01, 0.005), warm); ell(r, "muzzle", (0, 0.068, 0.06), (0.05, 0.035, 0.012), scr)
    # 폰 화면 변형 (같은 구도에서 화면만 다름). 항목 = (x, y, 폭, 높이, 재질)
    def screen(name, items):
        r = phone(name)
        for i, (x, y, w, h, m) in enumerate(items):
            part(r, f"u{i}", (x, y, 0.0065), (w, h, 0.001), m)
    screen("phone_shop", [(0, 0.03, 0.055, 0.05, warml), (0, 0.03, 0.03, 0.025, warm), (-0.012, -0.006, 0.034, 0.006, ink), (-0.018, -0.02, 0.022, 0.008, warm), (0, -0.05, 0.056, 0.016, warm), (0.024, 0.062, 0.01, 0.008, grey)])
    screen("phone_chat", [it for k in range(5) for it in ((-0.024, 0.05 - 0.025 * k, 0.012, 0.012, grey), (0.002, 0.05 - 0.025 * k, 0.03, 0.005, ink), (0.027, 0.05 - 0.025 * k, 0.007, 0.007, warm))])
    screen("phone_group", [(0, 0.06, 0.06, 0.008, ink), (-0.012, 0.035, 0.034, 0.014, grey), (-0.008, 0.012, 0.042, 0.014, grey), (0.012, -0.012, 0.036, 0.014, warm), (-0.014, -0.036, 0.03, 0.014, grey), (0, -0.06, 0.06, 0.01, dark)])
    screen("phone_notice", [(0, 0.058, 0.06, 0.012, ink), (0, 0.036, 0.056, 0.006, warm)] + [(-0.004 * (k % 2), 0.018 - 0.014 * k, 0.05 - 0.008 * (k % 2), 0.005, grey) for k in range(5)])
    screen("phone_grid", [(-0.021 + 0.021 * (k % 3), 0.05 - 0.026 * (k // 3), 0.019, 0.024, (grey, warml, dark)[k % 3]) for k in range(12)])
    screen("phone_mallow", [(0, 0.01, 0.062, 0.1, dark), (0, -0.015, 0.03, 0.03, warm), (0, -0.01, 0.014, 0.018, warml), (0.006, 0.028, 0.004, 0.05, grey), (0.006, 0.056, 0.016, 0.012, scr)])
    screen("phone_music", [(0, 0.028, 0.05, 0.05, warm), (0, 0.028, 0.02, 0.02, ink), (0, -0.012, 0.04, 0.006, ink), (0, -0.026, 0.054, 0.003, grey), (-0.012, -0.026, 0.03, 0.003, warm), (-0.02, -0.048, 0.01, 0.01, grey), (0, -0.048, 0.016, 0.016, ink), (0.02, -0.048, 0.01, 0.01, grey)])
    screen("phone_insta", [(0, 0.06, 0.06, 0.008, ink), (0.024, 0.06, 0.006, 0.01, warm)] + [(-0.015 + 0.03 * (k % 2), 0.034 - 0.036 * (k // 2), 0.028, 0.033, (warml, grey, dark, grey, warml, dark)[k]) for k in range(6)])
    screen("phone_search", [(0, 0.058, 0.058, 0.012, grey), (-0.02, 0.058, 0.008, 0.008, ink), (0, 0.022, 0.056, 0.044, warml), (0, 0.03, 0.04, 0.006, dark), (-0.016, 0.016, 0.004, 0.022, dark), (0.016, 0.016, 0.004, 0.022, dark), (-0.008, -0.012, 0.036, 0.005, ink), (-0.014, -0.024, 0.024, 0.005, warm)])
    # 지나간 "아침 약" 알림 (시작 장면 O-3). 약 모양은 그리지 않고 알림 카드만
    screen("phone_pill", [(0, 0.058, 0.03, 0.01, ink), (0, 0.02, 0.06, 0.04, grey), (-0.02, 0.026, 0.012, 0.012, warm), (0.008, 0.03, 0.03, 0.006, ink), (0.004, 0.016, 0.022, 0.005, dark), (0, -0.03, 0.06, 0.02, scr), (0, -0.06, 0.03, 0.004, grey)])
    # 두 단계 구조의 '다가가는 컷'용 폰 화면: 잠금 화면(알림), 고양이 사진, 잠금 화면(날짜)
    screen("phone_lock", [(0, 0.045, 0.04, 0.016, ink), (0, 0.006, 0.058, 0.022, grey), (-0.02, 0.006, 0.01, 0.01, warm), (0.006, 0.006, 0.03, 0.005, ink), (0, -0.024, 0.058, 0.022, grey), (-0.02, -0.024, 0.01, 0.01, warm), (0.004, -0.024, 0.026, 0.005, ink)])
    screen("phone_cat", [(0, 0.012, 0.062, 0.1, warml), (0, -0.01, 0.03, 0.034, dark), (0, 0.016, 0.026, 0.022, dark), (-0.009, 0.03, 0.008, 0.01, dark), (0.009, 0.03, 0.008, 0.01, dark), (-0.006, 0.017, 0.004, 0.004, warm), (0.006, 0.017, 0.004, 0.004, warm), (0.02, -0.02, 0.006, 0.03, dark)])
    screen("phone_date", [(0, 0.042, 0.044, 0.02, ink), (0, 0.018, 0.05, 0.008, warm), (0, 0.004, 0.03, 0.005, grey), (0, -0.045, 0.02, 0.004, grey)])
    c.hide_viewport = True
    return [o.name for o in c.objects if o.parent is None]
