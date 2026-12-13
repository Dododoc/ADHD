---
name: sound-listen
description: 효과음 · 바탕음을 Claude가 직접 '들어서' 판단할 때 쓰는 도구와 순서 (earshot + 캡션 + 영상 싱크 그림). 소리 후보 고르기, "이 소리 뭐야 / 어때", 음량 맞추기, 자르기 · 페이드, 소리 시작이 영상의 사건 프레임에 맞는지 확인, 사용자 메모(sound_review)를 받아 소리를 하나씩 다듬을 때 사용. 소리에 대해 말하기 전에 먼저 쓴다.
---

# 소리 듣기 (12/14 설치)

자세한 설명 · 시간 · 비용: `Docs/AUDIO_LISTEN_TOOLS.md`. 여기는 명령만.

## 경로 (이 PC에만 있음, 저장소에 안 올림)
- 파이썬: `D:/Projects/ADHD/ADHD/Tools/audio_env/venv/Scripts/python.exe` (아래에서 `PY`)
- earshot CLI: `D:/Projects/ADHD/ADHD/Tools/audio_env/venv/Scripts/earshot.exe` (아래에서 `ES`)
- 모델 캐시: 환경 변수 `EARSHOT_HOME=D:/Projects/ADHD/ADHD/Tools/audio_env/earshot_home` 를 **꼭** 붙인다
  (안 붙이면 C:에 2.2 GB를 다시 받는다. C: 남은 공간이 적다)
- 명령 앞에: `export EARSHOT_HOME=D:/Projects/ADHD/ADHD/Tools/audio_env/earshot_home PYTHONIOENCODING=utf-8 EARSHOT_THREADS=3`
- MCP 서버 `earshot`(로컬 범위)가 켜져 있으면 `mcp__earshot__*` 도구가 더 빠르다 (모델을 한 번만 읽음)

## 무엇을 어떤 명령으로
| 알고 싶은 것 | 명령 |
| --- | --- |
| 무슨 소리인지 (태그 · AudioSet · 측정) | `ES describe FILE` |
| 한 문장 설명 | `PY Tools/audio_listen.py caption FILE [--seg 2]` |
| 설명과 맞는지 | `ES match FILE "meat sizzling on a grill" --alts "rain on a roof" "frying oil"` |
| 후보 여러 개 순위 | `ES rank "a car door closing" A.mp3 B.mp3 C.mp3` |
| 긴 녹음에서 쓸 구간 | `ES find FILE "a single car door slam" --top 3` |
| 음량 · 피크 · 길이 (모델 없음) | `ES measure FILE` |
| 시간별 사건 · 그림 | `ES timeline FILE` / `ES sheet FILE -o out.png` 후 Read로 그림을 본다 |
| 두 판 비교 | `ES ab A.wav B.wav` |
| 영상 사건 프레임과 맞는지 | `PY Tools/audio_listen.py sync --video V --audio A --offset S --event T -o sheet.png [--mux preview.mp4]` |

## 규칙
- 결과물 · 그림은 `Art/Audio/work/<번호>/` 에 새 파일로. 원본(`candidates`, `freesound`)은 덮어쓰지 않는다.
- 숫자(LUFS, ms, 프레임)는 믿고, 태그 · z · 캡션은 "들린 것 같은 것"으로 말한다. 취향 · 이야기에 맞는지는 사용자가 정한다.
- 미리듣기 mp4는 yuv420p. 사용자에게 들려 줄 때는 파일을 열어 준다.
- 캡션 모델은 영어 AudioCaps 말투("food is frying")라 짧고 뭉뚱그려 말한다. 세부는 earshot 태그와 그림으로.
