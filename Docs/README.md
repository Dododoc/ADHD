# 문서 지도 (11/25 기준)

## 지금 기준인 것
| 무엇 | 파일 | 만드는 법 |
| --- | --- | --- |
| 최종 시나리오 정리, 연결 표, 꼬리 생각별 설계, 시작 장면 | `SCENARIO_FINAL_REVIEW.md` | 직접 씀 |
| 분기 데이터 (초기 생각 → 꼬리 생각 → 결과 → 컷 → 엔딩) | `Assets/_Project/Data/flow.json` | `python Tools/build_flow.py` |
| 컷별 1인칭 구도 (팀 전달용) | `storyboard_view.html` | `python Tools/build_storyboard_team.py` |
| 클릭해서 넘겨 보는 콘티 (직접 넘기기 · 자막 · 추천 경로) | `conti_play.html` | `python Tools/build_conti_play.py` |
| 컷 카메라 좌표 | `Art/Blender/layout/mart_cuts.json`, `camp_cuts.json` | 직접 고침 → Blender에서 `Tools/blender_cut_frames.py` |
| 프레임 연결 검사 | — | `python Tools/check_frame_chain.py` |
| 결정 기록 | `DESIGN_LOG.md` | 결정이 바뀌면 먼저 적음 |
| 스타일, 모델링 목표치 | `STYLE_TEST.md` | |
| 맵 배치 | `MAP_LAYOUT.md`, `Art/Blender/layout/*_layout.json` | |
| 위 화면 작업 순서와 시작 장면 연출 | `THOUGHT_SCREEN.md` | |
| 위 화면 미디어아트 설계 v2 (먹물 · 노이즈 타이포 · 연상의 파편 · 떨어짐) | `THOUGHT_SCREEN_DESIGN.md` | 11/26 |
| 위 화면 파편 소스 목록과 생성 명세 (17쌍) | `THOUGHT_IMAGES.md` | 11/26 |
| 생각 문구 검토 (생각이 뜨는 순간의 아래 화면과 함께, 고칠 것 18개) | `thought_review.html` (한눈에) · `THOUGHT_TEXT_REVIEW.md` (글) | 11/26 |
| 영상 생성 명세 | `HIGGSFIELD_SPEC.md` | 컷 확정 뒤 갱신 |

## 지난 버전 (참고만)
`STORYBOARD.md`, `SCENARIO.md`, `STORYBOARD_REVIEW.md`(카메라 규칙 10장은 유효), `CODEX_STYLE_IMAGES.md`

## 고치는 순서
시나리오가 바뀌면: `build_flow.py`의 표 수정 → 실행(검사 통과 확인) → 컷 좌표 수정 → Blender 렌더 → `check_frame_chain.py` → 두 HTML 다시 만들기.
| 키프레임 이미지 작업표 (A 방식 1단계, 101장) | `../Art/Renders/keyframes/manifest.html` | 11/26 |
| 전시 공간 신청서 초안 (8711호 옆 창고) | `SPACE_REQUEST.md` | 11/26 |
| 작품 설명 기준 문장 (핵심 질문, 한 문장, 30초 설명, 소개 글, 질문과 답) | `STATEMENT.md` | 11/26 |
