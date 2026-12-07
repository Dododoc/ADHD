"""다시 만들 그림만 모은 쪽: 프롬프트 복사 단추 + 붙일 그림을 순서대로 보여 준다.

사용: python Tools/build_regen_page.py <이름> <제목> <번호,번호,...> [편집 md 파일] [먼저 할 편집 md 파일]
예:   python Tools/build_regen_page.py regen_meat_label "고기 상표 통일" M05,M15,M16,M14,M17,M08
출력: Art/Renders/keyframes/<이름>.html  (프롬프트는 manifest.json에서 가져온다)
편집 md: '## 번호 · 제목' 아래에 '첨부: ...' 줄과 ``` 프롬프트 ``` 가 있는 글. 새로 뽑지 않고 편집만 하는 그림용.
         결과를 다른 이름으로 저장해야 하면 '저장: `경로.png`' 줄을 더한다 (없으면 첫째 첨부 그림에 덮어씀).
"""
import html, io, json, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
KF = os.path.join(ROOT, "Art", "Renders", "keyframes")
name, title, nos = sys.argv[1], sys.argv[2], [n for n in sys.argv[3].split(",") if n]
edits = sys.argv[4] if len(sys.argv) > 4 else None
first = sys.argv[5] if len(sys.argv) > 5 else None
E = html.escape
m = {f["no"]: f for f in json.load(io.open(os.path.join(KF, "manifest.json"), encoding="utf-8"))["frames"]}
rel = lambda p: os.path.relpath(os.path.join(ROOT, p), KF).replace("\\", "/")
ROLE = ["회색 렌더", "색 콘티", "허브 M01 (스타일 기준)", "같은 샷의 앞 그림"]

CSS = """
:root{--bg:#f6f5f2;--card:#fff;--ink:#1d2433;--sub:#5d6677;--line:#dcdad3;--acc:#c8621e;--code:#f0eee8}
@media (prefers-color-scheme:dark){:root{--bg:#141922;--card:#1c2330;--ink:#e8eaf0;--sub:#9aa3b5;--line:#2e3747;--acc:#f0935a;--code:#111620}}
*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--ink);font:16px/1.6 "Pretendard","Malgun Gothic",system-ui,sans-serif}
main{max-width:1100px;margin:0 auto;padding:24px 16px 80px}h1{font-size:26px;margin:0 0 4px}h2{font-size:20px;margin:0 0 6px}
p.lead{color:var(--sub);margin:0 0 20px}.job{background:var(--card);border:1px solid var(--line);border-radius:10px;padding:16px;margin:16px 0}
.imgs{display:grid;grid-template-columns:repeat(auto-fill,minmax(220px,1fr));gap:10px;margin:10px 0}
figure{margin:0}figure img{width:100%;aspect-ratio:16/9;object-fit:cover;display:block;border-radius:6px;background:#000}
figcaption{font-size:13px;color:var(--sub);margin-top:4px;word-break:break-all}figcaption b{color:var(--ink)}
.now{max-width:360px}code{background:var(--code);padding:1px 5px;border-radius:4px;font-size:.9em}
pre{background:var(--code);border:1px solid var(--line);border-radius:6px;padding:12px;margin:8px 0 0;white-space:pre-wrap;font:13px/1.5 Consolas,monospace;max-height:220px;overflow:auto}
button{font:14px inherit;padding:6px 14px;border:1px solid var(--acc);border-radius:6px;background:var(--acc);color:#fff;cursor:pointer;margin-right:6px}
button.sub{background:var(--card);color:var(--ink);border-color:var(--line);font-size:12px;padding:2px 8px}
.save{color:var(--sub);font-size:14px}.chk{float:right;font-size:14px;color:var(--sub)}
"""
H = [f'<!doctype html><html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>{E(title)}</title><style>{CSS}</style></head><body><main>',
     f"<h1>{E(title)}</h1>",
     '<p class="lead">위에서부터 순서대로 만든다 (앞 그림이 뒤 그림의 참고로 들어간다). 그림은 표시된 순서대로 붙이고, 프롬프트 복사 단추를 눌러 붙여 넣는다. 결과는 "저장" 경로에 같은 이름으로 덮어쓴다.</p>']


def fig(p, cap):
    full = os.path.join(ROOT, p).replace("\\", "/")
    return (f'<figure><a href="{rel(p)}" target="_blank"><img loading="lazy" src="{rel(p)}" alt=""></a>'
            f'<figcaption><b>{cap}</b><br><code>{E(p)}</code> <button class="sub" data-copy="{E(full)}">경로 복사</button></figcaption></figure>')


def card(n, head, sub, attach, prompt, save):
    H.append(f'<section class="job"><label class="chk"><input type="checkbox"> 다 만듦</label><h2>{n}. {E(head)}</h2><div>{E(sub)}</div>')
    H.append('<div class="imgs">' + "".join(fig(p, f"{i + 1}번째로 붙임 · {cap}") for i, (p, cap) in enumerate(attach)) + "</div>")
    H.append(f'<button data-copy="{E(prompt)}">프롬프트 복사</button><span class="save">저장: <code>{E(save)}</code></span><pre>{E(prompt)}</pre></section>')


def md_cards(path):
    global k
    txt = io.open(path, encoding="utf-8").read()
    for sec in re.split(r"^## ", txt, flags=re.M)[1:]:
        head = sec.split("\n", 1)[0].strip()
        pr = re.search(r"```\n(.*?)```", sec, re.S)
        at = re.search(r"^첨부:(.*)$", sec, re.M)
        if not pr or not at:
            continue
        paths = re.findall(r"`([^`]+\.png)`", at.group(1))
        paths = [p if p.startswith("Art/") else "Art/Renders/keyframes/" + p for p in paths]
        sv = re.search(r"^저장:\s*`([^`]+\.png)`", sec, re.M)   # 편집 결과가 새 번호의 그림이 될 때만 적는다 (없으면 첫 그림에 덮어씀)
        save = paths[0] if not sv else sv.group(1) if sv.group(1).startswith("Art/") else "Art/Renders/keyframes/" + sv.group(1)
        k += 1
        card(k, head + " (편집만)", "새로 뽑지 않고 지금 그림을 편집한다", [(p, "편집할 그림" if i == 0 else "참고") for i, p in enumerate(paths)], pr.group(1).strip(), save)


k = 0
if first:
    md_cards(first)          # 새로 뽑기보다 먼저 해야 하는 편집 (예: 스타일 기준인 허브 그림)
for no in nos:
    f = m[no]; k += 1
    att = [(p, ROLE[min(i, 3)] if i < 3 or len(f["attach"]) <= 4 else "참고") for i, p in enumerate(f["attach"])]
    card(k, f"{no} · {f['cut']} {f['which']}", f.get("title", ""), att, f["prompt"], f["save"])
if edits:
    md_cards(edits)
H.append("""</main><script>
document.addEventListener('click',function(e){var b=e.target.closest('button[data-copy]');if(!b)return;var t=b.getAttribute('data-copy'),o=b.textContent;
function done(){b.textContent='복사됨';setTimeout(function(){b.textContent=o},1200)}
if(navigator.clipboard&&window.isSecureContext){navigator.clipboard.writeText(t).then(done)}else{var a=document.createElement('textarea');a.value=t;document.body.appendChild(a);a.select();document.execCommand('copy');a.remove();done()}});
</script></body></html>""")
out = os.path.join(KF, name + ".html")
io.open(out, "w", encoding="utf-8", newline="\n").write("\n".join(H) + "\n")
print("ok", k, out)
