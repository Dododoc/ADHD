"""마트 벽시계 숫자를 15:02 → 15:39로 바꾼 컷 영상을 만든다 (12/14, 사용자 승인 · 마트 이야기 점검 3-5).

왜: 폰 · 사진에 빠졌다가 "어? 벌써 시간이…"가 뜨는 컷(폰을 내리며 고개를 드는 M3-2 · M3-2p · M4-2)과
바로 뒤 전화 컷(K0f-1 · K0g-1 · K0h-1) 앞부분에서 매장 벽시계가 허브 처음과 같은 15:02로 보였다.

방법: 컷마다 기준 프레임에서 빨간 숫자 덩어리(어두운 네모 안)를 찾아 '15:39' 판(같은 어두운 바탕 + 같은 빨강)을 만들고,
앞뒤 프레임은 기준 프레임의 시계 모양을 본으로 삼아 자리만 따라간다(정규 상관, 화면 위로 반쯤 나가도 겹친 부분으로 잼).
상관이 낮으면(시계가 화면 밖 · 가려짐) 그 프레임은 손대지 않는다.

  python Tools/fix_wall_clock.py [컷 ...]    → Art/Video/A_1211/clock_fix/<컷>.mp4 + check 그림
  재생 폴더에는 Art/Video/play_sources.json의 cuts가 이 파일을 가리킨다 (원본 재생 영상이 바뀌면 다시 돌린다).
입력은 Art/Video/clock_src/<컷>.mp4 (처음 한 번 Art/Video/play/<컷>.mp4를 복사해 둔 원본 — 고친 파일을 다시 고치지 않으려고).
"""
import os, sys, subprocess, shutil, json
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from numpy.lib.stride_tricks import sliding_window_view as swv

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
P = lambda *a: os.path.join(ROOT, *a)
SRC = P("Art", "Video", "clock_src"); OUT = P("Art", "Video", "A_1211", "clock_fix")
# 컷: (기준 프레임, 그 프레임의 시계 네모 x0,y0,x1,y1 — 1280x720, 손으로 잡음). 허브 쪽 시계는 흰 숫자, 1+1 쪽은 빨간 숫자
CUTS = {
    "M3-2": (-1, (665, 42, 755, 76)),
    "M3-2p": (-1, (128, 171, 277, 244)),
    "M4-2": (-1, (666, 38, 757, 72)),
    "K0f-1": (0, (664, 43, 755, 76)),
    "K0g-1": [(0, (128, 172, 277, 232)), (36, (950, 48, 1095, 112))],   # 33~40 프레임은 카메라가 빨리 돌아 기준점을 하나 더
    "K0h-1": (0, (664, 44, 755, 77)),
}
NEW = "15:39"


def frames(path):
    w, h = 1280, 720
    p = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-f", "rawvideo", "-pix_fmt", "rgb24", "-"], capture_output=True, check=True)
    a = np.frombuffer(p.stdout, np.uint8).reshape(-1, h, w, 3)
    return a.copy()


def red_mask(a):
    a = a.astype(int); r, g, b = a[..., 0], a[..., 1], a[..., 2]
    return (r > 120) & (r - g > 55) & (r - b > 55)


def digit_mask(img, box):
    """시계 네모(가장자리 3px 안쪽)에서 숫자 픽셀. 빨간 숫자면 빨강으로, 아니면 밝기로"""
    x0, y0, x1, y1 = box; x0 += 3; y0 += 3; x1 -= 3; y1 -= 3
    reg = img[y0:y1, x0:x1].astype(int)
    m = red_mask(reg)
    red = m.sum() >= 25
    if not red:
        lum = reg.mean(-1); m = lum > np.percentile(lum, 25) + 60
    return m, (x0, y0), red


