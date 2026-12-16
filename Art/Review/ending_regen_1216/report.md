# 엔딩 세 장면 다시 뽑기 계획 (12/16, 준비만 · 크레딧 0)

아무것도 뽑지 않았어요. 생성 도구는 부르지 않았고, 저장소 파일도 이 폴더 밖은 고치지 않았어요.
Blender는 미리보기 렌더만 했어요(이 PC, `camp_pillar_1215` blend, 저장 안 함).

근거로 본 것:
- 문서: `Docs/PIPELINE_NOW.md`, `Docs/DESIGN_LOG.md` 끝, `Docs/FIRST_PERSON_RULES.md`, `shot-pipeline` 스킬, `Docs/ENDING_REVIEW_1215.md`, `Docs/FIX_PREP_1215.md`
- 생성 기록: `Docs/SHOT_LOG.md` 72~80 · 83 · 88행(엔딩), 163~170행(12/14~15 드리미나 방식)
- 재생 영상: `Art/Video/play/_sources.txt`, `Art/Video/play_sources.json`

## 0. 한눈에

| 장면 | 문제 | 가장 싼 해결 | 방법 | 초 | 예상 크레딧 |
|---|---|---|---|---|---|
| 친구가 "아까 부탁한 건?" 묻는 테이블 장면 (E1-1, 음료 판 E1-1d는 같은 영상) | 의자의 친구가 처음부터 끝까지 **초록 원통 + 공 머리(기둥)**. 등을 돌린 채 말함 | 편집으로는 못 고침(사람 몸 자체가 기둥) | 다시 렌더(기둥 = 자리 표시) + 드리미나 m2v. 친구가 의자에서 몸을 돌려 나를 보며 말하게 | 4 | **104** |
| 두리번거리는 장면 (E2-2 · 맥주 판 E2-2b) | 지금은 앞 장면(텐트로 고개 돌림)을 거꾸로 돌려 붙인 편집이라 한 번 살짝 돌아볼 뿐. 대사(1.65초)가 그 움직임보다 먼저 나옴 | 0크레딧 편집안도 있지만 같은 길을 왔다 갔다 하는 수준 | Blender 카메라에 '오른쪽 → 왼쪽 → 제자리' 고개 움직임을 더해 렌더(미리보기 만듦) + m2v | 4 + 4 | **104 + 104** |
| 접시 부탁 장면 (E6-1 → E6-2, 음료 판 같은 영상) | 의자의 친구가 기둥(E6-2 끝 · **E6-1 처음 1초도**). 접시 부탁 뒤 상자 · 배낭을 봤다가 그냥 돌아올 뿐, 무엇에 정신이 팔렸는지 그림에 없음 | 기둥만 고치려면 E6-1 · E6-2를 같은 렌더로 다시(6~7초) | 다시 렌더(친구 숨김 = 빈 의자, 상자 위에 접시 더미 + 마시멜로 봉지) + m2v 7초 | 7 | **182** |

합계 **494** (맥주 판 두리번을 빼면 390). 드리미나 잔액은 12/15 기록으로 어림하면 약 1,140(1,609 − 52 − 52 − 182 − 182)이라, 다 뽑으면 약 650 남아요. 뽑기 직전에 `auth account`로 실제 잔액을 확인해야 해요.

뽑는 순서 (하나씩, 매번 렌더 영상을 먼저 보여 드리고 승인 뒤): ① 테이블 친구(E1-1) → 결과로 '사람이 몸을 돌려 말하는' 문장이 먹히는지 확인 → ② 두리번(E2-2) → 좋으면 ③ 맥주 판(E2-2b) 같은 문장으로 → ④ 접시 장면(E6)은 이야기 안을 고른 뒤 렌더를 만들어 보여 드리고 마지막에.

## 1. 이 장면들을 예전에 어떻게 만들었나 (SHOT_LOG)

| 장면 | 버전 | 모델 · 넣은 것 | 크레딧 | 그때 적은 흠 |
|---|---|---|---|---|
| 테이블에서 기대기 (E1-1) | sd25_E1-1_v3 (cf5c29e0), 12/13 | Higgsfield Seedance 2.5, 바탕 ab426758(75% 렌더 3초 + 1초 멈춤), 시트 4장(친구 B · 민수 · 친구 C · 이웃 엄마), 시작 그림 없음 | 12 | 렌더보다 위로 더 들림. v1(첫 프레임 친구 흰 기둥) · v2(무릎 덩어리) 버림, 음료 판 v1은 "친구 B가 처음부터 끝까지 공 머리 마네킹"이라 버리고 기대기 영상을 같이 씀 |
| 그릴 → 텐트 (E2-1, 두리번 E2-2의 재료) | sd25_E2-1_v3 (097bd0bf) | Seedance 2.5, 바탕 ad4c45d3, 시작 그림 ChatGPT `grill_view_start.png`, 시트 5장 | 18 | 처음으로 의자 친구가 진짜 사람 |
| 두리번 (E2-2 · E2-2b) | 생성 없음, 12/15 편집 | `Tools/remix_frames_1215.py`: E2-1 영상 72-95, 95→36(거꾸로 2배), 36→95(2배), 96-119 | 0 | — |
| 접시 · 가방 · 얼룩 (E6-1 · E6-2 · 옛 E6-3) | sd25_E6-1+E6-2+E6-3_v1 (ec6c46c2) | Seedance 2.5, 바탕 3a0e2651(75% 렌더 9초), 시작 그림 = 기대기 3차 첫 프레임, 시트 4장 | 27 | "사람 모두 진짜"라 적었지만 실제로 의자 친구는 기둥으로 남음(이 문서의 확대 그림) |
| 바닥 얼룩 (E6-3) | E6-3_pf1215 (12/15) | 드리미나 처음·끝 그림 4초, 두 그림에서 기둥을 ChatGPT로 지움(빈 의자) | 52 | 그래서 E6-2 → E6-3에서 친구가 사라짐 → 짧은 깜빡임으로 가림 |

