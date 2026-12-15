# 웹에서 대사 뽑기 (ElevenLabs 무료, 12/15)

`python Tools/make_voice_lines.py webgen`으로 다시 만듦 (기준 `Art/Audio/voice/voice_lines.json`). 필수(must) 줄만.

1. elevenlabs.io → Voices → Library에서 아래 voice id로 찾아 **Add to my voices**. 무료는 내 목소리 **3칸**이라 묶음 1(주인공 · 민수 · 여자 친구)을 다 뽑은 뒤 지우고 묶음 2(남자 친구 · 정육 · 시식), 묶음 3(계산원) 순서로 바꿔 넣기
2. Text to Speech → 모델 **Eleven v4** (12/15 실제로 쓴 모델), Stability는 표의 값. Speed · Style 칸은 기본값
3. 글을 [ ] 태그까지 그대로 붙여 넣고 2~3번 뽑아 제일 자연스러운 것을 `Art/Audio/work/voice_raw/<id>_t1.mp3`로 저장(다음은 _t2 …)
4. `python Tools/make_voice_lines.py post --only <id> --take 1` → `Art/Audio/voice/<id>.mp3`
5. 다 되면 `python Tools/voice_to_cues.py --write` → `python Tools/build_sound_timeline.py`
6. AI로 어색한 줄은 json의 `record_by_teammate`를 true로 → 팀원 녹음. V19(기억 속 부탁)는 V17을 post한 뒤 `derive`

무료 요금제는 비상업 + 출처 표기 → 쓰면 `Docs/CREDITS.md`에 elevenlabs.io 한 줄.

## 묶음 1: 주인공 (남 20대, E3 엔딩에서만 말함) · 민수 · 친구 (여)

목소리: 주인공 (남 20대, E3 엔딩에서만 말함) = Jinho - Natural Korean Friend `nrHAD53jYEGsNyVoQiv6` / 민수 = Lij - Conversational, Calm & Clear `u5V9D9qTP25lmjepYOSC` / 친구 (여) = Yeonmi - Young & Bright `QibK7gjlNpN82Hv6VOSk`

