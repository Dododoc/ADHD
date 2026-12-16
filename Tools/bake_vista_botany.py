"""Sample 3D botanical grains from the unchanged VistaBotany reference plate.

From the project root run UniGazeRuntime/python/python.exe Tools/bake_vista_botany.py.
Only the compact point buffer is shipped. XYZ are relative to the root, in plant
heights. RGB are pigments. One byte stores optical weight and leaf membership.
"""
from pathlib import Path
import struct
import numpy as np
from PIL import Image
from scipy.ndimage import distance_transform_edt

tools = Path(__file__).resolve().parent
source = tools / "ThoughtSpaceElements/VistaBotany.png"
dest = tools.parent / "Assets/_Project/FlowFinalOriginal/Resources/FlowFinalBotany.bytes"
# Bounds of specimens on the plate and their root collars, in source pixels.
plants = [
    ((0, 0, 627, 620), (213, 563), 554, 12700),
    ((628, 0, 1254, 620), (802, 593), 588, 10400),
    ((0, 621, 628, 1254), (301, 1243), 610, 4400),
    ((629, 621, 1254, 1254), (948, 1168), 517, 3300),
]
rng = np.random.default_rng(43901)


def specimen(kind, plate, rect, pivot, height, count):
    x0, y0, x1, y1 = rect
    rgb = plate[y0:y1, x0:x1].astype(float) / 255
    tone = rgb @ [.30, .59, .11]
    inside = tone > .14
    d = distance_transform_edt(inside)
    # Sample the contour and fine veins more often. Draw without replacement
    # and shuffle, so thinning an instance still covers the entire surface.
    luma_y, luma_x = np.gradient(tone)
    weight = inside * (.11 + .44*tone + .49*np.exp(-.55*d)
                       + 2.2*np.hypot(luma_x, luma_y))
    k = rng.choice(weight.size, count, replace=False, p=weight.ravel()/weight.sum())
    iy, ix = np.unravel_index(k, tone.shape)
    x, y = (ix + x0 - pivot[0])/height, (pivot[1] - iy - y0)/height
    r, g, b = rgb[iy, ix].T
    shade = tone[iy, ix]
    leaf = (g > r*.97) & (b < .84*g)
    noise = rng.normal(0, 1, count)
    phi = rng.uniform(0, np.pi*2, count)
    contrast = 1.0
    if kind < 2:
        # Carve a round trunk and taper each fork by local section thickness.
        # Foliage grows on uneven tiers in front of and behind the forks.
        leaf &= (y > .13)
        depth = np.sqrt(d[iy, ix] * (42 if kind == 0 else 14)) / height
        z = depth*np.cos(phi) + .043*np.sin(12*x + 4*y)*y
        z += leaf*(.081*np.sin(14*y-8*x) + .047*noise)
        shade *= np.where(leaf, 1, .80 + .20*np.abs(np.cos(phi)))
        wood = [1,.89,.67] if kind == 0 else [.92,.90,.76]
        light = np.where(leaf[:, None], [.84,.97,.46], wood)
        dark = np.where(leaf[:, None], [.24,.55,.43], [.57,.41,.30])
    elif kind == 2:
        # Cup each flower around its own disc and incline the profile blossom.
        head = (x > -.122) & (y > .519) & ~leaf
        u, v = x-.171, y-.759
        cup = .63*(u*u+v*v) - .045*np.cos(8*np.arctan2(v,u))*np.hypot(u,v)
        z = np.where(head, cup-.061+.18*v, .064*y-.2*x+.14*(y-.617))
        z += noise*.005
        pollen = (g > 1.6*b) & (r > 1.22*g) & ~leaf
        light = np.where(leaf[:, None], [.67,.86,.40], [1,.96,.91])
        dark = np.where(leaf[:, None], [.27,.50,.29], [.95,.55,.67])
        light[pollen], dark[pollen] = [1,.86,.28], [1,.57,.08]
        # Rim light on the eight curled lobes. Keep dark splits between
        # petals so the front of a bloom never becomes a solid white disc.
        angle = np.arctan2(v, u)
        radius = np.hypot(u, v)
        ridges = .5 + .5*np.cos(8*angle + .68 - .91*radius)
        rim = np.exp(-d[iy, ix]*.21)
        vein = np.power(.5 + .5*np.cos(40*angle+radius*6), 6)
        contrast = np.where(head & ~pollen, .14 + .34*ridges + .72*rim + .18*vein, .74)
        contrast[pollen] = 1.16
        contrast[leaf] = .61
    else:
        # A radial fan of fronds with projecting and receding tips.
        leaf[:] = True
        z = .22*np.sin(np.arctan2(x, y)*5.9 + 2*y)*np.hypot(x,y) + .02*noise
        light, dark = np.array([.78,.98,.53]), np.array([.14,.56,.42])
    t = np.clip(1.24*shade - .18, 0, 1)[:, None]
    colour = dark + (light-dark)*t
    gain = (.26 + .74*shade)*(.73 + .27*rng.random(count))
    dots = np.empty(count, dtype=[("xyz","<f4",3),("ink","u1",4)])
    dots["xyz"] = np.column_stack((x, y, z))
    dots["ink"][:,:3] = np.rint(colour*255)
    dots["ink"][:,3] = np.rint(np.minimum(1, contrast*gain)*127) + 128*leaf.astype(int)
    assert np.isfinite(dots["xyz"]).all()
    return struct.pack("<i", count) + dots.tobytes()


def luna():
    # 12-bit wing coordinates. The shader hinges the fore- and hindwings,
    # rounds the thorax and flexes the two filaments independently.
    with Image.open(tools / "ThoughtSpaceElements/VistaLuna.png") as image:
        tone = np.asarray(image)[:, :, :3] @ np.array([.30, .59, .11]) / 255
    gy, gx = np.gradient(tone)
    weight = (tone > .075)*(.021 + tone**1.5 + 3.2*np.hypot(gx, gy))
    k = rng.choice(weight.size, 13200, replace=False, p=weight.ravel()/weight.sum())
    y, x = np.unravel_index(k, tone.shape)
    u = np.rint(4095*x/(tone.shape[1]-1)).astype("<u4")
    v = np.rint(4095*(1-y/(tone.shape[0]-1))).astype("<u4")
    power = np.rint(255*tone[y,x]).astype("<u4")
    points = u | v << 12 | power << 24
    return struct.pack("<i", len(k)) + points.tobytes()


if __name__ == "__main__":
    with Image.open(source) as image:
        plate = np.asarray(image)[:, :, :3]
    assert plate.shape == (1254, 1254, 3)
    records = [specimen(i, plate, *spec) for i, spec in enumerate(plants)]
    dest.write_bytes(b"BOT1" + b"".join(records))
    dest.with_name("FlowFinalLuna.bytes").write_bytes(luna())
