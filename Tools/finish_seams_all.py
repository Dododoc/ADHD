"""이음새 · 사람 뿅 점검 (12/14, 줄 C): 마트 · 캠핑 · 엔딩의 모든 경로에서 이어서 재생되는 컷 쌍마다
'앞 컷 끝 vs 뒤 컷 처음'의 화면 차이와 **사람이 생기거나 사라지는지**를 재고, 생성 영상 안에서
사람이 갑자기 생기거나 사라지는 곳도 찾는다. 한 번에 다시 돌릴 수 있게 만듦 (영상이 바뀐 컷만 다시 잼).

  PYTHONIOENCODING=utf-8 /c/Users/rlarj/AppData/Local/Programs/Python/Python313/python.exe Tools/finish_seams_all.py
     [--report-only]  캐시만으로 표 · 그림만 다시 (사람 찾기 안 돌림)
     [--threads 4]    사람 찾기에 쓸 CPU 스레드 (Blender 렌더 중이면 4 이하)
     [--no-preview]   미리보기 mp4 안 만듦

- 읽기만 한다: Art/Video/play/**, flow.json, _sources.json, Blender 컷 표. 쓰는 곳은 OUT 폴더뿐.
- 사람 찾기 = YOLOv10s(ONNX, CPU). 모델은 ~/.cache/adhd_models/yolov10s.onnx (없으면 Hugging Face onnx-community에서 받음, 무료).
- 이음새: 앞 컷 끝 3프레임(-1,-4,-7) · 뒤 컷 처음 3프레임(0,3,6)에서 사람을 찾고(화면을 둘로 나눠 작은 사람도),
  3프레임 중 2번 이상 잡힌 사람만 센다. 카메라가 움직인 만큼(위상 상관으로 잰 평행 이동) 맞춘 뒤 짝이 없는 사람 = 생김 / 사라짐.
  그 자리의 화면 차가 화면 전체 차보다 커야 '확인됨'(사람 찾기가 한쪽에서 놓친 것을 거름).
- 영상 안: 생성 영상(kind gen)만, 6프레임마다 사람을 찾아 이어 붙이고(추적), 화면 가장자리가 아닌 곳에서
  생기거나 사라진 사람 중 그 순간 그 자리의 화면이 확 바뀐 것을 '뿅'으로 본다. 앞에 다른 사람이 지나가 가려진 것은 뺌.
- 처리 기준(무엇을 할지)은 treat()에 모아 둠. Unity 쪽 실제 동작: LowerScreen.crossFrames(기본 5) = 모든 컷 바뀜에
  앞 컷 마지막 프레임을 멈춘 채 N프레임에 걸쳐 걷어 냄(쌍마다 따로 정하는 기능은 아직 없음), 이음새 깜빡임 = flow.json blink_seams.
출력: OUT/seams.md · seams.json · seams.csv · blink_seams.json · crossfade_seams.json · pops.json,
      contact_<마트|캠핑|엔딩>.png (가장 튀는 20쌍 전 · 후), pops/*.png (영상 안 뿅 확대), preview_worst3.mp4
"""
import json, math, os, subprocess, sys, csv, time, urllib.request
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import finish_seams as fs          # FLOW · SRC · POSE · camp_pairs · pose_gap · same_source · font 재사용 (그 파일은 안 고침)

ROOT, P, PLAY = fs.ROOT, fs.P, fs.PLAY
FLOW, SRC = fs.FLOW, fs.SRC
OUT = P("Art", "Video", "A_1211", "check", "seams_all_1214")
CACHE = os.path.join(OUT, "cache")
POPDIR = os.path.join(OUT, "pops")
MODEL = os.path.join(os.path.expanduser("~"), ".cache", "adhd_models", "yolov10s.onnx")
MODEL_URL = "https://huggingface.co/onnx-community/yolov10s/resolve/main/onnx/model.onnx"
FPS, W, H = 24, 1280, 720
MW, MH = 640, 360            # 메모리에 두는 컬러 프레임 크기
GW, GH = 320, 180            # 차이 · 카메라 이동 재는 회색 크기
END_A, END_B = (1, 4, 7), (0, 3, 6)   # 이음새에서 사람 찾는 프레임 (뒤에서 / 앞에서)
STEP = 6                     # 영상 안 사람 찾기 간격 (프레임)
UNITY_DEFAULT_XF = 5         # LowerScreen.crossFrames 기본값
arr = fs.arr


# ───────────────────────────── 경로 → 이어지는 쌍 ─────────────────────────────
def all_pairs():
    """FlowRunner.Run 순서대로 이어지는 쌍. {(a,b): {"why": [...], "fam": 마트|캠핑|엔딩}}"""
    pairs = {}
    def add(a, b, why, fam):
        r = pairs.setdefault((a, b), {"why": [], "fam": fam})
        if why not in r["why"]: r["why"].append(why)
    def chain(cs, why, fam):
        for a, b in zip(cs, cs[1:]): add(a, b, why, fam)

    seq = FLOW["sequences"]; M = FLOW["mart"]; hub = M["hub"]; hs = set(FLOW["hub_start"])
    chain(arr(FLOW["tutorial"]["approach"]) + seq["opening"], "시작", "마트")
    for x0 in M["initial"]:
        ap = arr(x0["approach"]); tag = f"마트 '{x0['text'][:12]}'"
        add(hub, ap[0], f"허브 → {tag}", "마트")
        chain(ap, tag, "마트")
        for tk in x0["tails"]:
            t = M["tails"][tk]
            route = (x0.get("routes") or {}).get(tk)
            if route: res = list(route)
            else:
                res = [c for c in t["clips"] if c not in ap]
                ret = x0.get("return")
                if ret and res and res[0] in hs: res.insert(0, ret)
            cart = arr(t.get("cart")) or arr(M["results"][t["result"]]["cart"])
            path = ap + res + arr(seq.get("to_checkout")) + cart
            chain(path, f"{tag} → {tk}", "마트")
            if seq.get("to_camp"): add(path[-1], seq["to_camp"][0], "계산대 → 암전 → 매장 밖", "마트")
    for (a, b), whys in fs.camp_pairs().items():
        for w in whys:
            if w == "시작": fam = "마트"
            elif w.startswith("탄 고기") or w.startswith("엔딩"): fam = "엔딩"
            else: fam = "캠핑"
            add(a, b, w, fam)
    return pairs


def _target(e):
    t = e.get("target")
    if isinstance(t, str) and t == "cart" and isinstance(e.get("cart"), dict) and "pos" in e["cart"]:
        return np.array(list(e["cart"]["pos"][:2]) + [0.9], float)      # 카트를 봄 → 카트 바구니 높이
    try: return np.array(t, float)
    except (TypeError, ValueError): return None


def pose_gap(a, b):
    """앞 컷 end vs 뒤 컷 start: (위치 차 m, 보는 방향 각도 차 도). finish_seams.pose_gap과 같되 target이 'cart'인 컷도 셈"""
    if a not in fs.POSE or b not in fs.POSE: return None
    e, s_ = fs.POSE[a].get("end") or {}, fs.POSE[b].get("start") or {}
    if "pos" not in e or "pos" not in s_: return None
    pe, ps = np.array(e["pos"], float), np.array(s_["pos"], float)
    te, ts = _target(e), _target(s_)
    if te is None or ts is None: return float(np.linalg.norm(pe - ps)), 0.0
    de, ds = te - pe, ts - ps
    cosv = float(de @ ds / (np.linalg.norm(de) * np.linalg.norm(ds) + 1e-9))
    return float(np.linalg.norm(pe - ps)), math.degrees(math.acos(max(-1, min(1, cosv))))


