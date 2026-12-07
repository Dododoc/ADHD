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
HUB_LOCKED = {"mart": "Art/Renders/keyframes/mart/styled/M01_S1-1_end.png",   # 12/7: 캠핑장 색감으로 다시 뽑은 허브 (예전: _v9)
                # v8에서 정육 코너 조명만 낮춤 (Tools/dim_butcher_lamps.py)
              "camp": "Art/Renders/keyframes/camp/styled/C01_C0-2_end_v4.png"}   # v3(민수 자세 · 옆 사이트 가족) + 11/28 물체 점검 (석쇠 · 숯 · 삼겹살, 도끼, 배낭)
STYLE_TXT = ("Render it as a stylized low-poly 3D scene with the look of a cinematic indie adventure game: simple faceted geometry, "
             "each object shaded with only a few broad blocks of colour, semi-flat shading with soft gradients coming from the lights, "
             "no outlines, no line art, no surface textures, no reflections on the floor, no small printed details on packages or labels.")
LIGHTING = {
    # 12/7: 캠핑장 색감에 맞춘 새 마트 (기준 그림 = 새 M01). 예전 문장(밝은 낮의 매장, 옅은 회색 바닥, 쨍한 주황)은 git 기록에 있음
    "mart": ("The supermarket is lit low and warm, as in the finished frame attached below: a calm, dim interior, not a bright daytime store. "
             "The ceiling and upper walls are deep navy with thin warm amber light strips. The floor is a dark warm grey-brown and must never be "
             "pale, white or blue. Shelves, counters and cartons are warm beige and cream, never pure white. Light falls softly from above and "
             "pools gently on the floor; shadows are soft and deep, and nothing in the picture is brighter than the lamps and the light strips. "
             "Wherever the butcher counter is visible its back wall is a muted terracotta orange under its three small hanging lamps. "
             "Colours are muted and slightly desaturated: terracotta and burnt orange instead of bright orange, brick red, deep red meat, "
             "dusty pink, mustard, sage green and teal, against navy, slate and cream. "
             "Wherever aisle shelves are visible they are stocked with many small grocery products standing in neat rows, exactly where image 1 "
             "shows them: sauce bottles, drink bottles, jars, cans, tins, cartons, cup noodles, boxes, bags, pouches and detergent jugs. "
             "Keep the simple shape each product has in image 1 and the colour it has in image 2; a product has at most one plain label block "
             "in a second colour, with no letters, logos or pictures. The small tags on the front lip of each shelf are blank pale rectangles."),
    "camp": ("It is night at a campsite: most of the frame stays in deep navy darkness, and warm amber light comes only from the light sources "
             "that are visible (campfire, hanging lantern, string lights, glowing tents), pooling softly on the ground around them, with a "
             "faint haze in the air. Muted, slightly desaturated palette: deep navy, dark slate, off-white, warm amber, and a dull red for meat."),
    "day": ("It is a clear morning in daylight: soft natural light, pale greys and off-white, a warm cream on sunlit walls, and slate-blue "
            "shadows with clear shapes. The inside of the car, where it is visible, is dark navy and charcoal. Muted, slightly desaturated colours."),
    "dusk": ("It is dusk, seen from inside a car: the car interior is deep navy and charcoal, almost a silhouette, and the sky outside fades "
             "from dusty rose down to orange at the horizon, with trees as flat dark silhouettes. Muted, slightly desaturated colours."),
}
LIGHT_BY_CUT = {"K3-2": "dusk", "K3-1b": "pm", "O-2": "day", "O-4": "day"}   # 좌표 파일만으로는 알 수 없는 조명
LIGHTING["pm"] = LIGHTING["day"].replace("It is a clear morning in daylight: soft natural light,", "It is late afternoon, about an hour before sunset: low warm sunlight from the side, long soft shadows,")
TEXTS = {"mart": 'No readable text except the clock "15:02" and the "1+1" sign if they are visible',
         "day": "No readable text", "camp": "No readable text", "dusk": "No readable text", "pm": "No readable text"}
HAND = {
    "phone": "My right hand holds a smartphone at chest height, seen from my own eyes, thumb resting on the lower edge; the phone screen is a plain, evenly dark surface with nothing on it (ignore whatever is drawn on the screen in image 2; the content is added later)",
    "meat_a": "Both of my hands hold a pack of sliced pork belly at chest height", "meat_b": "Both of my hands hold a pack of pork neck at chest height",
    "ramen": "Both of my hands hold a five-pack of instant ramen at chest height, gripping its left and right ends. The pack is exactly as small as the object in image 1, about as wide as two of my hands side by side: keep its outline from image 1 and do not enlarge it or let it fill the frame. The five-pack is a wide, landscape-format pillow bag of glossy orange plastic film, plump with the five noodle packets inside, its left and right ends pressed flat into a narrow crimped heat-seal fin; it has no handle, no strap and no hard edges (it is a soft sealed bag, not a box, case or cooler); a red band runs along the top of its front, and the front shows a simple picture of a dark bowl of red soup with yellow noodles lifted by chopsticks, three steam lines and a small red chili; no letters", "toybox": "Both of my hands hold a toy block box at chest height",
    "catdoll": "Both of my hands hold a small plush cat doll at chest height, its face toward me",
    "can": "My right hand holds a drink can at chest height", "samplecup": "My right hand holds a small paper sample cup of ramen",
    "tongs": "My right hand holds metal grill tongs over the grill",
}
# 12/5: 집게는 그릴에 올려 두지 않고 오른손에 계속 들고 있다 (좌표 파일 held의 rest). 폰은 그래서 왼손으로 든다
HAND_REST = ("My right hand comes in from the bottom right corner of the frame, partly cut off by the frame edge, holding the barbecue tongs by their black grip. "
             "The tongs are in my hand in the air, low beside the grill, their tips pointing toward the grill: they do not lie on the grill, on the table or on the ground, "
             "and they are exactly as long and exactly where image 1 shows them")
HAND_PHONE_LEFT = ("My LEFT hand holds a smartphone at chest height, seen from my own eyes; the hand comes in from the bottom left of the frame with the thumb on the right "
                   "side of the phone; the phone screen is a plain, evenly dark surface with nothing on it (ignore whatever is drawn on the screen in image 2; the content is added later)")
ONE_HAND = {"phone", "can", "samplecup", "tongs"}
SLEEVE = ("Simple low-poly hands with a flat skin tone and grey hoodie sleeves, no outlines, not cartoonish, no rings or watch, "
          "natural hand size from a first-person view.")
CART_SHAPE = ("The shopping cart is a wire basket seen from behind, the way the person pushing it sees it: the far rim of the basket is thin grey wire "
              "with a small red cap on each far corner and is not a handle. The handle is built like the handle of a real supermarket cart: a thick red bar "
              "at the near end, closest to me, a little wider than the basket, lying a little higher than the near rim of the basket and a hand's length "
              "nearer to me, parallel to that rim. From each end of the red bar a sturdy grey metal tube runs forward and slightly inward and down to the "
              "near top corner of the basket and is fixed there, so the bar and the two slanted tubes form one wide U-shaped frame that carries the bar: "
              "between the bar and the near rim there is an open gap, and the two grey tubes are clearly seen joining them. The bar never lies on the basket "
              "and never floats without its two tubes; no knob and no ball on its ends. Draw the bar and the tubes where image 1 shows them. "
              "Basket wires are a medium grey. No logo or sticker on the cart.")
CART_GOODS = ("One thing is in the cart from the start: a bag of lettuce, a plump rounded bundle of ruffled green lettuce leaves in a thin clear plastic bag "
              "(it is leafy and soft: not a box, not a pad, not a lid, not a phone holder), It always looks the same: one round head of lettuce about the size of a football inside a clear bag that is gathered into one small knot on top, lying on the wire floor in the far half of the basket, exactly where image 1 shows the rounded lump inside the cart, and the same size as that lump (about one third as wide as the basket). Do not move it toward the handle. Draw it the same way every time. The cart has no child seat, no tray and no other fittings.")
