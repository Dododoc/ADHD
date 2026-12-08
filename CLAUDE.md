# 졸업전시 ADHD

(한 줄 소개와 장르를 적는다.)

## 환경
- Unity **6000.6.8f1**
- 결정 기록: `Docs/DESIGN_LOG.md` (규칙이나 설계를 바꾸면 여기에 먼저 적는다)

## 폴더 규칙
- 작업 파일은 전부 `Assets/_Project/` 안에. 외부 에셋만 `Assets/` 바로 아래.
- 예외: Blender 원본(.blend), 렌더, 영상 원본·중간 파일은 저장소 루트의 `Art/`에 둔다 (Unity가 .blend를 임포트하지 않도록 `Assets/` 밖). 규칙은 `blender-safe-ops`, `shot-pipeline`, `video-finish` 스킬.
- `Library/`, `Temp/`, `Logs/`는 건드리지 않는다. `.meta`는 직접 지우지 않는다 (훅이 막는다).

## 팀원과 나눠 쓰는 파일 (12/8)
- 위 화면 미디어아트(`Assets/_Project/Art/UpperProjection/`, `Scenes/UpperProjection.unity`, `Scenes/FlowFinal.unity`)는 **팀원 담당**. 꼭 필요할 때만 몇 줄 고치고 `Docs/COLLAB.md`의 "상대 파일을 고친 기록"에 적는다. 통째로 바꾸거나 지우지 않는다.
- 담당이 아닌 씬 · 프리팹은 저장하지 않는다. 작업 전 pull, 작게 커밋해 자주 push (push는 사용자가 말할 때). 자세한 것은 `Docs/COLLAB.md`.

## Unity 작업 방식
- **Unity CLI + Pipeline 패키지(`com.unity.pipeline`)로 한다** (11/26부터, unityMCP 대신). 명령은 `unity command <그룹> <이름>`, 다른 Unity 프로젝트가 같이 열려 있을 수 있으니 항상 `--project-path D:/Projects/ADHD/ADHD`.
  - 시작: `unity status --until-ready` (안 붙으면 Unity 창을 한 번 클릭해 패키지를 읽게 함), `unity command editor set_auto_tick --enabled true`
  - 컴파일: `unity command script recompile` → `script recompile_status`
  - 씬·오브젝트 만들기: 버전 관리되는 빌더 스크립트를 `unity command script run --file ... --entry ...` 또는 `script eval`로 실행
  - 플레이 확인: `unity command editor.playmode start|stop`, 화면 `unity command capture game_view --output-path ...`
- C# 스크립트를 고친 뒤에는 반드시 `unity command console status`(필요하면 `console get --level error`)로 컴파일 에러를 확인한다 (안 하면 종료 훅이 막는다).
- unityMCP를 쓸 때의 규칙은 `unity-mcp-safe-ops` 스킬 (예전 방식, 참고용).

## 이펙트(VFX)는 pixelfx로
- 도구 위치와 사용법은 pixelfx 스킬을 따른다. 시트는 `--fps 12` 이하로 내보낸다.
- PNG와 JSON을 `Assets/_Project/Art/VFX/pixelfx/`에 넣는다. **JSON을 먼저, PNG를 나중에** 넣는다.
- 임포터(`PixelfxSheetImporter`)가 분할·피벗·`.anim` 클립을 자동으로 만든다.
- 새로 쓴 효과는 `Docs/CREDITS.md`에 "pixelfx (MIT, Patch / Hugo Duprez) — <id>" 한 줄 추가.
- 캐릭터·타일·배경은 pixelfx로 만들지 않는다.

## 완료 기준
1. `unity command console status` 에러 0
2. 플레이 모드에서 바뀐 동작을 직접 확인 (무엇을 확인했는지 보고에 적기)
3. 결정이 바뀌었으면 `DESIGN_LOG.md`에 한 줄
