# 영상 → 효과음 AI 조사 · 추천 (12/14)

사용자 결정(12/14): **바탕음과 화면에 안 보이는 소리**(시동, 풀벌레, 마트 소리 …)는 라이브러리 · 텍스트 생성으로 두고, **화면에 보이는 사건 소리**(카트, 발걸음, 고기 팩, 컵, 고기 굽기, 캔 …)는 영상을 넣으면 맞춰 소리를 만들어 주는 AI로 뽑는다.

이 문서는 그 AI를 고르기 위한 조사 · 시험 · 계획이다. 조사는 12/14 각 페이지 · README를 직접 읽고 적었다(출처는 맨 아래).

## 0. 결론 먼저

- **주 경로: MMAudio(large_44k_v2)를 팀원 NVIDIA PC에서 돌린다.** 꾸러미 `Art/Handoff/foley_1214/`(실행.bat + run_foley.py + cuts.json + 안내문.md + 영상 97개) · 압축본 `Art/Handoff/foley_1214.zip`(222 MB), 아직 안 보냄. 팀원 PC에서 실제로 돌려 본 적은 없어서 처음 1컷을 시험하고 실패하면 멈춘다. 97컷 × 4가지 = wav 388개. 돈 0원, 우리 영상을 밖으로 안 보냄. 처음 설치 · 모델 받기 30~60분 + 생성 30~60분(추정).
- **대안 1 (빠르고 싸지만 업로드): 같은 MMAudio를 fal.ai에서** — 영상 1초당 $0.001 → 97컷 × 4가지 ≈ **$2.9**. 팀원 PC가 안 될 때.
- **마지막 수단 (이 PC만으로): Woosh-DVFlow(Sony AI)를 이 PC CPU에서** — 설치해 우리 컷 2개로 시험함(4장). 돌아가긴 하지만 카트가 사무실 · 엔진 소리로, 고기 굽기가 총소리처럼 나와 **품질이 모자람**. 97컷 × 4가지에 6~7시간.
- **상업 라이선스가 꼭 필요하면: Mirelo SFX 2.0 (fal)** — 2가지 ≈ $22. 업로드 필요.
- 주의: MMAudio도 우리 컷(3D 툰 렌더)으로는 아직 못 들어 봤다. 팀원 PC 꾸러미가 첫 1컷(K2-1)을 시험하고 멈출 수 있게 해 두었다.
- **라이선스 확인 필요:** MMAudio · Woosh 가중치는 **CC BY-NC 4.0**(비상업). 졸업 전시는 비상업이라 조건 안이지만, `Docs/SOUND_REQUEST.md` 2장은 "CC BY-NC는 쓰지 않는다"고 정해 두었다(소리 파일 기준). 생성 결과물에 NC가 걸리는지는 해석이 갈린다 → **사용자 결정 필요**. 상업 라이선스가 필요하면 Mirelo SFX 2.0(fal, ≈$22~43)이나 드리미나 Seed Audio 1.5(가진 크레딧)로 간다.
- **HunyuanVideo-Foley는 못 쓴다:** 라이선스가 **대한민국 · EU · 영국을 사용 지역에서 뺀다**.

## 1. 비교표 (12/14 기준)

우리 분량 = 영상→소리로 뽑을 97컷, 합계 **723초** (평균 7.4초, 2.5~23.5초). 4가지씩이면 2,892초어치.

