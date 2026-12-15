# 전시 운영 (빌드 · 키 · 운영 화면 · 매뉴얼) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 12/18 전시용 빌드 폴더 하나로 팀원 PC에서 끝까지 돌고, 운영자는 운영 화면 버튼(예비: 키 6개)으로 모든 상황을 처리하며, 인쇄용 매뉴얼로 팀원 누구나 대응한다.

**Architecture:** 내 코드 쪽에 `ADHD.Ops` 묶음(입력 거르기 · 운영 플래그 · 운영 화면 · 방문 기록)을 새로 두고, 팀원 파일은 관객에게 보이는 운영 글자 두 곳에 한 줄씩만 손댄다. 빌드는 에디터 메뉴 하나가 플레이어 빌드 → 디스크 파일 복사 → 빠진 파일 점검 → 실행 배치 파일 생성까지 한다.

**Tech Stack:** Unity 6000.6.8f1, URP, 새 Input System(activeInputHandler=1), C# (Assembly-CSharp, asmdef 없음), Windows 배치 파일, HTML(인쇄 CSS) + 헤드리스 Chrome PDF.

**Spec:** `Docs/superpowers/specs/2026-12-16-exhibit-ops-design.md` (6장이 4장보다 우선)

## Global Constraints
- 씬 · 프리팹 저장 금지(FlowFinal.unity는 팀원 담당). 필요한 것은 런타임에 코드로 붙인다(`RuntimeInitializeOnLoadMethod`).
- 팀원 파일(`Assets/_Project/FlowFinalOriginal/**`, `Assets/ExhibitionCalibration/**`, `Assets/_Project/Art/UpperProjection/**`) 수정은 한 줄씩, `Docs/COLLAB.md` "상대 파일을 고친 기록"에 적는다.
- 에디터 동작은 바뀌지 않는다(개발용 키 · 점검 모드 그대로). 빌드에서만 막고, 실행 인자 `-debugkeys`로 빌드에서도 열 수 있다.
- 창: 2496×2160 FullScreenWindow 유지(4K에서 Unity가 양옆 검은 띠로 1:1 표시 — 현장 확인).
- 빌드 출력: `D:/ADHD_Build/ADHD_<MMdd_HHmm>/ADHD.exe`, Development Build 끔.
- 매 작업 끝: `unity command console status` 에러 0, 플레이 확인, `DESIGN_LOG.md` 한 줄, 작게 커밋(푸시는 코디네이터가).
- Unity 잠금 파일 `D:\ClaudeCode\tmp\claude\s\553316669509\scratchpad\unity.lock` 규칙을 지킨다.

## Review Focus
1. 블루투스 키보드의 키 반복: R을 1초 누를 때 OS 자동 반복이 여러 번 눌림으로 들어와도 **한 번만** 다음 관객으로 넘어가야 한다 (`isPressed` 지속 시간으로 판단).
2. 운영자 모니터가 없거나 꺼진 채 시작해도 에러 없이 관객 화면만 돈다.
3. 프로젝터가 주 디스플레이가 아닐 때(작품이 운영 모니터에 뜸) → 운영 화면/로그에 경고.
4. 운영 화면 클릭 뒤에도 키보드 입력이 계속 먹는다(포커스).
5. `UniGazeRuntime`을 못 찾을 때 → 보정 화면이 멈추지 않고 마우스(운영자 대신 고르기)로 진행 가능, 운영 화면에 빨간 경고.

---

### Task 1: 입력 거르기 · 운영 플래그 · 관객 화면 운영 글자 숨기기 · 실행 설정
**Files:**
- Create: `Assets/_Project/Scripts/Ops/ExhibitOps.cs`, `Assets/_Project/Scripts/Ops/ExhibitInputGuard.cs`
- Modify: `Assets/_Project/Scripts/Output/ExhibitionOutput.cs` (빌드에서 targetFrameRate 60 · vSyncCount 1, G 격자에 바깥 테두리 2px)
- Modify (팀원, 한 줄씩): `Assets/ExhibitionCalibration/ExhibitionCalibration.cs` `DrawModeHint()` 첫 줄, `Assets/_Project/FlowFinalOriginal/Artwork/ExhibitionGazeRouting.cs` 입력 바뀜 토스트(약 `:740`, `:1002-1006`) 그리는 곳 첫 줄 → `if (!ADHD.Ops.ExhibitOps.ShowOperatorHints) return;` (관객용 안내 문장은 건드리지 않음)