# 회색 렌더만 봐서는 무엇인지 알기 어려운 화면의 설명 (컷 ID, 또는 "컷 ID start|end"). 11/27 전체 점검에서 추가
HINT = {
    "O-3": "I am in the passenger seat of a parked car in the morning, looking down at the phone in my hand; the dark shapes around it are the dashboard, the seat and my lap.",
    "O-2 start": "The very first picture of the piece. I am in the front passenger seat of a small car that is rolling slowly into a supermarket parking lot, looking forward through the windshield. Inside the car, dark and simple: the roof lining and the sun visor across the top of the picture, a small rear-view mirror at the upper left, the slanted windshield pillar on the right, and the wide dark dashboard across the bottom: a real car dashboard, not a blank slab, with a softly rounded edge toward me, a long thin slatted vent slot along the base of the windshield, and one or two round air vents; over its far edge a strip of our own white bonnet shows. Outside in clear morning light: the asphalt with white parking lines and yellow wheel stops, parked cars, and across the driving lane the front of a big Korean discount store, the kind everyone knows: a wide wall of cream cladding panels with thin seams and a narrow orange-red band along the roof edge; on the right a tall dark-blue glass curtain wall with a grid of thin dark mullions; in the middle the entrance, a row of glass sliding doors with one thin orange safety stripe across them, under a deep box-shaped canopy on two slim grey posts. The front of the canopy is warm amber-orange with a dark navy panel in the middle, and on that navy panel is the store logo: a thick orange ring followed by the lowercase word \"mart\" in white. Wherever image 2 shows it, the same logo is also on the cream wall high at the left, larger, with \"mart\" in dark navy. Left of the entrance are shop windows with plain colour posters and a small shelter with a row of nested shopping carts; right of the entrance a low stack of crates with oranges, and a few small trees in planters. There are exactly two small shoppers at the entrance, both in the middle of a walking step, never standing stiffly and never just facing the doors: one, seen from behind in a blue top, walks toward the doors with a folded white shopping bag hanging from one hand, one leg forward and the arms swinging naturally; the other, in an amber top, is coming out of the doors toward the car park, pushing a full shopping cart with both hands on its handle and leaning a little into it. They are far away and small, with no facial features. Keep each of them exactly where image 2 shows them. In this picture, the first moment: the shopper in the blue top is still at the near edge of the pavement, on the left side of the gap between the parked white car and the parked blue car, the nearer and larger of the two, with several steps still to go to the doors; the shopper in the amber top has only just come out and is right in front of the glass doors on the right, the farther and smaller of the two. A parked blue car is close on the left. No driver, no steering wheel and no hands are in the picture. The parked cars are ordinary modern cars drawn at the same level of detail as the shopping cart and the shelves in image 3, never toy blocks or plain boxes: each has a sloped bonnet and windscreen, a cabin that is narrower than the body with separate dark side windows between body-coloured pillars, round dark wheels with pale hubs inside dark wheel arches, thin door lines, small wing mirrors, pale headlamps and a blank white number plate (no characters). There are three body shapes, exactly as placed in image 2: a low saloon, a short hatchback and a taller SUV. Keep each car in the place, size and colour it has in image 2.",
    "O-2 end": "The same view a few seconds later: our car has pulled into its parking space and stopped, so the supermarket front and the row of parked cars across the lane are closer and larger than before. I am in the front passenger seat looking forward through the windshield. Inside the car, dark and simple: the roof lining and the sun visor across the top of the picture, a small rear-view mirror at the upper left, the slanted windshield pillar on the right, and the wide dark dashboard across the bottom: a real car dashboard, not a blank slab, with a softly rounded edge toward me, a long thin slatted vent slot along the base of the windshield, and one or two round air vents; over its far edge a strip of our own white bonnet shows. Outside in clear morning light: the front of a big Korean discount store, the kind everyone knows: a wide wall of cream cladding panels with thin seams and a narrow orange-red band along the roof edge; on the right a tall dark-blue glass curtain wall with a grid of thin dark mullions; in the middle the entrance, a row of glass sliding doors with one thin orange safety stripe across them, under a deep box-shaped canopy on two slim grey posts. The front of the canopy is warm amber-orange with a dark navy panel in the middle, and on that navy panel is the store logo: a thick orange ring followed by the lowercase word \"mart\" in white. Wherever image 2 shows it, the same logo is also on the cream wall high at the left, larger, with \"mart\" in dark navy. Left of the entrance are shop windows with plain colour posters and a small shelter with a row of nested shopping carts; right of the entrance a low stack of crates with oranges, parked cars facing us and small trees in planters. There are exactly two small shoppers at the entrance, both in the middle of a walking step, never standing stiffly and never just facing the doors: one, seen from behind in a blue top, walks toward the doors with a folded white shopping bag hanging from one hand, one leg forward and the arms swinging naturally; the other, in an amber top, is coming out of the doors toward the car park, pushing a full shopping cart with both hands on its handle and leaning a little into it. They are far away and small, with no facial features. Keep each of them exactly where image 2 shows them. In this picture, six seconds later: the shopper in the blue top has reached the glass doors and is right in front of them, the farther and smaller of the two; the shopper in the amber top has pushed the cart forward across the pavement to its near edge, on the right side of the gap between the parked white car and the parked blue car, the nearer and larger of the two. Their places are clearly different from the first picture. No driver, no steering wheel and no hands are in the picture. The parked cars are ordinary modern cars drawn at the same level of detail as the shopping cart and the shelves in image 3, never toy blocks or plain boxes: each has a sloped bonnet and windscreen, a cabin that is narrower than the body with separate dark side windows between body-coloured pillars, round dark wheels with pale hubs inside dark wheel arches, thin door lines, small wing mirrors, pale headlamps and a blank white number plate (no characters). There are three body shapes, exactly as placed in image 2: a low saloon, a short hatchback and a taller SUV. Keep each car in the place, size and colour it has in image 2.",
    "O-4 start": "I am in the front passenger seat of a parked car, turning my head to the right to look out of the side window. Inside the car, dark and simple: the top of the door with its window ledge runs across the lower left, the slanted windshield pillar stands at the far left, a lighter padded band runs along the door below the ledge, and just outside the glass, at the front lower corner of the window, sits the side mirror: a dark rounded housing on a short arm, attached to the door, with its mirror face turned toward me showing a dim blue-grey reflection (it is a car mirror, not a screen, a lamp or a white board). Outside in clear morning light: a supermarket parking lot. The two parking spaces beside our car are empty: grey asphalt, white lines and yellow wheel stops. Farther off stand parked cars (a dark grey sedan, a red sedan, and the front of a red car at the right edge; they are simple but real car shapes with rounded bodies, windows, wheel arches and round wheels with hub caps, not toy blocks), a tall lamp pole, a green hedge along the edge of the lot, pale distant buildings and a light blue sky. At the upper left a part of the supermarket front: a tall wall of dark glass panes in thin frames, with two small trees in front of it; no sign and no letters are visible. No cat is visible yet. No people.",
    "O-4 end": "I am in the front passenger seat of a parked car, leaning toward the side window and looking down through it at the empty parking space beside the car. The dark band across the bottom of the picture is the top of the car door. On the grey asphalt, between the white parking lines, sits one cat, alive and looking straight up at me: a dark charcoal-grey short-haired cat sitting upright with its tail curled around its paws, two pointed ears with pink inside, large round yellow-green eyes with black vertical pupils and a small white glint, a small pink nose, a tiny dark mouth, white whiskers, a white muzzle and a white patch of fur on its chest. It is a real living cat with soft fur drawn in the same simple low-poly style, not a statue and not a toy. Yellow wheel stops and the wheels of a parked red car are at the top edge.",
    "S0-1 start": "Far down the aisle, small in the distance on the left side, my friend (a navy padded jacket; seen only from behind or as an arm, never the face) walks away from me carrying a shopping basket: we have just split up to shop. This is an exception to image 1: the figure is not in the grey render; draw it small, about as tall as two shelf levels at that distance.",
    "K3-1b start": "Late afternoon in the supermarket parking lot. I am walking toward our parked car from behind and a little to its right, carrying my shopping bag at my side below the frame. Our car is a small white hatchback, a simple rounded low-poly car with soft edges, not a plain box, with red tail lights and a blank white number plate (no characters). Its tailgate is still open, raised above the trunk opening, and inside the trunk, exactly as in image 1: a cream-white cooler box with a dark handle on the left, an olive-green backpack, a brown cardboard box and two white plastic shopping bags. I can see a little of the right side of the car: two side windows and a small side mirror. My friend (a navy padded jacket; seen only from behind, never the face) stands at the LEFT rear corner of the car, one arm raised with the hand on the edge of the raised tailgate, about to pull it down. This figure is not in the grey render: add it there, no larger than the car is tall. On the right, a dark parked car at the edge of the frame and behind it the peach-coloured wall of the supermarket with an orange band; white parking lines on the asphalt. Replace the dark strip at the far left edge of image 1 with more of the parking lot: asphalt, a few distant parked cars and low trees under the warm sky.",
    "K3-1b end": "Late afternoon in the supermarket parking lot. I have walked past the back of our car and now walk along its right side toward the front passenger door, which is the door just ahead of me with the dark handle. Our car is a small white hatchback, a simple rounded low-poly car with soft edges, not a plain box, with red tail lights and a blank white number plate (no characters). The car fills the left half of the picture, seen from behind and beside it: its closed rear corner nearest to me at the left edge, then the rear side door and the front passenger door, each with a dark window and a small dark door handle, the rear wheel, the front wheel and a small side mirror at the far end. The tailgate is closed now and nobody stands at it. On the right, the asphalt with white parking lines, a dark parked car at the right edge and the peach-coloured wall of the supermarket with an orange band behind it. No people in the picture.",
    "K2f-1": "Looking straight down into my wire shopping cart: the thick red bar across the frame is the cart handle; the groceries lie on the wire floor of the basket. Exception to image 1: from the right edge of the frame, the hand of my friend (a navy padded jacket; seen only from behind or as an arm, never the face) reaches over the cart in a navy padded sleeve and is just setting a white tray of pork belly strips down into the basket. The meat tray that image 1 shows lying in the cart is this tray: draw it held in the friend's hand, tilted a little, just above the place where it lies in image 1, not yet resting on the floor of the basket. There is only this one meat tray. My own two hands in grey sleeves keep gripping the red handle bar near its left and right ends, exactly as in the other pictures of this cart; my friend's hand is a third hand, clearly separate, coming from the right edge. The meat pack has one small off-white label with a small orange rectangle at one corner.",
    "K2h-1": "Looking back from the checkout into the store, down the main aisle between two long shelves toward the butcher counter with its orange back wall at the far end. Exception to image 1: my friend (a navy padded jacket, dark trousers, short dark hair; seen only from behind or as an arm, never the face) is running away from me down the middle of the aisle toward the butcher counter to fetch the meat I forgot: a small figure about one third of the way down the aisle, seen from behind in mid-stride, arms bent, one foot off the floor, leaning slightly forward. The figure is not in the grey render: add it, with a small soft shadow on the floor.",
    "E4-0": ("I am sitting in my camping chair at night and looking straight down at my own lap: the two long shapes in the middle are my thighs and knees in dark "
             "blue jeans, the two slanted bars at the sides are the wooden armrests of my chair on its dark metal frame, and the pale strip between my legs is the "
             "canvas seat. Beyond my knees is the dark dirt ground of the campsite with small pebbles, a crumpled paper napkin, and at the top edge the legs of the "
             "low camp table. Warm firelight comes from ahead (the top of the frame) and falls softly on my knees and the ground; everything else is dark navy."),
    "K3-2 start": "I am in the passenger seat of a car at dusk, looking down at my lap: a cream canvas shopping tote with two loop handles sits on my thighs, a bunch of lettuce and a white tray of pink meat stick out of it; my thighs and knees in jeans show below it, the dark dashboard is across the top and the car door is on the right.",
    "K3-2 end": "Looking out of the car side window: a sunset sky behind black pine tree silhouettes; the dark vertical bar is the window pillar. No side mirror is visible.",
    "K4-1": "Arriving at a campsite on foot at night: a rustic wooden entrance sign made of three horizontal planks under a small gabled roof on two round log posts, with simple raised cream pictograms of a tent, a pine tree, a campfire and an arrow (no letters), and a small lamp hanging at its right; behind it tents, string lights and a campfire.",
    "MA-3": "The sign on the pole is a sale sign with an orange starburst. The big block at the lower right is a pallet stack of white cartons with orange labels, seen from close up.",
    "M6-1 start": "The sign on the pole is a sale sign with an orange starburst. The big block at the lower right is a pallet stack of white cartons with orange labels, seen from close up.",
    "M6-1 end": "In the distance a shopper stands at a tall drink fridge full of dark cans, in the middle of choosing: her right hand grips the long handle of one glass door and has pulled the door a little open, her head leans toward the shelves and her weight is on one leg (she does not stand straight with her arms at her sides); beside the fridge a small stand displays one orange cooler bag. The fridge has glass doors with dark frames and long handles, and is brightly lit inside, its deep shelves packed with drinks. On the left an escalator with glass side panels and black handrails rises to the upper floor. The pale blocks at the lower left are the white cartons of the pallet stack. The shopper wears a plain light grey T-shirt that covers her whole back down to the waistband of her dark trousers: no bare skin on her back or waist.",
    "M6-2": "A close view into a tall, brightly lit glass-door drink fridge: dark door frames with long silver handles, deep shelves packed four rows deep with drinks (navy cans, silver cans, red cans, white bottles), a white price strip with small orange tags along each shelf edge. In the middle section at eye level is one single row of orange cans with a cream cat face; all other cans are plain with no faces or pictures.",
    "M6-2 end": "The can is a 355 ml drink can: orange body with a navy band at the top and at the bottom, a cream cat face (pointed ears, two dark eyes, a small pink nose) printed in the middle and two small paw prints, a silver top with a pull tab.", "E3-1b": "The can is a 355 ml drink can: orange body with a navy band at the top and at the bottom, a cream cat face (pointed ears, two dark eyes, a small pink nose) printed in the middle and two small paw prints, a silver top with a pull tab.", "E5-2b": "The can is a 355 ml drink can: orange body with a navy band at the top and at the bottom, a cream cat face (pointed ears, two dark eyes, a small pink nose) printed in the middle and two small paw prints, a silver top with a pull tab. The friend in the green top at the tent is busy: she bends forward a little with both hands on the edge of the tent door flap, opening it; she does not stand straight with her arms at her sides.",
    "M5-1 end": "I stand in front of a toy display island: three rows of colourful toy boxes, each with a recessed clear window showing a toy inside (a white rabbit plush, a grey robot, a red toy car, a brick house with a tree); on top, a display of giant stacked toy bricks (red, blue, yellow, green, with round studs), a bin of plush animals and a grey plush cat with a red bow tie. Behind the island the store wall is a white pegboard toy wall with shelves of toy boxes, an orange band along the top and a string of small coloured triangle flags. The colour of every toy box (red, blue, green or orange) and the toy pictured in its window follow image 2 exactly, box by box: do not swap colours between boxes, and never leave a toy box white or grey.",
    "M5-2": "A close view of toy boxes on a shelf: colourful boxes, each with a recessed clear window showing a 3D toy inside: a white rabbit plush, a grey robot, a red toy car, and a house built from bricks with a small tree. The colour of every toy box (red, blue, green or orange) and the toy pictured in its window follow image 2 exactly, box by box: do not swap colours between boxes, and never leave a toy box white or grey.",
    "M5-2 start": "The orange box in the middle of the lower row is the one I am about to pick up: its window shows a red toy car built from bricks. The orange box above it shows a brick house with a tree.",
    "M5-2 end": "The box in my hands is the orange box from the middle of the shelf: a red tag with three white dots in its top left corner, a cream-framed window showing a red toy car built from bricks with round studs on top, and a small red square in the bottom right corner, the same design as the boxes on the shelf.",
    "M5-3": "On top of the toy display: a low bin with plush animals (a bear, a pink rabbit, a frog) and, in front of it, a grey plush cat with a red bow tie. The stacked blocks on the left are giant toy bricks with round studs. Behind is the white pegboard toy wall with coloured triangle flags. The colour of every toy box (red, blue, green or orange) and the toy pictured in its window follow image 2 exactly, box by box: do not swap colours between boxes, and never leave a toy box white or grey.",
    "M2-1 end": "A ramen sampling booth: a staff member in an orange top and a dark ponytail, turned slightly toward the shopper, with a very simple face (two small dark dots for eyes and a short line for the mouth, no realistic features), stands relaxed, hands loosely clasped in front of her waist, behind a black pot of cooked ramen on a burner: the pot is full of orange-red broth with wavy yellow noodles and a few green pieces of spring onion. A steel ladle rests in the pot: its small round bowl sits in the soup and its flat handle leans out over the left rim of the pot; it is a ladle, not a pole or a post, and nobody holds it, with small paper cups and three instant-noodle five-packs lying flat in a neat stack, picture side up. Each five-pack is a wide, landscape-format pillow bag of glossy orange plastic film, plump with the five noodle packets inside, its left and right ends pressed flat into a narrow crimped heat-seal fin; it has no handle, no strap and no hard edges (it is a soft sealed bag, not a box, case or cooler); a red band runs along the top of its front, and the front shows a simple picture of a dark bowl of red soup with yellow noodles lifted by chopsticks, three steam lines and a small red chili; no letters; it is the same pack that later lies in my cart on the table; another shopper stands at the table in the middle of tasting: she holds one small paper cup raised near her mouth with one hand, elbow bent, weight on one leg (she does not stand straight with her arms at her sides). At the near corner of the table stands a small easel sign with an orange top band and a simple picture of a steaming ramen bowl (no letters).",
    "M2-1b": "At the ramen sampling booth, close up: a black pot of cooked ramen on a burner: the pot is full of orange-red broth with wavy yellow noodles and a few green pieces of spring onion. A steel ladle rests in the pot: its small round bowl sits in the soup and its flat handle leans out over the left rim of the pot; it is a ladle, not a pole or a post, and nobody holds it; the staff member in an orange top stands behind it, her head above the top edge of the frame; her arms hang down relaxed and her two hands are loosely clasped together in front of her waist, close to her body, behind the pot (ignore the stiff raised arms and spread fingers of the grey figure: no hand is raised, no hand lies on the counter, and no hand sticks out to the left or right of the pot); small paper cups and three instant-noodle five-packs lying flat in a neat stack, picture side up. Each five-pack is a wide, landscape-format pillow bag of glossy orange plastic film, plump with the five noodle packets inside, its left and right ends pressed flat into a narrow crimped heat-seal fin; it has no handle, no strap and no hard edges (it is a soft sealed bag, not a box, case or cooler); a red band runs along the top of its front, and the front shows a simple picture of a dark bowl of red soup with yellow noodles lifted by chopsticks, three steam lines and a small red chili; no letters; it is the same pack that later lies in my cart. At the near corner of the table stands a small easel sign with an orange top band and a simple picture of a steaming ramen bowl (no letters).",
    "M2-1c": "At the ramen sampling booth, close up: a black pot of cooked ramen on a burner: the pot is full of orange-red broth with wavy yellow noodles and a few green pieces of spring onion. A steel ladle rests in the pot: its small round bowl sits in the soup and its flat handle leans out over the left rim of the pot; it is a ladle, not a pole or a post, and nobody holds it; the staff member in an orange top stands behind it, her head above the top edge of the frame; her arms hang down relaxed and her two hands are loosely clasped together in front of her waist, close to her body, behind the pot (ignore the stiff raised arms and spread fingers of the grey figure: no hand is raised, no hand lies on the counter, and no hand sticks out to the left or right of the pot); small paper cups and three instant-noodle five-packs lying flat in a neat stack, picture side up. Each five-pack is a wide, landscape-format pillow bag of glossy orange plastic film, plump with the five noodle packets inside, its left and right ends pressed flat into a narrow crimped heat-seal fin; it has no handle, no strap and no hard edges (it is a soft sealed bag, not a box, case or cooler); a red band runs along the top of its front, and the front shows a simple picture of a dark bowl of red soup with yellow noodles lifted by chopsticks, three steam lines and a small red chili; no letters; it is the same pack that later lies in my cart. At the near corner of the table stands a small easel sign with an orange top band and a simple picture of a steaming ramen bowl (no letters).",
    "M2-2 start": "At the ramen sampling booth, close up: a black pot of cooked ramen on a burner: the pot is full of orange-red broth with wavy yellow noodles and a few green pieces of spring onion. A steel ladle rests in the pot: its small round bowl sits in the soup and its flat handle leans out over the left rim of the pot; it is a ladle, not a pole or a post, and nobody holds it; the staff member in an orange top stands behind it, her head above the top edge of the frame; her arms hang down relaxed and her two hands are loosely clasped together in front of her waist, close to her body, behind the pot (ignore the stiff raised arms and spread fingers of the grey figure: no hand is raised, no hand lies on the counter, and no hand sticks out to the left or right of the pot); small paper cups and three instant-noodle five-packs lying flat in a neat stack, picture side up. Each five-pack is a wide, landscape-format pillow bag of glossy orange plastic film, plump with the five noodle packets inside, its left and right ends pressed flat into a narrow crimped heat-seal fin; it has no handle, no strap and no hard edges (it is a soft sealed bag, not a box, case or cooler); a red band runs along the top of its front, and the front shows a simple picture of a dark bowl of red soup with yellow noodles lifted by chopsticks, three steam lines and a small red chili; no letters; it is the same pack that later lies in my cart. At the near corner of the table stands a small easel sign with an orange top band and a simple picture of a steaming ramen bowl (no letters).",
    "MA-2 end": "I have stopped and look down at the phone held up in my right hand. My shopping cart stands right in front of me, the same narrow cart as in image 3 and no wider: the phone covers its middle and left part, so I see only its right side wall of wire mesh, the far right corner with its small red cap, and the red handle bar running out from under the phone to the right, with my left hand resting on the bar at the left. Do not draw a second side wall or widen the basket to make it symmetrical around the phone. Far away on the right of the store, behind the hanging sale sign, the toy corner is visible as in image 2: an orange header board, a line of small coloured pennants and shelves of small red, blue, green and orange toy boxes (not white boxes).",
    "MA-8 end": "Passing the camping goods end display: shelves with camping lanterns (dark base, glowing warm glass globe, wire handle), puffy pink marshmallow bags, dark bottles and white boxes; the ramen sampling booth is in the background on the right.",
    "M2-2 end": "Looking straight down into my wire shopping cart: an instant-ramen five-pack has just been put in next to the bag of lettuce. The five-pack is a wide, landscape-format pillow bag of glossy orange plastic film, plump with the five noodle packets inside, its left and right ends pressed flat into a narrow crimped heat-seal fin; it has no handle, no strap and no hard edges (it is a soft sealed bag, not a box, case or cooler); a red band runs along the top of its front, and the front shows a simple picture of a dark bowl of red soup with yellow noodles lifted by chopsticks, three steam lines and a small red chili; no letters.",
    "M1-2": "An extreme close view down into the butcher showcase: rows of sliced pork in white trays under clear film, each with a small plain white label with an orange price patch (no readable text, no stripes or bars on the film).",
    "M1-1 end": "The pack in my left hand is samgyeopsal: five long overlapping slices with alternating stripes of pink meat and white fat. The pack in my right hand is pork neck: three thick pink chunks with a white fat edge and thin wavy marbling. Both lie in white trays under clear film with a small plain white label; no stripes or bars on the film.",
    "M1-3": "Looking down into my wire shopping cart from the handle side: the thick red bar across the frame is the cart handle, and inside are two packs of meat and the bag of lettuce. The red handle bar is the edge of the cart nearest to me: the inside of the basket lies beyond it (above it in the frame). Below the bar only the sloping near wall of the same basket and the floor are visible; there is no second basket and no shelf in front of the handle.",
    "K1-1": "The aisle leads to the checkout area near the entrance: several checkout lanes side by side, each a long counter with a black conveyor belt, a register and a tall pole with a lit sign box on top; tall bright entrance windows fill the back wall. Behind the counters there is a clear walkway of open floor, and in the back wall, straight ahead beyond my lane, an open exit: sliding glass doors slid apart in a dark frame, bright daylight in the opening, a dark floor mat in front of it and a small plain green light box above it (no letters). The lane is not blocked: I can pay and walk straight out through that door.",
    "K1-1 end": "I have pushed my cart into a checkout lane: the counter with its black conveyor belt runs along my left, a small rack of gum and candy stands at its near end, a tall pole with a lit sign box rises beside it, the cashier stands behind the register further along, and the next lanes are visible on the right; tall bright entrance windows fill the back wall. The cashier (orange polo shirt, short dark bob) stands relaxed behind the register, turned toward the conveyor and me, head tilted slightly down to her work, with a very simple face (two small dark dots for eyes and a short line for the mouth). Her upper arms hang close to her body and her elbows are bent naturally: one hand holds a small grey handheld barcode scanner just above the conveyor, the other hand rests flat on the counter edge. Fingers together, shoulders relaxed. Ignore the stiff raised arms and spread fingers of the grey figure in image 1; keep only her position and height. Exception to image 1: my friend (a navy padded jacket, dark trousers, short dark hair; seen only from behind or as an arm, never the face) is already waiting for me at this checkout: the friend stands on the customer side of the lane, just beyond the end of the conveyor near the exit doors, past the bagging end of the counter and clear of the card reader, not at the paying spot: the friend has finished and is waiting for me, standing with the back to me, head bowed over a phone held in one hand (the friend has just called me), a full white shopping bag hanging from the other hand. This friend is the standing figure past the end of the counter in image 1: keep that figure's place and size. Ignore the short sleeves and bare arms of the grey figure (the friend wears a long-sleeved navy padded jacket); the small box beside the figure is the white shopping bag in the friend's hand.",
    "K2-1": "Looking down at my wire shopping cart standing at the checkout: the red bar is its handle, and it holds only a few groceries. The red handle bar is the edge of the cart nearest to me: the inside of the basket lies beyond it (above it in the frame). Below the bar hangs the near wire wall of the same basket. The cart stands firmly on the floor on its own frame, exactly as in image 2: two thin grey rear legs go down from under the near end of the basket and each ends in a small dark caster wheel that touches the floor, a thin grey rail runs forward from each rear wheel low along the floor to the front legs and the two front wheels under the far end of the basket, and the cart casts a soft shadow on the floor; it never floats and never ends in bare legs without wheels. Between the legs only the floor is visible (no box, no tray, no second basket). Exception to image 1: from the right edge of the frame the hand of my friend (a navy padded jacket, dark trousers, short dark hair; seen only from behind or as an arm, never the face) reaches in over the cart in a navy padded sleeve, the hand is a loose fist with only the index finger held out, pointing down into the basket at the empty space where the meat should be. The pointing finger is an ordinary short finger: the same length and thickness as the fingers of my own hands, about as long as the back of that hand is wide, with a blunt rounded tip in the same skin colour (no nail, no dot, no extra joint). The hand hovers in the air above the rim of the basket: the finger ends well above the groceries and touches nothing, not the wires and not the floor of the basket. The friend has just looked into my cart and seen that there is no meat. If the cashier is visible at the top edge, she is in the middle of scanning: one hand holds an item on the counter and the other holds a small hand scanner pointed at it; her hands are never spread empty in the air.",
    "K2a-1": "Looking straight down into my wire shopping cart: the thick red bar across the frame is the cart handle; the groceries lie on the wire floor of the basket. The red handle bar is the edge of the cart nearest to me: the inside of the basket lies beyond it (above it in the frame). Below the bar only the sloping near wall of the same basket and the floor are visible; there is no second basket and no shelf in front of the handle.",
    "K2b-1": "Looking straight down into my wire shopping cart: the thick red bar across the frame is the cart handle; the groceries lie on the wire floor of the basket. The red handle bar is the edge of the cart nearest to me: the inside of the basket lies beyond it (above it in the frame). Below the bar only the sloping near wall of the same basket and the floor are visible; there is no second basket and no shelf in front of the handle.",
    "K2g-1": "Looking straight down into my wire shopping cart: the thick red bar across the frame is the cart handle; the groceries lie on the wire floor of the basket. The red handle bar is the edge of the cart nearest to me: the inside of the basket lies beyond it (above it in the frame). Below the bar only the sloping near wall of the same basket and the floor are visible; there is no second basket and no shelf in front of the handle. Exception to image 1: from the right edge of the frame the hand of my friend (a navy padded jacket, dark trousers, short dark hair; seen only from behind or as an arm, never the face) reaches in over the cart in a navy padded sleeve, the hand is a loose fist with only the index finger held out, pointing down into the basket at the empty space where the meat should be. The pointing finger is an ordinary short finger: the same length and thickness as the fingers of my own hands, about as long as the back of that hand is wide, with a blunt rounded tip in the same skin colour (no nail, no dot, no extra joint). The hand hovers in the air above the rim of the basket: the finger ends well above the groceries and touches nothing, not the wires and not the floor of the basket. The friend has just looked into my cart and seen that there is no meat.",
    "K2d-1": "Looking straight down into my wire shopping cart: the thick red bar across the frame is the cart handle; the groceries lie on the wire floor of the basket. The red handle bar is the edge of the cart nearest to me: the inside of the basket lies beyond it (above it in the frame). Below the bar the same basket continues toward me, and on its wire floor there stand three orange drink cans seen from above (silver tops, a simple white cat face on each orange side): they are cans, not a bag of snacks. There is no second basket and no shelf in front of the handle.",
    "K3-1 start": "At the checkout: my cart is beside the checkout counter, whose edge and conveyor run along the left side of the frame.",
    "K3-1 end": "The checkout counter seen from the customer side: a black conveyor belt with silver side rails, a register and card terminal, a cashier standing behind it, a small rack of gum and candy in the lower left, tall bright entrance windows in the background. Behind the counters there is a clear walkway of open floor, and in the back wall, straight ahead beyond my lane, an open exit: sliding glass doors slid apart in a dark frame, bright daylight in the opening, a dark floor mat in front of it and a small plain green light box above it (no letters). The lane is not blocked: I can pay and walk straight out through that door. The cashier (orange polo shirt, short dark bob) stands relaxed behind the register, turned toward the conveyor and me, head tilted slightly down to her work, with a very simple face (two small dark dots for eyes and a short line for the mouth). Her upper arms hang close to her body and her elbows are bent naturally: one hand holds a small grey handheld barcode scanner just above the conveyor, the other hand rests flat on the counter edge. Fingers together, shoulders relaxed. Ignore the stiff raised arms and spread fingers of the grey figure in image 1; keep only her position and height.",
    "C4-1 end": "Looking straight up at the night sky full of small stars; the pale curving band is campfire smoke rising into the sky.",
    "C4-2": "Looking straight up at the night sky full of small stars; the pale curving band is campfire smoke rising into the sky.",
    "C1c-1 end": "Looking past our site toward the neighbouring campsites: other campers' glowing tents, chairs and lanterns. Our friend in the blue shirt stands with his back to me by the log pile; beyond him, at the neighbouring sites, a woman in a green top and a small girl, and further away a mother, a father and a small boy, all small and seen from behind.",
    "C1c-2": "The neighbouring campsite seen from close by: a family of three busy around their table and lantern in front of two glowing tents - a mother in a mauve top leaning a little over the table and setting a plate on it with both hands, a father in a brown top turned sideways toward the small boy with one hand held out to him, and the small boy between them looking up at his father with one arm raised - all seen from behind or the side with no faces visible. Our friend in the blue shirt stands at the left edge with his back to me, relaxed, weight on one leg, holding a paper cup at chest height in one hand. There is no other child in the picture: nobody stands at the table on the left. Nobody stands stiff and straight with both arms at their sides.",
    "C6a-1 end": "From my seat I glance over at my two friends at the small prep table in front of the glowing tent, seen from behind: the man on the left (blue-grey shirt) leans forward with his head bowed over an open olive-green box on top of the table, both hands inside it, rummaging as if searching for something; the woman on the right (green top) stands upright.",
    "C6b-1": "I have walked over to my two friends at a small prep table in front of a glowing tent, seen from behind: the man on the left (blue-grey shirt) leans forward with his head bowed over an open olive-green box on top of the table, both hands inside it, rummaging as if searching for something; the woman on the right (green top) stands upright. On the table is also a small dark cylindrical bluetooth speaker lying on its side with a strap loop. Sneakers are lined up on the mat at the tent door. The olive-green box is an open storage box with two lid flaps, exactly as in image 1: each flap is as wide as the box, is joined by its lower edge to the top rim of the box (one on the near long side, one on the far long side) and stands open, leaning outward; no small loose rectangle floats above or behind the box.",
    "C6c-1": "I have walked over to my two friends at a small prep table in front of a glowing tent, seen from behind: the man on the left (blue-grey shirt) leans forward with his head bowed over an open olive-green box on top of the table, both hands inside it, rummaging as if searching for something; the woman on the right (green top) stands upright. On the table is also a small dark cylindrical bluetooth speaker lying on its side with a strap loop. Sneakers are lined up on the mat at the tent door. His arms are natural: the arm nearer to me hangs straight down from his shoulder with a slight bend at the elbow, the hand disappearing into the open box; the other arm is mostly hidden behind his body. No arm is raised beside his head and no arm bends twice. The olive-green box is an open storage box with two lid flaps, exactly as in image 1: each flap is as wide as the box, is joined by its lower edge to the top rim of the box (one on the near long side, one on the far long side) and stands open, leaning outward; no small loose rectangle floats above or behind the box.",
    "T-1 end": "The meat on the grill is burnt black.", "T-2": "An extreme close view of the grill: long strips of pork belly burnt dark brown and black lie across the thin grate bars, glowing charcoal visible between the bars; my right hand holds tongs from the right.",
    "C0-1 end": "The grill is a round charcoal grill with a ring rim and a grate of thin bars; glowing charcoal is visible between the bars, and long strips of pork belly with pink meat and white fat stripes lie across the grate. My right hand comes in from the right edge holding long metal tongs whose tips touch the meat.",
    "C1-1": "Beside the fire bowl, a hatchet with a broad dark steel blade is stuck into the top of a chopping stump, its wooden handle angled up.",
    "E3-1": "The ramen pack is a soft sealed plastic bag with crimped ends and no handle.",
    "T-3 start": "The meat on the grill is burnt black.",
    "T-3 end": ("One friend has walked over from the prep table and now stands right in front of my table at the right edge of the frame, facing me: "
                "a woman in an olive-green short-sleeved top and dark trousers, seen only from the base of the neck down to the hips. Her head is above the top edge "
                "of the frame and is not drawn at all: no chin, no face, no hair. Her arms hang relaxed at her sides. Behind her on the left the other friend, "
                "in a blue-grey shirt and dark trousers, bends over the green box on the prep table with his back to me, "
                "in front of the glowing tent under the tarp with its string of warm lights. There is exactly one person at the prep table. The standing woman is another person, not my own body; she is the only figure in this frame that faces me, which is correct because her head is out of frame."),
    "E1-2": "A close view of the camp table after the meal: a big grey bowl with a few leftover lettuce leaves, a small bowl of red ssamjang, plates with a few leftover meat bits and chopsticks, cups; the small white balls are crumpled paper napkins. Every dish stands directly on the wooden table top with a little gap around it: no bowl, cup or can stands on a plate, and no plate lies under a bowl; things that overlap in image 1 are simply one in front of the other.",
    "E4-1": "A close view of the camp table after the meal: bowls, plates with a few leftover meat bits and chopsticks and a cup in front; the small white balls are crumpled paper napkins. Every dish stands directly on the wooden table top with a little gap around it: no bowl, cup or can stands on a plate, and no plate lies under a bowl; things that overlap in image 1 are simply one in front of the other.",
    "E1-1": "The camp table after the meal: a big grey bowl with leftover lettuce leaves, a small bowl of red ssamjang, plates with leftover meat bits and chopsticks, cups and the white plastic bag; the small white balls are crumpled paper napkins. Every dish stands directly on the wooden table top with a little gap around it: no bowl, cup or can stands on a plate, and no plate lies under a bowl; things that overlap in image 1 are simply one in front of the other.",
    "E1-1d": "The camp table after the meal: a big grey bowl with leftover lettuce leaves, a small bowl of red ssamjang, plates with leftover meat bits and chopsticks, cups and the white plastic bag; the small white balls are crumpled paper napkins. Every dish stands directly on the wooden table top with a little gap around it: no bowl, cup or can stands on a plate, and no plate lies under a bowl; things that overlap in image 1 are simply one in front of the other. The silver drink can stands on the table in front of the plate, not on it.",
    "E6-1 start": "The camp table after the meal: a big grey bowl with leftover lettuce leaves, a small bowl of red ssamjang, plates with leftover meat bits and chopsticks, cups and the white plastic bag; the small white balls are crumpled paper napkins. Every dish stands directly on the wooden table top with a little gap around it: no bowl, cup or can stands on a plate, and no plate lies under a bowl; things that overlap in image 1 are simply one in front of the other.",
    "E6-1d start": "The camp table after the meal: a big grey bowl with leftover lettuce leaves, a small bowl of red ssamjang, plates with leftover meat bits and chopsticks, cups and the white plastic bag; the small white balls are crumpled paper napkins. Every dish stands directly on the wooden table top with a little gap around it: no bowl, cup or can stands on a plate, and no plate lies under a bowl; things that overlap in image 1 are simply one in front of the other. The silver drink can stands on the table in front of the plate, not on it.",
    "E4-2": "The front of the camp table after the meal: a big grey bowl with leftover lettuce leaves, a small bowl of red ssamjang, plates with leftover meat bits and chopsticks, cups, my dark phone lying face down; the small white balls are crumpled paper napkins. Every dish stands directly on the wooden table top with a little gap around it: no bowl, cup or can stands on a plate, and no plate lies under a bowl; things that overlap in image 1 are simply one in front of the other.",
    "E5-2c": "A silver camping pot with two folding wire handles, filled with water, now sits on the left half of the grill grate; three strips of pork belly have been pushed aside to the right and front of the grate; the pale band rising between them is grill smoke.",
    "E6-1 end": "On the ground beside the camp table: a white cooler box with a dark handle and an olive-green backpack.",
    "E6-1d end": "On the ground beside the camp table: a white cooler box with a dark handle and an olive-green backpack.",
    "E6-3": "Looking down at the ground right in front of our low wooden camp table: a spilled reddish-brown sauce stain with a few small drops around it lies on the dirt between me and the table. At the top of the frame are the front edge of the table with the leftover dishes and its dark metal legs; at the far left edge is part of the olive-green backpack.",
    "K4-1 end": "The round charcoal grill is not in use yet: only coals glow under its bare grate and the tongs rest on its rim; there is no meat on it. The cooler box on the ground is cream-white all over with a dark handle.",
    "K4-2 end": "The round charcoal grill in front of me is still empty: coals glow under the bare grate, the tongs rest on its rim, no meat. At the bottom left of the frame my left hand in a grey sleeve holds a white tray of raw pork belly strips. Exception to image 1: my friend (a navy padded jacket; seen only from behind or as an arm, never the face) stands just outside the left edge of the frame; only the forearm in a navy padded sleeve and the hand reach in from the left edge, holding out the white tray of raw pork belly strips toward me, while my left hand in the grey sleeve takes hold of the other side of the tray from below. Two hands on one tray. The handover says: you were late, so you grill.",
    "CA-4 end": "The phone is held by my LEFT hand, which comes in from the bottom left of the frame with the thumb on the right side of the phone. The tongs are in my right hand, as described below, not on the grill. The barbecue tongs are the same in every picture: stainless steel, two long flat arms joined at the rear end; the rear third of the tongs is a thick black heat-proof grip, long enough for a whole hand to hold (never a short stub), and the front two thirds are bare steel ending in flat, slightly wider tips; the tongs are about three quarters as long as the grill is wide.",
    "T-1": "The small white object on the far right corner of the table is a plain paper cup like the other cup, not a roll. The small figures at the neighbouring campsite are in the middle of doing something (one holds a cup at chest height, one leans over the table, a child has an arm raised); nobody stands stiff and straight with both arms at their sides.",
    "E3-2": "The orange noodle packet lies flat on the wooden table top in front of the plates, clearly on the table and not on the grill. The small white object on the right corner of the table is a plain paper cup, not a roll.",
    "E5-2 start": "The orange noodle packet lies flat on the table in front of the plates, exactly as in the last frame of the previous cut.",
    "S1-1 end": "The shelves at the left edge of the frame hold camping goods: rows of small black camping lanterns with warm glowing windows, pink marshmallow bags with a round window, dark grey bottles and plain white boxes. The small butcher behind the meat counter faces forward toward the showcase (white coat, short dark hair, no cap or hat, face of two tiny dark dots). Far away on the right, behind the hanging sale sign, the toy corner is visible as in image 2: an orange header board, a line of small coloured pennants and shelves of small red, blue, green and orange toy boxes (not white boxes).",
}

