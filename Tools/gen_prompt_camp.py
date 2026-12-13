"""캠핑 생성 요청 만들기 (12/12): camp_gen_units.json + camp_actions.json → 단위마다 Higgsfield 요청.

  python Tools/gen_prompt_camp.py
결과: Art/Video/A_1211/units/requests_camp.json  ({id: {model, duration, sheets[], prompt, people, ...}})
틀은 gen_prompt_mart.py와 같음 (12/11 밤 교훈 포함: 렌더 = 카메라 · 자리만, 사람 크기 · 시간 지킴, 빈 곳은 비움, 네모 팔 = 손).
다른 점
- 스타일 카드 = Art/Concept/camp_tone/camp_tone_style_card.png (4칸: 낮 주차장 · 해질녘 차 창 · 밤 입구 · 밤 테이블). 단위마다 맞는 칸을 문장으로 고름
- 사람: 친구 셋 = 민트색 기둥, 옆 사이트 가족 = 파란 기둥. 엔딩 가까운 친구(fsit · fside · freach) = 친구 B
- 행동 문장이 없는 단위는 missing_action에 적고 요청을 만들지 않음 (엔딩 · 갈림길은 그 차례에 채움)
"""
import json, os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
P = lambda *a: os.path.join(ROOT, *a)
units = json.load(open(P("Art/Blender/previz/camp_gen_units.json"), encoding="utf-8"))
acts = json.load(open(P("Art/Blender/previz/camp_actions.json"), encoding="utf-8"))
PLAN = json.load(open(P("Art/Blender/previz/camp_gen_plan.json"), encoding="utf-8"))
PEOPLE = json.load(open(P("Art/Blender/previz/camp_people_in_cuts.json"), encoding="utf-8"))

# Higgsfield media id (None = 아직 안 올림)
SHEETS = {
    "style": "449f5b8b-b3d0-4c29-9ddc-acf761aefcc2",    # camp_tone_style_card.png (12/12 사용자가 ChatGPT로)
    "style_mart": "e35f813d-9cd4-4682-acea-5aa2064e3ac3",   # 마트 카드: 낮 마트 주차장 컷은 마트 영상과 같은 가게로 (캠핑 카드 1칸은 O-2와 구도가 거의 같아 베낄 위험)
    "hand": "1ea0b147-0426-4542-9a69-a773a277a497",     # 마트와 같은 손 시트
    "minsu": "a3d3246c-6281-4283-87e8-18c98455473a",    # CHR_friend_sheet.png (마트 친구와 같은 사람)
    "friend_b": "ade38cfe-7eef-476d-bd08-6b537ab5192a", "friend_c": "c8e0825c-5f7c-483c-8542-818fc80e88f3",   # CHR_friend_b/c_sheet.png (12/12 올림)
    "prev_k31c": "74e4ac41-8ae5-4b05-8a97-52b111276f99",   # gen/K3-1c_sd25_v1_last.png (K3-1c 결과의 마지막 프레임, 12/13)
    "prev_k31b": "52b366c3-07fe-488e-a94e-4eb17cfa416a",
    "prev_k33": "3a7b02ec-4cd2-46ad-bacf-b7315e116720",   # 차에서 내리는 영상 결과의 마지막 좋은 프레임 (뽑은 뒤 올림) → 도착 영상의 시작 그림
    "prev_k41": "8122744c-b23e-4971-99e7-1b4578034d2c",   # 도착 영상 결과의 마지막 좋은 프레임 (뽑은 뒤 올림) → 구울 때 영상의 시작 그림   # gen/K3-1b_sd25_v2_last.png (K3-1b 결과의 마지막 프레임, 12/13)
    "grill_f214": "0057d136-f9e2-4b79-ad3d-ef9c8258c6a0",   # 고기 굽는 영상(C0-1 v2) 214번째 프레임(8.9초, 마지막 고기를 놓고 손이 나간 직후, 사람이 화면 밖) → 뒷부분 다시 뽑기의 시작 그림 (gen/C0-1_sd25_v2_f214.png, 12/13)
    "hub_camp": "a228832e-9809-44cf-bc12-409317a46bcc",   # 고기 굽는 영상(C0-1 v2) 마지막 프레임에서 친구 옆 흰 기둥을 여자아이로 바꾼 것(ChatGPT, 아이 윤곽만 붙임, gen/hub_camp_start_fix.png) = 캠핑 갈림길 화면. 원래 그림 9bf03812 → 선택지 영상들의 시작 그림 (gen/hub_camp_start.png, 12/13)
    "e1_f0": "9e1180e9-a7e0-40f1-be0c-82e167a9e05b",   # 12/13 기대기 3차(E1-1 v3)의 첫 프레임 — 접시 엔딩(E6)의 시작 그림
    "c6b_last": "a0d55d3d-e2da-460e-9e79-76a7794e2516",   # 12/13 조리대 영상(C6b-1 v1)의 마지막 프레임 — 돌아보니 탄 고기(T-1b)의 시작 그림
    "ca5_last": "bca02d1b-a62e-46ba-9c02-c505ba3ca201",   # 12/13 스피커 영상(CA-5 묶음 v1)의 마지막 프레임 — T-1c의 시작 그림
    "grill_start": "51173575-3fd7-4ae1-9265-8dae3e73a51a",   # 12/13 ChatGPT 그릴 앞 화면 (과자) — E2 · E5 시작 그림 (chatgpt/grill_view_start.png)
    "grill_beer_start": "a02f8e57-cf90-4998-a762-99f342aeb514",   # 12/13 ChatGPT 그릴 앞 화면 (맥주 캔 두 개)
    "pot_start": "75397d98-acb9-4f5a-b24e-c73c24482cbf",   # 12/13 ChatGPT 냄비를 그릴에 올린 화면 — E5-2c
    "toast_start": "01af8a47-70b6-40d9-b2db-af0fc3b559e8",   # 12/13 ChatGPT 맥주 캔 건배 — E5-2b
    "neighbor_start": "ae6a692f-6b08-40e1-af5c-46ad076e900a",
    "talk_start": "f8d518ae-dcac-4aa2-80eb-8696560b59ed",   # 12/13 ChatGPT 라면을 들고 이야기 — E3 (렌더 확인 뒤 올림)
    "talk_beer_start": "983cb82a-3bad-49a9-a79d-6f09ea0a5a64",   # 12/13 ChatGPT 맥주 캔을 들고 이야기 — E3 맥주   # 12/13 ChatGPT 옆 사이트 가족 — C1c-2
    "sky_f71": "c46b1ce3-5987-495f-816b-d5048ec5ee18",   # 하늘 영상(C4-1 v2) 72번째 프레임 = 별을 오래 보는 영상의 시작 (12/13)
    "nfam0_adult": "0069ce2e-073e-4676-aeb5-0b485a242a0e", "nfam0_kid": "57907780-55f9-46ff-8db1-9eeb505e45e2", "nfam1_dad": "70ad3249-c32b-4c92-ba1c-8f2bc6564c74", "nfam1_mom": "a061b1d6-fdb8-47a8-bdb2-0f66cfc42d1c", "nfam1_kid": "19ec6d30-479f-4b0a-8959-cde662956227",   # 12/13 올림 (Art/Concept/characters/CHR_nfam1_*_sheet.png)
}
SHEET_FILE = {"style": "Art/Concept/camp_tone/camp_tone_style_card.png", "friend_b": "Art/Concept/characters/CHR_friend_b_sheet.png",
              "friend_c": "Art/Concept/characters/CHR_friend_c_sheet.png", **{k: f"Art/Concept/characters/CHR_{k}_sheet.png" for k in
              ("nfam0_adult", "nfam0_kid", "nfam1_dad", "nfam1_mom", "nfam1_kid")}}
ROLE = {"friend_minsu": "minsu", "friend_b": "friend_b", "friend_c": "friend_c", "fsit": "friend_b", "fside": "friend_b", "freach": "friend_b",
        "nfam0_adult": "nfam0_adult", "nfam0_kid": "nfam0_kid", "nfam1_dad": "nfam1_dad", "nfam1_mom": "nfam1_mom", "nfam1_kid": "nfam1_kid"}
COLOR = {"minsu": "mint-green", "friend_b": "mint-green", "friend_c": "mint-green"}   # 나머지(가족) = blue
DESC = {
    "minsu": "the friend Minsu (young man, short black hair, navy T-shirt, dark trousers)",
    "friend_b": "the friend (young woman, dark ponytail, olive-green T-shirt, dark leggings)",
    "friend_c": "the friend (young man, short black hair, dark red T-shirt, dark trousers)",
    "nfam0_adult": "a neighboring camper, a woman with a short black bob, green T-shirt and dark shorts",
    "nfam0_kid": "a neighboring camper's child, a girl with a ponytail in a dark grey T-shirt",
    "nfam1_dad": "a father of the neighboring family (short black hair, brown T-shirt, dark trousers)",
    "nfam1_mom": "a mother of the neighboring family (dark ponytail, mauve T-shirt, dark leggings)",
    "nfam1_kid": "a child of the neighboring family (short black hair, navy long-sleeve top)",
}
ACT = {
    "minsu": "moves naturally: carries things, talks, laughs, looks back at the viewer now and then",
    "friend_b": "moves naturally: prepares food at the counter, talks and laughs with the others, gestures with her hands",
    "friend_c": "moves naturally: sets the table, adds firewood, talks and laughs with the others",
    "nfam0_adult": "relaxes at her own site: talks to her child, pours a drink, warms her hands at the fire",
    "nfam0_kid": "plays at her own site: fidgets, points at the fire, leans on her mother",
    "nfam1_dad": "tends his own fire: adds a log, pokes the coals, talks to his family",
    "nfam1_mom": "sits with her family: hands out food, laughs, talks to her child",
    "nfam1_kid": "sits with his family: eats a snack, swings his legs, looks around",
}
# 12/12: 참고 그림 + 렌더를 같이 넣으면 그림의 구도 · 물건을 베낌(12/10 kv_2: 손 · 상추 · 구도). 카드 칸을 번호로 가리키면
#   그 칸을 시작 그림처럼 따라 할 수 있어서 칸은 가리키지 않고, 빛 · 시간만 말로 적음. 카드는 4칸 그대로(한 칸만 잘라 넣지 않음)
SCENE = [(("O-2", "O-4"), "bright daytime outdoors, clear sky"),
         (("K3-1b", "K3-1c"), "low golden sunlight just before sunset, a peach-pink sky"),
         (("K3-2",), "dusk: a warm orange-pink sunset sky fading to night"),
         (("K3-3", "K4-1"), "night, lit by warm string lights and distant campfires")]
DEFAULT_SCENE = "night, lit by warm firelight from the grill and fire pit and by string lights"
NOHANDS = {"O-2", "O-4", "K3-1b", "K4-1", "K3-3", "C0-1t", "C1-1"}   # K3-1b: 손이 화면 아래에 있어 안 보임 (12/13)
MART_LOOK = {"O-2", "O-4", "K3-1b", "K3-1c"}
MART_SIGN = {"O-2", "O-4"}   # 마트 간판이 화면에 보이는 컷   # 마트 주차장 (낮 · 늦은 오후)


