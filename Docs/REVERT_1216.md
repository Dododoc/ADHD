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
