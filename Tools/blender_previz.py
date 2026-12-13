"""전체 영상 프리비즈 (12/7). 컷마다 시작 → 끝 자리를 부드럽게 잇는 기본 움직임을 낮은 해상도로 렌더한다.
구도와 움직임을 확인하는 용도. 사람 · 손동작 같은 컷 고유의 연기는 아직 없다 (확인 뒤 컷마다 구현).
파일은 저장하지 않는다.

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_previz.py -- [컷ID ...] [--pct 25] [--samples 4] [--test]
  (컷ID를 안 주면 장면의 모든 컷. --board: 콘티(컷마다 처음 · 가운데 · 끝 3장, board/). --test: 같은 3장을 test/에. --fps 12: 두 장에 한 장. --fast: Workbench 빠른 초안 → frames_fast/)

결과: Art/Video/previz/frames/<컷>/f_0000.png ...   컷 목록 · 길이: Art/Video/previz/<장면>_plan.json
영상으로 묶기: python Tools/previz_assemble.py

기본 움직임 규칙
- 시작 0.3초와 끝 0.3초는 멈춰 있고, 그 사이를 사람 몸처럼 움직인다 (속도가 종 모양)
- 위치가 0.3m 넘게 바뀌면 걷는 흔들림을 속도에 비례해 넣는다: 고개 끄덕임 · 기울임(화면 전체), 오르내림 ±0.7cm, 옆 ±1cm(미는 카트도 같이)
- 손에 든 물건: 시작 · 끝에 다 있으면 자리를 잇고, 끝에만 있으면 화면 아래에서 올라오고, 시작에만 있으면 아래로 내려간다
- 정지 그림 컷(how에 "정지 이미지" / "근접 그림")은 한 장만 렌더해 2.5초 동안 보여 준다
- 길이: 컷의 sec, 없으면 이동 거리 · 도는 각도로 정함 (3~9초)

1인칭 값 (컷 파일, 프리비즈 · 최종 렌더만 씀. 콘티 그림에는 영향 없음)
  path      컷 값. 걸어가며 지나는 점 [[x, y], ...] (선반 · 팔레트를 돌아감). 동선은 Tools/blender_path_check.py로 검사
  fp_pos    프레임 값. 1인칭 눈 자리 [x, y, z]를 직접 정함 (다가가기를 하면 매대 안으로 들어가는 곳)
  fp_hold   프레임 값. 렌즈가 24mm가 아니어도 다가가지 않음 (앞 컷 끝과 같은 자리에서 시작해야 할 때)
  order     컷 값. 단계 순서 "turn,walk,pick,put" 중 쓰는 것 (예: "turn,walk" = 고개를 먼저 돌리고 걸어감). 없으면 걷기와 고개 돌림을 같이
  face_path 컷 값. 걷는 동안 가는 쪽을 봄 (돌아서 걸어갈 때)
  look_mid  컷 값. 중간에 한 번 보는 점 [x, y, z] (걸어간 뒤 안내판을 보고 → 고개를 돌림)
  from/swap 끝 프레임의 든 물건 값. 놓여 있던 자리 [x, y, z]에서 집어 듦, 집는 순간 swap 물체(진열된 같은 물건)를 숨김
  to        시작 프레임의 든 물건 값. 그 자리 [x, y, z]에 내려놓음 (다 놓으면 끝 프레임의 show가 켜짐)
  carry     컷 값. 이 컷 안에서 집어 들고 가서 내려놓는 물건 [{"prop", "from", "swap", "to", "xyz", "rot"}]
  look_dest 컷 값 0~1. 걷는 동안 가는 길 쪽과 가는 곳(끝 프레임의 보는 점) 사이 어디를 볼지 (0.3 = 가는 곳을 흘끗흘끗)
  item_t    컷 값. 손에 든 물건을 올리거나 내리기 시작하는 시각(초). 없으면 내리기는 첫 단계와 함께, 올리기는 마지막 단계 끝에 맞춤
  look_seq  컷 값. 제자리에서 시선만 차례로 옮길 점들 [[x, y, z] 또는 "item:<든 물건>", ...] → 마지막에 끝 프레임 방향 (M1-2)
  hold_items 컷 값 true. 시작 · 끝에 다 있는 든 물건을 몸 기준 자리에 고정 (고개만 돌릴 때 물건이 따라 돌지 않게)
  keep_lens 프레임 값 true. 24mm로 바꾸지 않고 컷의 렌즈를 씀 (정지 근접 그림 K0-1만)
  집기      집는 동안은 자동으로 몸을 숙이며(최대 12cm) 집는 물건 쪽을 봄
  hide/show 이름 끝에 $를 붙이면 이름 전체가 같은 물체만 (PROP_toy_box_2$가 _20을 잡지 않게)
  put_at    컷 값 0~1. 걸어가는 길의 그 지점에서 지나가며 카트에 넣고 그대로 걸어감 (12/9, 사용자: 가까울 때 넣고 카트를 끌러 감)
  aim       컷 값 true. 들고 있던 물건을 놓기 전에 먼저 놓을 곳(카트) 쪽으로 몸을 돌림 (카트는 그대로). 도는 동안 든 물건은 손과 함께 조금 내려감
            (12/9, 사용자: K0a-1 고기를 든 채 카트까지 같이 돌리는 게 이상함 → 고기를 넣은 뒤 카트를 돌림)
  raise_t · lower_t · pick_t · walk_v · z_at  컷 값. 폰을 올리는 시간(초) · 내리기 시작 시각 · 하나 집는 시간 · 걷는 속도(m/s) · 앉고 서는 걷기 구간 [0~1, 0~1]
  look_at   컷 값 [x, y, z]. 걷는 동안 look_dest로 보는 곳 (없으면 끝 프레임의 보는 점. 카트 손잡이로 갈 때는 카트 바구니 가운데)
  swap_at   컷 값. 끝 프레임의 show · hide를 켜는 단계 이름 (예: "linger1")
  grab_t    컷 값(초). 집을 때 손이 물건에 닿아 쥘 때까지 물건을 제자리에 둠 (12/11 M2-1b, 사용자: 손이 닿기 전에 컵이 먼저 뜸)
  mocap     컷 값. 폰으로 찍은 1인칭 움직임 (Tools/phone_mocap, 12/11) {"file": "Art/Mocap/<파일>.json", "mode": "full" | "layer", "t0": 녹화에서 쓸 시작 초,
            "yaw": 더 돌릴 각(도), "gain": layer 세기(기본 1), "blend_end": full의 끝 맞춤 초(기본 1.2)}
            full = 카메라 위치 · 방향을 녹화로 바꿈 (시작 자리 · 방향에 맞추고, 끝 blend_end초 동안 끝 프레임 자리로 섞어 다음 컷과 이어짐). 카트가 따라오지 않으니 카트를 세워 둔 컷용
            look = 위치 · 카트는 계획한 대로, 고개 방향만 녹화로 (AR이 안 되는 폰의 '방향만' 녹화도 됨)
            layer = 계획한 움직임은 그대로 두고 녹화의 작은 흔들림(1초보다 빠른 움직임)만 더함 (카트를 밀며 걷는 컷용)
  start_t   컷 값(초). 첫 단계(고개 돌림 · 걷기)를 시작하는 시각. 없으면 남는 시간을 처음과 끝에 반씩 (12/13 C0-1: 그릴을 일찍 내려다봐야 고기 올릴 시간이 남음)
  gt        든 물건 값 [[쥐는 곳 x, y, z], [끝 x, y, z]] (세상 기준). xyz · rot 대신 씀 (12/13 집게: 팔이 닿는 자리에 쥐는 곳을 둠)
  linger smooth  linger 항목 값 true. 점마다 멈추지 않고 천천히 흘러가며 훑음 (12/11 M5-2k)
  item_span 컷 값 [시작 초, 끝 초]. 시작 · 끝에 다 있는 든 물건이 이 시간 동안만 옮겨 감 (없으면 컷 전체). 12/11 M2-1c: 마신 뒤 고개와 컵이 같이 내려옴
  phone_lower 컷 값 true. 시작 · 끝의 다른 폰을 같은 폰으로 잇지 않고, 앞 폰은 내리고(lower_t) 뒤 폰은 올림(item_t)
  linger    컷 값. 머뭇거림 · 음미 [{"before": 단계 이름(pick · put · walk · turn · end), "sec": 초, "look": [[x, y, z], ...]}]
            그 단계 앞에 멈춰 서서 시선이 점들을 천천히 훑고 돌아옴 (12/9, 사용자: 감정이 없는 느낌 → 고민하고 음미하는 시간)
단계 겹치기 (12/9, 사용자: 내리고 · 먹고 · 집고 · 고개 돌리고가 딱딱 구분됨, 시선이 멈추는 구간이 없게)
  앞 단계가 끝나기 전에 다음 단계가 시작된다 (걷다가 돌기 시작, 돌면서 걸음을 뗌, 다가가며 손을 뻗음). OVERLAP 표
"""
import bpy, json, math, os, sys, time
from mathutils import Vector, Quaternion, Matrix, Euler

exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "blender_cut_frames.py"), encoding="utf-8").read())

FPS = 24
HOLD = 0.3
# 1인칭 규칙 (12/8, 사용자: 갑자기 확대되면 사람 눈 같지 않고, 앞으로 '슉' 가면 안 되며 다가가는 느낌이어야 함)
FP_LENS = 24.0      # 사람 눈은 줌이 없다. 모든 컷 24mm. 컷 파일의 35 · 50 · 85mm는 그만큼 다가가서 보는 것으로 바꾼다
NEAR_MIN = 0.45     # 다가가도 보는 점에서 이만큼은 떨어진다 (m)
WALK_V = 0.9        # 카트를 밀며 걷는 속도 (m/s)
WALK_TA, WALK_TD = 0.9, 1.1   # 걸음을 떼는 시간 · 멈추는 시간 (초)
TURN_V = 35.0       # 고개를 돌리는 평균 속도 (도/초)
# 1인칭 규칙 2판 (12/9, Docs/FIRST_PERSON_RULES.md). 사용자가 경로 뷰어에 메모를 단 컷(Tools/previz_memo_status.json)은
# 사용자가 확인하기 전까지 예전 값 그대로 두고, 메모가 없는 컷(마트 뒷부분 · 캠핑 전체)에만 쓴다. 전체에 쓰려면 FP2_ALL = True.
FP2 = {"walk_ta": 1.1, "walk_td": 1.2,   # 걸음을 떼고(2~3걸음) 멈추는 시간
       "turn_v": 40.0, "turn_cap": 130.0, "face_v": 45.0, "seq_v": 40.0,   # 12/11 밤: 기본은 40 (K1-1이 휙휙 돈다), 빨라야 하는 컷은 컷 값 turn_v   # 12/11 저녁 (사용자: 도는 게 슬로모션 같고 사람 1인칭치고 부드러움) 30 · 32 → 55 · 130 (뒤로 돌기 180도 ≈ 1.5~3초)   # 평균 30도/초 → 최소 저크 곡선의 정점 약 56도/초 (영상 생성 한계 60도/초 아래).
       # 컷 값 turn_v(예: K0b-1 55도/초로 카트 U턴 171도를 3.2초에, 정점 97도/초)도 turn_cap을 넘지 않게
       "lg_min": 0.5, "lg_dwell": 0.6,   # 훑어보기: 한 번 옮기는 최소 시간 · 점마다 머무는 시간 (제품 하나에 평균 0.55초 머묾)
       "pitch_free": -0.13}   # 카트 없이 걸을 때 고개 (카트를 밀 때는 -0.24 그대로: 바구니가 보여야 함)
FP2["lg_v"] = 45.0   # 12/11 저녁 30 → 45   # 훑어보기에서 한 번 옮기는 평균 속도 (예전 40 → 정점 약 75도/초)
FP2_ALL = True    # 12/9 사용자: 메모 컷에도 2판 (시간 값은 단계 시간에 맞춰 옮김: item_t · actors, 글 시점)
_FP2_NOW = False   # mix가 컷마다 정함 (_qturn처럼 컷 정보를 받지 않는 함수용)
try:
    FP2_SKIP = {e["cut"] for e in json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "previz_memo_status.json"), encoding="utf-8"))}
except Exception:
    FP2_SKIP = set()


def _head_share(deg):
    """시선을 옮길 때 화면(고개)이 맡는 몫: 작은 이동은 눈이 대부분 맡음 (Sidenmark & Gellersen 2019).
    실제 사람은 25도 이하에서 고개가 10% 미만이지만, 화면이 안 움직이면 어디를 보는지 안 읽혀서 60%부터 시작 (우리 값)."""
    return 0.6 + 0.25 * min(1.0, max(0.0, (deg - 15.0) / 30.0))
STILL_KEYS = ("정지 이미지", "근접 그림")
HANDMADE = ("S0-1", "S0-2", "S1-1")
# 단계 겹치기 (12/9): (앞 단계, 다음 단계) → 겹치는 초 = f(앞 단계 길이, 다음 단계 길이)
OVERLAP = {("face", "walk"): lambda d1, d2: min(0.6, 0.5 * d1), ("walk", "turn"): lambda d1, d2: min(0.8, 0.4 * d2),
           ("turn", "walk"): lambda d1, d2: min(0.6, 0.35 * d1), ("walk", "pick"): lambda d1, d2: 0.35, ("walk", "put"): lambda d1, d2: 0.4,
           ("pick", "walk"): lambda d1, d2: 0.35, ("put", "walk"): lambda d1, d2: 0.3, ("turn", "pick"): lambda d1, d2: 0.3,
           ("turn", "put"): lambda d1, d2: 0.3}   # 손으로 만든 움직임이 이미 있음 (blender_ref_video.py). 이어 붙일 때 그 영상을 씀


def _u(t, a, b):
    """a~b 초 사이 0→1, 최소 저크(사람 몸의 움직임)."""
    if t <= a: return 0.0
    if t >= b: return 1.0
    x = (t - a) / (b - a)
    return x * x * x * (10 - 15 * x + 6 * x * x)


def _v(t, a, b):
    """_u의 속도, 가장 빠를 때 1."""
    if t <= a or t >= b: return 0.0
    x = (t - a) / (b - a)
    return 16 * x * x * (1 - x) * (1 - x)