# 12/13 배경 꾸미기 (사용자: "마트 내부나 캠핑장 말고는 배경이나 주변환경이 또 안 나오니까 영상 생성할 때 꾸며도 되잖아").
#   다시 안 나오는 곳(주차장 · 가는 길 · 캠핑장 입구)은 렌더를 '자리 표시'로만 쓰고 주변을 풍부하게 꾸미게 함.
#   keep = 렌더대로 지킬 것(자리 · 크기 · 때), place = 어떤 곳인지, dress = 무엇으로 꾸밀지(재질 · 작은 것들을 구체적으로: 12/12 O-2는 '저폴리를 베끼지 마'만 써서 평평한 저폴리 그대로 나왔음).
#   여러 컷에 나오는 것(차 실내 · 마트 정면 · 캠핑장)은 keep에 넣고 CAR_IN처럼 같은 문장을 써서 컷마다 같게.
#   마트 내부(gen_prompt_mart.py)와 캠핑장 안(K4-1부터)은 여기 넣지 않음 = 지금처럼 렌더대로.
CAR_IN = ("the car interior (the same car in every shot: matte dark navy dashboard, door panels and pillars in soft-touch plastic with a fine grain, "
          "dark navy fabric roof lining and sun visor, black rubber window seals, a dark grey steering wheel)")   # 12/13 새 O-2 렌더와 대조: 실내는 남색, 운전대는 회색
MART_FRONT = ("the mart storefront (a long low beige building; at the entrance a flat canopy with an orange band and a dark sign board, blue-tinted glass doors "
              "with an orange bar across them; a second sign high on the beige wall; a tall dark-blue glass wall on the right part of the building)")   # 12/13 렌더와 대조: 벽은 베이지
LOT = ("sun-worn asphalt with painted white bay lines, arrows and wheel stops, a few cracks and faint oil stains; real trees with layered leaves that "
       "cast soft dappled shadows; trimmed hedges and planters; lamp posts and a cart-return shelter; parked cars with real paint, glass reflections, wheels, "
       "mirrors and plain blank license plates; the mart facade with real wall panels, window reflections and plain color-block posters; "
       "low buildings and soft hills far away")
# 12/13 O-2 v2: 화면 아래 가운데의 둥근 어두운 모양(조수석에 앉은 나의 허벅지 CAR_leg_thigh_l/r)에 이름을 안 붙였더니 모델이 손잡이로 보고 손을 얹음
#   → 렌더에 보이는 애매한 모양은 names에 무엇인지 적음
BASKET = ("the shopping basket (a terracotta-orange basket with one arched handle, holding leafy green vegetables and one tray of red meat under clear film)")
KNEES = ("The dark rounded shape at the bottom of the frame, below the dashboard, is the viewer's own knees in dark navy trousers, seen from above: "
         "just two resting knees, not a knob, a console or a bag, and nothing rests on them.")
