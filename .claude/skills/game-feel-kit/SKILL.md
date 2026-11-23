---
name: "game-feel-kit"
description: "게임 손맛(코요테 타임, 입력 버퍼, 히트 스톱, 스쿼시 앤 스트레치 등)을 진단·추천하고, 사용자 승인 후 Unity에 구현·튜닝·검증할 때 사용."
---

# Game Feel Kit (게임 손맛 키트)

"점프가 둔해", "때리는 맛이 없어", "손맛 넣어줘", "주스 추가", 또는 아래 용어가 나오면 이 스킬을 쓴다.
핵심 원칙: **추천 → 승인 → 구현 → 검증**. 승인 전에는 코드를 한 줄도 쓰지 않는다.

---

## 0. 진행 순서 (반드시 이 순서)

1. **진단**: 프로젝트 `CLAUDE.md`, `Docs/DESIGN_LOG.md`, 플레이어/카메라/전투 스크립트를 읽고 아래를 파악한다.
   - 장르와 시점 (사이드뷰 플랫포머 / 탑다운 / 액션 전투 / 퍼즐 등)
   - 이미 구현된 기법 (코드에서 `coyote`, `buffer`, `timeScale`, `shake`, `localScale` 등을 검색)
   - 이동 방식 (Rigidbody2D, CharacterController, Transform 직접 이동), 입력 방식 (Input System / 레거시)
   - 픽셀 아트 여부 (Pixel Perfect Camera, PPU)
   - 이미 있는 패키지 (DOTween, Cinemachine 등). 새 패키지는 승인 없이 추가하지 않는다.
2. **추천표 제시**: 3장의 장르별 추천을 기준으로, 이 게임에 맞는 기법만 골라 표로 보여 준다. 형식은 4장.
3. **승인 받기**: 사용자가 고른 항목만 구현한다. AskUserQuestion이 있으면 multiSelect로 묻고, 없으면 번호로 답하게 한다. 승인 내용을 `Docs/DESIGN_LOG.md`에 `구현 예정`으로 한 줄씩 적는다.
4. **구현**: 5장의 규칙대로 한 기법씩 넣는다. 한 번에 하나, 넣을 때마다 컴파일 확인.
5. **검증**: 6장 체크리스트로 확인하고, 무엇을 어떻게 확인했는지 보고한다. DESIGN_LOG 상태를 갱신한다.
6. **튜닝 안내**: 수치는 전부 인스펙터에서 바꿀 수 있게 두고, 어느 값을 어느 방향으로 바꾸면 어떤 느낌이 되는지 알려 준다.

---

## 1. 용어 사전

각 항목: **정의** / 권장 시작값 / 어울리는 곳 / 구현 요점 / 함정.
수치는 커뮤니티에서 널리 쓰는 시작점이다. 정답이 아니라 출발점이며, 플레이테스트로 맞춘다.
프레임 값은 60fps 기준. 코드는 항상 **초 단위**로 저장한다 (프레임레이트가 바뀌어도 같은 느낌).

### A. 입력 관용 (Input Forgiveness) — 플레이어가 "억울하지 않게"

