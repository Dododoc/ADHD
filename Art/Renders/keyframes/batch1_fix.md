# 1차 배치 다시 뽑기 (11/28)

1차 21장 + 참조 3장을 회색 렌더와 나란히 놓고 본 결과, 다시 뽑을 것은 **C03 한 장**이다. 나머지는 그대로 쓴다.

## C03 `O-4 start` (주차장에 도착, 고양이가 보임)

문제
- 회색 렌더에 없는 차 창틀(왼쪽 위 아치, 아래 창턱)이 생겼다.
- 회색 렌더에서는 고양이가 아래 가장자리에 잘려 머리와 귀만 보이는데, 생성본은 작은 고양이가 몸 전체로 보인다.
- 왼쪽 벽에 따뜻한 햇빛이 들어 끝 프레임 C04(차가운 아침빛)와 색이 이어지지 않는다.

첨부 (순서대로)
1. `Art/Renders/keyframes/camp/O-4_start.png` (회색 렌더)
2. `Art/Renders/conti/O-4_start.png` (색 콘티)
3. `Art/Renders/keyframes/camp/styled/C04_O-4_end.png` (같은 샷의 끝 프레임, 완성본)

저장: `Art/Renders/keyframes/camp/styled/C03_O-4_start.png` (지금 파일은 `C03_O-4_start_attempt01.png`로 이름을 바꿔 둔다)

프롬프트

```
Image 1 is a grey 3D render of my scene from a first-person camera. Keep its exact camera angle, composition, and the position, size and shape of every object. Do not add or remove any object. What the scene shows: from the car seat I look straight out of the side window at a supermarket parking lot in the morning: a pale concrete wall with vertical panel joints, a large pale concrete block on the right cropped by the right edge, grey asphalt, and a small dark-grey cat at the bottom edge of the frame, slightly right of centre. The cat is cut off by the bottom edge exactly as in Image 1: only its head and ears are visible. No car window frame, pillar or ledge is visible anywhere in this frame; the whole image is the view outside. Render it as a stylized low-poly 3D scene: simple faceted geometry, broad blocks of colour, semi-flat shading with soft gradients, no outlines, no line art, no surface textures. Image 2 is a rough colour sketch of the same frame: use it only to know which areas are dark or light; ignore its drawing style. Image 3 is the last frame of this same shot after the camera tilts down to the cat: match its rendering style, its cool soft morning light, the colours of the wall, block and asphalt, and the look of the cat exactly, but keep the composition of Image 1. No warm sunlight patches on the wall. No people, no hands, no readable text. Widescreen 16:9, like a film still.
```

확인할 것
- 창틀 · 창턱이 없다
- 고양이가 아래 가장자리에서 머리와 귀만 보이고, 위치가 회색 렌더와 같다 (가로 55~60%)
- 벽 · 블록 · 바닥 색이 C04와 같다 (두 장을 나란히 놓고 비교)

## 결과 (11/28)
- 다시 뽑은 C03: 창틀 없음, 고양이가 아래 가장자리에서 머리와 귀만 보임, 벽 이음선 · 블록 · 주차선 위치가 회색 렌더와 같음. 통과.
- 색만 C04보다 파랗고 어두웠다 (벽 평균 RGB 151,159,182 vs C04 163,160,171). 다시 뽑지 않고 화이트밸런스만 맞춤: 채널별 곱 R×1.079 · G×1.006 · B×0.940 (대비는 그대로).
- 파일: `C03_O-4_start.png` = 보정본, `C03_O-4_start_raw.png` = 도구가 뽑은 그대로, `C03_O-4_start_attempt01.png` = 첫 시도.

---

# 2차: 물체 점검 뒤 다시 뽑기 (11/28)

화면 속 물체를 Blender에서 고쳤다 (`object_audit.md`). 회색 렌더 · 콘티 · 작업표(`manifest.html`)는 모두 새로 만들었다.
이전 회색 렌더와 픽셀 비교로 바뀐 프레임만 골랐다.

## 1단계: 캠핑 허브 v4 (먼저)

캠핑 허브가 그림체 기준으로 모든 캠핑 프레임에 붙는데, 화면 한가운데 그릴이 예전 모양(뚜껑 같은 석쇠 + 납작한 고기)이다.
그대로 두면 다시 뽑는 그림이 예전 그릴을 따라 한다. v3를 그대로 두고 세 군데만 고친다 (v3 때와 같은 방식).

첨부 (순서대로)
1. `Art/Renders/keyframes/camp/styled/C01_C0-2_end_v3.png` (지금 허브)
2. `Art/Renders/keyframes/camp/C0-2_end.png` (새 회색 렌더)
3. `Art/Renders/conti/C0-2_end.png` (새 색 콘티)

저장: `Art/Renders/keyframes/camp/styled/C01_C0-2_end_v4.png`

