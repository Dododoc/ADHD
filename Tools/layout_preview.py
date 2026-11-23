"""맵 배치 데이터(Art/Blender/layout/*_layout.json)로 평면도와 허브 카메라 화면 미리보기를 만들고,
허브 화면 안에 생각 계기(role=hub) 물건이 다 들어오는지 검사한다.

사용: python Tools/layout_preview.py            (모든 레이아웃)
출력: Docs/img/map_{name}.svg, Docs/img/frame_{camera}.svg, 콘솔에 검사 결과
"""
import json, math, sys, pathlib

ROOT = pathlib.Path(__file__).resolve().parent.parent
LAYOUT_DIR = ROOT / "Art" / "Blender" / "layout"
OUT = ROOT / "Docs" / "img"
SENSOR_W, ASPECT = 36.0, 16 / 9
SENSOR_H = SENSOR_W / ASPECT

def sub(a, b): return [a[i] - b[i] for i in range(3)]
def dot(a, b): return sum(a[i] * b[i] for i in range(3))
def cross(a, b): return [a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0]]
def norm(a):
    l = math.sqrt(dot(a, a)); return [x / l for x in a]

def basis(cam):
    f = norm(sub(cam["target"], cam["pos"]))
    r = norm(cross(f, [0, 0, 1]))
    u = cross(r, f)
    return f, r, u

def project(cam, p):
    """-> (nx, ny, depth). nx,ny in [-1,1] means inside frame (ny=+1 top)."""
    f, r, u = basis(cam)
    d = sub(p, cam["pos"])
    z = dot(d, f)
    if z <= 0.01: return None
    return (dot(d, r) / z * cam["focal"] / (SENSOR_W / 2),
            dot(d, u) / z * cam["focal"] / (SENSOR_H / 2), z)

def corners(o):
    (x, y), (w, d, h) = o["pos"], o["size"]
    z0 = o.get("z0", 0.0)
    return [[x + sx * w / 2, y + sy * d / 2, z] for sx in (-1, 1) for sy in (-1, 1) for z in (z0, z0 + h)]

def hull(pts):
    pts = sorted(set(pts))
    if len(pts) < 3: return pts
    def c(o, a, b): return (a[0]-o[0])*(b[1]-o[1]) - (a[1]-o[1])*(b[0]-o[0])
    lo, hi = [], []
    for p in pts:
        while len(lo) >= 2 and c(lo[-2], lo[-1], p) <= 0: lo.pop()
        lo.append(p)
    for p in reversed(pts):
        while len(hi) >= 2 and c(hi[-2], hi[-1], p) <= 0: hi.pop()
        hi.append(p)
    return lo[:-1] + hi[:-1]

def esc(s): return s.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")

COL = {"hub": "#E8A33D", "set": "#6B7280", "self": "#4F8FD6"}

