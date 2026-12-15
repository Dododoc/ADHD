# -*- coding: utf-8 -*-
"""위 화면 생각 고르기 소리 2차 후보 (12/15 오후). 위 화면 그림의 실제 움직임(코드에서 읽은 시간 · 곡선)에 1:1로 맞춤.
사용자 피드백: 고르는 소리는 '공기 휙처럼 선택되는 느낌', 응시 소리는 고를 때까지 '차오르는' 느낌 (원래 소리는 모두 싫음).

  Tools/audio_env/venv/Scripts/python.exe Tools/mediaart_sounds_1215b.py
  입력: Art/Audio/work/mediaart_1215/fs2 (Freesound CC0 미리듣기), make2 (earshot make)
  출력: out2/*.wav|mp3, mock2/*.mp3 (모형), cands2.json (측정값). 설명 · 그림 분석 표: Docs/MEDIAART_SOUND_1215.md

그림 (FlowFinalOriginal 코드, 마트 · 캠핑 같음):
  응시 0~4초: 바라본 생각이 커지고 떠오름 I = lerp(p, smoothstep(p), .5), p = t/4. 나머지 생각은 0.28~3.92초에
             오므라들며 흐려져 사라짐. 바라본 곳으로 별 먼지가 모임 (charge, 약 90 ms 늦게 따라감)
  4.0초 (처음 생각 정해짐, 이벤트 없음 → ReadingSeconds가 4에 닿는 순간): 별 먼지가 한 프레임에 풀리고, 커진 글자가
             터진 뒤 알갱이가 화면 가운데로 날아가 0.19~1.23초에 내려앉음 (날며 반짝). 꼬리 생각은 0.65초부터 차례로 펼쳐짐
  꼬리 응시 1.15초 → 0.72초 되돌아옴 → CompanionMartSelected / camp Commit (꼬리까지 정해짐): 고른 생각이 가운데서
             바깥으로 터짐 (처음 빠르고 점점 느려짐, 아래로 가라앉음), 알갱이는 1.15초부터 2.75~3.3초에 사라짐.
             다른 생각들이 0.65초부터 0.53초 간격으로 차례로 터짐
소리:
  응시 gz*  = 0~4초 I 곡선으로 커지고(-42 → -22 dB), 같은 곡선으로 밝아짐(800 Hz 아래만 → 전체). 4.0~4.15초에 빠짐
  고름 selw* = 4.0초(처음 생각이 정해진 순간)부터 1.3초: 0초 작은 터짐, 0.55~0.7초 가장 큼, 1.2초쯤 내려앉으며 끝
  확정 cm*  = 꼬리까지 정해진 순간부터 3초: 바깥으로 퍼지는 공기, 반짝임이 3초에 걸쳐 잦아듦
"""
import json, os, subprocess, sys
import numpy as np, soundfile as sf

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mediaart_sounds_1215 as v1   # noqa: E402

R, W, SR = v1.R, v1.W, v1.SR
OUT, MOCK = os.path.join(W, "out2"), os.path.join(W, "mock2")
DWELL, REL = 4.0, 0.15          # ThoughtFringe.ExhibitionDwell, 정해진 뒤 응시 소리가 빠지는 시간
TAIL_DWELL, RETURN = 1.15, 0.72  # ThoughtFringe.TailDwell, ReturnSeconds
EQ = "highpass=f=90,lowpass=f=8500"   # 낮은 웅웅 · 날카로운 높은 소리 빼기


def load(path, af=""):
    chain = ["-af", af] if af else []
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", path, *chain, "-ac", "2", "-ar", str(SR), "-f", "f32le", "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, 2).copy()


def write(dirp, name, x):
    p = os.path.join(dirp, name + ".wav")
    sf.write(p, x, SR, subtype="PCM_16")
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", p, "-b:a", "192k", p[:-4] + ".mp3"], check=True)
    return p


def bright(x):
    m = x.mean(1); S = np.abs(np.fft.rfft(m * np.hanning(len(m)))) ** 2; f = np.fft.rfftfreq(len(m), 1 / SR)
    return round(float(S[f > 6000].sum() / S.sum() * 100), 1)