**Interfaces — Produces:**
- `static class ADHD.Ops.ExhibitOps { bool ExhibitMode {get;} /* !isEditor || -exhibit 인자 */; bool DebugKeys {get;} /* isEditor || -debugkeys */; bool ShowOperatorHints {get;} /* isEditor */; event Action NextVisitorRequested; void RequestNextVisitor(); }`
- `ExhibitInputGuard` (런타임 자동 생성, DontDestroyOnLoad): `InputSystem.onEvent`에서 `!DebugKeys`이면 막을 키(F1, F3~F12, N, B, PageUp, PageDown, LeftBracket, RightBracket, Space, LeftArrow, RightArrow, R)의 값을 이벤트 안에서 0으로 쓴다. R은 `isPressed` 실제 키 상태를 따로 읽어 1.0초 연속이면 `RequestNextVisitor()` 한 번(떼기 전 재발동 없음) → 기본 처리: 현재 씬이 FlowFinal이면 `OriginalMediaArtFlow.Restart()`, 보정 씬이면 무시. Ctrl+Shift+Q 2.0초 → `Application.Quit()`. `float RHoldProgress {get;}`(0~1, 운영 화면 막대용).
- [ ] Step 1: 에디터 시험용 스위치 `ExhibitOps.SimulateExhibitInEditor`(static bool) 추가 — true면 에디터에서도 빌드처럼 동작.
- [ ] Step 2: 확인 스크립트(script eval, 플레이 모드 FlowFinal, Simulate=true): `InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.F5))` 뒤 LowerScreen 화면 느낌 값 불변, `Key.N` 뒤 컷 불변, R을 0.5초 누름 → 단계 불변, R 1.2초 누름(0.03초 간격 반복 이벤트 포함) → `Restart` 정확히 1회(로그 카운트). Simulate=false면 F5가 예전처럼 동작.
- [ ] Step 3: 구현 → Step 2 통과, 콘솔 에러 0.
- [ ] Step 4: 보정 씬 · FlowFinal을 Simulate=true로 플레이 → "1 시선 추적 · 2 마우스" 와 입력 토스트가 안 보임(캡처).
- [ ] Step 5: COLLAB.md 두 줄, DESIGN_LOG 한 줄, 커밋.

