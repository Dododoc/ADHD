# 같이 작업할 때 충돌 피하기 (12/8)

위 화면 미디어아트는 팀원이 맡고 있고, 아래 화면 · 영상 · 흐름 데이터는 이쪽(사용자와 Claude 세션들)이 맡는다.
같은 파일을 동시에 고치지 않는 것이 충돌을 피하는 가장 확실한 방법이다.

## 누가 어떤 파일을 고치나

| 담당 | 파일 · 폴더 |
|---|---|
| **팀원 (위 화면 미디어아트)** | `Assets/_Project/Art/UpperProjection/` 전부 (`OriginalMediaArtFlow.cs`, `OriginalMediaArtRig.prefab`, 셰이더 · 재질 포함), `Scenes/UpperProjection.unity`, `Scenes/FlowFinal.unity`, `Docs/MEDIA_ART_*`, `Docs/UPPER_PROJECTION_WORKSPACE.md` |
| **이쪽 (아래 화면 · 흐름 · 영상)** | `Assets/_Project/Scripts/` (`LowerScreen.cs`, `FlowRunner.cs`, `ContiLibrary.cs`, `Thought/`), `Assets/_Project/Data/`, `Assets/_Project/Audio/`, `Tools/`, `Art/` (Blender · 렌더 · 영상), 나머지 `Docs/` |
| **같이 쓰는 것 (고치기 전에 말하기)** | `Scenes/FlowPrototype.unity` (위아래를 합친 확인용 씬), `ProjectSettings/`, `Packages/`, `Docs/DESIGN_LOG.md` (자기 줄만 더하기) |

- 상대 담당 파일은 **꼭 필요할 때만, 몇 줄만** 고치고 아래 "상대 파일을 고친 기록"에 적는다. 파일을 통째로 바꾸거나 지우지 않는다.
- 씬(`.unity`)과 프리팹(`.prefab`)은 git이 잘 합치지 못한다. 담당이 아닌 씬 · 프리팹은 **저장하지 않는다** (Play 중 바꾼 값은 저장되지 않으니 확인만은 괜찮다).

## 작업 순서

1. 시작 전에 `git pull` (이쪽은 Claude에게 "pull 해줘").
2. 작게 나눠 커밋하고 **자주 push** 한다. 오래 쌓아 두면 합칠 것이 커진다.
3. 상대 담당 파일을 고쳤으면 push한 뒤 상대에게 알린다.
4. 충돌이 나면 상대 담당 파일은 상대 쪽 내용을 기준으로 하고, 이쪽 변경은 다시 얹는다.

## 팀원에게 부탁 — 마지막 질문을 위 화면으로 (12/14)

엔딩 뒤 일기장(아래 화면)에서 마지막 질문 「타인의 행동은 보지만, 그 속의 과정을 생각해 본 적이 있나요?」가 손글씨로 적힌 뒤, **종이에서 살짝 떠오르며 흩어진다** (`LowerScreenDiary.cs`). 질문이 위 화면 미디어아트로 떠올라 이어지는 부분은 팀원이 미디어아트 미감에 맞게 만들어 주세요 (사용자 결정: 팀원에게 맡김).

- **받는 곳**: `lower.DiaryQuestionRise += (string question) => { ... };` — 아래 화면 질문이 떠오르기 시작하는 순간 한 번 불림 (글 = flow.json `diary.question`). 아래 화면은 이때부터 2.2초에 걸쳐 흩어짐.
- 같은 순간 `CutMarker("D-0r", "question_rise")`도 불림 (소리 시점용).
- 지금 `OriginalMediaArtFlow.PlayEnding()`은 `yield return lower.Diary(lines, …, question)`을 그대로 부르면 됨 — 바꿀 것 없음. 위 화면이 이벤트를 안 받아도 아래 화면은 혼자 끝남.
- 이쪽은 `OriginalMediaArtFlow.cs`를 고치지 않았음.

## 상대 파일을 고친 기록

