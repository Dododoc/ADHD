"""생성 배치 검수 페이지: 회색 렌더와 생성 그림을 나란히, 같은 샷의 시작·끝을 나란히 놓는다.

사용: python Tools/build_batch_compare.py [results.json] [out.html]
기본값: Art/Renders/keyframes/production_batch1_results.json → production_batch1_compare.html
검수 판정은 아래 VERDICT에 적는다 (이미지 도구가 만든 results.json은 건드리지 않는다).
"""
import html
import io
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
KF = os.path.join(ROOT, "Art", "Renders", "keyframes")
src = sys.argv[1] if len(sys.argv) > 1 else os.path.join(KF, "production_batch1_results.json")
out = sys.argv[2] if len(sys.argv) > 2 else os.path.join(KF, "production_batch1_compare.html")

# 번호: (판정, 메모). 판정 = ok / redo / note
VERDICTS = {"production_batch1_results.json": {
    "C03": ("ok", "첫 시도는 없던 차 창틀이 생기고 고양이 몸 전체가 보여 다시 뽑음 (batch1_fix.md). 다시 뽑은 그림은 C04보다 파래서 "
                  "화이트밸런스만 맞춤 (R×1.079 · G×1.006 · B×0.940). 원본은 C03_O-4_start_raw.png"),
    "C05": ("note", "회색 렌더의 어두운 천장 자리에 노을 창밖 띠가 조금 생김. 다음 장면과 이어지고 위쪽이 대부분 어두워 그대로 둠"),
    "C02": ("note", "회색 렌더의 손은 왼쪽 아래지만 프롬프트대로 오른손으로 고침. 폰 위치 · 크기는 같음"),
}, "production_batch2_results.json": {   # 11/28 물체 점검 뒤 다시 뽑은 19장 (이전 그림 = *_b1.png)
    "M29": ("ok", "배경 캔까지 고양이 얼굴이 생겨 편집했으나, 냉장고 자체(떠 있는 짧은 손잡이 · 깊이 12cm)를 Blender에서 다시 만들고 새로 생성 (regen_M29_M30.md). 유리문 · 긴 손잡이 · 깊은 선반, 고양이 캔은 가운데 한 줄"),
    "M30": ("ok", "M29와 같이 새 냉장고로 다시 생성. 손에 든 고양이 캔, 배경 캔은 무늬 없음"),
    "M32": ("note", "계산원은 옆모습, 얼굴 세부 없음 (확대 확인)"),
    "C06": ("note", "사이드미러 없음. 위 흰 띠 = 차 지붕 안쪽, 왼쪽 아래 = 문 안쪽 테두리"),
}, "production_batch3_results.json": {   # 11/28 마트 나머지 26장
    "M06": ("ok", "첫 그림은 폰 오른쪽에 회색 막대 + 빨간 끝마개가 떠 있었음 → 편집으로 지움, 손잡이는 아래쪽 빨간 막대로 이어짐 (regen_batch3.md, 이전 = _b1)"),
    "M37": ("ok", "첫 그림은 캔 가운데 남색 띠로 M30과 달랐음 → M30을 첨부해 편집, 위아래 남색 띠 + 큰 고양이 얼굴 + 점 두 개로 맞춤 (regen_batch3.md, 이전 = _b1)"),
    "M08": ("note", "정육 직원은 등만 보임 (확대 확인)"),
    "M09": ("note", "시식대 직원 옆 · 뒷모습, 눈 · 입 없음 (확대 확인)"),
    "M11": ("note", "오른쪽 시식대 직원 뒷모습 (확대 확인)"),
    "M22": ("note", "국물이 M19~M21보다 조금 붉고 고명이 완두콩처럼 작음. 다른 샷의 시작이라 그대로 둠"),
    "M24": ("note", "멀리 있는 손님 · 직원 모두 등 (확대 확인)"),
    "M39": ("note", "계산원 옆모습, 얼굴 세부 없음 (확대 확인)"),
}, "production_batch4_results.json": {   # 11/28 캠핑 둘러보기 · 탄 고기 19장
    "C22": ("note", "옆 사이트 가족 · 친구 모두 뒷모습 (확대 확인)"),
    "C26": ("note", "남자 친구는 고개 숙인 뒷모습, 여자 친구는 뒤에서 본 볼 선만 보이고 눈 · 입 없음 (확대 확인). 텐트 앞 운동화 · 스피커 고리 끈이 그려짐"),
    "C27": ("note", "스피커(검은 원통 + 고리 끈)가 상자 앞에 보임. 얼굴 없음 (확대 확인)"),
    "C28": ("note", "친구 · 옆 사이트 사람 모두 뒷모습 (확대 확인)"),
    "C29": ("note", "탄 고기 색이 C30 · C31과 같음"),
}, "production_batch5_results.json": {   # 11/29 캠핑 엔딩 30장
    "C45": ("ok", "첫 그림은 식탁의 라면 봉지가 빠져 같은 샷의 끝 C46과 달랐음 → 편집으로 봉지만 추가 (regen_batch5.md, 이전 = _b1). 봉지 아래 끝이 그릴 테두리에 살짝 겹쳐 보이지만 화면 맨 아래라 그대로 둠"),
    "C39": ("note", "회색 렌더보다 아래가 조금 잘려 라면 봉지가 화면 밖. C40에서는 보임 (카메라가 내려가며 드러남). 친구 둘은 뒷모습 (확대 확인)"),
    "C38": ("note", "라면 봉지는 접시 앞에 주황 판으로만 보임 (그릴 테두리에 반쯤 가림)"),
    "C40": ("note", "라면 봉지 = 주황 + 가운데 옅은 타원, C46과 같음. 도구가 빠진 봉지를 보정해 저장"),
    "C36": ("note", "폰 화면은 어두운 빈 화면 (도구가 보정)"),
    "C43": ("note", "조리대 위 스피커가 흰 원통으로 그려짐 (C39 · C45는 검은 원통). 화면에서 아주 작고 샷이 달라 그대로 둠"),
    "C44": ("note", "C43과 같은 샷, 스피커 자리에 흰 원통 + 검은 컵. 친구 둘 뒷모습 (확대 확인)"),
    "C46": ("note", "옆 사이트 사람 다섯 모두 뒷모습 (확대 확인). 라면 봉지 글자 모양은 도구가 지움"),
    "C48": ("note", "첫 시도는 시작 컷 구도가 복제돼 도구가 다시 뽑음. 캔 디자인은 C47과 같음"),
    "C54": ("note", "코펠(물 + 접이 손잡이)이 그릴 왼쪽, 삼겹살 세 줄은 오른쪽 · 앞으로 밀림. 11/28 Blender 수정대로"),
    "C56": ("note", "고양이 캔 아래 무늬가 발자국 대신 점 두 개 (M30 · M37과 같은 쪽). C57은 발자국"),
    "C57": ("note", "여자 친구는 뒤에서 본 볼 선만, 멀리 아이는 뒷모습 (확대 확인)"),
    "C60": ("note", "바닥 얼룩이 색 콘티와 같은 모양 · 색으로 그려짐, 오른쪽 아래는 구겨진 냅킨"),
}}
VERDICT = VERDICTS.get(os.path.basename(src), {})

