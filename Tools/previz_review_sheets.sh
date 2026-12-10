#!/bin/sh
# 컷마다 8장을 4x2 한 장으로 묶고(sheet_<컷>.png), 컷 이름을 위에 적는다. 낱장은 지운다.
#   sh Tools/previz_review_sheets.sh mart
set -e
T="$(cd "$(dirname "$0")" && pwd)"
PY=/c/Users/rlarj/AppData/Local/Programs/Python/Python313/python.exe
cd "$T/../Art/Video/previz/review/$1"
for f in *_0.png; do
  c="${f%_0.png}"
  [ -f "${c}_7.png" ] || continue
  "$PY" "$T/contact_sheet.py" --strip "sheet_${c}.png" 4 "$c" "${c}_0.png" "${c}_1.png" "${c}_2.png" "${c}_3.png" "${c}_4.png" "${c}_5.png" "${c}_6.png" "${c}_7.png"
  rm -f "${c}"_[0-7].png
done
ls sheet_*.png | wc -l
