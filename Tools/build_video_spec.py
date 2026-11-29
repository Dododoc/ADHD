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

CREDIT_PER_SEC = 2.5   # MAGI-2 1080p, 소리 끔 (11/29 견적: 4초 10, 5초 12.5)
ALT_PER_SEC = 16       # Seedance 2.5 omni_reference 1080p (5초 80)

STYLE = ("Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. "
         "Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. "
         "Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces "
         "to the camera, and settle into exactly the pose shown in the last frame. "
         "No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.")
CAMP = " The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly."
WALK = " Natural human walking: subtle head bob, smooth start and a gentle stop."

# 11/29: 시작 · 끝 그림에서 사람 자세가 똑같아서 그대로 두면 마네킹처럼 멈춘다. 영상마다 '제자리에서 하는 일'을 적는다.
# 사람이 자리를 옮겨야 하는 컷은 프롬프트로 안 되고 끝 그림을 새로 만든다 (T-3: 친구가 식탁 앞까지 옴. camp_cuts.json의 VAR_friendnear).
HUB = (" In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works with his back to me, "
       "and the shopper on the right reaches toward the shelf and lowers his arm again.")
BUTCHER = " Behind the counter the butcher keeps working with his back to me: his shoulders and arms move a little as he wraps something."
TASTE_WIDE = " At the tasting stand the staff member stirs the pot slowly, thin steam rises from it, and the shopper beside the stand shifts her weight."
TASTE_CLOSE = (" Thin steam rises from the pot and the broth simmers gently; behind the pot the staff member's hands move a little as she arranges the cups, "
               "and the shopper in the back shifts slightly.")
ESCALATOR = " The escalator steps glide upward continuously."
CHECKOUT = " The cashier scans items with small arm movements, the conveyor belt creeps forward, and any shopper at another lane shifts their weight."
FRIENDS = (" Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements "
           "and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me.")
NEIGHBOURS = " Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two."
LIFE = {
    "S1-1": HUB, "MA-2": HUB, "MA-2r": HUB, "MA-8": HUB, "M4-2": HUB, "M5-1": HUB,
    "MA-1": HUB + BUTCHER,
    "MA-3": HUB + ESCALATOR + " The shopper near the toy shelves looks along the shelf with a small head movement.",
    "M1-1": BUTCHER, "M1-1m": BUTCHER, "M1-1mr": BUTCHER,
    "M2-1": BUTCHER + TASTE_WIDE, "M2-1b": TASTE_CLOSE, "M2-1c": TASTE_CLOSE, "M2-2": TASTE_CLOSE,
    "M6-1": ESCALATOR + " The shopper standing at the drinks fridge shifts her weight and tilts her head while choosing.",
    "K1-1": CHECKOUT, "K2-1": CHECKOUT, "K3-1": CHECKOUT,
    "C1c-1": FRIENDS + " The neighbouring family is alive: the man in blue shifts his weight, the children fidget, the adults by the far tent talk with small gestures.",
    "C1c-2": " The man in blue in front moves his arms, the child at the table fidgets, the two adults by the tent talk with small gestures and the small child between them takes a step; nobody leaves their place.",
    "T-1": NEIGHBOURS + " Thin smoke rises from the meat on the grill.",
    "C4-1": FRIENDS + NEIGHBOURS,
    "T-3": "",   # 사람 움직임을 본문에 직접 적음 (한 명이 걸어옴)
    "E5-2c": " The water surface trembles and the meat sizzles with a thin wisp of smoke.",
}
NO_PEOPLE = {"O-4", "K3-2", "C3-1", "C4-2", "E1-1", "E1-1d", "E5-1", "E5-2", "E6-1", "E6-1d", "E6-2", "E6-3"}


def life(key, scene):
    if key in LIFE:
        return LIFE[key]
    return FRIENDS + NEIGHBOURS if scene == "camp" and key not in NO_PEOPLE else ""

