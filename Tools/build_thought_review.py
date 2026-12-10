"""생각 문구 검토 페이지: 생각이 뜨는 순간의 아래 화면 그림 옆에 판정과 화면용 문구를 놓는다.

사용: python Tools/build_thought_review.py  →  Docs/thought_review.html, Docs/THOUGHT_TEXT_REVIEW.md
판정: ok = 그대로 / short = 화면용으로 줄임 / fix = 그 순간에 성립하지 않음 (고쳐야 함)
검토 내용은 아래 REVIEW 표에만 적는다 (생각 연결은 flow.json에서 읽음).
"""
import base64, html, io, json, os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
FLOW = json.load(open(os.path.join(ROOT, "Assets", "_Project", "Data", "flow.json"), encoding="utf-8"))

# 초기 생각: 원문 앞부분 → (판정, 화면용, 이유)
INITIAL = {
    "드디어 캠핑": ("ok", "드디어 캠핑 가는 날", ""),
    "맞다, 급하게": ("short", "맞다, 오늘 약 못 먹었네 / 어쩔 수 없지…", ""),
    "일단 고기": ("ok", "일단 고기 담으러 가볼까", ""),
    "아까 사려던": ("short", "아까 사려던 게 뭐였더라", "괄호 지문 '(폰 메모)'는 화면에 안 씀"),
    "저기 라면 1+1": ("ok", "저기 라면 1+1 / 행사하네?", "12/8 밤: 설문을 없애 ○○ 자리를 화면 속 물건으로. 12/8 밤 2차: 과자 → 라면 (세일 꼬리의 결과가 라면, 팔레트 맨 위에 라면 묶음)"),
    "저기는 라면": ("ok", "저기는 라면 / 시식 행사 중인가?", ""),
    "(진동)": ("short", "드르륵… / 연락 왔나?", "'(진동)'은 주머니 속 진동음으로 들리고, 글자는 의성어로"),
    "아까 주차장에서": ("fix", "아까 단톡방에 올라온 / 고양이 사진…", "O-4에서 고양이를 보기만 하고 사진을 안 찍음 → 12/9 사용자 결정: 찍지 않고, 친구가 단톡방에 올린 다른 고양이 사진을 봄 (Unity 폰 화면 = 단톡방 사진)"),
    "오 레고": ("short", "오, 장난감 코너다", "상표 이름 대신 일반 이름 (화면의 상자도 일반 블록)"),
    "지난번 캠핑": ("ok", "지난번 캠핑 재밌었는데", ""),
    "어? 고양이 캔맥주": ("ok", "어? 고양이 캔맥주다!", "12/8 밤: 설문을 없애 ○○ 자리를 냉장고의 고양이 캔맥주로"),
    "날씨가 좋아서": ("short", "날이 좋아서 그런가 / 가족들 많이 왔네", ""),
    "타닥타닥": ("ok", "타닥타닥, 불 소리 좋다", ""),
    "연기 엄청": ("short", "연기 엄청 나오네…", "괄호 지문 '(하늘로 시선 이동)'은 화면에 안 씀"),
    "아 오늘 웹툰": ("short", "웹툰 못 봤네 / 오늘 무슨 요일이지?", ""),
    "노래 좀": ("ok", "노래 좀 틀까?", ""),
    "테이블 세팅": ("short", "세팅하니까 / 캠핑 기분 난다", ""),
    "후... 하루하루": ("ok", "후… 하루하루 / 쉽지 않네", ""),
}
# 꼬리 생각 기본값: id → (판정, 화면용, 이유)
TAIL = {
    "m_color": ("ok", "와, 때깔 좋다", ""),
    "m_howmuch": ("fix", "몇 근 사기로 했더라? / 삼겹살이었나, 목살이었나", "12/9 사용자: 지금 문구는 이해가 안 됨 → 기억이 안 나서 두 팩을 비교하는 행동(M1-1 · M1-2)과 이어지게"),
    "m_list": ("short", "잠깐, 고기랑 / 쌈이랑 음료랑…", ""),
    "m_plenty": ("short", "저번엔 모자랐지 / 넉넉히 담자", ""),
    "m_smell": ("ok", "라면 냄새 장난 아니다", ""),
    "m_taste": ("short", "온 김에 / 시식이나 하고 갈까", ""),
    "m_put": ("ok", "아 이거 담을까 말까", ""),
    "m_yum": ("fix", "고기랑 같이 먹어도 / 괜찮겠는데?", "먹어 봐야 드는 생각. 고르는 문구는 먹기 전 기대로, '맛있네'는 M2-1c(컵이 내려가는 순간)의 흐르는 생각으로"),
    "m_shop": ("fix", "코팡이 더 싸지 않나?", "가격 비교는 결과 컷(쇼핑 앱)에서 함. '더 싸네, 담아 놔야지'는 M3-1s의 흐르는 생각으로"),
    "m_katalk": ("ok", "카톡이 언제 / 이렇게 쌓였지", ""),
    "m_homework": ("ok", "맞다, 이번 주 과제…", ""),
    "m_team": ("ok", "팀플 단톡 / 답장해야 하는데", ""),
    "m_notice": ("short", "웬 공지? / 성적 나왔나?", ""),
    "m_longtime": ("short", "오? 이 사진 / 진짜 오랜만이다ㅋㅋ", ""),
    "m_where": ("short", "그때 찍은 사진 / 어디 있더라", ""),
    "m_catdoll": ("short", "저 인형, 아까 그 / 고양이랑 똑같네!", ""),
    "m_pricey": ("ok", "어릴 때도 비쌌지만 / 여전히 비싸네", ""),
    "m_kids": ("ok", "요즘은 무슨 캐릭터가 / 제일 인기 있나?", ""),
    "m_s2": ("ok", "어릴 때 갖고 놀던 블록 / 아직도 나오네?", ""),
    "m_mallow": ("ok", "마시멜로 구워 먹었던 게 / 좋았지", ""),
    "m_bag": ("ok", "맥주 사면 고양이 보냉백 / 주는 거야?", ""),
    "m_dmart": ("fix", "한정판이래… / 오늘 아니면 못 사겠지?", "12/9 사용자 결정 (설문을 빼서 d마트 맥락이 없어짐)"),
    "m_cute": ("fix", "귀엽다… / 캠핑 가서 마시면 딱이겠다", "12/9 사용자 결정 (설문을 빼서 맥락을 캠핑으로)"),
    "c_warm": ("ok", "저 불에 고기 구우면 / 바로 익겠는데", ""),
    "c_family": ("short", "우리 가족도 / 또 놀러 갈 수 있을까", ""),
    "c_laugh": ("fix", "왜 이렇게 / 웃음소리가 나지?", "그 순간 조리대 쪽 웃음소리가 들려야 성립 → 소리 추가"),
    "c_child": ("short", "어릴 때 가족 캠핑 / 생각난다", ""),
    "c_table": ("short", "저 테이블 괜찮다 / 어디 거지?", ""),
    "c_wood": ("short", "장작 직접 / 패신 건가..?", "'(내가 도끼질 하는 상상)'은 위 화면 그림으로"),
    "c_future": ("ok", "앞으로 뭐 하며 / 살아야 할까", ""),
    "c_asmr": ("ok", "시험 기간에 모닥불 ASMR / 듣던 거 생각나네", ""),
    "c_grad": ("ok", "벌써 날짜가… / 졸업도 얼마 안 남았네", ""),
    "c_tomorrow": ("ok", "내일 뭐 해야 / 했더라…", ""),
    "c_star": ("short", "별 많다… / 저건 무슨 별자리지?", ""),
    "c_space": ("ok", "우주는 끝이 있을까", ""),
    "c_webtoon": ("short", "예전 그 웹툰 / 제목이 뭐였지?", ""),
    "c_pop": ("ok", "갑자기 / 팝송 듣고 싶다", ""),
    "c_insta": ("short", "인스타에 저장해 둔 거 / 있었는데", ""),
    "c_speaker": ("ok", "스피커 어디 있지?", ""),
    "c_angry": ("ok", "아까 늦어서 / 애들 화났으려나", "모든 경로가 친구 전화(K0-1) → 급하게 계산대로 가므로 항상 늦음"),
    "c_minsu": ("short", "민수 뭐 찾나? / 저거 갖다줄까", "허브에서 민수가 조리대 위 상자를 뒤적이는 자세로 고침 (11/27)"),
}
# 묶음마다 달라지는 것: (초기 생각 앞부분, 꼬리 id) → (판정, 화면용, 이유)
OVERRIDE = {
    ("아까 사려던", "m_katalk"): ("fix", "카톡이 언제 / 이렇게 쌓였지", "메모 화면 위에 알림 배너('카톡 32')가 보여야 성립 → Unity 폰 화면에 배너"),
    ("아까 사려던", "m_homework"): ("fix", "맞다, 이번 주 과제…", "같은 배너 줄에 과제 마감 알림"),
    ("아까 사려던", "m_notice"): ("fix", "웬 공지? / 성적 나왔나?", "같은 배너 줄에 공지 알림"),
    ("저기 라면 1+1", "m_put"): ("ok", "아 이거 담을까 말까", "12/8 밤 2차: 팔레트 맨 위에 라면 묶음을 진열함 (Tools/blender_sale_ramen.py) → 결과(M2) 라면과 이어짐"),
    ("저기는 라면", "m_put"): ("fix", "아 이거 담을까 말까", "시식대 옆에 라면 묶음이 진열돼 보여야 성립 → 마트 모델에 묶음 쌓기"),
    ("(진동)", "m_longtime"): ("fix", "오? 이 사진 / 진짜 오랜만이다ㅋㅋ", "잠금 화면에 'n년 전 오늘' 추억 알림(사진 썸네일)이 있어야 성립"),
    ("아까 주차장에서", "m_catdoll"): ("fix", "이런 고양이 인형 / 장난감 코너에 있으려나?", "폰을 보는 중이라 인형이 화면에 없고, 장난감 코너에 간 적도 없음 (12/9 사용자) → 사진을 보다 찾으러 감. '똑같이 생겼네!'는 M5-3(인형을 집는 순간)의 흐르는 생각으로"),
    ("아까 주차장에서", "m_katalk"): ("fix", "카톡이 언제 / 이렇게 쌓였지", "사진첩 위에 알림 배너가 보여야 성립"),
    ("아까 주차장에서", "m_notice"): ("fix", "웬 공지? / 성적 나왔나?", "같은 배너"),
    ("지난번 캠핑", "m_longtime"): ("short", "찍었던 사진 중에 웃긴 거 / 진짜 많았는데 뭐였지?", "매대 앞이라 '이 사진'이 화면에 없어, 이 묶음에서만 이 문구로 보여 줌 (결과는 같음)"),
    ("오 레고", "m_where"): ("short", "전에 사고 싶던 거 캡처해 뒀는데 / 갤러리에 있나?", "장난감 앞에서는 '그때 찍은 사진'보다 캡처해 둔 물건이 자연스러워, 이 묶음에서만 이 문구로 (결과는 같음)"),
    ("연기 엄청", "c_grad"): ("short", "졸업도 이제 / 얼마 안 남았네", "하늘만 보여서 '벌써 날짜가'의 계기(날짜)가 없어, 이 묶음에서만 이 문구로. 날짜를 본 웹툰 묶음에서는 원문"),
    ("후... 하루하루", "c_grad"): ("short", "졸업도 이제 / 얼마 안 남았네", "날짜가 보이지 않아 이 묶음에서만 이 문구로 (위와 같음)"),
    ("타닥타닥", "c_table"): ("short", "이 테이블 괜찮다 / 어디 거지?", ""),
    ("노래 좀", "c_table"): ("short", "이 테이블 괜찮다 / 어디 거지?", "우리 테이블"),
    ("테이블 세팅", "c_table"): ("short", "이 테이블 괜찮다 / 어디 거지?", "우리 테이블"),
}
FLOWING = [  # 흐르는 생각: 결과 컷 도중 위 화면에 잠깐 맺혔다 흩어짐 (고르지 않음)
    ("M2-1c", "시식 컵이 내려가는 순간", "맛있네"),
    ("M3-1s", "쇼핑 앱에 가격이 뜨는 순간", "코팡이 더 싸네, 담아 놔야지"),
    ("M5-3", "인형 앞에서 머뭇거릴 때", "오 이런 고양이 인형도 파려나?"),   # 12/9 사용자 메모
    ("M5-2k", "상자들을 둘러볼 때", "종류 다양하네 · 저건 전에도 있던 건데"),
    ("M3-2", "고개를 들면 시계가 넘어가 있음", "어? 벌써 시간이…"),
]
OUTSIDE = [  # 문구 밖에서 고칠 것
    ("Unity 폰 화면", "MA-6 · MA-6r 폰 = 단톡방에 친구가 올린 고양이 사진 (12/9, 셔터음 대신)", "마트에서 고양이 사진을 볼 근거"),
    ("Unity 폰 화면", "메모 · 사진첩 위 알림 배너 + 잠금 화면 알림 5종(카톡 · 과제 · 팀플 · 공지 · 추억)", "카톡 · 과제 · 공지 · 추억 생각의 계기"),
    ("Blender 마트", "할인 팔레트와 시식대 옆에 라면 묶음 진열", "'담을까 말까' → 라면을 담는 결과"),
    ("소리", "C1c-1 끝에 조리대 쪽 웃음소리", "'웃음소리가 들리지'"),
]
LABEL = {"ok": "그대로", "short": "줄임", "fix": "고쳐야 함"}