지금 쓸 수 있는 방식: Higgsfield는 12/14에 약 24크레딧만 남아 못 씀. **드리미나 새 계정(`--profile new`)의 seedance_2.5_draft 480p**가 지금 방식이에요.
- m2v(렌더 영상을 바탕으로): 초당 26 (4초 104, 7초 182). 12/15 친구가 걸어와 말하는 탄 고기 장면(T-3)이 **기둥 렌더 + "기둥은 자리 표시일 뿐" 문단 + 인물 시트**로 기둥 없이 나왔어요. 아래 문장은 그 T-3 · 차에 타는 장면(K3-1c) 문장을 따라 썼어요.
- 처음·끝 그림: 초당 13. 걷지 않는 컷에만 (12/14 교훈). 고개를 크게 돌리는 두리번에는 새로 보이는 곳을 지어내서 안 맞아요.
- 받은 뒤 왼쪽 위 "AI" 표시를 delogo로 지움(`_24c.mp4`), 실행 틀은 `Art/Video/A_1211/render/fix1215/_common.sh`의 `gen`.

## 2. 테이블 친구 "아까 부탁한 건?" (E1-1 · E1-1d)

시트: `E1-1_play.jpg`(재생 0~2.95초 + 옛 렌더 + 앞 장면 끝), `E1-1_zoom_friend.jpg`(친구 확대)

### 무엇이 문제인가
- 0.00~2.95초 내내 의자의 친구가 **팔이 없는 초록 원통 몸 + 반들반들한 공 머리**예요(확대 그림). 사람처럼 움직이지도 않아요. 대사 1.05초에도 그대로.
- 친구는 의자에 앉아 모닥불 쪽을 보고 있고, 나는 그 뒤에 있어서 **뒤통수만 보여요**. 앞 장면(탄 고기 장면 끝, `E1-1_play.jpg` 마지막 칸)에서 키친타월을 부탁한 바로 그 친구 B(올리브 티 · 포니테일)라는 것이 얼굴로 이어지지 않아요.
- 왼쪽 끝에 서 있는 민수(다리만)와 멀리 빨간 티 친구, 장작 옆 작은 사람들은 사람으로 나와 있어요.
- 기둥이 생긴 까닭: 이 PC의 캠핑 렌더에서는 사람이 모두 기둥으로 나오고(`render_check_sheet.jpg`), 12/13 Seedance가 이 친구만 사람으로 못 바꿨어요.

### 편집으로 되나
안 돼요. 사람 몸 자체가 기둥이라 색 · 자르기로는 못 고치고, 화면을 키우는 것은 '줌 없음' 규칙에 걸려요. 사용자 말씀대로 다시 뽑아요.

### 등 돌린 친구가 말하는 문제: 세 가지 안

| 안 | 내용 | 좋은 점 | 걱정 | 크레딧 |
|---|---|---|---|---|
| **A (추천)** 의자에서 돌아보며 묻기 | 0.5초에 친구가 상체를 왼쪽으로 틀고 왼팔을 등받이에 걸친 채 어깨 너머로 나를 봄 → 1.0~2.2초 "아까 부탁한 건?" → 눈썹을 올리고 대답을 기다림 | 사람이 실제로 하는 동작이라 자연스럽고, 얼굴이 보여 앞 장면의 부탁한 친구와 이어짐. 대사 시각(1.05초) 그대로 | 렌더의 기둥은 방향이 안 보여서 돌아보는 것은 문장으로만 지시함. 모델이 등을 돌린 채 둘 수도 있음 → 그러면 B로 | 104 |
| B 맞은편에 앉히기 | Blender에서 렌더 때만 의자 · 친구 기둥을 180도 돌려 테이블 건너편에서 나를 보게 | 얼굴 · 입이 내내 보여 가장 확실 | 의자 등받이가 앞을 가리던 그림이 바뀜. 같은 테이블을 쓰는 접시 장면(E6)과 의자 방향이 달라짐(엔딩끼리는 따로 나와서 큰 문제는 아님) | 104 (+렌더 한 번) |
| C 그림은 등 돌린 채, 대사는 눈 감은 동안 | 탄 고기 → 이 장면 긴 깜빡임(1.2초 감음) 동안 말이 들리고, 눈을 뜨면 등을 보인 친구 | 입 모양 걱정 없음, 문장에 사람 동작이 적어 실패가 적음 | 누가 말했는지 약함. 기둥은 그래도 다시 뽑아야 해서 크레딧은 같음 | 104 |

