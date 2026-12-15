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
# 12/8 밤: 체험 전 설문을 없앰 → 설문 자리(○○)를 화면에 실제로 보이는 물건으로 바꿈 (S1 과자 1+1 안내판 → 12/8 밤 2차 사용자 결정으로 라면 1+1 (팔레트 위 라면 묶음, Tools/blender_sale_ramen.py), S2 블록 상자, S3 고양이 캔맥주 · 보냉백)
MART_TAILS = {
 "m_color": ("와 이거 때깔 좋다", "M1", ["M1-1", "M1-2"]),
 "m_howmuch": ("삼겹살 몇 근, 목살 몇 근?", "M1", ["M1-1", "M1-2"]),
 "m_list": ("잠깐만...사야 할 게 고기랑, 쌈이랑, 음료랑..", "M1", ["M1-1m", "M1-1mr", "M1-1", "M1-2"]),
 "m_plenty": ("저번에 고기 좀 부족했으니까 넉넉히 담자", "M1", ["M1-1", "M1-2", "M1-3", "M1-3b", "M1-3c", "M1-3w"]),   # 12/9: 두 팩을 넣고 두 팩을 더 (네 팩)
 "m_smell": ("아 라면냄새 장난 아니다", "M2", ["M2-1", "M2-1b", "M2-1c", "M2-2"]),
 "m_taste": ("이쪽으로 온 김에 라면 시식이나 하고 가자", "M2", ["M2-1", "M2-1b", "M2-1c", "M2-2"]),
 "m_yum": ("맛있겠다. 이따 고기랑 같이 먹으면 괜찮겠는데?", "M2", ["M2-1", "M2-1b", "M2-1c", "M2-2"]),
 "m_put": ("아 이거 담을까 말까", "M2", ["M2-1", "M2-1b", "M2-1c", "M2-2"]),
 "m_shop": ("코팡이 더 싸려나? 한번 찾아볼까", "M3", ["M3-1s", "M3-2"]),
 "m_katalk": ("언제 카톡이 이렇게 쌓였지", "M3", ["M3-1c", "M3-2"]),
 "m_homework": ("아 맞다 이번 주 과제…", "M3", ["M3-1", "M3-2"]),
 "m_team": ("팀플 단톡 답장해야 하는데", "M3", ["M3-1g", "M3-2"]),
 "m_notice": ("갑자기 웬 공지? 중간 성적은 언제 올라오지?", "M3", ["M3-1n", "M3-2"]),
 "m_mallow": ("마시멜로 구워먹었던 게 좋았지", "M4", ["M4-1", "M4-2"]),
 "m_where": ("아 그때 사진 찍어놓은 거 있었는데 어딨지", "M4", ["M4-1g", "M4-1", "M4-2"]),
 "m_longtime": ("오? 이 사진 진짜 오랜만이다ㅋㅋㅋㅋㅋ", "M4", ["M4-1", "M4-2"]),
 "m_longtime_n": ("어? 몇 년 전 오늘 사진 알림이네", "M4", ["M4-1", "M4-2"]),   # 12/15 사용자 승인: 진동 쪽은 사진을 보기 전이라 알림으로 (컷 · 결과는 m_longtime과 같음)
 "m_pricey": ("어릴 때도 비쌌지만 여전히 비싸네", "M5", ["M5-1", "M5-2"]),
 "m_kids": ("요즘은 무슨 캐릭터가 제일 인기있나?", "M5", ["M5-1", "M5-2k"]),   # 12/9 사용자 메모: 상자를 들지 않고 둘러봄
 "m_catdoll": ("오! 이 인형 아까 봤던 고양이랑 똑같이 생겼네", "M5", ["M5-1", "M5-3"]),
 "m_catdoll_q": ("이런 고양이 인형, 장난감 코너에 있으려나?", "M5", ["M5-1", "M5-3"]),   # 12/15 사용자 승인: 고양이 사진 쪽은 인형을 보기 전이라 묻는 말 (컷 · 결과는 m_catdoll과 같음)
 "m_s2": ("어릴 때 갖고 놀던 블록 아직도 나오네?", "M5", ["M5-1", "M5-2"]),
 "m_bag": ("맥주 사면 고양이 보냉백 주는 거야?", "M6", ["M6-1", "M6-2"]),
 "m_dmart": ("앞으로 d마트 올 일 없는데.. 아 오늘 아니면 못 사는데 어쩌지", "M6", ["M6-1", "M6-2"]),
 "m_cute": ("아 귀엽다.. 맥주 살 겸 이걸로 하나 살까", "M6", ["M6-1", "M6-2"]),
 # 12/15 사용자 승인: 고양이 사진 쪽 꼬리는 멈춘 화면(폰 속 고양이 사진)에서 떠오르는 생각만 (Docs/TAIL_REVIEW_1215.md)
 "m_catbeer_q": ("아까 고양이 그려진 캔맥주 있던데!", "M6", ["M6-1", "M6-2"]),   # 캔맥주 쪽 (결과는 m_cute와 같음)
 "m_catcamp": ("저번 캠핑 때도 고양이 왔었는데", "M4", ["M4-1", "M4-2"]),   # 캠핑 사진 쪽 (폰을 이미 들고 있어 m_longtime과 같은 컷)
 "m_catsend": ("이 사진 애들한테도 보내 줘야지", "M3", ["M3-1c", "M3-2"]),   # 카톡 쪽 (m_katalk과 같은 컷)
}
# 꼬리 생각에 따라 계산대 카트가 달라지는 경우 (없으면 결과의 cart를 쓴다)
TAIL_CART = {"m_plenty": ["K2-1k", "K2k-1"]}   # 12/9: 넉넉히 = 고기 네 팩 (M1-3 · M1-3b · M1-3c), 계산대 카트에도 네 팩
MART_INITIAL = [
 ("일단 고기 담으러 가볼까", ["m_color", "m_howmuch", "m_list", "m_plenty", "m_smell", "m_taste"]),
 ("아까 사려던 게 뭐였더라 (폰 메모)", ["m_howmuch", "m_list", "m_katalk", "m_homework", "m_notice"]),
 ("저기 라면 1+1 행사하네?", ["m_smell", "m_taste", "m_put", "m_shop"]),
 ("저기는 라면 시식행사 중인가?", ["m_smell", "m_taste", "m_yum", "m_put"]),
 ("(진동) 뭐지 연락왔나", ["m_katalk", "m_homework", "m_team", "m_notice", "m_longtime_n"]),
 # 12/15 사용자 메모(MA-6 "분기가 이상해… 다른 생각들이 모두 사진을 보고 나서 드는 꼬리 생각"): 처음 생각 = 사진을 다시 보려는 마음 (예전 "아까 주차장에서 본 고양이 사진..."),
 # 고르면 폰으로 고양이 사진을 보는 영상(MA-6)이 먼저 나오고, 사진이 뜬 뒤에 꼬리 생각을 고름 (APPROACH_FIRST)
 ("아까 그 고양이 사진 다시 볼까?", ["m_catdoll_q", "m_catbeer_q", "m_catcamp", "m_catsend"]),   # 12/15 사용자 승인: 사진에서 떠오르는 넷만 (m_where · m_longtime · m_katalk · m_notice 뺌)
 ("오 레고 코너다", ["m_pricey", "m_kids", "m_catdoll", "m_s2"]),   # 12/15 사용자 승인: 사진 어디 있지(m_where) 뺌
 ("지난번 캠핑 진짜 재밌었는데", ["m_mallow", "m_where", "m_plenty"]),   # 12/15 사용자 승인: 이 사진 오랜만이다(m_longtime) 뺌
 ("어? 고양이 캔맥주다!", ["m_bag", "m_dmart", "m_cute", "m_kids"]),
]
CAMP_TAILS = {
 "c_warm": ("저 불에 고기 구우면 바로 익겠는데", "C1", ["C1-1"]),
 "c_wood": ("장작 저거 직접 패신 건가…? 나도 도끼질 한번 해 보고 싶다", "C1", ["C1b-1"]),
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
 "c_insta": ("맞다, 전에 나중에 보려고 저장해 놓은 거 있었는데", "C5", ["C5-1i"]),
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
 "일단 고기 담으러 가볼까": ["MA-1"], "아까 사려던 게 뭐였더라 (폰 메모)": ["MA-2"], "저기 라면 1+1 행사하네?": ["MA-3"],
 "저기는 라면 시식행사 중인가?": ["M2-1"], "(진동) 뭐지 연락왔나": ["MA-5"], "아까 그 고양이 사진 다시 볼까?": ["MA-6"],
 "오 레고 코너다": ["M5-1"], "지난번 캠핑 진짜 재밌었는데": ["MA-8"], "어? 고양이 캔맥주다!": ["M6-1"],
 "날씨가 좋아서 그런가 다른 가족들도 많이 왔네": ["C1c-1"], "타닥타닥 불 소리 좋다": ["C1-1"], "연기 엄청 나오네.. (하늘로 시선 이동)": ["C4-1"],
 "아 오늘 웹툰 못 봤는데. 오늘 무슨 요일이더라?": ["CA-4"], "노래 좀 틀까?": ["CA-5", "CA-5r"], "테이블 세팅해놓으니까 캠핑 기분 나네": ["CA-6", "CA-6r"], "후... 하루하루 쉽지 않네": ["CA-7", "CA-7r"],
}
# 다가가는 컷이 폰을 든 자세로 끝나면, 결과가 허브 화면에서 시작할 때만 이 컷을 먼저 재생한다
RETURN = {"아까 사려던 게 뭐였더라 (폰 메모)": "MA-2r", "(진동) 뭐지 연락왔나": "MA-5r", "아까 그 고양이 사진 다시 볼까?": "MA-6r",
          "아 오늘 웹툰 못 봤는데. 오늘 무슨 요일이더라?": "CA-4r",
          # 12/9 캠핑 이음새: 옆(가족) · 위(하늘)를 본 채 끝나 허브 정면에서 시작하는 결과 컷과 끊기던 것. 가족 근접 · 하늘 근접처럼 계속 보는 결과에는 안 붙음
          "날씨가 좋아서 그런가 다른 가족들도 많이 왔네": "C1c-1r", "연기 엄청 나오네.. (하늘로 시선 이동)": "C4-1r"}