# 영상 ID(대표 컷): (길이 초, 묶음, 움직임 프롬프트, 특히 볼 것)
JOBS = {
    # ── 마트: 시작
    "S0-1": (5, "마트 시작", "First-person view, standing still behind the shopping cart in the aisle. My right hand lets go of the cart handle, dips out of the bottom of the frame to my pocket and comes back up holding a smartphone upright at chest height. At the same time my gaze tilts down from the aisle to the phone. My left hand never leaves the red handle. The phone screen stays plain dark the whole time.",
             "폰이 주머니(화면 아래)에서 올라오는가. 화면이 끝까지 꺼져 있는가"),
    "S0-2": (4, "마트 시작", "I lower the phone out of the bottom of the frame and put it away while lifting my head. My gaze rises from the phone, glances briefly at the right-hand shelves, then settles straight down the aisle. My right hand returns to the red handle so both hands grip it at the end.",
             "끝에 두 손이 손잡이에 있는가"),
    "S1-1": (6, "마트 시작", "I push the shopping cart forward down the aisle, walk about six meters, then slow down and stop in the open area in front of the butcher counter. The cart stays in front of me at the bottom of the frame." + WALK,
             "마지막 프레임이 허브 그림과 같은가 (여기서 화면이 멈추고 생각을 고름). 시계 15:02 · 1+1 표지가 일그러지지 않는가"),
    # ── 마트: 초기 생각 (허브에서 출발)
    "MA-1": (5, "마트 초기 생각", "I push the cart straight ahead across the open floor and stop gently in front of the butcher showcase, so the meat trays fill the lower half of the view. As I stop, my hands slide off the handle and drop out of the frame." + WALK,
             "끝 그림에는 손이 없음. 손이 자연스럽게 화면 밖으로 내려가는가"),
    "MA-2": (4, "마트 초기 생각", "Standing still. My right hand leaves the cart handle, goes down to my pocket below the frame and comes back up holding a smartphone upright at chest height. My gaze tilts down to the phone, so the store slides up out of view and the cart basket is seen from above. My left hand stays on the red handle. The phone screen stays plain dark.",
             "마트에서 폰을 드는 공용 영상 (K0-1 · MA-2 · MA-5 · MA-6). 화면 내용은 Unity가 그림"),
    "MA-2r": (4, "마트 초기 생각", "I lower the phone out of the bottom of the frame and put it in my pocket while lifting my head. My gaze rises from the cart basket to the wide view of the store. My right hand returns to the red handle so both hands grip it at the end.",
              "폰을 내리는 공용 영상 (MA-2r · MA-5r · MA-6r). 편집에서 2초로 줄여 씀. M3-2도 이 영상을 쓰고 시계 숫자(15:40)는 편집으로 바꿈"),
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
               "편집에서 2초로 줄여 씀"),
    "M2-1": (5, "마트 분기 M2 시식", "I turn away from the butcher showcase to the left and walk a few steps to the noodle tasting stand, stopping in front of it. The cart leaves the bottom of the frame as I turn." + WALK,
             "시식대 직원 · 손님이 얼굴을 돌리지 않는가"),
    "M2-1b": (4, "마트 분기 M2 시식", "Standing at the tasting stand, the camera barely moves. My right hand picks up the small paper tasting cup of noodles from the counter and lifts it toward my mouth, until the cup with its wooden pick fills the lower part of the view.",
              "어려움. 동작 도중에 컷이므로 컵이 올라오는 중간에서 끝나도 됨. 냄비 · 안내판이 그대로인가"),
    "M2-1c": (4, "마트 분기 M2 시식", "I lower the tasting cup from in front of my face, down and out of the bottom of the frame, so the pot and the sign on the stand are fully visible again. The camera barely moves.",
              "어려움. 컵 하나만 움직이는가"),
    "M2-2": (5, "마트 분기 M2 시식", "My hands take one orange noodle multipack from the stack on the counter and lift it up briefly. Then my gaze follows the pack down as I lay it into the shopping cart beside the green box, ending looking straight down into the cart basket.",
             "어려움. 쌓인 라면 묶음 개수, 카트 철망이 일그러지지 않는가"),
    "M4-2": (4, "마트 분기 M4 사진", "I lift my head from the phone to look across the store. The phone stays in my right hand and sinks to the bottom edge of the frame; my left hand stays on the cart handle. The phone screen stays plain dark.",
             "시계 숫자는 편집으로 바꿈. 영상에서는 15:02 그대로여도 됨"),
    "M5-1": (6, "마트 분기 M5 장난감", "I turn to the right and push the cart slowly, as if drawn in, across the floor to the toy display with coloured boxes and bunting, stopping right in front of it. The cart stays at the bottom of the frame." + WALK,
             "장난감 상자 그림이 깜빡이지 않는가"),
    "M5-2": (5, "마트 분기 M5 장난감", "I crouch down slowly toward the lower shelf of toy boxes. Both my hands take the orange box with the red block car from the shelf and hold it up in front of me until it fills most of the view.",
             "보통. 상자 그림(빨간 자동차)이 유지되는가, 손가락 수"),
    "M5-3": (5, "마트 분기 M5 장난감", "Both my hands reach to the dark grey cat plush with the red bow tie on top of the display, lift it off its stand and bring it up close in front of me. My gaze follows the plush as it comes near.",
             "보통. 고양이 인형 얼굴(눈 두 개 · 분홍 코)이 유지되는가"),
    "M6-1": (5, "마트 분기 M6 맥주", "My gaze drops from the sale sign and turns to the right, coming to rest on the orange cooler bag displayed on a white pedestal with the drinks fridge behind it. Nothing else moves.",
             "냉장고 앞 손님이 뒷모습 그대로인가"),
    "M6-2": (5, "마트 분기 M6 맥주", "I step slowly closer to the drinks fridge. My right hand pulls the glass door open and takes one orange can with a cat face from the middle shelf, bringing it up close in front of me.",
             "어려움. 캔 디자인(주황 · 남색 띠 · 고양이 얼굴)이 유지되는가. 선반의 캔이 일그러지지 않는가"),
    # ── 마트: 계산대
    "K1-1": (5, "마트 계산대", "I push the cart quickly down the aisle toward the bright windows and stop at the checkout counter, in front of the cashier's conveyor. Hurried walking with a slight head bob and a quick stop.",
             "계산원이 옆모습 그대로이고 얼굴이 생기지 않는가"),
    "K2-1": (4, "마트 계산대", "Standing at the checkout. My gaze drops from the cashier down into my shopping cart, ending looking straight down at the cart basket. My hands leave the handle and drop out of the frame.",
             "카트 안 물건이 끝 그림과 같은가"),
    "K3-1": (4, "마트 계산대", "My gaze rises from the cart to the checkout conveyor and the cashier. My hands let go of the handle and drop out of the frame.",
             "계산원 얼굴"),
    # ── 차
    "O-4": (4, "차", "Sitting in the passenger seat of a parked car. I lean toward the side window and look down through it at the parking lot, where a dark grey cat sits on the asphalt. The cat only flicks its tail.",
            "고양이가 걷거나 얼굴이 바뀌지 않는가"),
    "K3-2": (5, "차", "Sitting in the passenger seat of a moving car with a shopping bag on my lap. My gaze rises from the bag to the side window. Outside, dark pine tree silhouettes slide past slowly against a sunset sky.",
             "하늘이 노을에서 밤으로 바뀌는 것은 편집 · Unity로. 영상은 노을 그대로"),
    # ── 캠핑: 도착
    "K4-1": (6, "캠핑 도착", "I walk past the wooden campsite sign and on into our campsite, toward the table, the grill and the two empty chairs, and slow to a stop behind the chairs." + WALK,
             "팻말 그림(텐트 · 나무 · 불 · 화살표)이 글자로 바뀌지 않는가"),
    "K4-2": (5, "캠핑 도착", "I take the last steps to my chair and sit down, so the camera moves forward and lowers to seated height, looking across the grill and the table toward the fire.",
             "앉는 느낌(카메라가 낮아짐)이 자연스러운가"),
    "C0-1": (4, "캠핑 도착", "Seated. My gaze lowers to the grill in front of me. My right hand comes in from the right side of the frame and takes hold of the handle of the tongs that are resting on the grill.",
             "보통. 집게가 두 개로 늘어나지 않는가, 소매는 회색"),
    "C0-2": (5, "캠핑 도착", "I let go of the tongs, leaving them resting on the grill, and my hand leaves the frame to the right. My gaze rises, glances left at the two friends at the prep table, then settles on the wide view of the campsite.",
             "마지막 프레임이 캠핑 허브 그림과 같은가 (여기서 생각을 고름)"),
    # ── 캠핑: 초기 생각
    "CA-4": (4, "캠핑 초기 생각", "Seated. My right hand reaches to the table, picks up the smartphone lying there and raises it upright in front of me at chest height. My gaze tilts down to the phone. The phone screen stays plain dark.",
             "캠핑에서 폰을 드는 공용 영상 (CA-4 · C5-1m · C5-1i · C5-1s)"),
    "CA-4r": (4, "캠핑 초기 생각", "I lower the phone and put it back on the table, and my hand leaves the frame. My gaze rises to the wide view of the campsite.",
              "편집에서 2초로 줄여 씀"),
    "CA-5": (4, "캠핑 초기 생각", "Seated. My gaze turns down and to the left, toward the table where my phone lies, taking in the backpack and the cooler on the ground beside it.",
             ""),
    "CA-5r": (4, "캠핑 초기 생각", "My gaze returns from the table up and to the right, back to the wide view of the campsite.",
              "편집에서 2초로 줄여 씀"),
    "CA-6": (4, "캠핑 초기 생각", "Seated. My gaze lowers and drifts left across the camp table, over the bowls, plates and the white plastic bag, with the grill at the bottom of the view.",
             "C2-1과 같이 쓰는 영상"),
    "CA-6r": (4, "캠핑 초기 생각", "My gaze rises from the table back to the wide view of the campsite.",
              "편집에서 2초로 줄여 씀"),
    "CA-7": (4, "캠핑 초기 생각", "Seated. I let my head sink and stare blankly down at the grill and the meat on it.",
             ""),
    "CA-7r": (4, "캠핑 초기 생각", "I lift my head from the grill back to the wide view of the campsite.",
              "편집에서 2초로 줄여 씀"),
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
    "T-1": (5, "캠핑 탄 고기", "My gaze swings back from the fire pit and the neighbours, down to the grill right in front of me, where the meat has burnt black.",
            "고기는 끝 그림에서만 검게 탐. 움직이는 동안 그릴이 화면 밖이므로 갑자기 변하는 것처럼 보이지 않는가"),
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
    "E2-1": (5, "캠핑 엔딩 E2", "My gaze rises from the grill and turns to the left, up to the two friends at the prep table in front of the glowing tent under the tarp.",
             ""),
    "E2-1b": (5, "캠핑 엔딩 E2", "My gaze rises from the grill and turns to the left, up to the two friends at the prep table in front of the glowing tent under the tarp.",
              "맥주 버전 (M6일 때). 식탁의 주황 캔 두 개가 유지되는가"),
    "E2-2": (4, "캠핑 엔딩 E2", "A small shift of my gaze, a little down and to the right, toward the entrance of the tent behind the friends.",
             "아주 작은 움직임. 끝 그림 오른쪽 아래에 라면 봉지가 드러남"),
    "E3-1": (5, "캠핑 엔딩 E3", "Holding the orange noodle packet in both hands in front of me. My gaze lifts from the packet and turns left to the two friends at the prep table, while the packet stays in my hands and slides to the lower right of the frame.",
             "보통. 봉지 그림(그릇 · 면)이 유지되는가"),
    "E3-1b": (5, "캠핑 엔딩 E3", "Holding the orange cat-face can in my right hand in front of me. My gaze lifts and turns left to the two friends at the prep table, while the can stays in my hand at the right of the frame.",
              "보통. 맥주 버전. 캔 디자인이 유지되는가"),
    "E3-2": (5, "캠핑 엔딩 E3", "My gaze turns slowly to the right, from the friends at the prep table, across the chairs and the fire, to the firewood and the neighbouring campsite.",
             "식탁의 라면 봉지가 시작과 끝 모두에 있음"),
    "E5-1": (4, "캠핑 엔딩 E5", "My gaze lifts a little from the grill with the fresh meat to the table behind it, coming to rest on the orange noodle packet lying in front of the plates.",
             ""),
    "E5-1b": (4, "캠핑 엔딩 E5", "My gaze lifts a little from the grill with the fresh meat to the table behind it, coming to rest on the two orange cans standing beside the plates.",
              "맥주 버전"),
    "E5-2": (5, "캠핑 엔딩 E5", "My gaze tilts down as both my hands bring the orange noodle packet up in front of my chest. My fingers grip the top edge of the packet and begin to tear it open.",
             "어려움. 동작 도중에 컷이므로 뜯기 시작하는 데서 끝남. 손가락 수"),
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
    "E6-3": (5, "캠핑 엔딩 E6", "My gaze drops from the table straight down to the ground near my feet, where a reddish sauce stain and a crumpled napkin lie.",
             "얼룩 모양이 끝 그림과 같은가"),
}
SKIP = {"S1-3": "허브 화면에서 멈춤. 영상 없이 Unity가 마지막 프레임을 정지",
        "M3-1": "폰 근접 그림 + Unity 화면 (영상 없음)",
        "O-3": "차 안 폰 근접 그림 + Unity 화면 (영상 없음)"}