추천은 A예요. 한 번 뽑아 친구가 안 돌아보면, 같은 렌더로 B를 한 번 더 뽑는 것이 다음이에요(합 208).

### 다시 뽑기 (안 A)
- **바탕**: 이 PC에서 다시 렌더. `camp_pillar_1215/camp_previz_render.blend`, 컷 E1-1(4656프레임부터 72), `HIDE_ARMS=1`, 옆 가족 숨김 `HIDE_ROOTS=CHR_nfam0_adult,CHR_nfam0_kid,CHR_nfam1_dad,CHR_nfam1_kid,CHR_nfam1_mom`(`fix1215/hide_1215.py`, T-3과 같은 방식). 끝 1초 멈춤 더해 96프레임.
  - 미리보기(50%): `render_check/full/E1-1_base_96.mp4`. 기둥: 왼쪽 끝 남색(민수 `PILLAR_friend_minsu`), 의자 초록(친구 B 자리 `VAR_fsit` · `PILLAR_fsit`), 멀리 빨강(친구 C `PILLAR_friend_c`). 안 B(맞은편에 앉히기)를 고르면 렌더 때만 `VAR_fsit` · `VAR_fsit_cup` · 의자 `VAR_fchair1`을 돌려요.
  - 옛 렌더 바탕(ab426758)은 기대는 움직임이 이 렌더보다 작았다고 적혀 있어요(최대 3.9). 새 렌더도 같은 카메라라 지금 재생보다 덜 젖혀질 수 있어요 → 받고 비교.
- **참고 그림** (T-3과 같은 칸 순서): ① 바탕 렌더 영상 ② 겉모습 `refs/look_E6-3_0.0s.png`(같은 테이블 구도에서 기둥을 지운 그림 — 지금 E1-1 프레임은 기둥이 있어 넣지 않음) ③ 캠핑 스타일 카드 `Art/Concept/camp_tone/camp_tone_style_card.png` ④ 친구 B `CHR_friend_b_sheet.png` ⑤ 민수 `CHR_friend_sheet.png` ⑥ 친구 C `CHR_friend_c_sheet.png`
- 시작 그림: 없음 (앞 장면에서 긴 깜빡임으로 넘어옴)
- **문장**: `prompt_E1-1_m2v.tpl.txt` (전문은 맨 아래 부록)
- 길이: 4초 뽑아 앞 3초(72프레임) 사용. 크레딧 **104** (m2v 초당 26, 한도 32/초)
- 받은 뒤 같이 할 일(무료): '빈 접시 근접' 멈춘 그림 E1-2 · E1-2d는 E1-1 마지막 장면으로 만든 정지 그림이라(`Tools/make_phone_stills.py`) 새 E1-1 끝으로 다시 만들어야 해요. E1-1d도 같은 영상으로.
- 사용자 메모 "＿＿＿ 좀 갖다줘 대사 없애고 생각으로" 는 이 영상과 상관없이 대사 · 위 화면 쪽 일이에요.

## 3. 두리번 "왜 이렇게 두리번거려?" (E2-2 · E2-2b)

시트: `E2_play.jpg`(앞 장면 · 지금 두리번 · 맥주 판 · 옛 렌더), `E2-2_lookaround_render.jpg` · `E2-2b_lookaround_render.jpg`(새 두리번 렌더)

### 무엇이 문제인가
- 지금 두리번(4.46초)은 새로 뽑은 것이 아니라, 앞 장면 '그릴 → 텐트로 고개 돌림'의 뒷부분을 거꾸로 2배속으로 돌렸다가 다시 앞으로 돌린 편집이에요. 그래서
  - 고개가 **텐트 → 오른쪽(모닥불이 살짝 보일 만큼, 2.0초 근처) → 텐트** 한 번뿐이고 폭도 작아요(시트 0.00 · 2.00 · 4.40초 비교).
  - 바로 앞 장면에서 본 길을 되감는 것이라 새로운 곳을 보는 느낌이 없고, 거꾸로 도는 동안 사람 동작도 거꾸로예요.
  - 친구 대사 1.65초가 고개가 돌기 **전에** 나와요(1.4~1.65초는 아직 텐트를 보는 중).
- 맥주 판도 같은 방식이라 같은 문제예요. 사람(민수 · 의자의 친구)은 진짜 사람이에요(12/13 시작 그림 덕분).

### 편집안 (0크레딧, 효과 약함)
앞 장면 전체(그릴까지 70도쯤)를 써서 텐트 → 그릴 끝까지 2.5배로 되감기 → 다시 텐트, 사이사이 0.4초 멈춤. 폭은 커지지만 같은 길 왕복이고 왼쪽(텐트 너머)은 보여 줄 수 없어요. 사용자가 "다시 뽑든 하자" 했으니 아래를 추천해요.

