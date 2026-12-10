# 위 화면 코드에 미리 심어 둘 것 (영상과 합치기 대비, 12/9)

이 문서를 그대로 Codex에 붙여 넣는다. 대상 폴더: `Assets/_Project/Art/UpperProjection/` (위 화면 담당 파일만 고친다).

## 지금 상황 (Codex가 알아야 할 전제)
- 위 화면은 계속 재생되고, **분기 때만** 마우스로 생각을 고른다. 아래 화면은 `ADHD.Flow.LowerScreen`(`Assets/_Project/Scripts/Flow/LowerScreen.cs`, 아래 화면 담당 파일)이 그린다.
- 지금 아래 화면은 대부분 **콘티 그림 두 장(시작 · 끝)이 겹쳐 바뀌는 것**이다. 앞으로 컷마다 **MP4 영상**(`Art/Video/play/{컷}.mp4`, 1920×1080, 24fps, 소리 없음)이 하나씩 들어온다. 영상이 있으면 `LowerScreen.PlayCut`이 영상을, 없으면 그림을 보여 준다. 두 가지가 한동안 섞여 나온다.
- 영상 길이는 프리비즈 길이(`ContiLibrary.Info(cut).sec`)와 **다르다** (생성 영상은 1~2초 길게 뽑아 자른다). 컷마다 길이가 바뀔 수 있다.
- 카메라는 1인칭이고 컷 안에서 계속 움직인다. 그림 두 장일 때처럼 "시작 화면 / 끝 화면" 두 가지 상태만 있는 것이 아니다.

## A. 아래 화면 `LowerScreen`의 공개 API (12/9 만들어 둠: `Assets/_Project/Scripts/Flow/LowerScreenLink.cs`)
> 12/10: 공개 창구 본체는 팀원의 `Art/UpperProjection/LowerLink.cs`가 맡음 (둘이 겹쳐서 정리). `LowerScreenLink.cs`에는 `SetFlowing` · `thought:i` 시점 · `WaitCut01`만 남음. `ScreenToVideoUv`는 `LowerLink.cs`의 모양(Vector2를 돌려줌, 밖이면 -1)을 따름
위 화면 코드는 아래 이름만 쓴다. **이미 있으니 임시 파일은 만들지 않는다.** pull 받으면 바로 쓸 수 있다.
- `OriginalMediaArtFlow.Start()`의 `lower.SetLines(...)` 다음 줄에 `lower.SetFlowing(data["flowing"] as JObject);` 한 줄을 더하면 흐르는 생각 시점(`thought:i`)도 `CutMarker`로 온다.
- 대사 자막도 이제 초가 아니라 컷 안의 비율(`at`)로 뜬다. 영상 길이가 달라도 맞다.

| 이름 | 뜻 |
|---|---|
| `string CurrentCut { get; }` | 지금 화면에 보이는 컷 ID (멈춤 화면 포함). 없으면 null |
| `float CutTime01 { get; }` | 지금 컷 안의 위치 0~1 (영상이면 영상 시간, 그림이면 겹침 진행). 멈춤 화면이면 1 |
| `float CutLengthSeconds { get; }` | 지금 컷의 실제 길이(초, 재생 속도 반영). 영상이면 영상 길이 |
| `bool IsVideo { get; }` | 지금 컷이 영상인지 |
| `bool IsHolding { get; }` | 끝 프레임에서 멈춰 있는지 (분기 대기 화면) |
| `event Action<string> CutStarted` | 컷이 화면에 처음 보일 때 (영상 첫 프레임이 그려진 뒤) |
| `event Action<string> CutEnded` | 컷이 끝 프레임에 닿았을 때 (넘기기로 끝나도 부름) |
| `event Action<string,string> CutMarker` | 컷 안의 표시 시점 (컷 ID, 표시 이름). `line:0`(대사, 전화 대사 포함), `thought:0`(흐르는 생각). 비율은 flow.json의 `at` |
| `bool ScreenToVideoUv(Vector2 screenPos, out Vector2 uv)` | 화면 픽셀 → 영상 UV. 화면 밖이면 false (마우스는 지금 있는 `TryMouseInFrame(out uv)`를 그대로 써도 됨) |
| `void Preload(IEnumerable<string> cutIds)` | 다음에 나올 수 있는 컷 영상 파일을 미리 읽어 둠 (화면에는 영향 없음, 여러 번 불러도 됨) |
| `void SetFlowing(JObject flowing)` | 흐르는 생각 표를 넘김 (위 설명) |