PILOT = ["S1-1", "MA-2", "C4-1", "C6b-1", "M2-1b"]

m = json.load(io.open(J("Art", "Renders", "keyframes", "manifest.json"), encoding="utf-8"))
use, save = {}, {}
for f in m["frames"]:
    save[f["no"]] = f["save"]
    for u in f["uses"]:
        use[u] = f["no"]

pairs, info = {}, {}
for sc in ("mart", "camp"):
    for c in json.load(io.open(J("Art", "Blender", "layout", f"{sc}_cuts.json"), encoding="utf-8"))["cuts"]:
        a, b = use.get(c["id"] + " start"), use.get(c["id"] + " end")
        if not a or not b or c.get("kind") == "insert":
            continue
        pairs.setdefault((a, b), []).append(c["id"])
        info[c["id"]] = {"scene": sc, "level": c.get("level", ""), "title": c.get("title") or c.get("note", ""), "note": c.get("note", "")}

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

for key, (sec, group, motion, check) in JOBS.items():
    a, b, ids = by_first[key]
    sc = info[key]["scene"]
    hold = a == b
    jobs.append({"id": key, "cuts": ids, "group": group, "scene": sc, "sec": sec, "level": info[key]["level"],
                 "start": save[a], "end": None if hold else save[b], "start_no": a, "end_no": None if hold else b,
                 "title": info[key]["title"], "prompt": motion + life(key, sc) + (CAMP if sc == "camp" and group != "차" else "") + "\n\n" + STYLE,
                 "check": check, "save": f"Art/Video/{sc}/{key}_v01.mp4", "credits": sec * CREDIT_PER_SEC})

