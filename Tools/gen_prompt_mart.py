"""생성 요청 만들기 (12/11): mart_gen_units.json + mart_actions.json → 단위마다 Higgsfield 요청 (모델 · 길이 · 참조 · 문장).

  python Tools/gen_prompt_mart.py
결과: Art/Video/A_1211/units/requests.json  ({id: {model, duration, sheets[], prompt}})
렌더 영상 media id는 올린 뒤 채운다 (video_references 첫 번째). 시트 id는 SHEETS (Higgsfield에 올린 그림).
틀: PRODUCTION_RUN_mart.md "공통 문장 틀".
"""
import json, os, re

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
P = lambda *a: os.path.join(ROOT, *a)
units = json.load(open(P("Art/Blender/previz/mart_gen_units.json"), encoding="utf-8"))
acts = json.load(open(P("Art/Blender/previz/mart_actions.json"), encoding="utf-8"))

# Higgsfield media id (없는 것은 None → 올린 뒤 채움)
SHEETS = {
    "style": "e35f813d-9cd4-4682-acea-5aa2064e3ac3",    # Art/Concept/mart_tone/mart_tone_style_card.png
    "hand": "1ea0b147-0426-4542-9a69-a773a277a497",     # HAND_sheet3.png
    "sample": "371c4c8f-5a82-424f-b499-93830b1aa841",   # CHR_staff_sample_sheet3.png (포니테일 3칸)
    "butcher": "72064fa7-9c49-44ab-ac8d-481a9ca2dccb",  # 정육 점원 (옛 시트)
    "friend": "a3d3246c-6281-4283-87e8-18c98455473a",   # CHR_friend_sheet.png (3칸 판이 오면 바꿈)
    "cashier": "e38f43ea-d2c9-47f6-9ac9-6a5b57957b40",  # CHR_staff_cashier_sheet.png (3칸 판이 오면 바꿈)
    "shopper_fridge": "6f92e785-18d3-49ad-bd22-16e08659389f",  # CHR_shopper_fridge_sheet.png (12/11 밤)
    "shopper_queue": "3e944787-bb91-4ef5-b94e-85bf3e738f19",
    "shopper_toy": "ef44e596-a4de-43fa-9e38-553642b345ee",
    "shopper_wall": "39feeef5-4bcf-4c36-ba8f-6130b1d9e477",
}
# 사람 = 렌더에서 잰 목록 (Tools/blender_people_in_cuts.py → mart_people_in_cuts.json, 12/11 밤 2판).
# 한 번이라도 보이면 모두 넣는다 (넣지 않으면 마네킹 그대로 남음). 같은 색(손님 = 파랑)은 화면 위치 · 나오는 때로 가름
PEOPLE = json.load(open(P("Art/Blender/previz/mart_people_in_cuts.json"), encoding="utf-8"))
ROLE = {"staff_butcher": "butcher", "staff_sample": "sample", "staff_cashier": "cashier", "friend": "friend", "k2ffriend": "friend",
        "shopper_fridge": "shopper_fridge", "shopper_queue": "shopper_queue", "shopper_toy": "shopper_toy", "shopper_wall": "shopper_wall"}
COLOR = {"butcher": "orange", "sample": "orange", "cashier": "orange", "friend": "green"}
DESC = {
    "butcher": "the butcher (white cook hat, white shirt, navy apron)",
    "sample": "the ramen sample staff (ponytail, orange shirt, navy apron)",
    "friend": "the friend (young man, navy T-shirt, dark pants)",
    "cashier": "the cashier (bob hair, orange shirt, navy apron)",
    "shopper_fridge": "a shopper, a woman with a short bob, light grey T-shirt and black leggings",
    "shopper_queue": "a shopper, a young man in a grey T-shirt and navy trousers",
    "shopper_toy": "a shopper, a man in a slate-blue long-sleeve shirt and dark trousers",
    "shopper_wall": "a shopper, a woman with long straight black hair, olive T-shirt and dark trousers",
}
# 사람마다 하는 일 (12/11 밤, 사용자: 이대로면 사람이 정적으로 나옴). 기둥이 조금 돌고 흔들리는 것만으로는 부족해서 문장으로 줌
ACT = {
    "butcher": "works behind the meat counter: arranges meat packs, wipes the glass, looks up and calls out to shoppers",
    "sample": "works at the ramen sample stand: stirs the pot, pours small cups and holds them out to passers-by",
    "cashier": "works behind the checkout counter: scans items, taps the register, glances at the queue and talks to the customer",
    "friend": "waits restlessly: shifts weight, checks the phone, looks around and looks toward the viewer",
    "shopper_fridge": "browses the fridge: opens the door, picks up a product, reads the label and puts it in her basket",
    "shopper_queue": "waits in the checkout line with a basket at the checkout counter at the far end of the store (only there, alone, as small as the figure; never in an aisle near the camera, never a row of people): puts items on the belt, checks his phone, shifts weight",   # 12/14: 시식 뒤 라면 영상에서 통로에 남자 다섯이 줄 섬
    "shopper_toy": "browses the shelves with a basket: picks up a box, turns it over, walks on slowly",
    "shopper_wall": "walks slowly along the shelves: looks at products, takes one down and puts it back",
}
HANDS = {"S0-2", "M1-1", "M1-2", "K0a-1", "M1-3", "M1-3b", "M1-3c", "M2-1b", "M2-1c", "M2-2m", "M2-2s", "M2-2", "M2-3s", "M2-4s",
         "M5-3", "M5-2", "K0k-1", "K0k-1k", "K0l-1", "M6-2", "K0m-1", "K2f-1"}

# 12/13 밤: 마트를 흐름 앞에서부터 새로 (기둥 사람 + 팔 없는 렌더, 이 PC). 단위마다 {"start": 앞 결과 끝 프레임 media id, "hands": 손 문단, "extra": [문장]}
#   {hand} = 손 시트 자리. 렌더를 본 뒤 채움
def rep(t, pairs):   # 단위마다 문장 바꾸기 [[옛 문장(정규식), 새 문장], ...] — 옛 문장이 없으면 멈춤 (조용히 빠지지 않게)
    import re
    for a, b in pairs:
        t, n = re.subn(a, b, t)
        assert n, a
    return t


# 계산대 · 천장 · 바닥 꾸미기 (12/14): 스타일 카드에 계산대 칸이 없어 계산대 영상이 모두 렌더처럼 평평하게 나왔음. 계산대가 보이는 단위에 넣음
CHECKOUT_DRESS = ("DRESS THE CHECKOUT AREA (very important: in @Video1 this area is a flat, blocky stand-in; in the video it must look as finished, detailed and real as the shelves full of products). "
    "Keep every object exactly where it is in @Video1 and at the same size, add no big new objects, and only replace the flat blockout surfaces with real detail: "
    "the black racks at the ends of the checkout counters (rows of plain colored blocks in @Video1) are real impulse-buy racks packed with small snacks, chocolate bars, gum and candy in shiny colorful wrappers, with thin price strips on every shelf; "
    "each checkout counter is a real white checkout counter with a black rubber conveyor belt, a grey divider bar, a glass barcode scanner, a small card payment terminal, a register screen and a few folded plastic bags at the end; "
    "the small boxes on poles above the counters are lit lane-number signs; "
    "the beige wall behind the counters is the glass storefront: tall glass panels in dark metal frames with soft bright daylight behind them and sliding glass doors under the small green exit sign; "
    "pillars and wall bands are smooth painted surfaces with a few simple colorful promotional posters without readable text. "
    "Everything has soft realistic shading, small reflections and contact shadows, never flat single-color planes.")
CEIL_FLOOR = ("CEILING AND FLOOR exactly in the look of {look} (the same supermarket): "
    "the ceiling is dark grey with long rows of bright white fluorescent light panels and slim pipes and rails, never a flat empty grey plane; "
    "the floor is large light grey tiles, clean and polished, with soft bright reflections of the ceiling lights, the shelves and the counters on it and soft shadows under the counters, the cart and the people, never a flat matte floor. "
    "The light is the bright, even white fluorescent light of {look} in every part of the store.")

NOSTAFF = {"M2-1", "M2-1b", "M2-1c", "M2-1m", "M2-1s", "M2-2", "M2-2m", "M2-2s", "MA-8w", "K0j-1", "M3-2p", "K0g-1", "K0e-1", "K0k-3", "MA-1"}   # 12/14 시식 직원 기둥을 숨긴 렌더

