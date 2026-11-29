# Higgsfield 영상 생성 명세서

> 영상은 팀원이 Higgsfield에서 직접 생성한다. 이 문서는 그대로 따라 할 수 있게 컷마다 입력 파일, 프롬프트, 설정, 확인할 점을 적는다.
> 시작·끝 프레임은 Blender에서 렌더해 저장소에 올려 둔다 (경로는 저장소 루트 기준).
> 생성할 때마다 `Docs/SHOT_LOG.md`에 한 줄 적는다: 컷 / 버전 / 모델 / 길이 / 크레딧 / 결과(채택·버림) / 메모.

## 공통 규칙

| 항목 | 값 |
| --- | --- |
| 화면비 · 해상도 | 16:9, 1080p (모델이 지원하는 가장 높은 값) |
| 길이 | 컷의 예상 시간에 가장 가까운 값 (보통 5초) |
| 모델 | **시작 프레임과 끝 프레임을 둘 다 넣을 수 있는 모델**을 고른다. 고른 모델 이름을 SHOT_LOG에 적는다 |
| 소리 | 끔 (소리는 따로 만든다) |
| 프롬프트 | 영어. 움직임 하나만 쓴다. 장소·물건 묘사는 프레임이 이미 갖고 있으니 반복하지 않는다 |
| 저장 | `Art/Video/{test 또는 장소}/{컷ID}_{시험ID}_v{번호}.mp4` |
| 다시 생성 | 같은 설정으로 최대 2번까지. 그래도 안 되면 메모를 남기고 멈춘다 |

프롬프트 끝에 항상 붙이는 문장 (스타일 고정):
```
Keep the flat 2D illustration style of the input frames exactly: flat solid colors, 2-3 tone cel shading, no gradients, no added texture, no film grain, no lighting change. Objects stay rigid and keep their shape; nothing morphs, appears or disappears. No readable text changes.
```

---

## 시험 1회차: 어느 방식으로 갈지 정하기 (컷: M1 접근)

**컷 내용**: 허브 화면에서 카트를 밀고 정육 쇼케이스 앞까지 걸어간다 (약 5m, 5초). 허브에서 출발하는 컷이라 결과가 여섯 분기 전부에 적용된다.

두 방식을 **같은 모델, 같은 프롬프트, 같은 길이**로 한 번씩 만든다.

### T1. 회색 구도 렌더 + 키비주얼 레퍼런스 (먼저 해 보기로 한 방식)

1단계: 이미지 (스타일 입히기, 2장)

| | 구도 입력 | 스타일 레퍼런스 | 결과 저장 |
| --- | --- | --- | --- |
| 시작 | `Art/Renders/mart/hf_test/M1_start_grey.png` | `Art/Concept/style_test/mart_flat_s2_v01.png` | `Art/Renders/mart/hf_test/M1_start_styled.png` |
| 끝 | `Art/Renders/mart/hf_test/M1_end_grey.png` | 위와 같음 + **방금 만든 시작 결과**도 레퍼런스로 | `Art/Renders/mart/hf_test/M1_end_styled.png` |

이미지 프롬프트:
```
Image 1 is a grey 3D render of my scene from a first-person camera. Keep its exact camera angle, composition, and the position, size and shape of every object. Repaint it in the visual style of the reference image: flat 2D motion-graphic illustration, cel shading with 2-3 tones, near-black navy, greys and off-white, with warm orange only from light sources and the meat. Do not add or remove any object. No people. No readable text. 16:9.
```

2단계: 영상

| 시작 프레임 | 끝 프레임 | 저장 |
| --- | --- | --- |
| `M1_start_styled.png` | `M1_end_styled.png` | `Art/Video/test/M1_T1_v01.mp4` |

### T2. Blender에서 색까지 입힌 렌더 (비교용)

| 시작 프레임 | 끝 프레임 | 저장 |
| --- | --- | --- |
| `Art/Renders/mart/hf_test/M1_start_toon.png` | `Art/Renders/mart/hf_test/M1_end_toon.png` | `Art/Video/test/M1_T2_v01.mp4` |

