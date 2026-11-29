"""A 방식 이미지 생성 작업표: 회색 키프레임마다 첨부할 그림, 프롬프트, 저장 이름, 만드는 순서.

입력: Art/Renders/keyframes/{mart,camp}/{컷}_{start|end}.png (blender_cut_frames.render_cuts_async(..., grey=True)로 만듦)
출력: Art/Renders/keyframes/manifest.html (작업표, 체크 · 복사 버튼), Art/Renders/keyframes/manifest.json (영상 단계에서 씀)
사용: python Tools/build_keyframe_manifest.py

규칙
- 같은 화면(앞 컷의 끝 = 다음 컷의 시작, 허브 공유)은 이미지를 한 번만 만들고 같이 쓴다 (회색 렌더를 비교해 자동으로 묶음).
- 그림체는 11/27에 고정: 저폴리 3D, 물건마다 몇 개의 색 면, 외곽선 · 질감 없음 (시험 기록 `Art/Renders/keyframes/style_test_v4.md`).
  기준 이미지는 장면별 허브 두 장(HUB_LOCKED). 허브는 다시 만들지 않고, 나머지 모든 이미지에 3번 첨부로 붙인다.
- 조명 문장은 장면마다 다르다: 마트 = 불이 다 켜진 낮의 매장(바닥은 밝은 회색), 캠핑 = 밤(불빛 주변만), 차 안 · 주차장 = 낮 / 해 질 녘.
- 끝 프레임에는 같은 컷의 시작 결과도 붙인다.
- 손: 폰 · 물건을 든 프레임과 카트를 미는 프레임은 프롬프트에 손을 넣는다 (회색 후드 소매, 맨손).
- 카트: 바구니의 먼 쪽 테두리를 모델이 손잡이로 잘못 읽으므로(시험 v2~v6), 카트 구조를 글로 적고 허브를 따라가게 한다.
"""
import base64, html, io, json, os
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
KF = os.path.join(ROOT, "Art", "Renders", "keyframes")
FLOW = json.load(open(os.path.join(ROOT, "Assets", "_Project", "Data", "flow.json"), encoding="utf-8"))
CUTS = {}
for sc in ("mart", "camp"):
    for c in json.load(open(os.path.join(ROOT, "Art", "Blender", "layout", f"{sc}_cuts.json"), encoding="utf-8"))["cuts"]:
        c["_scene"] = sc
        CUTS[c["id"]] = c

# 고정한 허브(스타일 기준). 값 = 시험에서 고른 원본 파일.
HUB_LOCKED = {"mart": "Art/Renders/keyframes/mart/styled/M01_S1-1_end_v9.png",   # v8에서 정육 코너 조명만 낮춤 (Tools/dim_butcher_lamps.py)
              "camp": "Art/Renders/keyframes/camp/styled/C01_C0-2_end_v4.png"}   # v3(민수 자세 · 옆 사이트 가족) + 11/28 물체 점검 (석쇠 · 숯 · 삼겹살, 도끼, 배낭)
STYLE_TXT = ("Render it as a stylized low-poly 3D scene with the look of a cinematic indie adventure game: simple faceted geometry, "
             "each object shaded with only a few broad blocks of colour, semi-flat shading with soft gradients coming from the lights, "
             "no outlines, no line art, no surface textures, no reflections on the floor, no small printed details on packages or labels.")
LIGHTING = {
    "mart": ("It is mid-afternoon inside a large supermarket with every light switched on. The floor is a pale warm grey and must never be "
             "blue, navy or dark; shelves, counters and walls are off-white and light grey. Contrast comes from colour and from small crisp "
             "slate-blue shadows under shelves and objects, not from darkening the room. Wherever the ceiling is visible it is deep navy with "
             "bright white light strips, and wherever the butcher counter is visible its back wall is a calm muted orange, lit only softly by its three hanging lamps: the light cones are faint and the wall is never brighter or more saturated than the orange labels and cartons, so it does not pull the eye away from the rest of the store. "
             "Colours are rich but slightly muted: saturated orange on labels and cartons, clear red, deep red meat, against navy, slate blue "
             "and off-white."),
    "camp": ("It is night at a campsite: most of the frame stays in deep navy darkness, and warm amber light comes only from the light sources "
             "that are visible (campfire, hanging lantern, string lights, glowing tents), pooling softly on the ground around them, with a "
             "faint haze in the air. Muted, slightly desaturated palette: deep navy, dark slate, off-white, warm amber, and a dull red for meat."),
    "day": ("It is a clear morning in daylight: soft natural light, pale greys and off-white, a warm cream on sunlit walls, and slate-blue "
            "shadows with clear shapes. The inside of the car, where it is visible, is dark navy and charcoal. Muted, slightly desaturated colours."),
    "dusk": ("It is dusk, seen from inside a car: the car interior is deep navy and charcoal, almost a silhouette, and the sky outside fades "
             "from dusty rose down to orange at the horizon, with trees as flat dark silhouettes. Muted, slightly desaturated colours."),
}
LIGHT_BY_CUT = {"K3-2": "dusk"}   # 좌표 파일만으로는 알 수 없는 조명
TEXTS = {"mart": 'No readable text except the clock "15:02" and the "1+1" sign if they are visible',
         "day": "No readable text", "camp": "No readable text", "dusk": "No readable text"}
