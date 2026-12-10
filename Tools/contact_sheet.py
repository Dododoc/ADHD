"""이름표 붙인 모아 보기 (12/10). 그림 여러 장을 격자로 묶고 왼쪽 위에 이름을 적는다.

  python Tools/contact_sheet.py <출력 앞부분> <열> <행> <그림> [<그림> ...]
    → <출력 앞부분>_0.png, _1.png ... (한 장에 열x행 개)
  python Tools/contact_sheet.py --strip <출력.png> <열> <이름> <그림> [...]
    → 한 컷의 여러 장을 한 장으로 (위 왼쪽에 컷 이름 하나)
"""
import os, sys
from PIL import Image, ImageDraw, ImageFont

FONT = next((f for f in ("C:/Windows/Fonts/malgunbd.ttf", "C:/Windows/Fonts/arialbd.ttf") if os.path.exists(f)), None)


def label(im, text, size=22):
    d = ImageDraw.Draw(im)
    f = ImageFont.truetype(FONT, size) if FONT else ImageFont.load_default()
    x0, y0, x1, y1 = d.textbbox((6, 4), text, font=f)
    d.rectangle((x0 - 4, y0 - 3, x1 + 4, y1 + 3), fill=(0, 0, 0))
    d.text((6, 4), text, fill=(255, 220, 0), font=f)


def grid(ims, cols, pad=4):
    w, h = ims[0].size
    rows = (len(ims) + cols - 1) // cols
    out = Image.new("RGB", (cols * w + (cols + 1) * pad, rows * h + (rows + 1) * pad), "white")
    for i, im in enumerate(ims):
        out.paste(im.resize((w, h)), (pad + (i % cols) * (w + pad), pad + (i // cols) * (h + pad)))
    return out


if __name__ == "__main__":
    a = sys.argv[1:]
    if a[0] == "--strip":
        out, cols, name, files = a[1], int(a[2]), a[3], a[4:]
        g = grid([Image.open(f).convert("RGB") for f in files], cols)
        label(g, name, 26); g.save(out)
    else:
        pre, cols, rows, files = a[0], int(a[1]), int(a[2]), a[3:]
        per = cols * rows
        for n in range(0, len(files), per):
            ims = []
            for f in files[n:n + per]:
                im = Image.open(f).convert("RGB"); label(im, os.path.splitext(os.path.basename(f))[0]); ims.append(im)
            grid(ims, cols).save(f"{pre}_{n // per}.png")
        print((len(files) + per - 1) // per, "sheets")