### Task 2: 전시 빌드 메뉴 + 파일 복사 + 점검 + 실행 배치 파일 → 첫 시험 빌드
**Files:**
- Create: `Assets/_Project/Scripts/Editor/ExhibitBuild.cs`, `Tools/exhibit/시선폴더_찾기.bat`, `Tools/exhibit/ADHD_시작.bat`, `Tools/exhibit/BUILD_README.txt`
**Interfaces — Produces:** 메뉴 `ADHD/전시 빌드`, CLI용 `public static void ADHD.EditorTools.ExhibitBuild.BuildFromCommand()`(빌드 폴더 경로를 로그 `[ExhibitBuild] OUT <path>`로).
- 씬: `Assets/_Project/Scenes/ExhibitionCalibration.unity`, `Assets/_Project/Scenes/FlowFinal.unity`(실제 경로 확인). `PlayerSettings.SplashScreen.show=false`(되면), 빌드 뒤 원래 값 복구.
- 복사(상대 경로 유지): `Art/Video/play/*.mp4`, `Art/Audio/voice/*.mp3`, `Art/Audio/team/**`(있으면), `Assets/_Project/Data/sound_cues.json`, `Assets/_Project/Audio/{SFX,Ambience,MediaArt}/**`(.meta 제외), `OriginalMediaArtFlow.cs`가 가리키는 끼어드는 생각 소리 5개(코드에서 경로를 읽어 목록화).
- 점검: flow.json의 모든 컷 mp4, sound_cues.json의 모든 file, 위 5개 → `BUILD_CHECK.txt`에 "빠짐 0" 또는 목록. 빠짐이 있으면 메뉴가 빨간 로그.
- `시선폴더_찾기.bat`: 모든 고정 드라이브에서 `UniGazeRuntime\unity_worker.py` 또는 `ModelComparison\unity_worker.py`, 그리고 `*\UserSettings\UniGazeModelRoot.txt`(내용을 경로로 풀이)를 찾아 첫 번째를 exe 옆 `unigaze_path.txt`에 적고 화면에 보여 줌.
- `ADHD_시작.bat`: `unigaze_path.txt`가 있으면 `UNIGAZE_MODEL_ROOT`로 설정 후 `ADHD.exe` 실행(없으면 그냥 실행하고 "시선폴더_찾기 먼저" 안내).
- [ ] Step 1: 메뉴 실행 → 빌드 성공, `BUILD_CHECK.txt` 빠짐 0, 폴더 크기 보고.
- [ ] Step 2: 이 노트북에서 `ADHD.exe -screen-fullscreen 0 -screen-width 1248 -screen-height 1080` 으로 60초 연기 실행 → `Player.log`에 Exception · `[소리] 파일 없음` · `[Lower] 영상을 열지 못함` 0, 보정 화면 → 2(마우스) → FlowFinal 진입 확인(스크린샷은 exe 옆 `-logFile`과 함께).
- [ ] Step 3: `Docs/exhibit_manual/FIELD_TEST_1.md` 현장 점검표(사용자가 체크): 프로젝터 주 디스플레이 설정 · G 격자 테두리가 스크린 가장자리에 맞는지 · 위아래 경계 높이 · 4K 선명도 · 영상 전환 끊김 · 소리 크기 · 시선 보정 3명 · FPS(작업 관리자/로그) · 30분 연속 · `Player.log` 위치와 가져오는 법.
- [ ] Step 4: DESIGN_LOG 한 줄, 커밋. (빌드 폴더는 저장소 밖)

### Task 3: 운영자 화면 (2번 모니터) + 운영자 대신 고르기 + 방문 기록
**Files:**
- Create: `Assets/_Project/Scripts/Ops/OperatorScreen.cs`, `Assets/_Project/Scripts/Ops/OperatorPointer.cs`, `Assets/_Project/Scripts/Ops/VisitLog.cs`
- Modify: 관객 쪽 마우스 고르기가 읽는 곳(`MouseGazeSource` 및 `UpperProjectionParticles`/`CampChapter`/`LowerMarketGaze`의 마우스 경로 — 구현자가 실제 읽는 지점 확인) → 포인터 덮어쓰기를 받는 한 줄. 팀원 파일이면 COLLAB 기록.
**Interfaces — Produces:**
- `static class OperatorPointer { bool Active {get;} Vector2 ScreenPos {get;} /* 관객 창 픽셀 */ bool ClickedThisFrame {get;} void Set(Vector2 pos, bool click); void Clear(); }` — 마우스 경로는 `OperatorPointer.Active`면 실제 마우스 대신 이것을 쓴다. 빌드에서 실제 마우스는 관객 화면 고르기에 쓰지 않는다.
- `OperatorScreen`: `Display.displays.Length > 1`이면 `displays[1].Activate()` 후 그 디스플레이 전용 카메라 + Canvas(targetDisplay 1). 없으면 아무것도 안 함. `O` 키로 보이기/숨기기.
  - 미리보기: 관객 화면을 0.5초마다 `ScreenCapture.CaptureScreenshotIntoRenderTexture`로 받아 위(크게) · 아래(작게) 표시. 위 미리보기 클릭 → 관객 창 좌표로 바꿔 `OperatorPointer.Set` (누르는 동안 hover, 뗄 때 click). 0.6초 안 움직이면 Clear.
  - 상태: 단계(흐름 단계 이름 → 쉬운 말 표), 체험 경과, 입력 방식, 카메라 이름 · 얼굴 잡힘, UniGaze 살아 있음, FPS, 경고(시선 30초 없음 · 고르는 단계 120초 넘음 · 카메라 끊김 · 파일 없음 로그 · FPS<40 · 주 디스플레이가 3840×2160 아님 · UniGazeRuntime 못 찾음).
  - 버튼: 다음 관객(1초 누르기 = `ExhibitOps.RequestNextVisitor`), 마우스로(키 2와 같은 동작), 시선 다시(키 1), 자세 맞추기(키 3), 격자(G), 음량 슬라이더(`AudioListener.volume`, PlayerPrefs 저장).
  - 오늘 관객 수 · 평균 시간: `VisitLog`(`Application.persistentDataPath/visits_yyyyMMdd.csv`: 시작, 길이초, 입력 방식, 엔딩) — 이미지 · 얼굴 저장 없음.
  - 예외 격리: OperatorScreen의 Update/OnGUI는 try/catch로 감싸 관객 흐름에 영향 없음.
