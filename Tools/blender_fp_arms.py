"""1인칭 팔 (12/9): 회색 후드 소매 + 맨손을 프리비즈 블렌더 파일에 넣는다.

왜: 렌더에 손이 없으면 손에 든 물건(폰 · 고기 · 컵)이 떠 있어, 영상 모델이 컷마다 손을 넣었다 뺐다 한다.
손의 자리는 렌더가 정하고, 손 모양 · 소매 색은 팔 참고 그림(Art/Concept/characters/fp_arms_sheet.png)이 통일한다.

어떻게: MPFB 사람 하나(리그를 살려 둠)에서 팔과 손만 보이게(마스크) 하고, 몸 기준 빈 물체(FP_body)를 카메라 자리 · 방향(수평)에 맞춰
프레임마다 키를 넣는다. 손목은 IK 목표(FP_ik_L/R)를 따라간다. 목표는 프레임마다 정한다:
  든 물건이 보이면 → 그 물건을 받치는 자리 (카메라 기준 왼쪽 물건 = 왼손, 가운데 · 오른쪽 = 오른손. 폰은 세워 쥠)
  카트가 몸 앞에 있으면 → 카트 손잡이 (손이 닿는 거리일 때만)
  아니면 → 몸 옆으로 내림 (앉은 자세는 무릎 위)
손이 다른 곳으로 옮겨 갈 때는 0.35초 동안 부드럽게 옮긴다 (컷이 바뀌는 프레임에서는 바로 맞춤).

  blender -b Art/Blender/previz/{장면}_previz.blend --python Tools/blender_fp_arms.py [-- --test 컷 ...]
  (보통은 Tools/blender_previz_scene.py가 저장 직전에 부른다)
"""
import bpy, json, math, os, re, sys
from mathutils import Vector, Matrix, Quaternion, Euler

_ROOT = os.path.abspath(os.path.join(os.path.dirname(bpy.data.filepath), "..", "..", ".."))

SLEEVE = "#8B8E95"      # 회색 후드 소매
SKIN = "#C9A48A"
BACK = 0.02             # 몸을 눈 자리보다 이만큼 뒤로 (머리는 가려 두지만 어깨가 화면 가장자리에 걸리지 않게)
BLEND_S = 0.35          # 손이 옮겨 가는 시간
EYE_Z = 1.6             # 서 있을 때 카메라 높이 = 사람 눈 높이
LEAN_MAX = 0.30         # 카트 손잡이에 손이 안 닿으면 상체를 앞으로 기울임 (몸 기준 앞으로 최대 m)
LEAN_TONGS = 0.40       # 집게를 쥔 손이 안 닿을 때 상체를 내미는 최대 (m). 그릴이 앉은 자리에서 1.15m 앞이라 카트보다 더 숙임 (12/13)
REACH = 0.62            # 어깨에서 손목까지 닿는 최대 거리 (m)
HANDLE_LOCAL = [(-0.20, -0.174, 1.083), (0.20, -0.174, 1.083)]   # 카트 원점 기준 손잡이 쥐는 곳 (왼손, 오른손). 12/9 잼: 프리비즈 철망 카트의 빨간 손잡이 PROP_cart_handle = x ±0.364, y -0.204~-0.144, z 1.058~1.108
# (예전 값 (-0.06, -0.02, 1.0) · (0.30, -0.02, 1.0)은 바구니 테두리라 손이 바구니 안 고기 위에 놓였음)
ARM_PAT = re.compile(r"^(clavicle|shoulder01|upperarm0[12]|lowerarm0[12]|wrist|metacarpal\d|finger\d-\d|thumb\d?-?\d?)\.(L|R)$")
CURL = {"finger2-1": 10, "finger2-2": 16, "finger2-3": 10, "finger3-1": 12, "finger3-2": 18, "finger3-3": 10,
        "finger4-1": 14, "finger4-2": 20, "finger4-3": 10, "finger5-1": 16, "finger5-2": 22, "finger5-3": 12}   # 살짝 굽힘 (12/9 시험: 많이 굽히면 손끝이 폰 앞으로 넘어옴)