ITEM_KEYS = ("from", "to", "swap", "back", "slot")   # 물건을 집거나 내려놓는 값 (프리비즈 전용)
PICK_T = 1.3      # 물건 하나를 집어 드는 시간 (초)
PUT_T = 1.2       # 내려놓는 시간
RAISE_T = 1.1     # 손에 든 물건을 화면 아래에서 들어 올리는 시간 (컷 값 item_t: 올리기 · 내리기 시작 시각을 정함)
LOWER_T = 1.0     # 화면 아래로 내리는 시간


def _hit(name, pats):
    """물체 이름이 목록에 걸리는지: 앞부분이 같으면 걸림, 끝이 $이면 이름 전체가 같아야 걸림 (PROP_toy_box_2가 _20까지 잡지 않게)."""
    for p in pats or ():
        if (name == p[:-1]) if p.endswith("$") else name.startswith(p):
            return True
    return False


def resolve(cut, which):
    """컷 파일의 시작/끝 프레임을 카메라 · 카트 · 든 물건 값으로 푼다 (blender_cut_frames와 같은 규칙 + 1인칭 값)."""
    fr = cut[which]
    pos = Vector(fr["pos"]); fp = fr.get("fp_pos")
    loc = Vector(fp) if fp else pos.copy()
    # 폰 · 물건을 가슴 높이에서 볼 때도 카트는 걸을 때와 같은 거리에 둔다 (12/8, 사용자: 폰을 꺼낼 때 카트가 끌려옴).
    # 콘티 규칙(blender_cut_frames)은 손잡이 바로 뒤(0.8m)로 당겨 그려서, 이어지는 영상에서는 카트가 움직였다
    def _keep(f):
        return dict(f, cart_fwd=CART_FWD_WALK) if (f.get("chest") and "cart_fwd" not in f and not isinstance(f.get("target"), str)) else f
    xf = _cart_xf(_keep(fr), _keep(cut["start"]))
    if xf and fp and fr.get("cart", "front") == "front":   # 카트를 밀고 그 자리까지 감
        xf = (xf[0] + Vector((loc.x - pos.x, loc.y - pos.y, 0)), xf[1])
    t = fr["target"]
    if isinstance(t, str):
        base = xf if xf else (Vector((loc.x, loc.y, 0)), 0.0)
        t = _local(base[0], base[1], PHONE_LOCAL if t == "phone" else BASKET_LOCAL)
    items = [dict(it) for it in fr.get("held", [])]
    ch = fr.get("chest")
    if ch:
        near = ch.get("near", any(str(it["prop"]).startswith("phone_") for it in ch["items"]))
        post = {("stand", True): (0.21, 0.15), ("sit", True): (0.21, 0.14), ("car", True): (0.20, 0.15),
                ("stand", False): (0.27, 0.19), ("sit", False): (0.26, 0.18), ("car", False): (0.26, 0.18)}[(ch.get("posture", "stand"), bool(near))]
        post = (ch.get("fwd", post[0]), ch.get("drop", post[1]))
        d = Vector(t) - loc; d.z = 0
        d = d.normalized() if d.length > 1e-6 else Vector((0, 1, 0))
        right = Vector((d.y, -d.x, 0))
        center = loc + d * post[0] - Vector((0, 0, post[1]))
        look = center + right * ch.get("look_side", 0.0) + Vector((0, 0, ch.get("look_up", 0.03)))
        if ch.get("look", True):
            t = look
        quat = (Vector(t) - loc).to_track_quat("-Z", "Y")
        inv = (Matrix.Translation(loc) @ quat.to_matrix().to_4x4()).inverted()
        # 든 물건의 방향(rot)은 몸 기준(가운데를 보는 고개)으로 정한다. 고개를 옆으로 돌린 프레임(look_side)에서도 손의 물건은 같은 방향
        # (12/9, 사용자: M1-2 끝에서 K0a-1로 넘어갈 때 고기 방향이 뚝 바뀜 → 고개 기준이라 돌린 만큼 물건도 돌아 있었음)
        qbase = (center + Vector((0, 0, 0.03)) - loc).to_track_quat("-Z", "Y")
        rfix = quat.inverted() @ qbase
        for it in ch["items"]:
            w = center + right * it.get("side", 0.0) + Vector((0, 0, it.get("up", 0.0)))
            pc = inv @ w
            r0 = it.get("rot", [-8, 0, 0])
            if ch.get("look", True) and (ch.get("look_side", 0.0) or ch.get("look_up", 0.03) != 0.03):
                eu = (rfix.to_matrix() @ Euler([math.radians(v) for v in r0], "XYZ").to_matrix()).to_euler("XYZ")
                r0 = [math.degrees(eu.x), math.degrees(eu.y), math.degrees(eu.z)]
            items.append(dict({"prop": it["prop"], "xyz": [pc.x, pc.y, -pc.z], "rot": r0}, **{k: it[k] for k in ITEM_KEYS if k in it}))
    else:
        quat = (Vector(t) - loc).to_track_quat("-Z", "Y")
    lens = fr.get("lens", cut["lens"])
    # 집어 든 물건의 진열품(swap)은 그 뒤로 계속 숨김: 이 프레임에 든 물건 + (끝 프레임이면) 시작 프레임에 들고 있던 물건 (12/8 오후, 사용자: 꺼내고 다시 물건이 생김)
    def _sw(f, keep_back=True):
        its = list(f.get("held") or []) + list((f.get("chest") or {}).get("items") or [])
        return [x for it in its for x in (it.get("swap") or []) if keep_back or not it.get("back")]
    # back: 시작 프레임에 들고 있던 물건을 제자리(진열품 자리)에 되돌려 놓음 → 끝 프레임에서는 진열품이 다시 보임 (12/9, K0k · K0l)
    taken = _sw(fr) + (_sw(cut["start"], False) if which == "end" else [])
    hide0 = list(fr.get("hide") or []); hide0 += [x for x in taken if x not in hide0]
    if lens != FP_LENS and not fp and not ch and not fr.get("fp_hold"):
        # 줌 대신 다가가기: 보는 점이 4m 안이면 같은 크기로 보이는 거리까지 다가간다 (fp_hold: 앞 컷 끝과 같은 자리에서 시작해야 하는 프레임)
        dv = Vector(t) - loc
        if dv.length < 4.0:
            new = Vector(t) - dv.normalized() * max(NEAR_MIN, dv.length * FP_LENS / lens)
            if xf and fr.get("cart", "front") == "front":
                xf = (xf[0] + Vector((new.x - loc.x, new.y - loc.y, 0)), xf[1])
            loc = new
    for it in items:
        if it.get("gt"):   # 12/13: 든 물건을 쥐는 곳 · 끝(세상 기준)으로 줌 → 이 프레임의 카메라 기준 xyz · rot으로 (길이 방향 +y = 쥐는 곳 → 끝, 납작한 면 +z = 위)
            G, T = Vector(it["gt"][0]), Vector(it["gt"][1])
            y_ = (T - G).normalized(); z_ = Vector((0, 0, 1)); z_ = (z_ - y_ * z_.dot(y_)).normalized(); x_ = y_.cross(z_)
            lm = (Matrix.Translation(loc) @ quat.to_matrix().to_4x4()).inverted() @ Matrix.Translation(G) @ Matrix((x_, y_, z_)).transposed().to_4x4()
            tr = lm.to_translation(); eu = lm.to_euler("XYZ")
            it["xyz"] = [tr.x, tr.y, -tr.z]; it["rot"] = [math.degrees(eu.x), math.degrees(eu.y), math.degrees(eu.z)]
    end = which == "end"
    # keep_lens: 정지 근접 그림 한 장(K0-1 폰 근접)은 컷으로 바뀌는 그림이라 렌즈를 지킴 (움직이는 줌이 아님, 12/8 오후)
    return {"loc": loc, "quat": quat, "lens": float(lens) if fr.get("keep_lens") else FP_LENS, "cart": xf, "items": items,
            "path": cut.get("path") if end else None, "order": cut.get("order") if end else None,
            "face_path": bool(cut.get("face_path")) if end else False, "look_mid": cut.get("look_mid") if end else None,
            "carry": (cut.get("carry") or []) if end else [],
            "look_dest": float(cut.get("look_dest") or 0.0) if end else 0.0, "tgt": Vector(cut["look_at"]) if (end and cut.get("look_at")) else Vector(t), "item_t": cut.get("item_t") if end else None,
            "cart_glue": bool(cut.get("cart_glue")) if end else False, "turn_v": cut.get("turn_v") if end else None,
            "cart_spin": bool(cut.get("cart_spin")) if end else False, "turn_path": bool(cut.get("turn_path")) if end else False,
            "look_seq": cut.get("look_seq") if end else None, "glance": cut.get("glance") if end else None, "wander": cut.get("wander") if end else None, "hold_items": bool(cut.get("hold_items")) if end else False,
            "actors": cut.get("actors") if end else None, "look_follow": cut.get("look_follow") if end else None, "reach": bool(cut.get("reach")) if end else False, "walk_rel": bool(cut.get("walk_rel")) if end else False, "linger": cut.get("linger") if end else None, "item_span": cut.get("item_span") if end else None, "grab_t": cut.get("grab_t") if end else None, "put_at": cut.get("put_at") if end else None, "mocap": (cut.get("mocap") if not os.environ.get("PREVIZ_NO_MOCAP") else None) if end else None,
            **{k: (cut.get(k) if end else None) for k in ("aim", "raise_t", "lower_t", "pick_t", "walk_v", "z_at", "phone_lower", "swap_at", "swap_t", "start_t")}, "cart_push": bool(cut.get("cart_push")) if end else False,
            "hide": hide0, "show": fr.get("show") or [], "move": fr.get("move"), "clock": fr.get("clock"),
            "fp2": FP2_ALL or cut.get("id") not in FP2_SKIP}


def _route(a, b):
    """몸이 지나는 길 (xy 점들). 컷의 path(돌아가는 점들)가 있으면 그 점들을 지나는 둥근 곡선, 없으면 직선."""
    pts = [Vector((a["loc"].x, a["loc"].y))] + [Vector((p[0], p[1])) for p in (b.get("path") or [])] + [Vector((b["loc"].x, b["loc"].y))]
    if len(pts) == 2:
        return pts
    P = [pts[0]] + pts + [pts[-1]]; out = []
    for i in range(1, len(P) - 2):   # Catmull-Rom: 모든 점을 지남
        p0, p1, p2, p3 = P[i - 1], P[i], P[i + 1], P[i + 2]
        for k in range(16):
            s = k / 16
            out.append(0.5 * (2 * p1 + (p2 - p0) * s + (2 * p0 - 5 * p1 + 4 * p2 - p3) * s * s + (3 * p1 - p0 - 3 * p2 + p3) * s * s * s))
    out.append(pts[-1])
    return out


def _along(pts, f):
    """길 위 f(0~1) 지점과 그곳의 진행 방향."""
    L = [0.0]
    for i in range(1, len(pts)):
        L.append(L[-1] + (pts[i] - pts[i - 1]).length)
    s = min(max(f, 0.0), 1.0) * L[-1]
    for i in range(1, len(pts)):
        if L[i] >= s or i == len(pts) - 1:
            seg = pts[i] - pts[i - 1]; k = (s - L[i - 1]) / max(seg.length, 1e-9)
            return pts[i - 1] + seg * min(max(k, 0.0), 1.0), (seg.normalized() if seg.length > 1e-9 else Vector((0, 1)))
    return pts[-1], Vector((0, 1))


def _plen(a, b):
    r = _route(a, b)
    return sum((r[i] - r[i - 1]).length for i in range(1, len(r)))


def _angle(a, b):
    """두 고개 방향 사이의 가장 짧은 각도 (도). rotation_difference().angle은 q와 -q가 같은 방향인데도 360도에 가깝게 셀 때가 있어
    (12/8: K3-1이 40도를 돌면서 10초 넘게 걸렸음) 내적으로 잰다."""
    return math.degrees(2 * math.acos(min(1.0, abs(a.dot(b)))))


def _dist(a, b):
    return (Vector((b["loc"].x, b["loc"].y)) - Vector((a["loc"].x, a["loc"].y))).length


def _gaze(route, f, ahead=None):
    """걸으며 보는 방향: 길 위로 ahead m 앞의 점 쪽 (꺾이는 곳에서 고개가 갑자기 돌지 않게).
    규칙 2판: 1.4m (약 1.5초 앞, Matthis 2018). 예전 0.8m는 좁게 도는 길(K0k-3 U턴)에서 고개가 초당 90도로 돌았음."""
    if ahead is None: ahead = 1.4 if _FP2_NOW else 0.8
    L = sum((route[i] - route[i - 1]).length for i in range(1, len(route)))
    p, tan = _along(route, f); s2 = f * L + ahead
    if s2 <= L:
        q, _ = _along(route, s2 / max(L, 1e-6))
    else:   # 길 끝을 넘으면 마지막 방향으로 길을 늘려서 봄 (예전: 끝점이 몸에 가까워지면 방향이 흔들리다 5cm 안에서 진행 방향으로 툭 바뀜, 12/8 밤 2차 M2-2m 8.8초)
        _, tl = _along(route, 1.0); q = route[-1] + tl * (s2 - L)
    g = q - p
    return g.normalized() if g.length > 1e-6 else tan


def _qpath(tan, pz=-0.24):
    """걸어가는 쪽을 보는 고개 (조금 아래로)."""
    return Vector((tan.x, tan.y, pz)).normalized().to_track_quat("-Z", "Y")   # 12/9: -0.3 → -0.24 (사용자: 고개를 왜 내리고 가는지 모르겠음, S1-3)


def _qwalk(b, loc, gz):
    """걷는 동안의 고개: 가는 길 쪽, look_dest만큼 가는 곳(끝 프레임의 보는 점) 쪽으로 (12/8, 사용자: 가는 곳을 자연스럽게 보되 너무 응시하지는 않게).
    규칙 2판: 카트 없이 걸을 때는 거의 수평 (평평한 바닥에서는 시선이 수평선 근처, 약 1.5초 앞을 봄)."""
    q = _qpath(gz, FP2["pitch_free"] if (b.get("fp2") and not b.get("cart")) else -0.24)
    w = b.get("look_dest") or 0.0
    if w > 0:
        d = b["tgt"] - loc
        k = _u(d.length, 0.3, 0.8)   # 가까워지면 천천히 줄임 (예전: 0.3m에서 툭 끊김)
        if k > 0:
            q = q.slerp(d.to_track_quat("-Z", "Y"), w * k)
    return q