| 이름 | 짧은 사건 소리 품질 | 싱크 | 한 번 길이 | 글 지시 | 라이선스 · 전시 | 우리 분량 비용 | 어디서 돌림 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **MMAudio** large_44k_v2 (CVPR 2025) | 좋음. 2025~26 논문들이 기준으로 비교하는 모델. 공개 견본(타자 치는 영상)에서 또렷한 키 소리, 음악 · 웅웅거림 없음 (4장) | 영상 25fps Synchformer로 맞춤. 학습은 8초 | 8초 학습, 더 길면 품질이 떨어질 수 있음 → 8초씩 나눠 잇기. fal은 30초까지 | 있음 + **빼는 말(negative)** 있음 | 코드 MIT, **가중치 CC BY-NC 4.0** | 팀원 PC: 0원 / fal: $0.001/초 → **≈$2.9** / Replicate ≈$0.007/회 → ≈$2.7 | GPU 6 GB(두 팀원 PC 모두 됨). CPU도 되지만 받기 약 7 GB(CLIP 3.9 GB)라 이번엔 안 받음. HF 무료 데모(하루 몇 번) |
| **Woosh-DVFlow-8s** (Sony AI, 2026-04) | **우리 컷에서 약함**: 카트가 사무실 · 엔진 소리로, 고기 굽기가 총소리 · 셔터로 나옴, 지글거림 없음 (4장) | 닿는 순간 +172 ms 한 번은 근접, 나머지는 ±0.4~0.7초 | **8초 고정 학습** | 있음(선택) | 코드 Apache/MIT, **가중치 CC BY-NC 4.0** | 0원 | **이 PC CPU에서 돌아감**: 8초 컷 2가지 약 4분 → 97컷 × 4가지 6~7시간. 받기 약 4.6 GB |
| HunyuanVideo-Foley (Tencent, 2025-08) | 좋다고 알려짐(48 kHz) | — | — | 있음 | **대한민국 · EU · 영국 제외** → 전시에 못 씀 | — | XXL 20 GB(오프로드 12 GB), XL 16 GB(8 GB) |
| ThinkSound / PrismAudio (Alibaba) | — | — | — | 있음(생각 사슬) | **상업 금지 · 연구용**, VAE는 Stability 커뮤니티 라이선스 | — | VRAM 공식 값 없음(PrismAudio 안내는 40 GB A100) → 제외 |
| **Seed Audio 1.5** (ByteDance, 2026-11-30) — 드리미나 | 영상에서 대사 · 효과음 · 음악을 같이 만듦. 리뷰: "움직임을 꽤 잘 따라감", **시각을 적은 프롬프트**("0:00-0:02 발걸음, 0:03 유리 깨짐")가 더 잘 맞음 | 숫자 없음 | 영상 **4초~6분**, 3초 컷은 혼자 못 넣음 → 컷을 이어 붙여 넣고 잘라야 함 | 있음(최대 1만 자) | 드리미나 유료 이용 약관 (상업 가능 플랜) | **업로드 전에는 견적이 안 나옴**. 참고: 다른 API(Segmind) $0.0159/초 → 723초 ≈ $11.5 | 클라우드만. 우리 CLI: `node create audio --model seed_audio_v1_5 --scenario omni-dubbing --ref <영상>` |
| **Mirelo SFX 2.0** (fal) | 효과음 전용 회사 모델, 평 좋음 | 숫자 없음 | 10초 창으로 600초까지 | 있음 + 빼는 말 | fal에서 **상업 라이선스** | $0.015/초 × 가짓수 (12/13까지 할인 끝남) → 2가지 ≈**$22**, 4가지 ≈ $43 | 클라우드만 (영상 8 MB 이하) |
| Kling 영상→소리 (fal) | 효과음 + 배경음악 프롬프트가 따로 → 음악이 섞일 수 있음 | — | **3~20초** (2.5초 컷 · 20초 넘는 컷은 손질) | 있음 | fal · Kling 약관 | $0.035/개 → 4가지 ≈ $13.6 | 클라우드만 |
| ElevenLabs | MCP의 `video_to_music`은 **음악만**. 10월에 나온 Instant Soundtracks(ElevenCreative)가 영상 맞춤 효과음 + `separate_tracks`를 주지만 값이 안 나와 있고 우리 MCP에는 없음. `text_to_sound_effects`는 영상을 안 봄 | — | 10분 / 요청 | 있음 | 유료 플랜 약관 | 불명 | 클라우드만 |
| Higgsfield | 12/14 `models_explore`로 확인: **영상→소리 모델 없음**. `mirelo_text_to_audio`는 글→소리(그것도 "게임 전용"), Seed Audio 1.5는 번역 · 말소리 위주, 나머지는 소리를 같이 만드는 '영상 생성' 모델(영상이 다시 그려짐). GPU 빌리기 목록에도 소리 모델 없음 | — | — | — | — | — | — |
| Adobe Firefly 효과음 | 글 + **내 목소리로 타이밍을 흉내** 내는 방식, 영상을 보고 자동으로 맞추지 않음 | 손으로 | — | 있음 | Firefly 유료 | 10크레딧/회 | 웹 |

