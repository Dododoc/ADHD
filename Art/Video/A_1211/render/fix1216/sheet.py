"""12/16 비교 시트: python sheet.py out.jpg cols "라벨|영상|초,초,..." ...  (라벨마다 한 줄, PIL로 글자)"""
import sys, subprocess, io
from PIL import Image, ImageDraw, ImageFont
out, cols = sys.argv[1], int(sys.argv[2]); rows = []
F = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 18)
W = int(sys.argv[3]) if sys.argv[3].isdigit() else 400; specs = sys.argv[4:] if sys.argv[3].isdigit() else sys.argv[3:]
tiles = []
for sp in specs:
    lab, vid, ts = sp.split("|")
    for t in ts.split(","):
        r = subprocess.run(["ffmpeg", "-v", "error", "-ss", t, "-i", vid, "-frames:v", "1", "-f", "image2pipe", "-vcodec", "png", "-"], capture_output=True)
        try: im = Image.open(io.BytesIO(r.stdout)).convert("RGB")
        except Exception: im = Image.new("RGB", (16, 9))
        im = im.resize((W, W * im.height // im.width)); d = ImageDraw.Draw(im)
        txt = f"{lab} {float(t):.2f}s"; d.rectangle((0, 0, d.textlength(txt, font=F) + 8, 24), fill=(0, 0, 0)); d.text((4, 1), txt, font=F, fill=(255, 230, 120))
        tiles.append(im)
h = max(t.height for t in tiles); n = len(tiles); R = (n + cols - 1) // cols
S = Image.new("RGB", (cols * W + (cols - 1) * 4, R * h + (R - 1) * 4), (30, 30, 30))
for i, t in enumerate(tiles): S.paste(t, ((i % cols) * (W + 4), (i // cols) * (h + 4)))
S.save(out, quality=88); print(out, S.size)
