# 12/16 바꾼 것 되돌리기 (한 번에 보고 정할 때)

바꾼 뒤에는 `python Tools/build_flow.py` (흐름) · `python Tools/build_play.py` (영상) · `python Tools/voice_to_cues.py --write` (대사) 중 해당하는 것을 다시 돌린다.

| 바꾼 것 | 되돌리는 법 |
|---|---|
| 위 화면 생각 문구(속말로, 우리 쪽 48줄) | `Tools/build_flow.py` `THOUGHT_TEXT_SET = "before"`. 한 줄만: `THOUGHT_TAIL_TEXT_1216` · `THOUGHT_UPPER_TEXT_1216`에서 그 줄 지움. 팀원 쪽은 `Docs/UPPER_THOUGHTS_1216.json` before/after |
| 필름 영사 연출 전체 | 에디터 P 키 / `LowerScreenFilm.filmOn` / `flow.json`에 `"film": {"filmOn": false}` / `LowerScreen.cs` Awake의 `BuildFilm();` 지움 |
| 필름 요소 하나씩 (빛줄기 · 영사기 소리 · 3·2·1 리더 · 끝 꼬리 · 딸깍 등) | `Docs/FILM_PROJECTION_1216.md`의 스위치 표 (`beamOn`, `whirOn`, `leaderOn`, `runOutOn`, `clickOn` …) |
| 엔딩 영상 다시 뽑음(테이블 친구 · 두리번 두 판 · 접시 → 마시멜로) | `python Art/Video/A_1211/render/fix1216/install_1216.py revert [컷…]` → `build_play.py` |
| 바닥 얼룩 장면(E6-3) 뺌 | `build_flow.py` ENDINGS E6에 `E6-3` · `E6-3d` 다시 넣고, 주석 처리한 `"E6-2>E6-3"` 깜빡임 두 곳 살림 |
| 엔딩 생각 · 대사 시각(E1-1 · E2-2 · E6) | `build_flow.py` 해당 줄 주석에 예전 값 · `voice_lines.json`의 `note_1216ev` |
| 엔딩 수다(E3) 영상 늘림 · 대사 사이 띄움 · 끝 1.4초 멈춤 | `play_sources.json` E3-1 · E3-1b · E3-2 · E3-2b 줄 지움(예전 units로) · `voice_lines.json` `t_before_e3slow` · `build_flow.py` `"E3-2>D-0r"` 줄 지움 |
| 목소리 14줄 새 테이크 | 예전 테이크 `Art/Audio/work/voice_raw/_old1216pm/` → `make_voice_lines.py post --only <id> --take N` (예전 번호는 `take_before_1216pm`) |
| 대사 글 · 시각(12/16 오후 메모) | `voice_lines.json`의 `text_before_1216pm` · `cuts_before_1216pm` |
| 짧은 깜빡임(큰 장면 전환 말고 모두) | `build_flow.py` `LONG_BLINK`에 컷 이음 추가 · `LowerScreenCutFx.midBlinkQuick = false` |
| 카트 손잡이 앞에서 넘김(K0a-1) | 백업 `Art/Video/A_1211/pace1216/K0a-1_before_b.mp4`, `Tools/pace_1216b.py` |
| 고기 타는 쪽 휙 돌아보기 | `play_sources.json` T-1b · T-1c 줄 지움 |
| 소리 점검 고침(서 있는 컷 발소리 등) | `Tools/team_sound_1216.py` `STANDING` · 주석의 예전 값 |
| 12/16 밤: 라면 직원 없는 시식대 컷 "라면 드셔 보세요~" 뺌 | `voice_lines.json` V03 `cuts_dropped_1216n` 을 `cuts`로 되돌리고 `voice_to_cues.py --write` |
| 12/16 밤: "고기는?" ↔ "내가 갈게" 간격 0.5초 · "접시는?" 3.1초 | `voice_lines.json`의 `t_before_1216n` (+ `sound_cues.json` 같은 id의 `at`) |
| 12/16 밤: 차 시동 · 출발 소리 듣고 창문 장면으로 | `build_flow.py` `CUE_BEFORE["K3-1c>K3-2"]` 줄 지움, `team_sound_1216.py` 시동 줄 (예전 5.75, 2.25) |
| 12/16 밤: 마시멜로 집은 뒤 깜빡임 · 일기 전 멈춤 | `build_flow.py` `MID_BLINK.update({"E6-2"...})` · `"E6-2>D-0r"` 줄 지움 |
| 12/16 밤: 3·2·1 숫자판 없앰 | `LowerScreenFilm.cs` `leaderOn = true` |
| 12/16 밤: 폰 화면이 영상 아래로 삐져나옴 → 영상 안만 그림 + 필름 가장자리 어둠 | `PhoneScreen.shader` 맨 아래 `_VisUV` 블록 · `LowerScreenPhone.cs` `PhFilmProps` 줄 지움 |
| 12/16 밤: 마트 폰이 움직일 때 검은 화면 흰 테두리 칠함 | `play_sources.json` S0-1 · S0-2의 `file_before_rim1216`을 `file`로, `Tools/build_play.py` |
| 12/16 밤 2차: 폰 화면 투명도도 필름 가장자리에서 빠짐 | `PhoneScreen.shader` `a *= gk` 지움 |
| 12/16 밤 3차: 민수 팻말 대사 "늦은 놈이 고기 구워." (웹 t11, 따뜻하게) · K3-3 8.7 → 7.8초 | `voice_lines.json` V34의 `*_before_1216n` 값으로 되돌림, `Art/Audio/voice/V34_minsu_yougrill.mp3`는 `make_voice_lines.py post --only V34_minsu_yougrill --take 2`, sound_cues `v_V34_minsu_yougrill_K3-3` at 8.7 |
| 12/16 밤 3차: 필름 효과 버림 (기본 꺼짐, P 키로 켜 볼 수는 있음) | `LowerScreenFilm.cs` `filmOn = false` → `true` |
| 12/17 발소리 싱크: 걸음마다 영상 디딤(카메라 가장 낮은 순간)에 한 걸음 소리, 카트는 첫 걸음~마지막 걸음 | `python Tools/step_sync_1217.py --revert` (sound_cues 백업 `Art/Audio/work/steps_1217/sound_cues_before.json`) |
| 12/17 소리 크기 점검: 자갈 발소리 +4.5dB, T-3 친구 발소리 · 후루룩 · 봉지 · 옷 스침 · 정육 외침 올림 | `sound_cues.json` `vol_before_1217`, `voice_lines.json` `gain_before_1217`, `step_sync_1217.py` TARGET G −35 |
| 12/17 생각 원본 | `Tools/build_flow.py`에서 `THOUGHT_SOURCE = "before"`로 바꾸고 `python Tools/build_flow.py --thoughts-only` 실행. 새 원본은 `"all1217"`. 폰 좌표 등 다른 항목은 유지된다. |
| 12/17 흐르는 생각 | `OriginalMediaArtFlow`의 `oneAtATime`을 끄면 대기와 간격 제한이 풀린다. 기본값은 `minReadSeconds=1.2`, `maxDelaySeconds=1.5`, `gapSeconds=0.4`, `normalParticleScale=0.7`, `mustScale=1.2`. |
| 12/17 마지막 질문 | `LowerScreen`에서 `questionStage1217`을 끄면 기존 일기장 질문 연출과 `question_rise`만 사용한다. |
| 12/17 운영 화면 미리보기: 프레임 끝 대신 관객 화면 마지막 카메라 직후에 찍음 (모니터 둘일 때 운영 화면 자신이 거울처럼 찍히던 것) | `OperatorScreen.cs` LateUpdate를 예전 Capture() 코루틴으로 (git 47d… 이전 판) |
| 12/17 눈 깜빡임 투명: 까만 눈꺼풀 대신 영상의 감기는 부분이 투명(가운데 영상일 때 뒤 생각 공간이 보임), 영상 뒤 판도 가운데 배치일 때 투명 | `LowerScreenCutFx` `lidTransparent = false` |
| 12/17 위 화면 생각 글씨 크게 33 → 46, 밝기 0.74 → 0.86 | `OriginalMediaArtFlowThoughts` `thoughtEm` · `thoughtWidth` · `thoughtAlpha` |
| 12/17 예전 이름표 생각(주차장의 고양이 등)은 흐르는 생각이 떠 있는 동안 안 올림, "지나가는 손님" 뺌 | `LowerMarketGaze.Lift`의 labelQuietUntil 두 줄 지움, `ThoughtObjectTracks` T011 되살림 |
| 12/17 마지막 질문 크게 56 → 84 (위 화면 이어받은 글) | `LowerScreenQuestion` `questionFinalEm = 56`, `CampChapter` 76 → 56 |
| 12/17 일기장 손글씨 Gamja Flower 48 · 줄 간격 1.2 · 두껍게, 질문은 일기 줄이 흐려진 뒤 쪽 가운데 | `LowerScreenDiary` `diaryFontName = ""`(Gaegu), `diaryInkSize` 40 |
| 12/17 꼬리 생각 점검: 마트 6개 글(저번엔 고기가 모자랐지 등, 쉼표 뺌), 캠핑 18개 짧은 속말로 · 다른 가족 뒤 "저 집 불 세다" | `build_flow.py` THOUGHT_TAIL_TEXT_1216 · m_dmart, flow.json mart.tails 6개, `CampThoughts.cs` Tail · TailWords를 git 이전 판으로 |
| 12/17 처음 일기장 천천히: 일기장 5초 + 줌 3초 (D-0 8초) | `Art/Video/A_1211/memo1216/D-0_fast4_24_before1217.mp4` · `D-0_zoom_before1217.json`로 바꾸고 play_sources D-0 frames 96 → build_play, flow.json diary.zoom D-0 · D-0_fade |
| 12/17 운영 화면 웹캠 미리보기 (시선 추적이 받는 영상 그대로) | `OperatorScreen.cs` UpdateWebcam · camView 지우고 버튼 bh 76 · 간격 18 |
| 12/17 마지막 질문: 다시 일기 맨 아래에 써짐 → 일기 그림 · 글이 사라지고 질문만 위로 크게 (팀원 연출), 길면 글 묶음을 살짝 줄여 자리 냄 | `LowerScreenDiary.cs` FitQuestionRoom 호출 지움 |
| 12/17 깜빡임 암전(dip)도 가운데 배치에선 투명 | `LowerScreenCutFx.SetDip` 원래 한 줄로 |
| 12/17 위 화면 Build가 글꼴 준비 전 실패하면 0.5초마다 다시 | `UpperProjectionParticles.cs` nextBuildTry 줄 지움 |
| 12/17 운영 화면: 쓰는 키 전부 안내(1·2·3 · R · M · G · O · ↑↓ · F2 · Ctrl+Shift+Q), O로 숨겼을 때 "O 키로 다시 보이기", 미리보기 위 시선 동그라미(주황 = 잘 잡힘 · 회색 = 흔들림) | `OperatorScreen.cs` footer 한 줄 글 · hiddenHint · gazeDot 지움, `ExhibitionGazeRouting.cs` OperatorGaze 두 줄 지움 |
| 12/17 꼬리 생각 고르는 응시 시간 1.15 → 3.3초 (메인과 같게, 마트 · 캠핑 모두) | `ThoughtFringe.cs` `TailDwell = 1.15f` |
| 12/17 C0-1 생각 "이번엔 안 태운다 / 딴 데 보지 말자" → "와 냄새 / 벌써 좋다" | thoughts.json `text_before_1217b`, flow.json upper_thoughts C0-1 |
| 12/17 꼬리 생각도 바라보면 메인처럼 커짐 (최대 62%, 같은 곡선) | `ThoughtFringe.cs` TailReadSwell = TailSwell(.18) |
| 12/17 눈꺼풀이 반쯤 감긴 채 남으면 자동으로 뜸(0.6초), 다 감긴 채 4초 넘게 멈추면 뜨고 재생 | `LowerScreen.Update`의 LidWatchdog() 한 줄 지움 |
| 12/17 탄 고기: "그거 버리고 새로 굽자…"를 "야 고기 타잖아!" 끝난 뒤로 (0.3 → 2.2초), 한숨 5.38 → 5.85 | sound_cues `at_before_1217`, voice_lines `t_before_1217` |
| 12/17 끝에서 저절로 처음으로 가지 않음: 질문이 흩어지고 생각 공간만 남은 채 R(1초 꾹)을 기다림 · 운영 화면 "끝 — R 1초 꾹" | `OriginalMediaArtFlow` `waitAtEnd = false` |
| 12/17 보정 화면부터 분기 바탕 판 소리(ma_pad_warm_A), 풍경 질문(공간 고르기)도 바탕 판 + 응시 소리 + 고르는 소리 | `ExhibitionOutput` UpdateCalibrationPad 한 줄 지움, `OriginalMediaArtFlowLowerLink.UpdateWordSound` 맨 앞 survey 블록 지움 |
| 12/17 운영 화면 웹캠 미리보기가 카메라가 꺼지면 바로 놓음 (2번 마우스 전환 때 꺼진 영상을 붙잡지 않게) | `OperatorScreen.UpdateWebcam` else 줄 |
| 12/17 캠핑 사진 길(마시멜로 · 사진 찾기): K0i-1을 폰 나오기 전 6.8초로 자르고 K1-1f로 (영상의 영어 전화 화면 · 두 번 깜빡임 없앰) | play_sources `cuts.K0i-1` 지우고 build_play, flow.json mart.initial[7].routes 끝 K1-1f → K1-1, team_sound WALK K0i-1 끝 10.0 · step_sync 다시, sound_cues `_off_1217`의 v_V05_call_where_K0i-1 되살림 |
| 12/17 분기 동안 아래 화면 소리(마트 바탕 등) 빼기 −10 → −60dB | `LowerScreenSound` `duckDb = -10f` |
| 12/17 일기장부터 끝까지 미디어아트 바탕 판, 방 소리 빠짐 | `OriginalMediaArtFlowLowerLink` PadExtra에서 `|| Phase == "diary"` 지움 |
| 12/17 보정 뒤 작품 화면이 검게 멈춤 고침: 위 화면 글꼴(DancingPeoples)이 예전 그림판을 가리키면 다시 불러옴, 글자 묶음이 비면 다시 만듦 | `FlowFinalOriginal/Artwork/MarketLettering.cs` AtlasMatches · GetFont 안 다시 불러오기 · Cache 첫 줄 지움, `UpperProjectionParticles.Update` 재시도 블록에서 EmptyMainWord 부분 지움 |
| 12/17 보정 장면에 소리 리스너(보정 동안만 켜짐) — 보정 바탕 소리가 실제로 들리게 | `ExhibitionOutput.UpdateCalibrationPad` padListener 두 줄 지움 |
| 12/17 아래 영상 테두리의 위쪽 가운데 볼록한 부분(마트 시계 자리)을 마트 안 컷(S · M · K0 · K1 · K2)에서만, 캠핑 · 엔딩 · 일기에서는 고른 테두리 (카메라 모양처럼 보였음) | `FlowFinalAperture.shader` aperture의 `*_Header` 지움, `FilmAperture.cs` headerNow · MartCut · `_Header` 세 줄 지움 |
| 12/17 관람객별 판정 여유(시선 흔들림에 따라 생각 문구 · 꼬리 · 풍경 질문 판정 여유 100~125%, 축별), 운영 화면에 흔들림 · 여유 · 재보정 권장 표시 | `ThoughtFringe.MainTarget`의 `Vector2.Scale(…,FlowRehearsal.GazePad)` · `Target`의 pad 세 줄을 예전 식으로, `ExhibitionGazeRouting` Capture의 spread 블록 · GazePad · Operator* 줄 · survey/intro Clear 줄 · `margin=Vector2.Scale` 지움, `OperatorScreen` 흔들림 줄 · 경고 줄 지움, `Scripts/Flow/VisitorGazeSpread.cs` 삭제 |
| 12/17 접시 장면: 접시 달라는 말 뒤 바로 마시멜로를 집어 생각을 읽을 틈이 없음 → 상자 위 접시 · 봉지만 보이는 2.17~2.79초를 3~3.5배 느리게(E6-1 3초 → 4.67초), "접시… 저기 있네" 2.0초 · "어? 마시멜로다"를 E6-2 0.15초 → E6-1 3.5초(손 들어오기 직전) | play_sources E6-1 · E6-1d를 `E6-12_m2v1216_24c.mp4 from 0 frames 72`로 되돌리고 build_play, flow.json upper_thoughts E6-1/E6-1d 접시 t 1.9 dur 2.4, "어? 마시멜로다"를 E6-2/E6-2d t 0.15로 (백업 `scratchpad/flow_before_e6.json`) |
| 12/17 가운데 영상 불투명도 기본 80% → 100% (생각 공간 빛줄기가 영상 위로 비치지 않게) | `FilmAperture.cs` DefaultSteps 20 → 16 |
| 12/17 계산대 → 차 장면 페이드(K3-1b) 때 가운데 카메라 모양 검은 구멍: 페이드 정도(FilmDip)를 합성에 넘겨 그만큼 영상 자리를 생각 공간으로 채움 | `LowerScreenCutFx` FilmDip 두 줄, `FilmAperture.cs` _Size.z의 `*(1f-film.FilmDip)` 지움 |
| 12/17 오래 돌리면 영상이 사라질 때마다 검은 네모가 남음: 합성(가운데) 배치에서는 예전 검은 판(dipCover) · 검은 눈꺼풀을 매 프레임 끔, 6초 넘게 걸린 페이드 풂, Clear()에서 페이드 0 (주석 안에 들어가 있던 줄) | `LowerScreenCutFx.LidWatchdog` 맨 앞 블록 · dipSetAt 지움, `LowerScreen.Clear`의 `if (dipCover != null) SetDip(0f);` 줄 지움 |
| 12/17 운영 화면 관객 수는 완주(일기장까지)한 관객만 (기록 파일에는 모두) | `VisitLog` Completed 조건 두 곳 지움, OperatorScreen "오늘 완주 관객" → "오늘 관객" |
| 12/17 공간 선택(풍경 질문) '머묾' 상자(최근 5점이 모여야 시간이 쌓이는 상자)를 관객 흔들림의 3배가 들어가게 100~160%, 흔들림 측정은 분기 문구를 볼 때만 고정 | `ExhibitionGazeRouting` Capture의 `if(page!=null)` 블록 · Stream.SurveyStable · Feed의 sw/sh 네 줄 · WallSurvey · OperatorSurveyStable 지움, spread.Add hold를 `thought.Owner>=0 \|\| stream.Option>=0 \|\| stream.Locked>=0`로, OperatorScreen "공간 머묾 허용" 지움 |
| 12/17 공간 선택 응시 시간 모든 질문 2초 (예전 1.15초 · 움직임 질문 1.9초) | `UpperProjectionParticles.OpeningHoldSeconds` → `openingSurvey.ChoosingMovement ? 1.9f : 1.15f` |
| 12/17 전시 빌드에서 Ctrl+← → Space로 장면 앞뒤 넘기기 (그냥 ← → Space는 계속 막음), 운영 화면 키 안내 | `ExhibitInputGuard.OnEvent`의 ctrl · flow 두 줄과 `if (ctrl && flow …) continue;` 지움, OperatorScreen 안내 문구 |
| 12/17 운영 화면 웹캠 미리보기가 뿌옇던 것(Linear 색 공간에서 감마 두 번): 미리보기에만 sRGB→Linear 셰이더 | `OperatorScreen`의 camShader 두 줄 지우고 `Scripts/Ops/Resources/OpsWebcam.shader` 삭제 |
| 12/17 운영 화면 9번째 버튼 '오늘 관객 기록 초기화 (2초)': 오늘 파일을 visits_날짜_초기화시각.csv로 옮기고 0명부터, 버튼 묶음 40px 위 · 키 안내 칸 높이 150 | `OperatorScreen` ButtonCount 9 → 8 · buttonDefs[8] 지움 · by RefH-640 · footer 190, `VisitLog.ResetToday` 지움 |
| 12/17 공간 선택 끊김 허용 0.72 → 1.1초(분기와 같게, 안경 반사 대비), 운영 화면 '시선 끊김 %'(최근 4초 · 얼굴 잡힌 프레임 중 눈 못 읽은 비율) + 35% 넘으면 안경 안내 경고 | `ExhibitionGazeRouting` Stream settings · wallSurveySettings의 `releaseAfter = 1.1f` 지움, NoteDropout · dropFrames · OperatorDropout* · `if(r.HasViewer) NoteDropout(ok);` 지움, OperatorScreen 끊김 줄 · 경고 줄 지움 |
| 12/17 공간 선택: 보던 답 칸만 응시가 쌓일수록 커짐(2초 동안 최대 130%, 세 질문 모두 겹침 0 확인) | `ExhibitionGazeRouting` Stream.Feed의 for 안 `if(i==choice.Option && seconds>0f)` 블록 지우고 EntryRegion 그대로 Include |
| 12/17 전시 화면에 검은 판이 남음: 합성 배치에서는 Back · Dim · 가장자리 판 · Curtain도 매 프레임 투명 | `LowerScreenCutFx.LidWatchdog`의 backImg · dim · edgeImg · curtain 네 줄 지움 |
| 12/17 판정 두 단계(맨눈 보통 · 안경 관대): 공간 기본 칸 첫 질문 1.3/1.5배 · 다음 질문 1.15/1.3배, 보던 칸 응시 +30%(페이지별 겹침 한계 안), 분기 기본 여유 115%/130%(관객별 여유와 큰 값). 안경 단계는 K · 운영 버튼 또는 시선 끊김 25% 넘으면 자동, 관객마다 새로 | `ExhibitionGazeRouting` ChoiceHitScale의 base Max · Generous* · ToggleGenerous · NoteDropout 자동 줄 · stream.Generous · PageLimit · Feed의 baseScale 블록(앞 커밋의 130%만 남기려면 cc17b2a4 상태로), OperatorScreen 버튼 10 · K · 판정 줄, ExhibitInputGuard Key.K |
| 12/17 공간 선택 판정을 '가장 가까운 답'으로(답 칸 중심까지 거리 R 안, 첫 질문 맨눈 1.8 · 안경 2.3, 다음 질문 1.6 · 2.0, 보던 답 +30%, 두 답 중간은 안 셈), 분기 안경 단계 여유 130 → 145% | `ExhibitionGazeRouting` Stream.Feed의 best/second 블록을 앞 커밋(7080fec1)의 baseScale 블록으로, ChoiceHitScale 1.45 → 1.3 |
| 12/17 꼬리 생각 고를 때도 응시 소리(키 200+줄), 꼬리가 다 차도 고르는 소리는 안 냄, 확정 소리를 ma_commit_burst → ma_select_whoosh(주 생각 터질 때 소리) | `OriginalMediaArtFlowLowerLink.SoundFocus` 꼬리 블록 · ThoughtFringe.Preview TailStage/TailFocus · CompanionSignals 네 줄 지움, LowerScreenSound tailKey 조건 · MediaArtCommitFile 되돌림 |
| 12/17 효과음 싱크: 장면에 문이 없는 차 문 소리 2개 뺌(O-4 문 열기 · K3-2s 달리는 중 문 쿵) | `sound_cues.json`의 `_off_sync1217` 두 항목에서 `off_reason_1217` 지우고 `sfx`로 옮기고 `_off_1217`의 두 id 지움 (또는 `Art/Review/sfx_sync_1217/sound_cues_before.json`으로 통째로) |
| 12/17 효과음 싱크: 고기 팩 · 캔 · 장난감 · 라면 봉지 소리를 손에서 놓아 카트에 닿는/집어 드는 프레임으로 옮김(K0a-1 · K0m-1 · M1-3 · M1-3c ×2 · M5-2 · M2-3s) | `sound_cues.json`에서 `at_before_sync1217`이 있는 7개의 at을 그 값으로 되돌리고 그 키 지움 |
| 12/17 빌드 진단: 전시 모드에서 눈이 다 감기거나 페이드된 순간 20초에 한 번(최대 10장) persistentDataPath/blink_시각.png + Player.log에 '[검은판 진단]' 한 줄 (벽 그린 경로 DiagPaint 포함) | `LowerScreenCutFx.BlinkSnapshot` · LidWatchdog 첫 줄 지움, `OriginalMediaArtFlowLowerLink.DiagPaint` 줄 지움 |
| 12/17 보정 확인 단계: 보정 뒤 기존 점 3개 확인의 점별 오차(px)로 모두 150px 이내면 3초 뒤 자동 진행, 아니면 운영자 Enter 진행 · 1 다시 보정(다시 한 뒤 확인 또 함), 운영 화면 표시, Enter 허용 | `ExhibitionGazeRouting` GradeVerify · verify* · ReadQuestion의 verify 블록 · recovery의 pendingPost 줄 지움, FlowSurveyValidation Slot/SlotErrorPx 지움, OperatorScreen 보정 확인 줄 · ExhibitInputGuard Enter 지움 |
| 12/17 보정 확인이 선택을 막아 상호작용이 안 됐음 → 좋으면 바로 진행, 크면 최대 8초만 기다린 뒤 자동 진행(그 사이 1 다시 보정 · Enter 바로), 운영 화면 제목 줄에 안경/맨눈 표시, 흔들림 줄 짧게 | `GradeVerify`의 verifyWaiting · verifyAutoAt 줄을 앞 커밋(d4e74b45)처럼, OperatorScreen title 줄 지움 |
| 12/17 보정 확인을 '막기'가 아닌 확인 단계로: 오차가 크면 풍경 질문 대신 대기 화면(입자 글자 "시선이 잘 맞는지 잠깐 확인할게요", ParticlePrelude/VerifyWait · Pretendard Bold · Tools/make_particle_phrase.py), 운영자 1 다시 보정 · Enter 진행, 20초 뒤 자동 진행 | `GradeVerify` verifyWaiting · verifyAutoAt, CheckingPose의 `\|\| verifyWaiting`, Paint의 verifyWaiting 블록 지움, ParticlePrelude/VerifyWait.bytes 삭제 |
| 12/17 효과음 싱크 2차: 화면에 동작이 없는 소리 4개 뺌(E5-2b 캔 따기 · M1-2 고기 비닐 2개 · M5-2k 장난감) | `sound_cues.json`의 `_off_sync1217`에서 그 4개를 `sfx`로 옮기고(`off_reason_1217` 지움) `_off_1217`의 id 지움, 또는 `Art/Review/sfx_sync_1217/sound_cues_before_round2.json`으로 통째로 |
| 12/17 효과음 싱크 2차: 고기 비닐 11개 · 라면 봉지 집기 3개를 1/24초 프레임(집어 드는 · 카트에 닿는 순간)에 맞춰 옮김, 라면 봉지 카트에 놓기 3개(M2-2 · M2-2m · M2-2s)와 첫 캔 집기(M6-2) 추가(`s1217_*`) | 옮긴 것은 `at_round1_sync1217`(1차 뒤 값)이나 `at_before_sync1217`(처음 값)으로, 추가한 것은 id가 `s1217_`로 시작하는 4개 지움 |
| 12/17 시선 판정 재설계: 범위 다시 줄임(공간 첫 질문 기본 1.25 · 후함 1.5, 다음 질문 1.15 · 1.35, 분기 110% · 130%), 한곳에 1.2초 머물면 가장 가까운 대상 선택(공간 · 마트 · 캠핑 · 꼬리, 기본 2.0 · 후함 2.5, 중간쯤은 안 고름), 공간 답으로 치우침 학습(직접 본 위치만, 두 답 이상 100px 안으로 같을 때만 평균 적용, 최대 150px), 보정 확인은 공통 치우침 뺀 점 사이 차이로(120px), 판정 모드 운영자 고정(K · 버튼, 다음 관객 유지, 제목 줄 · 버튼 글자 · 바꾼 뒤 3초 안내) | `Scripts/Flow/GazeDwellAssist.cs` 삭제 · UpperProjectionParticles marketAssist 블록 · CampChapter GazeThoughtAt 원래 한 줄 · ThoughtFringe GazeRow 원래 한 줄, ExhibitionGazeRouting은 f905190d 상태로 (ChoiceHitScale · 공간 블록 · learnedPx · GenerousPinned), FlowSurveyValidation SlotSignedErrorPx 지움, OperatorScreen 판정 표시 |
| 12/17 냉장고 장면(M6-2) 캔 집기 소리 2개 뺌 (사용자: 캔 소리는 바닥에 탁 놓는 소리 → 집어 들 때는 안 맞음), 계산대 카트에 넣는 캔(K0m-1)은 그대로 | sound_cues.json `_off_sync1217`의 s1217_can_pick_M6-2 · t16_can_M62_b를 sfx로 되돌림 (백업 Art/Review/sfx_sync_1217/sound_cues_before_round3.json) |
| 12/17 고기 두 팩을 카트에(M1-3c) 첫 팩 소리 0.62 → 0.70초 (사용자: 하나 싱크 안 맞음, 첫 팩이 카트 안으로 닿는 0.875초) | sound_cues.json t16_meat_M1-3c_0 at = at_round2_sync1217 |
| 12/17 고기 팩 집는 소리 4곳(M1-1 · M1-3b)을 봉지 같은 비닐 → 작은 '샥'(sfx17_meat_pick.wav = sfx16_meat_crinkle 0.15~0.29초, 사용자 후보 D), 음량 0.25, 집는 프레임에 맞춤 | sound_cues.json 네 항목의 file · at · vol을 file_before_1217 · at_round3_sync1217 · vol_round3_1217로 (백업 sound_cues_before_round4.json) |
| 12/17 머무름 판정을 '멈춤'에서 '모여 있음'으로: 최근 1.2초 점의 75%가 중앙값 둘레(기본 150px, 흔들림이 크면 3배) 안이면 머묾 | `GazeDwellAssist.Still`을 dfdd4046 상태(기준점 상자)로, Tol · StillTolPx · stream.StillTol 지움 |
| 12/17 생각 공간 바탕 소리를 amb_think.wav(팀원 곡) 장면별 구간으로: 보정 · 풍경 질문 0:00~(반복 25초부터), 마트 4:56~, 캠핑 7:50~, 일기장 10:00~, 끝 대기 11:20~. 같은 장면은 이어서, 장면 사이 2초 · 구간 끝 3초 겹쳐 넘김(`ThinkAmbPlayer`), 크기는 압축 + 장면별 맞춤(Assets/_Project/Audio/MediaArt/ma_think_*.ogg, Art/Audio/work/amb_think_1217/segments.json) | `ThinkAmbPlayer.Enabled = false` 한 줄 → 예전 바탕 판(ma_pad_warm_A, 파일 그대로 있음) |
| 12/17 머무름 보조가 튄 점에 끌리지 않게: 가까운 답은 최근 1.2초 모인 곳의 중앙값으로 재고, 지금 점이 모인 곳 밖이거나 화면 끝 3%면 보조 안 함 (사용자: 안경 반사로 구석으로 튀거나 휙 움직일 때 근처 답이 저절로 골라지면 안 됨) | `GazeDwellAssist.Still`의 now_in · AtEdge 조건 빼고, 네 곳(공간 · 마트 · 캠핑 · 꼬리)의 `.Center`를 지금 점으로 |
| 12/17 운영 화면 다듬기: 오른쪽 열을 위에서부터 지금 단계 · 입력/판정 칸 + 웹캠 → 경고(없으면 '문제 없음') → 숫자 → 버튼 5줄(자주 쓰는 것 위, 2초 누르기 둘은 맨 아래 빨강) → 키 안내. 칸 고정 + 글자 자동 줄임으로 겹침 없앰(전에는 웹캠이 버튼 맨 아랫줄을 24px 덮고, 키 안내 · 경고가 넘쳐 버튼을 가림). 판정 후함 · 마우스 모드는 버튼 · 칸이 주황 | `git checkout 018d4ac9 -- Assets/_Project/Scripts/Ops/OperatorScreen.cs` |
| 12/18 고기 쇼케이스에서 두 번째 팩 집는 샥 소리 6.37 → 6.22초 (팩이 들리는 6.25초에 소리 최고점, 전에는 0.17초 늦음). 카트에 놓는 소리 4곳(첫 팩 길 · 많이 담기 길)은 프레임으로 봐도 떨어져 닿는 순간과 맞아 그대로 | sound_cues.json `t16_meat_M1-1_1`의 at을 `at_before_1218`(6.37)로 |
| 12/18 빌드에서만 눈 감을 때 영상 자리에 검은 판(마트는 위가 볼록한 모양)이 보이던 것: 아래 영상 셰이더 ADHD/LowerLook이 이름(Shader.Find)으로만 찾혀 빌드에서 빠졌음(1217_2208 빌드 파일에 없음 확인) → Assets/_Project/Art/Shaders/Resources/로 옮기고(.meta 같이, GUID 그대로) LowerScreen.Awake에서 Resources.Load로도 읽음, 못 찾으면 Player.log에 에러 | `git mv`로 셰이더를 Assets/_Project/Art/Shaders/로 되돌리고 LowerScreen.cs의 Resources.Load 두 줄 지움 (되돌리면 빌드에서 다시 빠짐) |
| 12/18 키친타월 부탁은 E1(부주의 + 빠뜨림)로 갈 때만: 캠핑 결과 때 다음 엔딩을 LowerScreen.NextEnding에, sound_cues의 only_ending · skip_ending, upper_thoughts의 only_ending. E1이 아니면 V17t_B_newbatch_noask.mp3(V17 0~1.78초 "그거 버리고 새로 굽자.") | sound_cues.json에서 `v_V17_B_newbatch_T-3`의 only_ending 지우고 `v_V17t_B_newbatch_noask_T-3` 항목 지움, flow.json upper_thoughts T-3의 only_ending 지움 (코드는 두어도 됨) |
| 12/18 선택 장면 판정을 풍경 질문처럼(가까운 생각 칸 1.25배 안, 애매하면 안 셈) + 머무는 시간 3.3 → 2.5초 + 공간 미리보기 바로 | ThoughtFringe.ExhibitionDwell을 3.3f로, 세 곳(UpperProjectionParticles.UpdateDwell · CampChapter.GazeThoughtAt · ThoughtFringe.GazeRow)의 `GazeDwellAssist.Closest` 블록 지움, 풍경 질문 미리보기 조건에 `openingHold>=.16f` 되돌림 |
| 12/18 운영 키 1 = 시선 · 마우스 어느 때든(일기장 · 보정 확인 대기 빼고) 그 자리에서 9점 다시 보정 (예전엔 마우스 모드일 때만, 보정이 있으면 시선으로 바꾸기만) | ExhibitionGazeRouting.Tick의 KEY1 블록을 `if(key==EyeTracking && !eyes && phase!="diary"){ if(보정 있음) Switch(true,"key1"); else {RecoverInPlace(); return;} }`로 |
| 12/19 작품 설명 영상용 녹화기 추가 (에디터 전용, `#if UNITY_EDITOR` — 빌드에 안 들어감): `Assets/_Project/Scripts/Flow/ExplainerRecorder.cs`. `D:/Projects/ADHD/explainer/raw/_job.json`이 있을 때만 FlowFinal 플레이 모드에서 켜져 화면을 프레임 단위로 녹화하고 포인터를 시선처럼 움직임. 그 파일이 없으면 아무 일도 안 함. 다른 스크립트는 고치지 않음 | `ExplainerRecorder.cs`와 `.meta`를 Unity 프로젝트 창에서 지움 |
