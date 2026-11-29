# 영상 생성 명세서 (본 제작 2단계)

> 이 문서는 `python Tools/build_video_spec.py`가 만든다. 고칠 때는 스크립트의 `JOBS`를 고치고 다시 실행한다.
> 그림과 함께 보려면 `Docs/VIDEO_SPEC.html`을 브라우저로 연다 (같은 내용, 프롬프트 복사 단추 있음).
> 키 프레임 101장은 모두 완성됐다 (`Art/Renders/keyframes/{mart,camp}/styled/`). 여기서는 그 그림을 시작 · 끝 프레임으로 넣어 영상을 만든다.

## 한눈에

| 항목 | 값 |
| --- | --- |
| 만들 영상 | **69개** (마트 25 · 캠핑/차 44), 그중 어려움 8개 |
| 예상 크레딧 | MAGI-2 기준 한 번씩 **약 820크레딧** (초당 2.5). 다시 뽑기를 컷당 평균 1번으로 잡으면 약 1640 |
| 비교 | Seedance 2.5로 전부 뽑으면 약 5248크레딧 (초당 16). MAGI-2로 안 되는 컷에만 쓴다 |
| 견적 날짜 | 2026-11-29, Higgsfield 견적 도구 (4초 10 · 5초 12.5 / Seedance 5초 80). 요금은 바뀔 수 있으니 생성 화면의 숫자를 따른다 |

## 공통 설정

| 항목 | 값 |
| --- | --- |
| 모델 | **MAGI-2** (시작 · 끝 프레임 지원, 1080p 고정). 두 번 뽑아도 안 되면 Seedance 2.5 `omni_reference` 모드 |
| 시작 프레임 · 끝 프레임 | 컷마다 아래 표의 파일. MAGI-2에서는 다른 참고 그림을 같이 넣지 않는다 (시작 프레임과 같이 못 씀) |
| 화면비 · 해상도 | 16:9 · 1080p. 그림은 1672×941이지만 그대로 넣는다 (따로 키우지 않음) |
| 길이 | 컷마다 표의 값. 가장 짧은 길이가 4초라서 2초짜리 컷도 4초로 뽑고 편집에서 줄인다 |
| 소리 | **끔** (generate audio off). 소리는 따로 만든다 |
| 프롬프트 다듬기 | 끔 (enhance prompt off). 적힌 그대로 넣는다 |
| 저장 | 표의 경로. 다시 뽑으면 `_v02`, `_v03`. 버린 것도 지우지 않는다 |
| 다시 뽑기 | 같은 설정으로 최대 2번. 그래도 안 되면 메모를 남기고 다음 컷으로 |
| 기록 | 뽑을 때마다 `Docs/SHOT_LOG.md`에 한 줄 |

## 순서

1. **먼저 5개만** 뽑아서 같이 본다: S1-1 · MA-2 · C4-1 · C6b-1 · M2-1b (걷기 / 폰 들기 / 고개 들기 / 일어나 걷기 / 손 동작). 여기서 모델과 프롬프트 말투를 확정한다.
2. 괜찮으면 아래 표의 순서대로 묶음 하나씩. 묶음이 끝날 때마다 확인을 받는다.
3. 어려움 컷은 맨 나중에. 다시 뽑을 횟수를 넉넉히 잡는다.

## 받은 뒤 확인 (영상마다)

1. 첫 프레임과 마지막 프레임이 넣은 그림과 같은가 (다음 영상과 이어 붙는 자리)
2. 물건이 일그러지거나 개수가 바뀌거나 새로 생기지 않는가
3. 사람 얼굴이 생기지 않았는가, 글자가 생기거나 바뀌지 않았는가
4. 로우폴리 모양과 색이 유지되는가 (사실적인 질감 · 새 그림자가 생기면 다시)
5. 손이 나오는 컷: 손가락 수, 회색 후드 소매
6. 움직임이 하나뿐이고 시작과 끝이 부드러운가
7. 배경 사람이 마네킹처럼 멈춰 있지 않은가. 반대로 걸어 나가거나, 얼굴을 이쪽으로 돌리거나, 사람 수가 바뀌지 않는가

1~3이 안 되면 다시 뽑는다. 4~7만 아쉬우면 프롬프트의 움직임 문장만 고쳐 한 번 더.

## 영상으로 만들지 않는 컷

- S1-3: 허브 화면에서 멈춤. 영상 없이 Unity가 마지막 프레임을 정지
- M3-1 · M4-1 · M3-1s · M3-1c · M3-1g · M3-1n · M4-1g: 폰 근접 그림 + Unity 화면 (영상 없음)
- O-3: 차 안 폰 근접 그림 + Unity 화면 (영상 없음)
- 근접 그림 컷(K2a-1 · K2b-1 · K2d-1 · K2g-1 · M1-3 · T-2 · E1-2 · E4-1 · E4-2): 정지 그림 + Unity의 미세한 흔들림

## 전체 목록

