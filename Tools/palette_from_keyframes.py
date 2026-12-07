"""색 맞추기 2단계 (12/7): 재질 번호 그림과 확정된 그림을 겹쳐, 재질마다 확정된 그림에서의 색을 모은다.

  python Tools/palette_from_keyframes.py mart
  python Tools/palette_from_keyframes.py camp

입력: Art/Renders/palette/<장면>/*.png + ids.json (Tools/blender_palette_ids.py), Art/Renders/keyframes/manifest.json
결과: Art/Blender/layout/<장면>_palette.json  {재질: {"lit": "#RRGGBB", "px": 화소 수, "pics": 그림 수}}
  - 재질 경계 화소는 뺀다 (경계에서 3화소 안쪽만). 그림 도구가 모양을 조금 바꿔 그린 곳의 어긋남을 줄인다
  - 그림마다 그 재질의 밝기 40~85% 구간 화소의 중앙값 → 여러 그림의 값을 (화소 수 × 그 그림을 쓰는 컷 수)로 가중한 중앙값
  - 화소가 400개 미만인 재질은 빼고 원래 색을 그대로 둔다. spread = 그림마다 색이 얼마나 달랐는지
  - 확정된 그림끼리도 조명이 달라 색이 다르다 (12/8: 마트 바닥이 허브 · 통로 그림에서는 어두운 갈색, 정육 · 시식 그림에서는 연분홍).
    그래서 '기준 그림'을 먼저 따른다: 고정된 허브 그림(manifest의 locked)과, 그 그림과 같이 보이는 재질들의 색이 가까운(평균 거리 < NEAR) 그림.
    기준 그림에서 충분히(MIN_PX) 보인 재질은 기준 그림의 색만 쓰고, 나머지 재질만 모든 그림에서 잰다. 결과의 "src"가 base / all
"""
import colorsys, json, os, sys
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
STEP = 2
MIN_PX = 400   # 640x360 기준. 이보다 적게 보인 재질(손잡이 같은 가는 물건)은 그림 도구가 자리를 조금 바꿔 그려 색이 섞이므로 원래 색을 둔다
ERODE = 3      # 경계에서 이만큼(화소) 떨어진 곳만 잰다
NEAR = 45      # 허브 그림과 같은 조명으로 볼 색 거리 (0~441)


