# 저장소 최초 세팅 (김건이 한 번만)

전체 소요: 2~3시간. 끝나면 팀원 4명이 각자 30분이면 작업을 시작할 수 있음.

---

## 0단계. 준비 (10분)

1. **GitHub Pro 받기** — https://education.github.com/pack 에서 학교 이메일로 Student Developer Pack 신청
   - 승인까지 며칠 걸릴 수 있으니 가장 먼저 함
   - 필요한 이유: 비공개 저장소에서 "main 브랜치 보호 규칙"을 쓰려면 Pro가 필요함
   - 승인 전이어도 나머지 단계는 진행 가능 (보호 규칙만 나중에 켬)
2. **설치**
   - Git for Windows (Git LFS가 같이 설치됨)
   - GitHub Desktop (명령어 없이 Git 쓰는 프로그램. 팀원도 이걸로 통일)
   - Unity Hub
3. **Unity 버전 정하기** — Unity Hub → Installs → Install Editor에서 Unity 6 버전 하나를 고름
   - 이 버전 번호(예: `6000.x.yf1`)를 팀 전원이 똑같이 설치해야 함
   - 설치 시 모듈에서 "Windows Build Support"가 체크돼 있는지 확인

---

## 1단계. Unity 프로젝트 만들기 (15분)

1. Unity Hub → Projects → **New project**
2. 위쪽에서 정한 Unity 버전 선택
3. 템플릿: **Universal 3D** (URP)
4. Project name: `ThoughtExhibit`
5. Location: `C:\Projects` 같은 짧은 경로 (한글·띄어쓰기 없는 경로 권장)
6. "Connect to Unity Cloud", "Use Unity Version Control" 체크 해제 (Git을 쓸 거라서)
7. Create project → 열리면 그대로 닫음

> 이제 `C:\Projects\ThoughtExhibit` 안에 `Assets`, `Packages`, `ProjectSettings` 폴더가 생김. 이 폴더가 곧 저장소가 됨.

---

## 2단계. 템플릿 덮어쓰기 (5분)

1. `thought-exhibit-template.zip` 압축 해제
2. 안의 `thought-exhibit` 폴더 **안에 있는 것 전부**를 `C:\Projects\ThoughtExhibit`에 복사
   - `.gitignore`, `.gitattributes`, `.github`는 점으로 시작하는 숨김 파일이라 안 보일 수 있음
   - 파일 탐색기 → 보기 → "숨긴 항목" 체크 후 복사
3. "같은 이름 폴더 병합" 물으면 예 (`Assets` 폴더가 합쳐짐)

---

## 3단계. Unity 설정 (20분)

Unity로 프로젝트를 다시 엶.

**Edit → Project Settings**
| 위치 | 항목 | 값 | 이유 |
|---|---|---|---|
| Editor | Asset Serialization | Force Text | 씬·프리팹을 Git이 읽을 수 있는 글자로 저장 |
| Version Control | Mode | Visible Meta Files | `.meta` 파일이 보이고 Git에 올라감 |
| Player → Other Settings | Active Input Handling | Input System Package (또는 Both) | 템플릿 키보드 코드가 새 Input System 사용 |
| Player → Other Settings | Graphics APIs for Windows | Direct3D11을 맨 위로 | Spout은 D3D11/12에서만 작동 |
| Player → Resolution | Fullscreen Mode | Fullscreen Window | 전시용 |

설정 바꾸면 Unity가 재시작을 요구할 수 있음 → 재시작.

**콘솔 확인:** 템플릿의 시선 스크립트 3개가 컴파일 에러 없이 들어갔는지 Console 창(빨간 에러 없음) 확인.
에러가 `UnityEngine.InputSystem`이면 Package Manager에서 Input System 설치.

---

## 4단계. 패키지 설치 (15분)

1. 파일 탐색기에서 `Packages/manifest.json`을 메모장으로 열기
2. 맨 첫 줄 `{` 바로 다음 줄에 아래를 붙여넣고 저장
```json
  "scopedRegistries": [
    { "name": "Keijiro", "url": "https://registry.npmjs.com", "scopes": [ "jp.keijiro" ] }
  ],
```
3. Unity → Window → Package Manager → 왼쪽 **My Registries** → **KlakSpout** → Install
4. 같은 창 Unity Registry에서 확인·설치: Input System, Visual Effect Graph
   (TextMeshPro는 Unity 6에서 uGUI에 포함되어 있음)

