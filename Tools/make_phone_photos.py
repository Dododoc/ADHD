"""폰 화면(사진첩 · 쇼핑 · 저장 목록 · 검색)에 넣을 사진을 우리 영상의 프레임에서 잘라 만든다 (12/14).

왜: 폰 속 사진도 영상과 같은 그림 톤이어야 어울린다. 새로 그리지 않고 재생 영상(Art/Video/play)에서 고른다.
  python Tools/make_phone_photos.py
결과: Assets/_Project/Art/Phone/Resources/PhonePhotos/{이름}.png (LowerScreenPhone.cs가 Resources로 읽음)
영상이 바뀌면 다시 돌린다. 자리(box)는 화면 비율 (x0, y0, x1, y1), 왼쪽 위 (0, 0).
"""
import os, subprocess, sys
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PLAY = os.path.join(ROOT, "Art", "Video", "play")
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Phone", "Resources", "PhonePhotos")

# 이름: (컷, 끝에서 몇 초 전, (x0, y0, x1, y1))
PHOTOS = {
    "cat":       ("O-4",   0.3, (0.47, 0.50, 0.66, 0.80)),   # 주차장 옆 칸의 고양이
    "fire":      ("E3-2",  0.3, (0.30, 0.35, 0.62, 0.95)),
    "mallow":    ("E3-2",  0.3, (0.40, 0.22, 0.72, 0.80)),   # 꼬치를 불에 대는 사람 (마시멜로 굽기)
    "tent":      ("C1c-1", 0.3, (0.0, 0.0, 1.0, 1.0)),
    "tent2":     ("CA-6",  0.3, (0.0, 0.0, 0.55, 0.6)),
    "friends":   ("C2-1",  0.3, (0.0, 0.0, 0.45, 0.75)),
    "grill":     ("CA-6",  0.3, (0.45, 0.45, 0.90, 0.95)),
    "table":     ("C2-1",  0.3, (0.25, 0.45, 0.75, 0.95)),
    "camptable": ("CA-6",  0.3, (0.30, 0.38, 0.62, 0.72)),
    "sky":       ("C4-1",  0.3, (0.0, 0.0, 1.0, 1.0)),
    "sky2":      ("C1c-1", 0.3, (0.0, 0.0, 0.6, 0.45)),
    "fire2":     ("C1-1",  0.3, (0.50, 0.35, 0.80, 0.75)),
    "lake":      ("C1-1",  0.3, (0.0, 0.0, 1.0, 1.0)),
    "ramen":     ("M2-3s", 0.3, (0.15, 0.25, 0.85, 1.0)),
    "mart":      ("MA-3",  0.3, (0.0, 0.0, 1.0, 1.0)),
    "s_food":    ("CA-6",  0.3, (0.55, 0.50, 0.80, 0.80)),
    "s_lamp":    ("C1-1",  0.3, (0.0, 0.0, 0.45, 0.45)),
    "s_coffee":  ("C1-1",  0.3, (0.08, 0.55, 0.42, 0.90)),
    "s_tent":    ("E3-2",  0.3, (0.55, 0.30, 0.95, 0.85)),
    "s_grill":   ("C2-1",  0.3, (0.42, 0.55, 0.72, 0.98)),
    "s_chair":   ("C1c-1", 0.3, (0.40, 0.30, 0.75, 0.75)),
}


def frame(cut, before):
    src = os.path.join(PLAY, cut + ".mp4")
    tmp = os.path.join(OUT, "_frame.png")
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-sseof", f"-{before}", "-i", src, "-frames:v", "1", tmp], check=True)
    im = Image.open(tmp).convert("RGB"); im.load(); os.remove(tmp)
    return im


def main():
    os.makedirs(OUT, exist_ok=True)
    cache = {}
    for name, (cut, before, (x0, y0, x1, y1)) in PHOTOS.items():
        key = (cut, before)
        if key not in cache: cache[key] = frame(cut, before)
        im = cache[key]; W, H = im.size
        crop = im.crop((int(x0 * W), int(y0 * H), int(x1 * W), int(y1 * H)))
        s = 640 / max(crop.size)
        crop = crop.resize((max(1, int(crop.width * s)), max(1, int(crop.height * s))), Image.LANCZOS)
        crop.save(os.path.join(OUT, name + ".png"))
        print(name, cut, crop.size)


if __name__ == "__main__":
    sys.exit(main())