| # | 영상 | 같이 쓰는 컷 | 시작 → 끝 | 길이 | 난이도 | 크레딧 |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | [S0-1](#s0-1) | - | M02 → M03 | 5초 | 보통 | 12.5 |
| 2 | [S0-2](#s0-2) | - | M03 → M04 | 4초 | 보통 | 10 |
| 3 | [S1-1](#s1-1) | - | M04 → M01 | 6초 | 쉬움 | 15 |
| 4 | [MA-1](#ma-1) | - | M01 → M05 | 5초 | 쉬움 | 12.5 |
| 5 | [MA-2](#ma-2) | K0-1 · MA-5 · MA-6 | M01 → M06 | 4초 | 보통 | 10 |
| 6 | [MA-2r](#ma-2r) | M3-2 · MA-5r · MA-6r | M06 → M01 | 4초 | 쉬움 | 10 |
| 7 | [MA-3](#ma-3) | - | M01 → M07 | 5초 | 쉬움 | 12.5 |
| 8 | [MA-8](#ma-8) | - | M01 → M11 | 5초 | 쉬움 | 12.5 |
| 9 | [M1-1](#m1-1) | - | M05 → M14 | 5초 | 보통 | 12.5 |
| 10 | [M1-2](#m1-2) | - | M15 → M16 | 5초 | 쉬움 | 12.5 |
| 11 | [M1-1m](#m1-1m) | - | M05 → M17 | 4초 | 보통 | 10 |
| 12 | [M1-1mr](#m1-1mr) | - | M17 → M05 | 4초 | 쉬움 | 10 |
| 13 | [M2-1](#m2-1) | - | M08 → M09 | 5초 | 쉬움 | 12.5 |
| 14 | [M2-1b](#m2-1b) | - | M19 → M20 | 4초 | 어려움 | 10 |
| 15 | [M2-1c](#m2-1c) | - | M20 → M21 | 4초 | 어려움 | 10 |
| 16 | [M2-2](#m2-2) | - | M22 → M23 | 5초 | 어려움 | 12.5 |
| 17 | [M4-2](#m4-2) | - | M06 → M24 | 4초 | 보통 | 10 |
| 18 | [M5-1](#m5-1) | - | M01 → M10 | 6초 | 쉬움 | 15 |
| 19 | [M5-2](#m5-2) | - | M25 → M26 | 5초 | 보통 | 12.5 |
| 20 | [M5-3](#m5-3) | - | M27 → M28 | 5초 | 보통 | 12.5 |
| 21 | [M6-1](#m6-1) | - | M12 → M13 | 5초 | 쉬움 | 12.5 |
| 22 | [M6-2](#m6-2) | - | M29 → M30 | 5초 | 어려움 | 12.5 |
| 23 | [K1-1](#k1-1) | - | M31 → M32 | 5초 | 쉬움 | 12.5 |
| 24 | [K2-1](#k2-1) | - | M32 → M36 | 4초 | 쉬움 | 10 |
| 25 | [K3-1](#k3-1) | - | M38 → M39 | 4초 | 쉬움 | 10 |
| 26 | [O-4](#o-4) | - | C03 → C04 | 4초 | 쉬움 | 10 |
| 27 | [K3-2](#k3-2) | - | C05 → C06 | 5초 | 쉬움 | 12.5 |
| 28 | [K4-1](#k4-1) | - | C07 → C08 | 6초 | 쉬움 | 15 |
| 29 | [K4-2](#k4-2) | - | C08 → C09 | 5초 | 쉬움 | 12.5 |
| 30 | [C0-1](#c0-1) | - | C09 → C10 | 4초 | 보통 | 10 |
| 31 | [C0-2](#c0-2) | - | C10 → C01 | 5초 | 보통 | 12.5 |
| 32 | [CA-4](#ca-4) | C5-1m · C5-1i · C5-1s | C01 → C15 | 4초 | 보통 | 10 |
| 33 | [CA-4r](#ca-4r) | - | C15 → C01 | 4초 | 쉬움 | 10 |
| 34 | [CA-5](#ca-5) | - | C01 → C16 | 4초 | 쉬움 | 10 |
| 35 | [CA-5r](#ca-5r) | - | C16 → C01 | 4초 | 쉬움 | 10 |
| 36 | [CA-6](#ca-6) | C2-1 | C01 → C17 | 4초 | 쉬움 | 10 |
| 37 | [CA-6r](#ca-6r) | - | C17 → C01 | 4초 | 쉬움 | 10 |
| 38 | [CA-7](#ca-7) | - | C01 → C18 | 4초 | 쉬움 | 10 |
| 39 | [CA-7r](#ca-7r) | - | C18 → C01 | 4초 | 쉬움 | 10 |
| 40 | [C1-1](#c1-1) | - | C12 → C13 | 5초 | 쉬움 | 12.5 |
| 41 | [C1b-1](#c1b-1) | - | C01 → C21 | 5초 | 쉬움 | 12.5 |
| 42 | [C1c-1](#c1c-1) | - | C01 → C11 | 5초 | 쉬움 | 12.5 |
| 43 | [C1c-2](#c1c-2) | - | C22 → (시작만) | 5초 | 쉬움 | 12.5 |
| 44 | [C2b-1](#c2b-1) | - | C01 → C23 | 5초 | 쉬움 | 12.5 |
| 45 | [C3-1](#c3-1) | - | C19 → C20 | 6초 | 쉬움 | 15 |
| 46 | [C4-1](#c4-1) | - | C01 → C14 | 5초 | 쉬움 | 12.5 |
| 47 | [C4-2](#c4-2) | - | C24 → (시작만) | 5초 | 쉬움 | 12.5 |
| 48 | [C6a-1](#c6a-1) | - | C01 → C25 | 5초 | 쉬움 | 12.5 |
| 49 | [C6b-1](#c6b-1) | - | C01 → C26 | 6초 | 쉬움 | 15 |
| 50 | [C6c-1](#c6c-1) | - | C01 → C27 | 6초 | 쉬움 | 15 |
| 51 | [T-1](#t-1) | - | C28 → C29 | 5초 | 쉬움 | 12.5 |
| 52 | [T-3](#t-3) | - | C31 → C32 | 5초 | 어려움 | 12.5 |
| 53 | [E1-1](#e1-1) | - | C33 → C34 | 5초 | 쉬움 | 12.5 |
| 54 | [E1-1d](#e1-1d) | - | C36 → C37 | 5초 | 쉬움 | 12.5 |
| 55 | [E2-1](#e2-1) | - | C38 → C39 | 5초 | 쉬움 | 12.5 |
| 56 | [E2-1b](#e2-1b) | - | C41 → C42 | 5초 | 쉬움 | 12.5 |
| 57 | [E2-2](#e2-2) | - | C39 → C40 | 4초 | 쉬움 | 10 |
| 58 | [E3-1](#e3-1) | - | C43 → C44 | 5초 | 보통 | 12.5 |
| 59 | [E3-1b](#e3-1b) | - | C47 → C48 | 5초 | 보통 | 12.5 |
| 60 | [E3-2](#e3-2) | - | C45 → C46 | 5초 | 쉬움 | 12.5 |
| 61 | [E5-1](#e5-1) | - | C38 → C51 | 4초 | 쉬움 | 10 |
| 62 | [E5-1b](#e5-1b) | - | C41 → C55 | 4초 | 쉬움 | 10 |
| 63 | [E5-2](#e5-2) | - | C52 → C53 | 5초 | 어려움 | 12.5 |
| 64 | [E5-2c](#e5-2c) | - | C54 → (시작만) | 5초 | 어려움 | 12.5 |
| 65 | [E5-2b](#e5-2b) | - | C56 → C57 | 5초 | 어려움 | 12.5 |
| 66 | [E6-1](#e6-1) | - | C58 → C59 | 5초 | 쉬움 | 12.5 |
| 67 | [E6-1d](#e6-1d) | - | C61 → C62 | 5초 | 쉬움 | 12.5 |
| 68 | [E6-2](#e6-2) | - | C59 → C58 | 5초 | 쉬움 | 12.5 |
| 69 | [E6-3](#e6-3) | - | C58 → C60 | 5초 | 쉬움 | 12.5 |


---

## 마트 시작

### S0-1

통로를 보다가 주머니에서 폰을 꺼내 메모를 봄

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M02_S0-1_start.png) | ![](../Art/Renders/keyframes/mart/styled/M03_S0-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M02_S0-1_start.png` | `Art/Renders/keyframes/mart/styled/M03_S0-1_end.png` |

- 길이: 5초 · 난이도: 보통 · 예상 12.5크레딧
- 저장: `Art/Video/mart/S0-1_v01.mp4`
- 특히 볼 것: 폰이 주머니(화면 아래)에서 올라오는가. 화면이 끝까지 꺼져 있는가

```
First-person view, standing still behind the shopping cart in the aisle. My right hand lets go of the cart handle, dips out of the bottom of the frame to my pocket and comes back up holding a smartphone upright at chest height. At the same time my gaze tilts down from the aisle to the phone. My left hand never leaves the red handle. The phone screen stays plain dark the whole time.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### S0-2

폰에서 고개를 들어 오른쪽을 잠깐 봤다가 정면으로 (끝 화면은 S1-1 시작과 같음)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M03_S0-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M04_S0-2_end.png) |
| `Art/Renders/keyframes/mart/styled/M03_S0-1_end.png` | `Art/Renders/keyframes/mart/styled/M04_S0-2_end.png` |

- 길이: 4초 · 난이도: 보통 · 예상 10크레딧
- 저장: `Art/Video/mart/S0-2_v01.mp4`
- 특히 볼 것: 끝에 두 손이 손잡이에 있는가

```
I lower the phone out of the bottom of the frame and put it away while lifting my head. My gaze rises from the phone, glances briefly at the right-hand shelves, then settles straight down the aisle. My right hand returns to the red handle so both hands grip it at the end.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### S1-1

카트를 밀고 허브까지 전진

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M04_S0-2_end.png) | ![](../Art/Renders/keyframes/mart/styled/M01_S1-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M04_S0-2_end.png` | `Art/Renders/keyframes/mart/styled/M01_S1-1_end.png` |

- 길이: 6초 · 난이도: 쉬움 · 예상 15크레딧
- 저장: `Art/Video/mart/S1-1_v01.mp4`
- 특히 볼 것: 마지막 프레임이 허브 그림과 같은가 (여기서 화면이 멈추고 생각을 고름). 시계 15:02 · 1+1 표지가 일그러지지 않는가

```
I push the shopping cart forward down the aisle, walk about six meters, then slow down and stop in the open area in front of the butcher counter. The cart stays in front of me at the bottom of the frame. Natural human walking: subtle head bob, smooth start and a gentle stop. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works with his back to me, and the shopper on the right reaches toward the shelf and lowers his arm again.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 마트 초기 생각

### MA-1

쇼케이스 앞으로 걸어감

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M01_S1-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M05_MA-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M01_S1-1_end.png` | `Art/Renders/keyframes/mart/styled/M05_MA-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/mart/MA-1_v01.mp4`
- 특히 볼 것: 끝 그림에는 손이 없음. 손이 자연스럽게 화면 밖으로 내려가는가

```
I push the cart straight ahead across the open floor and stop gently in front of the butcher showcase, so the meat trays fill the lower half of the view. As I stop, my hands slide off the handle and drop out of the frame. Natural human walking: subtle head bob, smooth start and a gentle stop. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works with his back to me, and the shopper on the right reaches toward the shelf and lowers his arm again. Behind the counter the butcher keeps working with his back to me: his shoulders and arms move a little as he wraps something.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### MA-2

주머니에서 폰을 꺼내 메모를 봄 (같이 쓰는 컷: K0-1 · MA-5 · MA-6)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M01_S1-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M06_MA-2_end.png) |
| `Art/Renders/keyframes/mart/styled/M01_S1-1_end.png` | `Art/Renders/keyframes/mart/styled/M06_MA-2_end.png` |

- 길이: 4초 · 난이도: 보통 · 예상 10크레딧
- 저장: `Art/Video/mart/MA-2_v01.mp4`
- 특히 볼 것: 마트에서 폰을 드는 공용 영상 (K0-1 · MA-2 · MA-5 · MA-6). 화면 내용은 Unity가 그림

```
Standing still. My right hand leaves the cart handle, goes down to my pocket below the frame and comes back up holding a smartphone upright at chest height. My gaze tilts down to the phone, so the store slides up out of view and the cart basket is seen from above. My left hand stays on the red handle. The phone screen stays plain dark. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works with his back to me, and the shopper on the right reaches toward the shelf and lowers his arm again.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### MA-2r

폰을 주머니에 넣고 고개를 듦 (같이 쓰는 컷: M3-2 · MA-5r · MA-6r)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M06_MA-2_end.png) | ![](../Art/Renders/keyframes/mart/styled/M01_S1-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M06_MA-2_end.png` | `Art/Renders/keyframes/mart/styled/M01_S1-1_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 10크레딧
- 저장: `Art/Video/mart/MA-2r_v01.mp4`
- 특히 볼 것: 폰을 내리는 공용 영상 (MA-2r · MA-5r · MA-6r). 편집에서 2초로 줄여 씀. M3-2도 이 영상을 쓰고 시계 숫자(15:40)는 편집으로 바꿈

```
I lower the phone out of the bottom of the frame and put it in my pocket while lifting my head. My gaze rises from the cart basket to the wide view of the store. My right hand returns to the red handle so both hands grip it at the end. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works with his back to me, and the shopper on the right reaches toward the shelf and lowers his arm again.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### MA-3

할인 안내판 앞으로

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M01_S1-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M07_MA-3_end.png) |
| `Art/Renders/keyframes/mart/styled/M01_S1-1_end.png` | `Art/Renders/keyframes/mart/styled/M07_MA-3_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/mart/MA-3_v01.mp4`
- 특히 볼 것: 1+1 글자와 시계 숫자가 깨지지 않는가

```
I push the cart forward and to the right toward the sale display and stop beside it. As I stop, my gaze rises to the big sale sign on its pole and the cart sinks out of the bottom of the frame. Natural human walking: subtle head bob, smooth start and a gentle stop. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works with his back to me, and the shopper on the right reaches toward the shelf and lowers his arm again. The escalator steps glide upward continuously. The shopper near the toy shelves looks along the shelf with a small head movement.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### MA-8

캠핑 시즌 매대 앞으로

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M01_S1-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M11_MA-8_end.png) |
| `Art/Renders/keyframes/mart/styled/M01_S1-1_end.png` | `Art/Renders/keyframes/mart/styled/M11_MA-8_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/mart/MA-8_v01.mp4`
- 특히 볼 것: 랜턴 불빛이 깜빡이거나 개수가 바뀌지 않는가

```
I turn to the left and push the cart a few steps to the camping-season shelf with lanterns and marshmallow jars, stopping in front of it. Only a corner of the cart remains at the bottom right. Natural human walking: subtle head bob, smooth start and a gentle stop. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works with his back to me, and the shopper on the right reaches toward the shelf and lowers his arm again.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 마트 분기 M1 고기

### M1-1

쇼케이스 앞, 고기 두 구역

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M05_MA-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M14_M1-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M05_MA-1_end.png` | `Art/Renders/keyframes/mart/styled/M14_M1-1_end.png` |

- 길이: 5초 · 난이도: 보통 · 예상 12.5크레딧
- 저장: `Art/Video/mart/M1-1_v01.mp4`
- 특히 볼 것: 어려움. 손가락 수, 팩이 두 개인지, 쇼케이스의 다른 팩이 그대로인지

```
Standing in front of the butcher showcase. Both my hands reach forward into the showcase, pick up one tray of meat each, and bring them back toward me. My gaze follows the trays down, ending with the striped pork belly tray in my left hand and the marbled pork tray in my right hand held side by side above the cart basket. Behind the counter the butcher keeps working with his back to me: his shoulders and arms move a little as he wraps something.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### M1-2

삼겹살 쪽 → 목살 쪽으로 시선이 오감

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M15_M1-2_start.png) | ![](../Art/Renders/keyframes/mart/styled/M16_M1-2_end.png) |
| `Art/Renders/keyframes/mart/styled/M15_M1-2_start.png` | `Art/Renders/keyframes/mart/styled/M16_M1-2_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/mart/M1-2_v01.mp4`
- 특히 볼 것: 가격표의 주황 칸이 글자로 바뀌지 않는가

```
Close on the meat trays in the showcase. My gaze slides slowly to the right, from the striped pork belly trays to the marbled pork neck trays. Nothing else moves.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### M1-1m

폰 메모를 다시 봄

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M05_MA-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M17_M1-1m_end.png) |
| `Art/Renders/keyframes/mart/styled/M05_MA-1_end.png` | `Art/Renders/keyframes/mart/styled/M17_M1-1m_end.png` |

- 길이: 4초 · 난이도: 보통 · 예상 10크레딧
- 저장: `Art/Video/mart/M1-1m_v01.mp4`
- 특히 볼 것: 폰 뒤로 카트 손잡이가 보이는가

```
Standing in front of the showcase. My right hand comes up from my pocket below the frame holding a smartphone upright at chest height, and my gaze tilts down a little toward it. The phone screen stays plain dark. Behind the counter the butcher keeps working with his back to me: his shoulders and arms move a little as he wraps something.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### M1-1mr

메모를 내리고 쇼케이스를 봄

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M17_M1-1m_end.png) | ![](../Art/Renders/keyframes/mart/styled/M05_MA-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M17_M1-1m_end.png` | `Art/Renders/keyframes/mart/styled/M05_MA-1_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 10크레딧
- 저장: `Art/Video/mart/M1-1mr_v01.mp4`
- 특히 볼 것: 편집에서 2초로 줄여 씀

```
I lower the phone out of the bottom of the frame and my gaze rises back to the butcher showcase and the counter behind it. Behind the counter the butcher keeps working with his back to me: his shoulders and arms move a little as he wraps something.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 마트 분기 M2 시식

### M2-1

정육 코너를 보다가 왼쪽 라면 시식대로

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M08_M2-1_start.png) | ![](../Art/Renders/keyframes/mart/styled/M09_M2-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M08_M2-1_start.png` | `Art/Renders/keyframes/mart/styled/M09_M2-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/mart/M2-1_v01.mp4`
- 특히 볼 것: 시식대 직원 · 손님이 얼굴을 돌리지 않는가

```
I turn away from the butcher showcase to the left and walk a few steps to the noodle tasting stand, stopping in front of it. The cart leaves the bottom of the frame as I turn. Natural human walking: subtle head bob, smooth start and a gentle stop. Behind the counter the butcher keeps working with his back to me: his shoulders and arms move a little as he wraps something. At the tasting stand the staff member stirs the pot slowly, thin steam rises from it, and the shopper beside the stand shifts her weight.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### M2-1b

시식대의 라면 냄비 → 시식 컵이 입 쪽으로 올라옴 (동작 도중에 컷)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M19_M2-1b_start.png) | ![](../Art/Renders/keyframes/mart/styled/M20_M2-1b_end.png) |
| `Art/Renders/keyframes/mart/styled/M19_M2-1b_start.png` | `Art/Renders/keyframes/mart/styled/M20_M2-1b_end.png` |

- 길이: 4초 · 난이도: 어려움 · 예상 10크레딧
- 저장: `Art/Video/mart/M2-1b_v01.mp4`
- 특히 볼 것: 어려움. 동작 도중에 컷이므로 컵이 올라오는 중간에서 끝나도 됨. 냄비 · 안내판이 그대로인가

```
Standing at the tasting stand, the camera barely moves. My right hand picks up the small paper tasting cup of noodles from the counter and lifts it toward my mouth, until the cup with its wooden pick fills the lower part of the view. Thin steam rises from the pot and the broth simmers gently; behind the pot the staff member's hands move a little as she arranges the cups, and the shopper in the back shifts slightly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### M2-1c

컵이 내려가며 '맛있네'

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M20_M2-1b_end.png) | ![](../Art/Renders/keyframes/mart/styled/M21_M2-1c_end.png) |
| `Art/Renders/keyframes/mart/styled/M20_M2-1b_end.png` | `Art/Renders/keyframes/mart/styled/M21_M2-1c_end.png` |

- 길이: 4초 · 난이도: 어려움 · 예상 10크레딧
- 저장: `Art/Video/mart/M2-1c_v01.mp4`
- 특히 볼 것: 어려움. 컵 하나만 움직이는가

```
I lower the tasting cup from in front of my face, down and out of the bottom of the frame, so the pot and the sign on the stand are fully visible again. The camera barely moves. Thin steam rises from the pot and the broth simmers gently; behind the pot the staff member's hands move a little as she arranges the cups, and the shopper in the back shifts slightly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### M2-2

라면 묶음을 들어 보고 카트 안에

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M22_M2-2_start.png) | ![](../Art/Renders/keyframes/mart/styled/M23_M2-2_end.png) |
| `Art/Renders/keyframes/mart/styled/M22_M2-2_start.png` | `Art/Renders/keyframes/mart/styled/M23_M2-2_end.png` |

- 길이: 5초 · 난이도: 어려움 · 예상 12.5크레딧
- 저장: `Art/Video/mart/M2-2_v01.mp4`
- 특히 볼 것: 어려움. 쌓인 라면 묶음 개수, 카트 철망이 일그러지지 않는가

```
My hands take one orange noodle multipack from the stack on the counter and lift it up briefly. Then my gaze follows the pack down as I lay it into the shopping cart beside the green box, ending looking straight down into the cart basket. Thin steam rises from the pot and the broth simmers gently; behind the pot the staff member's hands move a little as she arranges the cups, and the shopper in the back shifts slightly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 마트 분기 M4 사진

### M4-2

마시멜로 굽던 사진을 보다가 고개를 들면 매장 시계가 넘어가 있음 (폰은 손에 든 채)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M06_MA-2_end.png) | ![](../Art/Renders/keyframes/mart/styled/M24_M4-2_end.png) |
| `Art/Renders/keyframes/mart/styled/M06_MA-2_end.png` | `Art/Renders/keyframes/mart/styled/M24_M4-2_end.png` |

- 길이: 4초 · 난이도: 보통 · 예상 10크레딧
- 저장: `Art/Video/mart/M4-2_v01.mp4`
- 특히 볼 것: 시계 숫자는 편집으로 바꿈. 영상에서는 15:02 그대로여도 됨

```
I lift my head from the phone to look across the store. The phone stays in my right hand and sinks to the bottom edge of the frame; my left hand stays on the cart handle. The phone screen stays plain dark. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works with his back to me, and the shopper on the right reaches toward the shelf and lowers his arm again.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 마트 분기 M5 장난감

### M5-1

허브에서 오른쪽 안쪽 장난감 섬 앞까지 걸어감 (나도 모르게 끌려가듯)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M01_S1-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M10_M5-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M01_S1-1_end.png` | `Art/Renders/keyframes/mart/styled/M10_M5-1_end.png` |

- 길이: 6초 · 난이도: 쉬움 · 예상 15크레딧
- 저장: `Art/Video/mart/M5-1_v01.mp4`
- 특히 볼 것: 장난감 상자 그림이 깜빡이지 않는가

```
I turn to the right and push the cart slowly, as if drawn in, across the floor to the toy display with coloured boxes and bunting, stopping right in front of it. The cart stays at the bottom of the frame. Natural human walking: subtle head bob, smooth start and a gentle stop. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works with his back to me, and the shopper on the right reaches toward the shelf and lowers his arm again.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### M5-2

쪼그려 앉아 블록 상자를 봄 (천천히 다가감)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M25_M5-2_start.png) | ![](../Art/Renders/keyframes/mart/styled/M26_M5-2_end.png) |
| `Art/Renders/keyframes/mart/styled/M25_M5-2_start.png` | `Art/Renders/keyframes/mart/styled/M26_M5-2_end.png` |

- 길이: 5초 · 난이도: 보통 · 예상 12.5크레딧
- 저장: `Art/Video/mart/M5-2_v01.mp4`
- 특히 볼 것: 보통. 상자 그림(빨간 자동차)이 유지되는가, 손가락 수

```
I crouch down slowly toward the lower shelf of toy boxes. Both my hands take the orange box with the red block car from the shelf and hold it up in front of me until it fills most of the view.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### M5-3

장난감 섬 위의 고양이 인형 → 들고 봄 ('고양이랑 똑같이 생겼네'가 성립하는 순간)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M27_M5-3_start.png) | ![](../Art/Renders/keyframes/mart/styled/M28_M5-3_end.png) |
| `Art/Renders/keyframes/mart/styled/M27_M5-3_start.png` | `Art/Renders/keyframes/mart/styled/M28_M5-3_end.png` |

- 길이: 5초 · 난이도: 보통 · 예상 12.5크레딧
- 저장: `Art/Video/mart/M5-3_v01.mp4`
- 특히 볼 것: 보통. 고양이 인형 얼굴(눈 두 개 · 분홍 코)이 유지되는가

```
Both my hands reach to the dark grey cat plush with the red bow tie on top of the display, lift it off its stand and bring it up close in front of me. My gaze follows the plush as it comes near.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 마트 분기 M6 맥주

### M6-1

할인 안내판 → 사은품 보냉백 (꼬리 생각 '보냉백 콜라보네?')

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M12_M6-1_start.png) | ![](../Art/Renders/keyframes/mart/styled/M13_M6-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M12_M6-1_start.png` | `Art/Renders/keyframes/mart/styled/M13_M6-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/mart/M6-1_v01.mp4`
- 특히 볼 것: 냉장고 앞 손님이 뒷모습 그대로인가

```
My gaze drops from the sale sign and turns to the right, coming to rest on the orange cooler bag displayed on a white pedestal with the drinks fridge behind it. Nothing else moves. The escalator steps glide upward continuously. The shopper standing at the drinks fridge shifts her weight and tilts her head while choosing.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### M6-2

냉장고 속 캔 (천천히 다가감)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M29_M6-2_start.png) | ![](../Art/Renders/keyframes/mart/styled/M30_M6-2_end.png) |
| `Art/Renders/keyframes/mart/styled/M29_M6-2_start.png` | `Art/Renders/keyframes/mart/styled/M30_M6-2_end.png` |

- 길이: 5초 · 난이도: 어려움 · 예상 12.5크레딧
- 저장: `Art/Video/mart/M6-2_v01.mp4`
- 특히 볼 것: 어려움. 캔 디자인(주황 · 남색 띠 · 고양이 얼굴)이 유지되는가. 선반의 캔이 일그러지지 않는가

```
I step slowly closer to the drinks fridge. My right hand pulls the glass door open and takes one orange can with a cat face from the middle shelf, bringing it up close in front of me.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 마트 계산대

### K1-1

계산대로 급하게

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M31_K1-1_start.png) | ![](../Art/Renders/keyframes/mart/styled/M32_K1-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M31_K1-1_start.png` | `Art/Renders/keyframes/mart/styled/M32_K1-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/mart/K1-1_v01.mp4`
- 특히 볼 것: 계산원이 옆모습 그대로이고 얼굴이 생기지 않는가

```
I push the cart quickly down the aisle toward the bright windows and stop at the checkout counter, in front of the cashier's conveyor. Hurried walking with a slight head bob and a quick stop. The cashier scans items with small arm movements, the conveyor belt creeps forward, and any shopper at another lane shifts their weight.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### K2-1

계산대 앞에서 카트 안을 내려다봄

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M32_K1-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M36_K2-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M32_K1-1_end.png` | `Art/Renders/keyframes/mart/styled/M36_K2-1_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 10크레딧
- 저장: `Art/Video/mart/K2-1_v01.mp4`
- 특히 볼 것: 카트 안 물건이 끝 그림과 같은가

```
Standing at the checkout. My gaze drops from the cashier down into my shopping cart, ending looking straight down at the cart basket. My hands leave the handle and drop out of the frame. The cashier scans items with small arm movements, the conveyor belt creeps forward, and any shopper at another lane shifts their weight.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### K3-1

카트 → 계산대 컨베이어

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M38_K3-1_start.png) | ![](../Art/Renders/keyframes/mart/styled/M39_K3-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M38_K3-1_start.png` | `Art/Renders/keyframes/mart/styled/M39_K3-1_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 10크레딧
- 저장: `Art/Video/mart/K3-1_v01.mp4`
- 특히 볼 것: 계산원 얼굴

```
My gaze rises from the cart to the checkout conveyor and the cashier. My hands let go of the handle and drop out of the frame. The cashier scans items with small arm movements, the conveyor belt creeps forward, and any shopper at another lane shifts their weight.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 차

### O-4

주차장에 도착. 고양이가 보임

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C03_O-4_start.png) | ![](../Art/Renders/keyframes/camp/styled/C04_O-4_end.png) |
| `Art/Renders/keyframes/camp/styled/C03_O-4_start.png` | `Art/Renders/keyframes/camp/styled/C04_O-4_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 10크레딧
- 저장: `Art/Video/camp/O-4_v01.mp4`
- 특히 볼 것: 고양이가 걷거나 얼굴이 바뀌지 않는가

```
Sitting in the passenger seat of a parked car. I lean toward the side window and look down through it at the parking lot, where a dark grey cat sits on the asphalt. The cat only flicks its tail.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### K3-2

무릎 위 장바구니 → 창밖 (하늘이 노을에서 밤으로)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C05_K3-2_start.png) | ![](../Art/Renders/keyframes/camp/styled/C06_K3-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C05_K3-2_start.png` | `Art/Renders/keyframes/camp/styled/C06_K3-2_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/K3-2_v01.mp4`
- 특히 볼 것: 하늘이 노을에서 밤으로 바뀌는 것은 편집 · Unity로. 영상은 노을 그대로

```
Sitting in the passenger seat of a moving car with a shopping bag on my lap. My gaze rises from the bag to the side window. Outside, dark pine tree silhouettes slide past slowly against a sunset sky.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 캠핑 도착

### K4-1

입구 팻말을 지나 사이트로 걸어 들어감

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C07_K4-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C08_K4-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C07_K4-1_start.png` | `Art/Renders/keyframes/camp/styled/C08_K4-1_end.png` |

- 길이: 6초 · 난이도: 쉬움 · 예상 15크레딧
- 저장: `Art/Video/camp/K4-1_v01.mp4`
- 특히 볼 것: 팻말 그림(텐트 · 나무 · 불 · 화살표)이 글자로 바뀌지 않는가

```
I walk past the wooden campsite sign and on into our campsite, toward the table, the grill and the two empty chairs, and slow to a stop behind the chairs. Natural human walking: subtle head bob, smooth start and a gentle stop. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### K4-2

앉으며 건너편 친구 자리를 봄

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C08_K4-1_end.png) | ![](../Art/Renders/keyframes/camp/styled/C09_K4-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C08_K4-1_end.png` | `Art/Renders/keyframes/camp/styled/C09_K4-2_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/K4-2_v01.mp4`
- 특히 볼 것: 앉는 느낌(카메라가 낮아짐)이 자연스러운가

```
I take the last steps to my chair and sit down, so the camera moves forward and lowers to seated height, looking across the grill and the table toward the fire. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### C0-1

건너편 자리 → 그릴

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C09_K4-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C10_C0-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C09_K4-2_end.png` | `Art/Renders/keyframes/camp/styled/C10_C0-1_end.png` |

- 길이: 4초 · 난이도: 보통 · 예상 10크레딧
- 저장: `Art/Video/camp/C0-1_v01.mp4`
- 특히 볼 것: 보통. 집게가 두 개로 늘어나지 않는가, 소매는 회색

```
Seated. My gaze lowers to the grill in front of me. My right hand comes in from the right side of the frame and takes hold of the handle of the tongs that are resting on the grill. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### C0-2

그릴 → (왼쪽 조리대의 친구들을 봤다가) → 정면 허브

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C10_C0-1_end.png) | ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C10_C0-1_end.png` | `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` |

- 길이: 5초 · 난이도: 보통 · 예상 12.5크레딧
- 저장: `Art/Video/camp/C0-2_v01.mp4`
- 특히 볼 것: 마지막 프레임이 캠핑 허브 그림과 같은가 (여기서 생각을 고름)

```
I let go of the tongs, leaving them resting on the grill, and my hand leaves the frame to the right. My gaze rises, glances left at the two friends at the prep table, then settles on the wide view of the campsite. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 캠핑 초기 생각

### CA-4

폰을 들어 요일을 봄 (같이 쓰는 컷: C5-1m · C5-1i · C5-1s)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C15_CA-4_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C15_CA-4_end.png` |

- 길이: 4초 · 난이도: 보통 · 예상 10크레딧
- 저장: `Art/Video/camp/CA-4_v01.mp4`
- 특히 볼 것: 캠핑에서 폰을 드는 공용 영상 (CA-4 · C5-1m · C5-1i · C5-1s)

```
Seated. My right hand reaches to the table, picks up the smartphone lying there and raises it upright in front of me at chest height. My gaze tilts down to the phone. The phone screen stays plain dark. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### CA-4r

폰을 내리고 정면을 봄

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C15_CA-4_end.png) | ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C15_CA-4_end.png` | `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 10크레딧
- 저장: `Art/Video/camp/CA-4r_v01.mp4`
- 특히 볼 것: 편집에서 2초로 줄여 씀

```
I lower the phone and put it back on the table, and my hand leaves the frame. My gaze rises to the wide view of the campsite. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### CA-5

테이블 위 폰을 봄

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C16_CA-5_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C16_CA-5_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 10크레딧
- 저장: `Art/Video/camp/CA-5_v01.mp4`

```
Seated. My gaze turns down and to the left, toward the table where my phone lies, taking in the backpack and the cooler on the ground beside it. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### CA-5r

정면으로 시선이 돌아옴

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C16_CA-5_end.png) | ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C16_CA-5_end.png` | `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 10크레딧
- 저장: `Art/Video/camp/CA-5r_v01.mp4`
- 특히 볼 것: 편집에서 2초로 줄여 씀

```
My gaze returns from the table up and to the right, back to the wide view of the campsite. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### CA-6

테이블을 훑어봄 (같이 쓰는 컷: C2-1)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C17_CA-6_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C17_CA-6_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 10크레딧
- 저장: `Art/Video/camp/CA-6_v01.mp4`
- 특히 볼 것: C2-1과 같이 쓰는 영상

```
Seated. My gaze lowers and drifts left across the camp table, over the bowls, plates and the white plastic bag, with the grill at the bottom of the view. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### CA-6r

정면으로 시선이 돌아옴

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C17_CA-6_end.png) | ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C17_CA-6_end.png` | `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 10크레딧
- 저장: `Art/Video/camp/CA-6r_v01.mp4`
- 특히 볼 것: 편집에서 2초로 줄여 씀

```
My gaze rises from the table back to the wide view of the campsite. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### CA-7

고개를 숙여 그릴을 멍하니 봄

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C18_CA-7_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C18_CA-7_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 10크레딧
- 저장: `Art/Video/camp/CA-7_v01.mp4`

```
Seated. I let my head sink and stare blankly down at the grill and the meat on it. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### CA-7r

정면으로 시선이 돌아옴

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C18_CA-7_end.png) | ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C18_CA-7_end.png` | `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 10크레딧
- 저장: `Art/Video/camp/CA-7r_v01.mp4`
- 특히 볼 것: 편집에서 2초로 줄여 씀

```
I lift my head from the grill back to the wide view of the campsite. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 캠핑 분기 C1 주변

### C1-1

그릴 너머 → 화로대 불꽃 (꼬리 생각: 따뜻하다)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C12_C1-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C13_C1-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C12_C1-1_start.png` | `Art/Renders/keyframes/camp/styled/C13_C1-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/C1-1_v01.mp4`

```
Seated. I lean slowly forward, past the grill, toward the fire pit, until the flames, the white chair and the axe in the stump fill the view. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### C1b-1

그릴 너머 → 장작 더미와 도끼 (꼬리 생각: 장작 저거 직접 하신건가)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C21_C1b-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C21_C1b-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/C1b-1_v01.mp4`

```
Seated. My gaze turns slowly to the right, to the stack of firewood and the axe stuck in the stump beside the fire. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### C1c-1

그릴 너머 → 옆 사이트 가족 (꼬리 생각: 우리 가족도 나중에)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C11_C1c-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C11_C1c-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/C1c-1_v01.mp4`
- 특히 볼 것: 가족이 뒷모습 그대로인가

```
Seated. My gaze turns to the right and lifts a little, past the fire and the firewood, to the neighbouring campsite where a family stands in the distance. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. The neighbouring family is alive: the man in blue shifts his weight, the children fidget, the adults by the far tent talk with small gestures. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### C1c-2

옆 사이트 가족의 자리를 오래 봄

| 시작 프레임 (끝 프레임 없음) |
| --- |
| ![](../Art/Renders/keyframes/camp/styled/C22_C1c-2_start.png) |
| `Art/Renders/keyframes/camp/styled/C22_C1c-2_start.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/C1c-2_v01.mp4`
- 특히 볼 것: 시작 그림만 넣음 (끝 그림 없음). 거의 정지

```
A long, still look at the neighbouring family's campsite. The camera does not move. Only the lantern light wavers very slightly. The man in blue in front moves his arms, the child at the table fidgets, the two adults by the tent talk with small gestures and the small child between them takes a step; nobody leaves their place. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 캠핑 분기 C2 친구

### C2b-1

허브 → 웃음소리가 나는 조리대 · 텐트 쪽 친구들 ('왜 이리 웃음 소리가'가 성립하는 순간)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C23_C2b-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C23_C2b-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/C2b-1_v01.mp4`
- 특히 볼 것: 친구 둘이 뒷모습 그대로인가

```
Seated. My gaze turns to the left, toward the laughter, to the two friends at the prep table in front of the glowing tent. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 캠핑 분기 C3 불

### C3-1

불꽃 근접, 아주 느리게 다가감

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C19_C3-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C20_C3-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C19_C3-1_start.png` | `Art/Renders/keyframes/camp/styled/C20_C3-1_end.png` |

- 길이: 6초 · 난이도: 쉬움 · 예상 15크레딧
- 저장: `Art/Video/camp/C3-1_v01.mp4`
- 특히 볼 것: 불꽃 모양이 로우폴리 그대로인가 (사실적인 불로 바뀌면 다시)

```
Very slow push-in on the flames of the fire pit. Nothing else moves; only the flames flicker. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 캠핑 분기 C4 하늘

### C4-1

허브 → 연기를 따라 밤하늘

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C14_C4-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C14_C4-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/C4-1_v01.mp4`

```
Seated. My gaze follows the ribbon of smoke slowly upward, past the string lights, until only the dark night sky with small stars and the thin smoke trail fill the view. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### C4-2

별을 오래 올려다봄

| 시작 프레임 (끝 프레임 없음) |
| --- |
| ![](../Art/Renders/keyframes/camp/styled/C24_C4-2_start.png) |
| `Art/Renders/keyframes/camp/styled/C24_C4-2_start.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/C4-2_v01.mp4`
- 특히 볼 것: 시작 그림만 넣음 (끝 그림 없음). 거의 정지

```
A long, still look up at the night sky. The camera does not move. A few stars twinkle faintly and the thin smoke trail drifts very slowly. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 캠핑 분기 C6 친구

### C6a-1

테이블 → 조리대의 친구들 눈치를 살핌 (꼬리 생각: 애들 화 많이 났을까)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C25_C6a-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C25_C6a-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/C6a-1_v01.mp4`

```
Seated. My gaze turns to the left and settles on the two friends working at the prep table under the tarp, watching them from where I sit. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### C6b-1

테이블의 장 본 봉지 → 일어나 민수가 있는 조리대로 감

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C26_C6b-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C26_C6b-1_end.png` |

- 길이: 6초 · 난이도: 쉬움 · 예상 15크레딧
- 저장: `Art/Video/camp/C6b-1_v01.mp4`
- 특히 볼 것: 일어나서 걷는 컷. 친구가 뒷모습 그대로인가, 텐트 앞 운동화

```
I stand up from my chair and walk to the left, to the prep table under the tarp, stopping next to the friend who is bending over the green box. Natural human walking: subtle head bob, smooth start and a gentle stop. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### C6c-1

테이블을 훑어봄 → 일어나 조리대의 스피커로 감

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C27_C6c-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C27_C6c-1_end.png` |

- 길이: 6초 · 난이도: 쉬움 · 예상 15크레딧
- 저장: `Art/Video/camp/C6c-1_v01.mp4`
- 특히 볼 것: 스피커(검은 원통 + 고리 끈)가 유지되는가

```
I stand up from my chair and walk to the left, right up to the prep table, stopping with the small dark cylindrical speaker on the table in the middle of my view. Natural human walking: subtle head bob, smooth start and a gentle stop. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 캠핑 탄 고기

### T-1

화로대 쪽 → 그릴

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C28_T-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C29_T-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C28_T-1_start.png` | `Art/Renders/keyframes/camp/styled/C29_T-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/T-1_v01.mp4`
- 특히 볼 것: 고기는 끝 그림에서만 검게 탐. 움직이는 동안 그릴이 화면 밖이므로 갑자기 변하는 것처럼 보이지 않는가

```
My gaze swings back from the fire pit and the neighbours, down to the grill right in front of me, where the meat has burnt black. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. Thin smoke rises from the meat on the grill. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### T-3

탄 고기 → 조리대 쪽에서 오는 친구. '키친타월 좀 갖다줘'

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C31_T-3_start.png) | ![](../Art/Renders/keyframes/camp/styled/C32_T-3_end.png) |
| `Art/Renders/keyframes/camp/styled/C31_T-3_start.png` | `Art/Renders/keyframes/camp/styled/C32_T-3_end.png` |

- 길이: 5초 · 난이도: 어려움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/T-3_v01.mp4`
- 특히 볼 것: 11/29: 친구가 실제로 다가옴 (끝 그림을 새로 만듦). 다가오는 친구의 얼굴 · 턱이 한 번도 화면에 들어오지 않는가, 조리대에 친구가 둘로 늘지 않는가

```
My gaze rises from the burnt meat on the grill, up and to the left, toward the prep table under the tarp. While my gaze rises, one friend, the woman in the olive-green top, walks over from the prep table and stops right in front of my table at the right edge of the frame, facing me. She is only ever visible from the neck down: her head stays above the top edge of the frame the whole time. The other friend keeps rummaging in the green box at the prep table with his back to me. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 캠핑 엔딩 E1

### E1-1

테이블에서 뒤로 빠짐

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C33_E1-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C34_E1-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C33_E1-1_start.png` | `Art/Renders/keyframes/camp/styled/C34_E1-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/E1-1_v01.mp4`

```
I lean back slowly in my chair, so the camera pulls back a little from the table with the leftover dishes and the edge of the grill comes into view on the right. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### E1-1d

음료 캔 버전

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C36_E1-1d_start.png) | ![](../Art/Renders/keyframes/camp/styled/C37_E1-1d_end.png) |
| `Art/Renders/keyframes/camp/styled/C36_E1-1d_start.png` | `Art/Renders/keyframes/camp/styled/C37_E1-1d_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/E1-1d_v01.mp4`
- 특히 볼 것: 음료 캔 버전 (M3일 때만)

```
I lean back slowly in my chair, so the camera pulls back a little from the table with the leftover dishes and the silver drink can, and the edge of the grill comes into view on the right. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 캠핑 엔딩 E2

### E2-1

그릴 → 왼쪽 텐트

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C38_E2-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C39_E2-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C38_E2-1_start.png` | `Art/Renders/keyframes/camp/styled/C39_E2-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/E2-1_v01.mp4`

```
My gaze rises from the grill and turns to the left, up to the two friends at the prep table in front of the glowing tent under the tarp. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### E2-1b

맥주 버전

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C41_E2-1b_start.png) | ![](../Art/Renders/keyframes/camp/styled/C42_E2-1b_end.png) |
| `Art/Renders/keyframes/camp/styled/C41_E2-1b_start.png` | `Art/Renders/keyframes/camp/styled/C42_E2-1b_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/E2-1b_v01.mp4`
- 특히 볼 것: 맥주 버전 (M6일 때). 식탁의 주황 캔 두 개가 유지되는가

```
My gaze rises from the grill and turns to the left, up to the two friends at the prep table in front of the glowing tent under the tarp. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### E2-2

텐트 → (폰 진동) → 텐트 입구

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C39_E2-1_end.png) | ![](../Art/Renders/keyframes/camp/styled/C40_E2-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C39_E2-1_end.png` | `Art/Renders/keyframes/camp/styled/C40_E2-2_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 10크레딧
- 저장: `Art/Video/camp/E2-2_v01.mp4`
- 특히 볼 것: 아주 작은 움직임. 끝 그림 오른쪽 아래에 라면 봉지가 드러남

```
A small shift of my gaze, a little down and to the right, toward the entrance of the tent behind the friends. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 캠핑 엔딩 E3

### E3-1

추가 물건을 들고 이야기를 시작함 → 건너편 친구 자리

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C43_E3-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C44_E3-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C43_E3-1_start.png` | `Art/Renders/keyframes/camp/styled/C44_E3-1_end.png` |

- 길이: 5초 · 난이도: 보통 · 예상 12.5크레딧
- 저장: `Art/Video/camp/E3-1_v01.mp4`
- 특히 볼 것: 보통. 봉지 그림(그릇 · 면)이 유지되는가

```
Holding the orange noodle packet in both hands in front of me. My gaze lifts from the packet and turns left to the two friends at the prep table, while the packet stays in my hands and slides to the lower right of the frame. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### E3-1b

맥주 버전

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C47_E3-1b_start.png) | ![](../Art/Renders/keyframes/camp/styled/C48_E3-1b_end.png) |
| `Art/Renders/keyframes/camp/styled/C47_E3-1b_start.png` | `Art/Renders/keyframes/camp/styled/C48_E3-1b_end.png` |

- 길이: 5초 · 난이도: 보통 · 예상 12.5크레딧
- 저장: `Art/Video/camp/E3-1b_v01.mp4`
- 특히 볼 것: 보통. 맥주 버전. 캔 디자인이 유지되는가

```
Holding the orange cat-face can in my right hand in front of me. My gaze lifts and turns left to the two friends at the prep table, while the can stays in my hand at the right of the frame. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### E3-2

화제가 바뀔 때마다 시선이 다른 친구 쪽으로

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C45_E3-2_start.png) | ![](../Art/Renders/keyframes/camp/styled/C46_E3-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C45_E3-2_start.png` | `Art/Renders/keyframes/camp/styled/C46_E3-2_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/E3-2_v01.mp4`
- 특히 볼 것: 식탁의 라면 봉지가 시작과 끝 모두에 있음

```
My gaze turns slowly to the right, from the friends at the prep table, across the chairs and the fire, to the firewood and the neighbouring campsite. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 캠핑 엔딩 E5

### E5-1

새 고기를 올린 그릴 → 테이블 위 추가 물건에 꽂힘

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C38_E2-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C51_E5-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C38_E2-1_start.png` | `Art/Renders/keyframes/camp/styled/C51_E5-1_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 10크레딧
- 저장: `Art/Video/camp/E5-1_v01.mp4`

```
My gaze lifts a little from the grill with the fresh meat to the table behind it, coming to rest on the orange noodle packet lying in front of the plates. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### E5-1b

맥주 버전

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C41_E2-1b_start.png) | ![](../Art/Renders/keyframes/camp/styled/C55_E5-1b_end.png) |
| `Art/Renders/keyframes/camp/styled/C41_E2-1b_start.png` | `Art/Renders/keyframes/camp/styled/C55_E5-1b_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 10크레딧
- 저장: `Art/Video/camp/E5-1b_v01.mp4`
- 특히 볼 것: 맥주 버전

```
My gaze lifts a little from the grill with the fresh meat to the table behind it, coming to rest on the two orange cans standing beside the plates. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### E5-2

테이블의 라면 봉지를 집어 가슴 앞으로 들고 뜯기 시작함 (동작 도중에 컷)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C52_E5-2_start.png) | ![](../Art/Renders/keyframes/camp/styled/C53_E5-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C52_E5-2_start.png` | `Art/Renders/keyframes/camp/styled/C53_E5-2_end.png` |

- 길이: 5초 · 난이도: 어려움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/E5-2_v01.mp4`
- 특히 볼 것: 어려움. 동작 도중에 컷이므로 뜯기 시작하는 데서 끝남. 손가락 수

```
My gaze tilts down as both my hands bring the orange noodle packet up in front of my chest. My fingers grip the top edge of the packet and begin to tear it open. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### E5-2c

코펠이 그릴 위에

| 시작 프레임 (끝 프레임 없음) |
| --- |
| ![](../Art/Renders/keyframes/camp/styled/C54_E5-2c_start.png) |
| `Art/Renders/keyframes/camp/styled/C54_E5-2c_start.png` |

- 길이: 5초 · 난이도: 어려움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/E5-2c_v01.mp4`
- 특히 볼 것: 시작 그림만 넣음 (끝 그림 없음). 코펠 · 고기가 움직이지 않는가

```
A still look down at the grill: a silver camping pot filled with water sits on the grate beside the strips of meat. The camera does not move. Thin steam begins to rise from the water and the coals glow. The water surface trembles and the meat sizzles with a thin wisp of smoke. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### E5-2b

맥주 버전

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C56_E5-2b_start.png) | ![](../Art/Renders/keyframes/camp/styled/C57_E5-2b_end.png) |
| `Art/Renders/keyframes/camp/styled/C56_E5-2b_start.png` | `Art/Renders/keyframes/camp/styled/C57_E5-2b_end.png` |

- 길이: 5초 · 난이도: 어려움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/E5-2b_v01.mp4`
- 특히 볼 것: 어려움. 맥주 버전. 캔 디자인, 손가락 수

```
Holding the orange cat-face can in my right hand above the grill. I raise the can up and forward in a toast toward the friends, and my gaze rises with it to the campsite and the fire. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it with small arm movements and the one beside him shifts her weight and moves an arm; both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, its small figures move a little: the adults shift their weight and gesture, a child takes a step or two. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```


---

## 캠핑 엔딩 E6

### E6-1

접시 → 왼쪽 아래 가방

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C58_E6-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C59_E6-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C58_E6-1_start.png` | `Art/Renders/keyframes/camp/styled/C59_E6-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/E6-1_v01.mp4`

```
My gaze turns down and to the left, from the table with the leftover dishes to the cooler box and the olive backpack on the ground. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### E6-1d

음료 캔 버전

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C61_E6-1d_start.png) | ![](../Art/Renders/keyframes/camp/styled/C62_E6-1d_end.png) |
| `Art/Renders/keyframes/camp/styled/C61_E6-1d_start.png` | `Art/Renders/keyframes/camp/styled/C62_E6-1d_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/E6-1d_v01.mp4`
- 특히 볼 것: 음료 캔 버전 (M3일 때만)

```
My gaze turns down and to the left, from the table with the leftover dishes and the silver drink can to the cooler box and the olive backpack on the ground. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### E6-2

가방 → 접시

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C59_E6-1_end.png) | ![](../Art/Renders/keyframes/camp/styled/C58_E6-1_start.png) |
| `Art/Renders/keyframes/camp/styled/C59_E6-1_end.png` | `Art/Renders/keyframes/camp/styled/C58_E6-1_start.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/E6-2_v01.mp4`

```
My gaze returns from the cooler box and the backpack on the ground, up and to the right, back to the table with the leftover dishes. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

### E6-3

접시 → 바닥 얼룩

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C58_E6-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C60_E6-3_end.png) |
| `Art/Renders/keyframes/camp/styled/C58_E6-1_start.png` | `Art/Renders/keyframes/camp/styled/C60_E6-3_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 12.5크레딧
- 저장: `Art/Video/camp/E6-3_v01.mp4`
- 특히 볼 것: 얼룩 모양이 끝 그림과 같은가

```
My gaze drops from the table straight down to the ground near my feet, where a reddish sauce stain and a crumpled napkin lie. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot, no cuts, no zoom effects.
```

