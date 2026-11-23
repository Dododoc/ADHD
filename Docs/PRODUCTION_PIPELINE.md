# 영상 제작 파이프라인 설계 (아래 화면 · 시네마틱)

> 작성: 2026-11-19. 대상: 아래 화면(1인칭 상황 영상) 27~29개 클립. 시나리오는 `SCENARIO.md`의 최신안(마트 → 캠핑장, M1~M6 · C1~C6 · E1~E6)을 따른다.
> 목표: 그래픽의 화려함보다 **이질감 없는 완성도**. 위 생각 투사면과 아래 영상이 한 작품처럼 보이고, 클립 28개가 한 편의 영화처럼 이어져야 한다.

---

## 1. 제안받은 작업 순서 분석

| 단계 | 그대로 좋은 점 | 문제가 될 수 있는 점 | 조정 |
| --- | --- | --- | --- |
| 1 레퍼런스 리서치 | 필수 | 범위가 넓으면 끝이 안 남 | "룩 바이블" 한 장으로 끝내기 (3장) |
| 2 키 비주얼 | 위 투사면 시안이 이미 많음 | 위 화면만 정하고 아래 화면 톤을 안 정하면 나중에 충돌 | **위·아래를 같이 놓고** 정함. 아래 화면 키 프레임 2장(마트 허브, 캠핑 허브)까지가 키 비주얼 |
| 3 맵 설계 | 공간 구조가 있어야 연속성이 생김 | 맵 전체를 만들면 작업량 폭증 | **샷 리스트를 먼저** 쓰고, 카메라에 보이는 곳만 짓는다 (세트 방식) |
| 3' ChatGPT 이미지 | 분위기 잡기에 빠름 | 생성 이미지는 공간 구조가 매번 달라서 그대로 따라 지으면 안 맞음 | 컨셉 아트(분위기·색·소품 목록)로만 쓰고, 구조는 4장의 평면도를 따름 |
| 4 Blender 맵 | 카메라·구도를 정확히 반복할 수 있음 | 마트 진열 상품 수천 개를 직접 모델링하면 못 끝냄 | 무료 에셋(Poly Haven, Fab/Megascans, BlenderKit, Sketchfab CC) + 진열은 배열(array)·인스턴싱. 내가 할 일은 레이아웃·카메라·라이팅 |
| 5 Unity 배치 | 최종 런타임은 Unity | **키 프레임 촬영은 Unity URP보다 Blender Cycles가 훨씬 사실적**. Unity로 옮기는 단계가 품질은 낮추고 일만 늘림 | 키 프레임은 **Blender에서 바로 렌더**. Unity는 완성 영상 재생 + 생각 연출 + 시선 입력만 담당 |
| 6 시작·끝 프레임 | Higgsfield 계열 모델은 시작·끝 프레임 지정이 핵심 기능 | 3D 렌더 그대로 넣으면 "CG 티"가 영상에 남음 | 렌더 → **AI 사실화(img2img)** → 최종 키 프레임 (5장) |
| 7 Higgsfield 영상 | 실사 질감, 카메라 움직임 | 손 모양 변형, 한글 간판 깨짐, 클립마다 색감 다름 | 손·글자·색 규칙 (6장), 생성 후 통일 보정 (7장) |
| 8 연동 | — | 해상도·화면비·길이를 늦게 정하면 다시 뽑아야 함 | **사양을 1주차에 고정** (8장) |

**가장 큰 추천 두 가지**
1. **Unity 촬영 단계를 빼고 Blender → AI 사실화 → Higgsfield**로 간다. 품질도 오르고 단계도 줄어든다.
2. **한 경로 먼저 끝까지 (버티컬 슬라이스)**. 예: 시작 → M3 → C4 → E6 한 줄을 11/24 멘토링 전에 완성해서 톤·비용·소요 시간을 실측한 뒤 나머지를 찍는다. 28개를 한꺼번에 시작하면 톤이 어긋났을 때 전부 다시 해야 한다.

---

## 2. 키 비주얼: 어떤 풍이 어울리나

