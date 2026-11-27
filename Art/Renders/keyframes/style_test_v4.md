# 스타일 시험 v4 — 나머지 레퍼런스 방향 세 가지 (허브 두 장씩, 총 6장)

11/27. 저폴리 방향(A)은 마트 v3 · 캠핑 v2로 한 번 봤음. 같은 허브 두 장을 다른 세 방향(B · C · D)으로도 뽑아 나란히 비교한다.
고른 방향의 두 장을 스타일 기준으로 고정하고, 그 뒤에 작업표(`manifest.html`) 101장의 프롬프트와 첨부를 일괄로 바꾼다.

## 방향 네 가지

| 기호 | 이름 | 출발점이 된 레퍼런스 | 한 줄 특징 | 상태 |
|---|---|---|---|---|
| A | 저폴리 색 면 | 게임 Virginia | 3D 저폴리, 물건마다 몇 개의 색 면, 부드러운 빛 | 뽑음 (`M01_S1-1_end_v3.png`, `C01_C0-2_end_v2.png`) |
| B | 그레인 누아르 | Karolis Strautniekas, 보드의 2D 레퍼런스 3장 | 2D 평면, 딱 떨어지는 빛의 도형, 그림자 경계에 모래알 그레인 | 이번에 뽑음 |
| C | 색판 인쇄 | Tom Haugomat | 2D 평면, 잉크 다섯 색만, 넓은 여백, 종이 질감 | 이번에 뽑음 |
| D | 평면 도형 무대 | 게임 Kentucky Route Zero | 색 한 장짜리 다각형, 사람은 실루엣, 빛이 원뿔 모양으로 보임 | 이번에 뽑음 |

## 공통 규칙
- **프롬프트에 작가 · 게임 이름을 넣지 않는다.** 이름 대신 그 그림의 특징을 글로 적었음 (이름을 넣으면 모델이 거절하거나 무시하는 일이 잦고, 남의 그림체 복제가 아니라 우리 기준 이미지를 만드는 것이 목적).
- 첨부는 두 장만, 이 순서로: 1 = 회색 렌더, 2 = 같은 프레임의 색 콘티. **앞에서 뽑은 A 결과는 붙이지 않는다** (붙이면 저폴리 3D로 끌려감).
- 마트는 세 방향 모두 **영업 중인 낮의 밝은 매장**, 천장(위쪽 1/4)만 짙은 남색. 캠핑은 밤, 빛은 광원 주변에만.
- 설정은 앞과 같음: 고품질 · 16:9 · 가능한 한 큰 크기.
- 저장 이름: `{프레임}_B.png`, `_C.png`, `_D.png`.

마트 첨부: `Art/Renders/keyframes/mart/S1-1_end.png`, `Art/Renders/conti/S1-1_end.png`
캠핑 첨부: `Art/Renders/keyframes/camp/C0-2_end.png`, `Art/Renders/conti/C0-2_end.png`

---

## B. 그레인 누아르

### B-마트
저장: `Art/Renders/keyframes/mart/styled/M01_S1-1_end_B.png`

```
Image 1 is a grey 3D render of my scene from a first-person camera. Keep its exact camera angle, perspective, composition, and the position, size and shape of every object. Redraw it as a flat 2D editorial illustration with a quiet film-noir mood: no outlines and no line art; every object is built from flat shapes in only two or three tones and is read by its silhouette. Light never fades in smooth gradients: it falls in crisp, hard-edged geometric shapes (wedges, trapezoids, bands), and the edges of the shadow shapes break up into fine sandy grain, like airbrushed speckle or risograph print grain. The same fine grain sits lightly over the whole image. No surface textures, no reflections on the floor, no small printed details on the packages. It is mid-afternoon inside a large supermarket that is open and busy, so the picture is light overall: the floor is one large pale warm-grey shape, the shelves and counters are off-white and light grey under cool white ceiling strips, and every product is visible as a simple block. Shadows under the shelves and beside the carton stack are flat slate-blue shapes with grainy edges, never black. Only the ceiling in the top quarter of the frame is a single deep navy mass, crossed by long white light strips. Each of the three lamps above the butcher counter casts a hard-edged trapezoid of warm amber light onto the counter and the wall behind it. Limited palette: deep navy, slate blue, light grey and off-white, with orange only on the packaging labels and in the amber counter light, and a dull red for the meat. People are small flat figures seen from the back or side, with no facial features. Both of my hands grip the red shopping cart handle at the bottom edge of the frame: flat shapes in one skin tone and one shadow tone, five fingers each, grey hoodie sleeves, no outlines, not cartoonish. Image 2 is a rough colour sketch of the same frame: use it only to know which objects are dark, light, orange or red, and ignore its drawing style. No readable text except the clock "15:02" and the "1+1" sign. Widescreen 16:9.
```

