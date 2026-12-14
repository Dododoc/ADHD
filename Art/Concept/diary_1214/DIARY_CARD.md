# 일기장 그림 만들기 (ChatGPT, 12/14)

시작과 끝의 일기장 한 장. 책상 위에 펼친 일기장, 왼쪽 면에 오늘 캠핑의 단체 사진(친구 셋만, 주인공이 찍어 준 사진), 오른쪽 면은 비어 있음.
- 시작: 이 그림으로 영상 3초 — 일기장에서 사진 속으로 천천히 다가감 → 깜빡임 → 차 안(O-2)
- 끝: 같은 영상을 거꾸로 → 일기장으로 돌아옴 → 비어 있는 오른쪽 면에 Unity가 겪은 경로대로 문장을 손글씨로 한 줄씩 적음
- 그래서 오른쪽 면은 **글자 · 줄 · 그림 없이 평평하고 고르게 밝아야** 함 (Unity 글이 얹히는 자리). 카메라는 바로 위에서 내려다봄(원근 없음)

## 첨부 (이 순서로)
1. `Art/Concept/camp_tone/camp_tone_style_card.png` — 그림체 기준 + 사진 속 장소 (아래 두 칸 = 오늘 캠핑장의 밤)
2. `Art/Concept/characters/CHR_friend_sheet.png` — 민수 (남색 티)
3. `Art/Concept/characters/CHR_friend_b_sheet.png` — 친구 (올리브색 티, 하나로 묶은 머리)
4. `Art/Concept/characters/CHR_friend_c_sheet.png` — 친구 (진한 빨강 티)

## 프롬프트 (그대로 붙여 넣기)
```
Make ONE finished picture, landscape 16:9.

The camera looks STRAIGHT DOWN from above onto a desk at night (a flat top-down view, no perspective, no tilt). Everything is in the same look as image 1: a smooth, clean stylized 3D render with soft realistic shading, slightly low-poly shapes, warm lamp light against deep blue-brown shadows, clean materials, no outlines, no grain, not photoreal, not flat.

The desk: dark walnut wood with soft grain, lit by a warm desk lamp from just outside the top-left edge (the lamp itself is not visible). The light falls as a soft warm pool over the diary. The top quarter of the picture is the far part of the desk and stays dark, in deep shadow. A plain wooden pencil lies on the desk to the right of the diary. Nothing else on the desk.

The diary: an open hardcover notebook with a dark green cloth cover, lying flat and perfectly straight (its spine vertical, in the middle of the picture), filling about 70% of the picture's width and sitting in the lower three quarters. Two cream paper pages, plain, with no lines, no grid, no printing.

The LEFT page: one printed photograph, landscape 3:2 with a thin white border, held by two short strips of beige masking tape at its top corners. It fills most of the left page and is straight (not rotated).
The photograph shows TODAY's campsite at night (the bottom two panels of image 1): an orange dome tent glowing from inside under a beige tarp, a string of warm bulbs, a fire bowl with a flame, a stack of firewood, folding camp chairs, dark pine trees and a starry deep-blue sky.
In front of it stand three friends, close together, seen from the front from the waist up, smiling naturally at the camera, lit warmly by the fire, as if a fourth friend is taking the picture:
- in the middle, a young man with short black hair in a navy T-shirt (image 2, same face),
- on the left, a young woman with dark hair tied in a ponytail in an olive-green T-shirt (image 3, same face),
- on the right, a young man with short black hair in a dark red T-shirt (image 4, same face).
Only these three people. Nobody holds a phone or a camera; no selfie arm. The photo is sharp and detailed, like a real print of a good moment.

The RIGHT page: completely empty. Clean cream paper, flat and evenly lit, with nothing on it at all: no writing, no lines, no doodles, no stickers, no shadow of the pencil.

No hands or arms. No readable text anywhere: no letters, no dates, no numbers, no logos, no watermark.
```

## 저장
결과를 `Art/Concept/diary_1214/diary_open.png`로 저장 → 알려 주면 확대해 보고(친구 얼굴 · 사진 장소 · 오른쪽 면) 영상(3초, 약 78크레딧) 설명 · 검토를 보여 드림.

## 뽑은 뒤 볼 것
- 바로 위에서 내려다본 평평한 그림인가 (일기장이 비스듬하면 Unity 글이 안 맞음)
- 오른쪽 면이 정말 비어 있고 고르게 밝은가 (얼룩 · 줄 · 그림자 없음)
- 사진 속 세 친구가 시트와 같은 얼굴 · 옷인가, 네 번째 사람이 없는가
- 사진 속 장소가 오늘 캠핑장(주황 텐트 · 타프 · 전구 · 불)인가
- 글자 · 숫자가 생기지 않았는가
- 위쪽 1/4이 어두운가 (위 화면 글이 내려앉는 자리)

---

# 2판: 사진에 주인공 넣기 (12/14, 사용자 결정 "얼굴 반만")

1판(`diary_open_v1_friends3.png`)은 친구 셋만 있어 어색함 → 주인공이 셀카를 찍는 모습으로 사진 오른쪽 가장자리에 넣음.
얼굴은 사진 테두리에 걸려 반쯤 잘림(웃는 입 · 한쪽 볼 · 회색 후드만) → 성별 · 생김새가 정해지지 않음. 회색 후드 = 1인칭 영상 속 소매.
그림 전체를 새로 뽑지 않고 1판을 고침 (일기장 · 책상 · 오른쪽 면은 그대로).

## 첨부 (이 순서로)
1. `Art/Concept/diary_1214/diary_open_v1_friends3.png` — 고칠 그림 (사진 속만 바꿈)
2. `Art/Concept/characters/CHR_hero_hands_sheet.png` — 주인공의 회색 후드 소매 · 맨손

## 프롬프트 (그대로 붙여 넣기)
```
Edit image 1. Change ONLY the inside of the taped photograph on the left page. Keep everything else exactly as it is: the desk, the lamp light, the diary, the tape, the pencil, the photo's size, position and white border, and the empty right page (it must stay completely blank).

Inside the photograph, add a fourth person: the one who is taking this group photo as a selfie.
- They stand at the front RIGHT edge of the photo, closest to the camera, a little in front of the friend in the dark red T-shirt (who may shift slightly left; keep the three friends' faces and clothes the same).
- They wear a plain heather-gray hoodie with the hood DOWN (image 2 shows the same gray sleeve and bare hands, no ring, no watch).
- Their right arm reaches out toward the camera and leaves the photo at the bottom right corner, as if holding the phone that takes the picture (the phone itself is not visible).
- Their face is cut by the RIGHT border of the photo: only the left half of the face shows (one cheek, the corner of a smiling mouth, part of the nose; the eye on that side may be cut or hidden by the border), plus a bit of dark hair and the gray hood around the neck. Their gender and look should not be clear.
- Same stylized 3D look and warm firelight as the rest of the photo. The four of them are close together, smiling, a happy moment.

The photo now looks like a real selfie of four friends at the campsite. No readable text anywhere.
```

## 저장
결과를 `Art/Concept/diary_1214/diary_open.png`로 저장 (1판은 `diary_open_v1_friends3.png`로 남겨 둠).

## 뽑은 뒤 볼 것
- 사진 밖(책상 · 일기장 · 연필 · 오른쪽 빈 면)이 1판과 같은가 (겹쳐 비교함)
- 주인공 얼굴이 사진 테두리에 반쯤 잘렸는가, 후드가 회색인가, 반지 · 시계 없음
- 친구 셋 얼굴 · 옷이 그대로인가
- 손가락 수 · 팔 방향이 자연스러운가
