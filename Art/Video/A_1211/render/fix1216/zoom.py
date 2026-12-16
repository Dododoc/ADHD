"""python zoom.py 영상 out.jpg x0 y0 x1 y1 초,초,..  (854x480 기준 잘라 키움)"""
import sys, subprocess, io
from PIL import Image, ImageDraw, ImageFont
F = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 16)
v, out, box, ts = sys.argv[1], sys.argv[2], tuple(int(x) for x in sys.argv[3:7]), sys.argv[7].split(",")
tiles = []
for t in ts:
    r = subprocess.run(["ffmpeg", "-v", "error", "-ss", t, "-i", v, "-frames:v", "1", "-vf", "scale=854:480", "-f", "image2pipe", "-vcodec", "png", "-"], capture_output=True)
    im = Image.open(io.BytesIO(r.stdout)).convert("RGB").crop(box); s = 330 / im.width
    im = im.resize((330, int(im.height * s)), Image.LANCZOS); d = ImageDraw.Draw(im); d.rectangle((0, 0, 60, 20), fill=0); d.text((3, 1), f"{float(t):.2f}s", font=F, fill=(255, 230, 120)); tiles.append(im)
c = 6; R = (len(tiles) + c - 1) // c; h = tiles[0].height
S = Image.new("RGB", (c * 330, R * h)); [S.paste(t, ((i % c) * 330, (i // c) * h)) for i, t in enumerate(tiles)]; S.save(out, quality=90)
