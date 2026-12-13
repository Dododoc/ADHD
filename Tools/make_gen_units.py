"""생성 단위 영상 만들기 (12/11): 팀원 렌더(컷마다 mp4)를 mart_gen_units.json대로 붙이거나 나눈다.

  python Tools/make_gen_units.py [렌더 폴더]   (기본 Art/Video/A_1211/render/pillar)
결과: Art/Video/A_1211/units/<단위 id>.mp4 (렌더 그대로 1280x720 24fps, 소리 없음, yuv420p)
이미 있는 단위는 건너뜀. 렌더가 다 오지 않은 단위도 건너뜀(나중에 다시 돌리면 이어서 만듦).
"""
import json, os, subprocess, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
SRC = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "Art/Video/A_1211/render/pillar")
OUT = os.environ.get("UNITS_OUT") or os.path.join(ROOT, "Art/Video/A_1211/units")
os.makedirs(OUT, exist_ok=True)
SC = os.environ.get("UNITS_SCENE", "mart")   # 12/11 밤: 캠핑장도 (UNITS_SCENE=camp)
units = json.load(open(os.path.join(ROOT, f"Art/Blender/previz/{SC}_gen_units.json"), encoding="utf-8"))


def dur(f):
    return float(subprocess.check_output(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", f]).decode().strip())


made = wait = 0
for u in units:
    dst = os.path.join(OUT, u["id"].replace("/", "_") + ".mp4")
    if os.path.exists(dst): continue
    srcs = [os.path.join(SRC, f"{k}.mp4") for k, _, _ in u["parts"]]
    if not all(os.path.exists(s) for s in srcs):
        wait += 1; continue
    if len(srcs) == 1:
        k, i, n = u["parts"][0]
        d = dur(srcs[0]); a = d * (i - 1) / n; L = d / n
        cmd = ["ffmpeg", "-y", "-loglevel", "error", "-ss", f"{a:.3f}", "-i", srcs[0], "-t", f"{L:.3f}"]
    else:
        cmd = ["ffmpeg", "-y", "-loglevel", "error"]
        for s in srcs: cmd += ["-i", s]
        # 12/14: 렌더마다 크기가 달라(이 PC 1920 · 팀원 1280) 붙이기 전에 1280x720으로 맞춤
        cmd += ["-filter_complex", "".join(f"[{j}:v]scale=1280:720,setsar=1[s{j}];" for j in range(len(srcs))) + "".join(f"[s{j}]" for j in range(len(srcs))) + f"concat=n={len(srcs)}:v=1[v]", "-map", "[v]"]
    cmd += ["-an", "-r", "24", "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "18", dst]
    subprocess.check_call(cmd)
    made += 1
    print("UNIT", u["id"], f"{dur(dst):.1f}s", u["model"], flush=True)
print(f"만듦 {made} · 렌더 기다림 {wait} · 전체 {len(units)}")
