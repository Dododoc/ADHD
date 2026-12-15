"""12/15 응시 소리 3차: '경험치 알갱이 먹는' 느낌의 작은 맑은 음들 (직접 합성, 남의 소리 없음).

위 화면 응시 4초(I 곡선)에 맞춤: 작은 음이 점점 잦아지고(초당 약 2.5 → 14~20) 음 높이와 크기가 I로 오름,
3.62~3.95초에 '또로로롱' 굴림 한 번, 4.0초에 고르는 소리가 이어받음. 음은 판(pad2_warm_A, A 장3화음)에 맞춰 A 장조 5음계.
파일 초 = 바라본 초 (LowerScreenSound.GazeFocus가 age 초부터 틀고, 떠나면 0.2초에 뺌). 굴림 꼬리는 4.0초 뒤 약 0.5초 울림.

쓰는 법: python Tools/mediaart_xp_1215.py           (후보 4개 + 모형 + listen.html 맨 위 칸 + rec/*_xp.mp4)
         python Tools/mediaart_xp_1215.py --page    (페이지만)
"""
import json, os, sys
import numpy as np, soundfile as sf

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mediaart_sounds_1215 as v1        # noqa: E402
import mediaart_sounds_1215b as b        # noqa: E402

SR, W, OUT = b.SR, b.W, b.OUT
L = 4.6
TARGET = -22.0
SCALE = [9, 11, 1, 4, 6]                  # A B C# E F# (판이 A · C# · E)
PICK = "xp4_bubble_roll"


def notes_in(lo, hi):
    return [m for m in range(int(lo), int(hi) + 1) if m % 12 in SCALE]


def hz(m):
    return 440.0 * 2 ** ((m - 69) / 12)


def times(rng, r0, r1):
    """초당 r0 → r1 (I 곡선)으로 잦아지는 음 시각 (3.55초까지), 그 뒤 굴림"""
    t, out = 0.08, []
    while t < 3.55:
        out.append(t)
        r = r0 + (r1 - r0) * float(b.I_curve(t / 4.0))
        t += rng.uniform(0.6, 1.4) / r
    return out


def voice_glass(f, n, t):
    e = np.minimum(t / 0.004, 1) * np.exp(-t / 0.09)
    return e * (np.sin(2 * np.pi * f * t) + 0.22 * np.sin(2 * np.pi * 2.76 * f * t) * np.exp(-t / 0.03)
                + 0.08 * np.sin(2 * np.pi * 5.4 * f * t) * np.exp(-t / 0.015))


def voice_kalimba(f, n, t):
    e = np.minimum(t / 0.003, 1) * np.exp(-t / 0.25)
    thump = np.exp(-t / 0.006) * np.sin(2 * np.pi * f * 0.5 * t) * 0.3
    return e * (np.sin(2 * np.pi * f * t) + 0.15 * np.sin(2 * np.pi * 3.0 * f * t) * np.exp(-t / 0.04)) + thump


def voice_musicbox(f, n, t):
    e = np.minimum(t / 0.002, 1) * np.exp(-t / 0.45)
    return e * (np.sin(2 * np.pi * f * t) + 0.3 * np.sin(2 * np.pi * 2 * f * t) * np.exp(-t / 0.12)
                + 0.12 * np.sin(2 * np.pi * 3.9 * f * t) * np.exp(-t / 0.05))


def voice_bubble(f, n, t):
    """음마다 25 ms 동안 5반음 위로 미끄러져 올라감 ('또로롱'의 구르는 결)"""
    glide = f * 2 ** ((-5 + 5 * np.minimum(t / 0.025, 1)) / 12)
    ph = 2 * np.pi * np.cumsum(glide) / SR
    e = np.minimum(t / 0.003, 1) * np.exp(-t / 0.075)
    return e * (np.sin(ph) + 0.18 * np.sin(2 * ph))


