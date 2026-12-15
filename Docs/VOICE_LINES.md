# 대사 목소리 설계 (12/15 설계 → 12/15 생성 · 게임에 넣음)

## 00. 12/15 생성 결과 (이 장이 아래 모든 장보다 앞섬)

- **12/16 사용자 메모 반영 (이 줄이 아래보다 앞섬)** — 자세한 것 `Docs/VOICE_REVIEW_1215.md` 8장 (모든 줄 입말 점검 표 · 장면 확인 · 후처리).
  - 다시 뽑은 줄 19개(웹 Eleven v4, **stability 0.40**): V01 끝 '와' 올림 · V04 수다 말투 '~' · V05 '안 와?' 올림 · **V07 "다음 분 오세요"(K1-1 1.0 → 3.5초, 카트가 계산원 줄로 들어올 때)** · V09 기운 있게 · V11 "맥주? 우리 안 마실 거 아니야?" · V12 "늦었다 빨리 가자" · **V13 친구(남) → 친구(여)**(K4-1에서 이쪽을 보고 선 사람이 초록 옷 친구) · V16 "야 고기 타잖아!" · **V17 "그거 버리고 새로 굽자. 키친타월 좀 갖다 줘."**(앞 '야' 뺌 — V16과 겹침) · V18 · V20 빠르게 · V22 "이 맥주! 콜라보래."('이 맥주'에서 내림) · V23 "아 맞다 그 영화 봤어?" · V25 "근데 내일 아침 뭐 먹지?" · V27 "아 그리고 저번에 있잖아" · V28 "야 숨 좀 셔" · V31 "고기부터 굽자니까?" · V34 "고기는 니가 구워"(K3-3 9.8 → 10.2초). 예전 테이크 `Art/Audio/work/voice_raw/_old1216/`.
  - V19는 새 V17에서 '키친타월' 1.86~2.44초 무음, 1.68초부터.
  - **후처리 다시 짬** ("마이크 소리 같다"): 끝의 loudnorm(자동 음량) · aecho 짧은 메아리 · 120~200 Hz 고역 통과를 빼고 → 부드러운 EQ + 공간 울림 IR(`Tools/voice_ir/` 마트 · 캠핑장 · 차) + 고정 음량 + 봉우리 리미터. 마트 줄은 near_in · mid_in · far_in · counter, 캠핑 · 주차장은 near · mid · far. 예전 값 json `filters_before_1216`. A/B는 듣기 페이지 맨 위.
  - json에 새 칸: `tempo`(빠르기, 음높이 그대로 — V20 1.12 · V31 1.06), `squeeze`를 V01 · V04 · V05 · V11 · V22 · V34에도. V09 `post_af`(압축)는 뺌.
  - 플레이 확인(FlowFinal 점검 모드, soundLog): V01 O-3 3.20 · V05 K0c-1 6.82 · V07 K1-1 3.51(4.90에 덕킹 풀림) · V11 K2d-1 0.67 · V16 T-3 앞 멈춤(덕킹 0.02~1.89) · V17 T-3 0.31(3.75에 풀림, 한숨 4.91 전) · V30 E5-2b 0.01 · V31 1.92 모두 제때, 말하는 동안 바탕 덕킹. 기록 `Art/Review/check_1215/voice_play_log_1216.txt`

- **12/15 밤 다시 뽑기 (이 줄이 아래보다 앞섬)**: 사용자 메모("민수가 전체적으로 느끼해" · V03 · V07 · V08 · V09) → `Docs/VOICE_REVIEW_1215.md` 4장 글 그대로, 모두 stability 0.5, 웹 Eleven v4 2테이크씩.
  - **민수 목소리 = Taek - Conversational, Engaging, Friendly `rCm09Tf1yMYbOyCRLDyB`** (예전 Lij `u5V9D9qTP25lmjepYOSC`). 같은 줄(V01)을 Taek · Evan Song `2h4eTlLviIpVQSb95hLA`으로 2테이크씩 뽑아 잼: 억양 출렁임(사분위 폭) Taek 4.6~4.7반음 · Evan 5.2~6.1반음 → 더 평평한 Taek. 둘 다 무료 요금제 가능. 시험 파일 `Art/Audio/work/voice_raw/_voicetest1215/` (듣기 페이지 맨 위).
  - 다시 뽑은 줄: 민수 V01 · V05 · V08 · V09 · V10 · V11 · V12 · V34 · V14 · V30 · V31, 시식 V03 · V04, 계산원 V07(stability 1.0 → 0.5), 친구(여) V17("야 그거 버리고 새로 굽자! 키친타월 좀 갖다줘."). 예전 테이크는 `Art/Audio/work/voice_raw/_old1215/`.
  - 필터: 새 `outdoor_mid`(V12 · V34) · `counter`(V07, gain 0.55), V08 · V31 near → mid, V17은 파일 1.7초(컷 2.0초)부터 far → mid 0.3초 교차(json `filter_split`), V20 gain 0.9 → 0.72(-2 dB). V10은 앞 숨 0.45초 자름(json `trim_start`). V34 K3-3 10.1 → 9.8초. V09 · V11 · V14는 후처리 뒤 3~4 dB 작아 gain 올림.
  - V19: 새 V17 후처리 파일에서 '키친타월' 2.5~3.13초 무음, 2.3초부터.
  - 줄마다 고른 테이크와 까닭은 json `take` · `take_note`, 듣기 `Art/Audio/work/voice_raw/listen.html`.
  - 플레이 확인(FlowFinal 점검 모드, soundLog): V07 K1-1 1.00 · V08 K2-1 1.65 · V09 K2h-1 4.59 · V34 K3-3 9.80 · V17 T-3 0.32(4.44에 끝, 한숨 4.90 전) 모두 제때 남, 말하는 동안 바탕 -6 dB 덕킹 → 0.6초에 돌아옴. 기록 `Art/Review/check_1215/voice_play_log_1215b.txt`