| 줄 id | 누구 | 붙여 넣을 글 | Stability | 저장 이름 | 컷 · 초 |
|---|---|---|---|---|---|
| V21_hero_newramen | 주인공 (남 20대, E3 엔딩에서만 말함) | [excited, fast] 이 라면 신상이래! | Natural (0.5) | `Art/Audio/work/voice_raw/V21_hero_newramen_t1.mp3` | E3-1 0.36초 |
| V22_hero_newbeer | 주인공 (남 20대, E3 엔딩에서만 말함) | [excited, fast] 이 맥주 콜라보래! | Natural (0.5) | `Art/Audio/work/voice_raw/V22_hero_newbeer_t1.mp3` | E3-1b 0.36초 |
| V23_hero_movie | 주인공 (남 20대, E3 엔딩에서만 말함) | [excited, fast] 아 맞다, 그 영화 봤어? | Natural (0.5) | `Art/Audio/work/voice_raw/V23_hero_movie_t1.mp3` | E3-1 1.74초, E3-1b 1.74초 |
| V25_hero_breakfast | 주인공 (남 20대, E3 엔딩에서만 말함) | [fast] 근데 내일 아침은 뭐 먹지? | Natural (0.5) | `Art/Audio/work/voice_raw/V25_hero_breakfast_t1.mp3` | E3-2 0.35초, E3-2b 0.35초 |
| V27_hero_lasttime | 주인공 (남 20대, E3 엔딩에서만 말함) | [fast] 아 그리고, 저번에 말이야… | Natural (0.5) | `Art/Audio/work/voice_raw/V27_hero_lasttime_t1.mp3` | E3-2 1.93초, E3-2b 1.93초 |
| V01_car_plan | 민수 | [casually] 정한 거 다 담고, 세 시 반까지 계산대로 와! | Natural (0.5) | `Art/Audio/work/voice_raw/V01_car_plan_t1.mp3` | O-3 3.2초 |
| V05_call_where | 민수 | [impatient] 어디야? … 왜 이렇게 안 와? | Natural (0.5) | `Art/Audio/work/voice_raw/V05_call_where_t1.mp3` | K0a-1 18.81초, K0b-1 9.66초 … |
| V08_minsu_wheremeat | 민수 | [surprised] 어? … 고기 어딨어? | Natural (0.5) | `Art/Audio/work/voice_raw/V08_minsu_wheremeat_t1.mp3` | K2-1 1.65초, K2-1n 1.65초 … |
| V09_minsu_illget | 민수 | [hurriedly] 기다려 봐, 내가 가져올게. | Natural (0.5) | `Art/Audio/work/voice_raw/V09_minsu_illget_t1.mp3` | K2h-1 4.59초, K2h-1m 4.59초 … |
| V10_minsu_ramen | 민수 | [amused, disbelieving] 라면은 또 언제 담았어? | Natural (0.5) | `Art/Audio/work/voice_raw/V10_minsu_ramen_t1.mp3` | K2b-1 0.75초 |
| V11_minsu_beer | 민수 | [amused, disbelieving] 맥주? 우리 이거 안 마시잖아. | Natural (0.5) | `Art/Audio/work/voice_raw/V11_minsu_beer_t1.mp3` | K2d-1 0.75초 |
| V12_minsu_getin | 민수 | [hurriedly] 얼른 타, 늦었어. | Natural (0.5) | `Art/Audio/work/voice_raw/V12_minsu_getin_t1.mp3` | K3-1b 1.92초 |
| V34_minsu_yougrill | 민수 | [laughing] 고기는, 네가 구워라~ | Natural (0.5) | `Art/Audio/work/voice_raw/V34_minsu_yougrill_t1.mp3` | K3-3 10.1초 |
| V14_minsu_sorry | 민수 | [laughs, apologetic] 미안미안~ | Natural (0.5) | `Art/Audio/work/voice_raw/V14_minsu_sorry_t1.mp3` | K4-1 3.26초 |
| V30_minsu_whatdoing | 민수 | [annoyed] 야, 고기 굽다 말고 뭐 해? | Natural (0.5) | `Art/Audio/work/voice_raw/V30_minsu_whatdoing_t1.mp3` | E5-2 1.05초, E5-2b 0.36초 |
| V31_minsu_stop | 민수 | [firmly] 그만해, 고기부터 굽자니까. | Natural (0.5) | `Art/Audio/work/voice_raw/V31_minsu_stop_t1.mp3` | E5-2c 0.6초, E5-2b 1.8초 |
| V16_B_burning | 친구 (여) | [shouting, alarmed] 야, 고기 타! | Natural (0.5) | `Art/Audio/work/voice_raw/V16_B_burning_t1.mp3` | cue>T-1b 0.0초, cue>T-1c 0.0초 … |
| V17_B_newbatch | 친구 (여) | [shouting] 야, 버리고 다른 줄 굽자! … 키친타월 좀 갖다줘! | Natural (0.5) | `Art/Audio/work/voice_raw/V17_B_newbatch_t1.mp3` | T-3 2.1초 |
| V17s_B_sigh | 친구 (여) | [sighs deeply] 하아… | Natural (0.5) | `Art/Audio/work/voice_raw/V17s_B_sigh_t1.mp3` | T-3 4.9초 |
| V18_B_askedthing | 친구 (여) | [curious] 아까 부탁한 건? | Natural (0.5) | `Art/Audio/work/voice_raw/V18_B_askedthing_t1.mp3` | E1-1 1.05초, E1-1d 1.05초 |
| V20_B_lookaround | 친구 (여) | [puzzled] 왜 이렇게 두리번거려? | Natural (0.5) | `Art/Audio/work/voice_raw/V20_B_lookaround_t1.mp3` | E2-2 1.65초, E2-2b 1.65초 |
| V24_B_uhhuh | 친구 (여) | [distracted] 응, 응… | Natural (0.5) | `Art/Audio/work/voice_raw/V24_B_uhhuh_t1.mp3` | E3-1 2.25초, E3-1b 2.25초 |
| V26_B_wasntmovie | 친구 (여) | [amused] 방금 영화 얘기 아니었어? | Natural (0.5) | `Art/Audio/work/voice_raw/V26_B_wasntmovie_t1.mp3` | E3-2 1.05초, E3-2b 1.05초 |
| V28_B_breathe | 친구 (여) | [laughs] 야, 숨 좀 쉬어. | Natural (0.5) | `Art/Audio/work/voice_raw/V28_B_breathe_t1.mp3` | E3-2 2.73초, E3-2b 2.73초 |
| V29_B_busy | 친구 (여) | [gently] 왜 이렇게 바빠? | Natural (0.5) | `Art/Audio/work/voice_raw/V29_B_busy_t1.mp3` | E4-3 0.8초 |

