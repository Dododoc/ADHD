"""영상 안에서 사람이 뿅 생기거나 사라지는 곳을 그 자리만 녹여 넘기기 (12/14, 줄 C).

  PYTHONIOENCODING=utf-8 /c/Users/rlarj/AppData/Local/Programs/Python/Python313/python.exe Tools/finish_popfix.py [목록.json]

목록(기본 Art/Video/A_1211/check/seams_all_1214/popfix.json) = [{"cut": "MA-1", "frame": 74, "ev": "생김"|"사라짐",
  "box": [x1,y1,x2,y2](0~1), "frames": 8}, ...]  — frame은 사람이 처음 보이는 프레임(생김) / 처음 안 보이는 프레임(사라짐).
- 생김: frame부터 N프레임 동안, 그 자리(상자를 30% 넓힌 둥근 판, 가장자리 흐림)에 '사람이 없던 frame-1'을
  카메라 이동만큼 옮겨 덮고 점점 걷어 냄 → 사람이 서서히 나타남.
- 사라짐: frame 앞 N프레임 동안 그 자리에 '사람이 없어진 frame'을 옮겨 점점 짙게 덮음 → 서서히 사라짐.
- 카메라 이동 = 위상 상관으로 잰 평행 이동 (먼 사람 · 작은 자리라 이것으로 충분).
- 재생 폴더(Art/Video/play)는 읽기만. 결과는 Art/Video/play_xfade/<컷>.mp4 (새 폴더) + 비교 영상 check/seams_all_1214/popfix_<컷>_compare.mp4.
  재생 폴더에 넣을지는 메인 세션(줄 A)이 정한다.
"""
import json, os, subprocess, sys
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
PLAY = os.path.join(ROOT, "Art", "Video", "play")
OUTV = os.path.join(ROOT, "Art", "Video", "play_xfade")
CHECK = os.path.join(ROOT, "Art", "Video", "A_1211", "check", "seams_all_1214")
FPS = 24


def decode(path):
    pr = subprocess.run(["ffprobe", "-v", "error", "-select_streams", "v:0", "-show_entries", "stream=width,height", "-of", "csv=p=0", path],
                        capture_output=True, text=True)
    w, h = map(int, pr.stdout.strip().split(",")[:2])
    p = subprocess.Popen(["ffmpeg", "-v", "error", "-i", path, "-fps_mode", "passthrough", "-f", "rawvideo", "-pix_fmt", "rgb24", "-"], stdout=subprocess.PIPE)
    fr = []
    while True:
        b = p.stdout.read(w * h * 3)
        if len(b) < w * h * 3: break
        fr.append(np.frombuffer(b, np.uint8).reshape(h, w, 3).copy())
    p.wait()
    return fr, w, h


def encode(frames, out, crf=16):
    h, w = frames[0].shape[:2]
    p = subprocess.Popen(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{w}x{h}", "-r", str(FPS), "-i", "-",
                          "-c:v", "libx264", "-preset", "slow", "-crf", str(crf), "-pix_fmt", "yuv420p", "-movflags", "+faststart", out], stdin=subprocess.PIPE)
    for f in frames: p.stdin.write(np.ascontiguousarray(f).tobytes())
    p.stdin.close(); p.wait()


def gray_small(f):
    return np.asarray(Image.fromarray(f).resize((320, 180), Image.BOX), np.float32).mean(2)


def shift_px(a, b, w, h):
    """a → b 평행 이동 (픽셀, 원래 크기)"""
    ga, gb = gray_small(a), gray_small(b)
    win = np.outer(np.hanning(180), np.hanning(320))
    A = np.fft.fft2((ga - ga.mean()) * win); B = np.fft.fft2((gb - gb.mean()) * win)
    R = B * np.conj(A); R /= np.abs(R) + 1e-6
    r = np.fft.ifft2(R).real; i = np.unravel_index(np.argmax(r), r.shape)
    dy, dx = i[0] - (180 if i[0] > 90 else 0), i[1] - (320 if i[1] > 160 else 0)
    return dx * w / 320, dy * h / 180


def moved(img, dx, dy):
    sx, sy = int(round(dx)), int(round(dy))
    return np.roll(np.roll(img, sy, 0), sx, 1)


def mask(w, h, box, grow=0.3, feather=0.35):
    x1, y1, x2, y2 = box
    cx, cy = (x1 + x2) / 2 * w, (y1 + y2) / 2 * h
    rx, ry = (x2 - x1) * w * (0.5 + grow), (y2 - y1) * h * (0.5 + grow * 0.6)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    d = np.sqrt(((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2)
    m = np.clip((1 - d) / feather, 0, 1)
    return (m * m * (3 - 2 * m))[..., None]


def fix(frames, w, h, f, ev, box, n):
    m = mask(w, h, box)
    if ev == "생김":
        src = frames[max(0, f - 1)].astype(np.float32)
        for k in range(n):
            j = f + k
            if j >= len(frames): break
            dx, dy = shift_px(frames[max(0, f - 1)], frames[j], w, h)
            a = (1 - (k + 1) / (n + 1)) * m
            frames[j] = (moved(src, dx, dy) * a + frames[j].astype(np.float32) * (1 - a)).astype(np.uint8)
    else:
        src = frames[min(len(frames) - 1, f)].astype(np.float32)
        for k in range(n):
            j = f - n + k
            if j < 0: continue
            dx, dy = shift_px(frames[min(len(frames) - 1, f)], frames[j], w, h)
            a = ((k + 1) / (n + 1)) * m
            frames[j] = (moved(src, dx, dy) * a + frames[j].astype(np.float32) * (1 - a)).astype(np.uint8)


def main():
    lst = sys.argv[1] if len(sys.argv) > 1 else os.path.join(CHECK, "popfix.json")
    items = json.load(open(lst, encoding="utf-8"))
    os.makedirs(OUTV, exist_ok=True)
    by = {}
    for it in items: by.setdefault(it["cut"], []).append(it)
    for cut, its in by.items():
        src = os.path.join(PLAY, f"{cut}.mp4")
        frames, w, h = decode(src)
        orig = [f.copy() for f in frames]
        for it in its: fix(frames, w, h, int(it["frame"]), it["ev"], it["box"], int(it.get("frames", 8)))
        out = os.path.join(OUTV, f"{cut}.mp4")
        encode(frames, out)
        # 비교: 고친 곳 앞뒤 1.5초, 왼쪽 원본 · 오른쪽 고친 판, 반 크기
        cmp = []
        for it in its:
            a, b = max(0, it["frame"] - 36), min(len(frames), it["frame"] + 36)
            for j in range(a, b):
                L = np.asarray(Image.fromarray(orig[j]).resize((w // 2, h // 2)))
                R = np.asarray(Image.fromarray(frames[j]).resize((w // 2, h // 2)))
                cmp.append(np.concatenate([L, np.zeros((h // 2, 8, 3), np.uint8), R], 1))
            cmp += [np.zeros_like(cmp[-1])] * 6
        encode(cmp, os.path.join(CHECK, f"popfix_{cut}_compare.mp4"), crf=20)
        print(cut, len(its), "곳 →", out)


if __name__ == "__main__":
    main()
