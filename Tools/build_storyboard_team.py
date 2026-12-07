"""팀 전달용 스토리보드 페이지를 만든다 (구도 확인용, 한 장짜리 HTML).

사용: python Tools/build_storyboard_team.py
입력: Docs/스토리보드.pdf (컷 제목·길이·카메라, 참고 그림), Art/Renders/conti/{컷ID}_{start|end}.png (Blender 1인칭 구도)
출력: Docs/storyboard_view.html
필요: pip install pypdfium2 pillow
"""
import base64, html, io, os, re
import pypdfium2 as pdfium
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
pdf = pdfium.PdfDocument(os.path.join(ROOT, "Docs", "스토리보드.pdf"))
e = html.escape

# 컷별 (내용, 원본에서 바뀐 점). 바뀐 점이 없으면 빈 문자열
INFO = {
 "S0-1": ("통로를 보다가 손에 든 폰 메모를 잠깐 확인함", "시작 장면(O-3)에서 메모를 이미 봤으니 짧게 줄임. 폰은 손에 든 위치에 배치함. 메모는 쌈 ✓ · 고기 ☐ · 음료 ☐"),
 "S0-2": ("폰에서 고개를 들어 오른쪽을 잠깐 봤다가 정면으로", "친구 소매 삭제, 목소리만. 이 뒤에 폰을 주머니에 넣음"),
 "S1-1": ("카트를 밀고 허브 지점까지 전진", "자동문·손님 실루엣 삭제"),
 "S1-2": ("친구가 다른 진열대로 감", "삭제. S0-2와 내용이 같음"),
 "S1-3": ("허브 화면에서 멈춤 → 관객이 생각을 고름", "50mm → 24mm. 생각의 계기 물건(정육, 시식, 할인, 장난감, 폰)이 한 화면에 다 보여야 함. 폰은 주머니 속이라 안 보임. 알림은 진동음 · 알림음 소리로만"),
 "M1-1": ("쇼케이스 앞에서 삼겹살·목살 팩을 양쪽에 들고 번갈아 봄", "고기 팩 두 개를 손에 든 위치에 배치함. 손은 이미지 생성 때 프롬프트로 넣음"),
 "M1-2": ("고기와 가격표를 가까이서 번갈아 봄", "초점 이동은 도트 크기로 표현 예정"),
 "M2-1": ("정육 코너를 보다가 왼쪽 라면 시식대로 고개를 돌림", "최종 시나리오: 시식은 라면. 직원은 자리 표시용 마네킹"),
 "M2-2": ("라면 묶음을 들어 보고 카트에 담음", "최종 시나리오: 담는 물건은 라면. 라면을 손에 든 위치에 배치함. 손은 이미지 생성 때 프롬프트로 넣음"),
 "M3-1": ("폰을 들어 알림을 봄. 뒤의 매장은 배경으로 밀림", "폰을 손에 든 위치에 배치함. 손은 이미지 생성 때 프롬프트로 넣음. 주머니에서 꺼낸 폰의 알림 내용을 이 컷에서 처음 봄"),
 "M3-2": ("같은 자리에 선 채 시간만 흐름", "손님 잔상 삭제. 시계 숫자(15:02 → 15:40)와 진열 변화로 표현. 카트에 고기 없음"),
 "M4-1": ("폰 사진첩을 넘김 (고양이 → 지난 캠핑)", "폰을 손에 든 위치에 배치함. 손은 이미지 생성 때 프롬프트로 넣음. 사진 2장 제작 필요"),
 "M4-2": ("사진을 계속 넘기는 사이 매장 시계만 넘어감", "최종 시나리오: M4는 아무것도 담지 않음 (마시멜로 삭제)"),
 "M5-1": ("허브에서 오른쪽 안쪽 장난감 섬으로 고개를 돌림", ""),
 "M5-2": ("쪼그려 앉아 블록 상자를 들고 봄", "인형 → 블록 상자로 통일. 상자를 손에 든 위치에 배치함. 손은 이미지 생성 때 프롬프트로 넣음"),
 "M6-1": ("할인 안내판을 보다가 오른쪽 주류 냉장고로 고개를 돌림", "냉장고 옆에 사은품 보냉백 추가 (보드 생각 반영)"),
 "M6-2": ("냉장고에서 콜라보 캔을 꺼내 듦", "캔을 손에 든 위치에 배치함. 손은 이미지 생성 때 프롬프트로 넣음"),
 "K0-1": ("친구 전화가 옴", "폰을 손에 든 위치에 배치함. 손은 이미지 생성 때 프롬프트로 넣음. 어느 분기에서 오든 같은 화면"),
 "K1-1": ("통로를 지나 계산대로 급하게 이동", "친구 소매 삭제. 계산대 표지는 화살표 그림"),
 "K2-1": ("계산대 앞에서 카트 안을 내려다봄", "'친구와 시선을 맞춤' 삭제 (얼굴 없음)"),
 "K2a-1": ("카트 안 근접. 친구가 채운 고기 팩이 놓여 있음 (M3·M5만)", "손 삭제. 컷 전환과 '툭' 소리로 표현"),
 "K2b-1": ("카트 안 근접. 고기 · 음료 · 라면 (M2만)", "소시지 → 라면"),
 "K2c-1": ("(옛 안) 마시멜로", "삭제. 최종 시나리오에서 추가 물건은 라면 · 맥주뿐"),
 "K2d-1": ("카트 안 근접. 고기 · 음료 · 콜라보 맥주 (M6만)", ""),
 "K3-1": ("카트에서 계산대 컨베이어로 시선 이동", ""),
 "K4-1": ("입구 팻말을 지나 사이트로 걸어 들어감", "팻말은 글자 대신 텐트 그림"),
 "K4-2": ("자리에 앉으며 건너편 친구 자리를 봄", "친구 대신 남색 패딩이 걸린 빈 의자"),
 "C0-1": ("건너편 자리를 보다가 그릴로 시선을 내림", "집게를 손에 든 위치에 배치함. 손은 이미지 생성 때 프롬프트로 넣음"),
 "C0-2": ("그릴을 보다가 왼쪽 조리대의 친구들 쪽을 봤다가 정면으로 돌아와 멈춤 → 관객이 생각을 고름", "C0-3과 합침. 끝은 허브 화면(24mm)"),
 "C0-3": ("주변으로 시선이 샘", "삭제. C0-2에 합침"),
 "C1-1": ("그릴에서 화로대 불꽃으로 시선이 끌려감 (꼬리 생각: 따뜻하다)", "최종 시나리오: C1은 시선이 가는 곳에 따라 셋으로 나눔 (불 / 장작 더미 / 옆 사이트)"),
 "C2-1": ("텐트 → 테이블로 시선이 오감", "'손을 봄' 삭제"),
 "C3-1": ("불꽃을 멍하니 가까이 봄", ""),
 "C4-1": ("그릴 연기를 따라 밤하늘로 올려다봄", "첫 제작 경로"),
 "C5-1": ("테이블의 폰을 집어 들고 봄", "폰을 손에 든 위치에 배치함. 손은 이미지 생성 때 프롬프트로 넣음"),
 "C6-1": ("(옛 안) 사진 구도 고치기", "삭제. 최종 시나리오에서 C6은 친구들 테이블로 가는 내용 (C6a~c)"),
 "T-1": ("타는 냄새에 화로대 쪽에서 그릴로 시선이 돌아옴", "빠른 팬 대신 컷 전환 우선. 고기는 탄 상태"),
 "T-2": ("새카맣게 탄 고기 근접", "집게는 손에 든 위치"),
 "E1-1": ("식사 뒤 테이블에서 천천히 뒤로 빠짐", "식사 후 배치 적용 (그릴을 옆으로 치움)"),
 "E1-2": ("빈 접시 근접", ""),
 "E2-1": ("새 고기를 굽다가 봉지 바스락 소리에 고개가 돌아감", "최종 시나리오: 테이블에 추가 물건이 보임"),
 "E2-2": ("폰 진동 → 텐트 쪽으로 다시 시선 이동", ""),
 "E3-1": ("추가 물건(라면·맥주)을 들고 이야기를 시작함", "최종 시나리오로 교체: 말이 많고 화제가 계속 바뀜. 친구는 뒷모습 마네킹, 얼굴 없음"),
 "E3-2": ("화제가 바뀔 때마다 시선이 다른 친구 자리로 넘어감", "최종 시나리오로 교체. 친구 얼굴 컷 대신 자리와 뒷모습"),
 "E4-1": ("테이블 위 컵 근접. 다리 떨림은 화면 흔들림과 컵 속 물결로", "손가락·다리 삭제"),
 "E4-2": ("흔들림이 뚝 멈춤", "친구 손 삭제. 목소리만"),
 "E5-1": ("새 고기를 올린 그릴을 보다가 테이블 위 추가 물건에 꽂힘", "최종 시나리오로 교체 (스파클러 · 설거지 안은 삭제)"),
 "E5-2": ("봉지를 뜯고 그릴 불에 코펠을 올림. 맥주면 캔을 따서 건배", "최종 시나리오로 교체. 손목을 잡는 친구 손은 이미지 생성 때 넣음"),
 "E5-3": ("고개를 들면 옆 싱크가 비어 있고 다들 정리를 끝냄", "새 컷"),
 "K3-2": ("무릎 위 장바구니를 보다가 창밖으로. 하늘이 노을에서 밤으로 바뀜", "새 컷. 계산대 → 캠핑장 사이가 너무 빨라서 추가"),
 "C1b-1": ("그릴에서 장작 더미와 도끼로 시선이 끌려감 (꼬리 생각: 장작 저거 직접 하신건가)", "새 컷"),
 "C1c-1": ("그릴에서 옆 사이트 가족 쪽으로 시선이 끌려감 (꼬리 생각: 우리 가족도 나중에)", "새 컷"),
 "C6a-1": ("테이블을 보다가 조리대의 친구들 눈치를 살핌 (꼬리 생각: 애들 화 많이 났을까)", "새 컷. 친구는 뒷모습 마네킹"),
 "C6b-1": ("테이블의 장 본 봉지를 보고 일어나 조리대의 민수에게 감 (꼬리 생각: 민수 뭐 찾는 것 같은데)", "새 컷. 민수가 찾는 것 = 내가 장 본 봉지(쌈)"),
 "C6c-1": ("테이블을 훑어보다 일어나 조리대의 스피커로 감 (꼬리 생각: 스피커가 어딨지)", "새 컷. 스피커는 조리대로 옮김"),
 "T-3": ("탄 고기를 보는데 친구가 조리대 쪽에서 옴. '버리고 다른 줄 굽자. 키친타월 좀 갖다줘'", "새 컷. 엔딩 1의 복선"),
 "M2-1b": ("시식대에서 종이컵을 받아 라면을 먹어 봄", "새 컷. 꼬리 생각 '맛있네'는 먹는 순간이 화면에 있어야 성립함. 컵을 손에 든 위치에 배치함"),
 "M5-3": ("장난감 섬 위의 고양이 인형을 들고 봄", "새 컷. 꼬리 생각 '이 인형 고양이랑 똑같이 생겼네'용"),
 "C2b-1": ("웃음소리가 나는 조리대와 텐트 쪽 친구들을 봄", "새 컷. 꼬리 생각 '애들은 잘 정리하고 있나? 왜 이리 웃음 소리가'용"),
 "E6-1": ("접시를 보다가 왼쪽 아래 가방으로 시선 이동", "첫 제작 경로"),
 "E6-2": ("가방에서 다시 테이블 접시로", ""),
 "E6-3": ("접시를 보다가 바닥 얼룩으로 몸을 낮춤", "얼룩은 이 컷에서만 보이게 할 예정"),
}
DROPPED = {"S1-2", "C0-3", "K2c-1", "C6-1"}
TITLE = {"M2-1b": "라면을 한 입 먹어 봄", "M5-3": "고양이 인형을 발견함", "C2b-1": "웃음소리 쪽을 봄", "E5-1": "브레이크 고장 — 추가 물건에 꽂힘", "E5-2": "바로 뜯고 올림", "E3-1": "다음, 다음! — 이야기가 시작됨", "E3-2": "화제가 계속 넘어감", "K3-2": "차창 밖으로 시간이 흐름", "C1b-1": "장작 더미에 시선이 감", "C1c-1": "옆 사이트 가족을 봄", "C6a-1": "친구들 눈치를 살핌", "C6b-1": "장 본 봉지를 들고 민수에게", "C6c-1": "스피커를 찾으러 감", "T-3": "친구 반응 — 키친타월 좀 갖다줘"}
EXTRA = {"M2-1": [{"id": "M2-1b", "spec": "50mm / STATIC → 컵을 들어 올림", "sec": 5}], "M5-2": [{"id": "M5-3", "spec": "50mm / STATIC → 인형을 듦", "sec": 5}], "C2-1": [{"id": "C2b-1", "spec": "24mm / PAN LEFT", "sec": 9}], "K3-1": [{"id": "K3-2", "spec": "35mm / TILT UP → HOLD", "sec": 5}], "C1-1": [{"id": "C1b-1", "spec": "35mm / SLOW PAN", "sec": 9}, {"id": "C1c-1", "spec": "35mm / SLOW PAN", "sec": 9}], "C6-1": [{"id": "C6a-1", "spec": "35mm / PAN LEFT", "sec": 9}, {"id": "C6b-1", "spec": "35mm / STAND UP → WALK", "sec": 9}, {"id": "C6c-1", "spec": "35mm / STAND UP → WALK", "sec": 9}], "T-2": [{"id": "T-3", "spec": "35mm / PAN LEFT", "sec": 6}]}
GROUPS = [
 ("O", "0. 시작 장면", "공통", "타이틀(O-1) → 연습 생각: 아래 화면은 꺼져 있고(검정) 위 화면에 '드디어 캠핑 가는 날이네' 하나만 뜸. 바라보면 아래 화면이 어둠에서 열리며 O-2(차를 타고 마트 주차장에 들어와 섬)가 나옴. 차가 서면 화면이 멈추고 '맞다, 급하게 나오느라 오늘 약을 못 먹었네. 어쩔 수 없지...'가 피어나고, 그걸 바라보면 아래로 떨어지며 O-3(폰) → O-4(옆 창밖 고양이)로 이어짐. 본편과 같은 두 단계를 실패 없이 한 번 겪는 연습이자 오늘의 전제 (12/4)"),
 ("S", "1. 시작", "공통", "마트 안. 목록 확인 → 친구와 헤어짐 → 허브까지 이동"),
 ("M", "2. 마트 결과", "6개 중 1개 재생", "관객이 고른 생각에 따라 2컷짜리 결과 하나"),
 ("K", "3. 마트 → 캠핑장", "공통", "친구 전화 → 계산대 → 캠핑장 도착. K2a~d는 해당하는 하나만"),
 ("C0", "4. 굽기 시작", "공통", "고기를 올리고 시선이 새기 시작"),
 ("C", "5. 캠핑 결과", "6개 중 1개 재생", "고른 생각에 따라 엔딩도 정해짐"),
 ("T", "6. 탄 고기", "공통", "정신 차려 보니 고기가 탐"),
 ("E", "7. 엔딩", "6개 중 1개 재생", "식사 뒤. 엔딩마다 증상 하나"),
]
SUB = {"MA": "다가가는 컷 (초기 생각을 고른 직후)", "CA": "다가가는 컷 (초기 생각을 고른 직후)", "M1": "고기 비교", "M2": "시식·소시지", "M3": "휴대폰", "M4": "사진첩 → 마시멜로", "M5": "장난감", "M6": "콜라보 맥주",
       "C1": "다른 곳에 시선 (부주의)", "C2": "걱정이 휘몰아침 (과잉행동)", "C3": "친구 말을 흘려들음 (부주의)", "C4": "별 → 우주 (과잉행동)", "C5": "폰으로 이것저것 (충동)", "C6": "친구들 테이블로 (충동)",
       "E1": "뭐였더라?", "E2": "놓치지 않을 거예요", "E3": "다음, 다음!", "E4": "가만히 있는데도 바빠", "E5": "브레이크 고장", "E6": "더 중요한 것 같았어"}