os.makedirs(J("Art", "Video"), exist_ok=True)
json.dump({"model": "magi_2", "jobs": jobs}, io.open(J("Art", "Video", "video_jobs.json"), "w", encoding="utf-8", newline="\n"), ensure_ascii=False, indent=1)

total = sum(j["credits"] for j in jobs)
hard = [j for j in jobs if j["level"] == "어려움"]
rel = lambda p: "../" + p
L = []
A = L.append
A("# 영상 생성 명세서 (본 제작 2단계)\n")
A("> 이 문서는 `python Tools/build_video_spec.py`가 만든다. 고칠 때는 스크립트의 `JOBS`를 고치고 다시 실행한다.")
A("> 그림과 함께 보려면 `Docs/VIDEO_SPEC.html`을 브라우저로 연다 (같은 내용, 프롬프트 복사 단추 있음).")
A("> 키 프레임 101장은 모두 완성됐다 (`Art/Renders/keyframes/{mart,camp}/styled/`). 여기서는 그 그림을 시작 · 끝 프레임으로 넣어 영상을 만든다.\n")
A("## 한눈에\n")
A("| 항목 | 값 |\n| --- | --- |")
A(f"| 만들 영상 | **{len(jobs)}개** (마트 {sum(j['scene']=='mart' for j in jobs)} · 캠핑/차 {sum(j['scene']=='camp' for j in jobs)}), 그중 어려움 {len(hard)}개 |")
A(f"| 예상 크레딧 | MAGI-2 기준 한 번씩 **약 {total:.0f}크레딧** (초당 {CREDIT_PER_SEC}). 다시 뽑기를 컷당 평균 1번으로 잡으면 약 {total*2:.0f} |")
A(f"| 비교 | Seedance 2.5로 전부 뽑으면 약 {sum(j['sec'] for j in jobs)*ALT_PER_SEC:.0f}크레딧 (초당 {ALT_PER_SEC}). MAGI-2로 안 되는 컷에만 쓴다 |")
A("| 견적 날짜 | 2026-11-29, Higgsfield 견적 도구 (4초 10 · 5초 12.5 / Seedance 5초 80). 요금은 바뀔 수 있으니 생성 화면의 숫자를 따른다 |\n")
A("## 공통 설정\n")
A("| 항목 | 값 |\n| --- | --- |")
A("| 모델 | **MAGI-2** (시작 · 끝 프레임 지원, 1080p 고정). 두 번 뽑아도 안 되면 Seedance 2.5 `omni_reference` 모드 |")
A("| 시작 프레임 · 끝 프레임 | 컷마다 아래 표의 파일. MAGI-2에서는 다른 참고 그림을 같이 넣지 않는다 (시작 프레임과 같이 못 씀) |")
A("| 화면비 · 해상도 | 16:9 · 1080p. 그림은 1672×941이지만 그대로 넣는다 (따로 키우지 않음) |")
A("| 길이 | 컷마다 표의 값. 가장 짧은 길이가 4초라서 2초짜리 컷도 4초로 뽑고 편집에서 줄인다 |")
A("| 소리 | **끔** (generate audio off). 소리는 따로 만든다 |")
A("| 프롬프트 다듬기 | 끔 (enhance prompt off). 적힌 그대로 넣는다 |")
A("| 저장 | 표의 경로. 다시 뽑으면 `_v02`, `_v03`. 버린 것도 지우지 않는다 |")
A("| 다시 뽑기 | 같은 설정으로 최대 2번. 그래도 안 되면 메모를 남기고 다음 컷으로 |")
A("| 기록 | 뽑을 때마다 `Docs/SHOT_LOG.md`에 한 줄 |\n")
A("## 순서\n")
A(f"1. **먼저 5개만** 뽑아서 같이 본다: {' · '.join(PILOT)} (걷기 / 폰 들기 / 고개 들기 / 일어나 걷기 / 손 동작). 여기서 모델과 프롬프트 말투를 확정한다.")
A("2. 괜찮으면 아래 표의 순서대로 묶음 하나씩. 묶음이 끝날 때마다 확인을 받는다.")
A("3. 어려움 컷은 맨 나중에. 다시 뽑을 횟수를 넉넉히 잡는다.\n")
A("## 받은 뒤 확인 (영상마다)\n")
A("1. 첫 프레임과 마지막 프레임이 넣은 그림과 같은가 (다음 영상과 이어 붙는 자리)")
A("2. 물건이 일그러지거나 개수가 바뀌거나 새로 생기지 않는가")
A("3. 사람 얼굴이 생기지 않았는가, 글자가 생기거나 바뀌지 않았는가")
A("4. 로우폴리 모양과 색이 유지되는가 (사실적인 질감 · 새 그림자가 생기면 다시)")
A("5. 손이 나오는 컷: 손가락 수, 회색 후드 소매")
A("6. 움직임이 하나뿐이고 시작과 끝이 부드러운가")
A("7. 배경 사람이 마네킹처럼 멈춰 있지 않은가. 반대로 걸어 나가거나, 얼굴을 이쪽으로 돌리거나, 사람 수가 바뀌지 않는가\n")
A("1~3이 안 되면 다시 뽑는다. 4~7만 아쉬우면 프롬프트의 움직임 문장만 고쳐 한 번 더.\n")
A("## 영상으로 만들지 않는 컷\n")
for ids, why in skipped:
    A(f"- {' · '.join(ids)}: {why}")
