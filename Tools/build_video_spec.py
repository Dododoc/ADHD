"""영상 생성 명세서: 컷마다 시작 · 끝 그림, 길이, 프롬프트, 볼 것, 저장 위치.

사용: python Tools/build_video_spec.py
입력: Art/Renders/keyframes/manifest.json (그림 번호), Art/Blender/layout/{mart,camp}_cuts.json (컷)
출력: Docs/VIDEO_SPEC.md 와 Docs/VIDEO_SPEC.html (팀원이 보고 따라 하는 문서. html은 그림이 바로 보임), Art/Video/video_jobs.json (나중에 도구가 읽는 목록)

같은 시작 · 끝 그림을 쓰는 컷은 영상 하나를 같이 쓴다. 움직임 프롬프트는 아래 JOBS에 손으로 적는다.
"""
import html
import io
import json
import os
import re

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
J = lambda *p: os.path.join(ROOT, *p)

# 12/4: 모델을 Kling 3.0으로 (Higgsfield MCP). 견적 12/4: pro · 소리 끔 3초 5.25, 5초 8.75 = 초당 1.75. 길이는 3~15초의 정수
MODEL = {"model": "kling3_0", "mode": "pro", "sound": "off", "aspect_ratio": "16:9"}
CREDIT_PER_SEC = 1.75
MIN_SEC, MAX_SEC = 3, 15
ALT_PER_SEC = 2.5      # 대안 MAGI-2 1080p 소리 끔 (5초 12.5, 가장 짧은 길이 4초). Wan 3.0 1080p는 초당 3
PROMPT_MAX = 2500      # Kling 프롬프트 한도로 알려진 글자 수. 넘으면 빌드가 멈춘다

STYLE = ("Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. "
         "Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. "
         "Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces "
         "to the camera, and settle into exactly the pose shown in the last frame. "
         "No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, "
         "no speed ramps, constant exposure and colour.")
# 12/6: 배경 사람이 걸어야 자연스러운 컷 (시작 · 끝 그림에서 사람의 자리가 다름). 공통 규칙의 "제자리에 있음"을 바꿔 넣는다
STAY = ("Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces "
        "to the camera, and settle into exactly the pose shown in the last frame. ")
WALKERS = ("Background people are alive, never frozen like mannequins: the ones described above walk with real steps from where the first frame shows them "
           "to where the last frame shows them; nobody else appears, nobody vanishes, and nobody turns to look at the camera. ")
WALKING_PEOPLE = {"O-2"}
assert STAY in STYLE
CAMP = " The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly."
# 12/5: 집게를 오른손에 든 채로 있는 컷 (시작 또는 끝 그림에 손에 든 집게가 보임)
TONGS = " Whenever my right hand with the barbecue tongs is in the frame, it holds them low at the right side of the grill, almost still, with only the small sway of a relaxed arm; the tongs never touch the meat, never rest on the grill and never leave my hand."
WALK = ""   # 12/4: 걷는 느낌은 아래 FEEL["walk"]로 옮김

# 12/4: 1인칭으로 보이게 하는 문장. 화면이 기계(삼각대 · 달리 · 짐벌)처럼 움직이면 안 됨. 컷의 움직임 종류(KIND)마다 하나를 붙인다
STRAIGHT = {"S1-1", "MA-1"}   # 방향을 바꾸지 않고 곧장 걷는 컷: "방향을 바꾸기 전에 고개가 먼저 돈다"는 문장을 뺀다 (괜히 고개를 돌리게 됨, 12/7)
TURN_FIRST = "Before I change direction my eyes and head turn first, then my shoulders, and the cart follows last. "
POV = "First-person view through my own eyes: the camera is my head, carried by a living body. "
FEEL = {
    # 12/7: S1-1 시험에서 카트와 손이 심하게 흔들림. 흔들림은 배경에만 아주 조금, 카트와 손은 화면에 고정이라고 못박는다
    "walk": ("The viewpoint moves like a calm person walking, not like a dolly or a gimbal glide, but the motion is very gentle: the background "
             "rises and falls by a barely visible amount with each step. The shopping cart and my two hands are the steady part of the picture: "
             "I hold the handle firmly, so the red bar, my hands and the basket stay at the same place and the same size at the bottom of the frame "
             "throughout, without bouncing, tilting or shaking. I walk at one even, unhurried pace, easing in and out. "
             "Before I change direction my eyes and head turn first, then my shoulders, and the cart follows last. "
             "The store glides past smoothly: shelves slide out of view at the sides and nothing pops or jumps."),
    "gaze": ("This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing "
             "into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips "
             "a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway."),
    "look": ("My head tilts like a real neck, eyes first, easing in and out, never at a constant speed; my hand and my head move together but not "
             "in perfect sync. While I stand still the view breathes with a faint, slow sway, never locked like a tripod, but nothing shakes: "
             "the shopping cart and anything else standing on the floor stays perfectly still."),
    "hands": ("The viewpoint is carried by a body, not locked on a tripod: it breathes with a faint, slow sway, and my head makes small natural "
              "adjustments to follow what my hands are doing. My hands move like real hands: they speed up and slow down, the fingers close around "
              "things with weight, and nothing slides, floats or teleports."),
    "body": ("The viewpoint moves with my whole body, never like a crane or a dolly: I shift my weight first, the movement eases in, wobbles very "
             "slightly on the way and settles with a small correction at the end. My gaze drifts toward what I am moving to. All of this is subtle, never shaky."),
    "hold": "The view is nearly still but alive: only a faint, slow breathing sway. No zoom and no drift across the scene.",
    # 12/5: E4 "가만히 있는데도 바빠". 몸은 앉아 있는데 눈이 한 곳에 머물지 못함
    "restless": ("I am sitting still in my camping chair, but my eyes cannot stay in one place: the view makes small, quick hops from one thing to the next and stops "
                 "for less than a second on each, like eyes that keep jumping. The hops are small, never a pan across the whole scene, and my body does not move forward or back."),
    "watch": "I stand still and only watch: the view has a faint breathing sway and follows the person with a very small turn of the head. No zoom.",
    "ride": ("I am a passenger: the car carries me, so the forward motion is smooth and a little heavy, like a real car at walking pace, with a faint "
             "tremor from the road, never a floating drone or dolly move. My head is not bolted to the seat: it sways a hair with the car and "
             "breathes, and my gaze drifts slightly toward where we are going."),
}
SETTLE = " In the final half second every movement comes to rest, exactly on the last frame."
# 12/7 사용자 결정: 시작 그림과 끝 그림에 같은 물건(카트 · 진열대 · 테이블 등)이 함께 보이면 끝 그림을 넣지 않는다.
# 두 그림에서 같은 물건이 조금씩 다르게 그려져 있어 영상 중간에 물건 · 색이 바뀌기 때문 (S1-1 v08 · v09).
# 끝 그림을 넣는 것은 두 화면에 같은 물건이 하나도 없는 컷뿐 (어디로 가야 하는지 모델이 알 수 없으므로):
#   M1-2 삼겹살 쪽 → 목살 쪽 / M2-1 정육 코너 → 시식대 / M4-2p 폰 → 캠핑 매대 / C4-1 허브 → 밤하늘 / T-1b · T-1c 조리대 → 그릴
# 가른 기준: 두 카메라의 시야가 겹치지 않고(고개 돌림 > 화각), 카트나 든 물건이 두 화면에 함께 나오지 않음. 그림으로 확인함.
# 그 밖의 컷은 시작 그림만 넣고, 끝 그림은 검수 기준(target)으로만 쓴다. 이어지는 컷은 앞 영상의 마지막 프레임에서 시작한다 (chain_from).
END_OK = set("M1-2 M2-1 M4-2p C4-1 T-1b T-1c".split())
SETTLE_FREE = " In the final half second every movement comes to rest and the view holds still."
STAY_FREE = STAY.replace("and settle into exactly the pose shown in the last frame. ", "and keep the pose they have in the first frame. ")
WALKERS_FREE = WALKERS.replace("from where the first frame shows them to where the last frame shows them", "onward from where the first frame shows them, in the direction described above")
assert STAY_FREE != STAY and WALKERS_FREE != WALKERS
# 움직임 종류. 적지 않은 컷은 gaze (제자리에서 시선만 옮김)
KIND = {k: v for v, ks in {
    "walk": "S1-1 MA-1 MA-8w M6-1w MA-3 MA-8 M5-1 K1-1 K4-1 K3-1b",
    "body": "O-4 K3-3 M5-2a K4-2 C6b-1 C6c-1 C1-1 E1-1 E1-1d E6-3 E6-3d M6-2 M2-1",
    "look": "S0-1 S0-2 MA-2 MA-2r M3-2 M3-2p M4-2p M4-2t M4-2 M1-1m M1-1mr CA-4 CA-4r",
    "hands": "M1-1 M2-1b M2-1c M2-2 M5-2 M5-3 C0-1 C0-2 E5-2 E5-2b K3-1b T-2",
    "hold": "C1c-2 C4-2 E5-2c C3-1 E4-0 E4-3",
    "restless": "E4-1 E4-2 E4-1d E4-2d",
    "watch": "K2h-1",
    "ride": "O-2",
}.items() for k in ks.split()}
NO_SETTLE = {"M2-1b", "E5-2", "K2h-1", "E4-1", "E4-1d", "E4-0"}   # 동작 도중에 다음 컷으로 넘어가는 영상: 끝에서 멈추지 않는다
# 12/4: 길이는 5초 고정이 아니라 움직임에 맞춤. 근거: 컷 파일의 걷는 거리(카트를 밀며 초당 1.1m 안팎 + 출발 · 정지 1.5초),
# 고개 회전량(초당 40도 이하 + 머무는 0.5초), 손 동작 수(하나에 1.5~2초). JOBS의 길이를 이 표가 덮어쓴다
SEC = {
    "S0-1": 6, "S1-1": 7, "MA-1": 7, "MA-8w": 6, "M6-1w": 8, "MA-3": 6, "M5-1": 10, "K1-1": 6, "K4-1": 7, "K4-2": 6,   # 걷는 거리
    "M1-2": 6, "M2-1": 4, "M6-1": 4, "C4-1": 6, "T-1": 4, "T-3": 6, "E2-2": 3, "E2-2b": 3, "E6-2": 4, "E6-2d": 4, "K3-1": 3,            # 시선
    "M2-2": 6, "M6-2": 6, "C0-1": 9, "E5-2": 6,                                                                             # 손 동작 수
    "MA-2r": 3, "M1-1mr": 3, "CA-4r": 3, "CA-7r": 3,                                                                        # 돌아오는 짧은 컷 (CA-5r · CA-6r은 친구들 동작이 있어 4초)
}
# 동작이 여럿인 컷의 시간 배분 (본문 뒤에 붙음)
BEATS = {
    "S0-1": "Timing: over the first three seconds the friend walks away and turns out of sight; from about second two to second five my hand fetches the phone and my gaze tilts down; the last second is still.",
    "S1-1": "Timing: the first second eases into walking, then about four and a half seconds of steady walking, and the last second and a half slows to the stop.",
    "MA-1": "Timing: the first second eases into walking, then about four and a half seconds of steady walking, and the last second and a half slows to the stop while my hands leave the handle.",
    "M5-1": "Timing: in the first second and a half my head turns right toward the toy display, then my body and the cart follow; then about seven seconds of unhurried walking; the last second and a half slows to the stop.",
    "M6-1w": "Timing: in the first second my head turns left toward the toy display, then I start walking; about five and a half seconds of walking; the last second and a half slows to the stop.",
    "M2-2": "Timing: two seconds to take the pack, one second holding it up, two and a half seconds to lay it into the cart while my gaze follows it down, then rest.",
    "M6-2": "Timing: a second and a half to step closer, a second and a half to pull the door open, two seconds to take the can, and the last second brings it up in front of me.",
    "K4-2": "Timing: two seconds for the last steps, a second and a half to lower myself into the chair (the view sinks by about half a metre, leaning forward a little first), then the friend's arm holds out the tray and my left hand takes it.",
    "C6b-1": "Timing: a second and a half to push myself up from the chair (I lean forward first, then the view rises by about half a metre), three and a half seconds of walking, and the last second stops as my gaze drops to the table.",
    "C6c-1": "Timing: a second and a half to push myself up from the chair (I lean forward first, then the view rises by about half a metre), three and a half seconds of walking, and the last second stops as my gaze drops to the speaker.",
    "E5-2": "Timing: two seconds to lean and reach, two seconds to bring the packet back in front of my chest, and in the last two seconds my right hand joins and the tearing begins.",
    "T-1b": "Timing: half a second still, then my head turns first and my shoulders follow; the turn takes about three seconds and the last second rests on the grill.",
    "T-1c": "Timing: half a second still, then my head turns first and my shoulders follow; the turn takes about three seconds and the last second rests on the grill.",
    "T-3": "Timing: my gaze takes about three seconds to rise; the friend walks over during the whole clip and stops in the last second.",
}

