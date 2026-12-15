# -*- coding: utf-8 -*-
"""12/16 속도 손질 2차 (사용자: "영상이 아직도 긴 느낌, 고기 놓는 장면 같은 길게 한 행동은 깜빡임으로 넘기자")
근거: Art/Review/seam_audit_1216/report.md 2부 "추천" (공통 + 경로별). "선택" 칸은 하지 않음.

CUTS의 구간은 지금(12/16 아침) 재생 영상 Art/Video/play/<컷>.mp4의 24fps 프레임 번호, [시작, 끝)을 뺌.
  "blink" = 그냥 이어 붙이고 컷 안 깜빡임(MID_BLINK)이 덮음 / "xfade" = 이음 앞 3프레임을 뒤 그림과 섞음 / "head"·"tail" = 앞뒤 자르기(앞이나 뒤가 이미 깜빡임)
하는 일:
  1) 새 영상 Art/Video/A_1211/pace1216/<컷>_pace.mp4 (지금 재생 영상에서 프레임만 뺌) → play_sources.json cuts → build_play
  2) 소리 사건(sound_cues.json의 sfx, v_ 대사 포함) · voice_lines.json t · 영상에서 잰 폰 자리 표를 같은 만큼 당김
     (뺀 구간 안에 있던 소리는 이음 자리로. 꼬리를 자른 컷의 끝 소리는 새 끝 0.3초 앞으로)
  3) flow 쪽(PACE · MID_BLINK)은 Tools/build_flow.py에 적음 (이 파일의 CUTS와 같은 값, 원본 번호로)
Tools/team_sound_1216.py는 이 파일의 shift_sec로 t16_ 사건 시각을 옮김 (다시 돌려도 같은 결과).
  python Tools/pace_1216.py          # 한 번만 (Art/Video/A_1211/pace1216/_done.json이 있으면 멈춤)
"""
import datetime, json, os, shutil, subprocess, sys

import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
P = lambda *a: os.path.join(ROOT, *a)
OUT = P("Art", "Video", "A_1211", "pace1216")
PLAY = P("Art", "Video", "play")
MANI = P("Art", "Video", "play_sources.json")
PTV = P("Art", "Video", "A_1211", "check", "phone_track_video")
CUES = P("Assets", "_Project", "Data", "sound_cues.json")
VOICE = P("Art", "Audio", "voice", "voice_lines.json")
W, H, XF = 1280, 720, 3

# 컷: (지금 프레임 수, [(시작, 끝, 방법)])
CUTS = {
    "C0-1":  (266, [(142, 226, "blink")]),            # 그릴에 고기 놓기: 둘째 줄 놓기를 깜빡임으로 넘김 (사용자가 말한 장면)
    "K3-1c": (204, [(150, 204, "tail")]),             # 차에 탄 뒤 바구니 안고 있음
    "K3-2s": (240, [(156, 240, "tail")]),             # 잠들기 전 바구니 보기
    "K3-3":  (325, [(0, 36, "head"), (288, 325, "tail")]),   # 깨어난 뒤 멈춘 차 안 / 친구 뒷모습
    "K4-2":  (180, [(132, 180, "tail")]),             # 그릴 쪽으로 걷기 끝부분
    "K0a-1": (523, [(6, 60, "xfade"), (164, 360, "blink")]),  # 고기 들고 멈춤(거의 같은 그림) / 손잡이 잡기 · 통로 걷기 (164~193은 Tools/pace_1216b.py로 덧붙여 뺌, 193 = 12/15 카트 돌리기 이음)
    "M6-2":  (288, [(0, 120, "head")]),               # 냉장고 앞 멍하니
    "K0k-3": (228, [(0, 144, "head")]),               # 통화하며 걷기 앞부분
    "M2-2":  (336, [(24, 110, "blink")]),             # 시식 뒤 둘러봄
    "M2-2m": (336, [(24, 110, "blink")]),
    "M2-2s": (384, [(24, 110, "blink")]),
    "K0b-1": (348, [(84, 156, "blink")]),             # 빈 통로 걷기
    "M1-3b": (228, [(48, 144, "blink")]),             # 쇼케이스 다시 훑음
    "M1-3c": (96,  [(0, 36, "head")]),                # 두 팩 들고 멈춤
}


def shift_frame(c, f):
    """지금 영상 프레임 f → 새 영상 프레임. 뺀 구간 안이면 이음 자리(꼬리면 새 끝 7프레임 앞)."""
    if c not in CUTS: return f
    n, rm = CUTS[c]
    new_n = n - sum(b - a for a, b, _ in rm)
    out = f
    for a, b, how in rm:
        if a <= f < b:
            out = a - sum(bb - aa for aa, bb, _ in rm if bb <= a)
            return max(0, min(out, new_n - 7)) if how == "tail" else out
    return f - sum(b - a for a, b, _ in rm if b <= f)


def shift_sec(c, sec):
    return round(shift_frame(c, sec * 24) / 24, 2) if c in CUTS else sec


def new_frames(c):
    n, rm = CUTS[c]
    return n - sum(b - a for a, b, _ in rm)


def mid_blinks(c):
    """컷 안 깜빡임 초 (새 영상 기준, 다 감긴 순간 = 이음 뒤 첫 프레임)"""
    return [round(shift_frame(c, b) / 24, 3) for a, b, how in CUTS[c][1] if how == "blink"]


