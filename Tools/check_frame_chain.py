"""컷의 끝 프레임과 다음 컷의 시작 프레임이 이어지는지 검사한다.

사용: python Tools/check_frame_chain.py
입력: Art/Blender/layout/mart_cuts.json, camp_cuts.json
출력: 화면에 표 + Art/Blender/layout/chain_report.json (스토리보드 페이지가 읽음)

판정
  이어짐      위치·방향·렌즈가 같다. 영상을 이어 붙여도 끊기지 않는다
  컷          장소나 화면 크기가 분명히 달라지는 편집 컷. 문제없음
  어긋남      같은 자리에서 방향이나 렌즈가 조금만 다르다. 화면이 툭 튀어 보인다 → 맞추거나 확실히 다르게
"""
import json, math, os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
LAY = os.path.join(ROOT, "Art", "Blender", "layout")
HUB = {"mart": {"pos": [0, 0, 1.6], "target": [0, 10, 0.195], "lens": 24}, "camp": {"pos": [0, 0, 1.05], "target": [0, 10, 0.1], "lens": 24}}

# 재생 순서. 분기는 가지마다 따로 적는다. "HUB:mart" = 허브 정지 화면
CHAINS = [
    ["S0-1", "S0-2", "S1-1", "S1-3", "HUB:mart"],
    *[["HUB:mart", f"M{i}-1", f"M{i}-2", "K0-1"] for i in range(1, 7)],
    ["K0-1", "K1-1", "K2-1", "K2a-1", "K3-1"],
    ["HUB:mart", "M2-1", "M2-1b", "M2-2"], ["M5-2", "M5-3"],
    ["K4-1", "K4-2", "C0-1", "C0-2", "HUB:camp"],
    *[["HUB:camp", f"C{i}-1", "T-1"] for i in range(1, 7)],
    ["T-1", "T-2"],
    # T-2 뒤는 암전으로 시간을 건너뛰므로 엔딩 첫 컷과는 비교하지 않는다
    ["E1-1", "E1-2"], ["E2-1", "E2-2"], ["E3-1", "E3-2"], ["E4-1", "E4-2"], ["E5-1", "E5-2"], ["T-2", "T-3"], *[["HUB:camp", x] for x in ("C1b-1", "C1c-1", "C2b-1", "C6a-1", "C6b-1", "C6c-1")], ["E6-1", "E6-2", "E6-3"], ["E6-1d", "E6-2d", "E6-3d"], ["E1-1d", "E1-2d"], ["E4-1d", "E4-2d"],
]


def load():
    cuts = {}
    for scene in ("mart", "camp"):
        f = os.path.join(LAY, f"{scene}_cuts.json")
        if os.path.exists(f):
            for c in json.load(open(f, encoding="utf-8"))["cuts"]:
                cuts[c["id"]] = c
    return cuts


POSTURE = {("stand", True): (0.21, 0.12), ("sit", True): (0.21, 0.11), ("car", True): (0.20, 0.12),
           ("stand", False): (0.27, 0.16), ("sit", False): (0.26, 0.15), ("car", False): (0.26, 0.15)}   # 보는 점 = 물건보다 3cm 위


def direction(fr):
    t = fr["target"]
    if isinstance(t, str):
        return t
    ch = fr.get("chest")
    if ch and ch.get("look", True):   # 가슴 높이를 내려다보는 자세: 실제로 보는 점을 계산
        near = ch.get("near", any(str(it["prop"]).startswith("phone_") for it in ch["items"]))
        fwd, drop = POSTURE[(ch.get("posture", "stand"), bool(near))]
        if "fwd" in ch: fwd = ch["fwd"]
        if "drop" in ch: drop = ch["drop"] - (0.03 if ch.get("look", True) else 0)
        h = [t[0] - fr["pos"][0], t[1] - fr["pos"][1]]; n = math.hypot(*h) or 1
        t = [fr["pos"][0] + h[0] / n * fwd, fr["pos"][1] + h[1] / n * fwd, fr["pos"][2] - drop]
    d = [t[i] - fr["pos"][i] for i in range(3)]
    n = math.sqrt(sum(v * v for v in d)) or 1
    return [v / n for v in d]


def compare(a, la, b, lb):
    dist = math.dist(a["pos"], b["pos"])
    da, db = direction(a), direction(b)
    if isinstance(da, str) or isinstance(db, str):
        ang = 0.0 if da == db else 90.0
    else:
        ang = math.degrees(math.acos(max(-1, min(1, sum(x * y for x, y in zip(da, db))))))
    zoom = max(la, lb) / min(la, lb)
    if dist < 0.05 and ang < 1.5 and zoom < 1.02:
        return "이어짐", ""
    if dist > 1.0 or ang > 25 or zoom >= 1.6:
        return "컷", ""
    why = []
    if 0.05 <= dist <= 1.0: why.append(f"위치 {dist:.2f}m 차이")
    if 1.5 <= ang <= 25: why.append(f"방향 {ang:.0f}도 차이")
    if 1.02 <= zoom < 1.6: why.append(f"렌즈 {la}mm → {lb}mm")
    return "어긋남", ", ".join(why)


def flow_chains():
    f = os.path.join(ROOT, "Assets", "_Project", "Data", "flow.json")
    if not os.path.exists(f):
        return []
    flow = json.load(open(f, encoding="utf-8")); out = []
    for sc in ("mart", "camp"):
        for ini in flow[sc]["initial"]:
            ap = ini["approach"]; out.append(["HUB:" + sc] + ap)
            for k in ini["tails"]:
                tail = flow[sc]["tails"][k]
                if k in ini.get("routes", {}):   # 초기 생각 × 꼬리 생각에 따로 정한 결과 컷 (12/4)
                    rest = list(ini["routes"][k])
                else:
                    rest = [c for c in tail["clips"] if c not in ap]
                    if ini.get("return") and rest and rest[0] in flow.get("hub_start", []): rest = [ini["return"]] + rest
                out.append([ap[-1]] + rest + (["K0-1"] if sc == "mart" else [tail.get("burnt", ["T-1"])[0]]))
    return out


def main():
    cuts = load(); report = {}; rows = []
    def frame(node, which):
        if node.startswith("HUB:"):
            h = HUB[node[4:]]; return h, h["lens"]
        c = cuts.get(node)
        return (c[which], c[which].get("lens", c["lens"])) if c else (None, None)   # 프레임에 lens가 있으면 그 값
    for chain in [c for c in CHAINS if not (len(c) > 1 and c[0].startswith('HUB:'))] + flow_chains():
        for a, b in zip(chain, chain[1:]):
            fa, la = frame(a, "end"); fb, lb = frame(b, "start")
            if fa is None or fb is None:
                continue
            kind, why = compare(fa, la, fb, lb)
            rows.append((a, b, kind, why))
            if not a.startswith("HUB:"):
                report.setdefault(a, []).append({"next": b.replace("HUB:mart", "허브 화면").replace("HUB:camp", "허브 화면"), "kind": kind, "why": why})
    seen = set()
    for a, b, kind, why in rows:
        if (a, b) in seen: continue
        seen.add((a, b))
        print(f"{kind:4} {a:9} → {b:9} {why}")
    bad = sorted({(a, b) for a, b, k, _ in rows if k == "어긋남"})
    print(f"\n이어짐 {len({(a,b) for a,b,k,_ in rows if k=='이어짐'})} / 컷 {len({(a,b) for a,b,k,_ in rows if k=='컷'})} / 어긋남 {len(bad)}")
    json.dump(report, open(os.path.join(LAY, "chain_report.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
