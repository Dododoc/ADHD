# 졸업전시 ADHD 설계 변경 기록

결정은 여기에 바로 적는다. 채팅에서 정한 내용도 한 줄 남기면 다음 세션(Code 포함)이 읽는다.
상태: 구현 예정 = 결정만 됨 / 반영 대기 = 코드에는 들어갔고 문서 반영 전 / 문서 반영 완료 = GDD·기획서에 반영함

| 항목 | 결정 | 이유 | 상태 |
| --- | --- | --- | --- |
| 시나리오 | 「마트 → 캠핑장」 2챕터, 선택 2번, 각 결과 6개(M1~M6, C1~C6) + 증상 엔딩 6개(E1~E6). 상세는 `SCENARIO.md` | FigJam 시나리오 페이지 '플로우 기본 틀' 기준 (11/19 정리) | 문서 반영 완료 |
| 명칭 | '미디어아트'라는 말 대신 '생각 투사면/위 화면'으로 부름 | 11/13 교수님 피드백 | 문서 반영 완료 |
| 아래 화면 룩 | 로우키 실사(밤의 실사 시네마). 위 투사면과 빛 모티프 공유 | 실사여야 위의 비현실 생각과 대비, 생성 영상도 실사가 안정적 | 문서 반영 완료 |
| 영상 파이프라인 | Unity 촬영 생략: Blender 렌더 → AI 사실화 → Higgsfield. 1인칭 손·몸은 렌더에 포함 | Cycles/EEVEE가 URP보다 사실적, 손은 시작·끝 프레임에 있어야 일관됨 | 문서 반영 완료 |
| 첫 제작 경로 | 시작 → M3 → C4 → E6 버티컬 슬라이스 먼저 | 톤·비용·시간 실측 후 확장 | 구현 예정 |
| 폴더 | Blender·렌더·영상 원본은 루트 `Art/`에 둠 (`Assets/` 밖) | Unity의 .blend 자동 임포트 방지 | 문서 반영 완료 |
| GPU 작업 | Cycles 허브 렌더·ComfyUI 사실화·업스케일·전시 PC 테스트는 팀원 NVIDIA PC(VRAM 16GB, 상시 사용)에서. 상세 `TEAM_PC.md` | 이 PC는 내장 그래픽 | 문서 반영 완료 |
| 문서 | 예전 인수인계 문서를 `EXHIBITION_PLAN.md`로 대체하고 삭제 | 시나리오가 바뀌어 내용이 낡음 | 문서 반영 완료 |
| 위 화면 렌더링 | Unity가 위·아래를 모두 그리고 TD는 곡면 매핑만. TD 유료 라이선스 결제 완료(해상도 제한 없음). 작업 순서는 `THOUGHT_SCREEN.md` | MCP로 만들고 검증하기 쉬운 쪽이 Unity, 시선·분기·글자 떨어짐이 한 프로그램에 있어 동기화 불필요 | 문서 반영 완료 |
| 맵 구조 | 마트·캠핑장 배치를 좌표 데이터(`Art/Blender/layout/*.json`)로 확정. 허브 화면에 생각 계기가 다 들어오는지 `Tools/layout_preview.py`로 검사. 상세 `MAP_LAYOUT.md` | 그림·검사·Blender 블록아웃이 한 데이터를 씀 | 문서 반영 완료 |
| 스토리보드 | 클립별 시작·끝 프레임, 카메라, 손, Unity 오버레이를 `STORYBOARD.md`로. 엔딩은 보드 최신안 기준 | — | 구현 예정 |
| 엔딩 | 보드 '플로우 기본 틀' 안의 엔딩이 최신안 (A/B 논의 종료). E6은 접시·가방·얼룩 버전 | 11/23 보드 확인 | 문서 반영 완료 |
| 아래 화면 스타일 | 로우키 실사 → 재검토. 2D 리미티드 팔레트(+도트 그림자) 추천, P1 허브 3안 비교 후 11/26 결정. 블록아웃은 스타일 무관하게 먼저 진행 | 위 화면 시안이 도트·타이포 그래픽으로 바뀜. 상세 `STYLE_TEST.md` | 구현 예정 |
| 위 화면 도구 재확인 | Unity로 제작 확정 (11/23). 보드의 연출 명세 v0.1(TD 기준)은 팀이 Unity 기준으로 수정 예정 | 11/22 결정 유지 | 문서 반영 완료 |
| 공간 한국화 | 마트: 밝은 대형마트(마감 직전 설정 폐기), 곤돌라 2.1m, 엔드캡·매달린 간판. 캠핑: 로우 롤테이블 0.42m·릴렉스 체어, 전구 줄조명, 가까운 옆 사이트. 상세 `MAP_LAYOUT.md` 4장 | 11/23 팀 레퍼런스(한국 마트·캠핑장), 공감 | 문서 반영 완료 |
| 마트 허브 카메라 | P1·P0을 24mm, 8° 내려봄으로. 허브에서 손·폰은 화면 밖, 카트 앞부분만 보임 | 서 있는 1인칭 28mm 수평으로는 카트·손이 안 보임 | 문서 반영 완료 |
| 블록아웃 | 마트·캠핑장 v01 (`Art/Blender/*/`), 허브 렌더 `Art/Renders/` | 스타일과 무관한 배치·구도 확인용 | 구현 완료 |
| 이미지 → 모델링 순서 | 블록아웃 먼저 → 블록아웃 렌더를 구도 기준으로 ChatGPT 이미지 생성(스타일 3안) → 고른 이미지를 목표로 세부 모델링. 프롬프트는 `STYLE_TEST.md` 4장 | 이미지 우선 원칙 유지 + AI 이미지의 배치가 실제 맵과 어긋나는 문제 방지 | 문서 반영 완료 |
| 스타일 후보 | A 실사 / B 2D·시안1 색 / C 2D·시안2 색 / D 2D+도트·시안1 / E 2D+도트·시안2. FigJam '아래 화면 스타일 후보' 섹션에서 투표. 제작 의견은 D 또는 E | 시안 결정 회의와 함께 정함 | 11/23 투표로 C·E 선택 |
| 아래 화면 색 운영 | 포인트 한 색 고정 대신 역할별 색: 바탕(무채색) + 빛(호박색 하나, 광원에만) + 생각 색(위 화면과 같은 색표, 계기 물건에만, 응시하면 진해짐). 상세 `STYLE_TEST.md` 6장 | 위 화면 시안이 여러 색을 씀, 위·아래를 색으로 연결 | 시안2 선택으로 수정: 생각 신호를 색 대신 도트로 (`STYLE_TEST.md` 7장). 위 화면에 색이 추가되면 다시 |
| 스타일 결정 | 아래 화면 = 2D 리미티드 팔레트, 시안2 색(흑백 + 광원의 따뜻한 빛). 영상은 C(도트 없음)로 만들고 도트는 Unity 후처리로 0~2단계 조절(평소 1, 생각 모드 전환 2). 세부 모델링 목표 그림 = `Art/Concept/style_test/*_flat_s2_v01.png` | 11/23 팀 투표 C·E. C 이미지에 후처리 도트만 얹어도 E와 같음을 확인(`Tools/halftone_preview.py`). 도트를 영상에 구우면 세기 조절 불가·움직일 때 깜빡임 | 결정 |
| 마트 허브 세부 모델링 | `mart_layout_v02.blend`: 툰 3단 재질(`Tools/blender_toon_lib.py`), 해 빛 하나로 그림자 설계, 곤돌라 몸체 폭 2.0→1.4m(진열 깊이 확보, JSON 반영) | C 이미지를 목표로. 허브 계기 4개 화면 안 확인(`layout_preview`) | 구현 완료 (1차) |
| 사람 없는 화면 | 손님·친구·주인공 몸을 화면에 넣지 않는다. 마트 v02에서 사람 실루엣 삭제. 손은 화면 밖·도구는 화면 안, 친구는 목소리와 흔적(남색 패딩 걸린 의자 등)으로. 상세 `STORYBOARD_REVIEW.md` 4장 | 11/23 사용자 결정 + 팀 스토리보드 원칙. 손·얼굴 제작 위험 제거 | 결정 (E4 표현은 질문 중) |
| 팀 스토리보드 점검 | `Docs/스토리보드.pdf`(51컷) 점검 결과와 Blender 모델링 설계를 `STORYBOARD_REVIEW.md`에. 허브 정지 화면 규칙·카트 상태·길이·이름 충돌 수정 제안, 질문 7개 | 팀 콘티를 기준으로 삼되 인터랙션 규칙과 맞춤 | 답 대기 |
| 스토리보드 답변 반영 | 글자는 폰 메모·시계·가격표 숫자·1+1만, M5는 블록 상자, 색은 우리 값. E4는 몸 없이 1인칭 유지(화면 흔들림 + 물건 떨림) 추천. 읽기 쉬운 스토리보드 `Docs/storyboard_view.html`(`Tools/build_storyboard_view.py`). 1인칭 카메라 시험 영상 `mart_S1-1_firstperson_test_v01.mp4` | 11/23 사용자 답변 | 일부 결정, 나머지 질문 중 (`STORYBOARD_REVIEW.md` 7·8장) |
| 생각 ↔ 화면 대조 | 보드 '시나리오 수정중'(최신) 기준으로 생각마다 아래 화면에 계기가 있는지 점검. 폰 진동 → 알림음, 장작 더미 + 도끼, 캠핑 시즌 엔드캡, 고양이 인형, 소시지 시식, 시계 15시대 등 | 생각의 계기가 화면에 없으면 관객이 연결을 못 느낌 | 제안, 질문 A~E |
| 허브 원칙 | 계기는 보이되 답은 보이지 않는다. 폰은 카트 안에 뒤집어 놓고 철망에 울리는 진동 + 새는 빛만 (알림 내용은 M3에서 처음 보임) | 화면이 켜져 발신자가 보이면 '뭐지, 연락 왔나 → 팀플 단톡…' 흐름이 끊김 (11/23 사용자 지적) | 마트 v02 반영 |
| 스토리 결정 (11/23 밤) | S1-2 삭제, C0-2·C0-3 합침(+'접시 먼저 꺼내줘' 복선), 차창 한 컷 추가 제안, M2는 소시지, 장작 상태값 삭제(장작·쌈은 처음부터 카트에, 메모는 체크리스트), 엔딩 5는 '한 군데만 더'(설거지) | 사용자 답변 + 보드 최신안. 상세 `STORYBOARD_REVIEW.md` 9장 | 결정 (차창 컷·사람 방식은 확인 중) |
| 사람 (수정) | '사람 없는 화면'을 조정: 주인공·친구는 안 나옴. 마트 배경 손님만 실루엣 3~5명 + 가까운 사람은 도트 실루엣. 영상 생성 도구로 바꾸지 않음 | 생각 문구 '사람 너무 많다'와 맞추되 제작 부담을 낮춤 | 제안 (확인 중) |
| 1인칭 카메라 규칙 | 머리 움직임 리서치 반영: 최소 저크 곡선, 보정 움직임, 머리가 맡는 비율, 걸을 때 앞의 한 점 향하기, 목 축 회전, 카메라 움직임은 24fps. 도구 `Tools/blender_fp_camera.py`, 시험 영상 v02 | v01 고개 돌림이 로봇 같다는 지적 (출발 가속 없음, 0.3초에 20도, 12fps) | 시험 중 (사용자 확인 대기) |
| 차창 컷 | 한 컷: 무릎 위 장바구니 → 고개 들어 창문 → 하늘이 오후에서 밤으로. 계기판 시계는 구도에 안 들어와 뺌 | 계산대 → 캠핑장 전환이 너무 빠름 | 제안 (확인 대기) |
| 마트 손님 시험 | A 실루엣 / B 도트 실루엣 정지 화면 비교 완료. 먼 사람 A, 가까운 사람 B가 나음. C(Higgsfield)는 비용 승인 뒤 1회 | 여러 방식을 만들어 비교하기로 함 | 시험 중 |
| 영상 제작 방식 재검토 | Blender 직접 렌더를 정하기 전에 Higgsfield 시험 1회: T1 회색 구도 렌더 + 키비주얼 레퍼런스 / T2 색 입힌 렌더, 같은 컷(M1 접근)·같은 프롬프트. 팀원이 직접 생성, 명세는 `Docs/HIGGSFIELD_SPEC.md`. 입력 프레임 `Art/Renders/mart/hf_test/` | 영상 생성으로 가면 Blender 영상 렌더가 필요 없고 사람 움직임도 해결됨. 결과를 보고 결정 | 시험 대기 |
| 캠핑장 허브 세부 모델링 | `camp_layout_v02.blend`: 밤용 툰 경계, 상차림·그릴·화로대·장작 더미와 도끼·의자(친구 패딩)·랜턴·연기. 폰은 테이블 왼쪽 앞에 뒤집어 둠. JSON 반영 | Higgsfield 시험은 미루고 맵 모델링 먼저 (11/24 사용자) | 구현 완료 (1차) |
| 형태 원칙 | 무엇인지 알아볼 수 없는 단순 형태(뿔 텐트, 상자 가로등, 원뿔 나무 등)는 두지 않고 구체적으로 만든다 | 영상 생성 도구가 인식하지 못하면 엉뚱하게 그림 (11/24 사용자) | 캠핑장 반영, 마트 작업에도 적용 |
| 구도 먼저 | Higgsfield 시험은 생략. 모든 컷의 1인칭 구도를 Blender에 먼저 구현해 팀에 전달하고 고쳐 나간다. 제작 방식은 A(모델링 → 이미지에 비주얼 → 영상) 또는 B(단색 텍스처 → 렌더 → 영상) 중 나중에 결정 | 어느 방식이든 구도가 바탕 (11/24 사용자) | 마트 21컷 1차 완료, 캠핑 진행 예정 |
| 구도 데이터 | 컷별 시작·끝 카메라를 `Art/Blender/layout/{장면}_cuts.json`에 적고 `Tools/blender_cut_frames.py`로 렌더(`Art/Renders/conti/`), `storyboard_view.html` 카드에 붙임. 카트 위치는 프레임마다 자동 또는 지정 | 팀 의견을 숫자 수정 → 다시 렌더로 바로 반영 | 구현 완료 |
| 마트 세트 보강 | 통로 전체 선반 채움, 주류 냉장고(문 5짝·캔·콜라보 캔·사은품 보냉백), 계산대 4줄(컨베이어·스캐너·번호등)과 화살표 표지, 장난감 상자 앞면 그림 | 구도 화면에서 상자로 보여 판단이 안 되던 곳 | 구현 완료 (2단계 수준) |
| 프레임 연결 | 이어지는 컷은 앞 컷의 끝 화면 = 다음 컷의 시작 화면(위치·방향·렌즈 동일). 같은 자리에서 조금만 다른 화면은 금지: 맞추거나 확실히 다른 컷으로. `Tools/check_frame_chain.py`로 검사 (이어짐 15 / 컷 34 / 어긋남 0). T-2 뒤는 암전으로 시간 건너뜀 | 영상을 이어 붙일 때 화면이 튀지 않게 (11/24 사용자). 처음 검사에서 12곳이 어긋나 렌즈·시작 화면을 고침 | 구현 완료 |
| 캠핑장 구도 | 23컷 1차 (`camp_cuts.json`). 팀 전달용 페이지는 `Tools/build_storyboard_team.py`로 다시 만듦 (~임 어체, 바뀐 점·진행 상태·컷별 구도·연결 표시) | 팀원에게 전달하고 고쳐 나감 | 구도 44/47컷 |
| 손에 든 소품 | 손은 만들지 않고 소품만 든 위치에 떠 있게 배치 (폰 4종 화면, 고기 팩 2종, 집게). 손은 이미지 생성 때 프롬프트로 추가. `Tools/blender_held_props.py`, 컷 좌표의 `held`·`hide` | '손은 화면 밖·도구는 화면 안' 규칙을 조정: 소품이 시야에 있어야 구도가 정해짐 (11/24 사용자) | 구현 (일부 소품은 다음) |
| 식사 후 배치·새 세트 | 캠핑장에 식사 전·후 묶음(STATE_pre / STATE_post: 그릴을 옆으로, 먹고 난 접시, 쓰레기봉투, 바닥 기름 자국), 입구 팻말, 개수대(엔딩 5: 탄 프라이팬·자루 솔), 차창 세트(K3-2). 컷 좌표의 `state`·`show`로 전환 | 남은 컷의 구도를 잡기 위해 | 구현 완료. 구도 48/51컷 (남은 K2b~d는 K2a와 같은 구도) |
| 자리 표시용 사람 | 자리가 정해진 사람(정육 직원, 시식 직원, 계산원, 서 있는 손님 4명)은 사람 비율의 회색 마네킹으로 배치. 이미지 생성 때 역할별 캐릭터 레퍼런스로 바꿈. 지나가는 손님은 시작·끝 프레임에 넣지 않고 영상 프롬프트로. 주인공·친구는 계속 안 나옴. `Tools/blender_mannequin.py` | 위치·크기를 고정해야 이미지 변환 때 컷마다 달라지지 않음. 상자 사람은 로봇처럼 그려질 위험 (11/24 사용자 합의) | 마트 7명 배치, 21컷 다시 렌더 |
| 남은 소품 | 손에 드는 소시지·마시멜로·블록 상자·캔, 분기별 카트 물건(고기 / +소시지 / +마시멜로 / +맥주, `PROP_cartvar_*`)과 K2b~d 컷, 탄 고기(`PROP_burntpork_*`, T-1·T-2). 컷 좌표의 `show`·`hide`는 이름 앞부분으로 맞춤 | 구도 51/51컷 완료 | 구현 완료 |
| 팀 의견 수렴 | `storyboard_view.html`의 '의견 주는 법' 형식(컷 ID / 시작·끝 / 문제 / 원하는 방향)으로 받아 한 번에 반영: 좌표 수정 → 렌더 → 연결 검사 → 페이지 갱신 | 구도 단계에서만 수정하고 그 뒤 세부 작업으로 | 의견 대기 |
| 최종 시나리오 대조 | FigJam '시나리오 최종'(v3)과 구현을 비교. 큰 차이: 장작 → 음료, 소시지 → 라면, M4는 아무것도 안 담음, C6 변경(친구들 테이블로 감), 탄 고기 뒤 친구 반응 장면, 엔딩이 C × M 조합(첫 경로 M3 → C4는 E4), E3 · E5 내용 변경(개수대 안 씀). 상세 `SCENARIO_FINAL_REVIEW.md` | 시나리오 확정 (11/25 사용자) | 질문 8개 답 대기. 모델링 변경 전 |
| 최종 시나리오 반영 (마트) | 연결 표는 보드 캡처로 확인·사용자 확정. 마트: 라면 시식대, 카트 기본은 쌈(장작 삭제)·폰은 쌈 위에 뒤집어 둠, 메모 쌈 ✓ · 고기 ☐ · 음료 ☐, 라면 묶음·음료 추가(소시지·마시멜로 삭제), M4-2는 사진만 넘김, K2c 삭제. 결정: 결과·꼬리 생각별로 최대한 나눠 렌더, 친구는 마네킹(얼굴 없음), 첫 경로 M3 → C4 → E4, 설문은 서술형·이름은 위 화면 생각으로만, 민수가 찾는 것 = 장 본 봉지(쌈) | 시나리오 최종(11/25) | 마트 반영 완료. 캠핑장·결과별 변형은 다음 |
| 최종 시나리오 반영 (캠핑장) | 연결선 데이터로 초기 → 꼬리 → 결과 표 확정(`SCENARIO_FINAL_REVIEW.md` 5·7장). 조리대(두 번째 테이블)와 친구 마네킹 3명(뒷모습·옆모습), 스피커·키친타월을 조리대로, C1을 불 / 장작 / 옆 사이트로, C6을 눈치 / 봉지 / 스피커로 나눔, 친구 반응 컷 T-3, E3·E5 새 안(라면 묶음·코펠), 개수대 세트 삭제 | 시나리오 최종 + 사용자 답변(11/25). [설문S4]는 적절한 때 생각에 섞음 | 캠핑장 1차 반영. 남은 것은 아래 |
| 꼬리 생각별 설계 점검 | 꼬리 생각 41개마다 아래 화면이 어떻게 달라지는지 표로 확정 (A 다른 컷 9 / B 화면 일부 13 / C 위 화면만 19). 지금 구현은 A 7개, B 1개. 없는 것: M5 고양이 인형, C2 웃음소리, 폰 화면·사진 변형, M1 메모·고기 두 팩, M6 보냉백, 결과별 카트 3가지, 맥주 버전. 보드 연결 재확인: '인생 힘들다' 줄만 바뀜 | 생각 선택에 따라 행동이 달라지는 것을 명확히 (11/25 사용자) | 표 확정, 구현은 진행 중 |
| 꼬리 생각 설계 원칙 | 고른 생각이 성립하는 순간(보는 것, 하는 것, 폰 화면)이 결과 영상 안에 반드시 있어야 한다. 냄새·소리·기억·걱정은 위 화면만으로 충분. 41개 전부 표로 확정(`SCENARIO_FINAL_REVIEW.md` 8장). 새 컷: M2-1b(라면을 먹어 봄), M5-3(고양이 인형), C2b-1(웃음소리 쪽). 리액션 차이는 영상 프롬프트에 반영 | '맛있네'처럼 먹어 봐야 하는 생각은 아래 화면도 달라야 함 (11/25 사용자) | 원칙 확정. 남은 변형은 문서의 순서대로 |
| 꼬리 생각별 변형 구현 | 표의 '없음'을 모두 채움: M1 메모·고기 두 팩, M3·M4·C5 폰 화면 9종, M5 가격표, M6 보냉백, 결과별 카트, 맥주 버전, 음료 캔 버전, 옆 사이트 보강. 변형 컷은 좌표 파일의 `after`로 관리하고 팀 페이지에 자동 삽입 | 모든 상황을 설계에 맞춰 채움 (11/25 사용자) | 구현 완료 (그림은 임시) |
| 전달 전 전체 점검 | 74컷을 한 장씩 모아 훑어봄. 고친 것: M4-2 폰 크기, 계산대 뒤 큰 창과 조명(뒤가 검게 나오던 문제), 차 안 조명과 장바구니 속 장작 삭제. 팀 전달용 페이지 `storyboard_view.html` 갱신 | 팀원에게 전달하기 전에 확인 못 한 컷을 점검 (11/25 사용자) | 전달 가능 |
| 전시 시작 장면 | O-1 타이틀 → O-2 연습 생각('드디어 캠핑 가는 날이네' → '약을 못 먹었네') → O-3 차 안(폰의 아침 약 알림 → 메모, 친구 목소리로 분담) → O-4 주차장 고양이 → S0-1(짧게). 차 안은 K3-2 세트의 낮 버전 | 마트에서 갑자기 시작함. 상황·조작법·전제(약)·고양이 복선이 필요 (11/25 사용자) | O-3·O-4 구도 완료, O-1·O-2는 Unity |
| 약 생각의 위치 | 시작 장면의 연습 생각으로만 쓰고 마트 생각 모드에서는 뺀다. 연습 생각의 위 화면 연출은 `THOUGHT_SCREEN.md`에 정리 (본편과 같은 규칙, 선택지 하나, 20초 뒤 자동 진행) | 같은 생각이 두 번 나오면 중복. 시작에서 관객이 직접 고르므로 전제로 충분히 남음 (11/25 사용자) | 결정. 위 화면 팀 전달 필요 |
| 분기 데이터와 클릭 콘티 | `Assets/_Project/Data/flow.json`을 분기의 기준 파일로 (`Tools/build_flow.py`가 만들고 검사). 클릭 콘티 `Docs/conti_play.html`이 같은 파일을 읽음. 검사: 꼬리 생각 41개 모두 결과·컷 있음, 클릭 경로 1,512가지 모두 엔딩 도달, 엔딩 6개 모두 도달 가능. 낡은 문서에 '지난 버전' 표시, `Docs/README.md` 문서 지도 | Unity·콘티·문서가 한 데이터를 보게 함 | 구현 완료 |
| 제작 방식 시험 순서 | B(색 입힌 렌더 → 영상)를 한 컷만 먼저 뽑아 보고, 별로면 바로 A(렌더 → 이미지에 비주얼 → 영상)로 | 11/25 사용자 | 시험 준비 예정 |
| B 방식 시험 준비 | 컷 S1-1, 담당 성민수(유료 계정). 시작·끝 프레임 `Art/Renders/mart/hf_test/S1-1_*_toon.png`, 명세 `HIGGSFIELD_SPEC.md` 시험 2회차. 구도가 깨지거나 평면 색이 무너지면 바로 A로 | 11/25 사용자 | 프레임·명세 준비 완료 |
| 두 단계 구조 (제안) | 초기 생각 → 다가가는 영상 → 그 자리에서 꼬리 생각 → 결과 영상. 결과 영상은 그대로, 다가가는 구도 약 12컷 추가 예상. 상세 `SCENARIO_FINAL_REVIEW.md` 10장 | 꼬리 생각은 초기 생각대로 움직인 뒤에 드는 생각 (11/25 사용자 지적) | 확인 대기 |
| 두 단계 구조 (확정) | 허브에서 초기 생각 → 다가가는 컷 → 그 자리에서 꼬리 생각 → 결과 컷. `flow.json`에 `approach` 추가, 새 컷 12개, 전체 87컷(다가감 16 / 결과 30 / 공통 17 / 카트 5 / 엔딩 19). 클릭 콘티도 두 단계로 | 꼬리 생각은 초기 생각대로 움직인 뒤에 드는 생각 (11/25 사용자) | 구현 완료. Unity·위 화면 팀 반영 필요 |
| 제작 방식 구분 | 컷마다 영상 / 근접 이미지(가까운 정지 + Unity 흔들림) / 폰 화면(드는 영상 공용 + 근접 이미지 + Unity가 화면을 그림)과 난이도를 붙임. 영상 생성 약 64개(어려움 9). 손 동작은 동작 도중에 컷. 폰 누르기는 같은 이미지에서 오린 엄지 조각만 움직임. 추가 물건은 테이블에서 마트 봉지로 통일. 꼬리 생각 단계는 약하게 어두워진 살아 있는 화면, 10~15초 뒤 자동 진행 | 넓은 정지 화면은 1인칭에서 어색, 생성 영상 위 화면 트래킹은 불안정, 동작을 빼면 끊김 (11/26 사용자) | 데이터·페이지·명세 반영 |
| 폰 화면 겹 순서 | 손과 폰 근접 이미지 → Unity 화면 내용(화면 영역으로 잘라 냄) → 같은 이미지에서 오린 엄지 조각. 화면이 손을 덮지 않음 | 덧씌우면 화면이 엄지를 덮는 문제 (11/26 사용자) | 명세 반영 |
| 클릭 콘티 개선 | 직접 넘기기(← → 키, 이전/다음), 화면 아래 한 줄 자막, '추천 경로 바로 보기'(M3 → C4 → E4). 자동·직접 두 모드 모두 경로 1,512가지 엔딩 도달 확인 | 팀원이 문서를 꼼꼼히 읽기 어려움. 빠르게 흐름 파악 (11/26 사용자) | 구현 완료 |
| 자세 규칙과 형태 다듬기 | 폰과 손에 든 물건은 가슴 높이, 고개를 숙여 봄 (렌더 도구 `chest`, 규칙은 `STORYBOARD_REVIEW.md` 10장). 차 안 고양이는 주차장 바닥에 두고 창 쪽으로 몸을 기울여 내려다봄(창턱 높이 수정). 작은 물건 약 2,600개의 모서리를 둥글림(`Tools/blender_refine.py`), 고양이·고양이 인형·캔·배낭·비닐봉지·바닥 얼룩·행주를 둥근 형태로 다시 만듦, 밤하늘 별 보강. 전체 90컷 다시 렌더 | 너무 로우 폴리라 형태가 안 읽힘, 차 안 눈높이, 폰 드는 자세 (11/26 사용자) | 구현 완료 |
| 연결 검사 보강 | 검사 도구가 가슴 높이 자세의 실제 시선과 두 단계 재생 순서(`flow.json`)를 계산하도록 고침 → 새로 드러난 어긋남 12곳 수정: 흘끗 보는 컷 뒤에 정면으로 돌아오는 컷(CA-5r · 6r · 7r) 추가, 폰 결과는 허브 화면에서 시작, T-1 렌즈 50mm. 결과: 이어짐 60 / 컷 72 / 어긋남 0 | 영상을 이어 붙일 때 화면이 튀지 않게 | 구현 완료 |
| 폰 높이 수정 | 폰이 배 앞에 있고 고개를 너무 숙임 → 가슴 위쪽(눈에서 27cm 아래, 34cm 앞), 고개는 덜 숙이고 눈이 내려봄(보는 점을 물건보다 11cm 위로). 폰이 화면 아래쪽 절반에 옴 | 11/26 사용자 지적 | 반영 |
| 실제 형태 방향 | 상자로 깎은 형태를 평면 색으로 칠하면 더 어색함 → 실제 형태 모델 + 평면 3단 색. 에셋 라이브러리(Poly Haven, Sketchfab)를 켜고 화면에 크게 나오는 것부터 교체 예정. 고양이는 우선 둥근 덩어리로 다시 만듦 | 11/26 사용자 | 라이브러리 켜기 대기 |
| 허브로 돌아오는 컷 | 폰을 든 자세로 끝나는 다가가는 컷(MA-2 · 5 · 6, CA-4) 뒤에 결과가 허브 화면에서 시작하면 '폰을 내리고 고개를 듦' 컷을 먼저 재생 (`flow.json`의 return, hub_start). M3-2는 폰을 보다 고개를 들면 시간이 지나 있음, K0-1은 허브에서 폰으로 시선이 내려감, M1-1m 뒤에 메모를 내리는 컷(M1-1mr). 결과: 이어짐 77 / 컷 58 / 어긋남 0, 클릭 경로 3,024회 모두 엔딩 | 폰 높이를 올리면서 생긴 어긋남 13곳 수정 | 구현 완료 |
| 실제 시야 거리 | 폰을 읽을 때 눈에서 약 26cm(화면 세로의 약 70%), 물건을 살펴볼 때 약 33cm, 큰 물건(장난감 상자, 라면 봉지)은 컷마다 더 멀리(`chest`의 fwd · drop). 렌더 도구와 연결 검사 같은 값 | 폰이 너무 멀다는 지적 (11/26 사용자) | 반영 |
| 실제 형태 모델 | 에셋 라이브러리 사용: 고양이는 Sketchfab 모델(CC BY, 출처 `CREDITS.md`)을 평면 3단 색으로 바꿔 주차장 고양이와 고양이 인형에 같이 씀 (같은 고양이라는 연결도 생김). 차 실내는 받을 수 있는 모델이 100만 면 이상이라 노트북 메모리로 무리 → 곡면으로 직접 다시 만듦(`Tools/blender_car_interior.py`: 문 안쪽 판, 팔걸이, 창틀, 대시보드, 볼스터 좌석, 안전벨트). 가져오기·색 변환 도구 `Tools/blender_toonify.py` | 상자 형태를 평면 색으로 칠하면 더 어색함 (11/26 사용자) | 고양이 · 차 완료, 나머지 진행 중 |
| 포장 실제 형태 | 가까이 보이는 포장을 직접 모델링(`Tools/blender_packaging.py`, LIB의 PKG_* 메쉬를 손에 든 소품 · 카트 · 테이블이 같이 씀): 고기 팩 2종(스티로폼 트레이, 삼겹살 줄무늬 슬라이스 / 목살 덩어리와 지방, 랩 반짝임, 바코드 라벨과 가격), 라면 5개 묶음(볼록한 비닐, 그릇 · 국물 · 면 · 계란 그림, 로고, 손잡이), 블록 장난감 상자(앞 창 속 텐트와 나무, 로고, 블록 돌기, 걸이), 시식 종이컵(국물, 면, 이쑤시개), 콜라보 캔(뚜껑, 따개, 띠, 캐릭터 실루엣). 글자는 넣지 않고 도형만 | 포장부터 실제 형태로 (11/26 사용자) | 구현 완료 |
| 카트 컷 · 캠핑 물건 · 진열 상품 | 카트에 담는 컷(M2-2, M1-3) 위치 수정. 캠핑 의자를 릴렉스 체어(둥근 파이프 프레임, 처진 천, 나무 팔걸이)로, 랜턴을 실제 형태(유리 · 갓 · 손잡이 고리)로 (`Tools/blender_camp_props.py`). 선반 상품 600개가 공유하는 메쉬를 실제 형태로 바꿈: 간장병 · 페트병 · 병조림 · 과자 봉지 · 상자 (`Tools/blender_shelf_goods.py`). 쇼케이스 고기도 포장 모델로 | 순서대로 모두 진행 (11/26 사용자) | 구현 완료 |
| 사람을 실제 모델로 | 자리 표시용 마네킹을 MPFB 사람 모델(MakeHuman CC0 몸 · 옷 · 머리)로 교체 → 메쉬로 굳히고 평면 3단 색 (`Tools/blender_people.py`). 마트 7명(정육 직원, 시식 직원, 계산원, 손님 4), 캠핑 친구 3명. 얼굴이 안 보이게 뒷모습 · 옆모습으로 배치하는 규칙은 그대로 | 사람도 에셋으로 (11/26 사용자) | 구현 완료 |
| 마트에서 폰은 주머니 속 | 카트 위 뒤집힌 폰(과 새는 빛)을 지움. 폰 컷은 주머니에서 꺼내 드는 동작으로 시작하고, 끝나면 주머니에 넣음. '(진동) 뭐지 연락왔나'의 계기는 주머니 속 진동음(드르륵)과 알림음 소리로 (허브 원칙 '계기는 보이되 답은 안 보임' 중 폰만 소리로 바꿈). 캠핑은 그대로 테이블 위 | 카트에 폰을 올리지 말자, 진동은 소리로 (11/26 사용자) | 반영 |
| 오프닝 약 알림 문구 | O-3 폰의 지나간 알림 "ADHD 약 먹기 · 오전 8:00" (관객이 무슨 약인지 알도록) | 11/26 사용자 확정 | 확정 |
| 장난감 섬 실제 형태 | 선반 상자 21개를 4종으로(블록 집 · 토끼 인형 · 장난감 차 · 로봇, 창 안에 장난감이 보임, 글자 없는 로고). 고양이 인형은 같은 고양이 형태를 통통하게, 주차장 고양이와 같은 짙은 회색, 큰 인형 눈 · 코 · 빨간 리본 · 흰 택을 붙여 앞뒤가 읽히게. 섬 위에 인형 받침, 인형 바구니(토끼 · 곰), 발바닥 그림 안내판 (`Tools/blender_toy_goods.py`) | 장난감 상자와 고양이 인형도 (11/26 사용자) | 구현 완료 |
| 고양이 모델 교체 | Sketchfab 고양이는 몸이 얇고 꼬리가 바닥에 길게 뻗어 형태가 어색함 → Poly Haven "Concrete Cat Statue"(CC0, 꼬리를 앞발에 감고 앉은 자세)로 주차장 고양이와 고양이 인형을 같이 교체. 인형은 같은 형태를 옆으로 1.12배 통통하게 + 눈 · 코 · 리본 · 택 (`Tools/blender_toy_goods.py`의 make_cat_base, catdoll) | 몸 형태가 기이함 (11/26 사용자) | 반영 |
| Unity 조작 방식 | unityMCP 대신 Unity CLI + Pipeline 패키지(`com.unity.pipeline` 1.0.1). 콘솔 확인 훅도 `unity command console status|get`을 인정하도록 바꿈. 같은 날 Pixelfx 임포터의 컴파일 에러(2D Sprite 패키지 없음)를 고치려고 `com.unity.2d.sprite` 추가 | 11/26 사용자 지시 | 반영 |
| 영상 제작 방식 확정 | **A 방식**: Blender 회색 렌더 → 이미지 모델(GPT Image 2.6)로 시안2 평면 비주얼 입히기 → 시작 · 끝 프레임 영상(MAGI-2 우선). B(색 입힌 렌더 바로 영상) 비교는 하지 않음. 여러 컷이 공유하는 프레임(허브)은 이미지를 한 번 만들어 고정. S1-1 묶음 `Art/Video/test/S1-1_package/` | 11/26 사용자 ("바로 A방식으로 가자") | 확정 |
| 흐름 프로토타입 (Unity) | `Assets/_Project/Scenes/FlowPrototype.unity`: 위 = 생각(좌 · 중 · 우 3구역, 생각이 3개보다 많으면 구역마다 차례로 바뀌어 뜸, 나머지는 흐린 배경), 아래 = 콘티 프레임 교차 페이드(영상 자리). `flow.json` 규칙 그대로(클릭 콘티와 같음). 시선은 마우스로 대신(`MouseGazeSource`), 자동 진행(A 키, 추천 경로) | 영상 전에 전체 흐름 · 타이밍을 Unity에서 확인 (11/26 사용자 "2번") | 구현 완료 (3구역 순환 방식은 확인 필요) |
| 위 화면 설계 v1 | 멘토링 정리본(노이즈 타이포 + 먹물 번짐 → 3D 포인트 클라우드 → 그림) 위에 원칙 3개: 굳지 않음(입자 사이 빈틈, 계속 떠다님) · 동시에 하지 않음(시간차, 시선 자리에서 번짐) · 끊기지 않음(그림은 움직이며 생기고 동시에 풀림). 흰 화면은 챕터 처음에만(종이색), 응시는 읽기 4초 잠금 + 누적 3초, 선택한 꼬리 생각은 폭포처럼 떨어져 경계에서 꺾여 아래 화면에 내려앉음. 그림은 초기 생각마다 하나(17개) `THOUGHT_IMAGES.md` | 팀 피드백 · 사용자 의견 (11/26) | 제안 (팀 확인 필요) |
| 생각 문구 검토 | 꼬리 생각은 다가가는 컷 끝 화면에서 이미 알 수 있는 것만. 먹어 봐야 · 비교해 봐야 드는 생각("맛있네", "코팡이 더 싸네", "똑같이 생겼네")은 결과 컷의 흐르는 생각으로 이동 제안. 화면용 문구 10자 안팎 × 2줄, 괄호 지문은 화면에 안 씀. 상세 `THOUGHT_TEXT_REVIEW.md` | 사용자 지적 ("맛있네는 먹어봐야 드는 생각") | 제안 (생각 담당 팀원 확인) |
| 이미지 생성 전 단계 완료 | 전체 97컷 회색 렌더(1920×1080) → 같은 화면 묶기(좌표 파일 기준) → 만들 이미지 101장의 작업표(`Art/Renders/keyframes/manifest.html`: 첨부 순서 · 프롬프트 · 저장 이름 · 만드는 순서). 허브를 먼저 만들어 고정하고 모든 이미지에 레퍼런스로. 색으로만 있는 정보는 색 콘티를 3번 첨부로. 손은 프롬프트로(폰 · 물건 · 카트 손잡이). 회색 렌더 도구에 out · grey 옵션 추가, 회색 덮개가 파일에 저장되던 문제 수정 | 11/26 사용자 ("이미지 생성 전까지 모두") | 완료 |
| 위 화면 v2: 연상의 파편 | 선택한 생각이 완성된 그림이 되던 v1 대신, 파편 A가 형태의 60~70%까지만 맺히다 다음 연상 B로 번져 넘어가고 B가 꼬리 생각으로 갈라짐. 파편은 시선 근처 · 가장자리에 작게(아래 화면 행동 영상과 시선 다툼 방지), 한 번에 또렷한 파편은 하나. 소스는 생각마다 이미지 A · B + A→B 영상(17쌍) `THOUGHT_IMAGES.md` | ADHD의 생각은 뚜렷한 그림보다 붙잡기 전에 흘러가는 것에 가까움 (11/26 사용자 질문, 지우 메모 "생각의 파편") | 반영 (팀 공유 필요) |
| 위 화면 Unity 1차 구현 | `ThoughtField`(컴퓨트 셰이더 입자 12만 개): 먹물 번짐 → 노이즈 타이포 3구역(떠다님, 흩어졌다 돌아옴) → 연상의 파편 → 꼬리 생각 → 폭포처럼 떨어짐. 읽기 잠금 4초 + 누적 응시 3초. 파편 소스는 `Art/ThoughtFragments/`에 넣으면 자동으로 씀(영상 → 이미지 A·B → 없으면 글자). 화면용 짧은 문구는 `screen_text.json`(제안값, 끌 수 있음) | PPT보다 Unity로 먼저 (11/26 사용자) | 1차 구현 (값 조정 · 소리 · 엔딩 남음) |
| 키프레임 스타일 다시 시험 | 1차 이미지 4장이 외곽선 있는 벡터 만화풍으로 나와 보드의 방향(분위기 있는, 채도 낮은, 귀엽지 않은)과 어긋남. 원인은 스타일 이미지(`*_flat_s2_v01.png`). 게임 Virginia 방향(저폴리 3D, 물건마다 몇 개의 색 면, 외곽선 · 질감 없음, 어두운 화면에 광원 주변만 따뜻한 빛)으로 허브 두 장을 먼저 다시 뽑음. 프롬프트 `Art/Renders/keyframes/style_test_v2.md` | 11/26 사용자 ("Virginia 느낌으로 뽑아보고 싶어") | 시험 중 (결과 보고 작업표 일괄 변경) |
| 작품 설명의 대상 표현 | "성인 ADHD 당사자" 대신 "성인 ADHD 진단을 받았거나 ADHD가 아닐까 의심해 본 적이 있는 성인"(설문 2번 질문의 앞 세 보기), 작품 종류는 "1인 체험형 미디어아트"로 통일. 인원수는 그 세 보기를 고른 사람만 셈. `STATEMENT.md`, `SPACE_REQUEST.md` 첫 문단 반영 | 설문이 누구나 참여하는 형태이고 진단받지 않은 응답자가 많아 "당사자"라는 말이 사실과 다름 (11/27 사용자 지적, 설문 화면 전체 확인) | 문서 반영 완료 |
| 키프레임 스타일 고정 | A(저폴리 3D, 물건마다 몇 개의 색 면, 외곽선 · 질감 없음)로 확정. 기준 이미지: 마트 `M01_S1-1_end.png`(시험 v8), 캠핑 `C01_C0-2_end.png`(시험 v2). 조명은 장면별: 마트 = 불이 다 켜진 낮의 매장(바닥 밝은 회색, 천장만 남색, 정육 코너 주황빛), 캠핑 = 밤(불빛 주변만). 카트는 먼 테두리가 손잡이가 아니고 빨간 손잡이가 몸 쪽에 따로 있다는 설명을 프롬프트에 넣음. 작업표 101장의 프롬프트 · 첨부(회색 렌더, 색 콘티, 허브, 시작 이미지)를 일괄 변경, 1차 20장 먼저. 시험 기록 `Art/Renders/keyframes/style_test_v4.md` | 네 방향(A 저폴리 · B 그레인 누아르 · C 색판 인쇄 · D 평면 도형) 비교 후 사용자 선택. 마트는 어두우면 마트로 안 읽혀 조명 문장을 장면별로 분리 (11/27) | 반영 대기 |
| 생각 문구 수정 (피그마 "건 형 여기보세요") | 초기 생각 2개: "와 라면 시식코너다 하나만 먹고 갈까" → "저기는 라면 시식행사 중인가?", "인생 힘들다" → "후... 하루하루 쉽지 않네". 꼬리 생각 6개: 어릴 때도 비쌌지만 여전히 비싸네 / 마시멜로 구워먹었던 게 좋았지 / 맥주 사면 ○○ 보냉백 주는 거야? / 요즘은 무슨 캐릭터가 제일 인기있나? / 저 불에 고기 구우면 바로 익겠는데 / 시험기간에 모닥불 asmr 듣던 거 생각나네. 같은 꼬리 생각을 초기 생각에 따라 다른 문구로 보여 주는 기능 추가(`screen_text.json`의 `by_initial`): 레고 → "전에 사고 싶던 거 캡처해 뒀는데 갤러리에 있나?", 지난번 캠핑 → "찍었던 사진 중에 웃긴 거 진짜 많았는데 뭐였지?", 연기 · 하루하루 → "졸업도 이제 얼마 안 남았네". 연결과 결과는 그대로 | 시나리오 담당의 검토 의견(11/27). "원문은 두고 보여질 때만 바꿀 수 있나"라는 질문에 맞춰 연결을 지우고 새로 만드는 대신 문구만 묶음별로 바꿈 | 반영 대기 (Unity 컴파일 확인 전) |
| M5-1: 고개 돌림 → 장난감 섬 앞까지 걸어감 | 허브에서 고개만 돌리던 컷을, 카트를 밀고 장난감 섬 앞(3.4, 9.9)까지 걸어가는 6초 컷으로 변경. 끝 화면에 장난감 상자 · 성 · 고양이 인형이 보임. 콘티와 회색 렌더(`M5-1_end`) 다시 렌더, 작업표 반영 | 11m 떨어진 허브에서는 "비싸네", "이 인형 고양이랑 똑같네" 같은 꼬리 생각이 성립하지 않음. 피그마 의견: 무의식적으로 끌려가듯 움직이면 생각이 자연스러움 | 반영 대기 |
| 키프레임 프롬프트에 장면 설명 추가 | 회색 렌더만으로 알아보기 어려운 50장(차 안, 무릎 위 장바구니, 주차장, 냉장고, 카트 내려다보기, 밤하늘, 탄 고기, 바닥 얼룩 등)에 "What the scene shows" 문장을 붙임. 폰 화면은 콘티에 그려진 내용을 무시하고 비워 두라는 문장 추가 | 이미지 생성 전 전체 점검(11/27). 모델이 모양을 잘못 읽는 것을 줄이려는 것 (카트 손잡이 오독 사례) | 반영 대기 |

