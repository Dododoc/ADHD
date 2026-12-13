"""생성 영상에서 손에 든 폰의 검은 네모를 프레임마다 찾아 폰 위치 표를 만든다 (12/14).

왜: Unity 아래 화면은 영상 속 폰(늘 꺼진 검은 화면) 위에 통화 화면 같은 UI를 덮는다. 지금 쓰는 위치 표
(flow.json의 phone_track)는 Blender 렌더에서 잰 값(Tools/blender_phone_track.py)인데, 생성 영상의 폰은
렌더와 몇 픽셀씩 다르다. 영상이 바뀔 때마다 이 도구를 다시 돌려 영상 자체에서 잰다.

  python Tools/phone_track_from_video.py Art/Video/play/K0a-1.mp4 Art/Video/play/K0b-1.mp4
  (옵션) --out DIR       결과 폴더 (기본 Art/Video/A_1211/check/phone_track_video)
         --step N        N프레임마다 잼 (기본 2 = 24fps에서 12표본/초, 렌더 표와 같음)
         --aspect A      폰 아래쪽이 화면 밖으로 잘렸을 때 쓸 높이/폭 비(픽셀). 기본: flow.json 렌더 표의
                         그 컷 값 (없으면 2.2)
         --no-compare    flow.json phone_track과 비교 · 그림을 만들지 않음

결과 (모두 --out 아래):
  phone_track_video.json  {컷: [[t, cx, cy, w, h, rot], ...]} — flow.json phone_track과 같은 형식
                          t = 컷 안 위치 0~1 (프레임 번호 / 프레임 수 = Unity의 video.time / video.length)
                          cx · cy = 화면 가운데 (영상 0~1, 왼쪽 아래 (0,0)), w · h = 영상 폭 · 높이 비율,
                          rot = 세로축이 위쪽에서 돈 각도 (도, 반시계 +). 폰이 안 보이는 프레임은 뺌
  phone_track_video_meta.json  컷마다 원본 영상 크기 · 수정 시각 · 아래가 잘린 비율 · 쓴 aspect 등
  compare.json            렌더 표와의 차이 (화면 비율 기준 평균 · 최대)
  <컷>_overlay.png        고른 프레임에 렌더 표(빨강)와 영상에서 잰 값(초록)을 겹친 그림
  <컷>_curves.png         시간에 따른 가운데 x · 위쪽 끝 · 폭 · 각도 비교 그래프

찾는 방법:
  1) 어둡고(가장 밝은 채널 < 80) 색이 거의 없는(채널 차 < 32) 픽셀 → 연결된 덩어리
  2) 아래쪽(화면 높이 45% 아래까지 걸친 것)에서 세로로 길고 꽉 찬 덩어리 중 앞 프레임 위치에 가까운 것.
     화면의 반사 띠(밝은 가로 띠)로 위아래가 갈라지면 x 범위가 겹치는 덩어리를 붙임
  3) 손가락이 가장자리를 가림: 줄마다 왼쪽 · 오른쪽 끝을 모아 직선으로 맞추되, 안쪽으로 들어온 점
     (손가락에 가린 줄)은 빼고 다시 맞춤(바깥 끝만 믿음). 두 직선의 가운데 = 세로축, 사이 = 폭
  4) 위쪽 끝: 폭 가운데 40% 열의 맨 위 픽셀 중앙값 (둥근 모서리를 피함)
  5) 아래쪽이 화면 밖이면 높이 = 폭 × aspect, 안이면 잰 값. 맨 위 끝은 늘 실제로 잰 값이라 비교에서 따로 봄
  * 잰 값이 검은 화면 + 검은 테두리 전체라 렌더 표(화면 메시만)보다 조금 클 수 있다
"""
import argparse, json, math, os, subprocess, sys, time
import numpy as np
from scipy import ndimage
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DEF_OUT = os.path.join(ROOT, "Art", "Video", "A_1211", "check", "phone_track_video")
FLOW = os.path.join(ROOT, "Assets", "_Project", "Data", "flow.json")

