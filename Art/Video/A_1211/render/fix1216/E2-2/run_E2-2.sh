# 12/16 두리번 (E2-2): 두리번 카메라 렌더(팔 · 옆 가족 숨김, 끝 1초 멈춤) + 시작 그림(재생 E2-1 끝) → m2v 4초 draft (견적 약 104, 한도 128)
source /d/Projects/ADHD/ADHD/Art/Video/A_1211/render/fix1215/_common.sh
G6=Art/Video/A_1211/render/fix1216/E2-2; CH=Art/Concept/characters; C=${1:-E2-2}; ST=${2:-E2-1}; PT=${3:-$G6/prompt_E2-2_m2v.tpl.txt}
V=$(up $G6/render/${C}_base_96.mp4); SI=$(up $G6/start_from_${ST}_end.png); S=$(up Art/Concept/camp_tone/camp_tone_style_card.png); FB=$(up $CH/CHR_friend_b_sheet.png); MS=$(up $CH/CHR_friend_sheet.png); FC=$(up $CH/CHR_friend_c_sheet.png)
for x in $V $SI $S $FB $MS $FC; do [ "$x" = FAIL ] && { echo "$C 올리기 실패"; exit 1; }; done
sed -e "s/{{VID}}/{{res:$V}}/g" -e "s/{{START}}/{{res:$SI}}/g" -e "s/{{STYLE}}/{{res:$S}}/g" -e "s/{{FRIEND_B}}/{{res:$FB}}/g" -e "s/{{MINSU}}/{{res:$MS}}/g" -e "s/{{FRIEND_C}}/{{res:$FC}}/g" $PT > $D/prompt_${C}_m2v1216.txt
gen ${C}_m2v1216 m2v 4 32 $D/prompt_${C}_m2v1216.txt $V $SI $S $FB $MS $FC
