# 1인칭(POV) 영상 규칙 조사 (2026-12-09)

근거 표시: **[논문]** 1차 논문 원문을 직접 확인 · **[공식]** 제조사 공식 문서나 Higgsfield MCP 모델 스펙 · **[2차]** 논문 원문을 못 보고 초록이나 인용으로만 확인 · **[업체/포럼]** 마케팅 글이나 개인 경험담 · **[추론]** 위 자료로 제가 계산하거나 추정한 값

---

## 1. 규칙표

### A. 사람의 머리 · 눈 · 몸 움직임

| 규칙 | 수치 | 이유 | 출처 |
|---|---|---|---|
| 작은 시선 이동은 눈이 맡아요 | 25° 이하에서는 눈이 90% 넘게 움직이고, 머리 기여는 10% 아래예요 | 25° 이하 회전은 화면(머리)이 거의 안 움직여야 자연스러워요 | [논문] Sidenmark & Gellersen 2019, TOCHI §4.2 https://eprints.lancs.ac.uk/id/eprint/136779 |
| 큰 시선 이동에서 머리가 맡는 몫 | 100°에서 머리 약 60%, 눈 30~35%, 몸통 최대 20%예요. 머리는 목표의 80~90%까지만 따라가요 | 머리는 목표 정면까지 다 돌지 않아요. 덜 돈 만큼은 눈이 메워요 | [논문] 같은 논문 §4.2, §6 |
| 눈이 먼저, 머리가 나중 | 반응형 시선 이동: 눈이 움직이고 약 150 ms 뒤 머리가 출발해요. 목표를 알고 돌 때는 그 차이가 약 30 ms예요 | 목표를 알고 있으면 머리가 거의 같이 출발해요 | [논문] 같은 논문 §4.1.2. 아는 목표 쪽으로는 머리가 먼저 움직이는 경우도 많아요: Kothari 2020 https://arxiv.org/abs/1905.13146 |
| 몸통이 끼는 경우 | 45° 미만에서는 몸통이 거의 안 써요. 서서 45° 이상 돌 때는 85%에서 몸통이 움직이고, 머리보다 약 300 ms 늦게 출발해요 | 45° 이상 회전은 눈·머리·몸통으로 나눠야 해요 | [논문] Sidenmark §4.1.3 |
| 일상 작업에서는 몸통이 먼저 | 몸통이 움직이고 0.61 s 뒤 시선이 가고, 그 0.56 s 뒤 손이 움직여요 | 차 끓이기 연구에서 큰 방향 전환은 몸통이 시작했어요 | [논문] Land, Mennie & Rusted 1999 https://robots-that-learn.github.io/resources/teamaking-land-mennie-rusted-1999.pdf |
| 머리 회전 속도 | 걷는 동안 머리 회전은 중앙값 최대가 90°/s 이하예요(Grossman 1988). 걷기 과제의 최대는 140°/s 미만이에요(Pozzo 1990). 일부러 세게 돌리면 약 780°/s까지 나와요. 60° 머리 회전의 최고 속도는 약 350°/s로 인용돼요 | 100°/s 정점은 사람에게는 흔한 값이에요. 다만 영상과 AI 생성에는 빨라요(B, D 참고) | [2차] https://link.springer.com/doi/10.1007/BF00247595 · https://www.doi.org/10.1007/BF00230002 · 60° 값은 OCR이 깨진 2차 인용이에요: https://apps.dtic.mil/sti/pdfs/ADA181203.pdf |
| 걸을 때 위아래 흔들림 | 1.8 m/s에서 위아래 5.4 cm(3.7~7.7), 좌우 3.6 cm, 머리 pitch 3.6°, yaw 2.9°예요(모두 피크-투-피크). 연구마다 위아래 2~9 cm, pitch 1.5~8.5°로 다양해요 | 속도가 빠를수록 커요 | [논문] Peters & Bloomberg, NASA https://ntrs.nasa.gov/api/citations/20080026154/downloads/20080026154.pdf |
| 흔들림 주기 | 위아래는 걸음 주파수를 따라요: 0.6 m/s에서 1.4 Hz, 2.2 m/s에서 2.5 Hz이고, 0.8~1.8 m/s에서는 약 2 Hz예요. 일상 측정에서는 1.86±0.23 Hz였어요. 좌우는 그 절반(보폭 주기)이에요 | | [2차] Hirasaki 1999 https://link.springer.com/doi/10.1007/s002210050781 · [논문] https://frontiersin.org/article/10.3389/fnhum.2019.00179/full |
| 머리는 흔들림을 상쇄해요 | 위아래로 움직이는 만큼 머리를 반대로 숙여서 앞의 한 점(약 1 m 앞)을 계속 가리켜요. 이 상쇄는 1.2 m/s 이상에서 뚜렷해요 | 진짜 POV 영상이 단순한 bob보다 차분해 보이는 이유예요. 화면 중심이 응시점에 붙어 있어요 | [2차] Hirasaki 1999 / 2000 리뷰 https://www.jstage.jst.go.jp/article/biomechanisms/15/0/15_KJ00004275411/_article/-char/en |
| 꺾어 걸을 때 머리가 먼저 돌아요 | 머리가 몸통보다 0.2~0.6 s 먼저 돌고, 진행 방향보다 약 200 ms 앞서요. 머리가 최대 25° 앞서 돌아 있어요(Imai 2001). 꺾는 지점 약 1.1 m 전부터 돌기 시작해요 | 걷다가 방향을 바꾸기 전에 머리가 먼저 그쪽을 봐요 | [2차] https://link.springer.com/article/10.1007/s00221-008-1525-3 · https://web.math.princeton.edu/~sswang/CB-pediatric/grasso_berthoz98_locomotor-children.pdf |
| 걸을 때 내다보는 시간 | 약 1.5 s 앞을 봐요. 평평한 바닥에서는 시선이 대부분 수평선 근처에 있어요 | 마트 바닥은 평평하니 시선이 아래로 오래 머물 이유가 적어요 | [2차] Matthis 2018 https://news.utexas.edu/2018/04/23/watch-your-step-how-vision-leads-locomotion/ · 수평선 분포는 https://pmc.ncbi.nlm.nih.gov/articles/PMC10156169/figure/fig14 |
| 진열대를 훑을 때 머무는 시간 | 실제 마트(파스타 90종)에서 제품 하나에 평균 0.55 s 머물렀고(최소 120 ms), 진열대 앞에 약 20 s 서 있었어요. 39번 보고, 전체의 약 25%만 봤어요 | 훑기는 연속으로 미끄러지는 움직임이 아니라 "멈춤–이동"의 반복이에요 | [논문] Gidlöf 2013 JEMR https://bop.unibe.ch/JEMR/article/download/2351/3547/8575 |
| 일상 작업의 고정 시간 | 시선이 한 곳에 평균 0.42 s 머물러요. 시선 이동 간격의 최빈값은 약 0.3 s, 평균은 0.49 s예요 | | [논문] Land 1999 |
| 잡기 전에 시선이 먼저 가요 | 시선이 손보다 0.56 s 먼저 가요(대부분 0~1 s). 손이 아직 일하는 중에 시선은 0.61 s 먼저 다음 물건으로 떠나요. 물건 하나를 다루는 데 약 3 s 걸려요 | 손이 물건에 닿을 때는 화면이 이미 그 물건에 와 있어야 해요 | [논문] Land 1999 |
| 팔을 뻗는 시간 | 35 cm 거리에서 약 0.55 s예요. 가속은 그중 33%이고, 손이 가장 크게 벌어지는 때는 60% 시점이에요 | | [논문] https://www.yorku.ca/jdc/documents/ExpBrainRes2006.pdf |
| 걷기 시작 | 2~3걸음 만에 일정한 속도가 돼요(약 1~1.5 s) | | [2차] https://pmc.ncbi.nlm.nih.gov/articles/PMC7015786 |

