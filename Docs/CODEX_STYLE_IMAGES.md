# Codex 작업 지시: 아래 화면 스타일 테스트 이미지 생성

> 이 파일을 Codex에 그대로 넣거나 "Docs/CODEX_STYLE_IMAGES.md를 읽고 그대로 수행해"라고 지시한다.
> 저장소 루트: `D:\Projects\ADHD\ADHD` (아래 경로는 모두 저장소 루트 기준).
> 배경 설명: `Docs/STYLE_TEST.md`. 이미지 생성 비용이 들기 때문에 **아래 목록 외의 추가 생성은 하지 않는다.**

---

## 목표
Blender 블록아웃 렌더(회색 박스)의 **카메라 구도와 물건 배치를 그대로 유지**한 채, 박스를 실제 물건으로 바꾼 컨셉 이미지를 스타일별로 만든다. 팀이 이 이미지들을 비교해 아래 화면(1인칭 영상)의 스타일을 정한다.

## 입력 파일 (읽기만, 수정 금지)

| 용도 | 경로 |
| --- | --- |
| 구도 기준: 마트 허브 블록아웃 | `Art/Renders/mart/mart_P1_hub_blockout_v01_0001.png` |
| 구도 기준: 캠핑 허브 블록아웃 | `Art/Renders/camp/camp_C1_hub_blockout_v01_0001.png` |
| 마트 분위기 레퍼런스 (한국 대형마트) | `Art/Reference/mart/` 폴더의 `mart_ref_01.png` ~ `mart_ref_06.png` |
| 카트 형태 레퍼런스 | `Art/Reference/mart/mart_ref_cart.png` |
| 캠핑 분위기 레퍼런스 (한국 오토캠핑장) | `Art/Reference/camp/` 폴더의 `camp_ref_01.png` ~ `camp_ref_05.png` |
| 위 화면 시안 (색·질감 맞춤용) | `Art/Reference/keyvisual/sian1_keyvisual.png`, `sian1_textbox.png` (시안1), `sian2_keyvisual.png` (시안2) |

## 출력 위치
- 폴더: `Art/Concept/style_test/` (없으면 만든다)
- 파일 이름: `{place}_{style}_v01.png`
  - place: `mart`, `camp`
  - style: `real`, `flat_s1`, `flat_s2`, `dot_s1`, `dot_s2`
- 크기: 가로형 16:9. 모델이 16:9를 지원하지 않으면 1536×1024로 생성한 뒤 ffmpeg로 위아래를 잘라 1536×864로 만든다 (`-vf "crop=1536:864:0:80"`). 잘라낸 결과만 남긴다.
- 실제로 보낸 프롬프트 전문과 사용한 입력 이미지 목록을 `Art/Concept/style_test/PROMPTS_USED.md`에 파일별로 기록한다.

## 생성 목록 (총 10장)

| 파일 | 입력 이미지 (순서대로) | 프롬프트 |
| --- | --- | --- |
| `mart_real_v01.png` | 마트 블록아웃, mart_ref_01·02·04, mart_ref_cart | A + M + R |
| `mart_flat_s1_v01.png` | 마트 블록아웃, mart_ref_02, mart_ref_cart, sian1_keyvisual | A + M + F1 |
| `mart_flat_s2_v01.png` | 마트 블록아웃, mart_ref_02, mart_ref_cart, sian2_keyvisual | A + M + F2 |
| `mart_dot_s1_v01.png` | 마트 블록아웃, mart_ref_02, mart_ref_cart, sian1_keyvisual | A + M + F1 + D |
| `mart_dot_s2_v01.png` | 마트 블록아웃, mart_ref_02, mart_ref_cart, sian2_keyvisual | A + M + F2 + D |
| `camp_real_v01.png` | 캠핑 블록아웃, camp_ref_02·03·05 | A + C + R |
| `camp_flat_s1_v01.png` | 캠핑 블록아웃, camp_ref_02·05, sian1_keyvisual | A + C + F1 |
| `camp_flat_s2_v01.png` | 캠핑 블록아웃, camp_ref_02·05, sian2_keyvisual | A + C + F2 |
| `camp_dot_s1_v01.png` | 캠핑 블록아웃, camp_ref_02·05, sian1_keyvisual | A + C + F1 + D |
| `camp_dot_s2_v01.png` | 캠핑 블록아웃, camp_ref_02·05, sian2_keyvisual | A + C + F2 + D |

## 프롬프트 조각 (영어 그대로 이어 붙인다)

**A (공통)**
```
Image 1 is a grey 3D blockout of my scene, seen from a first-person camera. Keep its exact camera angle, lens, horizon height, and the position, size and silhouette of every object. Replace the grey boxes with real objects as described below. Use the other attached photos only as reference for the look of the place and objects (and, if a poster-like graphic is attached, only for its color palette and texture, not its content). No readable text or letters anywhere, no logos, no people's faces. Wide 16:9 frame. Keep the top quarter of the frame relatively dark and simple.
```

