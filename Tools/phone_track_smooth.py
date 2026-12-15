"""12/15 폰 화면 자리 표 다듬기 (사용자: "폰 화면이 길어졌다 짧아졌다 하고 떨린다").

build_flow.py가 flow.json의 phone_track을 만들 때 마지막에 stabilize()를 부름. 원본 표(phone_track_video.json,
mart_phone_track.json)는 그대로 두고, 여기서만 고침:
  1) 구간 나누기: 표본 사이가 0.05(컷 비율) 넘게 벌어지면 Unity가 폰을 숨기는 곳 → 구간마다 따로 다룸
  2) 튀는 값 빼기: 앞뒤 3개 중앙값에서 크게 벗어난 표본(선반 · 반사 띠를 잘못 잡은 것)은 중앙값으로
  3) 세로/가로 비율은 컷마다 하나로 고정 (진짜 폰은 길이가 안 변함). 위쪽 끝은 그대로 두고 높이만 폭 × 비율로
  4) 앞뒤로 같이 보는 부드럽게 하기(가우스 가중 국소 직선 맞춤 = 늦음 없음, 시작 · 끝에서도 치우치지 않음)
     자리 0.07초 · 기울기 0.12초 · 크기 0.3초 (크기는 폰이 가까워지고 멀어질 때만 천천히 변함)
CLI: python Tools/phone_track_smooth.py [컷 ...] --out DIR  → 컷마다 고치기 전(빨강) · 뒤(초록) 상자를 영상에 그린 mp4 · 시트 · 곡선
"""
import json, math, os, subprocess, sys

import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GAP = 0.05
SIG_POS, SIG_ROT, SIG_SIZE = 0.07, 0.12, 0.30      # 초
HAMPEL_K = 3
FLOOR = {1: 0.012, 2: 0.012, 3: 0.006, 5: 2.0}     # 이보다 작은 벗어남은 튄 값으로 보지 않음 (진짜 움직임 보존)
# 컷마다 손으로 고친 것 (12/15 시트로 확인): 잘못 잡은 구간 빼기 · 위 끝이 번갈아 튈 때 아래쪽 값 고르기
DROP = {"K0g-1": [(0.0, 0.5)]}                     # K0g-1 앞쪽 = 왼쪽 선반 그림자를 폰으로 잡음 (폰은 0.68부터)
TOP_LOW = {"M4-0p", "M4-0gp"}                       # 위 반사 띠 탓에 위 끝이 한 장 걸러 선반까지 올라감 → 앞뒤 중 낮은 값이 진짜


def runs_of(rows):
    out, cur = [], []
    for r in rows:
        if cur and r[0] - cur[-1][0] >= GAP: out.append(cur); cur = []
        cur.append(list(r))
    if cur: out.append(cur)
    return out


def hampel(a, floor):
    a = a.copy(); n = len(a)
    if n < 5: return a
    src = a.copy()
    for i in range(n):
        lo, hi = max(0, i - HAMPEL_K), min(n, i + HAMPEL_K + 1)
        win = np.delete(src[lo:hi], i - lo)      # 자기 자신은 빼고 (둘 중 하나 튀는 경우도 잡게)
        med = np.median(win); mad = 1.4826 * np.median(np.abs(win - med))
        if abs(src[i] - med) > max(3 * mad, floor): a[i] = med
    return a


def loclin(t, v, sig):
    """가우스 가중 국소 직선 맞춤 (앞뒤 대칭이라 늦음 없음)."""
    if len(t) < 3 or sig <= 0: return v.copy()
    out = np.empty_like(v)
    for i, ti in enumerate(t):
        w = np.exp(-0.5 * ((t - ti) / sig) ** 2)
        sw = w.sum(); mt = (w * t).sum() / sw; mv = (w * v).sum() / sw
        var = (w * (t - mt) ** 2).sum()
        b = (w * (t - mt) * (v - mv)).sum() / var if var > 1e-12 else 0.0
        out[i] = mv + b * (ti - mt)
    return out