# 11/29: 시작 · 끝 그림에서 사람 자세가 똑같아서 그대로 두면 마네킹처럼 멈춘다. 영상마다 '제자리에서 하는 일'을 적는다.
# 사람이 자리를 옮겨야 하는 컷은 프롬프트로 안 되고 끝 그림을 새로 만든다 (T-3: 친구가 식탁 앞까지 옴. camp_cuts.json의 VAR_friendnear).
HUB = (" In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works facing the counter with his head lowered to his work, "
       "and the shopper on the right reaches toward the shelf and lowers his arm again.")
# 12/7: 고개를 숙이면 사람들이 화면 위로 빠져나가는 컷. 끝 그림에 없는 사람의 동작을 시키지 않는다
HUB_DOWN = (" While they are still in view, the staff member at the tasting stand on the left stirs her pot and the butcher behind the showcase works with his head lowered; "
            "as my gaze tilts down they slide out of the top of the frame together with the rest of the store and do not come back into view.")
BUTCHER = " Behind the counter the butcher keeps working, facing the showcase with his head tilted down to his work: his shoulders and arms move a little as he wraps something. He does not look up at the camera, and his simple face (dot eyes, short mouth) stays exactly as drawn."
TASTE_WIDE = " At the tasting stand the staff member stirs the pot slowly, thin steam rises from it, and the shopper beside the stand lifts her small paper cup and takes a sip."
TASTE_CLOSE = (" Thin steam rises from the pot and the broth simmers gently; behind the pot the staff member's hands move a little as she arranges the cups, "
               "and the shopper in the back shifts slightly.")
ESCALATOR = " The escalator steps glide upward continuously."
CHECKOUT = " The cashier scans items with small arm movements, the conveyor belt creeps forward, and any shopper at another lane shifts their weight."
FRIENDS = (" Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: "
           "his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. "
           "Both stay at the table with their backs to me.")
NEIGHBOURS = " Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site."
LIFE = {
    "S1-1": HUB, "MA-2": HUB_DOWN, "MA-2r": HUB, "MA-8": HUB, "M4-2": HUB, "M5-1": HUB,
    "MA-1": HUB + BUTCHER,
    "MA-3": HUB + ESCALATOR + " The shopper near the toy shelves looks along the shelf with a small head movement.",
    "M1-1": BUTCHER, "M1-1m": BUTCHER, "M1-1mr": BUTCHER,
    "M2-1": BUTCHER + TASTE_WIDE, "M2-1b": TASTE_CLOSE, "M2-1c": "", "M2-2": TASTE_CLOSE,
    "M6-1": ESCALATOR + " The shopper at the drinks fridge keeps one hand on the door handle, pulls the glass door a little further open and leans in to look along the cans.",
    "K1-1": CHECKOUT, "K2-1": CHECKOUT, "K3-1": CHECKOUT,
    "C1c-1": FRIENDS + " The neighbouring family is alive: the man in blue shifts his weight, the children fidget, the adults by the far tent talk with small gestures.",
    "C1c-2": " The man in blue in front lifts his paper cup for a sip, the mother arranges plates on the table, the father talks to the small boy with small hand gestures and the boy shifts from foot to foot; nobody leaves their place.",
    "T-1": NEIGHBOURS + " Thin smoke rises from the meat on the grill.",
    "T-2": " Thin smoke rises from the burnt meat and the coals glow and pulse.",
    "K2h-1": " The shoppers and the butcher far down the aisle move a little; nobody else runs.",
    "E4-0": " My friend in the chair right beside me, at the right edge of the frame, stays where she is; only her forearm shifts a little.",
    "E4-3": "", "E4-1": "", "E4-2": "", "E4-1d": "", "E4-2d": "",
    "T-1b": FRIENDS + " Thin smoke rises from the meat on the grill.", "T-1c": FRIENDS + " Thin smoke rises from the meat on the grill.",
    "MA-8w": HUB + BUTCHER, "M6-1w": HUB, "M3-2p": HUB, "M4-2p": HUB, "M4-2t": HUB,
    "C4-1": FRIENDS + NEIGHBOURS,
    "T-3": "",   # 사람 움직임을 본문에 직접 적음 (한 명이 걸어옴)
    "E5-2c": " The water surface trembles and the meat sizzles with a thin wisp of smoke.",
}
# 12/3: 캠핑 초기 생각 컷마다 준비 테이블 친구들의 동작을 다르게 (끝 그림 C16 · C17과 맞춤)
FRIENDS_VAR = {
    "CA-5": " At the prep table the friend in the blue shirt straightens up from the green box, lifting a small steel pot out of it with both hands, and the friend in the green top turns toward him and reaches out with one hand to steady the pot. Both keep their backs to me and neither freezes.",
    "CA-5r": " At the prep table the friend in the blue shirt puts the small steel pot down and bends over the green box again, and the friend in the green top lowers her hand and turns back to the table. Both keep their backs to me and neither freezes.",
    "CA-6": " At the prep table the friend in the blue shirt crouches down and reaches into the lower shelf of the table, and the friend in the green top lifts a mug to drink with one hand on her hip. Both keep their backs to me and neither freezes.",
    "CA-6r": " At the prep table the friend in the blue shirt stands up from the lower shelf and bends over the green box again, and the friend in the green top lowers her mug to the table. Both keep their backs to me and neither freezes.",
}
for _k, _v in FRIENDS_VAR.items():
    LIFE[_k] = _v + NEIGHBOURS
# 12/7: 엔딩에서는 초록 윗옷 친구가 식탁 건너편 의자에 불 쪽으로 돌아앉아 있고(VAR_fsit), 조리대에는 한 명만 남는다
SEATED = (" My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: "
          "she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, "
          "and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture.")
MAN = (" Whenever the friend in the blue shirt at the prep table is in view, he keeps rummaging in the green box for the whole clip: his arms and shoulders keep moving "
       "and he never freezes; he stays at the table with his back to me. Nobody else stands at the prep table.")
for _k in "E1-1 E1-1d E5-1 E5-1b E5-2 E6-1 E6-2 E6-3 E6-1d E6-2d E6-3d".split():
    LIFE[_k] = SEATED
for _k in "E2-1 E2-1b E2-2 E2-2b E3-1 E3-1b".split():
    LIFE[_k] = SEATED + MAN
for _k in "E3-2 E3-2b E5-2b".split():
    LIFE[_k] = SEATED + MAN + NEIGHBOURS
NO_PEOPLE = {"O-2", "O-4", "K3-2", "C3-1", "C4-2", "E1-1", "E1-1d", "E5-1", "E5-2", "E6-1", "E6-1d", "E6-2", "E6-3", "E6-2d", "E6-3d"}


def life(key, scene):
    if key in LIFE:
        return LIFE[key]
    return FRIENDS + NEIGHBOURS if scene == "camp" and key not in NO_PEOPLE else ""

LOOKUP = ("I lower the phone out of the bottom of the frame and put it in my pocket while lifting my head. My gaze rises from the floor at my feet up to the view in front of me, "
          "and my shopping cart comes into view from the top of the frame as my head comes up. ")
