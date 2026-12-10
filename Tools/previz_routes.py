"""프리비즈를 게임이 실제로 이어 붙이는 경로별 영상으로 만든다 (12/8).

  python Tools/previz_routes.py            # 마트 경로 전부 (+ 오프닝)
  python Tools/previz_routes.py M1-1 M1-2  # 이 컷들만 컷 영상을 새로 만들고, 경로 영상은 전부 다시 잇는다

입력: Art/Video/previz/frames/<컷>/f_*.png, Art/Video/previz/mart_plan.json,
      Art/Renders/paths/mart_seams.json (이음새 판정, Tools/blender_seam_check.py)
출력: Art/Video/previz/cuts_route/<컷>.mp4  (손으로 만든 참고 영상은 쓰지 않음: 모든 컷이 같은 프리비즈 색)
      Art/Video/previz/routes/<경로>.mp4    (컷 영상을 다시 인코딩 없이 이어 붙임)
      Art/Video/previz/previz_routes.html    (경로를 골라 보는 화면, 틀은 Tools/previz_routes_view.html)
"""
import json, os, subprocess, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from flow_routes import routes, flow
from previz_assemble import caption, run, dur, ROOT, PV, W, H

SEAM_NAME = {"BREAK": "끊김", "STILL": "정지 그림", "PHONE": "폰 근접"}


def cut_video(cid, info, force):
    out = os.path.join(PV, "cuts_route", cid + ".mp4")
    if os.path.exists(out) and not force:
        return out
    os.makedirs(os.path.dirname(out), exist_ok=True); os.makedirs(os.path.join(PV, "cap_route"), exist_ok=True)
    cap = os.path.join(PV, "cap_route", cid + ".png")
    caption(cap, cid, info.get("title") or info.get("note") or "")
    enc = ["-c:v", "libx264", "-pix_fmt", "yuv420p", "-r", "24", "-crf", "20", "-g", "24", "-an", out]
    filt = f"[0:v]scale={W}:{H},fps=24,setsar=1[b];[b][1:v]overlay=0:0"
    fr = os.path.join(PV, "frames", cid)
    if info["still"]:
        run(["ffmpeg", "-y", "-loop", "1", "-t", str(info["sec"]), "-i", os.path.join(fr, "f_0000.png"), "-i", cap, "-filter_complex", filt, *enc])
    else:
        run(["ffmpeg", "-y", "-framerate", str(info.get("fps", 24)), "-i", os.path.join(fr, "f_%04d.png"), "-i", cap, "-filter_complex", filt, *enc])
    return out


def main():
    only = set(sys.argv[1:])
    plan = json.load(open(os.path.join(PV, "mart_plan.json"), encoding="utf-8"))
    seams = {(s["from"], s["to"]): s for s in json.load(open(os.path.join(ROOT, "Art", "Renders", "paths", "mart_seams.json"), encoding="utf-8"))}
    opening = [c for c in flow()["sequences"]["opening"] if c in plan]
    rs = [{"key": "opening", "label": "오프닝: " + " → ".join(opening), "group": "오프닝", "cuts": opening, "split": len(opening)}]
    # 생각 문구는 Unity가 실제로 보여 주는 화면용 문구로 (screen_text.json: 초기 생각별 문구 → 기본 화면 문구 → 원문).
    # 12/9, 사용자: "맛있네 고치기로 했잖아, 피그마 생각 고친 게 반영 안 됐나?" → 뷰어만 flow.json 원문을 보여 주고 있었음
    stp = os.path.join(ROOT, "Assets", "_Project", "Data", "screen_text.json")
    st = json.load(open(stp, encoding="utf-8")) if os.path.exists(stp) else {}
    scr, byi = st.get("screen", {}), st.get("by_initial", {})
    F = flow()
    def _s(x, ini=None):
        return ((byi.get(ini) or {}).get(x) or scr.get(x) or x).replace(" / ", " ")
    for r, (ini, tk) in zip(routes("mart"), [(i["text"], k) for i in F["mart"]["initial"] for k in i["tails"]]):
        n = r["label"].split(":")[0]
        r["label"] = f"{n}: {_s(ini)} → {_s(F['mart']['tails'][tk]['text'], ini)}"
        r["group"] = r["label"].split(" → ")[0]
        rs.append(r)
    need = sorted({c for r in rs for c in r["cuts"]})
    lens = {}
    for c in need:
        if c not in plan or not os.path.exists(os.path.join(PV, "frames", c, "f_0000.png")):
            continue
        p = cut_video(c, plan[c], force=(not only) or c in only)
        lens[c] = dur(p)
        print("CUT", c, round(lens[c], 2), flush=True)
    os.makedirs(os.path.join(PV, "routes"), exist_ok=True)
    made, rows = {}, []
    for r in rs:
        cuts = [c for c in r["cuts"] if c in lens]
        sig = tuple(cuts)
        if sig not in made:   # 같은 컷 순서는 한 번만 만든다
            name = r["key"]
            lst = os.path.join(PV, "routes", name + ".txt")
            open(lst, "w", encoding="utf-8").write("".join(f"file '{os.path.join(PV, 'cuts_route', c + '.mp4').replace(os.sep, '/')}'\n" for c in cuts))
            run(["ffmpeg", "-y", "-f", "concat", "-safe", "0", "-i", lst, "-c", "copy", os.path.join(PV, "routes", name + ".mp4")])
            os.remove(lst); made[sig] = name
        t, items = 0.0, []
        for i, c in enumerate(cuts):
            seam = None
            if i:
                s = seams.get((cuts[i - 1], c))
                if s and s["kind"] in SEAM_NAME:
                    seam = {"tag": SEAM_NAME[s["kind"]], "kind": s["kind"], "why": "; ".join(map(str, s.get("why", [])))}
            info = plan[c]
            items.append({"cut": c, "t": round(t, 3), "d": round(lens[c], 3), "desc": info.get("title") or info.get("note") or "",
                          "how": info.get("how", ""), "still": info["still"], "after_tail": i >= r["split"], "seam": seam})
            t += lens[c]
        # ?v=만든 시각: 같은 이름 영상을 크롬이 예전 것으로 보여 주지 않게 (12/8 밤, 사용자: 고쳤는데 그대로인 것 같음)
        vf = os.path.join(PV, "routes", made[sig] + ".mp4")
        rows.append({"key": r["key"], "label": r["label"], "group": r["group"],
                     "file": "routes/" + made[sig] + ".mp4?v=" + str(int(os.path.getmtime(vf))),
                     "total": round(t, 2), "cuts": items, "missing": [c for c in r["cuts"] if c not in lens]})
    html = open(os.path.join(ROOT, "Tools", "previz_routes_view.html"), encoding="utf-8").read()
    out = os.path.join(PV, "previz_routes.html")
    sp = os.path.join(ROOT, "Tools", "previz_memo_status.json")   # 메모 처리 상태 (컷 + 메모 앞부분 → 반영 / 대기)
    status = json.load(open(sp, encoding="utf-8")) if os.path.exists(sp) else []
    open(out, "w", encoding="utf-8").write(html.replace("/*ROUTES*/[]", json.dumps(rows, ensure_ascii=False))
                                           .replace("/*STATUS*/[]", json.dumps(status, ensure_ascii=False)))
    print("ROUTES_DONE", len(rows), "routes", len(made), "videos", out)


if __name__ == "__main__":
    main()
