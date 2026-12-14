"""모든 경로를 컷 썸네일 + 생각 · 대사로 펼친 이야기 점검 페이지 (12/14).

  python Tools/story_review.py   → Art/Video/A_1211/check/story_1214/index.html
재생 폴더(Art/Video/play) 기준. 컷마다 처음 · 가운데 · 끝 프레임, 종류(gen · 정지 그림 · render), 길이, 설명(VIDEO_SPEC), 위 화면 생각 · 친구 대사.
"""
import json, os, re, subprocess, sys, html

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "Tools"))
from flow_routes import routes, flow  # noqa: E402

PLAY = os.path.join(ROOT, "Art", "Video", "play")
OUT = os.path.join(ROOT, "Art", "Video", "A_1211", "check", "story_1214")
TH = os.path.join(OUT, "th")


def sources():
    out = {}
    for line in open(os.path.join(PLAY, "_sources.txt"), encoding="utf-8"):
        p = line.rstrip("\n").split("\t")
        if len(p) >= 2 and p[0] and p[0] != "컷": out[p[0]] = (p[1], p[2] if len(p) > 2 else "")
    return out


def spec_desc():
    d, cur = {}, None
    for line in open(os.path.join(ROOT, "Docs", "VIDEO_SPEC.md"), encoding="utf-8"):
        m = re.match(r"^### (\S+)", line)
        if m: cur = m.group(1); continue
        if cur and line.strip() and not line.startswith(("|", "!", "-", "`")):
            d.setdefault(cur, line.strip()); cur = None
    return d


def dur(f):
    r = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", f], capture_output=True, text=True)
    try: return float(r.stdout.strip())
    except ValueError: return 0.0


def thumbs(cut):
    f = os.path.join(PLAY, cut + ".mp4")
    if not os.path.exists(f): return None, 0
    d = dur(f); names = []
    for k, t in enumerate((0.04, 0.5, 0.96)):
        o = os.path.join(TH, f"{cut}_{k}.jpg"); names.append(f"th/{cut}_{k}.jpg")
        if not os.path.exists(o) or os.path.getmtime(o) < os.path.getmtime(f):
            subprocess.run(["ffmpeg", "-v", "error", "-y", "-ss", f"{max(0, d * t - 0.02):.2f}", "-i", f, "-frames:v", "1", "-vf", "scale=240:-1", "-q:v", "4", o])
    return names, d


def texts(F, cut):
    out = []
    fl = F["flowing"].get(cut)
    for x in (fl if isinstance(fl, list) else [fl] if fl else []): out.append(("생각", x["text"], x.get("at")))
    for x in F["lines"].get(cut, []): out.append((x.get("who", "대사"), x["text"], x.get("at")))
    return out