HAND = {
    "phone": "My right hand holds a smartphone at chest height, seen from my own eyes, thumb resting on the lower edge; the phone screen is a plain, evenly dark surface with nothing on it (ignore whatever is drawn on the screen in image 2; the content is added later)",
    "meat_a": "Both of my hands hold a pack of sliced pork belly at chest height", "meat_b": "Both of my hands hold a pack of pork neck at chest height",
    "ramen": "Both of my hands hold a five-pack of instant ramen at chest height", "toybox": "Both of my hands hold a toy block box at chest height",
    "catdoll": "Both of my hands hold a small plush cat doll at chest height, its face toward me",
    "can": "My right hand holds a drink can at chest height", "samplecup": "My right hand holds a small paper sample cup of ramen",
    "tongs": "My right hand holds metal grill tongs over the grill",
}
ONE_HAND = {"phone", "can", "samplecup", "tongs"}
SLEEVE = ("Simple low-poly hands with a flat skin tone and grey hoodie sleeves, no outlines, not cartoonish, no rings or watch, "
          "natural hand size from a first-person view.")
CART_SHAPE = ("The shopping cart is a wire basket seen from behind, the way the person pushing it sees it: the far rim of the basket is thin "
              "grey wire with a small red cap on each far corner and is not a handle; the handle is a separate thick red bar at the near end, "
              "closest to me. Basket wires are a medium grey.")
