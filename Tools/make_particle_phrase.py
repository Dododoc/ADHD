"""12/17: 보정 화면 입자 안내 문장(PWR1) 만들기. 기존 ParticlePrelude/*.bytes와 같은 형식:
'PWR1' + 점 개수(u16) + 높이/너비(u16, /65535) + 점마다 왼쪽 위 기준 x · y(u16, 너비로 나눈 값 /65535).
점 간격은 기준 문장(--ref)의 '글자 높이 대비 점 간격'에 맞춘다 (그려질 때 높이가 같으면 같은 밀도).
사용: python Tools/make_particle_phrase.py <이름> "<문장>" [--font 경로] [--ref EntryHead] [--preview png]"""
import struct, random, argparse
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ap = argparse.ArgumentParser()
ap.add_argument("name"); ap.add_argument("text")
ap.add_argument("--font", default="Assets/_Project/Art/UpperProjection/Resources/DancingPeoples.ttf")
ap.add_argument("--ref", default="EntryHead"); ap.add_argument("--preview", default="")
a = ap.parse_args()
base = "Assets/ExhibitionCalibration/Resources/ParticlePrelude/"

def read(name):
    b = open(base + name + ".bytes", "rb").read()
    n, asp = struct.unpack_from("<HH", b, 4)
    pts = np.array([struct.unpack_from("<HH", b, 8 + 4 * i) for i in range(n)], float) / 65535
    return pts, asp / 65535

rpts, rasp = read(a.ref)
rng = np.random.default_rng(1)
samp = rpts[rng.choice(len(rpts), min(500, len(rpts)), replace=False)]
nn = float(np.median([np.sort(np.hypot(*(rpts - p).T))[1] for p in samp]))   # 너비 비율
nn_h = nn / rasp                                                              # 문장 높이 대비

W = 3200
f = ImageFont.truetype(a.font, 400)
l, t, r, bb = f.getbbox(a.text)
im = Image.new("L", (r - l + 40, bb - t + 40), 0)
ImageDraw.Draw(im).text((20 - l, 20 - t), a.text, font=f, fill=255)
im = im.resize((W, max(1, int(im.height * W / im.width))), Image.LANCZOS)
m = np.array(im) > 127
H = m.shape[0]
step = nn_h * H
rnd = random.Random(2317); out = []
for gy in np.arange(0, H, step):
    for gx in np.arange(0, W, step):
        x = gx + rnd.random() * step * .8; y = gy + rnd.random() * step * .8
        if int(y) < H and int(x) < W and m[int(y), int(x)]: out.append((x / W, y / W))
asp = H / W
buf = bytearray(b"PWR1") + struct.pack("<HH", len(out), int(round(asp * 65535)))
for x, y in out: buf += struct.pack("<HH", int(round(x * 65535)), int(round(y * 65535)))
open(base + a.name + ".bytes", "wb").write(buf)
print(f"{a.name}: {len(out)}점, 높이/너비 {asp:.3f} (기준 {a.ref} {len(rpts)}점 {rasp:.3f})")
if a.preview:
    pv = Image.new("L", (1600, int(1600 * asp) + 2), 0); dr = ImageDraw.Draw(pv)
    for x, y in out: dr.point((x * 1600, y * 1600), 255)
    pv.save(a.preview)
