"""팀 스토리보드 PDF를 읽기 쉬운 한 장짜리 HTML로 다시 만든다.

사용: python Tools/build_storyboard_view.py
입력: Docs/스토리보드.pdf   출력: Docs/storyboard_view.html (그림 포함, 인터넷 없이 열림)
필요: pip install pypdfium2 pillow
"""
import base64, html, io, os, re
import pypdfium2 as pdfium

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
pdf = pdfium.PdfDocument(os.path.join(ROOT, "Docs", "스토리보드.pdf"))

LABELS = ["샷 사이즈", "샷 선택 이유", "렌즈 · 화면 구도", "카메라 무빙", "무빙 사용 이유", "상황 설명", "대사 · 사운드", "예상 시간"]
LENS = {"24": "넓게 봄", "35": "보통 시야", "50": "좁혀 봄", "85": "아주 가까이"}

# 점검 메모: (종류, 내용). 종류 = 꼭 고침 / 고침 / 질문 / 빼는 안 / 합치는 안 / 추천안 / 확인
NOTES = {
 "S0-1": ("고침", "폰 메모는 체크리스트예요: 장작 ✓ · 쌈 ✓ · 고기 ☐. 확인한 뒤 폰을 카트 안에 뒤집어 놓아요 (손은 안 나오고 '탁' 소리와 컷)."),
 "S0-2": ("고침", "친구 소매는 빼고 목소리와 멀어지는 발소리만 써요."),
 "S1-1": ("고침", "자동문과 손님 실루엣은 빼요. 허브 지점까지 카트를 밀고 가기만 해요."),
 "S1-2": ("결정됨", "빼기로 했어요 (S0-2와 같은 내용)."),
 "S1-3": ("꼭 고침", "넓은 24mm 화면으로 끝나요. 폰은 카트 안에 뒤집힌 채 '드르륵' 울리고 가장자리로 빛만 새요. 누가 보냈는지는 안 보여요."),
 "M1-1": ("고침", "손 대신 고기 팩 두 개가 쇼케이스 위에 나란히 놓여 있어요. 삼겹살과 목살 두 종류예요."),
 "M1-2": ("확인", "가격표 숫자는 읽혀야 해요. 초점 이동은 '흐린 쪽의 도트가 커지는' 방식으로 바꿔요."),
 "M2-1": ("고침", "시식대는 왼쪽이에요 (본문에 왼쪽·오른쪽이 섞여 있음). 직원 손은 빼고 목소리만 써요."),
 "M2-2": ("결정됨", "보드 최신안대로 시식한 소시지 묶음을 카트에 담아요 (과자 아님). K2b의 대사도 '소시지'로 바뀌어요."),
 "M3-1": ("고침", "카트 안에 뒤집혀 있던 폰이 컷이 바뀌면 화면을 위로 하고 있어요. 이때 처음으로 알림 내용(카톡, 과제 공지)이 보여요."),
 "M3-2": ("고침", "시간 흐름은 시계 숫자(15:02 → 15:40)와 진열 변화로. 카트에는 장작과 쌈만 있어요 (고기 없음)."),
 "M4-1": ("확인", "폰에 띄울 그림 두 장이 필요해요: 주차장에서 본 고양이, 지난 캠핑(마시멜로)."),
 "M4-2": ("고침", "카트: 장작 · 쌈 · 고기 + 마시멜로. 마시멜로는 왼쪽 선반 끝 캠핑 시즌 매대에 있어요."),
 "M5-1": ("확인", "장난감 코너는 오른쪽 안쪽의 섬 진열대예요. 그림은 통로 선반이지만 섬으로 만들어요."),
 "M5-2": ("결정됨", "블록 장난감 상자로 정했어요. 보드 생각에 '아까 본 고양이랑 똑같은 인형'이 있어서 고양이 인형도 하나 올려 둬요."),
 "M6-1": ("확인", "시계는 오후 시간으로 바꿔요. 캐릭터는 추상 도형으로 그려요."),
 "M6-2": ("확인", "보드 생각에 '맥주 사면 보냉백 사은품'이 있어서 냉장고 옆에 사은품 진열을 추가해요."),
 "K0-1": ("확인", "뒤집혀 있던 폰을 집어 든 화면으로 컷. 벨소리가 울려요."),
 "K1-1": ("고침", "친구 소매는 빼요. '계산대' 표지는 화살표와 그림 기호로 그려요."),
 "K2-1": ("고침", "'친구와 시선을 맞춘 뒤'는 얼굴이 없어서 못 해요. 카트 손잡이에서 카트 안으로 내려봐요."),
 "K2a-1": ("고침", "손 없이: 컷이 바뀌면 '툭' 소리와 함께 고기 팩이 놓여 있어요. M3 · M5일 때만 나와요."),
 "K2b-1": ("고침", "M2일 때만 나와요. 손 없이 소시지 묶음만 크게."),
 "K2c-1": ("고침", "그림은 자리만 채운 것(밤하늘)이에요. 카트 속 마시멜로를 보여줘요. M4일 때만 나와요."),
 "K2d-1": ("고침", "손 없이 캔만 크게 보여줘요. M6일 때만 나와요."),
 "K3-1": ("결정됨", "계산 뒤에 차창 컷을 하나 넣는 안을 제안했어요 (조수석 1인칭, 하늘이 오후에서 밤으로)."),
 "K4-1": ("확인", "팻말은 글자 대신 텐트 그림 기호로 그려요. 해가 막 진 시간이에요."),
 "K4-2": ("고침", "친구 대신 빈 의자, 걸쳐 둔 남색 패딩, 김 나는 컵을 보여줘요. 집게는 화면 가장자리에서 밀려 들어와요."),
 "C0-1": ("고침", "집게만 화면 아래에서 들어와 고기를 올려요. 손은 화면 밖이에요."),
 "C0-2": ("결정됨", "C0-3과 합치기로 했어요. 여기에 친구의 '고기 다 되면 접시 좀 먼저 꺼내줘'를 넣어요 (엔딩 E6의 복선)."),
 "C0-3": ("결정됨", "C0-2와 합쳐요. 고개가 왼쪽 텐트로 갔다가 정면의 넓은 화면으로 돌아와 멈춰요."),
 "C1-1": ("확인", "그릴에서 화로대 불꽃으로. 옆에 장작 더미가 보여야 '장작 쌓인 것 봐라' 생각이 말이 돼요."),
 "C2-1": ("고침", "'손을 보고'는 테이블 위 집게를 보는 것으로 바꿔요. 텐트는 안쪽 불빛과 웃음소리로 표현해요."),
 "C3-1": ("확인", "불꽃을 가까이. 친구 목소리는 먹먹하게 들려요."),
 "C4-1": ("확인", "가장 먼저 만드는 경로예요. 연기가 내 쪽으로 왔다가 하늘로 올라가고, 위 화면의 별과 이어져요."),
 "C5-1": ("고침", "폰은 테이블 위에 놓인 채 화면만 바뀌어요. 카메라가 다가가요."),
 "C6-1": ("고침", "폰이 화면 아래에서 올라와 사진 찍는 화면이 돼요. 손은 화면 밖이에요."),
 "T-1": ("확인", "빠르게 고개를 돌리는 대신 급한 컷 전환으로 처리해요."),
 "T-2": ("확인", "탄 고기를 가까이 보여줄 정밀한 소품이 필요해요. 집게는 석쇠에 걸쳐 둬요."),
 "E1-1": ("확인", "식사가 끝난 테이블. 친구는 목소리만 나와요."),
 "E1-2": ("확인", "빈 접시를 가까이."),
 "E2-1": ("확인", "이 엔딩만 고기를 굽는 도중이에요."),
 "E2-2": ("확인", "폰 벨소리 → 텐트 소리."),
 "E3-1": ("고침", "'의자 줄'은 의자를 가지런히 놓는다는 뜻이에요. 행동은 컷 편집(하기 전 → 한 뒤)으로 보여줘요."),
 "E3-2": ("고침", "친구가 빈 의자를 두드리는 것은 소리로만 들려줘요."),
 "E4-1": ("추천안", "몸을 보여주지 않고: 다리를 떨면 화면이 잘게 흔들리고, 컵 속 물이 떨리고, 숟가락이 달각거려요."),
 "E4-2": ("추천안", "친구 손 대신: 흔들림이 뚝 멈추고 물결이 잦아들어요. 친구 목소리만 들려요."),
 "E5-1": ("바뀜", "보드 최신안으로 바뀌어요: '한 군데만 더' (탄 프라이팬 설거지). 이 스파클러 컷은 쓰지 않아요."),
 "E5-2": ("바뀜", "위와 같아요."),
 "E6-1": ("확인", "가장 먼저 만드는 경로예요. 그림은 자리만 채운 것이에요. 접시 → 왼쪽 아래 가방."),
 "E6-2": ("확인", "가방 → 다시 테이블."),
 "E6-3": ("확인", "바닥 얼룩과 행주를 가까이."),
}