### B-캠핑
저장: `Art/Renders/keyframes/camp/styled/C01_C0-2_end_B.png`

```
Image 1 is a grey 3D render of my scene from a first-person camera. Keep its exact camera angle, perspective, composition, and the position, size and shape of every object. Redraw it as a flat 2D editorial illustration with a quiet film-noir mood: no outlines and no line art; every object is built from flat shapes in only two or three tones and is read by its silhouette. Light never fades in smooth gradients: it falls in crisp, hard-edged geometric shapes (wedges, discs, bands), and where light meets darkness the edge breaks up into fine sandy grain, like airbrushed speckle or risograph print grain. The same fine grain sits lightly over the whole image. No surface textures and no small details. It is night at a campsite: more than half of the frame is a near-black mass of deep navy and indigo, and the sky and trees in the top quarter are the darkest part. Warm amber light exists only as clear shapes around the campfire, the hanging lantern, the string lights and the two glowing tents; objects near them show one lit amber side and one dark side, and everything else is a dark silhouette. Limited palette: near-black navy, indigo, slate blue, a little off-white, warm amber, and a dull red for the meat on the grill. The tall curving ribbon above the grill is campfire smoke: draw it as a pale column of grainy speckles that thins out as it rises. People are flat figures seen from the back or side, with no facial features. No hands or body parts of the viewer are visible. Image 2 is a rough colour sketch of the same frame: use it only to know which objects are dark, light, orange or red, and ignore its drawing style. No readable text. Widescreen 16:9.
```

---

## C. 색판 인쇄

### C-마트
저장: `Art/Renders/keyframes/mart/styled/M01_S1-1_end_C.png`

```
Image 1 is a grey 3D render of my scene from a first-person camera. Keep its exact camera angle, perspective, composition, and the position, size and shape of every object. Redraw it as a hand-pulled screen-print poster illustration, printed in only five flat ink colours: off-white paper, slate blue, deep navy, warm orange and a dull brick red. No outlines, no line art, no gradients and no shading inside a shape: light and shadow are simply two neighbouring flat colours with a clean cut edge. Shapes are large and simplified, small details are left out, and there are generous calm areas of a single colour. The ink is matte and slightly uneven on soft paper with a visible paper texture, and a few edges are very slightly misregistered. No reflections on the floor and no printed details on the packages. It is mid-afternoon inside a large supermarket that is open and busy, so the picture is light overall: the floor is bare off-white paper, the shelves and counters are off-white and pale slate blue, and the products are plain blocks of slate blue or orange. Shadows are flat slate blue, never black. Only the ceiling in the top quarter of the frame is solid deep navy, crossed by long off-white light strips. The lit wall behind the butcher counter is a flat pale orange panel under three small hanging lamps, and the meat in the counter is a row of brick red shapes. People are small simplified figures seen from the back or side, with no facial features. Both of my hands grip the red shopping cart handle at the bottom edge of the frame: flat shapes in one skin tone and one shadow tone, five fingers each, slate-grey hoodie sleeves, no outlines, not cartoonish. Image 2 is a rough colour sketch of the same frame: use it only to know which objects are dark, light, orange or red, and ignore its drawing style. No readable text except the clock "15:02" and the "1+1" sign. Widescreen 16:9.
```