# ───────────────────────────── 사람 찾기 (YOLOv10s) ─────────────────────────────
class Detector:
    def __init__(self, threads):
        import onnxruntime as ort
        if not os.path.exists(MODEL):
            os.makedirs(os.path.dirname(MODEL), exist_ok=True)
            print("모델 받는 중:", MODEL_URL)
            urllib.request.urlretrieve(MODEL_URL, MODEL + ".part"); os.replace(MODEL + ".part", MODEL)
        so = ort.SessionOptions(); so.intra_op_num_threads = threads
        self.s = ort.InferenceSession(MODEL, so, providers=["CPUExecutionProvider"])
        self.inp = self.s.get_inputs()[0].name
        self.n = 0

    def _run(self, img, x0, y0, fw=W, fh=H):
        h, w = img.shape[:2]; sc = 640 / max(h, w)
        r = np.asarray(Image.fromarray(img).resize((round(w * sc), round(h * sc)), Image.BILINEAR))
        c = np.full((640, 640, 3), 114, np.uint8); c[:r.shape[0], :r.shape[1]] = r
        o = self.s.run(None, {self.inp: c.transpose(2, 0, 1)[None].astype(np.float32) / 255})[0][0]
        self.n += 1
        o = o[(o[:, 5] == 0) & (o[:, 4] >= 0.2)]
        return [[float((b[0] / sc + x0) / fw), float((b[1] / sc + y0) / fh), float((b[2] / sc + x0) / fw), float((b[3] / sc + y0) / fh), round(float(b[4]), 3)] for b in o]

    def full(self, img):            # img = 아무 크기 컬러 (그 크기 기준으로 정규화)
        return [d for d in self._run(img, 0, 0, img.shape[1], img.shape[0]) if person_like(d)]

    def tiles(self, img):           # 왼쪽 · 오른쪽 720×720 두 장 (작은 사람도 잡히게)
        d = self._run(img[:, :720], 0, 0) + self._run(img[:, 560:], 560, 0)
        return [x for x in nms(d) if person_like(x)]


def person_like(b):
    """1인칭 팔 · 손(화면 아래에서 들어옴)과 가로로 긴 것은 사람으로 안 셈: 아래 끝 ≤ 0.9, 키 ≥ 1.1 × 폭"""
    return b[3] <= 0.9 and (b[3] - b[1]) * H >= 1.1 * (b[2] - b[0]) * W


def iou(a, b):
    ix = max(0, min(a[2], b[2]) - max(a[0], b[0])); iy = max(0, min(a[3], b[3]) - max(a[1], b[1]))
    i = ix * iy; u = (a[2] - a[0]) * (a[3] - a[1]) + (b[2] - b[0]) * (b[3] - b[1]) - i
    return i / u if u > 0 else 0


def nms(d, th=0.5):
    d = sorted(d, key=lambda x: -x[4]); keep = []
    for x in d:
        if all(iou(x, k) < th for k in keep): keep.append(x)
    return keep


def near(a, b, tol=0.6):
    """같은 사람인가 (정규화 상자). 중심 거리 ≤ max(tol×키, 화면 3%), 키 비 0.5~2"""
    ha, hb = a[3] - a[1], b[3] - b[1]
    if min(ha, hb) <= 0 or not (0.5 <= ha / hb <= 2): return False
    dx = ((a[0] + a[2]) - (b[0] + b[2])) / 2 * W; dy = ((a[1] + a[3]) - (b[1] + b[3])) / 2 * H
    return math.hypot(dx, dy) <= max(tol * max(ha, hb) * H, 0.03 * W)


def shift_box(b, dx, dy):
    return [b[0] + dx, b[1] + dy, b[2] + dx, b[3] + dy] + list(b[4:])


def stable(frames):
    """여러 프레임의 사람 목록 → 2번 이상 잡힌 사람 (첫 프레임 = 이음새에 가장 가까운 프레임 기준 상자)"""
    groups = []
    for fi, dets in enumerate(frames):
        for d in dets:
            g = next((g for g in groups if fi not in g["f"] and near(g["box"], d)), None)
            if g: g["f"].add(fi); g["s"].append(d[4]); g["box"] = g["box"] if g["first"] <= fi else d
            else: groups.append({"box": d, "f": {fi}, "s": [d[4]], "first": fi})
    return [dict(box=g["box"][:4], conf=round(max(g["s"]), 2), hits=len(g["f"])) for g in groups if len(g["f"]) >= 2]


# ───────────────────────────── 영상 읽기 · 화면 계산 ─────────────────────────────
def decode(path, n=None):
    cmd = ["ffmpeg", "-v", "error", "-i", path] + (["-frames:v", str(n)] if n else []) + [
        "-fps_mode", "passthrough", "-f", "rawvideo", "-pix_fmt", "rgb24", "-"]
    p = subprocess.Popen(cmd, stdout=subprocess.PIPE); sz = W * H * 3
    while True:
        b = p.stdout.read(sz)
        if len(b) < sz: break
        yield np.frombuffer(b, np.uint8).reshape(H, W, 3)
    p.stdout.close(); p.wait()


def small(f, w, h):
    return np.asarray(Image.fromarray(f).resize((w, h), Image.BOX))


def gray(f):     # GW×GH float
    return small(f, GW, GH).astype(np.float32).mean(2)


_win = None
def phase_shift(a, b):
    """a(앞) → b(뒤)의 평행 이동 (정규화 dx, dy, 신뢰도). b ≈ a를 (dx,dy)만큼 옮긴 것"""
    global _win
    if _win is None: _win = np.outer(np.hanning(GH), np.hanning(GW)).astype(np.float32)
    A = np.fft.fft2((a - a.mean()) * _win); B = np.fft.fft2((b - b.mean()) * _win)
    R = B * np.conj(A); R /= np.abs(R) + 1e-6
    r = np.fft.ifft2(R).real; i = np.unravel_index(np.argmax(r), r.shape)
    dy, dx = i[0], i[1]
    if dy > GH // 2: dy -= GH
    if dx > GW // 2: dx -= GW
    return dx / GW, dy / GH, float(r.max())


def warp(a, dx, dy):
    """a를 (dx,dy) 정규화만큼 옮김 (빈 곳은 NaN)"""
    sx, sy = int(round(dx * a.shape[1])), int(round(dy * a.shape[0]))
    o = np.full_like(a, np.nan, dtype=np.float32)
    h, w = a.shape[:2]
    ys, yd = (slice(0, h - sy), slice(sy, h)) if sy >= 0 else (slice(-sy, h), slice(0, h + sy))
    xs, xd = (slice(0, w - sx), slice(sx, w)) if sx >= 0 else (slice(-sx, w), slice(0, w + sx))
    o[yd, xd] = a[ys, xs]
    return o


def region_ratio(ga, gb, box, dx, dy):
    """앞(ga)을 카메라 이동만큼 옮긴 뒤 뒤(gb)와의 차: 상자 자리 평균 / 화면 전체 중앙값"""
    d = np.abs(warp(ga, dx, dy) - gb)
    x1, y1, x2, y2 = box[:4]
    pw, ph = (x2 - x1) * 0.15, (y2 - y1) * 0.1
    X1, X2 = int(max(0, x1 - pw) * GW), int(min(1, x2 + pw) * GW) + 1
    Y1, Y2 = int(max(0, y1 - ph) * GH), int(min(1, y2 + ph) * GH) + 1
    reg = d[Y1:Y2, X1:X2]
    if np.isnan(reg).all(): return None
    return round(float(np.nanmean(reg) / (np.nanmedian(d) + 2.0)), 2)