GROUPS = [
 ("S", "1. 시작", "누구나 보는 장면", "마트 안에서 목록을 확인하고, 친구와 헤어지고, 카트를 밀고 갑니다."),
 ("M", "2. 마트에서 고른 생각의 결과", "6가지 중 하나만 재생", "관객이 고른 생각에 따라 두 컷짜리 결과가 하나 나옵니다."),
 ("K", "3. 마트에서 캠핑장으로", "누구나 보는 장면", "친구 전화, 계산대, 캠핑장 도착. 가운데 K2a~K2d는 고른 결과에 맞는 하나만 나옵니다."),
 ("C0", "4. 고기 굽기 시작", "누구나 보는 장면", "고기를 올리고, 시선이 조금씩 새기 시작합니다."),
 ("C", "5. 캠핑장에서 고른 생각의 결과", "6가지 중 하나만 재생", "어떤 생각을 골랐는지에 따라 엔딩도 정해집니다."),
 ("T", "6. 탄 고기", "누구나 보는 장면", "어떤 생각을 골랐든 냄새에 정신을 차리면 고기가 타 있습니다."),
 ("E", "7. 엔딩", "6가지 중 하나만 재생", "식사 뒤의 짧은 장면. 엔딩마다 성인 ADHD 증상 하나를 보여줍니다."),
]
SUB = {"M1": "고기 비교에 빠짐", "M2": "시식과 할인에 끌림", "M3": "휴대폰에 빠짐", "M4": "사진첩 → 마시멜로", "M5": "장난감 코너", "M6": "콜라보 맥주",
       "C1": "불꽃 → 엔딩 E2", "C2": "생각이 휘몰아침 → 엔딩 E4", "C3": "추억 → 엔딩 E1", "C4": "별 → 엔딩 E6", "C5": "휴대폰 → 엔딩 E3", "C6": "사진 → 엔딩 E5",
       "E1": "뭐였더라?", "E2": "놓치지 않을 거예요", "E3": "다음, 다음!", "E4": "가만히 있는데도 바빠", "E5": "한 군데만 더 (보드 최신안, 아래 컷은 옛 안)", "E6": "더 중요한 것 같았어"}
