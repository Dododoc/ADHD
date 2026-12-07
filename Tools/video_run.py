"""영상을 Higgsfield MCP로 뽑을 때 쓰는 도구. 생성 자체는 MCP 도구(generate_video_batch)가 하고, 이 스크립트는 그 앞뒤를 맡는다.

사용:
  python Tools/video_run.py status              영상마다 그림이 준비됐는지, 영상이 이미 있는지, 다음에 뽑을 묶음
  python Tools/video_run.py uploads pilot        그 영상들에 필요한 그림 중 아직 올리지 않은 것 (pilot | ready | 영상 ID들)
  python Tools/video_run.py uploaded <파일> <media id>   올린 그림의 media id를 적어 둠 (Art/Video/media_ids.json)
  python Tools/video_run.py requests pilot       generate_video_batch에 넣을 요청을 Art/Video/_requests.json으로 (최대 12개)
  python Tools/video_run.py check S1-1           받은 영상 검사: 길이 · 크기, 첫 · 끝 프레임이 넣은 그림과 같은가, 비교 그림
  python Tools/video_run.py chain S0-1           그 영상의 마지막 프레임을 Art/Video/chain/S0-1_last.png로 뽑음 (이어지는 다음 영상의 시작 그림)
  python Tools/video_run.py finish S1-1          1920x1080 · 24fps · H.264로 변환 (Art/Video/final/)

입력: Art/Video/video_jobs.json (Tools/build_video_spec.py가 만든다), Art/Renders/keyframes/regen_1204.html (다시 뽑는 그림 목록)
규칙: 그림이 아직 다시 뽑히지 않은 영상은 준비되지 않은 것으로 본다 (그림 파일이 다시 뽑기 목록보다 오래됨).
이어 뽑기 (12/7): 끝 그림은 video_jobs.json의 end가 있는 영상에만 넣는다. chain_from이 하나인 영상은 완성 그림 대신 앞 영상의 마지막 프레임
      (Art/Video/chain/<앞 영상>_last.png)에서 시작한다. 그 파일이 없으면 "앞 영상 대기". 앞 영상이 여럿이면(갈래가 모이는 곳) 완성 그림에서 시작한다.
"""
import io
import json
import os
import re
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
J = lambda *p: os.path.join(ROOT, *p)
JOBS = J("Art", "Video", "video_jobs.json")
IDS = J("Art", "Video", "media_ids.json")
REGENS = [J("Art", "Renders", "keyframes", n) for n in ("regen_1204.html", "regen_opening.html", "regen_1205.html", "regen_todo_1205.html", "regen_1205c.html", "regen_1206.html", "regen_1206b.html", "regen_1206c.html", "regen_1206d.html", "regen_1206e.html", "regen_1206f.html", "regen_handle_hub.html", "regen_handle_hub3.html", "regen_handle_hub6.html", "regen_handle_test2.html", "regen_handle_test3.html", "regen_handle_test4.html", "regen_handle_test5.html", "regen_handle_test6.html", "regen_1207_m04.html", "regen_handle_test7.html", "regen_1207_m06.html", "regen_cart_rest.html", "regen_1207_mart_first.html", "regen_1207_camp_arrive.html")]   # 다시 뽑는 그림 목록들
BATCH = 12   # generate_video_batch 한 번의 최대 개수


def load():
    d = json.load(io.open(JOBS, encoding="utf-8"))
    return d, {j["id"]: j for j in d["jobs"]}


def pending_numbers():
    """다시 뽑기 목록에 있는데 아직 다시 뽑지 않은 번호. 다시 뽑은 것: 본 그림이 목록보다 새것이거나, 그 목록의 보관본(_{목록 이름}_b1)이 있음."""
    out = set()
    for page in REGENS:
        if not os.path.exists(page):
            continue
        t = os.path.getmtime(page)
        tag = re.match(r"regen_(.+)\.html$", os.path.basename(page)).group(1)
        nums = set(re.findall(r"<h2>\d+\. ([MC]\d+) ", io.open(page, encoding="utf-8").read()))   # 카드 전부 (md에는 편집 카드만 있음)
        nums -= {"M01"}   # 마트 허브는 고정 (스타일 기준으로만 목록에 들어감, 다시 뽑지 않음). 캠핑 허브 C01은 12/5에 집게 편집을 했으므로 그대로 검사
        for sc in ("mart", "camp"):
            folder = J("Art", "Renders", "keyframes", sc, "styled")
            names = os.listdir(folder)
            kept = {f.split("_")[0] for f in names if re.search(rf"_{tag}_b\d+\.png$", f)}
            for f in names:
                m = re.match(r"([MC]\d+)_[^_]+_(start|end)\.png$", f)   # 본 그림만
                if m and m.group(1) in nums and m.group(1) not in kept and os.path.getmtime(os.path.join(folder, f)) < t:
                    out.add(m.group(1))
    return out