def make_patch(img, box):
    """→ (패치 RGBA, 패치 왼쪽 위, 숫자 정보). 숫자 줄의 기울기 · 크기 · 색을 재서 같은 모양으로 '15:39'를 그림"""
    m, (ox, oy), red = digit_mask(img, box)
    ys, xs = np.nonzero(m)
    if len(xs) < 8: return None
    k = np.polyfit(xs, ys, 1)[0] if xs.max() - xs.min() > 5 else 0.0
    ang = float(np.degrees(np.arctan(k)))
    cx, cy = xs.mean(), ys.mean()
    # 기울기를 펴서 크기를 잼
    c, s_ = np.cos(np.arctan(k)), np.sin(np.arctan(k))
    u = (xs - cx) * c + (ys - cy) * s_; v = -(xs - cx) * s_ + (ys - cy) * c
    w = float(np.percentile(u, 99.5) - np.percentile(u, 0.5)) + 1; h = float(np.percentile(v, 99) - np.percentile(v, 1)) + 1
    reg = img[oy:oy + m.shape[0], ox:ox + m.shape[1]].astype(int)
    bgm = ~m & (reg.max(-1) < 90)
    bg = np.median(reg[bgm], axis=0) if bgm.any() else np.array([18, 12, 20])
    fg = np.percentile(reg[m], 85, axis=0)
    mx, my = max(3, int(w * 0.07)), max(3, int(h * 0.3))
    W, H = int(w + 2 * mx), int(h + 2 * my)
    im = Image.new("RGBA", (W, H), tuple(int(t) for t in bg) + (255,))
    dr = ImageDraw.Draw(im)
    for fs in range(int(h * 1.8), 4, -1):
        f = ImageFont.truetype("C:/Windows/Fonts/bahnschrift.ttf", fs)
        bb = dr.textbbox((0, 0), NEW, font=f)
        if bb[2] - bb[0] <= w * 1.02 and bb[3] - bb[1] <= h * 1.04: break
    tx = (W - (bb[2] - bb[0])) / 2 - bb[0]; ty = (H - (bb[3] - bb[1])) / 2 - bb[1]
    dr.text((tx, ty), NEW, font=f, fill=tuple(int(t) for t in fg) + (255,))
    al = np.full((H, W), 255, np.uint8); al[[0, -1], :] = 150; al[:, [0, -1]] = 150
    im.putalpha(Image.fromarray(al))
    im = im.rotate(-ang, resample=Image.BICUBIC, expand=True)
    px, py = ox + cx - im.width / 2, oy + cy - im.height / 2
    return im, (int(round(px)), int(round(py))), {"red": bool(red), "angle": round(ang, 1), "w": round(w), "h": round(h)}


def gray(a): return a.astype(np.float32).mean(-1)


def _ncc_search(G, T, cx, cy, search):
    """G: 프레임(가장자리 nan 채움, 오프셋 없음), T: 본. 가운데 (cx,cy) 둘레 ±search에서 가장 닮은 가운데 · 점수"""
    th, tw = T.shape; H, W = G.shape
    x0 = int(round(cx - tw / 2)) - search; y0 = int(round(cy - th / 2)) - search
    pad = max(th, tw) + search + 4
    Gp = np.pad(G, pad, constant_values=np.nan)
    win = Gp[y0 + pad:y0 + pad + th + 2 * search, x0 + pad:x0 + pad + tw + 2 * search]
    if win.shape != (th + 2 * search, tw + 2 * search): return None, -1
    V = swv(win, (th, tw)); valid = ~np.isnan(V); cnt = valid.sum((-1, -2))
    Vz = np.where(valid, V, 0.0); Tz = np.where(valid, T, 0.0)
    mv = Vz.sum((-1, -2)) / np.maximum(cnt, 1); mt = Tz.sum((-1, -2)) / np.maximum(cnt, 1)
    num = (Vz * Tz).sum((-1, -2)) - cnt * mv * mt
    dv = (Vz * Vz).sum((-1, -2)) - cnt * mv * mv; dt = (Tz * Tz).sum((-1, -2)) - cnt * mt * mt
    ncc = num / np.sqrt(np.maximum(dv * dt, 1e-6)); ncc[cnt < 0.35 * th * tw] = -1
    j = np.unravel_index(np.argmax(ncc), ncc.shape)
    return (x0 + j[1] + tw / 2, y0 + j[0] + th / 2), float(ncc[j])


def track(fr, ref_i, box, search=20):
    """기준 프레임의 시계 네모를 본으로, 프레임마다 (가운데 x, 가운데 y, 크기 배율, 점수).
    카메라가 다가가거나 멀어져도 따라가게 배율(0.96 · 1 · 1.04)을 같이 찾음. 화면 밖으로 반쯤 나가도 겹친 부분으로 잼"""
    X0, Y0, X1, Y1 = box; m = 6
    T0 = Image.fromarray(gray(fr[ref_i][Y0 - m:Y1 + m, X0 - m:X1 + m]))
    c0 = ((X0 + X1) / 2, (Y0 + Y1) / 2)
    res = [None] * len(fr); res[ref_i] = (c0[0], c0[1], 1.0, 1.0)
    for order in (range(ref_i + 1, len(fr)), range(ref_i - 1, -1, -1)):
        cx, cy, sc = c0[0], c0[1], 1.0; vx = vy = 0.0; lost = 0
        for i in order:
            G = gray(fr[i]); best = (None, -1, sc)
            for s2 in (sc * 0.96, sc, sc * 1.04):
                if not (0.3 < s2 < 3): continue
                T = np.array(T0.resize((max(8, int(T0.width * s2)), max(5, int(T0.height * s2))), Image.BILINEAR), np.float32)
                pos, sco = _ncc_search(G, T, cx + vx, cy + vy, search)
                if pos is not None and sco > best[1]: best = (pos, sco, s2)
            pos, sco, s2 = best
            if pos is None or sco < 0.55:   # 빨리 돌 때: 넓게 다시 찾음
                for s2b in (sc * 0.92, sc, sc * 1.08):
                    T = np.array(T0.resize((max(8, int(T0.width * s2b)), max(5, int(T0.height * s2b))), Image.BILINEAR), np.float32)
                    p2, c2 = _ncc_search(G, T, cx + vx, cy + vy, 70)
                    if p2 is not None and c2 > sco: pos, sco, s2 = p2, c2, s2b
            if pos is None or sco < 0.55:
                lost += 1
                if lost >= 3: break
                continue
            lost = 0; vx, vy = pos[0] - cx, pos[1] - cy; cx, cy, sc = pos[0], pos[1], s2
            res[i] = (cx, cy, sc, sco)
    return res