- [ ] Step 1: 에디터에서는 두 번째 디스플레이가 없으므로 `OperatorScreen.EditorPreview`(Game 창 Display 2로 보기) 지원, 확인 스크립트: 다음 관객 버튼 1초 → Restart 1회, 0.5초 → 0회; 위 미리보기의 생각 위치 클릭 → 그 생각이 골라짐(로그 `선택`), 마우스 모드 토스트 없음.
- [ ] Step 2: 디스플레이 1개 상태로 FlowFinal 플레이 → 에러 0(Review Focus 2).
- [ ] Step 3: 두 번째 시험 빌드(Task 2 메뉴) → 사용자 현장 확인(운영 모니터 연결, 클릭 뒤 키 입력 계속 됨 — Review Focus 4).
- [ ] Step 4: COLLAB · DESIGN_LOG, 커밋.

### Task 4: 현장 매뉴얼 (A4 인쇄)
**Files:** Create `Docs/exhibit_manual/index.html`(인쇄 CSS, A4 세로, 쪽 나눔), `Docs/exhibit_manual/img/*`(SVG: 키보드 · 부스 배치 · 관객 흐름 타임라인 · 상황 순서도 / PNG: 운영 화면 캡처는 Task 3 뒤 교체), `Docs/exhibit_manual/ADHD_전시_매뉴얼.pdf`(헤드리스 Chrome `--print-to-pdf`).
- 쪽 구성(설계 4-6): ① 혼자일 때 한 장(키 카드 + 흔한 3상황 + 연락처 빈칸) ② 아침 켜기 · 저녁 끄기 체크리스트(프로젝터 주 디스플레이 · 윈도우 알림 끄기 · 절전 끄기 포함) ③ 역할(안내 · 조작) ④ 관객 안내 말(들어오기 전 · 앉은 뒤 · 보정 중 · 막혔을 때 · 끝난 뒤 — 진단 · 훈계처럼 들리는 말 금지) ⑤ 상황별 대응 11가지 순서도 ⑥ 하면 안 되는 것 ⑦ 고장 대처표 · 로그 위치 · 다시 켜는 데 걸리는 시간 ⑧ 운영 화면 읽는 법.
- 근거: 설계 문서, 조사 결과(키 · 흐름 · 시간), `Docs/booth_layout_final_1213.png`, `Docs/EXHIBITION_PLAN.md` 원칙, 체험 길이는 빌드 실측으로 갱신.
- [ ] Step 1: HTML 초안 + PDF → 쪽마다 PNG로 떠서 눈으로 확인(글자 크기 본문 11pt 이상, 한 쪽 넘침 없음, 흑백 인쇄에서도 구분).
- [ ] Step 2: Task 1~3 결과(실제 키 · 캡처)로 갱신 후 최종 PDF, 커밋.

### Task 5: 마지막 빌드 (12/17 저녁)
- [ ] pull · 합치기 → 콘솔 에러 0 → 전시 빌드 → `BUILD_CHECK` 빠짐 0 → 현장 2시간 켜 두기(메모리 · FPS) → 매뉴얼 체험 시간 갱신 → 태그 `exhibit-final` 커밋 · 푸시.