PHONE_OUT = float(os.environ.get("FP_PHONE_OUT", "0.01"))    # 폰 쥔 손목을 폰 옆면 밖으로 (m). 12/10 시험 D: 0 · 0.03 · 2.5는 손가락이 폰을 뚫음
PHONE_BACK = float(os.environ.get("FP_PHONE_BACK", "0.05"))  # 폰 쥔 손목을 폰 뒤로 (m)
PHONE_DROP = float(os.environ.get("FP_PHONE_DROP", "0.8"))   # 손목을 폰 밑에서 얼마나 내릴지 (폰 높이 배수)
PHONE_UP = float(os.environ.get("FP_PHONE_UP", "0.8"))   # 손가락 방향의 위쪽 성분 (12/11 시험: 0.5 · 0.3은 엄지가 화면 위에 떠 보이고 검지가 옆으로 막대처럼 나옴 → 0.8 유지)
PHONE_INDEX = float(os.environ.get("FP_PHONE_INDEX", "0.4"))   # 폰 쥘 때 검지만 덜 굽힘 (12/10 재기: 검지 끝이 폰 앞면 왼쪽 위로 넘어와 화면 위에 떠 보였음)
CURL_K = {"phone": float(os.environ.get("FP_PHONE_CURL", "2.1")), "item": 1.0, "grip": 2.4, "cart": 2.4, "rest": 1.0,
          "cup": float(os.environ.get("FP_CUP_CURL", "3.6"))}   # 12/11 컵 · 캔: 2.4배로는 손가락이 컵 앞을 못 감고 검지가 앞으로 뻗어 가리키는 손처럼 보였음 (M2-1b · c)   # 하는 일별 굽힘 배수. 손잡이 · 작은 물건 = 감싸 쥠. 폰 = 반대쪽 옆면을 감쌈 (12/10, 예전 0.0 = 편 손가락)
SLEEVE_CUT = 0.6        # 소매 마스크 기준: 겨드랑이 쪽 섞인 무게의 천이 톱니 자락으로 남던 것 (0.35 → 0.6, 12/9)


