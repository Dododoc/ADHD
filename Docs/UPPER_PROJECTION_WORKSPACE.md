# 상단 프로젝션 작업

## 씬 역할

| 씬 | 용도 | Game 화면 |
| --- | --- | --- |
| `Assets/_Project/Scenes/UpperProjection.unity` | 상단 미디어아트만 편집·실행 | 1920×1080, 전체 화면 |
| `Assets/_Project/Scenes/FlowPrototype.unity` | 상단 + 하단의 상호작용 통합 확인 | 1920×2160, 위아래 분할 |

메뉴 **ADHD > 상단 프로젝션 작업 씬 열기**로 작업 씬을 연다. 원본 설문부터 시작하며 하단 영상이나 친구의 진행 코드 없이 실행된다. 원본의 마트·캠핑 연출은 그대로다. 두 씬을 열 때 Game 뷰 해상도는 용도에 맞게 자동 선택된다.

## 미디어아트 변경을 통합 씬에도 반영하기

두 씬 모두 `Assets/_Project/Art/UpperProjection/OriginalMediaArtRig.prefab`을 공유한다. 통합 씬의 기존 상단 오브젝트도 이 프리팹에 연결했으며, 미디어아트 컴포넌트에 별도 값 덮어쓰기가 없는 것을 확인했다.

가장 간단한 작업 방법:

1. `UpperProjection.unity`를 열고 Play로 확인한다.
2. Play를 끈 뒤, Project 창에서 `OriginalMediaArtRig.prefab`을 더블클릭해 Prefab 모드에서 디자인과 값을 수정하고 저장한다. 저장된 변경은 상단 씬과 통합 씬에 함께 반영된다.
3. 상단 씬 안의 프리팹 인스턴스에서 직접 값을 조절했다면, Play를 끈 상태에서 해당 인스턴스의 **Overrides > Apply All**로 프리팹에 적용한다. 씬 저장만 하면 그 씬에만 남는 변경이 생길 수 있다.
4. 코드·셰이더·재질·이미지 파일을 수정한 경우에는 같은 에셋을 참조하므로 두 씬에서 함께 사용한다.
5. 최종 영상 연결은 `FlowPrototype.unity`에서 확인한다.

Play 중 바꾼 값은 Play 종료 시 돌아간다. 마음에 든 값은 Play 종료 후 편집 모드에서 적용한다.

## 하단 작업과 구분

상단 담당자는 `UpperProjection.unity`, 공유 프리팹과 상단 스크립트·아트 에셋에서 작업한다. 하단 담당자는 `FlowPrototype.unity`의 하단 화면과 영상·플로우 자료에서 작업한다. 서로 다른 씬을 수정할 수 있어 씬 파일 충돌을 줄일 수 있다.

공유 프리팹의 미디어아트 디자인은 한 사람이 담당한다. 하단 담당자가 그 프리팹까지 동시에 수정하면 에셋 충돌은 생길 수 있다.

## 화면 배치

`UpperProjectionViewport`가 씬에 `OriginalMediaArtFlow`가 있는지 확인해, 통합 씬에서는 카메라를 상단 절반에, 단독 작업 씬에서는 전체 화면에 맞춘다. 설문 UI도 같은 카메라 영역에 맞춘다. 프리팹을 Apply해도 작업 씬의 전체 화면 설정 때문에 통합 씬의 하단이 가려지지 않도록 구성했다.

빌드 씬 목록은 기존 `FlowPrototype`을 유지한다. `UpperProjection`은 독립 작업·확인용 씬이다.