def main():
    os.makedirs(TH, exist_ok=True)
    F = flow(); S = sources(); D = spec_desc(); cache = {}

    def clip(cut):
        if cut not in cache: cache[cut] = thumbs(cut)
        names, d = cache[cut]; kind, src = S.get(cut, ("없음", ""))
        still = "still_phone" in src
        tag = "정지 그림" if still else {"gen": "영상", "render": "렌더 그대로", "keep": "손으로 만든 영상", "conti": "콘티"}.get(kind, kind)
        bad = " bad" if kind in ("render", "conti", "없음") else (" still" if still else "")
        imgs = "".join(f'<img src="{n}" loading="lazy">' for n in (names or []))
        tx = "".join(f'<div class="tx"><b>{html.escape(w)}</b> {html.escape(t)}{f" <i>({a:.0%})</i>" if isinstance(a, (int, float)) else ""}</div>' for w, t, a in texts(F, cut))
        return (f'<div class="clip{bad}"><div class="h"><b>{cut}</b> <span>{tag} · {d:.1f}초</span></div><div class="im">{imgs}</div>'
                f'<div class="d">{html.escape(D.get(cut, ""))}</div>{tx}</div>')

    def think(t): return f'<div class="think">💭 {html.escape(t)}</div>'

    sec = []
    sec.append(("오프닝", [("오프닝 (차 안 → 주차장 → 마트 입구)", [("c", c) for c in F["sequences"]["opening"]])]))
    rows = []
    for r in routes("mart"):
        ini, tail = r["label"].split(": ", 1)[1].split(" → ")
        items = [("c", c) for c in r["cuts"][:1]] + [("t", ini)] + [("c", c) for c in r["cuts"][1:r["split"]]] + [("t", tail)] + [("c", c) for c in r["cuts"][r["split"]:]]
        rows.append((r["key"], items))
    sec.append(("마트 경로", rows))
    sec.append(("캠핑장으로", [("마트 → 차 → 캠핑장", [("c", c) for c in F["sequences"]["to_camp"]])]))
    rows = []
    for r in routes("camp"):
        ini, tail = r["label"].split(": ", 1)[1].split(" → ")
        tk = r["key"].split("-", 1)[1]
        burnt = F["camp"]["tails"][tk].get("burnt") or F["sequences"]["burnt"]
        items = [("c", c) for c in r["cuts"][:1]] + [("t", ini)] + [("c", c) for c in r["cuts"][1:r["split"]]] + [("t", tail)] + [("c", c) for c in r["cuts"][r["split"]:]]
        items += [("t", "— 탄 고기 —")] + [("c", c) for c in burnt]
        res = F["camp"]["tails"][tk]["result"]
        rows.append((f'{r["key"]} (결과 {res} {F["camp"]["results"][res]["name"]} · {F["camp"]["results"][res]["family"]})', items))
    sec.append(("캠핑 경로 (+ 탄 고기)", rows))
    rows = []
    for e, v in F["endings"].items():
        rows.append((f"{e} {v['name']}", [("c", c) for c in v["clips"]]))
        for k, cl in v.items():
            if k not in ("name", "clips") and isinstance(cl, list): rows.append((f"{e} {v['name']} ({k})", [("c", c) for c in cl]))
    sec.append(("엔딩", rows))

    body = []
    for title, rs in sec:
        body.append(f'<h2>{title} <small>({len(rs)})</small></h2>')
        for name, items in rs:
            body.append(f'<section><h3>{html.escape(name)}</h3><div class="row">' + "".join(clip(x) if k == "c" else think(x) for k, x in items) + "</div></section>")
    css = """body{margin:0;background:#15181f;color:#e8eaf0;font:14px/1.45 "Pretendard","Malgun Gothic",sans-serif}main{padding:16px}
h2{margin:28px 0 6px;font-size:20px}h3{margin:14px 0 4px;font-size:14px;color:#f0b37e}.row{display:flex;gap:6px;overflow-x:auto;padding-bottom:6px;align-items:stretch}
.clip{flex:0 0 auto;width:372px;background:#1f2430;border:1px solid #2e3747;border-radius:6px;padding:5px}.clip.bad{border-color:#e0533d;background:#3a2020}.clip.still{border-color:#c8a23a}
.h span{color:#9aa3b5;font-size:12px}.im{display:flex;gap:2px}.im img{width:122px;height:69px;object-fit:cover;border-radius:2px}.d{color:#b7bfcd;font-size:12px;margin-top:3px}
.tx{font-size:12.5px;margin-top:2px;color:#ffe7a8}.tx b{color:#8fd3ff}.tx i{color:#7d8696}.think{flex:0 0 auto;width:150px;align-self:center;background:#2b3142;border-radius:8px;padding:8px;color:#d9c8ff}
.legend span{display:inline-block;padding:1px 8px;border-radius:4px;margin-right:6px}"""
    lead = ('<h1>이야기 점검 — 모든 경로 (재생 폴더 기준, 12/14)</h1><p class="legend">컷마다 처음 · 가운데 · 끝 장면. '
            '<span style="border:1px solid #e0533d">빨강 = 렌더 그대로 · 콘티</span><span style="border:1px solid #c8a23a">노랑 = 정지 그림 + 흔들림</span>'
            '💭 = 위 화면 생각(허브에서 고름), 파랑 글씨 = 컷 중 뜨는 생각 · 대사(괄호 = 컷 안 위치)</p>')
    open(os.path.join(OUT, "index.html"), "w", encoding="utf-8").write(
        f'<!doctype html><html lang="ko"><head><meta charset="utf-8"><title>이야기 점검 12/14</title><style>{css}</style></head><body><main>{lead}{"".join(body)}</main></body></html>')
    print("cuts", len(cache), "→", os.path.join(OUT, "index.html"))


if __name__ == "__main__":
    main()