ENV = {
    "O-2": {"keep": f"{CAR_IN} framing the view, {MART_FRONT}, the parked cars in their places and colors (a blue van close on the left at the start, then a "
                    "mustard-yellow hatchback, a white sedan, a blue hatchback, a dark grey sedan and a red car) and the two shoppers at the entrance",
            "names": KNEES, "place": "a suburban supermarket parking lot on a clear day", "dress": LOT + ", under a blue sky with a few soft clouds"},
    "O-4": {"keep": f"{CAR_IN}; for the first second and a half, still in view ahead, {MART_FRONT} with the parked cars and the two small shoppers at its entrance "
                    "(two real people, a blue top and an orange top, tiny and far away); then through the right side window: the dark side mirror with its glass, "
                    "the window sill along the bottom, a tall lamp post, the empty parking bay next to the viewer's car with its white lines and yellow wheel stops, "
                    "one red station wagon parked side-on beyond that bay, a dark grey sedan and a red car parked farther back on the left, a low dark-green hedge "
                    "behind them, and the cat",
            "names": KNEES + " No hands or arms appear anywhere in this shot.",
            "place": "a suburban supermarket parking lot on a clear day",
            "dress": LOT.replace("low buildings and soft hills far away", "a few tall apartment blocks far away, pale and hazy in the distance") + ", under a blue sky with a few soft clouds"},
    # 12/13 렌더와 대조: 친구는 민트 기둥이 아니라 남색 티의 사람 모양, 트렁크는 2.7초에 한 프레임 만에 닫힘(렌더가 바꿔치기) → 닫는 동작을 문장으로,
    #   손은 11초부터만 보임, 회색 덩어리 = 길 건너 건물, 왼쪽 위 어두운 것 = 나무, 오른쪽 주황 띠 벽 = 마트 옆면, 오른쪽 어두운 상자 = 주차된 차
    "K3-1b": {"keep": "the white car (first its back with the tailgate lifted open and the trunk full of luggage: cream, pink and brown boxes and a red cooler; "
                      "then its right side and its open front passenger door with the dark navy seat and door panel inside), the friend at the trunk, "
                      "and the shopping basket in front of the viewer (a terracotta-orange basket with one arched handle, holding leafy green vegetables)",
              "names": "The flat grey blocks behind the car are mid-rise buildings across the street. The dark shapes at the top-left are tall trees in shadow. "
                       "The pale wall with an orange band at the right edge is the side of the mart. The dark boxy shape on the right is a dark parked car. "
                       "The flat peach color is a sunset sky.",
              "people": ["The human-shaped figure in a navy T-shirt at the open trunk, on the left of the frame from the start until about 2.7 s, is the friend Minsu "
                         "(young man, short black hair, navy T-shirt, dark trousers); {minsu} shows only how he looks. Draw him as a real, natural-looking person, "
                         "seen from behind and from the side, exactly as large as the figure in @Video1. Nobody else appears in this shot; after he walks out of "
                         "the frame, no person is in view."],
              "hands": "The viewer's own hands stay below the bottom edge of the frame for the whole shot: no hands or arms are visible, only the basket's "
                       "arched handle and the tops of the vegetables.",
              "place": "the same supermarket parking lot at sunset",
              "dress": LOT.replace("low buildings and soft hills far away", "buildings across the street with a few lit windows")
                       + "; low golden sunlight, long warm shadows, a golden rim of light on the cars and trees, a peach-pink sky with thin clouds"},
    # 12/13 K3-1c: K3-1b와 이어지는 뒷부분. 이음매(문 앞에 선 순간)를 맞추려고 K3-1b 결과의 마지막 프레임을 참고 그림(prev_k31b)으로 넣음.
    #   참고: 12/11 K0h-1 v2(Flash)에서 end_image를 렌더와 같이 넣자 끝 그림으로 달려가 카메라 경로를 무시함. start_image + 2.5는 12/13이 처음
    #   렌더의 흠: 차 안에서 앞유리 너머로 차 바깥 껍데기(TRUNK_side2)가 흰 덩어리로 보임 → '앞에 주차된 흰 승합차'로 이름 붙임
    "K3-1c": {"keep": f"the white car and its open front passenger door, {BASKET}, "
                      f"and, once the viewer is inside, {CAR_IN}",
              # 12/13 뽑기 직전 다시 확인(사용자: "다른 프롬프트 걸리는 건 없어?")에서 찾은 부딪힘 3개를 고침:
              #   ① 스타일 기준이 둘(스타일 카드 vs 시작 그림) → 시작 그림이 우선 ② '다시 안 나오는 곳이니 풍부하게 꾸며라' vs '시작 그림의 모습을 유지' → 차 밖은 더하지 않음
              #   ③ 앞유리 너머 흰 덩어리를 '흰 승합차'라고 하면 시작 그림의 바깥(앞에 회색 차 + 화단)과 어긋남 → 시작 그림에 있는 것으로
              "names": "This video continues another shot without a cut: the given start image is that shot's last frame and is exactly the first frame of "
                       "this video. The start image is the final look of everything it shows (the white car with its navy door, the wooden planter with a hedge "
                       "and the small grey car on the right, the trees, the buildings and the sunset light): keep all of it unchanged to the end, and add nothing "
                       "new outside the car. Where the start image and {style} differ, the start image wins; {style} guides only the surfaces the start image does "
                       "not show. From that first frame on, the camera and the timing follow @Video1 exactly: the start image fixes only how things look, never "
                       "how the camera moves. Later, from inside the car, the windows show only that same world: the pale blocky shapes outside "
                       "stand for the parked cars, the planter, the trees and the buildings of the start image.",
              "dress_text": "DRESS UP only what the start image does not show. Inside the car: real materials on the seats, the dashboard and the door panels, "
                            "soft warm sunset light falling through the windows onto the seats and the basket. Through the windows from inside: the same parking "
                            "lot at sunset as in the start image. Every detail stays fixed to the world (it only slides past because the camera moves) and never covers the things listed under "
                            "KEEP. Never add people, animals, moving vehicles or readable text.",
              "start": "prev_k31b",   # 12/13 사용자: "기왕이면 이어지면 좋겠는데" → 시작 그림으로 (2.5 + start_image는 처음 해 봄. 카메라를 무시하면 참고 그림 방식으로)
              # 12/13 v2 (사용자: "손과 다리가 렌더 그대로 나와서 좀 아쉬워", "탈 때 옆으로 그대로 타는 것도"): 렌더의 팔 · 손 · 다리는 자리만 알려 주는 대역이고
              #   자세 · 움직임은 진짜 사람처럼. 타는 구간(3.5~6초)만 카메라에 고개 숙임 · 앉는 흔들림을 허용
              "hands": "The viewer's arms, hands and legs in @Video1 are stiff stand-ins: they show only roughly where the body is, never how it is posed or "
                       "how it moves. Draw a real person's body and let it move with weight and small adjustments, as the action describes: hands as in "
                       "{hand} (five fingers, natural skin, grey hoodie cuffs), legs in dark navy trousers with the knees slightly apart. The hands are below "
                       "the frame until about 3.5 s. Never a flat block shape, never a third hand. One exception to the camera rule: between 3.5 and 6 s "
                       "@Video1 glides in like a machine; keep its path and timing but add the head motion of a real person getting into a car (a dip under "
                       "the roof edge, a drop and a small settle into the seat). By 6 s the view matches @Video1 again.",
              "place": "the same supermarket parking lot at sunset, seen first from outside the car and then through its windows",
              "dress": "sun-worn asphalt with painted white bay lines; real trees with layered leaves; a wooden planter with a trimmed hedge; parked cars with real "
                       "paint, glass reflections and wheels; buildings across the street with a few lit windows; low golden sunlight, long warm shadows, "
                       "a peach-pink sky with thin clouds; inside the car, soft warm light falling through the windows onto the seats and the basket"},
    # 12/13 K3-2+K3-2s: 렌더와 대조해 다시 씀. 손은 처음(0~1초)과 끝(11.5초~)에만 보임, 옆 창의 보라색 띠는 문턱이 아니라 도로(CAR_road),
    #   앞을 볼 때(8초~) 앞유리 너머는 어두운 소나무 숲. 카메라가 도는 시각은 렌더의 프레임 차이로 잼(0.75~2초, 6.5~8.3초, 11.2~12.5초)
    "K3-2": {"keep": "the car interior (the same car as in the start image); the passenger door with its window switches, the side window and the car's "
                     "own side mirror outside it; the windshield, the dashboard, the rear-view mirror and the steering wheel at the left edge; the shopping "
                     "basket on the viewer's lap; the viewer's knees in dark navy trousers",
             "start": "prev_k31c",   # 12/13 K3-1c에서 시작 그림 + 렌더가 잘 됨(카메라가 렌더를 따라감). K3-1c의 끝과 이 컷의 첫 화면이 같은 구도(바구니 · 무릎의 손)
             "names": "This video continues another shot: the given start image is that shot's last frame and is exactly the first frame of this video. It is "
                      "the final look of the basket and what is in it, the viewer's hands, sleeves and trousers, the seat, the gear stick and every part of the "
                      "car interior: keep these unchanged and do not dress them up. Where the start image and {style} differ, the start image wins. Time has "
                      "passed since that frame: the car is now driving and it is dusk outside. From the first frame on, the camera and the timing follow "
                      "@Video1 exactly. Through the side window: the pale rectangle at the lower left is the car's own side mirror, fixed to the door (it moves with the "
                      "car, never with the scenery); the flat purple-grey band along the bottom of the window is the road surface beside the car, with a low steel guardrail on it; "
                      "the dark triangles are pine trees, the thin dark verticals are lamp posts, the dark slanted shape far away is a line of hills, and the "
                      "flat color bands are the sunset sky. In the view ahead (from about 8 s): the dark mass beyond the windshield is a pine forest along the "
                      "road ahead under a night-blue sky with a few stars, the thin orange strip low on the left is the last sunset glow between the trunks, "
                      "the small yellow bars are street lamps, and the orange bands at the right edge are the sunset seen through the side window.",
             # 12/13 사용자: "손과 다리가 렌더 그대로 나와서 좀 아쉬워" → 끝의 손은 렌더의 대역 자세가 아니라 힘을 뺀 진짜 손으로
             "hands": "The viewer's hands are seen only twice, on the thighs just below the basket: for the first second (as in the start image) and again "
                      "from about 11.5 s to the end. They look as in {hand} (five fingers, natural skin, grey hoodie cuffs). The hands in @Video1 are stiff "
                      "stand-ins: at the end draw a real person's resting hands, loose, fingers slightly curled, not placed side by side like a pair. "
                      "Between those two moments no hand or arm is in the frame.",
             "place": "a quiet country road through pine woods at dusk, seen from a moving car",
             "dress": "pine trunks with rough bark and layered dark branches at different distances, a steel guardrail with small reflectors, "
                      "street lamps with a warm glow, hazy hills far away, thin clouds lit pink and orange from below; "
                      "all of it streams past smoothly from front to back at driving speed, near things fast and far things slowly"},
    # 12/13 K4-1+K4-2 v2: 차에 타는 영상(K3-1b)처럼 "지킬 것 + 꾸밀 것"으로. v1은 "faithful"(렌더 그대로)로 묶어 평평한 저폴리로 나옴
    #   (사용자: "전체적으로 안 꾸며진 것 같아. 고정했어?", "차 탈 때 영상은 프롬프트로 한 거 아니야? 그런 식으로 프롬프팅하는 게 낫지 않아?").
    #   캠핑장은 뒤 컷에도 나오므로 물체는 더하지 않고 표면 · 빛 · 먼 배경만 꾸밈. 뒤 컷은 이 결과의 끝 프레임을 시작 그림으로 이어 받음.
    #   사람은 기둥 렌더(blender_pillars.py: 민수 파랑 · B 연두 · C 빨강 · 이웃 옅은 하늘색). 민수는 처음부터 앞에서 걷고 있음(초속 1.2m쯤).
    # 12/13 밤 (사용자: "앞 영상부터 시작 프레임을 이용해서 쭉쭉 뽑을 수 있도록"): 차에서 내리는 영상 결과의 끝 프레임을 시작 그림으로.
    #   K3-1c · K3-2처럼 "시작 그림이 최종 모습, 꾸미기는 시작 그림에 없는 것만". 민수는 두 영상에서 같은 길 · 같은 속도로 이어 걸음(초속 1.23m).
    "K4-1": {"light": "night; warm orange light from the bulbs, the glowing tent, the lanterns and the fire against deep blue shadows",
             "start": "prev_k33", "big": ["minsu", "friend_b", "friend_c"],
             "keep": "every object and every person named below",
             "names": "This video continues another shot without a cut: the given start image is that shot's last frame and is exactly the first frame of "
                      "this video. The start image is the final look of everything it shows (the sign, the ground, the pines, the sky, the lit site "
                      "and the friend): keep it unchanged, and give everything that comes into view later the same look. Where "
                      "the start image and {style} differ, the start image wins. From the first frame on, the camera and the timing follow @Video1 exactly: "
                      "the start image fixes only how things look, never how the camera moves. In @Video1: on the left at the start, the wooden entrance sign "
                      "with a small pale yellow lamp hanging under the right end of its roof, passed close at about 2 s. The viewer's site: an orange dome tent "
                      "glowing from inside under a beige tarp, a string of bulbs, a folding counter with a green camp stove, tan folding chairs and one navy "
                      "chair, a tan cooler, a green backpack, a low slatted table (cloth bag, green pot, bowls, cups, a phone face down), a round charcoal grill (glowing coals, "
                      "empty grate, tongs on it), a fire bowl with a live flame, a chopping block with an axe, stacked firewood. The wavy grey line is smoke.",
             "dress_text": "DRESS UP only what the start image shows small or not at all, in the same look: packed earth with small stones and pine needles; "
                      "tent fabric with seams and guy lines; a canvas tarp; a warm halo around every bulb "
                      "and lantern; real wood grain on the table and the firewood; firelight on the things near "
                      "the fire. Add no new objects: this place returns in later shots. The picture never jumps to a view of {style}: the last second shows "
                      "the same place, people and empty grate as before.",
             "people": ["Simple faceless figures in @Video1 (a rounded body in one flat color, a ball head, no arms or legs) are stand-ins for real people; "
                        "the body color only tells them apart. Replace EVERY one with a real, natural-looking person with arms and legs at the same spot, as "
                        "tall as the figure, facing the same way, moving naturally the whole time. Nobody stands frozen or glides. No pillar may remain.",
                        "The blue figure walking a few steps ahead of the viewer from the first frame is the friend Minsu, the same young man as in the start "
                        "image (short black hair, navy T-shirt, dark trousers); {minsu} shows only how he looks. He keeps walking at the same easy pace with "
                        "clear, natural steps, arms swinging, to the counter in front of the tent, stops there with his back to the viewer and unpacks things.",
                        "The yellow-green figure at the right end of that counter is a friend (young woman, dark ponytail, olive-green T-shirt); "
                        "{friend_b} shows only how she looks. She prepares food and talks to Minsu.",
                        "The dark red figure farther right, beyond the firewood, is another friend (young man, dark red T-shirt); "
                        "{friend_c} shows only how he looks. He stays there, watching the fire.",
                        "The pale blue-white figures farther back are neighboring campers: small, simple, staying where they are, moving a little."],
             "hands": "The viewer's own hands, arms and legs are never in the frame, also while the viewer sits down."},
    # 12/13 밤 구울 때 + 이웃 보기 (고기를 한 줄씩 → 왼쪽 친구들 → 건너편 이웃 → 다시 그릴): 도착 영상 결과의 끝 프레임을 시작 그림으로.
    #   렌더와 대조: 오른손 하나만 보임(위에서 덮어 쥠, 엄지는 아래). 줄마다 화면 아래로 내려가 팩에서 다음 고기를 집어 옴(팩은 화면 밖).
    #   8초부터 손은 화면 아래에 있고 집게 끝만 화면 아래 가장자리에 보임. 이웃은 우리 장작 너머 텐트에 서 있음(불 가에 앉은 게 아님).
    "C0-1": {"light": "night; warm orange light from the glowing coals, the fire bowl, the bulbs and the tent against deep blue shadows",
             "start": "prev_k41", "big": ["minsu", "friend_b", "friend_c"],
             "keep": "every object and every person named below",
             "names": "This video continues another shot without a cut: the given start image is that shot's last frame and is exactly the first frame of "
                      "this video. The start image is the final look of everything it shows (the table, the grill, the tongs, the tent, the counter, the fire, "
                      "the people): keep all of it unchanged to the end, and give everything that "
                      "comes into view later the same look. Where the start image and {style} differ, the start image wins. From the first frame on, the camera "
                      "and the timing follow @Video1 exactly. In @Video1: the round charcoal grill in front of the viewer (glowing coals, a grate, the tongs "
                      "lying across it, exactly as in the start image), the low slatted table beside it (cloth bag, green pot, bowls, plates, cups, a phone face "
                      "down), the counter under the tarp, a lantern hanging on the tarp pole, the glowing tent, the fire bowl, the axe in a chopping block, the stacked firewood, folding chairs, "
                      "a green backpack at the lower left. The pink-and-white strips are thin slices of raw pork belly; the wavy grey line is smoke from the grill.",
             "dress_text": "DRESS UP only what the start image does not show, in the same look: the far tents, the pines and the sky when the viewer looks "
                      "toward the neighbors. The raw pork slices are glossy pink with white fat; once on the grate they start to sizzle and shrink a little, "
                      "with thin smoke. Add no new objects. The picture never jumps to a view of "
                      "{style}.",
             "people": ["Simple faceless figures in @Video1 (a rounded body in one flat color, a ball head, no arms or legs) are stand-ins for real people; "
                        "the body color only tells them apart. Replace EVERY one with a real, natural-looking person with arms and legs at the same spot, as "
                        "tall as the figure, facing the same way, moving naturally the whole time, the same people as in the start image. Nobody stands "
                        "frozen or glides. No pillar may remain.",
                        "The blue figure at the counter on the left is the friend Minsu (short black hair, navy T-shirt); {minsu} shows only how he looks. "
                        "He unpacks food, now and then looking over.",
                        "The yellow-green figure beside him is a friend (young woman, dark ponytail, olive-green T-shirt); {friend_b} shows only how she "
                        "looks. She helps him unpack, then prepares food.",
                        "The dark red figure beyond the firewood is another friend (young man, dark red T-shirt); {friend_c} shows only how he looks. He "
                        "watches the fire.",
                        "The pale blue-white figures farther back at the tents are a neighboring family at their own site: small, simple, staying "
                        "where they are, moving a little."],
             "hands": "@Video1 has no hand: the tongs move there on their own. Draw the viewer's own right hand holding them (as in {hand}: five "
                      "fingers, natural skin, grey hoodie cuff), relaxed and natural, from the lower right, moving the tongs along the same path. "
                      "It picks them up from the grill at about 2 s. Between slices hand and tongs go below the frame to take the next slice "
                      "from the meat pack (never in view) and come back with it. After the last slice (about 9 s) hand and tongs go down below "
                      "the frame and stay out of view to the end. Never a left hand, never a second pair of tongs."},
    # 12/13 불 소리 선택지: 갈림길 화면(고기 굽는 영상 마지막 프레임)에서 시작, 앉은 채 고개를 조금 오른쪽 화로대로 돌리고 살짝 기울임. 확대(빠져드는 느낌)는 편집에서.
    # 12/13 고기 굽는 영상 뒷부분 다시 뽑기(8.9초~끝): 1차의 이웃이 렌더 기둥 그대로였음. 원래 214번째 프레임을 시작 그림으로(사람이 화면 밖이라 이음새에 기둥이 없음).
    #   이웃은 사람마다 진짜 사람 + 동작(불 소리 영상 2차에서 통한 방식), 이웃 엄마 · 딸은 시트도 넣음(옆 가족을 오래 보는 영상과 맞춤).
    "C0-1t": {"light": "night; warm orange light from the glowing coals, the fire bowl, the bulbs and the tents against deep blue shadows",
             "start": "grill_f214", "big": ["minsu", "friend_b", "friend_c", "nfam0_adult", "nfam0_kid", "nfam1_dad", "nfam1_mom", "nfam1_kid"],
             "keep": "every object and every person named below",
             "names": "This video continues another shot without a cut: the given start image is that shot's frame and is exactly the first frame of this "
                      "video. Keep the look of everything in it (the grill with four pork slices, the table, the fire bowl, the firewood, the chairs) unchanged "
                      "to the end. Where the start image and {style} differ, the start image wins. From the first frame on, the camera and the timing follow "
                      "@Video1 exactly. In @Video1: the round charcoal grill in front of the viewer with four pork slices on the grate, the low slatted table "
                      "beside it (cloth bag, green pot, bowls, plates, cups, a phone face down), the counter under the orange tarp, a lantern hanging on the "
                      "tarp pole, a string of bulbs on thin poles, the glowing dome tents (more come into view on the right), the fire bowl with its flames, "
                      "the axe in a chopping block, the stacked firewood, folding chairs, a green backpack at the lower left. The wavy grey line is smoke "
                      "from the grill.",
             "dress_text": "Everything that comes into view above the start image (the tarp, the counter, the tents, the bulbs, the pines, the night sky and "
                      "the people) has the same look as the start image: smooth stylized 3D, warm light. The pork keeps sizzling with thin smoke; the "
                      "flames in the fire bowl flicker. Add no new objects. The picture never jumps to a view of {style}.",
             "people": ["Simple faceless figures in @Video1 (a rounded body in one flat color, a ball head, no arms or legs) are stand-ins for real people; "
                        "the body color only tells them apart. Replace EVERY one, also the small far ones, with a real, natural-looking person with arms, "
                        "legs, a face and clothes at the same spot, as tall as the figure, facing the same way, clearly a person whenever in view and "
                        "always doing something. Nobody stands frozen or glides. No pillar, cylinder or ball-headed shape may remain anywhere.",
                        "The blue figure at the counter on the left is the friend Minsu (short black hair, navy T-shirt); {minsu} shows only how he looks. "
                        "He takes food out of the bag and hands a pack to the woman beside him.",
                        "The yellow-green figure beside him is a friend (young woman, dark ponytail, olive-green T-shirt); {friend_b} shows only how she "
                        "looks. She takes the pack from him, opens it and talks to him.",
                        "The dark red figure beyond the firewood is another friend (young man, dark red T-shirt); {friend_c} shows only how he looks. He "
                        "stays at that spot but keeps moving: holds his hands out to warm them at the fire, shifts his weight, glances around and "
                        "says a word to the neighbors beside him.",
                        "Beside the friend is a neighboring family: the teal figure left of him is a woman ({nfam0_adult}) at their camp table, talking "
                        "and pouring a drink; the purple figure right of him is her daughter ({nfam0_kid}). In the start image she is the girl in the light "
                        "grey T-shirt seen from behind at the top edge; when the view lifts she is that same whole girl, half-turned, pointing at the fire. "
                        "The small figures at the far tents are another family: the brown figure is the father ({nfam1_dad}), who stands and stretches; "
                        "the mauve figure is the mother ({nfam1_mom}), standing by their table; the short blue figure is their son ({nfam1_kid}), "
                        "walking a few steps. Each sheet shows only how that person looks."],
             "hands": "The viewer's own hands, arms and legs and the tongs are never in the frame: the tongs were already put down below the frame."},
    "C1-1": {"light": "night; warm orange light from the fire bowl, the glowing coals, the bulbs and the tents against deep blue shadows",
             "start": "hub_camp", "big": ["minsu", "friend_b", "friend_c", "nfam0_adult", "nfam0_kid", "nfam1_dad", "nfam1_mom", "nfam1_kid"],
             "keep": "every object and every person named below",
             "names": "This video continues another shot without a cut: the given start image is that shot's last frame and is exactly the first frame of "
                      "this video. The start image is the final look of everything it shows (the grill with the pork slices, the table, the counter, the tents, "
                      "the fire, the firewood, the people): keep all of it unchanged to the end. Where the start image and {style} differ, the start image wins. "
                      "From the first frame on, the camera and the timing follow @Video1 exactly. In @Video1: the round charcoal grill at the lower edge with "
                      "pork slices on the grate, the low slatted table beside it (cloth bag, green pot, bowls, plates, cups, a phone face down), the counter under "
                      "the tarp, a lantern hanging on the tarp pole, a string of bulbs on thin poles, the glowing tents (more of them come into view on the right), the fire bowl with its flames, the axe in a chopping block, the stacked "
                      "firewood, folding chairs, a green backpack at the lower left. The wavy grey line is smoke from the grill.",
             "dress_text": "DRESS UP only what the start image does not show, in the same look. The flames in the fire bowl move and flicker all the time; "
                      "the pork keeps sizzling with thin smoke. Add no new objects. The picture never jumps to a view of {style}. "
                      "No zoom: the picture only changes as much as the camera in @Video1 turns and leans.",
             "people": ["Simple faceless figures in @Video1 (a rounded body in one flat color, a ball head, no arms or legs) are stand-ins for real people; "
                        "the body color only tells them apart. Replace EVERY one, also the small far ones, with a real, natural-looking person with arms, "
                        "legs, a face and clothes at the same spot, as tall as the figure, facing the same way, clearly a person from the first second to the "
                        "end and always doing something. Nobody stands frozen or glides. No pillar, cylinder or ball-headed shape may remain anywhere.",
                        "The blue figure at the counter on the left is the friend Minsu (short black hair, navy T-shirt); {minsu} shows only how he looks. "
                        "He takes food out of the bag and hands a pack to the woman beside him; as the view turns right he leaves the frame on the left.",
                        "The yellow-green figure beside him is a friend (young woman, dark ponytail, olive-green T-shirt); {friend_b} shows only how she "
                        "looks. She takes the pack from him, opens it and talks to him.",
                        "The dark red figure beyond the firewood is another friend (young man, dark red T-shirt); {friend_c} shows only how he looks. He "
                        "stays at that spot but keeps moving: holds his hands out to warm them at the fire, shifts his weight, glances around, says a word "
                        "to the neighbors beside him.",
                        "Beside the friend is a neighboring family: the teal figure left of him is a woman ({nfam0_adult}) at their camp table; she may step out "
                        "from behind him in the first second, then talks and pours a drink. The purple figure right of him is her daughter ({nfam0_kid}), "
                        "the girl in the light grey T-shirt already real in the start image; she fidgets and points at the fire. The small figures at the far "
                        "tents are another family: the brown figure is the father ({nfam1_dad}), who stands and stretches; the mauve figure is the mother "
                        "({nfam1_mom}), standing by their table; the short blue figure is their son ({nfam1_kid}), walking a few steps. Each sheet shows only "
                        "how that person looks."],
             "hands": "The viewer's own hands, arms and legs are never in the frame."},
    "K3-3": {"light": "night; the inside of the car is dim and cool, the campsite glows warm orange (bulbs, tents lit from inside, lanterns, a fire) against deep blue shadows",
             "big": ["minsu"],
             "keep": "the car interior, the same car as in the shot before: light grey pillars and roof lining, a two-tone dashboard (dark top, grey-beige "
                     "face with round gauges behind the wheel, slatted vents, small red buttons), a dark grey steering wheel, dark navy door panels; the white "
                     "car itself; the friend; the campsite entrance",
             "names": "The pale strips along the bottom of the windshield are the car's white bonnet; the dark block at the top is the rear-view mirror; the white "
                      "shape right of the windshield pillar is the passenger door's white frame; the flat dark oval low on the dashboard is the closed glove box, "
                      "and nothing rests on it. The driver's seat on the left is empty, its door closed. The passenger door (white outside, a navy "
                      "panel inside) swings open at about 4.3 s and stays open; later its white top corner and then the car's white front corner pass at "
                      "the lower left. The entrance: a wooden sign on two posts under a small roof "
                      "(cut-out tent, pine tree, campfire and arrow, no letters, a small lamp at its right end), a low wooden rail fence to its right, and behind "
                      "them the lit site: an orange dome tent under a beige tarp, a string of bulbs, a counter, chairs, a campfire, firewood, more glowing tents.",
             "dress_text": "DRESS UP the surfaces, the light and the far background: the flat colors of @Video1 are placeholders for a real car at a real forest "
                      "campsite at night. Make it rich, not plain: in the car, a warm orange glow on "
                      "the dashboard; outside, packed earth and gravel with small stones and tufts of grass; real wood grain on the sign and the fence; tents glowing from inside, a warm halo around every bulb and lantern; tall layered pines "
                      "fading into blue haze. Add no new objects: this place returns in later shots. "
                      "The picture never jumps to a view of {style}: the last second shows the same place, the same sign and the friend walking ahead.",
             "people": ["Simple faceless figures in @Video1 (a rounded body in one flat color, a ball head, no arms or legs) are stand-ins for real people; "
                        "the body color only tells them apart. Replace EVERY one with a real, natural-looking person with arms and legs at the same spot, as "
                        "tall as the figure, facing the same way, moving naturally. Nobody stands frozen or glides. No pillar may remain.",
                        "The blue figure is the friend Minsu (young man, short black hair, navy T-shirt, dark trousers); {minsu} shows only how he looks. He has "
                        "already got out of the car. He walks at an easy pace with clear, natural steps, arms swinging; in the last frame he is still walking "
                        "away, seen from behind.",
                        "The tiny figures far ahead at the lit site are the other friends and neighboring campers: simple, staying where they are, moving a little."],
             "hands": "The viewer's own hands, arms, legs and feet are never in the frame, even while climbing out."},
}