A("- 근접 그림 컷(K2a-1 · K2b-1 · K2d-1 · K2g-1 · M1-3 · T-2 · E1-2 · E4-1 · E4-2): 정지 그림 + Unity의 미세한 흔들림\n")
A("## 전체 목록\n")
A("| # | 영상 | 같이 쓰는 컷 | 시작 → 끝 | 길이 | 난이도 | 크레딧 |\n| --- | --- | --- | --- | --- | --- | --- |")
for n, j in enumerate(jobs, 1):
    others = " · ".join(i for i in j["cuts"] if i != j["id"]) or "-"
    A(f"| {n} | [{j['id']}](#{j['id'].lower()}) | {others} | {j['start_no']} → {j['end_no'] or '(시작만)'} | {j['sec']}초 | {j['level']} | {j['credits']:g} |")
A("")
group = None
for j in jobs:
    if j["group"] != group:
        group = j["group"]
        A(f"\n---\n\n## {group}\n")
    A(f"### {j['id']}\n")
    A(f"{j['title']}" + (f" (같이 쓰는 컷: {' · '.join(i for i in j['cuts'] if i != j['id'])})" if len(j["cuts"]) > 1 else "") + "\n")
    if j["end"]:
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
B('<p class="lead">본 제작 2단계. 완성된 키 프레임 101장을 시작 · 끝 프레임으로 넣어 영상을 만든다. 이 파일은 <code>python Tools/build_video_spec.py</code>가 만든다 (직접 고치지 않는다). 그림을 누르면 원본이 열린다.</p>')