# 다가가는 컷으로도 쓰이는 결과 컷은 뒤에 이어질 컷을 붙인다 (다가가는 컷에서 이미 본 컷은 결과에서 건너뜀)
CAMP_TAILS["c_family"] = (CAMP_TAILS["c_family"][0], "C1", ["C1c-1", "C1c-2"])
CAMP_TAILS["c_warm"] = (CAMP_TAILS["c_warm"][0], "C1", ["C1-1", "C3-1"])
for _k in ("c_tomorrow", "c_star", "c_space"):
    CAMP_TAILS[_k] = (CAMP_TAILS[_k][0], "C4", ["C4-1", "C4-2"])

# 12/8 오후: 계산대 카트 정지 그림 앞에는 카트 안을 내려다보는 영상(K2-1, 내용별 K2-1a · k · m · n)을 먼저 둔다 (K1-1에서 정지 그림으로 확 바뀌지 않게)
# 12/4: 카트에는 화면에서 집은 것만 있다. meat = 내가 직접 고기를 샀는가 (M1만). 나머지는 계산대에서 친구가 가져옴(K2h-1).
# drink = 음료를 집었는가 (M6의 냉장고에서만). 엔딩 규칙(유형)은 그대로
MART_RESULTS = {  # 유형: 빠뜨림 = 추가 물건 없음 / 더함 = 추가 물건 있음. cart = 계산대 카트 컷
 "M1": {"name": "고기 비교에 빠짐", "type": "빠뜨림", "meat": True, "drink": False, "extra": None, "cart": ["K2-1a", "K2a-1"]},
 "M2": {"name": "시식 · 라면", "type": "더함", "meat": False, "drink": False, "extra": "라면", "cart": ["K2h-1m", "K2f-1m", "K2b-1"]},
 "M3": {"name": "폰에 빠짐", "type": "빠뜨림", "meat": False, "drink": False, "extra": None, "cart": ["K2-1", "K2h-1", "K2f-1"]},
 "M4": {"name": "갤러리 추억", "type": "빠뜨림", "meat": False, "drink": False, "extra": None, "cart": ["K2-1", "K2h-1", "K2f-1"]},
 "M5": {"name": "장난감 코너", "type": "빠뜨림", "meat": False, "drink": False, "extra": None, "cart": ["K2-1", "K2h-1", "K2f-1"]},
 "M6": {"name": "콜라보 맥주", "type": "더함", "meat": False, "drink": True, "extra": "맥주", "cart": ["K2-1n", "K2h-1n", "K2f-1n", "K2d-1"]},
}
# 12/8 밤 2차 (사용자 결정, 메모 K2-1 "친구가 고기 없는 걸"): 카트를 내려다보던 친구가 "어? 고기 어딨어?"(K2-1 대사) →
# 같은 자리에서 이어서 친구가 "기다려 봐, 내가 가져올게" 하고 정육 코너로 뛰어감, 고개로 따라감(K2h-1, 뛰는 발소리는 Unity) →
# 친구 손이 고기 팩을 카트에 넣음(K2f-1, 영상) → 결과 카트 정지 그림. 카트 내용별로 m(M2 라면) · n(M6 음료 · 맥주).
# 가운데의 정지 그림(K2m-1 · K2n-1)은 뺌: 내려다보는 영상에서 그대로 이어지게 (렌즈가 24 → 50으로 확 바뀌지 않게).
# 12/14 (사용자 승인): K2e-1(친구가 한 걸음 뒤에서 폰을 봄, 이음새 튐)을 빼고 K2f-1 끝에서 바로 매장 밖으로.
# (예전) M3~M5의 끝 그림은 K2e-1(고기 한 팩): K2a-1은 M1의 두 팩이 됨 (K0a-1이 두 팩을 넣음)
# 12/14 (사용자): 카트를 보다 고개를 드는 K3-1 · a · k · m · n을 흐름에서 뺌 — 계산대에 도착해 카트를 본 뒤 바로 암전 → 매장 밖(K3-1b). 대사 · 생각이 걸려 있지 않았음. 되돌리려면 cart 목록 끝에 다시 넣음
# 12/8 밤 2차: 카트를 보다 고개를 드는 K3-1은 카트 속이 결과마다 달라 to_camp에서 빼고 카트 목록 끝에 둠 (a = M1 두 팩, m = M2, n = M6)
# 그림 번호를 지키려고 남기는 옛 순서 (12/4 전의 계산대 카트 순서). 흐름에서 빠진 K2g · K2i · K2j도 번호는 유지
KEEP_NUMBERS = ["K2a-1", "K2b-1", "K2g-1", "K2h-1", "K2i-1", "K2j-1", "K2-1", "K2f-1", "K2d-1"]
# 초기 생각 × 꼬리 생각에 따라 결과 컷을 통째로 바꾸는 경우 (다가간 자리에서 결과 자리로 순간이동하지 않게, 12/4)
# 없으면 예전 규칙: 꼬리 생각의 clips 중 approach에 없는 컷 (+ 필요하면 return 컷)
_SALE, _CAMPING, _LEGO, _S3, _MEMO = "저기 라면 1+1 행사하네?", "지난번 캠핑 진짜 재밌었는데", "오 레고 코너다", "어? 고양이 캔맥주다!", "아까 사려던 게 뭐였더라 (폰 메모)"
ROUTES = {
 _MEMO: {"m_howmuch": ["MA-2r", "MA-1", "M1-1", "M1-2"], "m_list": ["MA-2r", "MA-1", "M1-1", "M1-2"]},   # 폰을 넣고 쇼케이스까지 걸어감 (방금 메모를 봤으므로 M1-1m은 뺌)
 # 12/8: 라면 시식대는 다가간 자리에서 출발하고, 카트를 둔 그 자리로 돌아와 라면을 넣음 (허브로 순간이동하지 않게)
 "일단 고기 담으러 가볼까": {"m_smell": ["M2-1m", "M2-1b", "M2-1c", "M2-2m"], "m_taste": ["M2-1m", "M2-1b", "M2-1c", "M2-2m"]},
 _SALE: {"m_shop": ["M3-0sp", "M3-1sp", "M3-2p"],                                                                 # 안내판 앞에서 폰 → 그 자리에서 고개를 듦
         "m_smell": ["M2-1s", "M2-1b", "M2-1c", "M2-2s"], "m_taste": ["M2-1s", "M2-1b", "M2-1c", "M2-2s"], "m_put": ["M2-3s", "M2-4s"]},   # 12/9: 담을까 말까 = 시식 없이 팔레트에서 집어 망설이다 넣음
 _CAMPING: {"m_mallow": ["M4-0p", "M4-1p", "M4-2p"], "m_where": ["M4-0gp", "M4-1gp", "M4-1p", "M4-2p"],   # 12/15 m_longtime 뺌 · 12/9: 폰을 드는 컷(M4-0*)을 앞에, 폰 그림은 렌즈 24
            "m_plenty": ["MA-8w", "M1-1", "M1-2", "M1-3", "M1-3b", "M1-3c", "M1-3w"]},                                             # 캠핑 매대 → 쇼케이스까지 걸어감
 _LEGO: {},   # 12/15 m_where 뺌 (예전: M4-0gt, M4-1gt, M4-1t, M4-2t)                                                     # 12/8: 장난감 섬 앞에서 폰을 봄 (배경이 그 자리)
 _S3: {"m_kids": ["M6-1w", "M5-2k"]},   # 12/15부터 캔맥주는 m_cute(PICK)로 가서 이 길은 안 씀                                                                    # 안내판 앞 → 장난감 섬까지 걸어감
}
# 12/15 (사용자 메모 MA-6): 처음 생각을 고르면 다가가는 컷을 먼저 틀고 그 끝 화면(폰 속 고양이 사진)이 뜬 뒤에 꼬리 생각을 띄우는 처음 생각.
# Unity: OriginalMediaArtFlow.MarketTailGate가 위 화면(UpperProjectionParticles.CompanionTailGate)의 꼬리 띄우기를 그때까지 미룸. 꼬리를 고른 뒤엔 그 컷을 다시 틀지 않음
APPROACH_FIRST = {"아까 그 고양이 사진 다시 볼까?"}
# 12/15 (사용자 결정): 위 화면이 고른 꼬리를 알려 주지 않는 초기 생각(캔맥주)에서 아래가 고를 꼬리. 예전엔 코드에 m_kids(장난감)
PICK = {_S3: "m_cute"}
# 12/15 사용자 메모(MA-2 "여기서 메모를 확인하는데 뒤에서 또 메모를 확인해"): 전시 흐름(OriginalMediaArtFlow)은 routes를 안 쓰고
# 꼬리 clips - approach를 재생 → 폰 메모 초기 생각에선 m_list의 메모 장면(M1-1m 폰 메모 · M1-1mr 폰 내림)도 뺌
SKIP = {_MEMO: ["M1-1m", "M1-1mr"]}
# 꼬리 생각에 따라 탄 고기 장면이 달라지는 경우: 조리대에 가 있는 채로 고기가 탐
# 12/14: 예전 그림의 탄 고기 근접(T-2)은 뺌. T-1 끝에서 이미 탄 고기가 가깝게 보임 (사용자: 이야기가 안 이어짐)
TAIL_BURNT = {"c_minsu": ["T-1b", "T-3"], "c_speaker": ["T-1c", "T-3"]}
# 12/14: 탄 고기로 넘어가는 계기. 꼬리 장면 끝 화면에서 멈춘 채 친구 외침 자막 → 눈 깜빡임 → 그릴로 (사용자 승인)
# 키 = "컷" 또는 "앞 컷>컷". hold = 멈춘 화면에서 기다리는 초 (자막은 그동안), blink = 그다음 눈을 감았다 새 컷에서 뜸
# 12/15 (사용자 승인): 위 화면이 정해진 꼬리(Tools/review_rec.py MART_TAIL · CAMP_TAIL[FILM_TAIL]) 말고 아무 꼬리나 고르게 되면 처음 나오는 이음새.
# 점검하지 못한 이음새라 기본은 눈 깜빡임. 초기 생각 × 꼬리 생각 전부의 (approach + 꼬리 clips - approach - skip, return 포함 · 계산대 · 탄 고기 앞까지)에서
# 정해진 경로 이음새와 이미 cue가 있는 것을 뺀 것: 마트 29 · 캠핑 20 (계산: 12/15 이 파일 빌드 기준)
TAIL_ONLY_SEAMS = [
    "M1-1m>M1-1mr", "M1-1mr>M1-1", "M3-1>M3-2", "M3-1c>M3-2", "M3-1n>M3-2", "M3-1s>M3-2", "M5-1>M4-1g", "M5-1>M5-2k",
    "M5-1>M5-3", "M5-2k>K0k-1k", "M5-3>K0l-1", "MA-1>M1-1m", "MA-1>M2-1", "MA-2>M3-1", "MA-2>M3-1c", "MA-2>M3-1n",
    "MA-3>M2-1", "MA-3>M3-1s", "MA-5>M3-1", "MA-5>M3-1c", "MA-5>M3-1n", "MA-5>M4-1", "MA-6>M3-1c", "MA-6>M3-1n",
    "MA-6>M4-1", "MA-6>MA-6r", "MA-6r>M5-1", "MA-6r>M6-1", "MA-8>M1-1", "MA-8>M4-1g",   # 12/15 MA-6r>M6-1: 고양이 사진 → 캔맥주 꼬리(m_catbeer_q)
    "C1-1>C3-1", "C1c-1>C1c-1r", "C1c-1>C5-1s", "C1c-1r>C1-1", "C1c-1r>C2b-1", "C4-1>C4-1r", "C4-1r>C2-1", "CA-4>C5-1i",
    "CA-4>C5-1m", "CA-4>CA-4r", "CA-4r>C2-1", "CA-4r>C4-1", "CA-5r>C5-1i", "CA-5r>C5-1s", "CA-6r>C5-1m", "CA-6r>C6a-1",
    "CA-6r>C6b-1", "CA-6r>C6c-1", "CA-7r>C4-1", "CA-7r>C6a-1",
]
ANY_TAIL_BLINK = {k: {"hold": 0, "blink": True} for k in TAIL_ONLY_SEAMS}
CUE_BEFORE = {
    "D-0>O-3": {"hold": 0, "blink": True}, "D-0r": {"hold": 0, "blink": True},   # 12/14 일기장 들어가고 나오기
    "K0f-1>K1-1f": {"hold": 0, "blink": True}, "K0h-1>K1-1f": {"hold": 0, "blink": True},   # 12/14: 폰이 갑자기 올라와 있는 이음새
    "M2-1s>M2-1b": {"hold": 0, "blink": True},   # 12/14 (사용자 승인): M2-1s 끝 2초(은색 냄비 근접)를 잘랐음
    "T-3": {"hold": 1.7, "who": "친구", "text": "야, 고기 타!", "blink": True},   # 12/15: T-1을 빼서 외침이 T-3 앞으로 (T-1b · T-1c 경로는 아래 "T-1b>T-3"이 먼저 걸림)
    "T-1b": {"hold": 1.7, "who": "친구", "text": "야, 고기 타!", "blink": True},
    "T-1c": {"hold": 1.7, "who": "친구", "text": "야, 고기 타!", "blink": True},
    "T-1>T-3": {"hold": 0, "blink": True},      # 12/15 집게가 그릴 위(T-1 끝) → 없음(T-3, 사용자: 거슬림)
    "E6-2>E6-3": {"hold": 0, "blink": True},    # 12/15 새 E6-3(기둥 없음): E6-2 끝 의자 뒤 초록 옷 사람(기둥)이 사라지는 자리
    "E6-2d>E6-3d": {"hold": 0, "blink": True},
    "M5-1>M5-2": {"hold": 0, "blink": True},    # 12/15 새 M5-1 끝(m2v)이 M5-2 시작과 다름
    "T-1b>T-3": {"hold": 0, "blink": True},     # 돌아보니 멀리 연기 → 그릴 앞 (자리가 바뀜)
    "T-1c>T-3": {"hold": 0, "blink": True},
    # 12/14 사용자 승인(마트 점검): 장난감 섬 → 통로 걷기(K0k-3 = K0j-1 뒷부분)는 자리가 바뀜, 라면 경로는 계산대 걷기 → 친구가 뛰어가는 컷
    "K0k-3": {"hold": 0, "blink": True},
    "K1-1m>K2h-1m": {"hold": 0, "blink": True},
    # 12/14 전시 흐름 점검(OriginalMediaArtFlow 그대로 261경로): 덮개 없이 자리가 튀는 이음새 → 눈 깜빡임 (영상은 그대로)
    "O-4>S0-1": {"hold": 0, "blink": True},       # 주차장 차 안 → 마트 안
    "MA-3>M6-1": {"hold": 0, "blink": True},      # 1+1 매대 앞 → 허브에서 맥주 쪽 (위 화면 이야기: 1+1 → 고양이 보냉백)
    "M6-1>M5-1": {"hold": 0, "blink": True},      # 맥주 냉장고 앞 → 허브에서 장난감 섬 (캔맥주 → 캐릭터 → 장난감)
    "MA-8>M4-1": {"hold": 0, "blink": True},      # 선반 앞 → 통로에서 폰 사진첩 (지난 캠핑 → 마시멜로 사진)
    "K0k-3>K1-1": {"hold": 0, "blink": True},     # 장난감 경로 통화하며 걷기 → 계산대 걷기 (통로 자리가 뒤로 감)
    "CA-4r>C3-1": {"hold": 0, "blink": True}, "CA-5r>C3-1": {"hold": 0, "blink": True}, "C1c-1>C3-1": {"hold": 0, "blink": True},   # 허브 → 왼쪽 가족 쪽 (구도가 다름)
    "CA-5r>C5-1m": {"hold": 0, "blink": True}, "CA-7r>C5-1m": {"hold": 0, "blink": True}, "CA-6r>C5-1s": {"hold": 0, "blink": True},   # 허브 → 폰을 든 채 시작
    "CA-4>C3-1": {"hold": 0, "blink": True}, "CA-6r>C3-1": {"hold": 0, "blink": True},   # 폰 든 채 / 허브 → 왼쪽 가족 쪽
    "MA-2>M1-1m": {"hold": 0, "blink": True},     # 통로에서 폰 메모 → 정육 코너 앞
    "E5-2>E5-2c": {"hold": 0, "blink": True},     # 라면 봉지를 든 손 → 그릴 위 냄비 (시간이 지남)
    **{f"C1-1>{c}": {"hold": 0, "blink": True} for c in ("C1b-1", "C2-1", "CA-4", "CA-5", "CA-6", "CA-7", "C1c-1", "C4-1")},   # 불 쪽으로 돈 채 끝남 → 허브 시작 (돌아오는 컷 없음)
    # 12/15 사용자 메모(Art/Review/memos/memos.md): "이음새 · 눈깜빡임" 넣자고 한 곳 (앞 컷 = 메모의 경로(최근) 바로 앞)
    **{k: {"hold": 0, "blink": True} for k in (
        "O-3>O-4", "S0-2>S1-1", "S1-1>S1-3", "M3-2>K0f-1", "K1-1f>K2-1", "K2h-1>K2f-1", "K3-1b>K3-1c", "K3-1c>K3-2",
        "K3-3>K4-1", "K4-2>C0-1", "MA-1>M1-1", "M1-2>M1-3", "M1-3b>M1-3c", "K1-1k>K2-1k", "K0a-1>K1-1a", "K1-1a>K2-1a",
        "K2-1a>K2a-1", "K2a-1>K3-1b", "M5-2>K0k-1", "K1-1>K2-1", "M6-1>M6-2", "K0m-2>K1-1n", "MA-2>M1-1")},
    "K3-2s>K3-3": {"hold": 0, "blink": True, "shut": 1.4},
    "S0-1>S0-2": {"hold": 2.8},   # 12/15 (사용자 승인): 처음 폰 메모가 다 올라온 게 1.6초뿐 → 끝 화면(폰 메모 그대로)에서 2.8초 더 읽고 넘어감   # 12/15 메모: 잠들었다 깸 → 천천히 감고 1.4초 더 감은 채, 천천히 뜸 (LowerScreenCutFx shut)
    **ANY_TAIL_BLINK,   # 12/15: 위 화면이 아무 꼬리나 고를 때만 나오는 이음새 (아래 표)
    **{f"T-3>{e}": {"hold": 0, "blink": True, "shut": 1.2} for e in ("E1-1", "E2-1", "E2-1b", "E3-1", "E3-1b", "E4-0", "E5-1", "E5-1b", "E6-1")},   # 탄 고기 → 시간이 지나 엔딩 (12/15 엔딩 점검 승인: shut 1.2초 더 감음 → 새 고기를 다시 굽는 시간)
}
# 12/15 사용자 메모(S0-2 2.0초 "이런 이음새가 작은거는 짧고 빠르게 깜빡이자 너무 길어", S1-3 5.7초 "여기도 너무 길어 이음새"):
# 그림이 조금만 튀는 이음새(같은 자리 · 카메라가 조금 움직임)는 짧은 깜빡임 (LowerScreenCutFx quick: 새 영상이 준비된 뒤 빨리 감고 · 바꾸고 · 빨리 뜸, 약 0.35초).
# 판단: 앞 컷 끝 프레임과 뒤 컷 첫 프레임을 60×34로 줄여 흐린 PSNR 19.5 이상 (12/15 재생 영상 기준, 시트로 눈으로도 확인).
# 긴 깜빡임은 그대로: 자리 · 시간이 바뀌는 곳(일기장, 차 안 → 마트, 잠듦, 탄 고기 → 엔딩, 라면 → 냄비, 정육 → 시식대 등 PSNR 17 미만) + 아래 둘
#  M6-1>M6-2 (PSNR 24.5지만 사용자 메모 "공간이 갑자기 생김"), T-1>T-3 (고기가 타는 시간이 지남)
QUICK_BLINK = [
    "S0-2>S1-1", "S1-1>S1-3", "MA-1>M1-1", "MA-1>M1-1m", "M1-1m>M1-1mr", "M1-1mr>M1-1", "M1-2>M1-3", "M1-3b>M1-3c",
    "M3-1>M3-2", "M3-1c>M3-2", "M3-1n>M3-2", "M3-1s>M3-2", "M3-2>K0f-1", "M5-1>M5-2", "M5-1>M5-3", "M5-2>K0k-1",
    "M5-2k>K0k-1k", "M5-3>K0l-1", "MA-2>M3-1", "MA-2>M3-1c", "MA-2>M3-1n", "MA-5>M3-1", "MA-5>M3-1c", "MA-5>M3-1n",
    "MA-5>M4-1", "MA-6>M3-1c", "MA-6>M3-1n", "MA-6>M4-1", "MA-6>MA-6r", "MA-6r>M5-1", "MA-6r>M6-1",
    "K0a-1>K1-1a", "K1-1>K2-1", "K1-1f>K2-1", "K1-1a>K2-1a", "K1-1k>K2-1k", "K2-1a>K2a-1", "K2h-1>K2f-1", "K3-1b>K3-1c", "K4-2>C0-1",
    "C1-1>C3-1", "C1c-1>C1c-1r", "C1c-1r>C1-1", "C1c-1r>C2b-1", "C4-1>C4-1r", "C4-1r>C2-1", "CA-4>CA-4r", "CA-4>C5-1i", "CA-4>C5-1m",
    "CA-4r>C2-1", "CA-4r>C4-1", "CA-6r>C6a-1", "CA-6r>C6b-1", "CA-6r>C6c-1", "CA-7r>C4-1", "CA-7r>C6a-1",
    "E6-2>E6-3", "E6-2d>E6-3d",
]
for _k in QUICK_BLINK:
    assert _k in CUE_BEFORE and CUE_BEFORE[_k].get("blink") and not CUE_BEFORE[_k].get("text"), _k
    CUE_BEFORE[_k] = dict(CUE_BEFORE[_k], quick=True)
