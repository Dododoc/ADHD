"""Convert the twelve generated ink studies to reliefs for the FlowFinal flight.
No image or billboard is rendered at runtime. Each record is a single grain.
"""
import argparse
from pathlib import Path

import numpy as np
from PIL import Image


# Atlas tile, home centre (from top left), rest width, rest Z, grain budget.
# Narrow depth strips are reserved for the final view through the foreground.
LAYERS = {
    "Memo": [(0,.241,.603,.282,17,24000), (1,.345,.302,.124,23,11000),
             (2,.405,.491,.194,34,24000), (3,.574,.529,.122,44,15500)],
    "Feline": [(4,.823,.477,.204,17,19000), (5,.663,.693,.144,23,11500),
               (7,.565,.36,.091,31,10500), (6,.438,.536,.141,43,20500)],
    "Solitude": [(9,.799,.401,.244,17,23300), (8,.678,.624,.111,23,13200),
                 (10,.49,.338,.264,32,9800), (11,.539,.496,.177,44,19600)],
    "Meat": [(10,.587,.342,.221,27,9000), (14,.433,.53,.169,41,20600)],
    "Bricks": [(13,.63,.411,.173,28,16800), (12,.447,.518,.172,43,23200)],
    "Sale": [(1,.553,.54,.115,41,12300)],
    "Phone": [(15,.39,.4,.122,28,12600), (0,.565,.519,.17,44,20700)],
    "Tent": [(9,.693,.49,.19,29,14300), (16,.463,.553,.103,43,15200)],
    "Beer": [(22,.576,.455,.136,37,18500)],
    "Family": [(8,.323,.488,.09,24,9200), (21,.556,.511,.165,43,20700)],
    "Fire": [(9,.36,.492,.18,26,12900), (16,.564,.517,.126,41,18700)],
    "Smoke": [(14,.655,.63,.136,25,13400), (17,.447,.47,.127,42,16700)],
    "Calendar": [(15,.395,.545,.124,28,9700), (20,.558,.465,.147,44,17300)],
    "Music": [(19,.562,.521,.148,41,17500)],
    "Table": [(8,.672,.415,.093,26,10300), (18,.445,.534,.192,42,22500)],
    "Ramen": [(23,.431,.538,.13,41,17100)],
}
TAG = 0xF1A5009C


def quant(x, scale=255):
    return np.rint(np.clip(x, 0, 1)*scale).astype("<u4")


def relief(atlas, tile, cx, cy, width, z, count):
    rng = np.random.default_rng(33223 + tile * 341 + int(z*10))
    h, w = atlas.shape[:2]
    row, col = divmod(tile % 12, 4)
    x0, x1 = col*w//4, (col+1)*w//4
    y0, y1 = row*h//3, (row+1)*h//3
    slab = atlas[y0:y1, x0:x1, 0].astype(float)/255.
    y, x = np.nonzero(slab > .11)
    g = slab[y,x]
    weights = g**1.4
    idx = rng.choice(len(g), size=count, p=weights/weights.sum())
    g = g[idx]
    # Lift the silhouette into depth. A sparse veil of unbound dust leads it.
    sx = (x[idx] - .5*(x.max()+x.min())) / np.ptp(x)
    sy = (y[idx] - .5*(y.max()+y.min())) / np.ptp(x)
    veil = rng.random(count) < .066
    scatter = .002 + veil*.038
    sx += rng.normal(size=count)*scatter
    sy += rng.normal(size=count)*scatter
    relief_z = 1.5*sx*sx + .75*sy*sy - .16*g
    if tile==2:  # receding grocery aisle
        relief_z = .68 - 1.57*np.abs(sx)
    elif tile==11:  # mountains, treeline and tent
        relief_z = -.98*sy
    elif tile in (1, 7, 10):
        relief_z = .30*np.sin(6*sx+4*sy)
    depth = z*(1+.059*relief_z) + rng.normal(size=count)*(.066+veil*.54)
    u = cx + sx*width
    v = 1 - (cy + sy*width*16/9)
    if not (0 < u.min() and u.max()<1 and 0<v.min() and v.max()<1):
        raise ValueError(f"outside authoring space {tile}")
    tone = (.18+.62*g)*rng.uniform(.63,1.10,count)*(1-.29*veil)
    radius = rng.uniform(.20,.49,count) + .093*g
    words = np.empty((count,4), dtype="<u4")
    words[:,0] = quant(u,65535) | quant(v,65535)<<16
    words[:,1] = quant(tone) | quant(tone*.88)<<8 | quant(tone*.75)<<16 | quant(radius)<<24
    words[:,2] = quant(z/48) | quant((depth-4)/48,65535)<<8 | quant(g)<<24
    words[:,3] = TAG
    return words.tobytes()


def add_layers(name, data, elements):
    if name not in LAYERS:
        return data
    beer = name == "Beer"
    if data[:4] != (b"GRN2" if beer else b"GRN3"):
        raise ValueError(f"Unexpected grain format for {name}")
    header = 4 if beer else 8
    base = np.frombuffer(data, "<u4", offset=header).reshape(-1,4)
    base = base[base[:,3] != TAG]
    if name=="Feline":
        # Replace the dim original yarn and tower, keeping the paw animation.
        props = (base[:,3]==128) & np.isin(base[:,2]&255,quant(np.array([15.,18.])/48))
        base = base[~props]
    parts = [data[:header], base.tobytes()]
    for i,file in enumerate(("PassingAtlas.png", "MemoryAtlas.png")):
        specs = [s for s in LAYERS[name] if s[0]//12==i]
        if specs:
            with Image.open(elements / file) as im:
                atlas = np.asarray(im.convert("RGB"))
            parts.extend(relief(atlas,*s) for s in specs)
    return b"".join(parts)


if __name__ == "__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("source", type=Path)
    cli.add_argument("dest", type=Path)
    args=cli.parse_args()
    args.dest.mkdir(parents=True, exist_ok=True)
    for scene in LAYERS:
        file=Path(scene+".bytes")
        if scene=="Beer":
            file=Path("..") / file
        raw=(args.source/file).read_bytes()
        output=add_layers(scene,raw,Path(__file__).with_name("ThoughtSpaceElements"))
        (args.dest/file).write_bytes(output)
        print(scene,(len(output)-len(raw))//16)