DARK_MAX = 80        # 가장 밝은 채널이 이보다 작으면 어두움
GRAY_SPREAD = 32     # 채널 차가 이보다 작으면 색 없음
MIN_W, MIN_H = 36, 20   # 이보다 작게 보이면 폰으로 안 침 (픽셀, 1280x720 기준으로 늘리고 줄임)
MIN_W_FRAC = 0.07       # 폭이 영상 폭의 7%보다 좁으면 폰이 아님 (손에 든 폰은 약 10~14%)
MAX_ROT = 30            # 이보다 더 기울면 폰이 아님
NEW_ROT = 10            # 놓쳤다가 새로 잡을 때는 이보다 덜 기운 것만 (12/14 K0b-1: 오른쪽 아래 선반 그림자가 18도로 잡힘)
MIN_RUN = 6             # 이어진 표본이 이보다 적은 구간(약 0.5초 미만)은 버림
GLOSS_GAP = 70          # 위 끝을 찾을 때 반사 띠 너머로 더 올라가 볼 줄 수 (720 기준, K0a-1의 반사 띠는 약 45줄)
OPEN = 7                # 이 굵기(픽셀)보다 가는 어두운 선은 지움 (12/14 K0b-1: 카트 철사가 폰 옆에 붙어 폭이 넓게 잡힘)


def probe(path):
    out = subprocess.run(["ffprobe", "-v", "error", "-select_streams", "v:0", "-count_packets",
                          "-show_entries", "stream=width,height,nb_read_packets,r_frame_rate", "-of", "json", path],
                         capture_output=True, check=True, text=True).stdout
    s = json.loads(out)["streams"][0]
    num, den = s["r_frame_rate"].split("/")
    return int(s["width"]), int(s["height"]), int(s["nb_read_packets"]), float(num) / float(den)


def read_frames(path, W, H):
    p = subprocess.Popen(["ffmpeg", "-v", "quiet", "-i", path, "-f", "rawvideo", "-pix_fmt", "rgb24", "-"],
                         stdout=subprocess.PIPE, stderr=subprocess.DEVNULL)
    n = W * H * 3
    i = 0
    while True:
        buf = p.stdout.read(n)
        if len(buf) < n: break
        try:
            yield i, np.frombuffer(buf, np.uint8).reshape(H, W, 3)
        except GeneratorExit:
            p.kill(); p.wait(); return
        i += 1
    p.wait()


def fit_edge(ys, xs, inward):
    """줄마다의 가장자리 x를 x = a + b*y 로 맞춤. inward = 안쪽 방향(+1: 왼쪽 끝, -1: 오른쪽 끝).
    손가락에 가린 줄은 끝이 안쪽으로 들어와 있으므로 그 점들을 빼고 다시 맞춘다."""
    keep = np.ones(len(ys), bool)
    a = b = None
    for _ in range(4):
        if keep.sum() < 6: break
        b, a = np.polyfit(ys[keep], xs[keep], 1)
        r = (xs - (a + b * ys)) * inward          # + = 안쪽으로 들어옴
        tol = max(1.5, np.percentile(np.abs(r[keep]), 60) * 2)
        new = r < tol
        if (new == keep).all(): break
        keep = new
    if a is None:
        return None
    return a, b, keep.mean()


