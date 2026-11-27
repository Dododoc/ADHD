"""분기 데이터 파일을 만든다: 초기 생각 → 꼬리 생각 → 결과 → 재생할 컷 → 엔딩.

사용: python Tools/build_flow.py
출력: Assets/_Project/Data/flow.json (Unity와 클릭 콘티가 같이 읽는 기준 파일)
기준: FigJam '시나리오 최종'의 연결선(11/25 저녁 확인), Docs/SCENARIO_FINAL_REVIEW.md 5·7·8장
      + FigJam '건 형 여기보세요' 영역의 문구 수정(11/27): 초기 생각 2개, 꼬리 생각 6개. 같은 꼬리 생각을 초기 생각에 따라
        다른 문구로 보여 주는 것은 Tools/build_thought_review.py의 OVERRIDE → screen_text.json의 by_initial
검사: 꼬리 생각마다 결과와 컷이 있는지, 컷이 좌표 파일과 렌더에 있는지, 초기 생각이 가리키는 꼬리 생각이 있는지
"""
import json, os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))

# 꼬리 생각: 키 = (문구, 결과, 재생 컷)
MART_TAILS = {
 "m_color": ("와 이거 때깔 좋다", "M1", ["M1-1", "M1-2"]),
 "m_howmuch": ("삼겹살 몇 근, 목살 몇 근?", "M1", ["M1-1", "M1-2"]),
 "m_list": ("잠깐만...사야 할 게 고기랑, 쌈이랑, 음료랑..", "M1", ["M1-1m", "M1-1mr", "M1-1", "M1-2"]),
 "m_plenty": ("저번에 고기 좀 부족했으니까 넉넉히 담자", "M1", ["M1-1", "M1-2", "M1-3"]),
 "m_smell": ("아 라면냄새 장난 아니다", "M2", ["M2-1", "M2-1b", "M2-1c", "M2-2"]),
 "m_taste": ("이쪽으로 온 김에 라면 시식이나 하고 가자", "M2", ["M2-1", "M2-1b", "M2-1c", "M2-2"]),
 "m_yum": ("맛있네. 이따 고기랑 같이 먹으면 괜찮겠는데?", "M2", ["M2-1", "M2-1b", "M2-1c", "M2-2"]),
 "m_put": ("아 이거 담을까 말까", "M2", ["M2-1", "M2-1b", "M2-1c", "M2-2"]),
 "m_shop": ("코팡이 더 싸네, 장바구니 담아놔야겠다", "M3", ["M3-1s", "M3-2"]),
 "m_katalk": ("언제 카톡이 이렇게 쌓였지", "M3", ["M3-1c", "M3-2"]),
 "m_homework": ("아 맞다 이번 주 과제…", "M3", ["M3-1", "M3-2"]),
 "m_team": ("팀플 단톡 답장해야 하는데", "M3", ["M3-1g", "M3-2"]),
 "m_notice": ("갑자기 웬 공지? 중간 성적은 언제 올라오지?", "M3", ["M3-1n", "M3-2"]),
 "m_mallow": ("마시멜로 구워먹었던 게 좋았지", "M4", ["M4-1", "M4-2"]),
 "m_where": ("아 그때 사진 찍어놓은 거 있었는데 어딨지", "M4", ["M4-1g", "M4-1", "M4-2"]),
 "m_longtime": ("오? 이 사진 진짜 오랜만이다ㅋㅋㅋㅋㅋ", "M4", ["M4-1", "M4-2"]),
 "m_pricey": ("어릴 때도 비쌌지만 여전히 비싸네", "M5", ["M5-1", "M5-2"]),
 "m_kids": ("요즘은 무슨 캐릭터가 제일 인기있나?", "M5", ["M5-1", "M5-2"]),
 "m_catdoll": ("오! 이 인형 아까 봤던 고양이랑 똑같이 생겼네", "M5", ["M5-1", "M5-3"]),
 "m_s2": ("[설문S2] ○○ 아직도 나오네?", "M5", ["M5-1", "M5-2"]),
 "m_bag": ("맥주 사면 ○○ 보냉백 주는 거야?", "M6", ["M6-1", "M6-2"]),
 "m_dmart": ("앞으로 d마트 올 일 없는데.. 아 오늘 아니면 못 사는데 어쩌지", "M6", ["M6-1", "M6-2"]),
 "m_cute": ("아 귀엽다.. 맥주 살 겸 이걸로 하나 살까", "M6", ["M6-1", "M6-2"]),
}
MART_INITIAL = [
 ("일단 고기 담으러 가볼까", ["m_color", "m_howmuch", "m_list", "m_plenty", "m_smell", "m_taste"]),
 ("아까 사려던 게 뭐였더라 (폰 메모)", ["m_howmuch", "m_list", "m_katalk", "m_homework", "m_notice"]),
 ("저기 ○○ 세일 행사하네? [설문S1]", ["m_smell", "m_taste", "m_put", "m_shop"]),
 ("저기는 라면 시식행사 중인가?", ["m_smell", "m_taste", "m_yum", "m_put"]),
 ("(진동) 뭐지 연락왔나", ["m_katalk", "m_homework", "m_team", "m_notice", "m_longtime"]),
 ("아까 주차장에서 본 고양이 사진...", ["m_where", "m_longtime", "m_catdoll", "m_katalk", "m_notice"]),
 ("오 레고 코너다", ["m_pricey", "m_kids", "m_catdoll", "m_s2", "m_where"]),
 ("지난번 캠핑 진짜 재밌었는데", ["m_mallow", "m_where", "m_longtime", "m_plenty"]),
 ("[설문S3] 어? ○○다!", ["m_bag", "m_dmart", "m_cute", "m_kids"]),
]
CAMP_TAILS = {
 "c_warm": ("저 불에 고기 구우면 바로 익겠는데", "C1", ["C1-1"]),
 "c_wood": ("장작 저거 직접 하신건가..? (내가 도끼질 하는 상상)", "C1", ["C1b-1"]),
 "c_family": ("우리 가족도 나중에 가족끼리 또 놀러갈 수 있을까?", "C1", ["C1c-1"]),
 "c_grad": ("벌써 날짜가.. 이제 졸업도 얼마 안 남았구나", "C2", ["C2-1"]),
 "c_future": ("앞으로 뭘 하며 살아야할까", "C2", ["C2-1"]),
 "c_laugh": ("애들은 잘 정리하고 있나? 왜 이리 웃음 소리가 들리지", "C2", ["C2b-1"]),
 "c_child": ("어릴 때 가족들이랑 캠핑 갔었던 게 생각나네", "C3", ["C3-1"]),
 "c_asmr": ("시험기간에 모닥불 asmr 듣던 거 생각나네", "C3", ["C3-1"]),
 "c_webtoon": ("예전에 봤던 그 웹툰 제목이 뭐였지?", "C3", ["C3-1"]),
 "c_tomorrow": ("내일 해야 하는 게 뭐였더라..", "C4", ["C4-1"]),
 "c_star": ("아 별 많다. 저 별자리 이름이 뭐지", "C4", ["C4-1"]),
 "c_space": ("우주는 끝이 있을까", "C4", ["C4-1"]),
 "c_pop": ("아 갑자기 팝송 듣고 싶다", "C5", ["C5-1m"]),
 "c_insta": ("맞다, 전에 나중에 보려고 인별에 저장해놓은 거 있었는데", "C5", ["C5-1i"]),
 "c_table": ("캠핑테이블 괜찮다 무슨 제품이지", "C5", ["C5-1s"]),
 "c_angry": ("아까 늦어서 애들 화 많이 났을까?", "C6", ["C6a-1"]),
 "c_minsu": ("민수 뭐 찾는 것 같은데 저건가? 내가 갖다줘야겠다", "C6", ["C6b-1"]),
 "c_speaker": ("스피커가 어딨지?", "C6", ["C6c-1"]),
}
CAMP_INITIAL = [
 ("날씨가 좋아서 그런가 다른 가족들도 많이 왔네", ["c_warm", "c_family", "c_laugh", "c_child", "c_table"]),
 ("타닥타닥 불 소리 좋다", ["c_warm", "c_wood", "c_family", "c_future", "c_child", "c_asmr"]),
 ("연기 엄청 나오네.. (하늘로 시선 이동)", ["c_grad", "c_future", "c_tomorrow", "c_star", "c_space"]),
 ("아 오늘 웹툰 못 봤는데. 오늘 무슨 요일이더라?", ["c_grad", "c_webtoon", "c_tomorrow", "c_pop", "c_insta"]),
 ("노래 좀 틀까?", ["c_webtoon", "c_pop", "c_insta", "c_table", "c_speaker"]),
 ("테이블 세팅해놓으니까 캠핑 기분 나네", ["c_pop", "c_table", "c_angry", "c_minsu", "c_speaker"]),
 ("후... 하루하루 쉽지 않네", ["c_grad", "c_future", "c_tomorrow", "c_pop", "c_angry"]),
]
# 두 단계 구조: 초기 생각 → 다가가는 컷(approach) → 그 자리에서 꼬리 생각 → 결과 컷
APPROACH = {
 "일단 고기 담으러 가볼까": ["MA-1"], "아까 사려던 게 뭐였더라 (폰 메모)": ["MA-2"], "저기 ○○ 세일 행사하네? [설문S1]": ["MA-3"],
 "저기는 라면 시식행사 중인가?": ["M2-1"], "(진동) 뭐지 연락왔나": ["MA-5"], "아까 주차장에서 본 고양이 사진...": ["MA-6"],
 "오 레고 코너다": ["M5-1"], "지난번 캠핑 진짜 재밌었는데": ["MA-8"], "[설문S3] 어? ○○다!": ["M6-1"],
 "날씨가 좋아서 그런가 다른 가족들도 많이 왔네": ["C1c-1"], "타닥타닥 불 소리 좋다": ["C1-1"], "연기 엄청 나오네.. (하늘로 시선 이동)": ["C4-1"],
 "아 오늘 웹툰 못 봤는데. 오늘 무슨 요일이더라?": ["CA-4"], "노래 좀 틀까?": ["CA-5", "CA-5r"], "테이블 세팅해놓으니까 캠핑 기분 나네": ["CA-6", "CA-6r"], "후... 하루하루 쉽지 않네": ["CA-7", "CA-7r"],
}
# 다가가는 컷이 폰을 든 자세로 끝나면, 결과가 허브 화면에서 시작할 때만 이 컷을 먼저 재생한다
RETURN = {"아까 사려던 게 뭐였더라 (폰 메모)": "MA-2r", "(진동) 뭐지 연락왔나": "MA-5r", "아까 주차장에서 본 고양이 사진...": "MA-6r",
          "아 오늘 웹툰 못 봤는데. 오늘 무슨 요일이더라?": "CA-4r"}
