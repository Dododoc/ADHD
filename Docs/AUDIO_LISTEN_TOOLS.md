# 소리 듣기 도구 (12/14 설치)

Claude는 소리를 직접 들을 수 없다. 대신 아래 도구로 **무슨 소리인지(말 · 태그) · 얼마나 큰지(숫자) · 언제 나는지(시각) · 어떻게 생겼는지(그림)** 를 얻어서 판단한다.
취향(이 소리가 이 장면에 맞는지)은 여전히 사용자가 정한다. Claude는 근거와 후보를 좁혀 준다.

Claude에게는 프로젝트 스킬 `sound-listen`(`.claude/skills/sound-listen/SKILL.md`)이 같은 내용을 명령 위주로 알려 준다.

## 1. 설치된 것

전부 이 PC의 `Tools/audio_env/` 안에 있고 저장소에는 올리지 않는다(그 폴더의 `.gitignore`가 `*`). 다른 PC에서는 2장 순서대로 다시 설치.

| 무엇 | 하는 일 | 크기 · 위치 |
| --- | --- | --- |
| **earshot 1.0.0** (Leonxlnx/earshot, MIT) + `listen, measure, images, mcp` 추가 기능 | 소리 설명(태그 · AudioSet 이름표), 설명과 맞는지 점수, 후보 순위, 긴 녹음에서 쓸 구간 찾기, LUFS · 트루 피크 · 길이 측정, 시간별 사건 표, 그림(스펙트로그램 · 음량 · 영상 프레임), A/B 비교. 효과음 만들기(`make`)도 된다 | venv `Tools/audio_env/venv/` (torch CPU 포함 1.3 GB), 소스 `Tools/audio_env/src/earshot/` (v1.0.0 태그) |
| earshot 듣기 모델 2개: CLAP `laion/larger_clap_general`(Apache-2.0), AST `MIT/ast-finetuned-audioset-10-10-0.4593`(BSD-3) | 위의 '듣기' 기능의 귀 | `Tools/audio_env/earshot_home/` (1.1 GB) |
| 캡션 모델 `wsntxxn/effb2-trm-audiocaps-captioning` (Apache-2.0, 14M 파라미터) | 소리를 영어 한 문장으로 설명 ("food is frying and sizzling") | `Tools/audio_env/models/` (53 MB) |
| `Tools/audio_listen.py` (우리 스크립트, 저장소에 있음) | `caption`: 위 캡션 모델 실행 / `sync`: 영상 사건 프레임 + 소리 그림 한 장, 어긋남을 ms · 프레임으로 / `--mux`: 소리를 얹은 미리보기 mp4 | — |
| MCP 서버 `earshot` (Claude Code **로컬 범위**, 이 프로젝트에서만) | Claude가 `mcp__earshot__describe` 같은 도구로 바로 부름. 모델을 한 번만 읽어서 CLI보다 빠름 | 설정은 `C:\Users\rlarj\.claude.json`의 이 프로젝트 항목 (저장소 `.mcp.json`은 안 건드림) |

**C: 드라이브가 거의 꽉 차 있다(12/14 남은 3.2 GB).** 그래서 모델 캐시 · pip 캐시 · 임시 파일을 모두 D:로 돌렸다. 명령을 칠 때 `EARSHOT_HOME`을 빼먹으면 earshot이 C:에 1.1 GB를 다시 받으려 한다.

## 2. 명령

Git Bash에서 먼저:

```bash
cd D:/Projects/ADHD/ADHD
export EARSHOT_HOME=D:/Projects/ADHD/ADHD/Tools/audio_env/earshot_home PYTHONIOENCODING=utf-8 EARSHOT_THREADS=3
ES=Tools/audio_env/venv/Scripts/earshot.exe
PY=Tools/audio_env/venv/Scripts/python.exe
```