def lookup(table, key):
    for k, v in table.items():
        if key.startswith(k):
            return v
    return ("ok", key, "")


def thumb(cid, end=True, w=300):
    from PIL import Image
    p = os.path.join(ROOT, "Art", "Renders", "conti", f"{cid}_{'end' if end else 'start'}.png")
    if not os.path.exists(p):
        return ""
    im = Image.open(p).convert("RGB"); im.thumbnail((w, w))
    b = io.BytesIO(); im.save(b, "JPEG", quality=78)
    return "data:image/jpeg;base64," + base64.b64encode(b.getvalue()).decode()


def groups():
    """(장면, 허브, 초기 생각, [꼬리]) 목록과 판정"""
    out = []
    T = FLOW["tutorial"]
    if T.get("initial"):   # 12/5부터 고르는 연습 생각이 없음
        out.append(("시작 장면 (연습)", None, None, {"text": T["initial"], "rv": lookup(INITIAL, T["initial"])},
                    [{"id": "tutorial", "text": T["tail"], "rv": lookup(INITIAL, T["tail"])}]))
    for sc, name in (("mart", "마트"), ("camp", "캠핑장")):
        S = FLOW[sc]
        for x in S["initial"]:
            tails = []
            for k in x["tails"]:
                ov = next((v for (pre, tid), v in OVERRIDE.items() if tid == k and x["text"].startswith(pre)), None)
                tails.append({"id": k, "text": S["tails"][k]["text"], "result": S["tails"][k]["result"], "rv": ov or TAIL.get(k, ("ok", S["tails"][k]["text"], ""))})
            out.append((name, S["hub"], x["approach"][-1], {"text": x["text"], "rv": lookup(INITIAL, x["text"])}, tails))
    return out