# 11/29: 고기 상표가 그림마다 달랐음 (왼쪽 위에 떠 있는 카드 / 주황 칸 없음 / 상표 없음). Blender 모델을 고치고 문장도 하나로 통일.
MEAT_LABEL = ("Every meat tray has exactly one label: a small plain off-white rectangle stuck flat on the clear film directly on top of the meat, "
              "at the corner of the tray nearest to me on the right, with one small solid orange rectangle inside its lower right. "
              "The label lies flat on the meat like a sticker: it never hovers, never stands up, casts no drop shadow and never hangs over the edge of the tray. "
              "No other stickers, stripes or bars on the film.")
FAR_END = ("At the far end of the aisle the store looks exactly as it does in the hub picture of the butcher area, only smaller: the wall above the orange "
           "niche of the butcher counter is dark navy like the ceiling (not pale grey); the small butcher behind the counter faces forward toward the showcase "
           "(white coat, short dark hair, no cap or hat); to the left of the counter is the dark grey awning of the sampling booth, and to the right the toy "
           "shelves with an orange header board and a line of small coloured pennants, with the white sale sign with an orange starburst on its pole beside them.")   # 12/6: M04와 M01의 먼 쪽이 달랐음
for _k in ("S0-1 start", "S0-2 end"):
    HINT[_k] = (HINT.get(_k) or "") + (" " if HINT.get(_k) else "") + FAR_END
