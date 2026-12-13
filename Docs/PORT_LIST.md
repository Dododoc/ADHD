# 프로토타입 → 전시 씬으로 옮길 목록

지금 Unity의 `Assets/_Project/Scenes/FlowPrototype.unity`는 **프로토타입**이다 (12/7 사용자). 실제 전시에 쓸 씬은 따로 만들고 있다.
이 문서는 프로토타입에서 만든 것 중 전시 씬으로 옮길 후보를 모은다. 새 기능을 프로토타입에 넣으면 여기에 한 줄 더한다.

- **옮김**: 전시 씬에도 필요할 것 / **확인**: 팀 결정에 따라 / **안 옮김**: 개발 · 검토용
- "어디에"는 코드가 지금 있는 곳. 전시 씬이 같은 스크립트를 쓰지 않으면 동작을 옮겨 심어야 한다.

## 아래 화면 (영상)

| 무엇 | 어디에 | 상태 | 옮길 때 볼 것 |
|---|---|---|---|
| 아이폰 폰 화면 (잠금 · 메모 · 메신저 · 사진 · 전화 등 13가지) + 폰 소리 (12/14) | `Scripts/Flow/LowerScreenPhone.cs`, `Art/Phone/Resources/` (글꼴 · 셰이더 · 사진 · 소리) | 옮김 | LowerScreen 부분 클래스라 LowerScreen을 쓰면 같이 옴. 렌더 텍스처 카메라(레이어 5, y −5000)를 씬에 따로 둘 필요 없음 |
| 후처리 셰이더 (컬러 톤(기본) · 흑백 톤 · 픽셀화 · 원본, F5) | `Art/Shaders/LowerLook.shader` | 확인 (스타일 결정 대기) | 셰이더 파일과 머티리얼 값(대비 · 밝기 · 칸 수 등). 선형 색 공간 기준 |
| 컷 이음새 겹쳐 넘기기 (5프레임) | `Scripts/Flow/LowerScreen.cs` `KeepScreen` · `ReleaseScreen` | 옮김 | 영상 텍스처를 복사해 붙잡아 두는 방식. 허브 이음매 문제(12/7 ADHD 세션)와 같이 볼 것 |
| 생각 고르는 동안 어둡게 (0.3) | `LowerScreen.cs` `dimAlpha` | 옮김 | 값만 |
| 친구 전화 화면 (K0-1, 수신 → 통화 중) | `LowerScreen.cs` `BuildCall` · `UpdateCall` | 옮김 | 폰 화면 자리(`callScreen`)는 영상이 나오면 다시 맞춤. 아이콘 글꼴이 전시 PC에 있는지 |
| 대사 자막 | `LowerScreen.cs` `SetLines` · `Subtitle` | 확인 (`ENDING_DIARY_LINES_DESIGN.md`) | 데이터는 `flow.json`의 `lines` |
| 엔딩 뒤 일기장 · 질문 | `LowerScreen.cs` `Diary`, `OriginalMediaArtFlow.cs` | 확인 (같은 문서) | 지금은 종이 한 장 자리 표시 |
| 일기 문장 변형 | `LowerScreen.DiaryLines` | 확인 (같은 문서) | |
| 방향키 · 스페이스 단계 이동 (팀원, 12/8 합침) | `Art/UpperProjection/OriginalMediaArtFlow.cs` `StepBack` · `StepForward` | 확인 | 12/7 컷 다시 보기 방향키는 뺐음. 전시 씬은 `Scenes/FlowFinal.unity`(팀원)일 수 있음 |
| F키 조절 (F1 ~ F12), 컷 이름표 | `LowerScreen.cs` `UpdateLook` | 안 옮김 (검토용) | 정한 값만 옮김 |
| 시험 영상 반복 | `LowerScreen.cs` `testVideoLoop` | 안 옮김 | |
| 콘티 컷 표시 · N/PageDown 다음 컷 · B/PageUp 이전 컷 · H 아래쪽 개발용 글자 숨기기 · 콘티 컷 배속 (멘토 시연, 12/8) | `LowerScreen.cs` 시연 칸 (`markPhotoCuts` · `photoSpeed` · `nextCutKey`) | 안 옮김 (시연용) | 영상이 다 나오면 끔. 영상 넣기는 `Tools/demo_videos.py` |
| 컷 연출: 눈 깜빡임(M3-2 · M4-2 계열, 12/9 영상이 나올 때까지 끔: `blinkEnabled`) · K3-1b 앞 암전 · M5-1 가격 숫자, 카트 내용별 컷 그림이 없으면 기본 컷 그림 (12/9) | `LowerScreenCutFx.cs`, `ContiLibrary.Frame` | 옮김 (같은 LowerScreen을 씀) | 가격 값 · 카드 자리는 영상이 들어오면 다시 맞춤 |
| 설문 입력 화면 없앰 (12/8) | `Art/UpperProjection/MarketThoughtChat.cs` `surveyEnabled`(기본 꺼짐), `MarketLettering.cs` 문구 두 곳 | 옮김 | 전시 씬(`FlowFinal`)의 프리팹에서 `surveyEnabled`가 꺼져 있는지 |

## 소리

소리 파일 자체는 씬과 상관없이 `Assets/_Project/Audio/`에 있으므로 그대로 쓴다. 재생하는 코드는 아직 없다.

| 무엇 | 어디에 | 상태 |
|---|---|---|
| 마트 배경음 60초 루프 (A-02) | `Audio/Ambience/amb_mart_room_loop.wav` | 옮김 (파일만) |
| 마트 소리 후보 (Freesound 미리듣기) | `Art/Audio/freesound/mart/` (항목별 폴더, 듣고 고르는 페이지 `index.html`), A-02 후보는 `Art/Audio/freesound/A-02_mart/` (Unity 밖) | 고른 것만 다듬어 `Audio/`로 |

## 데이터

| 무엇 | 어디에 | 비고 |
|---|---|---|
| 흐름 · 대사 · 일기 문구 | `Assets/_Project/Data/flow.json` (`Tools/build_flow.py`로 만듦) | ADHD 세션 담당 |