- **목소리 다시 정함(사용자)**: 주인공 = **Jinho** `nrHAD53jYEGsNyVoQiv6` · 민수 = **Lij** `u5V9D9qTP25lmjepYOSC` (서로 바뀜) · 친구(여) Yeonmi `QibK7gjlNpN82Hv6VOSk` · 정육 Sammy `hp3u3xWyyDK3Zr5h8Ltt`. 유료 전용 목소리는 무료로 바꿈: 친구(남) Jaewon → **JW - Natural Korean Male** `lQodrB6PLYwso8Z9bccJ`, 시식 Bella → **Jini - Warm & Intelligent Korean Female** `0oqpliV6dVSr9XomngOW`, 계산원 Suri → **Yona - Natural, Warm & Clear** `Ke7lBQC9SLN4LTm3dcNO`. 아래 장의 목소리 이름은 모두 이것으로 바뀜.
- 사용자가 ElevenLabs **웹사이트(Eleven v4, 무료 = 비상업 + 출처 표기)**에서 줄마다 2테이크(V23만 1) → `Art/Audio/work/voice_raw/<id>_t1·t2.mp3` 63개.
- 고르기: whisper-small로 받아 적어 글과 대조(틀린 · 빠진 말 = 뺌), 다음 대사 · 컷 끝까지 남은 초, 태그를 읽었는지(없음), 클리핑(없음, 최대 -0.7 dBFS), 앞 무음, AudioSet 분류(웃음 · 한숨 · 신음). 고른 테이크 = json `take`, 까닭 = `take_note`, 약한 줄 = `weak`.
- **듣기 페이지 `Art/Audio/work/voice_raw/listen.html`**: 줄마다 글 · 누구 · 컷과 초 · 모든 테이크(★ = 고른 것 + 까닭) · 후처리 결과. 바꾸기 = `python Tools/make_voice_lines.py post --only <id> --take N` → `python Tools/voice_to_cues.py --write --reset` → `python Tools/build_sound_timeline.py` (+ `--bundle`) → `python Tools/build_voice_listen.py`. V17을 바꾸면 `derive --only V19_B_memory_blank`도 (derive.mute 초는 V17 t2 기준이라 다시 재야 함).
- 초 손질 (같은 사람 목소리가 겹쳐서): V17 T-3 0.3초 시작(4.1초 외침이 한숨 4.9초와 겹침) · V14 K4-1 3.9초(V13 끝난 뒤) · V30 E5-2b 0.16초 · V31 E5-2b 2.65초. **E3 엔딩(E3-1 · E3-2)은 다른 사람끼리 0.5~1초씩 겹침** — 3~3.5초 컷에 대사 4줄(약 6.5초)이라 테이크로는 못 풂, 사용자 결정 필요.
- 음량: 멀리서 외치는 줄이 바탕에 묻혀(-3~-4 dB) gain을 올림 (V02 0.45→0.7, V07 0.4→0.65, V13 0.7→0.85, V16 · V17 0.85→1.0, V19 0.7→0.9, 예전 값은 `gain_before_1215`). 그리고 `LowerScreenSound.cs`에 **대사 덕킹**: `Art/Audio/voice/` 파일이 나는 동안 바탕(amb)을 `voiceDuckDb`(-6 dB)만큼, 0.15초에 내리고 0.6초에 돌림. 결과: 대사 - 바탕 = 멀리 +5.8~+10, 가까이 +13~+16 dB.
- V19(기억 속 부탁): V17 t2 후처리 파일에서 '키친타월'(2.44~3.12초)만 지우고 2.3초부터 → 약 0.8초 빈자리 + '좀 갖다줘'.

- 기계용 목록: `Art/Audio/voice/voice_lines.json` (이 문서의 표와 같은 내용. 고칠 때는 json을 고치고 이 표를 맞춘다)
- 뽑기: `Tools/make_voice_lines.py` (기본 미리보기, `gen --only <id> --go`로 한 줄씩) · 후처리 `post` · 단어 지우기 `derive`
- Unity로: `Tools/voice_to_cues.py` → `Assets/_Project/Data/sound_cues.json` (4장)
- 예전 자료: `Art/Audio/voice/script_for_web.md`(12/10 웹 붙여 넣기 표), `Tools/voice_lines.py`(12/10 견본 도구), 견본 `Art/Audio/voice/_sample/`
- 12/15부터 아래 화면 글자(자막)는 꺼져 있다 → **말소리만으로 뜻이 전해져야 한다.** 주인공 생각은 위 화면 글자.

## 0. 12/15 사용자 결정 반영 (이 장이 1장 표보다 앞섬)

- 주인공은 **E3 엔딩(쉬지 않고 떠듦)에서만** 말함, 남 20대 → V21~V27 확정. 전화 대답 V06은 뺌(dropped).
- 차 안에서 폰 메모 보는 장면(O-3) V01 → "정한 거 다 담고, 세 시 반까지 계산대로 와!" (민수, 편하게)
- 캠핑장에 걸어 들어가는 장면(K4-1): 친구 B 한 명이 멀리서 "왜 이렇게 늦었어~!"(2.16초) → **민수가 앞서 걸으며 "미안미안~"(3.26초, mid)**. 얼굴을 마주 보는 장면이 없어 걸으며 주고받는 화면 밖 대화로 둠 (V14_minsu_sorry).
- **새 대사 V34 민수 "고기는, 네가 구워라~"(웃으며)**: 캠핑장 도착해 차에서 내리는 장면(K3-3). 프레임: 1.9초 운전석 창 밖에 민수 얼굴, 2.0~2.5초 웃음, 2.5~3.0초 손 흔들기, 3.2초 화면 밖 → **1.95초 시작, 1.3초 안에 끝나야 함**. 영상의 동작은 엄지 척이 아니라 **손 흔들기**예요. 그릴 앞에서 굽는 일을 넘겨받는 장면(K4-2)의 친구 B "늦었으니까 네가 구워"와 뜻이 겹쳐요 → K4-2 대사를 뺄지 정해야 함.
- 탄 고기 앞, 친구가 다가오는 장면(T-3): 0~3.5초는 멀리서 걸어오고 얼굴이 안 보임 → V17을 **멀리서 외치는 말**로(far, 2.1초 그대로, [shouting]). 가까워진 뒤 4.75초 입이 열리고 5.0~5.25초 눈 감고 입 벌림, 5.5초 닫힘 → **한숨 V17s 4.9초**(near).
- 라면 엔딩(E5) 두 줄은 민수 목소리 (V30_minsu_whatdoing · V31_minsu_stop).
- 직원 대사 4줄(V02 · V03 · V04 · V07)도 넣음(확정).
- AI로 어색하게 나온 줄은 팀원이 녹음 → 줄마다 `record_by_teammate`(지금은 모두 false, 아직 뽑지 못함).
- 목소리: ElevenLabs Voice Library의 한국어 원어민 — 민수 Jinho(`nrHAD53jYEGsNyVoQiv6`), 친구 B Jiae(`3TIJuP53f43TXi08ZJE1`), 주인공 Ryu(`MBl9MljwhAX4ujkgRKvb`), 정육 Sammy(`hp3u3xWyyDK3Zr5h8Ltt`), 시식 Sloli(`1AVl0nPZHzFoNVfV5np9`), 계산원 Dana(`f1T2w6fo9dkW2YcmuMtF`). 설명 글로만 고른 것이라 미리 듣기 전 상태.