## 2. 어떤 컷을 AI로, 어떤 것을 라이브러리로

`Art/Handoff/foley_1214/컷목록.txt` · `cuts.json`에 컷마다 적었다. 기준은 `Docs/SOUND_LIST.md`:

**영상 → 소리로 뽑는 것 (97컷, 723초)** — 화면에서 손 · 몸 · 물건이 움직여 나는 소리
- 마트: 카트 밀며 걷기(B-01 · B-03), 폰을 주머니에서 꺼내기 · 넣기(B-04 · B-05), 고기 팩 집기 · 카트에 넣기(C-04 · C-05), 시식 컵(C-07), 라면 묶음(C-08), 블록 상자 · 인형(C-09 · C-10), 냉장고 문 · 캔(C-11 · C-12), 전화 컷 K0 계열의 폰 꺼내기 + 카트 돌리기, 계산대 카트, 친구가 뛰어감 · 고기를 넣음(C-20 · C-21)
- 마트 → 캠핑장: 주차장 걷기 · 트렁크(B-10 · B-11), 차 타기 · 내리기(B-09), 흙길 발걸음(B-07), 캠핑 의자(B-08)
- 캠핑 · 엔딩: 집게 · 고기 올림(C-23 · C-24), 장작 불 근접(C-25), 텐트(C-27), 일어나 걷기, 고기가 탐(A-10 · C-30 — 화면에 보이므로), 다가오는 발소리(C-31), 의자 · 접시(C-32), 무릎 두드림 · 손(C-37 · C-39), 라면 봉지(C-40), 캔 따기(C-36), 코펠 · 물 끓기(C-41), 지퍼(C-42), 물티슈(C-43)

**라이브러리 · 텍스트 생성 · 녹음으로 두는 것**
- 바탕음 A-01 ~ A-13 전부 (차 안, 마트 매장 · 음악 · 계산대, 쇼케이스 웅, 주차장, 달리는 차, 풀벌레, 화로대 불 루프, 그릴 지글 루프, 친구 수다, 옆 가족, 일기 방)
- 화면에 안 보이거나 기계 · 화면 소리: 차가 서는 소리 C-01, 시동 C-22, 고양이 C-02, 진동 · 알림 · 벨 · 받는 소리 D-01 ~ D-08, 화면 터치 D-06, '시간이 훌쩍' C-14, 블루투스 스피커 C-29, 모기 C-33, 웃음 C-26, 펜 C-44, 계산대 '삑' C-17
- 대사 V-01 ~ V-16
- 둘러보기만 하는 컷 56개 (허브 정지, 고개 돌리기, 폰 화면 · 정지 그림, 시간 점프, 달리는 차 안) — 바탕음만

AI 결과가 나빠도 SOUND_LIST의 기존 후보(freesound)가 대부분 있으므로, 컷마다 "AI 4가지 + 기존 후보" 중에서 고른다.

## 3. 일괄 처리 순서 (주 경로)