def persist(img_with, img_without, b, dx, dy):
    """사람이 있는 화면(img_with)의 그 사람 조각을 없다는 화면(img_without)에서 찾아봄 (MW×MH 컬러, 카메라 이동 dx,dy 정규화).
    가장 닮은 자리의 평균 차 / (조각의 밝기 퍼짐 + 1). 작으면(≈0.3 이하) 그 사람이 실은 거기 있었음(사람 찾기가 놓침)."""
    hw, hh = (b[2] - b[0]) * MW, (b[3] - b[1]) * MH
    x1, y1 = int(round(b[0] * MW + 0.1 * hw)), int(round(b[1] * MH + 0.05 * hh))
    x2, y2 = int(round(b[2] * MW - 0.1 * hw)), int(round(b[3] * MH - 0.05 * hh))
    x1, y1, x2, y2 = max(0, x1), max(0, y1), min(MW, x2), min(MH, y2)
    if x2 - x1 < 4 or y2 - y1 < 6: return None
    T = img_with[y1:y2, x1:x2].astype(np.float32)
    st = 2 if (x2 - x1) * (y2 - y1) > 2500 else 1
    T = T[::st, ::st]
    cx, cy = x1 + dx * MW, y1 + dy * MH
    rx, ry = int(0.6 * (x2 - x1) + 8), int(0.3 * (y2 - y1) + 6)
    S = img_without.astype(np.float32)
    best = 1e9
    for oy in range(-ry, ry + 1, st):
        yy = int(round(cy + oy))
        if yy < 0 or yy + (y2 - y1) > MH: continue
        for ox in range(-rx, rx + 1, st):
            xx = int(round(cx + ox))
            if xx < 0 or xx + (x2 - x1) > MW: continue
            m = float(np.abs(S[yy:yy + (y2 - y1):st, xx:xx + (x2 - x1):st] - T).mean())
            if m < best: best = m
    if best >= 1e9: return None
    return round(best / (float(T.std()) + 1.0), 3)


def sig(path):
    st = os.stat(path); return f"{st.st_size}_{int(st.st_mtime)}"


def analyze_clip(cut, det):
    """한 컷을 한 번 읽어: 끝 · 처음 작은 프레임, 처음 · 끝 회색, 끝 사람, (생성 영상이면) 영상 안 뿅 후보"""
    path = os.path.join(PLAY, f"{cut}.mp4")
    kind = SRC.get(cut, {}).get("kind", "-")
    frames = []                       # MW×MH 컬러 (생성 영상만 전부, 나머지는 끝 몇 장)
    s64, g, full_keep = [], [], {}
    want_head = set(END_B)
    for i, f in enumerate(decode(path)):
        s64.append(small(f, 64, 36)); g.append(gray(f))
        if kind == "gen": frames.append(small(f, MW, MH))
        if i in want_head: full_keep[("h", i)] = f.copy()
        full_keep.setdefault("tail", []).append(f.copy())
        if len(full_keep["tail"]) > max(END_A): full_keep["tail"].pop(0)
    n = len(s64)
    if n == 0: return None
    tail = full_keep["tail"]
    a_dets = [det.tiles(tail[-k]) for k in END_A if k <= len(tail)]
    b_dets = [det.tiles(full_keep[("h", k)]) for k in END_B if ("h", k) in full_keep]
    motion = [round(float(np.abs(s64[i + 1].astype(np.float32) - s64[i]).mean()), 2) for i in range(n - 1)]
    res = {"cut": cut, "sig": sig(path), "kind": kind, "n": n, "motion": motion,
           "end_people": stable(a_dets), "start_people": stable(b_dets), "a_dets": a_dets, "b_dets": b_dets}
    np.savez_compressed(os.path.join(CACHE, f"{cut}.npz"), s64_head=np.array(s64[:8]), s64_tail=np.array(s64[-8:]),
                        g_first=g[0].astype(np.float16), g_last=g[-1].astype(np.float16),
                        c_first=small(full_keep[("h", 0)], MW, MH) if ("h", 0) in full_keep else small(tail[0], MW, MH),
                        c_last=small(tail[-1], MW, MH))
    res["pops"] = intra_pops(cut, frames, g, det) if kind == "gen" else []
    return res


# ───────────────────────────── 영상 안 뿅 ─────────────────────────────
def intra_pops(cut, frames, g, det):
    n = len(frames); samples = list(range(0, n, STEP))
    if samples[-1] != n - 1: samples.append(n - 1)
    raw = [det.full(frames[i]) for i in samples]          # 신뢰도 0.2 이상 전부 (없는지 확인할 때)
    dets = [[d for d in ds if d[4] >= 0.25] for ds in raw]
    # 샘플 사이 카메라 이동
    sh = [(0.0, 0.0)] + [phase_shift(g[samples[k - 1]], g[samples[k]])[:2] for k in range(1, len(samples))]
    tracks = []
    for k, ds in enumerate(dets):
        dx, dy = sh[k]
        live = [t for t in tracks if k - t["last"] <= 2]
        for t in live: t["pred"] = shift_box(t["box"], dx, dy)
        used = set()
        for d in sorted(ds, key=lambda x: -x[4]):
            best = None
            for t in live:
                if id(t) in used or not near(t["pred"], d, 0.8): continue
                c = abs((t["pred"][0] + t["pred"][2]) - (d[0] + d[2])) + abs((t["pred"][1] + t["pred"][3]) - (d[1] + d[3]))
                if best is None or c < best[0]: best = (c, t)
            if best:
                t = best[1]; used.add(id(t)); t["box"] = d; t["last"] = k; t["hits"].append(k); t["conf"].append(d[4]); t["boxes"][k] = d
            else:
                t = {"box": d, "first": k, "last": k, "hits": [k], "conf": [d[4]], "boxes": {k: d}}; tracks.append(t); used.add(id(t))
        for t in tracks:
            if t["last"] != k and k - t["last"] <= 2: t["box"] = shift_box(t["box"], dx, dy)
    out = []
    K = len(samples)
    def at_border(b): return b[0] < 0.015 or b[2] > 0.985 or b[1] < 0.01 or b[3] > 0.99
    def occluded(b, k, me):        # 다른 사람과 겹쳐 있었음 (가려짐 · 사람 찾기 혼동)
        for t in tracks:
            if t is me: continue
            for kk in range(k - 2, k + 3):
                o = t["boxes"].get(kk)
                if o and iou(o, b) > 0.1: return True
        return False
    def absent(b, k, ks):          # 그 샘플들에서 (카메라 이동을 맞춘) 그 자리에 사람이 정말 없었나
        for kk in ks:
            if kk < 0 or kk >= K: continue
            dx = dy = 0.0
            for m in (range(kk + 1, k + 1) if kk < k else range(k + 1, kk + 1)):
                sgn = -1 if kk < k else 1
                dx += sgn * sh[m][0]; dy += sgn * sh[m][1]
            bb = shift_box(b, dx, dy)
            if any(near(bb, d, 1.0) for d in raw[kk]): return False
        return True
    for t in tracks:
        if len(t["hits"]) < 3 or np.mean(t["conf"]) < 0.4: continue
        for ev, k in (("생김", t["first"]), ("사라짐", t["last"])):
            if (ev == "생김" and k == 0) or (ev == "사라짐" and k == K - 1): continue
            b = t["boxes"][k]
            if at_border(b) or (b[3] - b[1]) > 0.7 or occluded(b, k, t): continue
            if not absent(b, k, (k - 1, k - 2) if ev == "생김" else (k + 1, k + 2)): continue
            # 그 순간 그 자리의 화면 차: 샘플 사이 프레임마다 재서 가장 큰 곳
            f0, f1 = (samples[k - 1], samples[k]) if ev == "생김" else (samples[k], samples[k + 1])
            best = (0, f0)
            for f in range(f0, f1):
                dx, dy, _ = phase_shift(g[f], g[f + 1])
                bb = shift_box(b, 0, 0)
                r = region_ratio(g[f], g[f + 1], bb, dx, dy) or 0
                if r > best[0]: best = (r, f)
            # 넓게: 샘플 두 개 사이 전체 바뀜
            dx, dy, _ = phase_shift(g[f0], g[f1])
            span = region_ratio(g[f0], g[f1], b, dx, dy) or 0
            # 사람 찾기가 놓쳤을 뿐인지: 있는 화면의 사람 조각을 8프레임 떨어진 '없는' 화면에서 찾아봄
            fw_, fo_ = (best[1] + 1, max(0, best[1] + 1 - 8)) if ev == "생김" else (best[1], min(len(frames) - 1, best[1] + 8))
            pdx, pdy, _ = phase_shift(g[fw_], g[fo_])
            pers = persist(frames[fw_], frames[fo_], t["boxes"][k], pdx, pdy)
            hpx = (b[3] - b[1]) * H
            score = round(best[0] * math.sqrt(max(1.0, (b[2] - b[0]) * W * hpx)) / 10, 2)
            out.append({"cut": cut, "ev": ev, "frame": best[1] + 1, "t": round((best[1] + 1) / FPS, 2), "box": [round(v, 3) for v in b[:4]],
                        "conf": round(float(np.mean(t["conf"])), 2), "hits": len(t["hits"]), "step_ratio": best[0], "span_ratio": span, "persist": pers,
                        "size": size_cls(b), "score": score})
    out.sort(key=lambda x: -x["score"])
    out = [p for p in out if p["persist"] is None or p["persist"] >= 0.2][:6]      # 그림은 넉넉히, 거르기는 표 만들 때 (PERSIST_MIN)
    for i, p in enumerate(out):
        p["crop"] = pop_crop(cut, frames, p, i, g)
    return out