# ---------------------------------------------------------------- 팔 만들기
def build(night=False):
    exec(open(os.path.join(_ROOT, "Tools", "blender_toon_lib.py"), encoding="utf-8").read(), globals())
    from bl_ext.blender_org.mpfb.services.assetservice import AssetService
    for o in list(bpy.data.objects):
        if o.name.startswith("FP_"):
            bpy.data.objects.remove(o, do_unlink=True)
    before = set(bpy.data.objects)
    bpy.ops.mpfb.create_human()
    body = next(o for o in bpy.data.objects if o not in before and o.type == "MESH")
    bpy.context.view_layer.objects.active = body
    bpy.ops.mpfb.add_standard_rig()
    bpy.context.view_layer.objects.active = body
    for p in AssetService.list_mhclo_assets("clothes"):
        if os.path.basename(str(p)).startswith("male_casualsuit01"):   # 긴소매 (소매만 보임)
            bpy.ops.mpfb.load_library_clothes(filepath=str(p), object_type="Clothes", material_type="MAKESKIN")
    rig = next(o for o in bpy.data.objects if o not in before and o.type == "ARMATURE")
    meshes = [o for o in bpy.data.objects if o not in before and o.type == "MESH"]
    kw = dict(t_dark=0.02, t_lit=0.16) if night else {}
    c = coll("FP")
    for o in [rig] + meshes:
        for uc in list(o.users_collection): uc.objects.unlink(o)
        c.objects.link(o)
    for o in meshes:
        is_body = o is body
        o.name = "FP_skin" if is_body else "FP_sleeve"
        o.data.materials.clear(); o.data.materials.append(toon("TOON_FP_" + ("skin" if is_body else "sleeve"), SKIN if is_body else SLEEVE, **kw))
        for p in o.data.polygons: p.use_smooth = True
        # 팔 · 손만 남김: 팔 뼈 무게의 합으로 정점 묶음을 만들고 마스크
        vg = o.vertex_groups.get("FP_ARMS") or o.vertex_groups.new(name="FP_ARMS")
        idx = {g.index for g in o.vertex_groups if ARM_PAT.match(g.name) and not g.name.startswith(("clavicle", "shoulder01"))}
        for v in o.data.vertices:
            w = sum(g.weight for g in v.groups if g.group in idx)
            if w > 0.35: vg.add([v.index], min(1.0, w), "REPLACE")
        m = o.modifiers.new("FP_mask", "MASK"); m.vertex_group = "FP_ARMS"; m.threshold = 0.35 if is_body else SLEEVE_CUT
        o.visible_shadow = False   # 팔 그림자가 바닥 · 카트에 크게 떨어지지 않게
    rig.name = "FP_rig"
    # 눈 자리: 머리 뼈 기준 (사람은 -y를 봄)
    eyes = [body.vertex_groups.get(g) for g in ("helper-l-eye", "helper-r-eye")]
    ei = {g.index for g in eyes if g}
    pts = [v.co for v in body.data.vertices if any(gg.group in ei and gg.weight > 0.5 for gg in v.groups)]
    eye = rig.matrix_world @ (sum(pts, Vector()) / len(pts)) if pts else rig.matrix_world @ (rig.data.bones["head"].head_local + Vector((0, -0.09, 0.09)))
    bodyE = bpy.data.objects.new("FP_body", None); c.objects.link(bodyE)
    rig.parent = bodyE
    # 몸 기준(FP_body)의 +y = 앞. 사람은 -y를 보므로 180도 돌리고, 눈이 원점보다 BACK만큼 앞에 오게
    rig.matrix_parent_inverse = Matrix.Identity(4)
    k = EYE_Z / eye.z   # 카메라 눈 높이(서 있을 때 1.6m)에 맞춰 사람 크기를 맞춤
    rig.rotation_euler = (0, 0, math.pi); rig.scale = (k, k, k)
    rig.location = (eye.x * k, eye.y * k - BACK, -eye.z * k)   # = Rz(180) @ (-eye) 에서 BACK만큼 뒤로
    for side in ("L", "R"):
        t = bpy.data.objects.new(f"FP_ik_{side}", None); c.objects.link(t); t.rotation_mode = "QUATERNION"
        pole = bpy.data.objects.new(f"FP_pole_{side}", None); c.objects.link(pole); pole.parent = bodyE
        sx = 1 if side == "L" else -1   # 사람의 왼쪽 = 몸 기준 -x? (180도 돌려서 사람 +x가 몸 기준 -x)
        pole.location = (-sx * 0.55, -0.35, -0.75)
        pb = rig.pose.bones[f"lowerarm02.{side}"]
        ik = pb.constraints.new("IK"); ik.target = t; ik.chain_count = 4; ik.pole_target = pole; ik.pole_angle = math.radians(-90)
        wb = rig.pose.bones[f"wrist.{side}"]
        cr = wb.constraints.new("COPY_ROTATION"); cr.target = t
        for bn, a in CURL.items():
            b = rig.pose.bones.get(f"{bn}.{side}")
            if b: b.rotation_mode = "XYZ"; b.rotation_euler = (math.radians(a), 0, 0)
    bpy.context.view_layer.update()
    sh = {s: (bodyE.matrix_world.inverted() @ (rig.matrix_world @ rig.data.bones[f"upperarm01.{s}"].head_local)) for s in ("L", "R")}
    global REACH
    REACH = 0.97 * k * sum(rig.data.bones[f"{b}.L"].length for b in ("upperarm01", "upperarm02", "lowerarm01", "lowerarm02"))
    print("FP_BUILD eye", tuple(round(v, 3) for v in eye), "shoulder", tuple(round(v, 3) for v in sh["L"]), "reach", round(REACH, 3), flush=True)
    return rig, bodyE, sh


# ---------------------------------------------------------------- 프레임마다 손 목표
def _fc(idb, path, i=0):
    ad = idb.animation_data if idb else None
    if not ad or not ad.action: return None
    from bpy_extras import anim_utils
    cb = anim_utils.action_get_channelbag_for_slot(ad.action, ad.action_slot)
    return cb.fcurves.find(path, index=i) if cb else None