PAUSE = {"S": "화면 정지 → 관객이 위 화면에서 생각을 고름", "C0": "화면 정지 → 관객이 두 번째 생각을 고름"}


def b64(im, q=72):
    buf = io.BytesIO(); im.convert("RGB").save(buf, "JPEG", quality=q)
    return base64.b64encode(buf.getvalue()).decode()


def parse(page):
    text = page.get_textpage().get_text_range().replace("\r\n", "\n")
    m = re.search(r"^([A-Z]\d?[a-d]?-\d) \| (.+)$", text, re.M)
    if not m:
        return None
    cid = m.group(1)
    spec = re.search(r"^" + re.escape(cid) + r" · (.+)$", text, re.M)
    sec = re.search(r"\n예상 시간 (\d+)초", text)
    ref = page.render(scale=0.36).to_pil().crop((14, 48, 262, 188))
    return {"id": cid, "title": m.group(2).strip(), "spec": spec.group(1) if spec else "", "sec": int(sec.group(1)) if sec else 0, "ref": b64(ref, 60)}


cuts = [c for c in (parse(pdf[i]) for i in range(len(pdf))) if c]
_all = []
for c in cuts:
    c["title"] = TITLE.get(c["id"], c["title"]); _all.append(c)
    for x0 in EXTRA.get(c["id"], []):
        x = dict(x0); x["title"] = TITLE[x["id"]]; x["ref"] = None; _all.append(x)
