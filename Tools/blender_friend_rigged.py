"""K2f-1 · K2f-1m · K2f-1n 친구 (12/10): 따로 붙인 팔(PROP_friendhand) 대신 뼈대가 있는 친구가 자기 오른팔로 고기 팩을 카트에 넣는다.

  만들기 (레이아웃에 저장):  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_friend_rigged.py -- build --save
  시험 (프리비즈에서, 저장 안 함): blender -b Art/Blender/previz/mart_previz.blend --python Tools/blender_friend_rigged.py -- test
  컷 값 고치기 (mart_cuts.json):   blender -b ... --python Tools/blender_friend_rigged.py -- cuts

- CHR_k2ffriend: CHR_friend와 같은 옷 · 색, 뼈대를 남김(blender_people.person keep_rig). 오른손 IK 목표 = CHR_k2ffriend_ik (컷 값 actors로 움직임)
  다른 컷의 CHR_friend는 그대로. 이름이 CHR_friend로 시작하지 않아 다른 컷의 show에 걸리지 않음
- 카트 속 고기(PROP_cartvar_meat): 60도 세워져 양배추를 가리던 것을 바닥에 거의 눕힘. 친구가 떨어뜨린 고기(PROP_friendmeat)도 같은 자리 · 각도로 끝남
"""
import bpy, json, math, os, sys
from mathutils import Vector, Matrix, Euler

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
NAME = "CHR_k2ffriend"
IK = NAME + "_ik"
CUTS = ("K2f-1", "K2f-1m", "K2f-1n")
FX, FY = -2.4, -11.2           # 친구가 서는 자리 (카트 오른쪽 옆, 카트 쪽을 봄). 예전 -2.6은 팔이 닿지 않았음
CART_K2F = ((-1.885, -10.95, 0.0), -170.07)   # 이 컷의 카트 자리 · 방향
MEAT_XY, MEAT_TILT = (-1.69, -11.35), 8.0     # 카트 속 고기: 은박지(x -1.84까지) 옆, 바닥에 거의 눕힘
MEAT_FLOOR = 0.492             # 카트 바닥(0.477) 바로 위


def _u(t, a, b):
    if b <= a: return 1.0 if t >= b else 0.0
    x = min(1.0, max(0.0, (t - a) / (b - a))); return x * x * (3 - 2 * x)


def _at(keys, t):
    if t <= keys[0][0]: return list(keys[0][1:])
    if t >= keys[-1][0]: return list(keys[-1][1:])
    for k0, k1 in zip(keys, keys[1:]):
        if t <= k1[0]:
            u = _u(t, k0[0], k1[0]); return [a + (b - a) * u for a, b in zip(k0[1:], k1[1:])]


def cart_mw():
    (x, y, z), rz = CART_K2F
    return Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(rz), 4, "Z")


def fix_cart_meat():
    """PROP_cartvar_meat를 카트 기준으로 눕혀 놓고, 그 자리(이 컷의 장면 좌표)를 돌려줌."""
    o = bpy.data.objects["PROP_cartvar_meat"]
    rz = CART_K2F[1]
    want = Matrix.Translation((MEAT_XY[0], MEAT_XY[1], 0.6)) @ Euler((math.radians(MEAT_TILT), 0, math.radians(rz)), "XYZ").to_matrix().to_4x4()
    par = cart_mw() if o.parent else Matrix()
    o.matrix_parent_inverse = Matrix() if o.parent else o.matrix_parent_inverse
    loc = par.inverted() @ want
    o.rotation_mode = "XYZ"; o.location = loc.to_translation(); o.rotation_euler = loc.to_euler("XYZ")
    bpy.context.view_layer.update()
    # 실제 놓인 높이: 카트를 이 컷 자리에 둔 것으로 계산해 바닥 바로 위로 내림
    mw = par @ (Matrix.Translation(o.location) @ o.rotation_euler.to_matrix().to_4x4())
    zmin = min((mw @ Vector(b)).z for b in o.bound_box)
    o.location = par.inverted() @ (mw.to_translation() + Vector((0, 0, MEAT_FLOOR - zmin)))
    bpy.context.view_layer.update()
    mw = par @ (Matrix.Translation(o.location) @ o.rotation_euler.to_matrix().to_4x4())
    t = mw.to_translation(); e = mw.to_euler("XYZ")
    return [round(t.x, 4), round(t.y, 4), round(t.z, 4), round(math.degrees(e.x), 2), round(math.degrees(e.y), 2), round(math.degrees(e.z), 2)]