def table(rows):
    B('<div class="wrap"><table>')
    for r in rows:
        B(f"<tr><th>{md(r[0])}</th><td>{md(r[1])}</td></tr>")
    B("</table></div>")


B("<h2>한눈에</h2>")
table([("만들 영상", f"**{len(jobs)}개** (마트 {sum(j['scene']=='mart' for j in jobs)} · 캠핑/차 {sum(j['scene']=='camp' for j in jobs)}), 그중 어려움 {len(hard)}개"),
       ("예상 크레딧", f"MAGI-2 기준 한 번씩 **약 {total:.0f}크레딧** (초당 {CREDIT_PER_SEC}). 다시 뽑기를 컷당 평균 1번으로 잡으면 약 {total*2:.0f}"),
       ("비교", f"Seedance 2.5로 전부 뽑으면 약 {sum(j['sec'] for j in jobs)*ALT_PER_SEC:.0f}크레딧 (초당 {ALT_PER_SEC}). MAGI-2로 안 되는 컷에만 쓴다"),
       ("견적 날짜", "2026-11-29, Higgsfield 견적 도구 (4초 10 · 5초 12.5 / Seedance 5초 80). 요금은 바뀔 수 있으니 생성 화면의 숫자를 따른다")])
B("<h2>공통 설정</h2>")
table([("모델", "**MAGI-2** (시작 · 끝 프레임 지원, 1080p 고정). 두 번 뽑아도 안 되면 Seedance 2.5 `omni_reference` 모드"),
       ("시작 · 끝 프레임", "영상마다 아래에 적힌 파일. MAGI-2에서는 다른 참고 그림을 같이 넣지 않는다 (시작 프레임과 같이 못 씀)"),
       ("화면비 · 해상도", "16:9 · 1080p. 그림은 1672×941이지만 그대로 넣는다 (따로 키우지 않음)"),
       ("길이", "영상마다 적힌 값. 가장 짧은 길이가 4초라서 2초짜리 컷도 4초로 뽑고 편집에서 줄인다"),
       ("소리", "**끔** (generate audio off). 소리는 따로 만든다"),
       ("프롬프트 다듬기", "끔 (enhance prompt off). 적힌 그대로 넣는다"),
       ("저장", "영상마다 적힌 경로. 다시 뽑으면 `_v02`, `_v03`. 버린 것도 지우지 않는다"),
       ("다시 뽑기", "같은 설정으로 최대 2번. 그래도 안 되면 메모를 남기고 다음 컷으로"),
       ("기록", "뽑을 때마다 `Docs/SHOT_LOG.md`에 한 줄")])