| 용어 | 정의 | 시작값 | 구현 요점 | 함정 |
|---|---|---|---|---|
| **코요테 타임** (Coyote Time) | 발판에서 떨어진 직후 잠깐은 점프 허용 | 0.08~0.12초 (Celeste 약 5프레임) | 접지 중엔 타이머를 최대로, 공중에선 감소. 점프 시 0으로 | 점프로 뜬 직후엔 코요테가 남지 않게 (이중 점프 버그) |
| **점프 버퍼** (Jump Buffering) | 착지 직전에 누른 점프를 기억했다가 착지 순간 실행 | 0.1~0.15초 | 누를 때 타이머 세팅, 착지 판정 시 소비 | 버퍼가 남은 채 다른 동작이 끼면 의도치 않은 점프 |
| **입력 버퍼** (Input Buffer) | 공격·대시 등을 동작 중에 미리 누르면 큐에 넣었다가 가능해지는 순간 실행 | 액션 0.1~0.25초, 격투 0.05~0.17초 | 액션 이름+누른 시각 저장, 가능 시점에 가장 최근 것 1개 소비 | 너무 길면 "안 누른 공격이 나간다" |
| **코너 보정** (Corner Correction) | 머리가 천장 모서리에 몇 픽셀 걸리면 옆으로 밀어서 통과 | 2~4픽셀 | 상승 중 천장 충돌 시 좌우로 n픽셀 레이캐스트 후 비어 있으면 이동 | 벽 안으로 밀려 끼이지 않게 검사 |
| **레지 어시스트** (Ledge Assist) | 점프가 발판 모서리에 살짝 못 미치면 올려 줌 | 2~4픽셀 | 하강 중 발 근처만 걸리면 위로 스냅 | 의도한 낙사까지 구해 주지 않게 범위 작게 |
| **에임 어시스트 / 자석** (Aim Assist, Magnetism) | 근처 적이나 상호작용 대상으로 공격·선택을 살짝 끌어당김 | 각도 10~20도, 거리 제한 | 범위 안 후보 중 가장 가까운 것으로 방향 보정 | 여러 대상이 겹치면 우선순위 규칙 필요 |
| **상호작용 관용 범위** | 탑다운에서 오브젝트를 정확히 마주보지 않아도 E/클릭이 먹힘 | 히트박스를 스프라이트보다 1~4픽셀 크게 | 상호작용 콜라이더 분리, 가장 가까운 대상 하이라이트 | 겹친 대상 중 무엇이 선택되는지 보여 줘야 함 |

### B. 이동과 점프 (Movement)

| 용어 | 정의 | 시작값 | 구현 요점 | 함정 |
|---|---|---|---|---|
| **가변 점프 높이** (Variable Jump Height) | 짧게 누르면 낮게, 길게 누르면 높게 | 버튼을 떼면 상승 속도 x0.4~0.5 | 상승 중 버튼 떼는 순간 y속도 감소 | 하강 중엔 적용하지 않음 |
| **낙하 가중** (Fall Multiplier / 비대칭 중력) | 내려올 때 중력을 더 세게 | 상승 대비 1.4~2배 | `vy < 0`이면 gravityScale 증가 | 너무 크면 "뚝 떨어진다" |
| **정점 체공** (Apex Hang) | 점프 꼭대기에서 중력을 줄여 잠깐 떠 있음 | 정점 근처(|vy| 작을 때) 중력 x0.5 | 버튼을 누르고 있을 때만 적용 (Celeste 방식) | 둥둥 뜨는 느낌 주의 |
| **최대 낙하 속도** (Terminal Velocity) | 낙하 속도 상한 | 점프 초속의 1.2~1.5배 | 매 프레임 vy 클램프 | 너무 낮으면 느릿느릿 |
| **빠른 낙하** (Fast Fall) | 공중에서 아래 입력 시 더 빨리 떨어짐 | 최대 낙하 속도 x1.5 | 아래+공중일 때 상한 증가 | |
| **가속/감속 곡선** (Acceleration / Friction) | 최고 속도까지 걸리는 시간과 멈추는 시간 | 가속 0.05~0.1초, 감속 0.05초 | `Mathf.MoveTowards`로 목표 속도에 접근 | 0초면 로봇 같고, 길면 얼음판 |
| **턴 어라운드 가속** | 반대 방향 입력 시 더 빠르게 전환 | 일반 가속 x1.5~2 | 입력 부호와 속도 부호가 다르면 가속 증가 | |
| **공중 제어** (Air Control) | 공중에서 좌우 조작 비율 | 지상 가속의 0.6~1.0 | 공중일 때 가속 계수 적용 | |
| **벽 점프 입력 잠금** | 벽 점프 직후 잠깐 좌우 입력 무시 | 0.1~0.15초 | 잠금 동안 입력 대신 튕긴 속도 유지 | 길면 조작감 상실 |
| **대시 무적** (Dash i-frames) | 대시 중 피격 무시 | 대시 시간의 50~100% | 레이어 변경 또는 무적 플래그 | 시각적으로 무적임을 보여 줄 것 |

### C. 타격감 (Impact / Combat Feel)