def build():
    ns = {"__name__": "people_rebuild"}
    exec(open(os.path.join(ROOT, "Tools", "blender_people_rebuild.py"), encoding="utf-8").read(), ns)
    root, spec = ns["rebuild"]("CHR_friend", pose="stand", new_name=NAME, at=(FX, FY), keep_rig=True, face_deg=-90.0)
    rig = bpy.data.objects[NAME + "_rig"]
    e = bpy.data.objects.get(IK) or bpy.data.objects.new(IK, None)
    if not e.users_collection:
        root.users_collection[0].objects.link(e)
    e.empty_display_size = 0.05
    # 쉬는 오른손: 서 있는 자세의 손(가슴 앞)은 카트에 닿음 → 왼손과 같은 엉덩이 옆 (12/10 자동 점검 CART_PERSON)
    shR = rig.matrix_local @ rig.data.bones["upperarm01.R"].head_local
    bpy.context.view_layer.update()   # 12/11: 자리를 옮긴 뒤 갱신하지 않으면 matrix_world가 원점이라 쉬는 손이 매장 원점 근처로 감
    rest = root.matrix_world @ Vector((shR.x + (0.06 if shR.x > 0 else -0.06), shR.y + 0.02, 0.86 / root.scale[0]))
    e.location = rest; root["rest_hand_R"] = [round(v, 4) for v in rest]
    b = rig.pose.bones["lowerarm02.R"]
    for c in list(b.constraints):
        if c.type == "IK": b.constraints.remove(c)
    c = b.constraints.new("IK"); c.target = e; c.chain_count = 4
    # 왼팔: 서 있는 자세는 아래팔이 앞으로 들려 카트 옆을 뚫음 → 왼손을 엉덩이 옆에 내려 둠 (몸을 따라가게 뿌리 아래)
    eL = bpy.data.objects.get(NAME + "_ikL") or bpy.data.objects.new(NAME + "_ikL", None)
    if not eL.users_collection:
        root.users_collection[0].objects.link(eL)
    eL.parent = root; eL.matrix_parent_inverse = Matrix(); eL.empty_display_size = 0.05
    sh = rig.matrix_local @ rig.data.bones["upperarm01.L"].head_local   # 왼어깨 (뿌리 기준, 사람은 -y를 봄 · 왼쪽 = +x)
    eL.location = (sh.x + (0.06 if sh.x > 0 else -0.06), sh.y + 0.02, 0.86 / root.scale[0])
    print("LEFT_SHOULDER", [round(v, 3) for v in sh], flush=True)
    bL = rig.pose.bones["lowerarm02.L"]
    for cc in list(bL.constraints):
        if cc.type == "IK": bL.constraints.remove(cc)
    cL = bL.constraints.new("IK"); cL.target = eL; cL.chain_count = 4
    bpy.context.view_layer.update()
    for o in [root] + list(root.children_recursive) + [e]:
        o.hide_render = True; o.hide_viewport = True   # 기본은 숨김, 컷의 show로 켬
    print("FRIEND_BUILT", NAME, "rest_hand_R", root["rest_hand_R"], flush=True)
    return root


def keys(rest, meat_end):
    """컷 안의 키: 친구 몸, 고기, 오른손 목표. 시각(초) 기준."""
    rz = CART_K2F[1]
    meat = [[0.0, -3.3, -10.47, 0.95, 0, 0, rz],
            [1.5, -2.2, -11.3, 1.02, 0, 0, rz],
            [1.8, -1.95, -11.35, 1.06, 0, 0, rz],
            [2.25, -1.9, -11.35, 1.02, 4, 0, rz],      # 카트 가장자리(0.98) 위에서 놓음
            [2.45, -1.78, -11.35, 0.78, 6, 0, rz],
            [2.6] + meat_end]
    body = [[0.0, -3.6, -10.3, 0, 0, 0, 48], [1.5, FX - 0.1, FY, 0, 0, 0, 80], [2.0, FX, FY, 0, 0, 0, 90], [5.0, FX, FY, 0, 0, 0, 90]]

    def wrist(t):
        m = Vector(_at(meat, t)[:3]); b = Vector(_at(body, t)[:2] + [0])
        d = Vector((m.x - b.x, m.y - b.y, 0)).normalized()
        return m - d * 0.09 + Vector((0, 0, 0.035))   # 손목은 팩 가운데보다 몸 쪽 · 조금 위 (팩 가장자리를 위에서 쥠)
    hand = [[t] + [round(v, 4) for v in wrist(t)] + [0, 0, 0] for t in (0.0, 1.5, 1.8, 2.25)]
    w = wrist(2.25)
    hand += [[2.5, round(w.x - 0.03, 4), round(w.y, 4), round(w.z + 0.06, 4), 0, 0, 0],
             [3.4] + list(rest) + [0, 0, 0], [5.0] + list(rest) + [0, 0, 0]]
    return {"PROP_friendmeat": meat, NAME: body, IK: hand}