**M (마트 허브: 박스가 무엇인지)**
```
Scene: inside a busy Korean hypermarket, first-person view while pushing a shopping cart. Center: a butcher counter with a refrigerated glass showcase full of packed pork belly, with a lit back wall. Left: a food sampling booth with a little steam. Right front: a promotion pallet stacked with bundled snack packs and a blank 1+1 style sign. Right back: a toy island with colorful brick-toy boxes, an escalator partly visible at the far right edge. Left and right edges: tall shelves densely packed with colorful products. Top: two blank hanging aisle category signs, exposed dark ceiling with rows of bright linear lights. Bottom center: the front of my chrome wire shopping cart with red plastic corner caps. A few shoppers, blurred and seen from the back.
```

**C (캠핑 허브: 박스가 무엇인지)**
```
Scene: a Korean auto-campsite at night, first-person view sitting low in a relax chair. Bottom center: a low charcoal brazier with a grill grate and pork belly slices, my right hand in a grey hoodie sleeve holding stainless tongs. Behind it: a low wooden roll table with stainless steel bowls, lettuce and perilla leaves, kimchi, paper cups, a supermarket plastic bag, a phone lying face down and a small bluetooth speaker. Right: a fire pit with flames and a stack of firewood. Left: a beige dome tent glowing softly from inside and a beige hexa tarp with warm string lights and one hanging lantern. Empty low relax chairs with wooden armrests around. Gravel ground. Dark navy night sky with distant pine silhouettes, thin grill smoke rising into the open sky at the top center.
```

**R (실사)**
```
Style: cinematic photograph, 24mm lens, natural low-key lighting with warm practical lights, realistic materials, subtle film grain, muted colors.
```

**F1 (2D 리미티드 팔레트, 시안1 색)**
```
Style: flat 2D motion-graphic illustration, cel shading with 2-3 tones, large graphic shadow shapes, clean simplified silhouettes, no texture noise. Limited palette only: near-black navy #0B0D14, mid grey #8C918C, off-white #EDEBE6 highlights, and one violet accent #8E6CFF used sparingly. Low saturation, moody.
```

**F2 (2D 리미티드 팔레트, 시안2 색)**
```
Style: flat 2D motion-graphic illustration, cel shading with 2-3 tones, large graphic shadow shapes, clean simplified silhouettes, no texture noise. Almost monochrome palette: near-black #0B0D14, greys, off-white #EDEBE6, plus only the warm orange of real light sources. Low saturation, moody, high contrast.
```

**D (도트 그림자: F1 또는 F2 뒤에 붙임)**
```
Shadows and dark areas are rendered as a regular grid of round halftone dots, like dot-matrix typography; lit areas stay flat.
```

## 생성 방법
1. 이미지 생성 도구(여러 장의 참고 이미지를 받는 이미지 편집 기능)를 쓸 수 있으면 그걸로 위 순서대로 만든다.
2. 없으면 OpenAI Images API의 편집 엔드포인트로 짧은 스크립트를 만들어 실행한다.
   - 모델: 쓸 수 있는 최신 gpt-image 계열 모델. 입력 이미지는 표의 순서대로 여러 장을 넣는다.
   - API 키는 환경변수 `OPENAI_API_KEY`에서만 읽는다. 키를 파일에 쓰거나 출력하지 않는다.
   - 스크립트는 `Tools/gen_style_images.py`로 저장한다.
3. 한 장씩 만들고, 실패하면 같은 장을 최대 1번만 다시 시도한다. 총 10장을 넘기지 않는다.

## 확인 (생성 후)
- 각 이미지를 블록아웃과 나란히 놓고 **구도가 유지됐는지** 본다. 마트는 정육 쇼케이스(가운데)·시식 코너(왼쪽)·할인 팔레트(오른쪽 앞)·장난감 섬(오른쪽 뒤)·카트 앞부분(아래)이 있어야 하고, 캠핑은 그릴과 집게 쥔 손(아래)·테이블(가운데)·화로대(오른쪽)·텐트와 타프(왼쪽)·위쪽 가운데의 열린 하늘이 있어야 한다.
- 구도가 크게 바뀌었거나 읽히는 글자가 생긴 이미지는 `PROMPTS_USED.md`에 "구도 어긋남" / "글자 있음"으로 표시한다 (다시 만들지 않는다).
- 비교 시트: ffmpeg로 장소별 5장을 2행으로 합쳐 `Art/Concept/style_test/{place}_compare_v01.png`로 저장한다 (각 칸 위에 파일 이름 표시).

## 하지 말 것
- 입력 이미지, `Docs/`, `Art/Blender/`, `Assets/` 등 기존 파일을 수정하지 않는다.
- git commit/push를 하지 않는다.
- 목록에 없는 추가 생성이나 해상도 업스케일을 하지 않는다.