### 다시 뽑기
- **바탕 렌더 (만들어 둠, 저장 안 함)**: `look_around_E2-2.py`가 렌더 동안만 카메라에 고개 움직임을 더해요. 최소 저크 곡선, 정점 60도/초(규칙 한계), 좌우 합 62도(규칙 70도 이하).
  - 0.15~0.95초 오른쪽 20도(모닥불 · 장작 쪽, 위로 2도) → 0.35초 멈춤 → 1.3~2.3초 왼쪽 32도(텐트 너머 어두운 숲, 아래로 2도) → 0.35초 멈춤 → 2.65~3.0초 오른쪽 10도(다시 텐트) → 끝 1초 멈춤
  - 미리보기: `render_check/look/E2-2_base_96.mp4` · `E2-2b_base_96.mp4` (50%, 앞 장면 끝과 같은 자리에서 시작). 시트 `E2-2_lookaround_render.jpg`
  - 이 렌더는 HIDE_ARMS만 켰고 옆 가족은 화면에 안 들어와요(빨간 기둥 = 친구 C만). 실제 바탕은 100%로 다시 뽑아 써요(약 1분).
- **참고 그림**: ① 바탕 렌더 ② 시작 그림 `refs/start_E2-2_from_E2-1_end.png`(앞 장면 마지막 프레임, 맥주 판은 `start_E2-2b_from_E2-1b_end.png`) ③ 캠핑 스타일 카드 ④ 친구 B ⑤ 민수 ⑥ 친구 C
- **문장**: `prompt_E2-2_m2v.tpl.txt` (맥주 판은 맨 아래 괄호의 한 문장만 더함)
- 친구는 2.4초에 나를 돌아보고 2.8초부터 말하게 적었어요 → **대사 V20 시각을 1.65초 → 약 2.8초로** 옮겨야 해요(대사 쪽 일, 두리번이 두 번 보인 뒤).
- 길이: 4초 뽑아 약 3.6~4초 사용(지금 4.46초보다 짧아짐). 크레딧 **104**, 맥주 판 **104**
- 위험: 왼쪽으로 돌 때 새로 드러나는 어두운 숲 · 타프 기둥을 모델이 지어낼 수 있음(렌더가 있어 덜함). 빠르게 돌 때 멀리 사람이 기둥으로 스칠 수 있음(12/13 탄 고기 돌아보기 흠) → 받은 뒤 0.5배속으로 확인.

## 4. 접시 부탁 (E6-1 → E6-2 → E6-3)

시트: `E6_play.jpg`(재생 세 컷 + 옛 렌더), `E6_zoom_friend.jpg`(친구 확대), `render_check_sheet.jpg`(이 PC 렌더)

### 그림에 정확히 무엇이 나오나
- **E6-1 (3초)**: 0~1.0초 저녁을 다 먹은 테이블(큰 그릇, 고기 조각이 남은 흰 접시 두 장, 컵, 구긴 휴지, 묶은 천 자루, 검은 폰), 의자에 등 돌린 친구(기둥), 왼쪽 끝 민수 다리, 멀리 모닥불 · 장작 · 빨간 티 친구. 0.3초 "접시 좀 갖다줘". 1.0~2.3초 고개가 왼쪽 아래로 돌아 **베이지 상자(손잡이)와 초록 배낭**, 오른쪽 아래 구석에 갈색 얼룩이 잠깐. 2.3~3.0초 상자 · 배낭에 머묾. 손은 안 나옴.
- **E6-2 (3초)**: 0~1.0초 상자 · 배낭 그대로(아무 일도 없음), 1.0~2.25초 고개가 다시 오른쪽 테이블로, 1.35초 "접시는?", 2.25~3.0초 E6-1 처음과 같은 테이블 장면(기둥 친구 다시).
- **E6-3 (4초)**: 짧은 깜빡임 뒤 같은 테이블(의자는 빔 — 12/15에 기둥을 지워서) → 고개를 숙여 테이블 아래 바닥의 갈색 얼룩(양념)을 들여다봄. 위 화면 생각 "접시… 저기 있네"(E6-1 0.2초)만 있음.

### 관객이 납득하나: 아니요
1. 상자 쪽을 본 것이 "접시 가지러 가려는 것"인지 "그냥 두리번"인지 안 보여요. 손이 안 나오고 아무것도 집지 않고, 그대로 테이블로 돌아와요. **"무엇을 하다 잊었는지"가 화면에 없어요.**
2. 정신이 팔린 대상(얼룩)은 "접시는?" **뒤에** 나와요(E6-3). 순서가 거꾸로라 "딴 데 정신이 팔려 → 지적받음"이 아니라 "지적받고 → 바닥을 봄"으로 읽혀요. 얼룩을 보는 것은 행동도 아니에요.
3. 테이블에 접시가 이미 있어서 "접시 좀 갖다줘"부터 헷갈려요(깨끗한 새 접시라는 말이 그림에 없음). 위 화면 "접시… 저기 있네"도 테이블 위 헌 접시를 가리키는 것처럼 보여요.
4. 기둥: E6-2 끝 1초뿐 아니라 **E6-1 처음 1초에도** 같은 기둥이 있어요(사용자는 E6-2만 말함). 두 컷이 한 영상을 잘라 쓴 것이라 같이 고쳐야 해요.

### 고치는 안