def remake(c):
    n, rm = CUTS[c]
    src = os.path.join(PLAY, c + ".mp4")
    dec = subprocess.Popen(["ffmpeg", "-v", "error", "-i", src, "-fps_mode", "passthrough", "-f", "rawvideo", "-pix_fmt", "rgb24", "-"],
                           stdout=subprocess.PIPE)
    frames = []
    fs = W * H * 3
    while True:
        b = dec.stdout.read(fs)
        if len(b) < fs: break
        frames.append(np.frombuffer(b, np.uint8).reshape(H, W, 3))
    dec.wait()
    assert len(frames) == n, (c, len(frames), n)
    keep = [i for i in range(n) if not any(a <= i < b for a, b, _ in rm)]
    out = [frames[i] for i in keep]
    for a, b, how in rm:                    # 섞기: 이음 앞 3프레임을 뒤 구간 바로 앞 3프레임과 섞음 (길이 · 시각 그대로)
        if how != "xfade": continue
        j = keep.index(a - 1) - XF + 1
        for k in range(XF):
            w = (k + 1) / (XF + 1)
            out[j + k] = (frames[a - XF + k] * (1 - w) + frames[b - XF + k] * w).astype(np.uint8)
    dst = os.path.join(OUT, c + "_pace.mp4")
    enc = subprocess.Popen(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", "24", "-i", "-",
                            "-c:v", "libx264", "-crf", "15", "-preset", "slow", "-pix_fmt", "yuv420p", dst], stdin=subprocess.PIPE)
    for fr in out: enc.stdin.write(fr.tobytes())
    enc.stdin.close(); enc.wait()
    assert len(out) == new_frames(c)
    return dst


def main():
    os.makedirs(OUT, exist_ok=True)
    done = os.path.join(OUT, "_done.json")
    if os.path.exists(done): sys.exit("이미 했음: " + done)
    rel = lambda p: os.path.relpath(p, ROOT).replace("\\", "/")
    m = json.load(open(MANI, encoding="utf-8")); cuts = m["cuts"]
    for c in CUTS:
        old = cuts.get(c)
        if c == "K0k-3":                    # 원본 파일 구간만 옮기면 됨
            cuts[c] = dict(old, **{"from": old["from"] + 144, "frames": old["frames"] - 144},
                           note="12/16 속도 손질: 앞 6초(통화하며 걷기) 버림 (Tools/pace_1216.py). " + old.get("note", ""))
        else:
            dst = remake(c)
            cuts[c] = {"file": rel(dst), "from": 0, "frames": new_frames(c),
                       "note": f"12/16 속도 손질 {CUTS[c][1]} (Tools/pace_1216.py). 예전: {old['file'] if old else 'units'}"}
        print("영상", c, CUTS[c][0], "→", new_frames(c))
    json.dump(m, open(MANI, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    subprocess.run([sys.executable, P("Tools", "build_play.py")], check=True)
    # 소리 사건 · 대사
    sc = json.load(open(CUES, encoding="utf-8"))
    shutil.copy(CUES, os.path.join(OUT, "sound_cues_before.json"))
    for s in sc["sfx"]:
        if s["cut"] in CUTS:
            a = shift_sec(s["cut"], s["at"])
            if a != s["at"]: print("소리", s["id"], s["at"], "→", a); s["at"] = a
    json.dump(sc, open(CUES, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    vl = json.load(open(VOICE, encoding="utf-8"))
    for l in (vl["lines"] if isinstance(vl, dict) else vl):
        for x in l.get("cuts", []):
            if x["cut"] in CUTS and "t" in x:
                t = shift_sec(x["cut"], x["t"])
                if t != x["t"]: x["note_1216"] = f"12/16 속도 손질 {x['t']} → {t}"; x["t"] = t
    json.dump(vl, open(VOICE, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    # 영상에서 잰 폰 자리 (t = 컷 비율). 뺀 구간 줄은 버림
    vv = json.load(open(os.path.join(PTV, "phone_track_video.json"), encoding="utf-8"))
    vm = json.load(open(os.path.join(PTV, "phone_track_video_meta.json"), encoding="utf-8"))
    shutil.copy(os.path.join(PTV, "phone_track_video.json"), os.path.join(OUT, "phone_track_video_before.json"))
    for c in CUTS:
        if c not in vv: continue
        n, rm = CUTS[c]; n1 = new_frames(c)
        rows = [[round(shift_frame(c, r[0] * n) / n1, 4)] + r[1:] for r in vv[c] if not any(a <= r[0] * n < b for a, b, _ in rm)]
        vv[c] = rows
        mp4 = os.path.join(PLAY, c + ".mp4")
        vm[c].update(frames=n1, mtime=datetime.datetime.fromtimestamp(os.path.getmtime(mp4)).strftime("%Y-%m-%d %H:%M"),
                     note_1216b=f"12/16 속도 손질: {n} → {n1}프레임, t를 새 길이로 (Tools/pace_1216.py)")
        print("폰 자리", c, len(rows), "줄")
    json.dump(vv, open(os.path.join(PTV, "phone_track_video.json"), "w", encoding="utf-8"), ensure_ascii=False)
    json.dump(vm, open(os.path.join(PTV, "phone_track_video_meta.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    json.dump({c: {"frames": [CUTS[c][0], new_frames(c)], "mid_blink": mid_blinks(c)} for c in CUTS},
              open(done, "w", encoding="utf-8"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