def _series(o, path, n, frames):
    fcs = [_fc(o, path, i) for i in range(n)]
    base = getattr(o, path)
    return [[(fcs[i].evaluate(f) if fcs[i] else (base[i] if n > 1 else base)) for i in range(n)] for f in frames]


def _hidden(o, frames):
    fc = _fc(o, "hide_render", 0)
    return [bool(fc.evaluate(f) > 0.5) if fc else o.hide_render for f in frames]


def _bbox_basis(r):
    """숨긴 물체는 matrix_world가 갱신되지 않아 _bbox_local이 틀림 (12/12 장바구니: 손이 바구니 25cm 아래) → 부모 기준 행렬로 직접 계산. 메시만 (곡선 손잡이는 bound_box가 이상함)"""
    pts = []
    def walk(o, m):
        for c in o.children:
            mc = m @ c.matrix_parent_inverse @ c.matrix_basis
            if c.type == "MESH": pts.extend(mc @ Vector(b) for b in c.bound_box)
            walk(c, mc)
    walk(r, Matrix.Identity(4))
    if not pts: return Vector(), Vector(), Vector()
    mn = Vector([min(p[i] for p in pts) for i in range(3)]); mx = Vector([max(p[i] for p in pts) for i in range(3)])
    return (mn + mx) / 2, mn, mx


def _bbox_local(r):
    pts = []
    inv = r.matrix_world.inverted()
    for o in [r] + list(r.children_recursive):
        if o.type == "MESH":
            pts += [inv @ (o.matrix_world @ Vector(b)) for b in o.bound_box]
    if not pts: return Vector(), Vector(), Vector()
    mn = Vector([min(p[i] for p in pts) for i in range(3)]); mx = Vector([max(p[i] for p in pts) for i in range(3)])
    return (mn + mx) / 2, mn, mx


def _lens_tan(cam, frames):
    """프레임마다 화면 세로 반각의 tan (16:9, 센서 가로 36mm)."""
    fc = None
    ad = cam.data.animation_data
    if ad and ad.action:
        try:
            fcs = list(ad.action.fcurves)
        except AttributeError:
            from bpy_extras import anim_utils
            cb = anim_utils.action_get_channelbag_for_slot(ad.action, ad.action_slot); fcs = list(cb.fcurves) if cb else []
        fc = next((f for f in fcs if f.data_path == "lens"), None)
    return [(36.0 * 9 / 16 / 2) / (fc.evaluate(f) if fc else cam.data.lens) for f in frames]


