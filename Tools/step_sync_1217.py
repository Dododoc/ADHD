# -*- coding: utf-8 -*-
"""12/17 발소리 싱크: 걸음 하나하나를 영상의 디딤 순간에 놓는다.

- 디딤 = 카메라가 걸음마다 위아래로 흔들릴 때 가장 낮은 순간 (Art/Review/steps_sync_1216/bob.py로 24fps 측정 → bob/<cut>.json).
  1.1~3.2Hz로 거른 신호의 골(최솟값). 걸음 간격은 약 0.56초.
- 걷는 구간(WALK) = 12/16 밤 그림으로 본 구간(team_sound_1216.WALK · WALK_WHOLE) + 자갈 컷 + M1-1. 제자리 돌기는 넣지 않음 (사용자 규칙).
  구간 안에서 흔들림이 약해 골이 안 잡힌 자리는 같은 박자로 채우되, 앞으로 가는 중(steps_audit_1216/classify.txt의 W)일 때만.
- 첫 걸음 · 마지막(멈추는) 걸음은 조금 작게. 걸음마다 다른 한 걸음 소리(Art/Audio/work/steps_1217/oneshots) · 크기 ±1.5dB · 높이 ±2%.
- 카트 바퀴는 첫 걸음 0.15초 앞에서 시작, 마지막 걸음 0.3초 뒤에 멈춤.
- 컷마다 파일 하나: Assets/_Project/Audio/SFX/steps17/sfx17_{steps|cart}_<cut>.wav, sound_cues의 사건 s17_*.
- 예전 것(w16_* · amb_steps/amb_cart 컷 · s_gravel_* · t16_gravel_* · t16_steps_M51)은 sound_cues에서 빼고 ids를 "_off_1217"에 적어 둠.

python Tools/step_sync_1217.py            # 만들고 sound_cues.json 고침
python Tools/step_sync_1217.py --dry      # 걸음 시각만 출력
python Tools/step_sync_1217.py --revert   # 예전 것으로 되돌림 (백업 Art/Audio/work/steps_1217/sound_cues_before.json)
※ Tools/team_sound_1216.py를 다시 돌리면 w16_*가 돌아오므로 그 뒤에 이 파일을 다시 돌린다.
"""
import json, os, sys, glob, subprocess
import numpy as np
import soundfile as sf
from scipy.signal import resample_poly

R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(R, "Tools")); sys.path.insert(0, os.path.join(R, "Art", "Review", "steps_sync_1216"))
from detect import bandpass   # noqa: E402
CUES = os.path.join(R, "Assets", "_Project", "Data", "sound_cues.json")
WORK = os.path.join(R, "Art", "Audio", "work", "steps_1217")
OUT = os.path.join(R, "Assets", "_Project", "Audio", "SFX", "steps17")
REL = "Assets/_Project/Audio/SFX/steps17"
SR = 48000
CART_SRC = os.path.join(R, "Assets", "_Project", "Audio", "Ambience", "amb15_cart_roll.wav")
TARGET = {"S": -32.5, "O": -33.5, "G": -30.5}     # 12/17 크기 점검: 자갈 발소리가 캠핑 바탕보다 4dB 작아 +4.5dB     # 예전 걷기 파일과 같은 크기 (LUFS, 걷는 동안)
VOL = {"S": 0.5, "O": 0.6, "G": 0.6, "C": 0.45}
SURF = {"S": "mart", "O": "mart", "G": "gravel"}

# (컷, 시작초, 끝초, 종류) — S 마트 발 · O 밖(주차장) 발 · G 자갈 · C 카트
import team_sound_1216 as T   # noqa: E402
def dur(c):
    return float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0",
                                 os.path.join(R, "Art", "Video", "play", f"{c}.mp4")], capture_output=True, text=True).stdout)
def spans():
    sp = [w for w in T.WALK if w[0] not in ("M5-1", "T-3")]          # T-3 = 친구 발소리(카메라는 서 있음) → 그대로 둠
    sp += [(c, 0.0, dur(c), "SC") for c in sorted(T.WALK_WHOLE) if os.path.exists(os.path.join(R, "Art", "Video", "play", f"{c}.mp4"))]
    sp += [("M5-1", 0.5, 8.6, "SC"), ("M1-1", 1.0, 4.0, "S"),
           ("K3-3", 4.7, 10.3, "G"), ("K4-1", 0.0, 4.1, "G"), ("C6b-1", 0.6, 5.0, "G"), ("C6c-1", 0.6, 5.6, "G")]
    return sp