| 안 | 내용 | 크레딧 | 판단 |
|---|---|---|---|
| ① 기둥만 | 같은 카메라로 다시 렌더, 친구 B는 숨겨 **빈 의자**(E6-3과 같아져 사라지는 문제도 없어짐, 대사는 원래 화면 밖 목소리). 이야기는 그대로 | 7초 182 (6초 156) | 기둥은 해결, 납득 문제는 그대로 |
| **② 추천: 접시 대신 마시멜로** | ①에 더해, 상자 뚜껑 위에 **깨끗한 흰 접시 더미 + 마시멜로 봉지 · 꼬치**를 Blender에서 렌더 때만 놓음. 고개가 상자로 감(접시를 가지러) → 손이 접시로 가다가 **옆의 마시멜로 봉지를 집음** → 봉지를 든 채 모닥불 쪽으로 고개를 돌림 → "접시는?". 카메라 길은 지금 렌더 그대로(상자 → 테이블 · 모닥불) | 7초 **182** (렌더 준비 무료) | 충동("더 중요한 것 같았어")이 손 동작 하나로 보임. 접시는 상자 위에 그대로 남아 '잊음'이 보임. 마트의 마시멜로 생각(`m_mallow` "마시멜로 구워먹었던 게 좋았지", 사진첩 장면 M4)과도 이어짐 |
| ③ 폰으로 | 테이블 위 검은 폰이 떨려 집어 들고 봄(Unity가 화면) | 182 + Unity 폰 자리 작업 | 캠핑 꼬리의 폰(C5)과 겹치고, 폰 든 손 · 자리 표가 일이 많음 |
| ④ 편집만 | 상자 쪽 왕복을 빼고 테이블 → 깜빡임 → 얼룩, 위 화면 "어? 양념 흘렸네… 닦아야겠다" | 0 | 기둥(E6-1 처음)은 남고, 여전히 행동이 없음 |

②를 고르면:
- **이야기**: 0.3초 (화면 밖 친구) "접시 좀 갖다줘" → 1.0~2.3초 고개가 상자로(위 화면 "접시… 상자에 있었지") → 2.3~3.4초 상자 위 접시 더미 옆에 마시멜로 봉지 → 3.4~4.0초 손이 접시로 가다 봉지를 집어 듦(위 화면 "어? 마시멜로!") → 4.0~5.3초 봉지를 든 채 테이블 · 모닥불 쪽으로 → 약 5.0초 "접시는?"(V33을 E6-2 1.35초 → 약 2.0초로) → 5.3~6초 모닥불을 보며 끝(위 화면 "지금 구워야 제맛인데"). 일기 "접시를 갖다 달라는데 딴 것부터 했다."와 맞아요.
- **E6-3(바닥 얼룩)은 빼는 것을 추천**해요. 마시멜로를 들고 모닥불을 보는 데서 끝나는 편이 뜻이 분명하고, 얼룩은 피처럼 보인다는 걱정(12/15 점검)도 사라져요. 남기려면 빈 의자끼리라 이음새는 지금처럼 짧은 깜빡임. (흐름 데이터 `build_flow.py` ENDINGS E6 clips에서 빼는 일은 다른 세션 · 승인 뒤)
- **바탕 렌더 (아직 안 만듦 — 안을 고른 뒤)**: 같은 blend, 컷 6324부터 144프레임 + 끝 24 멈춤. 렌더 때만: `HIDE_ROOTS=VAR_fsit,VAR_fsit_cup,CHR_nfam0_adult,CHR_nfam0_kid,CHR_nfam1_dad,CHR_nfam1_kid,CHR_nfam1_mom`(의자에 앉은 친구는 `CHR_friend_b`가 아니라 `VAR_fsit` = `PILLAR_fsit` + 컵 `VAR_fsit_cup`이에요. `CHR_friend_b`만 숨기면 그대로 남아요 — 확인함), `HIDE_ARMS=1`, 소품 스크립트(새로 씀): 상자 뚜껑 위 흰 원기둥 납작 5장(접시) · 흰 둥근 상자(봉지) · 가는 막대 2개(꼬치). 봉지만 3.4~4.0초에 뚜껑에서 떠올라 화면 오른쪽 아래(눈에서 약 32cm, 1인칭 규칙 4장)로 오고 그 뒤 카메라에 붙어 따라옴('렌더에 팔 넣지 않기 — 든 물건만 움직이게' 규칙). 상자 오브젝트 이름은 Blender에서 확인해야 해요.
  - 지금 카메라 그대로의 미리보기(소품 없음, 친구 B · 옆 가족 숨김): `render_check/full/E6-1+E6-2_base.mp4`
- **참고 그림**: ① 바탕 렌더 ② 겉모습 `refs/look_E6-3_0.0s.png`(빈 의자 테이블) ③ 캠핑 스타일 카드 ④ 손 시트 `CHR_hero_hands_sheet_nophone.png` ⑤ 민수 ⑥ 친구 C
- **문장**: `prompt_E6-12_m2v.tpl.txt`
- 길이: 7초 뽑아 앞 6초 사용(E6-1 3초 + E6-2 3초). 크레딧 **182**
- 위험: 손이 봉지를 쥐는 장면(손 생성은 실패가 잦음 — 12/13 라면 봉지 뜯기는 성공). 접시 더미 · 봉지를 모델이 다른 모양으로 바꿀 수 있음 → 렌더 미리보기에서 소품 크기를 사용자와 먼저 확인.

## 5. 정해 주셔야 할 것