def _picks(a, b):
    ap = {x["prop"] for x in a["items"]}
    return [i for i in b["items"] if i.get("from") and i["prop"] not in ap] + [c for c in b["carry"] if c.get("from")]


def _puts(a, b):
    bp = {x["prop"] for x in b["items"]}
    return [i for i in a["items"] if i.get("to") and i["prop"] not in bp] + [c for c in b["carry"] if c.get("to")]


LG_V, LG_MIN, LG_DWELL = 40.0, 0.8, 0.4   # 머뭇거림: 시선을 옮기는 평균 속도(도/초) · 한 번 옮기는 최소 시간 · 점마다 머무는 시간


def _lg_offs(pts, loc, q, fp2=False):
    """머뭇거림의 보는 점들을 지금 고개(q) 기준 좌우 · 위아래 각도(라디안)로. 처음과 끝은 지금 고개 (0, 0).
    규칙 2판: 고개는 보는 점까지의 각도 중 _head_share만큼만 감 (나머지는 눈이 맡아 화면에 안 보임)."""
    y0, p0 = _yp(q); offs = [(0.0, 0.0)]
    for pt in pts:
        yt, pt_ = _yp((Vector(pt) - loc).to_track_quat("-Z", "Y")); dy, dp = ((yt - y0 + math.pi) % (2 * math.pi) - math.pi), pt_ - p0
        if fp2:
            k = _head_share(math.degrees(math.hypot(dy, dp))); dy, dp = dy * k, dp * k
        offs.append((dy, dp))
    offs.append((0.0, 0.0))
    return offs


def _lg_segs(offs, fp2=False, smooth=False):
    """구간마다 (옮기는 시간, 머무는 시간): 옮기는 각도에 비례 (12/9: 같은 시간으로 나누면 큰 각도에서 초당 290도로 휙 돌았음).
    규칙 2판: 옮기기 최소 0.5초, 점마다 0.6초 머묾 (이동–멈춤 반복, 평균 10~20도/초)."""
    mn, dw = (FP2["lg_min"], FP2["lg_dwell"]) if fp2 else (LG_MIN, LG_DWELL)
    out = []
    for i in range(len(offs) - 1):
        ang = math.degrees(math.hypot((offs[i + 1][0] - offs[i][0]) * math.cos(offs[i][1]), offs[i + 1][1] - offs[i][1]))
        out.append((max(mn, ang / (FP2["lg_v"] if fp2 else LG_V)), dw if i < len(offs) - 2 else 0.0))
    if smooth:   # linger 값 smooth (12/11, 사용자: M5-2k 시선이 딱딱 끊김): 멈추지 않고 천천히 흘러가며 훑음 (머무는 시간을 옮기는 시간에 합침)
        out = [(m * 1.5 + d, 0.0) for m, d in out]
    return out


def _plan(a, b):
    """컷 안의 단계 순서와 각 단계에 드는 시간. 단계: turn(제자리에서 고개 · 몸 돌림) walk(걷기) pick(집기) put(내려놓기).
    컷 값 order로 순서를 정한다 (예: "turn,walk" = 고개를 먼저 돌리고 걸어감). 없으면 걷기와 고개 돌림을 같이."""
    global _FP2_NOW
    _FP2_NOW = bool(b.get("fp2"))
    walk = _dist(a, b) > 0.3
    picks, puts = _picks(a, b), _puts(a, b)
    order = [x.strip() for x in b["order"].split(",")] if b.get("order") else (["walk"] if walk else ["turn"])
    if not walk: order = [o for o in order if o != "walk"]
    if picks and "pick" not in order: order.append("pick")
    if puts and "put" not in order: order.append("put")
    if "turn" not in order and "walk" not in order: order.insert(0, "turn")
    qa, qb = a["quat"], b["quat"]
    qaim = None
    if b.get("aim") and puts:   # 놓을 곳 쪽으로 먼저 돎: 그 뒤 단계는 이 방향에서 시작
        qaim = (Vector(puts[0]["to"]) - a["loc"]).to_track_quat("-Z", "Y"); aim_ang = _angle(qa, qaim); qa = qaim
    qt = None   # turn_path: 몸을 돌릴 방향 (걸어갈 길 쪽)
    route = _route(a, b) if walk else None
    qm = None
    if b.get("look_mid"):   # 중간에 한 번 보는 곳
        at = b["loc"] if ("walk" in order and "turn" in order and order.index("walk") < order.index("turn")) else a["loc"]
        qm = (Vector(b["look_mid"]) - at).to_track_quat("-Z", "Y")
    both = "walk" in order and "turn" in order
    w_first = both and order.index("walk") < order.index("turn")
    if both and w_first:
        # 걷기 끝의 고개 = 걷는 동안의 고개(_qwalk, look_dest 포함)와 같게 (12/8 오후: look_dest가 있으면 돌기 시작할 때 고개가 툭 튐)
        _e = _along(route, 1.0)[0]
        h0 = qm or (_qwalk(b, Vector((_e.x, _e.y, b["loc"].z)), _along(route, 1.0)[1]) if b.get("face_path") else qa)
        turn_ang = _angle(h0, qb)
    elif both:
        h0 = None; turn_ang = _angle(qa, qb)
        if b.get("turn_path") and route:   # 걸어갈 길 쪽으로 돎 (mix의 turn_path 설명)
            qt = _qwalk(b, Vector((route[0].x, route[0].y, a["loc"].z)), _gaze(route, 0.0)); turn_ang = _angle(qa, qt)
    else:
        h0 = None; turn_ang = (_angle(qa, qm) + _angle(qm, qb)) if qm else _angle(qa, qb)
    dur = {}
    f2 = bool(b.get("fp2"))
    TURN_V = min(b.get("turn_v") or FP2["turn_v"], FP2["turn_cap"]) if f2 else (b.get("turn_v") or globals()["TURN_V"])   # 컷 값 turn_v: 몸을 돌리는 속도 (도/초)
    ta, td = (FP2["walk_ta"], FP2["walk_td"]) if f2 else (WALK_TA, WALK_TD)
    walk_t = (_plen(a, b) + abs(b["loc"].z - a["loc"].z)) / (b.get("walk_v") or WALK_V) + (ta + td) / 2 if walk else 0.0
    if both:
        dur["turn"] = max(1.0, turn_ang / TURN_V); dur["walk"] = walk_t
    elif walk:
        dur["walk"] = max(walk_t, 1.6, turn_ang / TURN_V)
    else:
        dur["turn"] = max(1.6, turn_ang / TURN_V)
    if b.get("cart_glue") and a["cart"] and "turn" in dur:
        # 카트를 잡고 돌 때 카트는 몸이 도는 각도 + 처음 몸과 어긋난 각도만큼 돈다 → 그 각도로 시간을 잡음 (12/8 밤 2차, K0i-1 카트가 초당 184도로 휙 돎)
        f0 = qa @ Vector((0, 0, -1)); rr0 = abs(math.degrees((a["cart"][1] - math.atan2(-f0.x, f0.y) + math.pi) % (2 * math.pi) - math.pi))
        dur["turn"] = max(dur["turn"], (turn_ang + rr0) / TURN_V)
    dur["pick"] = (b.get("pick_t") or PICK_T) * len(picks) + 0.2
    dur["put"] = PUT_T + 0.4 * max(0, len(puts) - 1) + 0.2   # 여러 개는 거의 같이 내려놓음
    if b.get("reach"): dur["put"] += 2.0   # 카트 쪽으로 몸을 내밀었다가 돌아오는 시간 (mix의 reach 설명)
    seq = None
    if b.get("look_seq") and not walk:   # 제자리에서 시선만 여러 곳으로: 옮기고(최소 0.7초, 60도/초) 잠깐 머묾(0.7초) (12/8 오후, M1-2)
        ca = Matrix.Translation(a["loc"]) @ a["quat"].to_matrix().to_4x4(); ai = {i["prop"]: i for i in a["items"]}
        seq, qp = [], qa
        for pt in b["look_seq"]:
            if isinstance(pt, str) and pt.startswith("item:"):
                x, y, d = ai[pt[5:]]["xyz"]; w = ca @ Vector((x, y, -d))
            else:
                w = Vector(pt)
            # 12/8 밤 2차 (사용자: 좌 · 우 · 가운데가 딱딱함, 가운데는 안 봐도 됨, 이즈인 · 이즈아웃): 70도/초 → 35도/초, 최소 0.9초
            sv = FP2["seq_v"] if f2 else 35.0
            q = (w - a["loc"]).to_track_quat("-Z", "Y"); seq.append((q, max(0.9, _angle(qp, q) / sv), 0.8)); qp = q
        seq.append((qb, max(0.9, _angle(qp, qb) / (FP2["seq_v"] if f2 else 35.0)), 0.0))
        order = ["turn"]; dur["turn"] = sum(m + s for _, m, s in seq)
    face = None
    if walk and b.get("face_path") and not b.get("walk_rel") and not (both and not w_first):   # 돌아서 걸어갈 때: 먼저 제자리에서 가는 쪽으로 돌아섬 (walk_rel은 걸으며 풂)
        # 돌아서는 방향 = 걷기 시작할 때의 고개(look_dest 포함). 길 방향으로만 돌면 걸음을 뗄 때 가는 곳 쪽으로 휙 다시 돌았음 (12/9 M2-2m)
        qp0 = _qwalk(b, Vector((route[0].x, route[0].y, a["loc"].z)), _gaze(route, 0.0)); a0 = _angle(qa, qp0)
        if a0 > 45:
            face = qp0; order.insert(order.index("walk"), "face"); dur["face"] = max(0.8, a0 / (FP2["face_v"] if f2 else 55.0))   # 평균 55도/초 (가장 빠를 때 약 100도/초). 2판 45도/초
    if qaim is not None:
        order.insert(0, "aim"); dur["aim"] = max(1.4, aim_ang / (FP2["turn_cap"] if f2 else 60.0))
    put_at = b.get("put_at") if (walk and puts and "put" in order) else None
    if put_at is not None: order.remove("put")   # 걷는 동안 넣음 (_windows가 걷기 창 안에 둠)
    for j, lg in enumerate(b.get("linger") or []):   # 머뭇거림: 그 단계 앞에 끼움 (end = 맨 끝)
        bf = lg.get("before", "end")
        nm = f"linger{j}"; dur[nm] = float(lg.get("sec", 1.5))
        if lg.get("look"):   # 보는 점이 있으면 각도만큼은 시간을 줌 (컷 값 sec보다 짧아지지 않음)
            pos = order.index(bf) if bf in order else len(order)
            after_walk = any(o in ("walk", "turn", "face") for o in order[:pos])   # 움직인 뒤면 끝 자리 · 끝 방향 기준
            offs = _lg_offs(lg["look"], b["loc"] if after_walk else a["loc"], qb if after_walk else qa, b.get("fp2"))
            dur[nm] = max(dur[nm], sum(m + d for m, d in _lg_segs(offs, b.get("fp2"), lg.get("smooth"))))
        order.insert(order.index(bf) if bf in order else len(order), nm)
    ov = {}
    for o1, o2 in zip(order, order[1:]):
        f = OVERLAP.get((o1, o2))
        if f and not (b.get("reach") and o2 == "put"):
            ov[o2] = min(f(dur[o1], dur[o2]), 0.45 * dur[o1], 0.45 * dur[o2])
    return {"order": order, "dur": dur, "qm": qm, "qt": qt, "h0": h0, "w_first": w_first, "both": both, "walk": walk, "face": face, "seq": seq,
            "route": route, "picks": picks, "puts": puts, "ov": ov, "put_at": put_at, "aim": qaim, "fp2": f2, "t0": b.get("start_t"), "need": sum(dur[o] for o in order) - sum(ov.values())}


def _windows(P, sec):
    """단계마다 [시작, 끝] 초. 컷이 더 길면 걷기만 조금(최대 25%) 천천히 하고, 남는 시간은 처음과 끝에 가만히 있는 시간으로 나눈다
    (12/8: 같은 비율로 늘리면 40도 고개 돌림이 몇 초에 걸친 느린 패닝이 되어 사람 같지 않았음)."""
    free = max(0.0, sec - 2 * HOLD - P["need"]); kw = 1.0
    if free > 0 and "walk" in P["order"]:
        add = min(free, 0.25 * P["dur"]["walk"]); kw = 1 + add / P["dur"]["walk"]; free -= add
    t = HOLD + free * 0.5 if P.get("t0") is None else float(P["t0"]); w = {}   # 컷 값 start_t (12/13): 첫 단계를 시작하는 시각. 없으면 남는 시간을 앞뒤로 나눔
    for o in P["order"]:
        d = P["dur"][o] * (kw if o == "walk" else 1.0); t0 = t - P.get("ov", {}).get(o, 0.0)
        w[o] = (t0, t0 + d); t = max(t, t0 + d)
    if P.get("put_at") is not None and "walk" in w:
        # 걸어가는 길에서 넣을 곳(카트 속)에 가장 가까워지는 순간을 가운데로 (put_at "auto"), 숫자면 길의 그 비율
        ws, we = w["walk"]; pa = P["put_at"]; R = P["route"]
        if pa == "auto":
            tw = Vector(P["puts"][0]["to"]); pa = min((math.hypot(_along(R, i / 100)[0].x - tw.x, _along(R, i / 100)[0].y - tw.y), i / 100) for i in range(101))[1]
        tc = we
        for i in range(401):
            tt = ws + (we - ws) * i / 400
            if walk_frac(tt, ws, we, P.get("fp2"))[0] >= pa: tc = tt; break
        d = P["dur"]["put"]; s0 = max(ws + 0.3, min(tc - 0.5 * d, we - d)); w["put"] = (s0, s0 + d)
    return w


