# 위 화면 파편 소스 (연상의 파편) 명세

> 11/26 v2. 설계 `THOUGHT_SCREEN_DESIGN.md` 3-5. 이 단계(이미지 · 영상 생성)는 사용자가 직접 진행. **위 화면 제작 때 쓰는 것이라 아래 화면 키프레임보다 나중.**
> 흐름: 초기 생각을 고르면 → **파편 A**(그 생각이 떠올린 것)가 반쯤 맺히다가 → **파편 B**(다음 연상)로 번져 넘어가고 → B가 갈래로 풀려 꼬리 생각들이 됨. 아래 화면에서 다가가는 컷이 재생되는 동안.

## 1. 원칙
- **완성된 그림이 아니라 연상의 파편.** 입자는 형태의 60~70%까지만 모이므로, 소스는 **움직이는 부분이 분명한** 단순한 대상이면 충분하다.
- **A → B는 한 부분이 이어지며 바뀐다** (고기의 김 → 라면의 김, 불티 → 별). 통째로 바꿔치기하지 않는다. 이 번짐이 연상 자체.
- B는 그 초기 생각의 **꼬리 생각들 쪽**을 가리킨다 (B가 풀려 꼬리 생각이 되므로).
- 머릿속 장면: 아래 화면을 그대로 옮기지 않는다. 사람은 뒷모습 · 실루엣, 얼굴 없음.
- 소스 조건(입자 변환용): 검은 바탕에 흰 석고 질감 대상 하나, 측면 빛, 잔무늬 · 글자 · 배경 없음.

## 2. 만드는 순서 (생각 하나당: 이미지 2장 + 영상 1개)
1. **파편 A 이미지**, **파편 B 이미지**: GPT Image 2.6 · high · 2K · 16:9 (장당 약 2크레딧). 프롬프트 = 표의 문장 + 이미지 공통 꼬리. B를 만들 때 A를 레퍼런스로 붙여 같은 질감 · 빛으로.
2. **A → B 영상**: MAGI-2 · 4~5초 · 1080p · 소리 끔 (약 10~15크레딧). **시작 프레임 = A, 끝 프레임 = B.** 프롬프트 = 표의 번짐 문장 + 영상 공통 꼬리.
3. 저장: `Art/ThoughtFragments/{id}_A_v01.png`, `{id}_B_v01.png`, `{id}_AB_v01.mp4` (다시 뽑으면 v02).
4. 확인: 바탕이 끝까지 순수한 검정인가 / A → B가 한 부분에서 이어지며 바뀌는가 (뚝 끊겨 바뀌지 않는가) / 대상이 화면 밖으로 나가지 않는가.

깊이맵은 제작 단계에서 영상 프레임으로 계산하므로 따로 만들지 않음.

### 이미지 공통 꼬리
```
A single subject sculpted in smooth matte white plaster, floating on a pure black background. Soft key light from the upper left and a thin rim light, strong contrast, no texture, no text, no logos, no human faces. The subject is centered and fills about half of the frame, with generous empty black space around it. 16:9.
```

### 영상 공통 꼬리
```
Static camera. The background stays pure black for the whole clip. Everything stays in the same white plaster look. The first subject transforms into the second one continuously, starting from the described part; nothing pops in or out suddenly.
```

## 3. 목록 (17쌍)

| id | 초기 생각 | 파편 A | → 파편 B (다음 연상) | 꼬리 생각과의 연결 |
| --- | --- | --- | --- | --- |
| t_tent | 드디어 캠핑 가는 날 (연습) | 펼쳐지는 텐트 | 바늘이 빨리 도는 탁상시계 | 급하게 나오느라 → 약을 못 먹음 |
| mi_meat | 일단 고기 담으러 가볼까 | 불판 위 지글거리는 고기 | 젓가락에 들린 라면 면발 | 라면 냄새 · 시식 |
| mi_memo | 아까 사려던 게 뭐였더라 | 펼쳐지는 장보기 쪽지 (체크 칸 셋) | 팝콘처럼 튀어나오는 말풍선들 | 카톡 · 과제 · 공지 |
| mi_sale | 저기 ○○ 세일하네? | 나비처럼 날리는 가격표 | 김이 나는 라면 컵 | 시식 · 담을까 말까 |
| mi_ramen | 라면 시식이다, 하나만 먹고 갈까 | 젓가락에 들린 면발과 김 | 불판 위 고기 한 점 | 고기랑 같이 먹으면 |
| mi_buzz | 드르륵… 연락 왔나? | 진동하며 흔들리는 폰 | 흩날리는 사진 몇 장 | 카톡 · 과제 · 오랜만인 사진 |
| mi_cat | 아까 그 고양이 사진… | 걷는 고양이 | 앉아 있는 작은 고양이 인형 | 인형이 똑같이 생김 · 사진 |
| mi_toy | 오, 장난감 코너다 | 저절로 쌓이는 블록 | 작은 아이 손에 들린 장난감 차 (손만) | 어릴 땐 비싸 보였는데 · 요즘 애들 |
| mi_camp | 지난번 캠핑 재밌었는데 | 꼬치 위에서 부푸는 마시멜로 | 찰칵 넘어가는 사진 한 장 | 마시멜로 · 그때 사진 |
| mi_collab | 어? ○○다! | 콜라보 캐릭터 (설문 S3 결과로 확정) | 맥주 캔 | 보냉백 · 맥주 |
| ci_family | 날이 좋아서 가족들 많이 왔네 | 손잡고 걷는 가족의 뒷모습 | 불빛이 새는 작은 옛날 텐트 | 우리 가족도 · 어릴 때 캠핑 |
| ci_fire | 타닥타닥, 불 소리 좋다 | 불티가 튀는 장작불 | 장작을 쪼개는 도끼 | 장작 직접 패셨나 · 따뜻하다 |
| ci_smoke | 연기 엄청 나오네… | 소용돌이치며 오르는 연기 | 이어진 별들 (별자리 선) | 별자리 · 우주 · 졸업 |
| ci_calendar | 웹툰 못 봤네, 무슨 요일이지? | 한 장씩 뜯겨 날아가는 달력 | 넘어가는 만화 칸들 | 웹툰 제목 · 졸업 · 내일 할 일 |
| ci_music | 노래 좀 틀까? | 도는 레코드판 | 퍼지는 소리 물결 속 작은 스피커 | 팝송 · 스피커 |
| ci_table | 세팅하니까 캠핑 기분 난다 | 테이블에 하나씩 내려앉는 접시와 컵 | 빨리 도는 손목시계 | 늦어서 애들 화났으려나 · 민수 |
| ci_life | 인생 힘들다 | 무릎을 안고 앉은 뒷모습 | 끝이 안 보이는 계단 | 앞으로 뭐 하며 · 졸업 · 내일 |