### C-캠핑
저장: `Art/Renders/keyframes/camp/styled/C01_C0-2_end_C.png`

```
Image 1 is a grey 3D render of my scene from a first-person camera. Keep its exact camera angle, perspective, composition, and the position, size and shape of every object. Redraw it as a hand-pulled screen-print poster illustration, printed in only five flat ink colours: off-white paper, slate blue, deep navy, warm orange and a dull brick red. No outlines, no line art, no gradients and no shading inside a shape: light and shadow are simply two neighbouring flat colours with a clean cut edge. Shapes are large and simplified, small details are left out, and there are generous calm areas of a single colour. The ink is matte and slightly uneven on soft paper with a visible paper texture, and a few edges are very slightly misregistered. It is night at a campsite: deep navy ink covers most of the frame, the sky and trees in the top quarter are solid navy, and unlit objects are slate blue shapes on navy. Off-white is used only for surfaces touched by light (the underside of the tarp, the plates and cups, the lit side of the chairs), and warm orange only for the campfire, the hanging lantern, the dots of the string lights, the two glowing tents and the pools of light on the ground around them. The meat on the grill is brick red. The tall curving ribbon above the grill is campfire smoke: draw it as one pale slate-blue flat shape that tapers as it rises. People are simplified figures seen from the back or side, with no facial features. No hands or body parts of the viewer are visible. Image 2 is a rough colour sketch of the same frame: use it only to know which objects are dark, light, orange or red, and ignore its drawing style. No readable text. Widescreen 16:9.
```

---

## D. 평면 도형 무대

### D-마트
저장: `Art/Renders/keyframes/mart/styled/M01_S1-1_end_D.png`

```
Image 1 is a grey 3D render of my scene from a first-person camera. Keep its exact camera angle, perspective, composition, and the position, size and shape of every object. Redraw it as a flat-shaded geometric scene that looks like a minimalist stage set in a vector-art adventure game: every surface is a single flat colour polygon with crisp straight edges; no outlines, no textures, no gradients on objects, no reflections on the floor and no printed details on the packages. Thin precise lines appear only where the structure itself is thin: shelf edges, lamp cords, sign poles and the wire of the shopping cart. People are small flat single-colour silhouettes in dark slate with no interior detail and no faces, seen from the back or side. Light is drawn as a shape: each lamp casts a visible, faint, soft-edged cone of light through the air and a flat pool of light on the surface below it. The mood is quiet and theatrical. It is mid-afternoon inside a large supermarket that is open and busy, so the picture is light overall: the floor is a flat pale grey, the shelves and counters are flat off-white and light grey-blue, and every product is a plain block. Shadows are flat pale slate blue, never black. Only the ceiling in the top quarter of the frame is flat deep navy, crossed by long white light strips. The three lamps above the butcher counter cast warm amber cones onto the counter. Palette: a cool range of grey-blues from off-white to deep navy, with warm accents only in the orange packaging labels, the amber counter light and the dull red meat. Both of my hands grip the red shopping cart handle at the bottom edge of the frame: flat shapes in one skin tone and one shadow tone, five fingers each, grey hoodie sleeves, no outlines, not cartoonish. Image 2 is a rough colour sketch of the same frame: use it only to know which objects are dark, light, orange or red, and ignore its drawing style. No readable text except the clock "15:02" and the "1+1" sign. Widescreen 16:9.
```

### D-캠핑
저장: `Art/Renders/keyframes/camp/styled/C01_C0-2_end_D.png`

