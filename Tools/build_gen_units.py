"""생성 단위 표 (12/11): 렌더(컷 단위)를 Higgsfield에 넣을 길이로 붙이거나 나눈다.

  python Tools/build_gen_units.py [mart|camp]
결과: Art/Blender/previz/<장면>_gen_units.json, Docs/GEN_UNITS_<장면>.md

규칙
- 생성할 컷만(등급 A · B · C · B+C). P · - 컷이 끼면 거기서 끊음
- 화면이 이어지는 컷(mart_oneshot_groups.json)끼리 15초까지 붙임
- 한 컷이 20초를 넘으면 13초 안팎으로 똑같이 나눔 (길면 렌더 · 문장을 덜 따름)
- 4초보다 짧으면 4초로 뽑고 잘라 씀 (모델 최소 4초)
- 모델: 사람이 손에 물건을 다루거나(B) 어려운 컷(C)은 Seedance 2.5 480p 초안(3/초), 나머지(A)는 2.5 Flash 480p(2.5/초)
"""
import json, math, os, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
P = lambda *a: os.path.join(ROOT, *a)
SC = sys.argv[1] if len(sys.argv) > 1 else "mart"
plan = {x["cut"]: x for x in json.load(open(P(f"Art/Blender/previz/{SC}_gen_plan.json"), encoding="utf-8"))}
groups = json.load(open(P(f"Art/Blender/previz/{SC}_oneshot_groups.json"), encoding="utf-8"))
GEN = {"A", "B", "C", "B+C"}
MOCAP = {"M5-2k", "S1-3", "K2-1", "K2-1a", "K2-1k", "K2-1m", "K2-1n", "K3-1a", "K3-1k", "K3-1m", "K3-1n"}
DONE = {"S1-1": "Flash 완료", "MA-1": "Flash 완료", "MA-3": "Flash 완료", "M2-1": "Flash 완료(직원 굳음)"}
DROP = {"M1-3w"}
PACK, LONG, PIECE = 15.0, 20.0, 13.0   # 12/11 저녁 (사용자: 5초마다 스타일이 바뀜 → 붙일 수 있는 건 붙임). 모델은 4~30초, 길수록 렌더를 덜 따라 15초 안팎
# 분기 줄이기 (12/11 사용자 결정): 움직임이 같고 카트 속만 다른 컷은 대표 하나만 뽑아 같이 씀
SHARE = {"K1-1a": "K1-1", "K1-1k": "K1-1", "K1-1m": "K1-1", "K1-1n": "K1-1",
         "K2h-1m": "K2h-1", "K2h-1n": "K2h-1", "K2f-1m": "K2f-1", "K2f-1n": "K2f-1",
         "MA-2r": "M3-2"}   # 12/11 저녁: 렌더가 같은 장면 (폰을 넣고 고개를 듦)
# 카트 속 정지 그림은 영상이 아니라 앞 영상 마지막 프레임 / ChatGPT 그림
STILL = {"K2a-1", "K2b-1", "K2d-1", "K2e-1", "K2k-1"}
# 폰만 든 손(물건 없음)은 Flash로 (PRODUCTION_RUN_mart.md 모델 표)
PHONE = {"K0b-1", "K0c-1", "K0d-1", "K0e-1", "K0f-1", "K0g-1", "K0h-1", "K0i-1", "K0j-1",
         "MA-2r", "MA-5r", "MA-6r", "M3-2", "M3-2p", "M4-2t", "M4-2p", "K1-1"}

KEEP_TOGETHER, DRESS = set(), set()
if SC != "mart":
    MOCAP, DONE, DROP, SHARE, STILL, PHONE = set(), {}, set(), {}, set(), set()
if SC == "camp":
    # 12/11 밤: 가까운 정지 그림 + Unity 흔들림 컷(kind insert)은 영상으로 뽑지 않음 (사용자: E1-2 시점이 사람 같지 않음)
    STILL = {"E1-2", "E1-2d", "T-2", "E4-1", "E4-1d", "E4-2", "E4-2d"}
    # 화면 비교로는 '이어짐'이 안 잡히지만(문이 열리고 닫힘) 실제로 이어지는 컷: 한 번에 뽑음 (사용자: 차 쪽에서 끊기고 차 안에서 끊김)
    CHAIN = [["K3-1b", "K3-1c"], ["K3-2", "K3-2s"]]
    # 12/13: 컷이 길어져(K3-1c 9 → 13.5초) 15초를 넘어도 이 묶음은 20초까지 한 번에 뽑음 (끊지 않기로 한 묶음. 모델은 4~30초를 받음, 15초는 우리 규칙)
    KEEP_TOGETHER = {c for ch in CHAIN for c in ch}
    # 12/13 사용자 결정: K3-1b + K3-1c(19초)는 둘로 나눠 뽑음. 위험한 부분(친구 · 트렁크)이 K3-1b에 몰려 있어 6초로 먼저 시험하고,
    #   이음매는 문 앞에 서 있는 순간(화면이 거의 멈춤)이라 K3-1b의 마지막 프레임을 K3-1c의 시작 그림으로 넣어 맞춤
    KEEP_TOGETHER -= {"K3-1b", "K3-1c"}
    # 12/13: 다시 안 나오는 곳이라 생성 때 주변을 꾸미는 컷(gen_prompt_camp.py의 ENV). Flash는 렌더의 평평한 면을 그대로 따라서 2.5로 뽑음
    DRESS = {"O-2", "O-4"}
    for ch in CHAIN:
        gs = [g for g in groups if any(c in g["cuts"] for c in ch)]
        if len(gs) > 1:
            merged = {"cuts": [c for g in gs for c in g["cuts"]]}
            groups = [g for g in groups if g not in gs]
            groups.insert(0, merged)
    groups.sort(key=lambda g: min(list(plan).index(c) if c in plan else 9999 for c in g["cuts"]))

