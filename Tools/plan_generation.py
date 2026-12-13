"""뽑기 계획 (12/11): 컷마다 '지금 Kling으로 뽑을 수 있는지' 나눈다.

사용자 결정 (12/11): 쉬운 컷은 Kling 편집으로 먼저 뽑는다. 디자인(스타일 그림 · 문장)만 맞추고, 색은 후편집으로 맞추고,
컷 사이는 눈 깜빡임으로 넘겨 이음새를 숨긴다. 어려운 컷(손이 물건을 다루거나 사람이 크게 나옴)만 따로 방법을 정한다.

등급
  A  지금 뽑기: 손에 든 물건 없음(카트 손잡이는 괜찮음) · 사람이 따로 움직이는 연기 없음. 사람은 서 있기만 하면 시트로 맞춤
  B  손 주의: 손이 물건을 들거나 다룸 (손 모양이 잘 나오는지 시험 뒤)
  C  사람 연기: 친구 · 직원이 키로 움직임 (actors). 영상 모델이 움직임을 따라가는지 시험 뒤
  P  폰 그림: 영상 없이 폰 근접 그림 + Unity (뽑지 않음)
  -  흐름에서 안 쓰는 컷

  python Tools/plan_generation.py mart
결과: Docs/GEN_PLAN_<장면>.md, Art/Blender/previz/<장면>_gen_plan.json
"""
import json, os, re, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
KLING_PER_S = 16 / 8.5   # pro 기준 실제 견적 (12/10)


def main(scene):
    tab = json.load(open(os.path.join(ROOT, "Art", "Blender", "previz", f"{scene}_previz_cuts.json"), encoding="utf-8"))
    cuts = {c["id"]: c for c in json.load(open(os.path.join(ROOT, "Art", "Blender", "layout", f"{scene}_cuts.json"), encoding="utf-8"))["cuts"]}
    flow = json.load(open(os.path.join(ROOT, "Assets", "_Project", "Data", "flow.json"), encoding="utf-8"))
    flow_txt = json.dumps({k: v for k, v in flow.items() if k not in ("lines", "seams", "phone_track")} | {"mart": {k: v for k, v in flow["mart"].items() if k != "keep_numbers"}}, ensure_ascii=False)
    used = set(re.findall(r'"([A-Z][A-Za-z0-9]*-[0-9A-Za-z]+)"', flow_txt))
    ppl = json.load(open(os.path.join(ROOT, "Art", "Renders", "paths", f"{scene}_people.json"), encoding="utf-8"))["people"]
    groups = json.load(open(os.path.join(ROOT, "Art", "Blender", "previz", f"{scene}_oneshot_groups.json"), encoding="utf-8"))
    gof = {c: i for i, g in enumerate(groups) for c in g["cuts"]}
    rows = []
    for t in tab:
        cid = t["cut"]; c = cuts.get(cid, {})
        big = sorted(((v["cuts"][cid]["max_h"], n) for n, v in ppl.items() if cid in v["cuts"]), reverse=True)
        maxh = big[0][0] if big else 0.0
        held = any(fr.get("held") or (fr.get("chest") or {}).get("items") for fr in (c.get("start") or {}, c.get("end") or {}) if isinstance(fr, dict))
        why = []
        if cid not in used and not cid.startswith(("S0", "S1")):
            g = "-"
        elif c.get("kind") == "phone":
            g = "P"
        else:
            if held: why.append("손에 물건")
            act = bool(c.get("actors"))
            if act: why.append("사람 연기(" + ", ".join(a["obj"].replace("CHR_", "") for a in c["actors"] if a["obj"].startswith("CHR_") and not a["obj"].endswith("_ik")) + ")")
            if big and maxh >= 0.15: why.append(f"보이는 사람 {big[0][1].replace('CHR_', '')} {int(maxh * 100)}%")
            g = "B" if held else ("C" if act else "A")
            if held and act: g = "B+C"
        rows.append({"cut": cid, "grade": g, "sec": t["sec"], "group": gof.get(cid), "why": ", ".join(why), "note": (c.get("title") or t.get("note") or "")[:40]})
    json.dump(rows, open(os.path.join(ROOT, "Art", "Blender", "previz", f"{scene}_gen_plan.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)

    def tot(gs): return sum(r["sec"] for r in rows if r["grade"] in gs)
    lines = [f"# {scene} 뽑기 계획 (12/11, `Tools/plan_generation.py`로 다시 만듦)", "",
             "쉬운 컷은 Kling 편집으로 먼저 뽑고, 색은 후편집으로 맞추고, 컷 사이는 눈 깜빡임으로 넘긴다 (사용자 12/11).", "",
             "| 등급 | 뜻 | 컷 | 초 | Kling 어림 크레딧 |", "|---|---|---|---|---|"]
    for g, m in (("A", "지금 뽑기"), ("B", "손 주의"), ("C", "사람 연기"), ("B+C", "손 + 사람"), ("P", "폰 그림 (안 뽑음)"), ("-", "흐름에서 안 씀")):
        n = sum(1 for r in rows if r["grade"] == g); s = tot([g])
        lines.append(f"| {g} | {m} | {n} | {s:.1f} | {'' if g in ('P', '-') else round(s * KLING_PER_S)} |")
    lines += ["", "## 컷 목록 (타임라인 순서, 같은 묶음 번호 = 이어지는 컷)", "", "| 컷 | 등급 | 초 | 묶음 | 이유 | 내용 |", "|---|---|---|---|---|---|"]
    for r in rows:
        lines.append(f"| {r['cut']} | {r['grade']} | {r['sec']} | {r['group']} | {r['why']} | {r['note']} |")
    out = os.path.join(ROOT, "Docs", f"GEN_PLAN_{scene}.md")
    open(out, "w", encoding="utf-8").write("\n".join(lines) + "\n")
    for g in ("A", "B", "C", "B+C", "P", "-"):
        print(g, sum(1 for r in rows if r["grade"] == g), "컷", round(tot([g]), 1), "초")
    print("→", out)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "mart")