OVR = {
    # 마트의 첫 영상: 시작 그림 없이. 렌더: 0~1.2초 폰(메모 화면)이 화면 가운데 아래에 떠 있음 → 시선이 카트 안으로 내려갔다 통로 끝으로 올라감
    # 넉넉히: 카트를 내려다보다 고개를 들어 계산대를 봄 (드리미나, 12/13). 앞 단위와 컷이 끊겨 시작 그림 없음 → 앞 결과 한 장을 겉모습 기준({look})으로
    "K3-1k": {"replace": [[r"The green figure about 64% from the left edge of the frame from the start, at mid distance,", "The green figure that comes into view at the top about 69% from the left edge of the frame from about 2.5 s, as the head rises,"],
                          [r"The orange figure about 32% from the left edge of the frame from the start, close to the camera,", "The orange figure that comes into view at the top about 40% from the left edge of the frame from about 2.5 s, as the head rises,"]],
              "extra": [
        "LOOK. {look} is a frame from the shot just before this one at the same checkout: draw the cart, its contents, the cashier, the friend, the counter and the light exactly in that look, so the two shots match when cut together.",
        "The cart contents are exactly as in {look}: two stacks of red meat packs (four packs in all), one head of green lettuce, one white cup, a teal box and a blue box; nothing is added or removed.",
        "PLACE. The whole clip happens at the checkout, as in @Video1 and {look}: the black snack rack with colored boxes stands at the left of the cart, the grey floor tiles around it. There is NO meat counter, no showcase and no meat trays anywhere in this clip."],
             "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms. The whole time the viewer's own two hands rest on the red cart handle, left hand on the left part and right hand on the right part, moving exactly with the handle: "
        "while the viewer looks steeply down into the cart (0 to about 2.3 s) the hands are on the handle near the top of the frame with the forearms coming up from the bottom edge; "
        "as the head rises the handle moves to the bottom of the frame and the hands stay on it. "
        "Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist. "
        "Nothing floats on its own; never a third hand, never a flat block, box or mitten shape, never fingers merging into the handle.")},
    # 고기 없는 카트: 꾸민 계산대 걷기(K1-1 dress v1) 188프레임에서 이어 → 카트 내려다봄 → 친구가 고기 가지러 갔다 와서 한 팩 넣음 (12/14, 예전 K1-1e+K2-1 · K2h-1+K2f-1을 대신함)
    "K1-1t+K2-1+K2h-1+K2f-1": {"start": "K11T_START",
             "replace": [[r"This person waits restlessly: shifts weight, checks the phone, looks around and looks toward the viewer\. This person stays at the figure's spot and looks exactly as large as the figure in @Video1 at every moment; never walk toward the camera\.",
                          "He moves exactly like the green figure in @Video1 (see THE FRIEND below) and looks exactly as large as it at every moment."]],
             "extra": [
        "CART CONTENTS (important for the story). Until about 20 s the viewer's cart holds exactly: one head of green lettuce, one clear cup, and one teal box with one blue box under it, lying on the bottom of the wire basket, and nothing else. There is NO meat in the cart before the friend brings it. From about 21.6 s exactly ONE meat pack (a clear plastic tray of red striped pork belly) lies in the basket next to the lettuce and stays there to the end. Never more than one meat pack.",
        "THE FRIEND (the green figure) is the young man in the navy T-shirt standing in front of the exit door in the start image. Until about 7 s he waits there, beyond the far end of the cart. When he stands beside the cart (about 8.6 s to 12.1 s and again from about 19.9 s) he is so close that only part of his body is in the frame at the right edge, exactly where the green figure is in @Video1; his face may be cut off by the top edge. He never walks in front of the cart and never stands between the viewer and the cart. While he jogs away down the aisle (about 14.1 s to 17.1 s) he is seen from behind, getting smaller, along the path of the green figure in @Video1, and disappears behind the shelves; he does not come back until about 19.9 s.",
        "THE CASHIER is the woman with the bob haircut and orange shirt behind the belt in the start image; she stays behind the checkout belt the whole time she is in view, scanning items, exactly where her figure is in @Video1.",
        "THE AISLE VIEW (about 14 s to 17.5 s, while the head is turned left) looks exactly as in @Video1: long shelves full of real products on both sides; on the left the white end of a shelf may fill part of the frame for a moment as the head turns. No meat counter, no fridges at the end of the aisle.",
        "Keep the look of the start image all the way: the same real snack racks, white counters with black belts, bright white glass storefront, the same light and colors.",
        CHECKOUT_DRESS, CEIL_FLOOR],
             "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the cart moves there on its own. "
        "The viewer's own two hands hold the red cart handle the whole time the handle is in view, left hand on the left part and right hand on the right part, moving exactly with it: "
        "from 0 to about 0.6 s the handle is just at the bottom edge, exactly as in the start image; from about 0.6 s to 13.6 s and again from about 18 s to the end the handle is at the bottom of the frame with both hands on it and the forearms coming up from the bottom edge (also after the small cut at 2.6 s); "
        "while the head is turned left to the aisle (about 13.8 s to 17.9 s) the handle and the hands are out of the frame and no viewer hand is visible. "
        "Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist. "
        "The only other hand in the clip is the FRIEND's right hand (navy T-shirt sleeve, bare forearm) that holds the meat pack by its edge and drops it into the basket from the right at about 20.1 s to 21.6 s; the pack is always in his fingers until it lands, never floating, and his hand comes from his body at the right edge, never from the bottom edge. "
        "Never a third viewer hand, never a flat block, box or mitten shape, never fingers merging into the handle.")},
    # 라면 시식 본 경로(허브 → 시식대에서 마심): 시작 그림 = 재생 폴더 S1-3 끝 프레임, 시식대 꾸미기 (12/14)
    "M2-1+M2-1b+M2-1c": {"start": "M21_START",
             "replace": [[r"The orange figure about 35% from the left edge of the frame from the start, close to the camera, is the ramen sample staff \(ponytail, orange shirt, navy apron\); (@Image\d) shows only how this person looks\. This person works at the ramen sample stand: stirs the pot, pours small cups and holds them out to passers-by\. This person stays at the figure's spot and looks exactly as large as the figure in @Video1 at every moment; never walk toward the camera\.",
                          r"The ramen sample staff (ponytail, orange shirt, navy apron; \1 shows only how this person looks) works behind the steel pot at the ramen sample stand, as described below: stirs the pot, pours small cups and holds them out to passers-by; she never walks toward the camera."],
                         [r"The blue figure about 41% from the left edge of the frame from the start, at mid distance, is a shopper, a woman with long straight black hair, olive T-shirt and dark trousers; @Image\d shows only how this person looks\. This person walks slowly along the shelves: looks at products, takes one down and puts it back\. This person stays at the figure's spot and looks exactly as large as the figure in @Video1 at every moment; never walk toward the camera\.",
                          "The grey-haired man shopper of the start image (left, just behind the sample staff; he is left out of @Video1 on purpose) has just tasted: within the first 2 seconds he walks off to the left behind the stand and out of view, and he does not come back. No other shopper appears in this clip; the small pink-beige shape at the bottom middle while drinking is the paper sample cup, not a person."]],
             "extra": [
        "THE SAMPLE STAFF (very important): in @Video1 she is left out on purpose, so there is NO figure for her; she is the real person who already stands behind the pot in the start image. Keep her there for the whole video: a young woman in an orange shirt and navy apron, standing directly behind the steel pot, stirring the noodles with the long ladle, pouring a cup now and then and smiling at the viewer. She is the only staff member at this stand, exactly one woman; never a second staff member, and never a mannequin, cylinder or column anywhere around the pot.",
        "The viewer's cart stays standing at the crossing where the start image shows it; the viewer walks away from it and it leaves the frame at the bottom as the head turns left (about 1 s to 2.5 s). The cart never follows the viewer.",
        "THE RAMEN TASTING STAND (seen up close from about 6 s; very important: in @Video1 it is a flat blocky stand-in, in the video it must look as finished and detailed as the stand in the start image). Keep its layout from @Video1 and the start image (white counter under the black-and-white striped awning, the sample staff behind it) and make every part real: a black induction cooker with a big steel pot of steaming orange-red ramen broth with noodles and a long ladle; a neat stack of orange ramen multipacks with glossy printed wrappers without readable text; a row of small white paper sample cups on a tray; a box of paper napkins; the pink-beige board behind the pot is a small promo stand with a simple picture of a noodle bowl and no readable text; the counter front is a printed orange-and-red promotion panel without readable text. Soft realistic shading, steam, small reflections, never flat single-color shapes.",
        CEIL_FLOOR],
             "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the sample cup moves there on its own. "
        "From 0 to about 11.3 s no hand is visible (the viewer walks with empty hands at the sides, out of the frame). "
        "At about 11.3 s the viewer's right hand comes in from the bottom right, picks up one small white paper sample cup from the counter and lifts it toward the mouth (about 11.3 s to 12.2 s); "
        "from about 12.2 s to 14.5 s the head is tilted back to drink: only the bottom of the cup and the fingers holding it are visible at the bottom middle of the frame; "
        "from about 14.5 s to the end the right hand lowers the now empty cup and holds it low at the bottom middle of the frame. The left hand never appears. "
        "Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at the wrist. "
        "The cup is always held by the fingers, never floating; never a third hand, never a flat block, box or mitten shape, never fingers merging into the cup.")},
    # 같이 쓰는 걷기(통화 끝 → 계산대): 계산대의 첫 영상이라 시작 그림 없이 지킬 것 + 꾸밀 것 (12/14, 사용자: 계산대 주변 · 천장 · 바닥이 안 꾸며짐)
    "K1-1": {
             "extra": [
        "CART CONTENTS: the viewer's cart holds exactly one head of green lettuce, one clear cup, and one teal box with one blue box under it, lying on the bottom of the wire basket, and nothing else. NO meat in the cart.",
        CHECKOUT_DRESS, CEIL_FLOOR],
             "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the phone and the cart move there on their own. "
        "From 0 to about 0.8 s the viewer's right hand lowers the phone (screen turned off, completely black and glossy) down and out of the bottom edge; from about 1 s no phone is visible anymore. "
        "While walking (about 1 s to 8.3 s) the cart handle is just below the bottom edge, so the viewer's hands are out of the frame except for a moment when the head turns (about 5 s and about 7 s), when a little of the red handle with both hands on it may show at the bottom edge. "
        "From about 8.5 s to the end the red handle is visible at the bottom of the frame and both hands hold it, left hand on the left part and right hand on the right part, the forearms coming up from the bottom edge. "
        "Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist. "
        "Nothing floats on its own; never a third hand, never a flat block, box or mitten shape, never fingers merging into the handle or the phone.")},
    # 고기 없는 카트(M3 · M4 · M5): 친구가 고기를 가지러 뛰어갔다 와서 한 팩을 넣어 줌 (드리미나, 12/14). 시작 그림 = K1-1e+K2-1 v1 끝 프레임. 렌더 K2h-1 324 + K2f-1 120
    "K2h-1+K2f-1": {"start": "K2HF_START",
             "replace": [[r"The green figure about 68% from the left edge of the frame from the start, close to the camera, is the friend \(young man, navy T-shirt, dark pants\); (@Image\d) shows only how this person looks\. This person waits restlessly: shifts weight, checks the phone, looks around and looks toward the viewer\. This person stays at the figure's spot and looks exactly as large as the figure in @Video1 at every moment; never walk toward the camera\.",
                          r"The green figure, first standing beyond the far end of the cart at the top middle of the frame, is the friend (young man, navy T-shirt, dark pants); \1 shows only how this person looks. He moves exactly like the green figure in @Video1 (see THE FRIEND below) and looks exactly as large as it at every moment."]],
             "extra": [
        "CART CONTENTS (important for the story). Until about 14.5 s the viewer's cart holds exactly what the start image shows: one head of green lettuce, one clear cup, and one teal box with one blue box under it, lying on the bottom of the wire basket, and nothing else. There is NO meat in the cart before the friend brings it. From about 16 s exactly ONE meat pack (a clear plastic tray of red striped pork belly) lies in the basket next to the lettuce, and stays there to the end. Never more than one meat pack.",
        "THE FRIEND (the green figure). He is the same young man as in the start image: navy T-shirt, dark pants, short black hair. When he stands beside the cart (about 3 s to 6.5 s and again from about 14.3 s) he is so close that only part of his body is in the frame at the right edge, exactly where the green figure is in @Video1; his face may be cut off by the top edge. He never walks in front of the cart and never stands between the viewer and the cart. While he jogs away down the aisle (about 8.5 s to 11.5 s) he is seen from behind, getting smaller, exactly along the path of the green figure in @Video1, and he disappears behind the shelves; he does not come back until about 14.3 s.",
        "THE AISLE VIEW (about 8 s to 11.5 s, while the head is turned left). The aisle looks exactly as in @Video1: long shelves with orange, beige and white products on both sides; on the left the white end of a shelf may fill part of the frame for a moment as the head turns, exactly as in @Video1. No meat counter, no fridges at the end of the aisle.",
        "THE CASHIER stays behind the checkout belt at the upper left the whole time she is in view, exactly where the yellow figure is in @Video1."],
             "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the cart moves there on its own. "
        "The viewer's own two hands rest on the red cart handle, left hand on the left part and right hand on the right part, exactly as in the start image, and stay on it the whole time, moving exactly with the handle: "
        "while the viewer looks down into the cart (0 to about 7 s and again from about 12.5 s to the end) the hands are on the handle with the forearms coming up from the bottom edge; "
        "while the head is turned left to the aisle (about 7.5 s to 12.5 s) the handle and the hands are out of the frame and no viewer hand is visible. "
        "Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist. "
        "The only other hand in the clip is the FRIEND's right hand (navy T-shirt sleeve, bare forearm) that drops the meat pack from the right at about 14.5 s to 16 s; it is clearly his, coming from his body at the right edge, never from the bottom edge. "
        "Nothing floats on its own; never a third viewer hand, never a flat block, box or mitten shape, never fingers merging into the handle.")},
    # 고기 없는 카트(M3 · M4 · M5): 계산대에 다가가 카트를 내려다봄 (드리미나, 12/14). 걷는 앞 8초는 넉넉히 영상(K1-1k)을 같이 쓰고(12/11 SHARE), 카트 속이 보이기 전(8.0초)부터 새로 뽑음.
    # 시작 그림 = K1-1k+K2-1k+K2k-1 드리미나 결과의 192번째 프레임. 렌더 K1-1 192~251 (60) + K2-1 72
    "K1-1e+K2-1": {"start": "K11E_START",
             "replace": [[r"The green figure about 59% from the left edge of the frame from the start, at mid distance,", "The green figure in front of the exit door, about 70% from the left edge of the frame at the start, about 60% from the left from 1 s on and also after the small cut at 2.5 s, at mid distance,"],
                         [r"The orange figure about 29% from the left edge of the frame from the start, close to the camera,", "The yellow figure behind the checkout belt, about 50% from the left edge of the frame at the start, moving to about 27% from the left by 2.5 s as the camera turns, and about 28% from the left after the small cut at 2.5 s, at mid distance,"]],
             "extra": [
        "In the start image a man in a grey T-shirt stands at the left looking at his phone, with his own cart behind him; he is NOT in @Video1. He stays where he is and does not follow: as the camera turns to the right during the first second, he and his cart slide out of the left edge of the frame, and they never come back. After the cut at 2.5 s only the cashier and the friend are in view.",
        "CART CONTENTS (important for the story). The viewer's cart holds exactly what @Video1 shows: one head of green lettuce, one clear cup, and one teal box with one blue box under it, lying on the bottom of the wire basket, and nothing else. There is NO meat in the cart: no red packs, no trays, no bags. Do not add any item. Whenever the inside of the cart is visible, and especially while the viewer looks down into it from about 3.5 s, the basket looks almost empty with only those few things.",
        "From about 3.7 s to about 4.5 s, as the head tilts down, the cashier and the friend slide up toward the top edge of the frame exactly as the yellow and the green figures do in @Video1; they stay where they stand and are not replaced or removed."],
             "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the cart moves there on its own. "
        "At 0 s the viewer's own hands are at the very bottom edge of the frame on the cart handle, exactly as in the start image. "
        "From about 0.5 s, when the red cart handle comes up into the bottom of the frame, the viewer's own two hands hold it, left hand on the left part and right hand on the right part, and they stay on the handle until the end, moving exactly with it: "
        "also after the cut at 2.5 s, and while the viewer looks down into the cart from about 3.5 s (the hands rest on the handle and the forearms come up from the bottom edge). "
        "Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist. "
        "Nothing floats on its own; never a third hand, never a flat block, box or mitten shape, never fingers merging into the handle.")},
    # 넉넉히: 통화를 끝내고 계산대로 → 카트 안을 내려다봄 (드리미나, 12/13). 시작 그림 = M1-3w+K0b-1 드리미나 결과 끝 프레임. 렌더 K1-1k 252 + K2-1k 72 + K2k-1 60
    "K1-1k+K2-1k+K2k-1": {   # 12/14: 시작 그림 없이 (평평한 시작 그림이 꾸밈을 막음), 전화 영상에서 눈 깜빡임으로 넘어감
             "extra": [
        "The cart contents are exactly as in {cart}: two stacks of red meat packs (four packs in all: two of striped pork belly, two of pork neck), one head of green lettuce, one white cup, a teal box and a blue box. Nothing is added or removed; whenever the inside of the cart is visible these items lie in the basket in those places.",
        "From about 10.5 s (at the counter and while looking down into the cart) the cashier stands at the upper left behind the end of the belt, only her upper body visible near the top edge, and the friend stands just beyond the far end of the cart at the top middle, partly cut off by the top edge, exactly where the yellow and the green figures are in @Video1. The waiting shopper is no longer in view after about 7.5 s.",
        CHECKOUT_DRESS, CEIL_FLOOR],   # 12/14 계산대 꾸미기
             "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the phone and the cart move there on their own. "
        "From 0 s to about 0.6 s the viewer's own RIGHT hand holds the phone low in the lower middle of the frame, exactly where the phone is in @Video1 (a slim black smartphone, screen turned off, completely black and glossy, no picture, no icons, no text); "
        "from about 0.6 s the hand lowers the phone straight down out of the bottom edge, and by 0.75 s neither hand nor phone is in the frame. The white panel on the phone in @Video1 is only a placeholder and must NOT be drawn. "
        "From about 0.75 s to about 8.4 s no hand, no arm and no phone is in the frame: the hands push the cart from below the frame. "
        "From about 8.5 s, when the red cart handle comes into the bottom of the frame, the viewer's own two hands hold it, left hand on the left part and right hand on the right part, and they stay on the handle until the end, moving exactly with it "
        "(also while the viewer looks down into the cart from about 11 s: the hands rest on the handle and the forearms come up from the bottom edge). "
        "Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist. "
        "Nothing floats on its own; never a third hand, never a flat block, box or mitten shape, never fingers merging into the handle.")},
    # 넉넉히 담기 뒤: 카트 손잡이로 돌아가 계산대로 (드리미나 시험, 12/13). 시작 그림 = M1-3c v1 끝 프레임. 렌더 M1-3w 120 + K0b-1 348
    "M1-3w+K0b-1": {"start": "M13W_START",
             "extra": ["The cart contents never change: exactly what is in the cart in the start image (four meat packs, a head of lettuce, a cup and a small box) stays in the basket the whole time, even where @Video1 shows fewer items."],
             "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the cart and the phone move there on their own. "
        "From 0 s to about 3.5 s no hand and no arm is in the frame: the viewer walks around the cart looking down into it. "
        "From about 3.6 s, when the red cart handle comes to the bottom of the frame, the viewer's own two hands take hold of it from below and stay on it, moving exactly with the handle; "
        "from about 5.6 s the handle slides below the bottom edge as the cart is pushed ahead, and from then on the hands stay on it out of the frame and nothing of them is visible. "
        "From about 5.6 s to about 12.6 s no hand, no arm and no phone is in the frame. "
        "At about 12.7 s the viewer's own RIGHT hand brings a phone up from the bottom edge, and from about 13.1 s to the end it holds the phone upright in the lower middle of the frame, "
        "exactly where and as large as the phone in @Video1, swaying gently with the walk exactly as in @Video1. It is a slim black smartphone, its screen turned off, completely black and glossy "
        "with only a soft reflection, no picture, no icons and no text at any moment (the screen is added later); the white panel with dark squares on the phone in @Video1 is only a placeholder and must NOT be drawn. "
        "Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. "
        "On the phone the four fingers curl around its left edge and the thumb lies along its right edge, so the whole screen stays visible; the left hand stays on the cart handle below the frame and is never seen. "
        "Nothing floats on its own and nothing slides out of a hand; never a third hand, never a flat block, box or mitten shape, never fingers merging into the handle or the phone.")},
    # 넉넉히 담기 끝: 시작 그림 = M1-3+M1-3b v1 끝 프레임. 돌아서 두 팩을 더 넣음 → 카트에 고기 네 팩
    "M1-3c": {"start": "812702d0-74c9-42b3-b9ae-ae512f36ef7e",
             "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the meat packs move there on their own. "
        "From 0 s to about 0.9 s, exactly as in the start image, the viewer's own LEFT hand holds the striped pork-belly pack and the RIGHT hand holds the pork-neck pack, low in front, each from below with the thumb on top. "
        "From about 1.0 s the viewer turns around briskly to the cart behind, still holding both packs; at about 2.4 s the two hands let go over the basket and both packs drop into the cart onto the two packs already there, "
        "exactly where they land in @Video1, so four meat packs lie in the cart; right after that both hands move down and out of the bottom edge, and from about 2.8 s to the end no hand and no arm is in the frame. "
        "Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. "
        "A pack never floats on its own and never slides out of its hand; never a third hand, never a flat block, box or mitten shape, never fingers merging into a tray. The labels are plain, with no readable text.")},
    # 넉넉히 담기: 시작 그림 = 두 팩 비교 영상(M1-2 v1) 끝 프레임 (전화 영상과 같은 그림 656c89df). 팩을 카트에 넣고 돌아와 두 팩 더 집음
    "M1-3+M1-3b": {"start": "656c89df-3050-4709-b07f-71f43ee9c229",
             "extra": ["The yellow figure partly seen at the top edge behind the glass after the viewer turns back is the butcher from the start image (white cook hat, white shirt, navy apron), arranging trays; only as much of him shows as of the figure in @Video1."],
             "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the meat packs move there on their own. "
        "From 0 s to about 1.0 s, exactly as in the start image, the viewer's own LEFT hand holds the striped pork-belly pack and the RIGHT hand holds the pork-neck pack, low in front, each from below with the thumb on top. "
        "From about 1.0 s the viewer turns around briskly to the cart behind, still holding both packs; at about 3.0 s the two hands let go over the basket and both packs drop into the cart next to the cabbage, "
        "exactly where they land in @Video1; right after that both hands move down and out of the bottom edge. "
        "From about 3.5 s to about 10.6 s no hand and no arm is in the frame: the viewer looks into the cart, turns back briskly to the glass showcase at about 5.2 s and looks over the rows of packs. "
        "At about 10.7 s the viewer's own LEFT hand comes in from the bottom edge, takes another striped pork-belly pack from the showcase exactly where it lies in @Video1 and lifts it; from about 11.4 s to the end "
        "it holds it low in the lower-left of the frame, exactly where and as large as the pack in @Video1. At about 12.0 s the viewer's own RIGHT hand comes in from the bottom-right edge, takes another pork-neck pack "
        "(dark red chunks) and lifts it; from about 12.7 s to the end it holds it in the lower-right, next to the left pack, exactly where and as large as in @Video1. Both packs are held from below: four fingers under the tray, the thumb on top near the edge. "
        "Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. "
        "A pack never floats on its own and never slides out of its hand; exactly one hand per pack. Never a third hand, never a flat block, box or mitten shape, never fingers merging into a tray. The labels are plain, with no readable text.")},
    # 전화 받는 영상 뒤 절반: 시작 그림 = 앞 절반(K0a-1 p1 v1) 끝 프레임. 6.9초에 폰을 꺼내 듦 (화면은 꺼진 검은 화면, Unity가 통화 화면을 덮음)
    # 12/14: 허브에서 폰을 꺼내는 컷 셋(MA-2 · MA-5 · MA-6)은 렌더가 같고 폰 화면만 다름 → MA-2 하나만 뽑아 셋에 같이 씀 (화면은 Unity)
    "MA-2": {"hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the phone moves there on its own. "
        "From 0 s to about 2.7 s no hand, no arm and no phone is in the frame: the viewer's hands rest on the cart handle below the bottom edge. "
        "At about 2.8 s the viewer's own RIGHT hand brings a phone up from the bottom edge, and from about 3.3 s to the end it holds the phone upright in the lower middle of the frame, "
        "exactly where and as large as the phone in @Video1. It is a slim black smartphone, its screen turned off, completely black and glossy with only a soft reflection, "
        "no picture and no text at any moment (the screen is added later). One adult right hand as in {hand}: exactly five fingers, natural warm skin, short clean nails, no ring, no watch, "
        "the grey hoodie cuff at the wrist and the forearm leaving the frame at the bottom edge; the four fingers curl around the left edge of the phone and the thumb lies along its right edge, "
        "so the whole screen stays visible. The left hand stays on the cart handle below the frame. The phone never floats on its own; never a second right hand, never a flat block or mitten shape.")},
    "K2-1a": {"extra": ["The cart contents and the look of the checkout are exactly as in the start image; nothing is added to or removed from the cart, and nothing in it moves."]},
    "K2-1m": {"extra": ["The cart contents and the look of the checkout are exactly as in the start image; nothing is added to or removed from the cart, and nothing in it moves."]},
    "K2-1n": {"extra": ["The cart contents and the look of the checkout are exactly as in the start image; nothing is added to or removed from the cart, and nothing in it moves."]},
    # 12/14 2차 묶음: 렌더 0.5초 간격으로 잰 손 단계
    "M6-2+K0m-1": {"start": "CHAIN", "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the cans, the cart and the phone move there on their own. "
        "From 0 s to about 9 s no hand is in the frame: the viewer leaves the cart and stands in front of the open drink fridge, looking at the rows of cans. "
        "At about 9.0 s the viewer's LEFT hand reaches into the fridge and takes one tall orange beer can from the middle shelf; at about 10.5 s the RIGHT hand takes a second can. "
        "From about 11.5 s to about 15 s each hand holds one can upright in front of the chest, slightly apart, exactly where the cans are in @Video1; the cans are tall with a plain orange label and no readable text. "
        "From about 15 s to 16 s the viewer turns back to the cart; at about 16.0 s both hands lower the cans into the cart basket and let go at about 16.6 s, so the two cans lie in the basket next to the lettuce and the white cup. "
        "From about 16.7 s to about 18.8 s no hand is visible: the viewer looks down into the cart. "
        "At about 18.9 s the phone in the pocket rings: the RIGHT hand brings a slim black phone up from the bottom edge and from about 19.4 s holds it upright in the lower middle of the frame, exactly where and as large as the phone in @Video1; "
        "its screen is turned off, completely black and glossy, no picture and no text (the screen is added later); the four fingers curl around its left edge and the thumb lies along its right edge. "
        + "Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. " +
        "A can never floats on its own and never slides out of a hand; never a third hand, never a flat block, box or mitten shape, never fingers merging into a can or the phone.")},
    "M5-2": {"start": "CHAIN", "extra": [
        "The light-blue rounded figure that passes close at the right edge from about 2.5 s to 3.5 s IS the toy-aisle shopper: draw that real person exactly in its place and size, and nothing of the figure (no blue column, no ball head) is left next to her."],
             "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the cart and the toy box move there on their own. "
        "From 0 s to about 3.5 s the viewer pushes the cart up to the toy island; the hands are on the cart handle below the bottom edge and not visible. "
        "From about 3.5 s to about 7.4 s the viewer has let go of the cart, turned left and crouched in front of the island, looking at the toy boxes; no hand is visible. "
        "At about 7.5 s both hands reach into the island and pull out one orange block-toy box (a red house and green trees printed on it, no readable text); from about 8.5 s to the end the two hands hold it in front of the viewer, "
        "one hand on each side of the box, the box exactly where and as large as in @Video1. " + "Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. " +
        "The box never floats on its own; never a third hand, never a flat mitten shape, never fingers merging into the box.")},
    "M5-3": {"start": "CHAIN", "extra": [
        "The light-blue rounded figure close at the right edge from about 1.5 s to 3 s IS the toy-aisle shopper: draw that real person exactly in its place and size, and nothing of the figure is left next to her."],
             "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the cat plush moves there on its own. "
        "From 0 s to about 7.4 s no hand is visible: the viewer leaves the cart at the toy island, steps around to the right and looks at the row of plush toys (a grey cat, a white rabbit, a bear, a pink rabbit and a green frog on a shelf). "
        "At about 7.5 s the viewer's RIGHT hand reaches out and picks up the grey cat plush with an orange collar; from about 8.3 s to the end the right hand holds it upright close in front of the viewer, exactly where and as large as in @Video1, "
        "the fingers wrapped around its soft body. The left hand never appears. " + "Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. " +
        "The plush never floats on its own; never a third hand, never a flat mitten shape, never fingers merging into the plush.")},
    "M2-3s+M2-4s": {"start": "CHAIN", "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the ramen pack and the cart move there on their own. "
        "From 0 s to about 7.9 s no hand is visible: the viewer stops at the big display of orange ramen multipacks under the '1+1' sign and looks down at the packs. "
        "At about 8.0 s the viewer's RIGHT hand picks up one orange ramen multipack (a bowl of noodles printed on it, no readable text) and from about 8.5 s to about 11 s holds it up in front, the viewer hesitating and looking at it; "
        "from about 11 s to 13 s the viewer turns back to the cart, still holding the pack, and at about 13.0 s drops it into the cart basket next to the lettuce and the cup. "
        "From about 13.6 s to the end both hands hold the red cart handle at the bottom of the frame, exactly where the handle is in @Video1. " + "Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. " +
        "The pack never floats on its own; never a third hand, never a flat mitten shape, never fingers merging into the pack or the handle.")},
    # 12/14 3차 묶음: 렌더 0.5초 간격으로 잰 손 단계 (전화 컷)
    "M5-2k+K0k-1k": {"start": "CHAIN", "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms. "
        "From 0 s to about 1 s both hands hold the red cart handle at the bottom of the frame, exactly as in the start image. "
        "From about 1 s the viewer lets go and walks along the right side of the toy island, leaving the cart behind; from about 1.2 s to about 11.4 s no hand is visible while the viewer looks closely at the toy boxes without picking anything up. "
        "At about 11.5 s the phone in the pocket rings: the RIGHT hand brings the phone up from the bottom edge and from about 12 s to the end holds it. " + 'The phone: a slim black phone whose screen is turned off, completely black and glossy, no picture and no text (the screen is added later); it is held upright in the lower middle of the frame, exactly where and as large as the white card in @Video1 (that white card IS the phone), the four fingers of the right hand curl around its left edge and the thumb lies along its right edge. ' + 'Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. ' + 'The cart never moves or turns by itself: it only moves when the viewer pushes it by the handle, and it stays still while the viewer walks around it. ' + 'Never a third hand, never a flat block, box or mitten shape, never fingers merging into the phone, the box or the handle.')},
    "K0m-2": {"start": "CHAIN", "extra": [
        "The light-blue rounded figure that passes close at the right edge from about 1.5 s to 2.5 s IS a shopper standing by the drink fridge: draw that real person exactly in its place and size, and the viewer walks past without bumping; nothing of the figure is left."],
              "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the phone and the cart move there on their own. "
        "During the whole clip, 0 s to 18 s, the RIGHT hand holds the phone up in front, exactly as at the end of the start image, while the LEFT hand is on the cart handle just below the bottom edge, pushing and steering the cart: "
        "the viewer turns the cart around from the drink fridge (0 s to about 3 s), pushes it past the wall and the shelves and then straight down the long aisle toward the checkout at the far end (about 6 s to 18 s), looking at the phone and the aisle. " + 'The phone: a slim black phone whose screen is turned off, completely black and glossy, no picture and no text (the screen is added later); it is held upright in the lower middle of the frame, exactly where and as large as the white card in @Video1 (that white card IS the phone), the four fingers of the right hand curl around its left edge and the thumb lies along its right edge. ' + 'Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. ' + 'The cart never moves or turns by itself: it only moves when the viewer pushes it by the handle, and it stays still while the viewer walks around it. ' + 'Never a third hand, never a flat block, box or mitten shape, never fingers merging into the phone, the box or the handle.')},
    "K0k-1+K0k-2": {"start": "CHAIN", "extra": [
        "The light-blue rounded figure close at the right edge from about 6.5 s to 8 s IS the toy-aisle shopper: draw that real person exactly in its place and size, and the viewer passes without bumping; nothing of the figure is left."],
                    "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the toy box, the phone and the cart move there on their own. "
        "From 0 s to about 0.5 s both hands still hold the orange block-toy box close in front, exactly as in the start image; from about 0.5 s to about 2.5 s both hands push the box back into its gap on the island shelf and let go, so the box ends exactly where it is in @Video1. "
        "From about 2.6 s to 3.4 s no hand is visible as the viewer stands up. At about 3.5 s the phone rings: the RIGHT hand brings the phone up and holds it from about 4 s to the end. "
        "From about 6.5 s the viewer turns right and walks around the side of the parked cart (about 8 s to 12 s, looking down at the cart from above), and at about 12.5 s the LEFT hand takes the red cart handle at the bottom of the frame and keeps it to the end, the right hand still holding the phone. " + 'The phone: a slim black phone whose screen is turned off, completely black and glossy, no picture and no text (the screen is added later); it is held upright in the lower middle of the frame, exactly where and as large as the white card in @Video1 (that white card IS the phone), the four fingers of the right hand curl around its left edge and the thumb lies along its right edge. ' + 'Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. ' + 'The cart never moves or turns by itself: it only moves when the viewer pushes it by the handle, and it stays still while the viewer walks around it. ' + 'Never a third hand, never a flat block, box or mitten shape, never fingers merging into the phone, the box or the handle.')},
    "K0l-1+K0l-2": {"start": "CHAIN", "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the cat plush, the phone and the cart move there on their own. "
        "From 0 s to about 1 s the RIGHT hand still holds the grey cat plush close in front, exactly as in the start image; from about 1 s to about 2 s the right hand puts it back on the plush shelf of the island, next to the rabbit and the bear, and lets go. "
        "From about 2.1 s to 3.4 s no hand is visible. At about 3.5 s the phone rings: the RIGHT hand brings the phone up and holds it from about 4 s to the end. "
        "From about 6.5 s the viewer turns right and walks around the side of the parked cart (about 7.5 s to 11 s, looking down at the cart from above), and at about 11.5 s the LEFT hand takes the red cart handle at the bottom of the frame and keeps it to the end, the right hand still holding the phone. " + 'The phone: a slim black phone whose screen is turned off, completely black and glossy, no picture and no text (the screen is added later); it is held upright in the lower middle of the frame, exactly where and as large as the white card in @Video1 (that white card IS the phone), the four fingers of the right hand curl around its left edge and the thumb lies along its right edge. ' + 'Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. ' + 'The cart never moves or turns by itself: it only moves when the viewer pushes it by the handle, and it stays still while the viewer walks around it. ' + 'Never a third hand, never a flat block, box or mitten shape, never fingers merging into the phone, the box or the handle.')},
    # 12/14 라면 시식으로 가는 다른 두 길 (렌더 기둥 숨김, 끝 자세 = 기본 라면 영상 M2-1 끝과 같음)
    "M2-1m": {"start": "CHAIN", "hands": "HANDS (read carefully). In this clip the viewer's hands are never visible: from the start the viewer lets go of the cart, which stays behind at the meat counter and drops out of view, and then walks with empty hands at the sides, out of the frame, past the shelves to the ramen tasting stand, ending close in front of the steel pot exactly as @Video1 ends. Never draw a hand, an arm or a floating object; the cart never follows the viewer."},
    "M2-1s": {"start": "CHAIN", "hands": "HANDS (read carefully). In this clip the viewer's hands are never visible: from the start the viewer lets go of the cart, which stays behind at the 1+1 ramen display and drops out of view, and then walks with empty hands at the sides, out of the frame, past the shelves to the ramen tasting stand, ending close in front of the steel pot exactly as @Video1 ends. Never draw a hand, an arm or a floating object; the cart never follows the viewer."},
    # 12/14 허브에서 폰을 넣고 고개를 듦 (MA-2r · MA-5r · MA-6r 렌더가 같아 하나로)
    "MA-5r": {"start": "CHAIN", "hands": 'HANDS (read carefully). @Video1 has no hands or arms: the phone moves there on its own (the white card IS the phone). From 0 s to about 1.0 s the RIGHT hand holds the slim black phone up in the lower middle of the frame exactly as in the start image; its screen is turned off, completely black and glossy, no picture and no text. From about 1.0 s to 1.5 s the right hand lowers the phone and slides it into the hoodie pocket below the bottom edge; from about 1.5 s to the end no hand and no phone are visible: the viewer glances down into the cart (about 1.5 s to 1.7 s) and then looks up straight ahead at the store (from about 1.8 s), the left hand resting on the cart handle below the bottom edge. The cart does not move. Hands as in @Image2: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at the wrist. The phone never floats on its own; never a third hand, never a flat block or mitten shape, never fingers merging into the phone.'},
    # 12/14 MA-8 다시: 1차는 덜 돌아 시식대를 보며 끝남 → 카메라 회전을 초 단위로
    "MA-8": {"start": "CHAIN", "hands": 'HANDS AND CAMERA (read carefully). Both hands hold the red cart handle at the bottom of the frame the whole time, exactly as in the start image, and push and steer the cart; the cart only moves when the hands push it. THE CAMERA MUST TURN LIKE @Video1: from 0 s to about 1 s the viewer pushes straight ahead from the hub; from about 1 s to about 2.5 s the viewer and the cart turn clearly to the LEFT, about 45 degrees, so that by 2.5 s a tall shelf of jars and bottles (the camping season booth shelf) fills the left two thirds of the frame, close to the camera, and the ramen tasting stand is only small at the right edge; from about 2.5 s to the end the viewer stops in front of that shelf, looking at it up close. Never keep facing the tasting stand. Hands as in @Image2: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. Never a third hand, never a flat block or mitten shape, never fingers merging into the handle.'},
    # 12/14 선반 앞 → 고기 진열대 (넉넉히 경로 시작). 시식대 기둥은 렌더에서 숨김
    "MA-8w": {"start": "CHAIN", "hands": 'HANDS (read carefully). @Video1 has no hands or arms. From 0 s to about 1.5 s the viewer stands at the jar shelf with both hands on the red cart handle at the lower right of the frame, exactly as in the start image. From about 1.5 s to about 3.5 s both hands swing the cart around to the RIGHT by the handle (the hands turn the cart; it never turns by itself), so that the meat showcase at the back wall comes into view straight ahead; from about 3.5 s to the end both hands push the cart straight toward the long meat showcase, the handle just below the bottom edge so only the front of the cart is seen. Hands as in @Image2: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. Never a third hand, never a flat block or mitten shape, never fingers merging into the handle.'},
    # 12/14 폰을 드는 짧은 컷 (렌더 0.25초 간격으로 잼)
    "M3-0sp": {"start": "CHAIN", "hands": "HANDS (read carefully). @Video1 has no hands or arms: the phone moves there on its own (the white card IS the phone). From 0 s to about 1.2 s no hand is visible: the viewer has stopped and looks at the big display of orange ramen packs under the '1+1' sign. At about 1.2 s the RIGHT hand brings a slim black phone up from the bottom edge, and from about 1.6 s to the end holds it upright in the middle of the frame, exactly where and as large as the white card in @Video1; its screen is turned off, completely black and glossy, no picture and no text (the screen is added later); the four fingers curl around its left edge and the thumb lies along its right edge. Hands as in @Image2: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at the wrist. The cart does not move. The phone never floats on its own; never a third hand, never a flat block or mitten shape, never fingers merging into the phone."},
    "M4-0p": {"start": "CHAIN", "hands": 'HANDS (read carefully). @Video1 has no hands or arms: the phone moves there on its own (the white card IS the phone). From 0 s to about 1.2 s no hand is visible: the viewer has stopped and looks at the camping season booth shelf of jars and bottles up close. At about 1.2 s the RIGHT hand brings a slim black phone up from the bottom edge, and from about 1.6 s to the end holds it upright in the middle of the frame, exactly where and as large as the white card in @Video1; its screen is turned off, completely black and glossy, no picture and no text (the screen is added later); the four fingers curl around its left edge and the thumb lies along its right edge. Hands as in @Image2: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at the wrist. The cart does not move. The phone never floats on its own; never a third hand, never a flat block or mitten shape, never fingers merging into the phone.'},
    "M4-0gt": {"start": "CHAIN", "hands": 'HANDS (read carefully). @Video1 has no hands or arms: the phone moves there on its own (the white card IS the phone). From 0 s to about 1.2 s both hands hold the red cart handle at the bottom of the frame exactly as in the start image, the viewer stopped in front of the toy island full of block-toy boxes. At about 1.2 s the RIGHT hand leaves the handle and brings a slim black phone up from the bottom edge, and from about 1.6 s to the end holds it, while the LEFT hand stays on the handle at the lower left, upright in the middle of the frame, exactly where and as large as the white card in @Video1; its screen is turned off, completely black and glossy, no picture and no text (the screen is added later); the four fingers curl around its left edge and the thumb lies along its right edge. Hands as in @Image2: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at the wrist. The cart does not move. The phone never floats on its own; never a third hand, never a flat block or mitten shape, never fingers merging into the phone.'},
    "M1-1m": {"start": "CHAIN", "hands": 'HANDS (read carefully). @Video1 has no hands or arms: the phone moves there on its own (the white card IS the phone). From 0 s to about 2.2 s no hand is visible: the viewer has stopped and looks at the meat showcase over the cart. From about 1.5 s to 2.1 s the viewer glances down into the cart (lettuce and a white cup inside), the LEFT hand resting on the red cart handle at the bottom of the frame and staying there to the end. At about 2.2 s the RIGHT hand brings a slim black phone up from the bottom edge, and from about 2.5 s to the end holds it upright in the middle of the frame, exactly where and as large as the white card in @Video1; its screen is turned off, completely black and glossy, no picture and no text (the screen is added later); the four fingers curl around its left edge and the thumb lies along its right edge. Hands as in @Image2: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at the wrist. The cart does not move. The phone never floats on its own; never a third hand, never a flat block or mitten shape, never fingers merging into the phone.'},
    # 12/14 폰을 내리는 컷 · 전화 받고 계산대로 (렌더 0.5초 간격으로 잼)
    "M4-2t": {"start": "CHAIN", "hands": 'HANDS (read carefully). @Video1 has no hands or arms: the phone moves there on its own (the white card IS the phone). From 0 s to about 1.0 s the RIGHT hand holds a slim black phone whose screen is turned off, completely black and glossy, no picture and no text (the screen is added later) up in the lower middle of the frame exactly as in the start image, the LEFT hand on the red cart handle at the bottom. From about 1.0 s to 1.5 s the right hand lowers the phone and puts it into the hoodie pocket below the bottom edge; from about 1.5 s to the end the viewer looks up at the toy island and the cart in front of it, the right hand back on the handle below the bottom edge. The cart never moves or turns by itself: it moves only when the hands push it by the handle. Hands as in @Image2: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. Never a third hand, never a flat block or mitten shape, never fingers merging into the phone or the handle; the phone never floats on its own.'},
    "M1-1mr": {"start": "CHAIN", "hands": 'HANDS (read carefully). @Video1 has no hands or arms: the phone moves there on its own (the white card IS the phone). From 0 s to about 1.0 s the RIGHT hand holds a slim black phone whose screen is turned off, completely black and glossy, no picture and no text (the screen is added later) up in the lower middle of the frame exactly as in the start image, the LEFT hand on the red cart handle at the bottom. From about 1.0 s to 1.5 s the right hand lowers the phone and puts it into the hoodie pocket below the bottom edge; from about 1.5 s to the end the viewer looks up at the long meat showcase, the right hand back on the handle below the bottom edge. The cart never moves or turns by itself: it moves only when the hands push it by the handle. Hands as in @Image2: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. Never a third hand, never a flat block or mitten shape, never fingers merging into the phone or the handle; the phone never floats on its own.'},
    "M3-2p+K0g-1": {"start": "CHAIN", "hands": "HANDS (read carefully). @Video1 has no hands or arms: the phone and the cart move there on their own (the white card IS the phone). From 0 s to about 1.2 s the RIGHT hand holds a slim black phone whose screen is turned off, completely black and glossy, no picture and no text (the screen is added later) up in the lower part of the frame exactly as in the start image; from about 1.2 s to 1.7 s it lowers the phone into the hoodie pocket below the bottom edge. From about 1.7 s to 4.5 s the viewer looks up at the big '1+1' ramen display and the store clock. From about 2.0 s to about 6.0 s both hands take the red cart handle and turn the cart to the LEFT away from the 1+1 display, past the ramen tasting stand, and then into the long aisle toward the checkout at the far end; then both hands push the cart along, the handle just below the bottom edge so only the front of the cart is seen. At about 11.0 s the phone rings: the RIGHT hand leaves the handle, brings the phone up from the bottom edge and holds it upright in the lower middle of the frame to the end, exactly where and as large as the white card in @Video1, while the LEFT hand keeps pushing the cart. The cart never moves or turns by itself: it moves only when the hands push it by the handle. Hands as in @Image2: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. Never a third hand, never a flat block or mitten shape, never fingers merging into the phone or the handle; the phone never floats on its own."},
    "M4-2p+K0i-1": {"start": "CHAIN", "hands": 'HANDS (read carefully). @Video1 has no hands or arms: the phone and the cart move there on their own (the white card IS the phone). From 0 s to about 1.2 s the RIGHT hand holds a slim black phone whose screen is turned off, completely black and glossy, no picture and no text (the screen is added later) up in the lower part of the frame exactly as in the start image; from about 1.2 s to 1.7 s it lowers the phone into the hoodie pocket below the bottom edge. From about 1.7 s to 4.5 s the viewer looks at the camping season booth shelf, the cart standing sideways at the right with its red handle in view. From about 4.5 s to about 5.5 s both hands take the red cart handle and swing the cart around to the RIGHT (the cart stood sideways beside the viewer; after the swing it points straight down the long aisle); then both hands push the cart along, the handle just below the bottom edge so only the front of the cart is seen. At about 10.5 s the phone rings: the RIGHT hand leaves the handle, brings the phone up from the bottom edge and holds it upright in the lower middle of the frame to the end, exactly where and as large as the white card in @Video1, while the LEFT hand keeps pushing the cart. The cart never moves or turns by itself: it moves only when the hands push it by the handle. Hands as in @Image2: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. Never a third hand, never a flat block or mitten shape, never fingers merging into the phone or the handle; the phone never floats on its own.'},
    "K0j-1": {"start": "CHAIN", "hands": 'HANDS (read carefully). @Video1 has no hands or arms: the phone and the cart move there on their own (the white card IS the phone). From 0 s to about 1 s both hands hold the red cart handle in front of the toy island, exactly as in the start image. From about 1 s to about 6.5 s both hands steer the cart: first LEFT around the corner past the meat showcase, then RIGHT past the camping season booth into the long aisle, the handle just below the bottom edge. At about 6.5 s the phone rings: the RIGHT hand leaves the handle, brings a slim black phone whose screen is turned off, completely black and glossy, no picture and no text (the screen is added later) up from the bottom edge and from about 7 s to the end holds it upright in the lower middle of the frame, exactly where and as large as the white card in @Video1, while the LEFT hand keeps pushing the cart straight down the long aisle toward the checkout. The cart never moves or turns by itself: it moves only when the hands push it by the handle. Hands as in @Image2: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. Never a third hand, never a flat block or mitten shape, never fingers merging into the phone or the handle; the phone never floats on its own.'},
    # 12/14 시식 뒤 라면 한 묶음을 들고 카트로 (기둥 숨긴 렌더, 0.5초 간격으로 잼)
    "M2-2": {"start": "CHAIN", "hands": 'HANDS (read carefully). @Video1 has no hands or arms: the cup, the ramen pack and the cart move there on their own. From 0 s to about 0.5 s the RIGHT hand puts the empty white paper sample cup back down on the counter next to the other cups and lets go. From about 0.5 s to about 5.9 s no hand is visible: the viewer looks at the steaming pot and the stack of orange ramen multipacks beside it, thinking. At about 6.0 s the RIGHT hand picks up one orange ramen multipack (a bowl of noodles printed on it, no readable text) from the stack, and from about 6.5 s to about 15 s both hands carry it low at the bottom of the frame, exactly where and as large as the orange pack in @Video1, while the viewer walks back along the aisle to the parked cart. At about 15.5 s the viewer leans over the cart and drops the pack into the basket next to the lettuce and the cup; from about 16.2 s to the end both hands hold the red cart handle at the bottom of the frame. The cart never moves by itself. Hands as in @Image2: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. The pack never floats on its own; never a third hand, never a flat block or mitten shape, never fingers merging into the pack, the cup or the handle.'},
    # 12/14 라면 길 전화 컷 (렌더 0.5초 간격으로 잼, 통로에 사람 더하지 않기)
    "K0c-1": {"start": "CHAIN", "extra": ['The long aisle itself stays empty: no shopper stands or walks in the aisle near the camera; the friend and the cashier are only small, far away at the checkout at the end of the aisle.'], "hands": 'HANDS (read carefully). @Video1 has no hands or arms: the phone and the cart move there on their own (the white card IS the phone). From 0 s to about 1 s both hands hold the red cart handle at the bottom of the frame exactly as in the start image, the viewer looking into the cart. From about 1 s to about 3 s both hands push and turn the cart to the RIGHT into the long aisle; then both hands push the cart straight down the long aisle toward the checkout at the far end, the handle just below the bottom edge so only the front of the cart is seen. At about 4.5 s the phone rings: the RIGHT hand leaves the handle, brings a slim black phone whose screen is turned off, completely black and glossy, no picture and no text (the screen is added later) up from the bottom edge and holds it upright in the lower middle of the frame to the end, exactly where and as large as the white card in @Video1, while the LEFT hand keeps pushing the cart. The cart never moves or turns by itself: it moves only when the hands push it by the handle. Hands as in @Image2: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. Never a third hand, never a flat block or mitten shape, never fingers merging into the phone or the handle; the phone never floats on its own.'},
    "K0d-1": {"start": "CHAIN", "extra": ['The long aisle itself stays empty: no shopper stands or walks in the aisle near the camera; the friend and the cashier are only small, far away at the checkout at the end of the aisle.'], "hands": 'HANDS (read carefully). @Video1 has no hands or arms: the phone and the cart move there on their own (the white card IS the phone). From 0 s to about 1 s both hands hold the red cart handle at the bottom of the frame exactly as in the start image, the viewer looking into the cart. From about 1 s to about 3 s both hands push and turn the cart to the LEFT past the meat counter and the orange 1+1 display; then both hands push the cart straight down the long aisle toward the checkout at the far end, the handle just below the bottom edge so only the front of the cart is seen. At about 8.0 s the phone rings: the RIGHT hand leaves the handle, brings a slim black phone whose screen is turned off, completely black and glossy, no picture and no text (the screen is added later) up from the bottom edge and holds it upright in the lower middle of the frame to the end, exactly where and as large as the white card in @Video1, while the LEFT hand keeps pushing the cart. The cart never moves or turns by itself: it moves only when the hands push it by the handle. Hands as in @Image2: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. Never a third hand, never a flat block or mitten shape, never fingers merging into the phone or the handle; the phone never floats on its own.'},
    "K0e-1": {"start": "CHAIN", "extra": ['The long aisle itself stays empty: no shopper stands or walks in the aisle near the camera; the friend and the cashier are only small, far away at the checkout at the end of the aisle.'], "hands": 'HANDS (read carefully). @Video1 has no hands or arms: the phone and the cart move there on their own (the white card IS the phone). From 0 s to about 1 s both hands hold the red cart handle at the bottom of the frame exactly as in the start image, the viewer looking into the cart. From about 1 s to about 2.5 s both hands push and turn the cart to the LEFT past the 1+1 display and the ramen tasting stand; then both hands push the cart straight down the long aisle toward the checkout at the far end, the handle just below the bottom edge so only the front of the cart is seen. At about 7.5 s the phone rings: the RIGHT hand leaves the handle, brings a slim black phone whose screen is turned off, completely black and glossy, no picture and no text (the screen is added later) up from the bottom edge and holds it upright in the lower middle of the frame to the end, exactly where and as large as the white card in @Video1, while the LEFT hand keeps pushing the cart. The cart never moves or turns by itself: it moves only when the hands push it by the handle. Hands as in @Image2: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. Never a third hand, never a flat block or mitten shape, never fingers merging into the phone or the handle; the phone never floats on its own.'},
    # 12/14 고기 쪽 길: 시식 뒤 라면 들고 카트로 (기둥 숨긴 렌더, 0.5초 간격으로 잼)
    "M2-2m": {"start": "CHAIN", "hands": 'HANDS (read carefully). @Video1 has no hands or arms: the cup, the ramen pack and the cart move there on their own. From 0 s to about 0.5 s the RIGHT hand puts the empty white paper sample cup back down on the counter next to the other cups and lets go. From about 0.5 s to about 6.4 s no hand is visible: the viewer looks at the steaming pot and the stack of orange ramen multipacks beside it, thinking. At about 6.5 s the RIGHT hand picks up one orange ramen multipack (a bowl of noodles printed on it, no readable text) from the stack, and from about 7 s to about 12.5 s both hands carry it low at the bottom of the frame, exactly where and as large as the orange pack in @Video1, while the viewer walks back to the cart parked in front of the long meat showcase. At about 12.8 s the viewer leans over the cart and drops the pack into the basket next to the lettuce and the cup; from about 13.5 s to the end both hands hold the red cart handle at the bottom of the frame. The cart never moves by itself. Hands as in @Image2: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. The pack never floats on its own; never a third hand, never a flat block or mitten shape, never fingers merging into the pack, the cup or the handle.'},
    # 12/14 1+1 쪽 길: 시식 뒤 라면 들고 카트로 (기둥 숨긴 렌더, 0.5초 간격으로 잼)
    "M2-2s": {"start": "CHAIN", "hands": 'HANDS (read carefully). @Video1 has no hands or arms: the cup, the ramen pack and the cart move there on their own. From 0 s to about 0.5 s the RIGHT hand puts the empty white paper sample cup back down on the counter next to the other cups and lets go. From about 0.5 s to about 6.4 s no hand is visible: the viewer looks at the steaming pot and the stack of orange ramen multipacks beside it, thinking. At about 6.5 s the RIGHT hand picks up one orange ramen multipack (a bowl of noodles printed on it, no readable text) from the stack, and from about 7 s to about 15.5 s both hands carry it low at the bottom of the frame, exactly where and as large as the orange pack in @Video1, while the viewer walks back to the cart parked beside the big orange 1+1 ramen display. At about 16 s the viewer leans over the cart and drops the pack into the basket next to the lettuce and the cup; from about 16.8 s to the end both hands hold the red cart handle at the bottom of the frame. The cart never moves by itself. Hands as in @Image2: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. The pack never floats on its own; never a third hand, never a flat block or mitten shape, never fingers merging into the pack, the cup or the handle.'},
    # 12/14 상자 · 인형 길 마지막 전화(한 번에 21초, 기둥 숨긴 렌더). 앞 영상 끝이 자리를 잃어서 시작 그림 없이 — 앞 꼬리는 나중에 이 영상 첫 장면으로 맞춤
    "K0k-3": {"extra": ['The video opens in front of the colorful toy island (shelves of toy boxes with cars, houses and rabbits, plush toys on top) with the phone already up at the ear-call position in the lower middle, exactly as in the first frame of @Video1.', 'The long aisle itself stays empty: no shopper stands or walks in the aisle near the camera; the friend and the cashier are only small, far away at the checkout at the end of the aisle.'], "hands": 'HANDS (read carefully). @Video1 has no hands or arms: the phone and the cart move there on their own (the white card IS the phone). The viewer is on a phone call the whole time: from 0 s to the end the RIGHT hand holds a slim black phone whose screen is turned off, completely black and glossy, no picture and no text (the screen is added later) upright in the lower middle of the frame, exactly where and as large as the white card in @Video1 at every moment. The LEFT hand alone pushes and steers the cart by the red handle, the handle just below the bottom edge so only the front of the cart is seen: from about 1.5 s to 3.5 s the left hand turns the cart to the LEFT away from the toy island; from about 4 s to 8 s the cart rolls past the camping season booth and the ramen tasting stand; from about 8.5 s to 9.5 s the left hand turns the cart to the RIGHT into the long aisle; from about 10 s to the end it pushes the cart straight down the aisle toward the checkout at the far end. The cart never moves or turns by itself: it moves only when the left hand pushes it. Hands as in @Image2: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. Never a third hand, never a flat block or mitten shape, never fingers merging into the phone or the handle; the phone never floats on its own.'},
    "K0a-1_p2of2": {"start": "58bed690-5e02-47c7-8567-98b3214b0cfc",
             "extra": [
        "THE WAITING SHOPPER REPLACES THE LIGHT-BLUE FIGURE (important): the light-blue rounded figure standing behind the black snack rack at the far-left checkout counter IS the waiting shopper. Draw him exactly in its place and at its size; that figure must disappear completely. Never leave a blue or see-through column there, and never draw a second shopper next to it. The same for the yellow figure (the cashier) and the green figure (the friend): each real person stands exactly where its figure stands, and nothing of the figures remains."],
             "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the cart and the phone move there on their own. "
        "THE CART NEVER MOVES BY ITSELF (very important, 12/14): exactly as in the start image, the red cart handle runs across the bottom of the frame and the viewer's two hands hold it, left hand at the lower left and right hand at the lower right, grey sleeves leaving the frame at the bottom corners. "
        "From 0 s to about 6.8 s both hands stay on the handle, visibly pushing the cart, and no phone is in the frame. "
        "At about 6.9 s the viewer's own RIGHT hand lets go of the handle and brings a phone up from the bottom edge, and from about 7.3 s to the end it holds the phone upright in the lower middle of the frame, "
        "exactly where and as large as the phone in @Video1, swaying gently with the walk exactly as in @Video1. It is a slim black smartphone, its screen turned off, completely black and glossy "
        "with only a soft reflection, no picture and no text at any moment (the screen is added later). One adult right hand as in {hand}: exactly five fingers, natural warm skin, short clean nails, "
        "no ring, no watch, the grey hoodie cuff at the wrist and the forearm leaving the frame at the bottom edge; the four fingers curl around the left edge of the phone and the thumb lies along "
        "its right edge, so the whole screen stays visible. The LEFT hand stays on the red cart handle at the lower left of the frame the whole time, visibly pushing the cart one-handed. The phone never floats on its own and never slides out of the hand; "
        "never a second right hand, never a flat block, box or mitten shape, never fingers merging into the phone.")},
    # 전화 받는 영상 앞 절반: 시작 그림 = 두 팩 비교 영상(M1-2 v1) 끝 프레임. 팩을 카트에 넣고 카트를 돌려 통로로 (폰은 뒤 절반)
    "K0a-1_p1of2": {"start": "656c89df-3050-4709-b07f-71f43ee9c229",
             "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the meat packs and the cart move there on their own. "
        "From 0 s to about 1.6 s, exactly as in the start image, the viewer's own LEFT hand holds the striped pork-belly pack and the RIGHT hand holds the pork-neck pack, low in front, each from below with the thumb on top. "
        "From about 1.7 s the viewer turns around briskly to the cart behind, the hands still holding the packs; from about 2.5 s the two hands lower the packs over the cart basket and at about 3.9 s let go, "
        "so both packs drop into the basket next to the cabbage exactly where they land in @Video1. "
        "THE CART NEVER MOVES BY ITSELF (very important, 12/14): from about 4.2 s to the end the viewer's two hands hold the red cart handle and are always visible at the bottom of the frame together with the handle. "
        "From about 4.2 s to about 7.8 s both hands rest on the red handle at the near end of the cart while the viewer looks down into the basket. "
        "From about 7.9 s to about 9.3 s the two hands grip the handle firmly and swing the cart around toward the aisle: the cart turns only because the hands turn it, the hands and wrists moving exactly with the handle. "
        "From about 9.4 s to the end the viewer pushes the cart down the aisle: the red handle runs across the bottom of the frame and both hands hold it, left hand at the lower left and right hand at the lower right, grey sleeves leaving the frame at the bottom corners (draw the handle and hands there even where @Video1 shows the handle lower). "
        "Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. "
        "A pack never floats on its own; never a third hand, never a flat block, box or mitten shape, never fingers merging into a tray or the handle. No phone in this shot. The labels are plain, with no readable text.")},
    # 두 팩 비교: 시작 그림 = 고기 집는 영상(M1-1 v1) 끝 프레임. 손은 그대로, 시선만 왼쪽 팩 → 오른쪽 팩
    "M1-2": {"start": "626717ff-033a-446d-8c1a-9811e5e40bed",
             "extra": ["The yellow figure partly seen at the top edge behind the glass is the butcher from the start image (white cook hat, white shirt, navy apron), arranging trays; only his apron and hands show at the top edge, exactly as much as the figure in @Video1."],
             "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the two meat packs move there on their own. Exactly as in the start image, the viewer's own LEFT hand holds "
        "the striped pork-belly pack in the lower-left of the frame and the viewer's own RIGHT hand holds the pork-neck pack (dark red chunks) in the lower-right, "
        "each from below with the thumb on top near the edge, as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, "
        "a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. The hands keep both packs still and low in front of the body for the whole shot; "
        "only the view moves, exactly as in @Video1: it slowly drifts from the left pack to the right pack and stays on the right pack, so the packs shift and turn in the frame "
        "exactly as in @Video1. Each pack stays in its hand at every moment and never floats or slides; never a third hand, never a flat block, box or mitten shape, "
        "never fingers merging into a tray. The labels are plain, with no readable text.")},
    # 고기 두 팩 집기: 시작 그림 = 쇼케이스로 걷는 영상(MA-1 v1) 끝 프레임 (렌더 첫 프레임과 같은 자리). 렌더는 팔 없음 → 손 문단을 시간대별로
    "M1-1": {"start": "7e5c3279-5401-43b4-9ce3-163e125b5be0",
             "hands": (
        "HANDS (read carefully). @Video1 has no hands or arms: the two meat packs rise and move there on their own. "
        "From 0 s to about 4.6 s no hand, no arm and nothing held is in the frame: the viewer lets go of the cart, steps past its left side up to the glass showcase and looks down into it. "
        "At about 4.7 s the viewer's own LEFT hand comes in from the bottom-left edge, takes the striped pork-belly pack (pale pink meat with white fat stripes under clear plastic wrap, a plain cream label) "
        "from the front row exactly where it lies in @Video1, and lifts it toward the camera; from about 5.4 s to the end it is held low in the lower-left of the frame, tilted toward the viewer, "
        "exactly where and as large as the pack in @Video1. The left hand holds it from below: four fingers under the tray, the thumb on top along the near edge. "
        "At about 6.4 s the viewer's own RIGHT hand comes in from the bottom-right edge, takes a pork-neck pack (dark red chunks under clear plastic wrap, a plain cream label) from the right section "
        "and lifts it the same way; from about 7.0 s to the end it is held in the lower-right of the frame next to the left pack, exactly where and as large as in @Video1, held from below the same way. "
        "Both hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist, the forearms leaving the frame at the bottom edge. "
        "A pack never floats on its own and never slides out of its hand; exactly one hand per pack. Never a third hand, never a flat block, box or mitten shape, never fingers merging into a tray. "
        "The labels are plain, with no readable text.")},
    # 쇼케이스로 걸어감: 시작 그림 = 갈림길 영상(S1-3 v1) 마지막 프레임. 렌더 첫 프레임은 시선이 조금 더 위 → 0.6초 안에 맞춤. 시식대 손님은 회색 머리 남자로 이어짐
    "MA-1": {"start": "a07f94ed-531d-4430-a4e4-322d9eb68173", "drop": ["shopper_wall"],
             "extra": ["CONTINUITY. The start image is the last frame of the previous shot: the view there is slightly lower than in @Video1. "
                       "During the first 0.6 s the view tilts up gently into the framing of @Video1 while the cart starts to roll; after that follow @Video1 exactly. "
                       "Everyone in the start image stays the same person in the same clothes: the butcher behind the showcase, the ramen sample staff and the grey-haired man in a navy jacket at the sample stand on the left."],
             "replace": [[r"is a shopper, a woman with long straight black hair, olive T-shirt and dark trousers; @Image\w+ shows only how this person looks\.",
                          "is the grey-haired man in a navy jacket from the start image, still tasting a sample at the stand."]]},
    # 갈림길에 멈춤: 시작 그림 = 정육 코너로 걷는 영상(S1-1 v1) 마지막 프레임. 렌더 첫 프레임은 시선이 조금 더 위(이전 렌더 끝과 안 맞음) → 0.6초 안에 맞춤.
    #   앞 영상에서 여자 손님(올리브 티)이 오른쪽 1+1 상자 앞으로 걸어 나옴 → 오른쪽으로 나가게, 시식대의 파란 기둥은 다른 손님으로
    "S1-3": {"start": "d850b9c0-a955-4e67-a396-87d527c4ad0a",
             "extra": ["CONTINUITY. The start image is the last frame of the previous shot, taken a moment earlier: the view there is slightly lower than in @Video1. "
                       "During the first 0.6 s the view tilts up gently and settles exactly into the framing of @Video1; after that follow @Video1 exactly. "
                       "The woman in the olive T-shirt and dark trousers walking on the right side of the start image keeps walking at the same easy pace to the right, "
                       "passes behind the stack of boxes under the 1+1 sign and leaves the frame on the right within about 1.5 s; she does not come back."],
             "drop": ["shopper_wall"],
             "replace": [[r"is a shopper, a woman with long straight black hair, olive T-shirt and dark trousers; @Image\w+ shows only how this person looks\.",
                          "is another shopper, a middle-aged man with short grey hair in a navy jacket, tasting a sample at the stand (in the start image he is hidden behind the left shelf; he comes into view as the view tilts up); he is NOT the woman in the olive T-shirt."]]},
    "S1-1": {"start": "ba597880-07d0-45f7-866a-cb96eac15812"},   # chatgpt_mart/S1-1_start.png (S0-2 v4 끝 프레임 + 정육 점원 고침)
    "S0-2": {"start": "d2559d1a-4f43-48da-bba7-1dda6355ac14",   # chatgpt_mart/S0-2_start.png (화면 꺼짐)
             "hands": (
        "HANDS (read carefully). From 0 s to about 1.2 s the phone in @Video1 floats by itself in the lower middle of the frame: it is a slim black "
        "smartphone held upright by the viewer's own RIGHT hand, as in {hand}: one adult right hand with exactly five fingers, natural warm skin, short "
        "clean nails, no ring, no watch, the grey hoodie cuff at the wrist and the forearm leaving the frame at the bottom edge. Exactly as in the start image: the "
        "four fingers curl around the left edge of the phone and the thumb lies along its right edge, so the whole screen stays visible; the phone stays exactly "
        "where and as large as in @Video1, its screen turned off, completely black and glossy with only a soft reflection, no picture and no text at any moment (the screen is added later). At about 1.2 s the hand lowers the phone straight down "
        "out of the bottom edge, together, in one move; from then on no hand, no arm and no phone is in the frame. The left hand is never in the frame. "
        "Never a second right hand, never a flat block, box or mitten shape, never fingers merging into the phone.")},
}
# 12/14: 앞 컷 끝 프레임에서 이어 뽑는 단위 (시작 그림 id는 dreamina_req.py에 직접 줌)
# 12/14 팀원 렌더(mart_1214_68)로 라면 · 맥주 길 계산대 친구 영상: 고기 없는 카트 판(K2h-1+K2f-1)을 그대로 빌리고, 카트 속은 시작 그림대로, 끝에 K2b/K2d 2.5초
import copy as _copy
for _k in ["K2h-1m+K2f-1m+K2b-1", "K2h-1n+K2f-1n+K2d-1"]:
    _o = _copy.deepcopy(OVR["K2h-1+K2f-1"]); _o["start"] = "CHAIN"
    _o["replace"][0][0] = _o["replace"][0][0].replace("about 68% from the left edge of the frame from the start, close to the camera,", r"about \d+% from the left edge of the frame from [^,]+, [^,]+,")
    _o["replace"].append([r" No viewer hands are visible\.", ""])
    _o["extra"][0] = ("CART CONTENTS (important for the story). Until about 14.5 s the viewer's cart holds exactly what the start image shows, nothing added, nothing removed, nothing moving. "
                      "There is NO meat in the cart before the friend brings it. From about 16 s exactly ONE meat pack (a clear plastic tray of red striped pork belly) lies in the basket on top of the other things, and stays there to the end. Never more than one meat pack.")
    _o["extra"] += ["From about 18.5 s to the end (21 s) the viewer keeps looking down into the cart with both hands on the handle; the friend stands beside the cart at the right edge, talking with a small gesture, exactly where the green figure is in @Video1.",
                    "Keep the look of the start image all the way: the same real snack racks, white counters with black belts, bright white glass storefront, the same light and colors.", CHECKOUT_DRESS, CEIL_FLOOR]
    OVR[_k] = _o