## 묶음 2: 친구 (남) · 정육 직원 (남 40대) · 시식 직원 (여 50대)

목소리: 친구 (남) = JW - Natural Korean Male `lQodrB6PLYwso8Z9bccJ` / 정육 직원 (남 40대) = Sammy - Bright & Friendly Korean Male `hp3u3xWyyDK3Zr5h8Ltt` / 시식 직원 (여 50대) = Jini - Warm & Intelligent Korean Female `0oqpliV6dVSr9XomngOW`

| 줄 id | 누구 | 붙여 넣을 글 | Stability | 저장 이름 | 컷 · 초 |
|---|---|---|---|---|---|
| V13_M_late | 친구 (남) | [shouting, playful] 왜 이렇게 늦었어~! | Natural (0.5) | `Art/Audio/work/voice_raw/V13_M_late_t1.mp3` | K4-1 2.16초 |
| V32_M_plate | 친구 (남) | [casually] 접시 좀 갖다줘. | Natural (0.5) | `Art/Audio/work/voice_raw/V32_M_plate_t1.mp3` | E6-1 0.3초, E6-1d 0.3초 |
| V33_M_plate2 | 친구 (남) | [impatient] 접시는? | Natural (0.5) | `Art/Audio/work/voice_raw/V33_M_plate2_t1.mp3` | E6-2 1.35초, E6-2d 1.35초 |
| V02_butcher_call | 정육 직원 (남 40대) | [cheerfully, calling out] 오늘 삼겹살 세일이에요~ 보고 가세요! | Natural (0.5) | `Art/Audio/work/voice_raw/V02_butcher_call_t1.mp3` | S0-2 1.6초 |
| V03_sampler_offer | 시식 직원 (여 50대) | [warmly, calling out] 라면, 시식 한번 해 보세요~ | Natural (0.5) | `Art/Audio/work/voice_raw/V03_sampler_offer_t1.mp3` | M2-1 5.0초, M2-1m 5.3초 … |
| V04_sampler_sale | 시식 직원 (여 50대) | [warmly] 맛있죠? 이거 오늘 원 플러스 원이에요. | Natural (0.5) | `Art/Audio/work/voice_raw/V04_sampler_sale_t1.mp3` | M2-1c 2.8초 |

## 묶음 3: 계산원 (여 30대)

목소리: 계산원 (여 30대) = Yona - Natural, Warm & Clear `Ke7lBQC9SLN4LTm3dcNO`

| 줄 id | 누구 | 붙여 넣을 글 | Stability | 저장 이름 | 컷 · 초 |
|---|---|---|---|---|---|
| V07_cashier_next | 계산원 (여 30대) | 다음 분, 계산 도와드릴게요~ | Robust (1) | `Art/Audio/work/voice_raw/V07_cashier_next_t1.mp3` | K1-1 1.0초, K1-1a 1.0초 … |

합 약 844글자 (1번씩).