# 다가가는 컷으로도 쓰이는 결과 컷은 뒤에 이어질 컷을 붙인다 (다가가는 컷에서 이미 본 컷은 결과에서 건너뜀)
CAMP_TAILS["c_family"] = (CAMP_TAILS["c_family"][0], "C1", ["C1c-1", "C1c-2"])
CAMP_TAILS["c_warm"] = (CAMP_TAILS["c_warm"][0], "C1", ["C1-1", "C3-1"])
for _k in ("c_tomorrow", "c_star", "c_space"):
    CAMP_TAILS[_k] = (CAMP_TAILS[_k][0], "C4", ["C4-1", "C4-2"])

MART_RESULTS = {  # 유형: 빠뜨림 = 추가 물건 없음 / 더함 = 추가 물건 있음. cart = 계산대 카트 컷
 "M1": {"name": "고기 비교에 빠짐", "type": "빠뜨림", "meat": True, "drink": False, "extra": None, "cart": ["K2a-1"]},
 "M2": {"name": "시식 · 라면", "type": "더함", "meat": True, "drink": True, "extra": "라면", "cart": ["K2b-1"]},
 "M3": {"name": "폰에 빠짐", "type": "빠뜨림", "meat": False, "drink": True, "extra": None, "cart": ["K2g-1", "K2a-1"]},
 "M4": {"name": "갤러리 추억", "type": "빠뜨림", "meat": True, "drink": False, "extra": None, "cart": ["K2a-1"]},
 "M5": {"name": "장난감 코너", "type": "빠뜨림", "meat": False, "drink": False, "extra": None, "cart": ["K2-1", "K2a-1"]},
 "M6": {"name": "콜라보 맥주", "type": "더함", "meat": True, "drink": True, "extra": "맥주", "cart": ["K2d-1"]},
}
CAMP_RESULTS = {
 "C1": {"name": "다른 곳에 시선", "family": "부주의"}, "C3": {"name": "친구 말을 흘려들음", "family": "부주의"},
 "C2": {"name": "걱정이 휘몰아침", "family": "과잉행동"}, "C4": {"name": "별 → 우주", "family": "과잉행동"},
 "C5": {"name": "폰으로 이것저것", "family": "충동"}, "C6": {"name": "친구들 테이블로", "family": "충동"},
}
ENDING_RULE = {"부주의": {"빠뜨림": "E1", "더함": "E2"}, "과잉행동": {"빠뜨림": "E4", "더함": "E3"}, "충동": {"빠뜨림": "E6", "더함": "E5"}}
ENDINGS = {  # 변형: 라면 / 맥주 / 음료(M3일 때)
 "E1": {"name": "뭐였더라?", "clips": ["E1-1", "E1-2"], "drink": ["E1-1d", "E1-2"]},
 "E2": {"name": "놓치지 않을 거예요", "clips": ["E2-1", "E2-2"], "맥주": ["E2-1b", "E2-2"]},
 "E3": {"name": "다음, 다음!", "clips": ["E3-1", "E3-2"], "맥주": ["E3-1b", "E3-2"]},
 "E4": {"name": "가만히 있는데도 바빠", "clips": ["E4-1", "E4-2"]},
 "E5": {"name": "브레이크 고장", "clips": ["E5-1", "E5-2", "E5-2c"], "맥주": ["E5-1b", "E5-2b"]},
 "E6": {"name": "더 중요한 것 같았어", "clips": ["E6-1", "E6-2", "E6-3"], "drink": ["E6-1d", "E6-2", "E6-3"]},
}
SEQ = {
 "opening": ["O-3", "O-4", "S0-1", "S0-2", "S1-1", "S1-3"],
 "to_checkout": ["K0-1", "K1-1"],
 "to_camp": ["K3-1", "K3-2", "K4-1", "K4-2", "C0-1", "C0-2"],
 "burnt": ["T-1", "T-2", "T-3"],
}