def seconds(cut, a, b, still):
    """컷 길이. 단계(고개 돌림 · 걷기 · 집기 · 내려놓기) 시간의 합 (컷 파일의 sec보다 짧아지지 않음)."""
    if still:
        return 2.5
    s = 2 * HOLD + _plan(a, b)["need"]
    if {i["prop"] for i in a["items"]} != {i["prop"] for i in b["items"]}:
        s = max(s, 3.5)
    s = max(s, float(cut.get("sec") or 0), 3.0)
    mc = cut.get("mocap")
    if mc and mc.get("mode", "full") == "full":   # 폰 녹화 길이 그대로 (녹화가 컷보다 짧으면 마지막 자세로 멈춤)
        s = max(3.0, _mocap_load(mc["file"])["T"][-1] - float(mc.get("t0", 0)))
    return round(s * 2 + 0.49) / 2


_MOCAP = {}
def _mocap_load(path):
    """폰 녹화(WebXR: 오른손 y 위 -z 앞) → Blender(z 위). 카메라 지역 축은 둘 다 -Z 앞 · Y 위라 몸 쪽 회전만 X축 90도 돌림."""
    if path in _MOCAP: return _MOCAP[path]
    full = path if os.path.isabs(path) else os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), path)
    d = json.load(open(full, encoding="utf-8"))
    # frame "enu" = 방향만 녹화 (AR 없는 폰의 deviceorientation): 이미 z 위 좌표, 위치는 없음 (12/11)
    qc = Quaternion() if d.get("frame") == "enu" else Quaternion((1, 0, 0), math.pi / 2)
    T, Pp, Q = [], [], []
    for t, x, y, z, qx, qy, qz, qw, lost in d["samples"]:
        if T and t <= T[-1]: continue
        T.append(t); Pp.append(qc @ Vector((x, y, z))); q = qc @ Quaternion((qw, qx, qy, qz))
        if Q and Q[-1].dot(q) < 0: q.negate()
        Q.append(q)
    _MOCAP[path] = {"T": T, "P": Pp, "Q": Q}
    return _MOCAP[path]


def _mocap_at(m, t):
    T = m["T"]; t = min(max(t, T[0]), T[-1])
    lo, hi = 0, len(T) - 1
    while hi - lo > 1:
        mid = (lo + hi) // 2
        if T[mid] <= t: lo = mid
        else: hi = mid
    u = 0.0 if T[hi] == T[lo] else (t - T[lo]) / (T[hi] - T[lo])
    return m["P"][lo].lerp(m["P"][hi], u), m["Q"][lo].slerp(m["Q"][hi], u)


def _mocap_smooth(m, t, w=0.5):
    """t 앞뒤 w초의 평균 자세 (느린 움직임). layer에서 이것을 빼면 빠른 흔들림만 남음."""
    ps, qs = Vector((0, 0, 0)), None; n = 9
    for i in range(n):
        p, q = _mocap_at(m, t - w + 2 * w * i / (n - 1)); ps += p
        qs = q.copy() if qs is None else qs.slerp(q, 1.0 / (i + 1))
    return ps / n, qs


def _heading(q):
    f = q @ Vector((0, 0, -1)); return math.atan2(-f.x, f.y)


def _apply_mocap(b, a, t, sec, loc, quat):
    mc = b["mocap"]; m = _mocap_load(mc["file"]); t0 = float(mc.get("t0", 0)); mode = mc.get("mode", "full")
    if mode == "layer":
        g = float(mc.get("gain", 1.0)); p, q = _mocap_at(m, t0 + t); ps, qsm = _mocap_smooth(m, t0 + t)
        dq = q @ qsm.inverted(); rz = Quaternion((0, 0, 1), _heading(quat) - _heading(qsm))
        dq = rz @ dq @ rz.inverted(); dq = Quaternion().slerp(dq, g)
        ease = _u(t, 0.0, 0.6) * (1 - _u(t, sec - 0.6, sec))   # 컷 처음 · 끝은 계획한 자세 그대로 (이음새)
        return loc + (rz @ (p - ps)) * g * ease, Quaternion().slerp(dq, ease) @ quat
    P0, Q0 = _mocap_at(m, t0); p, q = _mocap_at(m, t0 + t)
    if mode == "look":   # 고개 방향만 녹화로 (위치 · 카트는 계획한 대로). 처음 방향을 컷 시작 방향에 맞추고 끝 blend_end초에 계획한 방향으로
        rz = Quaternion((0, 0, 1), _heading(a["quat"]) - _heading(Q0) + math.radians(float(mc.get("yaw", 0))))
        k = _u(t, sec - float(mc.get("blend_end", 1.2)), sec - HOLD * 0.5)
        return loc, (rz @ q).slerp(quat, k)
    rz = Quaternion((0, 0, 1), _heading(a["quat"]) - _heading(Q0) + math.radians(float(mc.get("yaw", 0))))
    d = rz @ (p - P0); ml = a["loc"] + d; mq = rz @ q
    k = _u(t, sec - float(mc.get("blend_end", 1.2)), sec - HOLD * 0.5)
    return ml.lerp(b["loc"], k), mq.slerp(b["quat"], k)   # 끝 프레임 자리 · 방향으로 (계획한 움직임은 녹화 길이에 맞춰 줄어 끝에 안 닿을 수 있음)


def walk_frac(t, t0, t1, fp2=False):
    """걷는 위치 (0~1)와 속도 비율 (0~1): 천천히 걸음을 떼고 → 같은 속도로 걷고 → 천천히 멈춤."""
    T = max(t1 - t0, 1e-3); ta, td = (FP2["walk_ta"], FP2["walk_td"]) if fp2 else (WALK_TA, WALK_TD)
    if ta + td > T:
        k = T / (ta + td); ta *= k; td *= k
    V = 1.0 / (T - (ta + td) / 2)
    u = min(max(t - t0, 0.0), T)
    if u < ta:
        return V * (u / 2 - ta / (2 * math.pi) * math.sin(math.pi * u / ta)), (1 - math.cos(math.pi * u / ta)) / 2
    if u < T - td:
        return V * (ta / 2 + u - ta), 1.0
    g = u - (T - td)
    return min(1.0, V * (ta / 2 + (T - td - ta) + g / 2 + td / (2 * math.pi) * math.sin(math.pi * g / td))), (1 + math.cos(math.pi * g / td)) / 2


def step_v(a, b, t, sec):
    """걸음 박자를 셀 속도 비율 (걷지 않는 컷은 0: 흔들림 없음)."""
    P = _plan(a, b)
    if not P["walk"]:
        return 0.0
    w = _windows(P, sec)["walk"]
    return walk_frac(t, w[0], w[1], P.get("fp2"))[1]


def _lerp(x, y, e):
    return [p + (q - p) * e for p, q in zip(x, y)]


def _yp(q):
    f = q @ Vector((0, 0, -1)); return math.atan2(-f.x, f.y), math.asin(max(-1.0, min(1.0, f.z)))


def _qturn(q0, q1, u):
    """고개 돌리기: 좌우(yaw) · 위아래(pitch)를 따로 잇고 수평은 지킴 (12/8 밤, 사용자: 원을 그리듯 돌지 말고 사람 시선처럼).
    두 방향 사이를 quaternion으로 바로 이으면 고개가 기울며(roll) 비스듬한 호를 그림. 위아래는 조금 먼저 움직임 (폰에서 눈을 들고 → 돌아봄)."""
    y0, p0 = _yp(q0); y1, p1 = _yp(q1)
    dy = (y1 - y0 + math.pi) % (2 * math.pi) - math.pi
    if _FP2_NOW:
        # 규칙 2판: 이미 이즈 곡선을 탄 u에 곡선을 한 번 더 씌우지 않음 (예전 식은 위아래 정점이 평균의 약 3.5배, 캠핑 C4-1 하늘 올려보기 초당 103도).
        # 위아래가 조금 먼저 가는 느낌은 u + 0.4·u(1-u)로 (끝에서 속도가 0으로 부드럽게 줄어듦)
        up = min(1.0, max(0.0, u + 0.4 * u * (1 - u))) if abs(p1 - p0) > 1e-4 else u
    else:
        up = min(1.0, u * 1.25) if abs(p1 - p0) > 1e-4 else u
        up = up * up * (3 - 2 * up) if 0 < up < 1 else up
    y = y0 + dy * u; pt = p0 + (p1 - p0) * up
    d = Vector((-math.sin(y) * math.cos(pt), math.cos(y) * math.cos(pt), math.sin(pt)))
    # 시작 · 끝 자세에 원래 있던 기울기는 그대로 이어서 이음새가 정확히 맞게
    r0 = (q0 @ Vector((0, 0, -1))).to_track_quat("-Z", "Y").inverted() @ q0
    r1 = (q1 @ Vector((0, 0, -1))).to_track_quat("-Z", "Y").inverted() @ q1
    return d.to_track_quat("-Z", "Y") @ r0.slerp(r1, max(0.0, min(1.0, u)))


def _qturn3(q0, qm, q1, e):
    if qm is None:
        return _qturn(q0, q1, e)
    return _qturn(q0, qm, min(1.0, e * 2)) if e < 0.5 else _qturn(qm, q1, (e - 0.5) * 2)


def _slerp3(q0, qm, q1, e):
    """q0 → (qm) → q1."""
    if qm is None:
        return q0.slerp(q1, e)
    return q0.slerp(qm, min(1.0, e * 2)) if e < 0.5 else qm.slerp(q1, (e - 0.5) * 2)


def _bez(p0, p1, p2, p3, k):
    m = 1 - k
    return [m * m * m * a + 3 * m * m * k * b + 3 * m * k * k * c + k * k * k * d for a, b, c, d in zip(p0, p1, p2, p3)]


def _rq(r):
    return Euler([math.radians(v) for v in r], "XYZ").to_quaternion()


def _rd(q):
    e = q.to_euler("XYZ"); return [math.degrees(e.x), math.degrees(e.y), math.degrees(e.z)]


REST_PITCH = math.atan2(0.95, 10.0)   # 앉은 허브의 기본 시선 (0, 10, 0.1)이 내려다보는 각


def _body_m(loc, quat):
    """쉬는 손 물건의 기준 (12/10): 눈 자리에서 몸이 보는 방향 + 기본 내려다봄. 앉아 있으면(눈 1.3m 아래) 의자 방향(+y) 고정, 서 있으면 고개의 좌우 방향."""
    if loc.z < 1.3:
        yaw = 0.0
    else:
        f = quat @ Vector((0, 0, -1)); yaw = math.atan2(-f.x, f.y) if (f.x * f.x + f.y * f.y) > 1e-8 else 0.0
    d = Vector((-math.sin(yaw) * math.cos(REST_PITCH), math.cos(yaw) * math.cos(REST_PITCH), -math.sin(REST_PITCH)))
    return Matrix.Translation(loc) @ d.to_track_quat("-Z", "Y").to_matrix().to_4x4()


def _rest_local(fr, it):
    """몸 기준 자리. cam_rel이 있는 값(그 컷 화면에 맞춰 손본 값)은 그 프레임의 카메라 기준이므로 몸 기준으로 바꿈."""
    x, y, d = it["xyz"]
    L = Matrix.Translation((x, y, -d)) @ Euler([math.radians(v) for v in it.get("rot", [0, 0, 0])], "XYZ").to_matrix().to_4x4()
    if it.get("cam_rel"):
        cam = Matrix.Translation(fr["loc"]) @ fr["quat"].to_matrix().to_4x4()
        return _body_m(fr["loc"], fr["quat"]).inverted() @ cam @ L
    return L


def _held_pose(loc, quat, mw, prop):
    """월드 행렬 mw(진열품 · 카트 속 물건)와 똑같이 보이려면 손에 든 물건(HELD_<prop>)을 카메라 기준 어디에 어떤 방향으로 둬야 하나.
    (12/8 밤, 사용자: 고기 · 라면을 집거나 넣을 때 모양이 바뀜 → 바꿔치는 순간 같은 자리 · 같은 방향)"""
    h = bpy.data.objects.get("HELD_" + prop)
    if not h or not h.children:
        return None
    me = mw @ h.children[0].matrix_local.inverted()
    lm = (Matrix.Translation(loc) @ quat.to_matrix().to_4x4()).inverted() @ me
    tr = lm.to_translation()
    return [tr.x, tr.y, -tr.z], lm.to_3x3().normalized().to_quaternion(), me.to_translation()


def _shelf_obj(it):
    sw = it.get("swap") or []
    return bpy.data.objects.get(sw[0].rstrip("$")) if sw else None


def _cart_slot(it, show, cart, before=()):
    """카트에 넣는 물건이 놓일 카트 속 물체(끝 프레임 show의 PROP_cartvar 중 같은 모델)의 지금 월드 행렬.
    before = 시작 프레임의 show: 이미 카트에 있던 같은 모델은 건너뜀 (12/9, 넉넉히 네 팩: 두 번째로 넣는 팩이 첫 팩 자리로 가지 않게)."""
    h = bpy.data.objects.get("HELD_" + it["prop"]); co = bpy.data.objects.get("PROP_cart")
    if not h or not h.children or not co or cart is None:
        return None
    data = h.children[0].data
    fixed = bpy.data.objects.get(it["slot"]) if it.get("slot") else None   # slot: 놓을 카트 속 물체 이름 (같은 모델 두 개를 넣을 때, 12/9 M6 캔 두 개)
    for o in ([fixed] if fixed else bpy.data.objects):
        if fixed or (o.name.startswith("PROP_cartvar") and o.data is data and _hit(o.name, show) and not (before and _hit(o.name, before))):
            # 카트 기준 자리는 부모 관계에서 바로 계산 (숨겨진 물체의 matrix_world는 갱신되지 않아 예전 카트 자리 기준이었음.
            # 12/8 밤 2차, 사용자: M1-3 고기를 내려놓으며 모양이 바뀜 → 고기가 카트 끝으로 날아가고 다른 자리에 나타났음)
            rel = (o.matrix_parent_inverse @ o.matrix_basis) if o.parent == co else (co.matrix_world.inverted() @ o.matrix_world)
            mc = Matrix.Translation((cart[0].x, cart[0].y, co.location.z)) @ Matrix.Rotation(cart[1], 4, "Z")
            return mc @ rel
    return None


def _to_local(loc, quat, w):
    pc = (Matrix.Translation(loc) @ quat.to_matrix().to_4x4()).inverted() @ Vector(w)
    return [pc.x, pc.y, -pc.z]


