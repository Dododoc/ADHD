# 소리 목록 — 장면별 바탕음 · 사건 소리 (12/14, 줄 D)

> 12/15: 소리 넣기는 **`Art/Audio/timeline/sound_timeline.html`**(팀원이 컷 + 초에 놓고 내보냄 → Unity가 그대로 틂, 사용법 `Docs/COLLAB.md`).

사운드 씬 · Unity에 넣기는 팀원 담당이라, 이 문서는 **무엇이 어느 컷 몇 초에 필요한지 + 재료가 어디 있는지**만 정리한다.

- 번호(A-07, C-17 …)는 `Docs/SOUND_REQUEST.md`(12/7 요청서)와 같다. 소리마다의 자세한 설명 · 파일 규칙은 그 문서를 본다.
- 컷 순서 · 대사 시각은 `Assets/_Project/Data/flow.json` 기준. **초는 컷 시작에서 센 값**이고 컷 길이는 Blender 프리비즈 컷 길이(`Art/Blender/previz/*_previz_cuts.json`)다. 영상이 바뀌면 조금 달라질 수 있다.
- 상태 표시
  - **있음** = `Assets/_Project/Audio/` 안에 완성본이 있음
  - **후보(12/7)** = 예전에 받은 freesound 후보 3개씩이 `Art/Audio/freesound/mart/<번호>/`에 있음 (아직 안 고름)
  - **후보(12/14)** = 오늘 찾은 후보. CC0 1개를 `Art/Audio/candidates/freesound/`에 받아 둠 (파일 이름 앞 숫자 = freesound 번호)
  - **없음** = 직접 녹음 또는 생성이 필요 (5장)
- 받은 것은 모두 **미리듣기 MP3**(원본 WAV는 freesound 로그인 토큰이 있어야 받음). 고르면 원본으로 다시 받는 것을 추천.
- **아무것도 들어 보지 않았다.** 이름 · 태그 · 길이로 고른 것이라 사용자가 들어 봐야 한다.

## 1. 장면별 바탕음 (루프, 컷이 바뀌어도 이어짐)