```
Image 1 is a grey 3D render of my scene from a first-person camera. Keep its exact camera angle, perspective, composition, and the position, size and shape of every object. Redraw it as a flat-shaded geometric scene that looks like a minimalist stage set in a vector-art adventure game: every surface is a single flat colour polygon with crisp straight edges; no outlines, no textures, no gradients on objects and no small details. Thin precise lines appear only where the structure itself is thin: tent poles, guy ropes, the string-light cable, chair frames and the bars of the grill. People are flat single-colour silhouettes in dark slate with no interior detail and no faces, seen from the back or side. Light is drawn as a shape: each light source casts a visible, faint, soft-edged cone or halo of light through the dark air and a flat pool of light on the ground below it. The mood is quiet and theatrical. It is night at a campsite: most of the frame is flat near-black navy, the sky and trees in the top quarter are the darkest part, and unlit objects are only a slightly lighter slate blue than the darkness around them. Warm amber appears only at the campfire (a few flat flame shapes), the hanging lantern, the small dots of the string lights and the two tents, which glow as flat amber shapes. Surfaces facing a light are a flat warm tone; everything else stays cool. The meat on the grill is dull red. The tall curving ribbon above the grill is campfire smoke: draw it as a faint translucent pale wisp that thins out as it rises. No hands or body parts of the viewer are visible. Image 2 is a rough colour sketch of the same frame: use it only to know which objects are dark, light, orange or red, and ignore its drawing style. No readable text. Widescreen 16:9.
```

---

## 받으면 볼 것

A까지 넣어 방향별로 마트 · 캠핑 두 장씩, 네 줄로 나란히 놓고 본다.

1. 마트가 한눈에 영업 중인 낮의 매장으로 보이는가 (B · D는 원래 어두운 그림체라 여기서 갈릴 가능성이 큼)
2. 위쪽 1/4이 어두운가 (떨어진 생각 문장이 내려앉는 자리)
3. 마트와 캠핑이 한 작품으로 보이는가
4. 카메라와 물건 위치가 회색 렌더와 같은가 (2D 방향은 원근이 틀어지기 쉬움)
5. 손이 만화처럼 보이지 않는가, 얼굴이 생기지 않았는가
6. 위 화면의 입자 글자와 어울리는가

## 고르기 전에 알아 둘 점
- **그레인(B)과 종이 질감(C)은 영상에서 문제가 될 수 있음.** 시작 프레임과 끝 프레임의 알갱이 위치가 서로 달라, 영상 모델이 그 사이를 이으면서 알갱이가 흐르거나 뭉개질 수 있음. B나 C로 정하면 본 제작 키프레임은 알갱이 없이 뽑고, 그레인은 영상 후처리(ffmpeg)나 Unity에서 한 번에 얹는 쪽을 권함. 이번 시험에서는 느낌을 보려고 넣어 둠.
- **2D 방향(B · C · D)은 카메라가 움직이는 컷에서 입체감이 흔들릴 수 있음.** 고른 뒤 카메라가 가장 많이 움직이는 컷 하나로 영상 시험을 먼저 해 본다.
- 앞 결과물의 실제 크기는 1672×941이었음. 본 제작 키프레임은 가로 1920 이상이 필요하므로, 방향을 정한 뒤에는 크기를 고를 수 있는 경로(Higgsfield의 GPT Image 2.6 · 2K)로 뽑는다.

---

## v5 (11/27): A로 좁힘 — 마트만 다시, 대비와 색을 캠핑 수준으로

A(저폴리 색 면)로 가는 쪽으로 기울었음. 다만 마트 v3는 캠핑 v2에 비해 색과 대비가 약해 밋밋함.
원인: v3 프롬프트가 "고르게 밝게, 하이키, 그림자는 옅게"라고 써서 명암 폭이 좁아졌음 (평균 밝기 v2 = 64 너무 어두움, v3 = 156 밋밋함).
이번에는 **밝은 매장인 것은 지키되 빛에 방향과 온도 차를 준다**: 형광등 빛이 바닥에 띠로 떨어지고, 앞쪽 선반은 반쯤 그늘, 정육 코너가 가장 밝고 따뜻함.