cuts = _all

# 좌표 파일에만 있는 변형 컷("after" 값이 있는 컷)을 원래 컷 뒤에 끼워 넣는다
import json as _json
_known = {c["id"] for c in cuts}
_auto = []
for _sc in ("mart", "camp"):
    _f = os.path.join(ROOT, "Art", "Blender", "layout", f"{_sc}_cuts.json")
    if os.path.exists(_f):
        _auto += [c for c in _json.load(open(_f, encoding="utf-8"))["cuts"] if c["id"] not in _known and c.get("after")]
_open = [c for c in _json.load(open(os.path.join(ROOT, "Art", "Blender", "layout", "camp_cuts.json"), encoding="utf-8"))["cuts"] if c["id"].startswith("O-")]
for _c in reversed(_open):
    cuts.insert(0, {"id": _c["id"], "title": _c.get("title", _c["id"]), "spec": f"{_c['lens']}mm / 조수석 고정", "sec": _c.get("sec", 5), "ref": None})
    INFO.setdefault(_c["id"], (_c.get("note", ""), "새 컷. 전시 시작 장면"))
for _c in _auto:
    _i = max(i for i, c in enumerate(cuts) if c["id"] == _c["after"] or c.get("_after") == _c["after"])
    cuts.insert(_i + 1, {"id": _c["id"], "title": _c.get("title", _c["id"]), "spec": f"{_c['lens']}mm / 변형", "sec": _c.get("sec", 5), "ref": None, "_after": _c["after"]})
    INFO.setdefault(_c["id"], (_c.get("note", ""), "변형 컷. " + _c.get("diff", "일부만 다름")))