# 12/13: 갈림길 화면에서 시작하는 선택지 영상들. 불 소리(C1-1)와 같은 장면 설명을 쓰고, 사람 문장 · 행동만 바꿈
_HUB_PEOPLE0 = ("Simple faceless figures in @Video1 (a rounded body in one flat color, a ball head, no arms or legs) are stand-ins for real people; "
                "the body color only tells them apart. Replace EVERY one, also the small far ones, with a real, natural-looking person with arms, "
                "legs, a face and clothes at the same spot, as tall as the figure, facing the same way, clearly a person from the first second to the "
                "end and always doing something. Nobody stands frozen or glides. No pillar, cylinder or ball-headed shape may remain anywhere.")
_MINSU = "The blue figure at the counter on the left is the friend Minsu (short black hair, navy T-shirt); {minsu} shows only how he looks. "
_FB = "The yellow-green figure beside him is a friend (young woman, dark ponytail, olive-green T-shirt); {friend_b} shows only how she looks. "
_FC = "The dark red figure beyond the firewood is another friend (young man, dark red T-shirt); {friend_c} shows only how he looks. "
_NF0 = ("Beside him is a neighboring family: the teal figure left of him is a woman ({nfam0_adult}) at their camp table, and the purple figure right of "
        "him is her daughter ({nfam0_kid}), the girl in the light grey T-shirt already real in the start image. ")
_NF1 = ("The small figures at the far tents are another family: the brown figure is the father ({nfam1_dad}), the mauve figure is the mother "
        "({nfam1_mom}), the short blue figure is their son ({nfam1_kid}). ")
_SHEETS_ONLY = "Each sheet shows only how that person looks."
_HUB_NAMES = ENV["C1-1"]["names"] + (" The two thin pale strips on the ground at the lower right beside the grill are only marks of the blockout: "
                                     "draw plain ground there, as in the start image.")
def _hub(people, big, dress_extra=""):
    return {"light": ENV["C1-1"]["light"], "start": "hub_camp", "big": big, "keep": ENV["C1-1"]["keep"], "names": _HUB_NAMES,
            "dress_text": "DRESS UP only what the start image does not show, in the same look. The flames in the fire bowl move and flicker all the time; "
                          "the pork keeps sizzling with thin smoke. Add no new objects. The picture never jumps to a view of {style}. "
                          "No zoom: the picture only changes as much as the camera in @Video1 turns." + dress_extra,
            "people": [_HUB_PEOPLE0] + people,
            "hands": "The viewer's own hands, arms and legs and the tongs are never in the frame."}