| 알고 싶은 것 | 명령 | 걸리는 시간 (이 PC, CPU) |
| --- | --- | --- |
| 무슨 소리인지 | `$ES describe FILE` | 약 80초 (대부분 모델 읽기) |
| 한 문장 설명 | `$PY Tools/audio_listen.py caption FILE [--seg 2]` | 파일 3개 41초 (모델 읽기 포함) |
| 설명과 맞는지 | `$ES match FILE "meat sizzling on a grill" --alts "rain on a roof" "oil frying"` | 약 35초 |
| 후보 여러 개 순위 | `$ES rank "a car door closing" A.mp3 B.mp3 C.mp3` | 모델 읽기 + 파일당 몇 초 |
| 긴 녹음에서 쓸 구간 | `$ES find FILE "a single car door slam" --top 3` | 20초 파일 약 2분 |
| 음량 · 피크 · 길이 (모델 없음) | `$ES measure FILE` | 30~50초 (라이브러리 읽기, 첫 실행이 가장 느림) |
| 시간별 사건 표 | `$ES timeline FILE [--video V --cues cues.json]` | 20초 파일 약 90초 |
| 그림 한 장 | `$ES sheet FILE -o out.png [--video V]` → Claude가 Read로 그림을 봄 | 60~70초 |
| 두 판 비교 | `$ES ab A.wav B.wav` | 모델 읽기 + 몇 초 |
| 영상 사건 프레임과 맞는지 | `$PY Tools/audio_listen.py sync --video V --audio A --offset S --event T -o sheet.png [--mux preview.mp4]` | 20~30초 |
| 설치 상태 | `$ES doctor` | 즉시 |

- CLI는 부를 때마다 모델을 새로 읽는다(그래서 몇십 초). 여러 번 들을 때는 MCP 도구(`mcp__earshot__*`)가 빠르다.
- earshot 숫자 읽는 법: LUFS · dBTP · ms · Hz는 **측정값이라 믿어도 됨**. 태그의 z는 3 이상이면 "강하게 그 소리", 2.5~3 그럴듯, 2 아래는 아님. AudioSet 이름표(0~1)는 넓은 분류용이고 8 kHz까지만 듣는다.
- 캡션은 AudioCaps 데이터의 말투라 짧고 뭉뚱그린다("a man speaks", "food is frying"). 세부는 earshot 태그 · 그림으로 본다.

### 다른 PC에 다시 설치할 때

```bash
cd D:/Projects/ADHD/ADHD/Tools/audio_env
PY313=/c/Users/rlarj/AppData/Local/Programs/Python/Python313/python.exe   # Git Bash의 python 별칭은 고장
export PIP_CACHE_DIR=$PWD/pip_cache TMP=$PWD/tmp TEMP=$PWD/tmp EARSHOT_HOME=$PWD/earshot_home
$PY313 -m venv venv
venv/Scripts/python.exe -m pip install torch torchaudio --index-url https://download.pytorch.org/whl/cpu
git clone --depth 1 --branch v1.0.0 https://github.com/Leonxlnx/earshot src/earshot
venv/Scripts/python.exe -m pip install "./src/earshot[listen,measure,images,mcp]" einops efficientnet_pytorch
venv/Scripts/earshot.exe doctor --fetch                     # 듣기 모델 1.1 GB
venv/Scripts/python.exe ../audio_listen.py fetch            # 캡션 모델 60 MB
```

MCP 등록(로컬 범위, 한 번):

```bash
claude mcp add earshot --scope local -e EARSHOT_THREADS=3 -e EARSHOT_HOME=D:/Projects/ADHD/ADHD/Tools/audio_env/earshot_home -- D:/Projects/ADHD/ADHD/Tools/audio_env/venv/Scripts/python.exe -m earshot mcp
```

Claude Code를 다시 시작해야 도구가 보인다. 첫 연결이 느리면 `MCP_TIMEOUT=60000`으로 시작한다.

## 3. 소리 하나를 컷에 맞춰 다듬는 순서

예: 정육 코너 "카트에 고기 팩을 툭 넣는 소리"(C-05)를 M1-2 컷 2.1초에 맞춘다. 결과는 `Art/Audio/work/<번호>/`에 새 파일로 만들고 원본은 그대로 둔다.

