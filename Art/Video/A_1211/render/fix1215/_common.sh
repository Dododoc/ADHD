# 12/15 다시 뽑기 공통 (run_t3p.sh · run_pf.sh 방식, 새 계정 --profile new). 혼자 실행하지 않음 — run_<컷>.sh가 불러 씀
set -u; cd /d/Projects/ADHD/ADHD
D=/d/ClaudeCode/tmp/claude/s/553316669509/scratchpad/dreamina_dl_run; P=$(cat $D/pid_new.txt)
X="C:/Users/rlarj/tools/dreamina/dreamina-canvas.exe --profile new"; PY=/c/Users/rlarj/AppData/Local/Programs/Python/Python313/python.exe
export PYTHONIOENCODING=utf-8
F=Art/Video/A_1211/render/fix1215
up(){ [ -s "$1" ] || { echo FAIL; return; }; for t in 1 2 3; do o=$($X resource upload --project-id $P --file "$(cygpath -w "$1")" --non-interactive --format json 2>&1); id=$(echo "$o" | grep -o '"resourceId":"[^"]*"' | cut -d'"' -f4); [ -n "$id" ] && { echo $id; return; }; done; echo FAIL; }
# gen <이름> <mode> <초> <견적 한도/초> <프롬프트 파일> <ref id...>  → Art/Video/A_1211/gen/<이름>.mp4, _24c.mp4(AI 표시 지움 · 24fps)
gen(){ K=$1; M=$2; G=$3; CAP=$4; PR=$5; shift 5; R=""; for r in "$@"; do R="$R --ref res:$r"; done
  grep -q "{{[A-Z]" "$PR" && { echo "$K 자리표 남음"; exit 1; }
  $X node create video --project-id $P --mode $M --model seedance_2.5_draft --ratio 16:9 --resolution 480p --duration $G --count 1 --prompt "$(cat "$PR")" $R --title "$K" --non-interactive --format json > $D/create_$K.json 2>&1
  N=$(grep -o '"nodeId":"[^"]*"' $D/create_$K.json | head -1 | cut -d'"' -f4); [ -n "$N" ] || { echo "$K 만들기 실패 $(head -c 300 $D/create_$K.json)"; exit 1; }
  Qt=$($X node quote --project-id $P --node-id $N --format json 2>&1 | grep -o '"totalMaxCredits":[0-9]*' | cut -d: -f2); [ -n "$Qt" ] && [ "$Qt" -le $((G*CAP)) ] || { echo "$K 견적 이상 $Qt (한도 $((G*CAP)))"; exit 1; }
  $X node confirm --project-id $P --node-id $N --credit-ceiling $Qt --format json > $D/confirm_$K.json 2>&1
  TK=$(grep -o '"creditConfirmationToken":"[^"]*"' $D/confirm_$K.json | cut -d'"' -f4); [ -n "$TK" ] || { echo "$K 확인 실패"; exit 1; }
  $X node run --project-id $P --node-id $N --credit-token "$TK" --format json > $D/run_$K.json 2>&1
  SUB=$(grep -o '"submitId":"[^"]*"' $D/run_$K.json | cut -d'"' -f4); RS=$(grep -o '"resourceId":"[^"]*"' $D/run_$K.json | head -1 | cut -d'"' -f4)
  echo "$K 시작 node=$N quote=$Qt submit=$SUB" | tee $D/ids_$K.txt
  $X operation wait $SUB --project-id $P --timeout 40m --format json > $D/wait_$K.json 2>&1
  O=Art/Video/A_1211/gen/$K
  $X resource download $RS --project-id $P --output "$(cygpath -w "$O.mp4")" --format json > /dev/null 2>&1
  [ -s "$O.mp4" ] || { echo "$K 받기 실패 $(grep -o '"state":"[^"]*"' $D/wait_$K.json | tail -1)"; exit 1; }
  ffmpeg -v error -y -i "$O.mp4" -an -vf "scale=854:480,delogo=x=5:y=5:w=32:h=25,fps=24" -c:v libx264 -crf 16 -pix_fmt yuv420p "${O}_24c.mp4" && echo "$K 받음 $(ffprobe -v error -count_frames -select_streams v -show_entries stream=nb_read_frames -of csv=p=0 "${O}_24c.mp4") 프레임 quote=$Qt"
  $X auth account --format json 2>&1 | grep -o '"available":"[^"]*"' | head -1; }
# join <원래 재생 영상> <시작 프레임 오프셋> <프레임 수> <새 영상> <t0초> <t1초> <결과>: 재생 구간 중 t0~t1을 새 영상으로 바꿔 끼운 미리보기
join(){ $PY - "$@" <<'PYE'
import sys, subprocess
S, off, n, Gf, t0, t1, out = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), sys.argv[4], float(sys.argv[5]), float(sys.argv[6]), sys.argv[7]
nf = lambda f: int(subprocess.run(["ffprobe","-v","error","-count_frames","-select_streams","v","-show_entries","stream=nb_read_frames","-of","csv=p=0",f],capture_output=True,text=True).stdout.strip())
a, b = round(t0*24), min(round(t1*24), n); g = nf(Gf); m = b - a
fc = (f"[0:v]fps=24,trim=start_frame={off}:end_frame={off+n},setpts=PTS-STARTPTS,scale=854:480,setsar=1,split=2[s0][s1];[s0]trim=end_frame={a},setpts=PTS-STARTPTS[x];"
      f"[1:v]scale=854:480,setsar=1,fps=24,setpts=PTS*{m}/{g},fps=24,trim=end_frame={m},setpts=PTS-STARTPTS[y];"
      f"[s1]trim=start_frame={b},setpts=PTS-STARTPTS[z];[x][y][z]concat=n=3:v=1[v]")
subprocess.run(["ffmpeg","-v","error","-y","-i",S,"-i",Gf,"-filter_complex",fc,"-map","[v]","-c:v","libx264","-crf","16","-pix_fmt","yuv420p",out],check=True)
print("joined", n, "->", nf(out), "gen", g, "into", a, b)
PYE
}
