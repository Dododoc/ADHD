# 마트 영상 끝까지 뽑기 (12/11 설계)

목표: 마트 생성 단위 77개(`GEN_UNITS_mart.md`)를 전부 쓸 수 있는 영상으로 만든다. 막히면 넘기고 끝에 다시 돌아온다. 하나도 비워 두지 않는다.

## 흐름 (단위마다 같음)
1. **렌더 받기**: 팀원 렌더 `renders/<컷>.mp4` → `Art/Video/A_1211/render/pillar/`에 넣음
2. **생성 단위 만들기**: 이어지는 컷은 붙이고, 긴 컷은 나눔 (ffmpeg, `GEN_UNITS_mart.md` 그대로)
3. **올리기 → 뽑기 (480p 초안)**: 아래 "모델 정하기" 표대로. 4~6개씩 묶어 한 번에
4. **확인**: 렌더 | 결과 나란히(`gen/<단위>_cmp.mp4`) + 1초 간격 시트. 아래 "합격 기준"
5. **합격 → Topaz 1080p 업스케일** (9초에 3크레딧, 12/11 시험)
6. `SHOT_LOG.md`에 한 줄, 이 문서 진행표 갱신

## 동시에 돌리기 (12/11 규칙: 한 가지만 하며 기다리지 않는다)
항상 세 줄이 같이 돈다. 한 줄이 기다리면 다른 줄을 진행한다.
| 줄 | 하는 일 | 기다릴 때 |
|---|---|---|
| ① 팀원 PC | 렌더 (컷 렌더 · 고친 컷 다시 렌더). 0.2초/프레임이라 67컷 약 1시간 | 끝난 컷부터 바로 보내 받음 |
| ② Higgsfield | 생성은 묶음으로 넣고 바로 다음 일로. 결과 확인 · 비교 영상 · 업스케일은 결과가 올 때 | 렌더가 없으면 넣을 게 없음 → ①을 기다리지 말고 ③ |
| ③ 이 PC | Blender 고치기(한 번에 하나) · 점검 시트 · 문장 · 편집(이어 붙이기, 눈 깜빡임) · 캠핑장 준비 | — |
- 쉬운 컷(손 없음 · 사람 멀리)부터 Flash로 먼저 쭉 뽑는다
- 어려운 컷(손 · 사람 연기)은 Seedance 2.5로 두 번까지: 1차 배경 + 사람 연기, 손이 틀리면 2차로 손만 고침(video_edit + 손 시트)
- 중요한 셋: 비주얼(스타일 카드)과 일치, 사람이 자연스럽게 움직임, 손
- 이음새가 심하지 않으면 편집에서 눈 깜빡임으로 넘김 (생성 비용 없음)

## 12/11 저녁에 바뀐 것 (사용자 확인 결과)
- 사람: 원기둥 → **머리 달린 기둥 사람**(옷 색 몸통 · 피부색 머리 · 뒤통수 머리카락). 문장은 "얼굴 없는 마네킹 = 진짜 사람으로 모두 바꿈, 남으면 안 됨"
- 화면에 나오는 사람은 **Blender에서 광선으로 잰 목록**(`Tools/blender_people_in_cuts.py` → `Art/Blender/previz/<장면>_people_in_cuts.json`)으로 문장 · 시트를 정함. 손으로 빼지 않음 ("친구만" 같은 문장 금지)
- 스타일: "렌더는 거친 블록아웃, 카메라 · 자리만 따름. 단색 · 각진 모양 · 평평한 조명은 따르지 말고 스타일 카드로 다시 만듦"
- 카메라: 몸 돌리기 평균 55도/초(최대 130), 걸음 흔들림 2배, 늘 작은 손떨림. 카메라가 렌더와 어긋나기 쉬운 컷은 "렌더 카메라를 그대로, 어느 쪽으로 돌지 말 것"을 더함 (K3-1에서 효과)
- 단위: 15초까지 붙임. 같은 렌더(M3-2 · MA-2r)는 한 번
- 다음 단위를 뽑을 때 앞 단위 마지막 장면을 참고 그림으로 더 넣어 톤을 이음
- 첫 시험(새 렌더가 오면): K3-1(사람 · 스타일) + M1-3(손 · 빠른 돌기) 각 4초, 약 24크레딧. 통과하면 쭉 뽑음

## 모델 정하기
| 종류 | 단위 예 | 첫 모델 | 넣는 그림 |
|---|---|---|---|
| A 걷기 · 사람 멀리 | MA-*, M2-1m/s, M5-1, M6-1, M6-1w, MA-8w | **Flash 480p** | 렌더 + 스타일 카드 (+ 가까운 직원 시트) |
| B 폰만 든 손 | K0a~K0j-1 전화 출발, MA-2r/5r/6r, M3-2, M3-2p, M4-2t/p, K1-1 | **Flash 480p** | 렌더 + 스타일 카드 + 손 시트 |
| B 손으로 물건 다룸 | M1-*, M2-1b+c, M2-2*, M2-3s/4s, M5-2/3, K0k-1/1k/2/3, K0l-*, K0m-*, M6-2, S0-2 | **Seedance 2.5 480p** | 렌더 + 스타일 카드 + 손 시트 (+ 직원 시트) |
| C 친구 연기 | K2h-1, K2f-1, K3-1 | **Seedance 2.5 480p** | 렌더 + 스타일 카드 + 친구 시트 + 손 시트 |