VARIANTS = {   # 이름: (목소리, 초당 처음 → 끝, 음역 시작(MIDI) → I=1일 때 +, 폭, 음 길이 초, 설명)
    "xp1_glass_orbs":  (voice_glass,    2.5, 14, 78, 12, 12, 0.6, "맑은 유리 구슬이 톡톡 모여듦. 가장 깨끗함"),
    "xp2_kalimba":     (voice_kalimba,  2.0, 11, 66, 10, 12, 1.2, "칼림바처럼 따뜻하고 둥근 음. 판과 가장 잘 섞임"),
    "xp3_music_box":   (voice_musicbox, 1.8, 9, 81, 8, 12, 1.8, "오르골 음. 덜 잦고 길게 울려 동화 같음"),
    "xp4_bubble_roll": (voice_bubble,   3.0, 19, 76, 12, 12, 0.5, "음마다 살짝 올라가며 구르는 '또로로롱'. 경험치 느낌에 가장 가까움"),
}


def make(name, seed=7):
    fn, r0, r1, lo0, up, span, nlen, _ = VARIANTS[name]
    rng = np.random.default_rng(seed)
    n = int(L * SR); x = np.zeros((n, 2), np.float32)
    ts = times(rng, r0, r1)
    events, prev = [], None
    for t0 in ts:
        I = float(b.I_curve(t0 / 4.0)); lo = lo0 + up * I
        cand = [m for m in notes_in(lo, lo + span) if m != prev]
        m = int(rng.choice(cand)); prev = m
        db = -14 + 14 * I + rng.uniform(-2.5, 1.0)
        events.append((t0, m, db))
    # 굴림: 3.62~3.95초, 점점 빨라지며 5음계를 차례로 올라 마지막 음은 길고 조금 큼
    top = notes_in(lo0 + up - 2, lo0 + up + span + 6)
    roll_t = [3.62, 3.69, 3.755, 3.815, 3.87, 3.92, 3.96]
    start = max(0, len(top) - len(roll_t) - 2)
    for k, t0 in enumerate(roll_t):
        events.append((t0, top[start + k], 1.5 + k * 0.4))
    for k, (t0, m, db) in enumerate(events):
        last = k == len(events) - 1
        dur = nlen * (2.2 if last else 1.0)
        tt = np.arange(int(dur * SR)) / SR
        y = fn(hz(m), k, tt) * 10 ** (db / 20)
        if last: y *= np.minimum(1, np.exp(-(tt - 0.15) / 0.35)).clip(0, 1) ** 0.5
        pan = rng.uniform(-0.45, 0.45)
        i = int(t0 * SR); y = y[:n - i]
        x[i:i + len(y), 0] += y * np.sqrt(0.5 - pan / 2); x[i:i + len(y), 1] += y * np.sqrt(0.5 + pan / 2)
    # 짧은 울림 (0.6초, 어두운 잡음 IR)
    ir_n = int(0.6 * SR); irt = np.arange(ir_n) / SR
    ir = rng.standard_normal((ir_n, 2)) * np.exp(-irt / 0.16)[:, None]
    ir = b.lowpass(ir.astype(np.float32), 4500); ir /= np.sqrt((ir ** 2).sum(0))
    wet = np.stack([np.fft.irfft(np.fft.rfft(x[:, c], n + ir_n) * np.fft.rfft(ir[:, c], n + ir_n))[:n] for c in range(2)], 1)
    x = x + 0.22 * wet.astype(np.float32)
    x = b.lowpass(x, 7500)
    fo = int(0.08 * SR); x[-fo:] *= np.linspace(1, 0, fo)[:, None]
    x = v1.norm(x, TARGET); x = v1.norm(x, TARGET)
    p = b.write(OUT, name, x.astype(np.float32))
    i_, tp = v1.lufs(x)
    return dict(dur=round(len(x) / SR, 2), lufs=round(i_, 1), tp=round(tp, 1), hi6k=b.bright(x),
                env=b.env_db(x, 0.5), notes=len(events), path=p)


