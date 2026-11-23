#!/usr/bin/env bash
# 카메라별 회색 렌더를 한 장으로 합친다 (블록아웃 검수용).
# 사용: bash Tools/camera_sheet.sh mart   → Art/Renders/mart/mart_camera_sheet.png
# 각 칸에 카메라 이름, 위 1/4 경계선(점선 대신 얇은 선)을 그린다.
set -euo pipefail
place="$1"
cd "$(dirname "$0")/.."
blender="${BLENDER:-/d/Blender/blender.exe}"
"$blender" -b "Art/Blender/$place/${place}_layout_v01.blend" --python Tools/blender_camera_sheet.py > /dev/null
dir="Art/Renders/$place/cams"
tmp="$dir/_labeled"; mkdir -p "$tmp"; rm -f "$tmp"/*.png
i=0
for f in "$dir"/*.png; do
  n=$(basename "$f" .png); i=$((i+1)); idx=$(printf "%03d" $i)
  ffmpeg -loglevel error -y -i "$f" -vf "drawbox=x=0:y=89:w=iw:h=2:color=0x9AA4C7@0.9:t=fill,drawtext=fontfile='C\:/Windows/Fonts/arial.ttf':text='$n':x=8:y=8:fontsize=20:fontcolor=white:box=1:boxcolor=black@0.6" "$tmp/$idx.png"
done
count=$(ls "$tmp"/*.png | wc -l)
cols=4; rows=$(( (count + cols - 1) / cols ))
ffmpeg -loglevel error -y -framerate 1 -i "$tmp/%03d.png" -vf "tile=${cols}x${rows}:padding=4:color=0x222222" -frames:v 1 "Art/Renders/$place/${place}_camera_sheet.png"
echo "Art/Renders/$place/${place}_camera_sheet.png ($count cams)"
