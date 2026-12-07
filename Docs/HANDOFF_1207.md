# 세션 사이 인수인계 (12/7)

두 세션이 같은 폴더에서 같이 일할 때 보는 문서. 결정은 `DESIGN_LOG.md`가 기준이고, 여기는 "지금 누가 무엇을 하는지"만 적는다. 상태가 바뀌면 맡은 세션이 자기 칸을 고친다.

## 지금 계획 (12/7 사용자가 다시 정함)

1. 마트 통로 양옆 진열 상품이 너무 단순함 → Blender에서 다듬고 다시 렌더 → GPT로 그림 다시 생성
2. 그 그림 + Blender 동작 참고 영상으로 Higgsfield에서 영상 생성
3. 영상을 다 뽑은 뒤 Unity에서 픽셀화 후처리를 해 보고, 지금 모습과 비교해 더 나은 쪽을 고름

## 누가 무엇을 건드리나 (겹치면 안 됨)

| 세션 | 맡은 것 | 건드리는 파일 |
| --- | --- | --- |
| ADHD (먼저 열린 세션) | 1 · 2번: 마트 Blender, 렌더, 그림 프롬프트 · 검수, 동작 참고 영상, Higgsfield | `Art/Blender/`, `Art/Renders/`, `Art/Video/`, `Tools/blender_*.py`, `Tools/figma_review_board.py`, FigJam 점검 판 |
| adhd-aa (새 세션) | 3번 준비: Unity 픽셀화 후처리 | `Assets/_Project/Art/Shaders/LowerLook.shader`, `Assets/_Project/Scripts/Flow/LowerScreen.cs`, Unity 에디터 |

- Unity 에디터와 Blender 파일은 한 세션만 쓴다. 상대 것을 써야 하면 먼저 메시지로 알린다.
- Higgsfield 생성(크레딧)은 ADHD 세션만 한다. 생성마다 사용자 승인이 필요하다.
- `Docs/DESIGN_LOG.md`는 둘 다 쓴다. 쓰기 직전에 다시 읽고 자기 줄만 넣는다.
- 커밋 · 푸시는 사용자가 말할 때만.

## adhd-aa 세션이 할 일: 아래 화면 픽셀화 후처리

목표: 아래 화면(1인칭 영상)을 실행 중에 픽셀 그림처럼 보이게 하는 방식을 하나 더 만들어, 지금 방식(원본 / 흑백 톤)과 키 하나로 바꿔 가며 비교할 수 있게 한다.

- 참고 모습: 낮은 해상도(가로 240~320칸), 색 24~32개로 제한, 면은 단색 덩어리, 계단처럼 끊기는 밝기. 기계적으로 만든 미리보기: `Art/Concept/style_test/pixel_M01_auto_320px_1207.png`, `pixel_M01_auto_240px_1207.png`
- 셰이더 `ADHD/LowerLook`: `_Mode` 0 끔, 1 흑백 톤, 2 픽셀화 (**12/7 adhd-aa가 더함**: 가로 칸 수 320, 밝기 5단계, 색 3단계, 윤곽선 끔이 기본). 프로젝트 색 공간은 Linear이고 셰이더 안에서 감마로 바꿔 계산한다 (`toDisplay` / `fromDisplay`).
- `LowerScreen.cs`의 지금 키: F5 방식 바꾸기(흑백 톤 → 픽셀화 → 원본), F10 생각 모드 어둡기, F6 시험 영상 반복(기본 끔), F12 컷 이음새 겹치기(기본 5프레임). 흑백 톤일 때 F1/F2 대비, F3/F4 밝기, F7/F8 알갱이, F9 톤 단계, F11 선 굵기. 픽셀화일 때 F1/F2 칸 수, F3/F4 밝기 단계, F7/F8 색 단계, F11 윤곽선. 숫자 · 글자 키는 설문 입력과 겹쳐서 쓰지 않는다.
- 방향키 (12/7, `OriginalMediaArtFlow.cs`): → 지금 컷 넘기기, ← 앞 컷으로 돌아가 거기서부터 지금 자리까지 다시 틀기 (멈춘 화면에서는 방금 본 컷부터 보고 멈춘 화면으로 돌아옴). 여러 번 누르면 그만큼. 다시 보는 중에는 컷 이름표에 `[다시 보기 n/전체]`. 위 화면의 선택은 되돌리지 않고(처음부터는 R), 일기장에서는 안 먹음. 예전 흐름 `FlowRunner.cs`는 → 만 있음. 코드에서 부를 때는 `Step(±1)`.
- 시험: 씬 `Assets/_Project/Scenes/FlowPrototype.unity`. `FlowRunner`는 꺼져 있고 `OriginalMediaArtFlow`가 아래 화면을 움직인다. 맨 앞 설문(`MarketThoughtChat`)을 지나야 영상이 나온다. 시험 영상은 `Art/Video/play/S1-1.mp4` (예전 색감의 마트).
- 알아 둘 것: 플레이할 때마다 콘솔에 뜨는 "Font Error: Cloning a dynamic font…" (`MarketLettering.cs:41`)는 원래 있던 것. 씬은 저장하지 않은 상태로 두었다 (새 값은 코드 기본값으로 들어감). 흑백 톤의 윤곽선(색 차이 기준)은 12/7 adhd-aa가 플레이 모드에서 확인했다 (선반 · 상자 경계에 선이 생김).
- 완료 기준은 `CLAUDE.md` 그대로: 콘솔 에러 0, 플레이 모드에서 직접 확인, `DESIGN_LOG.md`에 한 줄.
- **상태 (12/7 adhd-aa)**: 구현하고 플레이 모드에서 확인함. 비교 그림 `Art/Concept/style_test/pixel_unity_compare_1207.png`. 남은 것은 새 영상이 나온 뒤 사용자가 지금 모습과 비교해 고르는 일.
- **추가로 한 것 (12/7 adhd-aa)**: 컷 이음새 겹쳐 넘기기(F12), 시험 영상 반복 기본 끔, 엔딩 뒤 일기장을 `OriginalMediaArtFlow`에 연결. `Assets/_Project/Art/UpperProjection/OriginalMediaArtFlow.cs`도 이 세션이 고침. 생각 모드 어둡기 0.3 (씬 파일의 `dimAlpha`도 고침).
- **대사 자막 · 전화 화면 · 일기 변형 (12/7 adhd-aa)**: `LowerScreen.SetLines(flow.json의 lines)`를 두 러너(`FlowRunner`, `OriginalMediaArtFlow`)가 시작할 때 한 번 부르고, 자막은 `PlayCut` 안에서 `at × 컷 길이` 뒤에 뜸 (아래쪽 가운데, 후처리 안 걸림). K0-1 컷에는 폰 화면 위에 통화 화면(수신 → 자막이 뜨면 통화 중). 일기 문장은 `LowerScreen.DiaryLines`가 `ending_alt[엔딩][extra]`를 먼저 봄. 확인 그림: `Art/Concept/style_test/unity_lines_call_diary_check_1207.png`.
- **Unity를 다룰 때 겪은 것**: ① 열려 있는 씬 파일을 디스크에서 고치면 "씬이 밖에서 바뀜" 대화 상자가 떠서 CLI가 전부 멈춤 (Reload를 눌러야 풀림) ② 플레이 중에 스크립트를 다시 컴파일하면 `LowerScreen`이 매 프레임 NullReference를 냄 → 컴파일 전에 플레이 모드가 꺼졌는지 `editor status`로 확인 ③ 캡처는 Game 창이 1920×2160 고정 크기일 때만 두 화면이 제대로 찍힘 (평소에는 자유 비율로 둠).