| 날짜 | 파일 | 무엇을 · 왜 | 되돌리려면 |
|---|---|---|---|
| 12/16 | 위 화면 작업에서 `Scripts/Ops/ExhibitInputGuard.cs` · `OperatorScreen.cs` 연결 | 기본 운영 키 유지. `-branchkeys`로 시작했을 때만 마트·캠핑 선택 키 허용 및 운영 화면에 안내. 입력 모드는 FlowFinal이 실제로 쓰는 `FlowFinalOriginal.FlowRehearsal.UsingEyes`를 읽음. [단축키표](MEDIA_ART_FLOWFINAL_KEYS.html) | 기본 실행은 옵션을 빼면 됨. 연결을 제거하려면 두 파일의 해당 변경만 되돌리기 |
| 12/16 | `FlowFinalOriginal/Artwork/` MarketThoughtChat.cs `Answer(i)`는 늘 화면 속 물건(NoSurveyAnswer) · MarketLettering.cs `A()`의 "치약/파워레인저" 대체 경로 지움 — 밖에서 하는 글 설문 답이 위 화면 문구에 들어갈 길을 막음 (사용자 결정). 여는 장면 풍경 질문(MindSpaceSurvey)은 인터랙션을 익히는 부분이라 그대로 (한때 뺐다가 사용자 말로 되돌림, 팀원 파일 원래대로) | 두 줄 되돌리기 |
| 12/15 | `FlowFinalOriginal/Artwork/` OriginalMediaArtFlow.cs (Update에 `TickFlowThoughts();` 한 줄) · OriginalMediaArtFlowLowerLink.cs (OnGUI에 `PaintFlowThoughts();` 한 줄) + 새 파일 OriginalMediaArtFlowThoughts.cs (UpperProjectionParticles에 글자판 · 카메라 읽기 속성 2개를 partial로) | 테스트 관객이 이야기를 못 따라와서, 평소 재생 중 위 화면에 흐르는 속생각(flow.json `upper_thoughts`, Tools/build_flow.py UPPER_THOUGHTS)을 짧은 생각과 같은 모양으로 띄움. 기존 ShowAside 짧은 생각은 그대로. 문구 Docs/UPPER_FLOW_THOUGHTS_1215.md | 두 줄을 지우고 새 파일 삭제 |
| 12/15 | `Art/UpperProjection/` MarketLettering · CampThoughts · CampChapter · OriginalMediaArtFlow · UpperProjectionParticles · UpperProjectionCompanionSignals · UpperProjectionDotsMarketChat.shader (+ 내 `Scripts/Flow/LowerScreenSound.cs` PlaySfxNow) | 12/15부터 위 화면 미디어아트 글은 사용자(담당자)가 맡음. Docs/UPPER_TEXT_DESIGN.md대로 문구 수정 · 끼어들기 한 바퀴 · 끼어들기 소리 이벤트 · 짧은 생각(ShowAside) · 일기 질문(RiseQuestion) · 캔맥주 → m_cute. 전시 씬 FlowFinal은 `FlowFinalOriginal/Artwork/` 사본을 써서 같은 내용을 그쪽에도 넣음: MarketLettering · CampChapter · OriginalMediaArtFlow · UpperProjectionParticles(UpdatePassingThought 한 줄) · UpperProjectionCompanionSignals. 캠핑 글(CampThoughts.cs)은 두 쪽이 같이 씀. Art/UpperProjection 쪽은 시험용으로 둠 | 백업 D:/ClaudeCode/tmp/claude/s/553316669509/scratchpad/upper1215/ 또는 git checkout |
| 12/8 | `Art/UpperProjection/OriginalMediaArtFlow.cs` | 아래 화면 대사 자막(`lower.SetLines`), 엔딩 뒤 일기장, 마트 꼬리의 `cart`를 먼저 쓰기 (m_plenty 고기 두 팩). 합치기에서 방향키는 팀원 것을 씀 | 해당 줄 삭제 |
| 12/8 | `Art/UpperProjection/MarketThoughtChat.cs` | 체험 전 설문 없앰 (사용자 결정): `surveyEnabled` 스위치(기본 꺼짐). 꺼져 있으면 입력 창 없이 바로 시작하고, 답 자리에 화면 속 물건(과자 1+1 · 어릴 때 갖고 놀던 블록 · 고양이 캔맥주 · 별 보기)이 들어감. 원래 설문 코드는 그대로 | 인스펙터에서 `surveyEnabled` 켜기 |
| 12/8 | `Art/UpperProjection/MarketLettering.cs` | 문구 두 곳: "세일하네?" → "행사하네?", "맥주 사면 ○○ 보냉백" → "고양이 보냉백" (flow.json 문구와 맞춤) | 두 줄 되돌리기 |
| 12/8 밤 | `Art/UpperProjection/MarketThoughtChat.cs` | 설문 없을 때 첫 답 "과자 1+1" → "라면 1+1" (사용자 결정, flow.json · fragments.json 문구와 맞춤). 한 단어 | 그 단어 되돌리기 |
| 12/9 | `Art/UpperProjection/MarketLettering.cs` | 48줄 문구: "아까 주차장에서\n본 고양이 사진…" → "아까 단톡방에\n올라온 고양이 사진…" (사용자 결정: 주차장 고양이를 찍는 장면이 없어 친구가 단톡방에 올린 사진으로. screen_text.json과 맞춤) | 그 줄 되돌리기 |
| 12/9 | `Art/UpperProjection/MarketVideoLandmarks.cs` | 한 줄 더함: 새 폰 그림 컷 M3-1sp · M4-1p · M4-1gp · M4-1t · M4-1gt를 허브 폰 그림(M3-1s · M4-1)과 같은 폰 자리로 (12/9 렌즈를 허브와 같은 24로 다시 그림) | 그 줄 삭제 |
| 12/9 | `Art/UpperProjection/MarketLettering.cs` | 꼬리 생각 문구 두 곳 (screen_text.json과 맞춤): "삼겹살 몇 근, 목살 몇 근?" → "몇 근 사기로 했더라? 삼겹살이었나, 목살이었나", "이 인형 아까 봤던 고양이랑 똑같이 생겼네" → "이런 고양이 인형 장난감 코너에 있으려나?" (주차장 고양이 장면이 없어서) | 두 문구 되돌리기 |
| 12/10 | `Art/UpperProjection/OriginalMediaArtFlow.cs` | `Start()`에 한 줄 더함: `lower.SetPhoneTrack(data["phone_track"] as JObject)`. 전화 컷(K0a-1 등)에서 손에 든 폰 위에 통화 화면(시계 3:39 · 부재중 전화 2통 · 민수)이 따라 붙게. K0-1(폰 클로즈업)을 12/8에 뺀 뒤로 통화 화면이 한 번도 안 나오고 있었음 | 그 줄 삭제 |
| 12/9 | `Art/UpperProjection/MarketLettering.cs` | M6 꼬리 문구 (사용자 결정, screen_text.json과 맞춤): "아 귀엽다… 맥주 살 겸 이걸로 하나 살까" → "귀엽다… 캠핑 가서 마시면 딱이겠다". m_dmart("한정판이래… 오늘 아니면 못 사겠지?")는 이 파일의 M6 목록에 없어서(그 자리는 "아 이거 담을까 말까") 안 고침 | 그 문구 되돌리기 |
| 12/10 | (팀원 파일은 안 고침) 알림 | ① `Packages/manifest.json`에 KlakSpout(`jp.keijiro.klak.spout` 2.0.6)와 Keijiro scoped registry 추가, `ProjectSettings/PackageManagerSettings.asset`도 같이 바뀜. 전시 출력 Spout `ADHD_Main` (`Scripts/Output/`, G 격자 · M 커서) ② 팀원 `LowerLink.cs`와 겹치던 이쪽 `Scripts/Flow/LowerScreenLink.cs`를 줄여 `LowerLink.cs`를 공개 창구 본체로 씀 (`LowerLink.cs` 머리 주석의 "지울 것"은 하지 않아도 됨) | ① manifest에서 두 항목 삭제 ② `LowerScreenLink.cs` 되돌리기 |
| 12/11 | `UpperProjection`의 설문·마트·캠핑 판정과 시선 입력 | FlowFinal의 관객 확인 후 분기를 실행하고 하단 수집에는 촬영 시각의 영상 위치를 사용한다. 시선 상태는 Insert로 확인한다. | FlowFinal의 시선 확인·보정 변경을 한 단위로 되돌린다. |
| 12/11 | `UpperProjection` 시선 피드백 | 관객·실측의 9점 절차를 유지하고 후보 단어 획에 진행도를 표현한다. | 글자 파티클 표시 변경을 되돌린다. |
| 12/11 | `UpperProjection`의 첫 설문 글자와 확인 화면 | 분기 단어의 도트 표현을 참고하여 응시한 답과 확인할 답을 같은 획으로 표시한다. | 설문 글자 및 확인 라벨 렌더러 변경을 되돌린다. |
| 12/11 | UpperProjection 실측 도구 FlowSurveyValidation | 매회 본 단어를 답한 뒤, 화면에서 점이 끝까지 모인 단어나 부분 반응을 함께 표시한다. | 실측 피드백 표시 변경을 되돌린다. |
| 12/11 | FlowFinal 시선 입력과 편집기 실측 시작 | 원본의 9점 종료와 작품에서 쓸 수 있는 시선 신호를 구분한다. 입장 후에도 검증된 입력만 단어 선택에 쓴다. | 보정 완료와 입력 유효성 분리 변경을 되돌린다. |
| 12/11 | UpperProjection/GazeChoice.cs | 시선이 옆 단어로 한 번 튈 때 입자 표시와 누적 응시 시간을 유지한다. 새 후보는 같은 단어 안에서 두 번 연속 측정해야 표시한다. | 연속 두 표본을 검사하는 후보 전환 변경을 되돌린다. |

