"""한 경로(컷 목록)를 sound_cues.json대로 소리까지 섞은 미리보기 mp4 (12/16).

Unity의 LowerScreenSound를 흉내 낸 것: 바탕(amb)은 연속된 컷 구간 동안 반복 + fade초 페이드,
사건(sfx · 대사)은 컷 시작 + at초에 한 번 (fin/fout · vol 반영, prev 조건 반영). 대사 덕킹 · 분기 대기 시간은 빼요.
쓰는 법: python Tools/sound_path_preview.py 이름 컷1 컷2 ...  → Art/Audio/work/team_1216/preview/이름.mp4
"""
import json, os, subprocess, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
P = lambda *a: os.path.join(ROOT, *a)


def dur(path):
    return float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", path],
                                capture_output=True, text=True).stdout.strip())


def main():
    name, cuts = sys.argv[1], sys.argv[2:]
    cues = json.load(open(P("Assets", "_Project", "Data", "sound_cues.json"), encoding="utf-8"))
    out_dir = P("Art", "Audio", "work", "team_1216", "preview"); os.makedirs(out_dir, exist_ok=True)
    vids = [P("Art", "Video", "play", c + ".mp4") for c in cuts]
    starts, t = [], 0.0
    for v in vids: starts.append(t); t += dur(v)
    total = t
    inputs, chains, labels = [], [], []

    def add(path, start, length, vol, fin, fout, loop=False):
        i = len(labels)
        inputs.extend((["-stream_loop", "-1"] if loop else []) + ["-i", P(*path.split("/"))])
        f = [f"[{len(vids) + i}:a]aformat=sample_rates=48000:channel_layouts=stereo", f"atrim=0:{length:.3f}", "asetpts=PTS-STARTPTS", f"volume={vol:.3f}"]
        if fin > 0: f.append(f"afade=t=in:st=0:d={fin:.3f}")
        if fout > 0: f.append(f"afade=t=out:st={max(0, length - fout):.3f}:d={fout:.3f}")
        f.append(f"adelay={int(start * 1000)}|{int(start * 1000)}")
        lab = f"a{i}"; chains.append(",".join(f) + f"[{lab}]"); labels.append(lab)

    for a in cues["amb"]:   # 연속 구간마다
        on = [c in a["cuts"] for c in cuts]; k = 0
        while k < len(cuts):
            if not on[k]: k += 1; continue
            j = k
            while j + 1 < len(cuts) and on[j + 1]: j += 1
            s, e = starts[k], starts[j] + dur(vids[j])
            add(a["file"], s, e - s, a.get("vol", 1), min(a.get("fade", 1.5), (e - s) / 2), min(a.get("fade", 1.5), (e - s) / 2), loop=True)
            k = j + 1
    for i, c in enumerate(cuts):
        prev = cuts[i - 1] if i else None
        for s in cues["sfx"]:
            if s["cut"] != c or (s.get("prev") and s["prev"] != prev): continue
            f = P(*s["file"].split("/"))
            if not os.path.exists(f): continue
            st = starts[i] + float(s["at"])
            if st >= total: continue
            ln = min(dur(f), total - st)
            add(s["file"], st, ln, s.get("vol", 1), s.get("fin", 0) or 0, s.get("fout", 0) or 0)
    # 클립마다 크기 · SAR · fps가 조금씩 달라 concat이 실패함 → 먼저 맞춤
    norm = ";".join(f"[{k}:v]scale=960:540,setsar=1,fps=24,format=yuv420p[v{k}]" for k in range(len(vids)))
    vf = norm + ";" + "".join(f"[v{k}]" for k in range(len(vids))) + f"concat=n={len(vids)}:v=1:a=0[v]"
    mix = "".join(f"[{l}]" for l in labels) + f"amix=inputs={len(labels)}:normalize=0:duration=longest,atrim=0:{total:.3f},alimiter=limit=0.95[a]"
    fc = ";".join([vf] + chains + [mix])
    cmd = ["ffmpeg", "-v", "error", "-y"]
    for v in vids: cmd += ["-i", v]
    cmd += inputs + ["-filter_complex", fc, "-map", "[v]", "-map", "[a]", "-c:v", "libx264", "-crf", "26", "-preset", "veryfast",
                     "-c:a", "aac", "-b:a", "160k", "-movflags", "+faststart", os.path.join(out_dir, name + ".mp4")]
    r = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace")
    if r.returncode: sys.exit(f"{name}: ffmpeg 실패\n" + r.stderr[-1500:])
    print(f"{name}.mp4  {total:.1f}s  소리 {len(labels)}개")


if __name__ == "__main__":
    main()
