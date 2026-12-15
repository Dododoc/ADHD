# 12/15 M5-1 · K3-1c 다시 렌더 (이 PC, 약 10분씩). 결과 fix1215/<컷>/render/<컷>_*.mp4
set -u; cd /d/Projects/ADHD/ADHD/Art/Video/A_1211/render
B=/d/Blender/blender.exe; H=$(cygpath -aw fix1215/hide_1215.py); P=$(cygpath -aw ../check/fix1212/prev_cuts.py)
export HIDE_ARMS=1
HIDE_ROOTS=CHR_shopper_toy $B -b fix1212/ramen_nostaff_1214/mart_previz_render.blend --python "$H" --python "$P" -- "$(cygpath -aw fix1215/M5-1/cuts_M5-1.json)" "$(cygpath -aw fix1215/M5-1/render)" 100 M5-1_7to14 > fix1215/M5-1/render.log 2>&1
HIDE_ROOTS=CHR_friend_b,CHR_friend_c,VAR_legin $B -b fix1212/camp_pillar_1215/camp_previz_render.blend --python "$H" --python "$P" -- "$(cygpath -aw fix1215/K3-1c/cuts_K3-1c.json)" "$(cygpath -aw fix1215/K3-1c/render)" 100 K3-1c_2.5to9.5 > fix1215/K3-1c/render.log 2>&1
grep -h "HIDE_\|PREV_OK" fix1215/*/render.log