# 회색 렌더만 봐서는 무엇인지 알기 어려운 화면의 설명 (컷 ID, 또는 "컷 ID start|end"). 11/27 전체 점검에서 추가
HINT = {
    "O-3": "I am in the passenger seat of a parked car in the morning, looking down at the phone in my hand; the dark shapes around it are the dashboard, the seat and my lap.",
    "O-4": "Seen from the car seat, leaning toward the side window: a supermarket parking lot in daylight with a concrete wall, a white parking line on the asphalt, and one small dark-grey cat sitting on the ground.",
    "K3-2 start": "I am in the passenger seat of a car at dusk, looking down at my lap: a cream canvas shopping tote with two loop handles sits on my thighs, a bunch of lettuce and a white tray of pink meat stick out of it; my thighs and knees in jeans show below it, the dark dashboard is across the top and the car door is on the right.",
    "K3-2 end": "Looking out of the car side window: a sunset sky behind black pine tree silhouettes; the dark vertical bar is the window pillar. No side mirror is visible.",
    "K4-1": "Arriving at a campsite on foot at night: a rustic wooden entrance sign made of three horizontal planks under a small gabled roof on two round log posts, with simple raised cream pictograms of a tent, a pine tree, a campfire and an arrow (no letters), and a small lamp hanging at its right; behind it tents, string lights and a campfire.",
    "MA-3": "The sign on the pole is a sale sign with an orange starburst. The big block at the lower right is a pallet stack of white cartons with orange labels, seen from close up.",
    "M6-1 start": "The sign on the pole is a sale sign with an orange starburst. The big block at the lower right is a pallet stack of white cartons with orange labels, seen from close up.",
    "M6-1 end": "In the distance a shopper stands in front of a tall drink fridge full of dark cans; beside the fridge a small stand displays one orange cooler bag. The fridge has glass doors with dark frames and long handles, and is brightly lit inside, its deep shelves packed with drinks. On the left an escalator with glass side panels and black handrails rises to the upper floor. The pale blocks at the lower left are the white cartons of the pallet stack.",
    "M6-2": "A close view into a tall, brightly lit glass-door drink fridge: dark door frames with long silver handles, deep shelves packed four rows deep with drinks (navy cans, silver cans, red cans, white bottles), a white price strip with small orange tags along each shelf edge. In the middle section at eye level is one single row of orange cans with a cream cat face; all other cans are plain with no faces or pictures.",
    "M6-2 end": "The can is a 355 ml drink can: orange body with a navy band at the top and at the bottom, a cream cat face (pointed ears, two dark eyes, a small pink nose) printed in the middle and two small paw prints, a silver top with a pull tab.", "E3-1b": "The can is a 355 ml drink can: orange body with a navy band at the top and at the bottom, a cream cat face (pointed ears, two dark eyes, a small pink nose) printed in the middle and two small paw prints, a silver top with a pull tab.", "E5-2b": "The can is a 355 ml drink can: orange body with a navy band at the top and at the bottom, a cream cat face (pointed ears, two dark eyes, a small pink nose) printed in the middle and two small paw prints, a silver top with a pull tab.",
    "M5-1 end": "I stand in front of a toy display island: three rows of colourful toy boxes, each with a recessed clear window showing a toy inside (a white rabbit plush, a grey robot, a red toy car, a brick house with a tree); on top, a display of giant stacked toy bricks (red, blue, yellow, green, with round studs), a bin of plush animals and a grey plush cat with a red bow tie. Behind the island the store wall is a white pegboard toy wall with shelves of toy boxes, an orange band along the top and a string of small coloured triangle flags.",
    "M5-2": "A close view of toy boxes on a shelf: colourful boxes, each with a recessed clear window showing a 3D toy inside: a white rabbit plush, a grey robot, a red toy car, and a house built from bricks with a small tree.",
    "M5-2 end": "The box in my hands has a window showing a red toy car built from bricks, with round studs on top.",
    "M5-3": "On top of the toy display: a low bin with plush animals (a bear, a pink rabbit, a frog) and, in front of it, a grey plush cat with a red bow tie. The stacked blocks on the left are giant toy bricks with round studs. Behind is the white pegboard toy wall with coloured triangle flags.",
    "M2-1 end": "A ramen sampling booth: a staff member in an orange top, turned half away toward the back so only her back and side are visible (no face), stands behind a black pot of ramen on a burner, with small paper cups and stacked orange ramen packs on the table; another shopper stands nearby. At the near corner of the table stands a small easel sign with an orange top band and a simple picture of a steaming ramen bowl (no letters).",
    "M2-1b": "At the ramen sampling booth, close up: a black pot of ramen on a burner, the staff member in an orange top, turned half away toward the back so only her back and side are visible (no face), behind it, small paper cups and stacked orange ramen packs. At the near corner of the table stands a small easel sign with an orange top band and a simple picture of a steaming ramen bowl (no letters).",
    "M2-1c": "At the ramen sampling booth, close up: a black pot of ramen on a burner, the staff member in an orange top, turned half away toward the back so only her back and side are visible (no face), behind it, small paper cups and stacked orange ramen packs. At the near corner of the table stands a small easel sign with an orange top band and a simple picture of a steaming ramen bowl (no letters).",
    "M2-2 start": "At the ramen sampling booth, close up: a black pot of ramen on a burner, the staff member in an orange top, turned half away toward the back so only her back and side are visible (no face), behind it, small paper cups and stacked orange ramen packs. At the near corner of the table stands a small easel sign with an orange top band and a simple picture of a steaming ramen bowl (no letters).",
    "MA-8 end": "Passing the camping goods end display: shelves with camping lanterns (dark base, glowing warm glass globe, wire handle), puffy pink marshmallow bags, dark bottles and white boxes; the ramen sampling booth is in the background on the right.",
    "M2-2 end": "Looking straight down into my wire shopping cart: an orange five-pack of instant ramen has just been put in next to a green pack of lettuce.",
    "M1-2": "An extreme close view down into the butcher showcase: rows of sliced pork in white trays under clear film, each with a small plain white label with an orange price patch (no readable text, no stripes or bars on the film).",
    "M1-1 end": "The pack in my left hand is samgyeopsal: five long overlapping slices with alternating stripes of pink meat and white fat. The pack in my right hand is pork neck: three thick pink chunks with a white fat edge and thin wavy marbling. Both lie in white trays under clear film with a small plain white label; no stripes or bars on the film.",
    "M1-3": "Looking down into my wire shopping cart from the handle side: the thick red bar across the frame is the cart handle, and inside are two packs of meat and a green pack of lettuce.",
    "K1-1": "The aisle leads to the checkout area near the entrance: several checkout lanes side by side, each a long counter with a black conveyor belt, a register and a tall pole with a lit sign box on top; tall bright entrance windows fill the back wall.",
    "K1-1 end": "I have pushed my cart into a checkout lane: the counter with its black conveyor belt runs along my left, a small rack of gum and candy stands at its near end, a tall pole with a lit sign box rises beside it, the cashier stands behind the register further along, and the next lanes are visible on the right; tall bright entrance windows fill the back wall.",
    "K2-1": "Looking down at my wire shopping cart standing at the checkout: the red bar is its handle, and it holds only a few groceries.",
    "K2a-1": "Looking straight down into my wire shopping cart: the thick red bar across the frame is the cart handle; the groceries lie on the wire floor of the basket.",
    "K2b-1": "Looking straight down into my wire shopping cart: the thick red bar across the frame is the cart handle; the groceries lie on the wire floor of the basket.",
    "K2g-1": "Looking straight down into my wire shopping cart: the thick red bar across the frame is the cart handle; the groceries lie on the wire floor of the basket.",
    "K2d-1": "Looking straight down into my wire shopping cart: the thick red bar across the frame is the cart handle; the groceries lie on the wire floor of the basket.",
    "K3-1 start": "At the checkout: my cart is beside the checkout counter, whose edge and conveyor run along the left side of the frame.",
    "K3-1 end": "The checkout counter seen from the customer side: a black conveyor belt with silver side rails, a register and card terminal, a cashier standing behind it, a small rack of gum and candy in the lower left, tall bright entrance windows in the background.",
    "C4-1 end": "Looking straight up at the night sky full of small stars; the pale curving band is campfire smoke rising into the sky.",
    "C4-2": "Looking straight up at the night sky full of small stars; the pale curving band is campfire smoke rising into the sky.",
    "C1c-1 end": "Looking past our site toward the neighbouring campsites: other campers' glowing tents, chairs and lanterns. Our friend in the blue shirt stands with his back to me by the log pile; beyond him, at the neighbouring sites, a woman in a green top and a small girl, and further away a mother, a father and a small boy, all small and seen from behind.",
    "C1c-2": "The neighbouring campsite seen from close by: a family of three standing around their table and lantern in front of two glowing tents - a mother in a mauve top, a father in a brown top and a small boy between them - all seen from behind or the side with no faces visible. Our friend in the blue shirt stands at the left edge with his back to me, and a small girl stands near their table on the left.",
    "C6a-1 end": "From my seat I glance over at my two friends at the small prep table in front of the glowing tent, seen from behind: the man on the left (blue-grey shirt) leans forward with his head bowed over an open olive-green box on top of the table, both hands inside it, rummaging as if searching for something; the woman on the right (green top) stands upright.",
    "C6b-1": "I have walked over to my two friends at a small prep table in front of a glowing tent, seen from behind: the man on the left (blue-grey shirt) leans forward with his head bowed over an open olive-green box on top of the table, both hands inside it, rummaging as if searching for something; the woman on the right (green top) stands upright. On the table are also a paper towel roll and a small dark cylindrical bluetooth speaker lying on its side with a strap loop. Sneakers are lined up on the mat at the tent door.",
    "C6c-1": "I have walked over to my two friends at a small prep table in front of a glowing tent, seen from behind: the man on the left (blue-grey shirt) leans forward with his head bowed over an open olive-green box on top of the table, both hands inside it, rummaging as if searching for something; the woman on the right (green top) stands upright. On the table are also a paper towel roll and a small dark cylindrical bluetooth speaker lying on its side with a strap loop. Sneakers are lined up on the mat at the tent door.",
    "T-1 end": "The meat on the grill is burnt black.", "T-2": "An extreme close view of the grill: long strips of pork belly burnt dark brown and black lie across the thin grate bars, glowing charcoal visible between the bars; my right hand holds tongs from the right.",
    "C0-1 end": "The grill is a round charcoal grill with a ring rim and a grate of thin bars; glowing charcoal is visible between the bars, and long strips of pork belly with pink meat and white fat stripes lie across the grate. My right hand comes in from the right edge holding long metal tongs whose tips touch the meat.",
    "C1-1": "Beside the fire bowl, a hatchet with a broad dark steel blade is stuck into the top of a chopping stump, its wooden handle angled up.",
    "E3-1": "The ramen pack has a picture of a black bowl of red soup with noodles lifted by chopsticks, three wisps of steam and a small red chili; no letters.",
    "T-3 start": "The meat on the grill is burnt black.",
    "T-3 end": ("One friend has walked over from the prep table and now stands right in front of my table at the right edge of the frame, facing me: "
                "a woman in an olive-green short-sleeved top and dark trousers, seen only from the base of the neck down to the hips. Her head is above the top edge "
                "of the frame and is not drawn at all: no chin, no face, no hair. Her arms hang relaxed at her sides. Behind her on the left the other friend, "
                "in a blue-grey shirt and dark trousers, bends over the green box on the prep table with his back to me, next to a white paper towel roll, "
                "in front of the glowing tent under the tarp with its string of warm lights. There is exactly one person at the prep table. The standing woman is another person, not my own body; she is the only figure in this frame that faces me, which is correct because her head is out of frame."),
    "E1-2": "A close view of the camp table after the meal: a big grey bowl with a few leftover lettuce leaves, a small bowl of red ssamjang, plates with a few leftover meat bits and chopsticks, cups, a paper towel roll; the small white balls are crumpled paper napkins.",
    "E4-1": "A close view of the camp table after the meal: bowls, plates with a few leftover meat bits and chopsticks, a cup in front, and a paper towel roll; the small white balls are crumpled paper napkins.",
    "E1-1": "The camp table after the meal: a big grey bowl with leftover lettuce leaves, a small bowl of red ssamjang, plates with leftover meat bits and chopsticks, cups, a paper towel roll and the white plastic bag; the small white balls are crumpled paper napkins.",
    "E1-1d": "The camp table after the meal: a big grey bowl with leftover lettuce leaves, a small bowl of red ssamjang, plates with leftover meat bits and chopsticks, cups, a paper towel roll and the white plastic bag; the small white balls are crumpled paper napkins.",
    "E6-1 start": "The camp table after the meal: a big grey bowl with leftover lettuce leaves, a small bowl of red ssamjang, plates with leftover meat bits and chopsticks, cups, a paper towel roll and the white plastic bag; the small white balls are crumpled paper napkins.",
    "E6-1d start": "The camp table after the meal: a big grey bowl with leftover lettuce leaves, a small bowl of red ssamjang, plates with leftover meat bits and chopsticks, cups, a paper towel roll and the white plastic bag; the small white balls are crumpled paper napkins.",
    "E4-2": "The front of the camp table after the meal: a big grey bowl with leftover lettuce leaves, a small bowl of red ssamjang, plates with leftover meat bits and chopsticks, cups, my dark phone lying face down; the small white balls are crumpled paper napkins.",
    "E5-2c": "A silver camping pot with two folding wire handles, filled with water, now sits on the left half of the grill grate; three strips of pork belly have been pushed aside to the right and front of the grate; the pale band rising between them is grill smoke.",
    "E6-1 end": "On the ground beside the camp table: a white cooler box with a dark handle and an olive-green backpack.",
    "E6-1d end": "On the ground beside the camp table: a white cooler box with a dark handle and an olive-green backpack.",
    "E6-3": "The ground at my feet: a spilled reddish-brown sauce stain on the dirt and a crumpled white tissue next to it.",
}

