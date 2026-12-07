# 영상 생성 명세서 (본 제작 2단계)

> 이 문서는 `python Tools/build_video_spec.py`가 만든다. 고칠 때는 스크립트의 `JOBS`를 고치고 다시 실행한다.
> 그림과 함께 보려면 `Docs/VIDEO_SPEC.html`을 브라우저로 연다 (같은 내용, 프롬프트 복사 단추 있음).
> 키 프레임 118장은 모두 완성됐다 (`Art/Renders/keyframes/{mart,camp}/styled/`). 여기서는 그 그림을 시작 · 끝 프레임으로 넣어 영상을 만든다.

## 한눈에

| 항목 | 값 |
| --- | --- |
| 만들 영상 | **93개** (마트 33 · 캠핑/차 60), 그중 어려움 11개 |
| 예상 크레딧 | Kling 3.0 (pro · 소리 끔) 기준 한 번씩 **약 796크레딧** (초당 1.75, 합계 455초). 다시 뽑기를 넉넉히 잡아 1.5배면 약 1194 |
| 비교 | MAGI-2로 전부 뽑으면 약 1158크레딧 (초당 2.5, 가장 짧은 길이 4초). Kling으로 두 번 안 되는 컷에만 쓴다 |
| 견적 날짜 | 2026-12-04, Higgsfield 견적 도구 (Kling 3.0 pro · 소리 끔: 3초 5.25 · 5초 8.75 / MAGI-2 5초 12.5 / Wan 3.0 1080p 5초 15). 요금은 바뀔 수 있으니 생성 직전의 견적을 따른다 |

## 공통 설정

| 항목 | 값 |
| --- | --- |
| 모델 | **Kling 3.0** (`kling3_0`, mode `pro`, sound `off`). 시작 · 끝 프레임 지원, 길이 3~15초. Higgsfield MCP로 생성 (`Tools/video_run.py`). 두 번 뽑아도 안 되면 MAGI-2 |
| 시작 프레임 · 끝 프레임 | **시작 그림만 넣는다** (12/7 결정). 시작 · 끝 그림에 같은 물건이 함께 보이면 두 그림의 작은 차이 때문에 영상 중간에 물건 · 색이 바뀌므로, 끝 그림은 두 화면에 같은 물건이 하나도 없는 6개 컷(C4-1 · M1-2 · M2-1 · M4-2p · T-1b · T-1c)에만 넣는다. 나머지 컷의 끝 그림은 검수 기준. 이어지는 컷은 앞 영상의 마지막 프레임에서 시작 |
| 화면비 · 해상도 | 16:9 · 1080p. 그림은 1672×941이지만 그대로 넣는다 (따로 키우지 않음) |
| 길이 | 컷마다 표의 값. 5초 고정이 아니라 움직임에 맞춘 3~10초 (걷는 거리 · 고개 회전량 · 손 동작 수로 정함. 스크립트의 `SEC`). 가장 짧은 길이는 3초 |
| 소리 | **끔** (sound off). 소리는 따로 만든다 |
| 프롬프트 다듬기 | 적힌 그대로 넣는다 (고쳐 쓰지 않음) |
| 저장 | 표의 경로. 다시 뽑으면 `_v02`, `_v03`. 버린 것도 지우지 않는다 |
| 다시 뽑기 | 같은 설정으로 최대 2번. 그래도 안 되면 메모를 남기고 다음 컷으로 |
| 기록 | 뽑을 때마다 `Docs/SHOT_LOG.md`에 한 줄 |

## 순서

1. **먼저 6개만** 뽑아서 같이 본다: O-2 · S1-1 · MA-2 · C4-1 · C6b-1 · M2-1b (차로 도착 / 걷기 / 폰 들기 / 고개 들기 / 일어나 걷기 / 손 동작). 여기서 모델과 프롬프트 말투를 확정한다.
2. 괜찮으면 아래 표의 순서대로 묶음 하나씩. 묶음이 끝날 때마다 확인을 받는다.
3. 어려움 컷은 맨 나중에. 다시 뽑을 횟수를 넉넉히 잡는다.

## 받은 뒤 확인 (영상마다)

1. 첫 프레임이 넣은 그림과 같은가. 끝 그림을 넣은 영상은 마지막 프레임도 같은가. 끝 그림을 넣지 않은 영상은 끝 장면이 기준 그림과 같은 구도에 이르렀는가, 그리고 처음에 보이던 물건 · 색이 끝까지 그대로인가 (화면 전체 평균이 아니라 물체별로 확대해서)
2. 물건이 일그러지거나 개수가 바뀌거나 새로 생기지 않는가
3. 사람 얼굴이 생기지 않았는가, 글자가 생기거나 바뀌지 않았는가
4. 로우폴리 모양과 색이 유지되는가 (사실적인 질감 · 새 그림자가 생기면 다시)
5. 손이 나오는 컷: 손가락 수, 회색 후드 소매
6. 1인칭으로 보이는가: 고개 · 몸이 사람처럼 움직이는가 (일정한 속도로 미끄러지는 팬 · 달리 · 짐벌처럼 보이면 다시). 반대로 너무 흔들리지 않는가
7. 배경 사람이 마네킹처럼 멈춰 있지 않은가. 반대로 걸어 나가거나, 얼굴을 이쪽으로 돌리거나, 사람 수가 바뀌지 않는가

1~3이 안 되면 다시 뽑는다. 4~7만 아쉬우면 프롬프트의 움직임 문장만 고쳐 한 번 더.

## 영상으로 만들지 않는 컷

- S1-3: 허브 화면에서 멈춤. 영상 없이 Unity가 마지막 프레임을 정지
- M3-1 · M4-1 · M3-1s · M3-1c · M3-1g · M3-1n · M4-1g: 폰 근접 그림 + Unity 화면 (영상 없음)
- K0-1 · M3-1sp · M4-1p · M4-1gp: 친구 전화 · 허브가 아닌 자리의 폰 화면(M3-1sp · M4-1p · M4-1gp): 장소가 안 보이는 폰 근접 그림 + Unity 화면 (영상 없음). 전화는 앞 영상이 끝나기 1초 전부터 벨소리를 겹침
- O-3: 차 안 폰 근접 그림 + Unity 화면 (영상 없음)
- 근접 그림 컷(K2a-1 · K2b-1 · K2d-1 · K2f-1 · K2h-1 · K2k-1 · K2m-1 · K2n-1 · M1-3 · T-2 · E1-2 · E4-1 · E4-2과 그 음료 캔 버전): 정지 그림 + Unity의 미세한 흔들림

## 전체 목록

