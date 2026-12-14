"""폰 화면(사진첩 · 쇼핑 · 저장 목록 · 검색)에 넣을 사진을 우리 영상의 프레임에서 잘라 만든다 (12/14).

왜: 폰 속 사진도 영상과 같은 그림 톤이어야 어울린다. 새로 그리지 않고 재생 영상(Art/Video/play)에서 고른다.
  python Tools/make_phone_photos.py
결과: Assets/_Project/Art/Phone/Resources/PhonePhotos/{이름}.png (LowerScreenPhone.cs가 Resources로 읽음)
영상이 바뀌면 다시 돌린다. 자리(box)는 화면 비율 (x0, y0, x1, y1), 왼쪽 위 (0, 0).
12/14: ChatGPT로 만든 사진(Art/Concept/phone_photos_1214/, 카드 cards.html)이 있으면 그것이 우선한다
  A_mallow → mallow, B_lastcamp_grid(3×3) → 지난번 캠핑 사진들, C_saved_grid(3×3) → 인별 저장 목록, D_album → album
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


GPT = os.path.join(ROOT, "Art", "Concept", "phone_photos_1214")
# 격자 칸 번호(왼쪽 위부터 1~9) → 폰 사진 이름
GRID_B = {1: "tent", 2: "table", 3: "grill", 4: "fire", 5: "fire2", 6: "friends", 7: "tent2", 8: "sky", 9: "sky2"}
GRID_C = {1: "s_lamp", 2: "s_food", 3: "s_chair", 4: "s_coffee", 5: "s_cake", 6: "s_tent", 7: "s_ramen", 8: "s_trail", 9: "s_table"}


def gpt_file(stem):
    for ext in (".png", ".jpg", ".jpeg", ".webp"):
        p = os.path.join(GPT, stem + ext)
        if os.path.exists(p): return p
    return None


def bands(v, n=3):
    """밝은(흰 틈) 줄을 빼고 남은 구간 n개 (못 찾으면 n등분)"""
    import numpy as np
    white = v > 238
    runs, start = [], None
    for i, w in enumerate(list(white) + [True]):
        if not w and start is None: start = i
        if w and start is not None: runs.append((start, i)); start = None
    runs = sorted(sorted(runs, key=lambda r: r[1] - r[0], reverse=True)[:n])
    L = len(v)
    if len(runs) != n or min(r[1] - r[0] for r in runs) < L / n * 0.8: return [(L * k // n, L * (k + 1) // n) for k in range(n)]
    return runs


def split_grid(path, names):
    """3×3 격자를 칸마다 자름. 칸 사이 흰 틈을 찾아 빼고, 가장자리를 1%씩 더 깎음"""
    import numpy as np
    im = Image.open(path).convert("RGB"); a = np.asarray(im).astype(float).min(2)
    cols, rows = bands(a.mean(0)), bands(a.mean(1))
    for k, name in names.items():
        (y0, y1), (x0, x1) = rows[(k - 1) // 3], cols[(k - 1) % 3]
        mx, my = (x1 - x0) * 0.01, (y1 - y0) * 0.01
        tile = im.crop((int(x0 + mx), int(y0 + my), int(x1 - mx), int(y1 - my)))
        tile.thumbnail((640, 640), Image.LANCZOS); tile.save(os.path.join(OUT, name + ".png"))
        print(name, "←", os.path.basename(path), k, tile.size)


def use_gpt():
    a = gpt_file("A_mallow")
    if a:
        im = Image.open(a).convert("RGB"); im.thumbnail((900, 900), Image.LANCZOS); im.save(os.path.join(OUT, "mallow.png")); print("mallow ←", os.path.basename(a))
    b = gpt_file("B_lastcamp_grid")
    if b: split_grid(b, GRID_B)
    c = gpt_file("C_saved_grid")
    if c: split_grid(c, GRID_C)
    d = gpt_file("D_album")
    if d:
        im = Image.open(d).convert("RGB"); im.thumbnail((768, 768), Image.LANCZOS); im.save(os.path.join(OUT, "album.png")); print("album ←", os.path.basename(d))


def main():
    os.makedirs(OUT, exist_ok=True)
    if "--gpt-only" in sys.argv: return use_gpt()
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
    use_gpt()


if __name__ == "__main__":
    sys.exit(main())