_NEAR5 = ["minsu", "friend_b", "friend_c", "nfam0_adult", "nfam0_kid"]
_ALL8 = _NEAR5 + ["nfam1_dad", "nfam1_mom", "nfam1_kid"]
ENV["C2b-1"] = _hub([
    _MINSU + "He is laughing hard at something she says, bending over a little, slapping the counter, then wiping his eyes.",
    _FB + "She laughs out loud with him, holding up a funny-shaped snack pack, shaking with laughter.",
    _FC + "He stays by the firewood, smiling and warming his hands. " + _NF0 + "The woman talks with him; the girl plays beside her. " + _SHEETS_ONLY], _NEAR5)
ENV["C1b-1"] = _hub([
    _MINSU + "He works at the counter, sorting food. " + _FB + "She helps him and talks.",
    _FC + "He stands by the firewood, warming his hands, then glances at the axe. " + _NF0 + "The woman pours a drink; the girl points at the fire. "
    + _NF1 + "The father stands and stretches; the mother stands by their table; the son walks a few steps. " + _SHEETS_ONLY], _ALL8)
ENV["C2-1"] = _hub([
    _MINSU + "He works at the counter, taking food out of the bag. " + _FB + "She takes the packs from him and talks to him.",
    _FC + "He stays by the firewood, warming his hands. " + _NF0 + "The woman talks and pours a drink; the girl fidgets beside her. " + _SHEETS_ONLY], _NEAR5)
NOHANDS |= {"C2b-1", "C1b-1", "C2-1"}

_BASIC5 = [_MINSU + "He works at the counter, taking food out of the bag. " + _FB + "She takes the packs from him and talks to him.",
           _FC + "He stays by the firewood, warming his hands. " + _NF0 + "The woman talks and pours a drink; the girl fidgets beside her. " + _SHEETS_ONLY]
_SKY = (" When the view lifts to the sky: a deep blue night sky with many tiny soft round stars fixed in place and dark pine tops at the lower edge. "
        "The stars never move by themselves; they only slide with the camera. The only smoke is a faint, see-through grey wisp rising from the grill "
        "that thins out and fades away as it rises; never a solid band, ribbon or stripe across the sky.")
ENV["C4-1"] = _hub(_BASIC5, _NEAR5, _SKY)   # 12/13 v1: 렌더의 평평한 연기 띠가 하늘에 갈색 띠로 남음 → 렌더에서 하늘 위 연기를 지우고(erase_sky_smoke.py) 문장도 바꿈
ENV["C4-1"]["names"] = _HUB_NAMES.replace(" The wavy grey line is smoke from the grill.", "")
NOHANDS |= {"C4-1"}

# 12/13: 폰을 내리는 영상(CA-4r)은 렌더를 거꾸로 돌려 갈림길 화면에서 시작해 폰을 드는 영상으로 뽑고, 편집에서 다시 뒤집음 (끝이 갈림길 그림과 똑같아짐)
ENV["CA-4r"] = _hub([
    _MINSU + "He stands at the counter, talking quietly with her and nodding.",
    _FB + "She stands beside him, talking and smiling.",
    _FC + "He stands by the firewood, warming his hands. " + _NF0 + "The woman sits at her table, talking; the girl stands beside her. " + _SHEETS_ONLY], _NEAR5)
ENV["CA-4r"]["names"] = _HUB_NAMES + (" The tall white rectangle that rises into the bottom of the frame is the viewer's own phone, upright, screen toward the viewer. "
    "The orange strip at the lower right edge is the armrest of the viewer's camping chair.")
ENV["CA-4r"]["hands"] = ("The phone is in the viewer's right hand: a natural hand gripping it from below, grey hoodie cuff at the bottom edge; {hand} "
    "shows only the viewer's hands. The screen is one plain, softly lit dark color with nothing on it. Nothing else of the viewer's body is in view.")

ENV["C4-2"] = {"light": "night; a deep blue starry sky, the faint warm glow of the campsite far below the frame", "start": "sky_f71", "big": [],
    "keep": "the night sky and its stars",
    "names": ("This video continues another shot without a cut: the given start image is that shot's frame and is exactly the first frame of this video; "
              "keep its look (the deep blue sky, the tiny soft round stars, the faint see-through wisp of smoke) to the end. @Video1 shows only the night sky "
              "with stars; the viewer is looking straight up."),
    "dress_text": ("The stars stay fixed in the sky and only slide very slightly with the camera; some twinkle softly. The faint grey wisp of smoke from the "
                   "grill below drifts slowly and fades; it is never a solid band. Add nothing else: no moon, no clouds, no shooting stars, no planes."),
    "people": ["There are no people in this shot."],
    "hands": "The viewer's own hands, arms and legs are never in the frame."}
NOHANDS |= {"C4-2"}

ENV["CA-5"] = _hub([
    _MINSU + "He unpacks food and talks with her; at the end, when the viewer comes close, he glances over and keeps working.",
    _FB + "She sorts packs beside him; at the end she looks up at the viewer and smiles.",
    _FC + "He stands by the firewood, warming his hands. " + _NF0 + "The woman talks and pours a drink; the girl fidgets beside her. " + _SHEETS_ONLY], _NEAR5)
ENV["CA-5"]["names"] = _HUB_NAMES + (" The orange shape at the lower left is the viewer's chair armrest. On the counter the grey-green box is the food bag "
    "and the small dark block in front of it is a little portable speaker.")
NOHANDS |= {"CA-5"}

ENV["CA-6"] = _hub([
    _MINSU + "He unpacks food at the counter and talks with her, a little stiff and quiet; near the end, when the viewer looks over, he keeps his eyes on the food.",
    _FB + "She sorts packs beside him and talks quietly with him; near the end she glances at the viewer for a moment, then looks back down.",
    _FC + "He stands by the firewood, warming his hands. " + _NF0 + "The woman talks and pours a drink; the girl fidgets beside her. " + _SHEETS_ONLY], _NEAR5)
ENV["CA-6"]["people"][0] = ("From the very first frame, every person in the start image is there exactly as in it (Minsu and the friend at the counter, "
    "the friend in red and the girl by the firewood); nobody vanishes or fades in. " + ENV["CA-6"]["people"][0])
NOHANDS |= {"CA-6"}

ENV["C6b-1"] = _hub([
    _MINSU + "He unpacks food at the counter and talks with her; as the viewer walks up close at the end, he looks up at the viewer.",
    _FB + "She sorts packs beside him; at the end she glances at the viewer.",
    _FC + "He stands by the firewood, warming his hands. " + _NF0 + "The woman talks and pours a drink; the girl fidgets beside her. " + _SHEETS_ONLY], _NEAR5)
ENV["C6b-1"]["names"] = _HUB_NAMES + (" The thin grey and orange rods that slide across the lower right while the viewer stands up are only marks of the blockout: "
    "never draw them. On the counter the grey-green box is the food bag and the small dark block in front of it is a little portable speaker.")
NOHANDS |= {"C6b-1"}

ENV["CA-7"] = _hub([
    _MINSU + "He unpacks food at the counter and talks with her.",
    _FB + "She sorts packs beside him and talks with him.",
    _FC + "He stands by the firewood, warming his hands. " + _NF0 + "The woman talks and pours a drink; the girl fidgets beside her. " + _SHEETS_ONLY], _NEAR5)
ENV["CA-7"]["people"][0] = ("From the very first frame, every person in the start image is there exactly as in it (Minsu and the friend at the counter, "
    "the friend in red and the girl by the firewood); nobody vanishes or fades in. " + ENV["CA-7"]["people"][0])
ENV["CA-7"]["names"] = _HUB_NAMES + (" The dark grey strip that lies on the ground right of the grill when the viewer looks down is only a mark of the blockout: "
    "draw plain ground there. The orange strip at the lower right edge is the armrest of the viewer's camping chair.")
NOHANDS |= {"CA-7"}

# 12/13: 탄 고기 — 앞 컷에서 곧바로 이어지지 않음(깜빡임 · 정지 그림 뒤). 시작 그림 없이, 갈림길 그림을 '생김새만' 참고로
_BURNT_LOOK = ("{hub_camp} is a frame from an earlier shot from the same seat: use it ONLY for how this campsite and these people look (the table "
    "and what is on it, the tarp and counter, the tents, the fire bowl, the firewood, the lights, the clothes and faces), never for its framing or where the camera "
    "points. The pork in {hub_camp} is still raw and pink; that was earlier. Now it is burnt: never draw pink or raw pork. ")
_BURNT_NAMES = ("In @Video1: the round charcoal grill; the dark brown strips on its grate are the burnt pork slices; the low slatted table beside it (cloth bag, green pot, bowls, plates, cups, "
    "a phone face down), the tarp and the counter under it, the string of bulbs, the glowing orange tents, the fire bowl with its flames, the axe in a chopping "
    "block, the stacked firewood, folding chairs, a green backpack. The thin grey and orange strips on the ground right of the grill and the orange strip at the "
    "lower edge are only marks of the blockout: draw plain ground there, no tongs (the lower-edge strip may be the armrest of the viewer's chair).")
_BURNT_PORK = ("The pork slices on the grill are badly burnt from the first frame to the last: shrunken, curled, charred black and dark brown all over "
    "with no pink or white left, and a thick grey smoke curls up from them the whole time. ")
ENV["T-1"] = {"light": "night; warm orange light from the fire bowl, the glowing coals, the bulbs and the tents against deep blue shadows",
    "keep": "every object and every person named below", "big": ["friend_c", "nfam0_adult", "nfam0_kid", "friend_b"], "sheets": ["hub_camp"],
    "names": _BURNT_LOOK + _BURNT_NAMES,
    "dress_text": _BURNT_PORK + "The flames in the fire bowl flicker. Add no new objects. No zoom: the picture only changes as much as the camera in @Video1 turns.",
    "people": [_HUB_PEOPLE0,
        "The dark red figure by the firewood is the friend {friend_c} shows (young man, dark red T-shirt); he stands warming his hands at the fire. The teal figure "
        "left of him is a neighbor woman ({nfam0_adult}) and the purple figure right of him is her daughter ({nfam0_kid}); they chat by the fire. The small "
        "figures far away on the right are another family (a father, a mother and a small son), small and simple, moving about their tent. The yellow-green figure "
        "that comes in at the left edge at the end is the friend {friend_b} shows (young woman, dark ponytail, olive-green T-shirt), working at the counter. "
        "Each sheet shows only how that person looks."],
    "hands": "The viewer's own hands, arms and legs and the tongs are never in the frame."}
ENV["T-3"] = {"light": "night; warm orange light from the fire bowl, the glowing coals, the bulbs and the tents against deep blue shadows",
    "keep": "every object and every person named below", "big": ["friend_b", "minsu", "friend_c", "nfam0_adult", "nfam0_kid"], "sheets": ["hub_camp"],
    "names": _BURNT_LOOK + _BURNT_NAMES,
    "dress_text": _BURNT_PORK + "The flames in the fire bowl flicker. When the viewer looks up, the night sky has tiny soft round stars and only a faint, see-through "
        "grey wisp of smoke that fades as it rises, never a solid band. Add no new objects. No zoom: the picture only changes as much as the camera in @Video1 turns.",
    "people": [_HUB_PEOPLE0,
        "The yellow-green figure is the friend {friend_b} shows (young woman, dark ponytail, olive-green T-shirt). She leaves the counter on the left, walks "
        "straight to the viewer with a worried, slightly annoyed face, and stops very close, looking down at the viewer and saying something short. "
        "The blue figure at the counter is the friend Minsu ({minsu}, short black hair, navy T-shirt); he keeps working there and glances over. "
        "The dark red figure by the firewood is the friend {friend_c} shows (young man, dark red T-shirt); the teal figure beside him is a neighbor woman "
        "({nfam0_adult}) and the purple figure is her daughter ({nfam0_kid}); they chat by the fire. Each sheet shows only how that person looks."],
    "hands": "The viewer's own hands, arms and legs and the tongs are never in the frame."}