_cl = ("HANDS (read carefully). @Video1 has no hands or arms: the cart stands still there. The viewer's own two hands rest on the red cart handle the whole time, left hand on the left part and right hand on the right part, exactly as in the start image, the forearms coming up from the bottom edge. "
       "Hands as in {hand}: adult hands with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at each wrist. Never a third viewer hand, never a flat block or mitten shape, never fingers merging into the handle.")
for _k in ["K2e-1", "K2a-1"]:
    OVR[_k] = {"start": "CHAIN", "hands": _cl, "extra": [
        "CART CONTENTS: exactly what the start image shows; nothing is added to or removed from the cart, and nothing in it moves.",
        "The friend stands beside the cart at the right edge exactly where the green figure is in @Video1, talking to the viewer with a small gesture; he never walks in front of the cart.",
        "Keep the look of the start image: the same real snack racks, white counters with black belts, bright white glass storefront, the same light and colors.", CHECKOUT_DRESS, CEIL_FLOOR]}
OVR["K2a-1"]["extra"][1] = "The friend stands beyond the far end of the cart in front of the exit door exactly where the green figure is in @Video1, the same young man as in the start image, looking at the viewer and talking with a small gesture; he stays there and never walks in front of the cart."
# 12/14: 계산대로 가는 전화 컷은 통로에 사람을 더하지 않음 (K0m-2에서 친구 닮은 남자가 통로에 생김)
OVR.setdefault("K0j-1", {}).setdefault("extra", []).append("The start image is a little closer to the toy island than the first frame of @Video1; begin exactly from the start image and, while the cart pulls back and turns, settle into the camera path of @Video1 within the first 1.5 seconds.")
# 12/14: 허브 → 정육 쇼케이스(MA-1) 다시: 렌더 걸음을 고르게 폄(smooth_cam.py) · 시식 직원 · 회색 머리 손님 기둥 숨김 → 글로만, 흔들림 문장 뺌
OVR["MA-1"]["replace"] = [[r"the view sways gently with each step", "the view bobs gently with each step exactly as in @Video1 (a natural walking rhythm), without any sudden head turns or shaking"], [r"At about 7\.5 s", "At about 7 s"], [r"The orange figure about 31%", "The yellow figure about 37%"], [r"about 90% from the left edge of the frame from about 3 s", "about 90% from the left edge of the frame from about 2 s"]]
OVR["MA-1"]["extra"].append("The grey-haired man in a navy jacket from the start image is left out of @Video1 on purpose: while the tasting stand is in view he stands at its far side, tasting a sample cup, and stays there until the stand leaves the frame; never a mannequin, column or cylinder near the stand.")
CHECKOUT_TEXT = {"K0k-3"}
QDROP = {"K0j-1", "K0e-1", "K0k-3", "K0k-3_p1of2", "K0k-3_p2of2"}
for _k in QDROP: OVR.setdefault(_k, {}).setdefault("drop", []).append("shopper_queue")
for _k in ["K0j-1", "M3-2p+K0g-1", "M4-2p+K0i-1", "K0m-2"]:
    OVR.setdefault(_k, {}).setdefault("extra", []).append("The long aisle itself stays empty: no shopper stands or walks in the aisle near the camera; the friend and the cashier are only small, far away at the checkout at the end of the aisle.")
