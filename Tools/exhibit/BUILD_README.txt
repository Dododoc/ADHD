ADHD 전시 빌드 — 처음 한 번 할 일 (팀원 PC)

1. 이 폴더를 통째로 D:\ADHD_Build\ 같은 짧은 경로에 둔다. (안의 Art, Assets 폴더도 지우면 안 됨: 영상 · 소리)
2. 작동하는 PC의 UniGazeRuntime 폴더를 이 빌드의 ADHD.exe 옆에 통째로 복사한다.
   - Git pull만으로는 이 폴더가 설치되지 않는다(.gitignore에서 별도 관리).
   - python\python.exe, 모델 가중치, vendor 의존성, unity_worker.py, flow_visitor.py,
     visitor_track.py, FlowFinalOriginal\unity_worker.py, FriendOriginal\unity_worker.py 포함.
   - .venv만 복사하는 방식은 원래 PC의 Python 경로에 의존하므로 권장하지 않는다.
   - 시선폴더_찾기.bat 더블클릭 → 필수 파일이 있는 경우에만 초록 글 "찾음: ..." 및 unigaze_path.txt 생성.
   - 파일 확인이 성공해도 실제 9점 보정(운영 키 1)까지 테스트해야 한다.
3. Windows 설정 → 디스플레이
   - 프로젝터: "이 디스플레이를 주 디스플레이로 만들기", 해상도 3840×2160, 배율은 그대로
   - 운영 모니터: "디스플레이 확장"
4. 알림 끄기(방해 금지 켜기), 전원: 화면 끄기 · 절전 "안 함", Windows 업데이트 일시 중지
5. ADHD.exe 실행 → 처음 방화벽 창이 뜨면 "허용" (시선 추적 파이썬이 같은 PC 안에서 통신)

운영 키 (빌드)
  1 시선 추적 · 2 마우스 · 3 자세 다시 맞추기
  R 1초 누르기 = 이번 관객 끝 → 다음 관객 대기
  F2 = 보정 화면 운영 판(카메라 바꾸기)
  G = 화면 맞추기 격자(자홍 테두리 = 화면 가장자리) · M = 커서 보이기
  Ctrl+Shift+Q 2초 = 프로그램 끄기
  (개발용 키가 필요하면 ADHD.exe -debugkeys 로 실행)

문제가 생기면
  - BUILD_CHECK.txt: "빠짐 0"이어야 정상
  - 로그: %USERPROFILE%\AppData\LocalLow\DefaultCompany\ADHD\Player.log  (이 파일을 사진 대신 보내 주세요)