def test():
    root = build()
    meat_end = fix_cart_meat()
    rest = root["rest_hand_R"]
    ks = keys(rest, meat_end)
    s = bpy.context.scene
    cuts = json.load(open(os.path.join(ROOT, "Art", "Blender", "previz", "mart_previz_cuts.json"), encoding="utf-8"))
    c = next(x for x in cuts if x["cut"] == "K2f-1")
    for nm in ("CHR_friend", "PROP_friendhand"):
        r = bpy.data.objects.get(nm)
        for o in ([r] + list(r.children_recursive)) if r else []:
            if o.animation_data: o.animation_data_clear()
            o.hide_render = True
    for o in [root] + list(root.children_recursive) + [bpy.data.objects[IK]]:
        o.hide_render = False
    fm = bpy.data.objects["PROP_friendmeat"]
    if fm.animation_data: fm.animation_data_clear()
    fm.hide_render = False; fm.rotation_mode = "XYZ"
    out = os.path.join(ROOT, "Art", "Video", "previz", "k2f_test"); os.makedirs(out, exist_ok=True)
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = 480, 270, 100
    s.render.engine = "BLENDER_WORKBENCH"
    sh = s.display.shading; sh.light = "STUDIO"; sh.color_type = "MATERIAL"; sh.show_shadows = False; sh.show_cavity = False
    for i, t in enumerate((0.0, 0.8, 1.5, 1.8, 2.25, 2.45, 2.7, 3.4)):
        s.frame_set(c["frame"] + int(round(t * 24)))
        for nm, k in ks.items():
            v = _at(k, t); o = bpy.data.objects[nm]
            o.location = v[:3]; o.rotation_mode = "XYZ"; o.rotation_euler = [math.radians(a) for a in v[3:]]
        bpy.context.view_layer.update()
        s.render.filepath = os.path.join(out, f"K2f-1_{i}.png"); bpy.ops.render.render(write_still=True)
    print("K2F_TEST_DONE", out, flush=True)


def cuts_json():
    """mart_cuts.json의 K2f 세 컷: show · actors를 새 친구로. 레이아웃을 build --save 한 뒤 실행 (쉬는 손 자리를 레이아웃에서 읽음)."""
    root = bpy.data.objects[NAME]
    rest = list(root["rest_hand_R"])
    o = bpy.data.objects["PROP_cartvar_meat"]
    par = cart_mw()
    mw = par @ (Matrix.Translation(o.location) @ o.rotation_euler.to_matrix().to_4x4())
    t = mw.to_translation(); e = mw.to_euler("XYZ")
    meat_end = [round(t.x, 4), round(t.y, 4), round(t.z, 4), round(math.degrees(e.x), 2), round(math.degrees(e.y), 2), round(math.degrees(e.z), 2)]
    ks = keys(rest, meat_end)
    p = os.path.join(ROOT, "Art", "Blender", "layout", "mart_cuts.json")
    d = json.load(open(p, encoding="utf-8"))
    for c in d["cuts"]:
        if c.get("id") not in CUTS: continue
        c["show"] = [NAME if x == "CHR_friend" else x for x in c.get("show", []) if x != "PROP_friendhand"]
        c["actors"] = [{"obj": nm, "keys": k} for nm, k in ks.items()]
        c["note"] = c.get("note", "") + " 12/10: 따로 붙인 팔 대신 친구(CHR_k2ffriend, 뼈대 있음)가 자기 오른팔로 넣음. 고기는 카트 바닥에 거의 눕게 (양배추를 가리지 않게)"
    json.dump(d, open(p, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("K2F_CUTS_DONE", flush=True)


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "test" in a:
        test()
    elif "build" in a:
        build(); fix_cart_meat()
        if "--save" in a:
            bpy.ops.wm.save_mainfile()
            b1 = bpy.data.filepath + "1"
            if os.path.exists(b1): os.remove(b1)
            print("FRIEND_SAVED", bpy.data.filepath, flush=True)
    elif "cuts" in a:
        cuts_json()
