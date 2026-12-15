# 첫 소리 패스 (12/15)

전시 시험에서 소리가 하나도 없었던 것을 메우는 1차 판이에요. 만드는 스크립트는 `Tools/build_sound_pass.py` (다시 돌리면 wav와 `Assets/_Project/Data/sound_cues.json`을 새로 만들어요. `v_`로 시작하는 대사 사건은 그대로 둬요). 초는 **컷 시작 기준**이에요. 컷 길이가 바뀌면 스크립트의 at만 고친 뒤 다시 돌려요.
파일: `Assets/_Project/Audio/Ambience/amb15_*.wav`, `Assets/_Project/Audio/SFX/sfx15_*.wav` (48kHz 16bit). 소재는 모두 Freesound CC0예요.

## 바탕 (amb, 컷이 바뀌면 fade초 동안 크로스페이드)
| id | 장소 · 컷 | 파일 | 파일 음량 | vol | fade | 출처 (CC0) |
|---|---|---|---|---|---|---|
| amb_room | 일기 D-0, D-0r | amb15_room_night.wav | -34 LUFS | 0.8 | 1.0 | kyles #451181 |
| amb_car | 주차한 차 안 O-2, O-3 | amb15_car_idle.wav | -30 | 1.0 | 1.0 | Nox_Sound #522223 |
| amb_parking | 주차장 O-4, K3-1b, K3-1c | amb15_parking.wav | -30 | 1.0 | 2.0 | felix.blume #689715 |
| amb_mart | 마트 전체 (S*, M*, MA-*, K0*, K1*, K2*) | amb15_mart.wav | -28 | 1.0 | 1.5 | 예전 amb_mart_room_loop (A-02) |
| amb_cart | 카트 미는 걷기 컷 (S1-1, MA-1/3/8, M5-1, M6-1w, K0a/b/k/l/m, K1-1, K1-1f, K1-1k, K2-1*) | amb15_cart_roll.wav | -30 | 0.45 | 0.6 | elricadavis #764617 |
| amb_drive | 달리는 차 K3-2, K3-2s | amb15_car_drive.wav | -27 | 1.0 | 1.5 | gecop #521767 |
| amb_night | 캠핑장 밤 (K3-3, K4*, C*, CA-*, T-*, E*) | amb15_camp_night.wav | -29 | 1.0 | 2.0 | LukaCafuka #750874 |
| amb_fire | 화로 불 (K4-2, C*, CA-*, T-*, E*) | amb15_fire.wav | -31 (압축 · 리미터) | 0.7 | 1.5 | HECKFRICKER #729395 |
| amb_grill | 고기 지글 (C0-*, T-*, E5-*) | amb15_grill.wav | -31 | 0.6 | 1.0 | LukaCafuka #783813 |

## 사건 (sfx)
| 컷 | 초 | 소리 | 파일 | vol | 출처 (CC0) |
|---|---|---|---|---|---|
| O-4 차에서 내림 | 1.3 | 차 문 열림 | sfx15_car_door_open | 0.7 | NachtmahrTV #556689 |
| MA-5 폰 꺼냄 | 0.0 | 폰 진동 | sfx15_phone_vibrate | 0.45 | metaxis #708216 |
| K2-1 계산대로 | 0.8, 2.2 | 먼 바코드 삑 | sfx15_scan_beep | 0.25 | C-17 #144418 |
| K3-1b 트렁크 | 2.3 | 트렁크 닫힘 (sync 그림으로 맞춤) | sfx15_trunk_close | 0.7 | jackthemurray #433591 |
| K3-1c 차에 탐 | 4.6 / 6.2 | 차 문 닫힘 / 시동 → 출발 | sfx15_car_door_close / sfx15_engine_start | 0.7 / 0.5 | #556689 / producerdan #333320 |
| K3-3 캠핑장 도착 | 5.0 / 6.15 / 6.0 | 문 열림 / 문 닫힘 / 자갈 걸음 7초 | sfx15_car_door_open / _close / sfx15_gravel_steps_7s | 0.6 / 0.45 / 0.7 | #556689 / tec_studio #98491 |
| K4-1 걷기 | 0.0 | 자갈 걸음 5초 | sfx15_gravel_steps_5s | 0.6 | #98491 |
| C0-1 고기 올림 | 4.6 | 치익 | sfx15_meat_on_grill | 0.6 | nicoproson #642773 |
| E2-1, E2-1b 두리번 | 0.05 | 화면 밖 달그락 (고개를 돌리는 이유) | sfx15_offscreen_clatter | 0.5 | bevibeldesign #316643 |
| E4-0 다리 떨기 | 0.2 | 옷 스침 2.4초 | sfx15_leg_jiggle_rustle | 0.5 | WasabiWielder #334218 |
| E5-2b 캔을 내밂 | 2.1 | 캔 따는 칙 | sfx15_can_open | 0.6 | MarviinR #523322 |

- 위 화면 끼어들기 소리(와르르 · 카트 · 모기 · 휴지 · 불티)는 이미 `OriginalMediaArtFlow`의 `InterruptSfx`가 틀어서 여기 넣지 않았어요.
- 폰 벨소리 · 알림(O-3, K1-1f 등)은 폰 화면(`LowerScreenPhone`의 PhoneSounds)이 이미 틀어서 겹치지 않게 뺐어요.
- 눈 깜빡임 이음새 휙 소리는 넣지 않았어요 (바탕 크로스페이드만).

## 확인한 것
- FlowFinal 점검 모드 job 두 번(`soundLog`를 실행 중에만 켬): 위 사건이 모두 지정 초 ±0.06초에 울렸고, 바탕이 O-4 주차장 → S0-1 마트, K3-2 차 → K3-3 밤, C0-1 불 · 고기, D-0 방으로 바뀌는 로그 확인. 콘솔 에러 0.
- 싱크 그림: `Art/Audio/work/sound_pass_1215/sync_K3-1b_trunk.png`(처음 2.1초는 0.2초 빨라서 2.3초로 고침), `sync_O-4_door.png`(-14ms).
- 겹쳐 울릴 때 최대 피크(오프라인 합산): 캠핑 고기 -6.8 dBFS, 마트 카트 -7.0, 트렁크 -5.9, 시동 -9.7 → 클리핑 없음.
- earshot match: 자갈 걸음 "footsteps on gravel" z +5.2, 불 "campfire crackling" z +6.3.
