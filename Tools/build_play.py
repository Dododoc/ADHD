"""아래 화면이 트는 영상 폴더(Art/Video/play/{컷}.mp4)를 채운다 (12/13 밤).

LowerScreen은 Art/Video/play/{컷}.mp4가 있으면 그 영상을, 없으면 콘티 그림을 튼다 (실행 중에 바꿔도 다음에 그 컷이 나올 때 바로 씀).
이 스크립트는 흐름(flow.json)에 나오는 컷마다 가장 나은 영상을 골라 컷 길이로 잘라 넣는다.

  고르는 순서: ① Art/Video/play_sources.json의 "cuts"에 적은 것 → ② "units"에 적은 생성 영상(받은 것)
               → ③ 그 단위의 바탕 렌더(units/idle_{장소}/{단위}.mp4) → ④ 컷 렌더 영상(아래 RENDER_DIRS) → ⑤ 없음(콘티 그림)
  생성 영상을 새로 받으면: play_sources.json의 "units"에 한 줄 넣고 다시 실행 → 그 단위의 컷만 다시 만든다.

  python Tools/build_play.py          # 바뀐 컷만 만듦
  python Tools/build_play.py --dry    # 무엇이 들어갈지만 보여 줌
  python Tools/build_play.py --all    # 전부 다시

출력: Art/Video/play/{컷}.mp4 (1280×720, 24fps, H.264, 소리 없음), Art/Video/play/_sources.json(컷마다 출처), _sources.txt(사람이 읽는 표)
"""
import json, os, subprocess, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
P = lambda *a: os.path.join(ROOT, *a)
PLAY = P("Art", "Video", "play")
MANI = P("Art", "Video", "play_sources.json")
NEW_RENDER_DIRS = ["Art/Video/A_1211/render/fix1212/mart_rest", "Art/Video/A_1211/render/fix1212/camp_rest"]
RENDER_DIRS = ["Art/Video/A_1211/render/joined", "Art/Video/A_1211/render/renders", "Art/Video/A_1211/render/idle_1211", "Art/Video/A_1211/units/idle_mart",
               "Art/Video/A_1211/units/idle_camp", "Art/Video/previz/cuts"]
DRY, ALL = "--dry" in sys.argv, "--all" in sys.argv


def flow_cuts():
    flow = json.load(open(P("Assets", "_Project", "Data", "flow.json"), encoding="utf-8"))
    used = set(sum(flow["sequences"].values(), []))
    used.update(flow.get("tutorial", {}).get("approach", []))   # 12/14: 맨 앞 차 안(O-2)이 빠져 있었음
    if flow.get("diary", {}).get("clip"): used.add(flow["diary"]["clip"])   # 12/14: 끝 일기장 영상(D-0r)
    for sc in ("mart", "camp"):
        for t in flow[sc]["tails"].values():
            used.update(t["clips"]); used.update(t.get("burnt", [])); used.update(t.get("cart", []))
        for ini in flow[sc]["initial"]:
            used.update(ini["approach"])
            if ini.get("return"): used.add(ini["return"])
            for v in ini.get("routes", {}).values(): used.update(v)
    for r in flow["mart"]["results"].values(): used.update(r["cart"])
    for en in flow["endings"].values():
        for k in ("clips", "맥주", "drink"): used.update(en.get(k, []))
    return sorted(used)


def nframes(path):
    r = subprocess.run(["ffprobe", "-v", "error", "-count_packets", "-select_streams", "v:0", "-show_entries",
                        "stream=nb_read_packets", "-of", "csv=p=0", path], capture_output=True, text=True)
    return int(r.stdout.strip() or 0)


