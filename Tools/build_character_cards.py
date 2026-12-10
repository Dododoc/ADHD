"""인물 시트 ChatGPT 카드 (12/9). 결과: Art/Concept/characters/cards_1209.html

첨부: 1) 비주얼 사진 kv_2.png (스타일) 2) Blender 앞 · 3/4 · 옆 · 뒤 렌더 (Tools/blender_people_turnaround.py, 12/9부터 어른은 같은 옷의 선 자세 복사본)
규칙 (Docs/PIPELINE_NOW.md): 옷 · 머리 · 체형 · 색은 Blender 렌더 그대로 (영상은 렌더를 따라가므로 시트가 렌더와 다르면 영상 중에 바뀜).
시트가 더하는 것은 얼굴과 스타일뿐.
"""
import html, json, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Art", "Concept", "characters")
people_n = {}
for s in ("mart", "camp"):
    p = os.path.join(ROOT, "Art", "Renders", "paths", f"{s}_people.json")
    if os.path.exists(p):
        for k, v in json.load(open(p, encoding="utf-8"))["people"].items(): people_n[k] = v["n_cuts"]
people_n["CHR_friend_b"] = people_n.get("CHR_friend_b", 0) + people_n.get("VAR_fsit", 0) + people_n.get("VAR_freach", 0)
people_n["CHR_friend"] = people_n.get("CHR_friend", 0) + people_n.get("CHR_friend_minsu", 0)   # 마트 친구 = 민수 (12/9)

# (id, 이름, 장소, 역할, 얼굴 문장)
P = [
    ("CHR_friend_b", "친구 B (초록 윗옷)", "캠핑", "조리대 옆 친구. T-3에서 내 식탁까지 걸어오고, 엔딩에서는 식탁 건너편 · 내 옆자리에 앉음 (VAR_fsit · fside · freach도 같은 사람)",
     "Korean woman in her early 20s, a close friend of the viewer, warm and lively, dark hair in a ponytail as in Image 2"),
    ("CHR_friend_c", "친구 C (짙은 빨강 티)", "캠핑", "캠핑 친구 (12/9 민수와 겹치지 않게 윗옷을 짙은 빨강으로)",
     "Korean man in his early 20s, a close friend of the viewer, easygoing and friendly, short black hair as in Image 2"),
    ("CHR_friend", "민수 (마트 친구 = 캠핑 민수)", "마트 · 캠핑", "같이 장 보는 친구이자 전화 건 친구(화면 이름 '민수'). 캠핑에서는 조리대에서 상자를 뒤지는 사람. 12/9 두 장소 옷을 같게 맞춤 (캠핑 CHR_friend_minsu도 이 시트)",
     "Korean man in his early 20s, a close friend of the viewer, easygoing and friendly, short black hair as in Image 2"),
    ("CHR_staff_butcher", "정육 점원", "마트", "정육 쇼케이스 뒤 직원. 앞모습으로 일하는 중",
     "Korean man in his late 20s, a supermarket butcher-counter clerk, polite and focused, short black hair as in Image 2"),
    ("CHR_staff_cashier", "계산원", "마트", "계산대 직원",
     "Korean woman in her 30s, a supermarket cashier, kind and tired at the end of the day, dark hair as in Image 2"),
    ("CHR_staff_sample", "시식 직원", "마트", "라면 시식대 직원",
     "Korean woman in her 20s, a supermarket food-sampling staff member, cheerful, dark hair in a ponytail as in Image 2"),
    ("CHR_shopper_toy", "장난감 코너 손님", "마트", "장난감 섬 근처 손님",
     "Korean man in his 30s, an ordinary shopper, neutral expression, short black hair as in Image 2"),
    ("CHR_shopper_wall", "벽 쪽 손님", "마트", "벽 진열대 앞 손님",
     "Korean woman in her 20s, an ordinary shopper, neutral expression, long straight black hair as in Image 2"),
    ("CHR_shopper_queue", "줄 선 손님", "마트", "계산 줄에 선 손님",
     "Korean man in his 40s, an ordinary shopper, neutral expression, short black hair as in Image 2"),
    ("CHR_shopper_fridge", "냉장고 앞 손님", "마트", "냉장고 문을 여는 손님",
     "Korean woman in her 30s, an ordinary shopper, neutral expression, shoulder-length dark hair as in Image 2"),
    ("CHR_nfam0_adult", "옆 사이트 가족 어른", "캠핑", "옆 사이트에서 접시를 놓는 어른",
     "Korean woman in her late 30s, a parent at the next campsite, relaxed and friendly, short dark hair as in Image 2"),
    ("CHR_nfam0_kid", "옆 사이트 아이", "캠핑", "옆 사이트 아이",
     "Korean girl about 6 years old, playful, dark hair in a ponytail as in Image 2"),
    ("CHR_nfam1_dad", "다른 가족 아빠", "캠핑", "먼 사이트 가족",
     "Korean man in his late 30s, a father at a nearby campsite, relaxed, short black hair as in Image 2"),
    ("CHR_nfam1_mom", "다른 가족 엄마", "캠핑", "먼 사이트 가족",
     "Korean woman in her late 30s, a mother at a nearby campsite, relaxed, dark hair in a ponytail as in Image 2"),
    ("CHR_nfam1_kid", "다른 가족 아이", "캠핑", "먼 사이트 가족",
     "Korean boy about 7 years old, curious, short black hair as in Image 2"),
]