NOHANDS |= {"T-1", "T-3"}

# 12/13: 엔딩 — 밥을 다 먹은 뒤 테이블. 앞 컷에서 곧바로 이어지지 않음. 갈림길 그림은 사람 · 장소 '생김새만'
_END_LOOK = ("{hub_camp} is a frame from an earlier shot at this campsite: use it ONLY for how the place and these people look (the tents, the fire bowl, "
    "the firewood, the chairs, the lights, the clothes and faces), never for its framing, where the camera points or what is on the table: dinner is over now. ")
_END_NAMES = ("In @Video1: the low slatted wooden table right in front of the viewer after dinner: two plates with only a few leftover bits and a pair of "
    "chopsticks, empty bowls, a few paper cups, the cloth bag, a phone lying face down, small crumpled napkins; a folding camp chair across the table; the "
    "fire bowl with its flames, the axe in a chopping block, the stacked firewood, an empty folding chair, the glowing orange tents and dark pines behind; "
    "the side of the round charcoal grill at the right edge, now with no meat on it.")
def _end(extra_names="", people_extra="", hold=""):
    return {"light": "night; warm orange light from the fire bowl and the tents against deep blue shadows",
        "keep": "every object and every person named below", "big": ["friend_b", "minsu", "friend_c", "nfam0_adult"],
        "names": _END_NAMES + extra_names,
        "dress_text": ("The flames in the fire bowl flicker. Add no new objects. No zoom: the picture only changes as much as the camera in @Video1 moves. "
                       "The picture never cuts or jumps to another view: it stays on this table scene from the first frame to the last."),
        "people": [_HUB_PEOPLE0,
            "From the very first frame every figure is already a real person. The mint-green figure sitting in the chair across the table, turned toward the fire with the back of the head to the viewer, is the friend "
            "{friend_b} shows (young woman, dark ponytail, olive-green T-shirt); she sits relaxed, sipping from a cup and looking at the fire. The blue figure "
            "cut by the left edge is the friend Minsu ({minsu}, navy T-shirt), standing and stretching. The dark red figure at the right edge is the friend "
            "{friend_c} shows (dark red T-shirt), sitting by the firewood. The small teal figure far away by the firewood is a neighbor woman ({nfam0_adult}). "
            + people_extra + "Each sheet shows only how that person looks."],
        "hands": "The viewer's own hands, arms and legs are never in the frame."}
ENV["E1-1"] = _end()
ENV["E1-1d"] = _end(" The small grey can standing on the table is the drink can the viewer was drinking from.")
NOHANDS |= {"E1-1", "E1-1d"}

# 12/13: 엔딩 E2 · E3 · E5 — 그릴에 고기를 굽는 중. 시작 그림 · 갈림길 참고 그림 없음 (E1 1차에서 참고 그림으로 화면이 넘어감)
_GRILL_NAMES = ("In @Video1: the round charcoal grill right in front of the viewer with raw pink pork slices sizzling on the grate; the low slatted table "
    "beside it (cloth bag, green pot, bowls, plates, paper cups, a phone face down{table_extra}); the tarp and the counter under it with a cooler box, "
    "a lantern on the tarp pole, a string of bulbs; the glowing orange tents and dark pines; the fire bowl with its flames, the axe in a chopping block, the "
    "stacked firewood, folding chairs; a green backpack at the lower left. The orange strip at the lower left edge is the armrest of the viewer's chair.")
_GRILL_LOOK = ("{hub_camp} is a finished frame of this same campsite a moment earlier: every frame of the new video must look like it (real wood, "
    "metal, cloth, glowing coals, real people with faces, hair and clothes); the flat colors and pillar figures of @Video1 must not survive anywhere. "
    "Use {hub_camp} only for the look, never for its framing: the camera follows @Video1. ")
def _grill_end(table_extra, people, cast):
    return {"light": "night; warm orange light from the fire bowl, the glowing coals, the bulbs and the tents against deep blue shadows",
        "keep": "every object and every person named below", "big": cast, "sheets": ["hub_camp"],
        "names": _GRILL_LOOK + _GRILL_NAMES.format(table_extra=table_extra),
        "dress_text": ("The flames in the fire bowl flicker; the pork sizzles with thin smoke. Add no new objects. No zoom: the picture only changes as much as "
                       "the camera in @Video1 turns. The picture never cuts or jumps to another view. In the sky, only tiny soft round stars and at most a "
                       "faint see-through wisp of smoke, never a solid band."),
        "people": [_HUB_PEOPLE0, "From the very first frame every figure is already a real person. " + people + " Each sheet shows only how that person looks."],
        "hands": "The viewer's own hands, arms and legs and the tongs are never in the frame."}
_E2_PEOPLE = ("The mint-green figure sitting in the camp chair beside the table, turned away toward the fire, is the friend {friend_b} shows (young woman, "
    "dark ponytail, olive-green T-shirt); she sits relaxed with a cup. The blue figure standing at the counter under the tarp is the friend Minsu ({minsu}, "
    "navy T-shirt), sorting things there. The dark red figure by the firewood is the friend {friend_c} shows (dark red T-shirt); the teal figure beside him is "
    "a neighbor woman ({nfam0_adult}) and the purple figure is her daughter ({nfam0_kid}); they chat by the fire.")
ENV["E2-1"] = _grill_end(", a small orange snack packet", _E2_PEOPLE, ["friend_b", "minsu", "friend_c", "nfam0_adult", "nfam0_kid"])
ENV["E2-1b"] = _grill_end(", two tall beer cans with plain labels", _E2_PEOPLE, ["friend_b", "minsu", "friend_c", "nfam0_adult", "nfam0_kid"])
NOHANDS |= {"E2-1", "E2-1b"}

# 12/13: 그릴 앞 화면 — ChatGPT 시작 그림을 넣음 (시작 그림 없이 2번 탈락: 렌더가 그대로 · 친구 B와 이웃이 기둥)
def _grill_start(table_extra, start):
    e=_grill_end(table_extra, _E2_PEOPLE, ["friend_b", "minsu", "friend_c", "nfam0_adult", "nfam0_kid"])
    e["sheets"]=[]; e["start"]=start
    e["names"]=_GRILL_NAMES.format(table_extra=table_extra).replace("In @Video1: the round", "In @Video1, first exactly as in the start image: the round")
    e["people"]=[_HUB_PEOPLE0, "From the very first frame everyone is exactly as in the start image and stays a real person; nobody turns into a pillar "
                 "or a mannequin and nobody vanishes. " + _E2_PEOPLE + " Each sheet shows only how that person looks. Everyone's hands are natural "
                 "human hands with five fingers: the friend in the chair holds her paper cup with her fingers wrapped around it, Minsu's hands handle the "
                 "things on the counter, the people by the firewood gesture a little as they talk; no hand ever melts into a cup or an object."]
    return e
ENV["E2-1"] = _grill_start(", a small orange snack packet", "grill_start")
ENV["E2-1b"] = _grill_start(", two beer cans with an orange cat-face label", "grill_beer_start")

# 12/13: 엔딩 E4 — 앉아서 내 무릎을 내려다봄. 렌더는 가만히 있음(카메라 고정). 손은 렌더에 없고 문장으로 넣음, 다리 떨림도 문장으로
_LAP_NAMES = ("In @Video1 the viewer, sitting in a folding camp chair at night, looks straight down at the own lap: the two long navy shapes are the "
    "viewer's own thighs and knees in dark navy trousers, seen from above; the orange bars on both sides are the chair's wooden armrests on a black metal "
    "frame; the light orange patch between the thighs is the chair seat; beyond the knees the dark dirt ground with a crumpled paper napkin, the black legs of "
    "the camp table at the top and a grey-green backpack at the upper left. ")
_LAP_DRESS = ("The camera does not move at all, exactly like @Video1. Warm firelight flickers softly over the lap from the right. Add no new objects. "
    "Only the viewer's legs and hands and the friend's hand move as written below; everything else stays still.")
ENV["E4-0"] = {"light": "night; warm flickering firelight from the right against deep blue shadows", "keep": "the chair, the ground and the objects named below",
    "big": ["friend_b"],
    "names": _LAP_NAMES + "The mint-green shape inside the chair frame at the right edge is the knee and lap of the friend sitting in the next chair "
             "({friend_b} shows only how she looks: olive-green T-shirt, dark trousers); she sits still.",
    "dress_text": _LAP_DRESS.replace(" and the friend's hand", ""),
    "people": ["There are no other people in this shot; nobody walks by."],
    "hands": ("@Video1 has no hands: draw the viewer's own two hands resting on the knees from the first frame (as in {hand}: five fingers, natural skin, "
              "grey hoodie cuffs coming from the bottom edge), never a box or block shape. Restless all the time: the right knee bounces quickly up and down "
              "in small fast jiggles, and the fingers of both hands drum on the knees one after another. The legs stay in place; only small bounces.")}
ENV["E4-3"] = {"light": "night; warm flickering firelight from the right against deep blue shadows", "keep": "the chair, the ground and the objects named below",
    "big": ["friend_b"],
    "names": _LAP_NAMES + "The big mint-green shape at the right edge is the friend in the next chair leaning toward the viewer "
             "({friend_b} shows only how she looks: young woman, olive-green T-shirt); only her shoulder and arm are in the frame, never her face.",
    "dress_text": _LAP_DRESS,
    "people": ["There are no other people in this shot; nobody walks by."],
    "hands": ("@Video1 has no hands: draw the viewer's own two hands resting on the knees from the first frame (as in {hand}: five fingers, natural skin, "
              "grey hoodie cuffs coming from the bottom edge), never a box or block shape. 0-1 s: the right knee bounces quickly up and down in small fast "
              "jiggles and the fingers drum on the knees. At about 1 s the friend's left hand (slim, bare, olive-green sleeve) comes in from the right edge "
              "and rests gently on the viewer's right knee, pressing lightly; it stays there to the end. From then on the bouncing stops and the viewer's "
              "fingers go still: the legs rest calmly. Only one hand of the friend; it is clearly a different hand from the viewer's.")}

# 12/13: 엔딩 E6 — 저녁 뒤 테이블에서 시선이 접시 → 왼쪽 아래 가방 → 접시 → 바닥 얼룩. 시작 그림 = 기대기 3차 첫 프레임 (시작 그림 없이 하면 앉은 친구가 기둥으로 남음)
ENV["E6-1"] = _end(" At the lower left on the ground: a peach-colored cooler box with a tan lid and a dark handle, and a grey-green backpack. In front of the "
                   "table on the dirt: a dark red-brown stain of spilled sauce with a few small drops.")
ENV["E6-1"]["start"] = "e1_f0"
ENV["E6-1"]["people"][1] = ("From the very first frame everyone is exactly as in the start image and stays a real person; nobody vanishes, fades in or turns "
    "into a figure. " + ENV["E6-1"]["people"][1].replace("From the very first frame every figure is already a real person. ", "")
    .replace("standing and stretching", "standing and chatting"))
NOHANDS |= {"E6-1"}