### 영상 프롬프트 (T1, T2 공통)
```
First-person view. I slowly push the shopping cart forward and walk toward the butcher counter, then come to a gentle stop in front of it. Natural human walking: subtle head bob, steady gaze on the meat showcase, smooth start and smooth stop. The cart stays in front of me at the bottom of the frame.
```
+ 공통 규칙의 스타일 고정 문장.

### T2b. 사람이 지나가는지 (선택, T2가 괜찮을 때만)
T2와 같은 입력에 프롬프트 한 문장을 더한다. 저장: `Art/Video/test/M1_T2b_v01.mp4`
```
One shopper, seen from behind and drawn in the same flat illustration style, walks across the far background from right to left and exits the frame before the end. Slightly out of focus.
```

### 확인할 점 (영상마다 ○ / △ / ×)

| # | 볼 것 | 왜 |
| --- | --- | --- |
| 1 | 마지막 프레임이 끝 프레임과 같은가 | 다음 컷과 이어 붙일 수 있는지 |
| 2 | 첫 프레임이 허브 화면과 같은가 | 허브 화면에서 생각 고르기가 끝나고 바로 이어지는지 |
| 3 | 선반 상품, 시계 숫자, 1+1 표지, 카트 철망이 일그러지거나 깜빡이지 않는가 | 평면 그림에서 가장 잘 깨지는 곳 |
| 4 | 평면 색이 유지되는가 (그라데이션·질감·그림자가 새로 생기지 않는가) | 스타일 유지 |
| 5 | 걷는 느낌이 사람 같은가 (출발·정지, 흔들림) | Blender 직접 렌더와 비교할 핵심 |
| 6 | (T1만) 시작과 끝에서 같은 물건의 모양·개수가 같은가 | 두 장을 따로 스타일 입힌 방식의 약점 |
| 7 | (T2b만) 사람이 자연스럽고, 끝나기 전에 화면에서 나가는가 | 사람을 프롬프트로 넣을 수 있는지 |

### 결과에 따라
| 결과 | 다음 |
| --- | --- |
| T1이 1~6 모두 괜찮음 | Blender는 형태와 구도까지만. 색은 이미지 단계에서 입힌다. 단, 허브 화면 두 장은 한 번 만든 이미지를 고정해서 계속 쓴다 |
| T2만 괜찮음 | Blender에서 색까지 입히고 시작·끝 프레임을 렌더. 영상 생성은 움직임만 맡는다 |
| 둘 다 3·4번에서 깨짐 | Blender 직접 렌더 (1인칭 카메라 규칙 `Tools/blender_fp_camera.py`) |
| 5번만 아쉬움 | 프롬프트의 걷는 묘사를 고쳐 한 번 더 |

---

## 시험 2회차 (11/26 확정): A 방식 한 컷 — S1-1

**A로 확정 (11/26)**: B(색 입힌 렌더를 바로 영상) 비교 없이 A로 간다. 회색 렌더 → 이미지 모델로 비주얼 입히기(시작 · 끝 두 장) → 시작 · 끝 프레임 영상.
담당: 성민수 (Higgsfield 유료 계정). **바로 쓰는 묶음: `Art/Video/test/S1-1_package/`** — 회색 렌더 두 장, 스타일 레퍼런스, `1_image_prompt.txt`, `2_video_prompt.txt`, 짧은 설명 `README.md`.

| 단계 | 모델 | 입력 | 결과 |
| --- | --- | --- | --- |
| 1 이미지 | GPT Image 2.6 (high, 2K, 16:9, 약 2크레딧) | 회색 렌더 + `style_ref.png`(시안2 평면, `Art/Concept/style_test/mart_flat_s2_v01.png`). 끝 이미지는 시작 결과도 레퍼런스로 | `S1-1_start_styled.png`, `S1-1_end_styled.png` |
| 2 영상 | MAGI-2 (6초 1080p, 약 15크레딧), 별로면 Seedance 2.5 omni_reference (약 96크레딧) | 1단계 두 장 + `2_video_prompt.txt` | `Art/Video/test/S1-1_A_v01.mp4` |