# 영상 ID(대표 컷): (길이 초, 묶음, 움직임 프롬프트, 특히 볼 것)
JOBS = {
    # ── 마트: 시작
    # 12/4: 전시의 첫 영상. 아래 화면이 어둠에서 열리며 이 영상이 나온다 (위 화면의 첫 연습 생각을 고른 직후)
    "O-2": (6, "오프닝 (마트 주차장, 마트에 들어가기 전)", "Sitting in the front passenger seat of a small car, looking forward through the windshield. The car is already rolling slowly forward and glides the last five metres into its parking space, facing the supermarket entrance across the driving lane, then brakes gently and stops, with the small forward nod of a car coming to rest. Everything inside the car (roof lining, sun visor, rear-view mirror, windshield pillar, dashboard) is fixed to the car and does not move in the picture; only the world outside the glass comes closer, and nearer things slide past faster than far ones. My head is relaxed: it settles a little toward the entrance as we stop. Timing: four seconds of slow, steady rolling that eases down, the stop at about second five, and a still last second. Outside, the two shoppers at the entrance keep walking at an easy pace for the whole clip: the one in the blue top walks away from us to the glass doors, a shopping bag swinging in one hand, and the one in the amber top pushes a full cart from the doors toward us to the pavement edge, each ending where the last frame shows; both take real steps, with legs and arms moving, and neither stands still or slides; the leaves of the small trees stir slightly; the parked cars do not move. No driver, steering wheel or hands come into view.",
            "전시의 첫 화면: 차 안이라는 것이 바로 읽히는가 (대시보드 · 룸미러 · 기둥). 차 안은 고정되고 바깥만 다가오는가. 간판에 글자가 생기지 않는가. 멈출 때 부드러운가"),
    "O-4": (5, "오프닝 (마트 주차장, 마트에 들어가기 전)", "Sitting in the front passenger seat of the parked car. I turn my head to the right, toward the side window, then lean my upper body toward the glass and look down through it at the empty parking space beside the car, where a dark charcoal cat sits on the asphalt looking up at me. The top of the door slides up from the bottom of the frame as I lean. The cat comes into view only as my gaze drops; it is alive: it blinks once slowly, one ear twitches and the tip of its tail flicks, but it stays sitting in the same place. Timing: about two seconds for my gaze to travel and drop, one second of leaning closer, and two seconds resting on the cat.",
            "고양이가 살아 있는 것처럼 보이는가 (눈 깜빡임 · 귀 · 꼬리 끝). 걷거나 얼굴이 바뀌지 않는가. 차 문턱이 화면 아래에 보이는가"),
    "S0-1": (5, "마트 시작", "First-person view, standing still behind the shopping cart in the aisle. Far down the aisle my friend in a navy padded jacket, seen from behind with a shopping basket, walks away and turns out of sight around the end of the shelves on the left. My right hand lets go of the cart handle, dips out of the bottom of the frame to my pocket and comes back up holding a smartphone upright at chest height. At the same time my gaze tilts down from the aisle to the phone. My left hand never leaves the red handle. The phone screen stays plain dark the whole time.",
             "폰이 주머니(화면 아래)에서 올라오는가. 화면이 끝까지 꺼져 있는가"),
    "S0-2": (4, "마트 시작", "I lower the phone out of the bottom of the frame and put it away while lifting my head. My gaze rises from the phone, glances briefly at the right-hand shelves, then settles straight down the aisle. My right hand returns to the red handle so both hands grip it at the end.",
             "끝에 두 손이 손잡이에 있는가"),
    "S1-1": (6, "마트 시작", "I push the shopping cart forward down the aisle, walk about six meters, then slow down and stop in the open area in front of the butcher counter. The cart stays in front of me at the bottom of the frame." + WALK,
             "마지막 프레임이 허브 그림과 같은가 (여기서 화면이 멈추고 생각을 고름). 시계 15:02 · 1+1 표지가 일그러지지 않는가"),
    # ── 마트: 초기 생각 (허브에서 출발)
    "MA-1": (5, "마트 초기 생각", "I push the cart straight ahead across the open floor and stop gently in front of the butcher showcase, so the meat trays fill the lower half of the view. As I stop, my hands slide off the handle and drop out of the frame." + WALK,
             "끝 그림에는 손이 없음. 손이 자연스럽게 화면 밖으로 내려가는가"),
    "MA-2": (4, "마트 초기 생각", "Standing still. My right hand leaves the cart handle, goes down to my pocket below the frame and comes back up holding a smartphone upright at chest height. My gaze tilts down to the phone, so the store slides up out of view and the cart basket is seen from above. My left hand stays on the red handle. The phone screen stays plain dark.",
             "마트에서 폰을 드는 공용 영상 (MA-2 · MA-5 · MA-6). 화면 내용은 Unity가 그림"),
    # 12/4 이음 컷: 다가간 자리에서 결과 자리까지 걸어가거나, 폰을 본 그 자리에서 고개를 듦 (시작 · 끝 그림은 이미 있는 것)
    "MA-8w": (5, "마트 이음", "I turn to the right, away from the camping display, and push the cart across the open floor to the butcher showcase at the back of the store, stopping gently in front of it so the meat trays fill the lower half of the view. As I stop, my hands slide off the handle and drop out of the frame." + WALK,
              "캠핑 매대 → 쇼케이스. 도는 동안 매장이 일그러지지 않는가, 끝 그림과 같은 자리에 서는가"),
    "M6-1w": (6, "마트 이음", "I walk forward and to the left, past the stacked sale boxes, pushing the cart toward the toy display with coloured boxes and bunting at the back of the store, and stop right in front of it. The view widens a little as I start to walk. At the end the cart stays at the bottom of the frame." + WALK,
              "할인 안내판 앞 → 장난감 섬. 시작 그림에는 카트가 안 보이고 끝 그림에만 보임: 카트가 아래에서 자연스럽게 들어오는가"),
    "M3-2p": (4, "마트 분기 M3 폰", LOOKUP + "I am standing in front of the sale display with its hanging sign; the store clock at the upper left now shows 16:02. My hands return to the red handle so both grip it at the end.",
              "M3-2의 자리 버전 (할인 안내판 앞). 시작은 바닥을 내려다본 폰 근접, 끝은 안내판 앞. 끝 그림의 시계가 16:02로 읽히는가"),
    "M4-2p": (4, "마트 분기 M4 사진", LOOKUP + "I am standing beside the camping display on my left, and my gaze ends on it.",
              "M4-2의 자리 버전 (캠핑 매대 앞). 끝 그림과 같은 자리에 카트가 서 있는가"),
    "M4-2t": (4, "마트 분기 M4 사진", LOOKUP + "I am standing right in front of the toy display with coloured boxes and bunting, and my gaze ends on its shelves.",
              "M4-2의 자리 버전 (장난감 섬 앞). 장난감 상자 그림이 깜빡이지 않는가"),
    "MA-2r": (4, "마트 초기 생각", "I lower the phone out of the bottom of the frame and put it in my pocket while lifting my head. My gaze rises from the cart basket to the wide view of the store. My right hand returns to the red handle so both hands grip it at the end.",
              "폰을 내리는 공용 영상 (MA-2r · MA-5r · MA-6r). 3초로 뽑음 (더 짧게 쓰려면 편집에서 줄임)"),
    "M3-2": (4, "마트 분기 M3 폰", "I lower the phone out of the bottom of the frame and put it in my pocket while lifting my head. My gaze rises from the cart basket to the wide view of the store, where the wall clock above the butcher counter now shows 16:02. My right hand returns to the red handle so both hands grip it at the end.",
             "폰에서 고개를 들면 한 시간이 지나 있음. 끝 그림의 시계가 16:02로 읽히는가"),
    "MA-3": (5, "마트 초기 생각", "I push the cart forward and to the right toward the sale display and stop beside it. As I stop, my gaze rises to the big sale sign on its pole and the cart sinks out of the bottom of the frame." + WALK,
             "1+1 글자와 시계 숫자가 깨지지 않는가"),
    "MA-8": (5, "마트 초기 생각", "I turn to the left and push the cart a few steps to the camping-season shelf with lanterns and marshmallow jars, stopping in front of it. Only a corner of the cart remains at the bottom right." + WALK,
             "랜턴 불빛이 깜빡이거나 개수가 바뀌지 않는가"),
    # ── 마트: 분기
    "M1-1": (5, "마트 분기 M1 고기", "Standing in front of the butcher showcase. Both my hands reach forward into the showcase, pick up one tray of meat each, and bring them back toward me. My gaze follows the trays down, ending with the striped pork belly tray in my left hand and the marbled pork tray in my right hand held side by side above the cart basket.",
             "어려움. 손가락 수, 팩이 두 개인지, 쇼케이스의 다른 팩이 그대로인지"),
    "M1-2": (5, "마트 분기 M1 고기", "Close on the meat trays in the showcase. My gaze slides slowly to the right, from the striped pork belly trays to the marbled pork neck trays. Nothing else moves.",
             "가격표의 주황 칸이 글자로 바뀌지 않는가"),
    "M1-1m": (4, "마트 분기 M1 고기", "Standing in front of the showcase. My right hand comes up from my pocket below the frame holding a smartphone upright at chest height, and my gaze tilts down a little toward it. The phone screen stays plain dark.",
              "폰 뒤로 카트 손잡이가 보이는가"),
    "M1-1mr": (4, "마트 분기 M1 고기", "I lower the phone out of the bottom of the frame and my gaze rises back to the butcher showcase and the counter behind it.",
               "3초로 뽑음 (더 짧게 쓰려면 편집에서 줄임)"),
    "M2-1": (5, "마트 분기 M2 시식", "Standing in front of the butcher showcase, I turn my head and then my shoulders to the left, away from the showcase, until I face the noodle tasting stand a few steps away. I do not walk: I only turn on the spot, shifting my weight. The cart slides toward the edge of the frame as I turn.",
             "시식대 직원 · 손님이 얼굴을 돌리지 않는가"),
    "M2-1b": (4, "마트 분기 M2 시식", "Standing at the tasting stand, the camera barely moves. My right hand comes in from the bottom right, picks up the small paper tasting cup of noodles that stands on the counter and lifts it toward my mouth, until the cup with its wooden pick fills the lower part of the view. It is the only cup: the spot on the counter where it stood is left empty.",
              "어려움. 동작 도중에 컷이므로 컵이 올라오는 중간에서 끝나도 됨. 냄비 · 안내판이 그대로인가"),
    "M2-1c": (4, "마트 분기 M2 시식", "I lower the tasting cup from in front of my face and set it back down on the counter where it stood, in front of the burner, and my hand leaves the bottom of the frame, so the pot and the sign on the stand are fully visible again. There is only this one cup. The camera barely moves. Thin steam rises from the pot and the broth simmers gently. Behind the pot the staff member stands still with her hands clasped in front of her waist; nobody touches the ladle, which stays leaning on the rim of the pot. The shopper in the back shifts slightly.",
              "어려움. 컵 하나만 움직이는가"),
    "M2-2": (5, "마트 분기 M2 시식", "My hands take one orange noodle multipack from the stack on the counter and lift it up briefly. Then my gaze follows the pack down as I lay it into the shopping cart beside the green box, ending looking straight down into the cart basket.",
             "어려움. 쌓인 라면 묶음 개수, 카트 철망이 일그러지지 않는가"),
    "M4-2": (4, "마트 분기 M4 사진", "I lift my head from the phone to look across the store. The phone stays in my right hand and sinks to the bottom edge of the frame; my left hand stays on the cart handle. The phone screen stays plain dark.",
             "끝 그림의 시계가 16:02 (한 시간이 지남). 숫자가 그대로 읽히는가"),
    "M5-1": (6, "마트 분기 M5 장난감", "I turn to the right and push the cart slowly, as if drawn in, across the floor to the toy display with coloured boxes and bunting, stopping right in front of it. The cart stays at the bottom of the frame." + WALK,
             "장난감 상자 그림이 깜빡이지 않는가"),
    "M5-2a": (4, "마트 분기 M5 장난감", "I let go of the cart, step past its left side and crouch down slowly in front of the toy shelves, so the camera moves forward and lowers to the height of the lower shelves. The cart slides out of the right edge of the frame. I end crouched, looking straight at two rows of toy boxes. Natural human movement: smooth start, gentle stop.",
             "11/30 추가: M5-1과 M5-2 사이에 쪼그려 앉는 장면. 편집에서 M5-2 바로 앞에 이어 붙인다. 카트가 일그러지지 않고 화면 밖으로 나가는가, 상자 색 · 그림이 도중에 바뀌지 않는가"),
    "M5-2": (5, "마트 분기 M5 장난감", "Crouched in front of the toy shelves, the camera barely moves. Both my hands come up from the bottom of the frame, take the orange box with the red block car from the middle of the lower row right in front of me, and hold it up until it fills most of the view. The place on the shelf where the box stood stays empty: a dark gap one box wide between its neighbours.",
             "11/30: 손에 든 상자가 선반 가운데에 있던 주황 상자와 같은가 (주황, 빨간 블록 자동차). 상자가 선반에서 빠져나오는 것이 보이는가"),
    "M5-3": (5, "마트 분기 M5 장난감", "Both my hands reach to the dark grey cat plush with the red bow tie on top of the display, lift it off its stand and bring it up close in front of me. My gaze follows the plush as it comes near.",
             "보통. 고양이 인형 얼굴(눈 두 개 · 분홍 코)이 유지되는가"),
    "M6-1": (5, "마트 분기 M6 맥주", "My gaze drops from the sale sign and turns to the right, coming to rest on the orange cooler bag displayed on a white pedestal with the drinks fridge behind it. Nothing else moves.",
             "냉장고 앞 손님이 뒷모습 그대로인가"),
    "M6-2": (5, "마트 분기 M6 맥주", "I step slowly closer to the drinks fridge. My right hand pulls the glass door open and takes one orange can with a cat face from the middle shelf, bringing it up close in front of me.",
             "어려움. 캔 디자인(주황 · 남색 띠 · 고양이 얼굴)이 유지되는가. 선반의 캔이 일그러지지 않는가"),
    # ── 마트: 계산대
    "K1-1": (5, "마트 계산대", "I push the cart quickly down the aisle toward the bright windows and stop at the checkout counter, in front of the cashier's conveyor, where my friend in a navy padded jacket is already waiting, seen from behind, standing past the bagging end of the counter with a white shopping bag in one hand, head bowed over a phone. The friend is in view from the first frame as a small figure in that same place and never moves from it; nobody appears or disappears during the clip. Hurried walking with a slight head bob and a quick stop. I keep my eyes up on the checkout the whole time and never look down: only the far end of the wire cart basket stays at the bottom edge of the frame, and the inside of the basket, the handle and my hands never come into view.",
             "계산원이 옆모습 그대로이고 얼굴이 생기지 않는가"),
    "K2-1": (4, "마트 계산대", "Standing at the checkout. My gaze drops from the cashier down into my shopping cart, ending looking straight down at the cart basket: as the view tilts down, the red handle bar and the inside of the basket come into view from the bottom edge. My hands are not in the picture at any time. At the end my friend's hand in a navy padded sleeve comes in from the right edge and points down into the basket.",
             "카트 안 물건이 끝 그림과 같은가"),
    "K2h-1": (3, "마트 계산대", "My friend in the navy padded jacket runs away from me down the supermarket aisle toward the meat counter at the far end, seen from behind, "
                                 "getting smaller with every step: quick running steps, arms pumping, the jacket bouncing. He keeps running for the whole clip and does not arrive.",
              "달리는 다리가 자연스러운가(미끄러지지 않는가). 얼굴이 보이지 않는가. 선반의 물건이 변하지 않는가"),
    "K3-1": (4, "마트 계산대", "My gaze rises from the cart to the checkout conveyor and the cashier. My hands let go of the handle and drop out of the frame.",
             "계산원 얼굴"),
    # ── 차
    "K3-1b": (5, "이동 (계산 뒤 차 안)", "I walk through the supermarket parking lot toward our parked white car, coming from behind it and a little to its right; my arms and the shopping bag I carry stay below the frame the whole time. In the first two seconds my friend in a navy padded jacket, standing at the left rear corner of the car and seen from behind, pulls the raised tailgate down until it is closed, then walks out of the frame to the left toward the driver's door. I keep walking without stopping: I pass the right rear corner of the car and go on along its right side toward the front passenger door, so the car slides to the left half of the frame and its side doors come into view. The luggage in the trunk does not move.",
              "새 컷 (12/3). 대사(소리 · 자막): 친구 '얼른 타, 늦었어'. 트렁크 문이 한 번에 내려와 닫히는가, 짐 개수가 바뀌지 않는가, 친구 얼굴이 보이지 않는가"),
    "K3-2": (5, "이동 (계산 뒤 차 안)", "Sitting in the passenger seat of a moving car with a shopping bag on my lap. My gaze rises from the bag to the side window. Outside, dark pine tree silhouettes slide past slowly against a sunset sky.",
             "하늘이 노을에서 밤으로 바뀌는 것은 편집 · Unity로. 영상은 노을 그대로"),
    # ── 캠핑: 도착
    "K3-3": (6, "캠핑 도착", "I open my eyes in the front passenger seat: the car is parked at night in front of the campsite entrance, and through the windshield I see the wooden campsite sign and our lit campsite behind it. "
                             "I push the passenger door open on my right, get up from the seat and step out to the right of the car, so the dashboard, the mirror and the windshield frame sink and slide away to the left and out of the frame. "
                             "I end up standing outside beside the car, looking at the wooden sign and the campsite. The car does not move.",
             "12/7 새 컷 (눈을 뜨면 캠핑장 입구). 차 안 → 차 밖으로 나오는 동안 캠핑장이 일그러지지 않는가, 끝 화면이 K4-1의 시작 그림과 같은가, 팻말 그림이 글자로 바뀌지 않는가"),
    "K4-1": (6, "캠핑 도착", "I walk past the wooden campsite sign and on into our campsite, toward the table, the grill and the two empty chairs, and slow to a stop behind the chairs. The grill is not in use yet: only coals glow under its bare grate." + WALK,
             "팻말 그림(텐트 · 나무 · 불 · 화살표)이 글자로 바뀌지 않는가. 12/1: 그릴에 고기가 생기지 않는가 (아직 비어 있음)"),
    "K4-2": (5, "캠핑 도착", "I take the last steps to my chair and sit down, so the camera moves forward and lowers to seated height, looking across the empty grill and the table toward the fire. As I settle, my friend's arm in a navy padded sleeve reaches in from the left edge of the frame and holds out a white tray of raw pork belly strips to me, and my left hand comes up from the bottom and takes hold of the tray, so that both hands are on it at the end. The grill stays empty, with the tongs resting on its rim.",
             "앉는 느낌(카메라가 낮아짐)이 자연스러운가. 12/1: 끝에 왼손의 고기 팩이 보이는가, 그릴은 끝까지 비어 있는가"),
    "C0-1": (6, "캠핑 도착", "Seated. First second and a half: my friend's arm in the navy sleeve lets go of the tray and withdraws out of the left edge, leaving the tray in my left hand, while my gaze lowers to the empty grill. Next second and a half: my right hand comes in from the right and picks up the tongs resting on the grill. Then, about a second each, the tongs lift four strips of pork belly one at a time from the tray and lay them across the grate. Last second and a half: my left hand lowers the empty tray out of the bottom of the frame and my right hand holds the tongs over the meat, which begins to sizzle with thin smoke.",
             "어려움 (12/1: 4초 → 6초). 고기가 팩에서 그릴로 옮겨지는가 (저절로 생기면 다시). 집게가 두 개로 늘어나지 않는가, 소매는 회색. 안 되면 '고기를 올리는 손'을 빼고 팩만 내려놓는 것으로 줄인다"),
    "C0-2": (5, "캠핑 도착", "I lift the tongs off the meat and lower my right hand to the right side of the grill, still holding them: the tongs stay in my hand at the bottom right of the frame, tips toward the grill, and never rest on the grill. My gaze rises, glances left at the two friends at the prep table, then settles on the wide view of the campsite.",
             "마지막 프레임이 캠핑 허브 그림과 같은가 (여기서 생각을 고름)"),
    # ── 캠핑: 초기 생각
    "CA-4": (4, "캠핑 초기 생각", "Seated. My left hand reaches to the table, picks up the smartphone lying there and raises it upright in front of me at chest height, entering from the bottom left of the frame. My gaze tilts down to the phone. The phone screen stays plain dark. My right hand keeps holding the tongs low at the right of the grill.",
             "캠핑에서 폰을 드는 공용 영상 (CA-4 · C5-1m · C5-1i · C5-1s). 12/1: 폰은 왼손"),
    "CA-4r": (4, "캠핑 초기 생각", "I lower the phone with my left hand and put it back on the table, and my hand leaves the frame at the bottom left. My gaze rises to the wide view of the campsite.",
              "3초로 뽑음 (더 짧게 쓰려면 편집에서 줄임)"),
    "CA-5": (4, "캠핑 초기 생각", "Seated. My gaze turns down and to the left, toward the table where my phone lies, taking in the backpack and the cooler on the ground beside it.",
             ""),
    "CA-5r": (4, "캠핑 초기 생각", "My gaze returns from the table up and to the right, back to the wide view of the campsite.",
              "3초로 뽑음 (더 짧게 쓰려면 편집에서 줄임)"),
    "CA-6": (4, "캠핑 초기 생각", "Seated. My gaze lowers and drifts left across the camp table, over the bowls, plates and the white plastic bag, with the grill at the bottom of the view.",
             "C2-1과 같이 쓰는 영상"),
    "CA-6r": (4, "캠핑 초기 생각", "My gaze rises from the table back to the wide view of the campsite.",
              "3초로 뽑음 (더 짧게 쓰려면 편집에서 줄임)"),
    "CA-7": (4, "캠핑 초기 생각", "Seated. I let my head sink and stare blankly down at the grill and the meat on it.",
             ""),
    "CA-7r": (4, "캠핑 초기 생각", "I lift my head from the grill back to the wide view of the campsite.",
              "3초로 뽑음 (더 짧게 쓰려면 편집에서 줄임)"),
    # ── 캠핑: 분기
    "C1-1": (5, "캠핑 분기 C1 주변", "Seated. I lean slowly forward, past the grill, toward the fire pit, until the flames, the white chair and the axe in the stump fill the view.",
             ""),
    "C1b-1": (5, "캠핑 분기 C1 주변", "Seated. My gaze turns slowly to the right, to the stack of firewood and the axe stuck in the stump beside the fire.",
              ""),
    "C1c-1": (5, "캠핑 분기 C1 주변", "Seated. My gaze turns to the right and lifts a little, past the fire and the firewood, to the neighbouring campsite where a family stands in the distance.",
              "가족이 뒷모습 그대로인가"),
    "C1c-2": (5, "캠핑 분기 C1 주변", "A long, still look at the neighbouring family's campsite. The camera does not move. Only the lantern light wavers very slightly.",
              "시작 그림만 넣음 (끝 그림 없음). 거의 정지"),
    "C2b-1": (5, "캠핑 분기 C2 친구", "Seated. My gaze turns to the left, toward the laughter, to the two friends at the prep table in front of the glowing tent.",
              "친구 둘이 뒷모습 그대로인가"),
    "C3-1": (6, "캠핑 분기 C3 불", "Very slow push-in on the flames of the fire pit. Nothing else moves; only the flames flicker.",
             "불꽃 모양이 로우폴리 그대로인가 (사실적인 불로 바뀌면 다시)"),
    "C4-1": (5, "캠핑 분기 C4 하늘", "Seated. My gaze follows the ribbon of smoke slowly upward, past the string lights, until only the dark night sky with small stars and the thin smoke trail fill the view.",
             ""),
    "C4-2": (5, "캠핑 분기 C4 하늘", "A long, still look up at the night sky. The camera does not move. A few stars twinkle faintly and the thin smoke trail drifts very slowly.",
             "시작 그림만 넣음 (끝 그림 없음). 거의 정지"),
    "C6a-1": (5, "캠핑 분기 C6 친구", "Seated. My gaze turns to the left and settles on the two friends working at the prep table under the tarp, watching them from where I sit.",
              ""),
    "C6b-1": (6, "캠핑 분기 C6 친구", "I stand up from my chair and walk to the left, to the prep table under the tarp, stopping next to the friend who is bending over the green box." + WALK,
              "일어나서 걷는 컷. 친구가 뒷모습 그대로인가, 텐트 앞 운동화"),
    "C6c-1": (6, "캠핑 분기 C6 친구", "I stand up from my chair and walk to the left, right up to the prep table, stopping with the small dark cylindrical speaker on the table in the middle of my view." + WALK,
              "스피커(검은 원통 + 고리 끈)가 유지되는가"),
    # ── 캠핑: 탄 고기
    "T-1b": (5, "캠핑 탄 고기", "Standing at the prep table, I turn my head and shoulders to the right and look back and down across the campsite to the place where I was sitting, where thin smoke is rising from the round charcoal grill in front of the two empty camping chairs: the meat on it has burnt black. The view tightens a little on the grill at the end.",
             "C6b 뒤 (조리대에 가 있던 경우). 고기는 끝 그림에서만 탐. 돌아보는 동안 친구들이 일그러지지 않는가"),
    "T-1c": (5, "캠핑 탄 고기", "Standing at the prep table by the small speaker, I turn my head and shoulders to the right and look back and down across the campsite to the place where I was sitting, where thin smoke is rising from the round charcoal grill in front of the two empty camping chairs: the meat on it has burnt black. The view tightens a little on the grill at the end.",
             "C6c 뒤 (스피커를 찾으러 간 경우). 끝 그림은 T-1b와 같음"),
    "T-1": (5, "캠핑 탄 고기", "My gaze swings back from the fire pit and the neighbours, down to the grill right in front of me, where the meat has burnt black.",
            "고기는 끝 그림에서만 검게 탐. 움직이는 동안 그릴이 화면 밖이므로 갑자기 변하는 것처럼 보이지 않는가"),
    "T-2": (4, "캠핑 탄 고기", "Looking down at the grill with the burnt, black strips of meat. My right hand with the tongs comes in from the right, the tips close on one burnt strip, "
                                "lift it a few centimetres off the grate and hold it there, stiff and black, so the view moves a little closer to it. The other strips stay on the grate.",
            "집게가 끝 그림의 자리로 가는가. 고기가 갑자기 생기거나 사라지지 않는가. 탄 색이 유지되는가"),
    "T-3": (5, "캠핑 탄 고기", "My gaze rises from the burnt meat on the grill, up and to the left, toward the prep table under the tarp. "
                                "While my gaze rises, one friend, the woman in the olive-green top, walks over from the prep table and stops right in front of my table "
                                "at the right edge of the frame, facing me. She is only ever visible from the neck down: her head stays above the top edge of the frame the whole time. "
                                "The other friend keeps rummaging in the green box at the prep table with his back to me.",
            "11/29: 친구가 실제로 다가옴 (끝 그림을 새로 만듦). 다가오는 친구의 얼굴 · 턱이 한 번도 화면에 들어오지 않는가, 조리대에 친구가 둘로 늘지 않는가"),
    # ── 캠핑: 엔딩
    "E1-1": (5, "캠핑 엔딩 E1", "I lean back slowly in my chair, so the camera pulls back a little from the table with the leftover dishes and the edge of the grill comes into view on the right.",
             ""),
    "E1-1d": (5, "캠핑 엔딩 E1", "I lean back slowly in my chair, so the camera pulls back a little from the table with the leftover dishes and the silver drink can, and the edge of the grill comes into view on the right.",
              "음료 캔 버전 (M3일 때만)"),
    "E2-1": (5, "캠핑 엔딩 E2", "My gaze rises from the grill and turns to the left, past my friend who sits just beyond the table, up to the prep table in front of the glowing tent under the tarp, where the friend in the blue shirt is busy.",
             ""),
    "E2-1b": (5, "캠핑 엔딩 E2", "My gaze rises from the grill and turns to the left, past my friend who sits just beyond the table, up to the prep table in front of the glowing tent under the tarp, where the friend in the blue shirt is busy.",
              "맥주 버전 (M6일 때). 식탁의 주황 캔 두 개가 유지되는가"),
    "E2-2": (4, "캠핑 엔딩 E2", "A small shift of my gaze, a little down and to the right, toward the entrance of the tent behind the prep table.",
             "아주 작은 움직임. 끝 그림 오른쪽 아래에 라면 봉지가 드러남. 대사(소리 · 자막): 친구 '왜 이렇게 두리번거려?'"),
    "E2-2b": (4, "캠핑 엔딩 E2", "A small shift of my gaze, a little down and to the right, toward the entrance of the tent behind the prep table.",
              "맥주 버전 (M6일 때, 12/7 새 컷). 식탁의 주황 캔 두 개가 유지되고 라면 봉지가 생기지 않는가"),
    "E3-1": (5, "캠핑 엔딩 E3", "Holding the orange noodle packet in both hands in front of me. My gaze lifts from the packet and turns left, to my friend who sits just beyond the table and the prep table behind her, while the packet stays in my hands and slides to the lower right of the frame.",
             "보통. 봉지 그림(그릇 · 면)이 유지되는가"),
    "E3-1b": (5, "캠핑 엔딩 E3", "Holding the orange cat-face can in my right hand in front of me. My gaze lifts and turns left, to my friend who sits just beyond the table and the prep table behind her, while the can stays in my hand at the right of the frame.",
              "보통. 맥주 버전. 캔 디자인이 유지되는가"),
    "E3-2": (5, "캠핑 엔딩 E3", "My gaze turns slowly to the right, away from my friend who sits just beyond the table (she slides out of the left edge of the frame), across the cream chair and the fire, to the firewood and the neighbouring campsite.",
             "식탁의 라면 봉지가 시작과 끝 모두에 있음. 대사(소리 · 자막): 친구 '야, 내 얘기 듣고 있어?'"),
    "E3-2b": (5, "캠핑 엔딩 E3", "Holding the orange cat-face can in my right hand. My gaze turns slowly to the right, away from my friend who sits just beyond the table (she slides out of the left edge of the frame), across the cream chair and the fire, to the firewood and the neighbouring campsite; the can stays in my hand at the lower right.",
              "맥주 버전 (M6일 때, 12/7 새 컷). 캔 디자인과 손가락 수가 유지되는가, 라면 봉지가 생기지 않는가"),
    # 12/5: E4는 정지 그림 두 장이던 것을 시작 그림만 넣는 영상 두 개로. 손은 넣지 않음 (테이블이 1.9m 앞이라 손이 닿지 않는 구도)
    "E4-0": (4, "캠핑 엔딩 E4", "Looking down at my own lap in the camping chair. My right knee bounces up and down fast and without stopping, a small quick jiggle from the heel, "
                                "and the fingers of my right hand drum on my thigh one after another, again and again. My left hand lies still on the other leg. "
                                "The bouncing and the drumming never stop during the clip; the chair, the ground and everything else stay still.",
             "무릎이 빠르고 작게 떨리는가(다리가 휘거나 늘어나지 않는가). 손가락 수가 유지되는가. 왼손 · 의자 · 바닥은 가만히 있는가"),
    "E4-3": (4, "캠핑 엔딩 E4", "Looking down at my own lap in the camping chair again; my right knee is still bouncing fast. In the first second and a half my friend, who sits in the chair right beside me, "
                                "reaches over from the right edge of the frame and lays her left hand flat on my right knee. Under her hand the bouncing slows and stops, and my own two hands lie still on my thighs. "
                                "Her hand stays on my knee, calm, until the end; nothing else moves.",
             "12/7 새 컷. 대사(소리 · 자막): 친구 '왜 이렇게 바빠?'. 손이 셋(내 손 둘 + 친구 손 하나)으로 유지되는가, 친구 손이 오른쪽에서 들어오는가, 무릎 떨림이 멈추는가"),
    "E4-1": (5, "캠핑 엔딩 E4", "A close look at the cup and the empty plates on the low table after the meal. My eyes keep hopping: cup, plate with chopsticks, crumpled tissue, back to the cup, "
                                "the other plate, the cup again, each stop shorter than the one before. Nothing on the table moves; only the firelight flickers on it.",
             "시선이 톡톡 튀는가(부드러운 패닝이 되지 않는가). 테이블 위 물건이 변하거나 움직이지 않는가"),
    "E4-2": (5, "캠핑 엔딩 E4", "The wider view of the table in front of me. For the first three seconds my eyes still hop between the things on the table and the fire behind it, "
                                "the hops getting slower and smaller. In the last two seconds the view comes to rest on the middle of the table and stays there, calm.",
             "앞 3초는 떠돌고 뒤 2초는 가라앉는가. 끝 화면이 시작 그림과 거의 같은 구도로 멈추는가"),
    "E4-1d": (5, "캠핑 엔딩 E4", "A close look at the cup and the empty plates on the low table after the meal. My eyes keep hopping: cup, plate with chopsticks, crumpled tissue, back to the cup, "
                                "the other plate, the cup again, each stop shorter than the one before. Nothing on the table moves; only the firelight flickers on it.",
             "시선이 톡톡 튀는가(부드러운 패닝이 되지 않는가). 테이블 위 물건이 변하거나 움직이지 않는가"),
    "E4-2d": (5, "캠핑 엔딩 E4", "The wider view of the table in front of me. For the first three seconds my eyes still hop between the things on the table and the fire behind it, "
                                "the hops getting slower and smaller. In the last two seconds the view comes to rest on the middle of the table and stays there, calm.",
             "앞 3초는 떠돌고 뒤 2초는 가라앉는가. 끝 화면이 시작 그림과 거의 같은 구도로 멈추는가"),
    "E5-1": (4, "캠핑 엔딩 E5", "My gaze lifts a little from the grill with the fresh meat to the table behind it, coming to rest on the orange noodle packet lying in front of the plates.",
             ""),
    "E5-1b": (4, "캠핑 엔딩 E5", "My gaze lifts a little from the grill with the fresh meat to the table behind it, coming to rest on the two orange cans standing beside the plates.",
              "맥주 버전"),
    "E5-2": (5, "캠핑 엔딩 E5", "I lean forward a little. My left hand reaches past the left side of the grill, never over the coals, to the table, picks up the orange noodle packet lying in front of the plates and brings it back in front of my chest as I sit back; my gaze tilts down to follow it. My right hand joins it, and my fingers grip the top edge of the packet and begin to tear it open. No tongs are on the grill or in the picture.",
             "어려움. 동작 도중에 컷이므로 뜯기 시작하는 데서 끝남. 손가락 수. 12/1: 손이 그릴 위를 지나가지 않는가 (왼쪽으로 돌아감), 시작 그림에 라면 봉지가 있는가"),
    "E5-2c": (5, "캠핑 엔딩 E5", "A still look down at the grill: a silver camping pot filled with water sits on the grate beside the strips of meat. The camera does not move. Thin steam begins to rise from the water and the coals glow.",
              "시작 그림만 넣음 (끝 그림 없음). 코펠 · 고기가 움직이지 않는가"),
    "E5-2b": (5, "캠핑 엔딩 E5", "Holding the orange cat-face can in my right hand above the grill. I raise the can up and forward in a toast toward the friends, and my gaze rises with it to the campsite and the fire.",
              "어려움. 맥주 버전. 캔 디자인, 손가락 수"),
    "E6-1": (5, "캠핑 엔딩 E6", "My gaze turns down and to the left, from the table with the leftover dishes to the cooler box and the olive backpack on the ground.",
             ""),
    "E6-1d": (5, "캠핑 엔딩 E6", "My gaze turns down and to the left, from the table with the leftover dishes and the silver drink can to the cooler box and the olive backpack on the ground.",
              "음료 캔 버전 (M3일 때만)"),
    "E6-2": (5, "캠핑 엔딩 E6", "My gaze returns from the cooler box and the backpack on the ground, up and to the right, back to the table with the leftover dishes.",
             ""),
    "E6-3": (5, "캠핑 엔딩 E6", "I lean forward a little and my gaze drops from the dishes on the table to the ground right in front of the table, where a reddish sauce stain lies on the dirt between me and the table. The front edge and the legs of the table stay visible at the top of the frame the whole time, and the olive backpack stays at the left edge.",
             "얼룩 모양이 끝 그림과 같은가. 12/1: 얼룩은 테이블 바로 앞 바닥. 테이블 다리가 끝까지 화면 위에 보이는가"),
    "E6-2d": (5, "캠핑 엔딩 E6", "My gaze returns from the cooler box and the backpack on the ground, up and to the right, back to the table with the leftover dishes and the silver drink can.",
               "음료 캔 버전 (M3일 때만). 캔이 끝 그림과 같은 자리에 있는가"),
    "E6-3d": (5, "캠핑 엔딩 E6", "I lean forward a little and my gaze drops from the dishes and the silver drink can on the table to the ground right in front of the table, where a reddish sauce stain lies on the dirt between me and the table. The front edge and the legs of the table stay visible at the top of the frame the whole time, and the olive backpack stays at the left edge.",
               "음료 캔 버전 (M3일 때만). 얼룩 모양이 끝 그림과 같은가. 12/1: 얼룩은 테이블 바로 앞 바닥. 테이블 다리가 끝까지 화면 위에 보이는가"),
}
SKIP = {"S1-3": "허브 화면에서 멈춤. 영상 없이 Unity가 마지막 프레임을 정지",
        "K0-1": "친구 전화 · 허브가 아닌 자리의 폰 화면(M3-1sp · M4-1p · M4-1gp): 장소가 안 보이는 폰 근접 그림 + Unity 화면 (영상 없음). 전화는 앞 영상이 끝나기 1초 전부터 벨소리를 겹침",
        "M3-1": "폰 근접 그림 + Unity 화면 (영상 없음)",
        "O-3": "차 안 폰 근접 그림 + Unity 화면 (영상 없음)"}