```
Edit Image 1. Keep everything exactly as it is (camera, composition, colours, lighting, people, tent, tarp, string lights, fire, smoke, table, chairs, log pile, rendering style) and change only these three things, using Image 2 (grey 3D render of the same frame) for their exact shapes and positions and Image 3 (rough colour sketch) only for their colours:
1. The round charcoal grill at the bottom centre: the grate is a ring rim with thin parallel bars and clear gaps between them, and glowing orange-red charcoal pieces are visible below the bars inside the black bowl. On the grate lie four long strips of pork belly (samgyeopsal), each with alternating lengthwise stripes of pink meat and white fat, slightly wavy. The resting metal tongs stay where they are.
2. The chopping stump to the right of the fire bowl: a hatchet with a broad dark steel blade and a bright edge is stuck into the top of the stump, its light wooden handle angled up, clearly readable as an axe.
3. The olive-green backpack at the lower left edge: a boxy backpack with a top flap, a front pocket with two buckles and a side bottle pocket, not a round egg shape.
Do not add or remove anything else. Widescreen 16:9.
```

확인할 것: 석쇠 살 사이로 숯이 보인다 / 삼겹살 줄무늬 / 도끼날 / 배낭 모양 / 나머지는 v3와 같다 (비교해서 바뀐 곳이 이 세 군데뿐)

결과 (11/28): 통과. v3와 비교해 바뀐 곳은 그릴(석쇠 사이 숯, 줄무늬 삼겹살) · 도끼(장작 받침에 박힌 날) · 왼쪽 아래 배낭(덮개 · 앞주머니)뿐 (화면의 약 4%). `C01_C0-2_end.png` = v4, 작업표 고정 허브도 v4로 바꾸고 다시 만듦.

## 2단계: 다시 뽑을 1차 프레임 (19장)

`manifest.html`의 같은 번호 카드를 그대로 쓴다 (회색 렌더 · 콘티 · 설명이 새 것으로 바뀌어 있음). 기존 파일은 `_b1` 붙여 남긴다.

| 장면 | 번호 | 바뀐 것 | 회색 렌더 변화 |
|---|---|---|---|
| 마트 | M32, M36 | 계산대 (카메라가 손님 통로로) | 98% |
| 마트 | M29, M30 | 냉장고 속 조명, 고양이 캔 | 86~87% |
| 마트 | M10, M25, M26 | 장난감 상자 · 진열 벽 · 블록 전시 | 12~48% |
| 마트 | M14, M05 | 고기 팩 (막대 삭제, 고기 모양) | 6~14% |
| 캠핑 | C05, C06 | 무릎 위 장바구니 · 다리 · 렌즈 / 사이드미러 숨김 | 57~58% |
| 캠핑 | C30, C10, C09 | 그릴 석쇠 · 숯 · 삼겹살, 손에 든 집게 | 18~32% |
| 캠핑 | C12, C13 | 도끼 | 2~21% |
| 캠핑 | C02 | 차 안 다리 | 11% |
| 캠핑(참조) | C07, C08 | 입구 표지판, 배낭 | 18% |

그대로 쓰는 1차 프레임: M02, M03 (변화 1% 이하), C03, C04 (변화 없음), M31 (참조, 1.5%).
마트 허브 v9는 그대로 쓴다 (바뀐 장난감 섬이 먼 배경에 아주 작게만 보임).

## 2단계 결과 (11/28)

19장 중 17장 통과 (`production_batch2_compare.html`: 회색 렌더 | 이전 | 새 그림).
계산대 · 고기 팩 · 장난감 상자와 진열 벽 · 장바구니와 다리 · 집게 · 석쇠와 숯 · 삼겹살 · 도끼 · 표지판 · 배낭 모두 의도대로 읽힘. 얼굴 · 글자 없음.

## 3단계: M29 · M30 편집 (2장)

냉장고 배경의 남색 캔까지 전부 고양이 얼굴이 그려졌다. 고양이 캔은 가운데 주황 한 줄(M29)과 손에 든 캔(M30)만 눈에 띄어야 한다.
다시 뽑지 않고 지금 그림을 편집한다. 기존 파일은 `_b2`를 붙여 남긴다.

M29 첨부: `mart/styled/M29_M6-2_start.png` 하나

```
Edit this image. Keep everything exactly as it is, including the row of orange cans with cream cat faces in the middle. Change only the dark navy cans on all the other shelves: make them plain dark navy cans with a silver top and no face, no pattern and no print at all. Do not change the shelves, the light, the colours or the composition.
```

M30 첨부: `mart/styled/M30_M6-2_end.png` 하나

```
Edit this image. Keep the orange can in my hand and my hand exactly as they are. Change only the dark navy cans on the shelves in the background: make them plain dark navy cans with a silver top and no face, no pattern and no print at all. Do not change anything else.
```

## 3단계 결과와 4단계: 냉장고를 다시 만들고 M29 · M30 다시 뽑기 (11/28)

편집으로 배경 캔의 고양이 얼굴은 지워졌다. 하지만 냉장고 자체가 엉성했다 (문 없이 떠 있는 짧은 손잡이 = 회색 막대, 깊이 12cm 벽에 캔 한 줄).
Blender에서 냉장고를 다시 만들었다 (`object_audit.md` M-f). M6-1 · M6-2 회색 렌더 · 콘티 · 작업표 설명도 새로 만듦.

- 지금 `M29_M6-2_start.png`, `M30_M6-2_end.png`(편집본)은 `_b3`을 붙여 남긴다.
- `manifest.html`의 M29, M30 카드를 그대로 다시 뽑는다 (편집이 아니라 새로 생성).
- M13(M6-1 end, 1차 아님)도 같은 냉장고가 멀리 보인다. 다음 배치 때 새 렌더로 뽑으면 된다.
