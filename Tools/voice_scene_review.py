"""대사 하나하나를 그 대사가 나오는 장면에서 들어 보는 페이지 (12/16).

sound_cues.json의 v_ 사건(대사) 하나 = 영상 하나. 같은 대사가 여러 컷에 있으면 컷마다 따로 만들어요.
- 장면: 그 컷 전체 (14초가 넘으면 대사 앞 4초 ~ 끝 뒤 3초만). prev가 있으면 앞 컷 끝 2초를 붙여요.
- 'cue>X' 대사(컷 시계 밖, cue_before 멈춤 동안): 앞 컷 끝 2초 + 멈춤(hold초, 끝 화면 정지) + X 컷.
  앞 컷은 그 멈춤이 실제로 걸리는 경로 하나를 골라요 (탄 고기 = 캠프 꼬리의 마지막 컷).
- 소리: Tools/sound_path_preview.py와 같은 방식 (바탕 반복 + 사건 · 대사, vol/fin/fout/prev 반영, 덕킹 · 분기 대기 시간은 뺌).
- 위에 작은 자막: 번호 · 대사 파일 · 컷 · 초 · 대사 글. 대사가 나오는 동안 아래에 대사 글을 크게.
쓰는 법: python Tools/voice_scene_review.py [--only V05] [--jobs 4]
결과: Art/Review/voice_scenes_1216/index.html, clips/<번호>_<대사파일>_<컷>.mp4
"""
import argparse, html, json, os, subprocess, sys
from concurrent.futures import ThreadPoolExecutor

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
P = lambda *a: os.path.join(ROOT, *a)
OUT = P("Art", "Review", "voice_scenes_1216")
CLIPS = os.path.join(OUT, "clips")
TMP = os.path.join(OUT, "_tmp")
FONT = "C\\:/Windows/Fonts/malgunbd.ttf"
LONG_CUT = 14.0
PREV_TAIL = 2.0

_dur = {}


def dur(path):
    if path not in _dur:
        r = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", path],
                           capture_output=True, text=True)
        _dur[path] = float(r.stdout.strip()) if r.stdout.strip() else 0.0
    return _dur[path]


def vid(cut):
    return P("Art", "Video", "play", cut + ".mp4")


def load():
    j = lambda *a: json.load(open(P(*a), encoding="utf-8"))
    return (j("Assets", "_Project", "Data", "sound_cues.json"), j("Assets", "_Project", "Data", "flow.json"),
            j("Art", "Audio", "voice", "voice_lines.json"))


# ---------- 어떤 경로가 이 컷에 오는지 ----------
def route_map(flow):
    R = {}
    add = lambda cut, s: R.setdefault(cut, []).append(s) if s not in R.get(cut, []) else None
    seq_name = {"opening": "오프닝 (모든 경로가 지나감)", "to_camp": "마트 → 캠핑 가는 길 (모든 경로)",
                "burnt": "탄 고기 (캠프 꼬리 끝, 거의 모든 경로)", "to_checkout": "계산대로"}
    for k, cuts in flow["sequences"].items():
        for c in cuts: add(c, seq_name.get(k, k))
    for side, label in (("mart", "마트"), ("camp", "캠프")):
        S = flow[side]; res = S.get("results", {})
        rname = lambda r: f"{r} {res.get(r, {}).get('name', '')}".strip()
        tail_cuts = {}
        for tk, t in S["tails"].items():
            for c in t.get("clips", []):
                tail_cuts.setdefault(c, []).append((t["text"], t.get("result")))
            for c in t.get("cart", []):
                add(c, f"{label} 결과 {rname(t.get('result'))} · 계산 뒤 카트 ('{t['text']}' 꼬리)")
            for c in t.get("burnt", []):
                add(c, f"탄 고기 · 캠프 꼬리 '{t['text']}' ({rname(t.get('result'))}) 뒤")
        for c, lst in tail_cuts.items():
            results = sorted({r for _, r in lst if r})
            ex = " / ".join(f"'{x}'" for x, _ in lst[:2]) + (f" 외 {len(lst) - 2}개" if len(lst) > 2 else "")
            add(c, f"{label} 꼬리 생각 {ex} → 결과 {', '.join(rname(r) for r in results)}")
        for ini in S["initial"]:
            for c in ini.get("approach", []):
                add(c, f"{label} 첫 생각 '{ini['text']}' (다가가기)")
            if ini.get("return"):
                add(ini["return"], f"{label} 첫 생각 '{ini['text']}' (돌아오기)")
            for tk, cuts in (ini.get("routes") or {}).items():
                t = S["tails"].get(tk, {})
                for c in cuts:
                    add(c, f"{label} '{ini['text']}' → '{t.get('text', tk)}' → 결과 {rname(t.get('result'))}")
        for r, v in res.items():
            for c in v.get("cart", []) or []:
                add(c, f"{label} 결과 {rname(r)} · 계산 뒤 카트")
    rule = {}
    for fam, d in flow["ending_rule"].items():
        for typ, e in d.items(): rule[e] = f"캠프 {fam} + 마트 {typ}"
    for e, v in flow["endings"].items():
        for key, what in (("clips", ""), ("drink", " · 음료/맥주를 산 경우"), ("맥주", " · 맥주를 산 경우(M6)")):
            for c in v.get(key, []) or []:
                add(c, f"엔딩 {e} '{v['name']}' ({rule.get(e, '')}){what}")
    return R