def page(info):
    import html
    def row(star, title, meta, src, tag="audio"):
        extra = " width=320" if tag == "video" else ""
        return (f"<div class=c><span class=s>{star}</span><div>{title}<div class=m>{html.escape(meta)}</div></div>"
                f"<{tag} controls preload=none{extra} src='{src}'></{tag}></div>")
    o = ["<!--xp-->", "<h2 style='color:#7fe08a'>3차 (12/15 밤) — 응시 소리: 경험치 알갱이처럼 '또로로롱'</h2>",
         "<p>마인크래프트 소리는 쓰지 않고 그 느낌으로 직접 만든 소리예요 (파이썬 합성, 출처 표기 필요 없음). "
         "응시 4초 동안 작은 맑은 음이 점점 잦아지고 높아지며 커지고(위 화면 I 곡선), 3.6~3.95초에 '또로로롱' 굴림 한 번 → 4.0초에 고르는 소리(selw1)가 이어받아요. "
         "음은 판(A 장3화음)에 맞춘 A 장조 5음계라 판과 부딪히지 않아요. 떠나면 0.2초에 빠져요. "
         f"<b>Unity 응시 자리에는 ★ {PICK}를 넣었어요</b> (<code>Assets/_Project/Audio/MediaArt/ma_gaze_xp.wav</code>).</p>"]
    for f in ("mart_xp.mp4", "camp_xp.mp4"):
        if os.path.exists(os.path.join(W, "rec", f)):
            o.append(row("영상", f"실제 FlowFinal 화면 + ★ {PICK} → selw1 → cm1: {f}", f"rec/{f}", f"rec/{f}", "video"))
    for name, v in VARIANTS.items():
        star = "★" if name == PICK else ""
        x = info.get(name, {})
        o.append(row(star, f"모형 6초: 판 + 응시 <b>{name}</b> + 고름 selw1", f"mxp_{name}.mp3 (열림 0.3 → 응시 0.7 → 정해짐 4.7초)", f"mock2/mxp_{name}.mp3"))
        o.append(row(star, f"<b>{name}</b> — {html.escape(v[-1])}",
                     f"합성 · {x.get('dur')}초 · {x.get('lufs')} LUFS · 피크 {x.get('tp')} dBTP · >6k {x.get('hi6k')}% · 음 {x.get('notes')}개",
                     f"out2/{name}.mp3"))
    o.append(row("", f"★ {PICK}: 2초 보다 떠났다가 다시 봄 (0.2초에 빠지고 다시 처음부터)", "mxp_leave.mp3", "mock2/mxp_leave.mp3"))
    o.append("<!--/xp-->")
    p = os.path.join(W, "listen.html"); s = open(p, encoding="utf-8").read()
    if "<!--xp-->" in s:
        s = s[:s.index("<!--xp-->")] + "\n".join(o) + s[s.index("<!--/xp-->") + len("<!--/xp-->"):]
    else:
        k = s.index("<!--v2-->")
        s = s[:k] + "\n".join(o) + "\n" + s[k:]
    open(p, "w", encoding="utf-8").write(s)


def main():
    info = {}
    for name in VARIANTS:
        info[name] = make(name); print(name, {k: v for k, v in info[name].items() if k != "path"})
    tl = b.timeline(gaze_at=0.4)
    for name in VARIANTS:
        b.mock("mxp_" + name, sel=b.REC_SEL, gz=name, cm=None, tl=tl, L=6.4, release_at=99)
    b.mock("mxp_leave", sel=b.REC_SEL, gz=PICK, cm=None, tl=tl, leave=tl["gaze"] + 2.0, regaze=tl["gaze"] + 2.8,
           L=9.3, release_at=99)
    json.dump(info, open(os.path.join(W, "cands_xp.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    b.REC_GZ = os.path.join(OUT, PICK + ".wav")
    b.video("mart", "Assets/_Project/Audio/Ambience/amb15_mart.wav", tag="xp")
    b.video("camp", "Assets/_Project/Audio/Ambience/amb15_camp_night.wav", ("Assets/_Project/Audio/Ambience/amb15_fire.wav", 0.7), tag="xp")
    page(info)


if __name__ == "__main__":
    if "--page" in sys.argv:
        page(json.load(open(os.path.join(W, "cands_xp.json"), encoding="utf-8")))
    else:
        main()