PAUSE = {"S": "여기서 화면이 멈추고 어두워집니다. 관객이 위 화면에서 생각을 하나 고릅니다 (최대 60초).",
         "C0": "여기서 다시 화면이 멈춥니다. 관객이 두 번째 생각을 고릅니다."}


def parse(text):
    m = re.search(r"^([A-Z]\d?[a-d]?-\d) \| (.+)$", text, re.M)
    if not m:
        return None
    cut = {"id": m.group(1), "title": m.group(2).strip()}
    spec = re.search(r"^" + re.escape(cut["id"]) + r" · (.+)$", text, re.M)
    cut["spec"] = spec.group(1) if spec else ""
    pos = [(text.find("\n" + l + " "), l) for l in LABELS]
    pos = sorted((p, l) for p, l in pos if p >= 0)
    for i, (p, l) in enumerate(pos):
        end = pos[i + 1][0] if i + 1 < len(pos) else text.find("\n예상 길이")
        cut[l] = " ".join(text[p + len(l) + 2:end].split())
    return cut


def thumb(page):
    im = page.render(scale=0.7).to_pil().convert("RGB").crop((28, 94, 509, 366))
    buf = io.BytesIO(); im.save(buf, "JPEG", quality=68)
    return base64.b64encode(buf.getvalue()).decode()


cuts = []
for i in range(len(pdf)):
    c = parse(pdf[i].get_textpage().get_text_range().replace("\r\n", "\n"))
    if c:
        c["img"] = thumb(pdf[i]); cuts.append(c)

e = html.escape


def secs(c):
    m = re.match(r"(\d+)초", c.get("예상 시간", "")); return int(m.group(1)) if m else 0


def conti(cid):
    """Blender에서 잡은 1인칭 구도 화면(시작·끝)이 있으면 카드에 붙인다."""
    from PIL import Image
    out = []
    for w, label in (("start", "시작"), ("end", "끝")):
        f = os.path.join(ROOT, "Art", "Renders", "conti", f"{cid}_{w}.png")
        if os.path.exists(f):
            buf = io.BytesIO(); Image.open(f).convert("RGB").save(buf, "JPEG", quality=72)
            out.append(f'<figure><img src="data:image/jpeg;base64,{base64.b64encode(buf.getvalue()).decode()}" alt="{cid} {label} 구도"><figcaption>{label}</figcaption></figure>')
    return f'<div class="conti"><b>1인칭 구도 (Blender)</b><div>{"".join(out)}</div></div>' if out else ""


