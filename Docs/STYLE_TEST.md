# 아래 화면 스타일 정하기 · 작업 순서

> 작성: 2026-11-23. 근거: FigJam '레퍼런스' 페이지(node 2573:968)의 시안1·시안2 키비주얼, 하단 영상 레퍼런스, 생각 연출 명세 v0.1(11/23).
> `PRODUCTION_PIPELINE.md` 2장의 "로우키 실사"는 위 화면이 **발광 필라멘트** 방향일 때 정한 것이다. 위 화면이 **도트·타이포 그래픽**으로 바뀌어서 다시 본다.

---

## 1. 위 화면 시안에서 읽은 것

| | 시안1 | 시안2 |
| --- | --- | --- |
| 재료 | 컬러 타이포 박스 + 작은 **정사각형 입자** | 흰 **도트 타이포** + 검은 스트로크 덩어리 |
| 색 | 검정 바탕, 어두운 저채도 박스 → 밝아짐. 키비주얼은 회색 바탕 + 흰 도트 + **보라 포인트** | 거의 흑백 (흰 도트, 검정) |
| 전환 | 평면 글자 → 입자로 분해 → 3D 형상 | 도트 글자 → 3D 포인트 클라우드 → 그림 |

**공통 언어**: 격자 위의 점(도트·픽셀), 흑백 + 포인트 색 하나, 평면 → 입체 전환. 레퍼런스 포스터들도 모두 이 계열이다.
팀 메모(하단 영상 레퍼런스): 위와 같은 키 컬러, 분위기 있게, 저채도. 귀엽거나 밝고 쨍한 것은 피함. 위가 입체적이니 아래는 2D로 눈이 덜 피곤하게.

---

## 2. 추천: "3D로 짓고 2D처럼 보이는" 리미티드 팔레트 + 도트 그림자

| 후보 | 위 시안과의 어울림 | 1인칭·제작 | 판단 |
| --- | --- | --- | --- |
| 로우키 실사 (기존안) | 사진 질감과 그래픽 도트가 **따로 놀 위험**. 위가 그래픽이 되면서 대비보다 이질감이 커짐 | AI 영상은 실사가 가장 안정적이지만 손 변형·클립 간 흔들림 관리가 필요 | △ |
| **2D 모션그래픽 룩 (추천)** | 평면 면 분할 + 제한된 색이 도트 타이포와 같은 "그래픽" 언어. 레퍼런스 1·2(어두운 남색, 큰 그림자 면, 흰 하이라이트)가 바로 이 결 | Blender에서 툰 셰이딩·윤곽선으로 렌더하면 **구도·색·손이 완전히 통제됨** | ✅ |
| 3D 스타일 (아이소메트릭·캐릭터) | 캐릭터 애니메이션풍이라 시선이 아래로 쏠림. 아이소는 3인칭이라 1인칭과 안 맞음 | 캐릭터 제작 부담 | ✕ |
| 클레이 | 따뜻하고 귀여운 질감 = 팀이 피하자고 한 쪽 | 1인칭 클레이는 손 처리 어려움 | ✕ |

### 구체적인 룩
- **팔레트 4~5색**: 거의 검정에 가까운 남색 / 중간 회색 / 흰색 하이라이트 / 포인트 1색(시안1이면 보라, 시안2면 포인트 없이 흑백 + 따뜻한 빛 하나). 위 화면 팔레트를 **그대로 가져온다**.
- **면은 평평하게, 그림자는 크게**: 툰 셰이딩 2~3단. 물건 형태는 실루엣으로 읽히게 단순화.
- **그림자와 어두운 부분을 도트(하프톤)로**: 아래 세계가 위의 생각과 같은 점으로 만들어진 것처럼 보인다. 생각 모드로 들어갈 때 Unity가 아래 영상의 도트를 키워 **장면이 점으로 풀리며 위로 올라가는** 전환을 만들 수 있다 (작품 전체를 하나로 묶는 장치).
- 글자 없는 포장·간판은 그대로 유지 (생성 영상을 써도 안 깨짐).

---

## 3. 모델링을 먼저 해도 되나

**공간 구성(블록아웃)은 지금 해도 된다. 세부 모델링과 텍스처는 스타일을 정한 뒤에 한다.**