def detect(img, prev, scale):
    H, W, _ = img.shape
    f = img.astype(np.int16)
    mx, mn = f.max(2), f.min(2)
    dark = mask = (mx < DARK_MAX) & ((mx - mn) < GRAY_SPREAD)
    mask = ndimage.binary_opening(mask, np.ones((OPEN, OPEN), bool))  # 카트 철사 · 손잡이 그림자 같은 가는 선이 폰에 붙지 않게 지움
    lab, n = ndimage.label(mask)
    if n == 0: return None
    objs = ndimage.find_objects(lab)
    areas = ndimage.sum(mask, lab, range(1, n + 1))
    cands = []
    for k, sl in enumerate(objs):
        y0, y1, x0, x1 = sl[0].start, sl[0].stop, sl[1].start, sl[1].stop
        bw, bh = x1 - x0, y1 - y0
        if bw < max(MIN_W * scale, W * MIN_W_FRAC) or bh < MIN_H * scale or bw > W * 0.4: continue
        if y1 < H * 0.55: continue                                   # 아래쪽에 걸친 것만 (손에 든 폰)
        if x0 <= 1 or x1 >= W - 1: continue                          # 화면 옆 끝에 붙은 것은 폰이 아님 (선반 그림자 등)
        if prev is None and y1 < H - 2 and bh < bw * 1.6: continue   # 새로 찾을 때: 아래에서 올라오는 중이거나 세로로 긴 네모만
        fill = areas[k] / (bw * bh)
        if fill < 0.55: continue
        cands.append((k + 1, y0, y1, x0, x1, fill))
    if not cands: return None

    def score(c):
        _, y0, y1, x0, x1, fill = c
        cx = (x0 + x1) / 2
        s = fill * 2 + (1 if y1 >= H - 2 else 0) + min(1.0, (y1 - y0) / (x1 - x0) / 2)
        if prev is not None:
            s -= abs(cx - prev[0]) / (W * 0.05) + abs(x1 - x0 - prev[1]) / max(8, prev[1] * 0.25)
        else:
            s -= abs(cx - W / 2) / (W * 0.5)
        return s
    best = max(cands, key=score)
    # 반사 띠로 갈라진 위 · 아래 조각 붙이기: x 범위가 많이 겹치고 세로로 가까운 것
    ids = {best[0]}
    bx0, bx1 = best[3], best[4]
    for c in cands:
        if c[0] in ids: continue
        ov = min(bx1, c[4]) - max(bx0, c[3])
        if ov > 0.7 * min(bx1 - bx0, c[4] - c[3]) and abs((c[4] - c[3]) - (bx1 - bx0)) < 0.25 * (bx1 - bx0):
            ids.add(c[0])
    # 반사 띠 자체는 덩어리에 안 들어 있음(밝음) — 붙인 조각들 사이 줄은 그냥 비어 있음
    comp = np.isin(lab, list(ids))
    rows = np.where(comp.any(1))[0]
    left = np.array([np.argmax(comp[y]) for y in rows], float)
    right = np.array([W - 1 - np.argmax(comp[y, ::-1]) for y in rows], float)
    widths = right - left + 1
    wmax = np.percentile(widths, 90)
    ok = widths > wmax * 0.35          # 맨 끝 둥근 모서리 · 조각 사이 같은 아주 짧은 줄은 뺌
    ys = rows[ok].astype(float)
    if len(ys) < 8: return None
    L = fit_edge(ys, left[ok], +1)
    R = fit_edge(ys, right[ok], -1)
    if L is None or R is None: return None
    (la, lb, lk), (ra, rb, rk) = L, R
    slope = (lb + rb) / 2                  # dx/dy (y 아래로)
    ymid = ys.mean()
    width_h = (ra + rb * ymid) - (la + lb * ymid) + 1          # 가로로 잰 폭
    cosr = 1 / math.sqrt(1 + slope * slope)
    width = width_h * cosr                  # 세로축에 수직인 폭
    if width < MIN_W * scale or abs(math.degrees(math.atan(slope))) > MAX_ROT: return None
    if prev is None and abs(math.degrees(math.atan(slope))) > NEW_ROT: return None   # 새로 잡을 때는 거의 서 있는 네모만
    # 위쪽 끝: 폭 가운데 40% 열의 맨 위 픽셀
    def cxy(y): return ((la + lb * y) + (ra + rb * y)) / 2
    y_guess = rows.min()
    xc_top = cxy(y_guess)
    cols = np.arange(int(round(xc_top - width_h * 0.2)), int(round(xc_top + width_h * 0.2)) + 1)
    cols = cols[(cols >= 0) & (cols < W)]
    tops = [np.argmax(comp[:, c]) for c in cols if comp[:, c].any()]
    if not tops: return None
    top_y = float(np.median(tops))     # 가운데를 중심으로 양쪽이 같은 수의 열이라 기울어도 중앙값 = 가운데 열의 위 끝
    # 반사 띠가 폰 위쪽에 걸리면 그 위의 얇은 검은 줄이 가는 선 지우기에 같이 지워져 위 끝이 낮게 잡힘 (12/14 K0a-1 t≈0.87).
    # 지우기 전 어두운 픽셀로 위로 GLOSS_GAP 줄까지 더 보며, 가운데 열의 80% 넘게 어두운 줄이 있으면 거기까지 올림
    gap = int(GLOSS_GAP * scale)
    y = int(top_y) - 1
    best = int(top_y)
    while y >= max(0, int(top_y) - gap):
        if dark[y, cols].mean() > 0.8: best = y
        y -= 1
    if best < top_y and (best == 0 or dark[max(0, best - 3):best, cols].mean() < 0.5):
        top_y = float(best)
    # 아래가 화면 밖인지: 폰 가운데 열들의 맨 아래 3% 줄이 (가는 선을 지우기 전의) 어두운 픽셀로 반 넘게 차 있으면 잘린 것으로 봄.
    # 화면 아래쪽 반사 띠로 아래 조각이 떨어져 나가도 맞게 (12/14 K0a-1 f528~556)
    xb = int(round(cxy(H - 1)))
    band = dark[int(H * 0.97):, max(0, xb - int(width_h * 0.3)):min(W, xb + int(width_h * 0.3) + 1)]
    clipped = bool(comp[int(H * 0.97):].any() or (band.size and band.mean() > 0.5))
    bot_y = None
    if not clipped:
        bcols = [comp[:, c] for c in cols]
        bots = [H - 1 - np.argmax(b[::-1]) for b in bcols if b.any()]
        bot_y = float(np.median(bots)) if bots else None
    return dict(top=top_y, top_x=cxy(top_y), slope=slope, width=width, width_h=width_h, clipped=clipped,
                bottom=bot_y, keepL=lk, keepR=rk, rows=len(rows))