확인할 점과 다시 뽑는 기준은 묶음의 `README.md`. 본 제작도 같은 순서: Blender 회색 렌더(`view_layer.material_override` 회색 확산 재질, 1920×1080) → 이미지 → 영상. **허브 화면처럼 여러 컷이 공유하는 프레임은 이미지를 한 번 만들어 고정해서 계속 쓴다.**

---

## 본 제작 1단계: 키프레임 이미지 (11/26 준비 완료)

**작업표: `Art/Renders/keyframes/manifest.html`** (브라우저로 열기). 모든 컷의 시작 · 끝 프레임 185개 중 같은 화면을 묶어 **만들 이미지 101장**(마트 39 · 캠핑 62, 약 202크레딧).
- 회색 렌더 1920×1080: `Art/Renders/keyframes/{mart,camp}/{컷}_{start|end}.png` (용량 때문에 저장소에 안 올림. 다시 만들기: `blender_cut_frames.render_cuts_async(..., pct=75, samples=32, out=..., grey=True)`. 계산대 · 차 안은 노출 -1.4~-1.6, 냉장고는 +1.4로 렌더함)
- 같은 화면 판정은 좌표 파일 기준 (카메라 · 렌즈 · 카트 · 손에 든 것 · 숨김 · 상태가 같으면 한 장). 폰은 화면 내용을 Unity가 그리므로 한 장을 같이 씀.
- 첨부 순서: 1 회색 렌더 / 2 스타일(마트 · 낮 = `mart_flat_s2_v01.png`, 캠핑 밤 = `camp_flat_s2_v01.png`) / 3 같은 프레임의 색 콘티(얼룩 · 고기 색 · 라벨처럼 색으로만 있는 정보) / 4 장면의 허브 이미지 / 5 같은 컷의 시작 이미지(끝 프레임만).
- 손은 프롬프트로 넣음: 폰 · 물건을 든 프레임은 그 손, 카트만 있는 프레임은 카트 손잡이를 쥔 두 손 (회색 후드 소매, 맨손).
- 저장: `Art/Renders/keyframes/{mart,camp}/styled/{번호}_{컷}_{start|end}.png`. 다시 만들기: `python Tools/build_keyframe_manifest.py`.
- 영상 단계(성민수)는 이 이미지들이 나온 뒤 `manifest.json`의 `uses`로 컷마다 시작 · 끝 이미지를 찾아 씀.

---

## 제작 범위 (11/26)

컷마다 만드는 방식과 난이도를 좌표 파일(`kind` · `level` · `how`)에 붙였다 (`python Tools/tag_cuts.py`). 팀 페이지 `storyboard_view.html` 카드의 배지와 같다.

| 방식 | 수 | 만드는 법 |
| --- | --- | --- |
| 영상 · 쉬움 | 44 | 카메라만 움직임 (걷기, 고개 돌리기, 일어나기, 거의 안 움직임) |
| 영상 · 보통 | 8 | 손에 든 물건이 화면 아래에서 한 방향으로만 움직임 |
| 영상 · 어려움 | 9 | 손이 물건을 다룸 / 시간이 빨리 흐름 / 사람이 다가옴. 다시 뽑을 횟수를 넉넉히 |
| 근접 이미지 | 9 | 영상 생성 없음. 가까운 정지 이미지 한 장 + Unity의 미세한 흔들림 (2~3초) |
| 폰 화면 | 19 | 영상 생성은 "폰을 드는 영상" 장면당 하나(마트 · 차 · 캠핑 = 3개)만. 마트는 **주머니에서 폰을 꺼내 가슴 높이로 드는** 영상(카트에 폰을 두지 않음), 차는 이미 손에 든 채, 캠핑은 테이블에서 듦. 나머지는 폰 근접 이미지 + Unity 화면 |