def plan(frames, cuts):
    s = bpy.context.scene
    cam = s.camera
    C_loc = _series(cam, "location", 3, frames); C_q = _series(cam, "rotation_quaternion", 4, frames)
    LENS_TAN = _lens_tan(cam, frames)
    cart = bpy.data.objects.get("PROP_cart")
    K_loc = _series(cart, "location", 3, frames) if cart else None
    K_rz = [v[2] for v in _series(cart, "rotation_euler", 3, frames)] if cart else None
    K_hid = _hidden(cart, frames) if cart else None
    hc = bpy.data.collections.get("HELD")
    held = [o for o in (hc.all_objects if hc else []) if o.name.startswith("HELD_") and (o.parent is None or o.parent.name not in hc.all_objects)]
    H = {}
    for r in held:
        hid = _hidden(r, frames)
        if all(hid): continue
        H[r.name] = {"hid": hid, "loc": _series(r, "location", 3, frames), "q": _series(r, "rotation_quaternion", 4, frames),
                     "sc": _series(r, "scale", 3, frames), "box": _bbox_local(r), "phone": r.name.startswith("HELD_phone")}
    # 12/12: 두 손으로 밑을 받쳐 드는 물건 (장바구니 등). 프리비즈 빌더가 prop_path의 "hands" 구간을 프레임 목록으로 적어 둠
    TWO = {}
    for nm, frs in json.loads(s.get("fp_two_hand", "{}") or "{}").items():
        o = bpy.data.objects.get(nm)
        if o:
            TWO[nm] = {"f": set(frs), "loc": _series(o, "location", 3, frames), "e": _series(o, "rotation_euler", 3, frames),
                       "sc": _series(o, "scale", 3, frames), "box": _bbox_basis(o)}
    out = []
    for k, f in enumerate(frames):
        cl = Vector(C_loc[k]); cq = Quaternion(C_q[k]); cm = cq.to_matrix()
        fwd = cm @ Vector((0, 0, -1)); up = cm @ Vector((0, 1, 0)); rt = cm @ Vector((1, 0, 0))
        hfwd = Vector((fwd.x, fwd.y, 0)); hfwd = hfwd.normalized() if hfwd.length > 1e-4 else Vector((0, 1, 0))
        yaw = math.atan2(-hfwd.x, hfwd.y)
        bm = Matrix.Translation(cl) @ Matrix.Rotation(yaw, 4, "Z")
        tg = {}; lean = 0.0
        # 든 물건
        vis = []
        for nm, h in H.items():
            if h["hid"][k]: continue
            mw = Matrix.LocRotScale(Vector(h["loc"][k]), Quaternion(h["q"][k]), Vector(h["sc"][k]))
            ctr, mn, mx = h["box"]; wc = mw @ ctr
            vis.append((((wc - cl).dot(rt)), nm, h, mw, wc))
        vis.sort(key=lambda v: v[0])
        if len(vis) == 1:
            vis = [("R",) + vis[0][1:]] if vis[0][0] > -0.03 else [("L",) + vis[0][1:]]
        elif len(vis) >= 2:
            vis = [("L",) + vis[0][1:], ("R",) + vis[-1][1:]]
        for side, nm, h, mw, wc in vis:
            # 12/10: 화면 아래로 내려 다 쓴 물건(폰 등)은 손이 들고 있지 않음 → 카트가 있으면 그 손은 손잡이로 (K1-1: 손잡이만 보이고 손이 없었음)
            if cart and not K_hid[k]:
                ctr0, mn0, mx0 = h["box"]
                top = max((mw @ Vector((x, y, z)) for x in (mn0.x, mx0.x) for y in (mn0.y, mx0.y) for z in (mn0.z, mx0.z)), key=lambda q: (cq.inverted() @ (q - cl)).y)
                v = cq.inverted() @ (top - cl)
                if v.z > -0.01 or v.y / -v.z < -LENS_TAN[k] * 1.05:
                    continue
            ctr, mn, mx = h["box"]
            corners = [mw @ Vector((x, y, z)) for x in (mn.x, mx.x) for y in (mn.y, mx.y) for z in (mn.z, mx.z)]
            low = min(corners, key=lambda p: (p - cl).dot(up))
            drop = (wc - low).dot(up)
            sx = 1 if side == "R" else -1
            half_w = max((c - wc).dot(rt) * sx for c in corners)
            size = max((c - wc).length for c in corners) * 2
            if h["phone"]:   # 폰 (12/10 다시): 손바닥이 폰 뒷면에 닿고, 손목은 폰 아래 바깥 모서리, 손가락은 위 · 안쪽으로 비스듬히 가서 반대쪽 옆면을 감쌈
                # 12/9 판(편 손가락이 폰 뒤로 곧게)은 손가락 두 개가 막대처럼 위로 삐져나와 영상 모델이 그대로 그렸음 (S0-2)
                p = wc - up * (drop * PHONE_DROP) + rt * (sx * (half_w + PHONE_OUT)) + fwd * PHONE_BACK
                rot = _rot(up * PHONE_UP - rt * (sx * 0.6), -fwd, side)
            elif nm.startswith("HELD_tongs"):   # 집게 (12/10): 손잡이를 주먹으로 쥠. 손가락이 집게 방향, 손바닥이 아래에서 받쳐 감아 쥠 (예전: 편 손바닥 위에 놓임)
                m3 = mw.to_3x3(); ax = (m3 @ Vector((0, 1, 0))).normalized(); nz = (m3 @ Vector((0, 0, 1))).normalized()
                if nz.z < 0: nz = -nz
                # 12/13: 위에서 덮어 쥠 (손등이 위, 손가락이 손잡이를 아래로 감음). 예전(손바닥이 아래에서 받침)은 1인칭에서 펼친 손바닥 위에 집게를 올려 둔 것처럼 보였음
                p = mw @ Vector((0, -0.05, 0)) + nz * 0.03
                rot = _rot(ax, -nz, side)
                # 12/13: 손이 안 닿으면 상체를 앞으로 기울임 (C0-1: 집게는 그릴 위에 있는데 손은 30cm 못 미쳐 떠 있었음)
                lean = max(lean, min(LEAN_TONGS, max(0.0, (p - bm @ SH[side]).length - 0.95 * REACH)))
            elif size < 0.2:  # 작은 물건 (캔 · 시식 컵): 옆에서 감싸 쥠. 손바닥이 물건 옆면, 손가락은 앞으로 감음 (12/10: 손바닥 위에 세워 둔 것처럼 보였음)
                p = wc + rt * (sx * (half_w + 0.02)) - up * 0.02 - fwd * 0.05
                rot = _rot(fwd * 0.8 + up * 0.3, -rt * sx, side)
            else:            # 받쳐 듦: 손바닥이 위, 손가락은 앞으로, 손목은 물건 밑면에서 몸 쪽
                p = wc - up * (drop + 0.025) - fwd * 0.05
                rot = _rot(fwd, up, side)
            kind = "cup:" if (size < 0.16 and not h["phone"] and not nm.startswith("HELD_tongs")) else \
                   "grip:" if ((size < 0.2 and not h["phone"]) or nm.startswith("HELD_tongs")) else "item:"
            tg[side] = (kind + nm, p, rot)
        for nm, h in TWO.items():   # 두 손 받침: 손바닥이 위, 손가락은 앞으로. 밑면의 왼쪽 · 오른쪽 끝 안쪽을 받침
            if f not in h["f"]: continue
            mw = Matrix.LocRotScale(Vector(h["loc"][k]), Euler(h["e"][k]).to_quaternion(), Vector(h["sc"][k]))
            ctr, mn, mx = h["box"]
            corners = [mw @ Vector((x, y, z)) for x in (mn.x, mx.x) for y in (mn.y, mx.y) for z in (mn.z, mx.z)]
            wc = mw @ ctr; low = min((c - cl).dot(up) for c in corners); half = max(abs((c - wc).dot(rt)) for c in corners)
            base = wc + up * (low - (wc - cl).dot(up) - 0.03) - fwd * 0.04
            for side, sx in (("L", -1), ("R", 1)):
                tg[side] = ("item:" + nm, base + rt * (sx * half * 0.62), _rot(fwd - rt * (sx * 0.25), up, side))
        # 카트 손잡이
        if cart and not K_hid[k]:
            km = Matrix.Translation(Vector(K_loc[k])) @ Matrix.Rotation(K_rz[k], 4, "Z")
            for side, hl in zip(("L", "R"), HANDLE_LOCAL):
                if side in tg: continue
                kf = (km.to_3x3() @ Vector((0, 1, 0))).normalized()
                p = km @ Vector(hl) - kf * 0.10 + Vector((0, 0, 0.045))   # 손목은 손잡이 10cm 뒤 · 4.5cm 위: 손바닥이 손잡이 윗면에 얹히고 손가락이 앞 · 아래로 감쌈 (12/10: 6.5cm · 2cm는 손잡이가 손바닥 가운데를 뚫고 지나감)
                shw = bm @ SH[side]
                need = (p - shw).length - 0.95 * REACH
                if need <= LEAN_MAX:
                    tg[side] = ("cart", p, _rot(kf * 0.9 - Vector((0, 0, 0.3)), Vector((0, 0, -1)), side))   # 손가락이 살짝 아래로 (손잡이 앞면을 덮음)
                    lean = max(lean, need)
        # 쉼
        sitting = cl.z < 1.3
        for side in ("L", "R"):
            if side in tg: continue
            sx = -1 if side == "L" else 1
            # 12/12: 앉으면 손바닥을 허벅지 위에 얹음 (예전 (±0.17, 0.30, -0.62)은 허벅지 옆 아래에 묻혀 손가락 끝만 삐죽 보였음: E4-0 · K3-2)
            loc = Vector((sx * 0.10, 0.28, -0.49)) if sitting else Vector((sx * 0.24, -0.02, -0.80))
            dn = Vector((0, 0.3, -1)).normalized() if not sitting else Vector((0, 1, -0.2)).normalized()
            tg[side] = ("rest", bm @ loc, _rot(bm.to_3x3() @ dn, bm.to_3x3() @ (Vector((-sx, 0, 0)) if not sitting else Vector((0, 0, -1))), side))
        out.append({"body_loc": tuple(cl), "yaw": yaw, "tg": tg, "lean": lean, "hfwd": hfwd})
    return out