# 12/15 (사용자 승인): 컷 안에서 잘라 붙인 자리(영상 초)에 눈 깜빡임. 다 감긴 순간 = 이 초 (LowerScreenCutFx mid_blink)
# K0a-1: 휘는 카트 돌리기(turnfix 193~233프레임)를 빼고 이어 붙임 → 이음 193프레임 = 8.04초. 폰 자리 표 · CALL_AT도 41프레임 당김
MID_BLINK = {"K0a-1": [round(193 / 24, 3)]}   # K3-1c: 12/15 2차 — m2v 끝 → 원래 영상 이음은 깜빡임 대신 문 쪽으로 고개 돌리는 중 크로스페이드 (PACE)
# 12/15 속도 손질 (Docs/PACING_1215.md): 빈 걷기 · 머무름을 재생 영상에서 빼고 이음 자리에 눈 깜빡임 (재생 출처 Art/Video/A_1211/pace1215, 예전 재생 영상 Art/Video/play/_prev)
# 키 = 컷: (예전 프레임 수, 뺀 구간 [(시작, 끝)] 예전 프레임). 대사 · 흐르는 생각의 at(컷 길이 비율)를 같은 초에 남게 다시 계산
# 12/15 2차(사용자: 깜빡임이 너무 많음): 깜빡임 대신 움직이는 중(폰 내림 · 고개 · 카트 돌림 · 차에서 내림)에 잘라 3프레임 크로스페이드로 이음.
# K0m-2는 통화 끝(5.8초) 뒤 걷기를 버림 → 다음 컷 앞 깜빡임 그대로
PACE = {"MA-8w": (240, [(62, 144)]), "M6-1": (300, [(48, 144)]), "M5-1": (336, [(72, 192)]), "M2-2": (408, [(216, 288)]),
        "M2-2m": (384, [(204, 252)]), "M2-2s": (456, [(216, 288)]), "K2h-1": (324, [(228, 282)]), "K2h-1m": (324, [(228, 282)]),
        "K2h-1n": (324, [(228, 282)]), "K3-1c": (324, [(0, 48), (156, 228)]), "K3-3": (409, [(144, 228)]),
        # 계산대 앞 걷기: 폰을 내리는 중에 잘라 계산대 가까이로 (K1-1f는 멈춘 3.8초 뒤 폰을 내리는 중)
        "K1-1": (253, [(12, 120)]), "K1-1a": (252, [(12, 120)]), "K1-1m": (252, [(12, 120)]), "K1-1n": (252, [(12, 120)]), "K1-1k": (252, [(12, 120)]),
        "K1-1f": (344, [(103, 211)]), "K0m-2": (432, [(140, 432)])}