# 11/29: 고기 상표가 그림마다 달랐음 (왼쪽 위에 떠 있는 카드 / 주황 칸 없음 / 상표 없음). Blender 모델을 고치고 문장도 하나로 통일.
MEAT_LABEL = ("Every meat tray has exactly one label: a small plain off-white rectangle stuck flat on the clear film directly on top of the meat, "
              "at the corner of the tray nearest to me on the right, with one small solid orange rectangle inside its lower right. "
              "The label lies flat on the meat like a sticker: it never hovers, never stands up, casts no drop shadow and never hangs over the edge of the tray. "
              "No other stickers, stripes or bars on the film.")
HINT["M1-2"] = "An extreme close view down into the butcher showcase: rows of sliced pork in white trays under clear film. " + MEAT_LABEL
HINT["M1-1 end"] = ("The pack in my left hand is samgyeopsal: five long overlapping slices with alternating stripes of pink meat and white fat. "
                    "The pack in my right hand is pork neck: three thick pink chunks with a white fat edge and thin wavy marbling. "
                    "Both lie in white trays under clear film; the trays in the showcase behind are the same two kinds. " + MEAT_LABEL)
for _k, _v in (("MA-1 end", "The butcher showcase holds rows of meat trays: striped samgyeopsal slices on the left half, pork neck chunks on the right half."),
               ("M2-1 start", "The butcher showcase holds rows of meat trays: striped samgyeopsal slices on the left half, pork neck chunks on the right half."),
               ("M1-1m end", "The showcase behind the phone holds rows of meat trays: striped samgyeopsal slices with pink meat and white fat on the left half, "
                             "pork neck chunks on the right half; they are not plain red blocks.")):
    HINT[_k] = (HINT.get(_k, "") + " " + _v + " " + MEAT_LABEL).strip()