1. 테이블 친구(E1-1): 안 A(의자에서 돌아보며 묻기) / B(맞은편에 앉히기) / C(눈 감은 동안 목소리)
2. 두리번: 새 렌더 움직임(`E2-2_base_96.mp4`)이 괜찮은지, 맥주 판까지 뽑을지(+104), 대사를 약 2.8초로 옮겨도 되는지
3. 접시 장면: 안 ①(기둥만) / ②(마시멜로, 추천) / ③(폰) / ④(편집만). ②면 바닥 얼룩 장면을 뺄지
4. 순서 · 예산: E1-1 104 → E2-2 104 → (E2-2b 104) → E6 182, 하나씩 렌더 확인 뒤

## 6. 이 폴더의 파일

| 파일 | 내용 |
|---|---|
| `E1-1_play.jpg` · `E1-1_zoom_friend.jpg` | 테이블 친구 재생 시트 · 기둥 확대 |
| `E2_play.jpg` | 그릴 → 텐트, 지금 두리번(0.5초마다), 맥주 판, 옛 렌더 |
| `E2-2_lookaround_render.jpg` · `E2-2b_lookaround_render.jpg` | 새 두리번 렌더 (기둥 = 사람 자리) |
| `E6_play.jpg` · `E6_zoom_friend.jpg` | 접시 장면 세 컷 · 기둥 확대 |
| `render_check_sheet.jpg` | 이 PC 렌더(기둥 사람) E1-1 · E2-2 · E6 |
| `render_check/look/E2-2_base_96.mp4` · `E2-2b_base_96.mp4` | 두리번 바탕 미리보기 (끝 1초 멈춤) |
| `render_check/full/E1-1_base_96.mp4` · `E6-1+E6-2_base.mp4` | 테이블 · 접시 바탕 미리보기 (옆 가족 숨김, E6은 친구 B도 숨김) |
| `E6_base_render.jpg` | 접시 장면 바탕(친구 숨김, 소품 없음) · 테이블 친구 바탕 시트 |
| `find_seated.py` | 의자 친구 오브젝트 이름 찾기 |
| `refs/*.png` | 겉모습 · 시작 그림 |
| `prompt_*.tpl.txt` | 문장 초안 ({{VID}} 등 자리표는 올린 뒤 바꿈, T-3 방식) |
| `look_around_E2-2.py` | 두리번 카메라 (렌더 때만, 저장 안 함) |
| `cam_info.py` | 카메라 · 인물 오브젝트 이름 확인용 |

## 부록: 문장 전문

### 테이블 친구 (prompt_E1-1_m2v.tpl.txt)
```
{{VID}} is only a crude low-poly 3D blockout of a first-person shot. Use it ONLY for the camera path, camera height, timing, and where each person sits or stands. Copy its camera exactly, frame by frame: the same slow lean back into my camping chair, the same small sway; the camera stays at the same place (I am sitting in my camping chair) and only tilts; no extra camera moves, no cuts, no zoom. Do NOT copy its flat colors, plain surfaces or simple shapes.

Rebuild every surface in the look of {{LOOK}} and {{STYLE}}: the same campsite at night after dinner, soft realistic 3D shading, warm orange glow from the tent and the fire pit, a dark blue sky with small stars, and pine trees. Keep every object where {{VID}} puts it: the wooden slat table in front of me with the large bowls, the white plates with a few leftover meat pieces and chopsticks, the cups, the crumpled tissues, the tied cloth sack and a small black phone; the folding chair with a tall dark backrest right behind the table; the orange tent on the left, the fire pit with flames in a black bowl, the stacked logs on the right, the dark round grill at the right edge. The top quarter of the frame stays dark: night sky and dark trees only.

THE COLORED COLUMNS ARE ONLY MARKERS FOR REAL PEOPLE. In {{VID}} every person is shown as a smooth colored column with a round pale head, with no arms and no legs. These columns only mark WHERE a person is. In the video there are NO columns, cylinders, capsules, mannequins, statues or faceless figures at all: every column becomes the matching real, living person with a real face, hair, arms, hands, legs and clothes, moving naturally. The missing arms and legs of the columns do NOT mean the people lack them.
- the GREEN column sitting in the folding chair behind the table = my friend ({{FRIEND_B}}): a young woman in an olive T-shirt and dark grey leggings, with a dark ponytail. Her face, hair and clothes match {{FRIEND_B}} in every frame.
- the NAVY-BLUE column at the far left edge = my friend Minsu ({{MINSU}}): a young man in a navy T-shirt and dark trousers. Only his body from the waist down shows at the left edge; he stands and shifts his weight.
- the DARK-RED column far away by the stacked logs = my friend ({{FRIEND_C}}): a young man in a red T-shirt; he pokes the fire with a stick.
Only these three friends are at this campsite. Nobody else anywhere: around the fire pit and in front of the far tents there are only chairs, logs, tents and the dark ground.

MY FRIEND IN THE CHAIR (the most important part, read carefully):
- 0 s to 0.5 s: she sits relaxed in the folding chair with her back to me, facing the fire, her right forearm on the armrest.
- 0.5 s to 1.0 s: she twists around in the chair toward me: her shoulders and upper body turn to her left (toward the left side of the frame), she hooks her left arm over the top of the backrest, and her head turns all the way so that her face looks back over her left shoulder straight at me. A natural turn: starts slowly, fastest in the middle, settles.
- 1.0 s to 2.2 s: looking at me, she asks me a short question: her mouth moves naturally for about one second, her eyebrows go up, a light expectant half smile, her chin tilts a little.
- 2.2 s to 4.0 s: she keeps looking at me and waits for my answer, blinking and breathing, her arm still hooked over the backrest; she tilts her head slightly as if to say "well?". She does not turn back to the fire.
From 1.0 s on her whole face is clearly visible: two eyes, nose, mouth, her ponytail falling behind her shoulder. Her legs and lower body stay hidden behind the chair and the table; under the table there are only the chair legs and the dark ground, nothing green or round.

Everyone is relaxed and alive the whole time, never stiff: elbows bend, hands move, heads turn, bodies sway a little.

HANDS: my own hands and arms never appear.
PHONE: the small phone on the table stays a plain black rectangle with a switched-off black screen the whole time; nothing lights up.
No floating particles. No readable text anywhere. No smoke bands in the sky. No new people. Stylized 3D animation look matching {{LOOK}}.
```