def check_and_frame(layout, cam):
    W, H = 960, 540
    items, report = [], []
    for o in layout["objects"]:
        pr = [project(cam, c) for c in corners(o)]
        vis = [p for p in pr if p]
        inside = [p for p in vis if abs(p[0]) <= 1 and abs(p[1]) <= 1]
        cx = project(cam, [o["pos"][0], o["pos"][1], o.get("z0", 0) + o["size"][2] / 2])
        if o["role"] == "hub":
            if cx and abs(cx[0]) <= 1 and abs(cx[1]) <= 1:
                state = "OK" if len(inside) >= 4 else "일부"
            else:
                state = "화면 밖"
            top_q = bool(vis) and max(p[1] for p in vis) > 0.5
            report.append((o["id"], state, len(inside), top_q))
        if len(vis) == 8:
            depth = sum(p[2] for p in vis) / 8
            pts = hull([((p[0] + 1) / 2 * W, (1 - p[1]) / 2 * H) for p in vis])
            items.append((depth, o, pts))
    items.sort(key=lambda t: -t[0])
    s = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}" width="{W}" height="{H}" font-family="sans-serif">',
         f'<rect width="{W}" height="{H}" fill="#0B0D14"/>']
    for depth, o, pts in items:
        col = COL[o["role"]]
        op = max(0.25, min(0.9, 1.6 / max(depth, 1)))
        s.append(f'<polygon points="{" ".join(f"{x:.1f},{y:.1f}" for x, y in pts)}" fill="{col}" fill-opacity="{op:.2f}" stroke="{col}" stroke-width="1"/>')
    for depth, o, pts in items:
        if o["role"] != "hub": continue
        x = sum(p[0] for p in pts) / len(pts); y = min(p[1] for p in pts) - 4
        x = min(max(x, 60), W - 60); y = min(max(y, 14), H - 4)
        s.append(f'<text x="{x:.0f}" y="{y:.0f}" fill="#F5E6C8" font-size="12" text-anchor="middle">{esc(o["label"].split(" (")[0])}</text>')
    # 지평선
    hz = project(cam, [cam["pos"][0] + 1000 * basis(cam)[0][0], cam["pos"][1] + 1000 * basis(cam)[0][1], cam["pos"][2]])
    if hz and abs(hz[1]) < 1:
        y = (1 - hz[1]) / 2 * H
        s.append(f'<line x1="0" y1="{y:.0f}" x2="{W}" y2="{y:.0f}" stroke="#334" stroke-dasharray="2 6"/>')
    s.append(f'<line x1="0" y1="{H/4:.0f}" x2="{W}" y2="{H/4:.0f}" stroke="#9AA4C7" stroke-dasharray="8 6"/>')
    s.append(f'<text x="8" y="{H/4 - 6:.0f}" fill="#9AA4C7" font-size="12">위 1/4: 어둡게 비움 (떨어지는 생각이 내려앉는 자리)</text>')
    s.append(f'<text x="8" y="{H - 8}" fill="#9AA4C7" font-size="12">{esc(cam["id"])} · {cam["focal"]}mm · 높이 {cam["pos"][2]}m · 박스 미리보기 (주황=생각 계기, 회색=세트, 파랑=나)</text>')
    s.append('</svg>')
    OUT.joinpath(f'frame_{cam["id"]}.svg').write_text("\n".join(s), encoding="utf-8")
    return report