def stabilize(rows, seconds, aspect=None, cut=None):
    """rows = [[t, cx, cy, w, h, rot], ...] (컷 비율 t, 영상 비율). seconds = 컷 길이. aspect = h/w (없으면 중앙값)."""
    if cut in DROP: rows = [r for r in rows if not any(a <= r[0] < b for a, b in DROP[cut])]
    if not rows or len(rows) < 2: return rows
    arr = np.array(rows, float)
    if aspect is None:
        aspect = float(np.median(arr[:, 4] / np.maximum(1e-6, arr[:, 3])))
    out = []
    for run in runs_of(rows):
        a = np.array(run, float)
        t = a[:, 0] * seconds
        top = a[:, 2] + a[:, 4] / 2                       # 위쪽 끝 (기울기는 몇 도라 무시)
        if cut in TOP_LOW: top = np.array([top[max(0, i - 1):i + 2].min() for i in range(len(top))])
        cx = hampel(a[:, 1], FLOOR[1]); tp = hampel(top, FLOOR[2])
        w = hampel(a[:, 3], FLOOR[3]); rot = hampel(a[:, 5], FLOOR[5])
        cx = loclin(t, cx, SIG_POS); tp = loclin(t, tp, SIG_POS)
        w = loclin(t, w, SIG_SIZE); rot = loclin(t, rot, SIG_ROT)
        h = w * aspect
        for i in range(len(a)):
            out.append([round(a[i, 0], 4), round(cx[i], 4), round(tp[i] - h[i] / 2, 4), round(w[i], 4), round(h[i], 4), round(rot[i], 2)])
    return out


# ---------------- 미리보기 ----------------
def catmull(rows, t):
    """Unity PlacePhone과 같은 읽기: 구간 안에서 Catmull-Rom, 벌어진 곳은 None."""
    a = None
    for i, r in enumerate(rows):
        if r[0] <= t: a = i
        else: break
    if a is None: return None
    if a == len(rows) - 1: return rows[a][1:] if t - rows[a][0] < 0.03 else None
    p1, p2 = rows[a], rows[a + 1]
    if p2[0] - p1[0] >= GAP: return None
    p0 = rows[a - 1] if a > 0 and p1[0] - rows[a - 1][0] < GAP else p1
    p3 = rows[a + 2] if a + 2 < len(rows) and rows[a + 2][0] - p2[0] < GAP else p2
    k = (t - p1[0]) / (p2[0] - p1[0])
    k2, k3 = k * k, k * k * k
    return [0.5 * (2 * p1[i] + (-p0[i] + p2[i]) * k + (2 * p0[i] - 5 * p1[i] + 4 * p2[i] - p3[i]) * k2 + (-p0[i] + 3 * p1[i] - 3 * p2[i] + p3[i]) * k3) for i in range(1, 6)]


def linear(rows, t):
    a = b = None
    for r in rows:
        if r[0] <= t: a = r
        else: b = r; break
    if a is None: return None
    if b is None: return a[1:] if t - a[0] < 0.03 else None
    if b[0] - a[0] >= GAP: return None
    k = (t - a[0]) / (b[0] - a[0])
    return [a[i] + (b[i] - a[i]) * k for i in range(1, 6)]


def quad(r, W, H):
    cx, cy, w, h, rot = r
    c = (cx * W, (1 - cy) * H); a = math.radians(rot)
    ux, uy = -math.sin(a), -math.cos(a); vx, vy = math.cos(a), -math.sin(a)
    hw, hh = w * W / 2, h * H / 2
    return [(c[0] + ux * hh * s1 + vx * hw * s2, c[1] + uy * hh * s1 + vy * hw * s2) for s1, s2 in ((1, -1), (1, 1), (-1, 1), (-1, -1))]


def probe(path):
    o = subprocess.run(["ffprobe", "-v", "error", "-select_streams", "v:0", "-count_packets", "-show_entries",
                        "stream=width,height,nb_read_packets,r_frame_rate", "-of", "json", path], capture_output=True, text=True)
    s = json.loads(o.stdout)["streams"][0]; n, d = s["r_frame_rate"].split("/")
    return int(s["width"]), int(s["height"]), int(s["nb_read_packets"]), float(n) / float(d)