### B. 카메라와 렌즈

| 규칙 | 수치 | 이유 | 출처 |
|---|---|---|---|
| 화각은 화면이 보는 사람 눈에 차지하는 각에 맞춰요 | TV 약 60°, 모니터 약 90°(게임 기본값). 110°를 넘으면 가장자리가 어안처럼 휘어요 | 화면이 차지하는 각보다 화각이 넓으면 작게, 좁으면 확대된 느낌이 나요 | [업체/포럼] https://gameaccessibilityguidelines.com/if-the-game-uses-field-of-view-3d-engine-only-set-an-appropriate-default-for-the-expected-viewing-environment/ · https://pcgamer.com/why-low-fov-in-first-person-games-can-make-you-feel-nauseous |
| 우리 렌즈 | 24 mm / 36 mm 센서면 가로 73.7°, 16:9 세로 45.7°예요. 50 mm("표준")는 가로 39.6°, GoPro Wide는 약 125~130°예요 | 24 mm는 GoPro보다 확실히 좁고 표준보다 넓어요 | [추론] 2·atan(18/24) 계산 · GoPro 값은 [업체/포럼] https://www.tapatalk.com/groups/goprouser/lens-calibrations-for-video-modes-t6123.html |
| 팬 속도(필름 판단 기준) | 화면 폭 하나를 지나는 데 7 s 이상(24 fps, 180° 셔터 기준)이에요. 24 mm(73.7°)라면 약 10.5°/s예요 | 이보다 빠르면 끊기고 번져요. 휙 돌리는 swish pan은 예외예요 | [공식] RED https://www.reddigitalcinema.com/red-101/camera-panning-speed · °/s 환산은 [추론] |
| 멀미: 일정한 속도보다 속도 변화가 문제예요 | 전정기관은 일정한 속도가 아니라 가속에 반응해요. 그래서 가속은 짧고 드물게 해요. 회전 드럼 실험에서 멀미는 yaw 60°/s 부근에서 가장 심했고, 속도를 번갈아 바꿀 때 더 심했어요 | 수십 초 이어지는 회전 연구예요. 1초 안팎의 짧은 머리 회전에 그대로 적용되지는 않아요 | [공식] Meta https://developers.meta.com/horizon/design/locomotion-comfort-usability/ · [논문] Bonato 2008 https://ro.uow.edu.au/hbspapers/1651 · [2차] Ji & So 2009 https://www.ieda.ust.hk/dfaculty/so/pdf/Ji-et-al-2009-HumanFactors.PDF |
| Hardcore Henry | 카메라를 이마가 아니라 **입 높이**에 달았어요. 이마는 흔들림이 심하고 몰입감이 떨어졌어요. 자기 몸(어깨·가슴)이 보일수록 몰입감이 컸어요. 자석식 안정화로 걸음의 작은 흔들림만 없애고 흔들림을 일부 남겼어요. 너무 매끄러우면 "가짜 같다"고 봤어요 | 사람 같은 POV는 몸이 보이고 흔들림이 조금 남은 화면이에요 | [2차] fxguide https://www.fxguide.com/?p=185312 |
| Enter the Void | 눈 깜빡임(짧은 암전)으로 POV에 몸이 있다는 느낌을 줬어요 | 컷 대신 깜빡임을 쓸 수 있어요 | [2차] https://westminsterresearch.westminster.ac.uk/ (Blinking and Thinking 논문) |

