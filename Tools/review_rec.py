# -*- coding: utf-8 -*-
"""검토 페이지용 Unity 녹화 (12/15). 위 · 아래 화면을 Unity가 실제로 그린 그대로 녹화해 컷 · 이음새 클립으로 자름.

  python Tools/review_rec.py plan          → Art/Review/review/rec/plan.json (전시 씬 FlowFinal이 갈 수 있는 63경로 중 모든 컷 · 이음새를 덮는 최소 경로)
  python Tools/review_rec.py run [--only r01]  → 경로마다 Unity 플레이 모드로 실제 시간 녹화 (rec/routes/<이름>.mp4 + .json). 이미 있으면 건너뜀
  python Tools/review_rec.py cut           → rec/cut/<컷>.mp4 · rec/seam/<앞>__<뒤>.mp4 · rec/index.json
  python Tools/build_review_page.py        → 페이지가 녹화 클립을 씀 (없으면 원본 영상, "원본" 표시)

녹화기: Assets/_Project/Scripts/Flow/ReviewRecorder.cs (rec/_job.json이 있을 때만 켜짐).
FlowFinal의 고르기 규칙: 마트 단어 → 갈래(초기 생각 + 꼬리 생각 한 쌍), 캠핑 생각 → 정해진 꼬리(FilmTail). 그래서 전시에서 실제로 나오는 경로는 9 × 7 = 63.
Unity 잠금: 다른 에이전트와 같이 쓰므로 LOCK 파일이 없을 때만 Unity를 씀 (경로 하나마다 잡고 풂).
"""
import json, os, subprocess, sys, time

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
P = lambda *a: os.path.join(ROOT, *a)
REC = P("Art", "Review", "review", "rec")
FFMPEG = os.environ.get("FFMPEG") or "ffmpeg"
LOCK = os.environ.get("UNITY_LOCK") or r"D:\ClaudeCode\tmp\claude\s\553316669509\scratchpad\unity.lock"
UNITY = ["unity", "command"]
PP = ["--project-path", "D:/Projects/ADHD/ADHD"]
HERE = os.path.dirname(os.path.abspath(__file__))
EDGE = 1.5

MART_INITIAL = [0, 1, 6, 2, 3, 4, 5, 7]
MART_TAIL = ["m_plenty", "m_list", "m_pricey", "m_bag", "m_yum", "m_team", "m_where", "m_mallow"]
CAMP_TAIL = ["c_warm", "c_wood", "c_family", "c_grad", "c_future", "c_laugh", "c_child", "c_asmr", "c_webtoon", "c_tomorrow",
             "c_star", "c_space", "c_pop", "c_insta", "c_table", "c_angry", "c_speaker", "c_minsu"]
FILM_TAIL = [2, 1, 10, 8, 16, 14, 4]


def flow():
    return json.load(open(P("Assets", "_Project", "Data", "flow.json"), encoding="utf-8"))


def durations():
    sys.path.insert(0, HERE)
    from build_review_page import probe
    play = P("Art", "Video", "play")
    return {n[:-4]: probe(os.path.join(play, n)) or 4 for n in os.listdir(play) if n.endswith(".mp4")}


def cue_of(F, a, b):
    cb = F.get("cue_before") or {}
    return cb.get(a + ">" + b) or cb.get(b)


