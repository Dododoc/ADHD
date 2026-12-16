"""thoughts.json → 점검 페이지(index.html, 장면 그림 + 생각) + Docs/UPPER_THOUGHTS_ALL_1216.md (12/16 밤)"""
import json, os, subprocess, html
R = "D:/Projects/ADHD/ADHD"; H = os.path.join(R, "Art/Review/thoughts_1216"); os.makedirs(H + "/img", exist_ok=True)
D = json.load(open(H + "/thoughts.json", encoding="utf-8"))
def t0(t): return float(str(t).split("·")[0].strip())
md = ["# 위 화면 생각 문구 전체 (12/16 밤 초안, 승인 전)", "",
      "갈림길(고르는 장면)을 뺀 모든 장면에 주인공 속생각이 뜨도록 짰어요. 그림과 같이 보려면 `Art/Review/thoughts_1216/index.html`.", "",
      "- 말하는 사람: 주인공, 20대 남자, ADHD, 약을 안 먹고 나온 날. 다정하고 잘 끌려감. 들뜸 → 딴 데 끌림 → 급함 → 미안함.",
      "- 쓰는 법은 `Docs/UPPER_THOUGHTS_1216.md` 1장과 같아요: 이름표 · 설명 말고 속말, 반말 혼잣말, 짧게, 지시어, 자기에게 하는 말.",
      "- 자리: 아래 영상이 가운데라 위 · 아래 · 왼쪽 · 오른쪽을 다 써요. 시간 · 걱정 · 다짐은 위, 지금 보는 것에 대한 반응은 아래, 눈이 가는 물건 · 사람이 한쪽에 있으면 그쪽.",
      "- 상태: **바꿈** = 있던 글을 바꿈, **새로** = 새로 넣을 것, 있음 = 지금 들어가 있음(같이 점검), **옮김** = 글은 그대로 초만 바꿈.",
      "- 고칠 때는 번호로 말해 주세요 (예: \"23번 바꿔\", \"40번 빼\").", ""]
rows_html = []; n = 0
for s in D["sections"]:
    md += [f"## {s['name']}", "", "| 번호 | 장면 | 컷 | 초 | 생각 | 자리 | 상태 |", "|---|---|---|---|---|---|---|"]
    rows_html.append(f"<h2>{html.escape(s['name'])}</h2>")
    for r in s["rows"]:
        n += 1; c = r["cuts"][0]; img = f"img/{n:03d}.jpg"
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-ss", f"{t0(r['t']):.2f}", "-i", f"{R}/Art/Video/play/{c}.mp4", "-frames:v", "1", "-vf", "scale=360:-2", "-q:v", "4", f"{H}/{img}"])
        st = r["state"] + (" · 결과로 나올 때만" if r.get("only_result") else "") + (" · 꼭 읽힘" if r.get("must") else "") + (" · 앞 생각 이어받음" if r.get("chain") else "") + (f" · 전: {r['text_before']}" if r.get("text_before") else "")
        mst = f"**{r['state']}**" if r["state"] != "있음" else "있음"
        md.append(f"| {n} | {r['what']} | {' · '.join(r['cuts'])} | {r['t']} | {r['text']} | {r['pos']} | {mst}{' · 결과로 나올 때만' if r.get('only_result') else ''}{' · **꼭 읽힘**' if r.get('must') else ''}{' · 이어받음' if r.get('chain') else ''}{(' · 전: ' + r['text_before']) if r.get('text_before') else ''} |")
        cls = ("new" if r["state"] != "있음" else "old") + (" must" if r.get("must") else "")
        rows_html.append(f"<div class='row {cls}'><div class='n'>{n}</div><img src='{img}'><div class='t'><div class='th'>{html.escape(r['text']).replace(' / ', '<br>')}</div>"
                         f"<div class='m'>{html.escape(r['what'])}<br>{html.escape(' · '.join(r['cuts']))} · {r['t']}초 · 자리 {r['pos']} · <b>{html.escape(st)}</b></div></div></div>")
    md.append("")
md += ["## 빼는 장면 (갈림길)", ""] + [f"- {x}" for x in D["빼는 장면 (분기)"]] + [""]
new = sum(1 for s in D["sections"] for r in s["rows"] if r["state"] != "있음")
md.insert(2, f"모두 {n}줄: 새로 · 옮김 {new}줄, 있음 {n - new}줄.\n")
open(f"{R}/Docs/UPPER_THOUGHTS_ALL_1216.md", "w", encoding="utf-8").write("\n".join(md))
css = ("body{background:#111;color:#ddd;font-family:'Malgun Gothic',sans-serif;margin:24px}h2{color:#fc6;margin-top:36px}"
       ".row{display:flex;gap:16px;align-items:center;margin:10px 0;padding:8px;border-radius:8px;background:#1b1b1b}.row.new{background:#23263a}.row.must{border-left:6px solid #f96}"
       ".n{width:40px;font-size:20px;color:#888;text-align:right}.row img{width:360px;border-radius:4px}.th{font-size:26px;color:#fff;line-height:1.35}.m{font-size:14px;color:#aaa;margin-top:6px}")
open(f"{H}/index.html", "w", encoding="utf-8").write(f"<!doctype html><meta charset='utf-8'><title>생각 문구 점검 12/16</title><style>{css}</style>"
    f"<h1>위 화면 생각 문구 — 모두 {n}줄 (파란 줄 = 새로 · 옮김 {new}줄)</h1><p>그림 = 그 생각이 뜨는 순간의 아래 영상. 고칠 것은 번호로 알려 주세요.</p>" + "".join(rows_html))
print(n, new)