첨부 (이 순서로 네 장):
1 = `Art/Renders/keyframes/mart/S1-1_end.png` (회색 렌더)
2 = `Art/Renders/conti/S1-1_end.png` (색 콘티)
3 = `Art/Renders/keyframes/mart/styled/M01_S1-1_end_v3.png` (밝지만 밋밋한 결과)
4 = `Art/Renders/keyframes/mart/styled/M01_S1-1_end_v2.png` (너무 어두운 결과)

저장: `Art/Renders/keyframes/mart/styled/M01_S1-1_end_v5.png`

```
Image 1 is a grey 3D render of my scene from a first-person camera. Keep its exact camera angle, composition, and the position, size and shape of every object, including the size and position of the shopping cart. Render it as a stylized low-poly 3D scene with the look of a cinematic indie adventure game: simple faceted geometry, each object shaded with only a few broad blocks of colour, semi-flat shading with soft gradients coming from the lights, no outlines, no line art, no surface textures, no reflections on the floor, no small printed details on the packages. Images 3 and 4 are two earlier attempts in exactly the right rendering style. Image 3 is lit too evenly: it is bright but flat, with weak colour and almost no contrast. Image 4 is far too dark, like a closed store at night. Make the new image land halfway between them: an open, busy supermarket in mid-afternoon that still reads at a glance as a lit store, but with cinematic, directional lighting and a full tonal range from deep navy to bright warm highlights. The cool white ceiling strips throw distinct pools of light down the aisle floor, with darker bands of floor between them. The shelf units in the left and right foreground are in half shadow: their top shelves and front edges catch the light, while their lower shelves and the sides facing away fall into deep slate blue, so they frame the picture darkly. The butcher counter in the centre is the brightest and warmest place in the frame: its three hanging lamps pour strong amber light over the counter and the wall behind it, and that warm light spills forward onto the floor, in clear contrast with the cool blue-white light in the rest of the store. The ceiling at the top of the frame is deep navy, almost black between the light strips. Shadows are deep slate blue with clear shapes: not black, but not pale either. Colours are richer than in image 3 while staying slightly muted: saturated orange on the packaging labels and the carton stack, a clear red cart handle, deep red meat and warm amber light, set against navy, slate blue and off-white. People are small simplified low-poly figures seen from the back or side, with no facial features. Both of my hands grip the red shopping cart handle at the bottom edge of the frame: simple low-poly hands with a flat skin tone and grey hoodie sleeves, no outlines, not cartoonish. Image 2 is a rough colour sketch of the same frame: use it only to know which objects are dark, light, orange or red, and ignore its drawing style. No readable text except the clock "15:02" and the "1+1" sign. Widescreen 16:9, like a film still.
```

받으면 볼 것: 한눈에 영업 중인 매장으로 보이는가 / 정육 코너의 따뜻한 빛과 나머지의 차가운 빛이 뚜렷이 갈리는가 / 가장 어두운 곳과 가장 밝은 곳의 차이가 캠핑 v2만큼 나는가 / 캠핑 v2와 나란히 놓았을 때 같은 작품인가 / 카트 크기와 위치가 회색 렌더와 같은가.

---

## v6 (11/27): 마트 다시 — v5의 색과 대비는 두고 바닥과 선반을 밝게

v5 결과: 따뜻한 정육 코너와 차가운 통로의 대비, 진한 색은 좋음. 하지만 바닥과 선반이 남색으로 내려가 여전히 마트치고 어두움 (평균 밝기 v3 = 156, v5 = 91).
v5를 후보정으로 밝혀 봤지만(`M01_S1-1_end_v5_bright1.png`, `_bright2.png`, 비교 시트 `style_compare_mart_v6.jpg`) 바닥이 파란 채로 남아 해결되지 않음. **문제는 밝기 수치보다 바닥 색**이므로 다시 뽑는다.
원인: v5 프롬프트가 "v2와 v3의 중간"이라고 해서 모델이 방 전체를 어둡게 만들었고, "바닥에 어두운 띠", "선반은 반쯤 그늘"이라는 문장도 같은 방향으로 밀었음.
이번에는 **방은 밝게 두고, 대비는 색(따뜻함과 차가움)과 작고 또렷한 그림자로만** 만든다.