| 단계 | 스타일과 무관? | 이유 |
| --- | --- | --- |
| 배치·크기·카메라·구도 (블록아웃) | **무관** | 어떤 스타일이든 허브 화면에 계기가 다 보여야 하고, 카메라·프레임 체인은 같다 (`MAP_LAYOUT.md`) |
| 세부 모델링 | **달라짐** | 실사는 잔디테일·흠집·잡동사니가 많아야 사실적. 2D 룩은 반대로 **단순하고 깨끗한 실루엣**이어야 하고, 작은 물건은 오히려 지운다. 진열 상품은 단색 박스 반복으로 충분 |
| 텍스처·재질 | **달라짐** | 실사는 PBR 텍스처(Poly Haven 등). 2D 룩은 거의 단색 + 팔레트 |
| 조명 | **달라짐** | 실사는 물리 조명. 2D 룩은 그림자 모양을 디자인하는 조명 (빛 방향 1~2개) |
| 에셋 구하기 | **달라짐** | 실사 에셋을 먼저 모으면 2D로 갈 때 버림 |
| 손·몸 (MPFB) | 거의 무관 | 모델은 같고 셰이더만 바뀜 |
| 영상 방식 | **달라짐** | 실사: 렌더 → AI 사실화 → Higgsfield. 2D 룩: AI 사실화 단계가 빠지고, 카메라만 움직이는 클립은 **Blender에서 바로 애니메이션 렌더** 가능. 손 동작이 복잡한 클립만 생성 영상 |

그래서 블록아웃은 **박스와 단순한 형태로만** 만들고, 이름·컬렉션 규칙을 지켜서 나중에 어떤 스타일로든 갈아 끼울 수 있게 한다.

---

## 4. 작업 순서 (11/23 갱신: 이미지 먼저 → 모델링 원칙과 합침)

원래 순서는 "ChatGPT 이미지로 느낌을 먼저 정하고 → 그걸 참고해 모델링"이었다. 지금은 **블록아웃을 먼저 하고, 그 렌더를 구도 기준으로 넣어 이미지를 생성**한다. 이미지가 먼저라는 원칙은 그대로이고, 이미지의 구도만 실제 맵에 묶인다.

- 이미지만 먼저 뽑으면 AI가 그린 공간은 크기·배치가 제멋대로라 그대로 지을 수 없고, 허브 화면에 계기 물건이 다 들어온다는 보장도 없다.
- 블록아웃은 박스뿐이라 스타일과 무관하다 (3장). 버릴 작업이 없다.
- 블록아웃 렌더를 넣고 이미지를 만들면 **우리 카메라·배치 그대로** 느낌만 입힌 그림이 나온다 → 세부 모델링의 정확한 목표 그림이 된다.
- 스타일 3안 비교도 Blender에서 세 번 만드는 대신 **이미지 생성으로 싸게** 한다.

| 기간 | 작업 | 결과물 |
| --- | --- | --- |
| 11/23 ✅ | 블록아웃 (마트 P1, 캠핑 C1) | 허브 블록아웃 렌더 2장 (`Art/Renders/`) |
| 11/24 멘토링③ | 블록아웃 + 위 시안 두 개로 방향 피드백 | — |
| 11/23 ✅ | Codex로 후보 10장 생성 (`Art/Concept/style_test/`) → FigJam '레퍼런스' 페이지 **'아래 화면 스타일 후보'** 섹션에 후보 A~E로 게시, 팀 스탬프 투표 |
| (원래 계획) 11/24–25 | **ChatGPT 이미지**: 블록아웃 렌더 + 한국 레퍼런스 사진을 넣고 스타일 3안(실사 / 2D 리미티드 팔레트 / 2D + 도트 그림자)을 생성 → 위 화면 시안과 세로로 합쳐 비교 시트 | 허브 2곳 × 3안 = 6장 |
| 회의 | 시안·스타일 결정 → `DESIGN_LOG.md`, 룩 바이블 갱신 | — |
| 결정 후 | 고른 이미지를 목표로 세부 모델링·재질·조명, 첫 경로(시작 → M3 → C4 → E6) 키 프레임 | 키 프레임 약 14장 |
| 12/01 멘토링④ | 첫 경로 영상 | — |

### ChatGPT 프롬프트 (블록아웃 렌더를 첫 번째 이미지로 첨부)