def frames(cid):
    out = []
    for w in ("start", "end"):
        f = os.path.join(ROOT, "Art", "Renders", "conti", f"{cid}_{w}.png")
        if os.path.exists(f):
            out.append(b64(Image.open(f)))
    return out


import json
_rep = os.path.join(ROOT, "Art", "Blender", "layout", "chain_report.json")
CHAIN = json.load(open(_rep, encoding="utf-8")) if os.path.exists(_rep) else {}


LENS = {}
for _sc in ("mart", "camp"):
    _f = os.path.join(ROOT, "Art", "Blender", "layout", f"{_sc}_cuts.json")
    if os.path.exists(_f):
        for _c in json.load(open(_f, encoding="utf-8"))["cuts"]:
            LENS[_c["id"]] = f"{_c['lens']}mm · "


KIND = {}
for _sc in ("mart", "camp"):
    _f = os.path.join(ROOT, "Art", "Blender", "layout", f"{_sc}_cuts.json")
    if os.path.exists(_f):
        for _c in json.load(open(_f, encoding="utf-8"))["cuts"]:
            if _c.get("kind"): KIND[_c["id"]] = (_c["kind"], _c["level"], _c.get("how", ""))
KLABEL = {"video": "영상", "insert": "근접 이미지", "phone": "폰 화면"}