B("<h2>순서</h2><ol>")
B("<li><b>먼저 5개만</b> 뽑아서 같이 본다: " + " · ".join(f'<a href="#{p}">{p}</a>' for p in PILOT) + " (걷기 / 폰 들기 / 고개 들기 / 일어나 걷기 / 손 동작). 여기서 모델과 프롬프트 말투를 확정한다.</li>")
B("<li>괜찮으면 전체 목록의 순서대로 묶음 하나씩. 묶음이 끝날 때마다 확인을 받는다.</li><li>어려움 컷은 맨 나중에. 다시 뽑을 횟수를 넉넉히 잡는다.</li></ol>")
B("<h2>받은 뒤 확인 (영상마다)</h2><ol>" + "".join(f"<li>{E(s)}</li>" for s in [
    "첫 프레임과 마지막 프레임이 넣은 그림과 같은가 (다음 영상과 이어 붙는 자리)",
    "물건이 일그러지거나 개수가 바뀌거나 새로 생기지 않는가",
    "사람 얼굴이 생기지 않았는가, 글자가 생기거나 바뀌지 않았는가",
    "로우폴리 모양과 색이 유지되는가 (사실적인 질감 · 새 그림자가 생기면 다시)",
    "손이 나오는 컷: 손가락 수, 회색 후드 소매",
    "움직임이 하나뿐이고 시작과 끝이 부드러운가",
    "배경 사람이 마네킹처럼 멈춰 있지 않은가. 반대로 걸어 나가거나, 얼굴을 이쪽으로 돌리거나, 사람 수가 바뀌지 않는가"]) + "</ol><p>1~3이 안 되면 다시 뽑는다. 4~7만 아쉬우면 프롬프트의 움직임 문장만 고쳐 한 번 더.</p>")