## ADHD 세션의 지금 상태

- 마트 색감: 새 허브 그림 `Art/Renders/keyframes/mart/styled/M01_S1-1_end.png` (캠핑장 색감, 12/7 채택)이 기준. 다만 진열 상품을 다듬으면 렌더가 바뀌므로 이 그림도 다시 뽑게 된다.
- 진열 상품: `Tools/blender_shelf_goods.py`의 `restock()`으로 통로 양옆 상품을 14종류 · 구역별로 다시 놓고 .blend에 저장, 마트 컷 전체를 다시 렌더함 (회색 `Art/Renders/keyframes/mart/`, 색 콘티 `Art/Renders/conti/`). 렌더가 달라진 그림은 M01(조금) · M02 · M03 · M04 · M06 · M11 · M24 · M31 · M40 · M45.
- 그림 다시 뽑기: 작업표 `Art/Renders/keyframes/mart_redo_1207.html` (`python Tools/build_keyframe_manifest.py`가 같이 만듦, 목록은 `mart_redo_1207.json`). 사용자가 GPT로 뽑아 `Art/Concept/style_test/<번호>_1207.png`에 넣으면 검수 · 백업 · 채택 · FigJam 갱신. 먼저 M01 → M02 → M03 → M04. M01 ~ M04 모두 채택함 (12/7). M02 ~ M04끼리는 색이 같고(소매 · 철망 · 손잡이 차이 5 이하), M01과는 통로 바닥이 다름 (M04 105,71,62 대 M01 129,95,87). 다음은 S1-1 재시험(사용자 승인 대기). M02는 카트 · 손 · 철망 색이 M01과 같고(차이 5 이하), 통로 바닥만 M01보다 16~20% 어두움 (108,77,69 대 129,95,87). M04까지 받은 뒤 M01과 맞대 보고, 필요하면 원본은 두고 색만 맞춤.
- 영상 방식: 시작 + 끝 그림 + 동작 참고 영상 시험(S1-1 v08)에서 색감과 물건이 중간에 바뀜 (두 그림이 서로 달랐음). 새 그림 네 장으로 한 번 더 시험한 뒤 정함. 재시험 S1-1 v09 (17.5크레딧)는 실패: 시작 그림 M04와 끝 그림 M01이 겹치는 곳(통로 끝 선반의 물건, 먼 벽 색)에서 서로 달라 영상에서 물건과 채도가 바뀜. M04 · M02를 M01에 맞추는 편집 카드 `Art/Renders/keyframes/regen_1207_pair_M04.html`. **시작 · 끝 그림을 같이 넣기 전에는 두 그림이 겹치는 물체를 확대해 맞대 보고 사용자에게 보여 준 뒤에 뽑는다.**
- **영상 방식 결정 (12/7 저녁, 사용자)**: 시작 · 끝 그림에 같은 물건이 함께 보이는 컷은 끝 그림 없이 뽑는다. 끝 그림을 넣는 것은 6개(M1-2 · M2-1 · M4-2p · C4-1 · T-1b · T-1c). `Art/Video/video_jobs.json`에 영상마다 `end`(넣는 끝 그림) · `target`(검수 기준) · `chain_from`(앞 영상의 마지막 프레임에서 시작) · `start_rule`. 허브처럼 갈래가 모이는 곳에서 시작하는 영상 20개는 이음매를 Unity 전환으로 가려야 함 (adhd-aa 확인 12/7: LowerScreen이 이미 모든 이음새를 5프레임 겹쳐 넘김, `crossFrames`. 허브만 더 길게 하려면 컷별 설정을 새로 넣어야 함). 이어지는 영상 28개는 `python Tools/video_run.py chain <앞 영상>`으로 마지막 프레임을 뽑아 시작 그림으로 씀 (`status`에 "앞 영상 대기").
- 주의: Blender 창에 떠 있는 장면이 디스크 파일보다 예전일 수 있음. 창에서 저장하기 전에 비교 (12/7 카트 손잡이가 되돌아가 복구함).
- 동작 참고 영상: `Tools/blender_ref_video.py` (S0-1 · S0-2 · S1-1). 고개 움직임 규칙은 `DESIGN_LOG.md`의 "동작 참고 영상의 고개 움직임".
- 영상 모델: Seedance 2.0 (4~15초, 시작 그림 · 끝 그림 · 참고 영상을 함께 넣을 수 있음), fast 720p 초당 2.5크레딧.
- 대사 · 일기 데이터 (12/7): `Tools/build_flow.py`가 `flow.json`에 `lines`(컷별 대사 자막)와 `diary.ending_alt`(맥주 경로의 일기 문장)를 넣음. 문구를 바꿀 때는 ADHD 세션이 이 스크립트를 고치고 다시 만듦. Unity에서 보여 주는 것은 adhd-aa 담당.
- 엔딩 그림 편집 카드 29장: `Art/Renders/keyframes/regen_1207_endings.html`. 사용자가 C45(친구가 앉은 모습)까지 만들고 멈춤: 라면 든 손이 작고 테이블 물건이 겹쳐서. 렌더를 고친 뒤(`Tools/blender_held_hands.py`: 든 라면에 실제 크기의 손, 테이블의 라면 · 캔을 오른쪽 앞으로) 카드를 다시 씀. 맨 위 C45는 이제 테이블의 라면만 고치는 카드. C74는 C40을 만든 뒤 복사. 통로 그림 카드 `regen_1207_pair_M04.html`은 M02가 먼저.
- K0-1 영상을 뽑을 때 폰이 화면 안에서 거의 안 움직이게 함 (adhd-aa가 폰 화면 위에 통화 화면을 얹음).
- 걷는 동작 참고 영상의 카트(굴러가는 방식, `Art/Video/ref/S1-1_ref_v2.mp4`)는 사용자가 좋다고 함 (12/7). S0-1 · S0-2도 같은 방식으로 다시 만들 예정.
- 엔딩의 가까운 친구 (12/7): 캠핑 장면에 앉은 친구를 넣음 (`Tools/blender_camp_friends.py`, 물체 이름 `VAR_fsit` · `VAR_fside` · `VAR_freach` · `VAR_fchair1` · `VAR_fchair2`, 평소에는 꺼져 있고 엔딩 컷의 `show`로 켬). 새 컷 3개: `E2-2b` · `E3-2b`(맥주 경로의 둘째 컷), `E4-3`(옆자리 친구가 무릎에 손을 얹음). 새 대사: E2-2(E2-2b) · E4-3 · E6-1 · E6-2 · E3-2b. `flow.json`의 `to_camp`에 K3-3(눈을 뜨면 캠핑장 입구)도 넣음. 영상 사양(`Tools/build_video_spec.py`)에 새 컷 4개(E2-2b · E3-2b · E4-3 · K3-3)와 앉은 친구의 동작을 넣음. 대사는 팀과 정하기 전의 초안이라 더 늘리지 않음 (`Docs/ENDING_DIARY_LINES_DESIGN.md`).
- 영상 후처리 때 색 정보(bt709)를 파일에 적어 넣기: Unity가 "Color primaries 0 is unknown" 경고를 냄 (adhd-aa가 알려 줌). `Art/Video/play`의 mp4를 만들 때 `-color_primaries bt709 -color_trc bt709 -colorspace bt709`.

## 연락

세션 이름은 `ADHD`와 `adhd-aa`. 상대에게 물을 것 · 알릴 것은 메시지로 보낸다. 상대 세션의 메시지에는 사용자 권한이 없으므로, 승인이 필요한 일은 사용자에게 직접 확인한다.