PERSIST_MIN = 0.3        # 이보다 작으면 '원래 있던 사람'으로 봄 (뿅 아님)
# 사람이 그림을 보고 판정한 영상 안 후보 (컷, 프레임) → (판정, 이유). 12/14 확인. 영상이 바뀌면 프레임이 달라져 저절로 안 맞음
VERIFIED = {
    ("K0a-1", 292): ("뿅 맞음", "통로 끝 계산대 앞 남자와 오른쪽 계산원이 288→289프레임(12.04초)에 한꺼번에 생김. 카메라는 천천히 앞으로 감"),
    ("S1-3", 37): ("아님", "여자가 선반 끝 뒤로 걸어 들어가 가려짐 (자연스러움)"),
    ("K0f-1", 62): ("아님", "고개를 크게 돌려 계산대 쪽이 화면에 들어옴"), ("K0f-1", 66): ("아님", "고개를 크게 돌려 계산대 쪽이 화면에 들어옴"),
    ("K0h-1", 62): ("아님", "고개를 크게 돌려 계산대 쪽이 화면에 들어옴"), ("K0h-1", 66): ("아님", "고개를 크게 돌려 계산대 쪽이 화면에 들어옴"),
    ("K0h-1", 20): ("아님", "카메라가 오른쪽으로 돌아 계산대 손님이 화면 밖으로 나감"),
    ("K0a-1", 244): ("아님", "카메라가 돌며 계산원이 드러남"),
    ("K2h-1", 210): ("아님", "남자가 왼쪽 화면 끝에서 걸어 들어옴"),
    ("K3-3", 240): ("아님", "같은 남자가 계속 있음 (사람 찾기가 놓침)"),
    ("K0m-2", 270): ("아님", "앞 여자 머리 뒤에 있던 사람이 드러남 (가려짐)"),
    ("K0b-1", 64): ("아님", "고개를 돌려 통로 끝 계산대가 보임"),
    ("K0k-2", 50): ("아님", "카메라가 돌며 오른쪽 남자가 드러남"),
    ("MA-1", 74): ("아님", "정육 점원이 원래 있음 (사람 찾기가 놓침)"), ("MA-1", 118): ("아님", "정육 점원이 옆으로 움직임"),
    ("MA-1", 32): ("아님", "선반 뒤에서 사람이 드러남"),
    ("K0a-1", 319): ("아님", "289프레임에 생긴 계산원 (위 뿅과 같은 사람)"),
    ("K0k-2", 113): ("아님", "남자가 계속 있음 (사람 찾기가 놓침)"), ("K1-1", 168): ("아님", "폰 보는 손님이 계속 있음"),
    ("K3-3", 281): ("아님", "같은 남자가 계속 있음"), ("E5-2b", 49): ("아님", "앉은 여자가 계속 있음"),
    ("K3-2s", 114): ("아님", "차창 밖 나무를 사람으로 잘못 잡음"), ("T-3", 63): ("아님", "남자가 여자 뒤로 가려짐"),
    ("K0h-1", 118): ("아님", "선반 옆 남자가 계속 있음"), ("K0m-2", 251): ("아님", "카메라가 돌며 계산원이 드러남"),
    ("MA-1", 34): ("아님", "남자가 상자 더미 뒤에서 걸어 나옴"),
    ("MA-8", 50): ("아님", "카메라가 돌아 라면 매대 옆 남자가 화면 오른쪽 밖으로 나감"),
    ("M1-1m", 42): ("아님", "정육 점원이 옆으로 걸어감"), ("M2-1m", 37): ("아님", "카메라가 빨리 돎"),
    ("M2-1s", 25): ("아님", "멀리 기둥 · 선반 뒤로 가려짐"),
    ("C4-1", 31): ("아님", "카메라가 하늘 쪽으로 빨리 돎"), ("C1c-1r", 42): ("아님", "카메라가 왼쪽으로 돌며 드러남"),
}
POP_MAX_MOTION = 5.0     # 영상 안 뿅: 그 앞뒤 프레임 차가 이보다 크면(카메라가 빨리 돎) 뺌


def size_cls(b):
    h = b[3] - b[1]
    return "먼 사람" if h < 0.2 else ("중간" if h < 0.45 else "가까운 사람")


def pop_crop(cut, frames, p, i, g=None):
    """뿅 전후 5장 확대 (-12, -6, -2, 0, +6 프레임). 카메라가 움직인 만큼 확대 자리를 따라감 (평행 이동)"""
    n = len(frames); f = p["frame"]; b = p["box"]
    cx, cy = (b[0] + b[2]) / 2 * MW, (b[1] + b[3]) / 2 * MH
    hh = max(60, (b[3] - b[1]) * MH * 1.8); ww = hh * 16 / 9
    x1, y1 = int(max(0, min(MW - ww, cx - ww / 2))), int(max(0, min(MH - hh, cy - hh / 2)))
    box = (x1, y1, int(x1 + ww), int(y1 + hh))
    tiles = []
    for off in (-12, -6, -2, 0, 6):
        k = max(0, min(n - 1, f + off))
        tx = ty = 0
        if g is not None and k != f:
            sdx, sdy, _ = phase_shift(g[f], g[k]); tx, ty = sdx * MW, sdy * MH
        bx = (max(0, min(MW - ww, x1 + tx)), max(0, min(MH - hh, y1 + ty)))
        im = Image.fromarray(frames[k]).crop((int(bx[0]), int(bx[1]), int(bx[0] + ww), int(bx[1] + hh))).resize((360, 202), Image.LANCZOS)
        d = ImageDraw.Draw(im)
        ox, oy = x1 + tx - bx[0], y1 + ty - bx[1]
        d.rectangle(((b[0] * MW - x1 + ox) * 360 / ww, (b[1] * MH - y1 + oy) * 202 / hh, (b[2] * MW - x1 + ox) * 360 / ww, (b[3] * MH - y1 + oy) * 202 / hh), outline=(255, 60, 60))
        d.text((4, 2), f"{k / FPS:.2f}s ({off:+d})", fill=(255, 255, 0), font=fs.font(14))
        tiles.append(im)
    full = Image.fromarray(frames[max(0, min(n - 1, f))]).resize((360, 202)); ImageDraw.Draw(full).rectangle((b[0] * 360, b[1] * 202, b[2] * 360, b[3] * 202), outline=(255, 60, 60), width=2)
    sheet = Image.new("RGB", (6 * 364 + 4, 202 + 30), (20, 20, 20))
    ImageDraw.Draw(sheet).text((6, 4), f"{cut} {p['t']}s 사람 {p['ev']} ({p['size']}) · 자리 차 {p['step_ratio']}배 · 점수 {p['score']}", fill=(255, 220, 120), font=fs.font(16))
    for j, im in enumerate([full] + tiles): sheet.paste(im, (4 + j * 364, 28))
    fn = f"pop_{cut}_{p['frame']:04d}.png"
    sheet.save(os.path.join(POPDIR, fn))
    return fn


# ───────────────────────────── 이음새 판단 ─────────────────────────────
def load_npz(cut):
    f = os.path.join(CACHE, f"{cut}.npz")
    return np.load(f) if os.path.exists(f) else None


SEAM_TOL = 0.4      # 이음새에서 같은 사람으로 볼 거리 (키의 0.4배). 넓으면 옆의 다른 사람과 짝지어져 뿅을 놓침