| 장면 | 컷 (흐름 순) | 소리 | 번호 | 상태 · 재료 |
| --- | --- | --- | --- | --- |
| 시작: 주차하는 차 안 | O-2 · O-3 · O-4 | 정차한 차 안 (낮은 엔진 공회전, 조용한 실내) | A-01 | 후보(12/14) `522223` |
| 마트 매장 | S0-1 ~ 계산대 (K2 계열)까지 전부 | 넓은 실내 울림 · 냉장고 웅 · 멀리 웅성임 · 카트 | A-02 | **있음** `Assets/_Project/Audio/Ambience/amb_mart_room_loop.wav` (60초 루프, Freesound #237331 Soundkrampf CC0) |
| 마트 매장 위 얕게 | 마트 전체 | 매장 음악 | A-03 | 후보(12/7) `Art/Audio/freesound/mart/A-03/` (CC0 3개) |
| 마트 계산대 쪽 | 마트 전체, 계산대 컷(K1-1 · K2 계열)에서 커짐 | 멀리 계산대 삑 · 웅성임 | A-04 | 후보(12/7) `.../mart/A-04/` (CC0 3개) |
| 정육 쇼케이스 앞 | MA-1 끝 · M1-1 · M1-2 | 냉장 쇼케이스 웅 (가까이) | C-03 | 후보(12/7) `.../mart/C-03/` |
| 마트 주차장 (늦은 오후) | K3-1b · K3-1c | 야외 주차장, 멀리 차 · 바람 | A-05 | 후보(12/14) `689715` |
| 달리는 차 안 | K3-2 · K3-2s | 도로 소음, 일정한 속도 | A-06 | 후보(12/14) `521767` |
| 캠핑장 밤 | K3-3 ~ 엔딩 끝 | 풀벌레 · 약한 바람 | A-07 | 후보(12/14) `750874` |
| 화로대 불 | K4-1 ~ 엔딩 끝. 불을 보는 C1-1 · C3-1에서 커짐 | 타닥타닥 | A-08 | 후보(12/14) `729395` (이음매 없는 루프라고 적힘) |
| 그릴의 고기 (보통) | C0-1 ~ 결과 컷, 엔딩의 굽는 장면 | 지글지글 | A-09 | 후보(12/14) `783813` |
| 그릴의 고기 (탐) | T-1 · T-1b · T-1c · T-2 · T-3 | 세게 타는 소리 · 기름 튐 | A-10 | 후보(12/14) `642773` |
| 친구들 말소리 | K4-1 ~ 끝. C2b-1 · C6a-1에서 커짐 | 알아듣지 못할 2~3명 수다 | A-11 | 후보(12/14) `653920` — 모두 외국어 · 실내 녹음이라 **직접 녹음 권장** |
| 옆 사이트 가족 | C1c-1 · C1c-1r · C1c-2 | 멀리 아이 목소리 | A-12 | 후보(12/14) `84359` |
| 일기장 (맨 끝) | 엔딩 뒤 일기 | 조용한 방 | A-13 | 후보(12/14) `451181` |

## 2. 사건 소리 (컷 · 초)

### 시작 · 차 안

| 컷 | 초 | 사건 | 번호 | 상태 · 재료 |
| --- | --- | --- | --- | --- |
| O-2 (6.0초) | 0 ~ 4.6 | 차가 굴러와 4.6초에 섬 (`camp_cuts.json` ride) | C-01 | 없음 — A-01 위에 감속 · 브레이크를 얹음 (직접 녹음 또는 A-06 끝부분 응용) |
| O-3 (8.0초) | 3.2 | 친구 대사 "넌 고기랑 쌈이랑 음료…" (목소리는 대사 녹음) | — | 폰 메모 화면이 있으면 D-06 터치 · D-03 알림 |
| O-4 (4.0초) | 컷 중 | 창 너머 고양이 (작게 한 번) | C-02 | 후보(12/14) `825631` |
| O-4 → S0-1 | 이음새 | 차 문 열고 내림 | B-09 | 후보(12/14) `556689` |

### 마트 (예전 후보가 대부분 있음)

| 컷 | 초 | 사건 | 번호 | 상태 · 재료 |
| --- | --- | --- | --- | --- |
| 걷는 컷 전부 (S1-1 · MA-1 · MA-3 · MA-8 …) | 걷는 동안 | 발걸음 · 카트 바퀴 | B-01 · B-03 | 후보(12/7) `.../mart/B-01/` · `B-03/` |
| S0-1 · MA-2 · MA-5 · MA-6 · M3-1 · M4-1 / …r | 폰을 꺼낼 때 / 넣을 때 | 주머니 · 옷 스침 | B-04 · B-05 | 후보(12/7) `B-04/` · `B-05/` |
| 마트 허브 → MA-5 | MA-5 직전 | 주머니 속 진동 | D-01 | 후보(12/7) `D-01/` |
| MA-5 · M3-1 계열 | 화면이 뜰 때 | 알림음 (연달아) | D-03 · D-04 | 후보(12/7) `D-03/` (D-04는 D-03 반복) |
| M1-2 · M1-3 계열 | 팩을 집을 때 · 카트에 넣을 때 | 고기 팩 랩 · 카트에 툭 | C-04 · C-05 | 후보(12/7) `C-04/` · `C-05/` |
| M2-1 (8.0초) · M2-1b (4.5초) | 시식대 앞 | 라면 끓는 소리 | C-06 | 후보(12/7) `C-06/` |
| M2-1b → M2-1c (4.5초) | M2-1c 약 2.0초("맛있네"가 뜨는 0.45) 직전 | 시식 컵 후루룩 | C-07 | 후보(12/7) `C-07/` (488578 slurping noodles 등) |
| M2-2 | 라면 묶음을 들 때 | 비닐 바스락 | C-08 | 후보(12/7) `C-08/` |
| M5-2 · M5-3 | 블록 상자 · 인형 | 달그락 · 천 | C-09 · C-10 | 후보(12/7) `C-09/` · `C-10/` |
| M6-1 · M6-2 | 냉장고 문 · 캔 | 유리문 · 캔 부딪힘 · 보냉백 | C-11 · C-12 · C-13 | 후보(12/7) `C-11/` · `C-12/` · `C-13/` |
| M3-2 · M4-2 계열 · K0 계열 | "어? 벌써 시간이…"가 뜰 때 | 시간이 훌쩍 (먹먹 → 돌아옴) | C-14 | 후보(12/7) `C-14/` |

**전화 (K0 계열, 민수 "어디야? 왜 이렇게 안 와?")** — 폰이 다 올라온 뒤 1초 동안 울리는 화면이 보이고 받음 (`build_flow.py` CALL_AT · CALL_RING). 벨은 폰이 올라오는 동안 시작해 받는 순간 끊김.

| 컷 (길이) | 폰이 다 올라옴 (초) | 받고 대사 (초) | 소리 |
| --- | --- | --- | --- |
| K0a-1 (23.5) | 19.6 | 20.6 ~ 23.2 | 벨 D-05 → 받는 소리 D-08 → 전화 목소리 |
| K0b-1 (14.5) | 8.7 | 9.7 ~ 12.3 | 〃 |
| K0c-1 (8.0) | 6.8 | 6.8 ~ 9.4 (컷보다 김) | 〃 |
| K0d-1 (14.5) | 7.9 | 8.9 ~ 11.5 | 〃 |
| K0e-1 (12.0) | 7.5 | 8.4 ~ 11.0 | 〃 |
| K0f-1 (8.0) | 6.8 | 6.8 ~ 9.4 (컷보다 김) | 〃 |
| K0g-1 (11.0) | 6.8 | 7.8 ~ 10.4 | 〃 |
| K0h-1 (8.0) | 6.7 | 6.7 ~ 9.3 (컷보다 김) | 〃 |
| K0i-1 (10.0) | 7.0 | 7.4 ~ 10.0 | 〃 |
| K0j-1 (19.5) | 7.4 | 8.4 ~ 11.0 | 〃 |
| K0k-1 (5.5) | 4.5 | 4.5 ~ 7.1 (컷보다 김) | 〃 |
| K0k-1k (4.0) | 2.9 | 2.9 ~ 5.5 (컷보다 김) | 〃 |
| K0l-1 (5.5) | 4.4 | 4.4 ~ 7.0 (컷보다 김) | 〃 |
| K0m-2 (18.0) | 0.7 | 1.7 ~ 4.3 | 〃 |

벨 D-05 · 받는 소리 D-08: 후보(12/7) `.../mart/D-05/` · `D-08/`. 실제 통신사 · 앱 고유음은 쓰지 않는다.

**계산대**

| 컷 | 초 | 사건 | 번호 | 상태 · 재료 |
| --- | --- | --- | --- | --- |
| K1-1 계열 · K2-1 계열 | 계산대 가까이 | 바코드 '삑' (드문드문) · 컨베이어 | C-17 · C-18 · A-04 | 후보(12/7) `C-17/` · `C-18/` (C-18의 495892는 CC BY — 출처 표기 필요). 계산하는 컷 K3-1은 12/14에 흐름에서 빠져 '삑'은 바탕음으로만 |
| K2-1 (3.0) | 1.7 | 친구 "어? 고기 어딨어?" | — | 대사 |
| K2h-1 (13.5) | 4.6 뒤 | 친구가 뛰어감 (멀어지는 발소리) | C-20 | 후보(12/7) `B-02/` 응용 |
| K2f-1 | 팩을 넣을 때 | 친구 손이 고기를 카트에 | C-21 | C-05 응용 |

### 마트 → 캠핑장

| 컷 (길이) | 초 | 사건 | 번호 | 상태 · 재료 |
| --- | --- | --- | --- | --- |
| K3-1b (5.5) | 컷 중 (친구가 트렁크를 닫음) | 트렁크 닫힘 | B-10 | 후보(12/14) `433591` |
| K3-1b (5.5) | 1.9 | 친구 "얼른 타, 늦었어" | — | 대사 |
| K3-1b · K3-2 | 들고 있는 동안 | 장바구니 · 비닐 | B-11 | 없음 — C-08 · C-19 후보(12/7) 응용 |
| K3-1c (13.5) | 끝쪽 문이 닫힐 때 | 차 문 닫힘 (안에서) | B-09 | 후보(12/14) `556689` |
| K3-1c 끝 ~ K3-2 | 출발 | 시동 → 출발 | C-22 | 후보(12/14) `333320` |
| K3-2s (10.0) → K3-3 | 잠들어 화면이 어두운 동안 | A-06(달리는 차)이 A-07(캠핑장 밤)로 먼저 바뀜 | — | Unity 처리 |
| K3-3 (17.5) | 문이 열릴 때 · 걷는 동안 | 차 문 열림 · 흙길 발걸음 | B-09 · B-07 | 후보(12/14) `556689` · `352870` |
| K4-1 (7.5) | 걷는 동안 / 3.4 | 발걸음 / 친구들 "왜 이렇게 늦었어, 배고파" | B-07 | 후보(12/14) `352870` / 대사 |
| K4-2 (7.5) | 의자에 앉을 때 / 2.2 | 캠핑 의자 삐걱 / "늦었으니까 네가 구워" | B-08 | 후보(12/14) `654189` (일반 의자 소리 — 캠핑 의자 직접 녹음 권장) |

### 캠핑장 (허브 C0-2에서 고른 길)

| 컷 (길이) | 초 | 사건 | 번호 | 상태 · 재료 |
| --- | --- | --- | --- | --- |
| C0-1 (9.0) | 1.7 / 2.5부터 0.85초마다 | 집게를 쥠 / 고기를 한 줄씩 올림 (치익) | C-23 / C-24 | 후보(12/14) `531222` / A-09 응용 |
| C1-1 · C3-1 (각 3.0) | 컷 중 | 장작이 크게 탁 | C-25 | A-08 후보에서 골라 냄 |
| C1c-1 · C1c-2 | 컷 내내 | 옆 사이트 아이 목소리 커짐 | A-12 | 후보(12/14) `84359` |
| C2b-1 (3.0) · C2-1 (3.0) | 컷 중 | 친구들 웃음이 터짐 | C-26 | 후보(12/14) `403058` — **직접 녹음 권장** |
| C2-1 | 컷 중 | 텐트 천 펄럭 | C-27 | 후보(12/14) `569538` |
| C4-1 · C4-2 | 하늘을 보는 동안 | 바탕음만 (불 · 말소리를 줄임) | — | Unity 처리 |
| CA-5 · C5-1 계열 · CA-6 | 폰 · 테이블 | 화면 터치, 테이블 위 물건 달그락 | D-06 · C-28 | 후보(12/7) `D-06/` · 후보(12/14) `316643` |
| CA-5 · CA-6 | 테이블 위 폰 | 테이블 위 진동 | D-02 | 후보(12/14) `708216` |
| C6b-1 (6.0) · C6c-1 (6.5) | 걸어갈 때 / 쪼그려 앉을 때 | 흙길 발걸음 / 앉기 | B-07 / B-06 | 후보(12/14) `352870` / 후보(12/7) `B-06/` |
| C6c-1 | 컷 중 | 블루투스 스피커 켜짐 | C-29 | 없음 — 생성 제안 (실제 제품 고유음 쓰지 않음) |
| 탄 고기 직전 (앞 컷 끝 화면에서 1.7초 멈춤) | 멈춤 시작 | 친구 "야, 고기 타!" — Unity 알림 `CutMarker(다음 컷 T-1 · T-1b · T-1c, "cue")`. 그 뒤 눈을 감았다 그릴 장면에서 뜸 | — | 대사 (12/14 추가) |
| T-1 (3.5) · T-1b (5.5) · T-1c (5.0) | 컷 내내 | 고기가 타는 치익 · 연기 | A-10 · C-30 | 후보(12/14) `642773` (12/14 T-2 뺌) |
| T-3 (7.0) | 처음 / 2.1 | 다가오는 발소리 / 친구 "버리고 다른 줄 굽자. 키친타월 좀 갖다줘" | C-31 | B-07 응용 / 대사 |

### 엔딩

| 컷 (길이) | 초 | 사건 | 번호 | 상태 · 재료 |
| --- | --- | --- | --- | --- |
| E1-1 (3.0) | 1.0 | 빈 접시 · 수저 / "아까 부탁한 건?" | C-32 | C-28 후보 응용 / 대사 |
| E1-2 (2.5, 그림) | 0.2 | "＿＿＿＿ 좀 갖다줘" (단어만 빠짐) | — | 대사 편집 |
| E2-1 · E2-1b (3.0) | 컷 중 | 모기 (좌 ↔ 우), 풀숲 바스락 | C-33 · C-34 | 후보(12/14) `662970` / C-34 없음 |
| E2-2 · E2-2b (3.0) | 1.7 / 끝 | "왜 이렇게 두리번거려?" / 손뼉 | C-35 | 대사 / 없음(직접 녹음) |
| E3-1b · E5-2b | 캔을 딸 때 | 맥주 캔 따기 | C-36 | 후보(12/14) `523322` |
| E3-1 · E3-1b (3.0) / E3-2 · E3-2b (3.5) | 2.2 / 1.1 · 2.7 | "응, 응…" / "방금 영화 얘기 아니었어?" · "야, 숨 좀 쉬어" | — | 대사 |
| E4-0 (4.0) | 컷 내내 | 무릎 두드림 · 다리 떠는 옷 스침 | C-37 | 없음 — 직접 녹음 (B-05 후보 응용 가능) |
| E4-1 · E4-2 (각 2.5, 그림) | 컷 중 | 컵 만지작 · 어깨 툭 | C-38 · C-39 | 없음 — 직접 녹음 |
| E4-3 (4.0) | 0.8 | "왜 이렇게 바빠?" | — | 대사 |
| E5-1 · E5-1b (3.0) | 컷 중 | 고기 올림 치익 | C-24 | A-09 응용 |
| E5-2 (3.5) | 컷 중 / 1.1 | 라면 봉지 뜯기 / "야, 고기 굽다 말고 뭐 해" | C-40 | C-08 후보(12/7, 582298 instant noodle foil) / 대사 |
| E5-2c (3.0) | 처음 / 0.6 | 코펠을 그릴에 · 물 끓기 시작 / "그만해, 고기부터 굽자니까" | C-41 | 물 끓기는 C-06 후보(12/7), 코펠 금속 소리는 없음(직접 녹음) / 대사 |
| E5-2b (3.0) | 0.4 · 1.8 | 대사 두 줄 | — | 대사 |
| E6-1 (3.0) · E6-2 (3.0) | 0.3 / 1.4 · 컷 중 | "접시 좀 갖다줘" / "접시는?" · 가방 지퍼 | C-42 | 대사 / 후보(12/14) `212180` |
| E6-3 (3.0) | 컷 중 | 물티슈로 닦음 | C-43 | 없음 — 직접 녹음 |
| 일기 | 한 줄마다 3~4초 | 펜으로 쓰는 소리 | C-44 | 후보(12/14) `337086` |

## 3. 오늘 찾은 freesound 후보 (12/14, 모두 CC0)

검색어는 영어 일반 말("night forest crickets ambience" 등)만 썼다. ↓ = `Art/Audio/candidates/freesound/`에 받은 것 (미리듣기 MP3, 소리마다 1개). 받은 25개의 출처표는 같은 폴더 `CREDITS.md` · `freesound-manifest.json`.

| 번호 | 이름 (길이) | 올린 사람 | 라이선스 | 주소 | 받음 |
| --- | --- | --- | --- | --- | --- |
| A-01 | Vehicle_Car_Peugeot_308_Idle_Interior_Loop_Mono (14.8초) | Nox_Sound | CC0 | https://freesound.org/s/522223/ | ↓ |
| A-01 | Interior Car Drive Night Shelby Rd … T5 (52.7초, 신호 대기 공회전 포함) | tickle_feet_frida | CC0 | https://freesound.org/s/847763/ | |
| A-01 | Interior Neighborhood Drive Brentwood TN … T2 (227초) | tickle_feet_frida | CC0 | https://freesound.org/s/847648/ | |
| A-05 | City parking lot ambience … far voices and slight wind (106.5초) | felix.blume | CC0 | https://freesound.org/s/689715/ | ↓ |
| A-05 | City parking lot ambience with city hum … (282.7초) | felix.blume | CC0 | https://freesound.org/s/689365/ | |
| A-05 | City parking lot ambience with diverse motors … (221.8초) | felix.blume | CC0 | https://freesound.org/s/689710/ | |
| A-06 | over the bridge Highway drive interior (190.6초) | gecop | CC0 | https://freesound.org/s/521767/ | ↓ |
| A-06 | Interior Car Drive Night Nashville … T1 (658초) | tickle_feet_frida | CC0 | https://freesound.org/s/847647/ | |
| A-06 | Interior_Truck-manual_Some_traffic_Noise (151.9초) | roisin.gleeson | CC0 | https://freesound.org/s/699130/ | |
| A-07 | Crickets at night in a forest (190초) | LukaCafuka | CC0 | https://freesound.org/s/750874/ | ↓ |
| A-07 | Night ambience near a farm (179초, 양 소리 태그 있음) | LukaCafuka | CC0 | https://freesound.org/s/819503/ | |
| A-07 | Forest at night, crickets, cicadas … Sian Ka'an (300초) | felix.blume | CC0 | https://freesound.org/s/328293/ | |
| A-08 | Campfire 01 (109초, 이음매 없는 루프 태그) | HECKFRICKER | CC0 | https://freesound.org/s/729395/ | ↓ |
| A-08 | Campfire 02 (267.6초, 루프 태그) | HECKFRICKER | CC0 | https://freesound.org/s/729396/ | |
| A-08 | Campfire Close Crackling Sticks (185.6초) | FunWithSound | CC0 | https://freesound.org/s/588401/ | |
| A-09 | Meat sizzling (13초) | LukaCafuka | CC0 | https://freesound.org/s/783813/ | ↓ |
| A-09 | meat_grill.wav (21.9초) | Ottomaani138 | CC0 | https://freesound.org/s/232696/ | |
| A-09 | Sizzling Steaks on a Gas Grill (18.4초) | Urkki69 | CC0 | https://freesound.org/s/587177/ | |
| A-10 | Sausages on Brasero (51.1초, burning 태그) | nicoproson | CC0 | https://freesound.org/s/642773/ | ↓ |
| A-11 | Small Crowd Walla (28초, 실내) | IENBA | CC0 | https://freesound.org/s/653920/ | ↓ |
| A-11 | Indoor adult murmur, small group (26.5초) | SpliceSound | CC0 | https://freesound.org/s/260121/ | |
| A-11 | Outdoors Walla (40초, 스페인어 · 축제) | IENBA | CC0 | https://freesound.org/s/834339/ | |
| A-12 | children distant (22.1초, 비명 태그) | cognito perceptu | CC0 | https://freesound.org/s/84359/ | ↓ |
| A-12 | Altenthann – Midday Rural Village Ambience … Children (2023초) | TSP-Talk | CC0 | https://freesound.org/s/847111/ | |
| A-13 | room tone small trailer bedroom night quiet … (205초) | kyles | CC0 | https://freesound.org/s/451181/ | ↓ |
| A-13 | room tone medium apartment kitchen night quiet (241초) | kyles | CC0 | https://freesound.org/s/635728/ | |
| A-13 | room tone quiet apartment kitchen night … (108.9초) | kyles | CC0 | https://freesound.org/s/635732/ | |
| B-07 | Footsteps Dirt Gravel (35초) | PotatokingXII | CC0 | https://freesound.org/s/352870/ | ↓ |
| B-07 | 01-21 Footsteps, sneakers on gravel and leaves (41.3초) | SpliceSound | CC0 | https://freesound.org/s/218304/ | |
| B-07 | Footsteps_6_Dirt_shoe (6.3초) | monte32 | CC0 | https://freesound.org/s/353799/ | |
| B-08 | sitting on a squeaky chair (4.7초) | CorneRoose | CC0 | https://freesound.org/s/654189/ | ↓ |
| B-09 | Car Door open and close (4.0초) | NachtmahrTV | CC0 | https://freesound.org/s/556689/ | ↓ |
| B-09 | Car Door open and close 2 (4.6초) | NachtmahrTV | CC0 | https://freesound.org/s/556691/ | |
| B-09 | Car Door open and close 3 (5.5초) | NachtmahrTV | CC0 | https://freesound.org/s/556690/ | |
| B-10 | Car Trunk (5.6초, 열고 닫음) | jackthemurray | CC0 | https://freesound.org/s/433591/ | ↓ |
| B-10 | CarBootClose (1.2초) | jmdh | CC0 | https://freesound.org/s/136535/ | |
| B-10 | Car Trunk.wav (10초) | Tokyoshowdown | CC0 | https://freesound.org/s/264892/ | |
| C-02 | Mavis_cat-meow-soft_01 (1.2초) | TBMcQueen | CC0 | https://freesound.org/s/825631/ | ↓ |
| C-02 | Mavis_cat-meow-soft-whine_01 (1.2초) | TBMcQueen | CC0 | https://freesound.org/s/825630/ | |
| C-02 | sound cat soft meow (1.7초) | Imp_sounds | CC0 | https://freesound.org/s/840345/ | |
| C-22 | Auto Interior: Start, Shift & Accelerate (11.7초) | producerdan | CC0 | https://freesound.org/s/333320/ | ↓ |
| C-22 | car, engine, start, Chevrolet Lacetti 1.4 (27.9초) | AlexanderChe | CC0 | https://freesound.org/s/362942/ | |
| C-22 | car, engine, start and stop, Chevrolet Lacetti 1.4 (17.8초) | AlexanderChe | CC0 | https://freesound.org/s/362944/ | |
| C-23 | Pinzeta de Fideos Cocina 12 (2.4초, 국수 집게) | DJ_SoMaR | CC0 | https://freesound.org/s/531222/ | ↓ |
| C-23 | Pinzeta de Fideos Cocina 05 (2.5초) | DJ_SoMaR | CC0 | https://freesound.org/s/531219/ | |
| C-26 | laughs (6.0초) | wrc4all | CC0 | https://freesound.org/s/403058/ | ↓ |
| C-26 | Crowd laugh (3.3초, 관객 웃음) | deleted_user_2104797 | CC0 | https://freesound.org/s/324894/ | |
| C-26 | Crowd laughing and clapping inside a bar in Chile (9.0초) | felix.blume | CC0 | https://freesound.org/s/397034/ | |
| C-27 | Tent Fabric Blow in Light Wind (34.3초) | bmacphail | CC0 | https://freesound.org/s/569538/ | ↓ |
| C-27 | Tent Fabric Flapping in Wind Ambient (58.8초) | bmacphail | CC0 | https://freesound.org/s/569537/ | |
| C-27 | Tent Fabric Blow in Heavy Wind (66.1초) | bmacphail | CC0 | https://freesound.org/s/569539/ | |
| C-28 | dishes clearing (15.6초) | bevibeldesign | CC0 | https://freesound.org/s/316643/ | ↓ |
| C-28 | fork stabbing food eating clinking plate (5.3초) | buzzatsea | CC0 | https://freesound.org/s/463902/ | |
| C-28 | Dishes.wav (2.8초) | Nomadyag | CC0 | https://freesound.org/s/193060/ | |
| C-33 | Mosquito 1 Edit (14.9초) | IanFSA | CC0 | https://freesound.org/s/662970/ | ↓ |
| C-33 | Mosquito 2 Edit (42.9초) | IanFSA | CC0 | https://freesound.org/s/662969/ | |
| C-33 | Mosquito Buzzing (126초, 스테레오) | MarianaRA | CC0 | https://freesound.org/s/477794/ | |
| C-36 | opening beer can (1.9초) | MarviinR | CC0 | https://freesound.org/s/523322/ | ↓ |
| C-36 | BeerCanOpening (1.1초) | gleepglop | CC0 | https://freesound.org/s/61392/ | |
| C-36 | Beer can open and drink (6.1초) | DMDoom | CC0 | https://freesound.org/s/445239/ | |
| C-42 | Bag Zipper (7.3초) | OwlStorm | CC0 | https://freesound.org/s/212180/ | ↓ |
| C-42 | Zipper Regular Pull 02 (1.0초) | Rudmer_Rotteveel | CC0 | https://freesound.org/s/536233/ | |
| C-42 | Zipper Regular Pull 01 (0.6초) | Rudmer_Rotteveel | CC0 | https://freesound.org/s/536234/ | |
| C-44 | writing - pen 01 (17.8초) | Anthousai | CC0 | https://freesound.org/s/337086/ | ↓ |
| C-44 | writing_pen_2 (12.7초) | rui_aires | CC0 | https://freesound.org/s/365894/ | |
| C-44 | writing - pen - wide 01 (9.7초) | Anthousai | CC0 | https://freesound.org/s/337087/ | |
| D-02 | Smart Phone Vibration - Short - Wood Surface - MONO (9.9초) | metaxis | CC0 | https://freesound.org/s/708216/ | ↓ |
| D-02 | Smart Phone Vibration - Long - Wood Surface - MONO (10.4초) | metaxis | CC0 | https://freesound.org/s/708213/ | |
| D-02 | phone buzz disintro13 (3.9초) | PUMIQUXT | CC0 | https://freesound.org/s/849576/ | |

검색했지만 CC0 결과가 없던 것: "camping chair sit", "folding chair sit down creak", "metal pot placed on grill", "phone vibrate on table"(→ "phone vibration wood"로 찾음), "group laughter friends"(→ "laughing group people"로 찾음), "metal tongs click"(→ "kitchen tongs"로 찾음).

## 4. 드리미나 원본 영상에 든 소리 (12/14)

드리미나로 받은 60fps 원본(`Art/Video/A_1211/gen/*_dm25draft_v*.mp4`, 이름에 `_24` 없는 것) 5개에서 소리만 뽑았다 → `Art/Audio/candidates/dreamina/<같은 이름>.wav` (44.1kHz 스테레오 16bit, 원본 그대로). 숫자는 `ffmpeg ebur128 · astats · silencedetect`로 잰 값이고 `_measure.json`에 있다.
**내용(무슨 소리인지, 쓸 만한지)은 들어 보지 않아 모른다 — 사용자가 들어 봐야 함.**

| 파일 | 길이 | 음량 (LUFS) | RMS (dB) | 최대 (dBFS) | 0.5초 창 RMS 범위 (dB) | 무음 (-50dB 아래 0.5초 이상) | 재생 폴더에서 쓰는 컷 (원본 초) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| K1-1e+K2-1_dm25draft_v1.wav | 5.95초 | -31.8 | -34.9 | -9.2 | -40.6 ~ -30.8 | 없음 | K2-1 (2.5 ~ 5.5초) |
| K1-1k+K2-1k+K2k-1_dm25draft_v1.wav | 15.97초 | -32.7 | -36.0 | -8.1 | -42.8 ~ -30.1 | 없음 | K1-1k (0 ~ 10.5) · K2-1k (10.5 ~ 13.5) · K2k-1 (13.5 ~ 16.0) |
| K3-1k_dm25draft_v1.wav | 3.97초 | -29.3 | -31.6 | -10.8 | -35.6 ~ -29.1 | 없음 | 안 씀 (K3-1 계열은 12/14 흐름에서 빠짐) |
| K3-1k_dm25draft_v2.wav | 3.97초 | -34.5 | -36.5 | -20.2 | -38.5 ~ -35.0 | 없음 | 안 씀 (〃) |
| M1-3w+K0b-1_dm25draft_v1.wav | 19.97초 | -30.0 | -32.4 | -12.4 | -42.1 ~ -20.6 | 없음 | M1-3w (0 ~ 5.0) · K0b-1 (5.0 ~ 19.5) |

- 다섯 개 모두 소리가 들어 있다(무음 구간 없음). 음량은 -29 ~ -35 LUFS로 작은 편이다.
- M1-3w+K0b-1은 0.5초 창 RMS가 -42 ~ -21dB로 다른 것보다 크게 오르내린다 → 어느 순간에 무슨 소리가 크게 나는지 들어서 확인 필요.
- 영상과 소리의 시각은 같다(60fps 원본 → 24fps `_24` 판은 시간이 같음). 쓸 만하면 위 '원본 초' 구간을 잘라 그 컷에 맞추면 된다.
- 다른 세션이 드리미나로 새로 받으면 같은 방법으로 더 뽑을 수 있다.

## 5. 아직 없는 것 — 직접 녹음 또는 생성 제안

크레딧이 드는 생성(ElevenLabs · Higgsfield · Dreamina)은 하지 않았다. 아래는 제안만.

| 번호 | 소리 | 제안 |
| --- | --- | --- |
| A-11 · C-26 | 친구들 수다 · 웃음 (한국어 느낌) | 팀원 2~3명 직접 녹음이 가장 맞음. freesound 후보는 모두 외국어 · 관객 웃음 |
| B-08 | 캠핑 의자에 앉기 (천 + 금속 프레임) | 직접 녹음 |
| C-01 | 차가 천천히 서는 소리 (안에서) | A-01 · A-06 후보를 이어 붙여 감속처럼 만들거나 생성 "car slowly rolling to a stop, heard from inside, gentle brake" |
| C-29 | 블루투스 스피커 켜지는 소리 | 생성 "short generic bluetooth speaker power-on chime, two soft rising tones" (실제 제품 고유음 금지) |
| C-34 · C-35 · C-37 · C-38 · C-39 · C-43 | 풀숲 바스락, 손뼉, 무릎 두드림, 컵 만지작, 어깨 툭, 물티슈 | 직접 녹음 (`SOUND_REQUEST.md` 3장 방법) |
| C-41 | 코펠을 그릴 위에 놓는 금속 소리 | 직접 녹음 (냄비를 철망에) |
| 대사 V-01 ~ V-16 | 친구 · 민수 목소리 | `PIPELINE_NOW.md` 9장대로 (ElevenLabs 무료 견본 → 고름 / 직접 녹음). 팀 결정 대기 |

## 6. 고른 뒤 할 일

1. 사용자 · 팀원이 듣고 번호마다 하나를 고름 → 원본(WAV)으로 다시 받기
2. `SOUND_REQUEST.md` 2장 규칙(48kHz, 이름, 루프 이음매)으로 다듬어 팀원에게 전달
3. 쓰기로 한 것만 `Docs/CREDITS.md`에 한 줄씩 (CC0도 적는다. CC BY는 표기 필수)
