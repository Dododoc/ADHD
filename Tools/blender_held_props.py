"""손에 든 소품을 만든다 (손은 만들지 않는다. 이미지 생성 단계에서 프롬프트로 넣는다).

BlenderMCP에서 exec(open(이 파일).read()) 뒤 build_held() 를 한 번 부르면 HELD 컬렉션에 소품이 생긴다 (평소에는 렌더에서 숨김).
컷 좌표 파일에서 프레임마다 "held": [{"prop": "phone_memo", "xyz": [오른쪽, 위, 앞], "rot": [x, y, z]}] 로 카메라 기준 위치를 적는다.
소품: phone_memo / phone_notify / phone_call / phone_photo / meat_a / meat_b / tongs
"""
import bpy, math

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

    def part(r, n, loc, size, mat):
        o = box(f"{r.name}_{n}", loc, size, mat, "HELD"); o.parent = r; o.visible_shadow = False; o.hide_render = True; return o

    def phone(name):
        r = root(name)
        part(r, "body", (0, 0, 0), (0.075, 0.155, 0.009), ink); part(r, "screen", (0, 0, 0.005), (0.067, 0.143, 0.002), scr)
        return r
    # 메모: 체크리스트 3줄 (장작 ✓ · 쌈 ✓ · 고기 ☐)
    r = phone("phone_memo"); part(r, "title", (-0.012, 0.052, 0.0065), (0.034, 0.008, 0.001), ink)
    for i, done in enumerate((True, True, False)):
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
    c.hide_viewport = True
    return [o.name for o in c.objects if o.parent is None]