| 용어 | 정의 | 시작값 | 구현 요점 | 함정 |
|---|---|---|---|---|
| **히트 스톱** (Hit Stop / Hitlag / Freeze Frame) | 맞는 순간 아주 짧게 멈춤 | 약공 0.03~0.05초, 강공 0.06~0.1초, 치명타 0.1~0.15초 | 5장 코드. `Time.timeScale`을 0~0.05로, 실시간으로 대기 후 복구 | 연타 시 겹침 처리 필수. 남발하면 끊겨 보임 |
| **부분 히트 스톱** | 세계 전체가 아니라 공격자와 피격자만 멈춤 | 위와 같음 | 두 오브젝트의 Animator.speed=0, 속도 저장 후 정지 | 멀티 적 환경에서 더 자연스러움 |
| **넉백** (Knockback) | 피격 시 반대 방향으로 밀림 | 강공일수록 크게, 0.1~0.2초 동안 입력 무시 | 속도를 덮어쓰고 짧게 제어 잠금 | 벽 끼임 검사 |
| **히트 플래시** (Hit Flash) | 맞은 대상을 흰색으로 번쩍 | 0.05~0.1초 | 머티리얼 프로퍼티(_FlashAmount)나 SpriteRenderer 색 교체 | 공유 머티리얼을 직접 바꾸면 모두 번쩍임 → MaterialPropertyBlock |
| **화면 흔들림** (Screen Shake, 트라우마 방식) | 충격량을 0~1 "트라우마"로 쌓고, 실제 흔들림은 트라우마의 제곱 | 약공 0.2, 강공 0.4~0.6, 감쇠 초당 1~1.5 | 5장 코드. 랜덤 대신 Perlin noise로 부드럽게 | 모든 행동에 넣으면 멀미. 접근성 옵션 필수 |
| **카메라 킥** (Camera Kick / Recoil) | 한 방향으로 순간 밀었다가 복귀 | 2~6픽셀 | 공격 방향으로 오프셋 후 이징 복귀 | 흔들림과 동시 사용 시 약하게 |
| **줌 펀치** (Zoom Punch) | 큰 타격 때 카메라를 살짝 줌인 후 복귀 | 크기 3~8% | Orthographic size 트윈 | 픽셀 퍼펙트 카메라와 충돌 가능 |
| **슬로 모션** (Slow-mo / Bullet Time) | 결정타·보스 처치 때 느리게 | timeScale 0.2~0.4, 0.3~1초 | 히트 스톱과 같은 관리자에서 처리 | 오디오 피치도 같이 낮추면 극적 |
| **피격 무적** (i-frames) | 맞은 후 잠깐 다시 안 맞음 | 0.5~1.5초, 깜빡임 | 타이머 + 스프라이트 깜빡임 | 깜빡임이 너무 빠르면 광과민 위험 |
| **데미지 숫자** (Damage Numbers) | 피해량을 떠오르는 숫자로 표시 | 0.6~1초, 위로 + 페이드 | 오브젝트 풀 사용 | 화면이 숫자로 덮이지 않게 합치기 |
| **임팩트 프레임** (Impact Frame) | 타격 순간 1~2프레임 특수 이미지(흑백 반전, 스파크 등) | 1~3프레임 | 히트 스톱 시간 동안 표시 | 플래시 강도 접근성 고려 |

### D. 애니메이션 원칙 (Animation)

| 용어 | 정의 | 시작값 | 구현 요점 | 함정 |
|---|---|---|---|---|
| **스쿼시 앤 스트레치** (Squash & Stretch) | 점프 때 세로로 늘고, 착지 때 납작해짐. 부피는 유지 | 착지 (1.25, 0.8), 점프 (0.8, 1.2), 0.1~0.15초 복귀 | **스프라이트 자식 오브젝트**의 localScale만 바꿈 (콜라이더 있는 루트는 건드리지 않음). 피벗은 발밑 | 픽셀 아트는 비정수 배율에서 픽셀이 뭉개짐 → 변형을 작게 하거나 전용 프레임으로 대체 |
| **예비 동작** (Anticipation) | 동작 전에 반대 방향으로 살짝 움츠림 | 2~6프레임 | 애니메이션 프레임 또는 짧은 스케일 트윈 | 입력 반응이 늦어 보이지 않게 짧게 (플레이어 조작에는 최소화) |
| **팔로 스루** (Follow-through / Overshoot) | 멈출 때 목표를 살짝 지나쳤다 돌아옴 | 이징 OutBack | UI·카메라·무기 휘두르기에 사용 | |
| **이징 / 트윈** (Easing / Tweening) | 선형 대신 가속·감속 곡선으로 값 변화 | 등장 OutBack/OutQuad, 퇴장 InQuad | DOTween이 있으면 사용, 없으면 AnimationCurve + 코루틴 | 이미 있는 트윈 라이브러리 재사용 |
| **2차 동작** (Secondary Motion) | 머리카락·망토·꼬리처럼 본체를 따라 늦게 움직이는 부분 | 지연 0.05~0.15초 | 위치를 Lerp로 따라가게 | 물리 조인트는 과함 |
| **잔상 / 트레일** (Afterimage / Trail) | 빠른 이동 때 지나간 자리에 반투명 복사본 | 0.03~0.05초 간격, 0.2초 페이드 | 풀링된 SpriteRenderer에 현재 스프라이트 복사 | 매 프레임 Instantiate 금지 |

