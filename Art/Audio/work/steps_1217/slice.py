"""발소리 녹음에서 한 걸음씩 잘라 내기 (12/17). 디딤(뒤꿈치) 시작 = 소리 시작 0.005초 앞.
python slice.py → oneshots/{mart,gravel}_NN.wav + slices.json(소리 시작 offset, 길이, dB)"""
import json, os
import numpy as np, librosa, soundfile as sf
H = os.path.dirname(os.path.abspath(__file__)); R = "D:/Projects/ADHD/ADHD"; SR = 48000
SRC = {"mart": f"{R}/Art/Audio/work/team_1216/raw/sfx_mart_footsteps_normal_B-01.mp3",
       "gravel": f"{R}/Art/Audio/work/team_1216/raw/sfx_campsite_footsteps_gravel_B-07.mp3"}
out = {}
for name, f in SRC.items():
    y, _ = librosa.load(f, sr=SR, mono=True)
    env = np.convolve(np.abs(y), np.ones(96) / 96, "same")
    on = librosa.onset.onset_detect(y=y, sr=SR, units="samples", backtrack=True, delta=0.15)
    starts = []
    for s in on:
        if not starts or s - starts[-1] > 0.28 * SR: starts.append(int(s))
    cand = []
    for i, s in enumerate(starts):
        nxt = starts[i + 1] if i + 1 < len(starts) else len(y)
        L = int(min(0.42 * SR, nxt - s - 0.02 * SR))
        if L < 0.18 * SR: continue
        a = max(0, s - int(0.005 * SR)); seg = y[a:a + L].copy()
        fo = int(0.08 * SR); seg[-fo:] *= np.linspace(1, 0, fo) ** 2
        db = 20 * np.log10(np.sqrt(np.mean(seg[:int(0.12 * SR)] ** 2)) + 1e-9)
        # 앞 0.01초가 조용해야(앞 걸음 꼬리 없음) 깨끗한 한 걸음
        pre = 20 * np.log10(np.sqrt(np.mean(y[max(0, s - int(0.05 * SR)):s] ** 2)) + 1e-9)
        cand.append((db - pre, db, seg))
    med = np.median([c[1] for c in cand])
    good = sorted([c for c in cand if abs(c[1] - med) < 3], key=lambda c: -c[0])[:10]
    out[name] = []
    for k, (clean, db, seg) in enumerate(good):
        seg = seg * 10 ** ((med - db) / 20)        # 걸음마다 크기 맞춤 (변화는 놓을 때 줌)
        p = f"{H}/oneshots/{name}_{k:02d}.wav"; sf.write(p, seg.astype(np.float32), SR)
        out[name].append({"file": os.path.basename(p), "len": round(len(seg) / SR, 3), "clean_db": round(float(clean), 1)})
    print(name, len(starts), "디딤 →", len(cand), "후보 →", len(good), "개, 대표 크기", round(float(med), 1), "dB")
json.dump(out, open(f"{H}/slices.json", "w"), indent=1)