def to_row(d, W, H, aspect):
    """잰 값 → [cx, cy, w, h, rot] (영상 비율, 왼쪽 아래 0,0)."""
    slope = d["slope"]
    ux, uy = slope, 1.0                       # 아래로 향하는 세로축 (픽셀, y 아래 +)
    nrm = math.hypot(ux, uy); ux, uy = ux / nrm, uy / nrm
    wpx = d["width"]
    if d["clipped"] or d["bottom"] is None:
        hpx = wpx * aspect
    else:
        hpx = (d["bottom"] - d["top"]) / uy
    cx_px = d["top_x"] + ux * hpx / 2
    cy_px = d["top"] + uy * hpx / 2
    rot = math.degrees(math.atan2(slope, 1.0))   # 위쪽 끝이 왼쪽으로 가면(dx/dy>0) 반시계 +
    # 영상 비율: 폭은 세로축에 수직인 길이를 가로 픽셀로, 높이는 세로 픽셀로 (렌더 표와 같은 정의, rot가 작을 때)
    return [cx_px / W, 1 - cy_px / H, wpx / W, hpx / H, rot]


def smooth(rows, k=2):
    """앞뒤 k개 중앙값으로 튀는 값만 누름 (t는 그대로)."""
    if len(rows) < 2 * k + 1: return rows
    arr = np.array(rows)
    out = arr.copy()
    for i in range(len(arr)):
        a, b = max(0, i - k), min(len(arr), i + k + 1)
        # 표본이 끊긴 곳 너머까지 섞지 않음
        seg = arr[a:b]
        seg = seg[np.abs(seg[:, 0] - arr[i, 0]) < 0.04]
        out[i, 1:] = np.median(seg[:, 1:], 0)
    return out.tolist()


def track(path, step, aspect, log):
    W, H, N, fps = probe(path)
    scale = H / 720
    rows, info = [], dict(clipped=0, found=0, tried=0)
    prev = None
    for i, img in read_frames(path, W, H):
        if i % step: continue
        info["tried"] += 1
        d = detect(img, prev, scale)
        if d is None:
            prev = None
            continue
        info["found"] += 1
        info["clipped"] += d["clipped"]
        prev = (d["top_x"], d["width_h"])
        r = to_row(d, W, H, aspect)
        rows.append([round(i / N, 4)] + r)
    rows = smooth(rows)
    rows = [[round(r[0], 4), round(r[1], 4), round(r[2], 4), round(r[3], 4), round(r[4], 4), round(r[5], 2)] for r in rows]
    # 짧게 튄 구간은 버림: 표본 사이가 0.05 넘게 벌어지면(Unity가 폰을 숨기는 기준) 구간을 나누고 MIN_RUN개 미만인 구간을 뺌
    runs, cur = [], []
    for r in rows:
        if cur and r[0] - cur[-1][0] >= 0.05: runs.append(cur); cur = []
        cur.append(r)
    if cur: runs.append(cur)
    clean = [r for run in runs if len(run) >= MIN_RUN for r in run]
    meta = dict(source=os.path.relpath(path, ROOT).replace("\\", "/"), width=W, height=H, frames=N, fps=fps,
                mtime=time.strftime("%Y-%m-%d %H:%M", time.localtime(os.path.getmtime(path))),
                step=step, aspect=round(aspect, 3), samples=len(clean), tried=info["tried"],
                clipped_bottom=round(info["clipped"] / max(1, info["found"]), 3),
                first_t=clean[0][0] if clean else None, last_t=clean[-1][0] if clean else None)
    log(f"  {meta['source']}: {W}x{H} {N}f, 폰 표본 {len(clean)}/{info['tried']}, 아래 잘림 {meta['clipped_bottom']:.0%}, "
        f"t {meta['first_t']} ~ {meta['last_t']}")
    return clean, meta