- **12/15 두 번째 결정**: "고기는, 네가 구워라~"(V34)는 차 안 장면이 아니라 **차에서 내려 걸어가는 장면(K3-3)의 뒷부분 13.6초**로 옮김. 프레임(0.2초 간격): 13.1초 민수가 팻말 앞에서 돌아봄, 13.5초 엄지 척, 13.7~14.3초 입 벌림, 14.5~15.0초 웃음, 15.3초 돌아섬 → 13.6초 시작, 1.2초 안팎, near. 다음 컷(K4-1)의 "왜 이렇게 늦었어~!"(2.16초) · "미안미안~"(3.26초)과 겹치지 않음. 위의 '1.95초 · 손 흔들기' 내용은 이것으로 바뀜.
- 그릴 앞 장면(K4-2)의 "늦었으니까 네가 구워"(V15)는 뺌 — `Tools/build_flow.py` LINES에서 지우고 flow.json을 다시 만듦(바뀐 것은 lines.K4-2 하나).
- 웹 생성 표: `Art/Audio/voice/WEB_GEN.md`, 목소리 고르기 페이지: `Art/Audio/work/voice_previews/index.html`.

- **12/15 목소리 확정(사용자)**: 주인공 Lij `u5V9D9qTP25lmjepYOSC` · 민수 Jinho `nrHAD53jYEGsNyVoQiv6` · 친구(여) Yeonmi `QibK7gjlNpN82Hv6VOSk` · **새 친구(남) Jaewon `CcEnHvRQWqsfDDMt24RK`** · 정육 Sammy `hp3u3xWyyDK3Zr5h8Ltt` · 시식 Bella `9Ku8C93VEwiWE32xE45h` · 계산원 Suri `6yh8zsNIy3q3oI4ztsmm`. 위 표의 다른 목소리 이름은 이것으로 바뀜.
- 친구 대사 나누기 (프레임으로 본 친구: 초록 옷 여자 = 의자에 앉아 있거나 탄 고기 때 다가옴, 빨간 옷 남자 = 멀리 모닥불 옆, 파란 옷 = 민수):

| 줄 | 누구 | 까닭 |
|---|---|---|
| V13 캠핑장 들어설 때 "왜 이렇게 늦었어~!" (K4-1) | 친구(남) Jaewon | 멀리 모닥불 쪽 남자가 외침. 민수 "미안미안~"과 남자끼리 주고받음 |
| V16 "야, 고기 타!" · V17 멀리서 "버리고 다른 줄 굽자…" · V17s 한숨 (T-3) | 친구(여) Yeonmi | T-3에서 다가오는 사람이 초록 옷 여자 — 탄 고기 친구는 한 사람 |
| V18 "아까 부탁한 건?" (E1-1) · V19 기억 속 부탁 (E1-2) | 친구(여) | 키친타월을 부탁한 사람이 묻는 것. E1-1에 앉아 있는 여자가 보임 |
| V20 "왜 이렇게 두리번거려?" (E2-2) | 친구(여) | 화면에 앉아 있는 여자, 민수는 멀리 서 있음 |
| V24 · V26 · V28 E3 맞장구 · 대답 | 친구(여) | 옆자리에 앉아 듣는 여자가 화면에 보임 |
| V29 "왜 이렇게 바빠?" (E4-3) | 친구(여) | 무릎에 얹는 손의 소매가 초록 |
| V30 · V31 라면 엔딩 (E5) | 민수 | 12/15 사용자 결정 |
| V32 "접시 좀 갖다줘" · V33 "접시는?" (E6-1 · E6-2) | 친구(남) Jaewon | 여자는 멀리 앉아 쉬고 있어 부탁하는 쪽이 아님. 고기 쪽 남자 친구의 부탁으로 |
| 전화 "어디야? 왜 이렇게 안 와?" · 마트 계산대 대사 · 차 대사 | 민수 | 그대로 |
- 웹 생성 표는 `python Tools/make_voice_lines.py webgen`으로 다시 만듦 → `Art/Audio/voice/WEB_GEN.md` (묶음 1 주인공 · 민수 · 여자 친구 → 묶음 2 남자 친구 · 정육 · 시식 → 묶음 3 계산원, 무료 3칸에 맞춤).

### 막힘: 무료 요금제는 API로 원어민 목소리를 못 씀
- API 시험 1회 → `402 paid_plan_required: Free users cannot use library voices via the API`. 목소리 디자인(설명으로 새 목소리)도 `403 Creating a voice through the API is only available on a paid plan`. 그래서 **한 줄도 뽑지 않았고 크레딧도 안 씀**(쓴 글자 150/10,000은 예전 것).
- 방법 ① ElevenLabs **웹사이트**에서 뽑기 (무료 회원도 웹에서는 Library 목소리를 씀) → 아래 표를 붙여 넣고, 받은 파일을 `Art/Audio/work/voice_raw/<id>_t1.mp3`로 저장 → `python Tools/make_voice_lines.py post --only <id> --take 1` ② Starter 유료로 올리면 `make_voice_lines.py gen --only <id> --go`가 그대로 됨 (이 계정은 첫 달 할인 대상) ③ 영어 기본 목소리(12/10 견본) — 원어민 조건에 안 맞아 권하지 않음.