첨부 (이 순서로 네 장):
1 = `Art/Renders/keyframes/mart/S1-1_end.png` (회색 렌더)
2 = `Art/Renders/conti/S1-1_end.png` (색 콘티)
3 = `Art/Renders/keyframes/mart/styled/M01_S1-1_end_v3.png` (바닥 · 선반의 밝기는 이것)
4 = `Art/Renders/keyframes/mart/styled/M01_S1-1_end_v5.png` (색의 진하기와 정육 코너의 빛은 이것)

저장: `Art/Renders/keyframes/mart/styled/M01_S1-1_end_v6.png`

```
Image 1 is a grey 3D render of my scene from a first-person camera. Keep its exact camera angle, composition, and the position, size and shape of every object, including the size and position of the shopping cart. Render it as a stylized low-poly 3D scene with the look of a cinematic indie adventure game: simple faceted geometry, each object shaded with only a few broad blocks of colour, semi-flat shading with soft gradients coming from the lights, no outlines, no line art, no surface textures, no reflections on the floor, no small printed details on the packages. Images 3 and 4 are two earlier attempts in exactly the right rendering style. Image 4 has the right colour: the saturated orange, the glowing amber butcher counter and the clear contrast between warm and cool light. But its room is too dark: the floor and shelves have turned navy blue, so it looks like a store after closing time. Image 3 has the right brightness for the floor, shelves and walls, but its colours are weak and flat. Combine them: take the brightness of the floor, shelves and walls from image 3, and the richness of colour and the warm counter glow from image 4. This is a real supermarket in the middle of the afternoon with every light switched on. The floor is light: a pale warm grey, almost off-white where the ceiling lights hit it. The floor must never be blue, navy or dark. The shelf units, the counters and the checkout desk are off-white and light grey. About two thirds of the picture is light in tone. The contrast comes from colour and from small crisp shadows, not from darkening the room: clear slate-blue shadows directly under each shelf, under the counters, beside the carton stack and under the cart; dark navy product blocks with saturated orange labels that stand out against the pale shelves; and the deep navy ceiling at the top of the frame with bright white light strips. The butcher counter is the warmest place in the frame: its three hanging lamps wash the wall behind it in strong amber and lay a soft warm pool of light on the pale floor in front of it, in clear contrast with the cool white light of the aisles. Colours are as rich as in image 4: saturated orange on the labels and the carton stack, a clear red cart handle, deep red meat. People are small simplified low-poly figures seen from the back or side, with no facial features. Both of my hands grip the red shopping cart handle at the bottom edge of the frame: simple low-poly hands with a flat skin tone and grey hoodie sleeves, no outlines, not cartoonish. Image 2 is a rough colour sketch of the same frame: use it only to know which objects are dark, light, orange or red, and ignore its drawing style. No readable text except the clock "15:02" and the "1+1" sign. Widescreen 16:9, like a film still.
```

받으면 볼 것: 바닥이 밝은 회색인가 (파랗거나 어둡지 않은가) / 한눈에 영업 중인 낮의 마트인가 / v5의 진한 주황과 정육 코너의 따뜻한 빛이 남았는가 / v3처럼 밋밋해지지 않았는가 / 캠핑 v2와 같은 작품으로 보이는가. 평균 밝기는 120~140쯤이 목표.

---

## v7 (11/27): v6의 조명 + v3의 카트 (다시 뽑지 않고 합성)

v6 결과: 밝기와 색은 원하는 대로 나옴 (평균 밝기 147). 하지만 카트가 망가짐: 손이 손잡이가 아니라 바구니 테두리를 잡고, 손잡이 막대가 손 위에 따로 떠 있음. 카트가 멀쩡한 것은 v3뿐.
다시 뽑으면 다른 곳이 또 바뀔 수 있어, **v6에 v3의 카트 · 손 · 소매만 옮겨 붙임** → `mart/styled/M01_S1-1_end_v7.png`.
두 그림의 카트 자리가 거의 같아 그대로 겹쳤고, 옮긴 조각은 주변 바닥 색이 v6과 같아지도록 위아래로 색을 맞춘 뒤 경계를 부드럽게 섞었음.