| 단계 | 하는 일 | 왜 도움이 되나 | 비용 · 시간 |
| --- | --- | --- | --- |
| 1. 후보 줄 세우기 | `$ES rank "a plastic-wrapped meat pack dropped into a metal shopping cart" C-05/*.mp3` + 후보마다 `caption` | 사용자가 다 들어 보기 전에 엉뚱한 후보(잡음, 다른 소리)를 빼고 1~2개만 들려 줌 | 무료, 1~2분 |
| 2. 쓸 구간 찾기 | `$ES find FILE "a single soft thud" --top 3` → 시작 · 끝 초 | 긴 녹음에서 사건 하나만 잘라 낼 자리를 숫자로 받음 | 무료, 1~2분 |
| 3. 자르기 · 페이드 | `ffmpeg -i in.wav -ss 1.20 -t 0.60 -af "afade=t=in:d=0.005,afade=t=out:st=0.50:d=0.10" cut.wav` | 앞 5 ms 페이드인은 '딸깍' 잡음을 막고, 뒤 페이드아웃은 꼬리가 뚝 끊기지 않게 함 | 무료, 즉시 |
| 4. 앞 무음 없애기 | `ffmpeg -i cut.wav -af "silenceremove=start_periods=1:start_threshold=-50dB" tight.wav` | 소리가 파일 0초에서 바로 시작해야 Unity에서 '몇 초에 재생'이 그대로 맞음 | 무료, 즉시 |
| 5. 음량 맞추기 | `$ES measure tight.wav`로 잰 뒤 `ffmpeg -i tight.wav -af loudnorm=I=-20:TP=-3:LRA=7:print_format=summary out.wav` (짧은 소리는 `volume=+4dB`처럼 직접) | 바탕음(A-02 마트 루프 등)과 사건 소리 사이 크기 차이를 숫자로 일정하게. 기준 숫자는 아래 메모 | 무료, 즉시 |
| 6. 영상에 맞는지 | `$PY Tools/audio_listen.py sync --video Art/Video/play/M1-2.mp4 --audio out.wav --offset 2.05 --event 2.10 -o sync.png --mux sync_preview.mp4` | 소리 시작(onset)과 사건 프레임 차이를 ms · 프레임으로 알려 주고, 그림 한 장에 프레임과 파형을 나란히 그림. ±1프레임(24fps면 ±42 ms) 안이면 맞음 | 무료, 30초 |
| 7. 다시 듣기 | `$ES describe out.wav` + `caption` + `$ES sheet out.wav -o out_sheet.png` | 잘라 내고 줄인 뒤에도 원하는 소리로 들리는지(태그가 바뀌지 않았는지) 확인 | 무료, 1분 |
| 8. 사용자 확인 | `sync_preview.mp4`를 열어 사용자가 들어 봄 → 메모를 `sound_review.html`에 | 마지막 판단은 사람 귀 | 사용자 1분 |

**음량 기준(제안, 아직 결정 아님)**: 바탕음 루프 -28 ~ -24 LUFS, 사건 소리는 순간 최대가 바탕음보다 6~10 dB 위, 전체 트루 피크 -1 dBTP 아래. 전시 공간 스피커에서 한 번 들어 보고 정한 뒤 `DESIGN_LOG.md`에 적는다.

**시간이 어긋났을 때**: `sync`가 "+80 ms late"라고 하면 소리를 80 ms 앞당긴다(Unity에서 재생 시각을 0.08초 빼거나, `--offset`을 그만큼 줄여 다시 확인).

## 4. 시험 결과 (12/14)

결과 파일은 모두 `Art/Audio/work/listen_demo_1214/`. **이 결과는 모델이 들은 것이고 사람이 들은 것이 아니다.**

**① 차 문 열고 닫기** `candidates/freesound/556689_car-door-open-and-close-wav_preview-hq.mp3` (B-09 후보)
- 캡션: "a door is opened and closed" / 뒤 절반 "a car door is opened and closed"
- earshot 태그: a door slam z +3.2(강함), AudioSet Door 0.37
- 숫자: 3.99초, -16.3 LUFS, **트루 피크 +0.1 dBTP(넘침, 1샘플 클리핑)**, 0.95초부터 2.4초 동안 완전 무음(디지털 무음 41%)
- 시간: 문 여는 소리 0.70초, 닫는 소리 3.38초 (둘 다 바탕보다 30 dB 이상 튐)
- 쓸 때: 두 사건이 무음으로 떨어져 있어 '내리는' 장면에는 0.6~1.0초 부분만 잘라 쓰면 됨. 쓰기 전에 -1 dBTP 아래로 줄여야 함
- 그림: `sheet_556689.png`, `556689_car-door-open-and-close-wav_previ_ffspec.png`

**② 고기 지글지글** `candidates/freesound/783813_meat-sizzling_preview-hq.mp3` (A-09 후보)
- 캡션: 2.5초씩 나누면 0~10초는 "food sizzles in a pan", 전체 한 번에는 "rain falls onto a hard surface"
- earshot 태그: heavy rain z +3.4가 1위, AudioSet은 Frying (food) 0.41 · Rain on surface 0.34
- match "meat sizzling on a hot grill" → strong (z +4.8, 322개 설명 중 1위), 다른 후보와 고르게 하면 "oil frying in a pan" 95%
- 숫자: 13.04초, -24.7 LUFS, 트루 피크 -1.2 dBTP, 밝기 7.8 kHz(고음이 많음)
- **발견**: 귀(모델)에는 지글지글과 빗소리가 반반으로 들린다. 화면에 고기가 보이면 괜찮겠지만, 화로대 불(A-08) · 밤 바람과 겹치면 "비 오는 캠핑장"으로 들릴 수 있음 → 사용자가 섞어서 들어 볼 것. 고음(8 kHz 위)을 조금 줄이면 비 느낌이 줄어드는지 시험해 볼 만함
- 그림: `783813_meat-sizzling_preview-hq_ffspec.png`