def main():
    os.makedirs(SRC, exist_ok=True); os.makedirs(OUT, exist_ok=True)
    chk = os.path.join(OUT, "check"); os.makedirs(chk, exist_ok=True)
    report = {}
    pick_cuts = [x for x in sys.argv[1:] if x in CUTS] or list(CUTS)
    for c in pick_cuts:
        refs = CUTS[c] if isinstance(CUTS[c], list) else [CUTS[c]]
        src = os.path.join(SRC, c + ".mp4")
        if not os.path.exists(src): shutil.copy(P("Art", "Video", "play", c + ".mp4"), src)
        fr = frames(src)
        # 기준점마다 판 · 추적. 프레임마다 점수가 높은 기준점을 씀 (빨리 도는 구간은 기준점을 하나 더 둠)
        best = [None] * len(fr); d = None
        for ri, box in refs:
            ri = ri % len(fr)
            mp = make_patch(fr[ri], box)
            if mp is None: print(c, ri, "시계를 못 찾음"); continue
            patch, (PX, PY), dd = mp; d = d or dd
            for i, t in enumerate(track(fr, ri, box)):
                if t and (best[i] is None or t[3] > best[i][0][3]): best[i] = (t, patch, PX, PY, box)
        tr = [b_[0] if b_ else None for b_ in best]
        out = fr.copy(); n = 0
        for i, bb in enumerate(best):
            if bb is None: continue
            t, patch, PX, PY, box = bb
            base = Image.fromarray(out[i]).convert("RGBA")
            cx0, cy0 = (box[0] + box[2]) / 2, (box[1] + box[3]) / 2
            pw, ph = max(4, int(round(patch.width * t[2]))), max(4, int(round(patch.height * t[2])))
            pt = patch if t[2] == 1.0 else patch.resize((pw, ph), Image.BICUBIC)
            # 패치 가운데는 기준 프레임에서 시계 가운데로부터 (PX+w/2-cx0, ...) 떨어져 있음 → 배율만큼 줄여 옮김
            ox = (PX + patch.width / 2 - cx0) * t[2]; oy = (PY + patch.height / 2 - cy0) * t[2]
            _paste_clip(base, pt, t[0] + ox - pw / 2, t[1] + oy - ph / 2)
            out[i] = np.array(base.convert("RGB")); n += 1
        ri = refs[0][0] % len(fr)
        dst = os.path.join(OUT, c + ".mp4")
        p = subprocess.Popen(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", "1280x720", "-r", "24", "-i", "-",
                              "-c:v", "libx264", "-crf", "16", "-pix_fmt", "yuv420p", dst], stdin=subprocess.PIPE)
        p.stdin.write(out.tobytes()); p.stdin.close(); p.wait()
        ks = [i for i, t in enumerate(tr) if t]
        pick = sorted(set([ks[0], ks[len(ks) // 2], ks[-1], ri]))
        sheet = Image.new("RGB", (len(pick) * 2 * 200, 110), (0, 0, 0))
        for j, i in enumerate(pick):
            cx0 = max(0, int(tr[i][0] - 100)); cy0 = max(0, int(tr[i][1] - 55))
            for k, A in enumerate((fr[i], out[i])):
                sheet.paste(Image.fromarray(A[cy0:cy0 + 110, cx0:cx0 + 200]), ((2 * j + k) * 200, 0))
        sheet.save(os.path.join(chk, c + ".png"))
        report[c] = {"frames": len(fr), "fixed": n, "first": ks[0], "last": ks[-1], "digits": d, "min_score": round(min(t[3] for t in tr if t), 2), "scale": [round(min(t[2] for t in tr if t), 2), round(max(t[2] for t in tr if t), 2)]}
        print(c, report[c])
    json.dump(report, open(os.path.join(OUT, "report.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)


def _paste_clip(base, patch, x, y):
    x, y = int(x), int(y); W, H = base.size
    l, t = max(0, -x), max(0, -y); r, b = min(patch.width, W - x), min(patch.height, H - y)
    if r <= l or b <= t: return
    base.alpha_composite(patch.crop((l, t, r, b)), (x + l, y + t))


if __name__ == "__main__":
    main()