def lowpass(x, hz):
    """한 번 거른 판 (ffmpeg로, 두 번 걸어 기울기 24 dB/oct)"""
    tmp = os.path.join(W, "_lp.wav"); sf.write(tmp, x, SR, subtype="FLOAT")
    y = load(tmp, f"lowpass=f={hz},lowpass=f={hz}"); os.remove(tmp)
    return y[:len(x)]


def env_db(x, step=0.25, upto=None):
    n = int(step * SR); m = (len(x) if upto is None else int(upto * SR)) // n
    q = np.sqrt((x[:m * n].reshape(m, n, -1) ** 2).mean((1, 2)))
    return [round(float(20 * np.log10(v + 1e-9)), 0) for v in q]


def peak_at(x):
    hop = SR // 20; n = len(x) // hop
    r = np.sqrt((x[:n * hop].reshape(n, hop, -1) ** 2).mean((1, 2)))
    return (int(np.argmax(np.convolve(r, np.ones(3) / 3, "same"))) + 0.5) * hop / SR


def I_curve(p):
    """위 화면 응시 커짐 곡선 (TF:288 Inflation): lerp(p, smoothstep(p), .5)"""
    p = np.clip(p, 0, 1)
    return 0.5 * p + 0.5 * p * p * (3 - 2 * p)


def gaze(name, path, a=0.0, b=None, af=EQ, target=-27.0, flat=0.8, lo=-42.0, hi=-22.0, dark=800):
    """응시 소리 (길이 DWELL+REL). 원본 음량 흐름을 flat만큼 편 뒤 I 곡선으로 lo → hi dB, 밝기도 I로 (dark Hz 아래만 → 전체).
    원본에서 가장 큰 곳을 3.95초로 옮김. a · b는 af(늘이기 포함) 뒤의 초"""
    x = load(os.path.join(W, path), af)
    x = x[int(a * SR):int(b * SR) if b else len(x)].copy()
    shift = int(3.95 * SR) - int(peak_at(x) * SR)
    x = np.vstack([np.zeros((shift, 2), np.float32), x]) if shift > 0 else x[-shift:]
    L = int((DWELL + REL) * SR)
    x = np.vstack([x, np.zeros((max(0, L - len(x)), 2), np.float32)])[:L]
    t = np.arange(L) / SR
    w = int(0.2 * SR)
    e = np.sqrt(np.convolve((x ** 2).mean(1), np.ones(w) / w, "same")) + 1e-6
    ref = e[int(3.85 * SR):int(4.0 * SR)].mean()
    g = np.minimum((ref / e) ** flat, 10 ** (18 / 20))
    I = I_curve(t / DWELL)
    x = x * g[:, None]
    x = lowpass(x, dark) * (1 - I)[:, None] + x * I[:, None]      # 그림이 차오르는 만큼 밝아짐
    env = 10 ** ((lo + (hi - lo) * I - hi) / 20) * np.clip(t / 0.08, 0, 1)
    env *= (1 - np.clip((t - DWELL) / REL, 0, 1)) ** 2
    x = x * env[:, None]
    x = v1.norm(v1.norm(x, target, -6.0), target, -6.0)
    write(OUT, name, x)
    i, tp = v1.lufs(x)
    return dict(file=name, src=path, dur=round(L / SR, 2), lufs=round(i, 1), tp=round(tp, 1), hi6k=bright(x),
                env=env_db(x, upto=4.0))


def shot(name, path, a=0.0, b=None, af=EQ, target=-20.0, pk=None, L=1.3, fin=0.01, fout=0.25):
    """고르는 소리 · 확정 소리. pk를 주면 가장 큰 곳을 pk초로 옮김. 길이 L초, 끝 fout초는 내려앉음"""
    x = load(os.path.join(W, path), af)
    x = x[int(a * SR):int(b * SR) if b else len(x)].copy()
    if pk is not None:
        shift = int(pk * SR) - int(peak_at(x) * SR)
        x = np.vstack([np.zeros((shift, 2), np.float32), x]) if shift > 0 else x[-shift:]
    n = int(L * SR)
    x = np.vstack([x, np.zeros((max(0, n - len(x)), 2), np.float32)])[:n]
    fi, fo = max(1, int(fin * SR)), int(fout * SR)
    x[:fi] *= np.linspace(0, 1, fi)[:, None]; x[-fo:] *= np.linspace(1, 0, fo)[:, None] ** 2
    x = v1.norm(v1.norm(x, target, -3.0), target, -3.0)
    write(OUT, name, x)
    i, tp = v1.lufs(x)
    return dict(file=name, src=path, dur=round(n / SR, 2), lufs=round(i, 1), tp=round(tp, 1), hi6k=bright(x),
                peak=round(peak_at(x), 2), env=env_db(x, 0.1))