# ---------- 비교 ----------
def interp(track_rows, t):
    """렌더 표를 t에서 읽음 (Unity PlacePhone과 같은 규칙: 표본 사이가 0.05 넘게 벌어지면 안 보임)."""
    a = b = None
    for r in track_rows:
        if r[0] <= t: a = r
        else: b = r; break
    if a is None: return None
    if b is None: return a[1:] if t - a[0] < 0.03 else None
    if b[0] - a[0] >= 0.05: return None
    k = (t - a[0]) / (b[0] - a[0])
    return [a[i] + (b[i] - a[i]) * k for i in range(1, 6)]


def top_edge(r):      # 세로축을 따라 위쪽 끝 가운데 (영상 비율)
    cx, cy, w, h, rot = r
    return cy + h / 2 * math.cos(math.radians(rot))


def compare(cut, vid, ren):
    keys = ["cx", "cy", "top", "w", "h", "rot"]
    errs = {k: [] for k in keys}
    pairs = []
    for r in vid:
        q = interp(ren, r[0])
        if q is None: continue
        v = r[1:]
        e = dict(cx=v[0] - q[0], cy=v[1] - q[1], top=top_edge(v) - top_edge(q), w=v[2] - q[2], h=v[3] - q[3], rot=v[4] - q[4])
        for k in keys: errs[k].append(e[k])
        pairs.append((r[0], e))
    out = dict(cut=cut, overlap_samples=len(pairs),
               video_t=[vid[0][0], vid[-1][0]] if vid else None, render_t=[ren[0][0], ren[-1][0]] if ren else None)
    for k in keys:
        a = np.abs(np.array(errs[k])) if errs[k] else np.array([np.nan])
        sgn = float(np.mean(errs[k])) if errs[k] else float("nan")
        out[k] = dict(mean_abs=round(float(np.mean(a)), 4), max_abs=round(float(np.max(a)), 4), mean_signed=round(sgn, 4))
    # 폰이 다 올라온 뒤(렌더 표의 위쪽 끝이 마지막 값과 3px(1080 기준) 안)만 따로: 통화 화면이 오래 보이는 구간
    if ren:
        final_top = top_edge(ren[-1][1:])
        settled = [e for (t, e) in pairs if (q := interp(ren, t)) is not None and abs(top_edge(q) - final_top) * 1080 < 3]
        out["settled"] = {"samples": len(settled)}
        for k in keys:
            vals = np.abs(np.array([e[k] for e in settled])) if settled else np.array([np.nan])
            mul = 1 if k == "rot" else (1920 if k in ("cx", "w") else 1080)
            out["settled"][k] = dict(mean_abs=round(float(np.mean(vals)), 4), max_abs=round(float(np.max(vals)), 4),
                                     mean_signed=round(float(np.mean([e[k] for e in settled])), 4) if settled else None,
                                     px_mean=round(float(np.mean(vals)) * mul, 1), px_max=round(float(np.max(vals)) * mul, 1))
    # 1920x1080 아래 화면 기준 픽셀로도
    out["px_1920x1080"] = {k: dict(mean=round(out[k]["mean_abs"] * (1920 if k in ("cx", "w") else 1080), 1),
                                   max=round(out[k]["max_abs"] * (1920 if k in ("cx", "w") else 1080), 1))
                           for k in ("cx", "cy", "top", "w", "h")}
    return out


# ---------- 그림 ----------
def font(sz):
    for f in ("C:/Windows/Fonts/malgun.ttf", "C:/Windows/Fonts/gulim.ttc"):
        if os.path.exists(f): return ImageFont.truetype(f, sz)
    return ImageFont.load_default()


