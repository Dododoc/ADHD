# UniGaze runtime (Windows x64)

팀원은 프로젝트를 Pull한 뒤 프로젝트 루트 PowerShell에서 한 번 실행합니다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\UniGazeRuntime\setup.ps1
```

NVIDIA가 없거나 작은 다운로드로 확인하려면 `-Backend cpu`를 붙입니다.
기본 cu128은 CUDA 12.8 PyTorch wheel을 사용하며 호환 NVIDIA 드라이버가 필요합니다.
별도 Python 설치, PATH 설정, CUDA Toolkit 설치, 모델 수동 복사는 필요하지 않습니다.
설치에는 인터넷과 수 GB의 디스크 공간이 필요하며 CPU 추론 속도는 장비에 따라 낮을 수 있습니다.
완료 후 기존 Unity FlowFinal 씬을 실행하고 카메라 접근을 허용하여 기존 9점 보정을 진행합니다.
마우스 대체 입력과 기존 시선 판정·씬 구조는 그대로입니다. 설치 성공은 카메라 화질과
개인별 실제 시선 정확도 검증을 대신하지 않으므로 팀원 장비에서 현장 보정 확인이 필요합니다.

설치기는 공식 CPython 3.12 x64, PyTorch, 고정된 Python 의존성, B16 및 FAN/S3FD 모델을
설치하고 네 진입점에서 실제 모델 초기화와 빈 프레임 응답을 검증합니다. 모델은 SHA256을
검사하며 이후 실행에는 네트워크가 필요 없습니다. 재실행 시 정상 파일은 재사용합니다.
기존 `python` 폴더는 교체하지 않습니다. 이미 별도 설치된 환경은 먼저 백업해 두세요.
`requirements-lock.txt`는 원래 CUDA 환경 기록, `requirements-runtime.txt`는 공통 의존성입니다.
외부 구성요소의 사용 조건은 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)를 확인하세요.

## 포함된 실제 실행 모듈

* `unity_worker.py`, `unigaze_adapter.py`: Unity NDJSON 통신과 현재 추론·보정 경로.
* `FlowFinalOriginal/`: 원본 FlowFinal의 독립 worker, adapter, geometry 및 eye/landmark 모듈.
* `FriendOriginal/`: 독립 worker/adapter 및 input_pair, pose_points, eye/landmark 모듈.
* `flow_visitor.py`, `visitor_track.py`: 기존 관람자 추적 wrapper. Unity가 작업 디렉터리를
  UniGazeRuntime으로 설정하고 `flow_visitor.py FriendOriginal`로 실행합니다.
* camera_exposure, calibration_geometry, landmark_precision, personal_eye_gate,
  one_pass_calibration, screen_curvature, fixation_upgrade/replay 및 vendored inference code.

Unity의 기존 `python/python.exe` 탐색 규칙에 맞춰 설치하므로 C# 경로 변경이 없습니다.
`FlowFinalOriginal`과 `FriendOriginal`은 같은 모델·환경을 공유하면서 Python 프로세스마다
자기 폴더의 모듈을 우선 import합니다. vendor의 gazelib 및 face_model.txt도 동봉했습니다.

## 대용량 파일과 제외 항목

로컬 원본 조사: Python 약 4,788 MB, 모델 약 330 MB, FAN/S3FD 캐시 약 177 MB,
OpenVINO 폴더 약 685 MB. 소스는 Git으로 배포하며 바이너리는 원본 서버에서 설치합니다.
Git LFS에 동일한 외부 배포물을 중복 저장하지 않습니다. `downloads.json`에 원본 URL,
버전, 해시가 있습니다. 캐시·개인 카메라 보정·로그·임시 파일·인증서·ZIP 전체 복사본·테스트
이미지/영상은 커밋하지 않습니다. 모델 캐시 디렉터리에는 설치기에서 확인한 체크포인트만 둡니다.

`laptop_inference/ov_backend.py`는 기존 선택적 Intel GPU backend 소스입니다.
생성된 IR과 설치 패키지는 배포하지 않으며 이번 기본 설치는 PyTorch CPU/CUDA 경로를 사용합니다.
기존 IR이 있는 PC의 자동 OpenVINO 선택은 바꾸지 않습니다. OpenVINO 환경이 없는 새 PC에서
`UNIGAZE_LAPTOP_MODE=1`을 설정하지 마세요.

## 검증

```powershell
.\UniGazeRuntime\python\python.exe -B .\UniGazeRuntime\verify_runtime.py
.\UniGazeRuntime\python\python.exe -B -m unittest discover -s .\UniGazeRuntime -p "test_*.py"
```

공개 얼굴 fixture를 사용하는 기존 통합 테스트 1개는 이미지가 없는 배포본에서 명시적으로 skip합니다.
검증기는 카메라를 열거나 사진을 저장하지 않고 실제 모델 초기화·추론 프로토콜을 검사합니다.
Unity 빌드 배포 시 프로젝트 루트의 설치 완료된 `UniGazeRuntime`을 게임 실행 파일 옆에 둡니다.