PILOT = ["O-2", "S1-1", "MA-2", "C4-1", "C6b-1", "M2-1b"]

m = json.load(io.open(J("Art", "Renders", "keyframes", "manifest.json"), encoding="utf-8"))
use, save = {}, {}
for f in m["frames"]:
    save[f["no"]] = f["save"]
    for u in f["uses"]:
        use[u] = f["no"]

pairs, info = {}, {}
# 컷 파일에 없는 이음 영상: 이미 있는 그림 두 장을 잇는다 (새 그림 없음)
EXTRA = {"M5-2a": ("M5-1 end", "M5-2 start", "mart", "어려움", "장난감 선반 앞에서 쪼그려 앉음 (M5-1과 M5-2 사이)"),
         # 12/5: 정지 그림(insert)이던 컷 중 움직임이 있어야 뜻이 통하는 것. 시작과 끝이 같은 그림이면 시작 그림만 넣는 영상
         "T-2": ("T-1 end", "T-2 end", "camp", "보통", "탄 고기를 집게로 집어 들어 봄"),
         "K2h-1": ("K2h-1 end", "K2h-1 end", "mart", "보통", "친구가 고기를 가지러 정육 코너로 뛰어감"),
         "E4-0": ("E4-0 end", "E4-0 end", "camp", "보통", "내 무릎을 내려다봄: 다리를 떨고 손가락으로 두드림"),   # 12/6 새 컷 (C72)
         "E4-3": ("E4-0 end", "E4-3 end", "camp", "보통", "옆자리 친구가 내 무릎에 손을 얹음: 다리 떨림이 멈춤"),   # 12/7 새 컷 (C72 → C76)
         "E4-1d": ("E4-1d end", "E4-1d end", "camp", "보통", "컵 근접: 가만히 못 있는 시선 (음료 캔 버전)"),
         "E4-2d": ("E4-2d end", "E4-2d end", "camp", "쉬움", "테이블 앞쪽: 시선이 떠돌다 가라앉음 (음료 캔 버전)"),
         "E4-1": ("E4-1 end", "E4-1 end", "camp", "보통", "컵 근접: 가만히 못 있는 시선"),
         "E4-2": ("E4-2 end", "E4-2 end", "camp", "쉬움", "테이블 앞쪽: 시선이 떠돌다 가라앉음")}