FS = "fs2/"
SELECTS = [   # 4.0초(처음 생각이 정해짐)부터: 알갱이가 가운데로 날아가 0.19~1.23초에 내려앉음 → 가장 큰 곳 0.55~0.7, 1.3초에 끝
    ("selw1_strainer", lambda n: shot(n, FS + "742833_woosh-metal-tea-strainer-4-slowed-down_preview-hq.mp3",
                                      af=EQ + ",rubberband=tempo=0.6", pk=0.6)),
    ("selw2_fur",      lambda n: shot(n, FS + "843664_stuffedcreaturefur5_preview-hq.mp3", 0.1, None,
                                      af=EQ + ",rubberband=tempo=0.55", pk=0.55)),
    ("selw3_skimmer",  lambda n: shot(n, FS + "742956_woosh-metal-skimmer-2-slowed_preview-hq.mp3", 0.1, None,
                                      af=EQ + ",rubberband=tempo=0.7", pk=0.6)),
    ("selw4_glints",   lambda n: shot(n, "make2/sel_whoosh_glints.wav", pk=0.6)),
    ("selw5_magic",    lambda n: shot(n, FS + "877981_whoosh-magic-sparkle_preview-hq.mp3", 0.0, None,
                                      af="highpass=f=90,lowpass=f=7000", pk=0.55, fout=0.45)),
    ("selw6_inward",   lambda n: shot(n, "make2/sel_inward.wav", af="highpass=f=90,lowpass=f=7000", pk=1.1, fout=0.15)),
]
COMMITS = [   # 꼬리까지 정해진 순간부터 3초: 바깥으로 터져 가라앉고 알갱이가 2.75~3.3초에 사라짐
    ("cm1_burst_out",  lambda n: shot(n, "make2/commit_burst_out.wav", target=-23, L=3.0, fout=0.6)),
    ("cm2_magic_long", lambda n: shot(n, FS + "877981_whoosh-magic-sparkle_preview-hq.mp3",
                                      af="highpass=f=90,lowpass=f=7000", target=-23, L=3.0, fout=0.8)),
]
GAZES = [     # 0~4초 응시: I 곡선으로 커지고 밝아짐, 4.0~4.15초에 빠짐
    ("gz1_air_swell",   lambda n: gaze(n, "make2/gaze_noise_swell.wav", 0, 4.2)),
    ("gz2_star_gather", lambda n: gaze(n, "make2/gaze_shimmer_fill.wav", 0, 5.4, af=EQ + ",rubberband=tempo=0.78",
                                       flat=0.5)),
    ("gz3_warm_swell",  lambda n: gaze(n, "make2/gaze_warm_swell.wav", 0, 4.2)),
    ("gz4_reverse_air", lambda n: gaze(n, FS + "503807_reverse-fx-8-wav_preview-hq.mp3", af=EQ + ",rubberband=tempo=0.92")),
    ("gz5_riser_soft",  lambda n: gaze(n, FS + "859482_cinematic-riser-3-subtle_preview-hq.mp3", 0, 4.0,
                                       af=EQ + ",rubberband=tempo=0.58")),
]

REC_SEL, REC_GZ, REC_CM = "selw1_strainer", "gz1_air_swell", "cm1_burst_out"


