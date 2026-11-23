"""평면 이미지(C안)에 도트(하프톤)를 후처리로 얹어 본다. Unity 도트 셰이더의 동작 시험용.

사용:
  python Tools/halftone_preview.py 입력.png 출력.png --level 1
level 0 = 도트 없음(C안) / 1 = 그림자에만 작은 도트(E안 수준) / 2 = 생각 모드(도트가 커지고 밝은 곳까지 번짐)

규칙 (Unity 셰이더도 같은 규칙으로 만든다):
- 화면을 정사각형 칸으로 나누고, 칸의 평균 밝기가 어두울수록 점이 커진다.
- 아주 어두운 곳(거의 검정)은 점을 찍지 않고 그대로 둔다 → 위 1/4이 시끄러워지지 않는다.
- 점이 찍히는 칸의 바탕은 조금 밝혀서, 점과 바탕의 대비로 원래 밝기를 유지한다.
"""
import argparse
import numpy as np
from PIL import Image

INK = np.array([11, 13, 20], dtype=np.float32)  # #0B0D14

PRESETS = {
    # cell: 점 칸 크기(px, 1664폭 기준) / lo·hi: 점을 찍는 밝기 범위 / gain: 점 크기 배율
    0: None,
    1: dict(cell=9, lo=0.07, hi=0.42, gain=1.0),
    2: dict(cell=14, lo=0.03, hi=0.75, gain=1.25),
}


def halftone(img, cell, lo, hi, gain):
    a = np.asarray(img.convert("RGB"), dtype=np.float32)
    h, w, _ = a.shape
    lum = (a[..., 0] * 0.2126 + a[..., 1] * 0.7152 + a[..., 2] * 0.0722) / 255.0
    # 칸별 평균 밝기
    ch, cw = (h + cell - 1) // cell, (w + cell - 1) // cell
    pad = np.pad(lum, ((0, ch * cell - h), (0, cw * cell - w)), mode="edge")
    cell_lum = pad.reshape(ch, cell, cw, cell).mean(axis=(1, 3)).astype(np.float32)
    out = np.empty((h, w, 3), dtype=np.uint8)
    xx = np.arange(w, dtype=np.float32)
    cx = (xx // cell).astype(np.int32)
    dx = xx - (cx + np.float32(0.5)) * cell + np.float32(0.5)
    for y in range(h):  # 한 줄씩 (메모리 절약)
        cy = y // cell
        L = cell_lum[cy, cx]
        # 어두울수록 큰 점. 범위 밖(너무 밝거나 거의 검정)은 0
        t = np.clip((hi - L) / (hi - lo), 0, 1).astype(np.float32)
        t[L < lo] = 0
        radius = np.float32(0.5 * cell * gain) * np.sqrt(t)
        dy = np.float32(y - (cy + 0.5) * cell + 0.5)
        d = np.sqrt(dx * dx + dy * dy)
        dot = np.clip(radius - d + 0.5, 0, 1)[:, None]  # 1px 안티에일리어싱
        # 점 바탕은 밝혀서 평균 밝기를 보존
        base = np.clip(a[y] * (1 + 0.9 * t)[:, None], 0, 255)
        out[y] = (base * (1 - dot) + INK * dot).astype(np.uint8)
    return Image.fromarray(out)


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("src"); ap.add_argument("dst")
    ap.add_argument("--level", type=int, default=1, choices=[0, 1, 2])
    a = ap.parse_args()
    img = Image.open(a.src)
    p = PRESETS[a.level]
    (img.convert("RGB") if p is None else halftone(img, **p)).save(a.dst)
    print(a.dst)