def chain_file(job):
    """이어지는 영상이면 시작 그림으로 쓸 앞 영상의 마지막 프레임 경로 (저장소 기준). 아니면 None."""
    prev = job.get("chain_from") or []
    return f"Art/Video/chain/{prev[0]}_last.png" if len(prev) == 1 else None


def medias(job):
    """모델에 넣는 그림. 이어지는 영상은 시작 그림을 앞 영상의 마지막 프레임으로 바꾼다."""
    c = chain_file(job)
    return [dict(m, file=c) if c and m["role"] == "start_image" else m for m in job["request"]["medias"]]


def files(job):
    return [m["file"] for m in medias(job)]


def state(job, pend):
    c = chain_file(job)
    if c and not os.path.exists(J(c)):
        return "앞 영상 대기 " + job["chain_from"][0]
    miss = [f for f in files(job) if not os.path.exists(J(f))]
    if miss:
        return "그림 없음"
    wait = [n for n in ((None if c else job["start_no"]), job["end_no"]) if n and n in pend]
    if wait:
        return "그림 대기 " + "·".join(wait)
    return "준비됨"


def done(job):
    return os.path.exists(J(job["save"]))


def pick(args, d, by):
    pend = pending_numbers()
    if args == ["pilot"]:
        return [by[i] for i in d["pilot"]]
    if args == ["ready"]:
        return [j for j in d["jobs"] if state(j, pend) == "준비됨" and not done(j)]
    return [by[i] for i in args]


def media_ids():
    return json.load(io.open(IDS, encoding="utf-8")) if os.path.exists(IDS) else {}


def fresh(ids, f):
    """올린 뒤에 그림이 바뀌지 않았으면 그 media id."""
    e = ids.get(f)
    return e["id"] if e and abs(e["mtime"] - os.path.getmtime(J(f))) < 1 else None


def cmd_status(_):
    d, by = load()
    pend = pending_numbers()
    rows = [(j, state(j, pend)) for j in d["jobs"]]
    for j, s in rows:
        print(f"{j['id']:7s} {j['sec']:2d}초 {j['credits']:5.2f}  {j['kind']:5s} {'영상 있음' if done(j) else '-':6s} {s}  ({('앞 영상 ' + j['chain_from'][0]) if chain_file(j) else j['start_no']} → {j['end_no'] or '시작만'})")
    ready = [j for j, s in rows if s == "준비됨" and not done(j)]
    print(f"\n전체 {len(rows)}개 · 영상 있음 {sum(done(j) for j, _ in rows)} · 지금 뽑을 수 있음 {len(ready)} ({sum(j['credits'] for j in ready):g}크레딧) · 그림 대기 {sum(s.startswith('그림') for _, s in rows)} · 앞 영상 대기 {sum(s.startswith('앞 영상') for _, s in rows)}")
    print("먼저 뽑는 6개:", " ".join(f"{i}({state(by[i], pend)})" for i in d["pilot"]))
    if pend:
        print("아직 다시 뽑지 않은 그림:", " ".join(sorted(pend)))


def cmd_uploads(args):
    d, by = load()
    ids = media_ids()
    need = []
    for j in pick(args, d, by):
        for f in files(j):
            if f not in need and not fresh(ids, f):
                need.append(f)
    for f in need:
        print(f)
    print(f"# 올릴 그림 {len(need)}장", file=sys.stderr)


def cmd_uploaded(args):
    f, mid = args
    f = f.replace("\\", "/")
    ids = media_ids()
    ids[f] = {"id": mid, "mtime": os.path.getmtime(J(f))}
    json.dump(ids, io.open(IDS, "w", encoding="utf-8", newline="\n"), ensure_ascii=False, indent=1)
    print("ok", f)


def cmd_requests(args):
    d, by = load()
    ids = media_ids()
    pend = pending_numbers()
    jobs = pick(args, d, by)[:BATCH]
    reqs, total = [], 0
    for n, j in enumerate(jobs):
        s = state(j, pend)
        if s != "준비됨":
            raise SystemExit(f"{j['id']}: {s}")
        p = dict(j["request"], prompt=j["prompt"])
        p["medias"] = []
        for m in medias(j):
            mid = fresh(ids, m["file"])
            if not mid:
                raise SystemExit(f"{j['id']}: 그림을 아직 올리지 않음 (또는 올린 뒤 바뀜) {m['file']}")
            p["medias"].append({"role": m["role"], "value": mid})
        reqs.append({"index": n, "id": j["id"], "save": j["save"], "params": p})
        total += j["credits"]
    out = J("Art", "Video", "_requests.json")
    json.dump({"requests": reqs}, io.open(out, "w", encoding="utf-8", newline="\n"), ensure_ascii=False, indent=1)
    print(f"{len(reqs)}개 · 예상 {total:g}크레딧 → {out}")
    for r in reqs:
        print(f"  {r['index']:2d} {r['id']:7s} {r['params']['duration']}초")