HINT["M1-2"] = "An extreme close view down into the butcher showcase: rows of sliced pork in white trays under clear film. " + MEAT_LABEL
HINT["M1-1 end"] = ("The pack in my left hand is samgyeopsal: five long overlapping slices with alternating stripes of pink meat and white fat. "
                    "The pack in my right hand is pork neck: three thick pink chunks with a white fat edge and thin wavy marbling. "
                    "Both lie in white trays under clear film; the trays in the showcase behind are the same two kinds. " + MEAT_LABEL)
for _k, _v in (("MA-1 end", "The butcher showcase holds rows of meat trays: striped samgyeopsal slices on the left half, pork neck chunks on the right half. Exception to the no-face rule: the butcher behind the counter faces the showcase and me, head tilted slightly down to his work, with a very simple face of two small dark dots for eyes and a short line for the mouth (no realistic features)."),
               ("M2-1 start", "The butcher showcase holds rows of meat trays: striped samgyeopsal slices on the left half, pork neck chunks on the right half. Exception to the no-face rule: the butcher behind the counter faces the showcase and me, head tilted slightly down to his work, with a very simple face of two small dark dots for eyes and a short line for the mouth (no realistic features)."),
               ("M1-1m end", "The showcase behind the phone holds rows of meat trays: striped samgyeopsal slices with pink meat and white fat on the left half, "
                             "pork neck chunks on the right half; they are not plain red blocks.")):
    HINT[_k] = (HINT.get(_k, "") + " " + _v + " " + MEAT_LABEL).strip()
