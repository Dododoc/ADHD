"""업스케일 결과로 Art/Video/play_hd/{컷}.mp4를 채운다 (12/14, 줄 C).

팀원 PC ComfyUI(SeedVR2)가 생성 원본 영상을 통째로 1080p로 올려 보내면(이름: <원본 이름>_00001_.mp4),
재생 폴더와 똑같이 컷마다 잘라 넣는다. 어디를 자를지는 Art/Video/play/_sources.json(재생 폴더가 지금 쓰는 출처)을 그대로 따름
→ 재생 폴더의 자르는 점이 바뀌어도 이 스크립트만 다시 돌리면 됨 (업스케일을 다시 할 필요 없음).

  python Tools/finish_hd_build.py <결과 폴더> [--dry] [--out <폴더>]

- 결과 폴더 안의 <원본 이름>_NNNNN_.mp4 중 번호가 가장 큰 것을 씀
- 1922×1080(854×480 × 2.25)은 양옆 1픽셀씩 잘라 1920×1080, 24fps, H.264, 소리 없음
- 업스케일 영상의 프레임 수가 원본과 다르면 그 원본의 컷은 만들지 않고 알림
- 재생 폴더(Art/Video/play)는 읽기만 함
"""
import json, os, re, subprocess, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
P = lambda *a: os.path.join(ROOT, *a)
SRC = P("Art", "Video", "play", "_sources.json")


def nframes(path):
    r = subprocess.run(["ffprobe", "-v", "error", "-count_packets", "-select_streams", "v:0", "-show_entries",
                        "stream=nb_read_packets", "-of", "csv=p=0", path], capture_output=True, text=True)
    return int(r.stdout.strip() or 0)


def main():
    if len(sys.argv) < 2: print(__doc__); sys.exit(1)
    res_dir = sys.argv[1]; dry = "--dry" in sys.argv
    out = sys.argv[sys.argv.index("--out") + 1] if "--out" in sys.argv else P("Art", "Video", "play_hd")
    hd = {}
    for f in os.listdir(res_dir):
        m = re.match(r"(.+)_(\d{5})_\.mp4$", f)
        if m and (m.group(1) not in hd or m.group(2) > hd[m.group(1)][0]): hd[m.group(1)] = (m.group(2), os.path.join(res_dir, f))
    src = json.load(open(SRC, encoding="utf-8"))
    os.makedirs(out, exist_ok=True)
    made, skipped, bad = [], [], {}
    for cut, s in sorted(src.items()):
        stem = os.path.splitext(os.path.basename(s.get("file") or ""))[0]
        if stem not in hd: skipped.append(cut); continue
        hp = hd[stem][1]
        if stem not in bad:
            a, b = nframes(P(s["file"])), nframes(hp)
            bad[stem] = None if a == b else f"원본 {a}프레임 vs 업스케일 {b}프레임"
        if bad[stem]: print(f"건너뜀 {cut}: {bad[stem]} ({stem})"); continue
        dst = os.path.join(out, cut + ".mp4")
        vf = (f"trim=start_frame={s['from']}:end_frame={s['from'] + s['frames']},setpts=PTS-STARTPTS,"
              "crop=1920:1080,fps=24,format=yuv420p")
        if dry: print("만들 것", cut, "←", os.path.basename(hp), s["from"], s["frames"]); made.append(cut); continue
        r = subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", hp, "-vf", vf, "-an", "-c:v", "libx264", "-crf", "16", "-preset", "medium",
                            "-movflags", "+faststart", dst + ".tmp.mp4"], capture_output=True, text=True)
        if r.returncode: print("실패", cut, r.stderr[-300:]); continue
        os.replace(dst + ".tmp.mp4", dst); made.append(cut)
        print("만듦", cut, nframes(dst), "프레임")
    if not dry:
        meta = {c: dict(src[c], hd=os.path.basename(hd[os.path.splitext(os.path.basename(src[c]["file"]))[0]][1])) for c in made}
        json.dump(meta, open(os.path.join(out, "_sources.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(f"만든 컷 {len(made)}개, 업스케일이 없어 건너뛴 컷 {len(skipped)}개")


if __name__ == "__main__":
    main()
