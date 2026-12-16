# GPT에게 줄 작업 요청 (12/17) — 위 화면 생각 문구 + 엔딩 질문 연출

> 팀원 PC에서 GPT(코덱스 등)에게 **아래 "붙여 넣을 글" 전체**를 그대로 주면 돼요.
> 사람이 읽을 요약: ① 정해진 생각 문구 118줄을 넣고 ② 영상이 가운데라 위·아래·왼쪽·오른쪽에 띄우고 ③ 생각이 한꺼번에 몰리지 않게 입자를 조절하고 ④ 꼭 읽혀야 하는 생각은 더 또렷하게 ⑤ 마지막 질문이 일기장에 새겨진 뒤 가운데 영상이 사라지고, 질문이 화면 가운데로 옮겨 가 입자로 흩어지는 연출.
> 소리는 Claude 쪽(다른 PC)에서 하고 있으니 소리 파일 · `sound_cues.json`은 건드리지 않게 했어요.

---

## 붙여 넣을 글

너는 Unity 6000.6.8f1 프로젝트 `ADHD`(졸업 전시)에서 일하는 개발자다. 저장소 루트는 이 폴더다. 전시는 12/18 오전이라 **작고 되돌릴 수 있게** 고친다. 모든 설명 · 커밋 메시지는 한국어로 쓴다.

### 0. 먼저 읽을 것
- `CLAUDE.md` (폴더 규칙, `.meta` 직접 지우지 않기, `Library/` · `Temp/` 건드리지 않기)
- `Docs/UPPER_THOUGHTS_ALL_1216.md` — 넣을 생각 문구 표 (사용자 승인본)
- `Art/Review/thoughts_1216/thoughts.json` — 같은 내용의 데이터. **이 파일이 기준**이다.
- 그리는 코드: `Assets/_Project/FlowFinalOriginal/Artwork/OriginalMediaArtFlowThoughts.cs` (`TickFlowThoughts` · `FlowPlace` · `PaintFlowThoughts`)
- 데이터 만드는 코드: `Tools/build_flow.py` (`UPPER_THOUGHTS`, `THOUGHT_TEXT_SET`, `THOUGHT_UPPER_TEXT_1216`) → `Assets/_Project/Data/flow.json`의 `upper_thoughts`
- 가운데 영상 배치: `Assets/_Project/FlowFinalOriginal/Artwork/FilmAperture.cs` (`Centred`, `Layout`)
- 엔딩 일기장: `Assets/_Project/Scripts/Flow/LowerScreenDiary.cs` (`DiaryInk`, `DiaryQuestionRise`), 위 화면 질문: `Assets/_Project/FlowFinalOriginal/Artwork/CampChapter.cs` (`RiseQuestion`, `PaintAsides`의 question 부분, `QuestionHold` · `QuestionScatter`), 연결: `OriginalMediaArtFlow.cs`의 `lower.DiaryQuestionRise += q => camp?.RiseQuestion(q);`

### 1. 건드리지 말 것
- 소리: `Assets/_Project/Data/sound_cues.json`, `Assets/_Project/Audio/**`, `Art/Audio/**`, `Tools/team_sound_1216.py`, `Tools/voice_*.py` — 다른 PC에서 동시에 고치고 있다. 충돌 난다.
- 영상: `Art/Video/**`, `Art/Video/play_sources.json`
- `thoughts.json`의 문구 · 초 · 자리는 사용자가 승인한 것이다. **글자를 바꾸지 않는다** (쉼표 · 마침표를 다시 넣지 않는다).

### 2. 할 일 A — 생각 문구 넣기 (데이터)
1. `Tools/build_flow.py`에 스위치 `THOUGHT_SOURCE = "all1217"`를 만든다. `"all1217"`이면 `upper_thoughts`를 `Art/Review/thoughts_1216/thoughts.json`으로 **통째로 만든다**. `"before"`면 지금 방식(UPPER_THOUGHTS + THOUGHT_UPPER_TEXT_1216) 그대로. (되돌리기용)
2. 변환 규칙 (sections → rows):
   - 한 줄(`row`)의 `cuts` 각각에 같은 생각을 넣는다.
   - `t`가 `"5.4 · 6.5 · 6.1"`처럼 문자열이면 `cuts` 순서대로 그 초를 쓴다. 숫자면 모든 컷에 같은 초.
   - `text`의 `" / "`는 줄바꿈 `\n`으로.
   - 내보낼 필드: `t`(초), `dur`, `text`, `pos`(`"top" | "bottom" | "left" | "right"` ← 위 · 아래 · 왼쪽 · 오른쪽), `must`(true/없음), `chain`(true/없음), `only_result`(true/없음).
   - `dur` 기본 2.4초, `must`면 `max(3.0, 글자수 × 0.18)`초, `chain`의 앞 생각은 그대로.
   - 한 컷 안 생각은 `t` 순서로 정렬.
