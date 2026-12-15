# 12/15 차에 타는 영상 (K3-1c) 2.5~9.5초: 팔 · 다리 숨긴 새 렌더 + 시작 그림(재생 2.5초) → m2v 7초 draft (견적 약 182, 한도 224). 승인 뒤에만 실행.
source /d/Projects/ADHD/ADHD/Art/Video/A_1211/render/fix1215/_common.sh
V=$(up $F/K3-1c/render_v2/K3-1c_2.5to9.5.mp4); ST=$(up $F/K3-1c/start_K3-1c_2.5s.png); S=$(up Art/Concept/mart_tone/mart_tone_style_card.png); H=$(up Art/Concept/characters/CHR_hero_hands_sheet_nophone.png)
for x in $V $ST $S $H; do [ "$x" = FAIL ] && { echo "K3-1c 올리기 실패"; exit 1; }; done
sed -e "s/{{VID}}/{{res:$V}}/g" -e "s/{{START}}/{{res:$ST}}/g" -e "s/{{STYLE}}/{{res:$S}}/g" -e "s/{{HANDS}}/{{res:$H}}/g" $F/K3-1c/prompt_K3-1c_m2v.tpl.txt > $D/prompt_K3-1c_m2v1215.txt
gen K3-1c_m2v1215 m2v 7 32 $D/prompt_K3-1c_m2v1215.txt $V $ST $S $H
join Art/Video/A_1211/gen/K3-1c_sd25_v1.mp4 0 324 Art/Video/A_1211/gen/K3-1c_m2v1215_24c.mp4 2.5 9.5 Art/Video/A_1211/gen/K3-1c_m2v1215_joined.mp4
