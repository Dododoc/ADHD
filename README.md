# 졸업전시 — 생각 흐름 미디어아트 (가제)

성인 ADHD의 머릿속 생각 흐름을 미디어아트로 시각화하고 게임과 연결한 전시임.

## 구조 (Plan A, 부스 A안)

```
웹캠 ─▶ [Unity] 시선 모듈 ─▶ GazeSource ─▶ 게임 흐름 / 생각 아트 / 보고서
                                              │
                          세로로 긴 화면 하나 (위: 생각 아트, 아래: 게임)
                                              │ Spout
                          [TouchDesigner] 위·아래 분할 → 곡면 맞추기 → 경계 섞기
                                   │                          │
                          프로젝터 B (곡면)            프로젝터 A (아래 벽)
```

- 게임, 생각 아트, 시선 추적, 관객 보정은 전부 Unity 한 프로젝트 안에 있음
- TouchDesigner는 Unity 화면을 받아 휨합판 곡면과 벽에 맞추고(맵핑), 효과를 덧입히는 역할
- 부스 설계는 `Docs/BOOTH.md`
- 시선은 `GazeSource` 규약 하나로만 게임에 들어옴. 웹캠 대신 키보드(`KeyboardGazeSource`)로 바꿔 끼워 개발 가능
  - Space 누르고 있기 = 위를 봄 / 1·2·3 = 왼쪽·가운데·오른쪽

## 시작하기 (팀원)

실제 아이트래킹을 사용할 PC는 [UniGazeRuntime 설치](UniGazeRuntime/README.md)에 따라
`powershell -NoProfile -ExecutionPolicy Bypass -File .\UniGazeRuntime\setup.ps1`을 한 번 실행합니다.

자세한 순서는 `Docs/MEMBER.md`. 요약:
1. 설치: Unity Hub, **README 맨 아래에 적힌 Unity 버전과 똑같은 버전**, Git for Windows, GitHub Desktop
2. GitHub 초대 수락 → GitHub Desktop으로 clone
3. Unity Hub → Add → clone한 폴더 선택 → 열기 (처음엔 오래 걸림)
4. `Assets/_Project/Scenes/Sandbox/` 에서 자기 이름 씬 열고 작업

## 폴더 규칙

| 폴더 | 내용 | 주 담당 |
|---|---|---|
| `_Project/Scripts/Gaze` | 시선 추적, 관객 보정, 응시 판단 | 전준호 |
| `_Project/Scripts/Flow` | 질문, 장면 진행, 문장 생성 | 김건 |
| `_Project/Scripts/Thought` | 생각 문장 표시·연출 | 김건 + 박지우 |
| `_Project/Scripts/Report` | 보고서 화면 | 김건 |
| `_Project/Scripts/Output` | 화면 출력, Spout 설정 | 김건 |
| `_Project/Art/VFX, Shaders` | 생각 아트 효과 | 박지우 |
| `_Project/Audio` | 사운드 | 성민수 |
| `_Project/Data` | 질문, 생각 문장 데이터 | 이수현 |
| `TouchDesigner/` | 곡면 맵핑·블렌딩·후처리 .toe, .tox | 박지우 |

- 외부 에셋·플러그인은 `Assets/Plugins/` 또는 패키지로만 설치함. `_Project` 안에 섞지 않음
- 파일 이름은 영어, 띄어쓰기 대신 PascalCase (예: `ThoughtView.cs`, `Thought_Bubble.prefab`)

## 작업 규칙

- **`Main.unity`는 김건만 수정함.** 나머지는 자기 Sandbox 씬과 프리팹에서 작업 → 김건이 Main에 합침
  - 씬 파일은 두 사람이 동시에 고치면 합치기가 거의 불가능함
- 브랜치: `main`에 직접 push 금지. `이름/작업내용` 브랜치 만들고 PR (예: `junho/gaze-calibration`)
- 작업 시작 전 `pull`, 끝나면 `commit` → `push` → PR
- 커밋 메시지는 한국어로 짧게 (예: `시선 보정 단계 추가`)
- `.toe`(TouchDesigner) 파일은 합치기가 안 됨. 한 번에 한 명만 열고, 작업 전 단톡에 알림
- 큰 파일(이미지, 소리, 폰트, 영상)은 LFS로 자동 처리됨. 100MB 넘는 영상은 올리지 말고 드라이브에 둠

## 버전
- Unity: (김건이 프로젝트 생성 후 기입, 예: 6000.x.yf1)
- TouchDesigner: (기입)