for sc in ("mart", "camp"):
    for c in json.load(io.open(J("Art", "Blender", "layout", f"{sc}_cuts.json"), encoding="utf-8"))["cuts"]:
        a, b = use.get(c["id"] + " start"), use.get(c["id"] + " end")
        if not a or not b or c.get("kind") == "insert":
            continue
        pairs.setdefault((a, b), []).append(c["id"])
        info[c["id"]] = {"scene": sc, "level": c.get("level", ""), "title": c.get("title") or c.get("note", ""), "note": c.get("note", ""),
                         "tongs": any(it.get("prop") == "tongs" and it.get("rest") for w in ("start", "end") for it in c[w].get("held", []))}

for _k, (_a, _b, _sc, _lv, _t) in EXTRA.items():
    pairs.setdefault((use[_a], use[_b]), []).append(_k)
    info[_k] = {"scene": _sc, "level": _lv, "title": _t, "note": _t}

jobs, skipped, unknown = [], [], []
by_first = {}
for (a, b), ids in pairs.items():
    key = next((i for i in ids if i in JOBS), None)
    if key:
        by_first[key] = (a, b, ids)
    elif any(i in SKIP for i in ids):
        skipped.append((ids, next(SKIP[i] for i in ids if i in SKIP)))
    else:
        unknown.append(ids)
