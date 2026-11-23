# 팀원 NVIDIA PC 사용 계획 · 작업 환경 옮기기

> 작성: 2026-11-20. 이 PC(김건 노트북)는 Intel Iris Xe 내장 그래픽, RAM 16GB라 GPU가 필요한 일은 팀원 PC에서 한다.
> 팀원 PC: NVIDIA, **VRAM 16GB, 상시 사용 가능** (11/20 확인). ComfyUI(SDXL·Flux fp8 + ControlNet)에 충분하고, 전시 PC 후보로 본다.

---

## 1. 언제 팀원 PC가 필요한가

| 시점 | 작업 | 왜 GPU가 필요한가 | 방식 |
| --- | --- | --- | --- |
| 11/25–11/30 (키 프레임 단계) | **허브 프레임 Cycles 렌더** (P1, C1 + 소품 변형 4종 등 약 10장) | 이 PC CPU로는 장당 수십 분. NVIDIA(OptiX)면 1~3분 | .blend 파일만 옮겨서 렌더 (2-1) |
| 11/25–11/30 | **AI 사실화 (ComfyUI + ControlNet)** — 선택이지만 추천 | 깊이·윤곽을 고정한 채 질감만 사진처럼 바꿔서 구도가 안 흔들림. Higgsfield 크레딧도 아낌. VRAM 12GB 이상이면 충분 | 팀원 PC에 ComfyUI를 띄우고 **이 PC에서 네트워크로 접속** (2-2). 파일 이동 없음 |
| 12/02–12/10 (영상 단계) | **업스케일** (생성 영상이 720p로 나올 경우) | 영상 업스케일은 GPU 전용에 가까움 | 영상 파일만 옮겨서 처리 |
| 12/11–12/17 (통합 단계) | **Unity 빌드 + 시선 추적(MediaPipe) + Spout + 프로젝터 3출력 테스트** | 전시 PC 사양에서 프레임이 나오는지 확인 | 팀원 PC가 전시 PC가 될 경우 **저장소를 통째로 받아서** 작업 (2-3) |
| 수시 | TouchDesigner 매핑 (TDMCP) | 이 PC엔 TD가 없음 | TD가 깔린 PC에서 TDMCP 설치 |

**정리하면**: "맨 마지막에 한 번"이 아니라 **Blender 단계가 끝날 때마다 배치로** 넘긴다. 렌더 결과가 AI 사실화와 영상 생성의 입력이라, 렌더가 늦으면 뒤 단계가 다 밀린다. 팀원 PC를 상시 쓸 수 있으므로 ComfyUI는 계속 켜 두고 네트워크로 쓰고, Cycles 렌더는 장면이 바뀔 때마다 바로 넘긴다.

---

## 2. 방식별 옮기는 방법

### 2-1. 렌더만 맡기기 (가장 간단)
1. 이 PC에서 Blender: **File > External Data > Pack Resources** → 저장. 텍스처까지 .blend 하나에 들어간다.
2. .blend 파일 하나를 USB·드라이브로 팀원 PC에 복사. 팀원 PC에는 **같은 버전의 Blender 5.3**만 있으면 된다 (애드온 불필요).
3. 팀원 PC에서 실행 (예: 허브 카메라 한 장):
   ```bat
   blender.exe -b camp_layout_v03.blend -E CYCLES -o //renders/camp_C1_hub_#### -F PNG -f 1 -- --cycles-device OPTIX
   ```
   카메라 여러 개는 렌더용 배치 파일(`Tools/render_batch.bat`)을 만들어 같이 넘긴다.
4. `renders/` 폴더를 다시 가져와 `Art/Renders/{장소}/`에 둔다.

### 2-2. ComfyUI를 네트워크로 쓰기 (세션 이동 없음)
1. 팀원 PC: ComfyUI 설치 → `--listen 0.0.0.0 --port 8188`로 실행 → Windows 방화벽에서 8188 허용.
2. 같은 와이파이가 아니면 두 PC에 **Tailscale**(무료)을 깔아 같은 가상 네트워크로 묶는다.
3. 이 PC: ComfyUI MCP를 프로젝트에 등록하고 주소를 `http://<팀원PC 주소>:8188`로 지정 (그때 내가 설정).
4. 그러면 이 세션에서 그대로 사실화 작업을 돌릴 수 있다. 팀원 PC는 켜 두기만 하면 된다.