**영상으로 생성할 것: 61 + 폰을 드는 영상 3 = 약 64개 (그중 어려움 9).**

어려운 컷과 만드는 법:
| 컷 | 만드는 법 |
| --- | --- |
| M2-1b → M2-1c | 시식 컵이 입 쪽으로 올라오다 컷 → 컵이 내려가며 "맛있네" |
| M2-2 | 라면 묶음을 들어 봄 → 물건을 따라 카트로 시선이 내려감 |
| M3-2 | 고정 카메라. 시계 숫자와 진열 변화는 편집으로 빨리 감기 |
| M6-2 | 냉장고 문이 열리다 컷 → 캔이 화면으로 들어옴 |
| E5-2 → E5-2c | 봉지를 들어 뜯기 시작하다 컷 → 코펠이 그릴 위에 |
| E5-2b | 캔을 따는 순간 컷 → 들어 올려 건배 |
| T-3 | 친구(마네킹 자리)가 다가옴. 얼굴 없음, 화면 가장자리까지만 |

규칙:
- 한 컷에 움직임 하나, 4~5초. 한 번의 걷기 이동만 5~7초 한 컷.
- 손 동작은 건너뛰지 않고 **동작 도중에 컷**을 바꾼다.
- 폰 근접 이미지는 엄지가 화면 아래 가장자리에 걸친 손으로 생성한다. 화면은 꺼진 상태로 둔다.
- 오프닝(O-3) 첫 폰 화면은 지나간 알림 "ADHD 약 먹기 · 오전 8:00" → 넘기면 메모. 글자는 Unity가 그린다.
- 마트의 진동("(진동) 뭐지 연락왔나")은 화면에 보이지 않는 주머니 속 진동음(드르륵)과 알림음으로 알린다. 영상에는 폰이 나오지 않는다.
- 폰 화면은 세 겹으로 쌓는다 (아래부터): ① 손과 폰 근접 이미지 ② Unity가 그리는 화면 내용(폰 화면 영역 안으로 잘라 냄) ③ 같은 이미지에서 오려 낸 엄지 조각(화면 위에 겹친 부분만, 투명 배경 PNG). 엄지가 화면보다 위에 있어서 화면이 손을 덮지 않는다. 누를 때는 ③만 움직인다.
- 근접 이미지를 넘길 때 함께 넘길 것: 원본 이미지, 엄지 조각 PNG, 폰 화면 네 꼭짓점의 위치(픽셀).
- 추가 물건은 테이블 위에서 "마트 봉지"로 통일하고, 봉지 안이 보이는 근접 이미지만 라면 · 맥주로 나눈다.

---

## 본 제작 2단계: 영상 (11/29 준비 완료)

키 프레임 101장이 모두 나왔다. 영상 명세는 **`Docs/VIDEO_SPEC.html`** (브라우저로 열면 그림이 보인다. 같은 내용의 글 판은 `Docs/VIDEO_SPEC.md`. 영상 69개, 컷마다 시작 · 끝 그림, 길이, 프롬프트, 볼 것, 저장 위치).
- 모델은 MAGI-2 (1080p, 초당 2.5크레딧, 한 번씩 약 820크레딧). 안 되는 컷만 Seedance 2.5.
- 그림은 1672×941 그대로 넣고 영상에서 1080p로 받는다 (그림을 따로 키우지 않음).
- 먼저 5개(S1-1 · MA-2 · C4-1 · C6b-1 · M2-1b)를 뽑아 모델과 프롬프트를 확정한 뒤 나머지를 묶음별로.
- 고칠 때: `Tools/build_video_spec.py`의 `JOBS`를 고치고 다시 실행. 기록은 `Docs/SHOT_LOG.md`.

---

## 컷 명세 양식 (시험 뒤 본 제작에서 사용)

```
### {컷ID} {제목}
- 시작 프레임: 
- 끝 프레임: 
- 길이: 
- 영상 프롬프트: 
- 특히 볼 것: 
- 저장: 
```