# 음료 캔 버전 (M3일 때만): 기본 그림 + 캔
CAN_ON_TABLE = " One silver drink can stands on the table between the two plates and the cup at the right, directly on the wooden top in front of the far plate, not on a plate."
NO_TOWEL = " There is no paper towel roll and no tissue roll anywhere in the picture (I was asked to fetch one and it is not here)."
for _b in ("E1-1", "E1-1d", "E1-2", "E4-1", "E6-1 start", "E6-1d start", "T-3 end"):
    if _b in HINT: HINT[_b] += NO_TOWEL
for _b in ("E4-1", "E4-2", "E1-2"):
    HINT[_b + "d"] = HINT[_b] + CAN_ON_TABLE
HINT["E6-3d"] = HINT["E6-3"]  # 캔은 화면 위 가장자리 밖
# 12/7 엔딩에서 가까이 있는 친구 (Tools/blender_camp_friends.py). 식탁 건너편에 불 쪽으로 돌아앉은 친구 = VAR_fsit, 내 옆자리 친구 = VAR_fside · VAR_freach
FRIEND_SIT = ("Exception to the no-people rule: one friend sits in a navy camping chair on the far side of the low table, turned away from me toward the campfire, "
              "exactly where and exactly as large as image 1 shows her: a young woman seen from behind at an angle, dark hair in a ponytail, an olive-green short-sleeved top "
              "and dark trousers, a dark blue jacket draped over the chair back, both forearms raised toward the fire and a white paper cup in her right hand. "
              "Her face is never drawn: only the back of her head, her ear and her ponytail, no eyes, no nose, no mouth. Where image 1 cuts her off at the top edge of the "
              "frame, her head is outside the picture and is not drawn. She is the same friend who stood at the prep table earlier, so nobody stands beside the man at the prep table now, "
              "and the navy chair that used to stand further back is the one she sits in.")