3. `python Tools/build_flow.py`를 돌려 `flow.json`을 다시 만든다. 바뀐 칸이 `upper_thoughts`뿐인지 `git diff --stat`과 내용으로 확인한다 (다른 키가 바뀌면 멈추고 보고).

### 3. 할 일 B — 사방에 띄우기 (`OriginalMediaArtFlowThoughts.cs`)
- 아래 영상이 화면 가운데(`FilmScreen.Centred`)에 있을 때, 영상 사각형 바깥의 빈 곳에 띄운다.
  - `top`: 영상 위 빈 곳의 가운데 (가로 = 영상 가운데, 세로 = 화면 위 끝과 영상 위 끝의 가운데)
  - `bottom`: 영상 아래 빈 곳의 가운데
  - `left` / `right`: 영상 옆 빈 곳의 가운데 (세로 = 영상 세로 가운데에서 살짝 위 0.42)
  - 옆자리는 폭이 좁으니 한 줄 최대 폭을 그 빈 곳 폭의 80%로 줄인다. 글자 크기는 같게.
  - 글이 화면 밖 · 영상 위로 넘으면 안쪽으로 밀어 넣는다.
- `Centred`가 아닐 때(예전 배치)는 지금 방식(`FlowPlace`의 bl/br/tl/tr)으로 둔다. 예전 값(`"bl"` 등)도 계속 읽힌다.
- 지금 코드의 `if(lower && lower.Centred) at.y=at.y>.5f ? 1.90f : .10f;` 같은 임시 처리는 새 배치로 대신한다.
- `only_result: true`인 생각은 `Phase`가 `"mart/approach"` · `"camp/approach"`일 때 띄우지 않는다 (같은 영상이 고르기 전 다가가는 장면으로도 쓰이기 때문). 지금처럼 `Phase`가 `.../choose`일 때는 아무 생각도 안 띄운다.

### 4. 할 일 C — 입자 조절 (한꺼번에 몰리지 않게)
사용자 말: "연속으로 생각이 확 동시에 여러 개가 떠오르면 정신없으니 입자를 잘 조절해야 해. 꼭 봐야 하는 생각은 입자를 잘 조절했으면."
- **한 번에 하나**: 흐르는 생각은 화면에 동시에 하나만 모인다(형체가 생기는 중 · 또렷한 중). 앞 생각이 흩어지기 시작한 뒤에만 다음 생각의 입자가 모이기 시작한다.
- **기다리기**: 다음 생각이 왔는데 앞 생각이 아직 또렷하면, 앞 생각이 최소 1.2초 읽힌 뒤 흩어지게 하고 그다음 띄운다. 1.5초 넘게 밀리면 그 생각은 버린다 (단 `must`는 버리지 않고, 앞 생각이 `must`가 아니면 앞 생각을 0.3초 만에 흩어지게 하고 바로 띄운다).
- **chain**: `chain: true`인 생각은 바로 앞 생각을 이어받는다 — 앞 생각을 0.3초 만에 흩어 보내고 곧바로 모인다 (예: "저쪽인가…?" → "아니 이쪽?", "어? 마시멜로다" → "맛있겠다…").
- **사이 띄우기**: 앞 생각이 다 사라진 뒤 다음 생각까지 최소 0.4초.
- **입자 수**: 보통 생각은 지금보다 입자 수 · 흔들림을 70%로 줄이고 모이는 시간 0.47초 그대로. `must`는 글자 1.2배, 불투명도 0.74 → 0.9, 흔들림(flicker) 절반, 모이는 시간 0.6초(천천히 또렷하게), 머무는 동안 주변 바탕 입자를 20% 어둡게.
- **컷이 바뀌면**: 기다리던 생각 중 지난 컷의 것은 버린다 (`must` 포함). 이미 떠 있는 생각은 남은 시간대로 자연스럽게 흩어진다.
- 이 규칙은 `[SerializeField]` 값(`oneAtATime`, `minReadSeconds=1.2`, `maxDelaySeconds=1.5`, `gapSeconds=0.4`, `normalParticleScale=0.7`, `mustScale=1.2`)으로 두고 끌 수 있게 한다.