def ff_route(F, m, c):
    """OriginalMediaArtFlow.Run과 같은 컷 순서 (마트 m: 0~7 갈래, 8 = 캔맥주 · 캠핑 c: 0~6)"""
    wr = lambda clips, r: [r] + clips if r and clips and clips[0] in F["hub_start"] else clips
    MX = F["mart"]["initial"][8 if m == 8 else MART_INITIAL[m]]
    mk = (MX.get("pick") or "m_cute") if m == 8 else MART_TAIL[m]
    MT = F["mart"]["tails"][mk]; MR = F["mart"]["results"][MT["result"]]
    CX = F["camp"]["initial"][c]; CT = F["camp"]["tails"][CAMP_TAIL[FILM_TAIL[c]]]; CR = F["camp"]["results"][CT["result"]]
    eid = F["ending_rule"][CR["family"]][MR["type"]]; E = F["endings"][eid]
    ec = E["clips"]
    if MR.get("extra") == "맥주" and E.get("맥주"): ec = E["맥주"]
    elif MR["type"] == "빠뜨림" and MR.get("drink") and E.get("drink"): ec = E["drink"]
    S = F["sequences"]
    return (S["opening"] + MX["approach"] + wr([x for x in MT["clips"] if x not in MX["approach"] and x not in MX.get("skip", [])], MX.get("return"))
            + S["to_checkout"] + (MT.get("cart") or MR.get("cart") or []) + S["to_camp"] + CX["approach"]
            + wr([x for x in CT["clips"] if x not in CX["approach"]], CX.get("return")) + S["burnt"] + ec + [F["diary"]["clip"]])


def keys(segs):
    k = {"c:" + s for s in segs}
    k |= {"s:" + a + ">" + b for a, b in zip(segs, segs[1:])}
    return k