FRIEND_KNEES = ("At the top edge of the frame, just beyond the table, are the lap and the chair of a friend who sits there turned toward the fire, as image 1 shows: "
                "a dark blue jacket hanging from the chair, a wooden armrest, a bit of olive-green top. No head and no face in the picture.")
FRIEND_BESIDE = ("In the top right corner, as image 1 shows, is the friend sitting in the camping chair right beside me: only her thigh and knee in dark trousers and "
                 "her bare forearm (she wears a short-sleeved olive-green top), with the armrest of her chair. No head and no face in the picture.")
for _k in ("E1-1 start", "E1-1 end", "E1-1d start", "E1-1d end", "E2-1 start", "E2-1 end", "E2-2 start", "E2-2 end", "E2-1b start", "E2-1b end", "E2-2b start", "E2-2b end",
           "E3-1 start", "E3-1 end", "E3-2 start", "E3-1b start", "E3-1b end", "E3-2b start", "E5-1 start", "E5-1 end", "E5-2 start", "E5-1b start", "E5-1b end", "E5-2b end",
           "E6-1 start", "E6-2 end", "E6-3 start", "E6-1d start", "E6-2d end", "E6-3d start"):
    HINT[_k] = (HINT[_k] + " " if _k in HINT else "") + FRIEND_SIT
for _k in ("E1-2 end", "E1-2d end"):
    HINT[_k] = FRIEND_KNEES
HINT["E4-0 end"] = FRIEND_BESIDE
HINT["E4-3"] = HINT["E4-0"]
HINT["E4-3 end"] = ("My friend sits in the camping chair right beside me on the right. Her left hand rests flat on my right knee to calm my bouncing leg: her bare forearm "
                    "(short-sleeved olive-green top) comes in from the right edge of the frame, exactly where image 1 shows it. Her thigh in dark trousers and the armrest of her "
                    "chair are at the right edge. No head and no face in the picture.")
TEXT_BY_CUT = {"O-2": 'The only readable text is the store logo, in exactly the places where image 2 shows it: a thick orange ring followed by the four lowercase letters m, a, r, t (it reads "omart"), in a plain rounded sans-serif. Spell it exactly "mart", once per logo; no other letters, words, numbers or signs anywhere, and the number plates of the cars are blank', "M3-2p": 'No readable text except the clock at the upper left, which shows "16:02" (an hour has passed and I am already late for the 4 o\'clock meeting), and the "1+1" sign', "K0-1": "No readable text anywhere; the phone screen is plain dark (the call screen is added later)", "K2h-1": 'No readable text except the clock, which shows "16:05" (I am late for the 4 o\'clock meeting at the checkout)',
               "M3-2": 'No readable text except the clock, which shows "16:02" (an hour has passed and I am already late for the 4 o\'clock meeting), and the "1+1" sign if they are visible', "M4-2": 'No readable text except the clock, which shows "16:02" (an hour has passed and I am already late for the 4 o\'clock meeting), and the "1+1" sign if they are visible'}
# 12/4: Blender에 넣은 것(계산대 친구, 열린 냉장고 문, 시식 컵 하나)을 그림이 따라가게 함
FRIEND_AT_CHECKOUT = (" The standing figure past the far end of the checkout counter in image 1 is my friend, who has finished shopping and waits for me there: "
                      "a navy padded jacket with long sleeves (ignore the short sleeves and bare arms of the grey figure), dark trousers, short dark hair, seen from behind, never the face, "
                      "head bowed over a phone held in one hand, a full white shopping bag in the other hand (the small box beside the figure). Keep the figure's place and size.")
HINT["K1-1 start"] = FRIEND_AT_CHECKOUT.strip()
HINT["M6-2 end"] += (" Behind the can is the drinks fridge with its middle door pulled open: no door frame and no handle crosses the middle section, so its shelves are seen clearly; "
                     "the dark frame posts at the left and right of the middle section are straight and exactly vertical, as in image 1.")
HINT["M2-1c end"] = ("There is exactly one small paper tasting cup in the picture: it stands on the counter beside the noodle packs, exactly as in image 1, with a wooden pick in it. "
                     "No cup is held up and no hand of mine is in the picture.")
HINT["K2j-1"] = HINT["K2a-1"]  # M3 전용: 쌈 · 음료 · 고기
HINT["K2k-1"] = HINT["K2a-1"] + " There are exactly two packs of meat in the cart, as in image 1: a tray of striped pork belly and, beside it, a tray of pork neck."  # M1 넉넉히: 고기 두 팩
HINT["K2d-1"] += (" Beside the lettuce, at the left wall of the basket, lies the free gift that came with the cans: a small soft cooler bag folded flat, plain orange with a short dark carry handle on top, "
                  "exactly where image 1 shows the flat orange block. It is a bag, not a box of food.")
HINT["K3-1 start"] += " The cart still holds the bag of lettuce and one tray of pork belly, exactly as in image 1; the rest of my shopping is already on the conveyor."
# 12/4: 친구가 "야 고기는??" 하고 가리키는 손 (K2g-1의 설명에서 그 부분만 떼어 씀)
_POINT = HINT["K2g-1"][len(HINT["K2b-1"]):]
HINT["K2m-1"] = (HINT["K2b-1"] + " The cart holds exactly two things, as in image 1: the bag of lettuce and, beside it, one instant-noodle five-pack lying flat (an orange plastic multipack, the same as the packs stacked at the sampling booth; no letters). There is no meat in the cart." + _POINT)   # M2 도착: 쌈 · 라면
HINT["K2n-1"] = HINT["K2d-1"] + " Two plain grey drink bottles stand at the right wall of the basket, as in image 1. There is no meat in the cart." + _POINT   # M6 도착: 쌈 · 맥주 · 보냉백 · 음료
HINT["K2b-1"] += (" The cart holds exactly three things, as in image 1: the bag of lettuce, one instant-noodle five-pack lying flat (an orange plastic multipack, the same as the packs stacked at the sampling booth; no letters) "
                  "and one tray of sliced pork belly under clear film. There are no bottles and no cans in the cart.")   # M2: 쌈 · 라면 · 고기 (12/4: 음료 뺌)
HINT["K0-1"] = ("I am looking straight down at the smartphone I hold in my right hand, at waist height. The phone is upright and fills most of the height of the frame, exactly as large and exactly where image 1 shows the tall rectangle; "
                "its screen is plain dark. Everything around the phone is the plain dark warm grey-brown floor of the store, seen from directly above: no shelves, no cart, no products and no other people anywhere in the frame. "
                "At the bottom edge of the frame the rounded toes of my two dark sneakers show on the floor, one at each side of the phone.")   # 장소가 안 보이는 폰 근접 (어느 자리에서든 같은 그림)
HINT["T-1b end"] = ("I stand at the prep table and look back and down across the campsite at the place where I was sitting: the round charcoal grill on its dark legs, the two empty beige camping chairs behind it and, at the bottom left, the corner of the wooden table with a paper cup, exactly as in image 1. "
                    "The strips of meat on the grill are burnt black, and a thin ribbon of grey smoke rises from them. Nobody is at the grill.")
if HINT.get("MA-3 end") or HINT.get("MA-3"):
    HINT["M3-2p end"] = HINT.get("MA-3 end") or HINT["MA-3"]   # 같은 자리 · 같은 구도, 시계만 16:02
HINT["K2i-1"] = HINT["K2f-1"] + " The two grey drink bottles stand in the cart as in image 1."  # M3 전용: 음료 있는 카트에 고기를 넣음
for _k in ("M1-3", "K2-1", "K2a-1", "K2b-1", "K2d-1", "K2j-1", "K2k-1"):
    HINT[_k] += " Each meat pack in the cart has one small off-white label with a small orange rectangle, flat on the film on top of the meat at one corner."

# 1차 묶음: 종류가 다른 프레임만 먼저 뽑아 그림체가 유지되는지 본다
FIRST_BATCH = [("S0-1", "end"), ("M1-1", "end"), ("M5-1", "end"), ("M5-2", "end"), ("M6-2", "end"), ("K2-1", "end"),
               ("O-3", "start"), ("O-4", "end"), ("K3-2", "end"), ("C0-1", "end"), ("C1-1", "end"), ("T-2", "end")]


def used_order():
    """흐름 순서대로 컷 목록 (영상 제작 순서와 같음)."""
    seq = []
    add = lambda ids: [seq.append(i) for i in ids if i not in seq]
    add(FLOW["sequences"]["opening"])
    add(FLOW["tutorial"].get("approach", []))   # 연습 생각 사이의 컷 (O-2, late라서 번호는 맨 뒤)
    for sc in ("mart", "camp"):
        S = FLOW[sc]
        add([S["hub"]])
        for x in S["initial"]:
            add(x["approach"]); add([x["return"]] if x.get("return") else [])
        for t in S["tails"].values():
            add(t["clips"])
        if sc == "mart":
            add(FLOW["sequences"]["to_checkout"])
            add(S.get("keep_numbers", []))   # 옛 계산대 카트 순서 (그림 번호 유지)
            for r in S["results"].values():
                add(r["cart"])
            for t in S["tails"].values():
                add(t.get("cart", []))
            add(FLOW["sequences"]["to_camp"])
        else:
            add(FLOW["sequences"]["burnt"])
        # 12/4에 추가한 이음 컷 · 자리별 변형: 맨 뒤 (새 그림은 프레임의 late로 번호가 뒤에 붙고, 나머지는 있는 그림을 같이 씀)
        for x in S["initial"]:
            for v in x.get("routes", {}).values():
                add(v)
        for t in S["tails"].values():
            add(t.get("burnt", []))
    for e in FLOW["endings"].values():
        for k in ("clips", "맥주", "drink"):
            add(e.get(k, []))
    seq = [c for c in seq if c in CUTS]
    # 나중에 추가한 컷(late)은 번호를 맨 뒤에 붙인다: 이미 만든 그림의 번호가 밀리지 않게
    late = [c for c in seq if CUTS[c].get("late")]
    # late 값이 작은 것부터 (True = 1). 더 나중에 추가한 컷은 2, 3 … 으로 적어 앞 번호를 지킨다
    return [c for c in seq if not CUTS[c].get("late")] + sorted(late, key=lambda c: int(CUTS[c]["late"]))


def light(cut):
    if cut["id"] in LIGHT_BY_CUT:
        return LIGHT_BY_CUT[cut["id"]]
    return "day" if any(str(s).startswith("CARDAY") for s in cut.get("show", [])) else cut["_scene"]