def struct_diff(za, zb):
    """밝기 · 색 톤을 맞춘 뒤(평균 · 퍼짐을 같게) 카메라 이동만큼 맞춘 화면 차. 톤만 다른 이음새(=겹쳐 넘기면 되는 것)와
    그림이 다른 이음새(=물건 · 사람 · 구도가 바뀐 것)를 가른다. 0~ (대략 화면 차와 같은 눈금)"""
    ga, gb = za["g_last"].astype(np.float32), zb["g_first"].astype(np.float32)
    dx, dy, _ = phase_shift(ga, gb); w = warp(ga, dx, dy); m = ~np.isnan(w)
    x = (w[m] - w[m].mean()) / (w[m].std() + 1); y = (gb[m] - gb[m].mean()) / (gb[m].std() + 1)
    return round(float(np.abs(x - y).mean() * 40), 1)


def seam_people(ca, cb, za, zb):
    ga, gb = za["g_last"].astype(np.float32), zb["g_first"].astype(np.float32)
    dx, dy, conf = phase_shift(ga, gb)
    A = [dict(p, box=shift_box(p["box"], dx, dy)[:4]) for p in ca["end_people"]]
    B = list(cb["start_people"])
    rawA = [shift_box(d, dx, dy) for ds in ca["a_dets"] for d in ds]     # 뒤 화면 좌표로 옮긴 앞 컷의 모든 사람 (0.2 이상)
    rawB = [d for ds in cb["b_dets"] for d in ds]
    def inview(b): c = ((b[0] + b[2]) / 2, (b[1] + b[3]) / 2); return 0.03 < c[0] < 0.97 and 0.03 < c[1] < 0.97
    pops = []
    usedB = set()
    for p in A:
        j = next((j for j, q in enumerate(B) if j not in usedB and near(p["box"], q["box"], SEAM_TOL)), None)
        if j is not None: usedB.add(j); continue
        if inview(p["box"]) and not any(near(p["box"], d, SEAM_TOL) for d in rawB): pops.append(("사라짐", p))
    for j, q in enumerate(B):
        if j in usedB: continue
        back = shift_box(q["box"], -dx, -dy)
        if inview(back) and not any(near(q["box"], d, SEAM_TOL) for d in rawA): pops.append(("생김", q))
    out = []
    for ev, p in pops:
        b = p["box"]
        # 사라짐은 앞 화면 자리, 생김은 뒤 화면 자리 (둘 다 뒤 화면 좌표계)
        r = region_ratio(ga, gb, b, dx, dy)
        # 사람 찾기가 놓쳤을 뿐인지: 사라짐 = 앞 화면의 그 사람 조각을 뒤 화면에서, 생김 = 뒤 화면의 조각을 앞 화면에서 찾아봄
        if ev == "사라짐": pers = persist(za["c_last"], zb["c_first"], shift_box(b, -dx, -dy), dx, dy)
        else: pers = persist(zb["c_first"], za["c_last"], b, -dx, -dy)
        out.append({"ev": ev, "box": [round(v, 3) for v in b], "conf": p["conf"], "size": size_cls(b), "ratio": r, "persist": pers,
                    "ok": bool(r is not None and r >= 1.5 and p["conf"] >= 0.35 and (pers is None or pers >= PERSIST_MIN))})
    return out, (round(dx, 3), round(dy, 3), round(conf, 3))


BLINK_DEG, BLINK_M = 10.0, 0.5     # 고개를 돌림 / 자리가 바뀜 (Blender 컷 표 기준: 앞 컷 끝 · 뒤 컷 시작 카메라)
DESIGNED_CUT = {"O-4>S0-1": "차 안 → 마트 (설계된 장소 바꿈)", }
DIP = set(arr(FLOW["sequences"].get("to_camp"))[:1])     # 이 컷 앞에는 Unity 암전이 이미 있음


HUB_STARTS = {FLOW["mart"]["hub"], FLOW["camp"]["hub"]}


def treat(r):
    """(처리, 프레임, 근거). 처리: 없음 / 겹쳐 넘김 / 눈 깜빡임 / 새 영상 필요 / 임시 / 측정 못 함.
    d = 화면 차(톤 포함), s = 톤을 맞춘 그림 차. 겹침 길이는 Unity LowerScreen.crossFrames 범위(0~12) 안."""
    key = f"{r['a']}>{r['b']}"
    pops = [p for p in r["pops"] if p["ok"]]
    far_pop = any(p["size"] == "먼 사람" for p in pops)
    big_pop = any(p["size"] != "먼 사람" for p in pops)
    d, s = r["diff"], r.get("struct")
    if d is None: return "측정 못 함", 0, "한쪽이 영상 없음(콘티 그림) — 영상이 들어오면 다시 잼"
    if r["b"] in DIP: return "없음", 0, "Unity 암전이 이미 있음 (계산 뒤 시간 건너뜀)"
    if r["same_src"]: return "없음", 0, "같은 생성 영상에서 잘라 낸 컷 (원래 이어짐)"
    if r["a"] == "T-3": return "없음", 0, "탄 고기 → 엔딩: 시간 · 장면이 바뀌는 설계된 컷 (툭 끊김이 맞음)"
    if key in DESIGNED_CUT: return "없음", 0, DESIGNED_CUT[key]
    if key == "K3-2s>K3-3": return "눈 깜빡임", 0, "차에서 잠듦 → 눈을 뜨면 캠핑장 (뜻이 맞는 깜빡임)"
    if r["provisional"] and (s is None or s > 12):
        return "임시", 0, f"한쪽이 렌더 · 프리비즈(생성 전, 톤이 달라 화면 차 {d}) — 생성 영상이 오면 다시 잼"
    turn = r["pose_m"] is not None and (r["pose_deg"] >= BLINK_DEG or r["pose_m"] >= BLINK_M)
    pp = f" · 사람 뿅 {len(pops)}({', '.join(p['size'] + ' ' + p['ev'] for p in pops)})" if pops else ""
    if d <= 4 and not pops: return "없음", 0, f"화면 차 {d} 작고 사람 뿅 없음 (Unity 기본 {UNITY_DEFAULT_XF}프레임 겹침으로 충분)"
    if turn and (s > 12 or big_pop or len(pops) >= 2):
        return "눈 깜빡임", 0, f"고개 · 자리가 바뀜(자세 차 {r['pose_m']}m {r['pose_deg']}°) + 그림 차 {s}{pp}"
    if not turn and s > 20:
        if r["a"] in HUB_STARTS:
            return "겹쳐 넘김", 12, (f"허브 멈춤 화면 → 다가가기 첫 장면이 다시 그려짐(그림 차 {s}){pp}. 생각 고르는 동안 아래 화면이 어두워 덜 보임. "
                                   "더 줄이려면 '새 영상' 대신 Unity에서 고른 뒤 허브 → 다가가기 첫 프레임을 0.5~0.75초 녹여 넘김")
        return "새 영상 필요", 0, f"자세가 같은데 그림 차 {s}(화면 차 {d}){pp} — 겹쳐도 두 화면이 섞여 보임"
    if s > 10 or d > 15 or big_pop or len(pops) >= 2: n = 12
    elif s > 6 or d > 7 or far_pop: n = 10
    else: n = 8
    why = f"화면 차 {d} · 그림 차 {s}" + (" (톤만 다름)" if s <= 6 and d > 7 else "") + pp
    if turn: why += f" · 자세 차 {r['pose_m']}m {r['pose_deg']}°(작게 바뀜)"
    return "겹쳐 넘김", n, why


# ───────────────────────────── 전 · 후 흉내 (Unity와 같은 방식) ─────────────────────────────
def first_frames(cut, k):
    return [small(f, MW, MH) for f in decode(os.path.join(PLAY, f"{cut}.mp4"), k)]


def last_frames(cut, k):
    keep = []
    for f in decode(os.path.join(PLAY, f"{cut}.mp4")):
        keep.append(small(f, MW, MH))
        if len(keep) > k: keep.pop(0)
    return keep


