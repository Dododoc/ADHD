# -*- coding: utf-8 -*-
"""위 화면 생각 고르기 소리 후보 (12/15). 후보만 만든다 — Unity · sound_cues.json은 건드리지 않음.

  Tools/audio_env/venv/Scripts/python.exe Tools/mediaart_sounds_1215.py
  입력: Art/Audio/work/mediaart_1215/fs (Freesound CC0 미리듣기), make (earshot make)
  출력: Art/Audio/work/mediaart_1215/out/*.wav|mp3 (다듬은 후보), mock/*.mp3 (덕킹 모형), cands.json (측정값)
설명: Docs/MEDIAART_SOUND_1215.md
"""
import glob, json, os, subprocess
import numpy as np, soundfile as sf

R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
W = os.path.join(R, "Art", "Audio", "work", "mediaart_1215")
OUT, MOCK = os.path.join(W, "out"), os.path.join(W, "mock")
SR = 48000


def src(pat):
    m = glob.glob(os.path.join(W, pat))
    assert m, pat
    return m[0]


def load(path, ch=2, semis=0.0):
    af = ["-af", f"rubberband=pitch={2 ** (semis / 12):.6f}:formant=preserved"] if semis else []
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", path, *af, "-ac", str(ch), "-ar", str(SR), "-f", "f32le", "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, ch).copy()


def lufs(x):
    """짧은 소리도 재도록 뒤에 3초 무음을 붙여 잼 (게이트가 무음을 뺌)"""
    tmp = os.path.join(W, "_lufs.wav")
    sf.write(tmp, np.vstack([x, np.zeros((3 * SR, x.shape[1]), np.float32)]), SR)
    err = subprocess.run(["ffmpeg", "-hide_banner", "-i", tmp, "-af", "loudnorm=print_format=json", "-f", "null", "-"],
                         capture_output=True, text=True).stderr
    os.remove(tmp)
    j = json.loads(err[err.rfind("{"):err.rfind("}") + 1])
    return float(j["input_i"]), float(j["input_tp"])


def write(name, x):
    p = os.path.join(OUT, name + ".wav")
    sf.write(p, x, SR, subtype="PCM_16")
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", p, "-b:a", "192k", p[:-4] + ".mp3"], check=True)
    return p


def norm(x, target, tp_max=-1.0):
    i, _ = lufs(x)
    x = x * 10 ** ((target - i) / 20)
    pk = np.abs(x).max()
    lim = 10 ** (tp_max / 20)
    if pk > lim: x *= lim / pk
    return x


def calm_start(x, L):
    hop = SR; n = len(x) // hop
    r = np.sqrt((x[:n * hop].reshape(n, hop, -1) ** 2).mean((1, 2)) + 1e-12)
    w = int(L)
    return min(range(0, max(1, n - w)), key=lambda i: r[i:i + w].max() / r[i:i + w].mean())


def pad(name, path, L=36.0, xf=4.0, semis=0.0, start=None, target=-30.0):
    x = load(path, 2, semis)
    L = min(L, len(x) / SR - xf - 0.2)
    s = calm_start(x, L + xf) if start is None else start
    seg = x[int(s * SR):int((s + L + xf) * SR)]
    n, k = int(L * SR), int(xf * SR)
    out = seg[:n].copy()
    t = np.linspace(0, 1, k)[:, None]
    out[:k] = seg[:k] * np.sqrt(t) + seg[n:n + k] * np.sqrt(1 - t)   # 끝 → 처음이 이어짐
    out = norm(out, target, -6.0)
    write(name, out)
    i, tp = lufs(out)
    return dict(file=name, start=round(s, 1), dur=round(L, 1), semis=semis, lufs=round(i, 1), tp=round(tp, 1))