### 프롬프트 문장 (영어)

| id | 파편 A 이미지 | 파편 B 이미지 | A → B 번짐 |
| --- | --- | --- | --- |
| t_tent | A small dome tent unfolding | A small desk clock | The tent's arching poles bend and curl into the round clock face, its hands start spinning fast. |
| mi_meat | Three slices of pork belly sizzling on a round grill grate | Chopsticks lifting a strand of ramen noodles | The steam rising from the meat thickens and curls into noodles held by chopsticks while the grill fades away. |
| mi_memo | A crumpled shopping note with three blank check boxes | A burst of small round speech bubbles | The check boxes pop off the note one by one and swell into floating speech bubbles. |
| mi_sale | A cluster of fluttering price tags with strings, no numbers | A paper cup of ramen with steam | The fluttering tags spiral together and fold into a steaming paper cup. |
| mi_ramen | Chopsticks lifting ramen noodles with steam | A single slice of grilled meat | The lifted noodles twist and flatten into a slice of meat as the steam fades. |
| mi_buzz | A smartphone shaking with vibration | A few photographs scattering in the air | The vibrating phone splits into thin layers that fan out into scattered photographs. |
| mi_cat | A slender cat walking, seen from the side | A small plush cat doll sitting | The walking cat slows, sits down and softens into a round plush doll with the same silhouette. |
| mi_toy | Toy building blocks stacking themselves | A small toy car held by a child's hand (hand only) | The top blocks slide off and roll into a toy car as a small hand reaches in. |
| mi_camp | Two marshmallows puffing up on a long skewer | A single instant photo flipping in the air | The puffing marshmallow flattens into a square instant photo that flips over. |
| mi_collab | (캐릭터 확정 후) | A drink can | The character curls up into the shape of a can. |
| ci_family | Two adults and a small child holding hands, seen from behind, simple silhouettes | A small old dome tent with a soft glow inside | The walking figures shrink and fold into the small glowing tent. |
| ci_fire | A small stack of burning logs with sparks | An axe splitting a log | One burning log rises out of the fire and is split by an axe coming down. |
| ci_smoke | A column of curling smoke rising | A few stars connected by thin lines like a constellation | The top of the smoke breaks into points that link up into a constellation. |
| ci_calendar | A tear-off desk calendar with blank pages, pages flying off | A strip of blank comic panels | The torn pages line up in a row and become comic panels sliding by. |
| ci_music | A vinyl record spinning on a small turntable | A small speaker with rings of sound rippling out | The spinning grooves ripple outward as rings of sound around a small speaker. |
| ci_table | Plates and cups dropping onto a folding camping table one by one | A wristwatch with fast-spinning hands | The last round plate turns into the face of a wristwatch whose hands spin fast. |
| ci_life | A small person sitting and hugging their knees, seen from behind | An endless staircase rising into darkness | The person's curved back stretches into steps that keep rising. |

## 4. 비용 (11/26 조회값 기준, 다시 뽑기 제외)
- 이미지 34장 × 약 2 = 약 68크레딧
- 영상 17개 × MAGI-2 4~5초 약 10~15 = 약 170~255크레딧
- 합계 약 240~320크레딧. **먼저 2쌍(mi_meat, ci_smoke)으로 입자 변환까지 시험한 뒤** 나머지를 만드는 것을 추천.

## 5. 정할 것
- mi_collab: 설문 S3 결과의 캐릭터
- 엔딩 6개의 위 화면 소스는 '엔딩영상 6개' 연출이 정해진 뒤 따로