# 회색 렌더에 없는 손 · 팔을 장면 설명(힌트)이 직접 정하는 프레임: 기본 손 문장을 쓰지 않는다
HANDS_BY_FRAME = {
    "K0-1": "The only part of my body besides the sneaker toes is my right hand holding the phone from below: the thumb rests on the right edge of the phone and the fingers wrap around behind it, with a grey hoodie cuff at the wrist. My left hand is not in the picture. " + SLEEVE,
    "T-1b end": "No hands or body parts of my own are visible.",
    "K2h-1": "No hands or body parts of my own are visible.",
    # 12/6: 계산대로 가는 컷은 시선을 올려 카트 안이 안 보이게 (경로마다 카트 내용이 다름)
    "K1-1": "No hands or body parts of my own are visible. I am pushing my cart but looking ahead, not down: only the far end of the wire basket rises from the bottom edge of the frame, exactly as in image 1. The inside and floor of the basket, the groceries in it, its red handle and my hands are all below the frame and not in the picture. Do not draw a handle bar, hands, or anything inside the basket: no lettuce, no bag, no packs; through the wire mesh only the floor of the store shows.",
    "K2-1 start": "No hands or body parts of my own are visible. I am pushing my cart but looking ahead, not down: only the far end of the wire basket rises from the bottom edge of the frame, exactly as in image 1. The inside and floor of the basket, the groceries in it, its red handle and my hands are all below the frame and not in the picture. Do not draw a handle bar, hands, or anything inside the basket: no lettuce, no bag, no packs; through the wire mesh only the floor of the store shows.",
    "E4-0": ("My own two hands rest on my thighs just above the knees, one on each leg, seen from my own eyes: the forearms come in from the bottom "
             "corners of the frame in grey hoodie sleeves, bare hands, no rings and no watch. The right hand is caught mid-tap: its fingers are slightly raised and "
             "spread, about to drum on the thigh. The left hand lies flat. Five fingers on each hand."),
    "E4-3": ("My own two hands rest on my thighs close to my body, at the bottom of the frame: the forearms come in from the bottom corners in grey hoodie sleeves, "
             "bare hands, no rings and no watch; both lie flat and still. The third hand, on my right knee, is not mine: it is my friend's left hand on a bare forearm "
             "coming in from the right edge. Five fingers on each hand."),
    "K3-1b": "No hands or body parts of my own are visible: my arms hang at my sides below the frame and the shopping bag I carry is below the frame too. Do not draw a hand or a bag.",
    "K4-2 end": "The hands in the picture are exactly the two described above: my friend's hand in the navy padded sleeve and my own left hand in the grey sleeve. " + SLEEVE,
    "S0-1 start": None,
    "M5-1 end": "No hands or body parts of my own are visible. The cart stands in front of me and I see only the far part of its basket rising from the bottom edge of the frame, exactly as in image 1; its red handle and my hands are below the frame and not in the picture. Do not draw a handle bar or hands.",
    "K3-1 end": "No hands or body parts of my own are visible. The cart stands unattended at the bottom right exactly as in image 1: only the far part of its basket shows; its red handle is below the frame and not in the picture. Do not draw a handle bar or hands.",
    "M2-1 start": "No hands or body parts of my own are visible. The cart stands below me: only the far rim of its basket shows along the bottom edge of the frame; its red handle and my hands are below the frame and not in the picture.",
}


def hands(frame):
    """손과 카트 문장. cart: "front" = 밀고 있음, "front_start" · 좌표 = 세워 둠, "none" = 없음."""
    props = [it["prop"] for it in (frame.get("chest") or {}).get("items", [])] + [it.get("prop") for it in frame.get("held", [])]
    rest = any(it.get("prop") == "tongs" and it.get("rest") for it in frame.get("held", []))   # 집게를 옆에 들고 있음
    keys, lines = [], []
    for p in props:
        key = "phone" if str(p).startswith("phone_") else p
        if key in HAND and key not in keys:
            keys.append(key); lines.append(HAND_REST if rest and key == "tongs" else HAND_PHONE_LEFT if rest and key == "phone" else HAND[key])
    if keys == ["meat_a", "meat_b"]:
        lines = ["My left hand holds a pack of sliced pork belly and my right hand holds a pack of pork neck, side by side at chest height"]
    cart = frame.get("cart", "none")
    pushing = cart == "front"
    if pushing and not lines:
        lines.append("Both of my hands are closed fists wrapped over the red handle bar of the shopping cart from above, knuckles up, a shoulder's width apart, each well inside the end of the bar so that a piece of red bar shows outside each hand before the grey tube begins. If image 1 "
                     "shows the handle bar, my hands are on that bar; otherwise the bar and my hands lie along the very bottom edge of the frame")
    elif pushing and all(k in ONE_HAND for k in keys):
        lines.append("My left hand stays on the red handle bar of the shopping cart at the bottom edge of the frame")
    out = (" ".join(l + "." for l in lines) + " " + SLEEVE) if lines else "No hands or body parts are visible."
    if pushing:
        out += " " + CART_SHAPE + " " + CART_GOODS
    elif cart != "none":
        out += " If a shopping cart is visible in image 1, it stands unattended exactly there and no hands touch it. " + CART_SHAPE + " " + CART_GOODS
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
         "People are simplified low-poly figures, natural relaxed poses, mostly seen from the back or side; unless the scene description above says otherwise they have no facial features. "
         f"{HANDS_BY_FRAME.get(cut['id'] + ' ' + which) or HANDS_BY_FRAME.get(cut['id']) or hands(cut[which])} {TEXT_BY_CUT.get(cut['id'], TEXTS[L])}."
         + (" Image 2 is a rough colour sketch of the same frame: use it only to know the colour of each object (which products are terracotta, "
            "mustard, cream, navy, teal, sage or wine red) and where stains, labels and screens are; ignore its drawing style and its flat, bright lighting."
            if L == "mart" else
            " Image 2 is a rough colour sketch of the same frame: use it only to know which objects are dark, light, orange or red, and where "
            "stains, labels and screens are; ignore its drawing style."))
    if L == "camp":
        p += " If a tall curving ribbon rises above the grill, it is campfire smoke: draw it as soft translucent smoke."
        p += (" If barbecue tongs are in the picture, draw them exactly as long and in exactly the place they have in image 1: two long flat steel arms, "
              "and the rear third of the tongs is a thick black heat-proof grip, long enough for a whole hand to hold; never shorten the grip to a stub.")
        _fr = cut[which]
        if "PROP_tongs" in _fr.get("hide", []):   # 12/5: 집게는 손에 있음 (그릴 위에 없음)
            if any(it.get("prop") == "tongs" for it in _fr.get("held", [])):
                p += " Nothing but the meat lies on the grill: the only tongs in the picture are the ones in my right hand, and no second pair lies on the grate or the rim."
            else:
                p += " There are no tongs anywhere in this picture: nothing lies on the grill grate or its rim except what image 1 shows there, and no hand of mine holds tongs in view."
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
    if fr.get("pic"):   # 다른 프레임과 같은 그림이라고 적어 둔 프레임 (앞 컷의 끝 그림을 그대로 이어받는 이음 컷)
        return frame_key(*fr["pic"].rsplit(" ", 1))
    rnd = lambda v: [round(x, 3) for x in v] if isinstance(v, list) else v
    ch = fr.get("chest")
    if ch:
        ch = dict(ch); ch["items"] = [dict(it, prop="phone" if str(it["prop"]).startswith("phone_") else it["prop"]) for it in ch["items"]]
    key = {"scene": c["_scene"], "lens": fr.get("lens", c.get("lens")), "pos": rnd(fr.get("pos")), "target": rnd(fr.get("target")), "cart": fr.get("cart"),
           "chest": ch, "held": fr.get("held"), "hide": sorted(fr.get("hide", [])), "state": c.get("state", "pre"), "show": sorted(c.get("show", []))}
    if fr.get("clock"):   # 매장 시계 숫자가 다른 프레임 (시간이 지난 뒤)
        key["clock"] = fr["clock"]
    if fr.get("own"):   # 같은 화면이라도 그림 번호를 따로 유지 (번호가 밀리지 않게)
        key["own"] = fr["own"]
    return json.dumps(key, sort_keys=True, ensure_ascii=False)


def thumb(path, w=280):
    im = Image.open(path).convert("RGB"); im.thumbnail((w, w))
    b = io.BytesIO(); im.save(b, "JPEG", quality=72)
    return "data:image/jpeg;base64," + base64.b64encode(b.getvalue()).decode()


def build():
    order = used_order()
    frames, missing = [], []
    by_scene = {}
    # 프레임에 late가 있으면 번호를 맨 뒤에 붙인다 (이미 만든 그림의 번호가 밀리지 않게): 두 번째 바퀴에서 처리
    # late 값이 작은 프레임부터 한 바퀴씩. pic(다른 프레임과 같은 그림)은 맨 마지막 바퀴에서 그 그림에 붙임
    laps = [0] + sorted({int(CUTS[c][w].get("late", 0)) for c in order for w in ("start", "end")} - {0}) + ["pic"]
    for cid, lap in [(c, l) for l in laps for c in order]:
        cut = CUTS[cid]; sc = cut["_scene"]
        whiches = ["end"] if cut.get("kind") == "insert" else ["start", "end"]
        for w in whiches:
            if ("pic" if cut[w].get("pic") else int(cut[w].get("late", 0))) != lap:
                continue
            g = os.path.join(KF, sc, f"{cid}_{w}.png")
            if not os.path.exists(g):
                missing.append(f"{cid}_{w}"); continue
            s = frame_key(cid, w)
            hit = next((f for f in by_scene.get(sc, []) if f["_sig"] == s), None)
            if hit:
                hit["uses"].append(f"{cid} {w}"); continue
            if lap == "pic":
                raise SystemExit(f"{cid} {w}: pic이 가리키는 그림({cut[w]['pic']})이 없음")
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