## 팀원에게 — 아래 화면 소리 넣기 (12/15)

아래 화면 소리는 **웹 페이지에서 놓고 → 내보낸 파일을 보내 주면 끝**이에요. Unity 씬 · 코드는 안 만져도 돼요.

1. 저장소를 pull 하고 `Art/Audio/timeline/sound_timeline.html`을 더블클릭(크롬 추천).
2. 맨 위에서 경로(마트 생각 · 꼬리, 캠핑 생각 · 꼬리)를 고르면 그 경로 영상이 이어 붙어요. 엔딩은 자동.
3. 오른쪽 소리 목록(`Assets/_Project/Audio`, `Art/Audio` 아래 파일 전부)에서 ▶로 듣고, 끌어서
   - **사건 소리** 줄에 놓으면 → 그 자리의 "컷 + 컷 안 초"로 저장. 같은 컷은 다른 경로에서도 같은 순간에 남.
   - **바탕음** 줄에 놓은 뒤 그 줄에서 컷 칸을 끌어 칠하면 → 칠한 컷들 동안 반복(이어지는 컷 사이는 안 끊김, 장면이 바뀌면 교차 페이드).
4. 소리 칸을 누르면 초 · 음량 · 페이드 · "앞 컷이 ○○일 때만(이음새)"을 고쳐요. 옆으로 끌면 옮겨져요. 스페이스 = 재생/멈춤.
5. 빗금 칸 = 영상이 끝난 화면에서 멈춘 시간(생각 고르기 · 대사 멈춤 · 일기 글씨). 여기 놓은 소리도 Unity에서 그대로 나요. 생각 고르기 시간은 관람객마다 달라서 페이지에선 3초로 보여요.
6. 목록에 없는 내 PC 소리는 탐색기에서 소리 목록이나 타임라인으로 바로 끌어 오면 돼요(노란 글씨, 브라우저에 보관). 이 파일들은 json과 **같이 보내 주세요** → `Art/Audio/team/`에 넣으면 Unity도 그대로 읽어요.
7. 다 되면 **내보내기** → `sound_cues.json`(+ 6번 파일)을 사용자에게.
8. **HTML만 따로 받으면 영상 · 소리가 안 나와요.** 저장소 안의 파일을 열어야 해요(영상 `Art/Video/play/`, 소리 `Art/Audio/` · `Assets/_Project/Audio/`를 상대 경로로 읽음). 페이지 위 ❓ 쓰는 법 버튼에 같은 설명이 있어요.