공통 앞부분:
> `Image 1 is a grey 3D blockout of my scene. Keep its exact camera angle, lens, horizon height and the position and size of every object. Replace the grey boxes with real objects as described. Use the other attached photos only as reference for how a Korean hypermarket / Korean auto-campsite looks. No readable text, no logos, no faces. 16:9.`

마트 허브에서 박스가 무엇인지:
> `Boxes: center = butcher counter with refrigerated showcase of packed pork belly; left = food sampling booth with a little steam; right front = promotion pallet stacked with bundled snack packs and a 1+1 sign without letters; right back = toy island with brick-toy boxes; left and right edges = tall shelves densely packed with colorful products; top = two hanging aisle category signs (blank), exposed dark ceiling with rows of bright linear lights; bottom = front of my chrome wire shopping cart with red corner caps. A few shoppers blurred.`

캠핑 허브에서 박스가 무엇인지:
> `Boxes: bottom center = low charcoal brazier with a grill grate and pork belly, my right hand holding tongs; behind it = low wooden roll table with stainless bowls, lettuce and perilla leaves, kimchi, paper cups, a supermarket plastic bag, a phone face down and a small bluetooth speaker; right = fire pit with flames and a stack of firewood; left = beige dome tent glowing from inside and a beige hexa tarp with warm string lights and a hanging lantern; empty low relax chairs; gravel ground; night, dark navy sky with far pine silhouettes, thin grill smoke rising into the open sky in the top center.`

스타일 끝부분 (하나씩 바꿔서 3번 생성):
1. 실사: `Cinematic photograph, 24mm, low-key, warm practical lights, subtle film grain.`
2. 2D 리미티드 팔레트: `Flat 2D motion-graphic illustration, cel shading with 2-3 tones, large graphic shadow shapes, clean simplified silhouettes, limited palette of near-black navy #0B0D14, mid grey, off-white highlights and one accent color [시안1: violet #8E6CFF / 시안2: none, only warm light], low saturation, moody.`
3. 2D + 도트 그림자: 2번 끝에 `Shadows and dark areas rendered as a regular halftone dot pattern, like dot-matrix typography.`

## 5. 같이 정해야 할 것
- ~~위 화면을 어디서 그리나~~ → Unity로 확정 (11/23). 연출 명세는 팀이 Unity 기준으로 수정.
- 시안1 / 시안2 중 무엇으로 가는지 → 아래 화면 포인트 색이 정해진다.

---

## 6. 색 운영 제안 (11/23): 한 가지 색이 아니라 "역할이 정해진 여러 색"

위 화면 시안(특히 시안1의 컬러 박스)이 여러 색을 쓰므로, 아래 화면도 포인트 색을 하나로 묶을 필요는 없다. 대신 **색마다 역할을 정한다.**

| 역할 | 비율 | 색 | 규칙 |
| --- | --- | --- | --- |
| 바탕 (현실) | 약 60~70% | 남색 검정 `#0B0D14`, 회색 2~3단, 미색 하이라이트 | 두 챕터 공통. 채도 거의 0 |
| 빛 | 약 20% | 따뜻한 호박색 하나 (예: `#F2A65A`) | **실제 광원과 그 빛을 받은 면에만.** 형광등·랜턴·불·줄조명. 포인트 색으로 쓰지 않는다 |
| 생각 색 (포인트) | 10% 이하 | 위 화면의 생각 색과 **같은 색표** (시안에서 4~6색을 뽑아 아래용으로 채도만 낮춤) | 생각의 계기가 되는 물건에만 작게. 한 화면에 동시에 보이는 건 1~2색 |

### 생각 색이 아래로 "새어 나오는" 연출
- 평소 아래 화면은 거의 무채색 + 빛. 생각의 계기 물건(고기, 할인 POP, 레고, 폰…)에만 그 생각의 색이 **아주 옅게** 있다.
- 관객이 위에서 어떤 생각을 응시하면 아래의 해당 물건 색이 **진해지고**, 선택하면 결과 영상에서 그 색이 장면을 이끈다.
- 색이 곧 "주의가 끌려가는 곳"이 되어 ADHD 주제(자극에 시선이 끌림)와 맞고, 위·아래가 같은 색표로 묶인다.