def counts(gs):
    c = {"ok": 0, "short": 0, "fix": 0}
    for *_, ini, tails in gs:
        for it in [ini] + tails:
            c[it["rv"][0]] += 1
    return c


def build_html(gs):
    c = counts(gs)
    E = html.escape
    fixes = [(g, it) for g in gs for it in [g[3]] + g[4] if it["rv"][0] == "fix"]
    css = """
    *{box-sizing:border-box} body{margin:0;font:15px/1.55 'Pretendard','Malgun Gothic',sans-serif;background:#F4F2EE;color:#1E2129}
    header{background:#0B0D14;color:#F4F2EE;padding:28px 20px} header h1{margin:0 0 6px;font-size:24px} header p{margin:0;opacity:.75}
    main{max-width:1180px;margin:0 auto;padding:20px 16px 60px}
    .sum{display:flex;gap:12px;flex-wrap:wrap;margin:6px 0 18px}.sum div{background:#fff;border-radius:10px;padding:12px 16px;min-width:150px}
    .sum b{display:block;font-size:26px}.chip{display:inline-block;border-radius:999px;padding:1px 10px;font-size:12px;font-weight:700;white-space:nowrap}
    .ok{background:#E3EEDF;color:#2F5A25}.short{background:#E7EAF2;color:#34405E}.fix{background:#FBE1D8;color:#9A3412}
    h2{margin:34px 0 10px;font-size:20px} .rule{background:#fff;border-radius:10px;padding:14px 18px} .rule li{margin:3px 0}
    .card{background:#fff;border-radius:12px;margin:14px 0;overflow:hidden;display:grid;grid-template-columns:300px 1fr}
    .card .pic{background:#0B0D14;padding:10px;color:#cfd2d8;font-size:12px}.card .pic img{width:100%;display:block;border-radius:6px;margin:4px 0 8px}
    .card .body{padding:14px 16px}.ini{font-size:17px;font-weight:700;margin-bottom:2px}.scr{font-size:16px;color:#0B0D14}
    .scr span{color:#8A8F99} table{width:100%;border-collapse:collapse;margin-top:8px} td{border-top:1px solid #ECEAE5;padding:7px 6px;vertical-align:top}
    td.c{width:84px} td.o{color:#5B606B;width:34%} td.n{font-weight:600} .why{display:block;font-weight:400;color:#9A3412;font-size:13px;margin-top:2px}
    .res{color:#8A8F99;font-size:12px;font-weight:400}
    .fixlist li{margin:6px 0} .note{color:#5B606B;font-size:13px}
    @media (max-width:760px){.card{grid-template-columns:1fr} td.o{display:none}}
    """
    def scr(t):
        return E(t).replace(" / ", "<br>")
    h = [f"<!doctype html><html lang=ko><meta charset=utf-8><meta name=viewport content='width=device-width,initial-scale=1'><title>생각 문구 검토</title><style>{css}</style>",
         "<header><h1>생각 문구 검토</h1><p>생각이 뜨는 순간 아래 화면에 무엇이 보이는지 옆에 두고, 그 생각이 그때 성립하는지 봄. 문구는 팀이 확정.</p></header><main>",
         f"<div class=sum><div><b>{c['ok']}</b><span class='chip ok'>그대로</span></div><div><b>{c['short']}</b><span class='chip short'>줄임</span> 화면용으로 짧게</div><div><b>{c['fix']}</b><span class='chip fix'>고쳐야 함</span> 그 순간 성립 안 함</div></div>",
         "<div class=rule><b>기준 세 줄</b><ol><li><b>초기 생각</b>은 허브 화면(멈춤)에 보이거나 들리는 것, 또는 기분 · 기억에서.</li>"
         "<li><b>꼬리 생각</b>은 다가가는 컷의 <b>끝 화면</b>에서 이미 알 수 있는 것만. 먹어 봐야 · 비교해 봐야 드는 생각은 결과 컷의 <b>흐르는 생각</b>(고르지 않고 위 화면에 잠깐 맺혔다 흩어짐)으로.</li>"
         "<li><b>화면용 문구</b>는 한 줄 10자 안팎, 최대 2줄. 괄호 지문은 화면에 안 씀(소리 · 아래 화면 · 위 화면 그림이 대신).</li></ol></div>",
         "<h2>고쳐야 할 것 한눈에</h2>"]
    kinds = [("결과를 미리 말함 → 문구를 '하기 전' 생각으로, 원문은 흐르는 생각으로", lambda r: "흐르는 생각" in r),
             ("화면 · 소리를 더하면 문구 그대로 성립", lambda r: any(k in r for k in ("배너", "알림", "진열", "셔터", "소리 추가", "자세", "1+1"))),
             ("그 순간 계기가 없음 → 문구를 바꿈", lambda r: True)]
    used = set()
    for title, test in kinds:
        items = [(g, it) for g, it in fixes if id(it) not in used and test(it["rv"][2])]
        if not items:
            continue
        h.append(f"<h3 style='margin:16px 0 4px;font-size:16px'>{E(title)} <span class='chip fix'>{len(items)}</span></h3><ol class=fixlist>")
        for g, it in items:
            used.add(id(it))
            where = g[3]["text"] if it is not g[3] else "초기 생각"
            new = it["rv"][1].replace(" / ", " ")
            prop = "" if new.replace(" ", "") in it["text"].replace(" ", "") else f"<span class='chip ok'>제안</span> <b>{E(new)}</b><br>"
            h.append(f"<li><b>{E(it['text'])}</b> <span class=note>← {E(where)}</span><br>{prop}"
                     f"<span class=note>{E(it['rv'][2])}</span></li>")
        h.append("</ol>")
    cur = None
    for name, hub, ap, ini, tails in gs:
        if name != cur:
            cur = name; h.append(f"<h2>{E(name)}</h2>")
        pic = []
        if hub:
            pic.append(f"초기 생각이 뜨는 화면 (허브 {hub})<img src='{thumb(hub)}'>")
        if ap:
            pic.append(f"꼬리 생각이 뜨는 화면 ({ap} 끝)<img src='{thumb(ap)}'>")
        if not pic:
            pic.append("위 화면 연습 (아래 화면은 어둡게 대기)")
        st, sc_, why = ini["rv"]
        h.append(f"<div class=card><div class=pic>{''.join(pic)}</div><div class=body>"
                 f"<div class=ini>{E(ini['text'])} <span class='chip {st}'>{LABEL[st]}</span></div>"
                 f"<div class=scr><span>화면용</span> {scr(sc_)}</div>" + (f"<span class=why>{E(why)}</span>" if why else "") + "<table>")
        for t in tails:
            st, sc_, why = t["rv"]
            res = f" <span class=res>→ {t.get('result', '')}</span>" if t.get("result") else ""
            h.append(f"<tr><td class=c><span class='chip {st}'>{LABEL[st]}</span></td><td class=o>{E(t['text'])}{res}</td>"
                     f"<td class=n>{scr(sc_)}" + (f"<span class=why>{E(why)}</span>" if why else "") + "</td></tr>")
        h.append("</table></div></div>")
    h.append("<h2>흐르는 생각 (새 제안 · 고르지 않음)</h2><div class=rule><table>")
    for cid, when, text in FLOWING:
        h.append(f"<tr><td><img src='{thumb(cid, w=200)}' style='width:200px;border-radius:6px'></td><td><b>{E(cid)}</b> {E(when)}</td><td class=n>{E(text)}</td></tr>")
    h.append("</table></div><h2>문구 밖에서 고칠 것</h2><div class=rule><table>")
    for who, what, why in OUTSIDE:
        h.append(f"<tr><td class=c><span class='chip short'>{E(who)}</span></td><td class=n>{E(what)}</td><td class=o>{E(why)}</td></tr>")
    h.append("</table></div><p class=note>만든 도구: Tools/build_thought_review.py (검토 내용은 이 파일의 표). 연결은 Assets/_Project/Data/flow.json.</p></main></html>")
    return "".join(h)