**좌표 약속:** 아래 화면 좌표는 모두 "영상 UV" 하나로 쓴다. 1920×1080 전체 화면 기준 0~1, **(0,0)이 왼쪽 아래**. 지금 `MarketVideoLandmarks`는 왼쪽 위 기준이라 읽을 때 한 번만 뒤집는다.

## B. 위 화면 코드에 심을 것 (Codex 작업 목록)

1. **아래 화면 내부를 직접 읽지 않기.**
   `LowerMarketGaze.cs`의 `partial class LowerScreen`이 `imgStart`, `imgEnd`, `FrameBlend`, `FrameScale`, `restingOnEndFrame`, `shownCut`을 읽는다. 영상이 들어오면 이 값들은 뜻이 없어진다(영상은 `imgStart` 하나에 그려지고 `FrameBlend`는 계속 0).
   → `MemoryUnderPointer`를 A의 `CurrentCut`, `CutTime01`, `IsHolding`만 쓰게 바꾸고, `partial class LowerScreen` 부분은 위 화면 폴더 밖으로 옮기지 말고 비워 둔다(아래 화면 쪽이 같은 기능을 공개 API로 대신 만든다).

2. **랜드마크(물건 위치)를 "시간에 따라 움직이는 상자"로.**
   지금 `MarketVideoLandmarks.Hit(cut, end, uv)`는 시작 · 끝 두 장의 고정 상자다. 영상에서는 카메라가 돌아서 물건이 화면을 가로지른다.
   → `Hit(string cut, float t01, Vector2 videoUv)`로 바꾼다. 데이터는 컷마다 **시간 키 목록**: `{ t: 0~1, boxes: [{kind, label, xMin, yMin, xMax, yMax}] }`, 키 사이는 직선 보간.
   → 데이터는 코드에 쓰지 말고 **JSON 파일**에서 읽는다: `Assets/_Project/Data/lower_landmarks.json` (아래 화면 쪽이 Blender 카메라에서 0.1초마다 물건 상자를 계산해 만들어 준다. 영상이 프리비즈 카메라를 따라 만들어지므로 그대로 맞는다).
   → 파일에 그 컷이 없으면 지금의 손으로 잰 두 장 값을 쓰도록 남겨 둔다 (`t01 < 0.5`면 시작, 아니면 끝).
   → `MarketMemoryKind`와 라벨 이름은 그대로 쓴다. 새 종류가 필요하면 enum 끝에 더한다(순서 바꾸지 않기).

3. **시간을 초로 적지 않기.**
   위 화면이 아래 영상에 맞춰 무언가를 할 때(예: 고기 코너가 보일 때 단어 반짝임) 초를 코드에 적지 말고 `CutMarker` 이벤트나 `CutTime01`의 비율로 건다. 컷 길이 대기도 `CutLengthSeconds`나 `PlayCut`이 끝나기를 기다리는 것으로. `ContiLibrary.Info(cut).sec`는 프리비즈 길이라 영상과 다르다.

4. **분기 대기 화면을 한 함수로 모으기.**
   지금 `lower.Hold(hub)` + `lower.SetDim(true)`가 `Run`, `WaitForCampChoice`, `StepBack` 여러 곳에 흩어져 있다. → `void WaitScreen(string cutId)` 하나로 모은다. 나중에 멈춘 그림 대신 **짧은 반복 영상**(숨 쉬는 듯한 대기 화면)으로 바꿀 때 그 함수만 고친다.