1. **영상 확정 뒤에 돌린다.** 영상이 바뀐 컷만 다시 돌리면 되지만(끝난 wav는 건너뜀), 바뀐 컷은 `input\`의 mp4를 바꾸고 `output\<컷>` 폴더를 지운다.
2. 팀원 PC에서 `실행.bat` 더블클릭 → 설치(처음 한 번) → 시험 1컷(K2-1) → 전부. 업스케일과 같은 PC면 업스케일이 끝난 뒤에.
3. 결과 `output\<컷>\<컷>_s1~s4.wav`를 받아 이 PC `Art/Audio/candidates/foley_mmaudio/<컷>/`에 둔다 (원본, 덮어쓰지 않음).
4. 이 PC에서 컷마다: ① 영상에 얹은 미리보기 mp4(yuv420p) 4개 + 기존 후보 ② `sound-listen` 도구로 캡션 · 태그 · 사건 시각(`Tools/audio_listen.py sync`)을 표로 → 사용자가 듣고 고름.
5. 고른 것은 SOUND_REQUEST 2장 규칙(48 kHz, 피크 -3 dB 아래, 앞뒤 5~10 ms 페이드, 이름 `fol_<컷>_<내용>.wav`)으로 다듬어 `Art/Audio/edit/` → 팀원에게(사운드 · Unity는 팀원 담당).
6. `Docs/CREDITS.md`에 한 줄: "MMAudio (Rex Cheng 외, 코드 MIT · 가중치 CC BY-NC 4.0) — 영상 맞춤 효과음 생성".

**검토 페이지:** `Art/Audio/review/_build_sound_review.py`에 `foley(컷)` 재료 함수를 하나 더해(`dm()`처럼 `off=0`, `src='MMAudio'`) 컷 줄마다 s1~s4를 후보로 넣으면 지금 페이지에서 영상과 같이 들을 수 있다. 그 파일은 다른 세션이 만들고 있어서 이번에는 고치지 않았다.

**비용 · 시간 (추정)**
| | 주 경로 (팀원 GPU, MMAudio) | 대안 1 (fal MMAudio) | 마지막 수단 (이 PC Woosh) |
| --- | --- | --- | --- |
| 돈 · 크레딧 | 0 | ≈ $2.9 (4가지) | 0 |
| 사람 손 | 팀원이 더블클릭, 폴더 보내기 | fal 가입 · 카드, 업로드 승인 | 없음 |
| 시간 | 설치 30~60분 + 생성 30~60분 (추정, 시험 1컷 뒤 실제 속도로 다시 계산해 보여 줌) | 1시간 안 | 6~7시간 (이 PC CPU, 렌더와 같이 돌리면 더 느림) |
| 밖으로 나가는 것 | 없음 | 97개 영상 204 MB | 없음 |

## 4. 시험한 것 (12/14 새벽, 크레딧 · 업로드 없음)

듣기는 `sound-listen` 도구(earshot describe · match, 캡션, `audio_listen.py sync`)와 스펙트럼 흐름(onset) 계산으로 했다. 결과 · 미리보기는 `Art/Audio/work/foley_test_1214/`.

### 4-1. MMAudio — 공개 견본만 (HF 무료 데모)
- 우리 영상은 올리지 않았다. MMAudio 저장소에 있는 공개 견본 `hunyuan_typing.mp4`(5.4초, 타자 치는 사람)를 HF Space `hkchengrex/MMAudio`(무료 ZeroGPU)에 넣고 "typing on a keyboard", 빼는 말 "music, speech"로 뽑음. 19초 걸림. 두 번째 시드는 무료 할당량이 끝나 실패(익명은 하루 몇 번).
- 들은 것: earshot "slow typing with separate key presses (z +4.3)", AudioSet Computer keyboard 0.92 · Typing 0.87, 캡션 "typing on a computer keyboard". 음악 · 말소리 없음, 잡음 바닥 -64 dBFS로 깨끗함. 파형은 또렷한 키 소리가 띄엄띄엄.
- 싱크: 견본 원래 소리(그것도 생성음)와 비교하면 키 소리 38개 중 19개가 60 ms 안에 겹침. 타자는 1초에 9번 넘게 쳐서 하나하나 맞는지는 이 견본으로 판단하기 어렵다.
- 우리 컷(K2-1, C0-1)으로 CPU에서 돌리려면 받을 것이 약 7 GB(그중 CLIP 3.9 GB)라 5 GB 한도를 넘어 받지 않았다 → 팀원 PC 꾸러미의 '시험 1개'(K2-1)가 우리 컷 첫 시험이 된다.

### 4-2. Woosh-DVFlow-8s — 우리 컷 2개, 이 PC CPU
설치: `Tools/foley_env/` (저장소 밖, `.gitignore` `*`). 받은 것 약 4.6 GB(DVFlow 1.56 + 문장 인코더 1.30 + AE 0.82 + Synchformer 0.95). 실행 `Tools/foley_env/woosh_v2a.py`. Woosh 코드 한 줄 고침(새 PyAV의 프레임 속도 형식, `woosh/utils/videoio.py` 254줄).

| 컷 | 걸린 시간 (CPU) | 들은 것 | 싱크 |
| --- | --- | --- | --- |
| K2-1 카트 (3초) | 모델 읽기 49초 + 영상 특징 42초 + 시드당 10~13초 | s1: earshot "office ambience / busy cafe / printer" (AudioSet Speech 0.49), 캡션 "큰 엔진 소리와 뒤에서 말소리". s2: "power drill / printer", 캡션 "엔진 소리". "카트 + 덜컹이는 철망"과 대안 셋 중 고르라면 97%로 카트를 고르지만, 스스로 고른 설명은 사무실 · 엔진 → **카트 소리로 들리지 않음** | 굴러가다 멈추는 흐름은 없음 |
| C0-1 집게 · 고기 (0~8초) | 모델 읽기 54초 + 영상 특징 121초 + 시드당 29~44초 | s1 · s2 모두 캡션 "총을 여러 번 쏨", earshot "성냥 긋기 · 카메라 셔터 · 땅 파기". **지글거림이 없고** 날카로운 딸깍 · 파삭 소리만 몇 번 | 고기가 석쇠에 닿는 3.45초 → 소리 3.62초(+172 ms, 4프레임 늦음). 다른 닿는 순간(5.2 · 7.25초)은 +400 ~ -700 ms로 들쭉날쭉 |

비교로 드리미나 생성 영상에 원래 들어 있던 K2-1 구간 소리도 들어 봄: "office ambience · busy cafe · 말소리"(AudioSet Speech 0.55), 카트 소리 없음.

**판단:** Woosh는 이 PC에서 돌아가고(8초 컷 2가지에 약 4분, 97컷 × 4가지면 6~7시간) 움직임이 있는 순간에 소리를 내기는 하지만, **무슨 소리인지가 틀린다**(카트 → 사무실 · 엔진, 고기 → 총소리 · 셔터). 우리 영상이 실사가 아니라 3D 툰 렌더라 실사 영상으로 배운 모델이 물건을 잘 못 알아보는 것도 이유일 수 있다(MMAudio도 같은 위험). 그래서 Woosh는 마지막 수단으로만 둔다.

### 4-3. 못 한 것
- MMAudio를 우리 컷으로: 위 이유(7 GB) + 업로드 금지. 팀원 PC 꾸러미의 시험 1개, 또는 승인 뒤 fal에서 2컷($0.02 미만)으로 확인.
- Mirelo · Kling · Seed Audio 1.5: 모두 우리 영상을 올려야 하고, 무료 시험이 없거나(fal은 가입 · 카드) 견적이 업로드 뒤에만 나온다.

## 5. 출처 (12/14 읽음)

- MMAudio README · 모델 표: https://github.com/hkchengrex/MMAudio , https://github.com/hkchengrex/MMAudio/blob/main/docs/MODELS.md , HF 파일 크기 https://huggingface.co/hkchengrex/MMAudio
- HunyuanVideo-Foley README · LICENSE (Territory 정의): https://github.com/Tencent-Hunyuan/HunyuanVideo-Foley
- ThinkSound / PrismAudio: https://github.com/FunAudioLLM/ThinkSound
- Woosh: https://github.com/SonyResearch/Woosh , https://ai.sony/blog/introducing-woosh-sony-ais-sound-effect-foundation-model , https://arxiv.org/abs/2604.01929
- Seed Audio 1.5: https://seed.bytedance.com/en/blog/introducing-seed-audio-1-5-audio-creation-for-professional-production , https://www.mindstudio.ai/blog/seed-audio-1-5-review , https://dreamina.capcut.com/ai-model/seedaudio-1-5 , https://www.segmind.com/models/seed-audio-1.5-video-dubbing/pricing , 드리미나 CLI `model seed_audio_v1_5`
- fal: MMAudio v2 https://fal.ai/models/fal-ai/mmaudio-v2 , Mirelo SFX 2.0 https://fal.ai/models/mirelo-ai/sfx2.0/video-to-audio , Kling V2A https://fal.ai/models/fal-ai/kling-video/video-to-audio
- Replicate MMAudio: https://replicate.com/zsxkib/mmaudio
- ElevenLabs Instant Soundtracks: https://elevenlabs.io/blog/introducing-instant-soundtracks
- Adobe 생성 크레딧: https://helpx.adobe.com/firefly/using/generative-credits-faq.html
- Higgsfield: MCP `models_explore`(type audio, 검색 "video to audio"), `gpu_list_models` 12/14 결과
