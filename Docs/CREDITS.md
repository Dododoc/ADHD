- 3D 모델 "Concrete Cat Statue" by Rico Cilliers, Riley Queen (Poly Haven, CC0) — 주차장 고양이(`CARDAY_cat`), 장난감 섬 고양이 인형(`PROP_toy_cat`, `HELD_catdoll_model`). 형태만 쓰고 색은 평면 3단으로 바꿈. https://polyhaven.com/a/concrete_cat_statue (11/26 이전에 쓰던 Sketchfab "Cat Sitting"은 교체되어 더 이상 쓰지 않음)
- 사람 모델: MPFB 애드온 + MakeHuman system assets (CC0) — 마트 직원 · 손님(`CHR_staff_*`, `CHR_shopper_*`), 캠핑 친구(`CHR_friend_*`). 몸 · 옷 · 머리 형태만 쓰고 색은 평면 3단으로 바꿈. https://static.makehumancommunity.org/
- 소리 "Supermarket" by Soundkrampf (Freesound #237331, CC0) — 마트 배경음 `Assets/_Project/Audio/Ambience/amb_mart_room_loop.wav` (60초 루프로 자름). https://freesound.org/people/Soundkrampf/sounds/237331/
- Pretendard 1.3.9 (SIL OFL 1.1, Kil Hyung-jin / orioncactus) — 폰 화면 글꼴 (Assets/_Project/Art/Phone/Resources/PhoneFonts)
- Gaegu (SIL OFL 1.1, The Gaegu Project Authors) — 끝 일기장 손글씨 (Assets/_Project/Art/Diary/Resources/DiaryFonts, 12/14)
- Phosphor Icons 2.1.1 (MIT) — 폰 화면 아이콘 글꼴 (Assets/_Project/Art/Phone/Resources/PhoneFonts)
- 폰 소리 (벨소리 · 메시지 · 알림 · 진동 · 자판 · 잠금) — 직접 합성 (`Tools/make_phone_sounds.py`, Apple 소리 · 선율 쓰지 않음)
- 폰 속 사진 — 우리 영상 프레임 (`Tools/make_phone_photos.py`)

- 폰 속 사진 (마시멜로 · 지난번 캠핑 · 인별 저장 · 앨범 표지 'Golden Hour Drive'): ChatGPT로 만든 그림 (12/14, `Art/Concept/phone_photos_1214/`)

- 12/15 첫 소리 패스 (모두 Freesound CC0, 표 `Docs/SOUND_PASS_1215.md`): kyles #451181, Nox_Sound #522223, felix.blume #689715, elricadavis #764617, gecop #521767, LukaCafuka #750874 · #783813, HECKFRICKER #729395, NachtmahrTV #556689, metaxis #708216, #144418 (C-17), jackthemurray #433591, producerdan #333320, tec_studio #98491 (Walking1_gravel), nicoproson #642773, bevibeldesign #316643, WasabiWielder #334218, MarviinR #523322

- 12/15 폰 소리 (iPhone 느낌, Apple 소리는 쓰지 않음 · 후보 `Art/Audio/work/phone_1215/`, 스크립트 `Tools/phone_sounds_1215.py`): 진동 `PhoneSounds/buzz.wav` — mobaudio #384485 "cell phone vibrate wood table_loopable" (CC0), 벨소리 `PhoneSounds/ring.wav` — pogmothoin #351284 "Incoming call - Marimba ringtone sound" (CC BY 4.0, https://freesound.org/people/pogmothoin/sounds/351284/), 문자음 `message.wav` · 알림음 `notify.wav` — 직접 합성 (numpy)

- ElevenLabs (free plan, attribution · 비상업, elevenlabs.io, Eleven v4 웹 생성 12/15) — voices: Jinho - Natural Korean Friend (주인공), Taek - Conversational, Engaging, Friendly (민수, 12/15 밤 Lij에서 바꿈), Yeonmi - Young & Bright (친구 여), JW - Natural Korean Male (친구 남), Sammy - Bright & Friendly Korean Male (정육 직원), Jini - Warm & Intelligent Korean Female (시식 직원), Yona - Natural, Warm & Clear (계산원). 대사 `Art/Audio/voice/V*.mp3`, 목록 `Art/Audio/voice/voice_lines.json`
- 12/15 생각 고르기 소리: 고르는 소리 `Assets/_Project/Audio/MediaArt/ma_select_whoosh.wav` — Sadiquecat Freesound #742833 "Woosh - Metal tea strainer 4 - slowed down" (CC0, 0.6배로 늘림). 바탕 판 · 응시(바람 차오름) · 확정 소리는 직접 합성(earshot/numpy)

- 12/16 필름 영사 소리 (`Assets/_Project/Audio/SFX/film_*.wav`, Docs/FILM_PROJECTION_1216.md): 돌아가는 소리 · 필름 꼬리는 `Tools/film_projector_sounds.py` numpy 합성(녹음 없음), 딸깍은 earshot make 조합(스위치 · 필름 셔터, earshot 결과물은 자유 사용)
- 12/17 Gamja Flower (SIL OFL 1.1, YoonDesign) — 끝 일기장 손글씨 (Assets/_Project/Art/Diary/Resources/DiaryFonts)