for _k in ("M1-3", "K2-1", "K2a-1", "K2b-1", "K2d-1"):
    HINT[_k] += " Each meat pack in the cart has one small off-white label with a small orange rectangle, flat on the film on top of the meat at one corner."

# 1차 묶음: 종류가 다른 프레임만 먼저 뽑아 그림체가 유지되는지 본다
FIRST_BATCH = [("S0-1", "end"), ("M1-1", "end"), ("M5-1", "end"), ("M5-2", "end"), ("M6-2", "end"), ("K2-1", "end"),
               ("O-3", "start"), ("O-4", "end"), ("K3-2", "end"), ("C0-1", "end"), ("C1-1", "end"), ("T-2", "end")]


def used_order():
    """흐름 순서대로 컷 목록 (영상 제작 순서와 같음)."""
    seq = []
    add = lambda ids: [seq.append(i) for i in ids if i not in seq]
    add(FLOW["sequences"]["opening"])
    for sc in ("mart", "camp"):
        S = FLOW[sc]
        add([S["hub"]])
        for x in S["initial"]:
            add(x["approach"]); add([x["return"]] if x.get("return") else [])
        for t in S["tails"].values():
            add(t["clips"])
        if sc == "mart":
            add(FLOW["sequences"]["to_checkout"])
            for r in S["results"].values():
                add(r["cart"])
            add(FLOW["sequences"]["to_camp"])
        else:
            add(FLOW["sequences"]["burnt"])
    for e in FLOW["endings"].values():
        for k in ("clips", "맥주", "drink"):
            add(e.get(k, []))
    return [c for c in seq if c in CUTS]


def light(cut):
    if cut["id"] in LIGHT_BY_CUT:
        return LIGHT_BY_CUT[cut["id"]]
    return "day" if any(str(s).startswith("CARDAY") for s in cut.get("show", [])) else cut["_scene"]