Unity 쪽: `Assets/_Project/Data/sound_cues.json`을 `LowerScreenSound.cs`(아래 화면, 내 담당)가 그대로 읽어 틀어요. 플레이 중에 파일을 바꿔도 2초 안에 다시 읽어요. 위 화면(미디어아트) 소리는 지금처럼 팀원 코드가 틀고, 이 타임라인에는 없어요.


- 12/15 OriginalMediaArtFlow.cs (FlowFinalOriginal · UpperProjection 두 곳): 꼬리 컷 `.Except(...)`에 `.Concat(Items(MarketInitialNode["skip"]))` 한 줄 — 폰 메모 생각에서 메모 장면(M1-1m · M1-1mr)을 두 번 보지 않게 flow.json `skip`을 읽음
- 12/15 E6-2 얼룩을 이야기로: `Art/UpperProjection/CampThoughts.cs` Asides 7번째 줄 "근데 저 얼룩은 뭐지…\n언제 생긴 거지?" 추가, `FlowFinalOriginal/Artwork/OriginalMediaArtFlow.cs` OnAsideCut에 E6-2 · E6-2d 컷 시작 +0.1초 3.2초 (.30, .877) 한 줄. 되돌리려면 두 줄 삭제. 영상 E6-2는 얼룩 메우기 전 판으로 되돌림(메운 판은 Art/Video/play/_prev/E6-2.mp4)
- 12/15 꼬리 생각을 처음 생각마다 다른 문구로 (사용자 승인, Docs/TAIL_REVIEW_1215.md): flow.json에 새 꼬리 키 m_catdoll_q(고양이 사진 쪽) · m_longtime_n(진동 쪽)이 생김. `FlowFinalOriginal/Artwork/MarketMemory.cs` 꼬리 → 기념품 switch 두 줄에 새 키를 붙임, `ThoughtWeave.cs` LinkNames에 두 키의 짧은 이름("인형 찾기", "추억 알림") 한 줄 추가. 되돌리려면 그 키들만 지우기
- 12/15 고양이 사진 분기 순서 (사용자 메모 MA-6, Docs/TAIL_REVIEW_1215.md): `FlowFinalOriginal/Artwork/MarketLettering.cs` Main[6] 문구 "아까 주차장에서 본\n고양이 사진…" → "아까 그 고양이\n사진 다시 볼까?" 한 줄. `UpperProjectionCompanionSignals.cs`에 `CompanionTailGate`(Func<int,bool>) · `pendingTailWord` 세 줄, `UpperProjectionParticles.cs` LockMarketMain에 한 줄(문이 닫혀 있으면 그 처음 생각에 머문 채 기다림) · UpdateDwell 맨 앞 한 줄(문이 열리면 꼬리 생각을 띄움) · ResetSequence · RestoreMainMesh에 `pendingTailWord=-1`. `OriginalMediaArtFlow.cs`(FlowFinalOriginal만)에 MarketTailGate · ApproachFirst(flow.json `approach_first`인 처음 생각은 다가가는 영상을 먼저 틀고 끝난 뒤 문을 엶), MarketApproach에서 이미 틀었으면 다시 틀지 않음, 되감기 · 다시 시작에서 초기화. 다른 처음 생각은 그대로. UpperProjection 씬 쪽 `Art/UpperProjection/MarketLettering.cs`는 건드리지 않음. 되돌리려면 이 줄들을 지우면 원래 동작
- 12/15 고양이 사진 꼬리 4개 (사용자 승인, Docs/TAIL_REVIEW_1215.md): flow.json 새 꼬리 키 m_catbeer_q · m_catcamp · m_catsend. `FlowFinalOriginal/Artwork/MarketMemory.cs` 꼬리 → 기념품 switch에 한 줄(캔맥주 → Beer, 캠핑 고양이 → Photos, 보내기 → Chat), `ThoughtWeave.cs` LinkNames에 한 줄(캔맥주 · 캠핑 고양이 · 자랑). 되돌리려면 두 줄을 지우면 됨
- 12/15 생각 고르기 소리 (사용자 결정, Docs/MEDIAART_SOUND_1215.md): `FlowFinalOriginal/Artwork/OriginalMediaArtFlowLowerLink.cs` UpdateWordSound에 `if (lower) lower.GazeFocus(word, age);` 한 줄(응시 초를 아래 화면 소리로 넘김), Awake의 `marketGlass = Resources.Load(...)` · `campEmbers = ...` 두 줄을 주석으로(원래 응시 소리 끔, 파일 FlowFinalMarketGlass · FlowFinalCampEmbers는 그대로). `OriginalMediaArtFlow.cs` Bind의 CompanionMartSelected · camp.CompanionCommitted 처리에 `lower.MediaArtCommitted("mart"/"camp");` 한 줄씩. 소리 자체(덕킹 · 판 · 응시 · 고름 · 확정)는 내 `Scripts/Flow/LowerScreenSound.cs`. 되돌리려면 그 세 줄을 지우고 두 줄 주석을 풂
- 12/15 밤 마트 꼬리 전부 "영상 보고 고르기" + 문구 (사용자 결정, Docs/TAIL_REVIEW_1215.md 맨 아래): flow.json에서 마트 처음 생각 9개 모두 `approach_first` (C# 동작 변경 없음, 이미 있던 MarketTailGate가 읽음). 새 꼬리 키 m_katalk_memo · m_notice_memo(폰 메모 쪽, 컷 · 결과는 m_katalk · m_notice와 같음), m_bag 문구 "1+1이면 두 캔 사야지"(보냉백이 화면에 없음) · m_dmart "한정판 같은데.." · m_longtime_n "저번 캠핑 사진이나 볼까". 팀원 파일 몇 줄: `FlowFinalOriginal/Artwork/MarketMemory.cs` 기념품 switch — Chat 줄에 두 새 키를 붙임, m_bag을 CoolerBag → Beer(문구가 보냉백이 아니라서) / `ThoughtWeave.cs` LinkNames — m_bag "보냉백" → "1+1", m_dmart "오늘만" → "한정판", 새 키 한 줄("카톡 확인", "학교 공지") / `ThoughtPassage.cs` TailSlot에 한 줄(새 두 키 → m_katalk · m_notice 그림). m_bag의 입자 그림(FlowFinalPassage.bytes, 고양이 보냉백 + 캔)은 그대로 둠 — 바꿀지는 팀원이 정할 일. 되돌리려면 이 줄들을 되돌리면 됨
- 12/16 전시 빌드 운영 글자 숨기기 (사용자 승인, Docs/superpowers/specs/2026-12-16-exhibit-ops-design.md): `ExhibitionCalibration/ExhibitionCalibration.cs`(실제로 그리는 prelude) · `FlowFinalOriginal/Calibration/ExhibitionCalibration.cs`의 `DrawModeHint()` 호출 줄에 `&& ExhibitOps.ShowOperatorHints` 한 조건, `FlowFinalOriginal/Artwork/ExhibitionGazeRouting.cs` Paint()에 `if (!ExhibitOps.ShowOperatorHints) return;` 한 줄. 에디터에서는 그대로 보이고 빌드에서만 관객 화면에서 숨김. 개발용 키 막기 · R 1초는 팀원 파일을 고치지 않고 `Scripts/Ops/ExhibitInputGuard.cs`(입력 이벤트에서 지움)에서 함. 빌드에서 개발용 키가 필요하면 실행 인자 `-debugkeys`.
- 12/16 밤 보정 화면에서 → 를 누르면 에러로 멈춤 (사용자 신고): `FlowFinalOriginal/Artwork/MarketLettering.cs` Cache()에서 글꼴 그림판이 0×0일 때 `RenderTexture.GetTemporary` 예외 → UpperProjectionParticles.OnEnable이 끊김. 0×0이면 글자를 한 번 더 요청하고, 그래도 0이면 경고만 남기고 넘어가는 3줄 추가. 확인: 플레이 → 보정에서 → → FlowFinal 풍경 질문 글자 정상, 에러 0.
- 12/17 (Claude, 사용자 요청): `OriginalMediaArtFlowThoughts.cs` 생각 글씨 크기 · 밝기 값(thoughtEm 46 · thoughtWidth 640 · thoughtAlpha 0.86), `LowerMarketGaze.cs` Lift에서 흐르는 생각이 떠 있는 동안 이름표를 안 올림, `ThoughtObjectTracks.cs` T011 "지나가는 손님" 뺌, `CampChapter.cs` 질문 글씨 56 → 76.
- 12/17 (Claude, 사용자 꼬리 생각 점검): `Art/UpperProjection/CampThoughts.cs` Tail 18개를 짧은 속말로(쉼표 · 마침표 뺌), TailWords에 다른 가족 → "저 집 불 세다…" 추가.
- 12/17 (Claude): `UpperProjectionParticles.cs` 글꼴 준비 전 Build 실패 시 에러 없이 0.5초마다 다시 만들기, `UniGaze/Runtime/UniGazeTracker.cs` CameraTexture 읽기 속성(운영 화면 웹캠 미리보기용).
- 12/17 (Claude): `ExhibitionGazeRouting.cs` FlowRehearsal에 OperatorGaze(읽기 전용 정적 값) — 운영 화면 시선 동그라미용, 시선 판정에는 영향 없음.
- 12/17 (Claude, 사용자): `ThoughtFringe.cs` TailDwell을 ExhibitionDwell(3.3초)과 같게.
- 12/17 (Claude, 사용자): `OriginalMediaArtFlow.cs` 끝에서 waitAtEnd면 Restart 대신 R을 기다림(EndWaiting).
- 12/17 (Claude, 사용자): `UpperProjectionParticles.cs` SurveyFocus(읽기), `OriginalMediaArtFlowLowerLink.cs` 풍경 질문 동안 바탕 판 · 응시 소리.
- 12/17 (Claude, 사용자): `MarketLettering.cs`(FlowFinalOriginal) GetFont — 보정 장면을 거치면 글꼴이 예전 그림판(256×512)을 가리켜 위 화면 글자 점이 비고 화면이 검게 멈췄음. 글자 UV와 그림판 크기가 안 맞으면 Resources.UnloadAsset 뒤 다시 불러옴(동적 글꼴 복제는 Unity가 막음). `UpperProjectionParticles.cs` 다시 만들기 재시도에서 주요 생각 글자 묶음이 하나라도 비면 MarketLettering을 새로 만듦(최대 6번).
- 12/17 (Claude, 사용자): `FlowFinalAperture.shader` aperture의 header(시계 자리 볼록한 윗부분)에 `_Header`를 곱함, `FilmAperture.cs`가 마트 안 컷(S · M · K0 · K1 · K2)에서 1, 나머지 0으로 0.5초에 걸쳐 바꿈. 캠핑 밤 장면에서 테두리가 카메라 몸체 모양으로 보였음.
- 12/17 (Claude, 사용자): 관람객별 판정 여유. `ExhibitionGazeRouting.cs` Capture에서 stream.Feed 뒤 "이번 점 − 최근 중앙값"을 `VisitorGazeSpread`(Scripts/Flow, 새 파일)에 넣어 축별 흔들림(68% 백분위)을 잼 → `FlowRehearsal.GazePad`(1~1.25, 시선 모드만). `ThoughtFringe.MainTarget`(마트 · 캠핑 메인)과 `Target`(꼬리)의 시선 여유(pad)에만 곱함, 글자 잉크 · Exclusive · 3.3초 · 연속 프레임 조건은 그대로. 풍경 질문은 보던 답을 놓치지 않는 GazeMargin에만. 문구를 응시 중이면 값 고정, 40샘플 전엔 1, survey/intro에서 새로 잼.
- 12/17 (Claude, 사용자): `FilmAperture.cs` 기본 불투명도 16/20 → 20/20(100%), Paint의 _Size.z에 (1 − 아래 화면 FilmDip)를 곱함 — 계산대→차 페이드 때 영상 자리가 검은 구멍으로 남았음.
- 12/17 (Claude, 사용자): `ExhibitionGazeRouting.cs` 공간 선택에서 GazeChoice 안정 상자(stableWidth/Height)를 관객 흔들림×3이 들어가게 1~1.6배 (Step 직전에만 바꾸고 되돌림). 아까 관객이 공간 선택을 눈으로 못 해 마우스로 고름. 흔들림 측정은 분기 문구를 볼 때만 고정.
- 12/17 (Claude, 사용자): `UpperProjectionParticles.OpeningHoldSeconds` 1.15/1.9초 → 모든 질문 2초 (머묾 상자를 넓힌 만큼 지나가는 시선 방지).
- 12/17 (Claude, 사용자): `ExhibitionGazeRouting.cs` Stream의 GazeChoiceSettings releaseAfter 0.72 → 1.1초(공간 선택만, 분기 ResumeSeconds와 같게). Capture에서 얼굴이 잡힌 프레임 중 ok가 아닌 비율(최근 4초)을 운영 화면에 '시선 끊김 %'로.
- 12/17 (Claude, 사용자): `ExhibitionGazeRouting.cs` 공간 선택 판정에서 보던 답(choice.Option) 칸을 choice.Seconds/seconds에 비례해 최대 1.3배 (분기 swell과 같은 생각). 130%여도 세 질문 모두 다른 칸과 겹치지 않음.
- 12/17 (Claude, 사용자): `ExhibitionGazeRouting.cs` 맨눈/안경 두 단계. ChoiceHitScale = Max(HitScale, GazePad, 1.15 또는 1.3). 공간 선택 EntryRegion을 기본 1.3/1.5(6개) · 1.15/1.3(3개)배, 보던 칸 +30%, 페이지별 겹침 한계(PageLimit) 안에서만. 안경 단계 = 운영자 K 또는 시선 끊김 25% 넘으면 자동, 이 관객 동안.
- 12/17 (Claude, 사용자): 공간 선택 판정을 가장 가까운 답(EntryRegion 중심까지 타원 거리 R 안)으로, 분기 안경 단계 145%. 꼬리 응시 소리: ThoughtFringe.Preview에 TailStage · TailFocus(읽기), UpperProjectionCompanionSignals에 MarketTailStage/MarketTailFocus · Camp TailStage/TailFocus, OriginalMediaArtFlowLowerLink.SoundFocus가 꼬리 단계면 200+줄.
- 12/17 (Claude, 사용자): 보정 확인 단계. `FlowSurveyValidation.TransitionCheck`에 Slot · SlotErrorPx(읽기)를 더하고, `ExhibitionGazeRouting.ReadQuestion`에서 post 확인이 끝나면 GradeVerify(세 점 모두 150px 이내 → 3초 뒤 자동, 아니면 Enter/1 대기). 1이면 RecoverInPlace 뒤 pendingPost로 확인 한 번 더. 진단용 DiagPaint를 OriginalMediaArtFlowLowerLink OnGUI에.
- 12/17 (Claude, 사용자): 시선 판정 재설계. 새 `Scripts/Flow/GazeDwellAssist.cs`(한곳에 1.2초 머물면 가장 가까운 대상). UpperProjectionParticles.UpdateDwell(마트 주 생각) · CampChapter.GazeThoughtAt · ThoughtFringe.Preview.GazeRow(꼬리)에 머무름 보조. ExhibitionGazeRouting: 공간 범위 축소 + 머무름 보조 + 선택 학습(learnedPx, 두 답 이상 일치할 때만) + GenerousPinned(운영자 고정 모드) + 보정 확인 공통 치우침 제외. FlowSurveyValidation에 SlotSignedErrorPx.
- 12/17 (Claude, 사용자): 머무름 보조가 튄 점에 끌리지 않게 — UpperProjectionParticles.UpdateDwell · CampChapter.GazeThoughtAt · ThoughtFringe.Preview.GazeRow의 Nearest 기준점을 지금 점에서 `assist.Center`(최근 1.2초 모인 곳)로, ExhibitionGazeRouting 공간 보조도 같은 기준. OriginalMediaArtFlowLowerLink에 PadScene 한 줄(생각 공간 바탕 장면).
- 12/18 (Claude, 사용자): 키친타월 부탁은 E1로 갈 때만. OriginalMediaArtFlow에 `EndingId()`(PlayEnding의 계산을 뺌) · CampResult에서 `lower.NextEnding = EndingId()` · Run 처음에 null. OriginalMediaArtFlowThoughts.TickFlowThoughts에 upper_thoughts의 `only_ending` 한 줄.
- 12/18 (Claude, 사용자): 선택 장면 판정을 풍경 질문과 비슷하게. 새 `GazeDwellAssist.Closest`(칸 1.25배 · 후함 1.5배 안 가장 가까운 것, 보던 것 1.3배, 애매하면 안 셈). UpperProjectionParticles.UpdateDwell(마트 메인) · CampChapter.GazeThoughtAt(+OnBackgroundPhrase) · ThoughtFringe.GazeRow(꼬리)에서 직접 맞지 않을 때 이것으로. ThoughtFringe.ExhibitionDwell 3.3 → 2.5초. UpperProjectionParticles 풍경 질문 공간 미리보기 0.16초 기다림 뺌.
- 12/18 (Claude, 사용자): 운영 키 1 = 어느 단계든(일기장 빼고) 그 자리에서 9점 다시 보정. ExhibitionGazeRouting.Tick의 key1 조건(예전엔 마우스 모드일 때만, 보정 있으면 시선으로만 바꿈)을 바꾸고 RecoverInPlace에 두 번 열림 막기.
