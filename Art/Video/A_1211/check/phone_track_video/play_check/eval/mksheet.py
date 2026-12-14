import sys, os
from PIL import Image, ImageDraw, ImageFont
src, out, title = sys.argv[1], sys.argv[2], sys.argv[3]
f = ImageFont.truetype('C:/Windows/Fonts/malgun.ttf', 22)
logs = [l for l in open(os.path.join(src, 'log.txt'), encoding='utf-8').read().splitlines() if l[:1].isdigit()]
tiles = []
for i, l in enumerate(logs):
    im = Image.open(os.path.join(src, f'K0b_{i}.png')).convert('RGB'); W, H = im.size
    # 아래 화면 중 폰 주변만 확대 (2496x2160 화면의 아래 절반, 가운데)
    cx = W // 2; crop = im.crop((cx - 330, H // 2 + 330, cx + 330, H))
    crop = crop.resize((440, int(440 * crop.height / crop.width)))
    d = ImageDraw.Draw(crop); d.rectangle([0, 0, crop.width, 30], fill=(0, 0, 0))
    d.text((6, 2), l.split(' screen')[0].replace('target ', '목표 '), fill=(255, 255, 0), font=f)
    tiles.append(crop)
cols = 5; w, h = tiles[0].size; rows = (len(tiles) + cols - 1) // cols
s = Image.new('RGB', (w * cols, h * rows + 40), (20, 20, 20))
ImageDraw.Draw(s).text((8, 6), title, fill=(255, 255, 255), font=ImageFont.truetype('C:/Windows/Fonts/malgun.ttf', 26))
for i, t in enumerate(tiles): s.paste(t, ((i % cols) * w, 40 + (i // cols) * h))
s.save(out); print(out, s.size)