### E. 카메라 (Camera)

| 용어 | 정의 | 시작값 | 구현 요점 |
|---|---|---|---|
| **데드존** (Deadzone) | 캐릭터가 중앙 일정 범위 안에서는 카메라가 안 움직임 | 화면 폭의 10~20% | Cinemachine이 있으면 그 설정 사용 |
| **룩어헤드** (Look-ahead) | 이동 방향 앞쪽을 더 보여 줌 | 화면 폭의 10~25% | 속도 방향으로 오프셋을 부드럽게 |
| **스무딩** (Damping / Lerp follow) | 카메라가 부드럽게 따라옴 | 0.1~0.3초 | `SmoothDamp`. LateUpdate에서 |
| **수직 지연** (Y-lag / Platform snap) | 점프 중엔 카메라 Y를 덜 따라가고 착지하면 맞춤 | | 접지 시에만 Y 목표 갱신 |
| **픽셀 스냅** | 픽셀 아트에서 카메라를 정수 픽셀 위치에 맞춤 | PPU 기준 | Pixel Perfect Camera 사용 시 흔들림도 정수 픽셀로 |

### F. 오디오·기타 피드백

| 용어 | 정의 | 시작값 | 구현 요점 |
|---|---|---|---|
| **피치 랜덤화** | 같은 효과음도 매번 피치를 조금씩 다르게 | ±5~10% | 재생 시 pitch = 1 + Random.Range |
| **레이어드 사운드** | 타격음을 "툭(저음)+찰칵(고음)+잔향"으로 겹침 | | 한 이벤트에 여러 클립 |
| **사운드 덕킹 / 정적** | 큰 타격 직전 0.05~0.1초 소리를 줄여 대비 | | 믹서 스냅샷 또는 볼륨 트윈 |
| **콤보 피치 상승** | 연속 획득·연속 타격마다 피치를 올림 | 반음씩 | 카운터 + 리셋 타이머 |
| **햅틱 / 진동** | 패드 진동 | 약 0.08~0.12초, 강 0.15~0.2초 | Input System Gamepad.SetMotorSpeeds |
| **파티클** | 착지 먼지, 타격 스파크, 획득 반짝임 | 짧고(0.2~0.5초) 적게 | 풀링, 정렬 레이어 명시 |
| **UI 주스** | 버튼 눌림 스케일, 숫자 카운트업, 획득 아이템이 UI로 날아감 | 0.1~0.2초 | 트윈, unscaledTime 사용 (히트 스톱 중에도 UI는 움직이게) |

### G. 접근성 (Accessibility) — 주스를 넣으면 같이 넣는다

- 화면 흔들림 세기 슬라이더 (0~100%), 번쩍임 줄이기, 진동 끄기.
- 하나의 설정값(예: `GameFeelSettings.shakeScale`)을 모든 흔들림이 곱하도록 만든다.
- 깜빡임은 초당 3회를 넘지 않게 한다.

---

## 2. 기법 분류 (무엇이 "규칙"이고 무엇이 "연출"인가)

- **조작 규칙을 바꾸는 것** (A, B): 코요테, 버퍼, 가변 점프 등. 레벨 난이도에 영향 → 레벨 디자인 전에 넣고 수치를 고정해야 한다.
- **연출만 바꾸는 것** (C~F): 언제 넣어도 된다. 다만 히트 스톱과 넉백은 전투 템포를 바꾸므로 전투 밸런스 전에 넣는다.
- 우선순위: **입력 관용 → 이동 곡선 → 타격감 → 애니메이션 → 카메라 → 오디오/파티클 → 접근성 옵션**.

---

## 3. 장르별 추천 (진단 결과로 고른다)