### C. 화면 속 손과 물건

| 규칙 | 수치 | 이유 | 출처 |
|---|---|---|---|
| 전화기 거리 | 문자 볼 때 평균 36.2 cm(17.5~58), 웹 볼 때 32.2 cm(19~60)예요 | | [논문] Bababekova 2011 https://pubmed.ncbi.nlm.nih.gov/21499163/ |
| 전화기가 화면에서 차지하는 크기 | 폭 7 cm 전화기가 33 cm에 있으면 시야각 약 12°예요. 24 mm에서는 화면 가로의 약 16%, 50 mm에서는 약 31%예요 | 물건이 "거대해" 보이는 건 대개 거리가 너무 가깝거나 화각이 좁아서예요 | [추론] |
| 손 위치 | 손은 화면 아래 1/3에 두고 물건을 쥔 채 화면에 들어오게 해요. 물건을 쥔 손이 허공의 손보다 안정적이에요 | | [업체/포럼] https://invideo.io/faq/why-do-ai-video-models-struggle-with-pov-shots/ · https://kling.ai/topics/pov-ai-video |

### D. AI 영상 생성 (Kling · Seedance · Higgsfield)

| 규칙 | 수치 | 이유 | 출처 |
|---|---|---|---|
| 카메라 움직임은 한 클립에 하나 | push/pan/tilt/orbit/zoom을 섞지 않아요. 피사체가 빠르게 움직이는 쪽과 반대로 pan하지 않아요 | 움직임을 섞으면 서로 충돌해요 | [공식] Kling https://kling.ai/blog/kling-ai-camera-control-video-guide · Higgsfield Kling 3.0 가이드 https://higgsfield.ai/blog/Kling-3.0-is-on-Higgsfield-User-Guide-AI-Video-Generation |
| 속도와 안정을 단어로 적어요 | "slow, stable … no sudden motion" | 제멋대로 움직이는 카메라를 줄여요 | [공식] Kling 블로그 |
| 시작·끝 프레임은 비슷해야 해요 | 두 프레임은 "최대한 비슷하게", 길이는 5 s 이내를 권해요. 많이 다르면 부드럽게 이어지지 않고 컷이 생겨요. 렌즈(광각↔망원)나 조명이 크게 다르면 깜빡이거나 실패해요 | 우리의 "겹치는 물체가 있으면 끝 프레임을 쓰지 않는다" 규칙과는 다른 문제예요 | [공식] https://kling.ai/quickstart/ai-video-start-end-frames · [업체] https://higgsfield.ai/blog/Kling-Start-End-Frames |
| Kling 모션 컨트롤은 1인칭 카메라에 맞지 않아요 | 참조 영상에 인물의 머리와 몸이 다 보여야 하고, "컷이나 카메라 이동은 피하라"고 해요. 길이는 3~30 s예요(2.6) | 인물의 몸 동작을 옮기는 기능이에요. 카메라 경로를 옮기는 기능이 아니에요 | [공식] https://kling.ai/quickstart/motion-control-user-guide |
| Higgsfield에서 받는 입력 | **Kling 3.0**: 시작·끝 이미지만 받고, 3~15 s, std/pro/4k예요. 비디오 참조는 못 넣어요. **Seedance 2.0**: 시작·끝 이미지와 비디오 참조(한 개 2~15 s, 최대 3개)를 받고, 4~15 s예요. **Seedance 2.5**: omni_reference 모드에서 시작·끝 이미지와 비디오 참조 최대 10개를 받고, 4~30 s예요. video_edit · video_extension 모드도 있어요. 두 모델 모두 네거티브 프롬프트 칸이 없어요 | Blender 모션 참조 영상은 Seedance 계열에만 넣을 수 있어요 | [공식] Higgsfield MCP `models_explore` 스펙 (2026-12-09 조회) |
| Seedance 참조 영상의 쓰임 | 참조 영상에서 구도, 움직임, **카메라 움직임**을 가져와요. 2.5부터는 질감 없는 3D 화면("clay render")으로 카메라 각도와 이동 경로를 지정할 수 있고, 기존 클립에서 카메라 움직임만 다시 바꾸는 편집도 돼요 | Blender 프리비즈의 회색 렌더가 바로 이 입력에 해당해요 | [공식] https://seed.bytedance.com/en/blog/seedance-2-0-official-launch · https://seed.bytedance.com/en/blog/one-take-creation-flexible-referencing-introducing-seedance-2-5 |
| 참조 영상에서 무엇을 가져올지 적어요 | "@Video1의 카메라 움직임만"처럼 적어요. 안 그러면 참조 영상의 옷, 배경, 카메라까지 따라와요 | | [업체/포럼] https://www.rundiffusion.com/seedance-2-0-prompt-guide · https://www.atlascloud.ai/zh/blog/tips/15-best-seedance-2.0-prompts-the-ultimate-guide-to-create-viral-videos |
| 초 단위로 나눈 지시가 통해요 | "0–2s …, 2–4.5s …". 그림은 시작 이미지가 맡으니, 프롬프트는 움직임과 행동만 적어요 | | [공식] ByteDance 2.5 블로그 · Higgsfield Kling 3.0 가이드 · https://higgsfield.ai/blog/seedance-2-5-on-higgsfield-2026 |
| 하지 말 것은 본문에 적어요 | Kling은 "Locks"(일어나면 안 되는 것) 블록, Higgsfield 예시는 "no morphing, no sliding, no readable text" 식이에요 | 네거티브 칸이 없어요 | [공식/업체] Higgsfield 블로그 두 편 |
| POV 문구 | "first-person POV"로 시작해요. 손이 화면에 들어오게 하고, "걸음마다 자연스럽게 흔들림"을 적어요. 너무 매끄러우면 드론처럼 보여요. 클립 안에서 컷이나 큰 방향 전환은 피해요. "a few seconds", 예시는 4 s예요 | 모델이 "POV"를 3인칭 저각이나 가까운 3인칭으로 해석하는 경향이 있어요 | [공식] https://kling.ai/topics/pov-ai-video · [업체] invideo |
| 카메라 높이를 글로 적어요 | 예: "camera at 165 cm, slight downward pitch, hands in lower third" | "POV" 한 단어로는 애매해요 | [업체] invideo |
| 클립 끝에서 느려져요 | 생성기는 마지막 10~15% 구간에서 카메라와 피사체를 멈추듯 늦춰요. 4 s를 쓸 거면 5~6 s를 뽑고, 느려지기 전의 프레임을 다음 클립의 시작으로 써요 | 이어 붙인 곳에서 "숨 고르는" 듯한 끊김이 생겨요 | [업체/포럼] https://hackernoon.com/how-to-chain-ai-video-clips-into-one-shot-without-the-hidden-stutter-at-every-cut |
| 이어 붙일수록 색이 흘러가요 | 마지막 프레임을 계속 이어 쓰면 오류와 색 변화가 쌓여요. 이어 붙일 경계 프레임 하나만 원래 키 프레임 색에 맞춰 고친 뒤 다음 시작으로 써요 | | [업체/포럼] https://invideo.io/faq/how-do-you-fix-character-drift-when-chaining-ai-video/ · https://hackernoon.com/how-to-color-match-ai-video-clips-when-every-model-grades-differently |
| 회사가 인정한 한계 | Seedance 2.0: 세부의 안정성, 여러 인물의 일관성, 글자 렌더링이 부족해요. 2.5: 복잡한 동작의 물리, 여러 인물의 상호작용이 불안정해요 | 글자, 여러 인물, 손 동작은 위험해요 | [공식] ByteDance 블로그 두 편 |
| 성공률 | 쓸 수 있는 결과 하나에 약 3번 생성, 전체의 약 25%만 최종에 들어가요. POV는 이보다 낮아요 | 예산을 짤 때 참고해요 | [업체] invideo |

