"""팀원 소리(12/16 아카이브.zip) 다듬기 + 전체 영상에 넣기.

1) 소리 다듬기: Art/Audio/work/team_1216/raw/ 의 원본에서 쓸 구간만 잘라(앞뒤 · 페이드 · 음량)
   Assets/_Project/Audio/SFX/sfx16_*.wav, Ambience/amb16_*.wav (48kHz 16bit)로 만든다.
2) 큐 넣기: 지금 sound_cues.json에 팀원 바탕 변경 · 팀원 사건(다듬은 파일로)을 넣고,
   같은 장면의 다른 분기 컷에도 같은 소리를 넣는다. 대사(v_)는 그대로.
   이전 json은 Art/Audio/work/team_1216/sound_cues_before.json 에 백업.

쓰는 법: python Tools/team_sound_1216.py            (파일 만들기 + json 쓰기)
          python Tools/team_sound_1216.py --dry      (무엇이 바뀌는지만)
컷별 화면 사건은 Art/Audio/work/team_1216/catalog_g*.jsonl (0.5초 간격 프레임 그림에서 읽은 것).
"""
import json, os, shutil, subprocess, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
P = lambda *a: os.path.join(ROOT, *a)
RAW = "Art/Audio/work/team_1216/raw"
SFX = "Assets/_Project/Audio/SFX"
AMB = "Assets/_Project/Audio/Ambience"
CUES = P("Assets", "_Project", "Data", "sound_cues.json")
TEAM = P(*RAW.split("/"), "sound_cues.json")

# 이름: (원본, 시작초, 길이초, 페이드인, 페이드아웃, 처리)  처리: ("gain", dB) 원래 음량 기준 / ("peak", dBFS) 최대값 맞춤
SEG = {
    f"{SFX}/sfx16_trunk_slam.wav":       (f"{RAW}/sfx_trunk_close_B-10.mp3", 3.90, 1.70, 0.0, 0.4, ("gain", 0)),
    f"{SFX}/sfx16_steps_out.wav":        (f"{RAW}/sfx_mart_footsteps_normal_B-01.mp3", 0.95, 2.60, 0.05, 1.0, ("peak", -2), "acompressor=threshold=0.03:ratio=4:attack=5:release=120:makeup=1"),   # 12/16 발소리가 대사보다 20dB 작아 압축 후 키움
    f"{SFX}/sfx16_steps_s02.wav":        (f"{RAW}/sfx_mart_footsteps_normal_B-01.mp3", 0.95, 2.30, 0.30, 0.6, ("peak", -2), "acompressor=threshold=0.03:ratio=4:attack=5:release=120:makeup=1"),
    f"{AMB}/amb16_steps_mart.wav":       (f"{RAW}/sfx_mart_footsteps_normal_B-01.mp3", 0.95, 21.0, 0.0, 0.0, ("gain", 24), "acompressor=threshold=0.03:ratio=4:attack=5:release=120:makeup=1"),
    f"{SFX}/sfx16_steps_fast_m51.wav":   ("Art/Audio/freesound/mart/B-02/B-02_c2_804980_footsteps_tile_fast_walk.mp3", 0.0, 6.6, 0.0, 1.3, ("peak", -2), "acompressor=threshold=0.03:ratio=4:attack=5:release=120:makeup=1"),
    f"{SFX}/sfx16_grill_sizzle_strong.wav": (f"{RAW}/amb_grill_sizzle_strong_A-10.mp3", 0.0, 9.4, 1.0, 2.3, ("gain", 0)),
    f"{SFX}/sfx16_chair_sit.wav":        (f"{RAW}/sfx_camp_chair_sit_B-08.mp3", 0.0, 2.2, 0.0, 0.6, ("gain", 0)),
    f"{SFX}/sfx16_toy_rattle.wav":       (f"{RAW}/sfx_toy_block_box_rattle_C-09.mp3", 3.30, 1.30, 0.02, 0.3, ("gain", 0)),
    f"{SFX}/sfx16_cat_meow.wav":         (f"{RAW}/sfx_cat_meow_C-02.mp3", 0.0, 1.54, 0.0, 0.0, ("gain", 0)),
    f"{SFX}/sfx16_car_click.wav":        (f"{RAW}/sfx_car_door_open_close_alt_B-09.mp3", 0.0, 0.37, 0.0, 0.05, ("gain", 0)),
    f"{SFX}/sfx16_sip.wav":              (f"{RAW}/sfx_sample_cup_slurp_C-07.mp3", 14.80, 1.50, 0.05, 0.4, ("peak", -9), "highpass=f=180"),   # 낮은 웅웅 빼기
    f"{SFX}/sfx16_pack_rustle.wav":      (f"{RAW}/sfx_chip_bag_rustled.wav", 0.10, 1.40, 0.02, 0.4, ("peak", -6)),
    f"{SFX}/sfx16_meat_crinkle.wav":     (f"{RAW}/sfx_meat_wrap.wav", 4.25, 0.80, 0.02, 0.15, ("peak", -6)),
    f"{SFX}/sfx16_can_set.wav":        (f"{RAW}/sfx_cans_clink_C-12.mp3", 8.10, 0.75, 0.0, 0.2, ("peak", -6)),
    f"{SFX}/sfx16_cloth_rustle.wav":     (f"{RAW}/sfx_cloth_rustle_pick1_B-05.mp3", 0.0, 1.70, 0.0, 0.4, ("peak", -8)),
    f"{SFX}/sfx16_child_run.wav":        (f"{RAW}/sfx_child_running_by_C-16.mp3", 10.25, 2.0, 0.1, 0.5, ("gain", 0)),
    f"{AMB}/amb16_checkout.wav":         (f"{RAW}/sfx_checkout_conveyor_C-18.mp3", 0.0, 20.0, 0.0, 0.0, ("peak", -14)),
    f"{AMB}/amb16_family.wav":           (f"{RAW}/amb_neighbor_family_distant_A-12.mp3", 1.0, 60.0, 0.0, 0.0, ("gain", 0)),
    f"{AMB}/amb16_car_idle.wav":         (f"{AMB}/amb15_car_idle.wav", 0.0, 999, 0.0, 0.0, ("gain", 6)),
}