| 장르 | 필수 (거의 항상) | 추천 | 보류 (보통 안 맞음) |
|---|---|---|---|
| 사이드뷰 플랫포머 | 코요테, 점프 버퍼, 가변 점프, 낙하 가중, 가속 곡선 | 정점 체공, 코너 보정, 착지 스쿼시, 착지 먼지, 카메라 룩어헤드+Y지연 | 줌 펀치 |
| 2D 액션 / 근접 전투 | 입력 버퍼, 히트 스톱, 히트 플래시, 넉백, 피격 무적 | 트라우마 흔들림, 카메라 킥, 데미지 숫자, 레이어드 타격음, 대시 잔상 | 과한 슬로 모션 |
| 탑다운 어드벤처 / 퍼즐 / 상호작용 중심 | 가속·감속 곡선(짧게), 상호작용 관용 범위 + 하이라이트, UI 주스 | 대상 하이라이트 스쿼시, 성공 시 파티클·사운드, 획득 연출, 카메라 스무딩 | 히트 스톱, 강한 흔들림, 넉백 (전투가 없으면) |
| 탑다운 슈팅 | 입력 버퍼(발사), 히트 플래시, 트라우마 흔들림(약하게) | 반동 카메라 킥, 탄피·머즐 플래시, 에임 어시스트 | 긴 히트 스톱 |
| 캐주얼 / 하이퍼캐주얼 | UI 주스, 콤보 피치 상승, 획득 파티클 | 스쿼시 앤 스트레치, 숫자 카운트업, 햅틱 | 히트 스톱 |
| 리듬 / 타이밍 | 입력 판정 관용 창(전후 대칭), 타격 피드백 즉시성 | 판정 텍스트 팝, 비트 맞춘 카메라 펄스 | 입력 버퍼(판정을 흐림) |

같은 게임 안에서도 **상황별로** 고른다. 예: 탑다운 퍼즐 게임의 "납품 성공" 장면에만 짧은 흔들림+파티클을 넣는다.

---

## 4. 추천표 형식 (사용자에게 보여 줄 때)

```
진단: <장르>, 이동 <방식>, 픽셀 아트 <예/아니오>, 이미 있는 것 <목록>

| # | 기법 | 이 게임에서 쓰는 곳 | 기대 효과 | 난이도 | 추천도 |
|---|---|---|---|---|---|
| 1 | 코요테 타임 | 플레이어 점프 | 발판 끝 점프 실패 감소 | 쉬움 | ★★★ |
| 2 | ... | | | | |

이미 구현됨(건드리지 않음): ...
안 맞아서 뺀 것: <기법> — <이유 한 줄>
```

- 추천도 ★★★ = 넣지 않으면 조작이 억울하게 느껴짐, ★★ = 확실히 좋아짐, ★ = 취향.
- 질문: "어떤 번호를 구현할까요? (예: 1,2,5 / 전부 / ★★★만)". 답을 받기 전에는 구현하지 않는다.

---

## 5. Unity 구현 규칙

### 공통
- 프로젝트 `CLAUDE.md`의 폴더·네임스페이스·코딩 규칙을 먼저 따른다. 이 스킬의 코드는 예시이며 기존 패턴이 우선이다.
- 이미 있는 스크립트(플레이어 컨트롤러 등)에 기능을 넣을 때는 **필요한 메서드만** 고친다. 통째로 다시 쓰지 않는다.
- 모든 수치는 `[SerializeField]` 또는 하나의 `GameFeelSettings` ScriptableObject에 둔다. 매직 넘버 금지. 플레이 중 인스펙터에서 바로 튜닝 가능해야 한다.
- 시간은 초 단위. 게임 시간 효과(히트 스톱)와 무관해야 하는 것(UI, 히트 스톱 타이머 자체)은 `unscaledDeltaTime` / `WaitForSecondsRealtime`.
- Unity 6의 Rigidbody2D 속도 프로퍼티는 `linearVelocity`다 (`velocity`는 구버전).
- 입력 판정(누른 순간)은 `Update`에서 읽고, 물리 적용은 `FixedUpdate`에서 한다. 누른 순간을 FixedUpdate에서 읽으면 입력이 사라진다.
- unityMCP로 작업하면 `unity-mcp-safe-ops` 규칙을 따른다 (스크립트 수정 후 `read_console`).