def _rot(up_dir, palm, side):
    """손(손목 뼈)의 방향. MPFB 손목 뼈: y = 손가락 쪽, 손바닥이 보는 쪽 = 왼손 +x · 오른손 -x (쉼 자세에서 잼, 12/9)."""
    y = up_dir.normalized(); pn = palm - y * palm.dot(y); pn = pn.normalized() if pn.length > 1e-4 else y.orthogonal().normalized()
    x = pn if side == "L" else -pn
    z = x.cross(y)
    return Matrix((x, y, z)).transposed().to_quaternion()


def smooth(plan_, frames, cut_starts):
    n = int(round(BLEND_S * bpy.context.scene.render.fps))
    # 상체 기울임: 컷 안에서 n 프레임 이동 평균 → 몸 자리를 앞 · 아래로 (어깨가 손잡이 쪽으로)
    seg = []
    for k, f in enumerate(frames):
        if f in cut_starts: seg = []
        seg.append(plan_[k]["lean"]); seg = seg[-n:]
        L = sum(seg) / len(seg)
        b = Vector(plan_[k]["body_loc"]) + plan_[k]["hfwd"] * L - Vector((0, 0, 0.35 * L))
        plan_[k]["body_loc"] = tuple(b)
    for side in ("L", "R"):
        cur = None; prev_mode = None; blend = None
        for k, f in enumerate(frames):
            mode, p, q = plan_[k]["tg"][side]
            if f in cut_starts or cur is None:
                cur = (p, q); prev_mode = mode; blend = None
            else:
                if mode != prev_mode:
                    blend = (k, cur[0].copy(), cur[1].copy()); prev_mode = mode
                if blend:
                    u = min(1.0, (k - blend[0]) / max(1, n)); u = u * u * (3 - 2 * u)
                    p = blend[1].lerp(p, u); q = blend[2].slerp(q, u)
                    if u >= 1.0: blend = None
                cur = (p, q)
            plan_[k]["tg"][side] = (mode, cur[0], cur[1])
    # 손가락 굽힘 배수: 하는 일이 바뀌면 n 프레임에 걸쳐 바뀜
    for side in ("L", "R"):
        c = None
        for k, f in enumerate(frames):
            mode = plan_[k]["tg"][side][0]
            want = CURL_K["phone"] if "HELD_phone" in mode else CURL_K.get(mode.split(":")[0], 1.0)
            c = want if (c is None or f in cut_starts) else c + max(-1.0 / n * 2.4, min(1.0 / n * 2.4, want - c))
            plan_[k].setdefault("curl", {})[side] = c
    for side in ("L", "R"):   # 폰을 쥔 정도 0..1 (검지 굽힘을 줄이는 데 씀)
        w = None
        for k, f in enumerate(frames):
            want = 1.0 if "HELD_phone" in plan_[k]["tg"][side][0] else 0.0
            w = want if (w is None or f in cut_starts) else w + max(-1.0 / n, min(1.0 / n, want - w))
            plan_[k].setdefault("pw", {})[side] = w
    return plan_