def hub_start():
    """허브 화면에서 시작하는 컷 목록 (돌아오는 컷을 넣을지 판단용)."""
    out = []
    for sc, hub in (("mart", ([0, 0, 1.6], [0, 10, 0.195])), ("camp", ([0, 0, 1.05], [0, 10, 0.1]))):
        for c in json.load(open(os.path.join(ROOT, "Art", "Blender", "layout", f"{sc}_cuts.json"), encoding="utf-8"))["cuts"]:
            st = c["start"]
            if st.get("pos") == hub[0] and st.get("target") == hub[1] and not st.get("chest"):
                out.append(c["id"])
    return out


def build():
    flow = {
        "note": "기준 파일. Tools/build_flow.py가 만든다. 직접 고치지 말 것. 순서: 허브 정지(초기 생각) → approach 컷 → 그 끝 화면에서 정지(꼬리 생각) → 꼬리 생각의 clips 중 approach에 없는 컷",
        "tutorial": {"initial": "드디어 캠핑 가는 날이네", "tail": "맞다, 급하게 나오느라 오늘 약을 못 먹었네. 어쩔 수 없지..."},
        "sequences": SEQ,
        "mart": {"hub": "S1-3", "initial": [{"text": t, "approach": APPROACH[t], "return": RETURN.get(t), "tails": ts} for t, ts in MART_INITIAL],
                 "tails": {k: {"text": v[0], "result": v[1], "clips": v[2]} for k, v in MART_TAILS.items()}, "results": MART_RESULTS},
        "camp": {"hub": "C0-2", "initial": [{"text": t, "approach": APPROACH[t], "return": RETURN.get(t), "tails": ts} for t, ts in CAMP_INITIAL],
                 "tails": {k: {"text": v[0], "result": v[1], "clips": v[2]} for k, v in CAMP_TAILS.items()}, "results": CAMP_RESULTS},
        "ending_rule": ENDING_RULE, "endings": ENDINGS,
        "hub_start": hub_start(),
    }
    return flow