def all_paths(flow):
    """컷이 이어지는 순서들 (다음 컷 찾기용, 대략)"""
    seq = flow["sequences"]; out = [seq["opening"]]
    m = flow["mart"]; res = m.get("results", {})
    for t in m["tails"].values():
        cart = t.get("cart") or res.get(t.get("result"), {}).get("cart") or []
        out.append(t.get("clips", []) + cart + seq["to_camp"])
    for ini in m["initial"]:
        for tk, cuts in (ini.get("routes") or {}).items():
            t = m["tails"].get(tk, {})
            cart = t.get("cart") or res.get(t.get("result"), {}).get("cart") or []
            out.append(list(ini.get("approach", [])) + cuts + cart + seq["to_camp"])
    out.append(seq["to_camp"])
    for t in flow["camp"]["tails"].values():
        out.append(t.get("clips", []) + (t.get("burnt") or seq["burnt"]))
    for v in flow["endings"].values():
        for k in ("clips", "drink", "맥주"):
            if v.get(k): out.append(v[k])
    return out


def next_cut(flow, cut):
    for p in all_paths(flow):
        for a, b in zip(p, p[1:]):
            if a == cut and b != cut: return b
    return None


def cue_prev(flow, target):
    """cue>X 멈춤이 실제로 걸리는 앞 컷 하나 (짝 키 'A>X'가 있으면 그 멈춤이 이기므로 그런 A는 뺌)"""
    cb = flow["cue_before"]
    cands = []
    for side in ("mart", "camp"):
        for tk, t in flow[side]["tails"].items():
            seq = t.get("clips", []) + (t.get("burnt") or (flow["sequences"]["burnt"] if side == "camp" else []))
            for a, b in zip(seq, seq[1:]):
                if b == target and f"{a}>{b}" not in cb: cands.append(a)
    for k, cuts in flow["sequences"].items():
        for a, b in zip(cuts, cuts[1:]):
            if b == target and f"{a}>{b}" not in cb: cands.append(a)
    return cands[0] if cands else None