---

## 2. 지금 엔진 값과 비교

| 값 | 판단 | 제안 | 근거 |
|---|---|---|---|
| 걷기 0.9 m/s | **유지** | 0.8~1.0 m/s | 카트를 밀며 통로를 걷는 속도로 적당해요. 쾌적한 보행은 약 1.4 m/s예요(Meta). [추론] |
| 걷기 시작 0.9 s / 멈춤 1.1 s | **조금 늘림** | 시작 1.0~1.3 s(2~3걸음), 멈춤 1.0~1.5 s | 일정한 속도까지 2~3걸음이에요. [2차] 멈춤 길이는 확인하지 못했어요 |
| 속도에 비례하는 bob | **유지하되 수치를 고정** | 0.9 m/s에서 위아래 2~3 cm, 좌우 1.5~2.5 cm(피크-투-피크), 위아래 약 1.7 Hz, 좌우는 그 절반. **pitch는 응시점을 향해 상쇄시키고**, 남는 회전은 pitch·yaw 모두 1° 안팎 | 1.8 m/s에서 5.4 cm였으니 속도를 비례로 줄인 값이에요. [추론] 상쇄가 "차분한 POV"를 만드는 핵심이에요 [2차 Hirasaki] |
| 최소 저크 머리 회전 | **유지** | 곡선은 그대로 두고, 진폭에 따라 나눠요: 25° 이하는 머리 0~30%만 움직여요(나머지는 눈이 맡아 화면에 안 보임). 45° 이상은 머리가 목표의 80~90%까지만 가고 몸통이 300 ms 늦게 따라와요 | [논문] Sidenmark |
| 정점 yaw 약 100°/s | **AI용으로 낮춤** | 사람 기준으로는 자연스러운 값이에요. 생성용 참조에서는 **정점 60°/s 이하, 평균 30°/s 이하, 클립당 누적 yaw는 화면 폭 하나(약 70°) 이하**로 해요 | 필름 기준(약 10°/s)보다 한참 빠르고, 새 영역이 빨리 드러나면 가짜 지형이 생길 위험이 커져요. 수치 한계는 [추론]이에요 |
| 걷기 중 pitch -0.24 rad(-13.8°) | **상황별로 나눔** | 카트를 밀 때는 -0.20~-0.24 rad 유지(바구니가 보여야 함). 카트 없이 걸을 때는 -0.10~-0.15 rad | 평평한 바닥에서는 시선이 수평선 근처예요 [2차]. 24 mm에서 화면 아래 끝은 pitch -23°보다 더 아래예요. [추론] |
| 동작 겹치기 | **유지하고 수치를 넣음** | 꺾기 전 0.2~0.6 s(약 1 m 앞)부터 머리가 진행 방향으로 돌아요. 잡기 전 0.5~0.6 s에 화면이 물건에 도착하고, 손이 끝나기 0.6 s 전에 다음 대상으로 떠나요. 큰 방향 전환은 몸통이 0.6 s 먼저 | [논문] Land 1999, [2차] Grasso/Imai |
| 숨쉬기 흔들림 yaw 1.2°, pitch 0.8° | **유지(확인 못 함)** | 진폭은 그대로 두고 주기는 0.2~0.3 Hz(분당 12~18회 호흡)로 해요 | 서 있을 때 머리 흔들림 각도 자료는 찾지 못했어요 |
| 훑어보기 40°/s 연속 이동 | **바꿈** | 연속으로 미끄러지지 않고 "이동–멈춤"을 반복해요: 머리가 5~15°씩 0.3~0.5 s에 움직이고, 0.4~0.8 s 멈춰요. 평균 10~20°/s | 제품 하나에 평균 0.55 s 머물러요. 같은 속도로 계속 도는 화면이 "로봇 같다"는 불만의 원인이에요. [논문 Gidlöf, Land] + [추론] |

