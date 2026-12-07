"""클릭해서 넘겨 보는 콘티를 만든다 (브라우저에서 생각을 고르면 해당 컷이 순서대로 넘어감).

사용: python Tools/build_conti_play.py
입력: Assets/_Project/Data/flow.json (분기), Art/Blender/layout/*_cuts.json (컷 설명), Art/Renders/conti/*.png (구도 화면)
출력: Docs/conti_play.html (그림 포함, 인터넷 없이 열림)
"""
import base64, io, json, os
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
flow = json.load(open(os.path.join(ROOT, "Assets", "_Project", "Data", "flow.json"), encoding="utf-8"))
notes = {}
for sc in ("mart", "camp"):
    for c in json.load(open(os.path.join(ROOT, "Art", "Blender", "layout", f"{sc}_cuts.json"), encoding="utf-8"))["cuts"]:
        notes[c["id"]] = c.get("note", "")

used = set(sum(flow["sequences"].values(), []))
for sc in ("mart", "camp"):
    for t in flow[sc]["tails"].values(): used.update(t["clips"])
    for ini in flow[sc]["initial"]:
        used.update(ini["approach"])
        if ini.get("return"): used.add(ini["return"])
        for v in ini.get("routes", {}).values(): used.update(v)
    for t in flow[sc]["tails"].values(): used.update(t.get("burnt", []))
for r in flow["mart"]["results"].values(): used.update(r["cart"])
for t in flow["mart"]["tails"].values(): used.update(t.get("cart", []))
for en in flow["endings"].values():
    for k in ("clips", "맥주", "drink"): used.update(en.get(k, []))


def b64(cid, which):
    im = Image.open(os.path.join(ROOT, "Art", "Renders", "conti", f"{cid}_{which}.png")).convert("RGB")
    buf = io.BytesIO(); im.save(buf, "JPEG", quality=72)
    return base64.b64encode(buf.getvalue()).decode()


frames = {cid: [b64(cid, "start"), b64(cid, "end")] for cid in sorted(used)}
subs = {}
for sc in ("mart", "camp"):
    for c in json.load(open(os.path.join(ROOT, "Art", "Blender", "layout", f"{sc}_cuts.json"), encoding="utf-8"))["cuts"]:
        t = c.get("title") or c.get("note", "").split(". ")[0].split(" (")[0]
        subs[c["id"]] = t[:46]