### 챕터별 색 흐름 (컬러 스크립트)
| 장면 | 색 |
| --- | --- |
| 마트 | 차가운 형광 빛 + **생각 색이 여기저기 많이** (산만함). 그래도 한 화면 2색 이내 |
| 캠핑장 | 따뜻한 불빛 위주, 생각 색은 **하나씩 천천히** (마음 떠돎) |
| 증상 엔딩 | 증상마다: E2는 색이 여기저기 튐, E4는 모든 색이 섞여 하얗게, E1은 색이 빠져 회색 등 |

### 제작 방법
- Blender: 물건별 재질 색으로 넣고, 허브 프레임은 **생각 계기 물건마다 마스크(오브젝트 ID) 패스**를 함께 렌더한다.
- Unity: 생각 모드 정지 화면에서 마스크로 해당 물건 색만 올리고 내린다 (영상 다시 만들 필요 없음).
- 위 화면 팀과 **생각 색표 하나를 공유**한다 (색 이름·HEX를 이 문서와 `THOUGHT_SCREEN.md`에 같이 적기).

근거: Pixar 컬러 스크립트(장면별 색 흐름), 「월-E」(팔레트를 좁혀 첫 초록 식물을 돋보이게), 「인사이드 아웃」(현실은 흐리고 제한된 색, 머릿속은 선명한 색 + 감정마다 색), 선택적 색(「쉰들러 리스트」의 빨간 코트), 60-30-10 비율.

---

## 7. 투표 결과 (11/23): C·E 선택 → "C로 만들고, 도트는 Unity가 얹는다"

팀 투표로 **C (2D·시안2 색)** 와 **E (2D+도트·시안2 색)** 가 뽑혔다. 둘 다 시안2 색(흑백 + 광원의 따뜻한 빛 하나)이고, 차이는 그림자의 도트뿐이다.

**확정**: 2D 리미티드 팔레트, 시안2 색. 세부 모델링·재질·조명의 목표 그림은 `mart_flat_s2_v01.png`, `camp_flat_s2_v01.png` (C).

**도트는 굽지 않고 Unity 후처리로 얹는다.** C 이미지에 후처리만 해서 E와 같은 결과가 나오는지 시험했다 (`Tools/halftone_preview.py`, 결과 `Art/Concept/style_test/*_C_dotpost_L*_v01.png`).

| 단계 | 결과 | 쓰는 곳 |
| --- | --- | --- |
| 0 | C 그대로 | 집중하고 있는 순간 (현실이 또렷함) |
| 1 (칸 9px, 어두운 곳만) | E와 거의 같음 | 평소 아래 화면 |
| 2 (칸 14px, 밝은 곳까지) | 장면이 큰 점으로 풀리고 광원만 남음. 시안2 도트 타이포와 같은 결 | 생각 모드로 넘어가는 순간, 엔딩 |

- 그래서 C냐 E냐를 지금 고를 필요가 없다. **영상은 C로 만들고, 도트 세기는 Unity에서 0~2 사이로 움직인다.** 실제 투사 크기에서 보고 평소 값을 정한다.
- 영상에 도트를 구우면 카메라가 움직일 때 점이 깜빡이고(모아레), 나중에 세기를 못 바꾼다.
- 아주 어두운 곳에는 점을 찍지 않는다 → 아래 화면 위 1/4이 시끄러워지지 않는다.

### 6장 색 운영 수정 (시안2 기준)
시안2 위 화면은 흑백이라 "생각 색(색상)"을 따로 두지 않는다. 역할은 그대로 두고 생각 신호를 **색 대신 도트**로 바꾼다.

| 역할 | 시안2 기준 |
| --- | --- |
| 바탕 | 남색 검정 `#0B0D14`, 회색, 미색 (그대로) |
| 빛 | 따뜻한 주황 하나, 광원과 빛 받은 면에만 (그대로) |
| 생각 신호 | 생각의 계기 물건 주변만 도트가 **먼저** 커진다. 응시하면 그 물건이 점으로 풀려 위로 올라가는 연출. 마스크(오브젝트 ID) 패스는 그대로 필요 |

- 위 화면 팀이 시안2에 색을 더하기로 하면 6장의 생각 색표를 다시 쓴다.
- 카트 손잡이의 빨강처럼 현실 물건 고유의 색은 아주 작게만 허용한다 (주황 빛과 겹치지 않게).