## 2026-11-27: Media art integration
Created FlowPrototype_MediaArt as an isolated integration scene. Imported Media art/Assets/UpperProjection with original GUIDs; FlowRunner and flow.json remain the source of exact choices and scene progression. A ThoughtView adapter controls original particle/ink/sculpture rendering and confines camp GUI to the upper camera viewport. Original scenes and source artwork remain unchanged. Branch: integration/media-art-upper.


## 2026-11-27: Corrected original artwork integration
The Media art project is authoritative for all upper-screen design, text, survey, associations, particle motion, sculptures and return animations. Removed v1 host-text substitution. Original artwork now emits semantic signals; only the host LowerScreen/flow.json clip, cart and ending rules respond to those signals. Restored original FlowRunner source and left it disabled only in the separate integration scene. Shader, material, image, typography and thought-data assets are byte-identical to the source. The only adapted boundaries are semantic signals, top-half UI viewport and waiting for the lower film before camp begins.


## 2026-11-27: Single FlowPrototype scene
At user request, saved the integrated original-artwork scene into the original FlowPrototype.unity, preserving its existing GUID. Removed FlowPrototype_MediaArt.unity and the unused MediaArtSource.unity via Unity AssetDatabase. Updated the editor menu and build scene list to FlowPrototype; runtime art and lower-screen interaction logic are unchanged.


