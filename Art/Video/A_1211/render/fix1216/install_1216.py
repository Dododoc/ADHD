"""12/16 엔딩 다시 뽑기 설치 (되돌릴 수 있게).
  python install_1216.py set <컷> <파일> <from> <frames> <메모>   → play_sources.json cuts[컷]을 바꾸고, 바꾸기 전 값(cuts · units)을 revert_1216.json에 남김
  python install_1216.py revert [컷 ...]                          → revert_1216.json에 남긴 대로 cuts[컷]을 되돌림 (예전에 cuts에 없었으면 지움 → units가 다시 씀)
그 뒤 python Tools/build_play.py"""
import json, os, sys
ROOT = "D:/Projects/ADHD/ADHD"; MANI = ROOT + "/Art/Video/play_sources.json"; REV = os.path.join(os.path.dirname(os.path.abspath(__file__)), "revert_1216.json")
m = json.load(open(MANI, encoding="utf-8")); rev = json.load(open(REV, encoding="utf-8")) if os.path.exists(REV) else {}
def save():
    json.dump(m, open(MANI, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    json.dump(rev, open(REV, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
if sys.argv[1] == "set":
    cut, f, a, n, note = sys.argv[2], sys.argv[3], int(sys.argv[4]), int(sys.argv[5]), sys.argv[6]
    if cut not in rev: rev[cut] = {"cuts": m["cuts"].get(cut)}
    prev = rev[cut]["cuts"]; prev_txt = f"cuts {prev['file']} from {prev.get('from', 0)} frames {prev.get('frames')}" if prev else "cuts 없음 → units " + "; ".join(f"{k} = {v['file']}" for k, v in m["units"].items() if cut in k.split("+"))
    m["cuts"][cut] = {"file": f, "from": a, "frames": n, "note": f"{note} | 이전: {prev_txt} (되돌리기: python Art/Video/A_1211/render/fix1216/install_1216.py revert {cut})"}
    save(); print("set", cut, f, a, n)
elif sys.argv[1] == "revert":
    for cut in (sys.argv[2:] or list(rev)):
        if cut not in rev: continue
        if rev[cut]["cuts"] is None: m["cuts"].pop(cut, None)
        else: m["cuts"][cut] = rev[cut]["cuts"]
        print("revert", cut)
    save()