for _k in ["MA-2", "MA-3", "MA-8", "M6-1", "K2-1a", "K2-1m", "K2-1n", "MA-8w", "M6-1w", "M5-1", "M5-2k+K0k-1k", "M6-1w"]:
    OVR.setdefault(_k, {}).setdefault("start", "CHAIN")


def who(parts):
    """단위의 사람: {역할: {"t0", "t1", "side", "h"(화면 높이 비율), "frac"(단위 안에서 보이는 비율)}}. parts = [[컷, i, n], ...]
    12/11 밤 3판: 크기 · 보이는 시간을 같이 잼. 첫 묶음에서 잠깐 스친 기둥을 '2초부터 왼쪽'으로 적었더니
    모델이 그 사람을 통로 앞에 크게 새로 세움 (K0b-1 · K0d-1 · MA-5r)"""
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
        e["side"] = "left" if cx < 0.38 else ("right" if cx > 0.62 else "center")
        e["frac"] = round(min(1.0, e["n"] * 0.25 / max(total, 0.25)), 2)
        del e["xs"], e["hs"], e["n"]
    return res


PLAN = json.load(open(P("Art/Blender/previz/mart_gen_plan.json"), encoding="utf-8"))
# 잰 목록에 빠진 사람 (12/11 밤: M3-2p는 mart_people_in_cuts에 사람이 비어 있지만 렌더에 정육 점원이 보임)
EXTRA = {
    "M3-2p+K0g-1": ["The orange figure with a white hat behind the meat counter on the left, about 10% from the left edge, from about 2 s to 4.5 s, small and far away, "
                    "is the butcher (white cook hat, white shirt, navy apron); draw him there behind the counter glass, arranging meat packs. He stays behind the counter."],
}