---

## v8 (11/27): 카트 구조 고치기 — B의 카트가 맞는 모양

v7(카트 합성)은 무효: v3와 v6의 카트가 같은 모양이라 달라진 것이 없었음. 맞는 카트는 **B(`M01_S1-1_end_B.png`)의 것**.
A 계열(v2~v6)의 잘못: 회색 렌더에 보이는 **바구니의 먼 쪽 테두리**를 모델이 손잡이로 읽어, 빨간 막대와 두 손을 거기에 붙였음. 그래서 바구니가 울타리처럼 서 있고 손이 카트 반대편을 잡은 모양이 됨.
B가 맞는 이유: 먼 쪽 테두리는 가는 철망 테두리(양 모서리에 빨간 마개)로 두고, **빨간 손잡이는 내 몸 쪽, 화면 맨 아래**에 따로 있으며 두 주먹이 그 막대를 위에서 감싸 쥠. 바구니는 먼 테두리에서 내 쪽으로 오며 넓어짐.
그림체가 달라 B의 카트를 그대로 붙일 수는 없으므로, v6을 그대로 두고 카트와 손만 고쳐 다시 뽑는다.

첨부 (이 순서로 세 장):
1 = `Art/Renders/keyframes/mart/styled/M01_S1-1_end_v6.png` (그대로 둘 그림: 조명 · 색 · 그림체)
2 = `Art/Renders/keyframes/mart/styled/M01_S1-1_end_B.png` (카트 구조와 손 위치만 참고)
3 = `Art/Renders/keyframes/mart/S1-1_end.png` (회색 렌더: 바구니의 실제 위치와 모양)

저장: `Art/Renders/keyframes/mart/styled/M01_S1-1_end_v8.png`

```
Recreate image 1 exactly: the same low-poly 3D rendering style, the same camera, lighting, colours and every object in the store. Change only one thing: the shopping cart and my hands at the bottom of the frame, because the cart in image 1 is built wrongly. In image 1 the red bar and the hands sit on the far end of the basket, so the basket stands up like a fence; that is wrong. Rebuild the cart with the structure shown in image 2 and in the grey render (image 3): the cart is seen from behind and slightly above, the way the person pushing it sees it. The far end of the wire basket is a thin grey wire rim, at the same place where the red bar is now in image 1, with a small red plastic cap on each of its two far corners. This far rim is not the handle and nobody touches it. From those two far corners the side walls of the basket run toward me and spread wider apart, leaving the frame at the bottom, so I look down into the open basket: its wire floor and the grey-green fold-down child seat are visible inside. The handle is a separate thick red horizontal bar at the near end of the cart, closest to me, lying across the very bottom of the frame in front of the basket. Both of my hands are closed fists wrapped over this near red bar from above, knuckles up, thumbs underneath, one near each end of the bar, with grey hoodie sleeves coming in from the bottom corners of the frame. Use image 2 only for the structure of the cart and the position of the hands; do not copy its flat grainy drawing style. Render the cart and hands in the same low-poly style as the rest of image 1: simple faceted shapes, flat skin tone, no outlines, not cartoonish. Make the basket wires a medium grey so that they read clearly against the pale floor. Do not change anything else in image 1. No readable text except the clock "15:02" and the "1+1" sign. Widescreen 16:9.
```

받으면 볼 것: 빨간 손잡이가 화면 맨 아래(내 쪽)에 있고 두 주먹이 그 위를 쥐고 있는가 / 바구니의 먼 테두리는 가는 철망이고 아무도 잡지 않는가 / 바구니가 내 쪽으로 오며 넓어지고 안이 들여다보이는가 / 철망이 바닥에 묻히지 않는가 / 카트 말고 다른 곳(조명, 색, 선반, 사람)이 v6과 같은가.

