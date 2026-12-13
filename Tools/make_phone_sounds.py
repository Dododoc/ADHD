"""폰 소리를 직접 합성한다 (12/14, 사용자: "알림 소리 같은 것도 아이폰으로").

Apple 소리(Reflection · Note · Rebound · 키보드 · 잠금)는 공개 전시에 쓸 수 없고 선율을 따라 쳐도 안 된다
(Docs/PHONE_UI_RESEARCH.md 4장). 그래서 음색 · 리듬 느낌만 빌려 새로 만든다. 레시피는 같은 문서 4.4절.
  python Tools/make_phone_sounds.py
결과: Assets/_Project/Art/Phone/Resources/PhoneSounds/{ring,message,notify,buzz,key,lock}.wav (44.1kHz 모노)
"""
import os, wave
import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Phone", "Resources", "PhoneSounds")
SR = 44100
rng = np.random.default_rng(14)


def t_axis(sec): return np.arange(int(sec * SR)) / SR


def onepole_lp(x, fc):
    a = np.exp(-2 * np.pi * fc / SR); y = np.zeros_like(x); s = 0.0
    for i, v in enumerate(x): s = (1 - a) * v + a * s; y[i] = s
    return y


def hp(x, fc): return x - onepole_lp(x, fc)


def marimba(f, dur, tau):
    t = t_axis(dur)
    env = lambda k: np.exp(-t / (tau / k)) * np.minimum(1, t / 0.002)
    x = np.sin(2 * np.pi * f * t) * env(1) + 0.16 * np.sin(2 * np.pi * 4 * f * t) * env(2) + 0.04 * np.sin(2 * np.pi * 10 * f * t) * env(4)
    n = rng.standard_normal(len(t)) * np.exp(-t / 0.004) * 0.06
    return x + hp(n, 2000)


def glock(f, dur, tau=0.35):
    t = t_axis(dur); a = np.minimum(1, t / 0.0015)
    x = sum(g * np.sin(2 * np.pi * m * f * t) * np.exp(-t / (tau / (1 + i * 1.6))) for i, (m, g) in enumerate([(1, 1), (2.76, 0.32), (5.40, 0.1), (8.93, 0.03)]))
    return x * a


def mix(parts, total):
    y = np.zeros(int(total * SR))
    for start, x in parts:
        i = int(start * SR); n = min(len(x), len(y) - i)
        if n > 0: y[i:i + n] += x[:n]
    return y


def reverb(x, wet=0.12, sec=0.9):
    t = t_axis(sec); ir = rng.standard_normal(len(t)) * np.exp(-t / (sec / 5)); ir /= np.sqrt((ir ** 2).sum())
    return x + wet * np.convolve(x, ir)[:len(x)]


def phone_speaker(x): return onepole_lp(hp(x, 300), 8000)


def save(name, x, peak=0.8):
    x = x / (np.abs(x).max() + 1e-9) * peak
    data = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(data.tobytes())
    print(name, f"{len(x) / SR:.2f}s")


def main():
    os.makedirs(OUT, exist_ok=True)
    # A. 벨소리: E장조 5음 음계의 새 아르페지오 (112BPM 8분음표, 2마디 = 약 2.14초, 반복해서 씀)
    E5, Fs5, Gs5, B5, Cs6, E6 = 659.3, 740.0, 830.6, 987.8, 1108.7, 1318.5
    notes = [E5, B5, Gs5, Cs6, B5, E6, Cs6, B5, Gs5, B5, Fs5, Gs5, E5, None, None, None]
    step = 60 / 112 / 2
    parts = [(i * step, marimba(f, 0.9, 0.28 if f > 900 else 0.4)) for i, f in enumerate(notes) if f]
    pad_t = t_axis(16 * step)
    pad = sum(np.sign(np.sin(2 * np.pi * f / 2 * pad_t)) * 0.02 for f in (E5, Gs5, B5))
    pad = onepole_lp(pad, 1500) * np.minimum(1, pad_t / 0.3)
    ring = mix(parts + [(0, pad)], 16 * step)
    ring = ring + 0.2 * np.concatenate([np.zeros(int(step * 1.5 * SR)), ring])[:len(ring)]   # 점8분 딜레이
    save("ring", phone_speaker(reverb(ring, 0.15, 1.2)), 0.75)
    # B. 메시지 (두 음 "딩딩") · 알림 (세 음)
    save("message", phone_speaker(reverb(mix([(0, glock(B5 * 2 / 2, 0.9)), (0.1, glock(1318.5, 0.9))], 1.0))), 0.6)
    save("notify", phone_speaker(reverb(mix([(0, glock(1318.5, 0.8)), (0.09, glock(1661.2, 0.8)), (0.18, glock(1975.5, 0.9))], 1.1))), 0.6)
    # C. 진동 (손에 든 폰: 낮게 웅, 1.0초 켜짐 — 꺼짐은 재생하는 쪽에서 2초마다)
    t = t_axis(1.0)
    saw = 2 * ((165 * t + 0.3 * np.sin(2 * np.pi * 31 * t)) % 1) - 1
    wob = 1 + 0.12 * np.sin(2 * np.pi * 27 * t + rng.uniform(0, 6)) + 0.06 * rng.standard_normal(len(t)).cumsum() / np.sqrt(len(t))
    env = np.minimum(1, t / 0.03) * np.minimum(1, (1.0 - t) / 0.04)
    save("buzz", onepole_lp(onepole_lp(saw * wob * env, 400), 600), 0.7)
    # D. 키보드 딸깍
    t = t_axis(0.035)
    burst = rng.standard_normal(len(t)) * np.exp(-t / 0.003)
    res = np.sin(2 * np.pi * 1200 * t) * np.exp(-t / 0.012) * 0.5
    save("key", hp(onepole_lp(burst, 4000), 1500) + res * np.minimum(1, t / 0.0005), 0.45)
    # E. 잠금 (짧은 "턱" 두 번)
    def tock(g):
        tt = t_axis(0.05); n = rng.standard_normal(len(tt)) * np.exp(-tt / 0.008)
        return g * (onepole_lp(hp(n, 800), 2000) + 0.6 * np.sin(2 * np.pi * 950 * tt) * np.exp(-tt / 0.01))
    save("lock", mix([(0, tock(0.7)), (0.015, tock(1.0))], 0.08), 0.6)


if __name__ == "__main__":
    main()