### 웹 붙여 넣기 표 (모델 Eleven v3, 확정 줄만, 1테이크 약 867글자)

| 저장 이름 | 목소리 | 붙여 넣을 글 | 필터 | 컷 · 초 |
|---|---|---|---|---|
| V01_car_plan.mp3 | 민수 (Jinho - Natural Korean Friend) | [casually] 정한 거 다 담고, 세 시 반까지 계산대로 와! | car | O-3 3.2초 |
| V02_butcher_call.mp3 | 정육 직원 (남 40대) (Sammy - Bright & Friendly Korean Male (40s)) | [cheerfully, calling out] 오늘 삼겹살 세일이에요~ 보고 가세요! | far | S0-2 1.6초 |
| V03_sampler_offer.mp3 | 시식 직원 (여 50대) (Sloli - Warm & Friendly Korean) | [warmly, calling out] 라면, 시식 한번 해 보세요~ | mid | M2-1 5.0초 · M2-1m 5.3초 · M2-1s 4.0초 |
| V04_sampler_sale.mp3 | 시식 직원 (여 50대) (Sloli - Warm & Friendly Korean) | [warmly] 맛있죠? 이거 오늘 원 플러스 원이에요. | near | M2-1c 2.8초 |
| V05_call_where.mp3 | 민수 (Jinho - Natural Korean Friend) | [impatient] 어디야? … 왜 이렇게 안 와? | phone | K0a-1 18.81초 · K0b-1 9.66초 · K0c-1 6.81초 … |
| V07_cashier_next.mp3 | 계산원 (여 30대) (Dana - Steady Korean Female) | 다음 분, 계산 도와드릴게요~ | far | K1-1 1.0초 · K1-1a 1.0초 · K1-1k 1.0초 … |
| V08_minsu_wheremeat.mp3 | 민수 (Jinho - Natural Korean Friend) | [surprised] 어? … 고기 어딨어? | near | K2-1 1.65초 · K2-1n 1.65초 · K2h-1m 0.68초 |
| V09_minsu_illget.mp3 | 민수 (Jinho - Natural Korean Friend) | [hurriedly] 기다려 봐, 내가 가져올게. | near | K2h-1 4.59초 · K2h-1m 4.59초 · K2h-1n 4.59초 |
| V10_minsu_ramen.mp3 | 민수 (Jinho - Natural Korean Friend) | [amused, disbelieving] 라면은 또 언제 담았어? | near | K2b-1 0.75초 |
| V11_minsu_beer.mp3 | 민수 (Jinho - Natural Korean Friend) | [amused, disbelieving] 맥주? 우리 이거 안 마시잖아. | near | K2d-1 0.75초 |
| V12_minsu_getin.mp3 | 민수 (Jinho - Natural Korean Friend) | [hurriedly] 얼른 타, 늦었어. | near | K3-1b 1.92초 |
| V34_minsu_yougrill.mp3 | 민수 (Jinho - Natural Korean Friend) | [laughing] 고기는, 네가 구워라~ | car | K3-3 1.95초 |
| V13_group_late_B.mp3 | 친구 B (여) (Jiae - Friendly Korean Creator) | [shouting, playful] 왜 이렇게 늦었어~! | far | K4-1 2.16초 |
| V14_minsu_sorry.mp3 | 민수 (Jinho - Natural Korean Friend) | [laughs, apologetic] 미안미안~ | mid | K4-1 3.26초 |
| V15_B_yougrill.mp3 | 친구 B (여) (Jiae - Friendly Korean Creator) | [teasing] 늦었으니까, 네가 구워. | mid | K4-2 2.25초 |
| V16_B_burning.mp3 | 친구 B (여) (Jiae - Friendly Korean Creator) | [shouting, alarmed] 야, 고기 타! | far | cue>T-1b 0.0초 · cue>T-1c 0.0초 · cue>T-3 0.0초 |
| V17_B_newbatch.mp3 | 친구 B (여) (Jiae - Friendly Korean Creator) | [shouting] 야, 버리고 다른 줄 굽자! … 키친타월 좀 갖다줘! | far | T-3 2.1초 |
| V17s_B_sigh.mp3 | 친구 B (여) (Jiae - Friendly Korean Creator) | [sighs deeply] 하아… | near | T-3 4.9초 |
| V18_B_askedthing.mp3 | 친구 B (여) (Jiae - Friendly Korean Creator) | [curious] 아까 부탁한 건? | near | E1-1 1.05초 · E1-1d 1.05초 |
| V20_B_lookaround.mp3 | 친구 B (여) (Jiae - Friendly Korean Creator) | [puzzled] 왜 이렇게 두리번거려? | near | E2-2 1.65초 · E2-2b 1.65초 |
| V21_hero_newramen.mp3 | 주인공 (남 20대, E3 엔딩에서만 말함) (Ryu - Lively Young Korean) | [excited, fast] 이 라면 신상이래! | near | E3-1 0.36초 |
| V22_hero_newbeer.mp3 | 주인공 (남 20대, E3 엔딩에서만 말함) (Ryu - Lively Young Korean) | [excited, fast] 이 맥주 콜라보래! | near | E3-1b 0.36초 |
| V23_hero_movie.mp3 | 주인공 (남 20대, E3 엔딩에서만 말함) (Ryu - Lively Young Korean) | [excited, fast] 아 맞다, 그 영화 봤어? | near | E3-1 1.74초 · E3-1b 1.74초 |
| V24_B_uhhuh.mp3 | 친구 B (여) (Jiae - Friendly Korean Creator) | [distracted] 응, 응… | near | E3-1 2.25초 · E3-1b 2.25초 |
| V25_hero_breakfast.mp3 | 주인공 (남 20대, E3 엔딩에서만 말함) (Ryu - Lively Young Korean) | [fast] 근데 내일 아침은 뭐 먹지? | near | E3-2 0.35초 · E3-2b 0.35초 |
| V26_B_wasntmovie.mp3 | 친구 B (여) (Jiae - Friendly Korean Creator) | [amused] 방금 영화 얘기 아니었어? | near | E3-2 1.05초 · E3-2b 1.05초 |
| V27_hero_lasttime.mp3 | 주인공 (남 20대, E3 엔딩에서만 말함) (Ryu - Lively Young Korean) | [fast] 아 그리고, 저번에 말이야… | near | E3-2 1.93초 · E3-2b 1.93초 |
| V28_B_breathe.mp3 | 친구 B (여) (Jiae - Friendly Korean Creator) | [laughs] 야, 숨 좀 쉬어. | near | E3-2 2.73초 · E3-2b 2.73초 |
| V29_B_busy.mp3 | 친구 B (여) (Jiae - Friendly Korean Creator) | [gently] 왜 이렇게 바빠? | near | E4-3 0.8초 |
| V30_minsu_whatdoing.mp3 | 민수 (Jinho - Natural Korean Friend) | [annoyed] 야, 고기 굽다 말고 뭐 해? | mid | E5-2 1.05초 · E5-2b 0.36초 |
| V31_minsu_stop.mp3 | 민수 (Jinho - Natural Korean Friend) | [firmly] 그만해, 고기부터 굽자니까. | near | E5-2c 0.6초 · E5-2b 1.8초 |
| V32_B_plate.mp3 | 친구 B (여) (Jiae - Friendly Korean Creator) | [casually] 접시 좀 갖다줘. | mid | E6-1 0.3초 · E6-1d 0.3초 |
| V33_B_plate2.mp3 | 친구 B (여) (Jiae - Friendly Korean Creator) | [impatient] 접시는? | mid | E6-2 1.35초 · E6-2d 1.35초 |
- V19(기억 속 부탁, 단어 빠짐)는 V17을 post한 뒤 `derive`로 만듦.