def floorplan(layout):
    x0, y0, x1, y1 = layout["bounds"]
    S, M = 26 if (x1 - x0) > 20 else 48, 30
    W, H = (x1 - x0) * S + 2 * M, (y1 - y0) * S + 2 * M
    X = lambda x: M + (x - x0) * S
    Y = lambda y: M + (y1 - y) * S
    s = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W:.0f} {H:.0f}" width="{W:.0f}" height="{H:.0f}" font-family="sans-serif">',
         f'<rect width="{W:.0f}" height="{H:.0f}" fill="#FAFAF7"/>',
         f'<rect x="{X(x0)}" y="{Y(y1)}" width="{(x1-x0)*S}" height="{(y1-y0)*S}" fill="none" stroke="#222" stroke-width="2"/>']
    for gx in range(math.ceil(x0), math.floor(x1) + 1):
        s.append(f'<line x1="{X(gx)}" y1="{Y(y1)}" x2="{X(gx)}" y2="{Y(y0)}" stroke="#000" stroke-opacity="{0.12 if gx % 5 == 0 else 0.04}"/>')
    for gy in range(math.ceil(y0), math.floor(y1) + 1):
        s.append(f'<line x1="{X(x0)}" y1="{Y(gy)}" x2="{X(x1)}" y2="{Y(gy)}" stroke="#000" stroke-opacity="{0.12 if gy % 5 == 0 else 0.04}"/>')
    for z in layout["zones"]:
        a, b, c, d = z["rect"]
        s.append(f'<rect x="{X(a)}" y="{Y(d)}" width="{(c-a)*S}" height="{(d-b)*S}" fill="#DDE6F0" fill-opacity="0.5"/>')
        s.append(f'<text x="{X(a)+4}" y="{Y(d)+13}" fill="#5A6B80" font-size="11">{esc(z["label"])}</text>')
    hub = next(c for c in layout["cameras"] if c.get("hub"))
    f = basis(hub)[0]; yaw = math.atan2(f[0], f[1])
    half = math.atan(SENSOR_W / 2 / hub["focal"]); L = 40
    px, py = hub["pos"][0], hub["pos"][1]
    pa = (px + L * math.sin(yaw - half), py + L * math.cos(yaw - half))
    pb = (px + L * math.sin(yaw + half), py + L * math.cos(yaw + half))
    s.append(f'<defs><clipPath id="cl"><rect x="{X(x0)}" y="{Y(y1)}" width="{(x1-x0)*S}" height="{(y1-y0)*S}"/></clipPath></defs>')
    s.append(f'<polygon clip-path="url(#cl)" points="{X(px)},{Y(py)} {X(pa[0])},{Y(pa[1])} {X(pb[0])},{Y(pb[1])}" fill="#E8A33D" fill-opacity="0.10" stroke="#E8A33D" stroke-dasharray="4 4"/>')
    for o in layout["objects"]:
        (x, y), (w, d, _) = o["pos"], o["size"]
        col = COL[o["role"]]
        s.append(f'<rect x="{X(x-w/2):.1f}" y="{Y(y+d/2):.1f}" width="{w*S:.1f}" height="{d*S:.1f}" fill="{col}" fill-opacity="0.55" stroke="{col}"/>')
        s.append(f'<text x="{X(x):.1f}" y="{Y(y-d/2)+11:.1f}" fill="#222" font-size="10" text-anchor="middle">{esc(o["label"].split(" (")[0])}</text>')
    for c in layout["cameras"]:
        f = basis(c)[0]; yaw = math.atan2(f[0], f[1])
        cx, cy = c["pos"][0], c["pos"][1]
        ex, ey = cx + 1.2 * math.sin(yaw), cy + 1.2 * math.cos(yaw)
        col = "#C2410C" if c.get("hub") else "#111"
        s.append(f'<line x1="{X(cx):.1f}" y1="{Y(cy):.1f}" x2="{X(ex):.1f}" y2="{Y(ey):.1f}" stroke="{col}" stroke-width="2"/>')
        s.append(f'<circle cx="{X(cx):.1f}" cy="{Y(cy):.1f}" r="{6 if c.get("hub") else 4}" fill="{col}"/>')
        s.append(f'<text x="{X(cx)+7:.1f}" y="{Y(cy)-6:.1f}" fill="{col}" font-size="11" font-weight="bold">{esc(c["id"].replace("CAM_", ""))}</text>')
    s.append(f'<text x="{M}" y="{H-8:.0f}" fill="#444" font-size="11">{esc(layout["title"])} · 격자 1m · 위가 북(허브 정면) · 주황 부채꼴 = 허브 카메라 화각</text>')
    s.append('</svg>')
    OUT.joinpath(f'map_{layout["name"]}.svg').write_text("\n".join(s), encoding="utf-8")

def main():
    OUT.mkdir(parents=True, exist_ok=True)
    ok = True
    for p in sorted(LAYOUT_DIR.glob("*_layout.json")):
        layout = json.loads(p.read_text(encoding="utf-8"))
        floorplan(layout)
        for cam in layout["cameras"]:
            rep = check_and_frame(layout, cam)
            if not cam.get("hub"): continue
            print(f'[{layout["name"]}] {cam["id"]} ({cam["focal"]}mm)')
            for oid, state, n, topq in rep:
                flag = "  ※ 위 1/4 침범" if topq and "lantern" not in oid else ""
                print(f'  {state:5s} {oid:24s} 모서리 {n}/8 화면 안{flag}')
                if state == "화면 밖": ok = False
    sys.exit(0 if ok else 1)

if __name__ == "__main__":
    main()
