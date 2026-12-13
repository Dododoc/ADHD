# 촬영 가이드 영상 만들기 (12/11). 녹화 없이 굽기 → 3D 화면 내보내기 → 가이드 렌더 → 녹화 붙여 다시 굽기
# bash Tools/phone_mocap/make_guides.sh
cd "$(dirname "$0")/../.."
FIRST="$*"
PY=/c/Users/rlarj/AppData/Local/Programs/Python/Python313/python.exe; B=D:/Blender/blender.exe
PREVIZ_NO_MOCAP=1 $B -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_previz_scene.py > Art/Mocap/bake_nomocap.log 2>&1; echo "BAKE0 tb=$(grep -c Traceback Art/Mocap/bake_nomocap.log)"
$B -b Art/Blender/previz/mart_previz.blend --python Tools/phone_mocap/export_viewer.py 2>&1 | grep -E "MATS|STATIC|CART|VIEWER_DONE|Traceback"
pack() { for d in Art/Mocap/guide/*/; do [ -d "$d" ] || continue; c=$(basename $d); st=$(ls $d | head -1 | sed 's/f_0*//;s/.jpg//'); [ -z "$st" ] && st=0
  ffmpeg -y -loglevel error -framerate 24 -start_number $st -i $d/f_%04d.jpg -c:v libx264 -pix_fmt yuv420p -crf 26 -movflags +faststart Art/Mocap/guide/$c.mp4 && rm -rf $d; done; }
$B -b Art/Blender/previz/mart_previz.blend --python Tools/phone_mocap/render_guides.py -- $FIRST 2>&1 | grep -E "^GUIDE"; pack   # 먼저 찍을 컷
$B -b Art/Blender/previz/mart_previz.blend --python Tools/phone_mocap/render_guides.py 2>&1 | grep -cE "^GUIDE"
for d in Art/Mocap/guide/*/; do c=$(basename $d); st=$(ls $d | head -1 | sed 's/f_0*//;s/.jpg//'); [ -z "$st" ] && st=0
  ffmpeg -y -loglevel error -framerate 24 -start_number $st -i $d/f_%04d.jpg -c:v libx264 -pix_fmt yuv420p -crf 26 -movflags +faststart Art/Mocap/guide/$c.mp4 && rm -rf $d; done
echo "GUIDES $(ls Art/Mocap/guide/*.mp4 | wc -l)"
PYTHONIOENCODING=utf-8 $PY Tools/phone_mocap/apply_takes.py | tail -1
$B -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_previz_scene.py > Art/Mocap/bake.log 2>&1; echo "BAKE1 tb=$(grep -c Traceback Art/Mocap/bake.log)"
rm -f Art/Blender/previz/*.blend1 Art/Mocap/bake*.log