def xfade_seq(a_last, b_frames, n):
    """Unity: 앞 컷 마지막 프레임을 멈춘 채 위에 두고 n프레임에 걸쳐 걷어 냄 (뒤 컷은 그 아래에서 재생)"""
    out = []
    for k, b in enumerate(b_frames):
        al = max(0.0, 1 - (k + 1) / n) if n > 0 else 0.0
        out.append((a_last.astype(np.float32) * al + b.astype(np.float32) * (1 - al)).astype(np.uint8))
    return out


_lid = {}
def lid_frame(img, closed, blur):
    """LowerScreenCutFx 흉내: 둥근 눈꺼풀(가운데가 더 열림) + 흐린 끝 + 어두워짐 + 흐림"""
    h, w = img.shape[:2]
    x = img.astype(np.float32)
    if blur > 0:
        bl = np.asarray(Image.fromarray(img).resize((w // 16, h // 16), Image.BILINEAR).resize((w, h), Image.BILINEAR)).astype(np.float32)
        x = x * (1 - blur * 0.75) + bl * blur * 0.75
    if closed > 0:
        arc, fe = 0.16, 0.1
        u = np.linspace(-1, 1, w)[None, :]; yy = np.linspace(0, 1, h)[:, None]
        reach = closed * (0.5 + arc + fe)                      # 위에서 내려오는 눈꺼풀 끝
        edge = reach - arc * (1 - u * u)                       # 가운데는 덜 내려옴
        top = np.clip((edge - yy) / fe, 0, 1); bot = np.clip((edge - (1 - yy)) / fe, 0, 1)
        m = np.clip(np.maximum(top, bot), 0, 1)
        m = m * m * (3 - 2 * m)
        x = x * (1 - 0.35 * closed)
        x = x * (1 - m[..., None])
    return np.clip(x, 0, 255).astype(np.uint8)


def blink_seq(a_last, b_frames):
    """이음새 깜빡임: 앞 화면(멈춤)에서 흐려지기 0.12 → 감기 0.16 → (뒤 컷) 감은 채 0.06 → 뜨기 0.34 → 흐림 걷힘 0.45 (24fps, 앞 화면도 5프레임 겹침)"""
    out = []
    pre, close, hold, opn, post = 3, 4, 1, 8, 11
    for k in range(pre): out.append(lid_frame(a_last, 0, 0.5 * (k + 1) / pre))
    for k in range(close):
        c = (k + 1) / close; out.append(lid_frame(a_last, c * c * (3 - 2 * c), 0.5 + 0.5 * c))
    bs = xfade_seq(a_last, b_frames, UNITY_DEFAULT_XF)
    for k, b in enumerate(bs):
        if k < hold: c, bl = 1, 1
        elif k < hold + opn:
            t = (k - hold + 1) / opn; c = 1 - t * t * (3 - 2 * t); bl = 1 - 0.45 * t
        elif k < hold + opn + post:
            t = (k - hold - opn + 1) / post; c = 0; bl = 0.55 * (1 - t * t * (3 - 2 * t))
        else: c, bl = 0, 0
        out.append(lid_frame(b, c, bl))
    return out


def after_seq(r, a_last, b_frames):
    if r["treat"] == "눈 깜빡임": return blink_seq(a_last, b_frames)
    n = r["frames"] if r["treat"] == "겹쳐 넘김" else UNITY_DEFAULT_XF
    return xfade_seq(a_last, b_frames, n)


def label(img, text, col=(255, 230, 120)):
    im = Image.fromarray(img); d = ImageDraw.Draw(im)
    d.rectangle((0, 0, im.width, 26), fill=(0, 0, 0)); d.text((6, 3), text, fill=col, font=fs.font(16))
    return np.asarray(im)


def contact(fam, rows, out):
    """가장 튀는 이음새 20쌍: 앞 끝 | 뒤 처음(지금) | 처리 중간 | 처리 뒤 (작게)"""
    tw, th = 320, 180; pad = 6; lh = 40
    cols = ["앞 컷 끝", "뒤 컷 처음 (사람 상자)", "처리 중간", "처리 끝나는 때"]
    im = Image.new("RGB", (pad + 4 * (tw + pad), 36 + len(rows) * (th + lh + pad)), (22, 22, 22))
    d = ImageDraw.Draw(im); f1, f2 = fs.font(18), fs.font(14)
    d.text((pad, 8), f"{fam} — 가장 튀는 이음새 {len(rows)}쌍 (전 → 후 흉내)", fill=(255, 255, 255), font=f1)
    for c, t in enumerate(cols): d.text((pad + c * (tw + pad), 28 - 14), "", fill=(200, 200, 200))
    y = 36
    for r in rows:
        za, zb = load_npz(r["a"]), load_npz(r["b"])
        if za is None or zb is None: continue
        a_last = za["c_last"]; bfs = first_frames(r["b"], 24)
        seq = after_seq(r, a_last, bfs)
        if r["treat"] == "눈 깜빡임": mid, end = seq[4], seq[min(len(seq) - 1, 7 + 9)]      # 반쯤 감음 · 거의 뜸
        else:
            n = r["frames"] or UNITY_DEFAULT_XF; mid, end = seq[max(0, n // 2 - 1)], seq[min(len(seq) - 1, n)]
        bimg = Image.fromarray(zb["c_first"]).copy(); bd = ImageDraw.Draw(bimg)
        for p in r["pops"]:
            col = (255, 60, 60) if p["ok"] else (150, 150, 150)
            bx = p["box"]; bd.rectangle((bx[0] * MW, bx[1] * MH, bx[2] * MW, bx[3] * MH), outline=col, width=3)
            bd.text((bx[0] * MW + 2, bx[1] * MH + 2), p["ev"], fill=col, font=fs.font(16))
        for c, x in enumerate([a_last, np.asarray(bimg), mid, end]):
            im.paste(Image.fromarray(np.asarray(x)).resize((tw, th)), (pad + c * (tw + pad), y + lh))
        tr = r["treat"] + (f" {r['frames']}프레임" if r["treat"] == "겹쳐 넘김" else "")
        pops = sum(p["ok"] for p in r["pops"])
        d.text((pad, y + 2), f"{r['a']} → {r['b']}   차이 {r['diff']} · 사람 뿅 {pops} · 자세 차 {r['pose_m']}m {r['pose_deg']}° · {r['kind_a']}→{r['kind_b']} · 경로 {r['n_paths']}", fill=(255, 220, 120), font=f2)
        d.text((pad, y + 20), f"처리: {tr} — {r['why'][:90]}", fill=(140, 220, 255), font=f2)
        y += th + lh + pad
    im.save(out)


def preview(rows, out):
    """가장 튀는 3쌍: 왼쪽 = 지금(Unity 기본 5프레임 겹침), 오른쪽 = 처리 흉내. 앞 1초 + 뒤 1.5초, 쌍 사이 검은 0.3초"""
    frames = []
    for r in rows:
        a = last_frames(r["a"], 24); bfs = first_frames(r["b"], 36)
        if not a or not bfs: continue
        before = a + xfade_seq(a[-1], bfs, UNITY_DEFAULT_XF)
        after = a + after_seq(r, a[-1], bfs)
        n = max(len(before), len(after))
        before += [before[-1]] * (n - len(before)); after += [after[-1]] * (n - len(after))
        tr = r["treat"] + (f" {r['frames']}프레임" if r["treat"] == "겹쳐 넘김" else "")
        for k in range(n):
            L = label(before[k], f"전 (지금 {UNITY_DEFAULT_XF}프레임 겹침)  {r['a']} → {r['b']}")
            R = label(after[k], f"후: {tr}", (140, 220, 255))
            frames.append(np.concatenate([L, np.zeros((MH, 8, 3), np.uint8), R], 1))
        frames += [np.zeros_like(frames[-1])] * 7
    if not frames: return
    h, w = frames[0].shape[:2]
    p = subprocess.Popen(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{w}x{h}", "-r", str(FPS), "-i", "-",
                          "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "20", out], stdin=subprocess.PIPE)
    for f in frames: p.stdin.write(np.ascontiguousarray(f).tobytes())
    p.stdin.close(); p.wait()


# ───────────────────────────── 쓰기 ─────────────────────────────
def write_md(rows, pops_all, out):
    tcount = {}
    for r in rows: tcount[r["treat"]] = tcount.get(r["treat"], 0) + 1
    L = ["# 모든 경로 이음새 · 사람 뿅 (재생 폴더 기준, 12/14)", "",
         "다시 만들기: `PYTHONIOENCODING=utf-8 /c/Users/rlarj/AppData/Local/Programs/Python/Python313/python.exe Tools/finish_seams_all.py` (바뀐 영상만 다시 잼).", "",
         f"쌍 {len(rows)}개 — " + " · ".join(f"{k} {v}" for k, v in sorted(tcount.items(), key=lambda x: -x[1])), "",
         "- jump = '화면 차 / 그림 차'. 화면 차 = 앞 컷 마지막 · 뒤 컷 첫 프레임을 64×36으로 줄인 RGB 평균 절대 차(0~255, 같은 장면이 한 프레임에 원래 바뀌는 양은 보통 1~3). "
         "그림 차 = 밝기 · 톤을 맞추고 카메라 이동을 맞춘 뒤의 차 (톤만 다르면 작음 → 겹쳐 넘기면 됨, 물건 · 사람 · 구도가 다르면 큼).",
         "- 사람 뿅 = 앞 끝 3프레임 · 뒤 처음 3프레임에서 2번 이상 잡힌 사람을 카메라 이동만큼 맞춰 짝지었을 때 짝이 없고, 그 자리 화면 차가 전체의 1.5배 이상인 사람 (YOLOv10s).",
         f"- 처리: 없음 = Unity 기본 {UNITY_DEFAULT_XF}프레임 겹침 그대로 / 겹쳐 넘김 N = 그 쌍만 N프레임(`crossfade_seams.json`) / 눈 깜빡임 = `blink_seams.json` (고개를 돌리거나 자리가 바뀌는 곳만) / 새 영상 필요.",
         "- '임시' = 한쪽이 렌더 · 프리비즈(생성 전). 생성 영상이 오면 다시 돌리면 바뀜.",
         "- 마지막 칸: '메인' = 메인 세션이 적용할 것 (build_flow · Unity), '끝' = 할 것 없음.", "",
         "## 메인 세션이 적용할 것", "",
         "1. 눈 깜빡임: `blink_seams.json`의 `blink_seams` 목록을 build_flow.py `build()` 끝에서 `flow[\"blink_seams\"] = json.load(open(<이 파일>, encoding=\"utf-8\"))[\"blink_seams\"]` 로 넣는다. "
         "Unity `LowerScreenCutFx.ReadBlinkSeams`가 flow.json 뿌리의 `blink_seams`를 이미 읽는다. 단 `blinkEnabled`(기본 꺼짐)를 켜야 걸린다 — 사용자 결정.",
         "2. 겹쳐 넘김: Unity는 지금 모든 컷 바뀜에 `LowerScreen.crossFrames`(기본 5) 하나만 쓴다 (앞 컷 마지막 프레임을 멈춘 채 위에 두고 N프레임에 걸쳐 걷어 냄). "
         "쌍마다 다르게 하려면 build_flow가 `crossfade_seams.json`의 `crossfade_seams`(\"앞>뒤\": 프레임)를 flow.json에 넣고, LowerScreen이 컷을 바꿀 때 `앞>뒤` 키로 N을 찾아 "
         "`Update()`의 걷어 내기 속도(`24f / crossFrames`)에 그 N을 쓰면 된다 (없으면 crossFrames). 몇 줄 수정. 목록에 없는 쌍은 그대로 5프레임.",
         "3. 새 영상 필요: 표의 '새 영상 필요' 쌍. 이음새 양쪽이 같은 자세로 설계됐는데 뒤 컷 첫 장면이 다르게 그려짐 (대부분 오늘 바뀌는 중인 전화 · 되돌아오기 컷). 새 판이 오면 이 스크립트를 다시 돌려 확인.",
         "4. 영상 안 뿅: 확인된 것만 `popfix.json` → `Tools/finish_popfix.py`가 `Art/Video/play_xfade/<컷>.mp4`로 만든다 (재생 폴더는 안 건드림). 넣을지는 비교 영상 `popfix_<컷>_compare.mp4`를 보고 결정.", "",
         "| pair | path | jump | person pop | treatment | done / for main session |", "| --- | --- | --- | --- | --- | --- |"]
    order = {"새 영상 필요": 0, "눈 깜빡임": 1, "겹쳐 넘김": 2, "임시": 3, "없음": 4, "측정 못 함": 5}
    for r in sorted(rows, key=lambda r: (order.get(r["treat"], 9), -(r["sev"] or 0))):
        ok = [p for p in r["pops"] if p["ok"]]
        pp = "yes (" + ", ".join(f"{p['size']} {p['ev']}" for p in ok) + ")" if ok else "no"
        tr = r["treat"] + (f" {r['frames']}f" if r["treat"] == "겹쳐 넘김" else "")
        tmp = " · 임시" if r["provisional"] else ""
        who = "끝" if r["treat"] in ("없음",) else ("메인: blink_seams" if r["treat"] == "눈 깜빡임" else ("메인: crossfade_seams" if r["treat"] == "겹쳐 넘김" else ("메인: 다시 뽑기 검토" if r["treat"] == "새 영상 필요" else "영상 들어오면 다시 잼")))
        where = f"{r['fam']} · {r['where'][:40]}" + (f" 외 {r['n_paths'] - 1}" if r["n_paths"] > 1 else "")
        L.append(f"| {r['a']} → {r['b']} | {where} | {r['diff'] if r['diff'] is not None else '-'} / {r['struct'] if r.get('struct') is not None else '-'} | {pp} | {tr}{tmp} — {r['why']} | {who} |")
    L += ["", "## 영상 안에서 사람이 뿅 생기거나 사라지는 곳 (생성 영상만)", "",
          "자동으로 찾은 후보(4프레임 · 6프레임마다 사람 찾기 + 추적)를 그림으로 보고 판정함. 후보 대부분은 카메라가 돌거나 가려졌다 드러나는 자연스러운 경우였음. "
          "자리 차 = 그 프레임에 그 사람 자리의 화면 차 / 화면 전체 중앙값 (카메라 이동을 맞춘 뒤). 그림은 `pops/` (카메라를 따라가는 확대 5장 + 전체).", "",
          "| 컷 | 초 (프레임) | 무엇 | 크기 | 자리 차 | 판정 | 제안 | 그림 |", "| --- | --- | --- | --- | --- | --- | --- | --- |"]
    for p in pops_all[:40]:
        L.append(f"| {p['cut']} | {p['t']} ({p['frame']}) | 사람 {p['ev']} | {p['size']} | {p['step_ratio']} | {p['judge']} — {p['judge_why']} | {p.get('fix', '')} | {p['crop']} |")
    open(os.path.join(out, "seams.md"), "w", encoding="utf-8").write("\n".join(L) + "\n")


def main():
    report_only = "--report-only" in sys.argv
    threads = int(sys.argv[sys.argv.index("--threads") + 1]) if "--threads" in sys.argv else 4
    os.makedirs(CACHE, exist_ok=True); os.makedirs(POPDIR, exist_ok=True)
    pairs = all_pairs()
    cuts = sorted({c for ab in pairs for c in ab})
    det = None; info = {}
    t0 = time.time()
    for i, c in enumerate(cuts):
        path = os.path.join(PLAY, f"{c}.mp4"); cj = os.path.join(CACHE, f"{c}.json")
        if not os.path.exists(path): continue
        if os.path.exists(cj):
            j = json.load(open(cj, encoding="utf-8"))
            if j.get("sig") == sig(path) or report_only: info[c] = j; continue
        if report_only: continue
        if det is None: det = Detector(threads)
        for f in os.listdir(POPDIR):
            if f.startswith(f"pop_{c}_"): os.remove(os.path.join(POPDIR, f))
        j = analyze_clip(c, det)
        if j is None: continue
        json.dump(j, open(cj, "w", encoding="utf-8"), ensure_ascii=False)
        info[c] = j
        print(f"[{i + 1}/{len(cuts)}] {c} {j['kind']} {j['n']}f 끝 사람 {len(j['end_people'])} 처음 사람 {len(j['start_people'])} 영상 안 후보 {len(j['pops'])} ({time.time() - t0:.0f}s, 사람 찾기 {det.n}번)", flush=True)

    rows = []
    for (a, b), pw in pairs.items():
        ka, kb = SRC.get(a, {}).get("kind", "-"), SRC.get(b, {}).get("kind", "-")
        pg = pose_gap(a, b)
        r = {"a": a, "b": b, "fam": pw["fam"], "where": pw["why"][0], "n_paths": len(pw["why"]), "kind_a": ka, "kind_b": kb,
             "same_src": bool(fs.same_source(a, b)), "pose_m": None if pg is None else round(pg[0], 2), "pose_deg": None if pg is None else round(pg[1], 1),
             "diff": None, "struct": None, "motion": None, "pops": [], "shift": None,
             "provisional": any(k in ("render", "previz", "conti", "-", None) for k in (ka, kb))}
        za, zb = load_npz(a), load_npz(b)
        if a in info and b in info and za is not None and zb is not None:
            sa, sb = za["s64_tail"].astype(np.float32), zb["s64_head"].astype(np.float32)
            r["diff"] = round(float(np.abs(sa[-1] - sb[0]).mean()), 2)
            r["motion"] = round(float(np.mean(info[a]["motion"][-6:] + info[b]["motion"][:6])), 2)
            if not r["same_src"]:
                r["pops"], r["shift"] = seam_people(info[a], info[b], za, zb)
                r["struct"] = struct_diff(za, zb)
        r["treat"], r["frames"], r["why"] = treat(r)
        okp = [p for p in r["pops"] if p["ok"]]
        r["sev"] = None if r["diff"] is None else round(max(r["diff"] * 0.5, r.get("struct") or 0) + sum({"먼 사람": 4, "중간": 6, "가까운 사람": 8}[p["size"]] for p in okp), 2)
        rows.append(r)
    rows.sort(key=lambda r: -(r["sev"] or -1))

    def calm(c, p):     # 카메라가 빨리 돌 때(프레임 차 > 5)는 사람 찾기 · 자리 맞추기가 자주 틀림
        m = c["motion"]; f = p["frame"]
        return max(m[max(0, f - 4):f + 3] or [0]) <= POP_MAX_MOTION
    def inside(p): b = p["box"]; return b[0] >= 0.05 and b[2] <= 0.95      # 화면 옆 끝에서 카메라가 돌며 드러난 사람
    pops_all = []
    for c in info.values():
        for p in c.get("pops", []):
            if p["step_ratio"] < 1.8: continue
            v = VERIFIED.get((p["cut"], p["frame"]))
            if v: p["judge"] = v[0]; p["judge_why"] = v[1]
            elif p.get("persist") is None or p["persist"] < PERSIST_MIN: p["judge"] = "아님(자동)"; p["judge_why"] = "그 사람 조각이 몇 프레임 떨어진 화면에도 있음 (사람 찾기가 놓친 것)"
            elif not inside(p): p["judge"] = "아님(자동)"; p["judge_why"] = "화면 옆 끝 — 카메라가 돌며 드러남"
            elif not calm(c, p): p["judge"] = "미확인"; p["judge_why"] = "카메라가 빨리 움직이는 구간 — 그림으로 확인 필요"
            else: p["judge"] = "미확인"; p["judge_why"] = "그림으로 확인 필요"
            pops_all.append(p)
    rank = {"뿅 맞음": 0, "미확인": 1, "아님": 2, "아님(자동)": 3}
    pops_all.sort(key=lambda p: (rank.get(p["judge"], 9), -p["score"]))
    for p in pops_all:
        if p["judge"] == "뿅 맞음":
            p["fix"] = "그 자리만 녹여 넘김: popfix.json → Tools/finish_popfix.py → play_xfade/" + (" (가까우면 새 영상 검토)" if p["size"] == "가까운 사람" else "")
        elif p["judge"].startswith("아님"): p["fix"] = "없음"
        else: p["fix"] = "확인 뒤 맞으면 popfix.json에 넣기"

    json.dump(rows, open(os.path.join(OUT, "seams.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    json.dump(pops_all, open(os.path.join(OUT, "pops.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    keys = ["a", "b", "fam", "treat", "frames", "diff", "struct", "sev", "motion", "pose_m", "pose_deg", "same_src", "kind_a", "kind_b", "provisional", "n_paths", "why", "where"]
    with open(os.path.join(OUT, "seams.csv"), "w", newline="", encoding="utf-8-sig") as f:
        w = csv.DictWriter(f, keys + ["pops"], extrasaction="ignore"); w.writeheader()
        for r in rows: w.writerow(dict(r, pops="; ".join(f"{p['size']} {p['ev']} {p['ratio']}" for p in r["pops"] if p["ok"])))
    blink = sorted(f"{r['a']}>{r['b']}" for r in rows if r["treat"] == "눈 깜빡임")
    json.dump({"blink_seams": blink,
               "how": "build_flow.py build() 끝에서 flow['blink_seams'] = json.load(open(이 파일))['blink_seams'] 로 넣는다. "
                      "Unity LowerScreenCutFx.ReadBlinkSeams가 flow.json 뿌리의 blink_seams를 읽어, blinkEnabled가 켜져 있을 때 이 쌍에서만 눈을 감았다 뜬다.",
               "made": time.strftime("%Y-%m-%d %H:%M")}, open(os.path.join(OUT, "blink_seams.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    xf = {f"{r['a']}>{r['b']}": r["frames"] for r in sorted(rows, key=lambda r: (r["a"], r["b"])) if r["treat"] == "겹쳐 넘김"}
    json.dump({"default": UNITY_DEFAULT_XF, "crossfade_seams": xf,
               "how": "Unity LowerScreen.crossFrames(기본 5)는 모든 컷 바뀜에 같은 값. 쌍마다 다르게 하려면 flow.json에 crossfade_seams를 넣고 "
                      "LowerScreen이 KeepScreen 때 (앞 컷>이번 컷) 키로 N을 찾아 그 컷의 걷어 내기 속도에 쓴다 (없으면 crossFrames). Range(0,12) 안의 값만 씀.",
               "made": time.strftime("%Y-%m-%d %H:%M")}, open(os.path.join(OUT, "crossfade_seams.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    write_md(rows, pops_all, OUT)

    measured = [r for r in rows if r["treat"] in ("겹쳐 넘김", "눈 깜빡임", "새 영상 필요")]
    rows_by_sev = sorted(measured, key=lambda r: -(r["sev"] or 0)); measured = rows_by_sev
    for fam in ("마트", "캠핑", "엔딩"):
        worst = [r for r in measured if r["fam"] == fam][:20]
        if worst: contact(fam, worst, os.path.join(OUT, f"contact_{fam}.png"))
    if "--no-preview" not in sys.argv:
        top = [r for r in measured if r["treat"] in ("겹쳐 넘김", "눈 깜빡임") and not r["provisional"]]
        seen = set(); pick = []
        for r in top:            # 같은 앞 컷이 여러 번 나오지 않게, 겹쳐 넘김 · 깜빡임이 섞이게
            if r["a"] in seen or r["b"] in seen: continue
            if len(pick) == 2 and all(x["treat"] == r["treat"] for x in pick) and any(x["treat"] != r["treat"] for x in top): continue
            pick.append(r); seen |= {r["a"], r["b"]}
            if len(pick) == 3: break
        top = pick
        preview(top, os.path.join(OUT, "preview_worst3.mp4"))
    tc = {}
    for r in rows: tc[r["treat"]] = tc.get(r["treat"], 0) + 1
    print("쌍", len(rows), tc, "영상 안 후보", len(pops_all), "뿅 맞음", sum(p["judge"] == "뿅 맞음" for p in pops_all), "미확인", sum(p["judge"] == "미확인" for p in pops_all))


if __name__ == "__main__":
    main()