### 두리번 (prompt_E2-2_m2v.tpl.txt)
```
{{VID}} is only a crude low-poly 3D blockout of a first-person shot. Use it ONLY for the camera path, camera height, timing, and where each person stands or sits. Copy its camera exactly, frame by frame: the same quick head turns to the right, then to the left, then back, with the same short pauses in between; the camera stays at the same place (I am sitting in my camping chair next to the grill) and only my head turns; no extra camera moves, no cuts, no zoom. Do NOT copy its flat colors, plain surfaces or simple shapes.

START. The first frame is exactly the start image {{START}}: the tarp with the string lights, the orange tent, Minsu at the prep table under the tarp, my friend in olive in her folding chair with a cup, the table with the food, the grill with raw pork belly at the bottom right. The video continues smoothly from it in that exact look; {{STYLE}} only adds soft realistic shading and clean surfaces.

WHAT HAPPENS (first person, a restless young man who keeps looking around at every little sound):
- 0 s to 0.15 s: I look at the tent and the prep table.
- 0.15 s to 0.95 s: my head turns quickly to the right toward the fire pit and the stacked logs, as if I heard a sound there (a natural head turn: starts slowly, fastest in the middle, settles).
- 0.95 s to 1.3 s: I stop and stare at the fire pit for a moment.
- 1.3 s to 2.3 s: my head swings back past the tent and further to the left, toward the dark trees and the tarp pole at the left edge, looking a little downward, as if something rustled there.
- 2.3 s to 2.65 s: I stop and stare into the dark at the left.
- 2.65 s to 3.0 s: my head comes back a little to the right, to the tent again.
- 3.0 s to 4.0 s: I hold still with only a small breathing sway.
Wherever my head turns, the newly seen places are only what {{VID}} shows there: the fire pit, the logs, the far chairs and tents, the dark pine trees, the tarp pole and the dark ground. Nothing new appears.

THE COLORED COLUMNS ARE ONLY MARKERS FOR REAL PEOPLE. In {{VID}} every person is shown as a smooth colored column with a round pale head, with no arms and no legs. These columns only mark WHERE a person is. In the video there are NO columns, cylinders, capsules, mannequins, statues or faceless figures at all: every column becomes the matching real, living person with a real face, hair, arms, hands, legs and clothes, moving naturally. The missing arms and legs of the columns do NOT mean the people lack them.
- the NAVY-BLUE column at the prep table under the tarp = my friend Minsu ({{MINSU}}): a young man in a navy T-shirt. He stands with his back to me, bent over the prep table, cutting and arranging food with both hands the whole time.
- the GREEN column in the folding chair = my friend ({{FRIEND_B}}): a young woman in an olive T-shirt and dark grey leggings with a dark ponytail. Her face, hair and clothes match {{FRIEND_B}} in every frame.
- the DARK-RED column by the stacked logs = my friend ({{FRIEND_C}}): a young man in a red T-shirt; he picks up a log and puts it on the fire.
Only these three friends are at this campsite. Nobody else anywhere.

MY FRIEND IN THE CHAIR:
- 0 s to 2.4 s: she sits relaxed, holding a paper cup in her right hand, sipping from it, looking toward the fire.
- 2.4 s to 2.8 s: she notices me looking around and turns her head toward me (her upper body turns a little too).
- 2.8 s to 4.0 s: looking at me with a puzzled, amused half smile, she says a short sentence to me (her mouth moves naturally for about one second), then raises her eyebrows and waits. The cup stays in her hand.
Her face is clearly visible from 2.8 s on: two eyes, nose, mouth.

Everyone is relaxed and alive the whole time, never stiff: elbows bend, hands move, heads turn, bodies sway a little.

HANDS: my own hands and arms never appear.
THE GRILL: raw pink pork belly strips lie on the grate and stay raw; no tongs float anywhere.
PHONE: the small phone on the table stays a plain black rectangle with a switched-off black screen; nothing lights up.
No floating particles. No readable text anywhere. The thin dark wavy band in the sky of {{VID}} is only a faint smoke wisp: show it as very faint soft smoke or leave it out. The top quarter of the frame stays dark: night sky, string lights and dark trees only. Stylized 3D animation look matching {{START}}.

[E2-2b(맥주 판)만 바꿀 곳: START = E2-1b 끝 그림. "the table with the food" 뒤에 다음 문장을 넣음 → "Two beer cans, exactly as in the start image (dark cans with an orange label and a small cat picture), stand at the right end of the table next to the grill the whole time; they never move, and their labels show no readable text."]
```