### 코요테 타임 + 점프 버퍼 (컨트롤러에 추가하는 부분만)
```csharp
[SerializeField] float coyoteTime = 0.1f;
[SerializeField] float jumpBufferTime = 0.12f;
[SerializeField] float jumpCutMultiplier = 0.5f;
float coyoteTimer, jumpBufferTimer;
bool jumpHeld;

void Update()
{
    coyoteTimer = IsGrounded() ? coyoteTime : coyoteTimer - Time.deltaTime;
    if (JumpPressedThisFrame()) jumpBufferTimer = jumpBufferTime;
    else jumpBufferTimer -= Time.deltaTime;
    jumpHeld = JumpHeld();

    if (jumpBufferTimer > 0f && coyoteTimer > 0f)
    {
        Jump();
        jumpBufferTimer = 0f;
        coyoteTimer = 0f; // 공중 이중 점프 방지
    }
    // 가변 점프: 상승 중 버튼을 떼면 상승 속도 감소
    if (!jumpHeld && rb.linearVelocity.y > 0f)
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
}
```
가변 점프의 감속은 버튼을 뗀 "순간"에만 한 번 적용되도록, 실제 코드에서는 `JumpReleasedThisFrame()`으로 바꾸는 편이 안전하다.

### 히트 스톱 (겹침 처리 포함)
```csharp
public class HitStop : MonoBehaviour
{
    static HitStop instance;
    float remaining;
    void Awake() => instance = this;

    public static void Play(float duration)
    {
        if (instance == null) return;
        instance.remaining = Mathf.Max(instance.remaining, duration); // 더 긴 쪽 유지, 누적하지 않음
        Time.timeScale = 0f;
    }
    void Update()
    {
        if (remaining <= 0f) return;
        remaining -= Time.unscaledDeltaTime;
        if (remaining <= 0f) Time.timeScale = 1f;
    }
}
```
- 일시정지 메뉴가 timeScale을 쓰는 프로젝트면, 히트 스톱 중 일시정지와 충돌하지 않는지 확인하고 기존 일시정지 시스템과 합친다.
- 씬 전환·사망 시 `Time.timeScale = 1f` 복구 확인.

### 화면 흔들림 (트라우마)
```csharp
public class CameraShake : MonoBehaviour
{
    [SerializeField] float maxOffset = 0.3f;   // 월드 단위
    [SerializeField] float maxAngle = 2f;
    [SerializeField] float decay = 1.2f;       // 초당 감소
    [SerializeField] float frequency = 25f;
    public static float GlobalScale = 1f;      // 접근성 옵션
    static CameraShake instance;
    float trauma; Vector3 basePos;

    void Awake() { instance = this; basePos = transform.localPosition; }
    public static void Add(float amount) { if (instance) instance.trauma = Mathf.Clamp01(instance.trauma + amount); }

    void LateUpdate()
    {
        float s = trauma * trauma * GlobalScale;
        float t = Time.unscaledTime * frequency;
        transform.localPosition = basePos + new Vector3(
            (Mathf.PerlinNoise(t, 0f) * 2f - 1f) * maxOffset * s,
            (Mathf.PerlinNoise(0f, t) * 2f - 1f) * maxOffset * s, 0f);
        transform.localRotation = Quaternion.Euler(0f, 0f, (Mathf.PerlinNoise(t, t) * 2f - 1f) * maxAngle * s);
        trauma = Mathf.Max(0f, trauma - decay * Time.unscaledDeltaTime);
    }
}
```
- 따라가기 카메라가 따로 있으면 이 스크립트는 **카메라의 자식 오브젝트**(또는 Cinemachine Impulse)에 붙여 따라가기와 싸우지 않게 한다.
- Pixel Perfect Camera를 쓰면 오프셋을 `1/PPU` 단위로 반올림한다. 회전은 픽셀 아트에서 보통 끈다 (`maxAngle = 0`).