def ff():
    return "ffmpeg"


def peak_db(path, ss, t, pre=None):
    r = subprocess.run([ff(), "-hide_banner", "-nostats", "-ss", str(ss), "-t", str(t), "-i", P(*path.split("/")), "-af", (pre + "," if pre else "") + "volumedetect", "-f", "null", "-"],
                       capture_output=True, text=True, encoding="utf-8", errors="replace")
    for l in r.stderr.splitlines():
        if "max_volume" in l: return float(l.split(":")[1].split()[0])
    return 0.0


def make(dst, spec):
    src, ss, t, fin, fout, (kind, val) = spec[:6]
    pre = spec[6] if len(spec) > 6 else None
    g = val if kind == "gain" else val - peak_db(src, ss, t, pre)
    dur = min(t, float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", P(*src.split("/"))],
                                      capture_output=True, text=True).stdout.strip()) - ss)
    af = ([pre] if pre else []) + [f"volume={g:.2f}dB"]
    if fin > 0: af.append(f"afade=t=in:st=0:d={fin}")
    if fout > 0: af.append(f"afade=t=out:st={max(0, dur - fout):.3f}:d={fout}")
    af.append("alimiter=limit=0.89:level=false")   # -1 dBFS 넘지 않게
    subprocess.run([ff(), "-v", "error", "-y", "-ss", str(ss), "-t", f"{dur:.3f}", "-i", P(*src.split("/")), "-af", ",".join(af),
                    "-ar", "48000", "-c:a", "pcm_s16le", P(*dst.split("/"))], check=True)
    return g, dur