### 위 투사면 레퍼런스에서 읽은 것 (FigJam '레퍼런스' 페이지)
팀이 좋아요를 누른 시안(민수 이미지 시안, 지우 이미지 시안)의 공통점:
- **검정 바탕 + 발광하는 가는 선**: 흰색·샴페인 골드 필라멘트, 연기처럼 휘는 곡선
- 모티프: **빛의 폭포**(위에서 아래로 쏟아지는 세로 빛줄기), **연기 속 백합**, **해파리**, 별·입자
- 작은 한글 단어가 흩어져 떠다니고, 응시하면 모여서 형태가 됨 (점 → 단어 모양, 단어 → 그림)
- 포인트 색은 은은한 보라·핑크, 채도는 낮음. 피드백: "더 몰입도 있게 공간감이 느껴졌으면"

### 추천: "밤의 실사 시네마" (로우키 실사 + 필름 룩)

| 후보 | 위 화면과의 어울림 | 영상 생성 안정성 | 판단 |
| --- | --- | --- | --- |
| **A. 로우키 실사 (추천)** | 위 화면의 검정 바탕·따뜻한 빛과 그대로 이어짐 | 실사가 생성 모델이 가장 잘하는 영역 | ✅ |
| B. 스타일라이즈 3D (픽사풍 등) | 발광 필라멘트와 질감이 따로 놂 | 클립 간 스타일 흔들림이 큼 | ✕ |
| C. 애니·일러스트풍 | 텍스트 아트와는 어울리나 "실제 내 일상"이라는 공감이 약해짐 | 손·사물 일관성 낮음 | ✕ |

**왜 실사인가.** 이 작품의 메시지는 "평범한 일상 뒤의 머릿속"이다. 아래는 **누구나 아는 현실**이어야 위의 **비현실적인 생각**이 대비된다. 둘 다 그래픽이면 대비가 사라진다.

**어떻게 이질감을 없애나: 빛을 공유한다.**
위 투사면의 모티프를 아래 장면 속 실제 빛에서 가져온다.

| 아래 장면의 실제 빛 | 위 투사면의 모티프 |
| --- | --- |
| 캠핑장 그릴 연기 | 연기처럼 휘는 필라멘트 |
| 모닥불·랜턴의 주황빛 | 샴페인 골드 발광 |
| 밤하늘의 별 | 떠다니는 입자 |
| 마트 천장 형광등 줄 | 위에서 쏟아지는 빛의 폭포 |
| 스파클러 (E5) | 불꽃처럼 퍼지는 글자 |

특히 **캠핑장은 머리 위 곡면이 곧 밤하늘**이 된다. 위로 올라가는 연기가 곡면으로 이어지고, 별이 생각 입자가 된다. 작품 전체에서 가장 강한 장면이 될 수 있으니 C4 · E6 · 엔딩 연출에서 적극적으로 쓴다.

### 룩 바이블 (한 장으로 고정할 값)

> 11/23 스타일 결정: **2D 리미티드 팔레트, 시안2 색** (`STYLE_TEST.md` 7장). 아래 표의 실사 전제 항목(피사계 심도·필름 그레인·물리 조명)은 2D 기준으로 바꿨다. 목표 그림 `Art/Concept/style_test/*_flat_s2_v01.png`.

