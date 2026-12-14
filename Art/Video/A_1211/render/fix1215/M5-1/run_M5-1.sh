# 12/15 장난감 코너로 카트를 미는 영상 (M5-1) 7~14초: 기둥 숨긴 새 렌더 + 시작 그림(ChatGPT 카드 5로 기둥 지움) → m2v 7초 draft (견적 약 182, 한도 224). 승인 뒤에만 실행.
source /d/Projects/ADHD/ADHD/Art/Video/A_1211/render/fix1215/_common.sh
V=$(up $F/M5-1/render/M5-1_7to14.mp4); ST=$(up $F/M5-1/start_M5-1_7.0s_clean.png); S=$(up Art/Concept/mart_tone/mart_tone_style_card.png); H=$(up Art/Concept/characters/CHR_hero_hands_sheet_nophone.png)
for x in $V $ST $S $H; do [ "$x" = FAIL ] && { echo "M5-1 올리기 실패 (start_..._clean.png 저장했는지 확인)"; exit 1; }; done
sed -e "s/{{VID}}/{{res:$V}}/g" -e "s/{{START}}/{{res:$ST}}/g" -e "s/{{STYLE}}/{{res:$S}}/g" -e "s/{{HANDS}}/{{res:$H}}/g" $F/M5-1/prompt_M5-1_m2v.tpl.txt > $D/prompt_M5-1_m2v1215.txt
gen M5-1_m2v1215 m2v 7 32 $D/prompt_M5-1_m2v1215.txt $V $ST $S $H
join Art/Video/A_1211/gen/M5-1_dm25draft_b2_24.mp4 0 336 Art/Video/A_1211/gen/M5-1_m2v1215_24c.mp4 7.0 14.0 Art/Video/A_1211/gen/M5-1_m2v1215_joined.mp4