MOTION_CUT = set(PACE)
# 흐르는 생각: 결과 컷 도중 위 화면에 잠깐 맺혔다 흩어짐 (고르지 않음). at = 컷 길이에서의 위치(0~1), sec = 떠 있는 시간
# 문구 출처: Tools/build_thought_review.py의 FLOWING (Figma 메모 "맛있네→ 흐생"). M4-2 계열은 12/4에 같은 문구로 추가
FLOWING = {
 "M2-1c": {"at": 0.45, "sec": 2.2, "text": "맛있네"},
 "M3-1s": {"at": 0.4, "sec": 2.6, "text": "코팡이 더 싸네, / 담아 놔야지"}, "M3-1sp": {"at": 0.4, "sec": 2.6, "text": "코팡이 더 싸네, / 담아 놔야지"},
 "M5-3": {"at": 0.5, "sec": 2.4, "text": "진짜 똑같이 / 생겼네…"},   # 12/14 (사용자 승인): 꼬리 생각에서 이미 인형을 봐서 "파려나?"는 순서가 거꾸로   # 12/9 사용자 메모: 인형 앞에서 머뭇거릴 때
 "M5-2k": [{"at": 0.42, "sec": 2.2, "text": "종류 / 다양하네"}, {"at": 0.7, "sec": 2.2, "text": "저건 전에도 / 있던 건데"}],   # 12/9 사용자 메모 (m_kids 둘러보기)
}
for _c in ("M3-2", "M3-2p", "M4-2", "M4-2p", "M4-2t"):
    FLOWING[_c] = {"at": 0.6, "sec": 2.4, "text": "어? 벌써 / 시간이…"}