# ── 12/7 마트 그림 다시 뽑기 작업표 ──────────────────────────────────────────────
# 마트를 캠핑장 색감으로 바꾸고 진열 상품을 다듬으면서 49장을 모두 다시 뽑는다. 장마다 방식이 셋 중 하나:
#   hub     = M01. 지금 그림에서 달라진 선반만 고침
#   render  = 렌더가 달라진 그림 (통로 선반이 보임). 회색 렌더 + 색 콘티 + 새 M01로 새로 뽑음
#   restyle = 렌더가 그대로인 그림. 지금 그림에 새 M01의 색 · 조명 · 마감만 입힘 (검수가 끝난 배치를 지킴)
# 어느 그림이 어느 방식인지는 Art/Renders/keyframes/mart_redo_1207.json (렌더 전후를 비교해 만듦)
REDO_JSON = os.path.join(KF, "mart_redo_1207.json")
REDO_HUB = ("Image 1 is a finished picture. Image 2 is an updated colour sketch of exactly the same view. Change only one thing in Image 1: "
            "the products standing on the shelf unit at the right edge of the frame. Replace them with the products Image 2 shows on those shelves, "
            "each on the shelf level and in the place it has in Image 2 (small sauce bottles, jars, tins and cartons in neat rows, and a small blank pale price tag on the "
            "front lip of each shelf), drawn in the rendering style, lighting and muted colours of Image 1: no letters, no logos, at most one plain label block per product. "
            "Everything else in Image 1 stays exactly as it is, pixel for pixel: the camera, the shelf unit itself, the left shelves with the lanterns and pink bags, "
            "the sampling booth and its staff member, the butcher counter and the butcher, the orange wall and three lamps, the clock reading 15:02, the 1+1 sign, "
            "the stack of cartons, the toy corner, the floor, the shopping cart with the bag of lettuce and both of my hands on the red handle. "
            "Do not brighten or recolour the picture. Same size and aspect ratio.")
REDO_RESTYLE = ("Redraw Image 1 so that it looks like it was shot in the same store, at the same moment, as Image 2.\n\n"
                "Image 1 is the layout. Keep its camera, framing and perspective, and keep every object, person, hand and piece of text exactly where it is and exactly as many as there are. "
                "Do not add, remove or move anything. Same aspect ratio.\n\n"
                "Take only the colours, lighting and surface finish from Image 2:\n"
                "- the same materials wherever the same thing appears: muted terracotta-orange wall and boxes, deep desaturated navy walls and ceiling, warm off-white shelves and packaging "
                "(nothing pure white), the same dark warm-grey floor, the same amber ceiling strips and pendant lamps\n"
                "- the same lighting: dim cool ambient with warm pools of light, soft gradients, soft contact shadows under shelves and products, a gentle glow around lamps\n"
                "- the same finish: slightly bevelled edges, soft shading, subtle matte texture\n"
                "If Image 1 is a close-up, light it the way that spot would look inside the store of Image 2.\n\n"
                "Do not copy any object or the composition from Image 2. Keep skin tones natural and food appetising. Text and numbers in Image 1 stay exactly as written; add no new text.\n\n"
                "This picture: ")
REDO_LINE = {   # 장별 한 줄 (지켜야 할 것)
    "M08": "The butcher counter seen from the front, the same orange wall and three pendant lamps as in Image 2. Keep every meat tray and its label, the butcher's pose, and the front edge of the cart. Raw meat stays fresh pink-red.",
    "M12": 'Looking up at the sale sign on its pole. Keep the orange starburst and "1+1" exactly, the toy shelf with bunting below, and the person at the lower right.',
    "M15": "An extreme close-up into the meat showcase. Keep every tray and exactly one small blank off-white label with an orange rectangle on each. The showcase is lit from inside, a little brighter than the store but warm, never pure white. Raw meat stays fresh pink-red, not brown.",
    "M19": "The ramen sampling booth, close up. Keep the black pot of orange-red broth with noodles, the ladle, the staff member in the orange shirt (no face), the small stand sign with the bowl icon, the stack of ramen packs and the paper cup.",
    "M25": "Toy boxes on a shelf, close up. Keep each box, its colour family (blue, red, orange, green, only more muted) and the toy in its window: rabbit, robot, brick house, red car.",
    "M27": "The top of the toy display. The grey plush cat with the red bow tie must stay exactly as it is. Keep the bear, the pink rabbit, the frog, the giant bricks, the bunting and the paw-print sign.",
    "M29": "A glass-door drink fridge, close up. The lit interior stays the brightest thing in the frame, but warm off-white. Keep every row of cans and bottles and the cans with the cat-face label.",
    "M46": "Looking straight down at the phone held in the right hand at waist height. Keep the phone exactly the same size and position, with a plain dark blank screen. Keep the shoes. The floor becomes the dark warm-grey floor of Image 2.",
}
REDO_LINE_ANY = "Keep every object, every hand and finger, every label and every number exactly as drawn in Image 1. Raw meat stays fresh pink-red, and anything lit from inside (a fridge, a showcase, a phone screen) stays the brightest thing in the frame but warm, never pure white."


def write_redo(frames):
    if not os.path.exists(REDO_JSON):
        return 0
    R = json.load(open(REDO_JSON, encoding="utf-8"))
    mode = {no: m for m in ("hub", "render", "restyle") for no in R.get(m, [])}
    first = set(R.get("video_start", []))
    E = html.escape
    fs = [f for f in frames if f["scene"] == "mart" and f["no"] in mode]
    fs.sort(key=lambda f: (f["no"] != "M01", f["no"]))
    hub = "Art/Renders/keyframes/mart/styled/M01_S1-1_end.png"
    name = {"hub": "허브: 선반만 고침", "render": "새로 뽑기 (렌더가 바뀜)", "restyle": "색감만 입히기 (렌더 그대로)"}
    css = """*{box-sizing:border-box}body{margin:0;font:14px/1.5 'Pretendard','Malgun Gothic',sans-serif;background:#F4F2EE;color:#1E2129}
    header{background:#0B0D14;color:#F4F2EE;padding:24px 18px}header h1{margin:0 0 6px;font-size:22px}header p{margin:2px 0;opacity:.8}
    main{max-width:1180px;margin:0 auto;padding:16px}.box{background:#fff;border-radius:10px;padding:14px 18px;margin:12px 0}
    .card{background:#fff;border-radius:10px;margin:10px 0;display:grid;grid-template-columns:300px 1fr;overflow:hidden}.card.done{opacity:.45}
    .pic{background:#0B0D14;padding:8px;color:#cfd2d8;font-size:12px}.pic img{width:100%;border-radius:5px;display:block;margin-bottom:6px}
    .body{padding:10px 14px}.no{font-size:18px;font-weight:800;margin-right:8px}.chip{display:inline-block;border-radius:999px;padding:0 9px;font-size:12px;background:#E7EAF2;margin:0 4px 2px 0}
    .hub{background:#FBE1D8;color:#9A3412}.render{background:#DCE6F7;color:#1D3F7A}.restyle{background:#DCEBDD;color:#1F5A2A}.first{background:#0B0D14;color:#fff}
    ol{margin:4px 0 6px 18px;padding:0}code{background:#F1EFEA;padding:1px 5px;border-radius:4px;font-size:12px}
    textarea{width:100%;height:92px;font:12px/1.45 Consolas,monospace;border:1px solid #DDD9D2;border-radius:6px;padding:6px}
    button{border:0;background:#0B0D14;color:#fff;border-radius:6px;padding:4px 10px;cursor:pointer;margin-right:6px}label{cursor:pointer}
    @media(max-width:760px){.card{grid-template-columns:1fr}}"""
    cnt = {m: sum(1 for f in fs if mode[f["no"]] == m) for m in name}
    h = [f"<!doctype html><html lang=ko><meta charset=utf-8><meta name=viewport content='width=device-width,initial-scale=1'><title>마트 그림 다시 뽑기 (12/7)</title><style>{css}</style>",
         "<header><h1>마트 그림 다시 뽑기 (12/7)</h1>",
         f"<p>캠핑장 색감 + 다듬은 진열 상품. 전체 {len(fs)}장: 허브 {cnt['hub']} · 새로 뽑기 {cnt['render']} · 색감만 입히기 {cnt['restyle']}</p></header><main>",
         "<div class=box><b>순서와 규칙</b><ol>"
         "<li><b>M01을 가장 먼저.</b> 나머지 모든 그림에 새 M01을 기준 그림으로 붙임. M01이 채택되기 전에는 다른 그림을 뽑지 않음</li>"
         "<li>그다음은 번호 순서. <span class='chip first'>영상 시작 그림</span>은 영상 모델에 직접 들어가므로 먼저 뽑아도 됨</li>"
         "<li>첨부는 <b>적힌 순서대로</b>. 모델: GPT Image · 품질 high · 16:9 · 가로 1920 이상</li>"
         "<li><span class='chip render'>새로 뽑기</span>의 끝 그림은 같은 컷의 시작 그림이 새로 채택된 뒤에 뽑음 (첨부 4번이 그 그림)</li>"
         "<li>결과는 적힌 이름으로 <code>Art/Concept/style_test/</code>에 저장. 확대 검수 → 예전 그림 백업 → 채택 → FigJam 갱신은 Claude가 함</li></ol></div>"]
    for f in fs:
        m = mode[f["no"]]
        conti = f"Art/Renders/conti/{f['cut']}_{f['which']}.png"
        if m == "hub":
            att, pr, show = [f["save"], conti], REDO_HUB, conti
        elif m == "render":
            att, pr, show = f["attach"], f["prompt"], conti
        else:
            att, pr, show = [f["save"], hub], REDO_RESTYLE + REDO_LINE.get(f["no"], REDO_LINE_ANY), f["save"]
        save = f"Art/Concept/style_test/{f['no']}_1207.png"
        chips = f"<span class='chip {m}'>{name[m]}</span>" + ("<span class='chip first'>영상 시작 그림</span>" if f["no"] in first else "")
        uses = " ".join(f"<span class=chip>{E(u)}</span>" for u in f["uses"])
        li = "".join(f"<li><code>{E(a)}</code></li>" for a in att)
        sp = os.path.join(ROOT, show)
        img = f"<img src='{thumb(sp, 300)}'>" if os.path.exists(sp) else ""
        h.append(f"<div class=card id={f['no']}><div class=pic>{img}{E(f['title'][:60])}</div><div class=body>"
                 f"<div><span class=no>{f['no']}</span>{chips}<label><input type=checkbox data-k={f['no']}> 뽑아서 넣음</label></div>"
                 f"<div>쓰는 곳: {uses}</div><div>첨부</div><ol>{li}</ol><div>저장: <code>{E(save)}</code></div>"
                 f"<textarea readonly>{E(pr)}</textarea><button onclick='navigator.clipboard.writeText(this.previousElementSibling.value)'>프롬프트 복사</button></div></div>")
    h.append("""<script>document.querySelectorAll('input[data-k]').forEach(c=>{const k='redo1207_'+c.dataset.k;try{c.checked=localStorage.getItem(k)==='1'}catch(e){}
    const card=c.closest('.card');card.classList.toggle('done',c.checked);c.onchange=()=>{try{localStorage.setItem(k,c.checked?'1':'0')}catch(e){}card.classList.toggle('done',c.checked)}})</script></main></html>""")
    open(os.path.join(KF, "mart_redo_1207.html"), "w", encoding="utf-8").write("".join(h))
    return len(fs)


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
    print("redo sheet", write_redo(fr))