# ---------- 한 영상 만들기 ----------
def plan(cue, flow, amb, sfx):
    """segments: [{cut, ss, to, freeze}] / voice_t: 이 영상 안에서 대사가 시작하는 초"""
    vf = P(*cue["file"].split("/"))
    vlen = dur(vf) if os.path.exists(vf) else 0.0
    cut = cue["cut"]; segs = []; problems = []
    if cut.startswith("cue>"):
        tgt = cut[4:]
        cb = flow["cue_before"].get(tgt, {})
        prev = cue_prev(flow, tgt)
        if not prev or not os.path.exists(vid(prev)): problems.append(f"앞 컷 영상 없음 ({prev})")
        if not os.path.exists(vid(tgt)): problems.append(f"컷 영상 없음 ({tgt})")
        if problems: return None, problems
        pd = dur(vid(prev)); hold = float(cb.get("hold", 0) or 0)
        segs.append({"cut": prev, "ss": max(0, pd - PREV_TAIL), "to": pd, "freeze": hold, "cue_key": cut})
        td = dur(vid(tgt))
        segs.append({"cut": tgt, "ss": 0, "to": min(td, LONG_CUT), "freeze": 0})
        voice_t = (pd - segs[0]["ss"])
        pl = {"segs": segs, "voice_t": voice_t, "vlen": vlen, "prev": prev, "hold": hold, "target": tgt}
        extend(pl, flow, tgt)
        return pl, problems
    if not os.path.exists(vid(cut)): return None, [f"컷 영상 없음 ({cut})"]
    cd = dur(vid(cut)); at = float(cue["at"])
    if at >= cd: problems.append(f"at {at:.2f}초 ≥ 컷 길이 {cd:.2f}초 (안 들림)")
    if cue.get("prev"):
        p = cue["prev"]
        if not os.path.exists(vid(p)): return None, problems + [f"prev 컷 영상 없음 ({p})"]
        pd = dur(vid(p)); segs.append({"cut": p, "ss": max(0, pd - PREV_TAIL), "to": pd, "freeze": 0})
    if cd > LONG_CUT:
        ss, to = max(0.0, at - 4), min(cd, at + vlen + 3)
        if to - ss < 3: ss = max(0.0, to - 6)
    else:
        ss, to = 0.0, cd
    segs.append({"cut": cut, "ss": ss, "to": to, "freeze": 0})
    off = sum(s["to"] - s["ss"] + s["freeze"] for s in segs[:-1])
    pl = {"segs": segs, "voice_t": off + at - ss, "vlen": vlen, "prev": cue.get("prev")}
    extend(pl, flow, cut)
    return pl, problems


def extend(pl, flow, cut):
    """대사가 컷 끝을 넘으면 (전시에서는 다음 컷 위로 이어짐) 다음 컷 앞부분을 붙이고, 없으면 끝 화면을 멈춰 둠"""
    segs = pl["segs"]
    total = sum(s["to"] - s["ss"] + s["freeze"] for s in segs)
    over = pl["voice_t"] + pl["vlen"] + 0.8 - total
    if over <= 0: return
    pl["over_real"] = over > 0.8    # 말이 정말 컷 끝을 넘음 (아니면 끝 여유만)
    nx = next_cut(flow, cut)
    if nx and os.path.exists(vid(nx)):
        segs.append({"cut": nx, "ss": 0.0, "to": min(dur(vid(nx)), over + 0.7), "freeze": 0})
        pl["next"] = nx
    else:
        segs[-1]["freeze"] += over
        pl["next"] = None


def esc_txt(s):
    return s.replace("\r", "")