HTML = r"""<!doctype html><html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>클릭 콘티</title><style>
:root{--bg:#0f1116;--card:#191c23;--ink:#edebe6;--sub:#a2a7b1;--line:#2b2f39;--accent:#f2a65a;--blue:#8fb8e0;--green:#9ad6a8}
*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--ink);font:16px/1.55 "Pretendard","Malgun Gothic",system-ui,sans-serif}
main{max-width:980px;margin:0 auto;padding:20px 16px 60px}h1{font-size:22px;margin:0 0 4px}.lead{color:var(--sub);font-size:14px;margin:0 0 14px}
#upper{min-height:150px;background:#07080d;border:1px solid var(--line);border-radius:12px 12px 0 0;padding:14px;display:flex;flex-wrap:wrap;gap:8px;align-content:flex-start}
#upper .hint{flex-basis:100%;color:var(--sub);font-size:13px}
button{font:inherit;color:var(--ink);background:var(--card);border:1px solid var(--line);border-radius:99px;padding:7px 14px;cursor:pointer}
button:hover{border-color:var(--accent)}button.ini{border-color:var(--blue);color:var(--blue)}button.tail{border-color:var(--green);color:var(--green)}button.back{color:var(--sub)}
#stage{position:relative;background:#000;border:1px solid var(--line);border-top:0;border-radius:0 0 12px 12px;overflow:hidden;aspect-ratio:16/9}
#stage img{width:100%;height:100%;object-fit:cover;display:block;transition:filter .5s}#stage.dim img{filter:brightness(.35) saturate(.4)}
#sub{position:absolute;left:0;right:0;bottom:5%;text-align:center;padding:0 16px}#sub span{background:rgba(0,0,0,.72);color:#fff;font-size:17px;padding:5px 12px;border-radius:6px;line-height:1.9}
#fall{position:absolute;left:0;right:0;top:8%;text-align:center;font-weight:700;font-size:18px;color:var(--accent);text-shadow:0 2px 8px #000;padding:0 12px}
#cap{display:flex;gap:10px;align-items:baseline;padding:10px 2px;min-height:52px}#cid{font-family:Consolas,monospace;color:var(--accent);font-weight:700;white-space:nowrap}#note{color:var(--sub);font-size:14px}
#bar{display:flex;gap:8px;align-items:center;flex-wrap:wrap;margin-top:4px}#log{margin-top:14px;padding:12px 14px;background:var(--card);border:1px solid var(--line);border-radius:12px;font-size:14px;color:var(--sub);white-space:pre-line}
label{font-size:13px;color:var(--sub)}
</style></head><body><main>
<h1>클릭 콘티</h1><p class="lead">→ 키나 "다음"으로 한 장씩 넘기며 흐름을 봄. 고르기 귀찮으면 "추천 경로 바로 보기". 초기 생각을 클릭하면 그쪽으로 다가가고, 그 자리에서 이어지는 생각을 클릭하면 결과로 넘어감 (전시에서는 바라보기). 화면은 구도 확인용 임시 그림임.</p>
<div id="upper"></div><div id="stage"><img id="img" alt=""><div id="fall"></div><div id="sub"></div></div>
<div id="cap"><span id="cid"></span><span id="note"></span></div>
<div id="bar"><label>넘기기 <select id="mode"><option value="manual" selected>직접 (← → 키)</option><option value="auto">자동</option></select></label><button id="prev">◀ 이전</button><button id="skip">다음 ▶</button><button id="restart">처음부터</button><button id="route">추천 경로 바로 보기 (M3 → C4 → E4)</button><label>속도 <select id="speed"><option value="1.6">느리게</option><option value="1" selected>보통</option><option value="0.5">빠르게</option></select></label></div>
<div id="log"></div>
<script>
const FLOW = __FLOW__, FR = __FRAMES__, NOTE = __NOTES__, SUB = __SUBS__;
let hist = [], auto = null;
const $ = id => document.getElementById(id);
let timer = null, queue = [], after = null, picked = {}, log = [];
function speed(){ return parseFloat($('speed').value); }
function show(cid, which){ const fl = FLOW.flowing && FLOW.flowing[cid]; if (fl && which) $('fall').textContent = '(흐르는 생각) ' + [].concat(fl).map(x => x.text.replace(' / ', ' ')).join('  ·  '); $('img').src = 'data:image/jpeg;base64,' + FR[cid][which]; $('cid').textContent = cid + (which ? ' 끝' : ' 시작'); $('note').textContent = NOTE[cid] || ''; const ln = FLOW.lines && FLOW.lines[cid]; $('sub').innerHTML = (SUB[cid] ? '<span>' + SUB[cid] + '</span>' : '') + (ln && which ? ln.map(x => '<span style="background:#1d2a3a;color:#ffe9b0">' + x.who + ': “' + x.text.replace(' / ', ' ') + '”</span>').join('') : ''); }
function manual(){ return $('mode').value === 'manual'; }
function say(t){ log.push(t); $('log').textContent = log.join('\n'); }
function upper(html){ $('upper').innerHTML = html; }
function stop(){ if (timer) { clearTimeout(timer); timer = null; } }
// 컷 여러 개를 순서대로: 시작 화면 → 끝 화면 → 다음 컷
function play(clips, then){ stop(); queue = clips.map(c => [c, 0]).flatMap(x => [[x[0], 0], [x[0], 1]]); after = then; $('stage').classList.remove('dim'); upper('<span class="hint">영상 재생 중 · ' + clips.join(' → ') + '</span>'); step(); }
function step(){ stop(); if (!queue.length) { const f = after; after = null; if (f) f(); return; } const it = queue.shift(); hist.push(it); show(it[0], it[1]); if (!manual()) timer = setTimeout(() => { $('fall').textContent = ''; step(); }, (it[1] ? 1500 : 1000) * speed()); }
function nextCut(){ $('fall').textContent = ''; if (manual()) { if (queue.length || after) step(); } else if (queue.length) { if (queue[0][1] === 1) queue.shift(); step(); } }
function prevCut(){ if (hist.length < 2) return; stop(); queue.unshift(hist.pop()); const it = hist[hist.length - 1]; show(it[0], it[1]); }
// 생각 고르기: 초기 생각 → 꼬리 생각
function withRet(clips, rt){ return (rt && clips.length && FLOW.hub_start.includes(clips[0])) ? [rt].concat(clips) : clips; }
function think(scene, then){ stop(); const S = FLOW[scene]; show(S.hub, 1); $('stage').classList.add('dim');
  upper('<span class="hint">화면이 멈춤. 초기 생각 하나를 고름 (파랑)</span>' + S.initial.map((x, i) => '<button class="ini" data-i="' + i + '">' + x.text + '</button>').join(''));
  $('upper').onclick = e => { const b = e.target.closest('button'); if (!b || b.dataset.i === undefined) return; const x = S.initial[+b.dataset.i]; $('upper').onclick = null; $('fall').textContent = x.text; say((scene === 'mart' ? '마트' : '캠핑장') + ' 초기 생각: "' + x.text + '"');
    play(x.approach, () => { $('stage').classList.add('dim'); upper('<span class="hint">그 자리에서 멈춤. 이어지는 생각 하나를 고름 (연두)</span>' + x.tails.map(k => '<button class="tail" data-k="' + k + '">' + S.tails[k].text + '</button>').join(''));
      $('upper').onclick = e2 => { const b2 = e2.target.closest('button'); if (!b2 || !b2.dataset.k) return; const t = S.tails[b2.dataset.k]; $('upper').onclick = null; $('fall').textContent = t.text; const r = x.routes && x.routes[b2.dataset.k]; then(t, r ? r.slice() : withRet(t.clips.filter(c => !x.approach.includes(c)), x['return'])); }; }); }; }
function start(){ stop(); log = []; hist = []; queue = []; after = null; picked = {}; $('log').textContent = ''; $('fall').textContent = ''; $('img').removeAttribute('src'); $('cid').textContent = ''; $('note').textContent = '시작: 아래 화면이 열리며 차가 주차장에 들어옴 (일기장 장면은 그림이 나오면 이 앞에 들어감)'; $('stage').classList.add('dim');
  upper('<span class="hint">시작 · 고르는 것 없음. 차 안에서 생각이 차례로 떠오름</span>'); say('시작: 아래 화면이 열림'); play((FLOW.tutorial.approach || []).concat(FLOW.sequences.opening), mart); }
function mart(){ think('mart', (t, clips) => { picked.m = t; const R = FLOW.mart.results[t.result]; say('마트: "' + t.text + '" → ' + t.result + ' ' + R.name + ' (' + R.type + '형' + (R.extra ? ', +' + R.extra : '') + ')');
  play(clips.concat(FLOW.sequences.to_checkout, t.cart || R.cart, FLOW.sequences.to_camp), camp); }); }
function camp(){ think('camp', (t, clips) => { picked.c = t; const R = FLOW.camp.results[t.result]; say('캠핑장: "' + t.text + '" → ' + t.result + ' ' + R.name + ' (' + R.family + ')');
  play(clips.concat(t.burnt || FLOW.sequences.burnt), ending); }); }
function ending(){ const M = FLOW.mart.results[picked.m.result], C = FLOW.camp.results[picked.c.result]; const id = FLOW.ending_rule[C.family][M.type], E = FLOW.endings[id];
  let clips = E.clips; if (M.extra === '맥주' && E['맥주']) clips = E['맥주']; else if (M.type === '빠뜨림' && M.drink && E.drink) clips = E.drink;
  say('엔딩: ' + C.family + ' × ' + M.type + '형 → ' + id + ' "' + E.name + '"');
  play(clips, () => { const D = FLOW.diary; const alt = D.ending_alt && D.ending_alt[id] && M.extra && D.ending_alt[id][M.extra]; const lines = [D.first, D.mart[picked.m.result], D.burnt, alt || D.ending[id], D.last]; $('fall').textContent = '(일기) ' + lines.join(' ');
    upper('<span class="hint">끝 · ' + id + ' "' + E.name + '" · 일기장으로 돌아옴</span><span class="hint">' + D.question + '</span><button id="again">다른 생각으로 다시</button>'); $('upper').onclick = e => { if (e.target.id === 'again') start(); }; }); }
$('skip').onclick = nextCut; $('prev').onclick = prevCut; $('restart').onclick = () => { auto = null; start(); };
document.addEventListener('keydown', e => { if (e.key === 'ArrowRight') nextCut(); else if (e.key === 'ArrowLeft') prevCut(); });
// 추천 경로: 생각을 대신 골라 줌 (첫 제작 경로 M3 → C4 → E4)
function pick(match){ const btn = [...document.querySelectorAll('#upper button')].find(b => b.textContent.includes(match)); if (btn) btn.click(); return !!btn; }
$('route').onclick = () => { auto = ['(진동)', '카톡이 이렇게', '연기 엄청', '별 많다']; start(); tick(); };
function tick(){ if (!auto || !auto.length) return; if (pick(auto[0])) auto.shift(); setTimeout(tick, 120); }
start();
</script></main></body></html>"""

page = HTML.replace("__FLOW__", json.dumps(flow, ensure_ascii=False)).replace("__FRAMES__", json.dumps(frames)).replace("__NOTES__", json.dumps(notes, ensure_ascii=False)).replace("__SUBS__", json.dumps(subs, ensure_ascii=False))
out = os.path.join(ROOT, "Docs", "conti_play.html")
open(out, "w", encoding="utf-8").write(page)
print(len(frames), "cuts,", round(os.path.getsize(out) / 1e6, 2), "MB")