def check(flow):
    cut_ids = set()
    for sc in ("mart", "camp"):
        for c in json.load(open(os.path.join(ROOT, "Art", "Blender", "layout", f"{sc}_cuts.json"), encoding="utf-8"))["cuts"]:
            cut_ids.add(c["id"])
    used = set(sum(SEQ.values(), []))
    problems = []
    for sc in ("mart", "camp"):
        tails = flow[sc]["tails"]
        for k, t in tails.items():
            used.update(t["clips"])
            if t["result"] not in flow[sc]["results"]: problems.append(f"{k}: 결과 {t['result']} 없음")
        linked = set()
        for ini in flow[sc]["initial"]:
            used.update(ini["approach"])
            if ini.get("return"): used.add(ini["return"])
            for k in ini["tails"]:
                if k in tails and not [c for c in tails[k]["clips"] if c not in ini["approach"]]: problems.append(f"{k}: 다가가는 컷을 빼면 결과 컷이 없음")
                linked.add(k)
                if k not in tails: problems.append(f"초기 생각 '{ini['text'][:10]}': 꼬리 생각 {k} 없음")
        for k in tails:
            if k not in linked: problems.append(f"{k}: 어느 초기 생각에서도 이어지지 않음")
    for r in MART_RESULTS.values(): used.update(r["cart"])
    for en in ENDINGS.values():
        for key in ("clips", "맥주", "drink"): used.update(en.get(key, []))
    for cid in sorted(used):
        if cid not in cut_ids: problems.append(f"컷 {cid}: 좌표 파일에 없음")
        elif not os.path.exists(os.path.join(ROOT, "Art", "Renders", "conti", f"{cid}_end.png")): problems.append(f"컷 {cid}: 구도 렌더 없음")
    unused = sorted(cut_ids - used)
    return problems, unused, len(used)


if __name__ == "__main__":
    flow = build()
    out = os.path.join(ROOT, "Assets", "_Project", "Data"); os.makedirs(out, exist_ok=True)
    json.dump(flow, open(os.path.join(out, "flow.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    problems, unused, n = check(flow)
    paths = len(MART_TAILS) * len(CAMP_TAILS)
    print(f"마트 초기 {len(MART_INITIAL)} · 꼬리 {len(MART_TAILS)} / 캠핑 초기 {len(CAMP_INITIAL)} · 꼬리 {len(CAMP_TAILS)} / 쓰는 컷 {n} / 가능한 경로 {paths}")
    print("문제:", problems if problems else "없음")
    print("흐름에서 안 쓰는 컷:", unused if unused else "없음")