# ---------------------------------------------------------------- 키 넣기
def key_all(rig, bodyE, plan_, frames):
    from bpy_extras import anim_utils
    INT = {"LINEAR": 1}

    def fset(idb, path, index, vals):
        idb.keyframe_insert(path, index=index, frame=frames[0])
        ad = idb.animation_data; cb = anim_utils.action_get_channelbag_for_slot(ad.action, ad.action_slot)
        fc = cb.fcurves.find(path, index=max(index, 0)); fc.keyframe_points.clear(); fc.keyframe_points.add(len(frames))
        co = []
        for fr, v in zip(frames, vals): co += [fr, float(v)]
        fc.keyframe_points.foreach_set("co", co); fc.keyframe_points.foreach_set("interpolation", [1] * len(frames)); fc.update()

    for j in range(3): fset(bodyE, "location", j, [p["body_loc"][j] for p in plan_])
    fset(bodyE, "rotation_euler", 2, [p["yaw"] for p in plan_])
    for side in ("L", "R"):
        t = bpy.data.objects[f"FP_ik_{side}"]
        for j in range(3): fset(t, "location", j, [p["tg"][side][1][j] for p in plan_])
        qs = []; qp = None
        for p in plan_:
            q = p["tg"][side][2]
            if qp is not None and q.dot(qp) < 0: q = -q
            qs.append(q); qp = q
        for j in range(4): fset(t, "rotation_quaternion", j, [q[j] for q in qs])
        for bn, a in CURL.items():
            if rig.pose.bones.get(f"{bn}.{side}"):
                idx = bn.startswith("finger2")
                fset(rig, f'pose.bones["{bn}.{side}"].rotation_euler', 0, [math.radians(a) * p["curl"][side] * ((1 - (1 - PHONE_INDEX) * p["pw"][side]) if idx else 1.0) for p in plan_])