> MediaPipe 플러그인은 지금 설치하지 않음. 전준호가 시선 모듈 브랜치에서 따로 설치 (크고 Windows 지원이 실험 단계라, 문제가 생겨도 main을 깨지 않게).

---

## 5단계. 씬 만들기 (20분)

1. `Assets/_Project/Scenes/`에 새 씬 **Main** 생성
2. `Assets/_Project/Scenes/Sandbox/`에 씬 5개 생성
   - `Sandbox_Geon`, `Sandbox_Junho`, `Sandbox_Jiwoo`, `Sandbox_Suhyun`, `Sandbox_Minsu`
3. 각 Sandbox 씬에:
   - 빈 오브젝트 `Gaze` 만들기
   - `KeyboardGazeSource`, `GazeSelector` 컴포넌트 추가
   - `GazeSelector`의 Source 칸에 같은 오브젝트의 `KeyboardGazeSource` 끌어넣기
   - Play → Space 누른 채 1/2/3 → 왼쪽 위 글자에서 progress가 차오르면 정상
4. 템플릿 기본 씬(`Assets/Scenes/SampleScene`)과 빈 `Assets/Scenes` 폴더 삭제
5. File → Build Profiles → Scene List에 Main만 남기기
6. File → Save Project, Unity 닫기

---

## 6단계. GitHub에 올리기 (20분, GitHub Desktop)

1. GitHub Desktop → File → **Add local repository** → `C:\Projects\ThoughtExhibit` 선택
2. "This directory does not appear to be a Git repository" → **create a repository** 클릭
   - Name: `thought-exhibit`
   - Git ignore: None (이미 우리 `.gitignore`가 있음)
   - License: None
   - Create repository
3. Git LFS 초기화 안내가 뜨면 **Initialize Git LFS**
4. 왼쪽 Changes 목록에 파일이 수백 개 뜸. 확인할 것:
   - `Library`, `Temp`, `Logs`, `UserSettings` 폴더가 목록에 **없어야** 함 (있으면 `.gitignore`가 안 복사된 것)
   - `.meta` 파일이 있어야 함
5. 아래 Summary에 `프로젝트 초기 세팅` → **Commit to main**
6. 위쪽 **Publish repository** → "Keep this code private" **체크** → Publish

---

## 7단계. GitHub 웹 설정 (20분)

github.com에서 저장소 페이지로 이동.

1. **팀원 초대:** Settings → Collaborators → Add people → 팀원 4명 GitHub 아이디 입력
   - 팀원은 메일로 온 초대를 수락해야 함
2. **main 보호 (Pro 승인 후):** Settings → Branches → Add branch ruleset (또는 Add rule)
   - 대상 브랜치: `main`
   - "Require a pull request before merging" 켜기
   - 승인 필요 인원은 0 또는 1 (5인 팀이면 0으로 두고 김건이 직접 합쳐도 됨)
   - Pro가 없으면: 이 단계는 건너뛰고 "main에 직접 push 금지"를 팀 약속으로 운영
3. **마일스톤:** Issues → Milestones → New milestone으로 M1~M5와 마감일 등록
4. **할 일 보드:** Projects 탭 → New project → Board → 저장소 연결
   - 열: 할 일 / 진행 중 / 검토 / 완료
   - 첫 할 일 몇 개를 Issue로 만들어 담당자와 마일스톤 지정
5. **README 버전 기입:** 저장소의 README.md 맨 아래 Unity 버전·TD 버전을 웹에서 바로 수정하고 커밋

---

## 8단계. 팀원 온보딩 (팀원당 30분)

`Docs/MEMBER.md`를 팀원에게 링크로 공유. 첫날은 같이 모여서 하는 걸 추천함 (막히는 곳이 대부분 같음).

---

## LFS 용량 관리
무료/Pro 계정은 LFS 저장 10GiB, 다운로드 월 10GiB이며 **팀원이 받는 양도 전부 저장소 주인(김건) 계정에서 차감**됨.
- clone은 처음 한 번만. 이후엔 Pull만 하면 바뀐 것만 받음
- 원본 영상, PSD 작업 파일, 레퍼런스 자료는 구글 드라이브에. 저장소엔 게임에 실제로 쓰는 결과물만
- 저장소 Settings → Billing에서 LFS 사용량 가끔 확인