def kindtag(cid):
    k = KIND.get(cid)
    if not k:
        return ""
    lv = {"쉬움": "easy", "보통": "mid", "어려움": "hard"}[k[1]]
    return f'<span class="b k-{lv}" title="{e(k[2])}">{KLABEL[k[0]]} · {k[1]}</span>'


def link(cid):
    """다음 컷과의 연결 (Tools/check_frame_chain.py 결과)."""
    r = CHAIN.get(cid)
    if not r:
        return ""
    kinds = {x["kind"] for x in r}; nxt = r[0]["next"] if len(r) == 1 else "다음 컷"
    if kinds == {"이어짐"}:
        return f'<p class="link ok">▶ {nxt}의 시작 화면과 같음 (이어 붙임)</p>'
    if "어긋남" in kinds:
        return f'<p class="link bad">▶ {nxt}과 화면이 조금 어긋남 (수정 필요)</p>'
    return f'<p class="link">▶ {nxt}은 화면이 바뀌는 컷</p>'


def card(c):
    cid = c["id"]; what, change = INFO.get(cid, ("", ""))
    fr = frames(cid); dropped = cid in DROPPED
    if fr and not dropped:
        pics = f'<div class="pair"><figure><img src="data:image/jpeg;base64,{fr[0]}" alt="{cid} 시작"><figcaption>시작</figcaption></figure><span class="arrow">→</span><figure><img src="data:image/jpeg;base64,{fr[-1]}" alt="{cid} 끝"><figcaption>끝</figcaption></figure></div>'
    else:
        pics = f'<div class="pair none">{"삭제된 컷" if dropped else "구도 미정 (세트 제작 후 추가)"}</div>'
    badge = '<span class="b drop">삭제</span>' if dropped else ('<span class="b chg">수정</span>' if change else '<span class="b keep">유지</span>')
    chg = f'<p class="chg"><b>바뀐 점</b> {e(change)}</p>' if change else ""
    ref = f'<details><summary>원본 참고 그림</summary><img class="ref" src="data:image/jpeg;base64,{c["ref"]}" alt=""></details>' if c.get("ref") and cid not in TITLE else ""
    return f"""<article class="card{' dropped' if dropped else ''}" id="{cid}">{pics}
<div class="body"><div class="meta"><span class="cid">{cid}</span>{badge}{kindtag(cid)}<span>{c['sec']}초</span><span>{LENS.get(cid, '')}{e(c['spec'].split(' / ')[-1])}</span></div>
<h4>{e(c['title'])}</h4><p>{e(what)}</p>{chg}{'' if dropped else link(cid)}{'' if dropped or not KIND.get(cid) or KIND[cid][1] == '쉬움' else '<p class="how">만드는 법: ' + e(KIND[cid][2]) + '</p>'}
{ref}</div></article>"""