"확대된 느낌" 불만: 24 mm(가로 74°)는 좁은 렌즈가 아니에요. 그래서 원인은 (a) 키 프레임을 스타일링하다 생긴 크롭, (b) 모델이 스스로 넣는 push-in, (c) 물건이 30 cm보다 가깝게 렌더된 것 중 하나일 가능성이 커요. 첫 프레임과 마지막 프레임에서 멈춰 있는 물체의 크기를 비교해 보세요. [추론]

카트가 "무게 없이 카메라에 붙은" 느낌: 확인된 자료는 없어요. 카트를 몸보다 늦게 출발·정지시키고, 카트 손잡이 높이(약 1 m)와 앞으로 0.4~0.5 m 거리를 지키는 것을 시도해 볼 만해요. [추론]

---

## 3. Higgsfield 생성 체크리스트

**생성 전**
1. 모델 고르기: Blender 모션 참조를 쓸 거면 **Seedance 2.0/2.5**만 돼요. Kling 3.0은 시작·끝 이미지만 받아요. Kling 모션 컨트롤은 1인칭 카메라용이 아니에요.
2. 참조 영상의 회전: 정점 60°/s 이하, 클립당 누적 yaw 약 70° 이하, 카메라 움직임 하나(걷기 또는 고개 돌리기). bob은 상쇄된 작은 값으로 넣어요.
3. 길이: 쓸 길이보다 1~2 s 길게 뽑아요(끝 10~15%가 느려짐). 시작·끝 프레임을 쓰는 클립은 5 s 이내로 해요.
4. 끝 프레임: 겹치는 물체가 없을 때만 써요(기존 규칙). 여기에 더해 렌즈와 조명이 같은지 확인해요.
5. 프롬프트 구조: `first-person POV, handheld, camera at eye height ~160 cm, 24mm lens, fixed focal length` + `@Video1의 카메라 움직임만 따름` + 초 단위로 나눈 행동(0–2s …) + 맨 끝에 Locks: `no zoom, no push-in, no cuts, no morphing, hands keep five fingers, no readable text change`.
6. 이미 그림에 있는 것은 다시 묘사하지 않아요. 움직임만 적어요.
7. 사운드는 끄고(Kling `sound: off`, Seedance `generate_audio: false`) 크레딧을 아껴요.