# ---------- 큐 ----------
def S(id, cut, at, file, vol, fin=0, fout=0, note=None):
    d = {"id": id, "file": file, "cut": cut, "at": round(at, 2), "vol": vol, "fin": fin, "fout": fout, "prev": None}
    if note: d["note"] = note
    return d


def plan(team):
    F = lambda n: f"{SFX}/{n}.wav"
    out = []
    # 팀원이 넣은 것 (시작 초 · 음량은 팀원 것, 파일만 다듬은 것으로). 메모가 있던 것은 메모대로 길이를 맞춤
    out += [
        S("t16_grill_C01", "C0-1", 1.62, F("sfx16_grill_sizzle_strong"), 0.34),
        S("t16_cart_K0a1_a", "K0a-1", 7.24, f"{AMB}/amb15_cart_roll.wav", 0.45, 0.05, 0.15),
        # t16_cart_K0a1_b: 12/16 오후 뺌 (카트 파일 10초라 첫 카트 소리와 8초 두 겹, Art/Review/sound_audit_1216)
        S("t16_steps_K2a1", "K2a-1", 2.11, F("sfx16_steps_out"), 0.8, note="팀원: 발소리 길이 맞게 자르기 → 2.6초(1초 페이드)"),
        S("t16_steps_K2b1", "K2b-1", 0.31, F("sfx16_steps_out"), 0.8),
        S("t16_click_K32s", "K3-2s", 9.85, F("sfx16_car_click"), 0.8, 0.2, 0, note="팀원 10.09초는 컷(10초)이 끝난 뒤라 안 울려서 9.85초로"),
        S("t16_chair_C01", "C0-1", 0.6, F("sfx16_chair_sit"), 0.27),   # 12/16 오후: K4-2 꼬리를 잘라 앉는 그림은 C0-1 0.6초 (카메라가 내려감)
        S("t16_steps_M51", "M5-1", 2.21, F("sfx16_steps_fast_m51"), 0.89),
        S("t16_toy_M52", "M5-2", 4.9, F("sfx16_toy_rattle"), 0.46, note="팀원: 괜찮은 소리 하나만 → 1.3초 한 번"),
        S("t16_meow_O4", "O-4", 1.23, F("sfx16_cat_meow"), 0.1, 0.5, 0.3),
        S("t16_steps_S02", "S0-2", 1.47, F("sfx16_steps_s02"), 0.9, note="팀원: 걷는 소리 앞뒤 자르고 길이 맞추기 → 2.3초"),
        S("t16_gravel_T3", "T-3", 0.57, f"{SFX}/sfx15_gravel_steps_5s.wav", 0.68, 0.9, 0),
    ]
    # 화면에 보이는 순간에 맞춰 옮긴 것
    out += [
        S("t16_trunk_K31b", "K3-1b", 1.85, F("sfx16_trunk_slam"), 0.65, note="팀원 트렁크 소리(계산대 K2-1a · K2b-1)를 트렁크가 닫히는 K3-1b 2.25초에 맞춤 — 모든 분기가 지나는 컷"),
    ]
    for c in ["M2-2", "M2-2m", "M2-2s"]:   # 시식 한 입 0.5초 · 라면 봉지 집기 6.0초 (팀원 M2-1b 후루룩 · M2-1c 봉지 소리를 보이는 순간으로)
        out += [S(f"t16_sip_{c}", c, 0.15, F("sfx16_sip"), 0.6), S(f"t16_pack_{c}", c, 5.75, F("sfx16_pack_rustle"), 0.5)]
    # 같은 장면의 다른 분기
    for c, at in [("K2f-1", 4.6), ("K2d-1", 2.1), ("K2k-1", 2.1)]:   # 계산 끝 → 나가는 발소리 (K2a-1 · K2b-1처럼)
        out.append(S(f"t16_steps_{c}", c, at, F("sfx16_steps_out"), 0.8))
    for c in ["K2-1a", "K2-1k", "K2-1m", "K2-1n"]:   # 계산대 바코드 (K2-1에만 있던 것)
        out += [S(f"t16_beep_{c}_a", c, 0.8, f"{SFX}/sfx15_scan_beep.wav", 0.25), S(f"t16_beep_{c}_b", c, 2.2, f"{SFX}/sfx15_scan_beep.wav", 0.25)]
    for c, ats in [("K0a-1", [3.6]), ("M1-1", [4.6, 6.4]), ("M1-2", [0.1, 2.4]), ("M1-3", [2.4]), ("M1-3b", [6.9, 8.1]),
                   ("M1-3c", [1.9, 2.4]), ("K2f-1", [2.15]), ("K2f-1m", [2.15]), ("K2f-1n", [2.15])]:   # 고기 팩 비닐
        for i, at in enumerate(ats): out.append(S(f"t16_meat_{c}_{i}", c, at, F("sfx16_meat_crinkle"), 0.4))
    out += [S("t16_pack_M23s", "M2-3s", 8.3, F("sfx16_pack_rustle"), 0.45), S("t16_pack_E52", "E5-2", 2.3, F("sfx16_pack_rustle"), 0.4)]
    out += [S(f"t16_pack_{c}", c, 0.0, F("sfx16_pack_rustle"), 0.45) for c in ("E6-2", "E6-2d")]   # 12/16 저녁 마시멜로 판: 봉지를 집어 드는 순간
    out += [S("t16_toy_K0k1", "K0k-1", 0.8, F("sfx16_toy_rattle"), 0.4), S("t16_toy_M52k", "M5-2k", 7.4, F("sfx16_toy_rattle"), 0.25),
            S("t16_toy_K0k2", "K0k-2", 4.4, F("sfx16_toy_rattle"), 0.22)]
    out += [S("t16_can_M62_b", "M6-2", 10.9, F("sfx16_can_set"), 0.3),   # 두 번째 캔이 첫 캔에 닿음 (파일은 캔 내려놓는 툭)
            S("t16_can_K0m1", "K0m-1", 4.15, F("sfx16_can_set"), 0.45)]
    out += [S("t16_cloth_M53", "M5-3", 7.9, F("sfx16_cloth_rustle"), 0.5), S("t16_cloth_K0l1", "K0l-1", 1.4, F("sfx16_cloth_rustle"), 0.5),
            S("t16_cloth_E43", "E4-3", 1.4, F("sfx16_cloth_rustle"), 0.5)]
    out += [S("t16_gravel_C6b1", "C6b-1", 0.5, f"{SFX}/sfx15_gravel_steps_5s.wav", 0.6, 0, 0.5),
            S("t16_gravel_C6c1", "C6c-1", 0.5, f"{SFX}/sfx15_gravel_steps_5s.wav", 0.6, 0, 0.5)]
    out.append(S("t16_child_C1c2", "C1c-2", 1.7, F("sfx16_child_run"), 0.15))
    # 12/16 속도 손질 2차(Tools/pace_1216.py): 위 시각은 손질 전 영상 기준 → 새 영상 시각으로
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    from pace_1216 import shift_sec
    for x in out: x["at"] = shift_sec(x["cut"], x["at"])
    return out