def render(n, cue, pl, line, amb, sfx, out_path):
    segs = pl["segs"]
    starts, t = [], 0.0
    for s in segs:
        starts.append(t); t += s["to"] - s["ss"] + s["freeze"]
    total = t
    nv = len(segs)
    inputs, chains, labels = [], [], []

    def add(path, start, length, vol, fin, fout, loop=False, skip=0.0):
        if length <= 0.02: return
        i = len(labels)
        inputs.extend((["-stream_loop", "-1"] if loop else []) + ["-i", P(*path.split("/"))])
        f = [f"[{nv + i}:a]aformat=sample_rates=48000:channel_layouts=stereo", f"atrim={skip:.3f}:{skip + length:.3f}",
             "asetpts=PTS-STARTPTS", f"volume={vol:.3f}"]
        if fin > 0 and skip == 0: f.append(f"afade=t=in:st=0:d={fin:.3f}")
        if fout > 0: f.append(f"afade=t=out:st={max(0, length - fout):.3f}:d={fout:.3f}")
        ms = int(start * 1000)
        f.append(f"adelay={ms}|{ms}")
        lab = f"a{i}"; chains.append(",".join(f) + f"[{lab}]"); labels.append(lab)

    for a in amb:   # 연속 구간마다 (멈춤은 앞 컷 소속)
        on = [s["cut"] in a["cuts"] for s in segs]; k = 0
        while k < nv:
            if not on[k]: k += 1; continue
            j = k
            while j + 1 < nv and on[j + 1]: j += 1
            s0 = starts[k]; e0 = starts[j] + segs[j]["to"] - segs[j]["ss"] + segs[j]["freeze"]
            fd = min(a.get("fade", 1.5), (e0 - s0) / 2)
            add(a["file"], s0, e0 - s0, a.get("vol", 1), fd, fd, loop=True)
            k = j + 1
    for i, sg in enumerate(segs):
        prev = segs[i - 1]["cut"] if i else None
        if sg.get("cue_key"):
            for s in sfx:
                if s["cut"] == sg["cue_key"] and os.path.exists(P(*s["file"].split("/"))):
                    st = starts[i] + sg["to"] - sg["ss"]
                    add(s["file"], st, min(dur(P(*s["file"].split("/"))), total - st), s.get("vol", 1), s.get("fin", 0) or 0, s.get("fout", 0) or 0)
        for s in sfx:
            if s["cut"] != sg["cut"] or (s.get("prev") and s["prev"] != prev): continue
            f = P(*s["file"].split("/"))
            if not os.path.exists(f): continue
            at = float(s["at"]); L = dur(f)
            if at >= sg["to"] or at + L <= sg["ss"]: continue
            skip = max(0.0, sg["ss"] - at)
            st = starts[i] + max(0.0, at - sg["ss"])
            if st >= total: continue
            add(s["file"], st, min(L - skip, total - st), s.get("vol", 1), s.get("fin", 0) or 0, s.get("fout", 0) or 0, skip=skip)

    vparts = []
    for k, sg in enumerate(segs):
        c = f"[{k}:v]trim=start={sg['ss']:.3f}:end={sg['to']:.3f},setpts=PTS-STARTPTS,scale=960:540,setsar=1,fps=24,format=yuv420p"
        if sg["freeze"] > 0: c += f",tpad=stop_mode=clone:stop_duration={sg['freeze']:.3f}"
        vparts.append(c + f"[v{k}]")
    cap_top = os.path.join(TMP, f"top_{n:03d}.txt"); cap_line = os.path.join(TMP, f"line_{n:03d}.txt")
    with open(cap_top, "w", encoding="utf-8") as fp:
        fp.write(esc_txt(pl["top"]))
    with open(cap_line, "w", encoding="utf-8") as fp:
        fp.write(esc_txt(line))
    vt0, vt1 = pl["voice_t"], pl["voice_t"] + pl["vlen"]
    draw = (f"drawtext=fontfile='{FONT}':textfile=top_{n:03d}.txt:fontsize=20:fontcolor=white:line_spacing=6:"
            f"box=1:boxcolor=black@0.6:boxborderw=8:x=12:y=12,"
            f"drawtext=fontfile='{FONT}':textfile=line_{n:03d}.txt:fontsize=34:fontcolor=yellow:"
            f"box=1:boxcolor=black@0.65:boxborderw=12:x=(w-text_w)/2:y=h-text_h-40:enable='between(t,{vt0:.2f},{vt1:.2f})'")
    vf = ";".join(vparts) + ";" + "".join(f"[v{k}]" for k in range(nv)) + f"concat=n={nv}:v=1:a=0,{draw}[v]"
    if labels:
        mix = "".join(f"[{l}]" for l in labels) + f"amix=inputs={len(labels)}:normalize=0:duration=longest,apad,atrim=0:{total:.3f},alimiter=limit=0.95[a]"
    else:
        mix = f"anullsrc=r=48000:cl=stereo,atrim=0:{total:.3f}[a]"
    fc = ";".join([vf] + chains + [mix])
    cmd = ["ffmpeg", "-v", "error", "-y"]
    for sg in segs: cmd += ["-i", vid(sg["cut"])]
    cmd += inputs + ["-filter_complex", fc, "-map", "[v]", "-map", "[a]", "-t", f"{total:.3f}", "-c:v", "libx264", "-crf", "26",
                     "-preset", "veryfast", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "160k", "-movflags", "+faststart", out_path]
    r = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace", cwd=TMP)
    if r.returncode: return f"ffmpeg 실패: {r.stderr[-800:]}"
    return None


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", default=None)
    ap.add_argument("--jobs", type=int, default=4)
    ap.add_argument("--html-only", action="store_true")
    a = ap.parse_args()
    cues, flow, vl = load()
    sfx, amb = cues["sfx"], cues["amb"]
    lines = {l["id"]: l for l in vl["lines"]}
    spk = {k: v.get("name", k) for k, v in vl["speakers"].items()}
    routes = route_map(flow)
    for d in (CLIPS, TMP): os.makedirs(d, exist_ok=True)

    vcues = [c for c in sfx if c["id"].startswith("v_")]
    order = [l["id"] for l in vl["lines"]]
    stem = lambda c: os.path.splitext(os.path.basename(c["file"]))[0]
    vnum = lambda s: (int("".join(ch for ch in s.split("_")[0][1:] if ch.isdigit()) or 0), s)
    vcues.sort(key=lambda c: (vnum(stem(c)), sfx.index(c)))

    rows, jobs, bad = [], [], []
    for n, c in enumerate(vcues, 1):
        st = stem(c); L = lines.get(st, {})
        text = L.get("text", "(voice_lines.json에 없음)"); who = spk.get(L.get("speaker"), L.get("speaker", "?"))
        pl, probs = plan(c, flow, amb, sfx)
        safe_cut = c["cut"].replace(">", "_")
        name = f"{n:03d}_{st}_{safe_cut}.mp4"
        tgt = c["cut"][4:] if c["cut"].startswith("cue>") else c["cut"]
        rt = routes.get(tgt, [])
        if not rt and c["cut"].startswith("cue>") and pl:
            rt = routes.get(pl["prev"], [])
        if not rt: probs = probs + ["지금 flow.json 경로 중 이 컷에 오는 길이 없음 (전시에서 안 들림)"]
        row = {"n": n, "stem": st, "text": text, "who": who, "cut": c["cut"], "at": c["at"], "vol": c.get("vol", 1),
               "prev": c.get("prev"), "file": name, "routes": rt, "problems": probs, "pl": pl}
        if pl:
            if c["cut"].startswith("cue>"):
                where = f"{pl['prev']} 끝에서 멈춤 {pl['hold']:.1f}초 동안 → {pl['target']}"
            else:
                where = f"{c['cut']} {float(c['at']):.2f}초" + (f" (앞 컷 {pl['prev']}일 때만)" if pl.get("prev") else "")
            if pl.get("over_real"):
                where += f" · 말이 컷 끝을 넘어 {pl['next']} 앞부분까지" if pl["next"] else " · 말이 컷 끝을 넘어 끝 화면 정지"
            pl["top"] = f"#{n}  {st}  |  {where}\n{who}: {text}"
            row["where"] = where
            if not a.html_only and (not a.only or a.only in st):
                jobs.append((n, c, pl, text, os.path.join(CLIPS, name)))
        else:
            row["where"] = c["cut"]
        if probs: bad.append((n, st, c["cut"], probs))
        rows.append(row)

    def run(j):
        n, c, pl, text, out = j
        err = render(n, c, pl, text, amb, sfx, out)
        print(f"#{n:03d} {os.path.basename(out)} {'OK' if not err else err}", flush=True)
        return err
    with ThreadPoolExecutor(a.jobs) as ex:
        errs = [e for e in ex.map(run, jobs) if e]

    write_html(rows, flow)
    print(f"\n대사 사건 {len(vcues)}개, 렌더 {len(jobs)}개, 실패 {len(errs)}개")
    for n, st, cut, probs in bad: print(f"  문제 #{n} {st} @ {cut}: {'; '.join(probs)}")
    print("페이지:", os.path.join(OUT, "index.html"))


