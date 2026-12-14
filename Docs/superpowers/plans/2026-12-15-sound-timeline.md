# 소리 타임라인 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 팀원이 브라우저에서 경로 영상을 보며 소리를 컷 + 초에 놓고 `sound_cues.json`으로 내보내면, Unity 아래 화면이 그 파일을 그대로 읽어 같은 순간에 튼다.

**Architecture:** Python 빌더가 `flow.json` · 재생 영상 길이 · 소리 파일 목록 · 현재 `sound_cues.json`을 한 HTML에 넣는다(파일로 열림). 페이지는 conti_play와 같은 경로 규칙으로 컷 목록을 만들고 영상을 이어 튼다. Unity는 LowerScreen partial `LowerScreenSound.cs`가 컷이 화면에 뜬 순간부터의 초(컷 시계)로 사건 소리를 틀고, 바탕음은 지금 컷이 속한 묶음끼리 교차 페이드한다. 소리 파일은 저장소 경로 그대로 실행 중에 읽는다(영상 `VideoPath`와 같은 방식).

**Tech Stack:** Python 3.13, 순수 HTML/JS(웹 오디오 없이 `<audio>`), Unity 6 C# (`UnityWebRequestMultimedia`), Node 22(페이지 스크립트 점검용).

**Spec:** `Docs/superpowers/specs/2026-12-15-sound-timeline-design.md`

## Global Constraints
- 시간 = "컷 + 그 컷이 화면에 뜬 뒤의 초"(소수 둘째 자리). 영상 끝을 넘는 초 = 끝 화면에서 멈춘 동안(앞 컷 대사 멈춤 · 생각 고르기 · 일기 글씨).
- 소리 파일 경로는 저장소 루트 기준(`Assets/_Project/Audio/...`, `Art/Audio/...`). 옮기지 않아도 Unity가 읽음.
- 팀원 파일(`Art/UpperProjection/`, 씬)은 건드리지 않음. 위 화면 소리는 이 타임라인에 없음.
- 기존 폰 진동 · 알림 소리(`LowerScreenPhone`)는 그대로.

## Review Focus
- 컷을 건너뛰거나(스킵) 같은 컷을 다시 틀 때: 남은 사건 소리는 안 나고, 다시 틀면 처음부터 다시 남.
- 소리 파일이 없거나 못 읽음: 에러 없이 그 소리만 빠지고 콘솔에 한 번 경고.
- 같은 바탕음이 이어지는 컷 사이: 끊김 · 다시 시작 없이 이어짐.
- `sound_cues.json`이 없거나 비었음: 소리 없이 정상 진행.
- 페이지에서 경로 중간으로 건너뛰어 재생: 그 시점에 걸친 바탕음은 바로, 이미 지난 사건 소리는 안 남.

---

### Task 1: 소리 파일 형식 + Unity 재생기
**Files:** Create `Assets/_Project/Scripts/Flow/LowerScreenSound.cs`, `Assets/_Project/Data/sound_cues.json`; Modify `Assets/_Project/Scripts/Flow/LowerScreen.cs` (PlayVideo · 사진 컷 · 시험 영상 경로의 `SetLabel` 뒤에 `SoundCutStart(cutId)`, Update 끝에 `UpdateSound()`, 초기화에서 `SoundStop()`).

**Interfaces — `sound_cues.json`:**
```json
{"version":1,
 "amb":[{"id":"a1","file":"Assets/_Project/Audio/Ambience/amb_mart_room_loop.wav","cuts":["S0-1"],"vol":0.6,"fade":1.5}],
 "sfx":[{"id":"s1","file":"Art/Audio/...wav","cut":"MA-5","at":2.35,"vol":0.8,"fin":0,"fout":0,"prev":null}]}
```
`prev`가 있으면 바로 앞 컷이 그것일 때만(이음새 소리).

- [ ] C#: `void SoundCutStart(string cutId)` (컷 시계 0, 앞 컷 기억, 이 컷의 사건 목록 준비), `void UpdateSound()` (컷 시계 += deltaTime × Speed, `at` 지난 사건 PlayOneShot 대신 전용 AudioSource 풀로 페이드, 바탕음 목표 음량 = 지금 컷이 cuts에 있으면 vol, 아니면 0, `fade`초로 이동), `void SoundStop()`. 클립은 처음 필요할 때 `UnityWebRequestMultimedia.GetAudioClip(file://RepoRoot/...)`로 읽어 캐시.
- [ ] 확인: 컴파일 에러 0. 시험 cue 두 개(바탕음 1, 사건 1)로 플레이 → 로그 `SOUND play <file> cut=<id> at=<t>`가 예정 초 ±0.1에 찍힘, 다음 컷 바탕음 음량 0으로 내려감.

### Task 2: 타임라인 페이지 빌더
**Files:** Create `Tools/build_sound_timeline.py` → `Art/Audio/timeline/sound_timeline.html`.
- [ ] 빌더가 넣는 것: `FLOW`(flow.json), `DUR`(play/*.mp4 길이, ffprobe), `FILES`(Assets/_Project/Audio · Art/Audio 아래 wav/mp3/ogg, 상대 경로 · 길이), `CUES`(지금 sound_cues.json).
- [ ] 페이지: 경로 고르기(마트 생각 · 꼬리, 캠핑 생각 · 꼬리 → 엔딩 자동, conti_play의 withRet 규칙) → 컷 블록 타임라인(영상 길이 + 대사 멈춤 hold + 생각 고르기 3초) · 대사 · 생각 표시 → 영상 이어 재생(`../../Video/play/<컷>.mp4`) · 재생 막대 · 클릭으로 건너뛰기 → 소리 목록(검색 · 듣기) → 사건 줄에 끌어 놓기(컷 + 초 저장, 끌어 옮기기, 음량 · 페이드 · 이음새 칸, 지우기) → 바탕음 줄(바탕음 고르고 컷 블록을 끌어 칠하기/지우기) → 함께 재생 → localStorage 자동 저장 · 내보내기 `sound_cues.json` · 불러오기.
- [ ] 확인: Node로 페이지 스크립트의 경로 함수만 떼어 돌려 모든 마트 · 캠핑 선택 조합에서 컷이 전부 `DUR`에 있는지(없는 컷 0). 브라우저로 열어 첫 화면 캡처는 사용자가 봄.

### Task 3: 문서 · 넘겨주기
**Files:** `Docs/COLLAB.md`(팀원 사용법), `Docs/DESIGN_LOG.md` 한 줄, `Docs/SOUND_LIST.md` 맨 위에 페이지 위치.
- [ ] 팀원 사용법: 페이지 여는 법 · 놓는 법 · 내보낸 파일을 사용자에게 → Claude가 `Assets/_Project/Data/sound_cues.json`에 넣고 플레이 로그로 확인.