def _actors(b, t):
    """컷 값 actors: 컷 안에서 움직이는 인물 · 소품 (12/8 밤 2차, 친구가 고기를 가지러 뛰어감 K2h-1 · 친구 손이 고기를 넣음 K2f-1).
    {"obj": 이름, "path": [[x, y], ...], "t": [출발, 도착], "rz0": 출발 전 방향(도), "bob": 뛰는 들썩임(m)}
        → 그 점들을 지나는 둥근 길을 걷기와 같은 가속 · 감속으로 감. 몸은 가는 쪽을 봄 (사람 모델은 rz 0일 때 -y를 봄)
    {"obj": 이름, "keys": [[t, x, y, z, rx, ry, rz(도)], ...]} → 키 사이를 천천히 가속 · 감속하며 옮김 (손 · 든 물건)
    돌려주는 값: {이름: (x, y, z, rx, ry, rz 라디안)}. 컷 밖에서는 장면 빌더가 원래 자리로 되돌린다."""
    out = {}
    acs = b.get("actors") or []
    def _t0(ac): return ac["t"][0] if "path" in ac else ac["keys"][0][0]
    for ac in acs:
        # 같은 인물이 여러 번 나오면(걸어와 멈췄다가 다시 뜀, 12/9 K2h-1) 지금 시각에 해당하는 것만: 시작한 것 중 마지막, 아직 아무것도 시작 안 했으면 첫 것
        same = [x for x in acs if x["obj"] == ac["obj"]]
        if len(same) > 1:
            started = [x for x in same if _t0(x) <= t]
            if ac is not (started[-1] if started else same[0]): continue
        if "path" in ac:
            p0, pn = ac["path"][0], ac["path"][-1]
            route = _route({"loc": Vector((p0[0], p0[1], 0))}, {"loc": Vector((pn[0], pn[1], 0)), "path": ac["path"][1:-1]})
            t0, t1 = ac["t"]
            fr, sp = walk_frac(t, t0, t1)
            p, _ = _along(route, fr)
            q, _ = _along(route, min(1.0, fr + 0.03)); d = q - p
            if d.length < 1e-6:
                d = route[-1] - route[-2]
            rz0 = math.radians(ac.get("rz0", 0.0)); hp = math.atan2(d.x, -d.y)
            rz = rz0 + ((hp - rz0 + math.pi) % (2 * math.pi) - math.pi) * _u(t, t0 - 0.1, t0 + 0.5)
            z = ac.get("bob", 0.0) * abs(math.sin(2 * math.pi * 1.4 * max(0.0, t - t0))) * sp
            out[ac["obj"]] = (p.x, p.y, z, 0.0, 0.0, rz)
        else:
            ks = ac["keys"]
            if t <= ks[0][0]:
                v = ks[0][1:]
            elif t >= ks[-1][0]:
                v = ks[-1][1:]
            else:
                for k0, k1 in zip(ks, ks[1:]):
                    if t <= k1[0]:
                        u = _u(t, k0[0], k1[0]); v = [x0 + (x1 - x0) * u for x0, x1 in zip(k0[1:], k1[1:])]; break
            out[ac["obj"]] = (v[0], v[1], v[2], math.radians(v[3]), math.radians(v[4]), math.radians(v[5]))
    return out