def card(c):
    lens = re.search(r"(\d+)mm", c["spec"]); lens = lens.group(1) if lens else ""
    move = c.get("카메라 무빙", ""); move = move.split(". ", 1)[1] if ". " in move else move
    kind, note = NOTES.get(c["id"], ("확인", ""))
    cls = {"꼭 고침": "must", "고침": "fix", "질문": "ask", "빼는 안": "cut", "합치는 안": "cut", "추천안": "rec", "결정됨": "ok", "바뀜": "must", "확인": "ok"}[kind]
    return f"""<article class="card" id="{c['id']}">
<img src="data:image/jpeg;base64,{c['img']}" alt="{e(c['id'])} 참고 그림" loading="lazy">
<div class="body"><div class="meta"><span class="cid">{e(c['id'])}</span><span>{secs(c)}초</span><span>{lens}mm · {LENS.get(lens, '')}</span></div>
<h4>{e(c['title'])}</h4>
<p>{e(c.get('상황 설명', ''))}</p>
<dl><dt>카메라</dt><dd>{e(move)}</dd><dt>소리</dt><dd>{e(c.get('대사 · 사운드', ''))}</dd></dl>
{conti(c['id'])}
<div class="note {cls}"><b>{kind}</b> {e(note)}</div></div></article>"""


def group_of(cid):
    if cid.startswith("C0"): return "C0"
    return cid[0]


parts = []
for key, title, tag, desc in GROUPS:
    g = [c for c in cuts if group_of(c["id"]) == key]
    total = sum(secs(c) for c in g)
    length = f"합계 {total}초" if "누구나" in tag else "한 번에 약 9~15초"
    parts.append(f'<section><header><h2>{title}</h2><span class="tag {"all" if "누구나" in tag else "one"}">{tag}</span><span class="len">{length}</span><p>{desc}</p></header>')
    if key in ("M", "C", "E"):
        for sub in sorted({c["id"].split("-")[0] for c in g}):
            parts.append(f'<h3><span class="cid">{sub}</span> {SUB.get(sub, "")}</h3><div class="grid">' + "".join(card(c) for c in g if c["id"].split("-")[0] == sub) + "</div>")
    else:
        parts.append('<div class="grid">' + "".join(card(c) for c in g) + "</div>")
    parts.append("</section>")
    if key in PAUSE:
        parts.append(f'<div class="pause"><b>관객 조작</b> {PAUSE[key]}</div>')

by = {c["id"]: c for c in cuts}


def mini(cid):
    c = by[cid]
    return f'<figure><img src="data:image/jpeg;base64,{c["img"]}" alt=""><figcaption><b>{cid}</b> {e(c["title"])} · {secs(c)}초</figcaption></figure>'


decisions = f"""
<section class="decide"><header><h2>정한 것 3가지</h2><p>11/23 결정: 결정 1은 빼기, 결정 2는 합치기, 결정 3은 차 장면을 넣기 (차창 한 컷 제안).</p></header>
<div class="dbox"><h3>결정 1. S1-2를 뺄까요?</h3><div class="pair">{mini('S0-2')}{mini('S1-2')}</div>
<p>두 컷 모두 <b>"친구와 헤어져 혼자 장을 보기 시작한다"</b>를 말해요. S0-2에서 이미 친구가 "계산대에서 보자" 하고 떠나는데, S1-2에서 한 번 더 "계산대에서 만나!" 하고 떠나요.</p>
<p><b>빼면</b> 첫 조작까지 기다리는 시간이 31초에서 25초로 줄고, 만들 컷이 하나 줄어요. <b>남기면</b> 헤어지는 순간을 한 번 더 강조할 수 있어요. 추천은 빼기예요.</p></div>
<div class="dbox"><h3>결정 2. C0-2와 C0-3을 합칠까요?</h3><div class="pair">{mini('C0-2')}{mini('C0-3')}</div>
<p>두 컷 모두 <b>"고기를 굽다가 시선이 다른 데로 새기 시작한다"</b>를 말해요. C0-2는 초점이 랜턴으로 옮겨 가고, C0-3은 고개가 옆으로 돌아가요.</p>
<p><b>합치면</b> 16초가 8초쯤으로 줄어 캠핑장에서 조작까지 37초에서 29초가 돼요. 합친 컷은 "주변 소리에 고개가 왼쪽 텐트로 갔다가 정면으로 돌아오며 멈춤"으로 만들어요. 추천은 합치기예요.</p></div>
<div class="dbox"><h3>결정 3. 계산대와 캠핑장 사이에 차 장면을 넣을까요?</h3><div class="pair">{mini('K3-1')}{mini('K4-1')}</div>
<p>K3-1 본문에는 "차 트렁크에 장을 싣고, 해 질 녘 창밖 숲길"이 적혀 있지만 컷으로는 없어요.</p>
<p><b>넣으면</b> 이동했다는 느낌이 분명해지지만 컷 2개와 차 안 세트가 더 필요해요. <b>빼면</b> 계산대 "삑" 소리 → 잠깐 어두운 화면에 차 문 닫는 소리와 달리는 소리 → 캠핑장 팻말로 넘어가요. 추천은 빼고 소리로 처리하기예요.</p></div>
</section>"""