def build_md(gs):
    c = counts(gs)
    L = ["# 생각 문구 검토", "", "> 한눈에 보는 버전(아래 화면 그림 포함): `Docs/thought_review.html`. 이 파일은 같은 내용의 글 버전. `python Tools/build_thought_review.py`로 둘 다 다시 만듦.", "",
         f"그대로 {c['ok']} · 줄임 {c['short']} · **고쳐야 함 {c['fix']}**", "",
         "기준: 초기 생각은 허브 화면에서 보이는 · 들리는 것이나 기분에서 / 꼬리 생각은 다가가는 컷 끝 화면에서 이미 알 수 있는 것만 / 화면용 문구 10자 안팎 × 최대 2줄, 괄호 지문 안 씀.", "",
         "## 고쳐야 할 것", ""]
    for g in gs:
        for it in [g[3]] + g[4]:
            if it["rv"][0] == "fix":
                L.append(f"- **{it['text']}** (← {g[3]['text'] if it is not g[3] else '초기 생각'}) → {it['rv'][1]}  \n  {it['rv'][2]}")
    cur = None
    for name, hub, ap, ini, tails in gs:
        if name != cur:
            cur = name; L += ["", f"## {name}"]
        L += ["", f"### {ini['text']} — {LABEL[ini['rv'][0]]}" + (f" (꼬리 생각은 {ap} 끝 화면)" if ap else ""), f"화면용: {ini['rv'][1]}", "",
              "| 판정 | 지금 문구 | 화면용 제안 · 이유 |", "| --- | --- | --- |"]
        for t in tails:
            st, sc_, why = t["rv"]
            L.append(f"| {LABEL[st]} | {t['text']} | {sc_}{' — ' + why if why else ''} |")
    L += ["", "## 흐르는 생각 (새 제안)", "", "| 결과 컷 | 순간 | 생각 |", "| --- | --- | --- |"] + [f"| {a} | {b} | {c_} |" for a, b, c_ in FLOWING]
    L += ["", "## 문구 밖에서 고칠 것", "", "| 담당 | 무엇 | 왜 |", "| --- | --- | --- |"] + [f"| {a} | {b} | {c_} |" for a, b, c_ in OUTSIDE]
    return "\n".join(L) + "\n"