def mix(a, b, t, sec, phase):
    global _FP2_NOW
    P = _plan(a, b); W = _windows(P, sec); _FP2_NOW = bool(P.get("fp2"))
    e = _u(t, HOLD, sec - HOLD)                       # 컷 전체 진행 (손에 든 물건 · 렌즈)
    qa, qb, qm = a["quat"], b["quat"], P["qm"]
    if P["face"] is not None:                         # 돌아선 뒤부터는 그 방향에서 출발
        q0 = qa; qa = P["face"]
    if P.get("aim") is not None:                      # 놓을 곳 쪽으로 먼저 돈 뒤부터는 그 방향에서 출발
        q0a = qa; qa = P["aim"]
    cart = None; v = 0.0; tan = None; p = None; ep = 0.0
    # --- 몸 위치
    if P["walk"]:
        ws, we = W["walk"]
        ep, v = walk_frac(t, ws, we, P.get("fp2"))
        p, tan = _along(P["route"], ep); gz = _gaze(P["route"], ep)
        za = b.get("z_at") or (0.6, 1.0)
        loc = Vector((p.x, p.y, a["loc"].z + (b["loc"].z - a["loc"].z) * _u(ep, za[0], za[1])))   # 앉기 · 일어서기는 도착할 즈음 (z_at으로 바꿈)
    else:
        hs, he = W["turn"]
        loc = a["loc"].lerp(b["loc"], _u(t, hs, he))
    # --- 고개
    if P["both"] and not P["w_first"]:          # 고개 먼저 돌리고 걸어감
        ts, te = W["turn"]
        if P.get("qt") is not None:
            # turn_path: 끝 방향이 아니라 걸어갈 길 쪽으로 돌고, 길을 보며 걷다가 도착할 때 끝 방향 (12/8 밤 2차, K0 출발 컷이 멀리 걸어가게 되며
            # 끝 방향으로 먼저 돌면 반대쪽으로 돌거나 걷는 내내 먼 곳을 봐서 카트가 길을 벗어나 선반 · 팔레트를 침)
            quat = _qturn(qa, P["qt"], _u(t, ts, te))
            if P["walk"] and t > W["walk"][0]:   # 돌면서 걸음을 뗌 (단계 겹치기): 도는 고개 → 걷는 고개로 이어 줌
                qw = _qturn(_qwalk(b, loc, gz), qb, _u(ep, 0.8, 1.0))
                quat = _qturn(quat, qw, _u(t, W["walk"][0], max(te, W["walk"][0] + 1e-3)))
        else:
            quat = _qturn(qa, qb, _u(t, ts, te))
            if P["walk"] and b["face_path"] and t > W["walk"][0]:
                qp = _qwalk(b, loc, gz); qw = _qturn(qb, qp, _u(ep, 0.0, 0.25) * (1 - _u(ep, 0.55, 1.0)))
                quat = _qturn(quat, qw, _u(t, W["walk"][0], max(te, W["walk"][0] + 1e-3)))
    elif P["both"]:                              # 걸어간 뒤 고개를 돌림
        ws, we = W["walk"]; ts, te = W["turn"]; h0 = P["h0"]
        if True:   # 걷는 고개 (돌기 시작한 뒤에도 계산해서 거기서부터 돎: 걷다가 돌기 시작, 12/9)
            if b["face_path"]:
                k0 = _u(ep, 0.0, 0.25)
                if P["picks"] and "pick" in W and P["order"].index("pick") < P["order"].index("walk") and P["face"] is None:   # 제자리에서 돌아서는 단계(face)가 있으면 그쪽이 맡음
                    # 집고 나서 걸어갈 때: 집은 물건에서 시선이 처음 보던 곳(진열대)으로 돌아갔다가 출발하지 않고, 집는 끝 무렵부터 가는 쪽으로 돎
                    # (12/9, 사용자: M2-2m 라면 집고 돌아가는 게 부자연스러움 → 냄비 쪽을 한 번 다시 봤음)
                    k0 = max(k0, _u(t, W["pick"][1] - 0.7, ws + 0.6))
                quat = _qturn(qa, _qwalk(b, loc, gz), k0)
                if qm is not None: quat = _qturn(quat, qm, _u(ep, 0.75, 1.0))
            else:
                quat = _qturn(qa, h0, _u(t, ws, we))
        if t >= ts:
            quat = _qturn(quat, qb, _u(t, ts, te))
    elif P["walk"]:                              # 걸으며 고개도 돌림
        ws, we = W["walk"]
        if b["face_path"] and b.get("walk_rel"):
            # walk_rel: 처음 고개와 길 방향의 차이만 걷기 초반에 풀어 줌. 카트를 밀며 크게 도는 길(180도 넘게 돎)에서
            # 처음 고개 → 길 방향으로 바로 섞으면 반대쪽으로 휙 넘어감 (12/9 K0k-3)
            qw0 = _qwalk(b, Vector((P["route"][0].x, P["route"][0].y, a["loc"].z)), _gaze(P["route"], 0.0))
            quat = Quaternion().slerp(qa @ qw0.inverted(), 1 - _u(ep, 0.0, 0.25)) @ _qwalk(b, loc, gz)
            qend = qb; g0 = 0.6
        elif b["face_path"]:
            quat = _qturn(qa, _qwalk(b, loc, gz), _u(ep, 0.0, 0.25))
            qend = qb; g0 = 0.55   # 가면서 가는 곳을 봄 (12/9, 사용자: 손잡이 앞에 가서 시선을 돌리는 게 이상함. 0.75 → 0.55)
            if P["picks"] and "pick" in W and P["order"].index("pick") > P["order"].index("walk"):
                g0 = 0.5   # 다가가는 동안 일찍 물건을 찾아 봄 (끝에 급히 내려다보지 않게, 12/8 밤)
                # 걸어가서 집는 컷: 다가가는 끝에는 집을 물건을 보고, 집는 동안 끝 방향(든 물건)으로 (12/8 오후: 가슴 쪽을 먼저 내려다봤다가 다시 올려다봤음)
                fp0 = Vector(P["picks"][0]["from"]); qe = (fp0 - b["loc"]).to_track_quat("-Z", "Y")
                qend = _qturn(qe, qb, _u(t, *W["pick"]))
            quat = _qturn(quat, qend, _u(ep, g0, 1.0))
        else:
            quat = _qturn3(qa, qm, qb, _u(t, ws, we))
            if P["picks"] and "pick" in W and P["order"].index("pick") > P["order"].index("walk"):
                # 걸어가서 집는 컷: 다가가는 후반부터 집을 물건 쪽으로 천천히 시선을 내림 (12/9, 사용자: M1-1 내려다보는 게 너무 빠름.
                # 예전에는 집기 0.45초 전부터 0.8초 만에 18도를 내려다봄, 초당 68도)
                qe = (Vector(P["picks"][0]["from"]) - loc).to_track_quat("-Z", "Y")
                quat = _qturn(quat, qe, 0.7 * _u(ep, 0.35, 1.0) * (1 - _u(t, W["pick"][0], W["pick"][1])))
    elif P["seq"]:
        tt = W["turn"][0]; quat = qa; qp = qa
        for q, m, s in P["seq"]:
            if t < tt + m:
                # 천천히 가속해서 천천히 멈춤 (최소 저크). 예전의 빠른 이동 + 지나침은 휙 도는 느낌이었음 (12/8 밤 2차)
                quat = _qturn(qp, q, _u(t, tt, tt + m)); break
            # 머무는 동안 멈춰 굳지 않고 보던 방향으로 조금 더(이동의 10%) 흘러감: 라벨을 훑어보듯
            qd = _qturn(qp, q, 1.10) if s > 0 else q
            quat = _qturn(q, qd, _u(t, tt + m, tt + m + s)) if s > 0 else q
            qp = qd; tt += m + s
            if t < tt: break
    else:
        hs, he = W["turn"]; quat = _qturn3(qa, qm, qb, _u(t, hs, he))
    if P.get("aim") is not None and t < W["aim"][1]:
        quat = _qturn(q0a, P["aim"], _u(t, *W["aim"]))
    if P["face"] is not None and t < W["face"][1]:   # 돌아서는 동안 걸음을 떼면 걷는 고개로 이어 줌 (단계 겹치기)
        fq = _qturn(q0, P["face"], _u(t, W["face"][0], W["face"][1]))
        quat = _qturn(fq, quat, _u(t, W["walk"][0], W["face"][1]) if "walk" in W else 0.0)
    # --- 카트
    same = a["cart"] and b["cart"] and (a["cart"][0] - b["cart"][0]).length < 0.01 and abs(a["cart"][1] - b["cart"][1]) < 0.01
    def _wrap(x): return (x + math.pi) % (2 * math.pi) - math.pi
    picks0 = P["picks"]
    pushed = bool(b.get("cart_glue") and a["cart"]) or bool(P["walk"] and a["cart"] and b["cart"] and not same)
    if b.get("cart_glue") and a["cart"]:         # 손잡이를 잡고 몸과 함께 돌림: 처음 자리에서 몸을 도는 동안 카트가 몸 앞으로 와서 같이 감 (12/8)
        def _yaw(q): f = q @ Vector((0, 0, -1)); return math.atan2(-f.x, f.y)
        y0, y1 = _yaw(qa), _yaw(quat)   # qa = 시작 방향 (aim이면 놓을 곳 쪽으로 돈 방향)
        rel = Vector((a["cart"][0].x - a["loc"].x, a["cart"][0].y - a["loc"].y))
        rl = Vector((rel.x * math.cos(-y0) - rel.y * math.sin(-y0), rel.x * math.sin(-y0) + rel.y * math.cos(-y0)))
        k = _u(t, *W["turn"]) if "turn" in W else 1.0
        tgt = Vector((0.12, CART_FWD_WALK))
        if b["cart"] and P["walk"]:   # 걸어가 끝 프레임의 카트 자리에 맞춰 섬 (12/11 MA-8w · M6-1w: 끝 카트가 몸 앞 0.45m가 아닐 때 다음 컷과 이어지게)
            yb = _yaw(b["quat"]); db = Vector((b["cart"][0].x - b["loc"].x, b["cart"][0].y - b["loc"].y))
            tgt = tgt.lerp(Vector((db.x * math.cos(-yb) - db.y * math.sin(-yb), db.x * math.sin(-yb) + db.y * math.cos(-yb))), _u(ep, 0.6, 1.0))
        rl = rl.lerp(tgt, k) * (1 - 0.75 * math.sin(math.pi * k))   # 도는 동안은 손잡이를 몸에 붙여 좁게 돌림 (통로 선반에 닿지 않게. 12/8 오후 0.65→0.75: 허브 통로에서 카트 앞이 왼쪽 선반에 닿았음)
        rr = _wrap(a["cart"][1] - y0) * (1 - k)
        cart = (Vector((loc.x + rl.x * math.cos(y1) - rl.y * math.sin(y1), loc.y + rl.x * math.sin(y1) + rl.y * math.cos(y1), 0)), y1 + rr)
        if b.get("cart_spin"):
            # 카트 앞머리가 나를 보고 서 있을 때 (쇼케이스 · 장난감 섬에서 카트를 지나쳐 물건 앞에 섬): 몸을 도는 동안 카트를 그 자리에서
            # 몸과 같은 쪽으로 돌려 손잡이가 오게 함. 카트 가운데는 제자리에서 몸 앞 자리로 천천히 (12/8 밤 2차, K0-1 없이 통화하며 걸어감)
            tg = _along(P["route"], 0.0)[1] if P["route"] else Vector((-math.sin(y1), math.cos(y1)))
            yT = math.atan2(-tg.x, tg.y); s = 1.0 if _wrap(yT - y0) >= 0 else -1.0
            c0 = a["cart"][1]; tot = _wrap(yT - c0)
            if tot * s < 0: tot += 2 * math.pi * s
            # 도착할 자리 = 몸이 다 돈 뒤의 앞 (지금 고개 방향의 앞을 쓰면 돌기 시작할 때 카트가 진열대 쪽으로 밀려 들어감)
            front = Vector((loc.x + 0.12 * math.cos(yT) - CART_FWD_WALK * math.sin(yT), loc.y + 0.12 * math.sin(yT) + CART_FWD_WALK * math.cos(yT), 0))
            if k < 1.0:
                cart = (Vector((a["cart"][0].x, a["cart"][0].y, 0)).lerp(front, k), c0 + tot * k + _wrap(y1 - (c0 + tot)) * k)   # 끝에서 몸 방향과 딱 맞게
        if "turn" in W and t <= W["turn"][0]:   # 손잡이를 잡기 전(놓을 곳으로 돌고 넣는 동안, 12/9 K0a-1)에는 카트가 제자리에 그대로
            cart = a["cart"]
    elif same:                                    # 카트를 세워 두고 움직임
        cart = a["cart"]
    elif P["walk"] and a["cart"] and b["cart"]:  # 카트는 몸 앞에서 가는 방향을 따라감 (출발 · 도착 때는 시작 · 끝 자리로)
        def _rot(d, r): return Vector((d.x * math.cos(r) - d.y * math.sin(r), d.x * math.sin(r) + d.y * math.cos(r)))
        def _wrap(x): return (x + math.pi) % (2 * math.pi) - math.pi
        ra, rb = a["cart"][1], b["cart"][1]
        la = _rot(Vector((a["cart"][0].x - a["loc"].x, a["cart"][0].y - a["loc"].y)), -ra)
        lb = _rot(Vector((b["cart"][0].x - b["loc"].x, b["cart"][0].y - b["loc"].y)), -rb)
        mid = ra + _wrap(rb - ra) * ep
        # 카트는 무거워서 몸 방향을 늦게 따라감: 지나온 0.7m ~ 앞 0.25m의 길 방향을 평균 (꺾인 길에서 툭툭 돌지 않게, 12/8 밤, 사용자: K1-1 카트가 너무 가벼워 보임)
        Lr = sum((P["route"][i] - P["route"][i - 1]).length for i in range(1, len(P["route"])))
        acc = Vector((0.0, 0.0, 0.0))
        NS = 33 if b.get("cart_push") else 9   # cart_push: 꺾이는 점을 지날 때 카트 방향이 툭툭 바뀌지 않게 촘촘히 (시선이 카트를 따라가므로 화면이 떨렸음)
        for k in range(NS):
            _, tk = _along(P["route"], min(1.0, max(0.0, ep + (-0.7 + 0.95 * k / (NS - 1)) / max(Lr, 1e-6))))
            acc += Vector((tk.x, tk.y, 0.0)) * (1.0 - abs(k - 5 * (NS - 1) / 8) / (9 * (NS - 1) / 8))
        if acc.length < 1e-6: acc = Vector((tan.x, tan.y, 0.0))
        h = math.atan2(-acc.x, acc.y)
        if abs(_wrap(h - mid)) > math.pi / 2 and not b.get("cart_push"): h += math.pi   # 뒷걸음질: 카트는 앞을 그대로 봄
        # cart_push: 카트를 밀며 크게 도는 길 (180도 넘게 돎) → 뒷걸음질로 보지 않고 카트가 늘 몸 앞에서 가는 쪽을 따라감 (12/9 K0k-3)
        h = h + _wrap(ra - h) * (1 - _u(ep, 0.0, 0.06 if b.get("cart_push") else 0.2))   # cart_push: 처음 방향과 섞는 동안 180도를 넘으면 반대쪽으로 뒤집혀 카트가 튐 (12/9 K0k-3)
        h = h + _wrap(rb - h) * _u(ep, 0.7, 1.0)   # 도착 직전 카트를 끝 방향으로 돌리는 것을 길게 (0.8→0.7, 12/8 밤, 사용자: K1-1 카트가 너무 가벼워 보임)
        off = _rot(la.lerp(lb, ep), h)
        cart = (Vector((p.x + off.x, p.y + off.y, 0)), h)
    elif a["cart"] and b["cart"]:
        dr = (b["cart"][1] - a["cart"][1] + math.pi) % (2 * math.pi) - math.pi
        cart = (a["cart"][0].lerp(b["cart"][0], e), a["cart"][1] + dr * e)
    if b.get("cart_push") and cart is not None and P["walk"]:
        # 밀며 도는 동안 시선이 카트보다 먼저 돌아 카트가 화면 밖으로 빠지지 않게: 카트 쪽으로 고개를 65% 끌어옴 (12/9 K0k-3, 74도 → 약 25도)
        f0 = quat @ Vector((0, 0, -1)); dc = Vector((cart[0].x - loc.x, cart[0].y - loc.y))
        rel = _wrap(math.atan2(-dc.x, dc.y) - math.atan2(-f0.x, f0.y))
        # 규칙 2판: 끌어오는 양을 걷기 앞 20%(최소 1.5초)에 걸쳐 들임 (K0k-2 · K0l-2: 걷기가 짧아 0.9초면 초당 77도) (8%면 약 0.4초 만에 들어와 고개가 초당 108도로 돎, K0k-3 1.7초)
        quat = Quaternion((0, 0, 1), 0.65 * rel * _u(ep, 0.0, max(0.2, 1.5 / max(W["walk"][1] - W["walk"][0], 1e-3)) if P.get("fp2") else 0.08) * (1 - _u(ep, 0.85, 1.0))) @ quat
    if P["walk"]:
        # 걸음 흔들림 (12/8 오후, 사용자: S1-1에서 카트가 걷는 것 같음. 카트는 앞으로 미끄러지고 내 시선이 흔들려야 함).
        # 몸 옆으로 흔들리는 만큼 손잡이를 잡은 카트도 같이 가서 카트가 배경 위에서 출렁이지 않게 하고,
        # 걸음의 흔들림은 주로 고개의 끄덕임 · 기울임(화면 전체가 같이 움직임)으로 준다. 위아래 몸 높이 흔들림은 줄임
        fh = quat @ Vector((0, 0, -1)); fh.z = 0
        fh = fh.normalized() if fh.length > 1e-6 else Vector((0, 1, 0))
        lat = Vector((fh.y, -fh.x, 0)) * (0.016 * math.sin(phase) * v)   # 12/11 저녁 1.0 → 1.6cm
        loc = loc + lat + Vector((0, 0, 0.015 * math.cos(2 * phase) * v))   # 12/11 저녁 0.7 → 1.5cm
        if cart is not None and pushed:
            cart = (cart[0] + lat, cart[1])
        nod = math.radians(1.0) * math.cos(2 * phase) * v   # 12/11 저녁 0.55 → 1.0도          # 발이 닿을 때(몸이 낮을 때) 살짝 아래로
        roll = math.radians(0.8) * math.sin(phase) * v   # 12/11 저녁 0.45 → 0.8도             # 디딤발 쪽으로 살짝 기울어짐
        # 시선이 한 점에 박혀 있지 않게: 느리고 작은 좌우 · 위아래 흔들림 (12/8)
        yaw = math.radians(1.2) * math.sin(2 * math.pi * 0.31 * t + 0.7) * v
        # 오래 걸을 때는 주위를 천천히 둘러봄 (12/9, 사용자: K1-1a 여기부터 시선이 너무 고정)
        wd = W["walk"][1] - W["walk"][0]
        yaw += (math.radians(3.5) * math.sin(2 * math.pi * 0.12 * t + 1.7) + math.radians(1.5) * math.sin(2 * math.pi * 0.23 * t + 0.4)) * v * _u(wd, 3.0, 6.0) * _u(ep, 0.05, 0.25) * (1 - _u(ep, 0.75, 0.95)) * (b.get("wander") if b.get("wander") is not None else 1.0)   # 컷 값 wander: 둘러보기 세기 (12/11 밤 K1-1: 시선이 정신없음 → 0.25)
        pit = math.radians(0.6) * math.sin(2 * math.pi * 0.53 * t) * v
        quat = Quaternion((0, 0, 1), yaw) @ quat @ Quaternion((1, 0, 0), pit + nod) @ Quaternion((0, 0, 1), roll)
    # 흘끗 보기 (12/11 저녁, 사용자: K1-1 계산대 앞으로 갈 때 시선이 계산대에 고정). 컷 값 glance: [{"at": 컷 길이의 0~1, "dur": 초, "look": [x, y, z] 또는 "cart"}]
    for gl in (b.get("glance") or []):
        g0 = gl["at"] * sec; gd = gl.get("dur", 1.8); gr = min(0.7, gd / 2.6)   # 12/11 밤: 천천히 들어가고 나옴
        gw = _u(t, g0, g0 + gr) * (1 - _u(t, g0 + gd - gr, g0 + gd))
        if gw > 1e-4:
            gt = Vector((cart[0].x, cart[0].y, 0.55)) if (gl["look"] == "cart" and cart is not None) else Vector(gl["look"] if gl["look"] != "cart" else (loc.x, loc.y, 0.6))
            yb, pb = _yp(quat); yt, pt = _yp((gt - loc).to_track_quat("-Z", "Y"))
            dy = (yt - yb + math.pi) % (2 * math.pi) - math.pi
            # 12/11 밤 (사용자: 흘끗이 아니라 대놓고 봄, 휙휙 돎): 고개는 그쪽으로 최대 max_deg(기본 18도)만, 위아래 9도만 (나머지는 눈으로 보는 셈)
            mx = math.radians(gl.get("max_deg", 18.0)); dp = max(-math.radians(9.0), min(math.radians(9.0), pt - pb))
            dy = max(-mx, min(mx, dy))
            y = yb + dy * gw * gl.get("amt", 1.0); pp = pb + dp * gw * gl.get("amt", 1.0)
            quat = Vector((-math.sin(y) * math.cos(pp), math.cos(y) * math.cos(pp), math.sin(pp))).to_track_quat("-Z", "Y")
    # 움직이는 인물 · 소품, 그리고 그 인물을 눈으로 따라감 (컷 값 look_follow: {"obj", "t": [시작, 끝], "in", "out", "z", "dir"}).
    # dir -1 = 오른쪽으로 돌며 따라감 (뒤로 180도 넘게 돌아도 반대쪽으로 휙 넘어가지 않게), 1 = 왼쪽
    acts = _actors(b, t)
    lf = b.get("look_follow")
    if lf and lf["obj"] in acts:
        f0, f1 = lf["t"]
        wgt = _u(t, f0, f0 + lf.get("in", 1.8)) * (1 - _u(t, f1 - lf.get("out", 1.4), f1))
        if wgt > 1e-4:
            ax = acts[lf["obj"]]
            # 걸어가는 인물(path)은 뛰는 들썩임(z)을 눈으로 따라가지 않음 (12/9, 사용자: K2h-1 카메라가 위아래로 통통 튐)
            az = 0.0 if any(c.get("obj") == lf["obj"] and "path" in c for c in (b.get("actors") or [])) else ax[2]
            yb, pb = _yp(quat); yt, pt = _yp((Vector((ax[0], ax[1], az + lf.get("z", 1.3))) - loc).to_track_quat("-Z", "Y"))
            dy = (yt - yb + math.pi) % (2 * math.pi) - math.pi
            if lf.get("dir", 0) < 0 and dy > 0.5: dy -= 2 * math.pi
            if lf.get("dir", 0) > 0 and dy < -0.5: dy += 2 * math.pi
            y = yb + dy * wgt; pp = pb + (pt - pb) * wgt
            quat = Vector((-math.sin(y) * math.cos(pp), math.cos(y) * math.cos(pp), math.sin(pp))).to_track_quat("-Z", "Y")
    # 서 있을 때도 완전히 멈춘 카메라가 아니게: 숨 쉬는 작은 끄덕임 · 흔들림 (컷 처음 · 끝 0.6초는 0이라 이음새는 그대로, 12/8 밤)
    env = _u(t, 0.0, 0.6) * (1 - _u(t, sec - 0.6, sec)) * (1 - v)
    if env > 1e-4:
        # 12/9 (사용자: 시선이 너무 고정, 멈추는 구간이 없게): 0.3 · 0.35도 → 느린 두 박자를 섞어 약 1.2 · 0.8도
        yw = math.radians(0.8) * math.sin(2 * math.pi * 0.13 * t + 1.1) + math.radians(0.45) * math.sin(2 * math.pi * 0.29 * t + 2.3)
        pw = math.radians(0.5) * math.sin(2 * math.pi * 0.21 * t) + math.radians(0.3) * math.sin(2 * math.pi * 0.37 * t + 0.6)
        quat = Quaternion((0, 0, 1), yw * env) @ quat @ Quaternion((1, 0, 0), pw * env)
    # 손에 든 카메라 같은 작은 떨림 (12/11 저녁, 사용자: 사람 1인칭치고 너무 부드러움). 걷거나 서 있거나 늘, 약 0.3도
    hj = _u(t, 0.0, 0.4) * (1 - _u(t, sec - 0.4, sec))
    if hj > 1e-4:
        jy = math.radians(0.22) * math.sin(2 * math.pi * 1.13 * t + 0.3) + math.radians(0.12) * math.sin(2 * math.pi * 2.71 * t + 1.9)
        jp = math.radians(0.18) * math.sin(2 * math.pi * 1.37 * t + 2.2) + math.radians(0.10) * math.sin(2 * math.pi * 3.07 * t + 0.8)
        quat = Quaternion((0, 0, 1), jy * hj) @ quat @ Quaternion((1, 0, 0), jp * hj)
    for j, lg in enumerate(b.get("linger") or []):
        # 머뭇거림 · 음미: 시선이 점들을 천천히 훑고 원래 보던 쪽으로 돌아옴. 점마다 옮기고(이즈인 · 아웃) 머물며 조금 더 흘러감
        nm = f"linger{j}"
        if nm not in W: continue
        ls, le = W[nm]
        if not (ls < t < le): continue
        y0, p0 = _yp(quat); offs = _lg_offs(lg.get("look") or [], loc, quat, b.get("fp2"))
        segs = _lg_segs(offs, b.get("fp2"), lg.get("smooth")); k = (le - ls) / max(1e-6, sum(m + d for m, d in segs)); tt = ls; i0 = len(segs) - 1; u = 1.0
        for i, (m, d) in enumerate(segs):
            if t < tt + (m + d) * k:
                i0 = i; u = _u(t, tt, tt + m * k); break
            tt += (m + d) * k
        dy = offs[i0][0] + (offs[i0 + 1][0] - offs[i0][0]) * u; dp = offs[i0][1] + (offs[i0 + 1][1] - offs[i0][1]) * u
        quat = Vector((-math.sin(y0 + dy) * math.cos(p0 + dp), math.cos(y0 + dy) * math.cos(p0 + dp), math.sin(p0 + dp))).to_track_quat("-Z", "Y") @ \
            (quat @ Vector((0, 0, -1))).to_track_quat("-Z", "Y").inverted() @ quat
    if picks0 and "pick" in W:
        # 집을 때 몸을 숙이며 시선이 집는 물건으로 내려감 (12/8 오후, 사용자: M1-1 고기를 집을 때 숙이면서 자연스레 아래를 보며 집기)
        ps, pe = W["pick"]; n0 = len(picks0); st0 = (pe - ps) / n0
        # 규칙 2판: 시선이 손보다 먼저 물건에 닿음 (Land 1999: 손보다 0.56초 앞). 예전 값은 손이 든 뒤 0.25초에 시선 도착.
        # 시선이 가는 데 1.5초 (0.7초면 훑던 곳에서 57도를 초당 107도로 돎, M1-3b 10.7초)
        # 집은 뒤 시선이 돌아오는 것도 2판은 1.3초에 걸쳐 (0.65초면 32도를 초당 80도로 돎, M2-2 7.9초)
        wgt = (_u(t, ps - 1.6, ps - 0.1) if P.get("fp2") else _u(t, ps - 0.45, ps + 0.35)) * ((1 - _u(t, pe - 0.9, pe + 0.4)) if P.get("fp2") else (1 - _u(t, pe - 0.5, pe + 0.15)))
        if wgt > 1e-4:
            # 다음 물건으로 시선을 옮기는 것은 시간으로만 정함 (예전: 몇 번째 물건인지가 바뀌는 순간 옮기던 시선이 남은 30%를 한 프레임에 건너뜀, 12/8 밤 2차 M1-1 6.8초)
            tp = Vector(picks0[0]["from"])
            for j in range(1, n0):
                tb = ps + j * st0
                # 2판: 1.4초에 걸쳐 옮김 (0.7초면 두 팩 사이 54도를 초당 114도로 돎, M1-3b 12.6초)
                tp = tp.lerp(Vector(picks0[j]["from"]), _u(t, tb - 0.9, tb + 0.5) if P.get("fp2") else _u(t, tb - 0.45, tb + 0.25))
            # 보는 점이 한 곳에 박히지 않게 물건 위를 천천히 훑음 (12/9, 사용자: M1-3b 고기를 집을 때 멈추는 곳이 없게)
            tp = tp + Vector((0.035 * math.sin(2 * math.pi * 0.37 * t + 0.5), 0.0, 0.025 * math.sin(2 * math.pi * 0.52 * t)))
            d = tp - loc; dh = Vector((d.x, d.y, 0))
            dh = dh.normalized() if dh.length > 1e-6 else Vector((0, 0, 0))
            dip = min(0.12, max(0.0, (loc.z - tp.z - 0.4) * 0.2))
            loc = loc + dh * (0.08 * wgt) - Vector((0, 0, dip * wgt))
            quat = _qturn(quat, (tp - loc).to_track_quat("-Z", "Y"), 0.7 * wgt)
    # 컷 값 reach: 놓을 자리가 팔이 안 닿는 곳(눈에서 수평 0.7m 넘게)이면 그쪽으로 몸을 내밀어 넣고 다시 돌아옴. 고개도 놓는 자리를 봄
    # (12/9, 사용자: K0a-1 고기를 카트에 넣을 때 손으로 넣을 수 없는 거리 → 뻗으면서 넣고 돌아와야)
    reach_on = bool(b.get("reach") and P["puts"] and "put" in W)
    if reach_on:
        us, ue = W["put"]; it0 = P["puts"][0]
        slot = _cart_slot(it0, b["show"], cart, a["show"])
        tw = slot.to_translation() if slot is not None else Vector(it0["to"])
        dh = Vector((tw.x - loc.x, tw.y - loc.y, 0)); ex = min(0.75, max(0.0, dh.length - 0.7))   # 한 걸음 넘게는 내밀지 않음 (1m 넘게 내밀면 몸이 초당 1.5m로 움직였음)
        rw = _u(t, us - 0.3, us + 1.1) * (1 - _u(t, ue - 1.2, ue))   # 천천히 내밀고 천천히 돌아옴 (12/9: 0.65초면 고개가 초당 159도로 숙여졌고, 1.1초면 몸이 초당 1.9m로 움직였음)
        if ex > 0 and rw > 1e-4:
            loc = loc + dh.normalized() * (ex * rw) - Vector((0, 0, 0.06 * rw))
            quat = _qturn(quat, (tw - loc).to_track_quat("-Z", "Y"), 0.65 * rw)
    if P["puts"] and "put" in W and not reach_on:
        # 내려놓을 때는 놓는 곳을 봄 (12/9, 사용자: K0l-1 고양이를 내려놓을 때는 내려놓을 곳을 보는 게 좋아)
        us, ue = W["put"]; it0 = P["puts"][0]
        if it0.get("back"):
            ob = _shelf_obj(it0); tw = ob.matrix_world.to_translation() if ob else Vector(it0["to"])
        else:
            slot = _cart_slot(it0, b["show"], cart, a["show"]); tw = slot.to_translation() if slot is not None else Vector(it0["to"])
        wgt = _u(t, us - 0.5, us + 0.4) * (1 - _u(t, ue - 0.3, ue + 0.5))
        if wgt > 1e-4:
            quat = _qturn(quat, (tw - loc).to_track_quat("-Z", "Y"), 0.6 * wgt)
    dz = b["loc"].z - a["loc"].z
    if abs(dz) > 0.25:
        # 일어서기 · 앉기를 카메라만 올리고 내리지 않고 몸처럼: 앞으로 숙였다 펴며(최대 15cm) 고개가 바닥 쪽으로 살짝 숙여졌다 돌아옴 (12/9, 사용자: K0k-1)
        zu = max(0.0, min(1.0, (loc.z - a["loc"].z) / dz)); bend = math.sin(math.pi * zu)
        fh = quat @ Vector((0, 0, -1)); fh.z = 0
        if fh.length > 1e-6:
            loc = loc + fh.normalized() * (0.15 * bend)
            quat = quat @ Quaternion((1, 0, 0), -math.radians(9.0) * bend) @ Quaternion((0, 0, 1), math.radians(1.5) * math.sin(2 * math.pi * zu))
    if b.get("mocap"):   # 폰으로 찍은 움직임 (12/11)
        loc, quat = _apply_mocap(b, a, t, sec, loc, quat)
    # --- 손에 든 물건
    picks, puts = P["picks"], P["puts"]
    special = {i["prop"] for i in picks + puts}
    items, extra_hide = [], []
    ai = {i["prop"]: i for i in a["items"] if i["prop"] not in special}
    bi = {i["prop"]: i for i in b["items"] if i["prop"] not in special}
    # 시작과 끝에 서로 다른 폰(화면만 다름)이 하나씩 있으면 같은 폰으로 보고 자리를 잇고, 가운데에서 바꾼다 (12/8, O-3 약 알림 → 메모)
    pa = [q for q in ai if q.startswith("phone_") and q not in bi]; pb = [q for q in bi if q.startswith("phone_") and q not in ai]
    if len(pa) == 1 and len(pb) == 1 and not b.get("phone_lower"):
        x, y = ai[pa[0]], bi[pb[0]]
        items.append({"prop": pa[0] if e < 0.5 else pb[0], "xyz": _lerp(x["xyz"], y["xyz"], e), "rot": _lerp(x.get("rot", [0, 0, 0]), y.get("rot", [0, 0, 0]), e)})
        ai = {k: v2 for k, v2 in ai.items() if k != pa[0]}; bi = {k: v2 for k, v2 in bi.items() if k != pb[0]}
    # 들어 올리고 내리는 손: 정해진 시간(올림 1.1초, 내림 1.0초) 동안 한 번에 (12/8, 사용자: 컵이 손으로 올리듯 자연스럽게).
    # 예전에는 컷 전체 진행(e)에 다시 곡선을 씌워 느리게 시작했다가 갑자기 휙 올라왔음
    first = min(w0 for w0, _ in W.values()); last = max(w1 for _, w1 in W.values())
    it_t = b.get("item_t")
    for q in list(ai) + [q for q in bi if q not in ai]:
        if q in ai and q in bi and b.get("hold_items"):
            # 손은 가만히 두고 고개만 움직임: 시작 프레임의 자리(몸 기준)에 그대로 둠 (12/8 오후, 사용자: M1-2에서 고기를 들고 움직이고 있음)
            x, y, d = ai[q]["xyz"]; r = [math.radians(v2) for v2 in ai[q].get("rot", [0, 0, 0])]
            mw = Matrix.Translation(a["loc"]) @ a["quat"].to_matrix().to_4x4() @ Matrix.Translation((x, y, -d)) @ Euler(r, "XYZ").to_matrix().to_4x4()
            lm = (Matrix.Translation(loc) @ quat.to_matrix().to_4x4()).inverted() @ mw
            tr = lm.to_translation(); eu = lm.to_euler("XYZ")
            items.append({"prop": q, "xyz": [tr.x, tr.y, -tr.z], "rot": [math.degrees(eu.x), math.degrees(eu.y), math.degrees(eu.z)]})
        elif q in ai and q in bi and (ai[q].get("rest") or bi[q].get("rest")):
            # 쉬는 손의 물건 (12/10): 몸 기준으로 둠. 고개를 들거나 돌려도 손은 그대로 (C4 하늘을 볼 때 집게가 따라 올라가던 것)
            La, Lb = _rest_local(a, ai[q]), _rest_local(b, bi[q])
            Lm = Matrix.Translation(La.to_translation().lerp(Lb.to_translation(), e)) @ La.to_quaternion().slerp(Lb.to_quaternion(), e).to_matrix().to_4x4()
            lm = (Matrix.Translation(loc) @ quat.to_matrix().to_4x4()).inverted() @ _body_m(loc, quat) @ Lm
            tr = lm.to_translation(); eu = lm.to_euler("XYZ")
            items.append({"prop": q, "xyz": [tr.x, tr.y, -tr.z], "rot": [math.degrees(eu.x), math.degrees(eu.y), math.degrees(eu.z)]})
        elif q in ai and q in bi:
            ee = _u(t, b["item_span"][0], b["item_span"][1]) if b.get("item_span") else e
            items.append({"prop": q, "xyz": _lerp(ai[q]["xyz"], bi[q]["xyz"], ee), "rot": _lerp(ai[q].get("rot", [0, 0, 0]), bi[q].get("rot", [0, 0, 0]), ee)})
        else:
            src = ai.get(q) or bi[q]
            RT = b.get("raise_t") or RAISE_T
            if q in ai:
                s0 = b["lower_t"] if b.get("lower_t") is not None else (it_t if it_t is not None else first)
                off = _u(t, s0, s0 + LOWER_T)
            else:
                s1 = (it_t + RT) if it_t is not None else min(sec - HOLD, last + 0.1)
                off = 1 - _u(t, s1 - RT, s1)   # 0 = 제자리, 1 = 화면 아래로 빠짐
            if off < 0.999:
                x, y, d = src["xyz"]; r = src.get("rot", [0, 0, 0])
                items.append({"prop": q, "xyz": [x + 0.05 * off, y - 0.45 * off, d], "rot": [r[0] - 35 * off, r[1], r[2]]})
    if picks:   # 놓여 있던 물건을 하나씩 집어 듦: 그 자리(월드)에서 손 자리(카메라 기준)로
        ps, pe = W["pick"]; n = len(picks); step = (pe - ps) / n
        for j, it in enumerate(picks):
            s0 = ps + j * step + 0.1; s1 = s0 + step - 0.2
            if t < s0:
                continue
            extra_hide += it.get("swap") or []
            k = _u(t, min(s0 + (b.get("grab_t") or 0.0), s1 - 0.3), s1)
            if it in b["carry"] and it.get("to") and t >= W["put"][0]:
                continue   # 내려놓는 단계에서 그림
            # 선반 · 매대에서 먼저 몸 쪽으로 빼낸 뒤 손 자리로 (12/8 오후, 사용자: 꺼낼 때 물건을 통과하며 나옴)
            r = it.get("rot", [0, 0, 0]); ob = _shelf_obj(it); hp = _held_pose(loc, quat, ob.matrix_world, it["prop"]) if ob else None
            if hp:   # 진열품과 같은 자리 · 방향에서 시작
                src, q0, fw = hp
            else:
                fw = Vector(it["from"]); src = _to_local(loc, quat, fw); q0 = _rq([r[0] - 40, r[1], r[2]])
            out = Vector((loc.x - fw.x, loc.y - fw.y, 0))
            out = out.normalized() * 0.28 if out.length > 1e-6 else Vector((0, 0, 0))
            ctl = _to_local(loc, quat, fw + out + Vector((0, 0, 0.06))); dst = it["xyz"]
            xyz = _bez(src, ctl, ctl, dst, k)
            items.append({"prop": it["prop"], "xyz": xyz, "rot": _rd(q0.slerp(_rq(r), _u(k, 0.15, 1.0)))})
    if puts:    # 들고 있던 물건을 하나씩 내려놓음: 손 자리에서 놓을 자리(월드)로, 놓으면 사라지고 끝 프레임의 show가 켜짐
        us, ue = W["put"]; n = len(puts); span = ue - us
        for j, it in enumerate(puts):
            s0 = us + span * (0.05 + (0.25 * j / (n - 1) if n > 1 else 0.0)); s1 = s0 + span * (0.7 if n > 1 else 0.9)
            if reach_on:   # 몸을 다 내민 뒤 놓고, 돌아오기 전에 다 놓음
                s0 = us + 0.5 + 0.2 * j; s1 = s0 + max(0.6, span - 2.0 - 0.2 * (n - 1))
            if t >= s1:
                continue
            if it in b["carry"] and t < us:
                continue   # 집어서 들고 가는 중 (위에서 그림)
            if it in b["carry"]:
                extra_hide += it.get("swap") or []
            k = _u(t, s0, s1)
            if "aim" in W and k <= 0.0:   # 놓을 곳으로 도는 동안 든 물건은 손과 함께 조금 내려감 (화면 아래쪽으로)
                low = _u(t, W["aim"][0], W["aim"][0] + 0.8) * (1 - _u(t, s0 - 0.7, s0))
                if low > 1e-4:
                    x, y, d = it["xyz"]; r = it.get("rot", [0, 0, 0])
                    items.append({"prop": it["prop"], "xyz": [x, y - 0.2 * low, d - 0.05 * low], "rot": [r[0] - 20 * low, r[1], r[2]]}); continue
            # 카트 가장자리 위로 들어 올렸다가 내려놓음 (12/8 오후, 사용자: 라면이 카트를 통과해서 들어감)
            r = it.get("rot", [0, 0, 0]); slot = _cart_slot(it, b["show"], cart, a["show"])
            if it.get("back"):   # 진열품 자리 · 방향 그대로 되돌려 놓음 (놓는 순간 진열품이 다시 켜짐)
                ob = _shelf_obj(it); slot = ob.matrix_world.copy() if ob else None
            hp = _held_pose(loc, quat, slot, it["prop"]) if slot is not None else None
            if hp:   # 카트 속 물건(끝 프레임에 켜지는 것)과 같은 자리 · 방향으로 내려놓음
                dst, q1, tw = hp
            else:
                tw = Vector(it["to"]); dst = _to_local(loc, quat, tw); q1 = _rq([r[0] - 30, r[1], r[2]])
            src = it["xyz"]; ctl = _to_local(loc, quat, tw + Vector((0, 0, 0.32)))
            xyz = _bez(src, ctl, ctl, dst, k)
            items.append({"prop": it["prop"], "xyz": xyz, "rot": _rd(_rq(r).slerp(q1, _u(k, 0.0, 0.85)))})
    # --- 이 프레임에서 켜고 끌 물체: 내려놓는 컷은 다 놓은 뒤, 집는 컷은 집기 시작할 때, 나머지는 가운데에서 끝 프레임 값으로
    sw = (W["put"][1] - 0.15) if puts else ((W["pick"][0] + 0.1) if picks else sec / 2)
    if isinstance(b.get("swap_t"), (int, float)):   # 12/12: 시각(초)으로 정함
        sw = b["swap_t"]
    elif b.get("swap_at") in W:   # 컷 값 swap_at: 끝 프레임의 show · hide를 그 단계 시작에 켬 (M6-2 냉장고 문: 고민한 뒤 문을 열고 → 꺼냄)
        sw = W[b["swap_at"]][0]
    if reach_on:   # 다 놓는 순간 카트 속 물건을 켬 (돌아오는 동안 비지 않게)
        n = len(puts); sp = W["put"][1] - W["put"][0]
        sw = W["put"][0] + 0.5 + 0.2 * (n - 1) + max(0.6, sp - 2.0 - 0.2 * (n - 1)) - 0.02
    side = b if t >= sw else a
    if a["cart"] is None or b["cart"] is None:
        cart = cart or (a["cart"] if t < sw else b["cart"])
    hide = list(side["hide"]) + extra_hide
    if picks:   # 아직 집지 않은 물건의 진열품은 그대로 둠 (12/9, 사용자: M1-1 왼쪽 고기를 집을 때 오른쪽 고기도 같이 사라짐)
        ps, pe = W["pick"]; step = (pe - ps) / len(picks)
        later = [x for j, it in enumerate(picks) if t < ps + j * step + 0.1 for x in (it.get("swap") or [])]
        hide = [x for x in hide if x not in later]
    return {"loc": loc, "quat": quat, "lens": a["lens"] if a["lens"] == b["lens"] else FP_LENS, "cart": cart, "items": items,
            "hide": hide, "show": side["show"], "move": side["move"], "clock": side["clock"] or b["clock"] or a["clock"], "actors": acts}   # 12/9: 물건을 넣지 않는 컷은 끝 프레임까지 side=a라 끝 시계(15:39)가 안 나왔음