# 12/5: 시작. 고르는 연습 생각을 없애고, 차 안 컷에 생각 여러 개가 차례로 뜬다 (한 컷에 여러 개면 목록)
# 12/9 사용자 (메모 M1-1m "이 생각은 왜 고기만 담는 행동으로"): 목록을 떠올린 뒤 고기부터 담으러 가서 고기 고르기에 빠짐 → 음료를 빼먹음 (일기 M1)
FLOWING["M1-1mr"] = {"at": 0.35, "sec": 2.0, "text": "일단 고기부터…"}
FLOWING["O-2"] = [{"at": 0.2, "sec": 2.2, "text": "오늘 재밌겠다"}, {"at": 0.65, "sec": 2.0, "text": "다들 벌써 / 와 있으려나"}]
FLOWING["O-3"] = [{"at": 0.12, "sec": 3.2, "text": "맞다, 급하게 나오느라 / 오늘 약을 못 먹었네"}, {"at": 0.62, "sec": 2.2, "text": "어쩔 수 없지..."}]
# 12/7: 엔딩의 흐르는 생각. E1은 엔딩 이름 그대로, E3는 말하는 화제가 계속 바뀌는 것 (주인공 목소리는 없으므로 화제를 위 화면에). 문구는 초안
FLOWING["E1-2"] = {"at": 0.55, "sec": 2.6, "text": "뭐였더라?"}
FLOWING["E3-1"] = [{"at": 0.12, "sec": 2.0, "text": "이 라면 / 신상이래"}, {"at": 0.58, "sec": 2.0, "text": "아 맞다, / 그 영화 봤어?"}]
FLOWING["E3-1b"] = [{"at": 0.12, "sec": 2.0, "text": "이 맥주 / 콜라보래"}, {"at": 0.58, "sec": 2.0, "text": "아 맞다, / 그 영화 봤어?"}]
FLOWING["E3-2"] = [{"at": 0.1, "sec": 2.0, "text": "근데 내일 아침은 / 뭐 먹지?"}, {"at": 0.55, "sec": 2.0, "text": "아 그리고 / 저번에 말이야"}]
FLOWING["E3-2b"] = FLOWING["E3-2"]   # 맥주 경로의 둘째 컷 (12/7)
# 12/7: 대사 (자막). 컷 도중 아래 화면 아래쪽에 잠깐 뜬다 (12/3 결정 "대사는 그림에 넣지 않고 Unity에서 소리와 자막으로").
# at = 컷 길이에서의 위치(0~1), sec = 떠 있는 시간, who = 말하는 사람. 한 컷에 여러 개면 차례로. 빈칸(＿)은 들리지 않는 단어 (E1). 문구는 초안
# 엔딩의 이야기가 그림만으로는 안 읽히던 것을 메움: E1 잊은 부탁 / E3 떠드는 나에게 건성으로 대답하는 친구 / E5 말리는 친구
LINES = {
 "T-3": [{"at": 0.3, "sec": 3.0, "who": "친구", "text": "버리고 다른 줄 굽자. / 키친타월 좀 갖다줘"}],
 # 12/8 밤 2차: 계산대에서 고기가 없는 것을 친구가 알아챔 → 가지러 뛰어감 (M2~M6)
 "K2-1": [{"at": 0.55, "sec": 2.2, "who": "친구", "text": "어? 고기 어딨어?"}],
 "K2-1n": [{"at": 0.55, "sec": 2.2, "who": "친구", "text": "어? 고기 어딨어?"}],
 "K2h-1": [{"at": 0.34, "sec": 2.4, "who": "친구", "text": "기다려 봐, / 내가 가져올게"}],
 "K2h-1m": [{"at": 0.05, "sec": 2.2, "who": "친구", "text": "어? 고기 어딨어?"}, {"at": 0.34, "sec": 2.4, "who": "친구", "text": "기다려 봐, / 내가 가져올게"}],   # 12/14 사용자 승인: 라면 봉지가 갑자기 생기던 K2-1m을 빼고 대사를 옮김
 "K2h-1n": [{"at": 0.34, "sec": 2.4, "who": "친구", "text": "기다려 봐, / 내가 가져올게"}],
 "E1-1": [{"at": 0.35, "sec": 2.6, "who": "친구", "text": "아까 부탁한 건?"}],
 "E1-2": [{"at": 0.08, "sec": 3.2, "who": "친구 (아까)", "text": "＿＿＿＿ 좀 갖다줘"}],
 "E3-1": [{"at": 0.75, "sec": 2.2, "who": "친구", "text": "응, 응…"}],
 "E3-1b": [{"at": 0.75, "sec": 2.2, "who": "친구", "text": "응, 응…"}],
 "E3-2": [{"at": 0.3, "sec": 2.4, "who": "친구", "text": "방금 영화 얘기 아니었어?"}, {"at": 0.78, "sec": 2.4, "who": "친구", "text": "야, 숨 좀 쉬어"}],
 "E3-2b": [{"at": 0.3, "sec": 2.4, "who": "친구", "text": "방금 영화 얘기 아니었어?"}, {"at": 0.78, "sec": 2.4, "who": "친구", "text": "야, 숨 좀 쉬어"}],
 # 12/7 엔딩마다 가까이 앉은 친구가 말을 건다 (시나리오의 대사). E2 · E4 · E6
 "E2-2": [{"at": 0.55, "sec": 2.4, "who": "친구", "text": "왜 이렇게 두리번거려?"}],
 "E2-2b": [{"at": 0.55, "sec": 2.4, "who": "친구", "text": "왜 이렇게 두리번거려?"}],
 "E4-3": [{"at": 0.2, "sec": 2.6, "who": "친구", "text": "왜 이렇게 바빠?"}],
 "E6-1": [{"at": 0.1, "sec": 2.2, "who": "친구", "text": "접시 좀 갖다줘"}],
 "E6-2": [{"at": 0.45, "sec": 2.4, "who": "친구", "text": "접시는?"}],
 "E5-2": [{"at": 0.3, "sec": 2.4, "who": "친구", "text": "야, 고기 굽다 말고 뭐 해"}],
 "E5-2c": [{"at": 0.2, "sec": 2.6, "who": "친구", "text": "그만해, 고기부터 굽자니까"}],
 "E5-2b": [{"at": 0.12, "sec": 2.2, "who": "친구", "text": "야, 고기 굽다 말고 뭐 해"}, {"at": 0.6, "sec": 2.4, "who": "친구", "text": "그만해, 고기부터 굽자니까"}],
 # 12/10: 12/3에 정한 도착 대사가 데이터에 빠져 있었음 (계산 → 주차장 → 캠핑장 도착)
 "K3-1b": [{"at": 0.35, "sec": 2.2, "who": "친구", "text": "얼른 타, 늦었어"}],
 "K4-1": [{"at": 0.45, "sec": 2.6, "who": "친구들", "text": "왜 이렇게 늦었어, / 배고파"}],
 # 12/10: 11/25 최종 시나리오 "추가 물건이 있는 M2 · M6는 친구 반응 한마디" (고기를 채운 뒤 카트를 보며). 문구 초안
 "K2b-1": [{"at": 0.3, "sec": 2.4, "who": "친구", "text": "라면은 또 언제 담았어?"}],
 "K2d-1": [{"at": 0.3, "sec": 2.6, "who": "친구", "text": "맥주? / 우리 이거 안 마시잖아"}],
}
# 12/5: 끝의 일기. 겪은 경로대로 문장이 채워진다 (first → 마트 결과 → burnt → 엔딩 → last, 그 뒤 question). 문구는 초안
DIARY = {
 "first": "친구들이랑 캠핑을 다녀왔다.",
 "mart": {"M1": "마트에서 고기만 한참 고르다가 음료를 빼먹었다.", "M2": "마트에서 라면에 정신이 팔려 고기는 잊고 라면만 샀다.",
          "M3": "마트에서 폰만 보다가 고기를 빼먹었다.", "M4": "마트에서 갤러리를 보다가 고기를 빼먹었다.",
          "M5": "마트에서 장난감 구경을 하다가 고기를 빼먹었다.", "M6": "마트에서 고기는 잊고 계획에 없던 맥주를 샀다."},
 "burnt": "고기는 내가 굽다가 다 태웠다.",
 # 12/14 사용자: E4 "손이랑 다리를 떨었다"는 일기에 쓰는 말 같지 않음 → 가만히 있지 못했다로
 # 12/7: E3 · E5는 새 고기를 굽는 중의 엔딩이라 "밥을 다 먹고도" · "또 끓였다"가 그림과 안 맞았음 → 굽는 중으로 고침
 "ending": {"E1": "친구가 부탁한 게 있었는데, 뭐였는지 끝내 기억나지 않았다.", "E2": "작은 소리가 날 때마다 자꾸 두리번거렸다.",
            "E3": "고기를 굽는 내내 쉬지 않고 떠들었다.", "E4": "다들 편하게 앉아 쉬는데, 나만 이상하게 가만히 있지를 못했다.",
            "E5": "고기를 굽다 말고, 그만하라는데도 라면부터 끓였다.", "E6": "접시를 갖다 달라는데 딴 것부터 했다."},
 # 12/7: 마트에서 더 산 물건(results의 extra)에 따라 문장이 달라지는 엔딩. 없으면 위의 ending 문장. 키는 ENDINGS의 변형 이름과 같음
 "ending_alt": {"E5": {"맥주": "고기를 굽다 말고, 그만하라는데도 맥주부터 꺼냈다."}},
 "last": "시간도 제대로 못 지키고...\n고기도 태우고...\n애들한테 너무 미안했다.",   # 12/15 사용자 메모(D-0r): 세 토막을 각각 아랫줄로   # 12/14 사용자: 위 줄은 흐리게 두고 나중에 하나씩 공개
 "question": "타인의 행동은 보지만, 그 속의 과정을 생각해 본 적이 있나요?",
 "clip": "D-0r",   # 12/14: 엔딩 뒤 사진에서 빠져나와 일기장으로 (D-0 거꾸로), 오른쪽 빈 면에 Unity 손글씨
}
CAMP_RESULTS = {
 "C1": {"name": "다른 곳에 시선", "family": "부주의"}, "C3": {"name": "친구 말을 흘려들음", "family": "부주의"},
 "C2": {"name": "걱정이 휘몰아침", "family": "과잉행동"}, "C4": {"name": "별 → 우주", "family": "과잉행동"},
 "C5": {"name": "폰으로 이것저것", "family": "충동"}, "C6": {"name": "친구들 테이블로", "family": "충동"},
}
ENDING_RULE = {"부주의": {"빠뜨림": "E1", "더함": "E2"}, "과잉행동": {"빠뜨림": "E4", "더함": "E3"}, "충동": {"빠뜨림": "E6", "더함": "E5"}}
ENDINGS = {  # 변형: 라면 / 맥주. drink(음료 캔 버전)는 12/4부터 고르는 경로가 없음 (M3가 음료를 집지 않음). 그림 번호 유지를 위해 목록만 남김
 "E1": {"name": "뭐였더라?", "clips": ["E1-1", "E1-2"], "drink": ["E1-1d", "E1-2d"]},
 "E2": {"name": "놓치지 않을 거예요", "clips": ["E2-1", "E2-2"], "맥주": ["E2-1b", "E2-2b"]},
 "E3": {"name": "다음, 다음!", "clips": ["E3-1", "E3-2"], "맥주": ["E3-1b", "E3-2b"]},
 "E4": {"name": "가만히 있는데도 바빠", "clips": ["E4-0", "E4-3"], "drink": ["E4-0", "E4-3"]},   # 12/14 사용자: 예전 근접 그림(컵 · 테이블) 뺌, 무릎 → 무릎
 "E5": {"name": "브레이크 고장", "clips": ["E5-1", "E5-2", "E5-2c"], "맥주": ["E5-1b", "E5-2b"]},
 "E6": {"name": "더 중요한 것 같았어", "clips": ["E6-1", "E6-2", "E6-3"], "drink": ["E6-1d", "E6-2d", "E6-3d"]},
}
SEQ = {
 "opening": ["D-0", "O-3", "O-4", "S0-1", "S0-2", "S1-1", "S1-3"],   # 12/14: 맨 앞 일기장 → 사진 속으로(D-0) → 깜빡임 → 차 안
 "to_checkout": ["K1-1"],
 "to_camp": ["K3-1b", "K3-1c", "K3-2", "K3-2s", "K3-3", "K4-1", "K4-2", "C0-1", "C0-2"],   # K3-3 = 눈을 뜨면 캠핑장 입구 (12/7 장면 전환)
 "burnt": ["T-3"],   # 12/15 사용자 메모(T-1 "뒤 장면이랑 중복"): T-1(그릴로 돌아봄)을 빼고 꼬리 끝 화면에서 외침 → 깜빡임 → T-3
}
# 12/8: 결과 장면이 끝난 자리에서 전화가 와 폰을 꺼내며 계산대 쪽으로 출발(K0?-1) → 전화 화면(K0-1) → 계산대 앞 걷기(K1-1).
# 출발 컷은 결과가 끝난 자리마다 다르므로 계산대로 가는 컷을 결과 컷 뒤에 붙이고, sequences.to_checkout은 비운다 (사용자 선택 '전화 받으며 출발')
CALL_START = {"M1-2": "K0a-1", "M1-3w": "K0b-1", "M2-2": "K0c-1", "M2-2m": "K0d-1", "M2-2s": "K0e-1", "M2-4s": "K0e-1", "M3-2": "K0f-1", "M3-2p": "K0g-1",
              "M4-2": "K0h-1", "M4-2p": "K0i-1", "M4-2t": "K0j-1", "M5-2": ["K0k-1", "K0k-3"], "M5-2k": ["K0k-1k", "K0k-3"], "M5-3": ["K0l-1", "K0k-3"], "M6-2": ["K0m-1", "K0m-2"]}