# 팀원 바탕 변경 중 받는 것 (나머지는 지금 것 그대로 — 보고에 적음)
STANDING = {"K0k-1", "K0k-1k", "K0l-1", "K0m-1"}   # 12/16 오후 소리 점검: 서서 보다 폰을 드는 컷 → 걷는 발소리 · 카트 바퀴 없음
def amb_update(cur, team):
    ta = {a["id"]: a for a in team["amb"]}
    A = {a["id"]: a for a in cur["amb"]}
    A["amb_mart"]["vol"] = ta["amb_mart"]["vol"]                                  # 마트 바탕 줄임 0.4
    A["amb_night"]["vol"], A["amb_night"]["fade"] = ta["amb_night"]["vol"], ta["amb_night"]["fade"]
    A["amb_grill"]["cuts"] = sorted(set(A["amb_grill"]["cuts"]) | {"C3-1", "E1-1", "E1-1d"})   # 그릴 보이는 컷
    A["amb_cart"]["cuts"] = sorted(set(A["amb_cart"]["cuts"]) - {"K0a-1", "K2-1a"} - STANDING)   # K0a-1은 사건으로. 12/16 오후: 서 있는 컷 뺌
    A["amb_car"]["cuts"] = sorted(set(A["amb_car"]["cuts"]) | {"O-4"})
    A["amb_car"]["file"] = f"{AMB}/amb16_car_idle.wav"                                        # O-2 메모: 차 소리 더 크게 (+6dB)
    A["amb_parking"]["cuts"] = ["K3-1b", "K3-1c"]; A["amb_parking"]["vol"] = 0.6              # 팀원은 다 뺌 → 밖에서 트렁크 싣는 컷 · 차에 타는 컷(12/16 오후, 조용하던 2.6초)
    walk = sorted(set(A["amb_cart"]["cuts"]) - {"M5-1"})   # 12/16 오후: M5-1은 급한 발소리 사건과 두 겹
    A["amb_steps"] = {"id": "amb_steps", "file": f"{AMB}/amb16_steps_mart.wav", "cuts": walk, "vol": 0.5, "fade": 0.6}   # MA-1 메모: 카트 소리랑 걷는 소리
    k2 = [c for c in sorted(n[:-4] for n in os.listdir(P("Art", "Video", "play")) if n.endswith(".mp4")) if c.startswith("K2")]
    A["amb_checkout"] = {"id": "amb_checkout", "file": f"{AMB}/amb16_checkout.wav", "cuts": k2, "vol": 0.45, "fade": 1.0}
    A["amb_family"] = {"id": "amb_family", "file": f"{AMB}/amb16_family.wav",                  # 팀원 C0-2 옆 가족 소리: 가족이 보이는 동안만
                       "cuts": ["C0-2", "C1-1", "C1b-1", "C1c-1", "C1c-2", "C3-1", "E1-1", "E1-1d", "T-1"], "vol": 0.62, "fade": 2.0}
    order = ["amb_room", "amb_car", "amb_parking", "amb_mart", "amb_steps", "amb_cart", "amb_checkout", "amb_drive", "amb_night", "amb_family", "amb_fire", "amb_grill"]
    return [A[k] for k in order if k in A] + [a for k, a in A.items() if k not in order]