**③ 드리미나 소리** `candidates/dreamina/M1-3w+K0b-1_dm25draft_v1.wav` (정육 코너 M1-3w 0~5초 + 전화 컷 K0b-1 5~19.5초)
- 캡션(2.5초씩): 0초 "digital beeping with people speaking in the distance", 5초 "rustling and clanking", 7.5초 "a machine beeps several times nearby", 12.5초 "typing on a computer keyboard"
- earshot 구간: 0~5.65초 "음악 같음(glockenspiel), AST music 0.41", 5.65초~ "office ambience"(사무실 같은 실내 바탕)
- 숫자: -30.0 LUFS, 트루 피크 -12.2 dBTP, LRA 11.7 LU, 13 kHz 위가 비어 있음(생성 소리의 특징, 위가 막힌 소리)
- **발견 1**: 가장 큰 소리는 12.9~13.4초의 낮은 '웅—' (약 150 Hz, 다른 곳보다 15 dB 큼). `find "a phone vibrating"` → 11.65~14.98초 z +3.5(강함). K0b-1 안에서는 약 7.9~8.4초, 폰이 다 올라오는 8.7초 바로 앞이다. **폰 진동처럼 들릴 가능성이 큼** → 벨(D-05) 대신 쓸 수 있는지 사용자가 들어 볼 것
- **발견 2(싱크 시험)**: 손이 카트 손잡이를 잡는 프레임 4.70초(60fps 기준 282프레임)에 대해 '툭' 소리 시작이 4.690초 → **-10 ms(-0.6프레임), 맞음**
- 그림 · 영상: `sheet_M1-3w+K0b-1.png`(earshot, 영상 프레임 포함), `M1-3w+K0b-1_sync_overview.png`(20초 전체), `M1-3w_grip_sync.png`(4.7초 확대), `M1-3w_grip_preview.mp4`(소리를 얹은 미리보기), `M1-3w+K0b-1_dm25draft_v1_ffspec.png`
- 주의: earshot `sheet --video`의 "sync 61 cuts" 줄은 의미 없음. 1인칭으로 계속 움직이는 화면을 컷 바뀜으로 잘못 잡는다. 우리 영상에서는 `--cues`(사건 시각 목록)를 주거나 `audio_listen.py sync`를 쓴다

## 5. 설치하지 않은 것 (필요하면 나중에)

| 도구 | 무엇 | 안 넣은 이유 |
| --- | --- | --- |
| faster-whisper (SYSTRAN, MIT) | 말소리를 글자로 + 단어마다 시각 | 대사는 따로 녹음하고 시각은 `flow.json`에 있음. 대사 녹음이 들어오면 "대사가 몇 초에 시작하는지" 확인용으로 쓸 만함. CPU int8 `small` 모델 약 0.5 GB · RAM 1.5 GB |
| Gemini 오디오 이해 (earshot `llm` 명령) | 큰 언어 모델이 소리를 듣고 길게 비평 | **API 키 · 업로드 필요**. 키는 파일에 넣지 않는다. 쓰려면 사용자가 키를 환경 변수로 주고 업로드에 동의해야 함 |
| audio-analyzer-rs (MIT, Rust MCP) | LUFS · 스펙트럼 · 리듬 숫자 | earshot `measure`와 겹침. 그림이 없음 |
| audio-analysis-mcp (라이선스 표시 없음) | librosa 그림 MCP | 라이선스가 없고 별이 적음. earshot `sheet` + 우리 `sync`로 충분 |
| pyloudnorm (MIT) | 파이썬 LUFS 측정 | earshot `measure`와 ffmpeg `ebur128`이 같은 일을 함 |
| Qwen2-Audio · Audio Flamingo 같은 큰 오디오 언어 모델 | 자세한 자연어 설명 | 수십억 파라미터라 GPU 없는 이 PC에서 너무 느리고 수 GB |
| earshot Claude Code 플러그인 (`/plugin install earshot@earshot`) | 같은 MCP + 스킬 + `/earshot:make` 명령 | 플러그인은 PATH의 `earshot`를 부르는데 우리 것은 venv 안이라 MCP를 직접 등록함. 효과음을 earshot으로 '만들' 생각이면 그때 설치 |
