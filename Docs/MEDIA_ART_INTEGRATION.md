# 원본 미디어아트 + 아래 화면 플로우

## 기준

위쪽 화면의 기준은 `C:\Users\smsmv\Media art\Assets`다. 원본의 설문, 개인화 답변, 도입부, 문구와 줄바꿈, 주변 문장, 생각 연결 관계, 배치, 응시 반응, 파티클, 셰이더, 재질, 형상, 복귀 애니메이션을 사용한다. 친구의 선택지로 원본 화면을 다시 만들지 않는다.

친구 프로젝트에서는 `LowerScreen`, 콘티 파일, `flow.json`의 접근 컷·결과 컷·계산대·카트·캠핑 이동·탄 고기·엔딩 규칙을 사용한다. 상단의 실제 선택 신호를 의미에 맞는 ID로 연결한다. 원본에는 별도 꼬리 생각 선택 단계가 없는 마트 연출도 있으므로, 그 경우 원본이 실제 표시하는 연상 문장을 결과에 연결한다. 캠핑에서는 원본의 꼬리 생각 선택과 다른 생각으로 이동하는 동작을 유지한다.

## 실행

- 프로젝트: `C:\Users\smsmv\ADHD`
- 씬: `Assets/_Project/Scenes/FlowPrototype.unity`
- 메뉴: **ADHD > 내 미디어아트 통합 씬 열기**
- Game 화면: **Media Art 1920x2160**
- Play 후 원본 설문에 응답하고 원래 방식으로 마우스를 머물러 선택한다.
- `A`: 자동 시연. 기본 예시 응답과 원본의 응시 처리기를 사용한다.
- `R`: 원본 설문부터 다시 시작한다.
- `→`: 현재 아래 컷을 넘긴다. `[` / `]`: 아래 컷 재생 속도만 조절한다.

## 연결부

`OriginalMediaArtFlow`가 원본 연출의 이벤트를 받아 아래 화면만 제어한다. `FlowRunner.cs`와 `flow.json`은 수정하지 않는다. 원래 `FlowPrototype.unity`에 통합 내용을 저장해 실행 씬 하나로 사용한다. 원래 FlowRunner 컴포넌트는 통합 씬에서만 꺼진다. 원본 설문·호버 컴포넌트는 유지한다.

마트 원본 가지 → 영상 플로우 꼬리 ID:

| 원본 가지 | ID |
| --- | --- |
| 고기 | `m_plenty` |
| 쇼핑 목록 | `m_list` |
| 레고 | `m_pricey` |
| 세일·보냉백 | `m_bag` |
| 라면 시식 | `m_yum` |
| 폰·단톡 | `m_team` |
| 고양이 사진·갤러리 | `m_where` |
| 지난 캠핑 | `m_mallow` |
| 개인화 캐릭터 주변 문구 | `m_kids` |

캠핑은 원본 18개 꼬리 생각과 `c_*` ID를 명시적으로 연결한다. 원본의 16번 스피커와 17번 민수 순서를 유지한다. 친구 쪽 JSON의 나열 순서로 원본 데이터를 덮어쓰지 않는다.

원본 캠핑 진입 복귀 연출이 끝나도 아래 영상이 아직 이동 중이면, 화면 전환만 아래 영상 완료를 기다린다. 영상이 준비되면 원본 캠핑 연출을 시작한다. 원본 파티클 속도와 형태는 변경하지 않는다.

## 원본 비교와 백업

`original-art-provenance.json`에 원본/가져온 파일의 SHA-256을 기록했다. 셰이더, HLSL, 재질, PNG, 리소스, 타이포그래피 코드(`MarketLettering`), 생각 데이터(`CampThoughts`) 등은 원본과 바이트 단위로 같다. 가져온 원본 코드 중 수정한 것은 선택 이벤트와 화면 경계를 연결하는 세 파일뿐이다.

- `UpperProjectionParticles.cs`: 이벤트 전달, 아래 영상에 캠핑 진입 맞추기, 별도 결과 모니터 대신 아래 화면 사용
- `CampChapter.cs`: 기존 선택 이벤트 전달, UI를 위쪽 카메라 영역 안에 출력
- `MarketThoughtChat.cs`: 동일 설문을 위쪽 16:9 영역에 배치

추가 코드는 `UpperProjectionCompanionSignals.cs`, `OriginalMediaArtFlow.cs`와 씬 생성기다. 원본 Media art 프로젝트의 Assets는 수정하지 않았다. 이전 v1 어댑터와 씬은 `C:\Users\smsmv\Media art\Integration\v1_backup`에 보관했다.

아래 화면은 친구 프로젝트의 현재 구현 그대로 콘티 시작·끝 프레임을 재생한다. 실제 완성 동영상으로 바꾸는 작업은 별도다. 통합 작업은 로컬 `production-setup` 브랜치에 포함한다. GitHub 원격 업로드는 별도로 진행한다.

## 확인 결과

원본 설문 네 문항, 원본 도입부, 원본의 `폰 진동… 누구지?` 선택, 원본의 `팀플 단톡 답장해야 하는데` 연상, 마트 M3, 원본의 `연기 엄청 나오네…` 선택, 원본의 `아, 별 많다. 저 별자리 이름이 뭐지` 선택, 캠핑 C4, 엔딩 E4까지 실행했다. 별도 시험용 문구나 재배치로 선택을 대체하지 않고 원본 응시 처리기에 포인터를 공급해 검증했다. 다시 시작할 때 원본 설문 복귀도 확인했다. 실행 오류와 경고는 0개였다. 원본 비교 대상 114개 파일 중 111개는 바이트 단위로 같고, 나머지 세 파일에는 위에 기록한 화면 경계·이벤트 연결만 적용했다.

## 실행 씬 정리

상하 통합 실행 씬은 Assets/_Project/Scenes/FlowPrototype.unity다. 상단만 작업할 때는 Assets/_Project/Scenes/UpperProjection.unity를 사용한다. 두 씬은 OriginalMediaArtRig.prefab을 공유한다. 작업 방법은 UPPER_PROJECTION_WORKSPACE.md를 참고한다. FlowPrototype_MediaArt.unity와 사용하지 않는 MediaArtSource.unity는 Unity API로 삭제했다. 기존 FlowPrototype의 GUID를 유지했고, 빌드 씬 목록에도 FlowPrototype만 등록했다. 이전 분리 씬 버전은 Git 이력에서 확인할 수 있다.
