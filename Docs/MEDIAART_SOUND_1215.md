# 생각 고르기 소리 (12/15)

아래 영상이 멈추고 위 화면에서 생각을 고르는 동안 들릴 소리예요.

## 00. 3차 (12/15 밤) — 응시 소리를 '경험치 알갱이' 느낌으로 (사용자 요청)

- 마인크래프트 경험치 소리 "또로로로롱" 느낌으로 **직접 합성**했어요 (원본 소리 · 추출본은 쓰지 않음, 출처 표기 불필요). 스크립트: `Tools/mediaart_xp_1215.py`.
- 위 화면 응시 4초에 맞춤: 작은 맑은 음이 I 곡선으로 점점 잦아지고(초당 약 2~3 → 9~19) 높아지고 커져요(-46 → -22 dB). 3.62~3.95초에 '또로로롱' 굴림 한 번, 4.0초에 고르는 소리가 이어받아요. 음은 판(pad2_warm_A = A · C# · E)에 맞춘 **A 장조 5음계** (A B C# E F#)라 판과 부딪히지 않아요. 7.5 kHz 위는 걸러서 6 kHz 위가 0~0.1%예요. 4.6초, -22 LUFS.
- 후보 4개 (`out2/`, 모형 `mock2/mxp_*.mp3`, listen.html 맨 위 초록 칸):
  - xp1_glass_orbs: 맑은 유리 구슬 (earshot 'magical sparkly rising chime' 1등 z 4.4)
  - xp2_kalimba: 칼림바처럼 따뜻하고 둥근 음
  - xp3_music_box: 오르골, 덜 잦고 길게 울림
  - **★ xp4_bubble_roll**: 음마다 25 ms 동안 살짝 올라가며 구르는 '또로로롱' (z 4.0). 요청한 느낌에 가장 가까워서 골랐어요
- **Unity 응시 자리에 ★를 넣었어요**: `Assets/_Project/Audio/MediaArt/ma_gaze_xp.wav`, `MediaArtGazeFile` 상수. 고름 · 확정 자리는 그대로 비어 있어요.
- `GazeFocus`를 한 군데 고쳤어요: 정해진 뒤(age가 4에 머묾)에는 0.1초 멈춤을 하지 않고 끝 굴림 꼬리가 끝까지(4.6초) 울려요. 떠나면 예전처럼 0.2초에 빠져요.
- 실제 화면 영상: `rec/mart_xp.mp4`, `rec/camp_xp.mp4` (★ xp4 → selw1 → cm1, yuv420p).
- 플레이 확인 (FlowFinal 점검 모드 + 자동 진행, 마트): 응시 시작(age 0.02)에 소리 시작 → 2초에 일부러 떠나니 0.2초 만에 멈춤 → 다시 보니 처음부터 → 4초에 정해짐(`SOUND select`) → 끝 굴림이 4.6초까지 울리고 저절로 멈춤. 정해진 뒤 같은 생각이 age 4로 다시 잡혀도 다시 틀지 않음 (처음 확인에서 다시 틀어지던 것을 고침).
- 참고: 지금 흐름(다른 작업에서 꼬리를 나중에 뜨게 바꿈)에서는 처음 생각이 정해지면 바로 아래 영상(MA-5)이 나와 줄인 소리가 돌아오고, 꼬리를 고를 때 다시 줄어요. 줄이기는 dim 신호를 그대로 따라가요.
- **사용자 결정 (12/15 밤)**: 꼬리까지 정해진 뒤 아래 영상이 시작될 때까지(약 24초) 아래 소리를 줄인 채로 두고, 지금의 1초 S자 페이드 인 · 아웃을 그대로 써요. 바꾼 것 없음.

## 0. 지금 상태 (12/15 오후, 2차)

**Unity에 넣은 것 (사용자 결정)**
- 생각을 고르는 동안 아래 화면 소리(바탕 · 컷 사건 · 대사)를 **-10 dB**로 줄여요. 열리면 1초 동안 S자로 줄고, 고른 뒤 아래 영상이 시작되면(`SetDim(false)`) 1초 동안 돌아와요. 설문 화면에서는 안 줄여요 (`dimOn && IsHolding`일 때만).
- 그동안 바탕 판 **pad2_warm_A**(`Assets/_Project/Audio/MediaArt/ma_pad_warm_A.wav`, -30 LUFS 루프)가 같은 곡선으로 들어오고 빠져요.
- 팀원의 응시 소리(FlowFinalMarketGlass · FlowFinalCampEmbers)는 껐어요. 파일은 그대로 있어요.
- 응시 · 고름 · 확정 소리 자리는 연결만 해 두고 비워 뒀어요. 고르면 `Assets/_Project/Scripts/Flow/LowerScreenSound.cs` 맨 위 상수 한 줄씩만 바꾸면 돼요:
  `MediaArtGazeFile` (응시) · `MediaArtSelectFile` (고름) · `MediaArtCommitFile` (확정) · `MediaArtPadFile` (판).
  Inspector에서 `duckDb`, `duckDownSeconds`, `duckUpSeconds`, `mediaPadVol`, `mediaGazeVol`, `mediaSelectVol`을 고칠 수 있어요.
- 코드 위치: 덕킹과 판은 `UpdateMediaArtDuck`, 응시 소리는 `GazeFocus(key, age)`, 처음 생각이 정해지는 순간은 `GazeFocus` 안에서 age가 4에 닿는 프레임으로 잡아요. 꼬리 생각까지 정해지는 순간은 `MediaArtCommitted`예요.
- 팀원 파일에는 몇 줄만 넣었어요 (Docs/COLLAB.md에 기록): `OriginalMediaArtFlowLowerLink.cs`에 `lower.GazeFocus` 한 줄과 원래 응시 소리를 읽는 두 줄 주석 처리, `OriginalMediaArtFlow.cs` Bind에 `lower.MediaArtCommitted` 두 줄.

**2차 후보** (듣는 곳: `listen.html` 맨 위 칸. 만드는 스크립트: `Tools/mediaart_sounds_1215b.py`, 출력은 `out2/` · `mock2/` · `cands2.json`)

## 0-1. 위 화면 그림이 실제로 하는 것 → 소리 (코드에서 읽은 시간)

마트와 캠핑은 같은 셰이더와 같은 곡선을 써요 (캠핑도 `MarketEntrance`). 다른 건 정해진 뒤의 시간뿐이에요. 고르기는 **두 단계**예요: 처음 생각을 4초 보면 꼬리 생각이 펼쳐지고, 꼬리 하나를 1.15초 보면 0.72초 되돌아온 뒤 확정돼요.

| 그림 (파일:줄) | 언제 | 얼마나 · 곡선 | 소리를 어떻게 맞췄나 |
|---|---|---|---|
| 바라본 생각이 커지고 떠오르며 흔들림이 잦아듦 (TF:288-294, FFM:503-521) | 응시 0초부터 | 4초. `I = lerp(p, smoothstep(p), .5)`, p = 초/4. 크기 1.4~1.6배, 알갱이 반지름 ×(1+.36I) | **응시 소리**: 4초 동안 같은 I 곡선으로 -42 → -22 dB로 커져요. 밝기도 I로 열려요 (처음엔 800 Hz 아래만, 4초엔 전체) |
| 나머지 생각이 오므라들고 흐려지다 사라짐, 바탕 종이가 어두워짐 (TF:286, FFM:562-585, 1451) | 0.28초 → 3.92초 | `smoothstep(InverseLerp(.07,.98,p))` | 바탕(아래 화면 -10 dB + 판)이 이미 깔려 있어서 따로 소리를 넣지 않아요. 응시 소리만 앞으로 나와요 |
| 바라본 곳으로 별 먼지가 모임 (UPP:1905-1915, FFM:668-672) | 0초부터 | p를 약 90 ms 늦게 따라감 | 응시 후보 gz2(반짝임이 점점 잦아짐)가 이 그림에 맞춰 만든 것 |
| 응시를 떠남 (UPP:2031-2043, EGR:253-367) | — | 마우스: 0.18초 넘게 떠나면 바로 0으로. 시선(전시): 1.1초까지 멈춰 있다가 0으로 | 시계가 멈추면 소리도 0.1초에 줄며 멈추고, 생각에서 벗어나면 0.2초에 빠져요. 다시 보면 0초부터 |
| **4.0초: 처음 생각이 정해짐.** 별 먼지가 한 프레임에 풀리고, 커진 글자가 터진 뒤 알갱이가 화면 가운데로 날아가 내려앉음 (날며 반짝) (UPP:578-583, 1893, FFM:522-559) | 4.0초 (이벤트 없음) | 알갱이는 0.19~1.23초에 내려앉음: `smoothstep(.19+.26lag, .79+.44lag, t)` | **고르는 소리**: 응시 소리는 4.0~4.15초에 빠지고, 4.0초부터 1.3초 길이의 '공기 휙'이 이어받아요. 0.55~0.7초에 가장 크고(알갱이가 가장 많이 날 때) 1.2초쯤 내려앉으며 끝나요. 반짝임이 있는 후보는 0.2~1.2초에 반짝여요 |
| 꼬리 생각이 가운데에서 바깥으로 차례로 펼쳐짐 (TF:87-99) | 정해진 뒤 0.65초부터 | 하나에 0.72~0.84초, 0.32초 간격까지 | 소리 없음. 고르는 소리 꼬리와 겹쳐요 |
| 꼬리를 봄 → 커짐, 다른 꼬리는 흐려짐 (TF:192-195, 372-380) | 꼬리 응시 | 1.15초 | 소리 없음 (넣으면 시끄러워져요) |
| 꼬리가 가운데로 되돌아옴 (TF:274-291) | 꼬리 확정 | 0.72초 | — |
| **꼬리까지 정해짐**: 고른 생각이 가운데서 바깥으로 터짐 (처음 빠르고 점점 느려짐, 아래로 가라앉음). 알갱이는 1.15초부터 2.75~3.3초에 사라짐 (UPP:592, 618, MLB:4-23, CC:558) | `CompanionMartSelected` · 캠핑 `Commit` | 터짐 `(1-e^(-1.12t))`, 사라짐 `1-smoothstep(1.15, 2.75~3.3, t)` | **확정 소리**: 바깥으로 퍼지는 공기 한 번, 반짝임이 3초에 걸쳐 잦아들어요 (-23 LUFS, 고르는 소리보다 3 dB 작게) |
| 다른 생각들이 차례로 터짐 (UPP:609-626) | 확정 뒤 0.65초부터 0.53초 간격 (마트 13개 → 7.0초까지, 캠핑 11개 → 5.95초까지) | 하나에 약 3.3초 | 소리 없음 (바탕 판이 받쳐 줌) |
| 그림이 생겨 아래로 내려옴 → 아래 영상 시작 (UPP:1626-1737, CC:326-371) | 마트 약 24초, 캠핑 약 23초 뒤 | — | 이때 `SetDim(false)` → 아래 소리가 1초 동안 돌아오고 판이 빠져요. **그래서 확정 뒤 20초 넘게 줄인 채로 있어요** (그림이 내려오는 동안 조용함) |

**플레이 모드로 확인한 것 (12/15 15시, FlowFinal 점검 모드 + 자동 진행)** — 로그는 `Art/Audio/work/mediaart_1215/rec/log.txt`, 화면은 `rec/mart/` · `rec/camp/` (8장/초)
- 줄이기 · 판: S1-3(마트)과 C0-2(캠핑)에서 dim을 켜면 1.04~1.08초 만에 -10.0 dB로 내려가고(amb 1.0 → 0.316, 캠핑 불 0.7 → 0.221), 판이 0 → 1로 같은 곡선으로 들어와요. 끄면 1.04~1.06초에 0 dB로 돌아오고 판이 멈춰요. 설문처럼 컷이 없을 때는 줄지 않아요 (0.0 dB, 판 없음).
- 실제 흐름(자동 진행): 마트 응시 시작 → 처음 생각이 정해짐 **3.98초**, 그 뒤 꼬리까지 정해짐 3.89초. 캠핑은 3.99초, 4.22초. `SOUND select`가 정해지는 프레임에, `SOUND commit`이 `원본 마트/캠핑 선택` 로그와 같은 프레임에 찍혔어요. 줄인 소리가 돌아온 건 확정 뒤 마트 24.2초 · 캠핑 23.0초 (위 표의 "약 24초 / 약 23초"와 같음).
- 화면 프레임: 정해진 뒤 약 0.4초에 글자가 알갱이로 터지고, 약 1초 뒤 꼬리가 펼쳐지며, 확정 뒤 0.2~0.5초에 고른 꼬리가 터지는 것을 확인했어요.
- **실제 화면 + ★ 소리 영상**: `rec/mart_rec.mp4`, `rec/camp_rec.mp4` (480×540, yuv420p). 녹화한 화면에 로그의 실제 초대로 gz1 · selw1 · cm1을 놓고, 바탕 -10 dB + 판을 깔았어요. `listen.html` 맨 위 칸에도 있어요. 다시 만들기: `Tools/mediaart_sounds_1215b.py --video`.

파일:줄 약어: TF = ThoughtFringe.cs, UPP = UpperProjectionParticles.cs, EGR = ExhibitionGazeRouting.cs, CC = CampChapter.cs, FFM = FlowFinalMarket.shader, MLB = MarketLetterBurst.hlsl (모두 `Assets/_Project/FlowFinalOriginal/` 아래).

## 0-2. 2차 후보

LUFS = 파일 음량(측정). 고르는 소리 -20, 확정 -23, 응시 -27(4초에 가장 커서 끝부분이 약 -22 dB). '>6k' = 6 kHz 위 에너지 비율(날카로운 높은 소리). 모두 90 Hz 아래 · 8.5 kHz(반짝임은 7 kHz) 위를 걸렀어요.

### 응시 소리 (4.15초, 파일 초 = 바라본 초)
| | 파일 | 출처 · 라이선스 | 들린 것 (earshot) |
|---|---|---|---|
| ★ | gz1_air_swell | earshot make (분홍 잡음, 거름이 열림) | 부드러운 공기가 점점 차오름. 0.25초 단위 음량 -60 → -24 dB로 고르게 오름. 오르는 휙(riser) 계열로 들림 |
| | gz2_star_gather | earshot make (작은 반짝임이 점점 잦아짐 + 공기) | 별 먼지가 모이는 그림에 맞춤. 처음 2초는 거의 안 들리고 뒤에서 반짝임이 커짐. 차임 글리산도처럼 들림 |
| | gz3_warm_swell | earshot make (pad/glass를 크게 하며 밝게) | 따뜻한 신스 판이 부풀어 오름 (warm analog pad z 3.3). 음이 있어서 판과 겹치면 화음이 됨 |
| | gz4_reverse_air | Freesound #503807 "reverse fx 8" reathance, CC0 | 거꾸로 튼 공기 휙이 4초에 걸쳐 오름. 가장 고르게 오름(-58 → -24) |
| | gz5_riser_soft | Freesound #859482 "Cinematic Riser #3 subtle" BeaconStudio, CC0 (1.7배 늘림) | 영화 같은 조용한 오름. 0.75초부터 들림 |

### 고르는 소리 (처음 생각이 정해진 순간, 1.3초)
| | 파일 | 출처 · 라이선스 | 들린 것 (earshot) |
|---|---|---|---|
| ★ | selw1_strainer | Freesound #742833 "Woosh - Metal tea strainer 4 - slowed down" Sadiquecat, CC0 (0.6배로 늘림) | 짧은 공기 휙 (short swish z 3.6, airy). 0.57초에 가장 큼, 높은 소리 0%. '부드러운 공기 휙' 순위 1위 |
| | selw2_fur | Freesound #843664 "StuffedCreatureFur5" Huglex, CC0 | 털 뭉치가 지나가는 듯한 한 번의 '훅'. 0.3초까지 조용하다가 0.57초에 짧게 |
| | selw3_skimmer | Freesound #742956 "Woosh - Metal Skimmer 2 (slowed)" Sadiquecat, CC0 | 더 길고 고르게 지나가는 휙 (결이 거칠어 스네어 롤 같다고도 들림) |
| | selw4_glints | earshot make (공기 휙 + 0.2~1.2초 작은 반짝임) | 날아가는 알갱이의 반짝임까지 넣은 판 |
| | selw5_magic | Freesound #877981 "Whoosh Magic Sparkle" Qvantor, CC0 (앞 1.3초) | 휙 + 반짝이는 꼬리. 가장 '마법' 같음 (>6k 4%) |
| | selw6_inward | earshot make (안으로 빨려 들며 1.1초에 멎음) | 거꾸로 부푼 공기가 가운데에 닿으며 멈춤 (reverse cymbal 같음). 알갱이가 내려앉는 순간에 가장 큼 |

### 확정 소리 (꼬리까지 정해져 생각이 바깥으로 터질 때, 3초)
| | 파일 | 출처 · 라이선스 | 들린 것 |
|---|---|---|---|
| ★ | cm1_burst_out | earshot make (바깥으로 퍼지는 공기 + 3초에 걸쳐 드물어지는 반짝임, 잡음 거름이 닫힘) | 처음 한 번 크게 퍼지고 0.25초 단위로 -18 → -70 dB로 잦아듦. 그림의 터짐 · 가라앉음과 같은 모양 |
| | cm2_magic_long | Freesound #877981 Qvantor, CC0 (3초) | 휙 뒤 반짝임이 길게 이어짐 |

### 모형 (`mock2/`, 실제 순서와 초)
열림 0.3초 → 1초 동안 -10 dB · 판 들어옴 → 1.5초 응시 시작 → **5.5초 처음 생각이 정해짐(고르는 소리)** → 7.1초 꼬리를 봄 → 8.97초 꼬리까지 정해짐(확정 소리) → 모형에서만 2.5초 뒤 아래 소리를 되돌림 (실제로는 약 24초 뒤).
- `m2_rec_mart` · `m2_rec_camp` = ★ 조합 (마트 바탕 / 캠핑 밤 + 불)
- `m2_gz_*` = 응시만 바꿈, `m2_sel_*` = 고르는 소리만 바꿈, `m2_cm_*` = 확정만 바꿈
- `m2_rec_leave` = 응시하다 1.8초에 떠남(0.2초에 빠짐) → 0.8초 뒤 다시 봐서 4초 뒤 정해짐
- `m2_rec_noselect` = 지금 Unity에 들어간 상태(줄이기 + 판)에 응시 ★만 더함

### 추천 (사용자가 정함)
응시 **gz1_air_swell** → 고름 **selw1_strainer** → 확정 **cm1_burst_out**. 셋 다 '공기' 한 가족이라, 차오른 공기가 4초에 '휙' 하고 가운데로 쓸려 가고, 확정 때 바깥으로 퍼지며 잦아들어요. 반짝임을 더 원하면 고름을 selw4_glints나 selw5_magic으로 바꿔요.

---

# 1차 (12/15 오전) — 아래는 기록

- 듣는 곳: `Art/Audio/work/mediaart_1215/listen.html` (저장소 안에서 열어야 소리가 나요)
- 만드는 스크립트: `Tools/mediaart_sounds_1215.py` (입력 `fs/` = Freesound CC0 미리듣기, `make/` = earshot make. 출력 `out/` = 다듬은 후보, `mock/` = 덕킹 모형, `cands.json` = 측정값)
- 고르면 할 일: 고른 파일을 `Assets/_Project/Audio/` 아래로 옮기고, Freesound 것만 `Docs/CREDITS.md`에 한 줄 (CC0라 의무는 없지만 기록). earshot으로 만든 것은 출처 표기가 필요 없어요.

## 1. 지금 구조 (코드를 읽고 정리한 것)

| 무엇 | 어디 | 누구 것 |
| --- | --- | --- |
| 생각 고르기 시작 · 끝 신호 | `lower.SetDim(true)` / `SetDim(false)`. 마트 첫 생각(`mart/choose`, 멈춘 컷 S1-3), 마트 꼬리 생각(가는 영상이 끝나고 `martReady`를 기다릴 때), 캠핑(`camp/choose`, 멈춘 컷 C0-2)에서 `WaitScreen` → `SetDim(true)`. 고른 뒤 영상이 시작될 때 `Play()` → `SetDim(false)` | 부르는 쪽은 팀원 (`FlowFinalOriginal/Artwork/OriginalMediaArtFlow*.cs`), `SetDim`은 내 `LowerScreen.cs` |
| 아래 화면 바탕 · 사건 소리 | `LowerScreenSound.cs`가 `sound_cues.json`을 읽어 틂. 멈춘 동안에도 마지막 컷의 바탕(마트 `amb_mart` -28 LUFS, 캠핑 밤 · 불 · 그릴)이 그대로 흐름 | 내 것 |
| 끼어드는 생각 소리 | 팀원 코드가 `lower.PlaySfxNow(...)`로 틂 (모기 · 휴지 · 불티 · 상자 · 카트) | 부르는 쪽 팀원, 트는 쪽 내 것 |
| 응시 중 소리 (이미 있음) | `OriginalMediaArtFlowLowerLink.cs`의 `UpdateWordSound`: 생각을 바라보기 시작하면 `Resources/FlowFinalMarketGlass.wav`(마트) · `FlowFinalCampEmbers.wav`(캠핑)를 바라본 초부터 틂. 5초 길이, **-19 LUFS**, A · D 장조 계열, 4.5초쯤 마무리 강세. 꼬리 생각을 읽는 동안은 멈춤 | 팀원 것 |
| 고르기 확정 순간 | 마트 `art.CompanionMartSelected` (`OriginalMediaArtFlow.Bind`), 캠핑 `camp.CompanionCommitted` · `CompanionResult`. 응시 4초(`ThoughtFringe.ExhibitionDwell`) | 팀원 것 |

## 2. 제안 — 어디에 무엇을 (구현 안 함)

### (a) 아래 소리 줄이기 (덕킹) — 내 파일만 고치면 됨
`LowerScreenSound.cs`의 `UpdateSound`에서 `dimOn`을 따라가는 `duck` 값 하나를 바탕(amb)과 컷 사건 소리에 곱해요.

- 곡선: 열림(`SetDim(true)`) 뒤 **1.0초 동안 0 → -10 dB** (부드러운 S자, `0.5-0.5cos`), 고르는 동안 -10 dB 유지, 닫힘(`SetDim(false)`) 뒤 **1.0초 동안 -10 → 0 dB**. 숫자는 Inspector에서 고칠 수 있게 (`duckDb = -10`, `duckDown = 1`, `duckUp = 1`).
- -10 dB면 마트 바탕은 -28 → 약 -38 LUFS, 바탕 소리 판(-30)보다 8 dB쯤 아래라 "멀어진" 느낌이고 꺼지지는 않아요.
- `PlaySfxNow`로 트는 끼어드는 생각 소리는 **줄이지 않음** (위 화면 사건이라 고르는 동안 또렷해야 함): `Voice`에 `external` 표시를 하나 둠.
- 주의: 마트 첫 생각은 고른 뒤 위 화면 입자 연출(MarketBurst · Forming)이 끝나야 영상이 시작돼서, 그때까지 줄인 채로 있어요 (입자가 오르는 순간도 조용함). 바로 올리고 싶으면 아래 (c)의 확정 신호에서 올려야 함.
- `SetDim(true)`는 맨 처음 설문 화면에서도 불리지만 그땐 아래 소리가 없어서 상관없음.

### (b) 바탕 소리 판 (생각 고르는 동안 루프)
- 가장 쉬운 자리: 내 `LowerScreenSound.cs`에 루프 AudioSource 하나. `dimOn && IsHolding`일 때 1.5초에 걸쳐 -30 LUFS로 올리고, 닫히면 1.3초에 걸쳐 내림 (설문 화면에서는 `IsHolding`이 거짓이라 안 남). 팀원 코드 수정 없음.
- 마트 · 캠핑을 같은 판으로 써도 되고, 나누려면 멈춘 컷(S1-3 / C0-2)으로 고름.
- 음 높이: 팀원 응시 소리가 A · D 장조라 **A 계열**로 맞춘 후보만 넣었어요 (F 장조 원본은 +4반음 옮김).

### (c) 고르는 소리 · 응시 틱 · 입자 오름 — 팀원 파일에 몇 줄
확정 순간은 팀원 코드에만 있어서 둘 중 하나:
1. **팀원(또는 내가 COLLAB 기록 후) 두 줄**: `OriginalMediaArtFlow.Bind`의 `CompanionMartSelected` 처리(`martWord=...` 줄 뒤)와 `camp.CompanionCommitted` 처리에 `lower.PlaySfxNow("<고른 파일>", 1f);` 한 줄씩. 끼어드는 생각 소리와 같은 방식이라 미리 읽기는 `Start()`의 `PreloadSfx` 줄에 하나 추가.
2. 팀원 파일을 안 고치려면: 내 쪽에 작은 컴포넌트를 두고 `flow.Artwork.CompanionMartSelected`(공개 이벤트)를 구독. 단 다시 시작(Restart)할 때 리그가 새로 만들어져서 다시 구독해야 하고, 캠핑 이벤트는 internal이라 번거로움 → 1번이 나음.

- **겹침 주의**: 지금 응시 소리(MarketGlass · CampEmbers)에 4.5초쯤 마무리 강세가 이미 있어요. 고르는 소리를 더하면 둘이 겹쳐요. 고를 것: ① 응시 소리는 그대로 두고 고르는 소리는 작게(-24 LUFS) 덧붙임, ② 팀원이 응시 소리의 강세를 빼고 고르는 소리로 대신함. `mock_rec_real_*.mp3`가 지금 응시 소리까지 넣은 모형이라 겹침을 들어 볼 수 있어요.
- **응시 틱**: 응시 소리가 바라보기 시작할 때 이미 시작되므로 **지금은 안 넣는 쪽을 추천**. 응시 소리를 빼게 되면 그 자리(`UpdateWordSound`의 `word != soundingWord`)에서 틱 한 번.
- **입자 오름**: 고르는 소리와 같은 자리에서 같이 틀거나, 입자 연출 시작(MarketBurst 장면)에 맞춰 틂. 모형 `mock_rec_rise.mp3`.

## 3. 후보

LUFS = 파일 음량(측정). 판은 모두 -30, 고르는 소리 -20(종 막대는 피크 제한으로 -21.8), 틱 -30, 오름 -26으로 맞췄어요. 판은 36초, 끝 → 처음 4초 크로스페이드라 이어 틀어도 이음새가 없어요.

### 바탕 소리 판 (루프)
| | 파일 | 출처 · 라이선스 | 손본 것 | 들린 것 (earshot) |
| --- | --- | --- | --- | --- |
| ★ | pad2_warm_A | earshot make `pad/warm` A2 | 36초 루프 | 따뜻한 아날로그 신스 판, 꿈같은 (z 3.6), 음량 변화 거의 없음(LRA 1.4), 어둡고 낮음(밝기 266 Hz). 멜로디 없음 |
| | pad4_decline_A | Freesound #476772 "Decline (Loop)" Andrewkn, CC0 | +4반음(F→A), 50초부터 36초 | 가장 "꿈같은 음악" (dreamy z 3.6, ambient music 0.52), 현악기 같은 넓은 판. 음악 느낌이 더 있음 |
| | pad1_finis_A | Freesound #722396 "Finis" Vrymaa, CC0 | +4반음(F→A), 8초부터 | 꿈같은 신스 판인데 플루트 · 테레민 같은 선율 기운이 있어 조금 눈에 띔 |
| | pad5_piano | Freesound #884350 "Time-Stretched Piano in C Major Inversion 3" bassimat, CC0 | 처음부터 36초 | 늘인 피아노 화음, 싱잉볼처럼 들림 (z 4.1). 맑고 고요함. 음은 E · B · D · C#로 A 장조와 맞음 |
| | pad3_glass_A | earshot make `pad/glass` A3 | 36초 루프 | 유리 · 싱잉볼 같은 판 (z 4.2). 음량 변화 0 — 전기 웅웅거림처럼 들릴 위험 |

### 고르는 소리
| | 파일 | 출처 · 라이선스 | 들린 것 |
| --- | --- | --- | --- |
| ★ | sel5_shimmer | Freesound #777578 "Shimmering Sound" IndyArts, CC0 | 반짝이는 소리 (magic sparkle z 4.3), 부드럽게 시작(116 ms), 2.5초. 음 높이가 뚜렷하지 않아 판 · 응시 소리와 안 부딪힘. 입자 느낌 |
| | sel2_chimebar | Freesound #333629 "Chime sound" jgreer, CC0 | 차임 막대 한 번 (트라이앵글 같음 z 3.9), C#(A 장조 3음), 1.6초. 가장 또렷한 "딩" |
| | sel3_crystal | Freesound #562196 "snd_fragment_retrieve" gristi, CC0 | 작은 크리스털 종 (z 3.5), A 음, 1.7초 |
| | sel4_glock_A | earshot make `heal/chime` A4 (글로켄슈필) | 천천히 오르는 아르페지오, 2초. "성공 차임"처럼 들려 게임 느낌이 조금 있음 |
| | sel1_shine_A | Freesound #879797 "Shine Chime" Qvantor, CC0 | -2반음(B→A). 오르는 반짝 차임, 2.4초. 가장 화려함 |

### 응시 틱 · 입자 오름
| | 파일 | 출처 · 라이선스 | 들린 것 |
| --- | --- | --- | --- |
| ★ 틱 | tick2_glass | earshot make `tock/glass` | 아주 작은 유리 톡 (0.18초) |
| | tick1_kalimba_E | earshot make 칼림바 E5 | 부드러운 음 하나 (0.8초) |
| | tick3_bubble | Freesound #235264 "bubble1.wav" Godowan, CC0 | 찻잔 거품 하나 (0.6초) |
| ★ 오름 | rise1_shimmer | Freesound #449645 "Transition…shimmer,whoosh,positive,soft" CJDeets, CC0 | 반짝이며 오르는 짧은 휙 (1.3초) |
| | rise2_air | earshot make `whoosh/airy` | 공기 휙 (1.9초) |

참고로 같이 들을 것: 지금 응시 소리 `FlowFinalMarketGlass.wav` · `FlowFinalCampEmbers.wav` (팀원).

## 4. 덕킹 모형 (mock/)
- 6초 모형: 마트 바탕(amb15_mart 10초 지점) → 0.8초에 열림, 1초 동안 -10 dB → 판이 1.5초에 걸쳐 들어옴 → 2.2초 틱 → 4.5초 고르는 소리 → 4.6초부터 1초 동안 바탕 돌아옴, 판 빠짐.
- `mock00_duck_only` = 판 · 효과 없이 줄이기만. `mock_pad*` = 판만 바꿈(고르는 소리 ★), `mock_sel*` = 고르는 소리만 바꿈(판 ★), `mock_rec_rise` = ★ 조합 + 입자 오름.
- `mock_rec_real_mart` · `mock_rec_real_camp` (10초): 실제에 가까운 길이. 1초 열림 → 3초 응시 시작(**지금 있는 응시 소리 포함**) → 4초 응시 → 7초 고름 → 바탕 돌아옴.
  - 이 모형에서 응시 소리는 **-6 dB(0.5)** 로 넣었어요. 실제 팀원 코드는 볼륨 1.0(-19 LUFS)이라 6 dB 더 커요.
- 잰 값 (0.5초 단위 RMS dBFS): 줄이기만 한 모형은 -29 → -38~-40 → -30으로 10 dB 내려갔다 돌아와요. 실제 길이 모형에서는 응시 동안 응시 소리(-22~-25)가 판(-30)과 줄인 바탕(-38)보다 훨씬 커요. 실제 볼륨 1.0이면 줄인 바탕보다 약 19 dB 커서, 덕킹과 판이 거의 묻혀요. **팀원에게 응시 소리 볼륨을 0.4~0.5로 낮추자고 제안할 만해요** (`UpdateWordSound`의 `wordSound.volume = 1f`와 `MoveTowards(..., 1f, ...)` 두 곳).

## 5. 추천 (사용자가 정함)
- 판 **pad2_warm_A**: 가장 조용하고 고른 바탕, 멜로디 없음, A 계열이라 응시 소리와 맞음, 라이선스 표기 불필요. 더 "꿈속 음악" 쪽이 좋으면 pad4_decline_A.
- 고르는 소리 **sel5_shimmer**: 입자 그림과 어울리는 반짝임, 음 높이가 없어 무엇과도 안 부딪힘. 또렷한 "딩"이 좋으면 sel2_chimebar.
- 틱은 지금 응시 소리가 있는 동안은 생략, 넣는다면 tick2_glass. 입자 오름은 rise1_shimmer.
- 덕킹은 -10 dB / 1초 내림 / 1초 올림.