| # | 영상 | 같이 쓰는 컷 | 시작 → 끝 | 길이 | 난이도 | 크레딧 |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | [O-2](#o-2) | - | C70 → (C71) | 6초 | 보통 | 10.5 |
| 2 | [O-4](#o-4) | - | C03 → (C04) | 5초 | 쉬움 | 8.75 |
| 3 | [S0-1](#s0-1) | - | M02 → (M03) | 6초 | 보통 | 10.5 |
| 4 | [S0-2](#s0-2) | - | M03 → (M04) | 4초 | 보통 | 7 |
| 5 | [S1-1](#s1-1) | - | M04 → (M01) | 7초 | 쉬움 | 12.25 |
| 6 | [MA-1](#ma-1) | - | M01 → (M05) | 7초 | 쉬움 | 12.25 |
| 7 | [MA-2](#ma-2) | MA-5 · MA-6 | M01 → (M06) | 4초 | 보통 | 7 |
| 8 | [MA-8w](#ma-8w) | - | M11 → (M05) | 6초 | 쉬움 | 10.5 |
| 9 | [M6-1w](#m6-1w) | - | M13 → (M10) | 8초 | 쉬움 | 14 |
| 10 | [M3-2p](#m3-2p) | - | M46 → (M49) | 4초 | 보통 | 7 |
| 11 | [M4-2p](#m4-2p) | - | M46 → M11 | 4초 | 보통 | 7 |
| 12 | [M4-2t](#m4-2t) | - | M46 → (M10) | 4초 | 보통 | 7 |
| 13 | [MA-2r](#ma-2r) | MA-5r · MA-6r | M06 → (M01) | 3초 | 쉬움 | 5.25 |
| 14 | [M3-2](#m3-2) | - | M06 → (M45) | 4초 | 어려움 | 7 |
| 15 | [MA-3](#ma-3) | - | M01 → (M07) | 6초 | 쉬움 | 10.5 |
| 16 | [MA-8](#ma-8) | - | M01 → (M11) | 5초 | 쉬움 | 8.75 |
| 17 | [M1-1](#m1-1) | - | M05 → (M14) | 5초 | 보통 | 8.75 |
| 18 | [M1-2](#m1-2) | - | M15 → M16 | 6초 | 쉬움 | 10.5 |
| 19 | [M1-1m](#m1-1m) | - | M05 → (M17) | 4초 | 보통 | 7 |
| 20 | [M1-1mr](#m1-1mr) | - | M17 → (M05) | 3초 | 쉬움 | 5.25 |
| 21 | [M2-1](#m2-1) | - | M08 → M09 | 4초 | 쉬움 | 7 |
| 22 | [M2-1b](#m2-1b) | - | M19 → (M20) | 4초 | 어려움 | 7 |
| 23 | [M2-1c](#m2-1c) | - | M20 → (M21) | 4초 | 어려움 | 7 |
| 24 | [M2-2](#m2-2) | - | M22 → (M23) | 6초 | 어려움 | 10.5 |
| 25 | [M4-2](#m4-2) | - | M06 → (M24) | 4초 | 보통 | 7 |
| 26 | [M5-1](#m5-1) | - | M01 → (M10) | 10초 | 쉬움 | 17.5 |
| 27 | [M5-2a](#m5-2a) | - | M10 → (M25) | 4초 | 어려움 | 7 |
| 28 | [M5-2](#m5-2) | - | M25 → (M26) | 5초 | 보통 | 8.75 |
| 29 | [M5-3](#m5-3) | - | M27 → (M28) | 5초 | 보통 | 8.75 |
| 30 | [M6-1](#m6-1) | - | M12 → (M13) | 4초 | 쉬움 | 7 |
| 31 | [M6-2](#m6-2) | - | M29 → (M30) | 6초 | 어려움 | 10.5 |
| 32 | [K1-1](#k1-1) | - | M31 → (M32) | 6초 | 쉬움 | 10.5 |
| 33 | [K2-1](#k2-1) | - | M32 → (M36) | 4초 | 쉬움 | 7 |
| 34 | [K2h-1](#k2h-1) | - | M40 → (시작만) | 3초 | 보통 | 5.25 |
| 35 | [K3-1](#k3-1) | - | M38 → (M39) | 3초 | 쉬움 | 5.25 |
| 36 | [K3-1b](#k3-1b) | - | C63 → (C64) | 5초 | 보통 | 8.75 |
| 37 | [K3-2](#k3-2) | - | C05 → (C06) | 5초 | 쉬움 | 8.75 |
| 38 | [K3-3](#k3-3) | - | C73 → (C07) | 6초 | 쉬움 | 10.5 |
| 39 | [K4-1](#k4-1) | - | C07 → (C08) | 7초 | 쉬움 | 12.25 |
| 40 | [K4-2](#k4-2) | - | C08 → (C09) | 6초 | 쉬움 | 10.5 |
| 41 | [C0-1](#c0-1) | - | C09 → (C10) | 9초 | 어려움 | 15.75 |
| 42 | [C0-2](#c0-2) | - | C10 → (C01) | 5초 | 보통 | 8.75 |
| 43 | [CA-4](#ca-4) | C5-1m · C5-1i · C5-1s | C01 → (C15) | 4초 | 보통 | 7 |
| 44 | [CA-4r](#ca-4r) | - | C15 → (C01) | 3초 | 쉬움 | 5.25 |
| 45 | [CA-5](#ca-5) | - | C01 → (C16) | 4초 | 쉬움 | 7 |
| 46 | [CA-5r](#ca-5r) | - | C16 → (C01) | 4초 | 쉬움 | 7 |
| 47 | [CA-6](#ca-6) | C2-1 | C01 → (C17) | 4초 | 쉬움 | 7 |
| 48 | [CA-6r](#ca-6r) | - | C17 → (C01) | 4초 | 쉬움 | 7 |
| 49 | [CA-7](#ca-7) | - | C01 → (C18) | 4초 | 쉬움 | 7 |
| 50 | [CA-7r](#ca-7r) | - | C18 → (C01) | 3초 | 쉬움 | 5.25 |
| 51 | [C1-1](#c1-1) | - | C12 → (C13) | 5초 | 쉬움 | 8.75 |
| 52 | [C1b-1](#c1b-1) | - | C01 → (C21) | 5초 | 쉬움 | 8.75 |
| 53 | [C1c-1](#c1c-1) | - | C01 → (C11) | 5초 | 쉬움 | 8.75 |
| 54 | [C1c-2](#c1c-2) | - | C22 → (시작만) | 5초 | 쉬움 | 8.75 |
| 55 | [C2b-1](#c2b-1) | - | C01 → (C23) | 5초 | 쉬움 | 8.75 |
| 56 | [C3-1](#c3-1) | - | C19 → (C20) | 6초 | 쉬움 | 10.5 |
| 57 | [C4-1](#c4-1) | - | C01 → C14 | 6초 | 쉬움 | 10.5 |
| 58 | [C4-2](#c4-2) | - | C24 → (시작만) | 5초 | 쉬움 | 8.75 |
| 59 | [C6a-1](#c6a-1) | - | C01 → (C25) | 5초 | 쉬움 | 8.75 |
| 60 | [C6b-1](#c6b-1) | - | C01 → (C26) | 6초 | 쉬움 | 10.5 |
| 61 | [C6c-1](#c6c-1) | - | C01 → (C27) | 6초 | 쉬움 | 10.5 |
| 62 | [T-1b](#t-1b) | - | C26 → C69 | 5초 | 쉬움 | 8.75 |
| 63 | [T-1c](#t-1c) | - | C27 → C69 | 5초 | 쉬움 | 8.75 |
| 64 | [T-1](#t-1) | - | C28 → (C29) | 4초 | 쉬움 | 7 |
| 65 | [T-2](#t-2) | - | C29 → (C30) | 4초 | 보통 | 7 |
| 66 | [T-3](#t-3) | - | C31 → (C32) | 6초 | 어려움 | 10.5 |
| 67 | [E1-1](#e1-1) | - | C33 → (C34) | 5초 | 쉬움 | 8.75 |
| 68 | [E1-1d](#e1-1d) | - | C36 → (C37) | 5초 | 쉬움 | 8.75 |
| 69 | [E2-1](#e2-1) | - | C38 → (C39) | 5초 | 쉬움 | 8.75 |
| 70 | [E2-1b](#e2-1b) | - | C41 → (C42) | 5초 | 쉬움 | 8.75 |
| 71 | [E2-2](#e2-2) | - | C39 → (C40) | 3초 | 쉬움 | 5.25 |
| 72 | [E2-2b](#e2-2b) | - | C42 → (C74) | 3초 | 쉬움 | 5.25 |
| 73 | [E3-1](#e3-1) | - | C43 → (C44) | 5초 | 보통 | 8.75 |
| 74 | [E3-1b](#e3-1b) | - | C47 → (C48) | 5초 | 보통 | 8.75 |
| 75 | [E3-2](#e3-2) | - | C45 → (C46) | 5초 | 쉬움 | 8.75 |
| 76 | [E3-2b](#e3-2b) | - | C48 → (C75) | 5초 | 쉬움 | 8.75 |
| 77 | [E4-0](#e4-0) | - | C72 → (시작만) | 4초 | 보통 | 7 |
| 78 | [E4-3](#e4-3) | - | C72 → (C76) | 4초 | 보통 | 7 |
| 79 | [E4-1](#e4-1) | - | C49 → (시작만) | 5초 | 보통 | 8.75 |
| 80 | [E4-2](#e4-2) | - | C50 → (시작만) | 5초 | 쉬움 | 8.75 |
| 81 | [E4-1d](#e4-1d) | - | C66 → (시작만) | 5초 | 보통 | 8.75 |
| 82 | [E4-2d](#e4-2d) | - | C67 → (시작만) | 5초 | 쉬움 | 8.75 |
| 83 | [E5-1](#e5-1) | - | C38 → (C51) | 4초 | 쉬움 | 7 |
| 84 | [E5-1b](#e5-1b) | - | C41 → (C55) | 4초 | 쉬움 | 7 |
| 85 | [E5-2](#e5-2) | - | C52 → (C53) | 6초 | 어려움 | 10.5 |
| 86 | [E5-2c](#e5-2c) | - | C54 → (시작만) | 5초 | 어려움 | 8.75 |
| 87 | [E5-2b](#e5-2b) | - | C56 → (C57) | 5초 | 어려움 | 8.75 |
| 88 | [E6-1](#e6-1) | - | C58 → (C59) | 5초 | 쉬움 | 8.75 |
| 89 | [E6-1d](#e6-1d) | - | C61 → (C62) | 5초 | 쉬움 | 8.75 |
| 90 | [E6-2](#e6-2) | - | C59 → (C58) | 4초 | 쉬움 | 7 |
| 91 | [E6-3](#e6-3) | - | C58 → (C60) | 5초 | 쉬움 | 8.75 |
| 92 | [E6-2d](#e6-2d) | - | C62 → (C61) | 4초 | 쉬움 | 7 |
| 93 | [E6-3d](#e6-3d) | - | C61 → (C68) | 5초 | 쉬움 | 8.75 |


---

## 오프닝 (마트 주차장, 마트에 들어가기 전)

### O-2

차를 타고 마트 주차장에 들어와 섬

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C70_O-2_start.png) | ![](../Art/Renders/keyframes/camp/styled/C71_O-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C70_O-2_start.png` | `Art/Renders/keyframes/camp/styled/C71_O-2_end.png` |

- 길이: 6초 · 난이도: 보통 · 예상 10.5크레딧
- 저장: `Art/Video/camp/O-2_v01.mp4`
- 특히 볼 것: 전시의 첫 화면: 차 안이라는 것이 바로 읽히는가 (대시보드 · 룸미러 · 기둥). 차 안은 고정되고 바깥만 다가오는가. 간판에 글자가 생기지 않는가. 멈출 때 부드러운가

```
First-person view through my own eyes: the camera is my head, carried by a living body. Sitting in the front passenger seat of a small car, looking forward through the windshield. The car is already rolling slowly forward and glides the last five metres into its parking space, facing the supermarket entrance across the driving lane, then brakes gently and stops, with the small forward nod of a car coming to rest. Everything inside the car (roof lining, sun visor, rear-view mirror, windshield pillar, dashboard) is fixed to the car and does not move in the picture; only the world outside the glass comes closer, and nearer things slide past faster than far ones. My head is relaxed: it settles a little toward the entrance as we stop. Timing: four seconds of slow, steady rolling that eases down, the stop at about second five, and a still last second. Outside, the two shoppers at the entrance keep walking at an easy pace for the whole clip: the one in the blue top walks away from us to the glass doors, a shopping bag swinging in one hand, and the one in the amber top pushes a full cart from the doors toward us to the pavement edge; both take real steps, with legs and arms moving, and neither stands still or slides; the leaves of the small trees stir slightly; the parked cars do not move. No driver, steering wheel or hands come into view.

I am a passenger: the car carries me, so the forward motion is smooth and a little heavy, like a real car at walking pace, with a faint tremor from the road, never a floating drone or dolly move. My head is not bolted to the seat: it sways a hair with the car and breathes, and my gaze drifts slightly toward where we are going. In the final half second every movement comes to rest and the view holds still.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins: the ones described above walk with real steps onward from where the first frame shows them, in the direction described above; nobody else appears, nobody vanishes, and nobody turns to look at the camera. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### O-4

옆 창밖을 내려다보니 옆 칸에 고양이가 앉아 있음

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C03_O-4_start.png) | ![](../Art/Renders/keyframes/camp/styled/C04_O-4_end.png) |
| `Art/Renders/keyframes/camp/styled/C03_O-4_start.png` | `Art/Renders/keyframes/camp/styled/C04_O-4_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/O-4_v01.mp4`
- 특히 볼 것: 고양이가 살아 있는 것처럼 보이는가 (눈 깜빡임 · 귀 · 꼬리 끝). 걷거나 얼굴이 바뀌지 않는가. 차 문턱이 화면 아래에 보이는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. Sitting in the front passenger seat of the parked car. I turn my head to the right, toward the side window, then lean my upper body toward the glass and look down through it at the empty parking space beside the car, where a dark charcoal cat sits on the asphalt looking up at me. The top of the door slides up from the bottom of the frame as I lean. The cat comes into view only as my gaze drops; it is alive: it blinks once slowly, one ear twitches and the tip of its tail flicks, but it stays sitting in the same place. Timing: about two seconds for my gaze to travel and drop, one second of leaning closer, and two seconds resting on the cat.

The viewpoint moves with my whole body, never like a crane or a dolly: I shift my weight first, the movement eases in, wobbles very slightly on the way and settles with a small correction at the end. My gaze drifts toward what I am moving to. All of this is subtle, never shaky. In the final half second every movement comes to rest and the view holds still.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 마트 시작

### S0-1

통로를 보다가 주머니에서 폰을 꺼내 메모를 봄

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M02_S0-1_start.png) | ![](../Art/Renders/keyframes/mart/styled/M03_S0-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M02_S0-1_start.png` | `Art/Renders/keyframes/mart/styled/M03_S0-1_end.png` |

- 길이: 6초 · 난이도: 보통 · 예상 10.5크레딧
- 저장: `Art/Video/mart/S0-1_v01.mp4`
- 특히 볼 것: 폰이 주머니(화면 아래)에서 올라오는가. 화면이 끝까지 꺼져 있는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. First-person view, standing still behind the shopping cart in the aisle. Far down the aisle my friend in a navy padded jacket, seen from behind with a shopping basket, walks away and turns out of sight around the end of the shelves on the left. My right hand lets go of the cart handle, dips out of the bottom of the frame to my pocket and comes back up holding a smartphone upright at chest height. At the same time my gaze tilts down from the aisle to the phone. My left hand never leaves the red handle. The phone screen stays plain dark the whole time. Timing: over the first three seconds the friend walks away and turns out of sight; from about second two to second five my hand fetches the phone and my gaze tilts down; the last second is still.

My head tilts like a real neck, eyes first, easing in and out, never at a constant speed; my hand and my head move together but not in perfect sync. While I stand still the view breathes with a faint, slow sway, never locked like a tripod, but nothing shakes: the shopping cart and anything else standing on the floor stays perfectly still. In the final half second every movement comes to rest and the view holds still.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### S0-2

폰에서 고개를 들어 오른쪽을 잠깐 봤다가 정면으로 (끝 화면은 S1-1 시작과 같음)

시작: 앞 영상의 마지막 프레임 (S0-1)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M03_S0-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M04_S0-2_end.png) |
| `Art/Renders/keyframes/mart/styled/M03_S0-1_end.png` | `Art/Renders/keyframes/mart/styled/M04_S0-2_end.png` |

- 길이: 4초 · 난이도: 보통 · 예상 7크레딧
- 저장: `Art/Video/mart/S0-2_v01.mp4`
- 특히 볼 것: 끝에 두 손이 손잡이에 있는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I lower the phone out of the bottom of the frame and put it away while lifting my head. My gaze rises from the phone, glances briefly at the right-hand shelves, then settles straight down the aisle. My right hand returns to the red handle so both hands grip it at the end.

My head tilts like a real neck, eyes first, easing in and out, never at a constant speed; my hand and my head move together but not in perfect sync. While I stand still the view breathes with a faint, slow sway, never locked like a tripod, but nothing shakes: the shopping cart and anything else standing on the floor stays perfectly still. In the final half second every movement comes to rest and the view holds still.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### S1-1

카트를 밀고 허브까지 전진

시작: 앞 영상의 마지막 프레임 (S0-2)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M04_S0-2_end.png) | ![](../Art/Renders/keyframes/mart/styled/M01_S1-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M04_S0-2_end.png` | `Art/Renders/keyframes/mart/styled/M01_S1-1_end.png` |

- 길이: 7초 · 난이도: 쉬움 · 예상 12.25크레딧
- 저장: `Art/Video/mart/S1-1_v01.mp4`
- 특히 볼 것: 마지막 프레임이 허브 그림과 같은가 (여기서 화면이 멈추고 생각을 고름). 시계 15:02 · 1+1 표지가 일그러지지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I push the shopping cart forward down the aisle, walk about six meters, then slow down and stop in the open area in front of the butcher counter. The cart stays in front of me at the bottom of the frame. Timing: the first second eases into walking, then about four and a half seconds of steady walking, and the last second and a half slows to the stop.

The viewpoint moves like a calm person walking, not like a dolly or a gimbal glide, but the motion is very gentle: the background rises and falls by a barely visible amount with each step. The shopping cart and my two hands are the steady part of the picture: I hold the handle firmly, so the red bar, my hands and the basket stay at the same place and the same size at the bottom of the frame throughout, without bouncing, tilting or shaking. I walk at one even, unhurried pace, easing in and out. I walk straight ahead without turning. The store glides past smoothly: shelves slide out of view at the sides and nothing pops or jumps. In the final half second every movement comes to rest and the view holds still. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works facing the counter with his head lowered to his work, and the shopper on the right reaches toward the shelf and lowers his arm again.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 마트 초기 생각

### MA-1

쇼케이스 앞으로 걸어감

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (S1-1 · MA-2r)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M01_S1-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M05_MA-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M01_S1-1_end.png` | `Art/Renders/keyframes/mart/styled/M05_MA-1_end.png` |

- 길이: 7초 · 난이도: 쉬움 · 예상 12.25크레딧
- 저장: `Art/Video/mart/MA-1_v01.mp4`
- 특히 볼 것: 끝 그림에는 손이 없음. 손이 자연스럽게 화면 밖으로 내려가는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I push the cart straight ahead across the open floor and stop gently in front of the butcher showcase, so the meat trays fill the lower half of the view. As I stop, my hands slide off the handle and drop out of the frame. Timing: the first second eases into walking, then about four and a half seconds of steady walking, and the last second and a half slows to the stop while my hands leave the handle.

The viewpoint moves like a calm person walking, not like a dolly or a gimbal glide, but the motion is very gentle: the background rises and falls by a barely visible amount with each step. The shopping cart and my two hands are the steady part of the picture: I hold the handle firmly, so the red bar, my hands and the basket stay at the same place and the same size at the bottom of the frame throughout, without bouncing, tilting or shaking. I walk at one even, unhurried pace, easing in and out. I walk straight ahead without turning. The store glides past smoothly: shelves slide out of view at the sides and nothing pops or jumps. In the final half second every movement comes to rest and the view holds still. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works facing the counter with his head lowered to his work, and the shopper on the right reaches toward the shelf and lowers his arm again. Behind the counter the butcher keeps working, facing the showcase with his head tilted down to his work: his shoulders and arms move a little as he wraps something. He does not look up at the camera, and his simple face (dot eyes, short mouth) stays exactly as drawn.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### MA-2

주머니에서 폰을 꺼내 메모를 봄 (같이 쓰는 컷: MA-5 · MA-6)

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (S1-1 · MA-2r)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M01_S1-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M06_MA-2_end.png) |
| `Art/Renders/keyframes/mart/styled/M01_S1-1_end.png` | `Art/Renders/keyframes/mart/styled/M06_MA-2_end.png` |

- 길이: 4초 · 난이도: 보통 · 예상 7크레딧
- 저장: `Art/Video/mart/MA-2_v01.mp4`
- 특히 볼 것: 마트에서 폰을 드는 공용 영상 (MA-2 · MA-5 · MA-6). 화면 내용은 Unity가 그림

```
First-person view through my own eyes: the camera is my head, carried by a living body. Standing still. My right hand leaves the cart handle, goes down to my pocket below the frame and comes back up holding a smartphone upright at chest height. My gaze tilts down to the phone, so the store slides up out of view and the cart basket is seen from above. My left hand stays on the red handle. The phone screen stays plain dark.

My head tilts like a real neck, eyes first, easing in and out, never at a constant speed; my hand and my head move together but not in perfect sync. While I stand still the view breathes with a faint, slow sway, never locked like a tripod, but nothing shakes: the shopping cart and anything else standing on the floor stays perfectly still. In the final half second every movement comes to rest and the view holds still. While they are still in view, the staff member at the tasting stand on the left stirs her pot and the butcher behind the showcase works with his head lowered; as my gaze tilts down they slide out of the top of the frame together with the rest of the store and do not come back into view.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 마트 이음

### MA-8w

캠핑 매대 → 정육 쇼케이스 앞으로

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (M4-2p · MA-8)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M11_MA-8_end.png) | ![](../Art/Renders/keyframes/mart/styled/M05_MA-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M11_MA-8_end.png` | `Art/Renders/keyframes/mart/styled/M05_MA-1_end.png` |

- 길이: 6초 · 난이도: 쉬움 · 예상 10.5크레딧
- 저장: `Art/Video/mart/MA-8w_v01.mp4`
- 특히 볼 것: 캠핑 매대 → 쇼케이스. 도는 동안 매장이 일그러지지 않는가, 끝 그림과 같은 자리에 서는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I turn to the right, away from the camping display, and push the cart across the open floor to the butcher showcase at the back of the store, stopping gently in front of it so the meat trays fill the lower half of the view. As I stop, my hands slide off the handle and drop out of the frame.

The viewpoint moves like a calm person walking, not like a dolly or a gimbal glide, but the motion is very gentle: the background rises and falls by a barely visible amount with each step. The shopping cart and my two hands are the steady part of the picture: I hold the handle firmly, so the red bar, my hands and the basket stay at the same place and the same size at the bottom of the frame throughout, without bouncing, tilting or shaking. I walk at one even, unhurried pace, easing in and out. Before I change direction my eyes and head turn first, then my shoulders, and the cart follows last. The store glides past smoothly: shelves slide out of view at the sides and nothing pops or jumps. In the final half second every movement comes to rest and the view holds still. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works facing the counter with his head lowered to his work, and the shopper on the right reaches toward the shelf and lowers his arm again. Behind the counter the butcher keeps working, facing the showcase with his head tilted down to his work: his shoulders and arms move a little as he wraps something. He does not look up at the camera, and his simple face (dot eyes, short mouth) stays exactly as drawn.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### M6-1w

할인 안내판 앞 → 장난감 섬 앞으로

시작: 앞 영상의 마지막 프레임 (M6-1)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M13_M6-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M10_M5-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M13_M6-1_end.png` | `Art/Renders/keyframes/mart/styled/M10_M5-1_end.png` |

- 길이: 8초 · 난이도: 쉬움 · 예상 14크레딧
- 저장: `Art/Video/mart/M6-1w_v01.mp4`
- 특히 볼 것: 할인 안내판 앞 → 장난감 섬. 시작 그림에는 카트가 안 보이고 끝 그림에만 보임: 카트가 아래에서 자연스럽게 들어오는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I walk forward and to the left, past the stacked sale boxes, pushing the cart toward the toy display with coloured boxes and bunting at the back of the store, and stop right in front of it. The view widens a little as I start to walk. At the end the cart stays at the bottom of the frame. Timing: in the first second my head turns left toward the toy display, then I start walking; about five and a half seconds of walking; the last second and a half slows to the stop.

The viewpoint moves like a calm person walking, not like a dolly or a gimbal glide, but the motion is very gentle: the background rises and falls by a barely visible amount with each step. The shopping cart and my two hands are the steady part of the picture: I hold the handle firmly, so the red bar, my hands and the basket stay at the same place and the same size at the bottom of the frame throughout, without bouncing, tilting or shaking. I walk at one even, unhurried pace, easing in and out. Before I change direction my eyes and head turn first, then my shoulders, and the cart follows last. The store glides past smoothly: shelves slide out of view at the sides and nothing pops or jumps. In the final half second every movement comes to rest and the view holds still. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works facing the counter with his head lowered to his work, and the shopper on the right reaches toward the shelf and lowers his arm again.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 마트 분기 M3 폰

### M3-2p

고개를 들면 할인 안내판 앞 그대로

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M46_K0-1_start.png) | ![](../Art/Renders/keyframes/mart/styled/M49_M3-2p_end.png) |
| `Art/Renders/keyframes/mart/styled/M46_K0-1_start.png` | `Art/Renders/keyframes/mart/styled/M49_M3-2p_end.png` |

- 길이: 4초 · 난이도: 보통 · 예상 7크레딧
- 저장: `Art/Video/mart/M3-2p_v01.mp4`
- 특히 볼 것: M3-2의 자리 버전 (할인 안내판 앞). 시작은 바닥을 내려다본 폰 근접, 끝은 안내판 앞. 끝 그림의 시계가 16:02로 읽히는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I lower the phone out of the bottom of the frame and put it in my pocket while lifting my head. My gaze rises from the floor at my feet up to the view in front of me, and my shopping cart comes into view from the top of the frame as my head comes up. I am standing in front of the sale display with its hanging sign; the store clock at the upper left now shows 16:02. My hands return to the red handle so both grip it at the end.

My head tilts like a real neck, eyes first, easing in and out, never at a constant speed; my hand and my head move together but not in perfect sync. While I stand still the view breathes with a faint, slow sway, never locked like a tripod, but nothing shakes: the shopping cart and anything else standing on the floor stays perfectly still. In the final half second every movement comes to rest and the view holds still. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works facing the counter with his head lowered to his work, and the shopper on the right reaches toward the shelf and lowers his arm again.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 마트 분기 M4 사진

### M4-2p

고개를 들면 캠핑 매대 앞 그대로

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M46_K0-1_start.png) | ![](../Art/Renders/keyframes/mart/styled/M11_MA-8_end.png) |
| `Art/Renders/keyframes/mart/styled/M46_K0-1_start.png` | `Art/Renders/keyframes/mart/styled/M11_MA-8_end.png` |

- 길이: 4초 · 난이도: 보통 · 예상 7크레딧
- 저장: `Art/Video/mart/M4-2p_v01.mp4`
- 특히 볼 것: M4-2의 자리 버전 (캠핑 매대 앞). 끝 그림과 같은 자리에 카트가 서 있는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I lower the phone out of the bottom of the frame and put it in my pocket while lifting my head. My gaze rises from the floor at my feet up to the view in front of me, and my shopping cart comes into view from the top of the frame as my head comes up. I am standing beside the camping display on my left, and my gaze ends on it.

My head tilts like a real neck, eyes first, easing in and out, never at a constant speed; my hand and my head move together but not in perfect sync. While I stand still the view breathes with a faint, slow sway, never locked like a tripod, but nothing shakes: the shopping cart and anything else standing on the floor stays perfectly still. In the final half second every movement comes to rest, exactly on the last frame. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works facing the counter with his head lowered to his work, and the shopper on the right reaches toward the shelf and lowers his arm again.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### M4-2t

고개를 들면 장난감 섬 앞 그대로

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M46_K0-1_start.png) | ![](../Art/Renders/keyframes/mart/styled/M10_M5-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M46_K0-1_start.png` | `Art/Renders/keyframes/mart/styled/M10_M5-1_end.png` |

- 길이: 4초 · 난이도: 보통 · 예상 7크레딧
- 저장: `Art/Video/mart/M4-2t_v01.mp4`
- 특히 볼 것: M4-2의 자리 버전 (장난감 섬 앞). 장난감 상자 그림이 깜빡이지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I lower the phone out of the bottom of the frame and put it in my pocket while lifting my head. My gaze rises from the floor at my feet up to the view in front of me, and my shopping cart comes into view from the top of the frame as my head comes up. I am standing right in front of the toy display with coloured boxes and bunting, and my gaze ends on its shelves.

My head tilts like a real neck, eyes first, easing in and out, never at a constant speed; my hand and my head move together but not in perfect sync. While I stand still the view breathes with a faint, slow sway, never locked like a tripod, but nothing shakes: the shopping cart and anything else standing on the floor stays perfectly still. In the final half second every movement comes to rest and the view holds still. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works facing the counter with his head lowered to his work, and the shopper on the right reaches toward the shelf and lowers his arm again.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 마트 초기 생각

### MA-2r

폰을 주머니에 넣고 고개를 듦 (같이 쓰는 컷: MA-5r · MA-6r)

시작: 앞 영상의 마지막 프레임 (MA-2)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M06_MA-2_end.png) | ![](../Art/Renders/keyframes/mart/styled/M01_S1-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M06_MA-2_end.png` | `Art/Renders/keyframes/mart/styled/M01_S1-1_end.png` |

- 길이: 3초 · 난이도: 쉬움 · 예상 5.25크레딧
- 저장: `Art/Video/mart/MA-2r_v01.mp4`
- 특히 볼 것: 폰을 내리는 공용 영상 (MA-2r · MA-5r · MA-6r). 3초로 뽑음 (더 짧게 쓰려면 편집에서 줄임)

```
First-person view through my own eyes: the camera is my head, carried by a living body. I lower the phone out of the bottom of the frame and put it in my pocket while lifting my head. My gaze rises from the cart basket to the wide view of the store. My right hand returns to the red handle so both hands grip it at the end.

My head tilts like a real neck, eyes first, easing in and out, never at a constant speed; my hand and my head move together but not in perfect sync. While I stand still the view breathes with a faint, slow sway, never locked like a tripod, but nothing shakes: the shopping cart and anything else standing on the floor stays perfectly still. In the final half second every movement comes to rest and the view holds still. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works facing the counter with his head lowered to his work, and the shopper on the right reaches toward the shelf and lowers his arm again.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 마트 분기 M3 폰

### M3-2

폰을 보다가 고개를 들면 시간이 훌쩍 지나 있음 (시계 15:02 → 16:02, 진열 변화는 편집)

시작: 앞 영상의 마지막 프레임 (MA-2)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M06_MA-2_end.png) | ![](../Art/Renders/keyframes/mart/styled/M45_M3-2_end.png) |
| `Art/Renders/keyframes/mart/styled/M06_MA-2_end.png` | `Art/Renders/keyframes/mart/styled/M45_M3-2_end.png` |

- 길이: 4초 · 난이도: 어려움 · 예상 7크레딧
- 저장: `Art/Video/mart/M3-2_v01.mp4`
- 특히 볼 것: 폰에서 고개를 들면 한 시간이 지나 있음. 끝 그림의 시계가 16:02로 읽히는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I lower the phone out of the bottom of the frame and put it in my pocket while lifting my head. My gaze rises from the cart basket to the wide view of the store, where the wall clock above the butcher counter now shows 16:02. My right hand returns to the red handle so both hands grip it at the end.

My head tilts like a real neck, eyes first, easing in and out, never at a constant speed; my hand and my head move together but not in perfect sync. While I stand still the view breathes with a faint, slow sway, never locked like a tripod, but nothing shakes: the shopping cart and anything else standing on the floor stays perfectly still. In the final half second every movement comes to rest and the view holds still.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 마트 초기 생각

### MA-3

할인 안내판 앞으로

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (S1-1 · MA-2r)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M01_S1-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M07_MA-3_end.png) |
| `Art/Renders/keyframes/mart/styled/M01_S1-1_end.png` | `Art/Renders/keyframes/mart/styled/M07_MA-3_end.png` |

- 길이: 6초 · 난이도: 쉬움 · 예상 10.5크레딧
- 저장: `Art/Video/mart/MA-3_v01.mp4`
- 특히 볼 것: 1+1 글자와 시계 숫자가 깨지지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I push the cart forward and to the right toward the sale display and stop beside it. As I stop, my gaze rises to the big sale sign on its pole and the cart sinks out of the bottom of the frame.

The viewpoint moves like a calm person walking, not like a dolly or a gimbal glide, but the motion is very gentle: the background rises and falls by a barely visible amount with each step. The shopping cart and my two hands are the steady part of the picture: I hold the handle firmly, so the red bar, my hands and the basket stay at the same place and the same size at the bottom of the frame throughout, without bouncing, tilting or shaking. I walk at one even, unhurried pace, easing in and out. Before I change direction my eyes and head turn first, then my shoulders, and the cart follows last. The store glides past smoothly: shelves slide out of view at the sides and nothing pops or jumps. In the final half second every movement comes to rest and the view holds still. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works facing the counter with his head lowered to his work, and the shopper on the right reaches toward the shelf and lowers his arm again. The escalator steps glide upward continuously. The shopper near the toy shelves looks along the shelf with a small head movement.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### MA-8

캠핑 시즌 매대 앞으로

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (S1-1 · MA-2r)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M01_S1-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M11_MA-8_end.png) |
| `Art/Renders/keyframes/mart/styled/M01_S1-1_end.png` | `Art/Renders/keyframes/mart/styled/M11_MA-8_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/mart/MA-8_v01.mp4`
- 특히 볼 것: 랜턴 불빛이 깜빡이거나 개수가 바뀌지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I turn to the left and push the cart a few steps to the camping-season shelf with lanterns and marshmallow jars, stopping in front of it. Only a corner of the cart remains at the bottom right.

The viewpoint moves like a calm person walking, not like a dolly or a gimbal glide, but the motion is very gentle: the background rises and falls by a barely visible amount with each step. The shopping cart and my two hands are the steady part of the picture: I hold the handle firmly, so the red bar, my hands and the basket stay at the same place and the same size at the bottom of the frame throughout, without bouncing, tilting or shaking. I walk at one even, unhurried pace, easing in and out. Before I change direction my eyes and head turn first, then my shoulders, and the cart follows last. The store glides past smoothly: shelves slide out of view at the sides and nothing pops or jumps. In the final half second every movement comes to rest and the view holds still. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works facing the counter with his head lowered to his work, and the shopper on the right reaches toward the shelf and lowers his arm again.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 마트 분기 M1 고기

### M1-1

쇼케이스 앞, 고기 두 구역

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (MA-1 · MA-8w · M1-1mr)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M05_MA-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M14_M1-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M05_MA-1_end.png` | `Art/Renders/keyframes/mart/styled/M14_M1-1_end.png` |

- 길이: 5초 · 난이도: 보통 · 예상 8.75크레딧
- 저장: `Art/Video/mart/M1-1_v01.mp4`
- 특히 볼 것: 어려움. 손가락 수, 팩이 두 개인지, 쇼케이스의 다른 팩이 그대로인지

```
First-person view through my own eyes: the camera is my head, carried by a living body. Standing in front of the butcher showcase. Both my hands reach forward into the showcase, pick up one tray of meat each, and bring them back toward me. My gaze follows the trays down, ending with the striped pork belly tray in my left hand and the marbled pork tray in my right hand held side by side above the cart basket.

The viewpoint is carried by a body, not locked on a tripod: it breathes with a faint, slow sway, and my head makes small natural adjustments to follow what my hands are doing. My hands move like real hands: they speed up and slow down, the fingers close around things with weight, and nothing slides, floats or teleports. In the final half second every movement comes to rest and the view holds still. Behind the counter the butcher keeps working, facing the showcase with his head tilted down to his work: his shoulders and arms move a little as he wraps something. He does not look up at the camera, and his simple face (dot eyes, short mouth) stays exactly as drawn.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### M1-2

삼겹살 쪽 → 목살 쪽으로 시선이 오감

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M15_M1-2_start.png) | ![](../Art/Renders/keyframes/mart/styled/M16_M1-2_end.png) |
| `Art/Renders/keyframes/mart/styled/M15_M1-2_start.png` | `Art/Renders/keyframes/mart/styled/M16_M1-2_end.png` |

- 길이: 6초 · 난이도: 쉬움 · 예상 10.5크레딧
- 저장: `Art/Video/mart/M1-2_v01.mp4`
- 특히 볼 것: 가격표의 주황 칸이 글자로 바뀌지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. Close on the meat trays in the showcase. My gaze slides slowly to the right, from the striped pork belly trays to the marbled pork neck trays. Nothing else moves.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest, exactly on the last frame.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### M1-1m

폰 메모를 다시 봄

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (MA-1 · MA-8w · M1-1mr)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M05_MA-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M17_M1-1m_end.png) |
| `Art/Renders/keyframes/mart/styled/M05_MA-1_end.png` | `Art/Renders/keyframes/mart/styled/M17_M1-1m_end.png` |

- 길이: 4초 · 난이도: 보통 · 예상 7크레딧
- 저장: `Art/Video/mart/M1-1m_v01.mp4`
- 특히 볼 것: 폰 뒤로 카트 손잡이가 보이는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. Standing in front of the showcase. My right hand comes up from my pocket below the frame holding a smartphone upright at chest height, and my gaze tilts down a little toward it. The phone screen stays plain dark.

My head tilts like a real neck, eyes first, easing in and out, never at a constant speed; my hand and my head move together but not in perfect sync. While I stand still the view breathes with a faint, slow sway, never locked like a tripod, but nothing shakes: the shopping cart and anything else standing on the floor stays perfectly still. In the final half second every movement comes to rest and the view holds still. Behind the counter the butcher keeps working, facing the showcase with his head tilted down to his work: his shoulders and arms move a little as he wraps something. He does not look up at the camera, and his simple face (dot eyes, short mouth) stays exactly as drawn.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### M1-1mr

메모를 내리고 쇼케이스를 봄

시작: 앞 영상의 마지막 프레임 (M1-1m)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M17_M1-1m_end.png) | ![](../Art/Renders/keyframes/mart/styled/M05_MA-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M17_M1-1m_end.png` | `Art/Renders/keyframes/mart/styled/M05_MA-1_end.png` |

- 길이: 3초 · 난이도: 쉬움 · 예상 5.25크레딧
- 저장: `Art/Video/mart/M1-1mr_v01.mp4`
- 특히 볼 것: 3초로 뽑음 (더 짧게 쓰려면 편집에서 줄임)

```
First-person view through my own eyes: the camera is my head, carried by a living body. I lower the phone out of the bottom of the frame and my gaze rises back to the butcher showcase and the counter behind it.

My head tilts like a real neck, eyes first, easing in and out, never at a constant speed; my hand and my head move together but not in perfect sync. While I stand still the view breathes with a faint, slow sway, never locked like a tripod, but nothing shakes: the shopping cart and anything else standing on the floor stays perfectly still. In the final half second every movement comes to rest and the view holds still. Behind the counter the butcher keeps working, facing the showcase with his head tilted down to his work: his shoulders and arms move a little as he wraps something. He does not look up at the camera, and his simple face (dot eyes, short mouth) stays exactly as drawn.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 마트 분기 M2 시식

### M2-1

정육 코너를 보다가 왼쪽 라면 시식대로

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M08_M2-1_start.png) | ![](../Art/Renders/keyframes/mart/styled/M09_M2-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M08_M2-1_start.png` | `Art/Renders/keyframes/mart/styled/M09_M2-1_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 7크레딧
- 저장: `Art/Video/mart/M2-1_v01.mp4`
- 특히 볼 것: 시식대 직원 · 손님이 얼굴을 돌리지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. Standing in front of the butcher showcase, I turn my head and then my shoulders to the left, away from the showcase, until I face the noodle tasting stand a few steps away. I do not walk: I only turn on the spot, shifting my weight. The cart slides toward the edge of the frame as I turn.

The viewpoint moves with my whole body, never like a crane or a dolly: I shift my weight first, the movement eases in, wobbles very slightly on the way and settles with a small correction at the end. My gaze drifts toward what I am moving to. All of this is subtle, never shaky. In the final half second every movement comes to rest, exactly on the last frame. Behind the counter the butcher keeps working, facing the showcase with his head tilted down to his work: his shoulders and arms move a little as he wraps something. He does not look up at the camera, and his simple face (dot eyes, short mouth) stays exactly as drawn. At the tasting stand the staff member stirs the pot slowly, thin steam rises from it, and the shopper beside the stand lifts her small paper cup and takes a sip.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### M2-1b

시식대의 라면 냄비 → 시식 컵이 입 쪽으로 올라옴 (동작 도중에 컷)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M19_M2-1b_start.png) | ![](../Art/Renders/keyframes/mart/styled/M20_M2-1b_end.png) |
| `Art/Renders/keyframes/mart/styled/M19_M2-1b_start.png` | `Art/Renders/keyframes/mart/styled/M20_M2-1b_end.png` |

- 길이: 4초 · 난이도: 어려움 · 예상 7크레딧
- 저장: `Art/Video/mart/M2-1b_v01.mp4`
- 특히 볼 것: 어려움. 동작 도중에 컷이므로 컵이 올라오는 중간에서 끝나도 됨. 냄비 · 안내판이 그대로인가

```
First-person view through my own eyes: the camera is my head, carried by a living body. Standing at the tasting stand, the camera barely moves. My right hand comes in from the bottom right, picks up the small paper tasting cup of noodles that stands on the counter and lifts it toward my mouth, until the cup with its wooden pick fills the lower part of the view. It is the only cup: the spot on the counter where it stood is left empty.

The viewpoint is carried by a body, not locked on a tripod: it breathes with a faint, slow sway, and my head makes small natural adjustments to follow what my hands are doing. My hands move like real hands: they speed up and slow down, the fingers close around things with weight, and nothing slides, floats or teleports. Thin steam rises from the pot and the broth simmers gently; behind the pot the staff member's hands move a little as she arranges the cups, and the shopper in the back shifts slightly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### M2-1c

컵이 내려가며 '맛있네'

시작: 앞 영상의 마지막 프레임 (M2-1b)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M20_M2-1b_end.png) | ![](../Art/Renders/keyframes/mart/styled/M21_M2-1c_end.png) |
| `Art/Renders/keyframes/mart/styled/M20_M2-1b_end.png` | `Art/Renders/keyframes/mart/styled/M21_M2-1c_end.png` |

- 길이: 4초 · 난이도: 어려움 · 예상 7크레딧
- 저장: `Art/Video/mart/M2-1c_v01.mp4`
- 특히 볼 것: 어려움. 컵 하나만 움직이는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I lower the tasting cup from in front of my face and set it back down on the counter where it stood, in front of the burner, and my hand leaves the bottom of the frame, so the pot and the sign on the stand are fully visible again. There is only this one cup. The camera barely moves. Thin steam rises from the pot and the broth simmers gently. Behind the pot the staff member stands still with her hands clasped in front of her waist; nobody touches the ladle, which stays leaning on the rim of the pot. The shopper in the back shifts slightly.

The viewpoint is carried by a body, not locked on a tripod: it breathes with a faint, slow sway, and my head makes small natural adjustments to follow what my hands are doing. My hands move like real hands: they speed up and slow down, the fingers close around things with weight, and nothing slides, floats or teleports. In the final half second every movement comes to rest and the view holds still.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### M2-2

라면 묶음을 들어 보고 카트 안에

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M22_M2-2_start.png) | ![](../Art/Renders/keyframes/mart/styled/M23_M2-2_end.png) |
| `Art/Renders/keyframes/mart/styled/M22_M2-2_start.png` | `Art/Renders/keyframes/mart/styled/M23_M2-2_end.png` |

- 길이: 6초 · 난이도: 어려움 · 예상 10.5크레딧
- 저장: `Art/Video/mart/M2-2_v01.mp4`
- 특히 볼 것: 어려움. 쌓인 라면 묶음 개수, 카트 철망이 일그러지지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. My hands take one orange noodle multipack from the stack on the counter and lift it up briefly. Then my gaze follows the pack down as I lay it into the shopping cart beside the green box, ending looking straight down into the cart basket. Timing: two seconds to take the pack, one second holding it up, two and a half seconds to lay it into the cart while my gaze follows it down, then rest.

The viewpoint is carried by a body, not locked on a tripod: it breathes with a faint, slow sway, and my head makes small natural adjustments to follow what my hands are doing. My hands move like real hands: they speed up and slow down, the fingers close around things with weight, and nothing slides, floats or teleports. In the final half second every movement comes to rest and the view holds still. Thin steam rises from the pot and the broth simmers gently; behind the pot the staff member's hands move a little as she arranges the cups, and the shopper in the back shifts slightly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 마트 분기 M4 사진

### M4-2

마시멜로 굽던 사진을 보다가 고개를 들면 매장 시계가 넘어가 있음 (폰은 손에 든 채)

시작: 앞 영상의 마지막 프레임 (MA-2)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M06_MA-2_end.png) | ![](../Art/Renders/keyframes/mart/styled/M24_M4-2_end.png) |
| `Art/Renders/keyframes/mart/styled/M06_MA-2_end.png` | `Art/Renders/keyframes/mart/styled/M24_M4-2_end.png` |

- 길이: 4초 · 난이도: 보통 · 예상 7크레딧
- 저장: `Art/Video/mart/M4-2_v01.mp4`
- 특히 볼 것: 끝 그림의 시계가 16:02 (한 시간이 지남). 숫자가 그대로 읽히는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I lift my head from the phone to look across the store. The phone stays in my right hand and sinks to the bottom edge of the frame; my left hand stays on the cart handle. The phone screen stays plain dark.

My head tilts like a real neck, eyes first, easing in and out, never at a constant speed; my hand and my head move together but not in perfect sync. While I stand still the view breathes with a faint, slow sway, never locked like a tripod, but nothing shakes: the shopping cart and anything else standing on the floor stays perfectly still. In the final half second every movement comes to rest and the view holds still. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works facing the counter with his head lowered to his work, and the shopper on the right reaches toward the shelf and lowers his arm again.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 마트 분기 M5 장난감

### M5-1

허브에서 오른쪽 안쪽 장난감 섬 앞까지 걸어감 (나도 모르게 끌려가듯)

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (S1-1 · MA-2r)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M01_S1-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M10_M5-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M01_S1-1_end.png` | `Art/Renders/keyframes/mart/styled/M10_M5-1_end.png` |

- 길이: 10초 · 난이도: 쉬움 · 예상 17.5크레딧
- 저장: `Art/Video/mart/M5-1_v01.mp4`
- 특히 볼 것: 장난감 상자 그림이 깜빡이지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I turn to the right and push the cart slowly, as if drawn in, across the floor to the toy display with coloured boxes and bunting, stopping right in front of it. The cart stays at the bottom of the frame. Timing: in the first second and a half my head turns right toward the toy display, then my body and the cart follow; then about seven seconds of unhurried walking; the last second and a half slows to the stop.

The viewpoint moves like a calm person walking, not like a dolly or a gimbal glide, but the motion is very gentle: the background rises and falls by a barely visible amount with each step. The shopping cart and my two hands are the steady part of the picture: I hold the handle firmly, so the red bar, my hands and the basket stay at the same place and the same size at the bottom of the frame throughout, without bouncing, tilting or shaking. I walk at one even, unhurried pace, easing in and out. Before I change direction my eyes and head turn first, then my shoulders, and the cart follows last. The store glides past smoothly: shelves slide out of view at the sides and nothing pops or jumps. In the final half second every movement comes to rest and the view holds still. In the background the staff member at the tasting stand on the left stirs her pot, the butcher behind the showcase works facing the counter with his head lowered to his work, and the shopper on the right reaches toward the shelf and lowers his arm again.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### M5-2a

장난감 선반 앞에서 쪼그려 앉음 (M5-1과 M5-2 사이)

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (M6-1w · M4-2t · M5-1)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M10_M5-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M25_M5-2_start.png) |
| `Art/Renders/keyframes/mart/styled/M10_M5-1_end.png` | `Art/Renders/keyframes/mart/styled/M25_M5-2_start.png` |

- 길이: 4초 · 난이도: 어려움 · 예상 7크레딧
- 저장: `Art/Video/mart/M5-2a_v01.mp4`
- 특히 볼 것: 11/30 추가: M5-1과 M5-2 사이에 쪼그려 앉는 장면. 편집에서 M5-2 바로 앞에 이어 붙인다. 카트가 일그러지지 않고 화면 밖으로 나가는가, 상자 색 · 그림이 도중에 바뀌지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I let go of the cart, step past its left side and crouch down slowly in front of the toy shelves, so the camera moves forward and lowers to the height of the lower shelves. The cart slides out of the right edge of the frame. I end crouched, looking straight at two rows of toy boxes. Natural human movement: smooth start, gentle stop.

The viewpoint moves with my whole body, never like a crane or a dolly: I shift my weight first, the movement eases in, wobbles very slightly on the way and settles with a small correction at the end. My gaze drifts toward what I am moving to. All of this is subtle, never shaky. In the final half second every movement comes to rest and the view holds still.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### M5-2

쪼그려 앉아 블록 상자를 봄 (천천히 다가감)

시작: 앞 영상의 마지막 프레임 (M5-2a)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M25_M5-2_start.png) | ![](../Art/Renders/keyframes/mart/styled/M26_M5-2_end.png) |
| `Art/Renders/keyframes/mart/styled/M25_M5-2_start.png` | `Art/Renders/keyframes/mart/styled/M26_M5-2_end.png` |

- 길이: 5초 · 난이도: 보통 · 예상 8.75크레딧
- 저장: `Art/Video/mart/M5-2_v01.mp4`
- 특히 볼 것: 11/30: 손에 든 상자가 선반 가운데에 있던 주황 상자와 같은가 (주황, 빨간 블록 자동차). 상자가 선반에서 빠져나오는 것이 보이는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. Crouched in front of the toy shelves, the camera barely moves. Both my hands come up from the bottom of the frame, take the orange box with the red block car from the middle of the lower row right in front of me, and hold it up until it fills most of the view. The place on the shelf where the box stood stays empty: a dark gap one box wide between its neighbours.

The viewpoint is carried by a body, not locked on a tripod: it breathes with a faint, slow sway, and my head makes small natural adjustments to follow what my hands are doing. My hands move like real hands: they speed up and slow down, the fingers close around things with weight, and nothing slides, floats or teleports. In the final half second every movement comes to rest and the view holds still.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### M5-3

장난감 섬 위의 고양이 인형 → 들고 봄 ('고양이랑 똑같이 생겼네'가 성립하는 순간)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M27_M5-3_start.png) | ![](../Art/Renders/keyframes/mart/styled/M28_M5-3_end.png) |
| `Art/Renders/keyframes/mart/styled/M27_M5-3_start.png` | `Art/Renders/keyframes/mart/styled/M28_M5-3_end.png` |

- 길이: 5초 · 난이도: 보통 · 예상 8.75크레딧
- 저장: `Art/Video/mart/M5-3_v01.mp4`
- 특히 볼 것: 보통. 고양이 인형 얼굴(눈 두 개 · 분홍 코)이 유지되는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. Both my hands reach to the dark grey cat plush with the red bow tie on top of the display, lift it off its stand and bring it up close in front of me. My gaze follows the plush as it comes near.

The viewpoint is carried by a body, not locked on a tripod: it breathes with a faint, slow sway, and my head makes small natural adjustments to follow what my hands are doing. My hands move like real hands: they speed up and slow down, the fingers close around things with weight, and nothing slides, floats or teleports. In the final half second every movement comes to rest and the view holds still.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 마트 분기 M6 맥주

### M6-1

할인 안내판 → 사은품 보냉백 (꼬리 생각 '보냉백 콜라보네?')

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M12_M6-1_start.png) | ![](../Art/Renders/keyframes/mart/styled/M13_M6-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M12_M6-1_start.png` | `Art/Renders/keyframes/mart/styled/M13_M6-1_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 7크레딧
- 저장: `Art/Video/mart/M6-1_v01.mp4`
- 특히 볼 것: 냉장고 앞 손님이 뒷모습 그대로인가

```
First-person view through my own eyes: the camera is my head, carried by a living body. My gaze drops from the sale sign and turns to the right, coming to rest on the orange cooler bag displayed on a white pedestal with the drinks fridge behind it. Nothing else moves.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. The escalator steps glide upward continuously. The shopper at the drinks fridge keeps one hand on the door handle, pulls the glass door a little further open and leans in to look along the cans.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### M6-2

냉장고 속 캔 (천천히 다가감)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M29_M6-2_start.png) | ![](../Art/Renders/keyframes/mart/styled/M30_M6-2_end.png) |
| `Art/Renders/keyframes/mart/styled/M29_M6-2_start.png` | `Art/Renders/keyframes/mart/styled/M30_M6-2_end.png` |

- 길이: 6초 · 난이도: 어려움 · 예상 10.5크레딧
- 저장: `Art/Video/mart/M6-2_v01.mp4`
- 특히 볼 것: 어려움. 캔 디자인(주황 · 남색 띠 · 고양이 얼굴)이 유지되는가. 선반의 캔이 일그러지지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I step slowly closer to the drinks fridge. My right hand pulls the glass door open and takes one orange can with a cat face from the middle shelf, bringing it up close in front of me. Timing: a second and a half to step closer, a second and a half to pull the door open, two seconds to take the can, and the last second brings it up in front of me.

The viewpoint moves with my whole body, never like a crane or a dolly: I shift my weight first, the movement eases in, wobbles very slightly on the way and settles with a small correction at the end. My gaze drifts toward what I am moving to. All of this is subtle, never shaky. In the final half second every movement comes to rest and the view holds still.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 마트 계산대

### K1-1

계산대로 급하게. 시선은 계산대 쪽(앞)으로 올려 카트 안은 화면 아래로 빠짐 (12/6: 경로마다 카트 내용이 달라서)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M31_K1-1_start.png) | ![](../Art/Renders/keyframes/mart/styled/M32_K1-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M31_K1-1_start.png` | `Art/Renders/keyframes/mart/styled/M32_K1-1_end.png` |

- 길이: 6초 · 난이도: 쉬움 · 예상 10.5크레딧
- 저장: `Art/Video/mart/K1-1_v01.mp4`
- 특히 볼 것: 계산원이 옆모습 그대로이고 얼굴이 생기지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I push the cart quickly down the aisle toward the bright windows and stop at the checkout counter, in front of the cashier's conveyor, where my friend in a navy padded jacket is already waiting, seen from behind, standing past the bagging end of the counter with a white shopping bag in one hand, head bowed over a phone. The friend is in view from the first frame as a small figure in that same place and never moves from it; nobody appears or disappears during the clip. Hurried walking with a slight head bob and a quick stop. I keep my eyes up on the checkout the whole time and never look down: only the far end of the wire cart basket stays at the bottom edge of the frame, and the inside of the basket, the handle and my hands never come into view.

The viewpoint moves like a calm person walking, not like a dolly or a gimbal glide, but the motion is very gentle: the background rises and falls by a barely visible amount with each step. The shopping cart and my two hands are the steady part of the picture: I hold the handle firmly, so the red bar, my hands and the basket stay at the same place and the same size at the bottom of the frame throughout, without bouncing, tilting or shaking. I walk at one even, unhurried pace, easing in and out. Before I change direction my eyes and head turn first, then my shoulders, and the cart follows last. The store glides past smoothly: shelves slide out of view at the sides and nothing pops or jumps. In the final half second every movement comes to rest and the view holds still. The cashier scans items with small arm movements, the conveyor belt creeps forward, and any shopper at another lane shifts their weight.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### K2-1

계산대 앞에서 카트 안을 내려다봄

시작: 앞 영상의 마지막 프레임 (K1-1)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M32_K1-1_end.png) | ![](../Art/Renders/keyframes/mart/styled/M36_K2-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M32_K1-1_end.png` | `Art/Renders/keyframes/mart/styled/M36_K2-1_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 7크레딧
- 저장: `Art/Video/mart/K2-1_v01.mp4`
- 특히 볼 것: 카트 안 물건이 끝 그림과 같은가

```
First-person view through my own eyes: the camera is my head, carried by a living body. Standing at the checkout. My gaze drops from the cashier down into my shopping cart, ending looking straight down at the cart basket: as the view tilts down, the red handle bar and the inside of the basket come into view from the bottom edge. My hands are not in the picture at any time. At the end my friend's hand in a navy padded sleeve comes in from the right edge and points down into the basket.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. The cashier scans items with small arm movements, the conveyor belt creeps forward, and any shopper at another lane shifts their weight.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### K2h-1

친구가 고기를 가지러 정육 코너로 뛰어감

| 시작 프레임 (끝 프레임 없음) |
| --- |
| ![](../Art/Renders/keyframes/mart/styled/M40_K2h-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M40_K2h-1_end.png` |

- 길이: 3초 · 난이도: 보통 · 예상 5.25크레딧
- 저장: `Art/Video/mart/K2h-1_v01.mp4`
- 특히 볼 것: 달리는 다리가 자연스러운가(미끄러지지 않는가). 얼굴이 보이지 않는가. 선반의 물건이 변하지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. My friend in the navy padded jacket runs away from me down the supermarket aisle toward the meat counter at the far end, seen from behind, getting smaller with every step: quick running steps, arms pumping, the jacket bouncing. He keeps running for the whole clip and does not arrive.

I stand still and only watch: the view has a faint breathing sway and follows the person with a very small turn of the head. No zoom. The shoppers and the butcher far down the aisle move a little; nobody else runs.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### K3-1

카트 → 계산대 컨베이어

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/mart/styled/M38_K3-1_start.png) | ![](../Art/Renders/keyframes/mart/styled/M39_K3-1_end.png) |
| `Art/Renders/keyframes/mart/styled/M38_K3-1_start.png` | `Art/Renders/keyframes/mart/styled/M39_K3-1_end.png` |

- 길이: 3초 · 난이도: 쉬움 · 예상 5.25크레딧
- 저장: `Art/Video/mart/K3-1_v01.mp4`
- 특히 볼 것: 계산원 얼굴

```
First-person view through my own eyes: the camera is my head, carried by a living body. My gaze rises from the cart to the checkout conveyor and the cashier. My hands let go of the handle and drop out of the frame.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. The cashier scans items with small arm movements, the conveyor belt creeps forward, and any shopper at another lane shifts their weight.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 이동 (계산 뒤 차 안)

### K3-1b

주차장: 장바구니를 들고 조수석으로 걸어감. 지나가는 사이 친구가 트렁크를 닫음. '얼른 타, 늦었어'

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C63_K3-1b_start.png) | ![](../Art/Renders/keyframes/camp/styled/C64_K3-1b_end.png) |
| `Art/Renders/keyframes/camp/styled/C63_K3-1b_start.png` | `Art/Renders/keyframes/camp/styled/C64_K3-1b_end.png` |

- 길이: 5초 · 난이도: 보통 · 예상 8.75크레딧
- 저장: `Art/Video/camp/K3-1b_v01.mp4`
- 특히 볼 것: 새 컷 (12/3). 대사(소리 · 자막): 친구 '얼른 타, 늦었어'. 트렁크 문이 한 번에 내려와 닫히는가, 짐 개수가 바뀌지 않는가, 친구 얼굴이 보이지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I walk through the supermarket parking lot toward our parked white car, coming from behind it and a little to its right; my arms and the shopping bag I carry stay below the frame the whole time. In the first two seconds my friend in a navy padded jacket, standing at the left rear corner of the car and seen from behind, pulls the raised tailgate down until it is closed, then walks out of the frame to the left toward the driver's door. I keep walking without stopping: I pass the right rear corner of the car and go on along its right side toward the front passenger door, so the car slides to the left half of the frame and its side doors come into view. The luggage in the trunk does not move.

The viewpoint is carried by a body, not locked on a tripod: it breathes with a faint, slow sway, and my head makes small natural adjustments to follow what my hands are doing. My hands move like real hands: they speed up and slow down, the fingers close around things with weight, and nothing slides, floats or teleports. In the final half second every movement comes to rest and the view holds still. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### K3-2

무릎 위 장바구니 → 창밖 (하늘이 노을에서 밤으로)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C05_K3-2_start.png) | ![](../Art/Renders/keyframes/camp/styled/C06_K3-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C05_K3-2_start.png` | `Art/Renders/keyframes/camp/styled/C06_K3-2_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/K3-2_v01.mp4`
- 특히 볼 것: 하늘이 노을에서 밤으로 바뀌는 것은 편집 · Unity로. 영상은 노을 그대로

```
First-person view through my own eyes: the camera is my head, carried by a living body. Sitting in the passenger seat of a moving car with a shopping bag on my lap. My gaze rises from the bag to the side window. Outside, dark pine tree silhouettes slide past slowly against a sunset sky.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 캠핑 도착

### K3-3

눈을 뜨면 캠핑장 입구. 차에서 내려 안내판 앞에 섬

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C73_K3-3_start.png) | ![](../Art/Renders/keyframes/camp/styled/C07_K4-1_start.png) |
| `Art/Renders/keyframes/camp/styled/C73_K3-3_start.png` | `Art/Renders/keyframes/camp/styled/C07_K4-1_start.png` |

- 길이: 6초 · 난이도: 쉬움 · 예상 10.5크레딧
- 저장: `Art/Video/camp/K3-3_v01.mp4`
- 특히 볼 것: 12/7 새 컷 (눈을 뜨면 캠핑장 입구). 차 안 → 차 밖으로 나오는 동안 캠핑장이 일그러지지 않는가, 끝 화면이 K4-1의 시작 그림과 같은가, 팻말 그림이 글자로 바뀌지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I open my eyes in the front passenger seat: the car is parked at night in front of the campsite entrance, and through the windshield I see the wooden campsite sign and our lit campsite behind it. I push the passenger door open on my right, get up from the seat and step out to the right of the car, so the dashboard, the mirror and the windshield frame sink and slide away to the left and out of the frame. I end up standing outside beside the car, looking at the wooden sign and the campsite. The car does not move.

The viewpoint moves with my whole body, never like a crane or a dolly: I shift my weight first, the movement eases in, wobbles very slightly on the way and settles with a small correction at the end. My gaze drifts toward what I am moving to. All of this is subtle, never shaky. In the final half second every movement comes to rest and the view holds still. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### K4-1

입구 팻말을 지나 사이트로 걸어 들어감

시작: 앞 영상의 마지막 프레임 (K3-3)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C07_K4-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C08_K4-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C07_K4-1_start.png` | `Art/Renders/keyframes/camp/styled/C08_K4-1_end.png` |

- 길이: 7초 · 난이도: 쉬움 · 예상 12.25크레딧
- 저장: `Art/Video/camp/K4-1_v01.mp4`
- 특히 볼 것: 팻말 그림(텐트 · 나무 · 불 · 화살표)이 글자로 바뀌지 않는가. 12/1: 그릴에 고기가 생기지 않는가 (아직 비어 있음)

```
First-person view through my own eyes: the camera is my head, carried by a living body. I walk past the wooden campsite sign and on into our campsite, toward the table, the grill and the two empty chairs, and slow to a stop behind the chairs. The grill is not in use yet: only coals glow under its bare grate.

The viewpoint moves like a calm person walking, not like a dolly or a gimbal glide, but the motion is very gentle: the background rises and falls by a barely visible amount with each step. The shopping cart and my two hands are the steady part of the picture: I hold the handle firmly, so the red bar, my hands and the basket stay at the same place and the same size at the bottom of the frame throughout, without bouncing, tilting or shaking. I walk at one even, unhurried pace, easing in and out. Before I change direction my eyes and head turn first, then my shoulders, and the cart follows last. The store glides past smoothly: shelves slide out of view at the sides and nothing pops or jumps. In the final half second every movement comes to rest and the view holds still. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### K4-2

앉으며 건너편 친구 자리를 봄. 그릴은 비어 있고 왼손에 고기 팩

시작: 앞 영상의 마지막 프레임 (K4-1)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C08_K4-1_end.png) | ![](../Art/Renders/keyframes/camp/styled/C09_K4-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C08_K4-1_end.png` | `Art/Renders/keyframes/camp/styled/C09_K4-2_end.png` |

- 길이: 6초 · 난이도: 쉬움 · 예상 10.5크레딧
- 저장: `Art/Video/camp/K4-2_v01.mp4`
- 특히 볼 것: 앉는 느낌(카메라가 낮아짐)이 자연스러운가. 12/1: 끝에 왼손의 고기 팩이 보이는가, 그릴은 끝까지 비어 있는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I take the last steps to my chair and sit down, so the camera moves forward and lowers to seated height, looking across the empty grill and the table toward the fire. As I settle, my friend's arm in a navy padded sleeve reaches in from the left edge of the frame and holds out a white tray of raw pork belly strips to me, and my left hand comes up from the bottom and takes hold of the tray, so that both hands are on it at the end. The grill stays empty, with the tongs resting on its rim. Timing: two seconds for the last steps, a second and a half to lower myself into the chair (the view sinks by about half a metre, leaning forward a little first), then the friend's arm holds out the tray and my left hand takes it.

The viewpoint moves with my whole body, never like a crane or a dolly: I shift my weight first, the movement eases in, wobbles very slightly on the way and settles with a small correction at the end. My gaze drifts toward what I am moving to. All of this is subtle, never shaky. In the final half second every movement comes to rest and the view holds still. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### C0-1

빈 그릴에 집게로 고기를 올림 (왼손의 고기 팩 → 그릴)

시작: 앞 영상의 마지막 프레임 (K4-2)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C09_K4-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C10_C0-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C09_K4-2_end.png` | `Art/Renders/keyframes/camp/styled/C10_C0-1_end.png` |

- 길이: 9초 · 난이도: 어려움 · 예상 15.75크레딧
- 저장: `Art/Video/camp/C0-1_v01.mp4`
- 특히 볼 것: 어려움 (12/1: 4초 → 6초). 고기가 팩에서 그릴로 옮겨지는가 (저절로 생기면 다시). 집게가 두 개로 늘어나지 않는가, 소매는 회색. 안 되면 '고기를 올리는 손'을 빼고 팩만 내려놓는 것으로 줄인다

```
First-person view through my own eyes: the camera is my head, carried by a living body. Seated. First second and a half: my friend's arm in the navy sleeve lets go of the tray and withdraws out of the left edge, leaving the tray in my left hand, while my gaze lowers to the empty grill. Next second and a half: my right hand comes in from the right and picks up the tongs resting on the grill. Then, about a second each, the tongs lift four strips of pork belly one at a time from the tray and lay them across the grate. Last second and a half: my left hand lowers the empty tray out of the bottom of the frame and my right hand holds the tongs over the meat, which begins to sizzle with thin smoke.

The viewpoint is carried by a body, not locked on a tripod: it breathes with a faint, slow sway, and my head makes small natural adjustments to follow what my hands are doing. My hands move like real hands: they speed up and slow down, the fingers close around things with weight, and nothing slides, floats or teleports. In the final half second every movement comes to rest and the view holds still. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### C0-2

그릴 → (왼쪽 조리대의 친구들을 봤다가) → 정면 허브

시작: 앞 영상의 마지막 프레임 (C0-1)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C10_C0-1_end.png) | ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C10_C0-1_end.png` | `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` |

- 길이: 5초 · 난이도: 보통 · 예상 8.75크레딧
- 저장: `Art/Video/camp/C0-2_v01.mp4`
- 특히 볼 것: 마지막 프레임이 캠핑 허브 그림과 같은가 (여기서 생각을 고름)

```
First-person view through my own eyes: the camera is my head, carried by a living body. I lift the tongs off the meat and lower my right hand to the right side of the grill, still holding them: the tongs stay in my hand at the bottom right of the frame, tips toward the grill, and never rest on the grill. My gaze rises, glances left at the two friends at the prep table, then settles on the wide view of the campsite.

The viewpoint is carried by a body, not locked on a tripod: it breathes with a faint, slow sway, and my head makes small natural adjustments to follow what my hands are doing. My hands move like real hands: they speed up and slow down, the fingers close around things with weight, and nothing slides, floats or teleports. In the final half second every movement comes to rest and the view holds still. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly. Whenever my right hand with the barbecue tongs is in the frame, it holds them low at the right side of the grill, almost still, with only the small sway of a relaxed arm; the tongs never touch the meat, never rest on the grill and never leave my hand.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 캠핑 초기 생각

### CA-4

폰을 들어 요일을 봄 (같이 쓰는 컷: C5-1m · C5-1i · C5-1s)

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (C0-2 · CA-4r · CA-5r · CA-6r · CA-7r)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C15_CA-4_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C15_CA-4_end.png` |

- 길이: 4초 · 난이도: 보통 · 예상 7크레딧
- 저장: `Art/Video/camp/CA-4_v01.mp4`
- 특히 볼 것: 캠핑에서 폰을 드는 공용 영상 (CA-4 · C5-1m · C5-1i · C5-1s). 12/1: 폰은 왼손

```
First-person view through my own eyes: the camera is my head, carried by a living body. Seated. My left hand reaches to the table, picks up the smartphone lying there and raises it upright in front of me at chest height, entering from the bottom left of the frame. My gaze tilts down to the phone. The phone screen stays plain dark. My right hand keeps holding the tongs low at the right of the grill.

My head tilts like a real neck, eyes first, easing in and out, never at a constant speed; my hand and my head move together but not in perfect sync. While I stand still the view breathes with a faint, slow sway, never locked like a tripod, but nothing shakes: the shopping cart and anything else standing on the floor stays perfectly still. In the final half second every movement comes to rest and the view holds still. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly. Whenever my right hand with the barbecue tongs is in the frame, it holds them low at the right side of the grill, almost still, with only the small sway of a relaxed arm; the tongs never touch the meat, never rest on the grill and never leave my hand.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### CA-4r

폰을 내리고 정면을 봄

시작: 앞 영상의 마지막 프레임 (CA-4)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C15_CA-4_end.png) | ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C15_CA-4_end.png` | `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` |

- 길이: 3초 · 난이도: 쉬움 · 예상 5.25크레딧
- 저장: `Art/Video/camp/CA-4r_v01.mp4`
- 특히 볼 것: 3초로 뽑음 (더 짧게 쓰려면 편집에서 줄임)

```
First-person view through my own eyes: the camera is my head, carried by a living body. I lower the phone with my left hand and put it back on the table, and my hand leaves the frame at the bottom left. My gaze rises to the wide view of the campsite.

My head tilts like a real neck, eyes first, easing in and out, never at a constant speed; my hand and my head move together but not in perfect sync. While I stand still the view breathes with a faint, slow sway, never locked like a tripod, but nothing shakes: the shopping cart and anything else standing on the floor stays perfectly still. In the final half second every movement comes to rest and the view holds still. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly. Whenever my right hand with the barbecue tongs is in the frame, it holds them low at the right side of the grill, almost still, with only the small sway of a relaxed arm; the tongs never touch the meat, never rest on the grill and never leave my hand.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### CA-5

테이블 위 폰을 봄

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (C0-2 · CA-4r · CA-5r · CA-6r · CA-7r)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C16_CA-5_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C16_CA-5_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 7크레딧
- 저장: `Art/Video/camp/CA-5_v01.mp4`

```
First-person view through my own eyes: the camera is my head, carried by a living body. Seated. My gaze turns down and to the left, toward the table where my phone lies, taking in the backpack and the cooler on the ground beside it.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. At the prep table the friend in the blue shirt straightens up from the green box, lifting a small steel pot out of it with both hands, and the friend in the green top turns toward him and reaches out with one hand to steady the pot. Both keep their backs to me and neither freezes. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly. Whenever my right hand with the barbecue tongs is in the frame, it holds them low at the right side of the grill, almost still, with only the small sway of a relaxed arm; the tongs never touch the meat, never rest on the grill and never leave my hand.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### CA-5r

정면으로 시선이 돌아옴

시작: 앞 영상의 마지막 프레임 (CA-5)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C16_CA-5_end.png) | ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C16_CA-5_end.png` | `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 7크레딧
- 저장: `Art/Video/camp/CA-5r_v01.mp4`
- 특히 볼 것: 3초로 뽑음 (더 짧게 쓰려면 편집에서 줄임)

```
First-person view through my own eyes: the camera is my head, carried by a living body. My gaze returns from the table up and to the right, back to the wide view of the campsite.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. At the prep table the friend in the blue shirt puts the small steel pot down and bends over the green box again, and the friend in the green top lowers her hand and turns back to the table. Both keep their backs to me and neither freezes. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly. Whenever my right hand with the barbecue tongs is in the frame, it holds them low at the right side of the grill, almost still, with only the small sway of a relaxed arm; the tongs never touch the meat, never rest on the grill and never leave my hand.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### CA-6

테이블을 훑어봄 (같이 쓰는 컷: C2-1)

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (C0-2 · CA-4r · CA-5r · CA-6r · CA-7r)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C17_CA-6_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C17_CA-6_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 7크레딧
- 저장: `Art/Video/camp/CA-6_v01.mp4`
- 특히 볼 것: C2-1과 같이 쓰는 영상

```
First-person view through my own eyes: the camera is my head, carried by a living body. Seated. My gaze lowers and drifts left across the camp table, over the bowls, plates and the white plastic bag, with the grill at the bottom of the view.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. At the prep table the friend in the blue shirt crouches down and reaches into the lower shelf of the table, and the friend in the green top lifts a mug to drink with one hand on her hip. Both keep their backs to me and neither freezes. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly. Whenever my right hand with the barbecue tongs is in the frame, it holds them low at the right side of the grill, almost still, with only the small sway of a relaxed arm; the tongs never touch the meat, never rest on the grill and never leave my hand.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### CA-6r

정면으로 시선이 돌아옴

시작: 앞 영상의 마지막 프레임 (CA-6)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C17_CA-6_end.png) | ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C17_CA-6_end.png` | `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 7크레딧
- 저장: `Art/Video/camp/CA-6r_v01.mp4`
- 특히 볼 것: 3초로 뽑음 (더 짧게 쓰려면 편집에서 줄임)

```
First-person view through my own eyes: the camera is my head, carried by a living body. My gaze rises from the table back to the wide view of the campsite.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. At the prep table the friend in the blue shirt stands up from the lower shelf and bends over the green box again, and the friend in the green top lowers her mug to the table. Both keep their backs to me and neither freezes. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly. Whenever my right hand with the barbecue tongs is in the frame, it holds them low at the right side of the grill, almost still, with only the small sway of a relaxed arm; the tongs never touch the meat, never rest on the grill and never leave my hand.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### CA-7

고개를 숙여 그릴을 멍하니 봄

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (C0-2 · CA-4r · CA-5r · CA-6r · CA-7r)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C18_CA-7_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C18_CA-7_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 7크레딧
- 저장: `Art/Video/camp/CA-7_v01.mp4`

```
First-person view through my own eyes: the camera is my head, carried by a living body. Seated. I let my head sink and stare blankly down at the grill and the meat on it.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly. Whenever my right hand with the barbecue tongs is in the frame, it holds them low at the right side of the grill, almost still, with only the small sway of a relaxed arm; the tongs never touch the meat, never rest on the grill and never leave my hand.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### CA-7r

정면으로 시선이 돌아옴

시작: 앞 영상의 마지막 프레임 (CA-7)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C18_CA-7_end.png) | ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C18_CA-7_end.png` | `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` |

- 길이: 3초 · 난이도: 쉬움 · 예상 5.25크레딧
- 저장: `Art/Video/camp/CA-7r_v01.mp4`
- 특히 볼 것: 3초로 뽑음 (더 짧게 쓰려면 편집에서 줄임)

```
First-person view through my own eyes: the camera is my head, carried by a living body. I lift my head from the grill back to the wide view of the campsite.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly. Whenever my right hand with the barbecue tongs is in the frame, it holds them low at the right side of the grill, almost still, with only the small sway of a relaxed arm; the tongs never touch the meat, never rest on the grill and never leave my hand.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 캠핑 분기 C1 주변

### C1-1

그릴 너머 → 화로대 불꽃 (꼬리 생각: 따뜻하다)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C12_C1-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C13_C1-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C12_C1-1_start.png` | `Art/Renders/keyframes/camp/styled/C13_C1-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/C1-1_v01.mp4`

```
First-person view through my own eyes: the camera is my head, carried by a living body. Seated. I lean slowly forward, past the grill, toward the fire pit, until the flames, the white chair and the axe in the stump fill the view.

The viewpoint moves with my whole body, never like a crane or a dolly: I shift my weight first, the movement eases in, wobbles very slightly on the way and settles with a small correction at the end. My gaze drifts toward what I am moving to. All of this is subtle, never shaky. In the final half second every movement comes to rest and the view holds still. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### C1b-1

그릴 너머 → 장작 더미와 도끼 (꼬리 생각: 장작 저거 직접 하신건가)

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (C0-2 · CA-4r · CA-5r · CA-6r · CA-7r)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C21_C1b-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C21_C1b-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/C1b-1_v01.mp4`

```
First-person view through my own eyes: the camera is my head, carried by a living body. Seated. My gaze turns slowly to the right, to the stack of firewood and the axe stuck in the stump beside the fire.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly. Whenever my right hand with the barbecue tongs is in the frame, it holds them low at the right side of the grill, almost still, with only the small sway of a relaxed arm; the tongs never touch the meat, never rest on the grill and never leave my hand.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### C1c-1

그릴 너머 → 옆 사이트 가족 (꼬리 생각: 우리 가족도 나중에)

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (C0-2 · CA-4r · CA-5r · CA-6r · CA-7r)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C11_C1c-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C11_C1c-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/C1c-1_v01.mp4`
- 특히 볼 것: 가족이 뒷모습 그대로인가

```
First-person view through my own eyes: the camera is my head, carried by a living body. Seated. My gaze turns to the right and lifts a little, past the fire and the firewood, to the neighbouring campsite where a family stands in the distance.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. The neighbouring family is alive: the man in blue shifts his weight, the children fidget, the adults by the far tent talk with small gestures. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly. Whenever my right hand with the barbecue tongs is in the frame, it holds them low at the right side of the grill, almost still, with only the small sway of a relaxed arm; the tongs never touch the meat, never rest on the grill and never leave my hand.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### C1c-2

옆 사이트 가족의 자리를 오래 봄

| 시작 프레임 (끝 프레임 없음) |
| --- |
| ![](../Art/Renders/keyframes/camp/styled/C22_C1c-2_start.png) |
| `Art/Renders/keyframes/camp/styled/C22_C1c-2_start.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/C1c-2_v01.mp4`
- 특히 볼 것: 시작 그림만 넣음 (끝 그림 없음). 거의 정지

```
First-person view through my own eyes: the camera is my head, carried by a living body. A long, still look at the neighbouring family's campsite. The camera does not move. Only the lantern light wavers very slightly.

The view is nearly still but alive: only a faint, slow breathing sway. No zoom and no drift across the scene. The man in blue in front lifts his paper cup for a sip, the mother arranges plates on the table, the father talks to the small boy with small hand gestures and the boy shifts from foot to foot; nobody leaves their place. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 캠핑 분기 C2 친구

### C2b-1

허브 → 웃음소리가 나는 조리대 · 텐트 쪽 친구들 ('왜 이리 웃음 소리가'가 성립하는 순간)

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (C0-2 · CA-4r · CA-5r · CA-6r · CA-7r)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C23_C2b-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C23_C2b-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/C2b-1_v01.mp4`
- 특히 볼 것: 친구 둘이 뒷모습 그대로인가

```
First-person view through my own eyes: the camera is my head, carried by a living body. Seated. My gaze turns to the left, toward the laughter, to the two friends at the prep table in front of the glowing tent.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly. Whenever my right hand with the barbecue tongs is in the frame, it holds them low at the right side of the grill, almost still, with only the small sway of a relaxed arm; the tongs never touch the meat, never rest on the grill and never leave my hand.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 캠핑 분기 C3 불

### C3-1

불꽃 근접, 아주 느리게 다가감

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C19_C3-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C20_C3-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C19_C3-1_start.png` | `Art/Renders/keyframes/camp/styled/C20_C3-1_end.png` |

- 길이: 6초 · 난이도: 쉬움 · 예상 10.5크레딧
- 저장: `Art/Video/camp/C3-1_v01.mp4`
- 특히 볼 것: 불꽃 모양이 로우폴리 그대로인가 (사실적인 불로 바뀌면 다시)

```
First-person view through my own eyes: the camera is my head, carried by a living body. Very slow push-in on the flames of the fire pit. Nothing else moves; only the flames flicker.

The view is nearly still but alive: only a faint, slow breathing sway. No zoom and no drift across the scene. In the final half second every movement comes to rest and the view holds still. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 캠핑 분기 C4 하늘

### C4-1

허브 → 연기를 따라 밤하늘

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (C0-2 · CA-4r · CA-5r · CA-6r · CA-7r)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C14_C4-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C14_C4-1_end.png` |

- 길이: 6초 · 난이도: 쉬움 · 예상 10.5크레딧
- 저장: `Art/Video/camp/C4-1_v01.mp4`

```
First-person view through my own eyes: the camera is my head, carried by a living body. Seated. My gaze follows the ribbon of smoke slowly upward, past the string lights, until only the dark night sky with small stars and the thin smoke trail fill the view.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest, exactly on the last frame. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly. Whenever my right hand with the barbecue tongs is in the frame, it holds them low at the right side of the grill, almost still, with only the small sway of a relaxed arm; the tongs never touch the meat, never rest on the grill and never leave my hand.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### C4-2

별을 오래 올려다봄

| 시작 프레임 (끝 프레임 없음) |
| --- |
| ![](../Art/Renders/keyframes/camp/styled/C24_C4-2_start.png) |
| `Art/Renders/keyframes/camp/styled/C24_C4-2_start.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/C4-2_v01.mp4`
- 특히 볼 것: 시작 그림만 넣음 (끝 그림 없음). 거의 정지

```
First-person view through my own eyes: the camera is my head, carried by a living body. A long, still look up at the night sky. The camera does not move. A few stars twinkle faintly and the thin smoke trail drifts very slowly.

The view is nearly still but alive: only a faint, slow breathing sway. No zoom and no drift across the scene. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 캠핑 분기 C6 친구

### C6a-1

테이블 → 조리대의 친구들 눈치를 살핌 (꼬리 생각: 애들 화 많이 났을까)

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (C0-2 · CA-4r · CA-5r · CA-6r · CA-7r)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C25_C6a-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C25_C6a-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/C6a-1_v01.mp4`

```
First-person view through my own eyes: the camera is my head, carried by a living body. Seated. My gaze turns to the left and settles on the two friends working at the prep table under the tarp, watching them from where I sit.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly. Whenever my right hand with the barbecue tongs is in the frame, it holds them low at the right side of the grill, almost still, with only the small sway of a relaxed arm; the tongs never touch the meat, never rest on the grill and never leave my hand.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### C6b-1

테이블의 장 본 봉지 → 일어나 민수가 있는 조리대로 감

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (C0-2 · CA-4r · CA-5r · CA-6r · CA-7r)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C26_C6b-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C26_C6b-1_end.png` |

- 길이: 6초 · 난이도: 쉬움 · 예상 10.5크레딧
- 저장: `Art/Video/camp/C6b-1_v01.mp4`
- 특히 볼 것: 일어나서 걷는 컷. 친구가 뒷모습 그대로인가, 텐트 앞 운동화

```
First-person view through my own eyes: the camera is my head, carried by a living body. I stand up from my chair and walk to the left, to the prep table under the tarp, stopping next to the friend who is bending over the green box. Timing: a second and a half to push myself up from the chair (I lean forward first, then the view rises by about half a metre), three and a half seconds of walking, and the last second stops as my gaze drops to the table.

The viewpoint moves with my whole body, never like a crane or a dolly: I shift my weight first, the movement eases in, wobbles very slightly on the way and settles with a small correction at the end. My gaze drifts toward what I am moving to. All of this is subtle, never shaky. In the final half second every movement comes to rest and the view holds still. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly. Whenever my right hand with the barbecue tongs is in the frame, it holds them low at the right side of the grill, almost still, with only the small sway of a relaxed arm; the tongs never touch the meat, never rest on the grill and never leave my hand.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### C6c-1

테이블을 훑어봄 → 일어나 조리대의 스피커로 감

시작: 그림 (앞 영상이 여럿: 전환으로 가림) (C0-2 · CA-4r · CA-5r · CA-6r · CA-7r)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C01_C0-2_end.png) | ![](../Art/Renders/keyframes/camp/styled/C27_C6c-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C01_C0-2_end.png` | `Art/Renders/keyframes/camp/styled/C27_C6c-1_end.png` |

- 길이: 6초 · 난이도: 쉬움 · 예상 10.5크레딧
- 저장: `Art/Video/camp/C6c-1_v01.mp4`
- 특히 볼 것: 스피커(검은 원통 + 고리 끈)가 유지되는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I stand up from my chair and walk to the left, right up to the prep table, stopping with the small dark cylindrical speaker on the table in the middle of my view. Timing: a second and a half to push myself up from the chair (I lean forward first, then the view rises by about half a metre), three and a half seconds of walking, and the last second stops as my gaze drops to the speaker.

The viewpoint moves with my whole body, never like a crane or a dolly: I shift my weight first, the movement eases in, wobbles very slightly on the way and settles with a small correction at the end. My gaze drifts toward what I am moving to. All of this is subtle, never shaky. In the final half second every movement comes to rest and the view holds still. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly. Whenever my right hand with the barbecue tongs is in the frame, it holds them low at the right side of the grill, almost still, with only the small sway of a relaxed arm; the tongs never touch the meat, never rest on the grill and never leave my hand.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 캠핑 탄 고기

### T-1b

조리대에서 돌아보니 그릴에서 연기가

시작: 앞 영상의 마지막 프레임 (C6b-1)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C26_C6b-1_end.png) | ![](../Art/Renders/keyframes/camp/styled/C69_T-1b_end.png) |
| `Art/Renders/keyframes/camp/styled/C26_C6b-1_end.png` | `Art/Renders/keyframes/camp/styled/C69_T-1b_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/T-1b_v01.mp4`
- 특히 볼 것: C6b 뒤 (조리대에 가 있던 경우). 고기는 끝 그림에서만 탐. 돌아보는 동안 친구들이 일그러지지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. Standing at the prep table, I turn my head and shoulders to the right and look back and down across the campsite to the place where I was sitting, where thin smoke is rising from the round charcoal grill in front of the two empty camping chairs: the meat on it has burnt black. The view tightens a little on the grill at the end. Timing: half a second still, then my head turns first and my shoulders follow; the turn takes about three seconds and the last second rests on the grill.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest, exactly on the last frame. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. Thin smoke rises from the meat on the grill. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### T-1c

조리대에서 돌아보니 그릴에서 연기가 (스피커 쪽에서)

시작: 앞 영상의 마지막 프레임 (C6c-1)

| 시작 프레임 | 끝 프레임 |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C27_C6c-1_end.png) | ![](../Art/Renders/keyframes/camp/styled/C69_T-1b_end.png) |
| `Art/Renders/keyframes/camp/styled/C27_C6c-1_end.png` | `Art/Renders/keyframes/camp/styled/C69_T-1b_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/T-1c_v01.mp4`
- 특히 볼 것: C6c 뒤 (스피커를 찾으러 간 경우). 끝 그림은 T-1b와 같음

```
First-person view through my own eyes: the camera is my head, carried by a living body. Standing at the prep table by the small speaker, I turn my head and shoulders to the right and look back and down across the campsite to the place where I was sitting, where thin smoke is rising from the round charcoal grill in front of the two empty camping chairs: the meat on it has burnt black. The view tightens a little on the grill at the end. Timing: half a second still, then my head turns first and my shoulders follow; the turn takes about three seconds and the last second rests on the grill.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest, exactly on the last frame. Whenever the two friends at the prep table are in view, the one bending over the green box keeps rummaging in it for the whole clip: his arms and shoulders keep moving as he digs and shifts things inside the box, he never freezes; the one beside him shifts her weight and moves an arm. Both stay at the table with their backs to me. Thin smoke rises from the meat on the grill. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and settle into exactly the pose shown in the last frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### T-1

화로대 쪽 → 그릴

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C28_T-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C29_T-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C28_T-1_start.png` | `Art/Renders/keyframes/camp/styled/C29_T-1_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 7크레딧
- 저장: `Art/Video/camp/T-1_v01.mp4`
- 특히 볼 것: 고기는 끝 그림에서만 검게 탐. 움직이는 동안 그릴이 화면 밖이므로 갑자기 변하는 것처럼 보이지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. My gaze swings back from the fire pit and the neighbours, down to the grill right in front of me, where the meat has burnt black.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. Thin smoke rises from the meat on the grill. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly. Whenever my right hand with the barbecue tongs is in the frame, it holds them low at the right side of the grill, almost still, with only the small sway of a relaxed arm; the tongs never touch the meat, never rest on the grill and never leave my hand.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### T-2

탄 고기를 집게로 집어 들어 봄

시작: 앞 영상의 마지막 프레임 (T-1)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C29_T-1_end.png) | ![](../Art/Renders/keyframes/camp/styled/C30_T-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C29_T-1_end.png` | `Art/Renders/keyframes/camp/styled/C30_T-2_end.png` |

- 길이: 4초 · 난이도: 보통 · 예상 7크레딧
- 저장: `Art/Video/camp/T-2_v01.mp4`
- 특히 볼 것: 집게가 끝 그림의 자리로 가는가. 고기가 갑자기 생기거나 사라지지 않는가. 탄 색이 유지되는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. Looking down at the grill with the burnt, black strips of meat. My right hand with the tongs comes in from the right, the tips close on one burnt strip, lift it a few centimetres off the grate and hold it there, stiff and black, so the view moves a little closer to it. The other strips stay on the grate.

The viewpoint is carried by a body, not locked on a tripod: it breathes with a faint, slow sway, and my head makes small natural adjustments to follow what my hands are doing. My hands move like real hands: they speed up and slow down, the fingers close around things with weight, and nothing slides, floats or teleports. In the final half second every movement comes to rest and the view holds still. Thin smoke rises from the burnt meat and the coals glow and pulse. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### T-3

탄 고기 → 조리대 쪽에서 오는 친구. '키친타월 좀 갖다줘'

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C31_T-3_start.png) | ![](../Art/Renders/keyframes/camp/styled/C32_T-3_end.png) |
| `Art/Renders/keyframes/camp/styled/C31_T-3_start.png` | `Art/Renders/keyframes/camp/styled/C32_T-3_end.png` |

- 길이: 6초 · 난이도: 어려움 · 예상 10.5크레딧
- 저장: `Art/Video/camp/T-3_v01.mp4`
- 특히 볼 것: 11/29: 친구가 실제로 다가옴 (끝 그림을 새로 만듦). 다가오는 친구의 얼굴 · 턱이 한 번도 화면에 들어오지 않는가, 조리대에 친구가 둘로 늘지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. My gaze rises from the burnt meat on the grill, up and to the left, toward the prep table under the tarp. While my gaze rises, one friend, the woman in the olive-green top, walks over from the prep table and stops right in front of my table at the right edge of the frame, facing me. She is only ever visible from the neck down: her head stays above the top edge of the frame the whole time. The other friend keeps rummaging in the green box at the prep table with his back to me. Timing: my gaze takes about three seconds to rise; the friend walks over during the whole clip and stops in the last second.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly. Whenever my right hand with the barbecue tongs is in the frame, it holds them low at the right side of the grill, almost still, with only the small sway of a relaxed arm; the tongs never touch the meat, never rest on the grill and never leave my hand.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 캠핑 엔딩 E1

### E1-1

테이블에서 뒤로 빠짐

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C33_E1-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C34_E1-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C33_E1-1_start.png` | `Art/Renders/keyframes/camp/styled/C34_E1-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/E1-1_v01.mp4`

```
First-person view through my own eyes: the camera is my head, carried by a living body. I lean back slowly in my chair, so the camera pulls back a little from the table with the leftover dishes and the edge of the grill comes into view on the right.

The viewpoint moves with my whole body, never like a crane or a dolly: I shift my weight first, the movement eases in, wobbles very slightly on the way and settles with a small correction at the end. My gaze drifts toward what I am moving to. All of this is subtle, never shaky. In the final half second every movement comes to rest and the view holds still. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E1-1d

음료 캔 버전

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C36_E1-1d_start.png) | ![](../Art/Renders/keyframes/camp/styled/C37_E1-1d_end.png) |
| `Art/Renders/keyframes/camp/styled/C36_E1-1d_start.png` | `Art/Renders/keyframes/camp/styled/C37_E1-1d_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/E1-1d_v01.mp4`
- 특히 볼 것: 음료 캔 버전 (M3일 때만)

```
First-person view through my own eyes: the camera is my head, carried by a living body. I lean back slowly in my chair, so the camera pulls back a little from the table with the leftover dishes and the silver drink can, and the edge of the grill comes into view on the right.

The viewpoint moves with my whole body, never like a crane or a dolly: I shift my weight first, the movement eases in, wobbles very slightly on the way and settles with a small correction at the end. My gaze drifts toward what I am moving to. All of this is subtle, never shaky. In the final half second every movement comes to rest and the view holds still. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 캠핑 엔딩 E2

### E2-1

그릴 → 왼쪽 텐트

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C38_E2-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C39_E2-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C38_E2-1_start.png` | `Art/Renders/keyframes/camp/styled/C39_E2-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/E2-1_v01.mp4`

```
First-person view through my own eyes: the camera is my head, carried by a living body. My gaze rises from the grill and turns to the left, past my friend who sits just beyond the table, up to the prep table in front of the glowing tent under the tarp, where the friend in the blue shirt is busy.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. Whenever the friend in the blue shirt at the prep table is in view, he keeps rummaging in the green box for the whole clip: his arms and shoulders keep moving and he never freezes; he stays at the table with his back to me. Nobody else stands at the prep table. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E2-1b

맥주 버전

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C41_E2-1b_start.png) | ![](../Art/Renders/keyframes/camp/styled/C42_E2-1b_end.png) |
| `Art/Renders/keyframes/camp/styled/C41_E2-1b_start.png` | `Art/Renders/keyframes/camp/styled/C42_E2-1b_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/E2-1b_v01.mp4`
- 특히 볼 것: 맥주 버전 (M6일 때). 식탁의 주황 캔 두 개가 유지되는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. My gaze rises from the grill and turns to the left, past my friend who sits just beyond the table, up to the prep table in front of the glowing tent under the tarp, where the friend in the blue shirt is busy.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. Whenever the friend in the blue shirt at the prep table is in view, he keeps rummaging in the green box for the whole clip: his arms and shoulders keep moving and he never freezes; he stays at the table with his back to me. Nobody else stands at the prep table. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E2-2

텐트 → (폰 진동) → 텐트 입구

시작: 앞 영상의 마지막 프레임 (E2-1)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C39_E2-1_end.png) | ![](../Art/Renders/keyframes/camp/styled/C40_E2-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C39_E2-1_end.png` | `Art/Renders/keyframes/camp/styled/C40_E2-2_end.png` |

- 길이: 3초 · 난이도: 쉬움 · 예상 5.25크레딧
- 저장: `Art/Video/camp/E2-2_v01.mp4`
- 특히 볼 것: 아주 작은 움직임. 끝 그림 오른쪽 아래에 라면 봉지가 드러남. 대사(소리 · 자막): 친구 '왜 이렇게 두리번거려?'

```
First-person view through my own eyes: the camera is my head, carried by a living body. A small shift of my gaze, a little down and to the right, toward the entrance of the tent behind the prep table.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. Whenever the friend in the blue shirt at the prep table is in view, he keeps rummaging in the green box for the whole clip: his arms and shoulders keep moving and he never freezes; he stays at the table with his back to me. Nobody else stands at the prep table. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E2-2b

맥주 버전

시작: 앞 영상의 마지막 프레임 (E2-1b)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C42_E2-1b_end.png) | ![](../Art/Renders/keyframes/camp/styled/C74_E2-2b_end.png) |
| `Art/Renders/keyframes/camp/styled/C42_E2-1b_end.png` | `Art/Renders/keyframes/camp/styled/C74_E2-2b_end.png` |

- 길이: 3초 · 난이도: 쉬움 · 예상 5.25크레딧
- 저장: `Art/Video/camp/E2-2b_v01.mp4`
- 특히 볼 것: 맥주 버전 (M6일 때, 12/7 새 컷). 식탁의 주황 캔 두 개가 유지되고 라면 봉지가 생기지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. A small shift of my gaze, a little down and to the right, toward the entrance of the tent behind the prep table.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. Whenever the friend in the blue shirt at the prep table is in view, he keeps rummaging in the green box for the whole clip: his arms and shoulders keep moving and he never freezes; he stays at the table with his back to me. Nobody else stands at the prep table. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 캠핑 엔딩 E3

### E3-1

추가 물건을 들고 이야기를 시작함 → 식탁 건너편에 앉은 친구 (불 쪽으로 돌아앉은 비스듬한 뒷모습)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C43_E3-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C44_E3-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C43_E3-1_start.png` | `Art/Renders/keyframes/camp/styled/C44_E3-1_end.png` |

- 길이: 5초 · 난이도: 보통 · 예상 8.75크레딧
- 저장: `Art/Video/camp/E3-1_v01.mp4`
- 특히 볼 것: 보통. 봉지 그림(그릇 · 면)이 유지되는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. Holding the orange noodle packet in both hands in front of me. My gaze lifts from the packet and turns left, to my friend who sits just beyond the table and the prep table behind her, while the packet stays in my hands and slides to the lower right of the frame.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. Whenever the friend in the blue shirt at the prep table is in view, he keeps rummaging in the green box for the whole clip: his arms and shoulders keep moving and he never freezes; he stays at the table with his back to me. Nobody else stands at the prep table. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E3-1b

맥주 버전

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C47_E3-1b_start.png) | ![](../Art/Renders/keyframes/camp/styled/C48_E3-1b_end.png) |
| `Art/Renders/keyframes/camp/styled/C47_E3-1b_start.png` | `Art/Renders/keyframes/camp/styled/C48_E3-1b_end.png` |

- 길이: 5초 · 난이도: 보통 · 예상 8.75크레딧
- 저장: `Art/Video/camp/E3-1b_v01.mp4`
- 특히 볼 것: 보통. 맥주 버전. 캔 디자인이 유지되는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. Holding the orange cat-face can in my right hand in front of me. My gaze lifts and turns left, to my friend who sits just beyond the table and the prep table behind her, while the can stays in my hand at the right of the frame.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. Whenever the friend in the blue shirt at the prep table is in view, he keeps rummaging in the green box for the whole clip: his arms and shoulders keep moving and he never freezes; he stays at the table with his back to me. Nobody else stands at the prep table. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E3-2

말이 이어지며 시선이 친구에게서 모닥불 쪽으로 옮겨 감

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C45_E3-2_start.png) | ![](../Art/Renders/keyframes/camp/styled/C46_E3-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C45_E3-2_start.png` | `Art/Renders/keyframes/camp/styled/C46_E3-2_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/E3-2_v01.mp4`
- 특히 볼 것: 식탁의 라면 봉지가 시작과 끝 모두에 있음. 대사(소리 · 자막): 친구 '야, 내 얘기 듣고 있어?'

```
First-person view through my own eyes: the camera is my head, carried by a living body. My gaze turns slowly to the right, away from my friend who sits just beyond the table (she slides out of the left edge of the frame), across the cream chair and the fire, to the firewood and the neighbouring campsite.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. Whenever the friend in the blue shirt at the prep table is in view, he keeps rummaging in the green box for the whole clip: his arms and shoulders keep moving and he never freezes; he stays at the table with his back to me. Nobody else stands at the prep table. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E3-2b

맥주 버전

시작: 앞 영상의 마지막 프레임 (E3-1b)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C48_E3-1b_end.png) | ![](../Art/Renders/keyframes/camp/styled/C75_E3-2b_end.png) |
| `Art/Renders/keyframes/camp/styled/C48_E3-1b_end.png` | `Art/Renders/keyframes/camp/styled/C75_E3-2b_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/E3-2b_v01.mp4`
- 특히 볼 것: 맥주 버전 (M6일 때, 12/7 새 컷). 캔 디자인과 손가락 수가 유지되는가, 라면 봉지가 생기지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. Holding the orange cat-face can in my right hand. My gaze turns slowly to the right, away from my friend who sits just beyond the table (she slides out of the left edge of the frame), across the cream chair and the fire, to the firewood and the neighbouring campsite; the can stays in my hand at the lower right.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. Whenever the friend in the blue shirt at the prep table is in view, he keeps rummaging in the green box for the whole clip: his arms and shoulders keep moving and he never freezes; he stays at the table with his back to me. Nobody else stands at the prep table. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 캠핑 엔딩 E4

### E4-0

내 무릎을 내려다봄: 다리를 떨고 손가락으로 두드림

| 시작 프레임 (끝 프레임 없음) |
| --- |
| ![](../Art/Renders/keyframes/camp/styled/C72_E4-0_end.png) |
| `Art/Renders/keyframes/camp/styled/C72_E4-0_end.png` |

- 길이: 4초 · 난이도: 보통 · 예상 7크레딧
- 저장: `Art/Video/camp/E4-0_v01.mp4`
- 특히 볼 것: 무릎이 빠르고 작게 떨리는가(다리가 휘거나 늘어나지 않는가). 손가락 수가 유지되는가. 왼손 · 의자 · 바닥은 가만히 있는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. Looking down at my own lap in the camping chair. My right knee bounces up and down fast and without stopping, a small quick jiggle from the heel, and the fingers of my right hand drum on my thigh one after another, again and again. My left hand lies still on the other leg. The bouncing and the drumming never stop during the clip; the chair, the ground and everything else stay still.

The view is nearly still but alive: only a faint, slow breathing sway. No zoom and no drift across the scene. My friend in the chair right beside me, at the right edge of the frame, stays where she is; only her forearm shifts a little. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E4-3

옆자리 친구가 내 무릎에 손을 얹음: 다리 떨림이 멈춤

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C72_E4-0_end.png) | ![](../Art/Renders/keyframes/camp/styled/C76_E4-3_end.png) |
| `Art/Renders/keyframes/camp/styled/C72_E4-0_end.png` | `Art/Renders/keyframes/camp/styled/C76_E4-3_end.png` |

- 길이: 4초 · 난이도: 보통 · 예상 7크레딧
- 저장: `Art/Video/camp/E4-3_v01.mp4`
- 특히 볼 것: 12/7 새 컷. 대사(소리 · 자막): 친구 '왜 이렇게 바빠?'. 손이 셋(내 손 둘 + 친구 손 하나)으로 유지되는가, 친구 손이 오른쪽에서 들어오는가, 무릎 떨림이 멈추는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. Looking down at my own lap in the camping chair again; my right knee is still bouncing fast. In the first second and a half my friend, who sits in the chair right beside me, reaches over from the right edge of the frame and lays her left hand flat on my right knee. Under her hand the bouncing slows and stops, and my own two hands lie still on my thighs. Her hand stays on my knee, calm, until the end; nothing else moves.

The view is nearly still but alive: only a faint, slow breathing sway. No zoom and no drift across the scene. In the final half second every movement comes to rest and the view holds still. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E4-1

컵 근접: 가만히 못 있는 시선

| 시작 프레임 (끝 프레임 없음) |
| --- |
| ![](../Art/Renders/keyframes/camp/styled/C49_E4-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C49_E4-1_end.png` |

- 길이: 5초 · 난이도: 보통 · 예상 8.75크레딧
- 저장: `Art/Video/camp/E4-1_v01.mp4`
- 특히 볼 것: 시선이 톡톡 튀는가(부드러운 패닝이 되지 않는가). 테이블 위 물건이 변하거나 움직이지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. A close look at the cup and the empty plates on the low table after the meal. My eyes keep hopping: cup, plate with chopsticks, crumpled tissue, back to the cup, the other plate, the cup again, each stop shorter than the one before. Nothing on the table moves; only the firelight flickers on it.

I am sitting still in my camping chair, but my eyes cannot stay in one place: the view makes small, quick hops from one thing to the next and stops for less than a second on each, like eyes that keep jumping. The hops are small, never a pan across the whole scene, and my body does not move forward or back. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E4-2

테이블 앞쪽: 시선이 떠돌다 가라앉음

| 시작 프레임 (끝 프레임 없음) |
| --- |
| ![](../Art/Renders/keyframes/camp/styled/C50_E4-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C50_E4-2_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/E4-2_v01.mp4`
- 특히 볼 것: 앞 3초는 떠돌고 뒤 2초는 가라앉는가. 끝 화면이 시작 그림과 거의 같은 구도로 멈추는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. The wider view of the table in front of me. For the first three seconds my eyes still hop between the things on the table and the fire behind it, the hops getting slower and smaller. In the last two seconds the view comes to rest on the middle of the table and stays there, calm.

I am sitting still in my camping chair, but my eyes cannot stay in one place: the view makes small, quick hops from one thing to the next and stops for less than a second on each, like eyes that keep jumping. The hops are small, never a pan across the whole scene, and my body does not move forward or back. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E4-1d

컵 근접: 가만히 못 있는 시선 (음료 캔 버전)

| 시작 프레임 (끝 프레임 없음) |
| --- |
| ![](../Art/Renders/keyframes/camp/styled/C66_E4-1d_end.png) |
| `Art/Renders/keyframes/camp/styled/C66_E4-1d_end.png` |

- 길이: 5초 · 난이도: 보통 · 예상 8.75크레딧
- 저장: `Art/Video/camp/E4-1d_v01.mp4`
- 특히 볼 것: 시선이 톡톡 튀는가(부드러운 패닝이 되지 않는가). 테이블 위 물건이 변하거나 움직이지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. A close look at the cup and the empty plates on the low table after the meal. My eyes keep hopping: cup, plate with chopsticks, crumpled tissue, back to the cup, the other plate, the cup again, each stop shorter than the one before. Nothing on the table moves; only the firelight flickers on it.

I am sitting still in my camping chair, but my eyes cannot stay in one place: the view makes small, quick hops from one thing to the next and stops for less than a second on each, like eyes that keep jumping. The hops are small, never a pan across the whole scene, and my body does not move forward or back. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E4-2d

테이블 앞쪽: 시선이 떠돌다 가라앉음 (음료 캔 버전)

| 시작 프레임 (끝 프레임 없음) |
| --- |
| ![](../Art/Renders/keyframes/camp/styled/C67_E4-2d_end.png) |
| `Art/Renders/keyframes/camp/styled/C67_E4-2d_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/E4-2d_v01.mp4`
- 특히 볼 것: 앞 3초는 떠돌고 뒤 2초는 가라앉는가. 끝 화면이 시작 그림과 거의 같은 구도로 멈추는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. The wider view of the table in front of me. For the first three seconds my eyes still hop between the things on the table and the fire behind it, the hops getting slower and smaller. In the last two seconds the view comes to rest on the middle of the table and stays there, calm.

I am sitting still in my camping chair, but my eyes cannot stay in one place: the view makes small, quick hops from one thing to the next and stops for less than a second on each, like eyes that keep jumping. The hops are small, never a pan across the whole scene, and my body does not move forward or back. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 캠핑 엔딩 E5

### E5-1

새 고기를 올린 그릴 → 테이블 위 추가 물건에 꽂힘

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C38_E2-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C51_E5-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C38_E2-1_start.png` | `Art/Renders/keyframes/camp/styled/C51_E5-1_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 7크레딧
- 저장: `Art/Video/camp/E5-1_v01.mp4`

```
First-person view through my own eyes: the camera is my head, carried by a living body. My gaze lifts a little from the grill with the fresh meat to the table behind it, coming to rest on the orange noodle packet lying in front of the plates.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E5-1b

맥주 버전

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C41_E2-1b_start.png) | ![](../Art/Renders/keyframes/camp/styled/C55_E5-1b_end.png) |
| `Art/Renders/keyframes/camp/styled/C41_E2-1b_start.png` | `Art/Renders/keyframes/camp/styled/C55_E5-1b_end.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 7크레딧
- 저장: `Art/Video/camp/E5-1b_v01.mp4`
- 특히 볼 것: 맥주 버전

```
First-person view through my own eyes: the camera is my head, carried by a living body. My gaze lifts a little from the grill with the fresh meat to the table behind it, coming to rest on the two orange cans standing beside the plates.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E5-2

테이블의 라면 봉지를 집어 가슴 앞으로 들고 뜯기 시작함 (동작 도중에 컷)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C52_E5-2_start.png) | ![](../Art/Renders/keyframes/camp/styled/C53_E5-2_end.png) |
| `Art/Renders/keyframes/camp/styled/C52_E5-2_start.png` | `Art/Renders/keyframes/camp/styled/C53_E5-2_end.png` |

- 길이: 6초 · 난이도: 어려움 · 예상 10.5크레딧
- 저장: `Art/Video/camp/E5-2_v01.mp4`
- 특히 볼 것: 어려움. 동작 도중에 컷이므로 뜯기 시작하는 데서 끝남. 손가락 수. 12/1: 손이 그릴 위를 지나가지 않는가 (왼쪽으로 돌아감), 시작 그림에 라면 봉지가 있는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I lean forward a little. My left hand reaches past the left side of the grill, never over the coals, to the table, picks up the orange noodle packet lying in front of the plates and brings it back in front of my chest as I sit back; my gaze tilts down to follow it. My right hand joins it, and my fingers grip the top edge of the packet and begin to tear it open. No tongs are on the grill or in the picture. Timing: two seconds to lean and reach, two seconds to bring the packet back in front of my chest, and in the last two seconds my right hand joins and the tearing begins.

The viewpoint is carried by a body, not locked on a tripod: it breathes with a faint, slow sway, and my head makes small natural adjustments to follow what my hands are doing. My hands move like real hands: they speed up and slow down, the fingers close around things with weight, and nothing slides, floats or teleports. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E5-2c

코펠이 그릴 위에

| 시작 프레임 (끝 프레임 없음) |
| --- |
| ![](../Art/Renders/keyframes/camp/styled/C54_E5-2c_start.png) |
| `Art/Renders/keyframes/camp/styled/C54_E5-2c_start.png` |

- 길이: 5초 · 난이도: 어려움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/E5-2c_v01.mp4`
- 특히 볼 것: 시작 그림만 넣음 (끝 그림 없음). 코펠 · 고기가 움직이지 않는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. A still look down at the grill: a silver camping pot filled with water sits on the grate beside the strips of meat. The camera does not move. Thin steam begins to rise from the water and the coals glow.

The view is nearly still but alive: only a faint, slow breathing sway. No zoom and no drift across the scene. The water surface trembles and the meat sizzles with a thin wisp of smoke. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E5-2b

맥주 버전

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C56_E5-2b_start.png) | ![](../Art/Renders/keyframes/camp/styled/C57_E5-2b_end.png) |
| `Art/Renders/keyframes/camp/styled/C56_E5-2b_start.png` | `Art/Renders/keyframes/camp/styled/C57_E5-2b_end.png` |

- 길이: 5초 · 난이도: 어려움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/E5-2b_v01.mp4`
- 특히 볼 것: 어려움. 맥주 버전. 캔 디자인, 손가락 수

```
First-person view through my own eyes: the camera is my head, carried by a living body. Holding the orange cat-face can in my right hand above the grill. I raise the can up and forward in a toast toward the friends, and my gaze rises with it to the campsite and the fire.

The viewpoint is carried by a body, not locked on a tripod: it breathes with a faint, slow sway, and my head makes small natural adjustments to follow what my hands are doing. My hands move like real hands: they speed up and slow down, the fingers close around things with weight, and nothing slides, floats or teleports. In the final half second every movement comes to rest and the view holds still. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. Whenever the friend in the blue shirt at the prep table is in view, he keeps rummaging in the green box for the whole clip: his arms and shoulders keep moving and he never freezes; he stays at the table with his back to me. Nobody else stands at the prep table. Whenever the neighbouring campsite is in view, none of its small figures stands frozen: one adult walks a few steps, another gestures while talking, a child takes a step or two; they stay at their own site. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```


---

## 캠핑 엔딩 E6

### E6-1

접시 → 왼쪽 아래 가방

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C58_E6-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C59_E6-1_end.png) |
| `Art/Renders/keyframes/camp/styled/C58_E6-1_start.png` | `Art/Renders/keyframes/camp/styled/C59_E6-1_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/E6-1_v01.mp4`

```
First-person view through my own eyes: the camera is my head, carried by a living body. My gaze turns down and to the left, from the table with the leftover dishes to the cooler box and the olive backpack on the ground.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E6-1d

음료 캔 버전

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C61_E6-1d_start.png) | ![](../Art/Renders/keyframes/camp/styled/C62_E6-1d_end.png) |
| `Art/Renders/keyframes/camp/styled/C61_E6-1d_start.png` | `Art/Renders/keyframes/camp/styled/C62_E6-1d_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/E6-1d_v01.mp4`
- 특히 볼 것: 음료 캔 버전 (M3일 때만)

```
First-person view through my own eyes: the camera is my head, carried by a living body. My gaze turns down and to the left, from the table with the leftover dishes and the silver drink can to the cooler box and the olive backpack on the ground.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E6-2

가방 → 접시

시작: 앞 영상의 마지막 프레임 (E6-1)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C59_E6-1_end.png) | ![](../Art/Renders/keyframes/camp/styled/C58_E6-1_start.png) |
| `Art/Renders/keyframes/camp/styled/C59_E6-1_end.png` | `Art/Renders/keyframes/camp/styled/C58_E6-1_start.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 7크레딧
- 저장: `Art/Video/camp/E6-2_v01.mp4`

```
First-person view through my own eyes: the camera is my head, carried by a living body. My gaze returns from the cooler box and the backpack on the ground, up and to the right, back to the table with the leftover dishes.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E6-3

접시 → 테이블 앞 바닥 얼룩 (테이블 다리가 위에 보임)

시작: 앞 영상의 마지막 프레임 (E6-2)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C58_E6-1_start.png) | ![](../Art/Renders/keyframes/camp/styled/C60_E6-3_end.png) |
| `Art/Renders/keyframes/camp/styled/C58_E6-1_start.png` | `Art/Renders/keyframes/camp/styled/C60_E6-3_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/E6-3_v01.mp4`
- 특히 볼 것: 얼룩 모양이 끝 그림과 같은가. 12/1: 얼룩은 테이블 바로 앞 바닥. 테이블 다리가 끝까지 화면 위에 보이는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I lean forward a little and my gaze drops from the dishes on the table to the ground right in front of the table, where a reddish sauce stain lies on the dirt between me and the table. The front edge and the legs of the table stay visible at the top of the frame the whole time, and the olive backpack stays at the left edge.

The viewpoint moves with my whole body, never like a crane or a dolly: I shift my weight first, the movement eases in, wobbles very slightly on the way and settles with a small correction at the end. My gaze drifts toward what I am moving to. All of this is subtle, never shaky. In the final half second every movement comes to rest and the view holds still. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E6-2d

음료 캔 버전

시작: 앞 영상의 마지막 프레임 (E6-1d)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C62_E6-1d_end.png) | ![](../Art/Renders/keyframes/camp/styled/C61_E6-1d_start.png) |
| `Art/Renders/keyframes/camp/styled/C62_E6-1d_end.png` | `Art/Renders/keyframes/camp/styled/C61_E6-1d_start.png` |

- 길이: 4초 · 난이도: 쉬움 · 예상 7크레딧
- 저장: `Art/Video/camp/E6-2d_v01.mp4`
- 특히 볼 것: 음료 캔 버전 (M3일 때만). 캔이 끝 그림과 같은 자리에 있는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. My gaze returns from the cooler box and the backpack on the ground, up and to the right, back to the table with the leftover dishes and the silver drink can.

This is a head turn, not a camera pan: my eyes lead and my head follows, starting slowly, moving quickest in the middle and slowing into the target, where it overshoots by a hair and settles back. The path is a gentle arc, not a straight line, and the horizon tips a degree or so with my neck. Before and after the turn the view is not frozen: it breathes with a faint, slow sway. In the final half second every movement comes to rest and the view holds still. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

### E6-3d

음료 캔 버전

시작: 앞 영상의 마지막 프레임 (E6-2d)

| 시작 프레임 | 끝 장면 기준 (모델에 넣지 않음 · 검수용) |
| --- | --- |
| ![](../Art/Renders/keyframes/camp/styled/C61_E6-1d_start.png) | ![](../Art/Renders/keyframes/camp/styled/C68_E6-3d_end.png) |
| `Art/Renders/keyframes/camp/styled/C61_E6-1d_start.png` | `Art/Renders/keyframes/camp/styled/C68_E6-3d_end.png` |

- 길이: 5초 · 난이도: 쉬움 · 예상 8.75크레딧
- 저장: `Art/Video/camp/E6-3d_v01.mp4`
- 특히 볼 것: 음료 캔 버전 (M3일 때만). 얼룩 모양이 끝 그림과 같은가. 12/1: 얼룩은 테이블 바로 앞 바닥. 테이블 다리가 끝까지 화면 위에 보이는가

```
First-person view through my own eyes: the camera is my head, carried by a living body. I lean forward a little and my gaze drops from the dishes and the silver drink can on the table to the ground right in front of the table, where a reddish sauce stain lies on the dirt between me and the table. The front edge and the legs of the table stay visible at the top of the frame the whole time, and the olive backpack stays at the left edge.

The viewpoint moves with my whole body, never like a crane or a dolly: I shift my weight first, the movement eases in, wobbles very slightly on the way and settles with a small correction at the end. My gaze drifts toward what I am moving to. All of this is subtle, never shaky. In the final half second every movement comes to rest and the view holds still. My friend in the olive-green top stays seated in the navy chair just beyond the low table for the whole clip, turned away from me toward the fire: she warms her hands, lifts her paper cup for a small sip or shifts her shoulders a little, and never freezes. She never turns her face toward the camera, and wherever the start image cuts off her head at the edge of the frame, her head stays out of the picture. The fire flickers gently, the smoke drifts slowly upward, and the coals in the grill glow and pulse softly.

Keep the stylized low-poly 3D look of the input frames exactly: the same faceted shapes, flat colour blocks, soft gradients and lighting. Every object is rigid and keeps its shape, colour, count and position; nothing morphs, appears or disappears. Background people are alive, never frozen like mannequins, but they stay in their places: they do not walk away, do not turn their faces to the camera, and keep the pose they have in the first frame. No text appears or changes. One continuous first-person shot at normal real-time speed: no cuts, no zoom effects, no slow motion, no speed ramps, constant exposure and colour.
```

