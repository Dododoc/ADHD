---
name: video-finish
description: 생성된 영상 클립을 ffmpeg로 후처리할 때 쓰는 명령 모음. 마지막 프레임 추출(다음 클립 시작 프레임), 1080p·24fps·H.264 변환, LUT 일괄 적용, 필름 그레인, 클립 이어 붙여 미리보기, 프레임 비교 시트. Higgsfield 결과를 받은 뒤나 Unity에 넣기 전에 사용.
---

# 영상 후처리 (ffmpeg 9.x)

ffmpeg는 winget으로 설치되어 PATH에 있다. 원본은 덮어쓰지 않는다: 결과는 항상 새 파일(`_fin`, `_lastframe` 등)로.
폴더: 원본 `Art/Video/raw/`, 완성 `Art/Video/final/`, Unity용 사본은 `Assets/_Project/Video/`.

## 마지막 프레임 추출 (다음 클립 시작 프레임)
```bash
ffmpeg -sseof -0.1 -i M3_v01.mp4 -frames:v 1 -update 1 -q:v 1 common_K0_start_v01.png
```
`-sseof -0.1`이 실패하면 `-sseof -1`로 넓힌 뒤 마지막 것을 쓴다.

## 최종 변환 (1080p · 24fps · H.264 · 오디오 제거)
```bash
ffmpeg -i in.mp4 -vf "scale=1920:1080:flags=lanczos,fps=24,format=yuv420p" -c:v libx264 -crf 16 -preset slow -an out_fin.mp4
```

## 색 통일 (LUT) + 그레인
LUT는 `Art/Video/lut/show_v01.cube` 하나만 쓴다. 바꾸면 전 클립 다시 적용.
```bash
ffmpeg -i in.mp4 -vf "lut3d=Art/Video/lut/show_v01.cube,noise=alls=6:allf=t,scale=1920:1080:flags=lanczos,fps=24,format=yuv420p" -c:v libx264 -crf 16 -preset slow -an out_fin.mp4
```
그레인 세기(`alls`)는 4~8. 모든 클립에 같은 값을 쓴다.

## 체인 이어 붙여 미리보기 (경로 하나 확인용)
```bash
printf "file '%s'\n" S0_fin.mp4 S1_fin.mp4 M3_fin.mp4 K1_fin.mp4 > list.txt
ffmpeg -f concat -safe 0 -i list.txt -c copy route_M3_C4_E6_preview.mp4
```
코덱·해상도가 다르면 `-c copy` 대신 위 변환 옵션으로 다시 인코딩한다.

## 검수용 프레임 시트 (손·글자 변형 확인)
```bash
ffmpeg -i M3_v01.mp4 -vf "fps=2,scale=480:-1,tile=6x4" -frames:v 1 M3_v01_sheet.png
```
시트를 열어 `shot-pipeline` 검수 체크리스트를 돌린다.

## 두 프레임 나란히 비교 (체인 이음새 확인)
```bash
ffmpeg -i a_end.png -i b_start.png -filter_complex hstack=inputs=2 seam_check.png
```
