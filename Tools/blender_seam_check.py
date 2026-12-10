"""컷 이음새 검사 (12/8). 게임이 실제로 이어 붙이는 컷 쌍(Tools/flow_routes.py)마다 앞 컷 끝과 뒷 컷 시작의
눈 위치 · 보는 방향 · 카트 · 든 물건이 같은지 본다 (프리비즈와 같은 1인칭 값).

  blender -b --python Tools/blender_seam_check.py -- mart
종류: OK 이어짐 / BREAK 끊김 / CUT 렌즈가 확 바뀌는 편집 컷(12/9) / STILL 정지 그림 컷과의 이음새 / PHONE 장소가 안 보이는 폰 근접 컷(K0-1)과의 이음새
결과: Art/Renders/paths/<장면>_seams.json, 화면에 이음새 목록 (OK / BREAK)
"""
import json, math, os, sys
__file__ = os.path.abspath(sys.argv[sys.argv.index("--python") + 1]) if "--python" in sys.argv else __file__
TOOLS = os.path.dirname(os.path.abspath(__file__))
exec(open(os.path.join(TOOLS, "blender_previz.py"), encoding="utf-8").read().replace("__file__", repr(os.path.join(TOOLS, "blender_previz.py"))).split("class Stage:")[0])
sys.path.insert(0, TOOLS)
from flow_routes import routes, ROOT

PHONE_CUT = ("K0-1",)          # 장소가 안 보이는 폰 근접 컷: 앞뒤 이음새를 따로 표시
scene = sys.argv[sys.argv.index("--") + 1]
cuts = {c["id"]: c for c in json.load(open(os.path.join(ROOT, "Art", "Blender", "layout", f"{scene}_cuts.json"), encoding="utf-8"))["cuts"]}
R = {}


def res(cid, w):
    if (cid, w) not in R: R[(cid, w)] = resolve(cuts[cid], w)
    return R[(cid, w)]


def _seen(F, xf):
    """카트(바구니 네 귀퉁이 · 손잡이)가 24mm 화면 안에 들어오는지."""
    if xf is None:
        return False
    inv = F["quat"].inverted(); c, s = math.cos(xf[1]), math.sin(xf[1])
    for lx, ly, z in ((-0.3, -0.1, 1.0), (0.3, -0.1, 1.0), (-0.3, 0.9, 0.9), (0.3, 0.9, 0.9), (0.0, 0.4, 0.6)):
        p = Vector((xf[0].x + lx * c - ly * s, xf[0].y + lx * s + ly * c, z))
        v = inv @ (p - F["loc"])
        if v.z < -0.05 and abs(v.x / -v.z) < 0.75 and abs(v.y / -v.z) < 0.42:
            return True
    return False


pairs = {}
for r in routes(scene):
    cs = r["cuts"]
    for i in range(len(cs) - 1):
        pairs.setdefault((cs[i], cs[i + 1]), []).append(r["key"])
out = []
for (a, b), used in pairs.items():
    if a not in cuts or b not in cuts:
        continue
    A, B = res(a, "end"), res(b, "start")
    d = (A["loc"] - B["loc"]).length
    ang = _angle(A["quat"], B["quat"])
    ca, cb = A["cart"], B["cart"]
    cart = 0.0 if (ca is None and cb is None) else (9.9 if (ca is None) != (cb is None) else (ca[0] - cb[0]).length)
    if cart and not (_seen(A, ca) or _seen(B, cb)):
        cart = 0.0   # 카트가 두 화면 어디에도 안 보이면 자리가 달라도 이어짐 (12/8: 시식대 컷은 카트를 등지고 있음)
    ph = lambda x: "phone" if x.startswith("phone_") else x   # 같은 폰에서 화면만 바뀌는 것은 이어짐 (화면은 Unity)
    ia = sorted(ph(i["prop"]) for i in A["items"]); ib = sorted(ph(i["prop"]) for i in B["items"])
    still = any(any(k in (cuts[c].get("how") or "") for k in STILL_KEYS) for c in (a, b))
    la, lb = cuts[a].get("lens", 24), cuts[b].get("lens", 24)
    lens_cut = max(la, lb) / max(1, min(la, lb)) >= 1.5   # 12/9: 렌즈가 1.5배 넘게 바뀜 = 의도한 편집 컷 (캠핑 C1-1 50mm · C3-1 85mm 근접). 화면 크기가 확 달라져 끊김으로 안 보임
    ok = d < 0.05 and ang < 3 and cart < 0.05 and ia == ib
    kind = "PHONE" if a in PHONE_CUT or b in PHONE_CUT else ("OK" if ok else ("STILL" if still else ("CUT" if lens_cut else "BREAK")))
    why = []
    if d >= 0.05: why.append(f"자리 {d:.2f}m")
    if ang >= 3: why.append(f"방향 {ang:.0f}도")
    if cart >= 0.05: why.append("카트 " + ("있음/없음" if cart > 9 else f"{cart:.2f}m"))
    if ia != ib: why.append(f"든 물건 {ia}→{ib}")
    out.append({"from": a, "to": b, "kind": kind, "why": why, "routes": used})
    print("SEAM", kind, a, "->", b, "; ".join(why), f"({len(used)}경로)", flush=True)
json.dump(out, open(os.path.join(ROOT, "Art", "Renders", "paths", f"{scene}_seams.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("SEAM_DONE", {k: sum(1 for o in out if o["kind"] == k) for k in ("OK", "BREAK", "STILL", "PHONE", "CUT")})