**생성 후**
8. 첫 프레임과 마지막 프레임에서 같은 물체의 크기를 비교해요(줌·push-in이 끼었는지).
9. 0.5배속으로 보며 손가락 수, 카트 손잡이, 글자, 물건 모양이 변하는지 확인해요.
10. 회전한 뒤 새로 드러난 영역에 없던 선반이나 통로가 생겼는지 프리비즈와 겹쳐 비교해요.
11. 원래 속도로 보며 클립 끝이 느려지는지 확인해요. 다음 클립 시작 프레임은 느려지기 전에서 뽑아요.
12. 경계 프레임은 원래 키 프레임 색에 맞춰 고친 뒤 다음 클립에 넣어요. 연속으로 3번 넘게 이어 쓰지 말고 원래 키 프레임에 다시 맞춰요.
13. 위 1/4이 어두운지, 친구 얼굴이 안 나오는지 확인해요.

---

## 4. 확인하지 못한 것

- 사람이 평소에 보고 찾을 때의 머리 yaw/pitch 속도 분포(백분위). Gaze-in-the-Wild 데이터에 있지만 수치가 그림 안에만 있어요.
- 60° 머리 회전의 정점 약 350°/s(OCR이 깨진 2차 인용), 걷기 중 90°/s(2차 요약).
- 0.9 m/s에서 직접 잰 머리 위아래 진폭. 제 2~3 cm는 1.8 m/s 값에서 비례로 줄인 추론이에요.
- 서 있을 때 숨쉬기로 생기는 머리 흔들림 각도, 걷다 멈출 때 걸리는 시간.
- 카트를 밀 때 걷는 속도(Larsen 2020 원문을 못 봄), 카트를 밀 때 머리 흔들림이 줄어드는지.
- **AI 모델의 수치 한계:** 초당 회전 몇 도, 이동 몇 m부터 가짜 지형이 생기는지 공식 수치가 없어요. 위의 60°/s, 70°는 제 추론이에요.
- Seedance 참조 영상의 카메라 전달 정밀도, Higgsfield Blender 플러그인의 카메라 경로가 영상 모델로 넘어가는지(공식 글에 없음). Seedance 2.5에서 경로를 그리는 기능은 LinkedIn 글로만 확인했어요.
- Peep Show 촬영 장비(턱이나 가슴 장착인지), Enter the Void 촬영 장비, 머리 장착과 가슴 장착을 비교한 공식 자료.
- Kling 3.0 전용 POV 가이드나 손 변형 대책 공식 문서. Kuaishou의 3.0 공식 프롬프트 가이드는 따로 찾지 못했어요.