OFF_SFX_PREFIX = ("w16_steps", "w16_cart", "w16_gravel_K4-2")
OFF_SFX = {"s_gravel_K33", "s_gravel_K41", "t16_gravel_C6b1", "t16_gravel_C6c1", "t16_steps_M51"}

def classify(cut):
    for line in open(os.path.join(R, "Art", "Review", "steps_audit_1216", "classify.txt"), encoding="utf-8"):
        p = line.split()
        if p and p[0] == cut: return p[-1]
    return ""
def forward(letters, t):
    i = int(t * 6)
    return 0 <= i < len(letters) and letters[i] == "W"

def footfalls(cut, a, b):
    d = json.load(open(os.path.join(R, "Art", "Review", "steps_sync_1216", "bob", f"{cut}.json")))
    y = bandpass(np.array(d["y"])); fps = 24
    mins = []
    for i in range(2, len(y) - 2):
        if y[i] < y[i - 1] and y[i] <= y[i + 1] and y[i] < y[i - 2] and y[i] <= y[i + 2]:
            L = y[max(0, i - 16):i].max(); Rr = y[i + 1:i + 17].max()
            amp = min(L, Rr) - y[i]
            dd = y[i - 1] - 2 * y[i] + y[i + 1]; off = 0.5 * (y[i - 1] - y[i + 1]) / dd if dd else 0
            mins.append(((i + off) / fps, amp))
    allmins = [t for t, _ in mins]
    mins = [(t, m) for t, m in mins if a - 0.1 <= t <= b + 0.1 and m > 0.6]
    keep = []      # 0.35초보다 가까우면 큰 것만
    for t, m in sorted(mins, key=lambda x: -x[1]):
        if all(abs(t - k) >= 0.35 for k, _ in keep): keep.append((t, m))
    keep.sort()
    # 출발 · 멈춤: 처음과 끝은 흔들림이 또렷한 걸음이어야 함 (가운데 걸음 크기의 40% 미만인 끝 걸음은 걷기 전 · 멈춘 뒤의 흔들림)
    if len(keep) >= 3:
        med = float(np.median([m for _, m in keep]))
        while len(keep) > 2 and keep[0][1] < 0.4 * med: keep.pop(0)
        while len(keep) > 2 and keep[-1][1] < 0.4 * med: keep.pop()
    st = [t for t, _ in keep]
    if len(st) < 2: return st, 0.56
    cad = float(np.median(np.diff(st))); cad = min(max(cad, 0.48), 0.68)
    let = classify(cut); out = [st[0]]
    for t in st[1:]:      # 가운데 빈 곳만 채움 (흔들림이 약했던 걸음). 처음 · 끝 바깥으로는 늘리지 않음
        while t - out[-1] > 1.5 * cad and forward(let, out[-1] + cad):
            g = out[-1] + cad; near = [m for m in allmins if abs(m - g) <= 0.2 and m < t - 0.3]   # 가까운 골에 맞춤
            out.append(min(near, key=lambda m: abs(m - g)) if near else g)
        out.append(t)
    return [round(t, 3) for t in out], cad

def lufs(x):
    p = os.path.join(WORK, "_tmp.wav"); sf.write(p, x, SR)
    o = subprocess.run(["ffmpeg", "-nostats", "-i", p, "-af", "ebur128", "-f", "null", "-"], capture_output=True, text=True).stderr
    v = [l for l in o.splitlines() if l.strip().startswith("I:")]
    return float(v[-1].split()[1]) if v else -70.0

def shots(surf):
    return [sf.read(f)[0] for f in sorted(glob.glob(os.path.join(WORK, "oneshots", f"{surf}_*.wav")))]

