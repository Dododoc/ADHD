"""팀원과 같이 볼 HTML 한 파일을 만든다 (12/9). 영상까지 파일 안에 들어 있어 이 파일 하나만 보내면 된다.

  python Tools/build_share_html.py            → Art/Handoff/share/ADHD_마트_경로.html
  python Tools/build_share_html.py camp       → Art/Handoff/share/ADHD_캠핑_경로.html (12/9, 팀원 몫: 마트 뒤 나머지 전부 =
      마트 → 캠핑장 이동 · 캠핑 경로 36개 · 탄 고기 · 엔딩 6개. 사용자는 마트를 previz_routes.html로, 팀원은 이 파일로 나눠 메모)

- 마트 경로(오프닝 + 초기 생각 × 꼬리 생각 43개)를 고르면 게임이 이어 붙이는 순서대로 컷이 재생된다.
- 재생 중 그 순간의 생각(초기 · 꼬리), 흐르는 생각, 대사(자막)를 화면 위에 띄운다 (flow.json · screen_text.json 기준, Unity와 같은 문구).
- 컷 영상: Art/Video/final/<컷>.mp4(힉스필드 완성본)가 있으면 그것, 없으면 프리비즈(Art/Video/previz/cuts_route/<컷>.mp4).
  640x360으로 작게 다시 인코딩해 Art/Handoff/share/cache/에 두고 HTML에 넣는다 (원본이 바뀌면 다시 인코딩).
- 오른쪽에 컷 목록, 메모 남기기, 메모 처리 상태(Tools/previz_memo_status.json).
- 메모 남기기 (12/9, 사용자: 팀원도 보면서 수정사항을 남길 수 있게): 보고 있는 경로 · 컷 · 초가 같이 적힌다.
  메모는 그 PC 브라우저에만 저장되므로 '메모 파일로 저장'(.json)으로 내보내 보내 주면
  python Tools/import_share_memos.py <파일...> 로 메모 처리 상태에 '대기'로 들어간다 (다음 HTML에 반영 · 대기로 보임).
"""
import base64, json, os, subprocess, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from flow_routes import routes, flow

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PV = os.path.join(ROOT, "Art", "Video", "previz")
FINAL = os.path.join(ROOT, "Art", "Video", "final")
OUT = os.path.join(ROOT, "Art", "Handoff", "share")
CACHE = os.path.join(OUT, "cache")


def src_of(c):
    f = os.path.join(FINAL, c + ".mp4")
    if os.path.exists(f):
        return f, "final"
    f = os.path.join(PV, "cuts_route", c + ".mp4")
    if os.path.exists(f):
        return f, "previz"
    # 캠핑 컷은 경로 영상(previz_routes.py, 마트 전용)이 없으므로 프레임에서 바로 만든다 (12/9)
    plan = PLANS.get(c)
    if plan and os.path.exists(os.path.join(PV, "frames", c, "f_0000.png")):
        from previz_routes import cut_video
        return cut_video(c, plan, False), "previz"
    return None, None


PLANS = {}


def small(c):
    src, kind = src_of(c)
    if not src:
        return None, None
    out = os.path.join(CACHE, f"{c}_{kind}.mp4")
    if not os.path.exists(out) or os.path.getmtime(out) < os.path.getmtime(src):
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", src, "-vf", "scale=640:360,fps=24", "-an", "-c:v", "libx264",
                        "-crf", "31", "-preset", "slow", "-pix_fmt", "yuv420p", "-movflags", "+faststart", out], check=True)
    return out, kind


