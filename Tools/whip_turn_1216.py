# -*- coding: utf-8 -*-
"""12/16 오후 사용자: "T-1c, T-1b 고기 타는 거 돌아보는 장면을 더 빨리 해줘. 휙 돌아보는 느낌으로"
지금 재생 영상(Art/Video/play/<컷>.mp4)에서: 앞 머무름 12프레임만 남기고 → 돌아보는 구간을 3배속(세 프레임 평균 = 움직임 흐림) → 그릴을 보는 끝 36프레임.
(앞에서 "야 고기 타잖아!"를 듣고 눈을 깜빡인 뒤라 오래 서 있을 까닭이 없음) 소리 · 생각 · 대사가 없는 컷이라 다른 시각은 안 바뀜.
  python Tools/whip_turn_1216.py   → Art/Video/A_1211/pace1216/<컷>_whip.mp4, play_sources.json cuts, build_play
"""
import json, os, subprocess, sys
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import pace_1216 as p

# 컷: (지금 프레임 수, 앞에 남길 끝, 돌기 시작, 돌기 끝, 영상 끝까지 남길 마지막 프레임)
SPEC = {"T-1b": (132, 12, 36, 96, 132), "T-1c": (120, 12, 30, 84, 120)}
STEP = 3


def frames(c, n):
    dec = subprocess.Popen(["ffmpeg", "-v", "error", "-i", os.path.join(p.PLAY, c + ".mp4"), "-fps_mode", "passthrough", "-f", "rawvideo",
                            "-pix_fmt", "rgb24", "-"], stdout=subprocess.PIPE)
    fs, size = [], p.W * p.H * 3
    while True:
        b = dec.stdout.read(size)
        if len(b) < size: break
        fs.append(np.frombuffer(b, np.uint8).reshape(p.H, p.W, 3))
    dec.wait()
    assert len(fs) == n, (c, len(fs))
    return fs


def main():
    m = json.load(open(p.MANI, encoding="utf-8"))
    for c, (n, head, t0, t1, end) in SPEC.items():
        if c in m["cuts"] and "whip" in m["cuts"][c].get("file", ""): print("이미 함", c); continue
        fs = frames(c, n)
        out = fs[:head]
        for k in range(t0, t1, STEP):
            out.append(np.mean(np.stack(fs[k:k + STEP]).astype(np.float32), axis=0).astype(np.uint8))
        out += fs[t1:end]
        dst = os.path.join(p.OUT, c + "_whip.mp4")
        enc = subprocess.Popen(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{p.W}x{p.H}", "-r", "24", "-i", "-",
                                "-c:v", "libx264", "-crf", "15", "-preset", "slow", "-pix_fmt", "yuv420p", dst], stdin=subprocess.PIPE)
        for f in out: enc.stdin.write(f.tobytes())
        enc.stdin.close(); enc.wait()
        m["cuts"][c] = {"file": os.path.relpath(dst, p.ROOT).replace("\\", "/"), "from": 0, "frames": len(out),
                        "note": f"12/16 오후 휙 돌아보기: 앞 {head} + 돌기 {t0}~{t1} {STEP}배속(평균 흐림) + 끝 {t1}~{end} (Tools/whip_turn_1216.py). 예전: units"}
        print(c, n, "→", len(out))
    json.dump(m, open(p.MANI, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    subprocess.run([sys.executable, p.P("Tools", "build_play.py")], check=True)


if __name__ == "__main__":
    main()