def render_steps(cut, steps, kind, seed):
    rng = np.random.default_rng(seed); pool = shots(SURF[kind]); t0 = steps[0] - 0.02
    L = int((steps[-1] - t0 + 0.6) * SR); buf = np.zeros(L); last = -1
    for k, t in enumerate(steps):
        j = int(rng.integers(len(pool)))
        if j == last: j = (j + 1) % len(pool)
        last = j; s = pool[j]
        r = 1 + rng.uniform(-0.02, 0.02); s = resample_poly(s, 1000, int(1000 * r))
        g = 10 ** (rng.uniform(-1.5, 1.5) / 20)
        if k == 0: g *= 0.8                       # 출발 걸음
        if k == len(steps) - 1: g *= 0.85         # 멈추는 걸음
        if cut == "M5-1" and t > 2.2: g *= 1.15   # 서두르는 걸음 (예전 급한 발소리 자리)
        i = int((t - t0) * SR); buf[i:i + len(s)] += s[:L - i] * g
    if kind == "O": buf = np.convolve(buf, [0.6, 0.4], "same")      # 밖: 살짝 둥글게
    buf *= 10 ** ((TARGET[kind] - lufs(buf)) / 20)
    return t0, buf

def render_cart(steps):
    t0 = max(0.0, steps[0] - 0.15); t1 = steps[-1] + 0.3; L = int((t1 - t0) * SR)
    src, _ = sf.read(CART_SRC)
    if src.ndim > 1: src = src.mean(1)
    if _ != SR: src = resample_poly(src, SR, _)
    rep = np.tile(src, L // len(src) + 1)[:L]
    fi, fo = int(0.25 * SR), int(0.4 * SR)
    rep[:fi] *= np.linspace(0, 1, fi); rep[-fo:] *= np.linspace(1, 0, fo) ** 1.5
    rep *= 10 ** ((-30.2 - lufs(rep)) / 20)
    return t0, rep

def main():
    dry = "--dry" in sys.argv
    cues = json.load(open(CUES, encoding="utf-8")); back = os.path.join(WORK, "sound_cues_before.json")
    if "--revert" in sys.argv:
        b = json.load(open(back, encoding="utf-8")); json.dump(b, open(CUES, "w", encoding="utf-8"), ensure_ascii=False, indent=1); print("되돌림"); return
    if not os.path.exists(back) and not dry: json.dump(cues, open(back, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    os.makedirs(OUT, exist_ok=True); new = []; report = []
    for n, (cut, a, b, kinds) in enumerate(spans()):
        steps, cad = footfalls(cut, a, b)
        if len(steps) < 2: report.append(f"{cut}: 걸음 못 찾음 ({a}~{b})"); continue
        report.append(f"{cut:7s} {a:4.1f}~{b:4.1f} → {len(steps):2d}걸음 {steps[0]:.2f}~{steps[-1]:.2f} (간격 {cad:.2f})")
        if dry: continue
        for k in kinds:
            if k == "C":
                t0, buf = render_cart(steps); name = f"sfx17_cart_{cut}.wav"
            else:
                t0, buf = render_steps(cut, steps, k, n * 7 + 1); name = f"sfx17_steps_{cut}.wav"
            sf.write(os.path.join(OUT, name), (np.clip(buf, -1, 1)).astype(np.float32), SR, subtype="PCM_16")
            new.append({"id": f"s17_{'cart' if k == 'C' else 'steps'}_{cut}", "file": f"{REL}/{name}", "cut": cut, "at": round(t0, 3), "vol": VOL[k]})
    print("\n".join(report))
    if dry: return
    off = [x["id"] for x in cues["sfx"] if x["id"] in OFF_SFX or x["id"].startswith(OFF_SFX_PREFIX) and x["cut"] != "T-3"]
    cues["sfx"] = [x for x in cues["sfx"] if x["id"] not in off and not x["id"].startswith("s17_")] + new
    for a in cues["amb"]:
        if a["id"] in ("amb_steps", "amb_cart") and a["cuts"]: a["cuts_before_1217"] = a["cuts"]; a["cuts"] = []
    cues["_off_1217"] = sorted(set(cues.get("_off_1217", [])) | set(off))
    json.dump(cues, open(CUES, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    json.dump({"steps": {x["id"]: x for x in new}, "report": report}, open(os.path.join(WORK, "steps.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(f"사건 {len(new)}개 넣음, 예전 {len(off)}개 뺌")

if __name__ == "__main__":
    main()