### 스쿼시 앤 스트레치
```csharp
public class SquashStretch : MonoBehaviour // 스프라이트 자식(Visual)에 붙임
{
    [SerializeField] float returnSpeed = 12f;
    Vector3 baseScale;
    void Awake() => baseScale = transform.localScale;
    public void Play(float x, float y) => transform.localScale = Vector3.Scale(baseScale, new Vector3(x, y, 1f));
    void Update() => transform.localScale = Vector3.Lerp(transform.localScale, baseScale, 1f - Mathf.Exp(-returnSpeed * Time.deltaTime));
}
```
- 호출 예: 착지 `Play(1.25f, 0.8f)`, 점프 `Play(0.8f, 1.2f)`.
- 좌우 반전을 localScale.x 부호로 하는 프로젝트면, 반전 오브젝트와 스쿼시 오브젝트를 분리하거나 `baseScale`의 부호를 유지한다.
- 피벗이 중앙이면 납작해질 때 발이 뜬다. 스프라이트 피벗을 Bottom으로 하거나 Visual 오브젝트 위치를 보정한다.

### 히트 플래시
- 셰이더에 플래시 파라미터가 있으면 `MaterialPropertyBlock`으로 값만 바꾼다. 없으면 SpriteRenderer.color를 흰색으로 바꾸는 방식은 스프라이트 색이 곱해질 뿐 흰색이 되지 않으므로, 플래시 전용 셰이더/머티리얼이 필요한지 사용자에게 먼저 묻는다.

### 이벤트 묶기 (한 번에 여러 피드백)
- 타격 하나에 히트 스톱+흔들림+플래시+사운드+파티클을 각각 부르지 말고, `OnHit(HitInfo)` 같은 한 지점에서 세기(약/강/치명)에 따라 묶어서 호출한다. 이미 이벤트 시스템이 있으면 그걸 쓴다.

---

## 6. 검증 체크리스트 (구현 후 반드시)

1. `read_console` 컴파일 에러 0.
2. 플레이 모드에서 기법별로 확인하고 결과를 보고한다:
   - 코요테: 발판 끝에서 한 발 떨어진 뒤 점프가 되는가. 점프 정점에서 다시 점프가 **안** 되는가.
   - 버퍼: 착지 직전 눌러도 착지와 동시에 점프하는가. 공중에서 일찍 눌렀을 때(버퍼 시간 초과) 무시되는가.
   - 히트 스톱: 연타 시 멈춤이 누적되어 길어지지 않는가. 끝난 뒤 timeScale이 1인가. 일시정지 메뉴와 충돌 없는가.
   - 흔들림: 흔들림 후 카메라가 원래 위치로 돌아오는가. GlobalScale 0이면 흔들림이 없는가.
   - 스쿼시: 콜라이더 크기가 변하지 않는가. 좌우 반전이 깨지지 않는가. 발이 바닥에서 뜨지 않는가.
3. 가능하면 순수 로직(타이머 판정)을 EditMode 테스트로 고정한다.
4. `Docs/DESIGN_LOG.md`에서 해당 항목 상태를 갱신하고, 최종 수치를 기록한다.

직접 플레이로 확인할 수 없는 상황(에디터 미연결 등)이면 "확인하지 못함"이라고 분명히 쓰고, 사용자가 확인할 항목을 위 체크리스트에서 골라 준다.

---

## 7. 튜닝 안내 (구현 후 사용자에게)

| 느낌 | 바꿀 값 |
|---|---|
| 점프가 둥둥 뜬다 | 낙하 가중 ↑, 정점 체공 ↓, 점프 시간 ↓ |
| 점프가 무겁고 뚝 떨어진다 | 낙하 가중 ↓, 정점 체공 ↑ |
| 발판 끝에서 자꾸 떨어진다 | 코요테 타임 ↑ (0.15 넘기면 공중 점프처럼 보임) |
| 미끄럽다 | 감속 시간 ↓, 턴 어라운드 가속 ↑ |
| 타격이 가볍다 | 히트 스톱 ↑, 흔들림 ↑, 타격음 저음 레이어 추가 |
| 전투가 끊긴다 | 히트 스톱 ↓, 약공에서 흔들림 제거 |
| 화면이 어지럽다 | 흔들림 감쇠 ↑, 최대 오프셋 ↓, 회전 0 |

---

## 8. 하지 말 것

- 승인 없이 구현하기, 승인하지 않은 기법을 "덤으로" 넣기.
- 새 패키지(DOTween, Feel 등) 무단 설치. 필요하면 이유와 함께 먼저 묻는다.
- 모든 행동에 흔들림·히트 스톱 넣기. 중요도에 비례하게.
- 콜라이더가 있는 루트 오브젝트의 스케일 변경.
- 수치를 코드에 하드코딩.
- 플레이로 확인하지 않고 "됩니다"라고 보고하기.