## 2026-11-27: Upper projection workspace
Created UpperProjection.unity for full-screen upper-art authoring without LowerScreen or OriginalMediaArtFlow. Converted the integrated scene artwork into a linked instance of the same OriginalMediaArtRig.prefab, preserving existing bindings and confirming no artwork property overrides. UpperProjectionViewport selects full-screen standalone or upper-half integrated output; the original survey adapts to that viewport. Editor preview resolution follows the scene. Original artwork content, shader design and particle motion are unchanged. The build scene remains FlowPrototype only.


## Upper projection particle motion
Moved the opening drain to the lower edge and sampled grains beyond the viewport with a feathered radial boundary. Replaced the galaxy with a local gather and burst. Market glyphs continue drifting into formation, with the chosen mesh prepared during dwell. Market and camp formations now carry a cursor-reactive ambient dot layer.

## Upper projection depth and particle continuity
Retain source glyph positions and particle seeds at the market formation handoff. Add a short pointer wake and use perspective on the opening drain and reconstructed image-dot depth. The shared rig applies these effects in the upper workspace and the integrated scene.
The brick and tent use their existing procedural 3D surfaces. The cat and other image-dot subjects retain their silhouettes with reconstructed depth.

## Opening particle return
Removed the opening white iris. Grains converge into the lower edge, rise at staggered speeds and assemble in white against black. The market paper appears gradually after the opening.

## Cursor gesture and transition response
Opening and market grains follow directional cursor trails. Word dispersal follows folded lanes before recombination. The brick stack lifts under attention and cursor motion travels through tent fabric.