def write_html(rows, flow):
    e = html.escape
    groups = {}
    for r in rows: groups.setdefault(r["stem"], []).append(r)
    css = """body{background:#14161a;color:#e6e6e6;font-family:'Malgun Gothic',sans-serif;margin:0;padding:24px 32px}
h1{font-size:22px;margin:0 0 6px}p.note{color:#9aa0a8;font-size:13px;margin:0 0 20px;line-height:1.6}
nav{display:flex;flex-wrap:wrap;gap:6px;margin-bottom:24px}nav a{background:#22262d;color:#cfd6e0;padding:4px 9px;border-radius:5px;font-size:12px;text-decoration:none}
nav a:hover{background:#2f3540}
section{margin-bottom:34px}section h2{font-size:18px;margin:0 0 4px;color:#fff}section .meta{color:#9aa0a8;font-size:13px;margin-bottom:12px}
.grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(480px,1fr));gap:14px}
.card{background:#1d2026;border:1px solid #2a2f37;border-radius:8px;padding:12px}
.card .h{display:flex;justify-content:space-between;align-items:baseline;gap:10px;margin-bottom:6px}
.card .cut{font-weight:bold;color:#ffd970;font-size:15px}.card .num{color:#6c737d;font-size:12px}
.card .rt{color:#aeb6c1;font-size:12px;line-height:1.5;margin:6px 0 8px}.card .rt div::before{content:'· '}
.card video{width:100%;border-radius:4px;background:#000}.bad{color:#ff8a7a;font-size:12px;margin-top:6px}
.who{display:inline-block;background:#2b3240;color:#cfe0ff;border-radius:4px;padding:1px 7px;font-size:12px;margin-right:6px}"""
    out = ["<!DOCTYPE html><html lang='ko'><head><meta charset='utf-8'><title>대사 장면 듣기 12/16</title>",
           f"<style>{css}</style></head><body>",
           "<h1>대사가 나오는 장면 모두 듣기 (12/16)</h1>",
           f"<p class='note'>대사 사건 {len(rows)}개 = 영상 {len(rows)}개. 대사 파일 순서(V번호)로 묶었어요. 같은 대사가 여러 컷에 있으면 컷마다 따로 있어요.<br>"
           "소리는 전시처럼 바탕 · 효과음 · 다른 대사까지 섞었어요 (대사 덕킹 · 분기 대기 시간은 빠짐). 14초가 넘는 컷은 대사 앞 4초 ~ 끝 뒤 3초만 잘랐어요.<br>"
           "대사가 나오는 동안 화면 아래에 노란 글자가 떠요. 출처: Assets/_Project/Data/sound_cues.json (v_ 사건), 대사 글 Art/Audio/voice/voice_lines.json. "
           "다시 만들기: python Tools/voice_scene_review.py</p><nav>"]
    for st, rs in groups.items():
        out.append(f"<a href='#{e(st)}'>{e(st.split('_')[0])} {e(rs[0]['text'][:14])}</a>")
    out.append("</nav>")
    for st, rs in groups.items():
        r0 = rs[0]
        out.append(f"<section id='{e(st)}'><h2><span class='who'>{e(r0['who'])}</span>{e(r0['text'])}</h2>"
                   f"<div class='meta'>{e(st)}.mp3 · 나오는 곳 {len(rs)}군데</div><div class='grid'>")
        for r in rs:
            rt = "".join(f"<div>{e(x)}</div>" for x in r["routes"][:4]) or "<div>(flow.json 경로에서 못 찾음)</div>"
            if len(r["routes"]) > 4: rt += f"<div>외 {len(r['routes']) - 4}곳</div>"
            bad = "".join(f"<div class='bad'>⚠ {e(p)}</div>" for p in r["problems"])
            vid_html = f"<video controls preload='none' src='clips/{e(r['file'])}'></video>" if r["pl"] else ""
            out.append(f"<div class='card'><div class='h'><span class='cut'>{e(r['where'])}</span><span class='num'>#{r['n']} · vol {r['vol']}</span></div>"
                       f"<div class='rt'>{rt}</div>{vid_html}{bad}</div>")
        out.append("</div></section>")
    out.append("</body></html>")
    with open(os.path.join(OUT, "index.html"), "w", encoding="utf-8") as fp:
        fp.write("\n".join(out))


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    main()