### 접시 → 마시멜로 (prompt_E6-12_m2v.tpl.txt)
```
[전제: 렌더는 아직 없음. Blender에서 렌더 때만(저장 안 함) ① 친구 B 기둥 숨김(빈 의자, E6-3과 같음) ② 옆 가족 숨김 ③ 상자 뚜껑 위에 흰 접시 더미 · 흰 마시멜로 봉지 · 긴 꼬치 두 개를 단순한 도형으로 놓음 ④ 봉지만 3.4~4.0초에 뚜껑에서 떠올라 화면 오른쪽 아래(눈에서 약 32cm)로 오고 그 뒤 카메라에 붙어 따라옴(팔은 렌더에 없음). 카메라는 지금 E6-1 · E6-2 렌더 그대로(상자 쪽 → 테이블 · 모닥불 쪽). 렌더 144 + 끝 24 멈춤 = 7초.]

{{VID}} is only a crude low-poly 3D blockout of a first-person shot. Use it ONLY for the camera path, camera height, timing, where each person stands, and where the white bag moves. Copy its camera exactly, frame by frame: the same head turn down to the left toward the box and the backpack, the same pause, the same turn back to the right toward the table and the fire; the camera stays at the same place (I am sitting in my camping chair) and only my head turns; no extra camera moves, no cuts, no zoom. Do NOT copy its flat colors, plain surfaces or simple shapes.

Rebuild every surface in the look of {{LOOK}} and {{STYLE}}: the same campsite at night after dinner, soft realistic 3D shading, warm orange glow from the tent and the fire pit, a dark blue sky with small stars, pine trees. Keep every object where {{VID}} puts it: the wooden slat table with the large bowls, the used white plates with a few leftover meat pieces and chopsticks, cups, crumpled tissues, the tied cloth sack and a small black phone; the EMPTY folding chair with a tall dark backrest behind the table (nobody sits in it); the beige storage box with a black handle and the olive-green backpack on the ground at the lower left; the orange tent, the fire pit with flames, the stacked logs, the dark round grill at the right edge. The brown spilled sauce stain on the ground stays the same small brown shape and never turns red. The top quarter of the frame stays dark.

ON THE LID OF THE STORAGE BOX (important): a neat stack of five clean white plates, and next to it a soft, puffy, white plastic bag of marshmallows (you can see the round white marshmallows through the bag) with two long thin metal roasting skewers lying beside it. They are exactly where the simple shapes are in {{VID}}.

WHAT HAPPENS (first person, a young man sitting in his camping chair after dinner):
- 0 s to 1.0 s: I look at the table. (A friend off-screen asks me to bring clean plates.)
- 1.0 s to 2.3 s: my head turns down to the left toward the storage box where the clean plates are (natural head turn: starts slowly, fastest in the middle, settles).
- 2.3 s to 3.4 s: I look at the box lid: the stack of clean plates, and right next to it the bag of marshmallows and the skewers.
- 3.4 s to 4.0 s: my right hand comes up from the bottom of the frame and reaches toward the plates, but at the last moment it moves past them and grabs the marshmallow bag instead, lifting it up.
- 4.0 s to 5.3 s: holding the bag low at the lower right of the view, my head turns back to the right, up to the table and the fire pit with its flames behind it. The stack of plates stays behind on the box lid, untouched.
- 5.3 s to 7.0 s: I look past the table at the fire with the marshmallow bag in my hand, eager to roast; only a small breathing sway.

HANDS (read carefully). {{VID}} has NO hands and NO arms at all: only the white bag moves there on its own. Draw the viewer's own real right hand only from 3.4 s on: it holds the top of the bag, fingers wrapped around the crinkled plastic, low in the lower right of the frame, the forearm leaving the frame at the bottom edge. Hand as in {{HANDS}}: an adult hand with exactly five fingers, natural warm skin, short clean nails, no ring, no watch, a grey hoodie cuff at the wrist. Never a second hand holding the plates, never a third hand, never fingers merging into the bag, never a flat block or mitten shape. Before 3.4 s no hands appear.

THE COLORED COLUMNS ARE ONLY MARKERS FOR REAL PEOPLE. In {{VID}} every person is shown as a smooth colored column with a round pale head, with no arms and no legs. These columns only mark WHERE a person is. In the video there are NO columns, cylinders, capsules, mannequins, statues or faceless figures at all: every column becomes the matching real, living person with real arms, hands, legs and clothes, moving naturally.
- the NAVY-BLUE column = my friend Minsu ({{MINSU}}): a young man in a navy T-shirt and dark trousers, standing near the left end of the table; mostly only his legs and lower body show.
- the DARK-RED column far away by the stacked logs = my friend ({{FRIEND_C}}): a young man in a red T-shirt, poking the fire with a stick.
Only these two people are visible. The folding chair behind the table stays empty. Nobody else anywhere.

PHONE: the small phone on the table stays a plain black rectangle with a switched-off black screen; nothing lights up.
No floating particles. No readable text anywhere (the marshmallow bag has no printed words). No smoke bands in the sky. Stylized 3D animation look matching {{LOOK}}.
```