### 5. 할 일 D — 엔딩: 질문이 일기장에 새겨지고 → 영상이 사라지고 → 질문이 옮겨 가 입자로 흩어짐
지금: 일기장(가운데 아래 영상 자리)에 질문이 잉크처럼 써지고(`DiaryInk`), 종이에서 5% 떠오르며 흐려지고, 위 화면 `CampChapter.RiseQuestion`이 같은 질문을 (0.5, 0.26)에 새로 그려 5초 머문 뒤 1.6초에 흩어진다. 두 글이 따로 놀아 "옮겨 간다"는 느낌이 없다.

바꿀 연출 (스위치 `questionStage1217 = true`, false면 지금 그대로):
1. **새김 (0 → 2.4초)**: 일기장 마지막 줄 아래에 질문이 앞 글자부터 펜으로 눌러 쓰듯 나타난다 (지금 잉크 번짐 그대로, 마지막에 글자가 아주 살짝 진해짐). 다 써지면 1.2초 그대로 둔다.
2. **영상이 사라짐 (2.4 → 4.0초)**: 가운데 영상(일기장 화면 전체)이 어두워지며 사라진다. 영상 테두리부터 안쪽으로 1.2초 동안 페이드(가장자리가 먼저), 질문 글자만 밝게 남는다. 사라진 자리는 생각 공간 배경이 그대로 보인다.
3. **옮겨 감 (4.0 → 6.0초)**: 질문의 화면상 사각형(일기장 위 위치 · 크기)을 위 화면 좌표로 바꿔 `RiseQuestion(text, fromRect)`로 넘긴다. 위 화면은 **그 자리 그 크기에서** 같은 글을 이어받아 그리고(글자 위치가 튀지 않게, 아래쪽 UI 글자는 0.3초 동안 겹쳐 사라짐), 2초 동안 부드럽게(ease in-out) 화면 전체의 가운데보다 조금 위(세로 0.42)로 옮기며 지금 질문 크기(56)로 커진다.
4. **머묾 (6.0 → 11.0초)**: 5초 동안 또렷하게. 글자가 아주 천천히 숨 쉬듯(크기 ±1%). 다른 흐르는 생각은 안 띄우고, 생각 공간 바탕 입자는 느려진다(속도 50%).
5. **흩어짐 (11.0 → 13.5초)**: 마지막 글자부터 앞으로 차례대로 입자로 풀려 위쪽과 바깥으로 천천히 흩날리며 생각 공간의 바탕 입자에 섞인다. 다 흩어진 뒤 2초 빈 화면 → 지금처럼 처음 화면으로.
- 소리 시점: 지금 있는 `CutMarker(diaryClip, "question_rise")`는 3번 시작에 두고, 5번 시작에 `CutMarker(diaryClip, "question_scatter")`를 하나 더 낸다 (소리는 다른 PC에서 붙인다).
- 시간 값은 모두 `[SerializeField]`로.

### 6. 확인 (완료 기준)
1. 컴파일 에러 0 (`unity command console status --project-path <이 폴더>` 또는 에디터 콘솔).
2. `FlowFinal` 씬 플레이 모드에서 직접 본다. 빠르게 보려면 점검 모드 녹화를 쓴다: `Art/Review/check_1215/_job.json`에 `{"steps":[{"kind":"cut","cut":"K0a-1","rec":12,"name":"t_k0a1"}]}`처럼 적고 플레이 → 파일이 사라지면 `Art/Review/check_1215/clips/`에 영상이 생긴다 (소리는 안 담김).
   - 볼 장면: 마트 첫 통로(S1-1, 생각 둘), 고기 고르기(M1-1 → M1-2 → M1-3, 생각이 연달아 옴 → 하나씩 나오는지), 폰 통화 걷기(K0a-1, "어? 벌써 시간이…"가 폰이 들어올 때), 탄 고기(T-1b → T-3, `must` + `chain`), 두리번(E2-2, chain), 마시멜로(E6-1 → E6-2), 엔딩 질문 전체.
   - 옆자리(left/right) 생각이 영상이나 화면 밖에 겹치지 않는지.
3. 보고: 고친 파일, 녹화한 장면과 본 것, 남은 문제. `Docs/DESIGN_LOG.md`에 한 줄, `Docs/REVERT_1216.md`에 스위치 되돌리는 법 한 줄씩.
4. 커밋은 작게 나눈다 (A 데이터 / B·C 생각 그리기 / D 엔딩). 푸시 전에 `git pull`로 다른 PC 작업을 먼저 합친다 — `sound_cues.json` 등 소리 파일이 바뀌어 들어오는 건 정상이다.