def hands(frame):
    """손과 카트 문장. cart: "front" = 밀고 있음, "front_start" · 좌표 = 세워 둠, "none" = 없음."""
    props = [it["prop"] for it in (frame.get("chest") or {}).get("items", [])] + [it.get("prop") for it in frame.get("held", [])]
    keys, lines = [], []
    for p in props:
        key = "phone" if str(p).startswith("phone_") else p
        if key in HAND and key not in keys:
            keys.append(key); lines.append(HAND[key])
    if keys == ["meat_a", "meat_b"]:
        lines = ["My left hand holds a pack of sliced pork belly and my right hand holds a pack of pork neck, side by side at chest height"]
    cart = frame.get("cart", "none")
    pushing = cart == "front"
    if pushing and not lines:
        lines.append("Both of my hands are closed fists wrapped over the red handle bar of the shopping cart from above, knuckles up. If image 1 "
                     "shows the handle bar, my hands are on that bar; otherwise the bar and my hands lie along the very bottom edge of the frame")
    elif pushing and all(k in ONE_HAND for k in keys):
        lines.append("My left hand stays on the red handle bar of the shopping cart at the bottom edge of the frame")
    out = (" ".join(l + "." for l in lines) + " " + SLEEVE) if lines else "No hands or body parts are visible."
    if pushing:
        out += " " + CART_SHAPE
    elif cart != "none":
        out += " If a shopping cart is visible in image 1, it stands unattended exactly there and no hands touch it. " + CART_SHAPE
    return out


def hint(cut, which):
    h = HINT.get(f"{cut['id']} {which}") or HINT.get(cut["id"])
    extra = HINT.get(f"{cut['id']} {which}") and HINT.get(cut["id"])   # 컷 공통 설명 + 그 프레임만의 설명이 둘 다 있으면 이어 붙임
    if extra and extra != h:
        h = extra + " " + h
    return f"What the scene shows: {h} " if h else ""


def prompt(cut, which, refs):
    L = light(cut)
    p = ("Image 1 is a grey 3D render of my scene from a first-person camera. Keep its exact camera angle, composition, and the position, "
         f"size and shape of every object. Do not add or remove any object. {hint(cut, which)}{STYLE_TXT} {LIGHTING[L]} "
         "People are simplified low-poly figures seen from the back or side, with no facial features. "
         f"{hands(cut[which])} {TEXTS[L]}."
         " Image 2 is a rough colour sketch of the same frame: use it only to know which objects are dark, light, orange or red, and where "
         "stains, labels and screens are; ignore its drawing style.")
    if L == "camp":
        p += " If a tall curving ribbon rises above the grill, it is campfire smoke: draw it as soft translucent smoke."
    n = 3
    for a in refs:
        if a["kind"] == "hub":
            p += (f" Image {n} is a finished frame of the same place in the final look: match its rendering style, colours, lighting and the "
                  "look of every object that appears in both" + (" (including the shopping cart and my hands)" if L == "mart" else "")
                  + ", but keep the composition of image 1.")
        elif a["kind"] == "style":
            p += (f" Image {n} is a finished frame from another scene of the same film: match only its rendering style (low-poly shapes, "
                  "broad colour blocks, the way hands are drawn), not its lighting, colours or objects.")
        else:
            p += f" Image {n} is the first frame of this same shot: match it exactly except for the camera change."
        n += 1
    return p + " Widescreen 16:9, like a film still."


def frame_key(cid, which):
    """같은 화면인지는 좌표 파일로 정한다: 카메라 · 렌즈 · 카트 · 손에 든 것 · 숨김 · 상태가 모두 같으면 같은 이미지.
    폰은 화면 내용(Unity가 그림)만 다르므로 종류를 무시한다. 렌더 잡음으로 픽셀이 조금 달라도 영향 없음."""
    c = CUTS[cid]; fr = dict(c[which])
    rnd = lambda v: [round(x, 3) for x in v] if isinstance(v, list) else v
    ch = fr.get("chest")
    if ch:
        ch = dict(ch); ch["items"] = [dict(it, prop="phone" if str(it["prop"]).startswith("phone_") else it["prop"]) for it in ch["items"]]
    key = {"scene": c["_scene"], "lens": c.get("lens"), "pos": rnd(fr.get("pos")), "target": rnd(fr.get("target")), "cart": fr.get("cart"),
           "chest": ch, "held": fr.get("held"), "hide": sorted(fr.get("hide", [])), "state": c.get("state", "pre"), "show": sorted(c.get("show", []))}
    return json.dumps(key, sort_keys=True, ensure_ascii=False)


def thumb(path, w=280):
    im = Image.open(path).convert("RGB"); im.thumbnail((w, w))
    b = io.BytesIO(); im.save(b, "JPEG", quality=72)
    return "data:image/jpeg;base64," + base64.b64encode(b.getvalue()).decode()