if unknown:
    raise SystemExit(f"프롬프트가 없는 컷: {unknown}")
missing = [k for k in JOBS if k not in by_first]
if missing:
    raise SystemExit(f"JOBS에 있지만 컷 파일에 없는 것: {missing}")

too_long = []
for key, (sec, group, motion, check) in JOBS.items():
    a, b, ids = by_first[key]
    sc = info[key]["scene"]
    hold = a == b
    use_end = (not hold) and key in END_OK   # 끝 그림을 모델에 넣는가
    sec = SEC.get(key, sec)
    assert MIN_SEC <= sec <= MAX_SEC and sec == int(sec), (key, sec)
    kind = KIND.get(key, "gaze")
    # 순서: 1인칭 선언 → 이 컷의 움직임 → 시간 배분 → 몸의 느낌 → 끝에서 멈춤 → 배경 사람 · 불 → 공통 규칙
    prompt = (POV + motion + (" " + BEATS[key] if key in BEATS else "") + "\n\n" + (FEEL[kind].replace(TURN_FIRST, "I walk straight ahead without turning. ") if key in STRAIGHT else FEEL[kind])
              + ("" if hold or key in NO_SETTLE else SETTLE if use_end else SETTLE_FREE)
              + life(key, sc) + (CAMP if sc == "camp" and key not in ("O-2", "O-4", "K3-1b", "K3-2") else "")
              + (TONGS if info[key].get("tongs") else "") + "\n\n" + (STYLE.replace(STAY, WALKERS) if key in WALKING_PEOPLE else STYLE))
    if not use_end:   # 끝 그림이 없으므로 "마지막 프레임에 맞춰라"는 말을 뺀다
        prompt = prompt.replace(STAY, STAY_FREE).replace(WALKERS, WALKERS_FREE).replace(", each ending where the last frame shows", "")   # 마지막은 O-2의 움직임 문장
        assert "last frame" not in prompt, key
    if len(prompt) > PROMPT_MAX:
        too_long.append((key, len(prompt)))
    medias = [{"role": "start_image", "file": save[a]}] + ([{"role": "end_image", "file": save[b]}] if use_end else [])
    jobs.append({"id": key, "cuts": ids, "group": group, "scene": sc, "sec": sec, "kind": kind, "level": info[key]["level"],
                 "start": save[a], "end": save[b] if use_end else None, "start_no": a, "end_no": b if use_end else None,
                 # target: 영상이 이르러야 할 끝 장면 (모델에 넣지 않는 컷에서도 검수 기준으로 남김)
                 "target": None if hold else save[b], "target_no": None if hold else b,
                 "title": info[key]["title"], "prompt": prompt,
                 "check": check, "save": f"Art/Video/{sc}/{key}_v01.mp4", "credits": sec * CREDIT_PER_SEC,
                 # MCP(generate_video)에 그대로 넣는 값. medias의 file은 올린 뒤 받은 media id로 바꿔 넣는다 (Tools/video_run.py)
                 "request": dict(MODEL, duration=sec, medias=medias)})
if too_long:
    raise SystemExit(f"프롬프트가 {PROMPT_MAX}자를 넘음: {too_long}")
# 이어 뽑기: 이 영상의 시작 그림이 다른 영상의 끝 장면이면, 그 영상의 마지막 프레임에서 시작한다.
# 앞 영상이 하나면 그대로 잇고, 여럿이면(갈래가 다시 모이는 곳) 하나의 그림에서 시작해야 하므로 완성 그림을 쓰고 화면 전환으로 가린다.
ends_at = {}
for j in jobs:
    if j["target_no"]:
        ends_at.setdefault(j["target_no"], []).append(j["id"])
_by = {j["id"]: j for j in jobs}
_ord = {j["id"]: n for n, j in enumerate(jobs)}
for j in jobs:
    prev = [i for i in ends_at.get(j["start_no"], []) if i != j["id"]]
    # 서로가 서로의 끝에서 시작하는 한 쌍(E6-1 ↔ E6-2)은 먼저 나오는 쪽을 그림에서 시작한다
    if len(prev) == 1 and _by[prev[0]]["start_no"] == j["target_no"] and _ord[prev[0]] > _ord[j["id"]]:
        prev = []
    j["chain_from"] = prev
    j["start_rule"] = "그림" if not prev else "앞 영상의 마지막 프레임" if len(prev) == 1 else "그림 (앞 영상이 여럿: 전환으로 가림)"

os.makedirs(J("Art", "Video"), exist_ok=True)
json.dump({"model": MODEL, "credit_per_sec": CREDIT_PER_SEC, "pilot": PILOT, "jobs": jobs}, io.open(J("Art", "Video", "video_jobs.json"), "w", encoding="utf-8", newline="\n"), ensure_ascii=False, indent=1)