def plan():
    F, D = flow(), durations()
    routes = []
    for m in range(9):
        for c in range(7):
            segs = ff_route(F, m, c)
            t = sum(D.get(s, 4) for s in segs) + sum((q.get("hold") or 0) + .35 for q in (cue_of(F, a, b) for a, b in zip(segs, segs[1:])) if q)
            routes.append({"m": m, "c": c, "segs": segs, "est": round(t), "keys": keys(segs)})
    left = set().union(*(r["keys"] for r in routes)); need = len(left); pick = []
    while left:
        b = max(routes, key=lambda r: len(r["keys"] & left) / r["est"])
        pick.append(b); left -= b["keys"]
    out = [{"name": f"r{i + 1:02d}_m{r['m']}_c{r['c']}", "m": r["m"], "c": r["c"], "est": r["est"], "segs": r["segs"]} for i, r in enumerate(pick)]
    os.makedirs(REC, exist_ok=True)
    json.dump({"routes": out, "all63": [{"m": r["m"], "c": r["c"], "segs": r["segs"]} for r in routes]}, open(os.path.join(REC, "plan.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(f"덮을 것 {need} (컷+이음새) → 경로 {len(out)}개, 영상만 {sum(r['est'] for r in out) / 60:.0f}분")


# ---------- Unity ----------
def u(*a, timeout=120):
    r = subprocess.run(UNITY + list(a) + PP, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=timeout)
    return (r.stdout or "") + (r.stderr or "")


def acquire():
    while os.path.exists(LOCK):
        time.sleep(30)
    open(LOCK, "w").write("recorder")


def release():
    try:
        if open(LOCK).read().strip() == "recorder": os.remove(LOCK)
    except OSError:
        pass


def playing():
    s = u("editor", "status")
    return "playMode: stopped" not in s


def run(only=None):
    pl = json.load(open(os.path.join(REC, "plan.json"), encoding="utf-8"))["routes"]
    ffmpeg = subprocess.run(["where", "ffmpeg"], capture_output=True, text=True, shell=True).stdout.splitlines()[0].strip()
    os.makedirs(os.path.join(REC, "routes"), exist_ok=True)
    for r in pl:
        if only and not r["name"].startswith(only): continue
        mp4 = os.path.join(REC, "routes", r["name"] + ".mp4")
        if os.path.exists(mp4): print("있음", r["name"]); continue
        acquire()
        try:
            t0 = time.time()
            print(subprocess.run(["unity", "status", "--until-ready"] + PP, capture_output=True, text=True, timeout=300).stdout[-200:])
            print(u("script", "eval", "--file", os.path.join(HERE, "review_rec_prep.cs"), timeout=120)[-300:])
            js = os.path.join(REC, "routes", r["name"] + ".json")
            if os.path.exists(js): os.remove(js)
            json.dump({"name": r["name"], "m": r["m"], "c": r["c"], "ffmpeg": ffmpeg, "maxSeconds": r["est"] + 480}, open(os.path.join(REC, "_job.json"), "w"))
            print(u("editor.playmode", "start"))
            while not os.path.exists(js) and time.time() - t0 < r["est"] + 600:
                time.sleep(10)
            u("editor.playmode", "stop")
            for _ in range(30):
                if not playing(): break
                time.sleep(2)
            if os.path.exists(os.path.join(REC, "_job.json")): os.remove(os.path.join(REC, "_job.json"))
            print(u("script", "eval", "--file", os.path.join(HERE, "review_rec_restore.cs"), timeout=120)[-200:])
            st = json.load(open(js, encoding="utf-8"))["status"] if os.path.exists(js) else "없음"
            print(f"{r['name']} {st} {time.time() - t0:.0f}초", flush=True)
        finally:
            release()


# ---------- 자르기 ----------
def clip(src, t0, t1, out):
    os.makedirs(os.path.dirname(out), exist_ok=True)
    subprocess.run([FFMPEG, "-y", "-loglevel", "error", "-ss", f"{max(0, t0):.3f}", "-i", src, "-t", f"{t1 - max(0, t0):.3f}",
                    "-c:v", "libx264", "-preset", "veryfast", "-crf", "23", "-pix_fmt", "yuv420p", "-movflags", "+faststart", "-an", out], check=True)


def safe(s):
    return s.replace("/", "_").replace(">", "__")


def cut():
    F, D = flow(), durations()
    idx = {"cut": {}, "seam": {}, "routes": {}}
    rdir = os.path.join(REC, "routes")
    names = sorted(n[:-5] for n in os.listdir(rdir) if n.endswith(".json")) if os.path.isdir(rdir) else []
    for name in names:
        R = json.load(open(os.path.join(rdir, name + ".json"), encoding="utf-8"))
        src = os.path.join(rdir, name + ".mp4")
        if R.get("status") != "done" or not os.path.exists(src): continue
        ev = [e for e in R["events"] if e["kind"] == "cut"]
        # 같은 컷이 이어서 두 번 알려지면(되감기 · 미리보기) 첫 것만
        starts = []
        for e in ev:
            if not starts or starts[-1][1] != e["v"]: starts.append((e["t"], e["v"]))
        end = R["seconds"]
        idx["routes"][name] = {"m": R["m"], "c": R["c"], "seconds": end, "cuts": [[round(t, 2), c] for t, c in starts]}
        for i, (t, c) in enumerate(starts):
            nt = starts[i + 1][0] if i + 1 < len(starts) else end
            if c not in idx["cut"]:
                t1 = min(nt, t + D.get(c, 4) + 20)
                out = os.path.join(REC, "cut", safe(c) + ".mp4")
                if not os.path.exists(out): clip(src, t, t1, out)
                prev = starts[i - 1][1] if i else None
                idx["cut"][c] = {"file": "cut/" + safe(c) + ".mp4", "route": name, "prev": prev, "at": round(t, 2), "len": round(t1 - t, 2)}
            if i:
                pt, pc = starts[i - 1]
                k = pc + ">" + c
                if k not in idx["seam"]:
                    a0 = max(pt, t - EDGE - ((cue_of(F, pc, c) or {}).get("hold") or 0) - .4)
                    out = os.path.join(REC, "seam", safe(k) + ".mp4")
                    if not os.path.exists(out): clip(src, a0, min(nt, t + EDGE), out)
                    idx["seam"][k] = {"file": "seam/" + safe(k) + ".mp4", "route": name, "b_at": round(t - a0, 2)}
    json.dump(idx, open(os.path.join(REC, "index.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(f"컷 {len(idx['cut'])} · 이음새 {len(idx['seam'])} (경로 녹화 {len(idx['routes'])})")


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else "plan"
    if cmd == "plan": plan()
    elif cmd == "run": run(sys.argv[3] if len(sys.argv) > 3 and sys.argv[2] == "--only" else None)
    elif cmd == "cut": cut()