# 12/8 밤 2차 (사용자 결정): K0-1(어디서나 쓰는 폰 근접 그림)을 뺌. 그림이 갑자기 확대되고 배경이 바뀌었음.
# 출발 컷이 폰을 든 채 통화하며 K1-1 시작 자리까지 걸어가고, 전화 대사는 출발 컷에서 나온다 (at = 폰이 다 올라온 뒤)
TO_CHECKOUT = ["K1-1"]
# 12/9: 계산대 앞 걷기는 카트 내용별로 (앞 컷에서 넣은 고기 · 라면이 K1-1에서 사라지고 상추만 보였음). 없으면 K1-1 (M3~M5 빈 카트)
TO_CHECKOUT_BY_RESULT = {"M1": ["K1-1a"], "M2": ["K1-1m"], "M6": ["K1-1n"]}   # 12/9: M6은 K0m-1에서 넣은 캔맥주 두 캔
TO_CHECKOUT_BY_TAIL = {"m_plenty": ["K1-1k"]}   # 넉넉히: 카트에 고기 네 팩
CALL_LINE = {"sec": 2.6, "who": "민수", "text": "어디야? / 왜 이렇게 안 와?"}   # 거는 사람 이름 "민수"는 12/7 사용자 결정 (adhd-aa 세션에서)
# at = 폰이 다 올라온 뒤의 컷 길이 비율: 1.6초(K0a-1은 6.65초) / 프리비즈 컷 길이(12/8 밤 2차). 폰은 컷 값 item_t부터 1.1초 동안 올라옴,
# K0a-1은 고기를 카트에 놓은 뒤 폰을 듦 (12/9: 몸을 내밀어 넣느라 item_t 5.4 → 7.4, 21초 중 8.65초 = 0.412). K0k-1 · K0l-1은 일어난 뒤 폰을 듦 (item_t 3.4, 5.5초 중 4.65초 = 0.845). 컷 길이가 바뀌면 다시 계산.
# 12/9 메모 컷에도 2판 (사용자): K0a · K0c · K0f · K0i · K0l의 at, M5-3 흐르는 생각 0.49 → 0.5 (단계 시간에 맞춰 옮김)
# 12/9 1인칭 규칙 2판: 메모 없는 K0b · K0d · K0e · K0g · K0h · K0j는 카트 U턴이 초당 32도 이하로 느려져(약 5.5초) item_t · at를 다시 계산
CALL_AT = {"K0a-1": 0.82, "K0b-1": 0.597, "K0c-1": 0.851, "K0d-1": 0.544, "K0e-1": 0.621, "K0g-1": 0.622, "K0i-1": 0.704, "K0j-1": 0.381, "K0k-1": 0.82, "K0k-1k": 0.72, "K0l-1": 0.792, "K0m-2": 0.04}   # 12/13: K0a-1 · K0b-1은 새 기둥 렌더로 다시 잰 값(폰이 다 올라온 뒤 0.4초, mart_phone_track.json도 이 둘만 새 값). 나머지 컷은 아직 예전 렌더라 그대로 — 새로 렌더하면 같이 다시 잼. 12/9 메모 2차: 폰은 카트를 돌린 뒤 걷는 중에 1.5초에 걸쳐 올라옴 (item_t = 걸음 시작 + 1.6초), 대사는 다 올라온 뒤 0.4초
for _c, _at in CALL_AT.items():
    LINES[_c] = [dict(CALL_LINE, at=_at)]
# 12/9 (사용자 승인, 시간 흐름): 폰을 들면 통화 화면에 시계 3:39 · 부재중 전화 2통이 보이고(Unity), 그때 위 화면에 "어? 벌써 / 시간이…".
# M3 · M4는 결과 끝에서 매장 시계를 보며 이미 같은 생각이 뜨므로 뺌 (K0f ~ K0j). 시점 = 폰이 반쯤 올라온 때 = 대사 1.4초 전
_PV = os.path.join(ROOT, "Art", "Blender", "previz", "mart_previz_cuts.json")
_LEN = {r["cut"]: r["frames"] / 24.0 for r in (json.load(open(_PV, encoding="utf-8")) if os.path.exists(_PV) else [])}
for _c in ("K0a-1", "K0b-1", "K0c-1", "K0d-1", "K0e-1", "K0k-1", "K0k-1k", "K0l-1", "K0m-2"):
    _t = max(0.01, CALL_AT[_c] - 1.4 / _LEN[_c]) if _c in _LEN else max(0.01, CALL_AT[_c] - 0.08)
    FLOWING[_c] = {"at": round(_t, 3), "sec": 2.4, "text": "어? 벌써 / 시간이…"}
# 12/10 (사용자 승인): 폰이 다 올라온 뒤 1초 동안 울리는 화면(큰 시계 3:39 · 부재중 전화 2통)이 보이고 나서 받음 = 대사를 1초 늦춤.
# 대사(2.6초)가 컷 안에서 끝나는 만큼만 늦춤. 짧은 컷(K0c · K0f · K0h · K0k-1 · K0k-1k · K0l-1)은 원래도 넘쳐서 그대로. 흐르는 생각은 폰에 맞춘 그대로
CALL_RING = 1.0
for _c in CALL_AT:
    if _c not in _LEN: continue
    _room = (1 - CALL_AT[_c]) * _LEN[_c] - CALL_LINE["sec"]
    _d = max(0.0, min(CALL_RING, _room))
    if _d > 0: LINES[_c][0]["at"] = round(CALL_AT[_c] + _d / _LEN[_c], 3)
# 12/9 (사용자 승인): 약속 시각 4시 → 3시 반 (통화 3:39 = 9분 늦음, 계산대 15:42). 차 안 친구 목소리 (O-3 메모를 넘긴 뒤)
# 12/14 일기장 줌: D-0(일기장 6초 멈춤 + 사진 속으로) · D-0r(거꾸로) 프레임마다 화면 = 첫 그림의 box(e). Unity가 손글씨를 종이에 붙여 같이 키움
_ZT = os.path.join(ROOT, "Art", "Video", "A_1211", "check", "D-0_1214", "zoom_track.json")
DIARY_ZOOM = None
if os.path.exists(_ZT):
    _z = json.load(open(_ZT, encoding="utf-8"))
    DIARY_ZOOM = {"crop": _z["crop"], "D-0": [0.0] * 144 + _z["e"], "D-0r": list(reversed(_z["e"]))}