B("<h2>영상으로 만들지 않는 컷</h2><ul>" + "".join(f"<li>{E(' · '.join(ids))}: {E(why)}</li>" for ids, why in skipped))
B("<li>근접 그림 컷(K2a-1 · K2b-1 · K2d-1 · K2g-1 · M1-3 · T-2 · E1-2 · E4-1 · E4-2): 정지 그림 + Unity의 미세한 흔들림</li></ul>")
B('<h2 id="list">전체 목록</h2><div class="wrap"><table><tr><th>#</th><th>영상</th><th>묶음</th><th>같이 쓰는 컷</th><th>시작 → 끝</th><th>길이</th><th>난이도</th><th>크레딧</th></tr>')
for n, j in enumerate(jobs, 1):
    others = " · ".join(i for i in j["cuts"] if i != j["id"]) or "-"
    B(f'<tr><td class="n">{n}</td><td><a href="#{j["id"]}">{j["id"]}</a></td><td>{E(j["group"])}</td><td>{E(others)}</td><td>{j["start_no"]} → {j["end_no"] or "(시작만)"}</td><td class="n">{j["sec"]}초</td><td>{E(j["level"])}</td><td class="n">{j["credits"]:g}</td></tr>')
B("</table></div>")
fig = lambda p, cap: f'<figure><a href="../{p}" target="_blank"><img loading="lazy" src="../{p}" alt="{cap}"></a><figcaption>{cap} · <code>{E(p)}</code></figcaption></figure>'
group = None
for n, j in enumerate(jobs, 1):
    if j["group"] != group:
        group = j["group"]
        B(f'<h2 id="{gid[group]}">{E(group)}</h2>')
    pilot = j["id"] in PILOT
    B(f'<section class="job{" pilot" if pilot else ""}" id="{j["id"]}"><h3>{n}. {j["id"]}' + ('<span class="tag pilot">먼저 5개</span>' if pilot else "")
      + (f'<span class="tag{" hard" if j["level"] == "어려움" else ""}">{E(j["level"])}</span>' if j["level"] else "") + "</h3>")
    B(f'<div>{E(j["title"])}' + (f' (같이 쓰는 컷: {E(" · ".join(i for i in j["cuts"] if i != j["id"]))})' if len(j["cuts"]) > 1 else "") + "</div>")
    if j["end"]:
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
