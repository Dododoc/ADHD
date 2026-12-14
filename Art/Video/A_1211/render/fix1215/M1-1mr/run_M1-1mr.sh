# 12/15 메모 폰 내리고 정육 코너 보는 영상 (M1-1mr): 처음·끝 그림 4초 draft (견적 약 52, 한도 56) → 재생 1.0~3.5초 자리에 끼움. 승인 뒤에만 실행.
# 먼저 ChatGPT 카드 3(꼭) · 4(권장)로 _clean.png 저장. 카드 4를 안 했으면 원본 처음 그림을 씀
source /d/Projects/ADHD/ADHD/Art/Video/A_1211/render/fix1215/_common.sh
S1=$F/M1-1mr/first_M1-1mr_1.0s_clean.png; [ -s $S1 ] || S1=$F/M1-1mr/first_M1-1mr_1.0s.png
A=$(up $S1); B=$(up $F/M1-1mr/last_M1-1mr_3.5s_clean.png)
[ "$A" = FAIL -o "$B" = FAIL ] && { echo "M1-1mr 그림 없음/올리기 실패"; exit 1; }
sed -n '/^Prompt:/,$p' $F/M1-1mr/prompt_M1-1mr_pf.txt | tail -n +2 > $D/prompt_M1-1mr_pf1215.txt
gen M1-1mr_pf1215 first_last_frame 4 14 $D/prompt_M1-1mr_pf1215.txt $A $B
join Art/Video/A_1211/gen/M1-1mr_dm25draft_n5_24.mp4 0 84 Art/Video/A_1211/gen/M1-1mr_pf1215_24c.mp4 1.0 3.5 Art/Video/A_1211/gen/M1-1mr_pf1215_joined.mp4
