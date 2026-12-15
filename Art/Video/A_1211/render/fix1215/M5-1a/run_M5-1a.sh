# 12/15 장난감 코너로 카트를 미는 영상 앞부분 0~7초 (M5-1): 시식대 · 장난감 섬 쪽 기둥 3개 숨긴 렌더 + 시작 그림(카드 6) + 끝 참고(새 7~14초의 첫 프레임) → m2v 7초 draft (견적 약 182, 한도 224). 승인 뒤에만 실행.
source /d/Projects/ADHD/ADHD/Art/Video/A_1211/render/fix1215/_common.sh
V=$(up $F/M5-1a/render/M5-1_0to7.mp4); ST=$(up $F/M5-1a/start_M5-1a_0.0s_clean.png); EN=$(up $F/M5-1a/end_ref_M5-1a_7.0s.png); S=$(up Art/Concept/mart_tone/mart_tone_style_card.png); H=$(up Art/Concept/characters/CHR_hero_hands_sheet_nophone.png)
for x in $V $ST $EN $S $H; do [ "$x" = FAIL ] && { echo "M5-1a 올리기 실패 (start_..._clean.png 저장했는지 확인)"; exit 1; }; done
sed -e "s/{{VID}}/{{res:$V}}/g" -e "s/{{START}}/{{res:$ST}}/g" -e "s/{{END}}/{{res:$EN}}/g" -e "s/{{STYLE}}/{{res:$S}}/g" -e "s/{{HANDS}}/{{res:$H}}/g" $F/M5-1a/prompt_M5-1a_m2v.tpl.txt > $D/prompt_M5-1a_m2v1215.txt
gen M5-1a_m2v1215 m2v 7 32 $D/prompt_M5-1a_m2v1215.txt $V $ST $EN $S $H
# 지금 재생 영상(앞 0~7초 옛것 + 뒤 7~14초 새것)의 0~7초를 바꿔 끼움
join Art/Video/A_1211/gen/M5-1_m2v1215_joined.mp4 0 336 Art/Video/A_1211/gen/M5-1a_m2v1215_24c.mp4 0.0 7.0 Art/Video/A_1211/gen/M5-1_full1215_joined.mp4
