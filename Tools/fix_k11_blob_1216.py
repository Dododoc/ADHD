# -*- coding: utf-8 -*-
"""계산대 앞 걷기(K1-1a · K1-1m · K1-1n) 검은 덩어리 지우기 (12/16, 사용자: 맥주 경로에서 검은 물체가 생겼다 사라짐)

원인: Tools/fix_play_frames_1215.py phone 모드가 폰을 내린 뒤 바닥 반사를 폰 화면으로 잡아 (13,13,14)로 칠함
      → 재생 출처 Art/Video/A_1211/pace1215/K1-1{a,m,n}_pace.mp4 의 f74, f86~98 (세 파일 같은 영상).
고침: 그 프레임들에서 화면 아래쪽 아주 검은 픽셀(최대 채널 < 24) + 가장자리 3px만, 원래 생성 영상의 같은 프레임(f + 300)으로 채움.
조사: Art/Review/blackobj_1216/. 고치기 전 파일은 같은 폴더에 *_before1216.mp4
  python Tools/fix_k11_blob_1216.py
"""
import os, shutil, subprocess
import numpy as np
from PIL import Image, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
P = lambda *a: os.path.join(ROOT, *a)
SRC = P("Art", "Video", "A_1211", "gen_fix_mart", "K0h-1+K1-1_sd25_hand.mp4")
BAD = [74] + list(range(86, 99))
OFF = 300


def read_frames(path, w=1280, h=720):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-vf", f"scale={w}:{h}", "-f", "rawvideo", "-pix_fmt", "rgb24", "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.uint8).reshape(-1, h, w, 3).copy()


def main():
    src = read_frames(SRC)
    done = {}
    for c in ("K1-1a", "K1-1m", "K1-1n"):
        f = P("Art", "Video", "A_1211", "pace1215", f"{c}_pace.mp4")
        bak = f.replace(".mp4", "_before1216.mp4")
        if not os.path.exists(bak): shutil.copy(f, bak)
        v = read_frames(bak)
        key = v.tobytes()[:2_000_000]
        if key in done: out = done[key]
        else:
            out = v.copy(); n = 0
            for k in BAD:
                m = (v[k].max(axis=2) < 24); m[: v.shape[1] // 2] = False
                mi = Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(7))
                m = np.array(mi) > 0
                out[k][m] = src[k + OFF][m]; n += int(m.sum())
            print(c, "고친 픽셀", n)
            done[key] = out
        p = subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", "1280x720", "-r", "24", "-i", "-",
                            "-c:v", "libx264", "-crf", "16", "-preset", "slow", "-pix_fmt", "yuv420p", f], input=out.tobytes(), check=True)
        print("썼어요", c, len(out), "프레임")


if __name__ == "__main__":
    main()