def main():
    dry = "--dry" in sys.argv
    team = json.load(open(TEAM, encoding="utf-8")); cur = json.load(open(CUES, encoding="utf-8"))
    if not dry:
        for dst, spec in SEG.items():
            g, d = make(dst, spec); print(f"  {os.path.basename(dst):32s} {d:5.2f}s  {g:+.1f}dB")
    new = plan(team)
    team_ids = {s["id"] for s in team["sfx"] if not s["id"].startswith("v_")}
    keep = [s for s in cur["sfx"] if not s["id"].startswith("t16_")]
    keep = [s for s in keep if s["id"] != "s_trunk_K31b"]   # 팀원이 지운 예전 트렁크 (새 트렁크로)
    for s in keep:   # 팀원이 옮긴 시동
        if s["id"] == "s_engine_K31c": s["at"], s["fout"] = 5.75, 2.25
    out = dict(cur); out["sfx"] = keep + new; out["amb"] = amb_update(cur, team)
    missing = sorted({x["file"] for x in out["sfx"] + out["amb"] if not os.path.exists(P(*x["file"].split("/")))})
    print(f"사건 {len(out['sfx'])} (새 t16 {len(new)}) · 바탕 {len(out['amb'])} · 없는 파일 {len(missing)}", missing[:5])
    if dry: return
    bak = P("Art", "Audio", "work", "team_1216", "sound_cues_before.json")
    if not os.path.exists(bak): shutil.copy(CUES, bak)
    json.dump(out, open(CUES, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("썼어요:", os.path.relpath(CUES, ROOT))


if __name__ == "__main__":
    main()