5. **고를 후보가 정해지면 미리 열기.**
   분기 화면에서 마우스가 후보 생각 위에 올라가면(또는 고르기 직전) 그 생각의 다음 컷들을 `lower.Preload(...)`로 넘긴다. 영상 하나를 여는 데 최대 몇 초 걸려서, 고른 뒤 화면이 멈칫하는 것을 줄인다.
   → 마트: 후보 단어 위에 올라갈 때 `CompanionMartHover(int word)` 같은 이벤트를 하나 더 낸다 (지금은 고른 뒤의 `CompanionMartSelected`만 있음). 캠핑은 `CompanionMainSelected`를 그대로 쓴다.
   → 다음 컷 목록은 `flow.json`에서 찾는다 (`mart.initial[i].approach`, `camp.initial[i].approach`). 컷 ID를 코드에 적지 않는다.

6. **아무도 고르지 않을 때(전시장).**
   분기에서 마우스 입력이 N초(인스펙터 값, 기본 25초) 없으면 지금의 `AutoPilot` 고르기를 한 번 부른다. 체험자가 떠나도 전시가 멈추지 않게. 엔딩 뒤 자동 처음으로(`Restart`)는 이미 있으니 그대로.

7. **`Phase` 글자를 바꾸지 않기.**
   아래 화면 쪽 코드와 `LateUpdate`가 `"opening"`, `"mart/choose"`, `"mart/approach"`, `"mart/result"`, `"camp/choose"`, `"camp/approach"`, `"camp/result"`, `"ending"`, `"diary"`를 그대로 비교한다. 새 단계가 필요하면 새 글자를 더하고, 있는 것은 바꾸지 않는다.

8. **아래 화면 위쪽 1/4은 비워 둔 자리.**
   위에서 떨어진 생각 글이 내려앉는 자리(`lower.LandTarget`, 화면 높이 76~98%). 영상도 이 부분을 어둡게 비워 만든다. 위 화면에서 아래 화면으로 무엇을 떨어뜨릴 때는 `LandTarget`을 목표로 쓰고, 그 아래(영상 본문)에는 글을 오래 남기지 않는다.

9. **소리는 영상에 없다.**
   영상 파일은 소리 없이 들어온다 (`audioOutputMode = None`). 위 화면의 소리가 아래 장면 시점에 맞아야 하면 3번처럼 `CutMarker`/`CutStarted`에 건다.

10. **확인용 키 하나.**
    `L` 키: 지금 컷 ID · `CutTime01` · 영상 여부 · 마우스 아래 랜드마크 이름을 화면 구석에 띄웠다 껐다. 합칠 때 어긋남을 바로 찾기 위함. (지금 쓰는 키: A 자동 고르기, R 처음으로, ←/→/Space 넘기기, [ ] 속도, B 이전 컷, H 글자 숨기기, F5 디자인. 겹치지 않게)

## 하지 않을 것
- `LowerScreen.cs`, `FlowRunner.cs`, `ContiLibrary.cs`, `Assets/_Project/Data/flow.json`은 고치지 않는다 (아래 화면 담당). 필요한 것은 A 표의 이름으로 요청한다.
- 영상 파일 경로나 컷 길이를 위 화면 코드에 적지 않는다.
- 씬(`FlowPrototype.unity`)은 저장 전에 말한다 (`Docs/COLLAB.md`).

## 다 됐는지 확인
1. 콘티 그림만 있을 때 지금과 똑같이 돈다 (분기 고르기, 시선 단어, 되돌리기).
2. `Art/Video/play/`에 아무 컷 영상 하나를 넣고(예: 허브로 가는 컷) 돌렸을 때, 영상이 도는 동안 마우스 아래 랜드마크가 영상 속 물건을 따라간다 (L 키로 확인).
3. 분기에서 25초 손대지 않으면 저절로 하나가 골라진다.
4. Unity 콘솔 에러 0.