class Stage:
    """한 프레임의 값을 장면에 놓고, 프레임마다 켜고 끈 것을 되돌린다."""

    def __init__(self, s):
        self.s = s
        cd = bpy.data.cameras.new("CAM_previz"); cd.sensor_width = 36
        self.cam = bpy.data.objects.new("CAM_previz", cd); s.collection.objects.link(self.cam); s.camera = self.cam
        self.cart = bpy.data.objects.get("PROP_cart")
        self.cart_z = self.cart.location.z if self.cart else 0
        self.clk = bpy.data.objects.get("SET_clock_num")
        self.clk0 = self.clk.data.body if self.clk else None
        self.undo = []

    def put(self, st):
        for f in self.undo: f()
        self.undo = []
        cam = self.cam
        cam.location = st["loc"]; cam.rotation_euler = st["quat"].to_euler(); cam.data.lens = st["lens"]
        if self.cart:
            hide = st["cart"] is None
            for o in [self.cart] + list(self.cart.children_recursive):
                if not o.name.startswith(("PROP_phone_glow", "PROP_cartvar")):
                    o.hide_render = hide
            if not hide:
                self.cart.location = (st["cart"][0].x, st["cart"][0].y, self.cart_z); self.cart.rotation_euler = (0, 0, st["cart"][1])
        bpy.context.view_layer.update()
        _held(cam, st["items"])
        for o in bpy.data.objects:
            if st["hide"] and _hit(o.name, st["hide"]) and not o.hide_render:
                o.hide_render = True; self.undo.append(lambda o=o: setattr(o, "hide_render", False))
            elif st["show"] and _hit(o.name, st["show"]) and o.hide_render:
                o.hide_render = False; self.undo.append(lambda o=o: setattr(o, "hide_render", True))
        mv = st["move"]
        if mv:
            nr = mv.get("near")
            for o in bpy.data.objects:
                if o.parent is None and (o.name.startswith(tuple(mv["prefix"])) or (nr and o.type == "LIGHT" and (Vector((o.location.x - nr[0], o.location.y - nr[1])).length <= nr[2]))):
                    old = o.location.copy(); o.location = o.location + Vector(mv["by"])
                    self.undo.append(lambda o=o, old=old: setattr(o, "location", old))
        if self.clk:
            self.clk.data.body = st["clock"] or self.clk0