units = []
for g in groups:
    run = []
    for c in g["cuts"] + [None]:
        ok = c and plan.get(c, {}).get("grade") in GEN and c not in DROP and c not in DONE and c not in SHARE and c not in STILL
        if ok:
            run.append(c); continue
        # run 끝 → 묶기
        cur, t = [], 0.0
        for k in run:
            s = plan[k]["sec"]
            if s > LONG:
                if cur: units.append(cur); cur, t = [], 0.0
                n = math.ceil(s / PIECE)
                for i in range(n): units.append([(k, i + 1, n)])
                continue
            if cur and t + s > (LONG if cur[0][0] in KEEP_TOGETHER and k in KEEP_TOGETHER else PACK):
                units.append(cur); cur, t = [], 0.0
            cur.append((k, 1, 1)); t += s
        if cur: units.append(cur)
        run = []

rows, tot = [], {"flash": 0, "sd25": 0}
for u in units:
    cuts = [k for k, _, _ in u]
    sec = sum(plan[k]["sec"] / n for k, _, n in u)
    gen = max(4, math.ceil(sec))
    hard = any((plan[k]["grade"] != "A" and k not in PHONE) or k in DRESS for k in cuts)
    model = "sd25" if hard else "flash"
    cost = gen * (3 if hard else 2.5)
    name = " + ".join(k if n == 1 else f"{k} ({i}/{n})" for k, i, n in u)
    if any(k in MOCAP for k in cuts): st = "폰 다시 찍기 뒤 렌더"
    elif all(k in DONE for k in cuts): st = " · ".join(DONE[k] for k in cuts)
    else: st = "기둥 렌더 기다림"
    uid = "+".join(k if n == 1 else f"{k}_p{i}of{n}" for k, i, n in u)
    rows.append({"id": uid, "parts": [[k, i, n] for k, i, n in u], "unit": name, "cuts": cuts, "sec": round(sec, 1), "gen_sec": gen, "model": model, "cost": cost, "status": st,
                 "grades": [plan[k]["grade"] for k in cuts]})
    if not st.startswith("Flash"): tot[model] += cost

json.dump(rows, open(P(f"Art/Blender/previz/{SC}_gen_units.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
md = [f"# {SC} 생성 단위 (12/11, `Tools/build_gen_units.py`가 만듦 — 손으로 고치지 말 것)", "",
      "규칙은 스크립트 맨 위 설명. 모델: flash = Seedance 2.5 Flash 480p(2.5/초), sd25 = Seedance 2.5 480p 초안(3/초).", "",
      "| # | 단위 | 등급 | 길이 | 뽑을 초 | 모델 | 크레딧 | 상태 |", "|---|---|---|---|---|---|---|---|"]
for i, r in enumerate(rows, 1):
    md.append(f"| {i} | {r['unit']} | {','.join(r['grades'])} | {r['sec']} | {r['gen_sec']} | {r['model']} | {r['cost']:g} | {r['status']} |")
left = sum(1 for r in rows if not r["status"].startswith("Flash"))
md += ["", "대표 컷을 같이 씀: " + " · ".join(f"{k} ← {v}" for k, v in SHARE.items()), "", "정지 그림(영상 안 뽑음): " + " · ".join(sorted(STILL)), "", "이미 뽑음: " + " · ".join(f"{k} {v}" for k, v in DONE.items()), "", f"남은 단위 {left}개 · 예상 flash {tot['flash']:g} + sd25 {tot['sd25']:g} = **{tot['flash'] + tot['sd25']:g}크레딧** (다시 뽑기 제외)"]
open(P(f"Docs/GEN_UNITS_{SC}.md"), "w", encoding="utf-8").write("\n".join(md) + "\n")
print(len(rows), "units, left", left, tot)