def build():
    order = used_order()
    frames, missing = [], []
    by_scene = {}
    for cid in order:
        cut = CUTS[cid]; sc = cut["_scene"]
        whiches = ["end"] if cut.get("kind") == "insert" else ["start", "end"]
        for w in whiches:
            g = os.path.join(KF, sc, f"{cid}_{w}.png")
            if not os.path.exists(g):
                missing.append(f"{cid}_{w}"); continue
            s = frame_key(cid, w)
            hit = next((f for f in by_scene.get(sc, []) if f["_sig"] == s), None)
            if hit:
                hit["uses"].append(f"{cid} {w}"); continue
            f = {"scene": sc, "cut": cid, "which": w, "grey": os.path.relpath(g, ROOT).replace("\\", "/"), "_sig": s,
                 "uses": [f"{cid} {w}"], "light": light(cut), "kind": cut.get("kind", "video"), "title": cut.get("title") or cut.get("note", "")}
            by_scene.setdefault(sc, []).append(f); frames.append(f)
    hub = {"mart": FLOW["mart"]["hub"], "camp": FLOW["camp"]["hub"]}
    mart_hub_save = None
    out = []
    for sc in ("mart", "camp"):
        fs = by_scene.get(sc, [])
        hubf = next((f for f in fs if f"{hub[sc]} end" in f["uses"]), None)
        if hubf:   # 허브를 맨 앞으로
            fs.remove(hubf); fs.insert(0, hubf)
        for i, f in enumerate(fs, 1):
            f["no"] = f"{'M' if sc == 'mart' else 'C'}{i:02d}"
            f["save"] = f"Art/Renders/keyframes/{sc}/styled/{f['no']}_{f['cut']}_{f['which']}.png"
        for f in fs:
            cut = CUTS[f["cut"]]
            guide = f"Art/Renders/conti/{f['cut']}_{f['which']}.png"   # 같은 프레임의 색 콘티 (색으로만 있는 정보: 얼룩, 고기 색, 라벨)
            if f is hubf and sc == "mart":
                mart_hub_save = f["save"]
            if f is hubf:   # 허브는 이미 골라 고정함. 다시 만들지 않는다
                f["locked"] = HUB_LOCKED[sc]
                f["attach"] = [f["grey"], guide]
                f["prompt"] = "(고정한 허브. 다시 만들지 않음. 만든 과정은 Art/Renders/keyframes/style_test_v4.md)"
                out.append(f); continue
            refs = []
            if hubf and f["light"] == light(CUTS[hubf["cut"]]):
                refs.append({"kind": "hub", "file": hubf["save"]})
            else:   # 조명이 다른 프레임(차 안 · 주차장)은 그림체만 따라감
                refs.append({"kind": "style", "file": mart_hub_save})
            if f["which"] == "end":
                st = next((g for g in fs if f"{f['cut']} start" in g["uses"]), None)
                if st and st is not f and st is not hubf:
                    refs.append({"kind": "start", "file": st["save"]})
            f["attach"] = [f["grey"], guide] + [a["file"] for a in refs]
            f["prompt"] = prompt(cut, f["which"], refs)
            out.append(f)
    want = set()
    for cid, w in FIRST_BATCH:   # 끝 프레임이면 그 컷의 시작도 같이 (끝 프레임 첨부에 필요)
        want.add(f"{cid} {w}")
        if w == "end":
            want.add(f"{cid} start")
    for f in out:
        f["batch1"] = (not f.get("locked")) and any(u in want for u in f["uses"])
    return out, missing