def add_fp_arms(night=None, only_frames=None):
    global SH
    s = bpy.context.scene
    night = ("camp" in s.name) if night is None else night
    rig, bodyE, SH = build(night)
    frames = only_frames or list(range(s.frame_start, s.frame_end + 1))
    tab = os.path.join(_ROOT, "Art", "Blender", "previz", f"{s.name}_previz_cuts.json")
    starts = {c["frame"] for c in json.load(open(tab, encoding="utf-8"))} if os.path.exists(tab) else set()
    p = smooth(plan(frames, starts), frames, starts)
    key_all(rig, bodyE, p, frames)
    modes = {}
    for x in p:
        for sd in ("L", "R"): modes[x["tg"][sd][0].split(":")[0]] = modes.get(x["tg"][sd][0].split(":")[0], 0) + 1
    print("FP_ARMS", s.name, len(frames), "frames", modes, flush=True)


if __name__ == "__main__" and "--" in sys.argv:
    a = sys.argv[sys.argv.index("--") + 1:]
    if "--test" in a:   # 몇 컷만: 그 컷의 프레임만 계산하고 처음 · 가운데 · 끝 3장 렌더 (저장 안 함)
        ids = [x for x in a if not x.startswith("--")]
        s = bpy.context.scene
        tab = json.load(open(os.path.join(_ROOT, "Art", "Blender", "previz", f"{s.name}_previz_cuts.json"), encoding="utf-8"))
        fr = [f for c in tab if c["cut"] in ids for f in range(c["frame"], c["frame"] + c["frames"])]
        add_fp_arms(only_frames=fr)
        s.render.resolution_percentage = 50; s.eevee.taa_render_samples = 8
        outd = os.path.join(_ROOT, "Art", "Video", "previz", "arms_test"); os.makedirs(outd, exist_ok=True)
        for c in tab:
            if c["cut"] not in ids: continue
            for k, f in enumerate((c["frame"], c["frame"] + c["frames"] // 2, c["frame"] + c["frames"] - 1)):
                s.frame_set(f); s.render.filepath = os.path.join(outd, f"{c['cut']}_{k}.png"); bpy.ops.render.render(write_still=True)
        print("FP_TEST_DONE", outd)
