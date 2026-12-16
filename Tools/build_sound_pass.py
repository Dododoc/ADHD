# -*- coding: utf-8 -*-
"""첫 소리 패스 (12/15). 후보(CC0) → 바탕 루프 · 사건 소리 wav를 만들고 sound_cues.json에 씀.

  Tools/audio_env/venv/Scripts/python.exe Tools/build_sound_pass.py
  → Assets/_Project/Audio/Ambience/amb15_*.wav, Assets/_Project/Audio/SFX/sfx15_*.wav
  → Assets/_Project/Data/sound_cues.json (v_ 로 시작하는 대사 사건은 그대로 둠)
표: Docs/SOUND_PASS_1215.md. 초는 컷 시작 기준 (컷 길이가 바뀌면 여기 at만 고친다).
"""
import json, os, re, subprocess
import numpy as np, soundfile as sf

R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
P = lambda *a: os.path.join(R, *a)
SR = 48000
C = "Art/Audio/candidates/freesound/"
M = "Art/Audio/freesound/mart/"
AMB_DIR, SFX_DIR = "Assets/_Project/Audio/Ambience/", "Assets/_Project/Audio/SFX/"


def load(rel, ch=2):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", P(rel), "-ac", str(ch), "-ar", str(SR), "-f", "f32le", "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, ch).copy()


def lufs(x):
    tmp = P("Temp", "_lufs.wav"); os.makedirs(os.path.dirname(tmp), exist_ok=True)
    sf.write(tmp, x, SR)
    err = subprocess.run(["ffmpeg", "-hide_banner", "-i", tmp, "-af", "loudnorm=print_format=json", "-f", "null", "-"],
                         capture_output=True, text=True).stderr
    j = json.loads(err[err.rfind("{"):err.rfind("}") + 1])
    return float(j["input_i"]), float(j["input_tp"])


def calm_start(x, L):
    """L초 창 중 가장 고른(최대 1초 RMS가 낮은) 곳"""
    hop = SR; n = len(x) // hop
    r = np.sqrt((x[:n * hop].reshape(n, hop, -1) ** 2).mean((1, 2)) + 1e-12)
    w = int(L)
    best = min(range(0, max(1, n - w)), key=lambda i: r[i:i + w].max() / r[i:i + w].mean())
    return best


def tame(x):
    """튀는 소리(장작 탁)가 큰 소재: 압축 + 리미터로 평균을 올릴 자리를 만듦"""
    tmp = P("Temp", "_tame.wav"); sf.write(tmp, x, SR)
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", tmp, "-af",
                          "acompressor=threshold=0.05:ratio=6:attack=2:release=80,alimiter=limit=0.3:attack=1:release=50",
                          "-ac", str(x.shape[1]), "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, x.shape[1]).copy()


def bed(name, rel, L, target=-28.0, start=None, xf=3.0, ch=2, limit=False):
    x = load(rel, ch)
    if limit: x = tame(x)
    L = min(L, len(x) / SR - xf - 0.1)
    s = calm_start(x, L + xf) if start is None else start
    seg = x[int(s * SR):int((s + L + xf) * SR)]
    n, k = int(L * SR), int(xf * SR)
    out = seg[:n].copy()
    t = np.linspace(0, 1, k)[:, None]
    out[:k] = seg[:k] * np.sqrt(t) + seg[n:n + k] * np.sqrt(1 - t)   # 끝 → 처음이 이어짐
    i, _ = lufs(out)
    out *= 10 ** ((target - i) / 20)
    if limit: out = 0.6 * np.tanh(out / 0.6)   # 튀는 소리는 부드럽게 눌러 평균 음량을 맞춤
    pk = np.abs(out).max()
    if pk > 0.7: out *= 0.7 / pk
    path = AMB_DIR + name + ".wav"; sf.write(P(path), out, SR, subtype="PCM_16")
    i2, tp = lufs(out)
    print(f"bed {name}: {rel} from {s:.1f}s len {L:.1f}s -> {i2:.1f} LUFS tp {tp:.1f}")
    return path