## 1. 대사 표 (12/15 처음 설계 — 바뀐 것은 0장) (재생 순서)

초 = 그 컷이 화면에 뜬 순간부터. "flow"는 `flow.json`의 자막 시점(at × 영상 길이)과 같은 초라서 영상이 바뀌면 `voice_to_cues.py`가 다시 계산한다.
상태: **확정** = 지금 flow.json에 있는 대사 / **제안** = 장면에 있어야 자연스러운데 지금 없는 것 / **질문** = 주인공이 소리 내 말하는지에 달림.
TTS 글의 `[ ]`는 Eleven v3 말투 태그(읽지 않음), `…`·쉼표는 끊어 읽기, 웃음 · 한숨도 태그로 따로 둔다.

| # | 컷 (내용 · id) | 초 | 누구 | 화면 | 거리 · 공간 | 말투 · 억양 | TTS 글 | 다른 테이크 | 우선 | 상태 |
|---|---|---|---|---|---|---|---|---|---|---|
| V01 | 차 안에서 폰 메모 보기 (O-3) | 3.2 flow | 민수 | 밖 (운전석) | 차 안, 가까움 (`car`) | 밝게, 운전하며 툭. "음료"에서 한 박자 쉬고 끝을 올림 | [cheerfully] 넌, 고기랑 쌈이랑 음료. 세 시 반까지 계산대에서 봐! | 넌 고기랑, 쌈, 음료 맡아. 세 시 반에 계산대 앞에서 보자! | 필수 | 확정 |
| V02 | 마트 들어서 정육 코너가 보임 (S0-2) | 1.6 | 정육 직원 | 안 (멀리 가운데) | 매장 멀리 (`far`) | 늘어지는 호객, 끝 "~요"를 끔 | [cheerfully, calling out] 오늘 삼겹살 세일이에요~ 보고 가세요! | 고기 좋아요~ 한번 보고 가세요~ | 있으면 좋음 | 제안 |
| V03 | 시식대로 다가감 (M2-1 · M2-1m · M2-1s) | 5.0 / 5.3* / 4.0* | 시식 직원 | 안 (시식대 뒤) | 중간 (`mid`) | 친절, 약간 높게, "라면," 뒤 쉼 | [warmly, calling out] 라면, 시식 한번 해 보세요~ | 따끈할 때 하나 드셔 보세요~ | 있으면 좋음 | 제안 |
| V04 | 시식 라면 맛봄 (M2-1c) | 2.8 | 시식 직원 | 안 (가까이) | 가까움 (`near`) | 웃으며 권함. 주인공 생각 "맛있네"(2.0초) 바로 뒤 | [warmly] 맛있죠? 이거 오늘 원 플러스 원이에요. | 오늘 하나 더 드려요~ | 있으면 좋음 | 제안 (라면을 사게 되는 이유) |
| V05 | 카트 끌다 전화 받음 (K0a-1 등 13컷) | K0a-1 18.81 · K0b-1 9.66 · K0c-1 6.81 · K0d-1 8.89 · K0e-1 8.45 · K0g-1 7.84 · K0i-1 7.40 · K0j-1 8.42 · K0k-1 4.51 · K0k-1k 2.88 · K0l-1 4.36 · K0m-2 1.73 · K1-1f 1.00 (모두 flow) | 민수 | 밖 (폰 너머) | 전화 (`phone`, 300~3300Hz) | 짜증 반 걱정 반, 빠르게. "어디야?" 뒤 짧게 쉼 | [impatient] 어디야? … 왜 이렇게 안 와? | 야, 어디야? 왜 이렇게 안 와. / [sighs] 어디야… 왜 안 와? | 필수 | 확정 |
| V06 | 같은 전화에 대답 (K0 13컷, V05 + 2.4초) | 예: K0a-1 21.21 | 주인공 | 밖 (내 목소리) | 가까움 | 허둥지둥, 숨 섞임 | [flustered] 어, 어! 지금 가, 지금! | 아 맞다… 금방 가! | 있으면 좋음 | 질문 |
| V07 | 계산대로 감 (K1-1 · K1-1a · K1-1k · K1-1m · K1-1n) | 1.0 | 계산원 | 안 (멀리) | 멀리 (`far`) | 사무적이지만 친절, 하루 종일 한 말투 | 다음 분, 계산 도와드릴게요~ | 봉투 필요하세요? | 있으면 좋음 | 제안 |
| V08 | 계산대 앞, 민수가 카트를 봄 (K2-1 · K2-1n · K2h-1m) | 1.65 · 1.65 · 0.68 flow | 민수 | 안 | 가까움 | 황당. "어?" 뒤 쉬고 낮게 | [surprised] 어? … 고기 어딨어? | 야, 고기는? | 필수 | 확정 |
| V09 | 민수가 고기 가지러 감 (K2h-1 · -1m · -1n) | 4.59 flow (프레임: 4.5~6초에 민수가 가장 가까움, 말하며 돌아섬) | 민수 | 안 | 가까움 | 체념 섞인 급함 | [hurriedly] 기다려 봐, 내가 가져올게. | [sighs] 됐어, 내가 갖고 올게. | 필수 | 확정 |
| V10 | 카트의 라면을 들킴 (K2b-1) | 0.75 flow | 민수 | 안 | 가까움 | 어이없어 웃음 | [amused, disbelieving] 라면은 또 언제 담았어? | [laughs] 아니, 라면은 언제 담았냐? | 필수 | 확정 |
| V11 | 카트의 맥주를 들킴 (K2d-1) | 0.75 flow | 민수 | 안 | 가까움 | 어이없음, "맥주?" 끝 올림 | [amused, disbelieving] 맥주? 우리 이거 안 마시잖아. | [laughs] 맥주는 왜? 우리 안 마시잖아. | 필수 | 확정 |
| V12 | 주차장에서 차에 탐 (K3-1b) | 1.92 flow | 민수 | 안/밖 | 가까움 | 재촉 | [hurriedly] 얼른 타, 늦었어. | 빨리 타, 늦었다. | 필수 | 확정 |
| V13 | 캠핑장에 걸어 들어감 (K4-1) | 2.16 flow | 친구 B | 안 (멀리 등) | 캠핑장 건너 (`far`) | 반갑게 타박, 크게 | [shouting, playful] 왜 이렇게 늦었어~! | 야, 늦었잖아~! | 필수 | 확정 (원래 "왜 이렇게 늦었어, 배고파"를 둘로 나눔) |
| V14 | 같은 장면 (K4-1) | 3.06 (V13 + 0.9, 겹침) | 친구 C | 안 (멀리) | 캠핑장 건너 (`far`) | 앓는 소리 섞어 장난 | [groaning, playful] 아 배고파 죽겠다~ | 배고파! | 있으면 좋음 | 제안 (사용자 직접 녹음이면 대체) |
| V15 | 그릴 앞, 굽는 일을 넘겨받음 (K4-2) | 2.25 flow | 친구 B | 안 (그릴 옆) | 중간 (`mid`) | 장난스럽게, "늦었으니까," 뒤 쉼 | [teasing] 늦었으니까, 네가 구워. | 늦은 사람이 굽는 거다~ | 필수 | 확정 |
| V16 | 생각 끝 화면에서 멈춘 사이, 탄 고기 직전 (cue>T-1b · T-1c · T-3) | 멈춤 시작 0.0 (1.7초 멈춤) | 친구 B | 밖 | 멀리서 외침 (`far`) | 다급 | [shouting, alarmed] 야, 고기 타! | 야야, 고기 탄다! | 필수 | 확정 (Unity 연결 필요, 4장) |
| V17 | 탄 고기 앞, 친구가 다가옴 (T-3) | **4.3** (flow는 2.1) | 친구 B | 안 (얼굴 가까이) | 가까움 | 한숨, 나무라지 않고 수습. 두 문장 사이 쉼 | [sighs] 버리고, 다른 줄 굽자. … 키친타월 좀 갖다줘. | 할 수 없지, 다른 거 굽자. 키친타월 좀 줘. | 필수 | 확정 · 시점 질문 |
| V18 | 빈 접시 앞 (E1-1 · E1-1d) | 1.05 flow | 친구 B | 안 | 가까움 | 가볍게 물음 | [curious] 아까 부탁한 건? | 아까 그거는? | 필수 | 확정 |
| V19 | 기억 속 부탁, 단어가 빠짐 (E1-2 · E1-2d) | 0.2 flow | 친구 B | 밖 (기억) | 기억 (`memory`: 먹먹 + 긴 울림) | V17을 잘라 "키친타월"만 무음 | (V17에서 derive) | — | 필수 | 확정 |
| V20 | 두리번거림 (E2-2 · E2-2b) | 1.65 flow | 친구 B | 안 | 가까움 | 웃음기 섞인 의아함 | [puzzled] 왜 이렇게 두리번거려? | 뭘 그렇게 두리번거려? | 필수 | 확정 |
| V21 | 고기 구우며 계속 떠듦 (E3-1) | 0.36 | 주인공 | 밖 | 가까움 | 신나서 빠르게 | [excited, fast] 이 라면 신상이래! | — | 질문 | 질문 |
| V22 | 같은 장면, 맥주판 (E3-1b) | 0.36 | 주인공 | 밖 | 가까움 | 신나서 빠르게 | [excited, fast] 이 맥주 콜라보래! | — | 질문 | 질문 |
| V23 | 같은 장면 (E3-1 · E3-1b) | 1.74 | 주인공 | 밖 | 가까움 | 앞 말 끝나기 전에 다음 얘기 | [excited, fast] 아 맞다, 그 영화 봤어? | — | 질문 | 질문 |
| V24 | 같은 장면 (E3-1 · E3-1b) | 2.25 flow | 친구 B | 안 (옆자리) | 가까움 | 건성, 고기 보면서 | [distracted] 응, 응… | 어, 어… | 필수 | 확정 |
| V25 | 계속 떠듦 (E3-2 · E3-2b) | 0.35 | 주인공 | 밖 | 가까움 | 앞 얘기와 상관없이 툭 | [fast] 근데 내일 아침은 뭐 먹지? | — | 질문 | 질문 |
| V26 | 같은 장면 (E3-2 · E3-2b) | 1.05 flow | 친구 B | 안 | 가까움 | 웃으며 어이없음 | [amused] 방금 영화 얘기 아니었어? | 영화 얘기하다가 갑자기? | 필수 | 확정 |
| V27 | 같은 장면 (E3-2 · E3-2b) | 1.93 (V26에 겹쳐 끼어듦) | 주인공 | 밖 | 가까움 | 친구 말 끝에 겹쳐서 | [fast] 아 그리고, 저번에 말이야… | — | 질문 | 질문 |
| V28 | 같은 장면 (E3-2 · E3-2b) | 2.73 flow | 친구 B | 안 | 가까움 | 웃음 터지며 | [laughs] 야, 숨 좀 쉬어. | 야야, 천천히 해. | 필수 | 확정 |
| V29 | 친구가 무릎에 손을 얹음 (E4-3) | 0.8 flow | 친구 B | 안 (바로 옆) | 가까움, 작게 | 낮고 다정하게 | [gently] 왜 이렇게 바빠? | 좀 쉬어, 왜 이렇게 바빠. | 필수 | 확정 |
| V30 | 고기 굽다 라면 뜯음 (E5-2) / 맥주판 (E5-2b) | 1.05 / 0.36 flow | 친구 B | 밖 | 중간 (`mid`) | 짜증 살짝, 웃음 없이 | [annoyed] 야, 고기 굽다 말고 뭐 해? | 야, 고기는 어쩌고? | 필수 | 확정 |
| V31 | 코펠을 그릴에 올림 (E5-2c) / 맥주판 (E5-2b) | 0.6 / 1.8 flow | 친구 B | 밖 | 가까움 | 단호, "그만해," 뒤 끊음 | [firmly] 그만해, 고기부터 굽자니까. | 그만하라니까, 고기부터 굽자. | 필수 | 확정 |
| V32 | 접시 부탁 (E6-1 · E6-1d) | 0.3 flow | 친구 B | 밖 | 중간 | 아무렇지 않게 | [casually] 접시 좀 갖다줘. | 접시 좀 줄래? | 필수 | 확정 |
| V33 | 다시 접시 (E6-2 · E6-2d) | 1.35 flow | 친구 B | 밖 | 중간 | 두 번째라 살짝 짜증 | [impatient] 접시는? | 야, 접시! | 필수 | 확정 |