원격으로 화면을 직접 만져야 하면 이 PC에 이미 깔린 **Parsec**으로 팀원 PC에 접속하는 방법도 있다.

### 2-3. 작업 환경 통째로 옮기기 (통합 단계)

**저장소에 들어가는 것** (클론하면 자동으로 따라옴)
- 코드·에셋·문서: `Assets/`, `Docs/`, `Tools/`
- Claude 설정: `CLAUDE.md`, `.mcp.json`(Unity·Blender·Higgsfield 연결), `.claude/settings.json`(훅), `.claude/hooks/`, `.claude/skills/`(작업 규칙 스킬)
- Blender 파일: `.blend`는 LFS

> 지금 이 파일들 대부분이 아직 커밋되지 않았다 (`git status`의 `??`). 옮기기 전에 커밋·푸시가 필요하다.

**저장소에 안 들어가는 것** (따로 챙김)

| 항목 | 위치 | 옮기는 법 |
| --- | --- | --- |
| 개인 설정 | `.claude/settings.local.json` | 다시 만들거나 복사 (3줄짜리) |
| 사용자 전역 설정·플러그인 | `C:\Users\<이름>\.claude\settings.json` | 복사 후 Claude Code에서 `/plugin`으로 설치 확인 |
| 사용자 MCP (context7, aseprite) | `C:\Users\<이름>\.claude.json` 의 `mcpServers` | ADHD 작업엔 불필요. 필요하면 `claude mcp add`로 다시 등록 |
| Claude 메모리 | `C:\Users\<이름>\.claude\projects\D--Projects-ADHD-ADHD\memory\` | 폴더 복사 (저장소 경로가 같아야 함) |
| Blender 애드온 | Blender 사용자 폴더 | 2-4의 설치 명령을 다시 실행 |
| 프로그램 | — | Unity 6000.6.8f1, Blender 5.3, Git + Git LFS, uv, Node.js, ffmpeg, Claude Code |

**Claude 세션(대화 기록) 이어가기**
- **추천: 세션은 옮기지 않는다.** 필요한 결정은 전부 `Docs/`(SCENARIO, EXHIBITION_PLAN, PRODUCTION_PIPELINE, DESIGN_LOG)와 스킬에 들어 있다. 팀원 PC에서 새 세션을 열고 "Docs를 읽고 이어가자"로 시작하면 된다.
- 꼭 이 대화를 그대로 이어야 하면: 저장소를 **같은 경로**(`D:\Projects\ADHD\ADHD`)에 클론하고, 이 PC의 `C:\Users\rlarj\.claude\projects\D--Projects-ADHD-ADHD\` 폴더(대화 기록 `.jsonl` + `memory/`)를 팀원 PC의 같은 위치에 복사한 뒤 `claude --resume`. 경로가 다르면 목록에 안 나온다.
- 로그인: 팀원 PC에서 **본인 계정으로 `/login`**, 작업이 끝나면 `/logout`. 팀원 PC에 로그인 상태를 남겨두지 않는다.

### 2-4. Blender 애드온 다시 설치 (다른 PC에서)
```bat
blender.exe --online-mode -c extension sync
blender.exe --online-mode -c extension install -s --enable mpfb
blender.exe --online-mode -c extension install-file -r user_default --enable blenderkit-<버전>.zip
```
BlenderMCP는 `https://raw.githubusercontent.com/ahujasid/blender-mcp/main/addon.py`를 받아 Blender의 Preferences > Add-ons > Install from Disk로 설치하고 켠다. 텔레메트리는 기본값(꺼짐) 그대로 둔다.

---

## 3. 팀원 PC 사전 확인 (빌리기 전에)
- [x] GPU VRAM 16GB, 상시 사용 가능 (11/20)
- [ ] 저장 공간 50GB 이상 여유
- [ ] 영상 출력 단자 수 (전시 PC가 될 경우 3개 필요)
- [ ] GPU 모델명 (OptiX 지원 확인용)
- [ ] 원격 접속 방법: 같은 네트워크인지, 아니면 Tailscale
