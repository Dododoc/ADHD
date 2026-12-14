# 12/15 저녁 뒤 바닥을 보는 영상 (E6-3): 처음·끝 그림 4초 draft (견적 약 52, 한도 56). 승인 뒤에만 실행.
# 먼저 ChatGPT 카드 1 · 2로 _clean.png 두 장을 저장해야 함
source /d/Projects/ADHD/ADHD/Art/Video/A_1211/render/fix1215/_common.sh
A=$(up $F/E6-3/first_E6-3_0.0s_clean.png); B=$(up $F/E6-3/last_E6-3_3.0s_clean.png)
[ "$A" = FAIL -o "$B" = FAIL ] && { echo "E6-3 _clean 그림 없음/올리기 실패"; exit 1; }
sed -n '/^Prompt:/,$p' $F/E6-3/prompt_E6-3_pf.txt | tail -n +2 > $D/prompt_E6-3_pf1215.txt
gen E6-3_pf1215 first_last_frame 4 14 $D/prompt_E6-3_pf1215.txt $A $B
# 재생은 3초(72프레임) 자리 → 4초 결과를 그대로 쓰거나 72프레임으로 맞춤은 받은 뒤 결정 (_sources.txt는 승인 뒤 고침)
