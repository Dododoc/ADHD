"""Blender 인물 네 칸 렌더(_이름_0~3.png, Tools/blender_people_turnaround.py)를 한 장으로 합친다 (12/9).
사람만 남게 칸마다 잘라 같은 높이로 늘려 붙이고, 전체를 한눈에 보는 all_people_blender.png도 만든다.

  python Tools/people_sheet_compose.py
결과: Art/Concept/characters/blender/<이름>.png, Art/Concept/characters/all_people_blender.png
"""
import glob, os, re
from PIL import Image, ImageChops, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
D = os.path.join(ROOT, "Art", "Concept", "characters", "blender")
BG = (107, 107, 112)


def crop(t):
    bg = Image.new("RGB", t.size, t.getpixel((2, 2)))
    bb = ImageChops.difference(t, bg).convert("L").point(lambda v: 255 if v > 12 else 0).getbbox()
    if bb:
        t = t.crop((max(0, bb[0] - 12), max(0, bb[1] - 12), min(t.width, bb[2] + 12), min(t.height, bb[3] + 12)))
    return t


def main():
    names = sorted({re.match(r"_(.+)_\d\.png", os.path.basename(f)).group(1) for f in glob.glob(os.path.join(D, "_*_?.png"))})
    font = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 28)
    for n in names:
        tiles = [crop(Image.open(os.path.join(D, f"_{n}_{k}.png")).convert("RGB")) for k in range(4)]
        H = 900
        tiles = [t.resize((max(1, int(t.width * H / t.height)), H), Image.LANCZOS) for t in tiles]
        out = Image.new("RGB", (sum(t.width for t in tiles) + 40 * 5, H + 80), BG); x = 40
        for t in tiles:
            out.paste(t, (x, 40)); x += t.width + 40
        out.save(os.path.join(D, f"{n}.png"))
        for k in range(4):
            os.remove(os.path.join(D, f"_{n}_{k}.png"))
    sheets = sorted(f for f in glob.glob(os.path.join(D, "CHR_*.png")))
    th = []
    for f in sheets:
        im = Image.open(f).convert("RGB"); t = im.resize((int(im.width * 300 / im.height), 300))
        ImageDraw.Draw(t).text((6, 2), os.path.basename(f)[4:-4], font=font, fill=(255, 240, 120)); th.append(t)
    cols = 4; W = max(t.width for t in th)
    g = Image.new("RGB", (W * cols, 300 * ((len(th) + cols - 1) // cols)), (20, 20, 20))
    for i, t in enumerate(th):
        g.paste(t, ((i % cols) * W, (i // cols) * 300))
    g.save(os.path.join(os.path.dirname(D), "all_people_blender.png"))
    print("COMPOSED", len(names), "sheets", len(sheets))


if __name__ == "__main__":
    main()
