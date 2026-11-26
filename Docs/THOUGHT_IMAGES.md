# 위 화면 그림 소스 (생각 → 그림) 명세

> 11/26. 설계 `THOUGHT_SCREEN_DESIGN.md` 3-5의 "그림"을 만들기 위한 이미지 · 영상 목록. 이 단계(이미지 · 영상 생성)는 사용자가 직접 진행.
> 흐름: **초기 생각을 고르면 → 그 생각의 그림이 입자로 생겨 움직이고 → 그림이 풀려 꼬리 생각이 됨** (연출 명세 v0.1 "글자 → 이미지 → 글자"). 그림은 초기 생각마다 하나, 모두 17개.

## 1. 그림 원칙
- **머릿속 그림**이다. 아래 화면을 그대로 옮기지 말고, 그 생각이 떠올리는 기억 · 상상 · 기대를 그린다 (예: "장작 직접 패셨나" → 아래는 장작더미, 위는 도끼질하는 상상).
- **입자로 바꾸기 좋은 소스**: 검은 바탕 위 하나의 흰 대상, 매끈한 무광(석고 · 점토 느낌), 측면 빛으로 입체가 읽힘, 잔무늬 · 글자 · 배경 없음. 실루엣이 작게 줄여도 읽혀야 함.
- **움직인다**: 2~4초 반복 영상. 움직임은 하나, 느리고 끊기지 않게. 반복이 이어지도록 끝 화면 = 시작 화면.
- 사람은 뒷모습 · 실루엣만, 얼굴 없음 (프로젝트 규칙).

## 2. 만드는 순서 (그림 하나당)
1. **이미지**: GPT Image 2.6 · high · 2K · 16:9 (약 2크레딧). 프롬프트 = 그림별 문장 + 아래 공통 꼬리.
2. **영상**: MAGI-2 · 4초 · 1080p · 소리 끔. **시작 프레임과 끝 프레임에 같은 이미지**를 넣으면 반복이 이어짐. 프롬프트 = 그림별 움직임 + 영상 공통 꼬리.
3. 저장: `Art/ThoughtImages/{id}_v01.png`, `Art/ThoughtImages/{id}_v01.mp4` (다시 뽑으면 v02).
4. 확인: 검은 바탕이 끝까지 순수하게 검은가 / 대상이 화면 밖으로 나가지 않는가 / 형태가 녹거나 바뀌지 않는가 / 첫 · 마지막 프레임이 이어지는가.

깊이맵(입체감)은 제작 단계에서 영상 프레임으로 계산하므로 따로 만들지 않아도 됨.

### 이미지 공통 꼬리 (항상 붙임)
```
A single subject sculpted in smooth matte white plaster, floating on a pure black background. Soft key light from the upper left and a thin rim light, strong contrast, no texture, no text, no logos, no human faces. The subject is centered and fills about half of the frame, with generous empty black space around it. 16:9.
```

### 영상 공통 꼬리 (항상 붙임)
```
Seamless loop: the last frame matches the first frame. Static camera. The background stays pure black for the whole clip. The subject keeps its plaster look and its shape; nothing morphs, appears or disappears except what is described.
```

## 3. 목록

| id | 생각 (초기) | 그림 | 이미지 문장 (영어) | 움직임 문장 (영어) |
| --- | --- | --- | --- | --- |
| t_tent | 드디어 캠핑 가는 날 (연습) | 접힌 텐트가 펼쳐짐 | A small dome tent | The tent unfolds from a folded bundle into a dome, then gently settles. |
| mi_meat | 일단 고기 담으러 가볼까 | 불판 위 고기 | Three slices of pork belly on a round grill grate | The slices sizzle and curl slightly, thin wisps of steam rise and fade. |
| mi_memo | 아까 사려던 게 뭐였더라 | 펼쳐지는 장보기 쪽지 | A crumpled shopping note with three blank check boxes and short lines instead of words | The note slowly uncrumples, the check boxes fade in and out one by one. |
| mi_sale | 저기 ○○ 세일하네? | 날아다니는 가격표 | A cluster of hanging price tags with strings, no numbers | The tags flutter like butterflies, drifting up and circling back. |
| mi_ramen | 라면 시식이다, 하나만 먹고 갈까 | 김 나는 라면 | A bowl of ramen with chopsticks lifting a strand of noodles | The chopsticks lift the noodles up and lower them back, steam curls upward. |
| mi_buzz | 드르륵… 연락 왔나? | 진동하는 폰과 말풍선 | A smartphone lying face down | The phone buzzes and shakes, small round speech bubbles pop out of it one after another and float away. |
| mi_cat | 아까 그 고양이 사진… | 걷는 고양이 | A slender cat walking, seen from the side | The cat walks in place with a natural slow gait, tail swaying. |
| mi_toy | 오, 장난감 코너다 | 저절로 쌓이는 블록 | A pile of toy building blocks | The blocks stack themselves one by one into a small house. |
| mi_camp | 지난번 캠핑 재밌었는데 | 구워지는 마시멜로 | Two marshmallows on a long skewer above a small flame | The marshmallows puff up slowly, the flame flickers below. |
| mi_collab | 어? ○○다! | 콜라보 캐릭터 | (설문 결과로 캐릭터 확정 후 작성) | The character waves and bobs gently. |
| ci_family | 날이 좋아서 가족들 많이 왔네 | 손잡고 걷는 가족 뒷모습 | Two adults and a small child holding hands, seen from behind, simple silhouettes | They walk slowly forward in place, the child swinging their joined hands. |
| ci_fire | 타닥타닥, 불 소리 좋다 | 장작불과 불티 | A small stack of burning logs | Flames flicker and sparks jump upward and drift away. |
| ci_smoke | 연기 엄청 나오네… | 별이 되는 연기 | A thick column of curling smoke rising from the bottom | The smoke swirls upward and its top breaks into small points like stars. |
| ci_calendar | 웹툰 못 봤네, 무슨 요일이지? | 넘어가는 달력 | A tear-off desk calendar with blank pages | Pages tear off one by one and flutter away. |
| ci_music | 노래 좀 틀까? | 도는 레코드와 소리 물결 | A vinyl record on a small turntable | The record spins and soft rings of sound ripple outward. |
| ci_table | 세팅하니까 캠핑 기분 난다 | 차려지는 캠핑 테이블 | A folding camping table | Plates, cups and a small lantern drop onto the table one by one and settle. |
| ci_life | 인생 힘들다 | 무릎을 안고 앉은 뒷모습 | A small person sitting and hugging their knees, seen from behind, a little rain cloud above | The cloud drizzles softly, the person's shoulders rise and fall with a slow breath. |

## 4. 비용 (11/26 조회값 기준, 다시 뽑기 제외)
- 이미지 17장 × 약 2 = 약 34크레딧
- 영상 17개 × MAGI-2 4~6초 약 10~15 = 약 170~255크레딧
- 합계 약 200~290크레딧. **먼저 2개(mi_cat, ci_fire)로 입자 변환까지 시험한 뒤** 나머지를 만드는 것을 추천 (소스 조건이 맞는지 확인).

## 5. 정할 것
- mi_collab: 설문 S3 결과의 캐릭터
- 엔딩 6개의 위 화면 소스는 '엔딩영상 6개' 연출이 정해진 뒤 따로