# 12/13: 탄 고기 T-1b — 조리대 앞에서 돌아보니 내 자리 그릴에서 연기. 시작 그림 = 조리대 영상 마지막 프레임 (렌더 첫 프레임과 차이 2.0)
ENV["T-1b"] = {"light": "night; warm orange light from the tent, the lantern and the glowing coals against deep blue shadows", "start": "c6b_last",
    "keep": "every object and every person named below", "big": ["minsu", "friend_b"],
    "names": ("In @Video1: first the counter under the tarp exactly as in the start image (Minsu unpacking the cloth bag, the friend beside him, the glowing "
              "orange tent, the lantern on the tarp pole); then the viewer turns around to the right and looks down at the own seat a few steps away: the "
              "round charcoal grill, whose dark brown strips are the burnt pork slices, the low slatted table in front of it with a plate, paper cups and a red "
              "bowl, folding camp chairs, a peach cooler box at the lower right and the wooden fence behind."),
    "dress_text": ("The pork slices on the grill are badly burnt: shrunken, curled, charred black and dark brown all over with no pink left, and a thick grey "
                   "smoke rises from the grill the whole time it is in view. Add no new objects. No zoom: the picture only changes as much as the camera in "
                   "@Video1 turns. The picture never cuts or jumps to another view."),
    "people": ["From the very first frame Minsu and the friend at the counter are exactly as in the start image and stay real people; nobody vanishes. "
               "Minsu ({minsu}, navy T-shirt) keeps unpacking at the counter and the friend ({friend_b}, olive-green T-shirt) stands beside him; they slide "
               "out of the frame as the viewer turns. Each sheet shows only how that person looks. Nobody stands at the grill or the table."],
    "hands": "The viewer's own hands, arms and legs are never in the frame."}
NOHANDS |= {"T-1b"}

# 12/13: 탄 고기 T-1c — 스피커를 찾으러 간 조리대 앞에서 돌아봄. 시작 그림 = 스피커 영상 마지막 프레임 (렌더 첫 프레임과 차이 2.7)
#   T-1b 1차: 빨리 돌 때 위쪽 끝 장작 옆 사람들이 기둥으로 스침 → 그 사람들을 따로 적음
ENV["T-1c"] = dict(ENV["T-1b"], start="ca5_last", big=["minsu", "friend_b", "friend_c"],
    names=ENV["T-1b"]["names"].replace("(Minsu unpacking the cloth bag, the friend beside him,", "(Minsu unpacking the cloth bag, the small black speaker on the counter, the friend beside him,")
          .replace("then the viewer turns around", "then the viewer turns around past the fire bowl and the firewood").replace("the friend beside him", "the friend facing him"),
    people=[ENV["T-1b"]["people"][0] + " While the view sweeps past the fire bowl, the people standing by the firewood at the top edge are real people, never "
            "pillars: the friend in the dark red T-shirt ({friend_c}), a woman in teal and her small daughter in purple."])
NOHANDS |= {"T-1c"}

# 12/13: 엔딩 E5 (브레이크 고장) — 시작 그림은 ChatGPT. E5-1+E5-2: 그릴 앞 → 마지막에 라면 봉지를 들어 올림 (렌더에는 손 없음, 봉지만 떠오름)
ENV["E5-1"] = _grill_start(", an orange instant-noodle pack", "grill_start")
ENV["E5-1"]["hands"] = ("HANDS (read carefully). From 0 s to about 5.8 s no hand, no arm, no sleeve and no tongs are anywhere in the frame. "
    "@Video1 has no hands: at about 5.8 s the orange instant-noodle pack rises on its own from the bottom edge into the lower middle of the frame and then "
    "stays there, in front of the viewer's chest, to the end. That pack is held by the viewer's own TWO hands, which come up from the bottom edge together "
    "with it, as in {hand}: two adult hands with exactly five fingers each, natural warm skin, short clean nails, no ring, no watch, no bracelet, and the "
    "grey hoodie cuffs at the wrists, the forearms leaving the frame at the bottom edge. The left hand grips the left edge of the pack with the thumb on "
    "the front and four fingers behind it; the right hand pinches the top right corner of the pack between thumb and index finger, and from about 6.3 s "
    "it starts pulling that corner to tear the pack open a little, while the left hand holds the pack steady. The pack keeps its printed bowl-of-noodles "
    "picture facing the viewer, no readable text. The pack moves only together with the hands and never floats on its own; the hands never pass through "
    "it. Only these two hands: never a third hand, never a flat block, box or mitten shape, never fingers merging. The hands stay in the lower half of "
    "the frame and never cover the grill completely.")
ENV["E5-1b"] = _grill_start(", two beer cans with an orange cat-face label", "grill_beer_start")
NOHANDS |= {"E5-1b"}
# E5-2c: 냄비를 그릴에 올린 화면 (카메라 고정)
ENV["E5-2c"] = {"light": "night; warm orange light from the glowing coals, the fire bowl and the tents against deep blue shadows",
    "keep": "every object and every person named below", "big": ["friend_b", "friend_c", "nfam0_adult", "nfam0_kid"], "sheets": [], "start": "pot_start",
    "names": ("In @Video1, exactly as in the start image: the round grill right in front of the viewer with glowing coals; a big metal pot of water sits on "
              "the left half of the grate and the raw pork slices are pushed to the right half; behind it the low slatted table (cloth bag, paper cups, a "
              "phone face down), the friend's camp chair, the fire bowl with flames, the axe, the stacked firewood, folding chairs and the glowing tents."),
    "dress_text": ("The camera barely moves, exactly like @Video1. The coals glow and flicker, the water in the pot starts to steam faintly and the pork "
                   "sizzles. Add no new objects. No zoom. The picture never cuts or jumps to another view."),
    "people": [_HUB_PEOPLE0, "From the very first frame everyone is exactly as in the start image and stays a real person. The friend sitting in the chair "
               "behind the pot is the friend {friend_b} shows (dark ponytail, olive-green T-shirt); she turns her head a little toward the viewer as if "
               "saying something. By the firewood stand the friend {friend_c} shows (dark red T-shirt), a neighbor woman ({nfam0_adult}, short black bob, olive-green T-shirt, dark shorts) "
               "and her daughter ({nfam0_kid}, ponytail, dark grey T-shirt), chatting. Each sheet shows only how that person looks. Everyone's hands are natural "
               "human hands with five fingers; the friend's hands rest on the armrests or hold her paper cup with the fingers wrapped around it."],
    "hands": "The viewer's own hands, arms and legs and the tongs are never in the frame."}
NOHANDS |= {"E5-2c"}

# 12/13: 엔딩 E3 (다음, 다음!) — 라면 · 캔을 왼손에 든 채 친구에게 몸을 기울여 말을 시작, 이어서 고개만 모닥불 쪽으로.
#   렌더: 카메라 고침(한 번에 기울임 · 자리 고정) + 든 물건은 카메라에 붙음. 손은 렌더에 없음 → 손 문단을 길게
def _talk(item, item_short, start):
    hand = ("HANDS (read carefully). From the very first frame to the last, the viewer's own LEFT hand holds " + item + " in the lower left corner of "
        "the frame, exactly as in the start image: the hand comes in from the bottom left edge, the grey hoodie cuff at the wrist, the forearm leaving "
        "the frame at the bottom edge. It is one adult left hand as in {hand}, with exactly five fingers, natural warm skin, short clean nails, no ring, no watch: "
        "the thumb lies along the front of the " + item_short + " and the four fingers wrap around its back and side, gripping it firmly but relaxed. "
        "@Video1 has no hand: the " + item_short + " there sits still in the lower left corner and moves only with the view; keep it exactly there, "
        "held by that hand the whole time, upright, with its front picture facing the viewer. The hand and the " + item_short + " move together as one; "
        "the " + item_short + " never floats, never slides out of the hand, never turns around and never changes size. When the view leans forward "
        "(0.4-2 s) and when the head turns toward the fire (2.9-4.8 s), the hand and the " + item_short + " stay in the same place of the frame, as if the "
        "arm moves with the body. The right hand is never in the frame. Never a second left hand, never a third hand, never a flat block, box or mitten "
        "shape, never fingers merging into the " + item_short + ".")
    return {"light": "night; warm orange light from the fire bowl, the glowing tents, the lantern and the string of bulbs against deep blue shadows",
        "keep": "every object and every person named below", "big": ["friend_b", "minsu", "friend_c", "nfam0_adult", "nfam0_kid"], "sheets": [],
        "start": start,
        "names": ("In @Video1, first exactly as in the start image: the round charcoal grill with raw pink pork slices close at the lower right; the low "
                  "slatted table behind it (cloth bag, green pot, bowls, a stack of plates, paper cups, a phone face down); the friend sitting in the "
                  "camp chair just behind the table, turned toward the fire; the orange tent and the counter under the tarp with a cooler box at the "
                  "left; the lantern on the tarp pole, the string of bulbs; the fire bowl with flames, the axe in a chopping block, the stacked "
                  "firewood and folding chairs at the right; dark pines and a few stars."),
        "dress_text": ("The camera follows @Video1 exactly: first it leans forward toward the friend in one smooth move, then it stays, then only the head "
                       "turns to the right toward the fire, then it stays. The camera never slides backward. The flames flicker, the pork sizzles with "
                       "thin smoke. Add no new objects. No zoom. The picture never cuts or jumps to another view. In the sky, only tiny soft stars."),
        "people": [_HUB_PEOPLE0, "From the very first frame everyone is exactly as in the start image and stays a real person; nobody turns into a "
                   "pillar or a mannequin and nobody vanishes. The friend in the chair is the friend {friend_b} shows (young woman, dark ponytail, "
                   "olive-green T-shirt), seen from behind and a little from the side; she holds a paper cup and turns her head a little toward the "
                   "viewer as the viewer starts talking, listening and smiling. The tall blue figure standing at the left, by the counter, is the "
                   "friend Minsu ({minsu}, navy T-shirt, short black hair), standing and listening. By the firewood at the right stand the friend "
                   "{friend_c} shows (dark red T-shirt), a neighbor woman ({nfam0_adult}, short black bob, olive-green T-shirt, dark shorts) and her small daughter ({nfam0_kid}, ponytail, dark grey T-shirt), chatting; they come into view as the head turns. Further back, small and far away by the two far tents, a neighbor family of three "
                   "(a woman in a pink top, a man in a brown jacket and a small boy in light blue) stand chatting. Each sheet shows only how that person looks. Everyone's hands are natural "
                   "human hands with five fingers: the friend's fingers wrap around her paper cup, Minsu's arms hang naturally or rest on the counter; "
                   "no hand ever melts into an object."],
        "hands": hand}
ENV["E3-1"] = _talk("the orange instant-noodle pack (a soft pillow-shaped pack with a printed bowl-of-noodles picture, no readable text)",
                    "noodle pack", "talk_start")
ENV["E3-1b"] = _talk("one tall beer can (orange body, navy bands at the top and bottom, a cream cat face printed in the middle, silver top)",
                     "can", "talk_beer_start")

