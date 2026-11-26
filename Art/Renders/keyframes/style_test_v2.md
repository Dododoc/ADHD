# 스타일 시험 v2 — 저폴리 · 몇 개의 색 면 · 분위기 있는 조명 (게임 Virginia 방향)

11/26. 1차 결과(외곽선 있는 벡터 만화풍)가 원하는 느낌이 아니어서, 허브 두 장만 새 방향으로 다시 뽑아 본다.
마음에 들면 이 두 장을 새 스타일 기준으로 고정하고 작업표(`manifest.html`) 101장의 프롬프트와 첨부를 일괄로 바꾼다.

## 바뀌는 점
- **예전 스타일 이미지(`mart_flat_s2_v01.png`, `camp_flat_s2_v01.png`)는 붙이지 않는다.** 그 이미지가 외곽선 만화풍의 원인이었음.
- 첨부는 두 장만: 1 = 회색 렌더, 2 = 같은 프레임의 색 콘티(어느 물건이 어둡고 밝은지만 참고).
- 그림체는 글로 지정: 저폴리 3D, 물건마다 몇 개의 넓은 색 면, 외곽선 · 질감 · 바닥 반사 없음, 화면 대부분은 어둡고 빛은 광원 주변에만.
- 색은 팀이 정한 값 그대로 (짙은 남색 · 회색 · 미색 + 따뜻한 빛).
- 모델 설정은 같음: GPT Image 2.6 · high · 2K · 16:9.

## 마트 허브 (M01)
첨부: `Art/Renders/keyframes/mart/S1-1_end.png`, `Art/Renders/conti/S1-1_end.png`
저장: `Art/Renders/keyframes/mart/styled/M01_S1-1_end_v2.png`

```
Image 1 is a grey 3D render of my scene from a first-person camera. Keep its exact camera angle, composition, and the position, size and shape of every object. Render it as a stylized low-poly 3D scene with the look of a cinematic indie adventure game: simple faceted geometry, each object shaded with only a few broad blocks of muted colour, semi-flat shading with soft gradients coming from the lights, no outlines, no line art, no surface textures, no reflections on the floor, no small printed details on the packages. The lighting is moody and directional: most of the frame stays in deep navy shadow, and warm amber light pools only around the butcher counter and its three hanging lamps, spilling softly onto the floor, with a faint haze in the air. Muted, slightly desaturated palette: deep navy, slate grey, off-white, warm amber, and a dull red for the meat. People are small simplified low-poly figures seen from the back or side, with no facial features. Both of my hands grip the red shopping cart handle at the bottom edge of the frame: simple low-poly hands with a flat skin tone and grey hoodie sleeves, no outlines, not cartoonish. Image 2 is a rough colour sketch of the same frame: use it only to know which objects are dark, light, orange or red, and ignore its drawing style. No readable text except the clock "15:02" and the "1+1" sign. Widescreen 16:9, like a film still.
```

## 캠핑 허브 (C01)
첨부: `Art/Renders/keyframes/camp/C0-2_end.png`, `Art/Renders/conti/C0-2_end.png`
저장: `Art/Renders/keyframes/camp/styled/C01_C0-2_end_v2.png`

```
Image 1 is a grey 3D render of my scene from a first-person camera. Keep its exact camera angle, composition, and the position, size and shape of every object. Render it as a stylized low-poly 3D scene with the look of a cinematic indie adventure game: simple faceted geometry, each object shaded with only a few broad blocks of muted colour, semi-flat shading with soft gradients coming from the lights, no outlines, no line art, no surface textures, no small details. It is night: most of the frame stays in deep navy darkness, and warm amber light comes only from the campfire, the hanging lantern, the string lights and the glowing tent, pooling softly on the ground around them, with a faint haze in the air. Muted, slightly desaturated palette: deep navy, dark slate, off-white, warm amber, and a dull red for the meat on the grill. The tall curving ribbon above the grill is campfire smoke: draw it as soft translucent smoke. People are simplified low-poly figures seen from the back or side, with no facial features. No hands or body parts are visible. Image 2 is a rough colour sketch of the same frame: use it only to know which objects are dark, light, orange or red, and ignore its drawing style. No readable text. Widescreen 16:9, like a film still.
```

## 받으면 볼 것
1. 외곽선과 만화 느낌이 사라졌는가
2. 화면의 절반 이상이 어둡고, 빛이 광원 주변에만 모이는가
3. 물건이 몇 개의 색 면으로 단순하게 읽히는가 (포장 무늬 · 바닥 반사 없음)
4. 마트와 캠핑이 한 작품처럼 보이는가
5. 카메라와 물건 위치가 회색 렌더와 같은가

원하는 느낌이면 두 장을 스타일 기준으로 고정하고, 나머지 이미지에는 이 두 장을 레퍼런스로 붙인다.