공통 문장 틀: 렌더 = 카메라 · 자리 · 시간 · 물건 색만 따름 / 기둥은 사람 자리 표시(주황 = 직원, 파랑 = 손님, 초록 = 친구), 기둥 자리에 시트의 사람이 서서 **시간 순서로 적은 행동**을 함 / 스타일 카드의 밝은 매끈한 3D / 기둥에 없는 사람은 넣지 않음 / 시계 · 1+1 말고 글자 없음.

## 합격 기준
- 카메라가 렌더대로 움직임 (방향 · 멈춤 · 고개 돌림)
- 사람이 정해진 행동을 함 (굳어 있지 않음), 기둥 수보다 사람이 많지 않음
- 손가락 다섯, 물건을 쥔 모양이 맞음
- 물건 · 표지 색이 렌더와 같음 (테이블 흰색 등)
- 이음새: 앞 단위 끝과 크게 다르지 않음 (밝기는 후처리로 맞춤)

## 막혔을 때 (순서대로, 한 단위에 최대 3번)
1. **같은 모델 다시 1번**: 틀린 점을 문장에 콕 집어 고침 (예: "turn left first", "the staff keeps stirring")
2. **모델 올림**: Flash → Seedance 2.5 (2.5에서 실패했으면 → 단위를 더 짧게 나눠 2.5)
3. **보류**: 진행표에 "보류 · 이유"만 적고 다음 단위로. 전부 한 바퀴 돈 뒤 돌아옴
   - 렌더 문제(카메라 · 겹침)면 Blender에서 고쳐 그 컷만 다시 렌더 (팀원 PC, 여러 개 모아서)
   - 사람 연기 문제면 기둥 대신 시트 그림 한 장을 start_image로 넣어 시도
   - 그래도 안 되면 마지막 수단: 앞뒤 컷으로 잇는 편집(짧게 자르기 · 눈 깜빡임 전환)

## 기다리는 것 (막히면 다른 일부터)
| 기다림 | 그동안 할 일 |
|---|---|
| 팀원 기둥 렌더 | 시트 점검 결과로 프리비즈 고치기, 캐릭터 시트 준비, 캠핑장 단위 표 |
| 폰 다시 찍기 (M5-2k, K2-1, K3-1a, S1-3) | 그 단위만 맨 뒤로 |
| 친구 · 정육 · 계산원 3칸 시트 (사용자 ChatGPT) | 없는 동안은 기존 시트(`CHR_friend_sheet.png` 등)로 뽑고, 새 시트가 오면 C등급만 다시 |
| 크레딧 부족 | 잔액 300 아래면 알리고, 충전 전까지 렌더 · 점검 · 편집 작업 |

## 크레딧 (12/11)
- 초안: Flash 2.5/초, Seedance 2.5 3/초 → 마트 약 1,760 (다시 뽑기 여유 20% 포함 약 2,100)
- 업스케일: Topaz 1080p 9초 3 → 마트 전체 약 250
- 잔액 2,343 (12/11). 캠핑장 전에 충전 필요

## 진행표
`GEN_UNITS_mart.md`의 상태 칸을 갱신 (기둥 렌더 기다림 → 렌더 받음 → 초안 → 합격 / 다시 / 보류 → 1080p).

## 3칸 캐릭터 시트 (ChatGPT, 사용자가 만듦 · 없으면 기존 시트로 진행)
시식 직원 `CHR_staff_sample_sheet3.png`과 같은 틀: 회색 바탕, 왼쪽 얼굴 없는 전신 앞모습 · 가운데 얼굴 없는 전신 뒷모습 · 오른쪽 큰 얼굴. 기존 시트를 같이 첨부하고 아래 문장.
저장 이름: `Art/Concept/characters/CHR_<이름>_sheet3.png`

공통 앞부분:
> Make a character reference sheet in exactly the same layout and rendering style as the attached sample-staff sheet: plain light grey background, three panels side by side. Left: full body front view with NO facial features (blank face). Middle: full body back view. Right: large head-and-shoulders portrait with the face clearly visible, friendly neutral expression. Smooth, soft, clean 3D illustration, soft studio light, no text, no logos, no props.

- 친구 (`CHR_friend_sheet3.png`, 첨부: `CHR_friend_sheet.png`): "The character: a Korean man in his early 20s, short messy black hair, navy blue short-sleeve crew-neck T-shirt, dark charcoal straight pants, black shoes. Same face and clothes as the attached sheet."
- 정육 점원 (`CHR_staff_butcher_sheet3.png`, 첨부: `CHR_staff_butcher_sheet.png`): "The character: a Korean male butcher in his 30s, white tall paper cook hat, white short-sleeve shirt, long navy apron from chest to knee with neck strap and waist ties, dark grey pants, black shoes. Same face and clothes as the attached sheet."
- 계산원 (`CHR_staff_cashier_sheet3.png`, 첨부: `CHR_staff_cashier_sheet.png`): "The character: a Korean woman in her 20s, black chin-length bob hair, orange short-sleeve shirt, long navy apron from chest to knee with a small white name badge, dark grey pants, black shoes. Same face and clothes as the attached sheet."