def preview(cut, path, raw, fixed, out_dir, W=640, H=360):
    from PIL import Image, ImageDraw
    _, _, N, fps = probe(path)
    rd = subprocess.Popen(["ffmpeg", "-v", "error", "-i", path, "-vf", f"scale={W}:{H}", "-f", "rawvideo", "-pix_fmt", "rgb24", "-"], stdout=subprocess.PIPE)
    mp4 = os.path.join(out_dir, f"{cut}_track.mp4")
    wr = subprocess.Popen(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", str(fps), "-i", "-",
                           "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "20", mp4], stdin=subprocess.PIPE)
    t0 = min(r[0] for r in raw); t1 = max(r[0] for r in raw)
    want = set(int(round((t0 + (t1 - t0) * k / 7) * N)) for k in range(8))
    tiles = []
    for i in range(N):
        buf = rd.stdout.read(W * H * 3)
        if len(buf) < W * H * 3: break
        im = Image.frombytes("RGB", (W, H), buf); d = ImageDraw.Draw(im)
        t = i / N
        q = linear(raw, t); v = catmull(fixed, t)
        if q: d.polygon(quad(q, W, H), outline=(255, 50, 50), width=1)
        if v: d.polygon(quad(v, W, H), outline=(60, 255, 90), width=2)
        d.text((6, 4), f"{cut} f{i} t={t:.3f}  red=before green=after", fill=(255, 255, 255))
        wr.stdin.write(im.tobytes())
        if i in want: tiles.append(im)
    wr.stdin.close(); wr.wait(); rd.stdout.close(); rd.wait()
    if tiles:
        sheet = Image.new("RGB", (W * 2, H * ((len(tiles) + 1) // 2)))
        for k, tl in enumerate(tiles): sheet.paste(tl, ((k % 2) * W, (k // 2) * H))
        sheet.save(os.path.join(out_dir, f"{cut}_sheet.png"))
    # 곡선: 위에서부터 cx, cy, w, h/w, rot (빨강 = 전, 초록 = 뒤)
    cw, ch = 900, 520; img = Image.new("RGB", (cw, ch), (18, 18, 18)); d = ImageDraw.Draw(img)
    series = [("cx", lambda r: r[1]), ("cy", lambda r: r[2]), ("w", lambda r: r[3]), ("h/w", lambda r: r[4] / max(1e-6, r[3])), ("rot", lambda r: r[5])]
    for si, (nm, f) in enumerate(series):
        y0 = si * ch / 5 + 4; hh = ch / 5 - 10
        vals = [f(r) for r in raw] + [f(r) for r in fixed]; lo, hi = min(vals), max(vals)
        if hi - lo < 1e-6: hi = lo + 1e-3
        d.text((4, y0), f"{nm} {lo:.3f}..{hi:.3f}", fill=(200, 200, 200))
        for rows, col in ((raw, (255, 60, 60)), (fixed, (60, 255, 90))):
            pts = [(60 + (r[0] - t0) / max(1e-6, t1 - t0) * (cw - 70), y0 + hh - (f(r) - lo) / (hi - lo) * hh) for r in rows]
            for p, q2 in zip(pts, pts[1:]):
                if q2[0] - p[0] < GAP / max(1e-6, t1 - t0) * (cw - 70): d.line([p, q2], fill=col, width=1)
    img.save(os.path.join(out_dir, f"{cut}_curves.png"))
    return mp4


def report(raw, fixed):
    def jit(rows, i):
        d = [rows[k + 1][i] - 2 * rows[k][i] + rows[k - 1][i] for k in range(1, len(rows) - 1)]
        return float(np.std(d)) if d else 0.0
    asp = lambda rows: [r[4] / max(1e-6, r[3]) for r in rows]
    return {"asp_sd": (round(float(np.std(asp(raw))), 3), round(float(np.std(asp(fixed))), 3)),
            "jit_cy": (round(jit(raw, 2), 4), round(jit(fixed, 2), 4)), "jit_w": (round(jit(raw, 3), 4), round(jit(fixed, 3), 4)),
            "jit_rot": (round(jit(raw, 5), 2), round(jit(fixed, 5), 2))}


if __name__ == "__main__":
    import argparse
    ap = argparse.ArgumentParser(); ap.add_argument("cuts", nargs="*"); ap.add_argument("--out", required=True)
    ap.add_argument("--raw", default=None, help="고치기 전 phone_track이 든 flow.json (기본: 지금 flow.json의 phone_track_raw 또는 phone_track)")
    ap.add_argument("--no-video", action="store_true")
    a = ap.parse_args(); os.makedirs(a.out, exist_ok=True)
    flow = json.load(open(a.raw or os.path.join(ROOT, "Assets", "_Project", "Data", "flow.json"), encoding="utf-8"))
    pt = flow.get("phone_track_raw") or flow["phone_track"]; fx = flow["phone_track"]
    for c in a.cuts or list(pt):
        raw = pt.get(c)
        if not raw or len(raw) < 2: continue
        path = os.path.join(ROOT, "Art", "Video", "play", c + ".mp4")
        if not os.path.exists(path): print("영상 없음", c); continue
        fixed = fx[c] if fx is not pt else stabilize(raw, probe(path)[2] / probe(path)[3], cut=c)
        print(c, report(raw, fixed), flush=True)
        if not a.no_video: preview(c, path, raw, fixed, a.out)
