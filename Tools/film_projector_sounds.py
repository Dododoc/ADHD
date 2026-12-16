# 12/16 아래 화면 '필름 영사' 소리 만들기 (Docs/FILM_PROJECTION_1216.md).
# 녹음 없이 numpy로 합성 → 저작권 걱정 없음. 다시 만들려면:
#   PYTHONIOENCODING=utf-8 python Tools/film_projector_sounds.py
# 결과: Assets/_Project/Audio/SFX/film_whir_loop.wav (6초 이음매 없는 반복),
#       (film_click.wav는 earshot로 만듦, 아래 2번 설명), film_runout_flap.wav (끝날 때 필름 꼬리가 릴에 치는 소리)
import os, wave
import numpy as np

SR = 48000
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "_Project", "Audio", "SFX")
rng = np.random.default_rng(1216)


def save(name, x, peak_db=-1.0):
    x = np.asarray(x, dtype=np.float64)
    x = x / (np.max(np.abs(x)) + 1e-9) * (10 ** (peak_db / 20))
    pcm = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    path = os.path.abspath(os.path.join(OUT, name))
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
    print("wrote", path, f"{len(x) / SR:.2f}s")


def band(x, lo, hi, circular=False):
    """주파수 영역에서 자름 (circular=True면 끝과 처음이 이어지는 반복용)."""
    n = len(x)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    m = np.ones_like(f)
    if lo: m *= 1 / (1 + (lo / np.maximum(f, 1e-3)) ** 4)
    if hi: m *= 1 / (1 + (f / hi) ** 4)
    return np.fft.irfft(X * m, n)


def resonant_tick(length, freqs, decay_ms, noise_ms=2.5):
    """작은 금속 부품이 맞부딪는 소리: 짧은 잡음 + 몇 개의 감쇠 공진."""
    n = int(length * SR); t = np.arange(n) / SR
    y = np.zeros(n)
    k = int(noise_ms / 1000 * SR)
    y[:k] += rng.standard_normal(k) * np.linspace(1, 0, k) ** 2
    for f, a in freqs:
        y += a * np.sin(2 * np.pi * f * t + rng.uniform(0, 6.28)) * np.exp(-t / (decay_ms / 1000))
    return y


def noise_tick(length, lo, hi, decay_ms):
    n = int(length * SR)
    return band(rng.standard_normal(n), lo, hi) * np.exp(-np.arange(n) / SR / (decay_ms / 1000))


# ---- 1. 돌아가는 소리 (6초, 이음매 없음) ----
L = 6.0; N = int(L * SR); t = np.arange(N) / SR
whir = np.zeros(N)
# 모터 · 팬 바람: 원형으로 거른 잡음이라 반복 이음매가 없음
air = band(rng.standard_normal(N), 120, 1200, circular=True)
whir += air / np.max(np.abs(air)) * 0.22
hum = 0.02 * np.sin(2 * np.pi * 60 * t) + 0.012 * np.sin(2 * np.pi * 120 * t) + 0.012 * np.sin(2 * np.pi * 180 * t)
whir += hum
# 초당 24번 필름 걸이(클로) + 셔터: 한 프레임에 '딱'(걸이) + 12ms 뒤 약한 '틱'(셔터)
fps = 24; per = SR // fps
for i in range(int(L * fps)):
    s = i * per + int(rng.normal(0, 18))       # 아주 조금 흔들림 (기계 느낌)
    claw = noise_tick(0.025, 1400, 4200, 4.0) * rng.uniform(0.75, 1.0)   # 사인 공진은 '물방울'처럼 들려서(earshot) 걸러 낸 잡음 딱
    shut = noise_tick(0.02, 900, 2600, 2.5) * rng.uniform(0.3, 0.45)
    for snd, off in ((claw, 0), (shut, int(0.012 * SR))):
        a = (s + off) % N
        e = min(N, a + len(snd)); whir[a:e] += snd[:e - a] * 0.5
        if a + len(snd) > N: whir[:a + len(snd) - N] += snd[e - a:] * 0.5   # 끝을 넘는 꼬리는 처음으로 (이음매 없음)
whir = band(whir, 90, 5000, circular=True)   # 객석 뒤 영사실 너머로 들리듯 먹먹하게
whir *= 1 + 0.06 * np.sin(2 * np.pi * (1 / L) * 3 * t)   # 아주 느린 흔들림 (반복 길이의 정수배)
save("film_whir_loop.wav", whir, peak_db=-6.0)

# ---- 2. 컷 바뀜 '딸깍' (0.35초): 큰 레버가 걸리는 소리 = 낮은 '딸' + 높은 '깍' ----
n = int(0.4 * SR); click = np.zeros(n)
lo_ = resonant_tick(0.25, [(420, 0.7), (1150, 0.45), (2600, 0.2)], 28.0, noise_ms=4)
hi_ = resonant_tick(0.2, [(2900, 0.55), (4700, 0.3), (1700, 0.3)], 14.0, noise_ms=2)
click[:len(lo_)] += lo_ * 1.0
o = int(0.034 * SR); click[o:o + len(hi_)] += hi_ * 0.85
click = band(click, 140, 9000)
click *= np.exp(-np.arange(n) / SR / 0.12)
# save("film_click_synth.wav", click, peak_db=-3.0)   # 12/16 들어 보니 전자음 같아 안 씀.
# 실제 film_click.wav = earshot make recipe (무료 사용): switch/push -4반음 5.5kHz 아래 + shutter/film -5반음 4.5kHz 아래 12ms 뒤 -6dB
#   + 갈색 잡음 900Hz 아래 -22dB, space room (Docs/FILM_PROJECTION_1216.md 4장)

# ---- 3. 필름 꼬리 (2.6초): 다 감긴 필름 끝이 릴에 '탁탁탁' 치며 느려짐 ----
n = int(2.6 * SR); flap = np.zeros(n)
tt = 0.0; rate = 11.0
while tt < 2.3:
    s = int(tt * SR)
    hit = resonant_tick(0.08, [(700, 0.4), (1500, 0.25), (3200, 0.12)], 9.0, noise_ms=6)
    hit += band(rng.standard_normal(len(hit)), 800, 6000) * np.exp(-np.arange(len(hit)) / SR / 0.01) * 0.6
    g = max(0.15, 1 - tt / 2.6)
    e = min(n, s + len(hit)); flap[s:e] += hit[:e - s] * g
    tt += 1 / rate; rate = max(3.0, rate * 0.93)
flap = band(flap, 120, 8000)
save("film_runout_flap.wav", flap, peak_db=-4.0)
