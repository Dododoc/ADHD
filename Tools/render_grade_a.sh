#!/bin/bash
# A등급(손 · 사람 연기 없음) 컷을 네모 팔 렌더 묶음으로 렌더해 Art/Video/A_1211/render/<컷>.mp4 로 (12/11, 쉬운 컷부터 전부)
cd /d/Projects/ADHD/ADHD
B=Art/Handoff/mart_render_1211; O=Art/Video/A_1211/render
CUTS="S1-1 S1-3 MA-1 M1-3w M2-1m MA-3 M2-1s M2-1 M5-1 M5-2k MA-8 MA-8w M6-1 M6-1w K2-1 K2-1a K2-1k K2-1m K2-1n K2a-1 K3-1a K3-1k K2k-1"
for c in $CUTS; do
  [ -f $O/$c.mp4 ] && continue
  (cd $B && D:/Blender/blender.exe -b mart_previz_render.blend --python render_cuts.py -- $c > /dev/null 2>&1)
  ffmpeg -y -loglevel error -i $B/renders/$c.mp4 -an -c:v libx264 -pix_fmt yuv420p -crf 18 $O/$c.mp4 && echo "DONE $c $(date +%H:%M)"
  rm -rf $B/renders
done
echo ALL_DONE
