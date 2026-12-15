# 12/15 새 렌더 확인: 위 = 새 렌더(글자 없음)(기둥 · 팔 숨김), 아래 = 지금 재생 영상 같은 구간 → 비교 영상(yuv420p) + 8칸 시트
set -u; cd /d/Projects/ADHD/ADHD/Art/Video/A_1211
one(){ C=$1; R=$2; P=$3; T0=$4; O=render/fix1215/$C
  ffmpeg -v error -y -i "$R" -ss $T0 -t 7 -i "$P" -filter_complex "[0:v]fps=24,scale=854:480,setsar=1[a];[1:v]fps=24,scale=854:480,setsar=1[b];[a][b]vstack,trim=end_frame=168[v]" -map "[v]" -c:v libx264 -crf 18 -pix_fmt yuv420p $O/render_cmp_$C.mp4
  ffmpeg -v error -y -i "$R" -vf "select='not(mod(n\,24))',scale=480:270,tile=4x2" -frames:v 1 $O/render_sheet_$C.jpg
  ffmpeg -v error -y -ss $T0 -i "$P" -vf "fps=24,select='not(mod(n\,24))',scale=480:270,tile=4x2" -frames:v 1 $O/play_sheet_$C.jpg
  echo "$C $O/render_cmp_$C.mp4"; }
one M5-1 render/fix1215/M5-1/render/M5-1_7to14.mp4 gen/M5-1_dm25draft_b2_24.mp4 7.0
one K3-1c render/fix1215/K3-1c/render_v2/K3-1c_2.5to9.5.mp4 gen/K3-1c_sd25_v1.mp4 2.5