def main(scene="mart"):
    os.makedirs(CACHE, exist_ok=True)
    F = flow()
    for sc in ("mart", "camp"):
        pp = os.path.join(PV, f"{sc}_plan.json")
        if os.path.exists(pp):
            for k, v in json.load(open(pp, encoding="utf-8")).items(): PLANS.setdefault(k, v)
    st = json.load(open(os.path.join(ROOT, "Assets", "_Project", "Data", "screen_text.json"), encoding="utf-8"))
    scr, byi = st.get("screen", {}), st.get("by_initial", {})

    def say(x, ini=None):
        return (byi.get(ini) or {}).get(x) or scr.get(x) or x

    if scene == "mart":
        rs = [{"key": "opening", "group": "오프닝", "label": "오프닝 (주차장 → 마트 입구 → 허브)", "cuts": list(F["sequences"]["opening"]), "split": None, "ini": None, "tail": None}]
    else:
        rs = [{"key": "to_camp", "group": "마트 → 캠핑장", "label": "계산 뒤 차 → 캠핑장 도착 (허브)", "cuts": list(F["sequences"]["to_camp"]), "split": None, "ini": None, "tail": None}]
    pairs = [(i["text"], k) for i in F[scene]["initial"] for k in i["tails"]]
    for r, (ini, tk) in zip(routes(scene), pairs):
        n = r["label"].split(":")[0]
        a, b = say(ini), say(F[scene]["tails"][tk]["text"], ini)
        res = F[scene]["tails"][tk]["result"]
        rs.append({"key": r["key"], "group": f"{n}: {a.replace(' / ', ' ')}", "label": f"→ {b.replace(' / ', ' ')}", "cuts": r["cuts"], "split": r["split"],
                   "ini": a, "tail": b, "result": f"{res} {F[scene]['results'][res]['name']}"})
    if scene == "camp":
        rs.append({"key": "burnt", "group": "탄 고기", "label": "고기가 탐 (모든 캠핑 경로 뒤)", "cuts": list(F["sequences"]["burnt"]), "split": None, "ini": None, "tail": None})
        for e, d in F["endings"].items():
            for var, cl in d.items():
                if isinstance(cl, list):
                    vn = {"clips": "기본", "drink": "음료", "맥주": "맥주를 산 경로"}.get(var, var)
                    rs.append({"key": f"{e}-{var}", "group": "엔딩", "label": f"{e} {d['name']} ({vn})", "cuts": list(cl), "split": None, "ini": None, "tail": None})
    plan = PLANS
    need = sorted({c for r in rs for c in r["cuts"]})
    vids, info, n_final = {}, {}, 0
    for c in need:
        p, kind = small(c)
        if not p:
            print("NO_VIDEO", c); continue
        vids[c] = base64.b64encode(open(p, "rb").read()).decode()
        n_final += kind == "final"
        pl = plan.get(c, {})
        info[c] = {"kind": kind, "desc": pl.get("title") or pl.get("note") or "", "how": pl.get("how", "")}
        print("CUT", c, kind, os.path.getsize(p) // 1024, "KB", flush=True)
    for r in rs:
        r["missing"] = [c for c in r["cuts"] if c not in vids]
        r["cuts"] = [c for c in r["cuts"] if c in vids]
    status = [m for m in json.load(open(os.path.join(ROOT, "Tools", "previz_memo_status.json"), encoding="utf-8")) if m.get("cut") in vids]
    data = {"scene": scene, "title": "ADHD " + ("마트" if scene == "mart" else "캠핑 · 엔딩") + " 경로", "routes": rs, "info": info, "lines": F.get("lines", {}), "flowing": F.get("flowing", {}), "status": status, "final": n_final, "total": len(vids)}
    html = PAGE.replace("/*DATA*/null", json.dumps(data, ensure_ascii=False)).replace("/*VIDS*/null", json.dumps(vids))
    out = os.path.join(OUT, "ADHD_마트_경로.html" if scene == "mart" else "ADHD_캠핑_경로.html")
    html = html.replace("<title>ADHD 마트 경로 보기</title>", "<title>" + data["title"] + " 보기</title>", 1)
    open(out, "w", encoding="utf-8").write(html)
    print("SHARE_DONE", out, round(os.path.getsize(out) / 1e6, 1), "MB", len(vids), "cuts", n_final, "final")


PAGE = r"""<!DOCTYPE html>
<html lang="ko"><head><meta charset="utf-8"><title>ADHD 마트 경로 보기</title>
<style>
:root{--bg:#14161b;--panel:#1c1f26;--line:#2a2e37;--text:#e6e6e6;--dim:#8b909b;--acc:#ffd54a;--thought:#7fd1ff;--line2:#ffb38a;--ok:#7fd6a8;--wait:#ff9b8a}
*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--text);font:14px/1.5 "Malgun Gothic",sans-serif;display:grid;grid-template-columns:300px 1fr 340px;height:100vh}
aside,section{overflow:auto;padding:14px;border-right:1px solid var(--line)}h1{font-size:16px;margin:0 0 4px}h2{font-size:13px;color:var(--dim);margin:16px 0 6px;font-weight:normal}
.grp{color:var(--dim);font-size:12px;margin:12px 0 4px}.rt{display:block;width:100%;text-align:left;background:var(--panel);color:var(--text);border:1px solid var(--line);border-radius:6px;padding:6px 8px;margin:3px 0;cursor:pointer;font:inherit;font-size:13px}
.rt.on{border-color:var(--acc);color:var(--acc)}main{display:flex;flex-direction:column;align-items:center;padding:14px;overflow:auto}
.stage{position:relative;width:min(100%,1100px);aspect-ratio:16/9;background:#000;border-radius:8px;overflow:hidden}video{width:100%;height:100%;display:block}
.ov{position:absolute;left:0;right:0;text-align:center;pointer-events:none;transition:opacity .4s}.th{top:6%;font-size:clamp(16px,2.4vw,28px);color:var(--thought);text-shadow:0 2px 6px #000}
.fl{top:20%;font-size:clamp(14px,1.9vw,22px);color:#fff;opacity:.9;font-style:italic;text-shadow:0 2px 6px #000}.sub{bottom:7%;font-size:clamp(14px,2vw,24px);text-shadow:0 2px 6px #000}.sub b{color:var(--line2);font-weight:normal;margin-right:8px}
.bar{display:flex;gap:8px;align-items:center;margin:10px 0;width:min(100%,1100px)}.bar button{background:var(--panel);color:var(--text);border:1px solid var(--line);border-radius:6px;padding:5px 12px;cursor:pointer;font:inherit}
.now{flex:1;color:var(--dim);font-size:13px}.cut{display:flex;gap:8px;padding:5px 6px;border-radius:5px;cursor:pointer;font-size:13px}.cut.on{background:#2a2e37}.cut .id{color:var(--acc);min-width:58px}.cut .k{font-size:11px;color:var(--dim)}
.cut.tail{border-left:2px solid var(--thought)}
textarea,input{width:100%;background:var(--panel);color:var(--text);border:1px solid var(--line);border-radius:6px;padding:6px 8px;font:inherit;font-size:13px}textarea{height:70px;resize:vertical}
.btns{display:flex;gap:6px;flex-wrap:wrap;margin:6px 0}.btns button{background:var(--panel);color:var(--text);border:1px solid var(--line);border-radius:6px;padding:4px 10px;cursor:pointer;font:inherit;font-size:12px}
.btns button.main{border-color:var(--acc);color:var(--acc)}.mine{font-size:12px;border-bottom:1px solid var(--line);padding:6px 0;cursor:pointer}.mine .x{float:right;color:var(--dim);cursor:pointer;padding:0 4px}.memo{font-size:12px;border-bottom:1px solid var(--line);padding:6px 0}.memo .s{font-size:11px}.ok{color:var(--ok)}.wait{color:var(--wait)}.tag{font-size:11px;color:var(--dim)}
</style></head><body>
<aside><h1 id="ttl">ADHD 마트 경로</h1><div class="tag" id="sum"></div><div id="list"></div></aside>
<main><div class="stage"><video id="v" playsinline></video><div class="ov th" id="th"></div><div class="ov fl" id="fl"></div><div class="ov sub" id="sub"></div></div>
<div class="bar"><button id="prev">◀ 이전 컷</button><button id="play">재생</button><button id="next">다음 컷 ▶</button><span class="now" id="now"></span></div>
<div class="tag" style="width:min(100%,1100px)">파란 글씨 = 고르는 생각 (게임에서는 여기서 멈추고 고름) · 흰 기울임 = 흐르는 생각 · 아래 = 대사 자막. 영상 왼쪽 위 글씨는 프리비즈 설명 (완성본에는 없음)</div></main>
<section><h2>이 경로의 컷</h2><div id="cuts"></div>
<h2>메모 남기기 <span class="tag">(보고 있는 컷 · 초가 같이 적힘)</span></h2>
<input id="who" placeholder="이름 또는 별명 (선택)"><textarea id="memo" placeholder="고칠 점을 적고 '메모 남기기' (Ctrl+Enter). 적기 시작하면 영상이 멈춤"></textarea>
<div class="btns"><button class="main" id="add">메모 남기기</button><button id="save">메모 파일로 저장</button><button id="copy">글로 복사</button></div>
<div class="tag" id="mcount"></div><div id="mine"></div>
<h2>메모 처리 상태</h2><div id="memos"></div></section>
<script>
const D=/*DATA*/null, V=/*VIDS*/null, url={};
for(const k in V){const b=atob(V[k]),a=new Uint8Array(b.length);for(let i=0;i<b.length;i++)a[i]=b.charCodeAt(i);url[k]=URL.createObjectURL(new Blob([a],{type:"video/mp4"}));}
const $=id=>document.getElementById(id), v=$("v"); let R=null, i=0;
$("ttl").textContent=D.title;document.title=D.title+" 보기";$("sum").textContent=`컷 ${D.total}개 · 힉스필드 완성본 ${D.final}개 · 나머지는 프리비즈`;
let g=null; for(const r of D.routes){ if(r.group!==g){g=r.group;const d=document.createElement("div");d.className="grp";d.textContent=g;$("list").append(d);}
 const b=document.createElement("button");b.className="rt";b.textContent=!r.result?r.label:(r.result?`${r.label}  (${r.result})`:r.label);b.onclick=()=>pick(r,b);$("list").append(b);r.btn=b;}
function pick(r,b){document.querySelectorAll(".rt").forEach(x=>x.classList.remove("on"));b.classList.add("on");R=r;
 $("cuts").innerHTML="";r.cuts.forEach((c,k)=>{const d=document.createElement("div");d.className="cut"+(r.split!=null&&k>=r.split?" tail":"");
 d.innerHTML=`<span class="id">${c}</span><span>${D.info[c].desc}<div class="k">${D.info[c].kind==="final"?"완성본":"프리비즈"}</div></span>`;d.onclick=()=>go(k,true);$("cuts").append(d);});
 if(r.missing.length){const d=document.createElement("div");d.className="tag";d.textContent="영상 없음: "+r.missing.join(", ");$("cuts").append(d);} go(0,true);}
function go(k,play){if(!R)return;i=Math.max(0,Math.min(k,R.cuts.length-1));const c=R.cuts[i];v.src=url[c];
 document.querySelectorAll(".cut").forEach((d,j)=>d.classList.toggle("on",j===i));$("now").textContent=`${i+1}/${R.cuts.length}  ${c}  ${D.info[c].desc}`;
 let t="";if(R.split!=null){if(i<R.split)t=R.ini;else if(i===R.split)t=R.tail;}$("th").textContent=t;$("th").style.opacity=t?1:0;
 if(play)v.play().catch(()=>{});}
function within(list,f){list=list?(Array.isArray(list)?list:[list]):[];for(const x of list){if(f>=x.at&&f<=x.at+x.sec/Math.max(v.duration||1,1))return x;}return null;}
v.ontimeupdate=()=>{if(!R)return;const c=R.cuts[i],f=v.currentTime/(v.duration||1);
 const fl=within(D.flowing[c],f);$("fl").textContent=fl?fl.text.replace(/ \/ /g," "):"";$("fl").style.opacity=fl?1:0;
 const ln=within(D.lines[c],f);$("sub").innerHTML=ln?`<b>${ln.who}</b>${ln.text.replace(/ \/ /g," ")}`:"";$("sub").style.opacity=ln?1:0;
 if(R.split!=null&&i===R.split&&v.currentTime>2.5)$("th").style.opacity=0;};
v.onended=()=>{if(R&&i<R.cuts.length-1)go(i+1,true);};
$("prev").onclick=()=>go(i-1,true);$("next").onclick=()=>go(i+1,true);$("play").onclick=()=>v.paused?v.play():v.pause();
for(const m of D.status){const d=document.createElement("div");d.className="memo";d.innerHTML=`<span class="id" style="color:var(--acc)">${m.cut}</span> ${m.text}… <div class="s ${m.done?"ok":"wait"}">${m.done?"반영":"대기"}${m.date?" · "+m.date:""} — ${m.note||""}</div>`;$("memos").append(d);}
// --- 메모 남기기: 이 브라우저(localStorage)에 저장, 파일로 내보내 전달 (12/9)
const MK="adhd_share_memos_"+D.scene+"_v1"; let M=JSON.parse(localStorage.getItem(MK)||"[]");
$("who").value=localStorage.getItem(MK+"_who")||""; $("who").oninput=()=>localStorage.setItem(MK+"_who",$("who").value.trim());
$("memo").onfocus=()=>v.pause();
const stamp=()=>{const d=new Date(),z=n=>String(n).padStart(2,"0");return `${d.getMonth()+1}/${d.getDate()} ${z(d.getHours())}:${z(d.getMinutes())}`;};
function saveM(){localStorage.setItem(MK,JSON.stringify(M));showM();}
function showM(){const el=$("mine");el.innerHTML="";$("mcount").textContent=M.length?`이 브라우저에 남긴 메모 ${M.length}개 (전체). 보내려면 '메모 파일로 저장'`:"";
 for(const m of M.filter(m=>!R||m.route===R.key)){const d=document.createElement("div");d.className="mine";
  d.innerHTML=`<span class="x" title="지우기">✕</span><span class="id" style="color:var(--acc)">${m.cut}</span> <span class="tag">${m.t.toFixed(1)}초 · ${m.date}</span><div></div>`;
  d.querySelector("div").textContent=m.text;
  d.querySelector(".x").onclick=e=>{e.stopPropagation();if(confirm("이 메모를 지울까요?")){M=M.filter(x=>x.id!==m.id);saveM();}};
  d.onclick=()=>{const k=R.cuts.indexOf(m.cut);if(k>=0){go(k,false);v.currentTime=m.t;}};el.append(d);}}
function addM(){const tx=$("memo").value.trim();if(!tx||!R)return;const c=R.cuts[i];
 M.push({id:Date.now().toString(36)+Math.random().toString(36).slice(2,6),route:R.key,route_label:(!R.result?`${R.group} ${R.label}`:`${R.group} ${R.label}`),cut:c,t:+(v.currentTime||0).toFixed(1),text:tx,who:$("who").value.trim(),date:stamp()});
 $("memo").value="";saveM();}
$("add").onclick=addM; $("memo").onkeydown=e=>{if(e.key==="Enter"&&(e.ctrlKey||e.metaKey))addM();};
$("save").onclick=()=>{if(!M.length)return alert("남긴 메모가 없어요");const w=($("who").value.trim()||"memo").replace(/[\/:*?"<>|\s]+/g,"_"),d=new Date(),z=n=>String(n).padStart(2,"0");
 const a=document.createElement("a");a.href=URL.createObjectURL(new Blob([JSON.stringify({kind:"adhd_share_memos",scene:D.scene,memos:M},null,1)],{type:"application/json"}));
 a.download=`ADHD_${D.scene==="mart"?"마트":"캠핑"}_메모_${w}_${d.getMonth()+1}${z(d.getDate())}-${z(d.getHours())}${z(d.getMinutes())}.json`;a.click();};
$("copy").onclick=()=>{if(!M.length)return alert("남긴 메모가 없어요");const t=M.map(m=>`[${m.cut} ${m.t.toFixed(1)}초] ${m.text}  (${m.route_label})`).join("\n");
 navigator.clipboard.writeText(t).then(()=>alert("복사했어요. 메신저에 붙여 넣으면 돼요"),()=>prompt("복사해서 쓰세요",t));};
const _pick=pick; pick=(r,b)=>{_pick(r,b);showM();};
D.routes[0].btn.click();
</script></body></html>"""

if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "mart")