| 항목 | 값 |
| --- | --- |
| 전체 톤 | 로우키, 검정은 완전히 떨어뜨리지 말고 아주 어두운 남색(#0B0D14 근처) |
| 색 | 바탕은 흑백(남색 검정 `#0B0D14` · 회색 · 미색 `#EDEBE6`), 색은 광원의 따뜻한 주황 하나뿐. 셀 셰이딩 2~3단, 큰 그림자 면 |
| 마트 | 한국 대형마트 그대로 (11/23 레퍼런스): 밝은 줄 조명, 노출 천장, 반짝이는 바닥, 빽빽한 진열, 1+1 행사 POP, 매달린 분류 간판. **자극이 많은 게 이 챕터의 핵심**이라 밝게 두고, 생각 모드에서 Unity가 채도·밝기를 뺀다 (위 1/4도 이때 어두워짐) |
| 캠핑장 | 해 진 직후 블루아워 → 밤. 한국 오토캠핑장 (11/23 레퍼런스): 파쇄석 사이트, 베이지 타프·텐트, 로우 롤테이블 + 릴렉스 체어, 스텐 그릇 상차림, 전구 줄조명, 가까운 옆 사이트 불빛. 화로대·랜턴·줄조명의 주황빛이 주광, 주변은 깊은 남색 |
| 렌즈 | 1인칭 시점 기준 환산 24~28mm. 카메라 높이는 장면별로 **서 있을 때 160cm / 앉아 있을 때 110cm** |
| 피사계 심도 | 쓰지 않음 (2D 룩은 전부 선명). 주목은 빛과 도트로 만든다 |
| 질감 | 질감 노이즈 없음. 그림자 도트는 영상에 굽지 않고 Unity 후처리(0~2단계) |
| 움직임 | 손에 든 카메라처럼 아주 약한 흔들림. 인터랙션 직전·직후 프레임은 **고정** |
| 금지 | 읽을 수 있는 한글 간판·포장 글자 (생성 모델이 깨뜨림), 등장인물 얼굴, 과한 채도 |

---

## 3. 레퍼런스 리서치 범위 (1~2일)

정해진 질문에만 답한다.
1. **1인칭 영상 문법**: 「하드코어 헨리」, 「Enter the Void」, 「잠수종과 나비」의 시점 숏, 게임 「What Remains of Edith Finch」의 생각 텍스트 연출. → 손이 화면에 들어오는 비율, 시선 이동 속도
2. **ADHD 내면 묘사**: 웹툰 「덤벙덤벙 내인생」, 「만약은 없다」 13화 (보드에 있음). → 어떤 순간을 웃기게, 어떤 순간을 무겁게 그렸나
3. **마트·캠핑 실사 색감**: 한국 대형마트 마감 시간 사진, 겨울 캠핑장 밤 사진. → 룩 바이블 색값
4. **AI 영상 결과물 사례**: Higgsfield 등에서 시작·끝 프레임으로 만든 1인칭 클립. → 손 변형, 카메라 이동 한계

결과물: 룩 바이블 1장 + 레퍼런스 보드 1장 (FigJam '레퍼런스' 페이지에 섹션 추가).

---

## 4. 맵 설계

> **11/22 좌표로 확정 → `MAP_LAYOUT.md`가 기준.** 아래 그림은 처음 구상(참고용)이며 위치가 일부 바뀌었다 (정육 코너 왼쪽으로, 장난감 섬 앞으로, 캠핑장 타프·텐트를 왼쪽 뒤로). 클립별 연출은 `STORYBOARD.md`.

원칙: **허브 프레임 하나에서 모든 1차 생각의 계기가 보여야 한다.** 화면이 멈추는 그 한 장면 안에 고기 매대, 할인 행사, 시식 코너, 레고 코너, 폰이 다 들어 있어야 관객이 "저걸 보고 이 생각이 났구나"를 이해한다. 그래서 맵은 허브 카메라를 중심으로 짠다.

### 4-1. 마트 (1층, 약 30m × 20m 중 촬영 구역만 제작)

```
                       [유리문 · 주차장 (고양이)]
                                  │
 ┌────────────────────────────────┴──────────────────────────────┐
 │ [캠핑·시즌 매대: 장작·숯·마시멜로]      [입구]      [카트 보관] │
 │                                           │                     │
 │   [채소·쌈 코너]                          │ P0 시작              │
 │                                           ▼                     │
 │   ┌──────── 메인 통로 (넓음, 사람 흐름) ───────────────┐         │
 │   │                                                   │         │
 │   │  [시식 코너]      ★ P1 허브 카메라 ★     [할인 엔드캡]       │
 │   │   (증기·조명)       (통로 교차점)      (1+1 묶음 과자)       │
 │   │                    시선 정면 →                     │         │
 │   │                  [정육 코너 · 냉장 쇼케이스]         │         │
 │   │                                                   │         │
 │   │  [과자 통로]   [주류 냉장고: 콜라보 맥주]  [장난감·레고 섬]  │
 │   └───────────────────────────────────────────────────┘ [에스컬레이터 → 2층(친구)]
 │                                                                 │
 │   [계산대 줄 ×4]  P9 (친구가 기다리는 곳)                         │
 └─────────────────────────────────────────────────────────────────┘
```

| 카메라 | 위치 | 쓰는 클립 |
| --- | --- | --- |
| P0 | 입구 안쪽 | 시작 영상 끝, 마트 초입 |
| **P1 허브** | 메인 통로 교차점, 정면에 정육 코너, 좌 시식, 우 할인 엔드캡, 오른쪽 안쪽에 레고 섬, 손에 폰 | 생각 모드 정지 화면, M1~M6의 시작 프레임 |
| P2 | 정육 쇼케이스 앞 | M1 |
| P3 | 시식·할인 엔드캡 앞 | M2, M6(주류 냉장고 방향) |
| P4 | 통로 중간, 손 안의 폰 클로즈업 | M3, M4 |
| P5 | 레고 섬 앞 | M5 |
| P9 | 계산대 | 친구 전화 → 카트 대조 → 계산 (공통) |

레고 코너는 시나리오상 1층 허브에서 보여야 하므로 "에스컬레이터 옆 장난감 섬"으로 1층에 둔다 (친구는 2층에 있다는 설정은 유지).

### 4-2. 캠핑장 (사이트 1개, 약 10m × 8m)

```
            (머리 위: 열린 밤하늘 → 위 곡면과 이어짐)
   [옆 사이트: 랜턴 불빛, 웃음소리]            [나무 실루엣]
          ·  ·  ·                                  
   ┌──────────────────────────────────────────────┐
   │  [텐트]        [타프 + 매단 랜턴]             │
   │                                              │
   │  [장작 더미]   [화로대(불멍)]                 │
   │                                              │
   │     [캠핑 의자 ×4]   [캠핑 테이블]            │
   │                      (접시·컵·쌈·마트 봉투·폰·블루투스 스피커)
   │                         ★ C1 허브 ★          │
   │                     [그릴 + 고기] ← 내 손·집게 │
   │  [아이스박스]  [가방]                          │
   └──────────────────────────────────────────────┘
```

| 카메라 | 위치 | 쓰는 클립 |
| --- | --- | --- |
| C0 | 사이트 입구 | 도착·원성 (공통) |
| **C1 허브** | 그릴 앞 앉은 높이, 아래로 그릴과 집게 쥔 손, 앞에 테이블(마트 물건), 뒤로 화로대·장작, 위쪽 1/3은 연기와 하늘 | 생각 모드 정지 화면, C1~C6 시작 프레임, 탄 고기 공통 컷 |
| C2 | 화로대 방향 | C1(불·장작), E2 |
| C3 | 하늘 방향 틸트업 | C4, E6 |
| C4 | 테이블 위 폰 클로즈업 | C5, C6 |
| C5 | 의자에 앉은 시점 | 엔딩 E3, E4 |

**마트 상태값을 소품으로**: C1 허브 테이블 위에 과자 / 마시멜로 / 콜라보 맥주 / 아무것도 없음 4가지 변형을 같은 카메라로 렌더한다. 영상은 하나만 만들고 소품 레이어만 바꿔 정지 화면과 짧은 인서트에 쓴다.

---

## 5. 키 프레임 제작: Blender → AI 사실화

```
샷 리스트 ─▶ Blender 블록아웃(박스로 구도) ─▶ 에셋 배치·라이팅 ─▶ Cycles 렌더
                                                             │  (컬러 + 깊이 + 라인 패스)
                                                             ▼
                                  AI 사실화: 렌더를 구조 레퍼런스로 넣고 "실사 사진"으로 다시 그림
                                                             │  (구도·소품 위치는 그대로, 질감만 사진처럼)
                                                             ▼
                                         최종 키 프레임 (시작·끝) ─▶ Higgsfield
```

- **같은 허브에서 출발하는 클립은 시작 프레임을 공유**한다. M1~M6 모두 P1 허브 프레임에서 시작하므로, 생각 모드 정지 화면에서 결과 영상으로 넘어갈 때 튀지 않는다.
- **앞 클립의 끝 프레임 = 다음 클립의 시작 프레임.** 공통 장면끼리 체인을 만든다 (9장 표).
- AI 사실화 단계는 같은 시드·같은 프롬프트 접미어를 고정해 장면 간 질감을 맞춘다. 사실화 후 Blender 렌더와 겹쳐 보고 소품 위치가 바뀌었으면 버린다.
- Blender 작업은 내가 Unity MCP의 Blender 브리지로 진행할 수 있는지 먼저 확인한다. 안 되면 Python 스크립트를 만들어 Blender에서 실행하는 방식으로 한다.

### ChatGPT 이미지 프롬프트 (컨셉 아트용)

영어 프롬프트가 결과가 안정적이다. 모든 프롬프트 끝에 아래 **공통 접미어**를 붙인다.

> **공통 접미어**
> `cinematic still, shot on ARRI Alexa, 28mm lens, shallow depth of field, low-key lighting, deep navy shadows with warm tungsten practical lights, subtle film grain, soft halation on highlights, muted desaturated colors, realistic, no readable text, no logos, no people's faces, 16:9`

**① 키 비주얼: 위·아래 합성**
```
A first-person view at night: below, a person's hand holding barbecue tongs over a small charcoal grill at a Korean campsite, warm orange glow on a camping table with paper plates and a convenience store bag. Above, rising grill smoke turns into thin luminous white-gold filaments that drift into the dark sky, forming faint floating Korean words and a delicate glowing lily made of light, like a waterfall of thoughts. The real smoke and the glowing thought-filaments are one continuous flow. + 공통 접미어
```

**② 마트 전체 (와이드, 공간 파악용)**
```
Wide establishing shot inside a busy Korean hypermarket, exposed dark ceiling with rows of bright linear lights, polished floor, tall densely packed shelves, hanging aisle category signs, long main aisle crossing, a butcher counter with a glowing refrigerated showcase in the center, a food sampling booth with steam on the left, an end-cap promotion display stacked with bundled snack packs on the right, a small toy island with colorful brick-toy boxes near an escalator in the back right, checkout lanes far away, a few shoppers blurred in motion, slightly greenish tint. + 공통 접미어
```

**③ 마트 허브 (P1, 1인칭)**
```
First-person POV standing in the main aisle of a busy, brightly lit Korean hypermarket, eye level 160cm, my left hand holding a smartphone with a blank glowing screen at the bottom of the frame, a shopping cart handle visible, straight ahead a butcher counter with neatly packed pork belly under cold showcase light, left a food sampling booth with a little steam, right an end-cap display of bundled snacks, deep in the background a toy island and an escalator, overwhelming amount of products, slightly hazy dreamlike atmosphere as if the world is slowly fading. + 공통 접미어
```

**④ 캠핑장 전체 (와이드)**
```
Wide shot of a single campsite in a Korean forest campground just after sunset, blue hour turning into night, a beige dome tent and a beige hexa tarp with warm string lights and a hanging lantern, gravel site, a fire pit with stacked firewood, low relax chairs with wooden armrests around a low wooden roll table with stainless bowls, a small charcoal grill, an ice cooler and backpacks, a neighboring campsite's lantern glow and silhouettes far away, clear sky with first stars, thin smoke rising. + 공통 접미어
```

**⑤ 캠핑 허브 (C1, 1인칭)**
```
First-person POV sitting low at a campsite at night, eye level 110cm, my right hand holding stainless barbecue tongs over a small charcoal grill with pork belly slices that are not cooking well, on the low wooden roll table ahead stainless steel bowls, lettuce and perilla leaves, kimchi, paper cups and a supermarket plastic bag, a smartphone lying face down, a bluetooth speaker, behind the table a fire pit and a stack of firewood glowing orange, the top third of the frame is dark sky with grill smoke slowly rising toward the stars, quiet and warm, a little lonely. + 공통 접미어
```

**⑥ 평면도 (구조 확인용)**
```
Clean top-down architectural floor plan of the ground floor of a Korean hypermarket, labeled zones: entrance, camping and seasonal goods, produce, main aisle crossing, sampling booth, promotion end-cap, butcher counter, snack aisle, beverage fridges, toy island next to escalator, checkout lanes, minimal line drawing, white background
```
(평면도는 참고용. 실제 기준은 이 문서 4장의 구조도다.)

---

## 6. Higgsfield 영상 생성 규칙

| 문제 | 규칙 |
| --- | --- |
| 손 변형 | **손 기준 시트**를 먼저 만든다: 주인공은 회색 후드티 소매 + 맨손, 반지·시계 없음. 친구는 남색 패딩 소매. 모든 키 프레임에 같은 소매 |
| 얼굴 | 친구는 손·목소리·뒷모습만. 시나리오의 "화면 밖 친구" 원칙과 같음 |
| 글자 | 간판·포장·폰 화면에 읽히는 글자를 넣지 않는다. 폰 화면은 단색 발광으로 두고 **Unity가 UI를 오버레이** (카톡, 메모, 과제 알림) |
| 카메라 | 한 클립에 움직임 하나만 (밀기 / 고개 돌리기 / 틸트업). 프롬프트에 명시 |
| 길이 | 생성 단위 5~10초. 긴 장면은 끝 프레임을 다음 시작 프레임으로 이어 붙임 |
| 모델 | 시작·끝 프레임을 지원하는 모델 2~3개로 첫 클립을 같이 뽑아 비교 후 하나로 고정. 중간에 모델을 바꾸지 않음 |
| 비용 | 버티컬 슬라이스 3~4클립에서 "클립당 평균 재생성 횟수 × 크레딧"을 재고 전체 예산을 잡는다 |
| 소리 | 영상의 소리는 쓰지 않는다. 폴리·대사·환경음은 사운드 담당이 별도 제작 |

---

## 7. 통일 보정과 Unity 연동

1. **업스케일·보정**: 생성 클립을 1080p로 맞추고 (필요 시 업스케일러), 같은 LUT 하나를 전 클립에 적용. 그레인은 생성 후 일괄로 다시 입혀 클립 간 질감 차이를 덮는다.
2. **정지·감광은 Unity에서**: "슬로우 → 정지 → 어두워짐"은 영상으로 만들지 않는다. Unity가 마지막 프레임을 잡고 속도·밝기·채도를 내린다. 정지 화면에 아주 느린 줌·패럴랙스를 주면 살아 있는 느낌이 난다.
3. **위아래 이음새**: 아래 영상 위쪽 1/4은 어둡게 비워둔다 (연기·하늘·천장). 위에서 떨어지는 생각 문장이 여기에 착지한다.
4. **오버레이**: 폰 UI, 생각 문장, 상태값에 따른 소품 인서트는 Unity가 그린다.

---

## 8. 사양 (1주차에 고정)

| 항목 | 값 | 비고 |
| --- | --- | --- |
| 아래 화면 해상도 | 1920 × 1080, 16:9 | 하단 벽 투사 비율 확인 후 확정 |
| 프레임 | 24fps | 시네마 질감 |
| 코덱 | H.264 MP4 (재생용), 원본은 ProRes/PNG 시퀀스 보관 | Unity VideoPlayer 호환 |
| 키 프레임 렌더 | 2560 × 1440 PNG | 사실화·생성 여유분 |
| 파일 이름 | `{장소}_{클립ID}_{start|end}_v{번호}.png`, `{클립ID}_v{번호}.mp4` | 예: `mart_M3_start_v02.png` |
| 저장 | 원본·대용량은 드라이브, 저장소에는 최종 MP4만 (LFS) | `MEMBER.md` 규칙 |

---

## 9. 클립 목록과 프레임 체인

`=`는 같은 프레임을 공유한다는 뜻이다.

| 클립 | 내용 | 시작 프레임 | 끝 프레임 | 카메라 |
| --- | --- | --- | --- | --- |
| S0 시작 | 차 안·주차장 → 폰 메모 보며 마트 입장 | 폰 메모 클로즈업 | **P0** 입구 안 | 폰 내리며 앞으로 |
| S1 초입 | 친구와 흩어지고 통로 교차점으로 | P0 | **P1 허브** | 천천히 밀기 |
| (정지) | 생각 모드 | P1 허브 (Unity 처리) | — | — |
| M1 | 고기 비교, 시간 흐름 | P1 | 정육 앞, 폰 시계 | 앞으로 |
| M2 | 시식 후 묶음 과자 담기 | P1 | 카트 속 과자 | 왼쪽 → 오른쪽 |
| M3 | 폰에 빠져 서 있음 (줌아웃) | P1 | 폰 든 뒷모습 와이드 | 뒤로 빠짐 |
| M4 | 사진첩 → 마시멜로 담기 | P1 | 카트 속 마시멜로 | 폰 → 시즌 매대 |
| M5 | 레고 섬 구경 | P1 | 레고 박스 클로즈업 | 오른쪽 안쪽으로 |
| M6 | 콜라보 맥주 발견 | P1 | 카트 속 맥주 | 주류 냉장고 쪽 |
| K1 전화 | 친구 전화 "어디야?" → 계산대로 뜀 | **K0** (폰 수신 화면, M 공통 끝 이후) | **P9** 계산대 | 흔들림 큼 |
| K2 대조 인서트 | 고기 X → 친구가 고기 집어옴 / 추가 물건에 친구 반응 | P9 | P9 | 고정 (3~4 변형) |
| K3 계산·이동 | 바코드 컷 → 차 → 캠핑장 | P9 | **C0** | 컷 편집 |
| K4 도착 | 원성, "네가 구워" | C0 | **C1 허브** | 앉으며 그릴로 |
| (정지) | 생각 모드 | C1 허브 (소품 변형 4종) | — | — |
| C1~C6 | 결과 6개 | C1 | **T0** 탄 고기 | 장면별 |
| T 탄 냄새 | 정신 차려 보니 고기가 새카맣게 탐 | T0 | T0' | 고정 → 살짝 밀기 |
| E1~E6 | 증상 엔딩 15초 | T0' 또는 장면별 | 암전 | 장면별 |

M1~M6 끝에서 K1으로 넘어갈 때는 **폰 수신 화면(K0)으로 컷**한다. 결과마다 위치가 달라도 "전화가 온다"는 동작으로 자연스럽게 이어진다. C1~C6 → T0도 같은 방식으로 **탄 냄새에 시선이 그릴로 돌아오는 동작**으로 맞춘다.

---

## 10. 일정 제안 (12/18 과제전 역산)

| 기간 | 작업 | 산출물 |
| --- | --- | --- |
| 11/19–11/21 | 레퍼런스, 룩 바이블, 샷 리스트 확정 | 룩 바이블 1장, 9장 표 확정 |
| 11/22–11/24 | 컨셉 아트(GPT), 맵 구조 확정, Blender 블록아웃(P1, C1 허브) | **11/24 멘토링③: 허브 키 프레임 2장 + 버티컬 슬라이스 1~2클립** |
| 11/25–11/30 | Blender 상세·에셋·라이팅, 전체 키 프레임 렌더, AI 사실화 | 키 프레임 약 50장 |
| 12/01 | 멘토링④ | 마트 파트 영상 완성본 |
| 12/02–12/10 | Higgsfield 생성 전량 + 재생성 | 클립 28개 |
| 12/11–12/17 | 통일 보정, Unity 연동, 사운드, 부스 리허설 | 통합 빌드 |
| 12/18 | 과제전 | — |

일정이 밀리면 **엔딩을 6개 → 3개(부주의 1, 과잉행동 1, 충동성 1)**로 줄이는 것을 첫 번째 안전장치로 둔다. C → E 연결만 바꾸면 되기 때문이다.

---

## 11. 결정이 필요한 것

| 항목 | 기본안 |
| --- | --- |
| 키 비주얼 풍 | ⚠️ 재검토 중 (11/23): 위 화면이 도트·타이포 그래픽으로 바뀌어 2D 리미티드 팔레트 룩을 추천. 스타일 테스트 후 결정 → `STYLE_TEST.md` |
| 키 프레임 렌더 도구 | ✅ Blender (Unity 촬영 단계 생략, 11/20 확정). 이 PC는 내장 그래픽(Iris Xe)이라 대부분 EEVEE, 허브 프레임만 Cycles |
| 1인칭 손·몸 | ✅ Blender 렌더에 넣는다 (MPFB2로 몸 생성, 소매 고정). 영상 프롬프트는 움직임만 설명 |
| 마트 일부 실제 촬영 | 하지 않음. 대신 실제 마트 사진을 색·소품 레퍼런스로 촬영 |
| 버티컬 슬라이스 경로 | ✅ 시작 → M3 → C4 → E6 (11/20 확정) |
| 엔딩 버전 | ✅ 보드 '플로우 기본 틀' 안의 최신안 (E1·E2·E4·E5·E6 타임라인형, E3 장면형) (11/23 확인) |