d = json.load(io.open(src, encoding="utf-8"))
frames = d["frames"]
rel = lambda p: os.path.relpath(os.path.join(ROOT, p), os.path.dirname(out)).replace("\\", "/")
esc = html.escape

import re
TITLE = (re.search(r"batch(\d+)", os.path.basename(src)) or [0, "1"])[1] + "차"
LABEL = {"ok": "통과", "redo": "다시 뽑기", "note": "참고"}
cards = []
for f in frames:
    v, memo = VERDICT.get(f["no"], ("ok", ""))
    notes = "".join(f"<li>{esc(n)}</li>" for n in (f.get("review_notes") or f.get("notes") or []))
    atts = [a for a in (f.get("attempts") if isinstance(f.get("attempts"), list) else []) if a.get("file") and os.path.exists(os.path.join(ROOT, a["file"]))]
    outside = [a for a in (f.get("attempts") if isinstance(f.get("attempts"), list) else []) if not a.get("file") and a.get("reason")]   # 저장소 밖에 남은 이전 시도는 이유만
    if f.get("backup") and not os.path.exists(os.path.join(ROOT, f["backup"])):   # 정리로 지운 이전 그림은 칸을 빼고 그림
        f = {**f, "backup": None}
    att = "".join(f'<li>이전 시도: <a href="{rel(a["file"])}">{esc(os.path.basename(a["file"]))}</a></li>' for a in atts)
    att += "".join(f'<li>버린 시도: {esc(a["reason"])}</li>' for a in outside)
    cards.append(f"""<article id="{f['no']}" class="{v}">
<h2>{f['no']} · {esc(f['cut'])} {f['which']} <span class="tag">{LABEL[v]}</span> <small>{'1차' if f.get('role') == 'primary' else '참조'}</small></h2>
<p>{esc(f['title'])}</p>
<div class="pair{' three' if f.get('backup') else ''}"><figure><figcaption>회색 렌더</figcaption><img loading="lazy" src="{rel(f['grey'])}"></figure>
{f'<figure><figcaption>이전</figcaption><img loading="lazy" src="{rel(f["backup"])}"></figure>' if f.get('backup') else ''}
<figure><figcaption>생성 ({f.get('actual_width') or f.get('width')}×{f.get('actual_height') or f.get('height')})</figcaption><a href="{rel(f['save'])}"><img loading="lazy" src="{rel(f['save'])}"></a></figure></div>
{f'<p class="memo">{esc(memo)}</p>' if memo else ''}<ul>{notes}{att}</ul></article>""")