# 12/13: 엔딩 E5 맥주 버전 — 캔을 오른손에 들고 시선을 올리며 친구 · 모닥불 쪽으로 건배하듯 내밂. 렌더는 팔 없음(캔만 움직임) → 손 문단을 길게
ENV["E5-2b"] = {"light": "night; warm orange light from the glowing coals, the fire bowl, the bulbs and the tents against deep blue shadows",
    "keep": "every object and every person named below", "big": ["friend_b", "minsu", "friend_c", "nfam0_adult", "nfam0_kid"], "sheets": [],
    "start": "toast_start",
    "names": ("In @Video1, first exactly as in the start image: the viewer looks down over a tall beer can held close in the middle of the frame "
              "(orange body, navy bands at the top and bottom, a cream cat face in the middle, silver top); behind it the round charcoal grill with "
              "glowing coals and raw pink pork slices; the low slatted table (cloth bag, green pot, bowls, a stack of plates, paper cups, a phone face "
              "down); a green backpack on the ground at the left; the wooden armrest of the viewer's own chair at the lower right. As the view rises: "
              "the friend in the camp chair behind the table, the orange tent and the tarp with a lantern and a string of bulbs, the fire bowl with "
              "flames, the axe in a chopping block, the stacked firewood, folding chairs, dark pines and a few stars."),
    "dress_text": ("The camera follows @Video1 exactly: it starts looking down at the can over the grill, then rises until it looks ahead at "
                   "the friend and the fire. The flames flicker, the pork sizzles with thin smoke. Add no new objects. No zoom. The picture never cuts "
                   "or jumps to another view. In the sky, only tiny soft stars."),
    "people": [_HUB_PEOPLE0, "From the very first frame everyone is exactly as in the start image and stays a real person; nobody turns into a "
               "pillar or a mannequin and nobody vanishes. The friend in the chair behind the table is the friend {friend_b} shows (young woman, "
               "dark ponytail, olive-green T-shirt); her hands rest on her lap; as the can rises she turns her head a little toward the viewer and "
               "smiles, as if answering the toast. The tall blue figure at the left edge is the friend Minsu ({minsu}, navy T-shirt), standing. By the firewood "
               "stand the friend {friend_c} shows (dark red T-shirt), a neighbor woman ({nfam0_adult}, short black bob, olive-green T-shirt, dark shorts) and her small daughter "
               "({nfam0_kid}, ponytail, dark grey T-shirt), chatting; small and far away by the far tents, a few more campers. Each sheet shows only how that person "
               "looks. Everyone's hands are natural human hands with five fingers; no hand ever melts into an object."],
    "hands": ("HANDS (read carefully). From the very first frame to the last, the beer can is held by the viewer's own RIGHT hand, exactly as in "
              "the start image: one adult right hand as in {hand}, with exactly five fingers, natural warm skin, short clean nails, no ring, no "
              "watch, no bracelet, the grey hoodie cuff at the wrist and the forearm reaching in from the bottom right edge of the frame. The four "
              "fingers wrap around the front left side of the can and the thumb presses on its right side, so the cat face on the can stays "
              "visible between them. @Video1 has no hand or arm: the can there moves on its own; it always follows exactly that can: when the can "
              "rises and moves forward and a little to the right toward the friend and the fire, as if offering a toast, the arm stretches forward "
              "with it, so the hand stays wrapped around the can and the forearm and sleeve always reach back to the bottom right edge. The can stays "
              "upright and keeps its size relative to the hand; it never floats free, never slides out of the hand, never turns around and never "
              "changes into another object. The left hand is never in the frame. Never a second right hand, never a third hand, never a flat block, "
              "box or mitten shape, never fingers merging into the can.")}


def scene(cuts):
    for keys, s in SCENE:
        if cuts[0] in keys: return s
    return DEFAULT_SCENE


def who(parts):   # gen_prompt_mart.who와 같음
    res, off, total = {}, 0.0, 0.0
    for c, i, n in parts:
        sec = next((x["sec"] for x in PLAN if x["cut"] == c), 0.0)
        w0, w1 = sec * (i - 1) / n, sec * i / n
        for nm, d in (PEOPLE.get(c) or {}).items():
            r = ROLE.get(nm)
            if not r: continue
            bx = [b for b in d["boxes"] if w0 - 0.01 <= b[0] <= w1 + 0.01]
            if not bx: continue
            e = res.setdefault(r, {"t0": 1e9, "t1": 0.0, "xs": [], "hs": [], "n": 0})
            e["t0"] = min(e["t0"], round(off + bx[0][0] - w0, 1)); e["t1"] = max(e["t1"], round(off + bx[-1][0] - w0, 1))
            e["xs"] += [(b[1] + b[3]) / 2 for b in bx]; e["hs"] += [b[4] - b[2] for b in bx]; e["n"] += len(bx)
        off += w1 - w0; total += w1 - w0
    for r, e in res.items():
        cx = sum(e["xs"]) / len(e["xs"]); e["x"] = round(cx, 2); e["h"] = round(sorted(e["hs"])[len(e["hs"]) // 2], 2)
        e["frac"] = round(min(1.0, e["n"] * 0.25 / max(total, 0.25)), 2)
        del e["xs"], e["hs"], e["n"]
    return res


out, missing = {}, []
for u in units:
    cuts = u["cuts"]; key = "+".join(cuts)
    line = acts.get(u["id"]) or acts.get(key) or (acts.get(cuts[0]) if len(cuts) == 1 else None)
    if not line:
        missing.append(u["id"]); continue
    pp = who(u["parts"]); people = sorted(pp, key=lambda r: pp[r]["t0"])
    # 시트는 크게 나오는 사람부터 최대 3장 (참고 그림 칸이 모자람). 나머지는 문장으로만
    # 친구(여러 컷에 나와 이어져야 함)가 먼저, 그다음 크게 나오는 사람
    big = sorted(people, key=lambda r: (r not in COLOR, -pp[r]["h"] * pp[r]["frac"]))[:3]
    if "big" in ENV.get(cuts[0], {}): big = ENV[cuts[0]]["big"]   # 12/13: 시트를 줄 사람을 손으로 고름 (멀리 작게 나오는 친구는 문장으로만)
    dress_up = cuts[0] in ENV and not ENV[cuts[0]].get("faithful")
    nohands = cuts[0] in NOHANDS
    sk = "style_mart" if cuts[0] in MART_LOOK else "style"
    sheets = [sk] + ([] if nohands else ["hand"]) + big + ENV.get(cuts[0], {}).get("sheets", [])
    refs = {s: f"@Image{j + 1}" for j, s in enumerate(sheets)}; refs["style"] = refs[sk]
    txt = [
        "@Video1 is only a crude low-poly 3D blockout of a first-person shot. Use it ONLY for the camera path, camera height, timing and where things stand. "
        "Do NOT copy its flat colors, blocky shapes, plain surfaces or flat lighting. Copy its camera exactly, frame by frame: same speed, same turns, no extra camera moves.",
        f"Rebuild every surface in the rendering style of {refs['style']}: smooth, clean stylized 3D with soft realistic shading, gentle light and clean materials. "
        f"{refs['style']} is a collage used ONLY for colors, materials and lighting: never copy its framing, its camera angle, its objects or where they stand. "
        + (f"Light: {ENV.get(cuts[0], {}).get('light') or scene(cuts)}." if dress_up else f"Everything in the frame (what is there, where it is, how large) comes only from @Video1. Light: {ENV.get(cuts[0], {}).get('light') or scene(cuts)}."),
    ]
    if cuts[0] in ENV and not dress_up and ENV[cuts[0]].get("names"):   # 12/13: 꾸미지 않는 컷(캠핑장)에도 렌더의 물체에 이름을 붙임
        txt.append("What @Video1 shows: " + ENV[cuts[0]]["names"].format(**refs))
    if dress_up:   # 12/13: 다시 안 나오는 곳은 주변을 꾸밈
        e_ = ENV[cuts[0]]
        txt.append(f"KEEP from @Video1: {e_['keep']}. These stay exactly where @Video1 puts them, at the same size and at the same moments; only their surfaces become real."
                   + (" " + e_["names"].format(**refs) if e_.get("names") else ""))
        if e_.get("dress_text"): txt.append(e_["dress_text"].format(**refs))
        else: txt.append(f"DRESS UP the rest: everything else in @Video1 is an empty placeholder for {e_['place']}. This place is seen in no other shot, so make it rich and "
                   f"believable instead of plain: {e_['dress']}. Fill plain surfaces with real materials and small natural details. Every added detail is part of the "
                   "background or of a surface that is already there, stays fixed to the world (it only slides past because the camera moves) and never covers the things "
                   "listed under KEEP. Never add people, animals, moving vehicles or readable text.")
    env_ = ENV.get(cuts[0], {})
    if env_.get("people"):   # 12/13: 렌더의 사람이 기둥 · 마네킹이 아닌 컷은 손으로 쓴 문장
        txt += [t.format(**refs) for t in env_["people"]]
    elif people:
        txt.append("Simple faceless mannequin figures in @Video1 (rounded body in one flat color, skin-colored ball head, dark hair on the back of the head) "
                   "are stand-ins for real people: replace EVERY one with a real, natural-looking person at the same spot, facing where its face points, "
                   "breathing and moving naturally the whole time. Nobody stands frozen or poses. No mannequin, pillar or faceless figure may remain in the video.")
    if env_.get("hands"):
        txt.append(env_["hands"].format(**refs))
    elif not nohands:
        txt.append("The grey box arms with pink hands are stand-ins for the viewer's own arms: draw natural hands and grey hoodie sleeves doing the same motion. "
                   f"{refs['hand']} shows only the viewer's hands: five fingers, natural skin, grey hoodie cuffs. Real hands from the very first frame; never a flat block or box shape.")
    for r in ([] if env_.get("people") else people):
        e = pp[r]; col = COLOR.get(r, "blue")
        look = f"{refs[r]} shows only how this person looks" if r in refs else "keep this person small and simple"
        when = "from the start" if e["t0"] < 0.3 else f"from about {e['t0']:.0f} s"
        if e["frac"] < 0.12:
            txt.append(f"A {col} figure about {round(e['x'] * 100)}% from the left edge of the frame is seen only briefly, from about {e['t0']:.1f} s to {e['t1'] + 0.25:.1f} s: "
                       f"it is {DESC[r]} ({look}). Draw this person only there and only then, at the figure's size.")
            continue
        size = "small and far away" if e["h"] < 0.3 else ("at mid distance" if e["h"] < 0.55 else "close to the camera")
        txt.append(f"The {col} figure about {round(e['x'] * 100)}% from the left edge of the frame {when}, {size}, is {DESC[r]}; {look}. "
                   f"This person {ACT[r]}. This person stays at the figure's spot and looks exactly as large as the figure in @Video1 at every moment.")
    txt.append("Wherever @Video1 shows nobody, keep it empty. Never bring a person closer to the camera than in @Video1. Do not add people or animals who are not in @Video1.")
    txt.append("Action, in time order: " + line)
    # 12/12: 마트 간판이 보이는 컷은 간판을 렌더대로 (전에는 '글자 없음'과 부딪혔음)
    txt.append("No floating particles. The store signs stay where they are in @Video1, each a red ring next to the short word 'mart'; no other readable text or logos."
               if cuts[0] in MART_SIGN else "No floating particles. No readable text or logos.")
    out[u["id"]] = {"model": "seedance_2_5_flash" if u["model"] == "flash" else "seedance_2_5", "duration": u["gen_sec"],
                    "sheets": [SHEETS[s] for s in sheets], "missing_sheets": [s for s in sheets if not SHEETS[s]],
                    "start_image": SHEETS[env_["start"]] if env_.get("start") else None, "prompt": "\n".join(txt), "people": {r: pp[r] for r in people}, "render": f"Art/Video/A_1211/units/idle_camp/{u['id']}.mp4"}

json.dump(out, open(P("Art/Video/A_1211/units/requests_camp.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(len(out), "requests; no action yet:", len(missing))
print("need sheets:", sorted({s for v in out.values() for s in v["missing_sheets"]}))
