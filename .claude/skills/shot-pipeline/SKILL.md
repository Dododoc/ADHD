---
name: shot-pipeline
description: 졸업전시 아래 화면(1인칭 상황 영상)의 키 프레임·영상 클립을 만들거나 고칠 때 따르는 규칙. 파일 이름, 사양, 프레임 체인, 프롬프트 공통 접미어, 손·글자 규칙, 검수 체크리스트. Blender 렌더, AI 사실화, Higgsfield 생성, 클립 검수 작업 전에 사용.
---

# 샷 파이프라인 규칙

기준 문서: `Docs/PRODUCTION_PIPELINE.md` (룩 바이블, 맵, 클립 표). 시나리오: `Docs/SCENARIO.md`. 문서와 이 스킬이 다르면 문서가 맞다.

## 흐름
샷 리스트 → Blender 블록아웃 → 에셋·라이팅 → 렌더(컬러+깊이+라인) → AI 사실화 → 최종 키 프레임 → Higgsfield → 통일 보정(ffmpeg, `video-finish` 스킬) → Unity

## 사양 (바꾸지 않는다)
- 키 프레임 렌더 2560×1440 PNG, 최종 영상 1920×1080 · 24fps · H.264 MP4
- 파일 이름: `{장소}_{클립ID}_{start|end}_v{번호}.png`, 영상 `{클립ID}_v{번호}.mp4` (예: `mart_M3_start_v02.png`, `M3_v01.mp4`)
- 장소: `mart`, `camp`, `common`. 클립 ID는 `PRODUCTION_PIPELINE.md` 9장 표를 따른다
- 원본·중간 파일은 드라이브, 저장소에는 최종 MP4와 .blend만 (LFS)

## 프레임 체인
- 같은 허브에서 출발하는 클립은 **시작 프레임 파일을 공유**한다 (M1~M6 = `mart_P1_hub`, C1~C6 = `camp_C1_hub`).
- 앞 클립의 끝 프레임 = 다음 클립의 시작 프레임. 생성된 영상의 실제 마지막 프레임을 ffmpeg로 뽑아 다음 클립 시작으로 쓴다 (계획한 PNG가 아니라).
- 정지·감광(생각 모드)은 영상으로 만들지 않는다. Unity가 처리한다.

## 프롬프트
이미지 프롬프트 끝에 항상 붙인다:
`cinematic still, shot on ARRI Alexa, 28mm lens, shallow depth of field, low-key lighting, deep navy shadows with warm tungsten practical lights, subtle film grain, soft halation on highlights, muted desaturated colors, realistic, no readable text, no logos, no people's faces, 16:9`

영상 프롬프트는 **움직임 하나만** 쓴다 (밀기 / 고개 돌리기 / 틸트업 / 손 동작). 인물·장소 묘사는 프레임이 이미 갖고 있으니 반복하지 않는다.

## 손·인물·글자
- 주인공: 회색 후드티 소매, 맨손, 반지·시계 없음. 친구: 남색 패딩 소매. 손은 Blender 렌더에 넣는다 (MPFB2), 프롬프트로 만들지 않는다.
- 얼굴은 나오지 않는다. 친구는 손·목소리·뒷모습만.
- 읽히는 글자 금지. 폰 화면은 단색 발광으로 두고 Unity가 UI를 오버레이.
- 위쪽 1/4은 어둡게 비운다 (천장·연기·하늘). 위 투사면에서 떨어지는 문장이 착지할 자리.

## 비용
Higgsfield는 크레딧이 든다. **생성 전마다 모델·길이·예상 크레딧을 사용자에게 보여주고 승인받는다.** 한 번에 여러 개를 돌리지 않는다. 재생성 횟수를 `Docs/SHOT_LOG.md`에 기록한다 (없으면 만든다: 클립 / 버전 / 모델 / 크레딧 / 결과 / 메모).

## 검수 체크리스트 (클립마다)
1. 손가락 수·소매 색이 시작부터 끝까지 같은가
2. 읽히는 글자, 얼굴이 생기지 않았나
3. 시작·끝 프레임이 체인의 앞뒤 클립과 맞는가 (나란히 놓고 비교)
4. 색 온도·밝기가 같은 장소 다른 클립과 맞는가
5. 카메라 움직임이 하나뿐인가, 인터랙션 전후 프레임이 고정인가
6. 위쪽 1/4이 비어 있는가