def put(mix, f, at, gain=1.0, cut=None, fade=0.2):
    x = sf.read(f if os.path.isabs(f) else os.path.join(OUT, f + ".wav"), dtype="float32", always_2d=True)[0]
    if x.shape[1] == 1: x = np.repeat(x, 2, axis=1)
    if cut is not None:   # 응시가 cut초에 떠남 → fade초 동안 빠짐 (LowerScreenSound.GazeFocus와 같게)
        k = int(cut * SR); fo = int(fade * SR)
        x = x[:k + fo].copy(); x[k:] *= np.linspace(1, 0, len(x) - k)[:, None]
    i = int(at * SR); x = x[:max(0, len(mix) - i)]
    mix[i:i + len(x)] += x * gain


def timeline(gaze_at=1.2, tail_gap=1.6):
    """실제 순서의 초: 열림 0 → 응시 시작 → +4 처음 생각 정해짐(고르는 소리) → 꼬리가 펼쳐지고(0.65~1.5초)
    tail_gap 뒤 꼬리를 봄 → +1.15 확정 → +0.72 되돌아옴 → 꼬리까지 정해짐(확정 소리, 위 화면 터짐)"""
    lock = gaze_at + DWELL
    tail_look = lock + tail_gap
    commit = tail_look + TAIL_DWELL + RETURN
    return dict(open=0.0, gaze=gaze_at, lock=lock, tail_look=tail_look, commit=commit)


def mock(name, sel=None, gz=None, cm=None, L=None, tl=None, leave=None, regaze=None, release_at=None,
         amb="Assets/_Project/Audio/Ambience/amb15_mart.wav", amb2=None, amb_off=10.0, pad="pad2_warm_A"):
    """Unity와 같은 곡선: 열림(0.3초) 뒤 1초 S자로 -10 dB · 판 들어옴. release_at(=SetDim(false), 아래 영상 시작) 뒤 1초에 돌아옴.
    실제로는 꼬리까지 정해진 뒤 위 화면 연출(마트 약 24초 · 캠핑 약 23초)이 끝나야 아래 영상이 시작돼서 그동안 줄인 채로 있음.
    모형은 확정 2.5초 뒤에 풀어 돌아오는 것까지 들리게 함"""
    tl = tl or timeline()
    open_at = 0.3
    if regaze is not None:   # 떠났다 다시 봄: 정해지는 초가 다시 본 초 + 4
        tl = dict(tl); tl["lock"] = regaze + DWELL; tl["tail_look"] = tl["lock"] + 1.6
        tl["commit"] = tl["tail_look"] + TAIL_DWELL + RETURN
    release_at = release_at if release_at is not None else tl["commit"] + 2.5
    L = L or release_at + 2.0
    n = int(L * SR); t = np.arange(n) / SR
    a = v1.load(os.path.join(R, amb))[int(amb_off * SR):int(amb_off * SR) + n]
    if amb2:
        a = a + v1.load(os.path.join(R, amb2[0]))[int(amb_off * SR):int(amb_off * SR) + n] * amb2[1]
    down = v1.smooth(t, open_at, open_at + 1.0) * (1 - v1.smooth(t, release_at, release_at + 1.0))
    mix = a * (10 ** (-10 * down / 20))[:, None]
    p = sf.read(os.path.join(W, "out", pad + ".wav"), dtype="float32")[0]
    p = np.tile(p, (int(np.ceil(n / len(p))), 1))[:n]
    mix += p * down[:, None]
    open_at += 0.0
    g0 = open_at + tl["gaze"]
    if gz:
        if regaze is not None:
            put(mix, gz, open_at + tl["gaze"], cut=leave - tl["gaze"])
            put(mix, gz, open_at + regaze)
        else:
            put(mix, gz, g0)
    if sel: put(mix, sel, open_at + tl["lock"])
    if cm: put(mix, cm, open_at + tl["commit"])
    fo = int(0.3 * SR); mix[-fo:] *= np.linspace(1, 0, fo)[:, None]
    pk = np.abs(mix).max()
    if pk > 0.9: mix *= 0.9 / pk
    pth = os.path.join(MOCK, name + ".wav")
    sf.write(pth, mix, SR, subtype="PCM_16")
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", pth, "-b:a", "192k", pth[:-4] + ".mp3"], check=True)
    keep_wav = name.startswith("m2_rec")
    if not keep_wav: os.remove(pth)
    marks = {k: round(open_at + v, 2) for k, v in tl.items() if k != "open"}
    marks.update(open=open_at, release=round(release_at, 2), L=round(L, 2))
    return dict(file=name + ".mp3", marks=marks)


