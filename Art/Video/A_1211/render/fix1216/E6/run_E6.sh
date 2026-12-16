# 12/16 접시 → 마시멜로 (E6-1+E6-2, 음료 판 같은 영상): 빈 의자 · 상자 뚜껑 위 접시 더미 + 마시멜로 봉지 렌더 → m2v 7초 draft (견적 약 182, 한도 224)
source /d/Projects/ADHD/ADHD/Art/Video/A_1211/render/fix1215/_common.sh
G6=Art/Video/A_1211/render/fix1216/E6; CH=Art/Concept/characters
V=$(up $G6/render/E6_base_168.mp4); L=$(up $G6/look_E6_clean.png); S=$(up Art/Concept/camp_tone/camp_tone_style_card.png); H=$(up $CH/CHR_hero_hands_sheet_nophone.png); MS=$(up $CH/CHR_friend_sheet.png); FC=$(up $CH/CHR_friend_c_sheet.png)
for x in $V $L $S $H $MS $FC; do [ "$x" = FAIL ] && { echo "E6 올리기 실패"; exit 1; }; done
sed -e "s/{{VID}}/{{res:$V}}/g" -e "s/{{LOOK}}/{{res:$L}}/g" -e "s/{{STYLE}}/{{res:$S}}/g" -e "s/{{HANDS}}/{{res:$H}}/g" -e "s/{{MINSU}}/{{res:$MS}}/g" -e "s/{{FRIEND_C}}/{{res:$FC}}/g" $G6/prompt_E6-12_m2v.tpl.txt > $D/prompt_E6-12_m2v1216.txt
gen E6-12_m2v1216 m2v 7 32 $D/prompt_E6-12_m2v1216.txt $V $L $S $H $MS $FC