def write(frames, missing):
    os.makedirs(KF, exist_ok=True)
    js = [{k: v for k, v in f.items() if not k.startswith("_")} for f in frames]
    json.dump({"frames": js, "missing": missing}, open(os.path.join(KF, "manifest.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    E = html.escape
    n = {sc: sum(1 for f in frames if f["scene"] == sc) for sc in ("mart", "camp")}
    css = """*{box-sizing:border-box}body{margin:0;font:14px/1.5 'Pretendard','Malgun Gothic',sans-serif;background:#F4F2EE;color:#1E2129}
    header{background:#0B0D14;color:#F4F2EE;padding:24px 18px}header h1{margin:0 0 6px;font-size:22px}header p{margin:2px 0;opacity:.8}
    main{max-width:1180px;margin:0 auto;padding:16px}.box{background:#fff;border-radius:10px;padding:14px 18px;margin:12px 0}
    .card{background:#fff;border-radius:10px;margin:10px 0;display:grid;grid-template-columns:280px 1fr;overflow:hidden}
    .card.done{opacity:.45}.pic{background:#0B0D14;padding:8px;color:#cfd2d8;font-size:12px}.pic img{width:100%;border-radius:5px;display:block}
    .body{padding:10px 14px}.no{font-size:18px;font-weight:800;margin-right:8px}.chip{display:inline-block;border-radius:999px;padding:0 9px;font-size:12px;background:#E7EAF2;margin:0 4px 2px 0}
    .hub{background:#FBE1D8;color:#9A3412}.b1{background:#DCEBDD;color:#1F5A2A}ol{margin:4px 0 6px 18px;padding:0}code{background:#F1EFEA;padding:1px 5px;border-radius:4px;font-size:12px}
    textarea{width:100%;height:92px;font:12px/1.45 Consolas,monospace;border:1px solid #DDD9D2;border-radius:6px;padding:6px}
    button{border:0;background:#0B0D14;color:#fff;border-radius:6px;padding:4px 10px;cursor:pointer;margin-right:6px}label{cursor:pointer}
    h2{margin:26px 0 6px}@media(max-width:760px){.card{grid-template-columns:1fr}}"""
    h = [f"<!doctype html><html lang=ko><meta charset=utf-8><meta name=viewport content='width=device-width,initial-scale=1'><title>키프레임 이미지 작업표</title><style>{css}</style>",
         "<header><h1>키프레임 이미지 작업표 (A 방식 1단계)</h1>",
         f"<p>회색 렌더 → 이미지 모델로 비주얼 입히기. 같은 화면은 한 번만 만들고 같이 씀. 전체: 마트 {n['mart']}장 · 캠핑 {n['camp']}장 = {len(frames)}장, 그중 허브 2장은 완료. 남은 {len(frames) - 2}장 (Higgsfield로 뽑으면 약 {(len(frames) - 2) * 2}크레딧)</p></header><main>",
         "<div class=box><b>모든 이미지 공통</b><ol>"
         "<li>모델: GPT Image 2.6 · 품질 high · 16:9. <b>가로 1920 이상</b>으로 받을 것 (시험 때 쓴 내장 도구는 1672×941로 나왔음)</li>"
         "<li>첨부는 <b>적힌 순서대로</b>: 1 = 회색 렌더, 2 = 같은 프레임의 색 콘티, 3 = 스타일 기준(그 장면의 허브), 4 = 같은 컷의 시작 이미지(끝 프레임일 때만)</li>"
         "<li><span class='chip hub'>허브</span> 두 장은 11/27에 골라 <b>고정</b>했음. 다시 만들지 않음</li>"
         f"<li><span class='chip b1'>1차</span> 표시가 붙은 {sum(1 for f in frames if f.get('batch1'))}장을 먼저 뽑아 그림체가 유지되는지 확인한 뒤 나머지를 진행</li>"
         "<li>결과는 적힌 이름으로 저장 → 체크. 체크는 이 브라우저에 기억됨</li>"
         "<li>받으면 확인: 카메라 · 물건 위치가 회색 렌더와 같은가, 허브와 색이 같은가, 손가락 수, 얼굴 · 글자가 생기지 않았나. 다르면 그 장만 다시 (최대 2번)</li></ol></div>"]
    if missing:
        h.append(f"<div class=box style='color:#9A3412'>회색 렌더가 아직 없는 프레임 {len(missing)}개: {E(', '.join(missing[:30]))}</div>")
    cur = None
    for f in frames:
        if f["scene"] != cur:
            cur = f["scene"]; h.append(f"<h2>{'마트' if cur == 'mart' else '캠핑장 (시작 장면의 차 안 · 주차장 포함)'}</h2>")
            os.makedirs(os.path.join(KF, cur, "styled"), exist_ok=True)
        hubchip = ("<span class='chip hub'>허브 · 고정됨</span>" if f.get("locked") else "") + ("<span class='chip b1'>1차</span>" if f.get("batch1") else "")
        uses = " ".join(f"<span class=chip>{E(u)}</span>" for u in f["uses"])
        att = "".join(f"<li><code>{E(a)}</code></li>" for a in f["attach"])
        h.append(f"<div class=card id={f['no']}><div class=pic><img src='{thumb(os.path.join(ROOT, f['grey']))}'>{E(f['title'][:60])}</div><div class=body>"
                 f"<div><span class=no>{f['no']}</span>{hubchip}<label><input type=checkbox data-k={f['no']}> 다 만듦</label></div>"
                 f"<div>쓰는 곳: {uses}</div><div>{'회색 렌더 · 색 콘티' if f.get('locked') else '첨부'}</div><ol>{att}</ol>"
                 f"<div>저장: <code>{E(f['save'])}</code></div>"
                 f"<textarea readonly>{E(f['prompt'])}</textarea><button onclick='navigator.clipboard.writeText(this.previousElementSibling.value)'>프롬프트 복사</button></div></div>")
    h.append("""<script>document.querySelectorAll('input[data-k]').forEach(c=>{const k='kf2_'+c.dataset.k;try{c.checked=localStorage.getItem(k)==='1'}catch(e){}
    const card=c.closest('.card');card.classList.toggle('done',c.checked);c.onchange=()=>{try{localStorage.setItem(k,c.checked?'1':'0')}catch(e){}card.classList.toggle('done',c.checked)}})</script></main></html>""")
    open(os.path.join(KF, "manifest.html"), "w", encoding="utf-8").write("".join(h))
    return n


if __name__ == "__main__":
    fr, miss = build()
    print(write(fr, miss), "frames", len(fr), "missing", len(miss))