def main():
    import glob
    os.makedirs(OUT, exist_ok=True); os.makedirs(MOCK, exist_ok=True)
    for f in glob.glob(os.path.join(OUT, "*")) + glob.glob(os.path.join(MOCK, "*")): os.remove(f)   # 예전 판 지움
    info = {}
    for name, fn in SELECTS + COMMITS + GAZES:
        info[name] = fn(name); print(name, info[name])
    mocks = {}
    for name, _ in SELECTS:      # 응시 ★ + 고르는 소리 바꿔 가며 (확정 ★)
        mocks["m2_sel_" + name] = mock("m2_sel_" + name, sel=name, gz=REC_GZ, cm=REC_CM)
    for name, _ in GAZES:        # 응시 바꿔 가며 (고르는 소리 ★, 확정 ★)
        mocks["m2_gz_" + name] = mock("m2_gz_" + name, sel=REC_SEL, gz=name, cm=REC_CM)
    for name, _ in COMMITS:
        mocks["m2_cm_" + name] = mock("m2_cm_" + name, sel=REC_SEL, gz=REC_GZ, cm=name)
    tl = timeline()
    mocks["m2_rec_leave"] = mock("m2_rec_leave", sel=REC_SEL, gz=REC_GZ, cm=REC_CM, leave=tl["gaze"] + 1.8,
                                 regaze=tl["gaze"] + 2.6)
    mocks["m2_rec_mart"] = mock("m2_rec_mart", sel=REC_SEL, gz=REC_GZ, cm=REC_CM)
    mocks["m2_rec_camp"] = mock("m2_rec_camp", sel=REC_SEL, gz=REC_GZ, cm=REC_CM,
                                amb="Assets/_Project/Audio/Ambience/amb15_camp_night.wav",
                                amb2=("Assets/_Project/Audio/Ambience/amb15_fire.wav", 0.7))
    mocks["m2_rec_noselect"] = mock("m2_rec_noselect", sel=None, gz=REC_GZ, cm=None)   # 지금 Unity 상태(판 · 덕킹만)에 응시만
    json.dump(dict(cands=info, mocks=mocks, rec=[REC_GZ, REC_SEL, REC_CM], timeline=tl),
              open(os.path.join(W, "cands2.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)


# ---- 듣는 페이지 (listen.html 맨 위 칸, <!--v2--> ~ <!--/v2--> 사이를 새로 씀) ----
DESC = {
    "gz1_air_swell":   ("★", "부드러운 공기가 4초 동안 차오름. 고르게 오르고 밝아짐", "earshot make (분홍 잡음, 거름이 열림) · 표기 불필요"),
    "gz2_star_gather": ("", "별 먼지가 모이는 그림에 맞춘 판: 작은 반짝임이 점점 잦아짐. 처음 2초는 거의 안 들림", "earshot make · 표기 불필요"),
    "gz3_warm_swell":  ("", "따뜻한 신스 판이 부풀어 오름. 음이 있어 판과 화음이 됨", "earshot make (pad/glass) · 표기 불필요"),
    "gz4_reverse_air": ("", "거꾸로 튼 공기 휙이 4초에 걸쳐 오름. 가장 고르게 오름", "Freesound #503807 reverse fx 8 · reathance · CC0"),
    "gz5_riser_soft":  ("", "영화 같은 조용한 오름. 0.75초부터 들림", "Freesound #859482 Cinematic Riser #3 subtle · BeaconStudio · CC0"),
    "selw1_strainer":  ("★", "짧고 부드러운 공기 휙. 0.57초에 가장 큼, 높은 소리 없음", "Freesound #742833 Woosh - Metal tea strainer 4 (slowed) · Sadiquecat · CC0"),
    "selw2_fur":       ("", "털 뭉치가 지나가는 듯한 한 번의 '훅'", "Freesound #843664 StuffedCreatureFur5 · Huglex · CC0"),
    "selw3_skimmer":   ("", "더 길고 고르게 지나가는 휙 (결이 조금 거침)", "Freesound #742956 Woosh - Metal Skimmer 2 (slowed) · Sadiquecat · CC0"),
    "selw4_glints":    ("", "공기 휙 + 날아가는 알갱이처럼 0.2~1.2초 작은 반짝임", "earshot make · 표기 불필요"),
    "selw5_magic":     ("", "휙 + 반짝이는 꼬리. 가장 '마법' 같음", "Freesound #877981 Whoosh Magic Sparkle · Qvantor · CC0"),
    "selw6_inward":    ("", "안으로 빨려 들며 1.1초(알갱이가 내려앉는 순간)에 멎음", "earshot make · 표기 불필요"),
    "cm1_burst_out":   ("★", "바깥으로 퍼지는 공기 한 번 + 반짝임이 3초에 걸쳐 잦아듦 (그림의 터짐 · 가라앉음 모양)", "earshot make · 표기 불필요"),
    "cm2_magic_long":  ("", "휙 뒤 반짝임이 길게 이어짐", "Freesound #877981 Whoosh Magic Sparkle · Qvantor · CC0"),
}
VIS = [  # 그림 → 언제 → 소리 (Docs/MEDIAART_SOUND_1215.md 0-1과 같은 내용, 줄임)
    ("바라본 생각이 커지고 떠오름, 나머지는 오므라들며 사라짐, 별 먼지가 모임", "응시 0~4초 · I = lerp(p, smoothstep(p), .5)", "응시 소리가 같은 I 곡선으로 -42 → -22 dB, 밝기도 I로 열림"),
    ("응시를 떠남", "마우스 0.18초 / 시선 1.1초 뒤 0으로", "0.2초에 빠짐. 시계가 멈추면 소리도 멈춤"),
    ("처음 생각이 정해짐: 별 먼지가 풀리고 글자가 터져 알갱이가 가운데로 날아가 내려앉음 (반짝)", "4.0초 · 0.19~1.23초에 내려앉음", "응시 소리 4.0~4.15초에 빠짐 → 고르는 소리 1.3초 (0.55~0.7초에 가장 큼, 1.2초에 내려앉음)"),
    ("꼬리 생각이 바깥으로 펼쳐짐 → 꼬리 응시 1.15초 → 0.72초 되돌아옴", "정해진 뒤 0.65초~", "소리 없음"),
    ("꼬리까지 정해짐: 생각이 바깥으로 터지고(빠르다 느려짐) 가라앉으며 2.75~3.3초에 사라짐", "CompanionMartSelected · 캠핑 Commit", "확정 소리 3초: 퍼지는 공기 + 잦아드는 반짝임 (-23 LUFS)"),
    ("다른 생각들이 0.53초 간격으로 터지고, 그림이 생겨 아래로 내려옴", "확정 뒤 마트 약 24초 · 캠핑 약 23초", "그동안 아래 소리 -10 dB + 판 유지 → 아래 영상이 시작되면 1초에 돌아옴"),
]


def page():
    import html
    j = json.load(open(os.path.join(W, "cands2.json"), encoding="utf-8"))
    c, m = j["cands"], j["mocks"]
    def row(star, title, meta, src):
        return (f"<div class=c><span class=s>{star}</span><div>{title}<div class=m>{html.escape(meta)}</div></div>"
                f"<audio controls preload=none src='{src}'></audio></div>")
    def cand(n):
        star, d, src = DESC[n]; x = c[n]
        return row(star, f"<b>{n}</b> — {html.escape(d)}", f"{src} · {x['dur']}초 · {x['lufs']} LUFS · 피크 {x['tp']} dBTP · >6k {x['hi6k']}%", f"out2/{n}.mp3")
    mk = m["m2_rec_mart"]["marks"]
    o = ["<!--v2-->", "<h2 style='color:#f5c542'>2차 (12/15 오후) — 위 화면 그림에 맞춘 응시 · 고름 · 확정 소리</h2>",
         "<p>지금 Unity에는 <b>아래 소리 -10 dB 줄이기 + 바탕 판 pad2_warm_A</b>가 들어가 있고, 팀원 응시 소리는 껐어요. "
         "응시 · 고름 · 확정 자리는 비어 있어요 (고르면 <code>LowerScreenSound.cs</code> 맨 위 상수 한 줄씩). 자세한 표: <code>Docs/MEDIAART_SOUND_1215.md</code> 0-1.</p>",
         "<table style='border-collapse:collapse;font-size:13px;margin:8px 0'><tr><th align=left>위 화면 그림</th><th align=left>언제</th><th align=left>소리</th></tr>"]
    for a, b, s_ in VIS:
        o.append(f"<tr style='border-top:1px solid #333'><td style='padding:4px'>{html.escape(a)}</td><td style='padding:4px;color:#9cd'>{html.escape(b)}</td><td style='padding:4px'>{html.escape(s_)}</td></tr>")
    o.append("</table>")
    o.append(f"<h3>모형 — 실제 순서와 초 (열림 {mk['open']}초 → 응시 {mk['gaze']}초 → <b>처음 생각이 정해짐 {mk['lock']}초 (고르는 소리)</b> → 꼬리 응시 {mk['tail_look']}초 → "
             f"<b>꼬리까지 정해짐 {mk['commit']}초 (확정 소리)</b> → 모형에서만 {mk['release']}초에 아래 소리를 되돌림, 실제는 약 24초 뒤)</h3>")
    o.append(row("★", "★ 조합 (마트): 응시 gz1 → 고름 selw1 → 확정 cm1", "m2_rec_mart.mp3", "mock2/m2_rec_mart.mp3"))
    o.append(row("★", "★ 조합 (캠핑 밤 + 불)", "m2_rec_camp.mp3", "mock2/m2_rec_camp.mp3"))
    o.append(row("", "응시하다 떠났다가 다시 봄 (0.2초에 빠지고 다시 0초부터)", "m2_rec_leave.mp3", "mock2/m2_rec_leave.mp3"))
    o.append(row("", "지금 Unity 상태(줄이기 + 판) + 응시 ★만", "m2_rec_noselect.mp3", "mock2/m2_rec_noselect.mp3"))
    if os.path.exists(os.path.join(W, "rec")):
        for f in sorted(os.listdir(os.path.join(W, "rec"))):
            if f.endswith(".mp4"):
                o.append(f"<div class=c><span class=s>영상</span><div>실제 FlowFinal 화면 + ★ 소리: {f}<div class=m>rec/{f} (화면은 자동 진행으로 녹화, 소리는 로그의 응시 · 정해짐 · 확정 초에 맞춰 얹음)</div></div>"
                         f"<video controls preload=none width=320 src='rec/{f}'></video></div>")
    o.append("<h3>응시 소리 (4.15초 · 파일 초 = 바라본 초 · 고르는 소리 ★ · 확정 ★와 같이)</h3>")
    for n, _ in GAZES:
        o.append(row(DESC[n][0], f"모형: 응시 <b>{n}</b>", f"m2_gz_{n}.mp3", f"mock2/m2_gz_{n}.mp3")); o.append(cand(n))
    o.append("<h3>고르는 소리 (처음 생각이 정해진 순간 · 1.3초 · 응시 ★ · 확정 ★와 같이)</h3>")
    for n, _ in SELECTS:
        o.append(row(DESC[n][0], f"모형: 고름 <b>{n}</b>", f"m2_sel_{n}.mp3", f"mock2/m2_sel_{n}.mp3")); o.append(cand(n))
    o.append("<h3>확정 소리 (꼬리까지 정해져 생각이 터질 때 · 3초)</h3>")
    for n, _ in COMMITS:
        o.append(row(DESC[n][0], f"모형: 확정 <b>{n}</b>", f"m2_cm_{n}.mp3", f"mock2/m2_cm_{n}.mp3")); o.append(cand(n))
    o.append("<h2>1차 (12/15 오전) — 아래는 예전 후보</h2><!--/v2-->")
    p = os.path.join(W, "listen.html"); s = open(p, encoding="utf-8").read()
    if "<!--v2-->" in s:
        s = s[:s.index("<!--v2-->")] + "\n".join(o) + s[s.index("<!--/v2-->") + len("<!--/v2-->"):]
    else:
        k = s.index("</p>") + 4
        s = s[:k] + "\n" + "\n".join(o) + s[k:]
    s = s.replace("<title>생각 고르기 소리 후보 12/15</title>", "<title>생각 고르기 소리 12/15 (2차)</title>")
    open(p, "w", encoding="utf-8").write(s)


# ---- 실제 화면 + ★ 소리 영상 (rec/<name>/f_*.jpg 8 fps + rec/log.txt → rec/<name>_rec.mp4) ----
def video(name, amb, amb2=None, tag="rec"):
    import re
    rec = os.path.join(W, "rec"); lines = open(os.path.join(rec, "log.txt"), encoding="utf-8").read().splitlines()
    t_cap = next(float(l.split("\t")[0]) for l in lines if f"CAP {name} start" in l)
    frames = [l for l in lines if f"\tF {name} " in l]
    ft = [(float(re.search(r" t=([\d.]+)", l).group(1)), float(re.search(r"age=([\d.]+)", l).group(1)),
           int(re.search(r"key=(-?\d+)", l).group(1))) for l in frames]
    L = len(frames) / 8.0
    lock = next((t for t, a, k in ft if k != 0 and a >= 3.98), None)
    ev = lambda tag: next((float(l.split("\t")[0]) - t_cap for l in lines if f"SOUND {tag}" in l and float(l.split("\t")[0]) >= t_cap), None)
    sel_t, com_t = ev("select"), ev("commit")
    lock = sel_t if sel_t is not None else lock
    starts = [t - a for t, a, k in ft if k != 0 and lock is not None and t <= lock]
    gaze0 = starts[-1] if starts else (lock - 4.0 if lock else None)
    n = int(L * SR); t = np.arange(n) / SR
    def bed(f):
        x = v1.load(os.path.join(R, f)); x = np.concatenate([x[int(10 * SR):], x[:int(10 * SR)]])
        return np.tile(x, (int(np.ceil(n / len(x))), 1))[:n]
    a = bed(amb)
    if amb2: a = a + bed(amb2[0]) * amb2[1]
    down = v1.smooth(t, 0, 1.0)
    mix = a * (10 ** (-10 * down / 20))[:, None]
    pd = sf.read(os.path.join(W, "out", "pad2_warm_A.wav"), dtype="float32")[0]
    mix += np.tile(pd, (int(np.ceil(n / len(pd))), 1))[:n] * down[:, None]
    if gaze0 is not None: put(mix, REC_GZ, max(0.0, gaze0))
    if lock is not None: put(mix, REC_SEL, lock)
    if com_t is not None: put(mix, REC_CM, com_t)
    pk = np.abs(mix).max()
    if pk > 0.9: mix *= 0.9 / pk
    wav = os.path.join(rec, f"_{name}_{tag}.wav"); sf.write(wav, mix, SR, subtype="PCM_16")
    out = os.path.join(rec, f"{name}_{tag}.mp4")
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-framerate", "8", "-i", os.path.join(rec, name, "f_%05d.jpg"), "-i", wav,
                    "-vf", "scale=480:540:out_range=tv,fps=24,format=yuv420p", "-pix_fmt", "yuv420p", "-color_range", "tv", "-c:v", "libx264", "-crf", "20", "-c:a", "aac", "-b:a", "192k",
                    "-shortest", out], check=True)
    os.remove(wav)
    print(name, dict(L=round(L, 2), gaze=gaze0, lock=lock, commit=com_t))
    return dict(L=L, gaze=gaze0, lock=lock, commit=com_t)


if __name__ == "__main__":
    if "--video" in sys.argv:
        video("mart", "Assets/_Project/Audio/Ambience/amb15_mart.wav")
        video("camp", "Assets/_Project/Audio/Ambience/amb15_camp_night.wav", ("Assets/_Project/Audio/Ambience/amb15_fire.wav", 0.7))
        page(); sys.exit(0)
    if "--page" in sys.argv: page()
    else: main(); page()