total = sum(j["credits"] for j in jobs)
hard = [j for j in jobs if j["level"] == "어려움"]
rel = lambda p: "../" + p
L = []
A = L.append
A("# 영상 생성 명세서 (본 제작 2단계)\n")
A("> 이 문서는 `python Tools/build_video_spec.py`가 만든다. 고칠 때는 스크립트의 `JOBS`를 고치고 다시 실행한다.")
A("> 그림과 함께 보려면 `Docs/VIDEO_SPEC.html`을 브라우저로 연다 (같은 내용, 프롬프트 복사 단추 있음).")
A("> 키 프레임 118장은 모두 완성됐다 (`Art/Renders/keyframes/{mart,camp}/styled/`). 여기서는 그 그림을 시작 · 끝 프레임으로 넣어 영상을 만든다.\n")
A("## 한눈에\n")
A("| 항목 | 값 |\n| --- | --- |")
A(f"| 만들 영상 | **{len(jobs)}개** (마트 {sum(j['scene']=='mart' for j in jobs)} · 캠핑/차 {sum(j['scene']=='camp' for j in jobs)}), 그중 어려움 {len(hard)}개 |")
A(f"| 예상 크레딧 | Kling 3.0 (pro · 소리 끔) 기준 한 번씩 **약 {total:.0f}크레딧** (초당 {CREDIT_PER_SEC}, 합계 {sum(j['sec'] for j in jobs)}초). 다시 뽑기를 넉넉히 잡아 1.5배면 약 {total*1.5:.0f} |")
A(f"| 비교 | MAGI-2로 전부 뽑으면 약 {sum(max(4, j['sec']) for j in jobs)*ALT_PER_SEC:.0f}크레딧 (초당 {ALT_PER_SEC}, 가장 짧은 길이 4초). Kling으로 두 번 안 되는 컷에만 쓴다 |")
A("| 견적 날짜 | 2026-12-04, Higgsfield 견적 도구 (Kling 3.0 pro · 소리 끔: 3초 5.25 · 5초 8.75 / MAGI-2 5초 12.5 / Wan 3.0 1080p 5초 15). 요금은 바뀔 수 있으니 생성 직전의 견적을 따른다 |\n")
A("## 공통 설정\n")
A("| 항목 | 값 |\n| --- | --- |")
A("| 모델 | **Kling 3.0** (`kling3_0`, mode `pro`, sound `off`). 시작 · 끝 프레임 지원, 길이 3~15초. Higgsfield MCP로 생성 (`Tools/video_run.py`). 두 번 뽑아도 안 되면 MAGI-2 |")
A(f"| 시작 프레임 · 끝 프레임 | **시작 그림만 넣는다** (12/7 결정). 시작 · 끝 그림에 같은 물건이 함께 보이면 두 그림의 작은 차이 때문에 영상 중간에 물건 · 색이 바뀌므로, 끝 그림은 두 화면에 같은 물건이 하나도 없는 {len(END_OK)}개 컷({' · '.join(sorted(END_OK))})에만 넣는다. 나머지 컷의 끝 그림은 검수 기준. 이어지는 컷은 앞 영상의 마지막 프레임에서 시작 |")
A("| 화면비 · 해상도 | 16:9 · 1080p. 그림은 1672×941이지만 그대로 넣는다 (따로 키우지 않음) |")
A("| 길이 | 컷마다 표의 값. 5초 고정이 아니라 움직임에 맞춘 3~10초 (걷는 거리 · 고개 회전량 · 손 동작 수로 정함. 스크립트의 `SEC`). 가장 짧은 길이는 3초 |")
A("| 소리 | **끔** (sound off). 소리는 따로 만든다 |")
A("| 프롬프트 다듬기 | 적힌 그대로 넣는다 (고쳐 쓰지 않음) |")
A("| 저장 | 표의 경로. 다시 뽑으면 `_v02`, `_v03`. 버린 것도 지우지 않는다 |")
A("| 다시 뽑기 | 같은 설정으로 최대 2번. 그래도 안 되면 메모를 남기고 다음 컷으로 |")
A("| 기록 | 뽑을 때마다 `Docs/SHOT_LOG.md`에 한 줄 |\n")
A("## 순서\n")
A(f"1. **먼저 6개만** 뽑아서 같이 본다: {' · '.join(PILOT)} (차로 도착 / 걷기 / 폰 들기 / 고개 들기 / 일어나 걷기 / 손 동작). 여기서 모델과 프롬프트 말투를 확정한다.")
A("2. 괜찮으면 아래 표의 순서대로 묶음 하나씩. 묶음이 끝날 때마다 확인을 받는다.")
A("3. 어려움 컷은 맨 나중에. 다시 뽑을 횟수를 넉넉히 잡는다.\n")
A("## 받은 뒤 확인 (영상마다)\n")
A("1. 첫 프레임이 넣은 그림과 같은가. 끝 그림을 넣은 영상은 마지막 프레임도 같은가. 끝 그림을 넣지 않은 영상은 끝 장면이 기준 그림과 같은 구도에 이르렀는가, 그리고 처음에 보이던 물건 · 색이 끝까지 그대로인가 (화면 전체 평균이 아니라 물체별로 확대해서)")
A("2. 물건이 일그러지거나 개수가 바뀌거나 새로 생기지 않는가")
A("3. 사람 얼굴이 생기지 않았는가, 글자가 생기거나 바뀌지 않았는가")
A("4. 로우폴리 모양과 색이 유지되는가 (사실적인 질감 · 새 그림자가 생기면 다시)")
A("5. 손이 나오는 컷: 손가락 수, 회색 후드 소매")
A("6. 1인칭으로 보이는가: 고개 · 몸이 사람처럼 움직이는가 (일정한 속도로 미끄러지는 팬 · 달리 · 짐벌처럼 보이면 다시). 반대로 너무 흔들리지 않는가")
A("7. 배경 사람이 마네킹처럼 멈춰 있지 않은가. 반대로 걸어 나가거나, 얼굴을 이쪽으로 돌리거나, 사람 수가 바뀌지 않는가\n")
A("1~3이 안 되면 다시 뽑는다. 4~7만 아쉬우면 프롬프트의 움직임 문장만 고쳐 한 번 더.\n")
A("## 영상으로 만들지 않는 컷\n")
for ids, why in skipped:
    A(f"- {' · '.join(ids)}: {why}")
A("- 근접 그림 컷(K2a-1 · K2b-1 · K2d-1 · K2f-1 · K2h-1 · K2k-1 · K2m-1 · K2n-1 · M1-3 · T-2 · E1-2 · E4-1 · E4-2과 그 음료 캔 버전): 정지 그림 + Unity의 미세한 흔들림\n")
A("## 전체 목록\n")
A("| # | 영상 | 같이 쓰는 컷 | 시작 → 끝 | 길이 | 난이도 | 크레딧 |\n| --- | --- | --- | --- | --- | --- | --- |")
for n, j in enumerate(jobs, 1):
    others = " · ".join(i for i in j["cuts"] if i != j["id"]) or "-"
    A(f"| {n} | [{j['id']}](#{j['id'].lower()}) | {others} | {j['start_no']} → {j['end_no'] or ('(' + j['target_no'] + ')' if j['target_no'] else '(시작만)')} | {j['sec']}초 | {j['level']} | {j['credits']:g} |")
A("")
group = None
for j in jobs:
    if j["group"] != group:
        group = j["group"]
        A(f"\n---\n\n## {group}\n")
    A(f"### {j['id']}\n")
    A(f"{j['title']}" + (f" (같이 쓰는 컷: {' · '.join(i for i in j['cuts'] if i != j['id'])})" if len(j["cuts"]) > 1 else "") + "\n")
    if j["chain_from"]:
        A(f"시작: {j['start_rule']} ({' · '.join(j['chain_from'])})\n")
    if not j["end"] and j["target"]:
        A("| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |\n| --- | --- |")
        A(f"| ![]({rel(j['start'])}) | ![]({rel(j['target'])}) |")
        A(f"| `{j['start']}` | `{j['target']}` |\n")
    elif j["end"]:
        A("| 시작 프레임 | 끝 프레임 |\n| --- | --- |")
        A(f"| ![]({rel(j['start'])}) | ![]({rel(j['end'])}) |")
        A(f"| `{j['start']}` | `{j['end']}` |\n")
    else:
        A("| 시작 프레임 (끝 프레임 없음) |\n| --- |")
        A(f"| ![]({rel(j['start'])}) |")
        A(f"| `{j['start']}` |\n")
    A(f"- 길이: {j['sec']}초 · 난이도: {j['level']} · 예상 {j['credits']:g}크레딧")
    A(f"- 저장: `{j['save']}`")
    if j["check"]:
        A(f"- 특히 볼 것: {j['check']}")
    A("\n```\n" + j["prompt"] + "\n```\n")
io.open(J("Docs", "VIDEO_SPEC.md"), "w", encoding="utf-8", newline="\n").write("\n".join(L) + "\n")
# ---------- HTML (그림이 바로 보이는 판) ----------
E = html.escape
CSS = """
:root{--bg:#f6f5f2;--card:#fff;--ink:#1d2433;--sub:#5d6677;--line:#dcdad3;--acc:#c8621e;--code:#f0eee8;--hard:#b3261e}
@media (prefers-color-scheme:dark){:root{--bg:#141922;--card:#1c2330;--ink:#e8eaf0;--sub:#9aa3b5;--line:#2e3747;--acc:#f0935a;--code:#111620;--hard:#ff8a80}}
*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--ink);font:16px/1.65 "Pretendard","Malgun Gothic",system-ui,sans-serif}
main{max-width:1100px;margin:0 auto;padding:24px 16px 80px}
h1{font-size:28px;margin:8px 0 4px}h2{font-size:22px;margin:48px 0 12px;padding-top:12px;border-top:2px solid var(--line);scroll-margin-top:56px}h3{font-size:19px;margin:0 0 4px}
p.lead{color:var(--sub);margin:0 0 20px}
nav{position:sticky;top:0;z-index:5;background:var(--bg);border-bottom:1px solid var(--line);padding:8px 16px;display:flex;gap:6px;overflow-x:auto;white-space:nowrap}
nav a{color:var(--sub);text-decoration:none;font-size:14px;padding:4px 10px;border:1px solid var(--line);border-radius:99px}nav a:hover{color:var(--acc);border-color:var(--acc)}
.wrap{overflow-x:auto}table{border-collapse:collapse;width:100%;font-size:15px;background:var(--card)}th,td{border:1px solid var(--line);padding:6px 10px;text-align:left;vertical-align:top}th{color:var(--sub);font-weight:600;white-space:nowrap}
td.n{text-align:right;font-variant-numeric:tabular-nums;white-space:nowrap}a{color:var(--acc)}
.job{background:var(--card);border:1px solid var(--line);border-radius:10px;padding:16px;margin:16px 0;scroll-margin-top:56px}
.job.pilot{border-color:var(--acc)}.tag{display:inline-block;font-size:12px;font-weight:400;padding:1px 8px;border-radius:99px;border:1px solid var(--line);color:var(--sub);margin-left:6px;vertical-align:middle}
.tag.hard{color:var(--hard);border-color:var(--hard)}.tag.pilot{color:var(--acc);border-color:var(--acc)}
.pair{display:grid;grid-template-columns:1fr 1fr;gap:10px;margin:12px 0}.pair.one{grid-template-columns:1fr;max-width:540px}
figure{margin:0}figure img{width:100%;aspect-ratio:1672/941;display:block;border-radius:6px;background:#000}figcaption{font-size:13px;color:var(--sub);margin-top:4px;word-break:break-all}
ul.meta{margin:8px 0;padding-left:20px}code{background:var(--code);padding:1px 5px;border-radius:4px;font-size:.9em}
.prompt{position:relative}pre{background:var(--code);border:1px solid var(--line);border-radius:6px;padding:40px 12px 12px;margin:8px 0 0;white-space:pre-wrap;font:14px/1.55 Consolas,monospace}
button{position:absolute;top:8px;right:8px;font:13px inherit;padding:3px 10px;border:1px solid var(--line);border-radius:6px;background:var(--card);color:var(--ink);cursor:pointer}button:hover{border-color:var(--acc);color:var(--acc)}
@media (max-width:640px){.pair{grid-template-columns:1fr}}
"""
groups = []
for j in jobs:
    if j["group"] not in groups:
        groups.append(j["group"])
