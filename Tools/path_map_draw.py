"""카메라 동선 지도 그리기 (12/8). blender_path_check.py가 만든 평면도 위에 컷마다 몸 경로 · 시작/끝 · 보는 방향 · 문제 자리를 그린다.

  python Tools/path_map_draw.py mart              → Art/Renders/paths/mart_map.png (전체)
  python Tools/path_map_draw.py mart M6-1w K1-1    → Art/Renders/paths/mart_map_M6-1w_K1-1.png (그 컷만, 문제 자리 둘레 확대)
  --issues                                         → 문제가 있는 컷만

색: 컷마다 다른 색 선. 동그라미 = 시작, 네모 = 끝, 짧은 선 = 그때 보는 방향, 빨간 X = 문제 (글자 = 종류 첫 글자)
좌표: 그림 오른쪽 = 월드 +x, 그림 위 = 월드 +y. 1m 격자.
"""
import json, os, sys, colorsys
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    scene, ids = args[0], set(args[1:])
    only_issues = "--issues" in sys.argv
    d = json.load(open(os.path.join(ROOT, "Art", "Renders", "paths", f"{scene}_paths.json"), encoding="utf-8"))
    m = d["map"]; ppm = m["w"] / m["scale"] if m["w"] >= m["h"] else m["h"] / m["scale"]

    def px(x, y):
        return (m["w"] / 2 + (x - m["cx"]) * ppm, m["h"] / 2 - (y - m["cy"]) * ppm)

    im = Image.open(os.path.join(ROOT, "Art", "Renders", "paths", f"{scene}_top.png")).convert("RGB")
    im = Image.blend(im, Image.new("RGB", im.size, (255, 255, 255)), 0.35)
    dr = ImageDraw.Draw(im, "RGBA")
    try:
        font = ImageFont.truetype("C:/Windows/Fonts/malgunbd.ttf", 22); small = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 16)
    except OSError:
        font = small = ImageFont.load_default()
    # 1m 격자와 좌표
    x0 = m["cx"] - m["w"] / ppm / 2; y0 = m["cy"] - m["h"] / ppm / 2
    for gx in range(int(x0) - 1, int(x0 + m["w"] / ppm) + 2):
        a = px(gx, 0)[0]; dr.line([(a, 0), (a, m["h"])], fill=(0, 0, 0, 40 if gx % 5 else 90), width=1)
        if gx % 2 == 0: dr.text((a + 2, 2), str(gx), fill=(0, 0, 0, 160), font=small)
    for gy in range(int(y0) - 1, int(y0 + m["h"] / ppm) + 2):
        b = px(0, gy)[1]; dr.line([(0, b), (m["w"], b)], fill=(0, 0, 0, 40 if gy % 5 else 90), width=1)
        if gy % 2 == 0: dr.text((2, b + 2), str(gy), fill=(0, 0, 0, 160), font=small)
    cuts = [c for c in d["cuts"] if (not ids or c["id"] in ids) and (not only_issues or c["issues"])]
    boxes = []
    for k, c in enumerate(cuts):
        h = (k * 0.618) % 1.0
        col = tuple(int(255 * v) for v in colorsys.hsv_to_rgb(h, 0.85, 0.75))
        s = c["samples"]
        pts = [px(q["x"], q["y"]) for q in s]
        if len(pts) > 1: dr.line(pts, fill=col + (230,), width=4)
        cpts = [px(q["cx"], q["cy"]) for q in s if "cx" in q]
        if len(cpts) > 1: dr.line(cpts, fill=col + (110,), width=2)
        for i, q in enumerate(s):   # 1초마다 보는 방향
            if i % 4 and i != len(s) - 1: continue
            a = px(q["x"], q["y"]); n = (q["fx"] ** 2 + q["fy"] ** 2) ** 0.5 or 1
            b = px(q["x"] + q["fx"] / n * 0.6, q["y"] + q["fy"] / n * 0.6)
            dr.line([a, b], fill=col + (200,), width=2)
        a = pts[0]; b = pts[-1]
        dr.ellipse([a[0] - 9, a[1] - 9, a[0] + 9, a[1] + 9], outline=col, width=3)
        dr.rectangle([b[0] - 8, b[1] - 8, b[0] + 8, b[1] + 8], outline=col, width=3)
        for q in s:
            if "cx" in q: boxes.append((q["cx"], q["cy"]))
        if "cx" in s[-1]:   # 끝 자리의 카트 (대략 0.55 x 0.9m)
            import math
            cx, cy, r = s[-1]["cx"], s[-1]["cy"], s[-1]["cr"]
            cr, sr = math.cos(r), math.sin(r)
            cn = [px(cx + u * cr - v * sr, cy + u * sr + v * cr) for u, v in ((-0.27, -0.45), (0.27, -0.45), (0.27, 0.45), (-0.27, 0.45))]
            dr.polygon(cn, outline=col + (220,), width=2)
        for i in c["issues"]:
            p = px(i["x"], i["y"])
            dr.line([(p[0] - 7, p[1] - 7), (p[0] + 7, p[1] + 7)], fill=(230, 0, 0, 255), width=3)
            dr.line([(p[0] - 7, p[1] + 7), (p[0] + 7, p[1] - 7)], fill=(230, 0, 0, 255), width=3)
            dr.text((p[0] + 8, p[1] - 10), i["kind"][0], fill=(230, 0, 0, 255), font=small)
        lab = f"{c['id']} {c['sec']}s" + (" !" + ",".join(c["issue_kinds"]) if c["issues"] else "")
        mid = pts[len(pts) // 2]
        dr.text((mid[0] + 10, mid[1] - 12), lab, fill=col, font=font, stroke_width=3, stroke_fill=(255, 255, 255))
    if ids:   # 고른 컷 둘레만 잘라 키움
        xs = [p[0] for c in cuts for q in c["samples"] for p in [px(q["x"], q["y"])]]
        ys = [p[1] for c in cuts for q in c["samples"] for p in [px(q["x"], q["y"])]]
        pad = 3 * ppm
        box = (max(0, int(min(xs) - pad)), max(0, int(min(ys) - pad)), min(m["w"], int(max(xs) + pad)), min(m["h"], int(max(ys) + pad)))
        im = im.crop(box)
        if im.width < 1200: im = im.resize((1200, int(im.height * 1200 / im.width)), Image.LANCZOS)
        name = f"{scene}_map_" + "_".join(sorted(ids)) + ".png"
    else:
        name = f"{scene}_map{'_issues' if only_issues else ''}.png"
    out = os.path.join(ROOT, "Art", "Renders", "paths", name)
    im.save(out)
    print("MAP", out, len(cuts), "cuts")


if __name__ == "__main__":
    main()