def main():
    frames, place = {}, {}
    for sc in ("mart", "camp"):
        for c in json.load(open(P("Art", "Blender", "previz", f"{sc}_previz_cuts.json"), encoding="utf-8")):
            frames[c["cut"]], place[c["cut"]] = c["frames"], sc
    unit_of = {}
    for sc in ("mart", "camp"):
        for u in json.load(open(P("Art", "Blender", "previz", f"{sc}_gen_units.json"), encoding="utf-8")):
            if any(c not in frames for c in u["cuts"]): continue   # 원본 일부를 다시 뽑은 단위(C0-1t 등)는 건너뜀
            for c in u["cuts"]: unit_of.setdefault(c, (sc, u["id"], u["cuts"]))
    mani = json.load(open(MANI, encoding="utf-8"))
    old = json.load(open(os.path.join(PLAY, "_sources.json"), encoding="utf-8")) if os.path.exists(os.path.join(PLAY, "_sources.json")) else {}
    out, nlen = {}, {}

    def flen(f):
        if f not in nlen: nlen[f] = nframes(P(f))
        return nlen[f]

    for cut in flow_cuts():
        n = frames.get(cut, 0)
        src = None
        if cut in mani["cuts"]:
            m = mani["cuts"][cut]
            src = {"kind": m.get("kind", "gen"), "file": m["file"], "from": m.get("from", 0), "frames": m.get("frames", n), "note": m.get("note", "")}
        elif cut in unit_of and unit_of[cut][1] in mani["units"]:
            sc, uid, cuts = unit_of[cut]
            off = sum(frames[c] for c in cuts[:cuts.index(cut)])
            u = mani["units"][uid]
            if u:
                trim, extra = u.get("trim", 0), u.get("first_extra", 0)
                a = trim if cuts.index(cut) == 0 else off + extra    # trim: 원본 앞에서 버리는 프레임 (첫 컷이 짧아짐)
                b = off + n + extra
                src = {"kind": "gen", "file": u["file"], "from": max(0, a), "frames": b - max(0, a), "note": u.get("note", "")}
        if src is None:                                   # 이 PC의 새 렌더(기둥 사람 · 팔 없음)가 있으면 그것부터
            for d in NEW_RENDER_DIRS:
                f = f"{d}/{cut}.mp4"
                if os.path.exists(P(f)):
                    src = {"kind": "render", "file": f, "from": 0, "frames": n, "note": "새 렌더"}
                    break
        if src is None and cut in unit_of and not unit_of[cut][1].endswith("of2"):
            sc, uid, cuts = unit_of[cut]
            off = sum(frames[c] for c in cuts[:cuts.index(cut)])
            f = f"Art/Video/A_1211/units/idle_{sc}/{uid}.mp4"
            if os.path.exists(P(f)): src = {"kind": "render", "file": f, "from": off, "frames": n, "note": f"단위 {uid} 바탕 렌더"}
        if src is None:
            for d in RENDER_DIRS:
                f = f"{d}/{cut}.mp4"
                if os.path.exists(P(f)):
                    src = {"kind": "previz" if "previz" in d else "render", "file": f, "from": 0, "frames": n or flen(f), "note": ""}
                    break
        if src is None:
            out[cut] = {"kind": "conti", "file": "", "note": "영상 없음 → 콘티 그림"}
            continue
        if src["frames"] <= 0: src["frames"] = n
        have = flen(src["file"])
        if src["from"] + src["frames"] > have:          # 원본이 짧으면 마지막 프레임까지만
            src["frames"] = max(1, have - src["from"])
        src["mtime"] = int(os.path.getmtime(P(src["file"])))
        out[cut] = src

    os.makedirs(PLAY, exist_ok=True)
    made = 0
    for cut, s in out.items():
        if s["kind"] == "conti" or DRY: continue
        dst = os.path.join(PLAY, cut + ".mp4")
        if not ALL and os.path.exists(dst) and old.get(cut) == s: continue
        vf = (f"trim=start_frame={s['from']}:end_frame={s['from'] + s['frames']},setpts=PTS-STARTPTS,"
              "scale=1280:720:force_original_aspect_ratio=decrease,pad=1280:720:(ow-iw)/2:(oh-ih)/2,fps=24,format=yuv420p")
        r = subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", P(s["file"]), "-vf", vf, "-an", "-c:v", "libx264", "-crf", "20",
                            "-preset", "veryfast", "-movflags", "+faststart", dst + ".tmp.mp4"], capture_output=True, text=True)
        if r.returncode: print("실패", cut, r.stderr[-300:]); continue
        os.replace(dst + ".tmp.mp4", dst); made += 1
        print("만듦", cut, s["kind"], s["file"], s["from"], s["frames"])

    kinds = {}
    for s in out.values(): kinds[s["kind"]] = kinds.get(s["kind"], 0) + 1
    lines = [f"컷 {len(out)}개: " + ", ".join(f"{k} {v}" for k, v in sorted(kinds.items())), "",
             "컷\t종류\t출처\t시작 프레임\t프레임 수\t메모"]
    for cut, s in sorted(out.items(), key=lambda x: (x[1]["kind"], x[0])):
        lines.append(f"{cut}\t{s['kind']}\t{s['file']}\t{s.get('from', '')}\t{s.get('frames', '')}\t{s.get('note', '')}")
    if not DRY:
        json.dump(out, open(os.path.join(PLAY, "_sources.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        open(os.path.join(PLAY, "_sources.txt"), "w", encoding="utf-8").write("\n".join(lines) + "\n")
    print("\n".join(lines[:1]), f"· 새로 만든 영상 {made}개" if not DRY else "(시험)")
    if DRY: print("\n".join(lines[2:]))


main()
