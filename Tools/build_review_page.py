# -*- coding: utf-8 -*-
"""빠른 검토 페이지를 만든다 (12/15). 1,512 경로를 다 보지 않고 이음새 · 컷 · 경로를 브라우저에서 빨리 보고 한국어 메모.

  python Tools/build_review_page.py
  → Art/Review/review/review.html (더블클릭으로 열림, 서버 없음, 영상은 ../../Video/play/)

경로 규칙은 Tools/sound_timeline_template.html의 buildRoute를 복사해 씀 (그 파일은 건드리지 않음).
템플릿: Tools/review_page_template.html
"""
import json, os, subprocess

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
P = lambda *a: os.path.join(ROOT, *a)
OUT = P("Art", "Review", "review", "review.html")
FFPROBE = os.environ.get("FFPROBE") or "ffprobe"


def probe(path):
    try:
        out = subprocess.run([FFPROBE, "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", path],
                             capture_output=True, text=True, timeout=30)
        return round(float(out.stdout.strip()), 2)
    except Exception:
        return None


def main():
    flow = json.load(open(P("Assets", "_Project", "Data", "flow.json"), encoding="utf-8"))
    keep = ["tutorial", "sequences", "mart", "camp", "ending_rule", "endings", "flowing", "lines", "cue_before", "hub_start"]
    F = {k: flow[k] for k in keep if k in flow}
    F["diary"] = {k: v for k, v in flow["diary"].items() if k != "zoom"}
    dur = {}
    play = P("Art", "Video", "play")
    for n in sorted(os.listdir(play)):
        if n.endswith(".mp4"):
            d = probe(os.path.join(play, n))
            if d:
                dur[n[:-4]] = d
    # 12/15: Unity 녹화 클립 (Tools/review_rec.py cut이 만든 rec/index.json). 있으면 페이지가 그것을 먼저 씀
    ri = P("Art", "Review", "review", "rec", "index.json")
    rec = json.load(open(ri, encoding="utf-8")) if os.path.exists(ri) else {"cut": {}, "seam": {}}
    rec = {"cut": rec.get("cut", {}), "seam": rec.get("seam", {})}
    tpl = open(P("Tools", "review_page_template.html"), encoding="utf-8").read()
    page = tpl.replace("__FLOW__", json.dumps(F, ensure_ascii=False)).replace("__DUR__", json.dumps(dur)).replace("__VBASE__", "../../Video/play/").replace("__REC__", json.dumps(rec, ensure_ascii=False))
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    open(OUT, "w", encoding="utf-8").write(page)
    print(f"영상 {len(dur)}개 · Unity 녹화 컷 {len(rec['cut'])} · 이음새 {len(rec['seam'])} → {os.path.relpath(OUT, ROOT)}")


if __name__ == "__main__":
    main()
