# -*- coding: utf-8 -*-
"""12/17 소리 크기 전체 점검: 컷마다 Unity가 트는 그대로 섞어서 잰다 (LowerScreenSound 규칙).

- 바탕(amb): 컷이 cuts에 있으면 vol로 계속 (이어지는 컷 사이 페이드는 무시). 대사(Art/Audio/voice)가 나는 동안 −6dB.
- 사건(sfx): at초에 vol · fin · fout. 컷 끝에서 자름 (실제로는 다음 컷으로 이어질 수 있음).
- 고르기 멈춤의 −10dB, 위 화면(미디어아트) 소리는 넣지 않음.
- 크기: ITU BS.1770 K-가중 (momentary 400ms, 대사는 말하는 구간의 integrated).
python Tools/mix_audit_1217.py → Art/Review/mix_audit_1217/report.md · data.json (+ --wav 이면 컷별 믹스 wav)
"""
import json, os, sys, subprocess
import numpy as np
import soundfile as sf
from scipy.signal import lfilter, resample_poly

R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUTD = os.path.join(R, "Art", "Review", "mix_audit_1217"); os.makedirs(OUTD, exist_ok=True)
SR = 48000
CUES = json.load(open(os.path.join(R, "Assets", "_Project", "Data", "sound_cues.json"), encoding="utf-8"))
REACH = json.load(open(os.path.join(R, "Art", "Review", "steps_audit_1216", "reach.json")))

# K-가중 필터 (48kHz, BS.1770)
B1, A1 = [1.53512485958697, -2.69169618940638, 1.19839281085285], [1.0, -1.69065929318241, 0.73248077421585]
B2, A2 = [1.0, -2.0, 1.0], [1.0, -1.99004745483398, 0.99007225036621]
def kw(x): return lfilter(B2, A2, lfilter(B1, A1, x))
def blocks(x, win=0.4, hop=0.1):
    y = kw(x) ** 2; n, h = int(win * SR), int(hop * SR)
    if len(y) < n: return np.array([-70.0])
    c = np.cumsum(np.r_[0, y]); s = (c[n::h] - c[:-n:h]) / n
    return -0.691 + 10 * np.log10(s + 1e-12)
def integrated(x):
    m = blocks(x); m = m[m > -70]
    if not len(m): return -70.0
    g = -0.691 + 10 * np.log10(np.mean(10 ** ((m + 0.691) / 10)))
    m = m[m > g - 10]
    return float(-0.691 + 10 * np.log10(np.mean(10 ** ((m + 0.691) / 10)))) if len(m) else -70.0
def mmax(x): return float(blocks(x).max())

_cache = {}
def load(rel):
    if rel in _cache: return _cache[rel]
    p = os.path.join(R, *rel.split("/"))
    if rel.endswith(".wav"):
        x, sr = sf.read(p, always_2d=True); x = x.mean(1)
    else:
        o = subprocess.run(["ffmpeg", "-v", "error", "-i", p, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True).stdout
        x, sr = np.frombuffer(o, np.float32).astype(np.float64), SR
    if sr != SR: x = resample_poly(x, SR, sr)
    _cache[rel] = x; return x

def dur(c):
    return float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0",
                                 os.path.join(R, "Art", "Video", "play", f"{c}.mp4")], capture_output=True, text=True).stdout or 0)
def kind(rel):
    if "/voice/" in rel: return "voice"
    if "/steps17/" in rel: return "steps"
    return "sfx"

def mix(cut):
    L = int(dur(cut) * SR)
    if L <= 0: return None
    parts = {"voice": np.zeros(L), "amb": np.zeros(L), "steps": np.zeros(L), "sfx": np.zeros(L)}
    events = []
    for a in CUES["amb"]:
        if cut in a["cuts"]:
            x = load(a["file"]); rep = np.tile(x, L // len(x) + 1)[:L] * a.get("vol", 1)
            parts["amb"] += rep; events.append({"id": a["id"], "kind": "amb", "x": rep})
    for s in CUES["sfx"]:
        if s["cut"] != cut: continue
        x = load(s["file"]).copy() * s.get("vol", 1)
        fi, fo = int((s.get("fin") or 0) * SR), int((s.get("fout") or 0) * SR)
        if fi: x[:fi] *= np.linspace(0, 1, min(fi, len(x)))[:len(x[:fi])]
        if fo: x[-fo:] *= np.linspace(1, 0, min(fo, len(x)))[-len(x[-fo:]):]
        i = int(s["at"] * SR)
        if i >= L: continue
        seg = x[:L - i]; k = kind(s["file"])
        parts[k][i:i + len(seg)] += seg
        one = np.zeros(L); one[i:i + len(seg)] = seg
        events.append({"id": s["id"], "kind": k, "x": one, "at": s["at"], "vol": s.get("vol", 1), "file": s["file"]})
    v = np.abs(parts["voice"]); env = np.convolve(v, np.ones(4800) / 4800, "same") > 10 ** (-50 / 20)
    duck = np.where(env, 10 ** (-6 / 20), 1.0); duck = np.convolve(duck, np.ones(2400) / 2400, "same")
    parts["amb"] *= duck
    total = sum(parts.values())
    return parts, events, total, env

def main():
    rows = []
    for cut in REACH:
        m = mix(cut)
        if not m: continue
        parts, events, total, env = m
        r = {"cut": cut, "mix_I": round(integrated(total), 1), "mix_Mmax": round(mmax(total), 1),
             "peak_db": round(20 * np.log10(np.abs(total).max() + 1e-9), 1)}
        for k, x in parts.items():
            r[k] = round(integrated(x[env] if k == "voice" and env.any() else x), 1) if np.abs(x).max() > 1e-6 else None
        r["events"] = []
        for e in events:
            if e["kind"] == "amb": continue
            r["events"].append({"id": e["id"], "kind": e["kind"], "Mmax": round(mmax(e["x"]), 1), "vol": e["vol"], "at": e["at"]})
        rows.append(r)
        if "--wav" in sys.argv: sf.write(os.path.join(OUTD, f"{cut}.wav"), np.clip(total, -1, 1).astype(np.float32), SR)
        print(cut, r["mix_I"], r["voice"], r["amb"], r["steps"], r["sfx"], r["peak_db"])
    json.dump(rows, open(os.path.join(OUTD, "data.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)

if __name__ == "__main__":
    main()