def group_of(cid):
    return "C0" if cid.startswith("C0") else cid[0]


parts = []
for key, title, tag, desc in GROUPS:
    g = [c for c in cuts if group_of(c["id"]) == key]
    parts.append(f'<section><header><h2>{title}</h2><span class="tag">{tag}</span><p>{desc}</p></header>')
    if key in ("M", "C", "E"):
        for sub in sorted({c["id"].split("-")[0] for c in g}):
            parts.append(f'<h3><span class="cid">{sub}</span> {SUB.get(sub, "")}</h3><div class="grid">' + "".join(card(c) for c in g if c["id"].split("-")[0] == sub) + "</div>")
    else:
        parts.append('<div class="grid">' + "".join(card(c) for c in g) + "</div>")
    parts.append("</section>")
    if key in PAUSE:
        parts.append(f'<div class="pause"><b>관객 조작</b> {PAUSE[key]}</div>')

done = sum(1 for c in cuts if frames(c["id"]) and c["id"] not in DROPPED)
page = f"""<!doctype html><html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>스토리보드 구도 확인</title><style>
:root{{--bg:#f6f5f1;--card:#fff;--ink:#1a1c22;--sub:#5d626c;--line:#dedcd5;--accent:#b8642f;--chg:#a8590f;--drop:#b3261e;--keep:#5d626c}}
@media (prefers-color-scheme:dark){{:root:not([data-theme=light]){{--bg:#0f1116;--card:#191c23;--ink:#edebe6;--sub:#a2a7b1;--line:#2b2f39;--accent:#f2a65a;--chg:#f2b36b;--drop:#ff8a80;--keep:#a2a7b1}}}}
*{{box-sizing:border-box}}body{{margin:0;background:var(--bg);color:var(--ink);font:16px/1.6 "Pretendard","Malgun Gothic",system-ui,sans-serif}}
main{{max-width:1180px;margin:0 auto;padding:28px 16px 80px}}h1{{font-size:28px;margin:0 0 6px}}h2{{font-size:21px;margin:0}}h3{{font-size:16px;margin:24px 0 8px}}h4{{font-size:16px;margin:4px 0 4px}}p{{margin:4px 0}}
.lead{{color:var(--sub);max-width:72ch}}.box{{background:var(--card);border:1px solid var(--line);border-radius:12px;padding:14px 18px;margin-top:14px}}.box h2{{font-size:17px;margin-bottom:6px}}.box ul{{margin:0;padding-left:18px}}.box li{{margin:3px 0}}
.cols{{display:grid;grid-template-columns:repeat(auto-fit,minmax(320px,1fr));gap:14px}}
.flow{{display:flex;flex-wrap:wrap;gap:6px;margin:16px 0 0;padding:0;list-style:none}}.flow li{{background:var(--card);border:1px solid var(--line);border-radius:8px;padding:6px 11px;font-size:14px}}.flow li.p{{border-color:var(--accent);color:var(--accent);font-weight:600}}.flow a{{color:inherit;text-decoration:none}}
section{{margin-top:40px}}section>header{{display:flex;flex-wrap:wrap;align-items:baseline;gap:10px;border-top:2px solid var(--ink);padding-top:10px}}section>header p{{flex-basis:100%;color:var(--sub)}}
.tag{{font-size:13px;color:var(--sub);border:1px solid var(--line);border-radius:99px;padding:1px 9px}}
.grid{{display:grid;grid-template-columns:repeat(auto-fill,minmax(360px,1fr));gap:14px;margin-top:10px}}
.card{{background:var(--card);border:1px solid var(--line);border-radius:12px;overflow:hidden}}.card.dropped{{opacity:.55}}
.pair{{display:grid;grid-template-columns:1fr auto 1fr;align-items:center;gap:4px;background:#0b0d14;padding:6px}}.pair figure{{margin:0}}.pair img{{width:100%;aspect-ratio:16/9;object-fit:cover;display:block;border-radius:4px}}.pair figcaption{{font-size:12px;color:#a2a7b1;text-align:center}}.arrow{{color:#a2a7b1}}
.pair.none{{display:block;text-align:center;color:#a2a7b1;font-size:14px;padding:34px 6px}}
.body{{padding:10px 14px 12px}}.meta{{display:flex;flex-wrap:wrap;gap:8px;align-items:center;font-size:13px;color:var(--sub)}}.cid{{font-weight:700;color:var(--accent);font-family:Consolas,monospace}}
.b{{font-size:12px;font-weight:600;border-radius:4px;padding:0 6px;border:1px solid currentColor}}.b.chg{{color:var(--chg)}}.b.drop{{color:var(--drop)}}.b.keep{{color:var(--keep)}}
p.chg{{font-size:14px;border-left:3px solid var(--chg);padding:2px 0 2px 9px;margin-top:8px}}p.chg b{{color:var(--chg);margin-right:6px}}.dropped p.chg{{border-color:var(--drop)}}.dropped p.chg b{{color:var(--drop)}}
.b.k-easy{{color:#6fae7f}}.b.k-mid{{color:#c9a24a}}.b.k-hard{{color:#d9645a}}.how{{font-size:13px;color:var(--sub);margin-top:4px}}
.link{{font-size:13px;color:var(--sub);margin-top:6px}}.link.ok{{color:var(--accent)}}.link.bad{{color:var(--drop)}}
details{{margin-top:8px;font-size:13px;color:var(--sub)}}details img.ref{{width:100%;max-width:260px;border-radius:6px;margin-top:6px;display:block}}
.pause{{margin:24px 0 0;padding:12px 16px;border:2px dashed var(--accent);border-radius:12px}}.pause b{{color:var(--accent);margin-right:8px}}
</style></head><body><main>
<h1>스토리보드 구도 확인</h1>
<p class="lead">컷마다 Blender에서 잡은 1인칭 화면(시작 → 끝)임. 색과 디테일은 임시이고 <b>구도만</b> 보면 됨. 의견은 컷 ID로 전달 바람 (예: "M2-1 끝, 시식대가 잘림").</p>
<div class="cols">
<div class="box"><h2>원본 스토리보드에서 바뀐 점</h2><ul>
<li>사람은 화면에 안 나옴. 친구는 목소리와 흔적(남색 패딩이 걸린 의자)으로 표현함</li>
<li>손에 드는 소품(폰, 고기 팩, 집게)은 든 위치에 떠 있게 배치함. 손은 이미지 생성 때 프롬프트로 넣음</li>
<li>마트에서 폰은 주머니 속 (카트에 두지 않음). 폰 컷은 주머니에서 꺼내 드는 동작으로 시작하고, 진동은 소리(드르륵 · 알림음)로 알림. 캠핑에서는 테이블 위에 뒤집혀 있음. 알림 내용은 폰 결과 컷에서 처음 보임</li>
<li>생각 고르기 직전 컷(S1-3, C0-2)은 넓은 24mm 허브 화면으로 끝남</li>
<li>이어지는 컷은 앞 컷의 끝 화면과 다음 컷의 시작 화면을 똑같이 맞춤 (카드의 ▶ 표시). 그래서 일부 컷은 렌즈가 원본과 다름</li>
<li>삭제: S1-2 (S0-2와 중복), C0-3 (C0-2에 합침)</li>
<li>최종 시나리오(11/25) 반영 중: 담당 물건은 고기 · 쌈 · 음료, 시식과 M2는 라면, M4는 아무것도 안 담음. 마트 쪽은 반영됨</li>
<li>엔딩은 캠핑 결과의 계열 × 마트 추가 물건 유무로 정해짐: 부주의(C1 · C3) → E1 / E2, 과잉행동(C2 · C4) → E4 / E3, 충동(C5 · C6) → E6 / E5 (앞이 추가 물건 없음, 뒤가 라면 · 맥주)</li>
<li>두 단계 구조: 허브에서 초기 생각을 고름 → 다가가는 컷 → 그 자리에서 꼬리 생각을 고름 → 결과 컷</li>
<li>카드의 배지: 만드는 방식(영상 / 근접 이미지 / 폰 화면)과 난이도(쉬움 / 보통 / 어려움). 보통 · 어려움 컷은 만드는 법을 적어 둠</li>
<li>폰 화면: 폰을 드는 영상(장면마다 하나) → 엄지가 가장자리에 걸친 폰 근접 이미지 → 화면 내용은 Unity가 그림. 넘김은 화면 내용이 움직이고, 누를 때만 엄지가 움직임</li>
<li>손 동작은 건너뛰지 않고 동작 도중에 컷을 바꿈 (예: 컵이 올라오다 컷 → 컵이 내려가며 '맛있네')</li>
<li>원칙: 고른 생각이 성립하는 순간(보는 것, 먹는 것, 폰 화면)이 결과 영상 안에 반드시 들어 있어야 함</li>
<li>꼬리 생각에 따라 행동이 갈리는 결과는 나눔: C1(불 / 장작 / 옆 사이트), C6(눈치 / 봉지 / 스피커). 탄 고기 뒤에 친구 반응 컷(T-3) 추가</li>
<li>엔딩 5는 '한 군데만 더'(설거지)로 교체함 (E5-1~3). K3-1 뒤에 차창 컷(K3-2) 추가함</li>
</ul></div>
<div class="box"><h2>진행 상태</h2><ul>
<li>구도 완료: {done}컷 / 전체 {len([c for c in cuts if c['id'] not in DROPPED])}컷</li>
<li>소품의 무늬와 폰 화면은 임시 그림임 (막대·네모). 위치와 크기만 보면 됨</li>
<li>회색 마네킹 = 자리 표시용 사람 (정육 직원, 시식 직원, 계산원, 손님 4명). 위치·키·방향만 정한 것이고 이미지 생성 때 캐릭터 레퍼런스로 바꿈</li>
<li>지나가는 손님은 시작·끝 화면에 넣지 않음. 영상 프롬프트로 넣을 예정</li>
<li>식사 뒤 엔딩(E1, E3, E4, E6)은 식사 후 배치(그릴을 옆으로 치움, 먹고 난 접시)로 잡음</li>
</ul></div></div>
<div class="box"><h2>의견 주는 법</h2><ul>
<li>볼 것: 화면에 무엇이 어디에 얼마나 크게 보이는지 (구도). 색·질감·소품 무늬는 임시라 보지 않아도 됨</li>
<li>쓰는 형식: <b>컷 ID / 시작 또는 끝 / 문제 / 원하는 방향</b> — 예: "M2-1 / 끝 / 시식대 위쪽이 잘림 / 조금 뒤에서 넓게"</li>
<li>자주 나오는 종류: 더 넓게·더 가까이 / 왼쪽·오른쪽으로 / 꼭 보여야 할 물건이 안 보임 / 물건이 가려짐 / 컷을 빼거나 합치기</li>
<li>이야기 순서나 대사에 대한 의견은 따로 "스토리"라고 적어 구분함</li>
<li>모은 의견은 한 번에 반영함. 반영 후 이 페이지가 새 화면으로 바뀜</li>
</ul></div>
<ol class="flow"><li><a href="#O-3">0 시작 장면</a></li><li><a href="#S0-1">1 시작</a></li><li class="p">생각 고르기</li><li><a href="#M1-1">2 마트 결과</a></li><li><a href="#K0-1">3 캠핑장으로</a></li><li><a href="#C0-1">4 굽기 시작</a></li><li class="p">생각 고르기</li><li><a href="#C1-1">5 캠핑 결과</a></li><li><a href="#T-1">6 탄 고기</a></li><li><a href="#E1-1">7 엔딩</a></li></ol>
{''.join(parts)}
</main></body></html>"""
out = os.path.join(ROOT, "Docs", "storyboard_view.html")
open(out, "w", encoding="utf-8").write(page)
print(len(cuts), "cuts,", done, "with frames,", round(os.path.getsize(out) / 1e6, 2), "MB")