def main(scene):
    d = os.path.join(ROOT, "Art", "Renders", "palette", scene)
    ids = json.load(open(os.path.join(d, "ids.json"), encoding="utf-8"))
    man = json.load(open(os.path.join(ROOT, "Art", "Renders", "keyframes", "manifest.json"), encoding="utf-8"))["frames"]
    per = {}   # 재질 → [(중앙값 rgb, 화소 수)]
    for f in man:
        p = os.path.join(d, f"{f['cut']}_{f['which']}.png")
        if f["scene"] != scene or not os.path.exists(p):
            continue
        idm = np.asarray(Image.open(p).convert("RGB")).astype(np.int32)
        h, w = idm.shape[:2]
        sty = np.asarray(Image.open(os.path.join(ROOT, f["save"])).convert("RGB").resize((w, h), Image.LANCZOS)).astype(np.float32)
        r = np.round(idm[..., 0] / STEP).astype(np.int32); g = np.round(idm[..., 1] / STEP).astype(np.int32)
        code = r + g * 1000
        ok = np.ones_like(code, bool)
        for dy in range(-ERODE, ERODE + 1):
            for dx in range(-ERODE, ERODE + 1):
                ok &= np.roll(np.roll(code, dy, 0), dx, 1) == code
        ok[:ERODE, :] = ok[-ERODE:, :] = ok[:, :ERODE] = ok[:, -ERODE:] = False
        wt = max(1, len(f.get("uses", [])))   # 여러 컷이 같이 쓰는 그림(허브 등)일수록 무게를 크게
        for c in np.unique(code[ok]):
            name = ids.get(f"{(c % 1000) * STEP},{(c // 1000) * STEP}")
            if not name:
                continue
            px = sty[ok & (code == c)]
            if len(px) < 8:
                continue
            lum = px @ np.array([0.2126, 0.7152, 0.0722])
            lo, hi = np.percentile(lum, 40), np.percentile(lum, 85)
            sel = px[(lum >= lo) & (lum <= hi)]
            if len(sel) == 0:
                sel = px
            per.setdefault(name, []).append((np.median(sel, axis=0), len(px), wt, f["no"]))
    # 기준 그림 고르기
    lock = {f["no"] for f in man if f["scene"] == scene and f.get("locked")}
    pic = {}
    for name, v in per.items():
        for c, n, _, no in v:
            if n >= 1500: pic.setdefault(no, {})[name] = c
    base = set(lock)
    for no, cols in pic.items():
        ds = [np.linalg.norm(cols[m] - pic[l][m]) for l in lock if l in pic for m in cols if m in pic[l]]
        if len(ds) >= 3 and float(np.mean(ds)) < NEAR:
            base.add(no)
    print("BASE", scene, sorted(base))
    pal = {}
    for name, v in per.items():
        vb = [x for x in v if x[3] in base]
        src = "base" if sum(x[1] for x in vb) >= MIN_PX else "all"
        v = [x[:3] for x in (vb if src == "base" else v)]
        tot = sum(n for _, n, _ in v)
        if tot < MIN_PX:
            continue
        cols = np.array([c for c, _, _ in v]); wts = np.array([n * w for _, n, w in v], float)
        med = []
        for k in range(3):
            o = np.argsort(cols[:, k]); cw = np.cumsum(wts[o]); med.append(cols[o, k][np.searchsorted(cw, cw[-1] / 2)])
        hx = "#" + "".join(f"{int(round(x)):02X}" for x in med)
        spread = float(np.sqrt(np.average(((cols - np.array(med)) ** 2).sum(1), weights=wts)))
        pal[name] = {"lit": hx, "px": int(tot), "pics": len(v), "spread": round(spread, 1), "src": src}
    judge(scene, pal)
    out = os.path.join(ROOT, "Art", "Blender", "layout", f"{scene}_palette.json")
    json.dump(dict(sorted(pal.items(), key=lambda kv: -kv[1]["px"])), open(out, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("PALETTE", scene, len(pal), "materials ->", out)


KEEP = {"HELD_screen": "폰 화면은 Unity가 덮는 자리", "TOON_red": "카트 손잡이 빨강"}


def _hsv(h):
    h = h.lstrip("#"); return colorsys.rgb_to_hsv(*[int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])


def judge(scene, pal):
    """잰 색을 쓸지 정한다 ("use"). 배경 면은 그림의 색을, 물건 고유의 색은 원래 색을 지킨다.
    원래 색: Tools/blender_palette_dump.py가 만든 <장면>_material_colors.json"""
    p = os.path.join(ROOT, "Art", "Blender", "layout", f"{scene}_material_colors.json")
    org = json.load(open(p, encoding="utf-8")) if os.path.exists(p) else {}
    for name, v in pal.items():
        why = KEEP.get(name)
        if not why and name in org:
            a, b = _hsv(org[name]), _hsv(v["lit"])
            dh = min(abs(a[0] - b[0]), 1 - abs(a[0] - b[0])) * 360
            if a[1] >= 0.12 and dh > 40:
                why = f"고유색 (색상이 {dh:.0f}도 바뀜)"
            elif dh > 90 and v["px"] < 100000:
                why = f"그림과 자리가 어긋남 (색상 {dh:.0f}도)"
            elif a[2] > 0.85 and a[1] < 0.1 and b[1] > 0.2 and v["px"] < 15000:
                why = "작은 흰 물건이 조명색에 물듦"
        v["use"] = not why
        if why: v["why"] = why; v["org"] = org.get(name)


if __name__ == "__main__":
    main(sys.argv[1])