\* M2-1m · M2-1s의 초는 M2-1 프레임 비율로 추정 — 타임라인에서 확인.

프레임으로 확인한 것 (`Art/Video/play`, 0.5초 간격 시트): O-3은 폰만 보이고 운전석은 안 보임(밖 목소리 맞음) · M2-1은 4.5초부터 시식대와 직원이 가까워짐 · K2-1은 계산원과 민수가 멀리 서 있음 · K2h-1은 민수가 1.5~6초에 다가왔다 돌아섬(4.59초 맞음) · K4-1 · K4-2는 친구들이 멀리 등을 보임(목소리는 멀리) · **T-3은 친구가 4.5초쯤 얼굴이 가까워지며 입을 엶 → 지금 2.1초는 아직 멀리 걸어오는 중이라 4.3초 제안** · E3-2는 옆자리 친구가 앉아 듣는 모습.

## 2. 사람별 목소리 (모든 컷에서 같은 목소리)

ElevenLabs Voice Library에서 **한국어 원어민**(Language: Korean, Accent: Standard/Seoul) 목소리를 고른다. 12/10 견본의 Liam · Will · Charlie · Jessica · Laura · Sarah는 영어 목소리라 한국어 억양이 어색할 수 있음 → 한국어 목소리로 다시 고르기를 권함.
모델 `eleven_v3`(말투 태그 [ ]가 먹힘). stability: 0.0 Creative / 0.5 Natural / 1.0 Robust 중 하나.