def shot(name, rel, a, b, peak_db=-3.0, fin=0.005, fout=0.05, gain_db=None):
    x = load(rel, 1)[int(a * SR):int(b * SR)].copy()
    fi, fo = int(fin * SR), int(fout * SR)
    x[:fi] *= np.linspace(0, 1, fi)[:, None]; x[-fo:] *= np.linspace(1, 0, fo)[:, None]
    x *= 10 ** (peak_db / 20) / max(1e-6, np.abs(x).max())
    path = SFX_DIR + name + ".wav"; sf.write(P(path), x, SR, subtype="PCM_16")
    print(f"sfx {name}: {rel} {a}-{b}s")
    return path


def cut_ids():
    ids = {n[:-4] for n in os.listdir(P("Art", "Video", "play")) if n.endswith(".mp4")}
    flow = json.load(open(P("Assets", "_Project", "Data", "flow.json"), encoding="utf-8"))
    ids |= set(flow.get("hub_start", []))
    return sorted(ids)


def main():
    os.makedirs(P(AMB_DIR), exist_ok=True); os.makedirs(P(SFX_DIR), exist_ok=True)
    ids = cut_ids()
    pick = lambda rx: [c for c in ids if re.match(rx, c)]
    mart = pick(r"^(S\d|M\d|MA-|K0|K1|K2)")
    camp = pick(r"^(K3-3|K4|C\d|CA-|T-|E\d)")
    fire = pick(r"^(K4-2|C\d|CA-|T-|E\d)")
    grill = pick(r"^(C0-|T-|E5-)")
    walk_cart = pick(r"^(S1-1|MA-1|MA-3|MA-8|M5-1|M6-1w|K0a|K0b|K0k|K0l|K0m|K1-1$|K1-1f|K1-1k|K2-1)")

    amb = [
        ("amb_room",    bed("amb15_room_night", C + "451181_room-tone-small-trailer-bedroom-night-qu_preview-hq.mp3", 30, -34), ["D-0", "D-0r"], 0.8, 1.0),
        ("amb_car",     bed("amb15_car_idle", C + "522223_vehicle-car-peugeot-308-idle-interior-lo_preview-hq.mp3", 11, -30, start=0.5, xf=2.0), ["O-2", "O-3"], 1.0, 1.0),
        ("amb_parking", bed("amb15_parking", C + "689715_city-parking-lot-ambience-with-exterior-_preview-hq.mp3", 40, -30), ["O-4", "K3-1b", "K3-1c"], 1.0, 2.0),
        ("amb_mart",    bed("amb15_mart", "Assets/_Project/Audio/Ambience/amb_mart_room_loop.wav", 57, -28, start=0.0), mart, 1.0, 1.5),
        ("amb_cart",    bed("amb15_cart_roll", M + "B-03/B-03_c3_764617_trolley_wheels.mp3", 10, -30, xf=2.0), walk_cart, 0.45, 0.6),
        ("amb_drive",   bed("amb15_car_drive", C + "521767_over-the-bridge-highway-drive-interior_preview-hq.mp3", 50, -27), ["K3-2", "K3-2s"], 1.0, 1.5),
        ("amb_night",   bed("amb15_camp_night", C + "750874_crickets-at-night-in-a-forest_preview-hq.mp3", 50, -29), camp, 1.0, 2.0),
        ("amb_fire",    bed("amb15_fire", C + "729395_campfire-01_preview-hq.mp3", 45, -30, limit=True), fire, 0.7, 1.5),
        ("amb_grill",   bed("amb15_grill", C + "783813_meat-sizzling_preview-hq.mp3", 9, -31, xf=2.0), grill, 0.6, 1.0),
    ]

    G = "Art/Audio/freesound/camp_1215/98491_walking1-gravel-wav_preview-hq.mp3"
    s_door_o = shot("sfx15_car_door_open", C + "556689_car-door-open-and-close-wav_preview-hq.mp3", 0.1, 1.5)
    s_door_c = shot("sfx15_car_door_close", C + "556689_car-door-open-and-close-wav_preview-hq.mp3", 3.2, 4.0)
    s_trunk = shot("sfx15_trunk_close", C + "433591_car-trunk_preview-hq.mp3", 4.45, 5.6)
    s_engine = shot("sfx15_engine_start", C + "333320_auto-interior-start-shift-accelerate_preview-hq.mp3", 0.1, 6.0, fout=1.5)
    s_vib = shot("sfx15_phone_vibrate", C + "708216_smart-phone-vibration-short-wood-surface_preview-hq.mp3", 0.0, 2.3, fout=0.2)
    s_beep = shot("sfx15_scan_beep", M + "C-17/C-17_c2_144418_store_scanner_beep.mp3", 0.0, 0.5, fout=0.1)
    s_grav10 = shot("sfx15_gravel_steps_7s", G, 2.0, 9.0, fin=0.3, fout=1.0)
    s_grav5 = shot("sfx15_gravel_steps_5s", G, 20.0, 25.0, fin=0.3, fout=0.8)
    s_sizzle = shot("sfx15_meat_on_grill", C + "642773_sausages-on-brasero-wav_preview-hq.mp3", 0.0, 3.0, fin=0.05, fout=1.0)

    s_clatter = shot("sfx15_offscreen_clatter", C + "316643_dishes-clearing-aiff_preview-hq.mp3", 5.1, 6.0, fout=0.2)
    s_rustle = shot("sfx15_leg_jiggle_rustle", M + "B-05/B-05_c3_334218_clothes_rustling_2.mp3", 0.0, 2.4, fin=0.1, fout=0.3)
    s_can = shot("sfx15_can_open", C + "523322_opening-beer-can-flac_preview-hq.mp3", 0.95, 1.9, fout=0.15)

    sfx = [  # (id, file, cut, at, vol)
        ("s_clatter_E21", s_clatter, "E2-1", 0.05, 0.5),      # 두리번의 이유 (화면 밖 소리, 엔딩 검토 E2)
        ("s_clatter_E21b", s_clatter, "E2-1b", 0.05, 0.5),
        ("s_clatter_E22", s_clatter, "E2-2", 0.1, 0.4),       # 12/16 저녁 새 두리번 영상: 0.15초에 오른쪽으로 돌기 시작 → 그 앞 (예전 0.8)       # 12/15 두리번 편집: 0.96초부터 그릴 쪽으로 다시 돌아봄 → 바로 앞에 두 번째 소리
        ("s_clatter_E22b", s_clatter, "E2-2b", 0.1, 0.4),
        ("s_rustle_E40", s_rustle, "E4-0", 0.2, 0.5),         # 다리 떨기 옷 스침 (E4-0 흔들림과 같이)
        ("s_can_open_E52b", s_can, "E5-2b", 2.1, 0.6),        # 캔을 내밀 때 칙 (엔딩 검토 E5 맥주)
        ("s_door_open_O4", s_door_o, "O-4", 1.3, 0.7),
        # 12/15: MA-5 진동은 LowerScreenPhone(lock_buzz, PhoneSounds/buzz)이 이미 냄 → 겹쳐서 뺌
        ("s_beep_K21_a", s_beep, "K2-1", 0.8, 0.25),
        ("s_beep_K21_b", s_beep, "K2-1", 2.2, 0.25),
        ("s_trunk_K31b", s_trunk, "K3-1b", 2.3, 0.7),
        ("s_door_close_K31c", s_door_c, "K3-1c", 4.6, 0.7),
        ("s_engine_K31c", s_engine, "K3-1c", 6.2, 0.5),
        ("s_door_open_K33", s_door_o, "K3-3", 3.5, 0.6),   # 12/16 속도 손질: K3-3 앞 1.5초 버림 (5.0 → 3.5)
        ("s_door_close_K33", s_door_c, "K3-3", 4.65, 0.45),
        ("s_gravel_K33", s_grav10, "K3-3", 4.5, 0.7),
        ("s_gravel_K41", s_grav5, "K4-1", 0.0, 0.6),
        ("s_meat_on_C01", s_sizzle, "C0-1", 4.6, 0.6),
    ]

    cp = P("Assets", "_Project", "Data", "sound_cues.json")
    old = json.load(open(cp, encoding="utf-8")) if os.path.exists(cp) else {}
    keep_sfx = [e for e in old.get("sfx", []) if str(e.get("id", "")).startswith("v_")]
    out = {"version": 1,
           "amb": [{"id": i, "file": f, "cuts": c, "vol": v, "fade": fd} for i, f, c, v, fd in amb],
           "sfx": keep_sfx + [{"id": i, "file": f, "cut": c, "at": a, "vol": v, "fin": 0.0, "fout": 0.0, "prev": None}
                              for i, f, c, a, v in sfx]}
    json.dump(out, open(cp, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(f"sound_cues.json: amb {len(out['amb'])}, sfx {len(out['sfx'])} (voice kept {len(keep_sfx)})")


if __name__ == "__main__":
    main()
