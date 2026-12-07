"""피그마(FigJam) '키 프레임 점검' 쪽에 올릴 그림과 배치표를 만든다. 올리기와 배치는 Figma MCP가 한다 (이 스크립트는 준비만).

사용:
  python Tools/figma_review_board.py            전체 그림을 JPEG(960x540)로 만들고 배치표를 씀
  python Tools/figma_review_board.py changed    지난번 올린 뒤 바뀐 그림 번호만 출력 (그 번호만 다시 올리면 됨)
  python Tools/figma_review_board.py uploaded M01 C01 ...   올린 것으로 기록 (번호 없이 쓰면 전부)

출력: Art/Renders/keyframes/figma/{번호}.jpg, Art/Renders/keyframes/figma/layout.json (구역 · 줄 · 카드 좌표와 글자), figma/uploaded.json
구역은 체험 순서대로: 시작 → 마트 입장 → 마트 초기 생각 → 마트 결과 → 계산대 · 이동 → 캠핑 도착 → 캠핑 초기 생각 → 캠핑 결과 → 고기가 탐 → 엔딩
"""
import io, json, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
J = lambda *p: os.path.join(ROOT, *p)
OUT = J("Art", "Renders", "keyframes", "figma")
ZONES = [("0 시작 · 차 안", r"^O-"), ("1 마트 입장 · 허브", r"^S"), ("2 마트 · 초기 생각 (다가가는 컷)", r"^MA-"), ("3 마트 · 결과 M1~M6", r"^M\d"),
         ("4 계산대 · 캠핑장으로 이동", r"^K[0-3]"), ("5 캠핑 도착 · 굽기 시작", r"^(K4|C0)"), ("6 캠핑 · 초기 생각 (다가가는 컷)", r"^CA-"),
         ("7 캠핑 · 결과 C1~C6", r"^C\d"), ("8 고기가 탐", r"^T-"), ("9 엔딩 E1~E6", r"^E")]
CW, CH, GAP, LAB, PER_ROW = 480, 270, 36, 76, 6     # 카드 크기, 간격, 글자 높이, 한 줄에 몇 장
PAD, HEAD = 60, 150                                  # 구역 안 여백, 구역 제목 높이


def frames():
    m = json.load(io.open(J("Art", "Renders", "keyframes", "manifest.json"), encoding="utf-8"))["frames"]
    order = {}
    for sc in ("mart", "camp"):
        for c in json.load(io.open(J("Art", "Blender", "layout", f"{sc}_cuts.json"), encoding="utf-8"))["cuts"]:
            order.setdefault(c["id"], len(order))
    return sorted(m, key=lambda f: (order.get(f["cut"], 999), f["which"] != "start"))


def pending():
    sys.path.insert(0, J("Tools"))
    import video_run
    return video_run.pending_numbers()


def source(f):
    """올릴 그림: 스타일 그림이 있으면 그것, 없으면 색 콘티."""
    p = J(f["save"])
    return (p, True) if os.path.exists(p) else (J("Art", "Renders", "conti", f"{f['cut']}_{f['which']}.png"), False)


def build():
    from PIL import Image
    os.makedirs(OUT, exist_ok=True)
    pend = pending()
    zones = [{"title": t, "rows": {}} for t, _ in ZONES]
    for f in frames():
        zi = next((i for i, (_, rx) in enumerate(ZONES) if re.match(rx, f["cut"])), None)
        if zi is None:
            continue
        src, styled = source(f)
        Image.open(src).convert("RGB").resize((960, 540), Image.LANCZOS).save(os.path.join(OUT, f["no"] + ".jpg"), quality=86)
        sub = re.match(r"^([MCE]\d)", f["cut"])
        row = sub.group(1) if sub and zi in (3, 7, 9) else ""
        state = "그림 없음 (콘티)" if not styled else "다시 뽑는 중" if f["no"] in pend else "확인 대기"
        uses = sorted({u.split()[0] for u in f["uses"]} - {f["cut"]})
        zones[zi]["rows"].setdefault(row, []).append({
            "no": f["no"], "cut": f["cut"], "which": "시작" if f["which"] == "start" else "끝", "state": state,
            "label": f"{f['no']} · {f['cut']} {'시작' if f['which'] == 'start' else '끝'}  [{state}]\n{f.get('title', '')}" + (f"\n함께 쓰는 컷: {' '.join(uses[:8])}" if uses else ""),
            "mtime": os.path.getmtime(src)})
    y = 0
    out = []
    for z in zones:
        cards, cy = [], HEAD
        for row, items in z["rows"].items():
            for k in range(0, len(items), PER_ROW):
                for i, it in enumerate(items[k:k + PER_ROW]):
                    cards.append(dict(it, x=PAD + (160 if row else 0) + i * (CW + GAP), y=cy, row=row if k == 0 and i == 0 else ""))
                cy += CH + LAB + GAP
        w = PAD * 2 + 160 + PER_ROW * (CW + GAP)
        out.append({"title": z["title"], "x": 0, "y": y, "w": w, "h": cy + PAD, "cards": cards})
        y += cy + PAD + 200
    json.dump({"card": [CW, CH], "zones": out}, io.open(os.path.join(OUT, "layout.json"), "w", encoding="utf-8", newline="\n"), ensure_ascii=False, indent=1)
    n = sum(len(z["cards"]) for z in out)
    print(f"구역 {len(out)} · 그림 {n}장 → {OUT}")
    for z in out:
        print(f"  {z['title']}: {len(z['cards'])}장")


def state_file():
    p = os.path.join(OUT, "uploaded.json")
    return p, (json.load(io.open(p, encoding="utf-8")) if os.path.exists(p) else {})


def changed():
    _, up = state_file()
    lay = json.load(io.open(os.path.join(OUT, "layout.json"), encoding="utf-8"))
    return [c["no"] for z in lay["zones"] for c in z["cards"] if abs(up.get(c["no"], {}).get("mtime", 0) - c["mtime"]) > 1 or up.get(c["no"], {}).get("state") != c["state"]]


if __name__ == "__main__":
    a = sys.argv[1:]
    if not a:
        build()
    elif a[0] == "changed":
        build(); print(" ".join(changed()))
    elif a[0] == "uploaded":
        p, up = state_file()
        lay = json.load(io.open(os.path.join(OUT, "layout.json"), encoding="utf-8"))
        for z in lay["zones"]:
            for c in z["cards"]:
                if len(a) == 1 or c["no"] in a[1:]:
                    up[c["no"]] = {"mtime": c["mtime"], "state": c["state"]}
        json.dump(up, io.open(p, "w", encoding="utf-8", newline="\n"), ensure_ascii=False, indent=1)
        print("기록", len(up))