PROMPT = """Make a character reference sheet for an animated short film.

Image 1 is the art style to copy exactly: clean low-poly 3D look with flat color planes, no outlines, no texture noise, soft warm light, muted colors.
Image 2 is the 3D model of this person in four views (front, three-quarter, side, back). Keep exactly from Image 2: body shape and height, hairstyle, every clothing piece and its color, shoes. Do not add or remove any clothing, accessory, bag, hat, apron or logo.

Person: {face}. Natural, calm expression. A simple low-poly face that fits the style of Image 1, with clear and consistent features: the same face in every view.

Layout, 16:9: plain medium-grey background, even soft studio light (not the dark store lighting) so the colors read clearly.
Top row: full body, front / three-quarter / side / back, relaxed standing pose, arms down.
Bottom row: head close-ups, front / three-quarter / side.
No text, no labels, no numbers."""

css = """:root{--bg:#f6f5f2;--card:#fff;--ink:#1d2433;--sub:#5d6677;--line:#dcdad3;--acc:#c8621e;--code:#f0eee8}
@media (prefers-color-scheme:dark){:root{--bg:#141922;--card:#1c2330;--ink:#e8eaf0;--sub:#9aa3b5;--line:#2e3747;--acc:#f0935a;--code:#111620}}
*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--ink);font:16px/1.6 "Pretendard","Malgun Gothic",system-ui,sans-serif}
main{max-width:1100px;margin:0 auto;padding:24px 16px 80px}h1{font-size:26px;margin:0 0 4px}h2{font-size:20px;margin:0 0 6px}
p.lead{color:var(--sub);margin:0 0 20px}.job{background:var(--card);border:1px solid var(--line);border-radius:10px;padding:16px;margin:16px 0}
.imgs{display:grid;grid-template-columns:1fr 1.6fr;gap:10px;margin:10px 0}figure{margin:0}figure img{width:100%;display:block;border-radius:6px;background:#000}
figcaption{font-size:13px;color:var(--sub);margin-top:4px;word-break:break-all}figcaption b{color:var(--ink)}
code{background:var(--code);padding:1px 5px;border-radius:4px;font-size:.9em}
pre{background:var(--code);border:1px solid var(--line);border-radius:6px;padding:12px;margin:8px 0 0;white-space:pre-wrap;font:13px/1.5 Consolas,monospace}
button{font:14px inherit;padding:6px 14px;border:1px solid var(--acc);border-radius:6px;background:var(--acc);color:#fff;cursor:pointer}
.chk{float:right;font-size:14px;color:var(--sub)}.save{color:var(--sub);font-size:14px}"""

jobs = []
for i, (pid, name, place, role, face) in enumerate(P, 1):
    pr = PROMPT.format(face=face)
    n = people_n.get(pid, 0)
    jobs.append(f"""<section class="job"><label class="chk"><input type="checkbox"> 다 만듦</label>
<h2>{i}. {html.escape(name)} <small>({place} · {n}컷 · <code>{pid}</code>)</small></h2><div>{html.escape(role)}</div>
<div class="imgs"><figure><a href="../key_visual_1209/kv_2.png" target="_blank"><img src="../key_visual_1209/kv_2.png"></a><figcaption><b>첨부 1</b> 스타일 kv_2.png</figcaption></figure>
<figure><a href="blender/{pid}.png" target="_blank"><img src="blender/{pid}.png"></a><figcaption><b>첨부 2</b> Blender 앞 · 3/4 · 옆 · 뒤 <code>blender/{pid}.png</code></figcaption></figure></div>
<button onclick="navigator.clipboard.writeText(document.getElementById('p{i}').textContent);this.textContent='복사됨'">프롬프트 복사</button>
<pre id="p{i}">{html.escape(pr)}</pre>
<p class="save">저장: <code>Art/Concept/characters/{pid}_sheet.png</code></p></section>""")

page = f"""<!doctype html><html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>12/9 인물 시트 (ChatGPT)</title><style>{css}</style></head><body><main>
<h1>12/9 인물 시트 — ChatGPT로 만들기</h1>
<p class="lead">두 컷 이상 나오는 사람 15명 (마트 친구 = 캠핑 민수라 한 장). 그림 두 장을 순서대로 붙이고 프롬프트를 붙여 넣는다. 옷 · 머리 · 색은 Blender 렌더와 똑같아야 한다(다르면 영상 중에 옷이 바뀜). 얼굴은 한 번 정하면 그 시트를 모든 영상에 넣는다. 마음에 안 들면 다시 뽑아도 됨 (ChatGPT라 크레딧 없음). 민수 · 친구 B · C부터.</p>
{''.join(jobs)}
</main></body></html>"""
os.makedirs(OUT, exist_ok=True)
open(os.path.join(OUT, "cards_1209.html"), "w", encoding="utf-8").write(page)
print("CARDS", len(P), os.path.join(OUT, "cards_1209.html"))
