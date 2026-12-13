#!/bin/bash
# 눈 깜빡임으로 두 클립 잇기 (12/11): 앞 클립 끝에서 눈꺼풀이 위아래로 닫히고(4프레임) 감김(2) → 뒤 클립에서 뜸(5)
#   sh Tools/blink_join.sh 앞.mp4 뒤.mp4 결과.mp4
# 크기는 앞 클립에 맞춤. 생성 비용 없음. 눈꺼풀 = 위아래에서 밀려 들어오는 검은 판(가장자리 흐림)
set -e
PY=/c/Users/rlarj/AppData/Local/Programs/Python/Python313/python.exe
A="$1"; B="$2"; O="$3"
W=$(ffprobe -v error -select_streams v:0 -show_entries stream=width -of csv=p=0 "$A")
H=$(ffprobe -v error -select_streams v:0 -show_entries stream=height -of csv=p=0 "$A")
DA=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$A")
T0=$($PY -c "print(round(max(0, $DA - 6/24), 3))")
HL=$((H / 2 + 40))
# 닫힘 k = (t-T0)*6 (4프레임에 0→1), 뜸 k = 1 - t*24/5
ffmpeg -y -loglevel error -i "$A" -i "$B" -f lavfi -i "color=black:s=${W}x${HL}:r=24" -filter_complex "
[2:v]format=yuva420p,geq=lum=0:a='255*min(1,(H-Y)/40)':cb=128:cr=128,split=4[l1][l2][l3][l4];
[l3]vflip[l3f];[l4]vflip[l4f];
[0:v]fps=24,scale=$W:$H,setsar=1,format=yuv420p[a0];
[a0][l1]overlay=x=0:y='-$HL+($HL)*min(1,max(0,(t-$T0)*6))':eval=frame:shortest=1[a1];
[a1][l3f]overlay=x=0:y='$H-($HL)*min(1,max(0,(t-$T0)*6))':eval=frame:shortest=1[a];
[1:v]fps=24,scale=$W:$H,setsar=1,format=yuv420p[b0];
[b0][l2]overlay=x=0:y='-($HL)*min(1,t*24/5)':eval=frame:shortest=1[b1];
[b1][l4f]overlay=x=0:y='$H-$HL+($HL)*min(1,t*24/5)':eval=frame:shortest=1[b];
[a][b]concat=n=2:v=1[v]" -map "[v]" -an -c:v libx264 -pix_fmt yuv420p -crf 18 "$O"
echo "BLINK $O"
