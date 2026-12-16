# 12/16 테이블 친구 "아까 부탁한 건?" (E1-1 · E1-1d 같은 영상): 기둥 렌더(옆 가족 · 팔 숨김, 위로 5도) → m2v 4초 draft (견적 약 104, 한도 128)
source /d/Projects/ADHD/ADHD/Art/Video/A_1211/render/fix1215/_common.sh
G6=Art/Video/A_1211/render/fix1216/E1-1; CH=Art/Concept/characters
V=$(up $G6/render/E1-1_base_96.mp4); L=$(up $G6/look_E1_clean.png); S=$(up Art/Concept/camp_tone/camp_tone_style_card.png); FB=$(up $CH/CHR_friend_b_sheet.png); MS=$(up $CH/CHR_friend_sheet.png); FC=$(up $CH/CHR_friend_c_sheet.png)
for x in $V $L $S $FB $MS $FC; do [ "$x" = FAIL ] && { echo "E1-1 올리기 실패"; exit 1; }; done
sed -e "s/{{VID}}/{{res:$V}}/g" -e "s/{{LOOK}}/{{res:$L}}/g" -e "s/{{STYLE}}/{{res:$S}}/g" -e "s/{{FRIEND_B}}/{{res:$FB}}/g" -e "s/{{MINSU}}/{{res:$MS}}/g" -e "s/{{FRIEND_C}}/{{res:$FC}}/g" $G6/prompt_E1-1_m2v.tpl.txt > $D/prompt_E1-1_m2v1216.txt
gen E1-1_m2v1216 m2v 4 32 $D/prompt_E1-1_m2v1216.txt $V $L $S $FB $MS $FC
