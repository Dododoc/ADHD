"""프리비즈 프레임을 컷별 영상으로 만들고, flow.json 순서대로 한 편으로 잇는다 (12/7).

  python Tools/previz_assemble.py            # 렌더된 컷 전부
  python Tools/previz_assemble.py --board    # 콘티: 컷마다 시작 · 가운데 · 끝 3장을 천천히 겹쳐 바꿈 → previz_board.mp4 / previz_board_view.html

입력: Art/Video/previz/frames/<컷>/f_*.png, Art/Video/previz/{mart,camp}_plan.json
출력: Art/Video/previz/cuts/<컷>.mp4 (위에 컷 이름 · 설명)
      Art/Video/previz/previz_full.mp4 (오른쪽 아래에 전체 시간)
      Art/Video/previz/previz_index.txt (컷마다 시작 시각 · 길이 · 구간)
각 컷은 한 번씩만 나온다. 순서: 차 안 → 오프닝 → 마트 허브의 생각마다 (다가가는 컷 → 돌아오는 컷 → 꼬리 생각 컷) → 계산대 → 캠핑장 가는 길 →
캠핑장 허브의 생각마다 → 탄 고기 → 엔딩 6개 (변형 포함) → 흐름에 없는 나머지 컷.
손으로 만든 움직임이 있는 컷은 그 영상을 쓴다 (HANDMADE).
"""
import json, os, subprocess, sys
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
PV = os.path.join(ROOT, "Art", "Video", "previz")
W, H = 640, 360
FONT = "C:/Windows/Fonts/malgun.ttf"
BOARD = "--board" in sys.argv
FR = "board" if BOARD else "frames"          # 프레임 폴더
TAG = "_board" if BOARD else ""
HANDMADE = {   # 컷: (영상, 시작 초, 끝 초)
    "S0-1": ("Art/Video/ref/S0-12_ref.mp4", 0.0, 6.0),
    "S0-2": ("Art/Video/ref/S0-12_ref.mp4", 6.0, 11.0),
    "S1-1": ("Art/Video/ref/S1-1_ref_v2.mp4", 0.0, None),
}


def run(cmd):
    r = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace")
    if r.returncode:
        print(r.stderr[-1500:]); raise SystemExit(f"ffmpeg 실패: {' '.join(cmd[:6])}")


def order():
    f = json.load(open(os.path.join(ROOT, "Assets", "_Project", "Data", "flow.json"), encoding="utf-8"))
    out = []

    def add(ids, sec):
        for i in ids or []:
            if i and i not in [o[0] for o in out]:
                out.append((i, sec))
    add(f.get("tutorial", {}).get("approach"), "차 안")
    add(f["sequences"]["opening"], "오프닝")
    for place, label in (("mart", "마트"), ("camp", "캠핑장")):
        hub = f[place]
        if place == "camp":
            add(f["sequences"]["to_checkout"], "계산대")
            add(f["sequences"]["to_camp"], "캠핑장 가는 길")
        for k, ini in enumerate(hub["initial"], 1):
            sec = f"{label} 생각 {k}: {ini['text']}"
            add(ini.get("approach"), sec); add([ini.get("return")], sec)
            for tail in ini.get("tails", []):
                tl = hub["tails"].get(tail, {})
                add(ini.get("routes", {}).get(tail) or tl.get("clips"), sec + f" → {tl.get('text', tail)}")
    add(f["sequences"]["burnt"], "탄 고기")
    for e, v in f["endings"].items():
        for key, ids in v.items():
            if isinstance(ids, list):
                add(ids, f"엔딩 {e} {v['name']}" + ("" if key == "clips" else f" ({key})"))
    return out


def caption(path, top, sub):
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    f1 = ImageFont.truetype(FONT, 17); f2 = ImageFont.truetype(FONT, 12)
    d.rectangle((0, 0, W, 44), fill=(0, 0, 0, 150))
    d.text((8, 3), top, font=f1, fill=(255, 230, 80, 255))
    d.text((8, 25), sub[:90], font=f2, fill=(235, 235, 235, 255))
    im.save(path)