gid = {g: f"g{n}" for n, g in enumerate(groups)}
md = lambda s: re.sub(r"`([^`]+)`", r"<code>\1</code>", re.sub(r"\*\*([^*]+)\*\*", r"<b>\1</b>", E(s)))
H = []
B = H.append
B(f'<!doctype html><html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>영상 생성 명세서</title><style>{CSS}</style></head><body>')
B('<nav><a href="#top">처음</a><a href="#list">전체 목록</a>' + "".join(f'<a href="#{gid[g]}">{E(g)}</a>' for g in groups) + "</nav>")
B('<main id="top"><h1>영상 생성 명세서</h1>')
B('<p class="lead">본 제작 2단계. 완성된 키 프레임 118장을 시작 · 끝 프레임으로 넣어 영상을 만든다. 이 파일은 <code>python Tools/build_video_spec.py</code>가 만든다 (직접 고치지 않는다). 그림을 누르면 원본이 열린다.</p>')


def table(rows):
    B('<div class="wrap"><table>')
    for r in rows:
        B(f"<tr><th>{md(r[0])}</th><td>{md(r[1])}</td></tr>")
    B("</table></div>")


B("<h2>한눈에</h2>")
table([("만들 영상", f"**{len(jobs)}개** (마트 {sum(j['scene']=='mart' for j in jobs)} · 캠핑/차 {sum(j['scene']=='camp' for j in jobs)}), 그중 어려움 {len(hard)}개"),
       ("예상 크레딧", f"Kling 3.0 (pro · 소리 끔) 기준 한 번씩 **약 {total:.0f}크레딧** (초당 {CREDIT_PER_SEC}, 합계 {sum(j['sec'] for j in jobs)}초). 다시 뽑기를 넉넉히 잡아 1.5배면 약 {total*1.5:.0f}"),
       ("비교", f"MAGI-2로 전부 뽑으면 약 {sum(max(4, j['sec']) for j in jobs)*ALT_PER_SEC:.0f}크레딧 (초당 {ALT_PER_SEC}, 가장 짧은 길이 4초). Kling으로 두 번 안 되는 컷에만 쓴다"),
       ("견적 날짜", "2026-12-04, Higgsfield 견적 도구 (Kling 3.0 pro · 소리 끔: 3초 5.25 · 5초 8.75 / MAGI-2 5초 12.5 / Wan 3.0 1080p 5초 15). 요금은 바뀔 수 있으니 생성 직전의 견적을 따른다")])
B("<h2>공통 설정</h2>")
table([("모델", "**Kling 3.0** (`kling3_0`, mode `pro`, sound `off`). 시작 · 끝 프레임 지원, 길이 3~15초. Higgsfield MCP로 생성 (`Tools/video_run.py`). 두 번 뽑아도 안 되면 MAGI-2"),
       ("시작 · 끝 프레임", f"**시작 그림만 넣는다** (12/7 결정). 시작 · 끝 그림에 같은 물건이 함께 보이면 두 그림의 작은 차이 때문에 영상 중간에 물건 · 색이 바뀌므로, 끝 그림은 두 화면에 같은 물건이 하나도 없는 {len(END_OK)}개 컷({' · '.join(sorted(END_OK))})에만 넣는다. 나머지 컷의 끝 그림은 검수 기준. 이어지는 컷은 앞 영상의 마지막 프레임에서 시작"),
       ("화면비 · 해상도", "16:9 · 1080p. 그림은 1672×941이지만 그대로 넣는다 (따로 키우지 않음)"),
       ("길이", "영상마다 적힌 값. 5초 고정이 아니라 움직임에 맞춘 3~10초 (걷는 거리 · 고개 회전량 · 손 동작 수로 정함. 스크립트의 `SEC`). 가장 짧은 길이는 3초"),
       ("소리", "**끔** (sound off). 소리는 따로 만든다"),
       ("프롬프트 다듬기", "적힌 그대로 넣는다 (고쳐 쓰지 않음)"),
       ("저장", "영상마다 적힌 경로. 다시 뽑으면 `_v02`, `_v03`. 버린 것도 지우지 않는다"),
       ("다시 뽑기", "같은 설정으로 최대 2번. 그래도 안 되면 메모를 남기고 다음 컷으로"),
       ("기록", "뽑을 때마다 `Docs/SHOT_LOG.md`에 한 줄")])
B("<h2>순서</h2><ol>")
B("<li><b>먼저 6개만</b> 뽑아서 같이 본다: " + " · ".join(f'<a href="#{p}">{p}</a>' for p in PILOT) + " (차로 도착 / 걷기 / 폰 들기 / 고개 들기 / 일어나 걷기 / 손 동작). 여기서 모델과 프롬프트 말투를 확정한다.</li>")
B("<li>괜찮으면 전체 목록의 순서대로 묶음 하나씩. 묶음이 끝날 때마다 확인을 받는다.</li><li>어려움 컷은 맨 나중에. 다시 뽑을 횟수를 넉넉히 잡는다.</li></ol>")
B("<h2>받은 뒤 확인 (영상마다)</h2><ol>" + "".join(f"<li>{E(s)}</li>" for s in [
    "첫 프레임이 넣은 그림과 같은가. 끝 그림을 넣은 영상은 마지막 프레임도 같은가. 끝 그림을 넣지 않은 영상은 끝 장면이 기준 그림과 같은 구도에 이르렀는가, 그리고 처음에 보이던 물건 · 색이 끝까지 그대로인가 (화면 전체 평균이 아니라 물체별로 확대해서)",
    "물건이 일그러지거나 개수가 바뀌거나 새로 생기지 않는가",
    "사람 얼굴이 생기지 않았는가, 글자가 생기거나 바뀌지 않았는가",
    "로우폴리 모양과 색이 유지되는가 (사실적인 질감 · 새 그림자가 생기면 다시)",
    "손이 나오는 컷: 손가락 수, 회색 후드 소매",
    "1인칭으로 보이는가: 고개 · 몸이 사람처럼 움직이는가 (일정한 속도로 미끄러지는 팬 · 달리 · 짐벌처럼 보이면 다시). 반대로 너무 흔들리지 않는가",
    "배경 사람이 마네킹처럼 멈춰 있지 않은가. 반대로 걸어 나가거나, 얼굴을 이쪽으로 돌리거나, 사람 수가 바뀌지 않는가"]) + "</ol><p>1~3이 안 되면 다시 뽑는다. 4~7만 아쉬우면 프롬프트의 움직임 문장만 고쳐 한 번 더.</p>")
B("<h2>영상으로 만들지 않는 컷</h2><ul>" + "".join(f"<li>{E(' · '.join(ids))}: {E(why)}</li>" for ids, why in skipped))
B("<li>근접 그림 컷(K2a-1 · K2b-1 · K2d-1 · K2f-1 · K2h-1 · K2k-1 · K2m-1 · K2n-1 · M1-3 · T-2 · E1-2 · E4-1 · E4-2과 그 음료 캔 버전): 정지 그림 + Unity의 미세한 흔들림</li></ul>")
B('<h2 id="list">전체 목록</h2><div class="wrap"><table><tr><th>#</th><th>영상</th><th>묶음</th><th>같이 쓰는 컷</th><th>시작 → 끝</th><th>길이</th><th>난이도</th><th>크레딧</th></tr>')
for n, j in enumerate(jobs, 1):
    others = " · ".join(i for i in j["cuts"] if i != j["id"]) or "-"
    B(f'<tr><td class="n">{n}</td><td><a href="#{j["id"]}">{j["id"]}</a></td><td>{E(j["group"])}</td><td>{E(others)}</td><td>{j["start_no"]} → {j["end_no"] or ("(" + j["target_no"] + ")" if j["target_no"] else "(시작만)")}</td><td class="n">{j["sec"]}초</td><td>{E(j["level"])}</td><td class="n">{j["credits"]:g}</td></tr>')
B("</table></div>")
fig = lambda p, cap: f'<figure><a href="../{p}" target="_blank"><img loading="lazy" src="../{p}" alt="{cap}"></a><figcaption>{cap} · <code>{E(p)}</code></figcaption></figure>'
group = None
for n, j in enumerate(jobs, 1):
    if j["group"] != group:
        group = j["group"]
        B(f'<h2 id="{gid[group]}">{E(group)}</h2>')
    pilot = j["id"] in PILOT
    B(f'<section class="job{" pilot" if pilot else ""}" id="{j["id"]}"><h3>{n}. {j["id"]}' + ('<span class="tag pilot">먼저 6개</span>' if pilot else "")
      + (f'<span class="tag{" hard" if j["level"] == "어려움" else ""}">{E(j["level"])}</span>' if j["level"] else "") + "</h3>")
    B(f'<div>{E(j["title"])}' + (f' (같이 쓰는 컷: {E(" · ".join(i for i in j["cuts"] if i != j["id"]))})' if len(j["cuts"]) > 1 else "") + "</div>")
    if j["chain_from"]:
        B(f'<div>시작: {E(j["start_rule"])} ({E(" · ".join(j["chain_from"]))})</div>')
    if not j["end"] and j["target"]:
        B('<div class="pair">' + fig(j["start"], "시작 프레임") + fig(j["target"], "끝 장면 기준 (모델에 넣지 않음 · 검수용)") + "</div>")
    elif j["end"]:
        B('<div class="pair">' + fig(j["start"], "시작 프레임") + fig(j["end"], "끝 프레임") + "</div>")
    else:
        B('<div class="pair one">' + fig(j["start"], "시작 프레임 (끝 프레임 없음)") + "</div>")
    B(f'<ul class="meta"><li>길이 <b>{j["sec"]}초</b> · 예상 {j["credits"]:g}크레딧</li><li>저장: <code>{E(j["save"])}</code></li>' + (f'<li>특히 볼 것: {E(j["check"])}</li>' if j["check"] else "") + "</ul>")
    B(f'<div class="prompt"><button type="button">복사</button><pre>{E(j["prompt"])}</pre></div></section>')
B("""</main><script>
document.addEventListener('click',function(e){var b=e.target.closest('button');if(!b)return;var t=b.nextElementSibling.textContent;
function done(){b.textContent='복사됨';setTimeout(function(){b.textContent='복사'},1200)}
if(navigator.clipboard&&window.isSecureContext){navigator.clipboard.writeText(t).then(done)}else{var a=document.createElement('textarea');a.value=t;document.body.appendChild(a);a.select();document.execCommand('copy');a.remove();done()}});
</script></body></html>""")
io.open(J("Docs", "VIDEO_SPEC.html"), "w", encoding="utf-8", newline="\n").write("\n".join(H) + "\n")

print("ok", len(jobs), "videos", f"{total:g} credits", "skipped", len(skipped))