def shot(name, path, a=0.0, b=None, semis=0.0, target=-20.0, fin=0.004, fout=0.25, mono=False):
    x = load(path, 1 if mono else 2, semis)
    if mono: x = np.repeat(x, 2, axis=1)
    x = x[int(a * SR):int(b * SR) if b else len(x)].copy()
    fi, fo = max(1, int(fin * SR)), min(len(x) // 2, int(fout * SR))
    x[:fi] *= np.linspace(0, 1, fi)[:, None]; x[-fo:] *= np.linspace(1, 0, fo)[:, None] ** 2
    x = norm(x, target)
    write(name, x)
    i, tp = lufs(x)
    return dict(file=name, a=a, b=b, semis=semis, dur=round(len(x) / SR, 2), lufs=round(i, 1), tp=round(tp, 1))


# ---- 후보 목록 (id, 만드는 법, 출처 설명) ----
PADS = [
    ("pad1_finis_A",   lambda n: pad(n, src("fs/722396_*.mp3"), semis=4)),
    ("pad2_warm_A",    lambda n: pad(n, src("make/pad_warm_A.wav"))),
    ("pad3_glass_A",   lambda n: pad(n, src("make/pad_glass_A.wav"))),
    ("pad4_decline_A", lambda n: pad(n, src("fs/476772_*.mp3"), semis=4)),
    ("pad5_piano",     lambda n: pad(n, src("fs/884350_*.mp3"))),
]
SELECTS = [
    ("sel1_shine_A",    lambda n: shot(n, src("fs/879797_*.mp3"), 0, None, semis=-2, fout=0.6)),
    ("sel2_chimebar",   lambda n: shot(n, src("fs/333629_*.mp3"), 0, None, fout=0.5)),
    ("sel3_crystal",    lambda n: shot(n, src("fs/562196_*.mp3"), 0, None, fout=0.5)),
    ("sel4_glock_A",    lambda n: shot(n, src("make/sel_heal_chime_A.wav"), 0, None, fout=0.5)),
    ("sel5_shimmer",    lambda n: shot(n, src("fs/777578_*.mp3"), 0, None, fout=0.7)),
]
TICKS = [
    ("tick1_kalimba_E", lambda n: shot(n, src("make/tick_kalimba_E5.wav"), 0, 0.8, target=-30, fout=0.4)),
    ("tick2_glass",     lambda n: shot(n, src("make/tick_glass.wav"), 0, None, target=-30, fout=0.08)),
    ("tick3_bubble",    lambda n: shot(n, src("fs/235264_*.mp3"), 0, None, target=-30, fout=0.15)),
    ("rise1_shimmer",   lambda n: shot(n, src("fs/449645_*.mp3"), 0, None, target=-26, fin=0.05, fout=0.4)),
    ("rise2_air",       lambda n: shot(n, src("make/rise_air.wav"), 0, None, target=-26, fin=0.05, fout=0.5)),
]


# ---- 덕킹 모형 ----
def smooth(t, t0, t1):
    u = np.clip((t - t0) / (t1 - t0), 0, 1)
    return 0.5 - 0.5 * np.cos(np.pi * u)


def mock(name, padf, self_, tickf=None, risef=None, amb="Assets/_Project/Audio/Ambience/amb15_mart.wav", amb2=None,
         L=6.0, open_at=0.8, duck_s=1.0, duck_db=-10.0, gaze=2.2, sel=4.5, back_s=1.0, word=None, amb_off=10.0):
    n = int(L * SR); t = np.arange(n) / SR
    a = load(os.path.join(R, amb))[int(amb_off * SR):int(amb_off * SR) + n]
    if amb2:   # 캠핑: 밤 + 불
        a2, g2 = amb2
        a = a + load(os.path.join(R, a2))[int(amb_off * SR):int(amb_off * SR) + n] * g2
    down = smooth(t, open_at, open_at + duck_s) * (1 - smooth(t, sel + 0.1, sel + 0.1 + back_s))
    duck = 10 ** (duck_db * down / 20)
    mix = a * duck[:, None]
    if padf:
        p = sf.read(os.path.join(OUT, padf + ".wav"), dtype="float32")[0]
        p = np.tile(p, (int(np.ceil(n / len(p))), 1))[:n]
        pin = np.sqrt(smooth(t, open_at, open_at + 1.5)) * np.sqrt(1 - smooth(t, sel + 0.1, sel + 1.4))
        mix += p * pin[:, None]

    def put(f, at, gain=1.0):
        nonlocal mix
        x = sf.read(f if os.path.isabs(f) else os.path.join(OUT, f + ".wav"), dtype="float32", always_2d=True)[0]
        if x.shape[1] == 1: x = np.repeat(x, 2, axis=1)
        i = int(at * SR); x = x[:max(0, n - i)]
        mix[i:i + len(x)] += x * gain

    if word: put(word[0], gaze, word[1])           # 팀원 코드의 지금 응시 소리 (5초, 응시 시작부터)
    if tickf: put(tickf, gaze)
    if risef: put(risef, sel)
    if self_: put(self_, sel)
    fo = int(0.3 * SR); mix[-fo:] *= np.linspace(1, 0, fo)[:, None]
    pk = np.abs(mix).max()
    if pk > 0.9: mix *= 0.9 / pk
    p = os.path.join(MOCK, name + ".wav")
    sf.write(p, mix, SR, subtype="PCM_16")
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", p, "-b:a", "192k", p[:-4] + ".mp3"], check=True)
    os.remove(p)
    return name + ".mp3"


def main():
    os.makedirs(OUT, exist_ok=True); os.makedirs(MOCK, exist_ok=True)
    info = {}
    for group in (PADS, SELECTS, TICKS):
        for name, fn in group:
            info[name] = fn(name); print(name, info[name])
    REC_PAD, REC_SEL, REC_TICK, REC_RISE = "pad2_warm_A", "sel5_shimmer", "tick2_glass", "rise1_shimmer"
    mocks = {}
    mocks["mock00_duck_only"] = mock("mock00_duck_only", None, None)
    for name, _ in PADS:
        mocks["mock_" + name] = mock("mock_" + name, name, REC_SEL, REC_TICK)
    for name, _ in SELECTS:
        mocks["mock_" + name] = mock("mock_" + name, REC_PAD, name, REC_TICK)
    mocks["mock_rec_rise"] = mock("mock_rec_rise", REC_PAD, REC_SEL, REC_TICK, REC_RISE)
    glass = os.path.join(R, "Assets/_Project/FlowFinalOriginal/Resources/FlowFinalMarketGlass.wav")
    embers = os.path.join(R, "Assets/_Project/FlowFinalOriginal/Resources/FlowFinalCampEmbers.wav")
    # 실제 길이에 가깝게 (10초): 1초 열림 → 3초 응시 시작(지금 있는 응시 소리 포함) → 4초 응시 뒤 7초 선택
    mocks["mock_rec_real_mart"] = mock("mock_rec_real_mart", REC_PAD, REC_SEL, REC_TICK, None, L=10, open_at=1.0,
                                       gaze=3.0, sel=7.0, word=(glass, 0.5))
    mocks["mock_rec_real_camp"] = mock("mock_rec_real_camp", REC_PAD, REC_SEL, REC_TICK, None, L=10, open_at=1.0,
                                       gaze=3.0, sel=7.0, word=(embers, 0.5),
                                       amb="Assets/_Project/Audio/Ambience/amb15_camp_night.wav",
                                       amb2=("Assets/_Project/Audio/Ambience/amb15_fire.wav", 0.7))
    json.dump(dict(cands=info, mocks=mocks, rec=[REC_PAD, REC_SEL, REC_TICK, REC_RISE]),
              open(os.path.join(W, "cands.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
