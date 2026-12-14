# 점검 모드 (FlowTestMode) 쓰는 법

전시 씬 **FlowFinal**(위 화면 + 아래 화면)에서 컷 하나, 이음새 하나를 바로 틀어 보고 짧게 녹화하는 에디터 전용 도구예요.
코드: `Assets/_Project/Scripts/Flow/FlowTestMode.cs`, `LowerScreenDev.cs` (빌드에는 들어가지 않아요)

## 켜기 · 끄기
- 메뉴 **ADHD > 점검 모드 > 켜기 (FlowFinal 플레이 때)** → FlowFinal을 열고 플레이.
  - 시선 보정 화면을 건너뛰고(마우스 모드) 위 흐름의 진행을 멈춘 뒤, 아래 화면 검은 덮개를 걷어요.
  - 위 화면 그림(입자)은 계속 돌아요.
- 다 쓰면 **ADHD > 점검 모드 > 끄기**. 끄지 않으면 플레이할 때마다 점검 모드로 시작해요 (전시 전에 꼭 끄기).

## 화면 왼쪽 위 작은 판
| 칸 · 버튼 | 하는 일 |
|---|---|
| 컷 | 틀 컷 (예: `S0-1`) |
| 초 | 그 컷의 몇 초부터 (음수면 끝에서부터, 예: `-2`) |
| 앞 컷 | 이음새를 볼 때 앞 컷 (예: `K3-2s`) |
| 재생 | 컷을 그 초부터 재생 |
| 이음새 | 앞 컷 끝 2초 → 컷 (이음새 눈 깜빡임 · 멈춤 연출이 실제와 같이 걸려요) |
| 이음새+녹화 | 위와 같고 5초 녹화 |
| 녹화 5초 | 지금 화면을 5초 녹화 |

녹화는 `Art/Review/check_1215/clips/`에 mp4(화면 절반 크기, 실제 속도 24fps)로 저장돼요. 녹화 중에는 이 판이 화면에 찍히지 않아요.

## 목록으로 한꺼번에 (job)
`Art/Review/check_1215/_job.json`이 있으면 플레이하자마자 목록을 차례로 돌리고 끝나면 파일을 지우고 `clips/_done.txt`를 남겨요 (메뉴로 켜지 않아도 돼요).

```json
{"steps": [
 {"kind": "seam", "prev": "K3-2s", "next": "K3-3", "lead": 1.6, "rec": 7.5, "name": "seam_K3-2s_K3-3"},
 {"kind": "cut", "cuts": ["S0-1", "S0-2"], "from": 0, "rec": 9.5, "name": "phone_S0-1_memo"},
 {"kind": "diary", "before": "E6-3", "mart": "M1", "ending": "E6", "rec": 32, "name": "diary_E6"},
 {"kind": "dim", "cut": "S1-3", "rec": 1, "name": "dim_S1-3"},
 {"kind": "off", "rec": 1, "name": "off_lower"}
]}
```
- `seam`: 앞 컷 끝 `lead`초 전부터 → 다음 컷, `rec`초 녹화
- `cut`: `cuts`를 이어서 틀고 첫 컷은 `from`초부터
- `diary`: (`before` 컷 끝 1초) → 엔딩 일기. `mart` = 마트 결과(M1~M6), `ending` = E1~E6
- `dim`: 컷 끝 프레임에서 멈춘 뒤 분기 덮개(어둡게)
- `off`: 전시 시작(설문) 때처럼 아래 화면을 덮개로 끔 · `clear`: 아무것도 없는 아래 화면

로그 `clips/_log.json`에 프레임마다 시각 · 눈꺼풀 닫힘(0~1) · 영상 초 · 컷이 적혀요.
분석: `python Tools/check_clips.py Art/Review/check_1215/clips` → 클립마다 밝기 · 프레임 차이(`_metrics.json`), 접촉 시트(`*_sheet.jpg`).

## 왜 예전에 FlowFinal에서 컷만 틀면 아래 화면이 까맸나
흐름(OriginalMediaArtFlow)이 처음 '설문' 단계에서 `lower.HidePictures(true)`로 아래 화면 전체를 검은 판으로 덮어요. 컷만 틀어도 그 판이 위에 남아 있었어요. 점검 모드는 흐름 진행을 멈추고 그 판을 걷어요.
예전 녹화기(ReviewRecorder)가 안 켜진 이유: `ExhibitionCalibration` · `OriginalMediaArtFlow`라는 이름의 클래스가 두 벌(팀원 예전 폴더의 전역 이름 · FlowFinalOriginal)이라 다른 쪽을 찾고 있었어요. 지금은 `FlowFinalOriginal.`을 붙여 고쳤어요.