| 사람 | 대사 수 | 목소리 | 찾기 말 (Voice Library) | 설정 |
|---|---|---|---|---|
| 민수 | 7줄 (V01 · V05 · V08~V12) | 20대 초반 남자, 편한 반말, 약간 빠름. 운전 · 계산 담당이라 똑 부러지되 친구 사이 장난기 | `Korean male young casual`, `Korean conversational 20s` | v3, stability 0.5, similarity 0.75, style 0 |
| 친구 B (여) | 14줄 (캠핑 전부) | 20대 초반 여자, 밝고 털털함. 짜증도 웃음 섞인 짜증 | `Korean female young friendly natural`, `Korean girl casual` | v3, stability 0.5 (V16 외침 · V28 웃음은 0.0 Creative로 한 번 더) |
| 친구 C (남) | 1줄 (V14, 제안) | 민수와 구별되는 조금 낮고 느긋한 남자 | `Korean male deep relaxed` | v3, 0.5 |
| 주인공 | 0줄 또는 6줄 (질문) | 20대 초반, 말 빠르고 숨이 짧음. (성별 미정 — 1인칭 손 모델 기준이면 남) | `Korean young male soft`, `Korean fast talking` | v3, 0.0 Creative (들뜸) |
| 정육 직원 | 1줄 (제안) | 40대 남자, 굵고 늘어지는 호객 | `Korean middle-aged male warm` | v3, 0.5 |
| 시식 직원 | 2줄 (제안) | 40~50대 여자, 상냥한 판촉 말투 | `Korean middle-aged female friendly` | v3, 0.5 |
| 계산원 | 1줄 (제안) | 30대 여자, 정중하고 고른 말투 | `Korean female polite service` | v3, 1.0 Robust |

고른 목소리 ID는 `voice_lines.json`의 `speakers.<사람>.voice_id`에 적는다(비어 있으면 뽑지 않음).

## 3. 뽑기 · 후처리 (사용자 승인 뒤)

1. `python Tools/make_voice_lines.py` — 전체 목록 · 글자 수 · 크레딧 미리보기 (부르지 않음)
2. 한 줄 먼저: `python Tools/make_voice_lines.py gen --only V05_call_where --go` → `Art/Audio/work/voice_raw/V05_call_where_t1.mp3` (다시 하면 t2, t3…), 다른 문구는 `--alt 0`
3. 들어 보고 고른 테이크: `post --only V05_call_where --take 2` → 앞뒤 무음 자르기 → 거리 필터 → 음량 맞춤(loudnorm) → `Art/Audio/voice/V05_call_where.mp3`
4. V19(단어 빠진 기억): V17을 post한 뒤 json `derive.mute`에 "키친타월" 구간 초를 적고 `derive --only V19_B_memory_blank`