def cut_video(cid, info, sec_label, n, total):
    os.makedirs(os.path.join(PV, "cuts"), exist_ok=True); os.makedirs(os.path.join(PV, "cap"), exist_ok=True)
    cap = os.path.join(PV, "cap", cid + ".png")
    desc = info.get("title") or info.get("note") or ""
    caption(cap, f"{cid}   ({n}/{total})   {sec_label}", ("[콘티: 시작·가운데·끝만] " if BOARD and cid not in HANDMADE else "") + desc)
    os.makedirs(os.path.join(PV, "cuts" + TAG), exist_ok=True)
    out = os.path.join(PV, "cuts" + TAG, cid + ".mp4")
    enc = ["-c:v", "libx264", "-pix_fmt", "yuv420p", "-r", "24", "-crf", "20", "-an", out]
    filt = f"[0:v]scale={W}:{H},fps=24,setsar=1[b];[b][1:v]overlay=0:0"
    if cid in HANDMADE:
        src, a, b = HANDMADE[cid]
        tr = ["-ss", str(a)] + (["-to", str(b)] if b else [])
        run(["ffmpeg", "-y", *tr, "-i", os.path.join(ROOT, src), "-i", cap, "-filter_complex", filt, *enc])
    elif info["still"]:
        fr = os.path.join(PV, FR, cid, "f_0000.png")
        run(["ffmpeg", "-y", "-loop", "1", "-t", str(info["sec"]), "-i", fr, "-i", cap, "-filter_complex", filt, *enc])
    elif BOARD:   # 시작 · 가운데 · 끝을 각자의 시각(0, 길이/2, 길이)에 두고 0.4초씩 겹쳐 바꿈
        keys = sorted(f for f in os.listdir(os.path.join(PV, FR, cid)) if f.endswith(".png"))
        ims = [Image.open(os.path.join(PV, FR, cid, k)).convert("RGB") for k in keys]
        sec = info["sec"]; at = [0.0, sec / 2, sec][-len(ims):] if len(ims) == 3 else [0.0, sec][:len(ims)]
        tmp = os.path.join(PV, "tmp_board"); os.makedirs(tmp, exist_ok=True)
        for f in os.listdir(tmp): os.remove(os.path.join(tmp, f))
        nf = int(round(sec * 12))
        for i in range(nf):
            t = i / 12
            bounds = [(at[k - 1] + at[k]) / 2 for k in range(1, len(at))]   # 바꾸는 시각
            j = sum(1 for b in bounds if t >= b - 0.2)                      # 지금 넘어가는 중이거나 넘어간 그림
            w = min(1.0, max(0.0, (t - (bounds[j - 1] - 0.2)) / 0.4)) if j > 0 else 1.0
            im = Image.blend(ims[j - 1], ims[j], w) if j > 0 and w < 1 else ims[j]
            im.save(os.path.join(tmp, f"f_{i:04d}.png"))
        run(["ffmpeg", "-y", "-framerate", "12", "-i", os.path.join(tmp, "f_%04d.png"), "-i", cap, "-filter_complex", filt, *enc])
    else:
        run(["ffmpeg", "-y", "-framerate", str(info.get("fps", 24)), "-i", os.path.join(PV, FR, cid, "f_%04d.png"), "-i", cap, "-filter_complex", filt, *enc])
    return out


def dur(p):
    r = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", p], capture_output=True, text=True)
    return float(r.stdout.strip())


def main():
    plan = {}
    for sc in ("mart", "camp"):
        p = os.path.join(PV, f"{sc}_plan{TAG}.json")
        if os.path.exists(p):
            plan.update(json.load(open(p, encoding="utf-8")))
    seq = order()
    listed = {c for c, _ in seq}
    seq += [(c, "흐름에 없는 컷") for c in plan if c not in listed]
    ready = [(c, s) for c, s in seq if c in HANDMADE or (c in plan and os.path.exists(os.path.join(PV, FR, c, "f_0000.png")))]
    missing = [c for c, _ in seq if c not in [r[0] for r in ready]]
    files, idx, rows, t = [], [], [], 0.0
    for n, (c, s) in enumerate(ready, 1):
        info = plan.get(c, {"still": False, "title": "", "note": "손으로 만든 움직임 (참고 영상)"})
        if c in HANDMADE: info = dict(info, note="손으로 만든 움직임 (참고 영상)")
        v = cut_video(c, info, s, n, len(ready)); d = dur(v)
        files.append(v); idx.append(f"{int(t // 60):02d}:{t % 60:05.2f}  {d:4.1f}초  {c:7s}  {s}")
        rows.append({"t": round(t, 3), "d": round(d, 3), "cut": c, "sec": s, "desc": info.get("title") or info.get("note") or "", "how": info.get("how", "")})
        t += d
        print("CUT", c, round(d, 2), flush=True)
    lst = os.path.join(PV, f"concat{TAG}.txt")
    open(lst, "w", encoding="utf-8").write("".join(f"file '{f.replace(os.sep, '/')}'\n" for f in files))
    full = os.path.join(PV, "previz_board.mp4" if BOARD else "previz_full.mp4")
    tc = "drawtext=fontfile='C\\:/Windows/Fonts/consola.ttf':text='%{pts\\:hms}':x=w-tw-8:y=h-th-8:fontsize=16:fontcolor=white:box=1:boxcolor=black@0.5"
    run(["ffmpeg", "-y", "-f", "concat", "-safe", "0", "-i", lst, "-vf", tc, "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "20", "-an", full])
    open(os.path.join(PV, f"previz{TAG}_index.txt"), "w", encoding="utf-8").write(
        f"전체 {int(t // 60)}분 {t % 60:.0f}초, 컷 {len(files)}개\n" + "\n".join(idx) + ("\n\n아직 없는 컷: " + " ".join(missing) if missing else "") + "\n")
    html = open(os.path.join(ROOT, "Tools", "previz_view.html"), encoding="utf-8").read()
    open(os.path.join(PV, f"previz{TAG}_view.html"), "w", encoding="utf-8").write(
        html.replace("/*ROWS*/[]", json.dumps(rows, ensure_ascii=False)).replace("/*MISSING*/[]", json.dumps(missing, ensure_ascii=False))
        .replace('src="previz_full.mp4"', f'src="{os.path.basename(full)}"'))
    print("FULL", full, round(t, 1), "missing", missing)


if __name__ == "__main__":
    main()