# 12/11 밤: 먼 계산대에서 끊으면 앞뒤 사람 수 · 자리가 안 맞음 → 계산대로 가는 길과 K1-1을 한 영상으로 (이음새를 계산대 바로 앞으로)
#   렌더는 두 렌더를 이어 붙인 파일 (units/idle_mart/<id>.mp4). 사람이 멀어 어려우니 Seedance 2.5
MERGE = {"K0h-1+K1-1": ["K0h-1", "K1-1"], "M3-2+K0f-1+K1-1": ["M3-2+K0f-1", "K1-1"], "M3-2p+K0g-1+K1-1": ["M3-2p+K0g-1", "K1-1"],
         "K0b-1+K1-1k": ["K0b-1", "K1-1k"], "K0d-1+K1-1m": ["K0d-1", "K1-1m"], "K0e-1+K1-1m": ["K0e-1", "K1-1m"], "K0c-1+K1-1m": ["K0c-1", "K1-1m"]}
byid = {u["id"]: u for u in units}
def piece(i):   # 단위 이름이면 그 단위, 아니면 컷 하나 (K1-1k처럼 단위 없이 대표 컷을 같이 쓰는 것)
    if i in byid: return byid[i]["parts"], byid[i]["sec"], byid[i]["cuts"]
    return [[i, 1, 1]], next(x["sec"] for x in PLAN if x["cut"] == i), [i]