필터(`voice_lines.json` filters): near(-18 LUFS) · car(작은 차 안 울림) · mid(-21, 7kHz 아래) · far(-25, 4.5kHz 아래 + 울림) · phone(300~3300Hz, 압축, 8kHz 샘플) · memory(먹먹 + 긴 울림). 다섯 필터 모두 견본 파일로 ffmpeg 통과 확인함.

## 4. Unity에 들어가는 길

- 대사 = `sound_cues.json`의 **사건(sfx)** 그대로. `Tools/voice_to_cues.py --write`가 줄 × 컷마다 `{"id": "v_<줄>_<컷>", "file": "Art/Audio/voice/<줄>.mp3", "cut", "at", "vol"(=gain)}`을 넣는다. `LowerScreenSound.cs`는 이미 컷 시계로 sfx를 틀기 때문에 **C# 수정 없이** 컷 · 초에 맞게 나온다. 같은 컷의 자막 시점(flow)과 같은 초라서 통화 화면이 '통화 중'으로 바뀌는 때와도 맞다.
- 팀원 타임라인(`Tools/build_sound_timeline.py`)은 sound_cues.json을 읽어 그리므로 대사가 **사건 줄에 파란 칸으로 바로 보이고**, 끌어서 옮기면 내보낸 json에 남는다. 다시 `voice_to_cues.py`를 돌려도 팀원이 옮긴 초 · 음량은 그대로 둔다(`--reset`일 때만 덮어씀). `v_`로 시작하지 않는 팀원 소리는 건드리지 않는다.
- 기본은 파일이 있는 줄 · 확정(script) 줄만 넣는다. 제안까지: `--status script,proposal`.
- 순서: 뽑기 → post → `voice_to_cues.py --write` → `build_sound_timeline.py` (팀원 zip이면 `--bundle`)

C#에서 따로 해야 하는 것 (1번은 12/15 파일에 넣음 — Unity 컴파일 · console 확인은 아직):
1. **V16 "야, 고기 타!"** — 다음 컷(T-1b · T-1c · T-3)이 뜨기 *전* 멈춤에서 나야 해서 컷 시계로는 못 탐. `LowerScreenCutFx.cs` `BeginCutFx`의 `CutMarker?.Invoke(cutId, "cue");` 바로 뒤에 `SoundCue("cue>" + cutId);`를 넣고, `LowerScreenSound.cs`에
   ```csharp
   public void SoundCue(string key)
   {
       foreach (var s in sfxAll)
           if (s.cut == key && clipCache.TryGetValue(s.file, out var clip)) PlayVoice(clip, s, 0f);
   }
   ```
   (`cue_before` 키가 "앞컷>T-3" 꼴일 때도 같은 `cutId`라 그대로 맞음). 타임라인 페이지는 `cue>` 칸을 그리지 않으므로 이 3개는 json으로만 조절.
2. (있으면 좋음) 대사가 나는 동안 바탕음을 -4dB 정도 낮추기: `PlayVoice`에서 `s.id.StartsWith("v_")`면 `ambDuck` 값을 0.6으로 두고 끝나면 1로, `UpdateSound`의 바탕 목표 음량에 곱함.
3. (있으면 좋음) 타임라인 템플릿에서 `v_` 사건을 다른 색으로 (`.sx` 클래스에 `voice` 추가) — 팀원이 대사와 효과음을 구별하기 쉽게.

## 5. 크레딧 · 비용 (ElevenLabs, 1테이크 기준, 태그 글자 포함)

| 묶음 | 줄 | 글자 ≈ 크레딧 (v3 = 1글자 1크레딧) |
|---|---|---|
| 확정 (V19는 잘라 만듦) | 21 | 544 |
| 제안 (직원 · 친구 C) | 5 | 162 |
| 질문 (주인공) | 6 | 153 |
| 합 | 32 (+ 잘라 만드는 1) | 859 |

한 줄에 평균 3테이크를 뽑아도 약 2,600 크레딧 → 무료 요금제(월 10,000)로 충분. 무료 요금제는 비상업 + 출처 표기라 쓰게 되면 `Docs/CREDITS.md`에 elevenlabs.io 한 줄. 컷이 여러 개인 줄(예: 전화 13컷)도 파일 하나를 같이 쓰므로 추가 비용 없음.

## 6. 정할 것

1. 주인공이 소리 내 말하는가? 지금은 "주인공 목소리 없음"(`SOUND_REQUEST.md`). 다만 **E3 엔딩(쉬지 않고 떠듦)은 친구가 "방금 영화 얘기 아니었어?"로 주인공 말에 대답하는 구조**라, 자막이 꺼진 지금은 주인공 말(V21~V27)이 안 들리면 친구 대답이 허공에 뜸. 제안: E3에서만 소리 냄 (+ 전화 대답 V06은 선택).
2. 주인공 성별 · 목소리 (말하게 되면).
3. T-3 대사 시점: flow 2.1초 → 4.3초로 옮길지 (얼굴이 가까워질 때). 옮기면 flow.json `lines.T-3.at`도 0.61로.
4. K4-1 "왜 이렇게 늦었어, 배고파": 예전 계획대로 사용자 직접 녹음(여러 명)인가, V13+V14 둘로 나눠 뽑는가.
5. E5 두 줄(V30 · V31)을 민수 목소리로 나눌지 (12/10부터 미정).
6. 직원 · 계산원 제안 4줄(V02 · V03 · V04 · V07)을 넣을지. V04는 M2(라면만 사 옴) 결과의 이유가 돼서 권함.
7. 목소리를 Liam 등 12/10 견본(영어 목소리)으로 갈지, 한국어 원어민 목소리로 다시 고를지.
8. flow.json `lines`에 **E1-1d · E1-2d · E6-1d · E6-2d(음료 엔딩 판)가 빠져 있음** — 자막은 꺼져 있어 지금 티는 안 나지만, 통화처럼 자막 시점을 쓰는 연출이 생기면 필요. 목소리는 voice_lines.json에 이미 같은 비율로 넣어 둠.