def probe(path):
    o = subprocess.run(["ffprobe", "-v", "error", "-select_streams", "v:0", "-show_entries", "stream=width,height,r_frame_rate,nb_frames:format=duration",
                        "-of", "json", path], capture_output=True, text=True, check=True).stdout
    d = json.loads(o)
    s = d["streams"][0]
    a, b = s["r_frame_rate"].split("/")
    return {"w": s["width"], "h": s["height"], "fps": float(a) / float(b), "sec": float(d["format"]["duration"])}


def cmd_check(args):
    from PIL import Image, ImageChops, ImageStat
    d, by = load()
    os.makedirs(J("Art", "Video", "check"), exist_ok=True)
    for key in args:
        j = by[key]
        v = J(j["save"])
        if not os.path.exists(v):
            print(key, "영상 없음", j["save"])
            continue
        info = probe(v)
        first, last = J("Art", "Video", "check", key + "_first.png"), J("Art", "Video", "check", key + "_last.png")
        subprocess.run(["ffmpeg", "-y", "-v", "error", "-i", v, "-frames:v", "1", first], check=True)
        subprocess.run(["ffmpeg", "-y", "-v", "error", "-sseof", "-0.2", "-i", v, "-update", "1", "-q:v", "1", last], check=True)   # 마지막 프레임

        def diff(a, b):
            x = Image.open(a).convert("RGB").resize((480, 270))
            y = Image.open(b).convert("RGB").resize((480, 270))
            return sum(ImageStat.Stat(ImageChops.difference(x, y)).mean) / 3

        start = J(chain_file(j) or j["start"])
        goal = j["end"] or j.get("target")   # 끝 그림을 넣지 않은 영상은 끝 장면 기준과 견줌 (같은 구도에 이르렀는지만 봄, 경고는 내지 않음)
        pics = [(start, "넣은 시작"), (first, "영상 첫"), (last, "영상 끝")] + ([(J(goal), "넣은 끝" if j["end"] else "끝 장면 기준")] if goal else [])
        ds = diff(start, first)
        de = diff(J(goal), last) if goal else None
        sheet = Image.new("RGB", (480 * len(pics), 270))
        for n, (p, _) in enumerate(pics):
            sheet.paste(Image.open(p).convert("RGB").resize((480, 270)), (480 * n, 0))
        out = J("Art", "Video", "check", key + "_sheet.png")
        sheet.save(out)
        warn = []
        if abs(info["sec"] - j["sec"]) > 0.3:
            warn.append(f"길이 {info['sec']:.2f}초 (명세 {j['sec']}초)")
        if ds > 6:
            warn.append(f"첫 프레임이 시작 그림과 다름 ({ds:.1f})")
        if j["end"] and de > 8:
            warn.append(f"끝 프레임이 끝 그림과 다름 ({de:.1f})")
        print(f"{key:7s} {info['w']}x{info['h']} {info['fps']:.0f}fps {info['sec']:.2f}초  시작 차이 {ds:.1f}" + (f" · 끝 차이 {de:.1f}" if de is not None else "")
              + ("  ⚠ " + " / ".join(warn) if warn else "  ok") + f"  → {os.path.relpath(out, ROOT)}")
        if j["check"]:
            print("        눈으로 볼 것:", j["check"])


def cmd_chain(args):
    """영상의 마지막 프레임을 원래 크기 PNG로 뽑는다 (다음 영상의 시작 그림)."""
    d, by = load()
    os.makedirs(J("Art", "Video", "chain"), exist_ok=True)
    for key in args:
        v = J(by[key]["save"])
        if not os.path.exists(v):
            print(key, "영상 없음", by[key]["save"])
            continue
        out = J("Art", "Video", "chain", key + "_last.png")
        subprocess.run(["ffmpeg", "-y", "-v", "error", "-sseof", "-0.2", "-i", v, "-update", "1", out], check=True)
        nxt = [j["id"] for j in d["jobs"] if j.get("chain_from") == [key]]
        print("ok", os.path.relpath(out, ROOT), "→ 다음:", " ".join(nxt) or "-")


def cmd_finish(args):
    d, by = load()
    os.makedirs(J("Art", "Video", "final"), exist_ok=True)
    for key in args:
        j = by[key]
        out = J("Art", "Video", "final", key + ".mp4")
        subprocess.run(["ffmpeg", "-y", "-v", "error", "-i", J(j["save"]), "-an", "-vf", "scale=1920:1080:flags=lanczos,fps=24", "-c:v", "libx264", "-crf", "16",
                        "-preset", "slow", "-pix_fmt", "yuv420p", "-movflags", "+faststart", out], check=True)
        print("ok", os.path.relpath(out, ROOT))


if __name__ == "__main__":
    if len(sys.argv) < 2 or "cmd_" + sys.argv[1] not in globals():
        raise SystemExit(__doc__)
    globals()["cmd_" + sys.argv[1]](sys.argv[2:])