for mid, ids in MERGE.items():
    ps = [q for i in ids for q in piece(i)[0]]; sec = sum(piece(i)[1] for i in ids)
    units.append({"id": mid, "parts": ps, "unit": mid, "cuts": [q[0] for q in ps], "sec": sec, "gen_sec": int(-(-sec // 1)),
                  "model": "sd25", "status": "합친 단위", "grades": []})

out = {}
for u in units:
    cuts = u["cuts"]
    key = u["id"] if u["id"] in acts else ("+".join(cuts) if "+".join(cuts) in acts else None)   # 12/13: 나눈 단위(_p1of2)는 단위 이름의 문장이 있으면 그것
    lines = [acts[key]] if key else [acts.get(c) or acts.get(c.rsplit("-", 1)[0] + "-1", "") for c in cuts]
    if u["id"] in MERGE and u["id"] not in acts:   # 합친 단위: 각 단위의 문장을 차례로 (단위 이름이 actions에 있으면 그것)
        lines, t = [], 0.0
        for i in MERGE[u["id"]]:
            ln = acts.get(i) or " ".join(acts.get(c) or acts.get(c.rsplit("-", 1)[0] + "-1", "") for c in piece(i)[2])
            lines.append(ln if t == 0 else f"From about {t:.0f} s: {ln}"); t += piece(i)[1]
    k, i, n = u["parts"][0]
    if n > 1: lines.append(f"(This clip is part {i} of {n} of that action; show only the part that matches the camera motion in @Video1.)")
    pp = who(u["parts"])
    people = sorted(pp, key=lambda r: pp[r]["t0"])
    named = [r for r in people if r not in OVR.get(u["id"], {}).get("drop", [])]   # drop: 시트를 넣지 않을 사람 (문장은 replace로 바꿈)
    nohands = any("No viewer hands" in l for l in lines if l) and not OVR.get(u["id"], {}).get("hands")   # 12/14: 손 문단을 따로 준 단위는 손을 그림   # 손이 안 나오는 컷은 손 시트 · 네모 팔 문장을 빼서 손을 만들어 넣지 않게
    # 12/11 밤 3판: 손 시트를 손이 나오는 모든 단위에 (첫 1초에 네모 팔이 그대로 남았음)
    sheets = ["style"] + ([] if nohands else ["hand"]) + named
    refs = {s: f"@Image{j + 1}" for j, s in enumerate(sheets)}
    txt = [
        # 12/11 저녁: 스타일이 절반만 입혀짐(렌더의 단색 · 각진 모양을 따라감) → 렌더는 카메라 · 자리만, 겉모습은 그림에서
        "@Video1 is only a crude low-poly 3D blockout of a first-person shot. Use it ONLY for the camera path, camera height, timing and where things stand. "
        "Do NOT copy its flat colors, blocky shapes, plain surfaces or flat lighting. Copy its camera exactly, frame by frame: same speed, same turns, no extra camera moves.",
        f"Rebuild every surface in the look of {refs['style']}: a bright, clean supermarket under white fluorescent light, soft realistic shading, "
        "detailed product packaging, gentle floor reflections, shiny metal. Keep the same layout as @Video1.",
        # 12/11 저녁: 원기둥 → 머리 달린 기둥 사람 (얼굴 쪽 = 보는 방향)
        "Simple faceless mannequin figures in @Video1 (rounded body in one flat color, skin-colored ball head, dark hair on the back of the head) "
        "are stand-ins for real people: replace EVERY one with a real, natural-looking person at the same spot, facing where its face points, "
        "breathing and moving naturally the whole time. Every person keeps doing something with their hands, head and body like real staff and shoppers; nobody stands frozen or poses. "
        "The figures turn and sway slightly in @Video1: follow where they stand and face, but give them real, lively actions. No mannequin, pillar or faceless figure may remain in the video. Each person stands exactly INSIDE the outline of the figure it replaces, never beside it: nothing of the figure is left over next to the person (no colored or see-through cylinder, no rounded block, no ball head), even when the person stands close to the camera or behind a counter.",   # 12/14: 라면 시식 직원 옆 · 전화 영상 계산대에 기둥이 남음
    ]
    # 12/13 밤: 폰 화면은 늘 꺼진 검은 화면 (사용자: Unity가 화면을 올려 쓰고 끈 뒤 내림 — 생성된 화면이 내릴 때 보이면 안 됨)
    # 12/13 밤: 렌더는 팔 없음(HIDE_ARMS=1, 든 물건만 움직임) → 손은 문단으로 길게. 단위마다 손 문단이 있으면 그것(OVR), 없으면 공통 문단
    ov = OVR.get(u["id"], {})
    if ov.get("start"):
        txt.append("The first frame is exactly the start image: same objects, same people, same look; the video continues from it.")
    if nohands:
        txt.append("The viewer's own hands, arms and legs are never in the frame.")
    elif ov.get("hands"):
        txt.append(ov["hands"].replace("{hand}", refs["hand"]))
    else:
        txt.append(f"HANDS (read carefully). @Video1 has no hands or arms: every object the viewer holds (phone, meat packs, ramen, cup, cart handle) moves there on its own. "
                   f"Draw the viewer's own real hands holding exactly those objects and moving together with them, as in {refs['hand']}: adult hands with exactly five fingers, "
                   "natural warm skin, short clean nails, no ring, no watch, grey hoodie cuffs at the wrists, the forearms leaving the frame at the bottom edge. "
                   "A held object never floats on its own and never slides out of the hand. Never a third hand, never a flat block, box or mitten shape, never fingers merging into an object.")
    if any("phone" in (l or "") for l in lines) and not ov.get("hands"):   # 폰 화면은 Unity가 덮음 (mart_phone_track.json)
        txt.append("When the phone is up, it floats by itself in @Video1: it is held by the viewer's real right hand (five fingers, natural skin, grey hoodie sleeve), a slim black smartphone at exactly the same place and size in the frame as in @Video1 at every moment; its screen turned off, completely black and glossy with only a soft reflection, no picture and no text at any moment (the screen is added later).")
    for r in people:
        e = pp[r]; col = COLOR.get(r, "blue")
        side = "in the center of the frame" if e["side"] == "center" else f"on the {e['side']} side of the frame"
        when = "from the start" if e["t0"] < 0.3 else f"from about {e['t0']:.0f} s"
        if e["frac"] < 0.12:   # 잠깐 보임: 그 자리 · 그 때만, 키우지 않게
            edge = e["x"] < 0.12 or e["x"] > 0.88
            txt.append(f"A {col} figure about {round(e['x'] * 100)}% from the left edge of the frame is seen only briefly, from about {e['t0']:.1f} s to {e['t1'] + 0.25:.1f} s"
                       + (", partly cut off by the frame edge" if edge else "") + f": it is {DESC[r]} ({refs.get(r, "@ImageX")} shows only how this person looks). "
                       "Draw this person only there and only then, at the figure's size; do not show this person anywhere else.")
            continue
        size = ("small and far away" if e["h"] < 0.3 else ("at mid distance" if e["h"] < 0.55 else "close to the camera"))
        side = f"about {round(e['x'] * 100)}% from the left edge of the frame"
        txt.append(f"The {col} figure {side} {when}, {size}, is {DESC[r]}; {refs.get(r, "@ImageX")} shows only how this person looks. "
                   f"This person {ACT[r]}. This person stays at the figure's spot and looks exactly as large as the figure in @Video1 at every moment; never walk toward the camera."
                   + (" The cashier stands BEHIND the checkout counter, on the far side of the black snack rack at the counter's end; never in front of the counter or the rack." if r == "cashier" else ""))
    txt += EXTRA.get(u["id"], [])
    if any(c.startswith(("K0", "K1")) for c in cuts):   # K1-1 첫 판이 계산대 뒤 벽을 정육 냉장고로 바꿈
        txt.append("Behind the checkout counters the back wall keeps the layout of @Video1 (tall window panels and a door with a green exit sign), dressed as a bright glass storefront (12/14). No fridges, meat counters or shelves on that wall.")
    txt.append("Wherever @Video1 shows empty floor or an empty aisle, keep it empty: no person stands or walks in the aisle the camera moves through. Never bring a person closer to the camera than in @Video1. "
               "The camera moves exactly as slowly as in @Video1; at every moment the distance to the checkout is the same as in @Video1.")
    txt.append("Action, in time order: " + " ".join(l for l in lines if l))
    txt.append("Do not add people who are not in @Video1. No floating particles. No readable text except the clock and the 1+1 sign.")
    # 12/11 밤: 1+1 앞 여자 손님을 flash가 화면 앞에 크게 세움 → 사람이 있는 짧은 컷은 2.5로
    if u["id"] in {"MA-5r", "MA-6r"}: u["model"] = "sd25"
    if ov.get("extra"): txt[-2:-2] = ov["extra"]
    if u["id"] in OVR: u["model"] = "sd25"   # 12/13 밤: 새 방식(팔 없는 렌더 · 시작 그림)은 Seedance 2.5로
    # 12/14: 라면 시식대 가족은 바탕 렌더에서 시식 직원 · 시식대 뒤 손님 기둥을 숨김(render/fix1212/ramen_nostaff_1214) → 형체 문장 대신 글로만
    if any(c in NOSTAFF for c in u["cuts"]) and u["id"] != "M2-1+M2-1b+M2-1c":   # 이 단위는 OVR에서 따로 바꿈
        txt = [re.sub(r"The \w+ figure about \d+% from the left edge of the frame[^.]*, is the ramen sample staff \(ponytail, orange shirt, navy apron\); (@Image\d) shows only how this person looks\.[^\n]*?never walk toward the camera\.",
                      r"The ramen sample staff (ponytail, orange shirt, navy apron; \1 shows only how this person looks) is left out of @Video1 on purpose: whenever the ramen tasting stand is in view she is the one real woman standing directly behind the steel pot, stirring the noodles with the long ladle, pouring cups and smiling at passers-by; never a second staff member, never a mannequin or column at the stand.", t) for t in txt]
        txt = [re.sub(r"The \w+ figure about \d+% from the left edge of the frame[^.]*, is a shopper, a woman with long straight black hair[^\n]*?never walk toward the camera\.", "", t) for t in txt]
        # 잠깐만 보이는 사람 문장(“A … seen only briefly …”)도 같은 식으로
        txt = [re.sub(r"An? \w+ figure about \d+% from the left edge of the frame is seen only briefly, [^:]*: it is the ramen sample staff \(ponytail, orange shirt, navy apron\) \((@Image\d) shows only how this person looks\)\. Draw this person only there and only then[^.]*; do not show this person anywhere else\.",
                      r"When the ramen tasting stand passes by, the ramen sample staff (ponytail, orange shirt, navy apron; \1 shows only how this person looks) is the one real woman behind its steel pot; she is left out of @Video1 on purpose; never a mannequin or column at the stand.", t) for t in txt]
        txt = [re.sub(r"An? \w+ figure about \d+% from the left edge of the frame is seen only briefly, [^:]*: it is a shopper, a woman with long straight black hair[^\n]*?do not show this person anywhere else\.", "", t) for t in txt]
    # 12/14: 계산대 기둥까지 숨긴 렌더(HIDE_MORE)를 쓰는 전화 컷 → 친구 · 계산원은 글로만 (계산원 기둥이 계산대 앞에 남았음, K0e-1 n12)
    if u["id"] in CHECKOUT_TEXT:
        txt = [re.sub(r"(?:The|An?) \w+ figure about \d+%[^\n]*?is the friend \(young man, navy T-shirt, dark pants\);? \(?(@Image\d) shows only how this person looks\)?\.[^\n]*?(?:never walk toward the camera|do not show this person anywhere else)\.",
                      r"The friend (young man, navy T-shirt, dark pants; \1 shows only how this person looks) is left out of @Video1 on purpose: whenever the far checkout is in view he waits small and far away near the exit door beyond the checkout counters, shifting his weight and glancing at his phone.", t) for t in txt]
        txt = [re.sub(r"(?:The|An?) \w+ figure about \d+%[^\n]*?is the cashier \(bob hair, orange shirt, navy apron\);? \(?(@Image\d) shows only how this person looks\)?\.[^\n]*?(?:never walk toward the camera|do not show this person anywhere else)\.",
                      r"The cashier (bob hair, orange shirt, navy apron; \1 shows only how this person looks) is left out of @Video1 on purpose: whenever the far checkout is in view she stands small and far away BEHIND the first checkout counter, scanning items.", t) for t in txt]
        txt.insert(-1, "There are no mannequins, columns or cylinders anywhere at the checkout: only the real cashier, the friend and at most two other real customers.")
    # 12/14: 멀리 계산대가 보이는 전화 컷은 줄 선 손님 시트 · 문장을 빼고 한 줄로 (M2-2 · M3-2p+K0g-1에서 남색 옷 남자들이 줄로 생김)
    if u["id"] in QDROP:
        txt = [re.sub(r"(The|An?) \w+ figure about \d+%[^\n]*?a young man in a grey T-shirt and navy trousers[^\n]*?(never walk toward the camera|do not show this person anywhere else)\.", "", t) for t in txt]
        txt.insert(-1, "At the far checkout there are only the cashier, the friend and at most two other customers, each dressed differently (no navy T-shirts except the friend); never a row or line of similar people.")
    out[u["id"]] = {"start_image": ov.get("start"), "model": "seedance_2_5_flash" if u["model"] == "flash" else "seedance_2_5", "duration": u["gen_sec"],
                    "sheets": [SHEETS[s] for s in sheets], "missing_sheets": [s for s in sheets if not SHEETS[s]],
                    "prompt": rep("\n".join(txt), ov.get("replace", [])), "status": u["status"], "people": {r: pp[r] for r in people}}
os.makedirs(P("Art/Video/A_1211/units"), exist_ok=True)
json.dump(out, open(P("Art/Video/A_1211/units/requests.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
miss = [k for k, v in out.items() if "Action, in time order: \n" in v["prompt"] or v["prompt"].endswith("Action, in time order: ")]
print(len(out), "requests; empty action:", [k for k, v in out.items() if "in time order: \nOnly" in v["prompt"]])
print("need sheets:", sorted({s for v in out.values() for s in v["missing_sheets"]}))