## 캠핑 허브 v3 (11/27): 민수 자세와 옆 사이트 가족

이미지 생성 전 구도 점검에서 고친 두 가지를 허브에도 반영한다. 그림체 · 조명 · 색은 v2를 그대로 둔다.
- **민수(왼쪽 조리대 앞 남자):** 서서 일하는 자세 → 상체와 고개를 숙이고 조리대 위의 열린 상자 속을 두 손으로 뒤적이는 자세. 꼬리 생각 "민수 뭐 찾는 것 같은데 저건가? 내가 갖다줘야겠다"가 허브에서 성립하도록. 초록 상자는 아래 선반에서 조리대 위로 올라왔고 날개 두 장이 위로 젖혀져 있음. 도마는 아래 선반으로 내려감.
- **옆 사이트 가족:** 사람이 없던 옆 사이트에 캠핑객을 세움. 가까운 사이트(장작 더미 뒤, 파란 옷 친구 옆)에 초록 윗옷의 여자 어른과 빨간 윗옷의 여자아이, 먼 사이트에 엄마 · 아빠 · 남자아이. 모두 뒷모습이나 옆모습. 먼 사이트 랜턴에 불빛을 넣음. "다른 가족들도 많이 왔네", "우리 가족도 나중에"가 성립하도록.

첨부 (이 순서로 세 장):
1 = `Art/Renders/keyframes/camp/styled/C01_C0-2_end_v2.png` (그대로 둘 그림: 조명 · 색 · 그림체)
2 = `Art/Renders/keyframes/camp/C0-2_end.png` (새 회색 렌더: 민수 자세, 상자, 옆 사이트 사람의 위치와 크기)
3 = `Art/Renders/conti/C0-2_end.png` (새 색 콘티: 옆 사이트 사람의 옷 색)

저장: `Art/Renders/keyframes/camp/styled/C01_C0-2_end_v3.png` (받고 나서 확인되면 `C01_C0-2_end.png`로 복사하고 작업표의 `HUB_LOCKED`를 v3로)

```
Recreate image 1 exactly: the same low-poly 3D rendering style, the same camera, the same night lighting, colours and every object at our campsite. Change only two things, following the grey render (image 2) for their exact position, size and pose. First, the man in the blue-grey shirt at the far left, standing at the small prep table in front of the glowing tent: he is no longer standing upright. He now leans forward over the table with his back and head bowed, looking down into an open olive-green box that sits on top of the prep table, and both of his hands are inside the box, rummaging through it as if he is searching for something. The box has two cardboard flaps standing up from its long edges. The lower shelf of the prep table now holds only a small cutting board. Second, the neighbouring campsites in the background are no longer empty: add other campers there as small figures seen from behind or from the side, exactly where image 2 shows them. Behind the firewood stack, next to the man in the blue shirt, stand a woman in a muted green top and a small girl in a muted red top. Further away on the right, at the next campsite with its small lantern, stand a mother, a father and a small boy. They are dim, quiet silhouettes lit only softly by their own lanterns and by the glow of their tents, with no facial features, and they must stay small and in the background so the campfire and our table remain the focus. Use image 3 only to know the colours of their clothes. Do not change anything else in image 1: not the grill, the meat, the table, the woman in the green top under the tarp, the chairs, the fire, the smoke or the string lights. No readable text. Widescreen 16:9.
```

받으면 볼 것: 왼쪽 남자가 상자 속을 뒤적이는 것으로 읽히는가(글씨를 쓰거나 요리하는 것처럼 보이지 않는가) / 상자가 조리대 위에 있는가 / 옆 사이트 사람들이 작고 어둡게, 얼굴 없이 뒷모습으로 있는가 / 아이가 아이로 보이는가 / 그 밖의 것(그릴, 테이블, 불, 연기, 조명)이 v2와 같은가.
