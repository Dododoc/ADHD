# 마트 기둥 렌더 점검 (12/11, 67컷)

점검 시트: `Art/Video/previz/review/mart_1211pillar/sheet_<컷>.png`
원칙 (`PRODUCTION_RUN_mart.md`): 지금 렌더로 먼저 뽑는다. 아래 "고칠 것"은 **생성이 실패한 단위만** Blender에서 고쳐 팀원 PC에서 모아서 다시 렌더한다. 문장으로 막을 수 있는 것은 "문장" 칸에 적어 생성할 때 넣는다.

## 이미 고침
- 친구 기둥이 빠짐 (K2h-1 · K3-1 · K2b/d/e-1): 기둥이 가방의 숨김 키를 따라가던 버그 → `blender_pillars.py`가 몸 기준으로. 다시 렌더 묶음 `Art/Handoff/mart_render_1211_fix1.zip` (7컷)

## 높음 (생성 전에 문장으로 막고, 실패하면 렌더 고침)
| 컷 | 문제 | 문장 | 렌더에서 고칠 것 |
|---|---|---|---|
| K1-1 (5버전 대표) | 3~4 카트가 친구 기둥을 스침, 6~7 컨베이어에 겹침, 0→1 화각 튐 | "the cart passes beside the friend without touching" | 카트 경로를 친구에게서 0.3m 띄움, 0→1 튐 확인 |
| K0k-2 · K0l-2 | 카트를 돌리는 동안 카트 속 물건이 따로 놂(3~4 비었다가 5에 다시) | "cart contents stay inside the basket" | cart_glue 때 내용물도 카트에 붙임 (K0k-3 · K0m-2 · K0e-1도 확인) |
| M2-2m · M2-2s | 0: 빈 시식 컵이 회색 공 | "an empty paper sample cup in the right hand" | 컵 모델을 M2-2처럼 바꿈 |
| M5-3 | 6: 고양이 인형이 옆으로 누워 공중, 손가락 끝만 | "the right hand holds the cat plush upright" | 인형을 손에 붙임 |

## 중간
| 컷 | 문제 | 문장 |
|---|---|---|
| K0c-1 · K0f-1 · K0h-1 | 2: 카트 앞이 진열대 아래 칸에 겹침. K0h-1은 폰이 1에서 사라졌다 6에 다시 | "the cart turns clear of the shelf" |
| K0j-1 | 0 카트가 장난감 진열대에 파고듦, 1 기둥 면이 화면 55% | — (실패하면 렌더) |
| K0k-1k | 3→4 0.5초에 자리 · 각도 튐 | 단위가 4초라 그대로 뽑고 튀면 렌더 고침 |
| K0m-2 | 1~2 손님 · 진열대 옆면이 렌즈 앞 | — |
| K2f-1 | 기둥에 팔이 없어 고기 팩이 떠서 움직임, 놓은 자리와 떨어진 자리가 다름, 친구가 화면 오른쪽 40% | "the friend's right hand holds the meat pack and puts it into the cart" (친구 시트 필수) |
| K2h-1 | 5 진열대 끝판이 렌즈 앞 | — |
| M2-1b · M2-1c | 끝 시선이 너무 높아 차양 밑면 · 천장이 반, 1c 0~4 그대로 멈춤 후 4→5 확 내려감 | "the head tilts up only slightly while drinking" |
| M2-1 · M2-1m · M2-1s | 시식대를 먼저 보지 않음, 시식대 뒤 빈 회색 판 | "the sample stand behind is a clean wall with ramen posters" |
| M2-4s | 5~6 화면 아래 어두운 덩어리 | "no dark shapes at the bottom" |
| M4-2p · MA-8 | 캠핑 매대 도착이 안 보임, 손잡이가 병에 닿음 | MA-8: "turn left to the camping booth" (12/11 Flash 실패 컷) |
| M6-1w | 0 카트가 냉장고 유리 속, 1 빈 벽 | — |
| M6-2 | 카트가 냉장고 칸 속, 메모(안내판 앞에 카트)와 다름 | — |

## 낮음 (영상 모델이 덮음, 고치지 않음)
카트 앞이 팔레트 · 장난감 섬 · 냉장고에 붙어 겹침(M2-2s · M2-3s · M3-2p · M4-2t · M5-1 · M5-2 · K0e-1 · K0i-1 · K0k-3), 손 없이 라면이 뜸(M2-2 계열 · M2-3s → 문장 "the right hand holds the ramen pack"), 트레이 겹침(M1-1 · M1-2 · M1-3b), S0-2 오른쪽 보기 없음, MA-6r이 장난감 섬 쪽을 안 봄, MA-8w 2에서 카트가 잠깐 튐

## 12/10 목록에서 고쳐진 것
K2f 팔 세 개 · 상추 사라짐, M2-1c 컵 없음, M2-1b 컵 사라짐(대부분), M2-2 회색 공, M2-2 계열 초록 손님 겹침, M5-2 손님 다리, M6-1 동선, M6-2 뒷줄 캔, M2-4s 찢어진 손, K0e · K0g 갈색 판, K1-1 천장 35~45% → 15%, K1-1n 사탕 진열대
