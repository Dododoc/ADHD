"""마트 허브(v8)에서 정육 코너 조명 3개의 세기만 낮춘다.
벽: 불이 안 닿은 벽 색(base)에서 얼마나 벗어났는지가 곧 조명 세기 → 그 차이를 k배로 줄임 (색 면은 그대로 평평하게 남음).
바닥: 진열장 앞 주황 반사광을 평범한 바닥색 쪽으로 줄임. 전구 면: 흰색 → 따뜻한 크림색.
사용: python lamp_dim.py <src> <dst> [k_wall] [k_floor]"""
import sys
import numpy as np
from PIL import Image, ImageFilter

src, dst = sys.argv[1], sys.argv[2]
k_wall = float(sys.argv[3]) if len(sys.argv) > 3 else 0.55
k_floor = float(sys.argv[4]) if len(sys.argv) > 4 else 0.5

im = Image.open(src).convert("RGB")
a = np.asarray(im).astype(np.float32)
H, W, _ = a.shape
sx, sy = W / 1672.0, H / 941.0          # 좌표는 1672x941 기준
r, g, b = a[..., 0], a[..., 1], a[..., 2]
mx, mn = a.max(-1), a.min(-1)
v = mx / 255.0
s = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1), 0)
d = np.maximum(mx - mn, 1e-3)
hue = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60.0
yy, xx = np.mgrid[0:H, 0:W]


def box(x0, y0, x1, y1):
    return (xx >= x0 * sx) & (xx < x1 * sx) & (yy >= y0 * sy) & (yy < y1 * sy)


def ramp(x, lo, hi):
    return np.clip((x - lo) / (hi - lo), 0, 1)


def soft(mask, rad=1.2):
    return np.asarray(Image.fromarray((mask * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(rad))).astype(np.float32) / 255.0


out = a.copy()

# 1) 주황 벽 (조명 원뿔 포함)
w = box(300, 120, 1070, 480) * ramp(hue, 12, 18) * (1 - ramp(hue, 56, 62)) * ramp(s, 0.22, 0.34) * ramp(v, 0.42, 0.66)
w = soft(w)[..., None]
base = np.array([188, 127, 96], np.float32)
out = out * (1 - w) + (base + k_wall * (a - base)) * w

# 2) 진열장 앞 바닥의 반사광
f = box(400, 476, 1135, 615) * ramp(hue, 18, 24) * (1 - ramp(hue, 50, 56)) * ramp(s, 0.19, 0.26) * (1 - ramp(s, 0.6, 0.7)) * ramp(v, 0.8, 0.9)
f = soft(f)[..., None]
floor = np.array([226, 198, 188], np.float32)
out = out * (1 - f) + (floor + k_floor * (out - floor)) * f

# 3) 전구 면 (세 개): 새하얀 면을 따뜻한 크림색으로
lamp = np.zeros((H, W), np.float32)
for cx in (596, 763, 930):
    lamp = np.maximum(lamp, box(cx - 30, 208, cx + 30, 232) * ramp(v, 0.9, 0.97) * (1 - ramp(s, 0.3, 0.45)))
lamp = soft(lamp, 0.8)[..., None]
cream = np.array([250, 222, 168], np.float32)
out = out * (1 - lamp) + (0.4 * out + 0.6 * cream) * lamp

Image.fromarray(np.clip(out + 0.5, 0, 255).astype(np.uint8)).save(dst)
print("saved", dst, "k_wall", k_wall, "k_floor", k_floor, "wall px", int((w > 0.5).sum()), "floor px", int((f > 0.5).sum()), "lamp px", int((lamp > 0.5).sum()))