one_path = 31 + 9 + 41 + 23 + 9 + 10 + 15
page = f"""<!doctype html><html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>스토리보드 한눈에</title><style>
:root{{--bg:#f6f5f1;--card:#fff;--ink:#1a1c22;--sub:#5d626c;--line:#dedcd5;--accent:#c8703a;--all:#2f5d8a;--one:#7a4fb3;--must:#b3261e;--fix:#a8590f;--ask:#7a4fb3;--cut:#2f6f5e;--ok:#5d626c}}
@media (prefers-color-scheme:dark){{:root:not([data-theme=light]){{--bg:#0f1116;--card:#191c23;--ink:#edebe6;--sub:#a2a7b1;--line:#2b2f39;--accent:#f2a65a;--all:#8fb8e0;--one:#c3a6f0;--must:#ff8a80;--fix:#f2b36b;--ask:#c3a6f0;--cut:#7fd1bb;--ok:#a2a7b1}}}}
*{{box-sizing:border-box}}body{{margin:0;background:var(--bg);color:var(--ink);font:16px/1.65 "Pretendard","Malgun Gothic",system-ui,sans-serif}}
main{{max-width:1180px;margin:0 auto;padding:28px 16px 80px}}h1{{font-size:30px;margin:0 0 6px;text-wrap:balance}}h2{{font-size:22px;margin:0}}h3{{font-size:17px;margin:26px 0 10px}}h4{{font-size:16px;margin:4px 0 6px}}
p{{margin:6px 0;color:var(--sub)}}.lead{{font-size:17px;max-width:70ch}}
.flow{{display:flex;flex-wrap:wrap;gap:6px;margin:18px 0 8px;padding:0;list-style:none}}.flow li{{background:var(--card);border:1px solid var(--line);border-radius:8px;padding:8px 12px;font-size:14px}}.flow li.p{{border-color:var(--accent);color:var(--accent);font-weight:600}}.flow a{{color:inherit;text-decoration:none}}
.facts{{display:grid;grid-template-columns:repeat(auto-fit,minmax(170px,1fr));gap:10px;margin:14px 0 6px}}.facts div{{background:var(--card);border:1px solid var(--line);border-radius:10px;padding:12px 14px}}.facts b{{display:block;font-size:22px;font-variant-numeric:tabular-nums}}.facts span{{font-size:13px;color:var(--sub)}}
section{{margin-top:44px}}section>header{{display:flex;flex-wrap:wrap;align-items:baseline;gap:10px;border-top:2px solid var(--ink);padding-top:12px}}section>header p{{flex-basis:100%}}
.tag{{font-size:13px;font-weight:600;padding:2px 9px;border-radius:99px;border:1px solid currentColor}}.tag.all{{color:var(--all)}}.tag.one{{color:var(--one)}}.len{{font-size:13px;color:var(--sub)}}
.grid{{display:grid;grid-template-columns:repeat(auto-fill,minmax(330px,1fr));gap:14px;margin-top:12px}}
.card{{background:var(--card);border:1px solid var(--line);border-radius:12px;overflow:hidden;display:flex;flex-direction:column}}.card img{{width:100%;aspect-ratio:481/272;object-fit:cover;display:block;background:#000}}.body{{padding:12px 14px 14px}}
.meta{{display:flex;gap:10px;font-size:13px;color:var(--sub);font-variant-numeric:tabular-nums}}.cid{{font-weight:700;color:var(--accent);font-family:Consolas,monospace}}
.card p{{font-size:15px;color:var(--ink)}}dl{{display:grid;grid-template-columns:52px 1fr;gap:2px 8px;margin:10px 0;font-size:14px}}dt{{color:var(--sub)}}dd{{margin:0;color:var(--sub)}}
.note{{font-size:14px;border-left:3px solid var(--ok);padding:6px 10px;background:color-mix(in srgb,var(--ok) 8%,transparent);border-radius:0 6px 6px 0}}.note b{{margin-right:6px}}
.note.must{{border-color:var(--must);background:color-mix(in srgb,var(--must) 10%,transparent)}}.note.must b{{color:var(--must)}}.note.fix{{border-color:var(--fix);background:color-mix(in srgb,var(--fix) 10%,transparent)}}.note.fix b{{color:var(--fix)}}
.note.ask{{border-color:var(--ask);background:color-mix(in srgb,var(--ask) 10%,transparent)}}.note.ask b{{color:var(--ask)}}.note.cut,.note.rec{{border-color:var(--cut);background:color-mix(in srgb,var(--cut) 10%,transparent)}}.note.cut b,.note.rec b{{color:var(--cut)}}
.conti{{margin:10px 0}}.conti b{{font-size:13px;color:var(--accent)}}.conti div{{display:grid;grid-template-columns:1fr 1fr;gap:6px;margin-top:4px}}.conti img{{aspect-ratio:16/9}}.conti figcaption{{font-size:12px}}
.pause{{margin:26px 0 0;padding:14px 16px;border:2px dashed var(--accent);border-radius:12px;color:var(--ink)}}.pause b{{color:var(--accent);margin-right:8px}}
.dbox{{background:var(--card);border:1px solid var(--line);border-radius:12px;padding:16px;margin-top:14px}}.dbox h3{{margin:0 0 10px}}.dbox p{{color:var(--ink);max-width:80ch}}
.pair{{display:grid;grid-template-columns:repeat(auto-fit,minmax(260px,1fr));gap:12px}}figure{{margin:0}}figure img{{width:100%;border-radius:8px;display:block}}figcaption{{font-size:14px;color:var(--sub);margin-top:4px}}
.legend{{display:flex;flex-wrap:wrap;gap:8px 16px;font-size:14px;color:var(--sub);margin-top:10px}}.legend i{{display:inline-block;width:10px;height:10px;border-radius:2px;margin-right:6px}}
</style></head><body><main>
<h1>스토리보드 한눈에</h1>
<p class="lead">팀 스토리보드 51컷을 이야기 순서대로 다시 정리했어요. 컷마다 무슨 일이 일어나는지, 카메라가 어떻게 움직이는지, 그리고 점검하면서 찾은 고칠 점을 한 줄씩 붙였어요. 위 그림은 팀 스토리보드의 참고 그림이고, 카드 안의 '1인칭 구도'가 Blender에서 실제로 잡은 화면이에요. 구도 의견은 컷 ID와 함께 알려 주세요.</p>
<div class="facts"><div><b>51컷</b><span>전체 컷 수</span></div><div><b>약 {one_path // 60}분 {one_path % 60}초</b><span>관객 한 명이 보는 영상 길이</span></div><div><b>2번</b><span>관객이 생각을 고르는 횟수</span></div><div><b>31초 · 37초</b><span>조작 전에 보기만 하는 시간 (마트 · 캠핑)</span></div></div>
<ol class="flow"><li><a href="#S0-1">1 시작</a></li><li class="p">생각 고르기</li><li><a href="#M1-1">2 마트 결과</a></li><li><a href="#K0-1">3 캠핑장으로</a></li><li><a href="#C0-1">4 굽기 시작</a></li><li class="p">생각 고르기</li><li><a href="#C1-1">5 캠핑 결과</a></li><li><a href="#T-1">6 탄 고기</a></li><li><a href="#E1-1">7 엔딩</a></li></ol>
<div class="legend"><span><i style="background:var(--must)"></i>꼭 고침: 인터랙션이 성립하려면 필요</span><span><i style="background:var(--fix)"></i>고침: 사람 없는 화면 · 시나리오와 맞춤</span><span><i style="background:var(--ask)"></i>질문: 팀이 정할 것</span><span><i style="background:var(--cut)"></i>빼거나 합치는 안 · 추천안</span></div>
{decisions}
{''.join(parts)}
</main></body></html>"""
out = os.path.join(ROOT, "Docs", "storyboard_view.html")
open(out, "w", encoding="utf-8").write(page)
print(len(cuts), "cuts", round(os.path.getsize(out) / 1e6, 2), "MB", out)
