---
name: blender-safe-ops
description: BlenderMCP(mcp__blender__*)로 Blender 장면을 만들거나 렌더할 때 따르는 안전 규칙. 저장, 작은 단위 실행, 타임아웃 확인, 에셋 라이선스, 렌더 프리셋. Blender를 MCP로 조작하는 모든 작업 전에 사용.
---

# Blender 안전 작업 규칙

## 환경
- Blender 5.3 (`D:\Blender\blender.exe`). 애드온: BlenderMCP(모듈 이름 `addon`), MPFB(사람), BlenderKit(에셋).
- 이 PC는 NVIDIA 그래픽이 없다 (Intel Iris Xe). 미리보기·대부분 키 프레임은 **EEVEE**, 허브 프레임만 Cycles(CPU). 큰 Cycles 렌더는 팀원 NVIDIA PC로 넘긴다 (`Docs/TEAM_PC.md`).
- Unity MCP의 `blender_bridge`와 BlenderMCP 서버는 같은 소켓(9876)을 쓴다. **둘을 동시에 쓰지 않는다.** Blender 작업은 BlenderMCP로 한다.
- 시작 전에 `get_scene_info` 같은 가벼운 호출로 연결을 확인한다. 안 되면 사용자에게 Blender 사이드바(N) > BlenderMCP > Connect를 눌러 달라고 한다.

## 파일
- 장면 파일: `Art/Blender/{장소}/{장소}_layout_v{번호}.blend` (저장소 루트 기준, `Assets/` 밖). 렌더 결과: `Art/Renders/{장소}/`.
- **큰 작업 전후로 저장**한다 (`bpy.ops.wm.save_mainfile`). 큰 작업 = 에셋 대량 배치, 모디파이어 적용, 렌더.
- 버전을 올릴 때는 새 파일로 저장(`_v02`)하고 이전 파일은 지우지 않는다.
- 다른 PC로 넘길 때는 **File > External Data > Pack Resources** 후 저장하거나, 텍스처를 `Art/Blender/textures/`에 두고 상대 경로로 둔다.

## 실행 단위
- 파이썬 실행은 **한 번에 한 가지 일**만 (블록아웃 / 조명 / 카메라를 섞지 않는다). 긴 코드는 타임아웃이 난다.
- 타임아웃이 나면 **바로 재시도하지 않는다.** 먼저 `get_scene_info`/`get_object_info`로 실제 반영 여부를 확인하고 빠진 것만 다시 한다 (중복 생성 방지).
- 오브젝트 이름은 규칙대로: `SET_` (구조물), `PROP_` (소품), `CAM_P1_hub` (카메라), `LGT_` (조명), `CHR_hero` / `CHR_friend` (손·몸).
- 컬렉션: `SET`, `PROP`, `PROP_variant` (상태값 소품: 과자·마시멜로·맥주), `CHR`, `LGT`, `CAM`.

## 검수 (눈으로 확인)
- 배치를 바꾸면 `python Tools/layout_preview.py`로 허브 화면 계기 검사.
- 카메라를 바꾸면 `bash Tools/camera_sheet.sh {장소}`로 **모든 카메라 시점 회색 렌더를 한 장**(`Art/Renders/{장소}/{장소}_camera_sheet.png`)으로 뽑아 직접 본다. 한 시점만 보면 다른 카메라의 문제(물건에 박힘, 화면이 한 면으로 꽉 참)를 놓친다.
- 좌표의 기준은 `Art/Blender/layout/*_layout.json`. 카메라를 고치면 JSON을 먼저 고치고 `Tools/blender_sync_cameras.py`로 장면에 적용한다.

## 카메라
- 센서 36mm, 초점거리 24~28mm. 서 있을 때 높이 1.6m, 앉아 있을 때 1.1m.
- 카메라는 클립 ID별로 하나씩 두고 이름에 ID를 넣는다. 렌더 전에 활성 카메라를 확인한다.
- 해상도 2560×1440. 위쪽 1/4을 어둡게 비우는 구도를 지킨다 (`shot-pipeline` 스킬).

## 에셋
- 우선순위: Poly Haven(CC0) → BlenderKit 무료(라이선스 확인) → Sketchfab CC-BY. CC0가 아니면 `Docs/CREDITS.md`에 출처·라이선스를 한 줄 적는다.
- 읽히는 글자가 있는 포장·간판 텍스처는 쓰지 않거나 글자를 지운다.

## 렌더 프리셋
- **2D 툰 (11/23 결정 스타일)**: `exec(open('Tools/blender_toon_lib.py').read())` 후 `toon()`·`emit()`·`box()`·`render_preview()` 사용. 색 관리 Standard. 미리보기 25~40%·8~16샘플(약 2초~20초), 허브 확인 50%·32샘플(약 100초). 도트는 렌더에 넣지 않는다 (Unity 후처리).
- 미리보기: EEVEE, 1280×720, 샘플 16.
- 키 프레임: EEVEE, 2560×1440, 샘플 64, 패스 = Combined + Z(깊이) + Freestyle 또는 라인아트(구조 레퍼런스용).
- 허브(Cycles): 샘플 256, 디노이즈 OpenImageDenoise, 라이트 패스 최대 바운스 6. 이 PC에서는 밤새 배치로 돌린다.
- 색 관리: AgX, Look 기본. 최종 색은 영상 단계에서 일괄로 맞추므로 렌더에서 과하게 보정하지 않는다.