LINES["O-3"] = [{"at": 0.4, "sec": 3.2, "who": "친구", "text": "넌 고기랑 쌈이랑 음료. / 3시 반까지 계산대에서 봐!"}]


# 12/14 (사용자 승인): K0f-1 · K0h-1은 폰이 끝 0.2초에야 올라오는데 통화가 6초쯤부터 들렸음 → 이 두 출발 컷에선 통화를 빼고,
# 다음 계산대 앞 걷기를 K1-1f(K1-1 첫 장면 = 폰을 두 손으로 든 장면을 3.8초 멈춤)로 바꿔 멈춘 동안 울리고(1초) 받음. 앞은 깜빡임
CALL_LATE = {"K0f-1", "K0h-1"}
LINES["K1-1f"] = [dict(CALL_LINE, at=0.07)]   # K1-1f = K1-1 첫 장면 3.8초 멈춤 + K1-1 (344프레임): 1초 울리고 받음

# 12/15 속도 손질: 프레임을 뺀 컷의 대사 · 흐르는 생각 at을 새 길이 기준으로 (뺀 구간 뒤의 것은 그만큼 당김)
def _pace_at(c, at):
    n, rm = PACE[c]; f = at * n
    f -= sum(min(b, max(a, f)) - a for a, b in rm)
    return round(f / (n - sum(b - a for a, b in rm)), 4)
for _c in PACE:
    for _d in (LINES, FLOWING):
        _v = _d.get(_c)
        for _l in (_v if isinstance(_v, list) else [_v] if _v else []): _l["at"] = _pace_at(_c, _l["at"])

def _with_checkout(clips, result, tail=None):
    st = CALL_START[clips[-1]]
    sts = list(st) if isinstance(st, list) else [st]
    if sts[-1] in CALL_LATE: return list(clips) + sts + ["K1-1f"]
    return list(clips) + sts + (TO_CHECKOUT_BY_TAIL.get(tail) or TO_CHECKOUT_BY_RESULT.get(result, TO_CHECKOUT))


ROUTES = {t: {k: _with_checkout(v, MART_TAILS[k][1], k) for k, v in r.items()} for t, r in ROUTES.items()}
MART_TAILS = {k: (v[0], v[1], _with_checkout(v[2], v[1], k)) for k, v in MART_TAILS.items()}
SEQ["to_checkout"] = []


def hub_start():
    """허브 화면에서 시작하는 컷 목록 (돌아오는 컷을 넣을지 판단용)."""
    out = []
    for sc, hub in (("mart", ([0, 0, 1.6], [0, 10, 0.195])), ("camp", ([0, 0, 1.05], [0, 10, 0.1]))):
        for c in json.load(open(os.path.join(ROOT, "Art", "Blender", "layout", f"{sc}_cuts.json"), encoding="utf-8"))["cuts"]:
            st = c["start"]
            if st.get("pos") == hub[0] and st.get("target") == hub[1] and not st.get("chest"):
                out.append(c["id"])
    # 12/14: 폰을 든 채로 시작하는 컷(생성 영상 첫 장면 확인)은 허브 시작이 아님 → 앞의 '폰 든 다가가기'(CA-4) 끝에서 바로 이어짐
    return [c for c in out if c not in ("C5-1i", "C5-1m", "C5-1s")]


# 12/15 (테스트 관객 "이야기가 안 읽힘", 아래 화면 글 끔): 평소 재생 중 위 화면에 흐르는 주인공 속생각.
# 위 화면 짧은 생각(CampChapter 주변 글 방식)으로 그림. t = 컷이 시작한 뒤 영상 초, dur = 떠 있는 초, pos = bl · br · tl · tr (기본 bl/br 번갈아).
# 대사(voice_lines.json)와 겹치는 말은 넣지 않음. 문구 · 이유: Docs/UPPER_FLOW_THOUGHTS_1215.md. "ER" = Docs/ENDING_REVIEW_1215.md 제안
def _ut(*rows): return [dict(zip(("t", "dur", "text", "pos"), r)) if len(r) == 4 else dict(zip(("t", "dur", "text"), r)) for r in rows]
UPPER_THOUGHTS = {
 "D-0": _ut((2.0, 3.0, "그날 캠핑…\n시작은 좋았는데")),
 "O-3": _ut((0.6, 3.0, "맞다, 급하게 나오느라\n약을 못 먹었네"), (6.2, 2.4, "어쩔 수 없지…")),
 "O-4": _ut((2.4, 2.2, "어, 고양이다")),
 "S0-1": _ut((0.8, 3.0, "고기, 쌈, 음료.\n3시 반까지 계산대")),
 "S1-1": _ut((5.2, 2.6, "근데 뭐부터\n담으러 가지?")),
 "M1-1": _ut((2.5, 2.6, "이것도 좋고\n저것도 좋고…")),
 "M1-1mr": _ut((2.6, 2.0, "일단 고기부터…")),
 "M2-1c": _ut((2.0, 2.2, "맛있네")),
 "M3-1s": _ut((1.5, 2.6, "코팡이 더 싸네,\n담아 놔야지")), "M3-1sp": _ut((1.5, 2.6, "코팡이 더 싸네,\n담아 놔야지")),
 "M4-1": _ut((0.4, 2.4, "아, 이때\n진짜 재밌었는데")),
 "M5-3": _ut((2.0, 2.4, "진짜 똑같이\n생겼네…")),
 "M5-2k": _ut((2.3, 2.2, "종류\n다양하네"), (3.9, 2.2, "저건 전에도\n있던 건데")),
 "M6-2": _ut((4.0, 2.6, "계획엔 없었지만…\n귀여우니까")),
 "K1-1": _ut((1.0, 2.6, "큰일 났다,\n3시 반 넘었네")),
 "K2-1a": _ut((1.0, 2.4, "아 맞다, 음료…\n깜빡했다")),
 "K2h-1": _ut((7.4, 2.6, "아… 고기를\n까먹었구나")),
 "K3-1b": _ut((3.6, 2.4, "나 때문에\n늦어졌네…")),
 "K3-1c": _ut((5.5, 2.4, "애들 벌써\n다 와 있겠다")),
 "K3-2s": _ut((3.0, 2.6, "늦어서\n다들 배고프겠네…")),
 "K4-2": _ut((3.0, 1.8, "내가 굽기로 했지…")),   # ER
 "C0-1": _ut((3.0, 2.4, "그래, 고기는\n내가 맡는다"), (7.0, 2.4, "타지 않게\n잘 봐야지")),
 "T-3": _ut((0.3, 1.6, "아… 다 탔다", "br"), (4.0, 1.8, "키친타월, 키친타월…", "tr")),   # ER (3.6초 왼쪽 아래는 기존 짧은 생각)
 "E1-1": _ut((0.3, 2.2, "아… 뭐 하러\n일어났더라?")),   # ER
 "E1-2": _ut((1.4, 2.6, "뭐였더라?")),
 "E2-1": _ut((0.2, 1.8, "방금 무슨 소리지?")),   # ER
 "E2-2": _ut((0.3, 1.6, "저쪽인가…?", "bl"), (2.0, 1.0, "아니 이쪽?", "br")),   # ER
 "E4-0": _ut((0.3, 2.0, "다리가 자꾸 떨리네")),   # ER
 "E5-2b": _ut((1.0, 1.8, "이거 지금 따야 제맛이지")),   # ER
 "E6-1": _ut((0.2, 1.4, "접시… 저기 있네")),   # ER
}
# 같은 내용의 다른 판 컷
for _a, _bs in {"K1-1": ("K1-1a", "K1-1m", "K1-1n", "K1-1k", "K1-1f"), "K2h-1": ("K2h-1m", "K2h-1n"), "M4-1": ("M4-1p", "M4-1gp"),
                "E2-1": ("E2-1b",), "E2-2": ("E2-2b",), "E1-1": ("E1-1d",), "E1-2": ("E1-2d",), "E6-1": ("E6-1d",)}.items():
    for _b in _bs: UPPER_THOUGHTS[_b] = UPPER_THOUGHTS[_a]
for _c, _t in (("M3-2", 1.8), ("M3-2p", 1.8), ("M4-2", 1.8), ("M4-2p", 1.8), ("M4-2t", 1.8)):
    UPPER_THOUGHTS[_c] = _ut((_t, 2.4, "어? 벌써\n시간이…"))
for _c, _at in (("K0a-1", 0.76), ("K0b-1", 0.5), ("K0c-1", 0.676), ("K0d-1", 0.447), ("K0e-1", 0.504), ("K0k-1", 0.565), ("K0k-1k", 0.37), ("K0l-1", 0.537), ("K0m-2", 0.01)):
    UPPER_THOUGHTS[_c] = [{"at": _at, "dur": 2.4, "text": "어? 벌써\n시간이…"}]   # 전화 앞 (flowing과 같은 비율 값)


# 12/15 속도 손질(PACE): 위 생각 t(영상 초)를 뺀 프레임만큼 당김. 뺀 구간 안에 있던 생각은 이음(깜빡임) 자리로. at(비율)은 _pace_at
for _c in PACE:
    if _c not in UPPER_THOUGHTS: continue
    _n, _rm = PACE[_c]; _rows = []
    for _r in UPPER_THOUGHTS[_c]:
        _r = dict(_r)
        if "t" in _r:
            _f = _r["t"] * 24; _r["t"] = round((_f - sum(min(_b, max(_a, _f)) - _a for _a, _b in _rm)) / 24, 3)
        elif "at" in _r: _r["at"] = _pace_at(_c, _r["at"])
        _rows.append(_r)
    UPPER_THOUGHTS[_c] = _rows

