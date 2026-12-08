"""시연용 영상 넣기 · 확인 (12/8).

Unity 아래 화면(LowerScreen)은 Art/Video/play/{컷}.mp4 가 있으면 그 영상을, 없으면 콘티 그림(Art/Renders/conti)을 튼다.
플레이 중에 넣어도 그 컷이 다음에 나올 때 바로 쓴다.

  python Tools/demo_videos.py list                 흐름에 나오는 컷 전부: 영상 / 콘티 / 없음
  python Tools/demo_videos.py put S0-2 Art/Video/mart/S0-2_v03_from_S0-12.mp4
                                                   고른 영상을 play/S0-2.mp4 로 (1280x720 · 24fps · H.264 · 소리 없음)
  python Tools/demo_videos.py remove S0-2          play/S0-2.mp4 를 지워 콘티로 되돌림 (원본은 그대로)
"""
import json, os, re, shutil, subprocess, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
PLAY = os.path.join(ROOT, "Art", "Video", "play")
CONTI = os.path.join(ROOT, "Art", "Renders", "conti")
CUT = re.compile(r"^[A-Z]{1,2}\d?[a-z]?-\d+[a-z]*$")


def flow_cuts():
    """flow.json에 나오는 컷 이름을 나오는 차례대로 (중복 없이)."""
    data = json.load(open(os.path.join(ROOT, "Assets", "_Project", "Data", "flow.json"), encoding="utf-8"))
    seen, out = set(), []

    def walk(x):
        if isinstance(x, str):
            if CUT.match(x) and x not in seen:
                seen.add(x); out.append(x)
        elif isinstance(x, list):
            for v in x: walk(v)
        elif isinstance(x, dict):
            for k, v in x.items():
                if k not in ("lines", "diary"): walk(v)
    walk(data)
    return out


def state(cut):
    if os.path.exists(os.path.join(PLAY, cut + ".mp4")): return "영상"
    if os.path.exists(os.path.join(CONTI, cut + "_start.png")): return "콘티"
    return "없음"


def cmd_list():
    cuts = flow_cuts()
    groups = {"영상": [], "콘티": [], "없음": []}
    for c in cuts: groups[state(c)].append(c)
    print(f"흐름의 컷 {len(cuts)}개: 영상 {len(groups['영상'])} · 콘티 {len(groups['콘티'])} · 없음 {len(groups['없음'])}")
    for k in ("영상", "없음"):
        if groups[k]: print(f"  {k}: " + " ".join(groups[k]))
    extra = sorted(f[:-4] for f in os.listdir(PLAY) if f.endswith(".mp4") and f[:-4] not in set(cuts))
    if extra: print("  play/ 에 있지만 흐름에 없는 이름: " + " ".join(extra))


def cmd_put(cut, src):
    if not os.path.exists(src): sys.exit(f"파일 없음: {src}")
    if cut not in flow_cuts(): print(f"주의: {cut} 은(는) 지금 flow.json에 없는 컷 이름")
    os.makedirs(PLAY, exist_ok=True)
    dst = os.path.join(PLAY, cut + ".mp4")
    tmp = dst + ".tmp.mp4"
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", src, "-an",
                    "-vf", "scale=1280:720:force_original_aspect_ratio=decrease,pad=1280:720:(ow-iw)/2:(oh-ih)/2,fps=24",
                    "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "18", "-movflags", "+faststart", tmp], check=True)
    shutil.move(tmp, dst)
    print(f"넣음: {os.path.relpath(dst, ROOT)}  ←  {os.path.relpath(os.path.abspath(src), ROOT)}")


def cmd_remove(cut):
    p = os.path.join(PLAY, cut + ".mp4")
    if os.path.exists(p): os.remove(p); print(f"지움: {os.path.relpath(p, ROOT)} (콘티로 재생)")
    else: print("play/ 에 없음")


if __name__ == "__main__":
    a = sys.argv[1:]
    if a[:1] == ["list"] or not a: cmd_list()
    elif a[0] == "put" and len(a) == 3: cmd_put(a[1], a[2])
    elif a[0] == "remove" and len(a) == 2: cmd_remove(a[1])
    else: print(__doc__)
