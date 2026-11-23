# 팀원 시작 가이드

처음 한 번 30분. 이후 매일 작업 순서는 아래 "매일 작업"만 보면 됨.

---

## 처음 한 번

### 1. 설치
- **Unity Hub** → Installs → README 맨 아래에 적힌 **정확히 같은 Unity 버전** 설치
  - 버전이 다르면 프로젝트를 열 때 "업그레이드할까요?"가 뜸 → **절대 업그레이드하지 말 것**. 창 닫고 맞는 버전 설치
- **Git for Windows** (기본 설정으로 Next만 눌러도 됨)
- **GitHub Desktop** → GitHub 계정으로 로그인

### 2. 저장소 받기
1. 메일로 온 GitHub 초대 수락
2. GitHub Desktop → File → Clone repository → `thought-exhibit` 선택
3. Local path: `C:\Projects\thought-exhibit` 처럼 짧고 한글 없는 경로 → Clone
   (큰 파일 때문에 몇 분 걸림)

### 3. Unity로 열기
1. Unity Hub → Projects → **Add** → Add project from disk → clone한 폴더 선택
2. 열기 (처음엔 10분 이상 걸릴 수 있음. 정상)
3. Project 창에서 `Assets/_Project/Scenes/Sandbox/Sandbox_내이름` 더블클릭
4. Play → Space 누른 채 1, 2, 3 눌러보기 → 화면 왼쪽 위 글자가 바뀌면 준비 끝

---

## 매일 작업

```
① Pull  →  ② 브랜치 만들기  →  ③ 작업  →  ④ Commit  →  ⑤ Push  →  ⑥ Pull Request
```

1. **Pull** — GitHub Desktop 위쪽 Current branch가 `main`인 상태에서 **Fetch origin → Pull origin**
   - Unity는 닫은 상태에서 하는 게 안전함
2. **브랜치** — Current branch → New branch → 이름 `내이름/작업내용` (예: `jiwoo/thought-glow`)
3. **작업** — Unity에서 **내 Sandbox 씬**과 **내 담당 폴더**에서만 작업. 끝나면 File → Save
4. **Commit** — GitHub Desktop 왼쪽에 바뀐 파일 목록 확인 → 아래 Summary에 한국어로 짧게(예: `생각 문장 번짐 효과 추가`) → Commit
   - 내가 안 건드린 파일(특히 `Main.unity`, `ProjectSettings`)이 목록에 있으면 그 파일 우클릭 → Discard changes
5. **Push** — 위쪽 Publish branch (두 번째부터는 Push origin)
6. **Pull Request** — Create Pull Request → 웹이 열리면 양식 채우고 Create → 단톡에 링크 공유
   - 김건이 확인하고 main에 합침. 합쳐지면 다시 ①부터

---

## 꼭 지킬 것
- `Main.unity`는 김건만 수정함
- 남의 Sandbox 씬, 남의 담당 폴더 파일은 수정하지 않음. 필요하면 단톡에서 먼저 말하기
- Unity 버전 업그레이드 금지
- 100MB 넘는 파일, 원본 영상·PSD는 저장소 말고 드라이브에
- `.toe`(TouchDesigner) 파일은 한 번에 한 명만 열기

## 막혔을 때
| 증상 | 원인 / 해결 |
|---|---|
| 화면이 전부 분홍색 | 셰이더 컴파일 중이거나 URP 설정 누락 → 잠시 기다리고, 그래도면 김건에게 |
| 이미지가 깨지거나 1KB짜리 파일로 보임 | LFS 파일이 안 받아짐 → GitHub Desktop에서 Repository → Pull 다시, 안 되면 Git Bash에서 `git lfs pull` |
| Pull할 때 conflict | 같은 파일을 두 사람이 고친 것 → 직접 해결하지 말고 김건에게 화면 공유 |
| Console에 빨간 에러 | 에러 문장 전체를 복사해서 단톡이나 Claude에게 |