def bake_and_render(s, stage, A, B, sec, n, out):
    """프레임마다 값을 키프레임으로 넣고 애니메이션 렌더 한 번으로 그린다 (12/8).
    한 장씩 render()를 부르면 매번 장면 전체(물체 약 8,800개)를 렌더 엔진에 다시 넘겨 한 장에 4~5초 걸렸다.
    애니메이션 렌더는 바뀐 물체만 다시 넘긴다. 시계 숫자(글자)는 키프레임이 안 되어 첫 프레임 값으로 둔다."""
    cam = stage.cam; cam.rotation_mode = "QUATERNION"
    cart_fam = ([stage.cart] + list(stage.cart.children_recursive)) if stage.cart else []
    hc = bpy.data.collections.get("HELD"); held = list(hc.all_objects) if hc else []
    for o in held:
        if o.parent is None or o.parent.name not in hc.all_objects: o.rotation_mode = "QUATERNION"
    touched, keyed, q_prev = set(), set(), None
    phase = 0.0
    for i in range(n):
        t = i / FPS
        phase += 2 * math.pi * 0.9 / FPS * step_v(A, B, t, sec)
        st = mix(A, B, t, sec, phase)
        if q_prev is not None and st["quat"].dot(q_prev) < 0: st["quat"] = -st["quat"]
        q_prev = st["quat"]
        stage.put(st)
        cam.rotation_quaternion = st["quat"]
        cam.keyframe_insert("location", frame=i); cam.keyframe_insert("rotation_quaternion", frame=i); cam.data.keyframe_insert("lens", frame=i)
        keyed.add(cam); keyed.add(cam.data)
        if stage.cart:
            stage.cart.keyframe_insert("location", frame=i); stage.cart.keyframe_insert("rotation_euler", frame=i)
        for o in cart_fam + held:
            o.keyframe_insert("hide_render", frame=i); keyed.add(o)
        for o in held:
            if o.rotation_mode == "QUATERNION":
                o.keyframe_insert("location", frame=i); o.keyframe_insert("rotation_quaternion", frame=i); o.keyframe_insert("scale", frame=i)
        for o in bpy.data.objects:   # 이 프레임에만 켜고 끄는 물체
            if (st["hide"] and _hit(o.name, st["hide"])) or (st["show"] and _hit(o.name, st["show"])):
                touched.add(o.name)
        if st["move"]:
            for o in bpy.data.objects:
                if o.parent is None and o.name.startswith(tuple(st["move"]["prefix"])): touched.add(o.name)
        for nm in touched:
            o = bpy.data.objects[nm]; o.keyframe_insert("hide_render", frame=i); o.keyframe_insert("location", frame=i); keyed.add(o)
    for o in keyed:
        ad = getattr(o, "animation_data", None)
        if ad and ad.action:
            for fc in getattr(ad.action, "fcurves", []):
                for k in fc.keyframe_points: k.interpolation = "CONSTANT"
    s.frame_start, s.frame_end = 0, n - 1
    s.render.filepath = os.path.join(out, "f_####")
    bpy.ops.render.render(animation=True)
    stage.put(mix(A, B, 0, sec, 0))
    for o in list(keyed) + ([stage.cart] if stage.cart else []):
        if getattr(o, "animation_data", None): o.animation_data_clear()


def main():
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    pct = int(a[a.index("--pct") + 1]) if "--pct" in a else 25
    samples = int(a[a.index("--samples") + 1]) if "--samples" in a else 4
    board = "--board" in a   # 콘티: 컷마다 시작 · 가운데 · 끝 3장만 (Art/Video/previz/board/)
    test = "--test" in a or board
    anim = "--anim" in a     # 키프레임 + 애니메이션 렌더 한 번 (시험 중)
    dry = "--plan" in a   # 렌더 없이 컷 길이만 출력
    skip = {a[a.index(k) + 1] for k in ("--pct", "--samples", "--fps") if k in a}
    ids = [x for x in a if not x.startswith("--") and x not in skip]
    s = bpy.context.scene
    root = _root()
    data = json.load(open(os.path.join(root, "Art", "Blender", "layout", f"{s.name}_cuts.json"), encoding="utf-8"))
    if "--no-palette" not in a:   # 확정된 그림에서 잰 색 (Tools/palette_from_keyframes.py)
        exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "blender_palette_apply.py"), encoding="utf-8").read(), globals())
        apply_palette()
    if "--fps" in a:   # 프리비즈를 12fps로: 두 장에 한 장만 렌더 (이어 붙일 때 24fps로 늘림)
        global FPS
        FPS = int(a[a.index("--fps") + 1])
    if "--fast" in a:   # 빠른 초안: Workbench (재질의 단색 + 평면 조명, 그림자 없음). 구도 · 움직임 확인용
        s.render.engine = "BLENDER_WORKBENCH"
        sh = s.display.shading; sh.light = "FLAT"; sh.color_type = "MATERIAL"; sh.show_shadows = False; sh.show_cavity = False
        s.display.render_aa = "OFF"
    s.render.resolution_percentage = pct; s.eevee.taa_render_samples = samples
    s.render.image_settings.file_format = "PNG"
    stage = Stage(s)
    base = os.path.join(root, "Art", "Video", "previz")
    plan_path = os.path.join(base, f"{s.name}_plan{'_fast' if '--fast' in a else ''}{'_board' if '--board' in a else ''}.json")
    plan = json.load(open(plan_path, encoding="utf-8")) if os.path.exists(plan_path) else {}
    for cut in data["cuts"]:
        if (ids and cut["id"] not in ids) or (not ids and cut["id"] in HANDMADE):
            continue
        t0 = time.time()
        _state(cut.get("state", "pre"), cut.get("show", []))
        A, B = resolve(cut, "start"), resolve(cut, "end")
        still = any(k in (cut.get("how") or "") for k in STILL_KEYS)
        sec = seconds(cut, A, B, still)
        n = 1 if still else int(round(sec * FPS))
        if dry:
            print("PLAN", cut["id"], sec, n, flush=True); continue
        out = os.path.join(base, "board" if board else ("test" if test else ("frames_fast" if "--fast" in a else "frames")), cut["id"]); os.makedirs(out, exist_ok=True)
        for f in os.listdir(out):
            if f.endswith(".png"): os.remove(os.path.join(out, f))
        if anim and not test:
            bake_and_render(s, stage, A, B, sec, n, out)
        want = {0, n // 2, n - 1} if test else None
        phase = 0.0
        for i in ([] if (anim and not test) else range(n)):
            t = i / FPS
            phase += 2 * math.pi * 0.9 / FPS * step_v(A, B, t, sec)
            if want is not None and i not in want:
                continue
            stage.put(mix(A, B, t, sec, phase))
            s.render.filepath = os.path.join(out, f"f_{i:04d}.png")
            bpy.ops.render.render(write_still=True)
        plan[cut["id"]] = {"sec": sec, "frames": n, "fps": FPS, "still": still, "how": cut.get("how", ""), "note": cut.get("note", ""),
                           "title": cut.get("title", ""), "render_s": round(time.time() - t0, 1)}
        json.dump(plan, open(plan_path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        print("PREVIZ_CUT", cut["id"], sec, n, round(time.time() - t0, 1), flush=True)
    print("PREVIZ_DONE", s.name, flush=True)


if __name__ == "__main__":
    main()
