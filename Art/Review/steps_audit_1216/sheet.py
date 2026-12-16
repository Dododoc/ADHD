# -*- coding: utf-8 -*-
"""컷 하나를 0.5초마다 한 장 그림으로 (라벨: 초 + 움직임 글자).  python sheet.py CUT [CUT ...] → sheets/CUT.png"""
import sys, os, subprocess, io, json
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from classify import line
ROOT = "D:/Projects/ADHD/ADHD"
HERE = os.path.dirname(os.path.abspath(__file__))
font = ImageFont.truetype("C:/Windows/Fonts/malgunbd.ttf", 16)
W, H, STEP, COLS = 256, 144, 0.5, 8
os.makedirs(os.path.join(HERE, "sheets"), exist_ok=True)
args = sys.argv[1:]
name = None
if args and args[0] == "-o": name, args = args[1], args[2:]
made = []
for cut in args:
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", f"{ROOT}/Art/Video/play/{cut}.mp4", "-vf", f"fps={1/STEP},scale={W}:{H}",
                          "-f", "rawvideo", "-pix_fmt", "rgb24", "-"], capture_output=True).stdout
    fr = np.frombuffer(raw, np.uint8).reshape(-1, H, W, 3)
    l = line(cut)
    tiles = []
    for k, f in enumerate(fr):
        t = k * STEP + STEP / 2   # fps 필터는 구간 가운데 프레임
        im = Image.fromarray(f.copy()); d = ImageDraw.Draw(im)
        i = min(len(l) - 1, int(t * 6)); seg = l[max(0, i - 1):i + 2]
        lab = f"{cut} {t:.2f}s {seg}"
        d.rectangle([0, 0, d.textlength(lab, font=font) + 8, 22], fill=(0, 0, 0)); d.text((4, 1), lab, font=font, fill=(255, 230, 80))
        tiles.append(im)
    rows = (len(tiles) + COLS - 1) // COLS
    sh = Image.new("RGB", (COLS * W, rows * H))
    for i, im in enumerate(tiles): sh.paste(im, ((i % COLS) * W, (i // COLS) * H))
    p = os.path.join(HERE, "sheets", f"{cut}.jpg"); sh.save(p); made.append(p)
if name:
    ims = [Image.open(p) for p in made]
    big = Image.new("RGB", (COLS * W, sum(i.height + 6 for i in ims)), (255, 0, 0)); y = 0
    for i in ims: big.paste(i, (0, y)); y += i.height + 6
    q = os.path.join(HERE, "sheets", name + ".jpg"); big.save(q); print(q)
else: print(made)
# 여러 컷을 한 장으로: python sheet.py -o NAME CUT CUT ...  (위 루프가 컷마다 만든 그림을 세로로 붙임)