# 같은 샷의 시작 · 끝
by = {}
for f in frames:
    by.setdefault((f["scene"], f["cut"]), {})[f["which"]] = f
chains = []
for (scene, cut), w in by.items():
    if "start" in w and "end" in w:
        s, e = w["start"], w["end"]
        chains.append(f"""<article><h2>{esc(cut)} · {s['no']} → {e['no']}</h2>
<div class="pair"><figure><figcaption>시작</figcaption><img loading="lazy" src="{rel(s['save'])}"></figure>
<figure><figcaption>끝</figcaption><img loading="lazy" src="{rel(e['save'])}"></figure></div></article>""")

n = {k: sum(1 for f in frames if VERDICT.get(f["no"], ("ok",))[0] == k) for k in LABEL}
nav = "".join(f'<a href="#{f["no"]}" class="{VERDICT.get(f["no"], ("ok",))[0]}">{f["no"]}</a>' for f in frames)
page = f"""<!doctype html><html lang="ko"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>{TITLE} 배치 비교</title><style>
*{{box-sizing:border-box}}body{{margin:0;font:15px/1.6 'Malgun Gothic',sans-serif;background:#F4F2EE;color:#1E2129}}
header{{background:#0B0D14;color:#F4F2EE;padding:24px 20px}}h1{{font-size:24px;margin:0 0 8px}}h2{{font-size:19px;margin:0 0 4px}}
main{{max-width:1520px;padding:20px;margin:auto}}article{{background:#fff;border-radius:10px;padding:18px;margin-bottom:20px;border-left:6px solid #7a9a6a}}
article.redo{{border-left-color:#c0392b}}article.note{{border-left-color:#d08a2e}}
.pair{{display:grid;grid-template-columns:1fr 1fr;gap:14px}}.pair.three{{grid-template-columns:1fr 1fr 1fr}}figure{{margin:0}}figcaption{{font-weight:bold;margin-bottom:4px}}
img{{width:100%;height:auto;display:block;border-radius:4px;background:#0B0D14}}.tag{{font-size:13px;padding:2px 8px;border-radius:10px;background:#e6efe0}}
.redo .tag{{background:#f6d5d1}}.note .tag{{background:#f7e4c8}}small{{color:#777;font-weight:normal}}.memo{{border-left:4px solid #b56b34;padding-left:12px}}
nav{{display:flex;flex-wrap:wrap;gap:8px;margin-top:10px}}nav a{{color:#f5c18d;text-decoration:none}}nav a.redo{{color:#ff8a7a;font-weight:bold}}
h3{{margin:30px 0 12px}}@media(max-width:800px){{.pair{{grid-template-columns:1fr}}}}</style>
<header><h1>{TITLE} 배치 비교: 회색 렌더 ↔ 생성</h1>
<p>{esc(d.get('date', ''))} · {len(frames)}장 · 통과 {n['ok']} · 참고 {n['note']} · 다시 뽑기 {n['redo']}</p><nav>{nav} <a href="#chain">샷 이어짐 ↓</a></nav></header>
<main>{''.join(cards)}<h3 id="chain">같은 샷의 시작 → 끝</h3>{''.join(chains)}</main></html>"""
io.open(out, "w", encoding="utf-8", newline="\n").write(page)
print("ok", out, len(frames), "frames", len(chains), "chains", n)