if __name__ == "__main__":
    gs = groups()
    open(os.path.join(ROOT, "Docs", "thought_review.html"), "w", encoding="utf-8").write(build_html(gs))
    open(os.path.join(ROOT, "Docs", "THOUGHT_TEXT_REVIEW.md"), "w", encoding="utf-8").write(build_md(gs))
    # Unity 위 화면 프로토타입이 쓰는 화면용 문구 (원문 → 제안). 팀 확정 전의 제안값
    screen = {}
    for *_, ini, tails in gs:
        for it in [ini] + tails:
            if not it["rv"][1].startswith("("):
                screen.setdefault(it["text"], it["rv"][1])
    for k, v in TAIL.items():   # 묶음에 따라 다른 제안이 있는 꼬리 생각은 기본 제안으로
        for sc in ("mart", "camp"):
            if k in FLOW[sc]["tails"]:
                screen[FLOW[sc]["tails"][k]["text"]] = v[1]
    by_initial = {}   # 같은 꼬리 생각을 초기 생각에 따라 다른 문구로 (OVERRIDE). Unity는 이 값을 먼저 찾고 없으면 screen
    for *_, ini, tails in gs:
        for it in tails:
            if it["rv"][1] != screen.get(it["text"]) and not it["rv"][1].startswith("("):
                by_initial.setdefault(ini["text"], {})[it["text"]] = it["rv"][1]
    json.dump({"note": "화면용 짧은 문구 제안 (Tools/build_thought_review.py가 만듦, 팀 확정 전). ' / ' = 줄바꿈. by_initial = 초기 생각에 따라 달라지는 꼬리 생각 문구",
               "screen": screen, "by_initial": by_initial},
              open(os.path.join(ROOT, "Assets", "_Project", "Data", "screen_text.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(counts(gs), os.path.getsize(os.path.join(ROOT, "Docs", "thought_review.html")) // 1024, "KB")