def quad(r, W, H):
    cx, cy, w, h, rot = r
    c = (cx * W, (1 - cy) * H)
    a = math.radians(rot)
    ux, uy = -math.sin(a), -math.cos(a)        # 위쪽 (픽셀, y 아래 +): rot + = 반시계 = 위가 왼쪽
    vx, vy = math.cos(a), -math.sin(a)         # 오른쪽
    hw, hh = w * W / 2, h * H / 2
    return [(c[0] + ux * hh * s1 + vx * hw * s2, c[1] + uy * hh * s1 + vy * hw * s2)
            for s1, s2 in ((1, -1), (1, 1), (-1, 1), (-1, -1))]


def overlay(cut, path, vid, ren, out_png, n=8):
    W, H, N, _ = probe(path)
    ts = sorted(set([r[0] for r in vid] + [r[0] for r in ren]))
    if not ts: return
    t0, t1 = ts[0], ts[-1]
    picks = [t0 + (t1 - t0) * k / (n - 1) for k in range(n)]
    want = sorted(set(min(N - 1, int(round(t * N))) for t in picks))
    tiles = []
    f = font(22)
    for i, img in read_frames(path, W, H):
        if i not in want: continue
        im = Image.fromarray(img.copy()).convert("RGB")
        d = ImageDraw.Draw(im)
        t = i / N
        q = interp(ren, t)
        v = interp(vid, t)
        if q: d.polygon(quad(q, W, H), outline=(255, 40, 40), width=3)
        if v: d.polygon(quad(v, W, H), outline=(40, 255, 80), width=3)
        txt = f"{cut}  t={t:.3f}  f{i}"
        if q and v:
            txt += f"\nΔx {(v[0]-q[0])*1920:+.0f}px  Δ위끝 {(top_edge(v)-top_edge(q))*1080:+.0f}px  Δ폭 {(v[2]-q[2])*1920:+.0f}px (1920x1080)"
        elif v: txt += "\n렌더 표 없음 (영상에만 폰)"
        elif q: txt += "\n영상에서 폰 못 찾음 (렌더 표만)"
        d.rectangle([0, 0, W, 64], fill=(0, 0, 0))
        d.text((10, 4), txt, fill=(255, 255, 255), font=f)
        tiles.append(im.resize((W // 2, H // 2)))
        if len(tiles) == len(want): break
    cols = 2
    rows_n = (len(tiles) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * W // 2, rows_n * H // 2 + 40), (20, 20, 20))
    for k, tl in enumerate(tiles):
        sheet.paste(tl, ((k % cols) * W // 2, 40 + (k // cols) * H // 2))
    ImageDraw.Draw(sheet).text((10, 6), f"{cut}: 빨강 = flow.json phone_track (렌더)   초록 = 영상에서 잰 값", fill=(255, 255, 255), font=font(24))
    sheet.save(out_png)


def curves(cut, vid, ren, out_png):
    Wd, Hd, pad = 1400, 900, 70
    im = Image.new("RGB", (Wd, Hd), (250, 250, 250))
    d = ImageDraw.Draw(im)
    f = font(18)
    panels = [("가운데 x (×1920 px)", lambda r: r[1] * 1920), ("위쪽 끝 y (×1080 px, 아래 0)", lambda r: top_edge(r[1:]) * 1080),
              ("폭 (×1920 px)", lambda r: r[3] * 1920), ("각도 (도)", lambda r: r[5])]
    allt = [r[0] for r in vid + ren]
    if not allt: return
    tmin, tmax = min(allt), max(allt)
    if tmax - tmin < 1e-3: tmax = tmin + 0.01
    ph = (Hd - 60) // len(panels)
    for k, (name, fn) in enumerate(panels):
        y0 = 50 + k * ph
        vals = [fn(r) for r in vid + ren]
        lo, hi = min(vals), max(vals)
        if hi - lo < 1e-6: hi = lo + 1
        lo, hi = lo - (hi - lo) * 0.1, hi + (hi - lo) * 0.1
        d.rectangle([pad, y0, Wd - 20, y0 + ph - 30], outline=(180, 180, 180))
        d.text((pad + 6, y0 + 2), f"{name}   [{lo:.1f} ~ {hi:.1f}]", fill=(40, 40, 40), font=f)
        def P(t, v): return (pad + (t - tmin) / (tmax - tmin) * (Wd - 20 - pad), y0 + ph - 30 - (v - lo) / (hi - lo) * (ph - 30))
        for rows, col in ((ren, (220, 50, 50)), (vid, (30, 160, 60))):
            pts = [(r[0], fn(r)) for r in rows]
            for (ta, va), (tb, vb) in zip(pts, pts[1:]):
                if tb - ta < 0.05: d.line([P(ta, va), P(tb, vb)], fill=col, width=2)
    d.text((pad, 12), f"{cut}  t {tmin:.3f} ~ {tmax:.3f}   빨강 = 렌더 표(flow.json)   초록 = 영상에서 잰 값", fill=(0, 0, 0), font=font(22))
    im.save(out_png)


def main():
    global GLOSS_GAP
    ap = argparse.ArgumentParser()
    ap.add_argument("videos", nargs="+")
    ap.add_argument("--out", default=DEF_OUT)
    ap.add_argument("--step", type=int, default=2)
    ap.add_argument("--aspect", type=float, default=None)
    ap.add_argument("--no-compare", action="store_true")
    ap.add_argument("--gloss-gap", type=int, default=None, help="반사 띠가 두꺼운 영상용 (720 기준 줄 수, 기본 70). 12/14 M4-0p · M4-0gp는 140")
    a = ap.parse_args()
    if a.gloss_gap: GLOSS_GAP = a.gloss_gap
    os.makedirs(a.out, exist_ok=True)
    flow_pt = {}
    if os.path.exists(FLOW):
        flow_pt = json.load(open(FLOW, encoding="utf-8")).get("phone_track", {}) or {}
    res_p, meta_p = os.path.join(a.out, "phone_track_video.json"), os.path.join(a.out, "phone_track_video_meta.json")
    result = json.load(open(res_p, encoding="utf-8")) if os.path.exists(res_p) else {}
    metas = json.load(open(meta_p, encoding="utf-8")) if os.path.exists(meta_p) else {}
    comps = []
    for v in a.videos:
        cut = os.path.splitext(os.path.basename(v))[0]
        ren = flow_pt.get(cut) or []
        if a.aspect: asp = a.aspect
        elif ren:
            W, H, _, _ = probe(v)
            asp = float(np.median([r[4] * H / (r[3] * W) for r in ren]))
        else: asp = 2.2
        print(f"{cut}: aspect {asp:.3f}")
        rows, meta = track(v, a.step, asp, print)
        result[cut] = rows; metas[cut] = meta
        if a.no_compare or not ren: continue
        c = compare(cut, rows, ren); comps.append(c)
        overlay(cut, v, rows, ren, os.path.join(a.out, f"{cut}_overlay.png"))
        curves(cut, rows, ren, os.path.join(a.out, f"{cut}_curves.png"))
        p = c["px_1920x1080"]
        print(f"  렌더 표와 차이 (1920x1080 px, 평균/최대): x {p['cx']['mean']}/{p['cx']['max']}  위끝 {p['top']['mean']}/{p['top']['max']}  "
              f"폭 {p['w']['mean']}/{p['w']['max']}  cy {p['cy']['mean']}/{p['cy']['max']}  각도 {c['rot']['mean_abs']}/{c['rot']['max_abs']}도  (겹친 표본 {c['overlap_samples']})")
        st = c.get("settled", {})
        if st.get("samples"):
            print(f"  다 올라온 뒤만 ({st['samples']}표본, px 평균/최대, 부호 = 영상 - 렌더): x {st['cx']['px_mean']}/{st['cx']['px_max']} ({st['cx']['mean_signed']*1920:+.1f})  "
                  f"위끝 {st['top']['px_mean']}/{st['top']['px_max']} ({st['top']['mean_signed']*1080:+.1f})  폭 {st['w']['px_mean']}/{st['w']['px_max']} ({st['w']['mean_signed']*1920:+.1f})  "
                  f"각도 {st['rot']['px_mean']}/{st['rot']['px_max']}도")
        print(f"  폰이 보이는 t: 영상 {c['video_t']}  렌더 {c['render_t']}")
    json.dump(result, open(res_p, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    json.dump(metas, open(meta_p, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    if comps:
        cp = os.path.join(a.out, "compare.json")
        old = json.load(open(cp, encoding="utf-8")) if os.path.exists(cp) else {}
        for c in comps: old[c["cut"]] = c
        json.dump(old, open(cp, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("→", a.out)


if __name__ == "__main__":
    main()