def build():
    flow = {
        "note": "기준 파일. Tools/build_flow.py가 만든다. 직접 고치지 말 것. 순서: 허브 정지(초기 생각) → approach 컷 → 그 끝 화면에서 정지(꼬리 생각) → 초기 생각의 routes[꼬리 생각]이 있으면 그 컷들, 없으면 꼬리 생각의 clips 중 approach에 없는 컷. 탄 고기는 꼬리 생각의 burnt가 있으면 그것. flowing = 그 컷 도중 위 화면에 잠깐 뜨는 생각",
        # 12/4: 연습도 본편과 같은 두 단계. 아래 화면은 꺼져 있다가 첫 생각을 고르면 열리며 approach(차가 주차장에 들어와 섬)가 나오고,
        # 그 끝 화면에서 멈춰 꼬리 생각 → sequences.opening (폰 · 고양이 · 마트)
        # 12/5: 고르는 연습 생각은 없앰. 아래 화면이 열리며 approach(차가 주차장에 들어와 섬)가 바로 나오고 생각은 flowing으로 뜬다
        "tutorial": {"approach": ["O-2"]},
        "diary": dict(DIARY, **({"zoom": DIARY_ZOOM} if DIARY_ZOOM else {})),
        "sequences": SEQ,
        "mart": {"hub": "S1-3", "initial": [dict({"text": t, "approach": APPROACH[t], "return": RETURN.get(t), "tails": ts}, **({"routes": ROUTES[t]} if t in ROUTES else {}), **({"pick": PICK[t]} if t in PICK else {}), **({"skip": SKIP[t]} if t in SKIP else {}), **({"approach_first": True} if t in APPROACH_FIRST else {})) for t, ts in MART_INITIAL],
                 "keep_numbers": KEEP_NUMBERS,
                 "tails": {k: dict({"text": v[0], "result": v[1], "clips": v[2]}, **({"cart": TAIL_CART[k]} if k in TAIL_CART else {})) for k, v in MART_TAILS.items()}, "results": MART_RESULTS},
        "camp": {"hub": "C0-2", "initial": [{"text": t, "approach": APPROACH[t], "return": RETURN.get(t), "tails": ts} for t, ts in CAMP_INITIAL],
                 "tails": {k: dict({"text": v[0], "result": v[1], "clips": v[2]}, **({"burnt": TAIL_BURNT[k]} if k in TAIL_BURNT else {})) for k, v in CAMP_TAILS.items()}, "results": CAMP_RESULTS},
        "ending_rule": ENDING_RULE, "endings": ENDINGS, "flowing": FLOWING, "upper_thoughts": UPPER_THOUGHTS, "lines": LINES, "cue_before": CUE_BEFORE, "mid_blink": MID_BLINK,
        "hub_start": hub_start(),
    }
    # 12/9: 전화 컷에서 손에 든 폰 화면의 자리 (Tools/blender_phone_track.py). Unity가 그 위에 통화 화면을 겹침
    _pt = os.path.join(ROOT, "Art", "Blender", "previz", "mart_phone_track.json")
    if os.path.exists(_pt): flow["phone_track"] = json.load(open(_pt, encoding="utf-8"))
    # 12/14: 생성 영상의 검은 폰을 직접 잰 값(Tools/phone_track_from_video.py)이 있으면 그 컷은 영상 값으로 덮음.
    # 렌더 값은 영상의 폰보다 오른쪽 아래로 작게 잡혀 통화 화면 위 · 왼쪽에 검은 띠가 보였음. 재생 영상이 바뀌면(수정 시각이 다르면) 렌더 값으로 돌아감
    _vt = os.path.join(ROOT, "Art", "Video", "A_1211", "check", "phone_track_video")
    _video_cuts = set()
    if os.path.exists(os.path.join(_vt, "phone_track_video.json")):
        import datetime
        _vv = json.load(open(os.path.join(_vt, "phone_track_video.json"), encoding="utf-8"))
        _vm = json.load(open(os.path.join(_vt, "phone_track_video_meta.json"), encoding="utf-8"))
        flow.setdefault("phone_track", {})
        for _c, _rows in _vv.items():
            _src = os.path.join(ROOT, _vm.get(_c, {}).get("source", ""))
            if os.path.exists(_src) and datetime.datetime.fromtimestamp(os.path.getmtime(_src)).strftime("%Y-%m-%d %H:%M") == _vm[_c].get("mtime"):
                if not _rows:   # 12/14: 빈 표 = 이 영상엔 덮을 폰이 없음(잘못 잡힌 것 · 폰이 끝에야 올라옴) → 렌더 표도 쓰지 않음
                    flow["phone_track"].pop(_c, None); print("폰 자리: 덮지 않음", _c); continue
                flow["phone_track"][_c] = _rows
                _video_cuts.add(_c)
                print("폰 자리: 영상에서 잰 값", _c, len(_rows), "줄")
            else:
                print("폰 자리: 재생 영상이 바뀌어 렌더 값 그대로", _c)
    # 12/15 속도 손질: 렌더 표(프레임을 빼기 전 길이 기준 t)를 새 길이로. 영상에서 잰 표는 새 영상 기준으로 고쳐 둠(phone_track_video.json)
    for _c in PACE:
        if _c in flow.get("phone_track", {}) and _c not in _video_cuts:
            _n, _rm = PACE[_c]
            flow["phone_track"][_c] = [[_pace_at(_c, r[0])] + r[1:] for r in flow["phone_track"][_c] if not any(_a <= r[0] * _n < _b for _a, _b in _rm)]
    # 12/15 폰 화면이 늘었다 줄었다 · 떨림: 컷마다 세로/가로 비율 하나로, 튀는 표본 빼고, 앞뒤로 같이 보는 부드럽게 하기 (Tools/phone_track_smooth.py)
    import phone_track_smooth as _pts
    for _c, _rows in list(flow.get("phone_track", {}).items()):
        _mp4 = os.path.join(ROOT, "Art", "Video", "play", _c + ".mp4")
        try: _w, _h, _n, _fps = _pts.probe(_mp4); _sec = _n / _fps
        except Exception: _sec = 5.0
        flow["phone_track"][_c] = _pts.stabilize(_rows, _sec, cut=_c)
    # 12/11: 화면이 이어지는 컷 쌍 "앞>뒤" (Tools/build_oneshot_groups.py). 따로 뽑은 영상의 이음새라 Unity가 눈 깜빡임으로 넘김
    seams = []
    for _sc in ("mart", "camp"):
        _g = os.path.join(ROOT, "Art", "Blender", "previz", f"{_sc}_oneshot_groups.json")
        if os.path.exists(_g):
            for g in json.load(open(_g, encoding="utf-8")):
                seams += [f"{a}>{b}" for a, b in zip(g["cuts"], g["cuts"][1:])]
    if seams: flow["seams"] = seams
    return flow


def check(flow):
    cut_ids = set()
    for sc in ("mart", "camp"):
        for c in json.load(open(os.path.join(ROOT, "Art", "Blender", "layout", f"{sc}_cuts.json"), encoding="utf-8"))["cuts"]:
            cut_ids.add(c["id"])
    used = set(sum(SEQ.values(), [])) | set(flow["tutorial"].get("approach", []))
    problems = []
    for sc in ("mart", "camp"):
        tails = flow[sc]["tails"]
        for k, t in tails.items():
            used.update(t["clips"]); used.update(t.get("burnt", []))
            if t["result"] not in flow[sc]["results"]: problems.append(f"{k}: 결과 {t['result']} 없음")
        linked = set()
        for ini in flow[sc]["initial"]:
            used.update(ini["approach"])
            if ini.get("return"): used.add(ini["return"])
            for k, v in ini.get("routes", {}).items():
                used.update(v)
                if k not in ini["tails"]: problems.append(f"routes: {k}는 이 초기 생각의 꼬리 생각이 아님")
            for k in ini["tails"]:
                if k in tails and not [c for c in tails[k]["clips"] if c not in ini["approach"]]: problems.append(f"{k}: 다가가는 컷을 빼면 결과 컷이 없음")
                linked.add(k)
                if k not in tails: problems.append(f"초기 생각 '{ini['text'][:10]}': 꼬리 생각 {k} 없음")
        for k in tails:
            if k not in linked: problems.append(f"{k}: 어느 초기 생각에서도 이어지지 않음")
    for r in MART_RESULTS.values(): used.update(r["cart"])
    for v in TAIL_CART.values(): used.update(v)
    for en in ENDINGS.values():
        for key in ("clips", "맥주"): used.update(en.get(key, []))
    for c in FLOWING:
        if c not in used: problems.append(f"flowing: {c}는 쓰는 컷이 아님")
    for c, ls in LINES.items():
        if c not in used: problems.append(f"lines: {c}는 쓰는 컷이 아님")
        for l in ls:
            if not (0 <= l["at"] <= 1 and l["sec"] > 0 and l.get("who") and l.get("text")): problems.append(f"lines: {c}의 값이 이상함 {l}")
    for eid, alts in DIARY.get("ending_alt", {}).items():
        for k in alts:
            if k not in ENDINGS.get(eid, {}): problems.append(f"diary.ending_alt: {eid}에 '{k}' 변형이 없음")
    for cid in sorted(used):
        if cid not in cut_ids and cid not in ("K1-1f", "D-0"): problems.append(f"컷 {cid}: 좌표 파일에 없음")   # K1-1f = K1-1과 같은 영상 (12/14)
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
