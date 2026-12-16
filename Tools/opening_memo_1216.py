# -*- coding: utf-8 -*-
"""팀원 메모로 시작 부분 네 컷 손질 (12/16, sound_cues.json cut_notes)

  D-0  "빈 일기장 템포 올리기, 줌은 곡선으로 다가간 뒤 중간에 디졸브로 끊기, 4초로"
       → 일기장 2초(48) + 천천히 시작해 빨라지는 줌 2초(48), 마지막 1초는 차 안(O-3 첫 장면)으로 디졸브. 96프레임
  O-3  "5초로 자르기" → 정지 그림 + 손떨림 192 → 120프레임
  S0-1 "폰 보는 장면 앞 자르자 (빈 공간 보고 멍때리는 부분)" → 앞 36프레임 버림 (97 → 61)
  S0-2 "고개 드는 것도 빠르게" → 폰 내리고 고개 드는 30~53프레임을 2배속 (84 → 72)

하는 일: 새 영상 만들기 · Art/Video/play_sources.json cuts 고치기 · build_play 실행 ·
영상에서 잰 폰 자리 표(phone_track_video.json) 시각을 새 길이로 옮기고 meta 갱신 · D-0 줌 표를 Art/Video/A_1211/memo1216/D-0_zoom.json에.
flow.json 쪽(줌 표 · 생각 · 자막 · 깜빡임)은 Tools/build_flow.py가 이 결과를 읽어 반영.
  python Tools/opening_memo_1216.py
"""
import datetime, json, os, shutil, subprocess, sys
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
P = lambda *a: os.path.join(ROOT, *a)
OUT = P("Art", "Video", "A_1211", "memo1216")
PLAY = P("Art", "Video", "play")
MANI = P("Art", "Video", "play_sources.json")
PTV = P("Art", "Video", "A_1211", "check", "phone_track_video")
PY = sys.executable

HOLD, ZOOM, DIS = 48, 48, 24          # D-0: 일기장 · 줌 · (줌 끝부분) 디졸브 프레임
E_END = 0.78                          # 줌이 어디까지 다가간 뒤 끊기나 (0 = 일기장 전체, 1 = 사진 가득)

# 옛 프레임 → 새 프레임 (폰 자리 · 소리 시각 옮기기에 씀). None = 버려짐
def map_s01(f): return None if f < 36 else f - 36
def map_s02(f): return f if f < 30 else (30 + (f - 30) / 2 if f < 54 else f - 12)
def map_o3(f): return f if f < 120 else None
REMAP = {"S0-1": (97, 61, map_s01), "S0-2": (84, 72, map_s02), "O-3": (192, 120, map_o3)}


def frames(video, d):
    os.makedirs(d, exist_ok=True)
    for f in os.listdir(d): os.remove(os.path.join(d, f))
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", video, "-fps_mode", "passthrough", os.path.join(d, "%04d.png")], check=True)
    return [os.path.join(d, f) for f in sorted(os.listdir(d))]


def encode(d, out):
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-framerate", "24", "-i", os.path.join(d, "%04d.png"), "-c:v", "libx264", "-crf", "16",
                    "-preset", "slow", "-pix_fmt", "yuv420p", out], check=True)


def make_d0():
    zt = json.load(open(P("Art", "Video", "A_1211", "check", "D-0_1214", "zoom_track.json"), encoding="utf-8"))
    e_src = zt["e"]                                   # 원래 D-0 144프레임 뒤 줌 97프레임의 e
    src = frames(os.path.join(PLAY, "_prev", "D-0.mp4") if os.path.exists(os.path.join(PLAY, "_prev", "D-0.mp4")) else os.path.join(PLAY, "D-0.mp4"),
                 os.path.join(OUT, "_d0_src"))
    assert len(src) >= 144 + len(e_src), len(src)
    o3 = frames(os.path.join(PLAY, "_prev", "O-3.mp4") if os.path.exists(os.path.join(PLAY, "_prev", "O-3.mp4")) else os.path.join(PLAY, "O-3.mp4"),
                os.path.join(OUT, "_o3_src"))[0]
    dst = os.path.join(OUT, "_d0_new"); os.makedirs(dst, exist_ok=True)
    for f in os.listdir(dst): os.remove(os.path.join(dst, f))
    zoom_e, n = [], 0
    target = Image.open(o3).convert("RGB")
    for k in range(HOLD):
        n += 1; shutil.copy(src[k], os.path.join(dst, f"{n:04d}.png")); zoom_e.append(0.0)
    for k in range(ZOOM):
        u = (k + 1) / ZOOM
        e = E_END * u * u                              # 천천히 시작해 빨라짐 (곡선)
        j = min(range(len(e_src)), key=lambda i: abs(e_src[i] - e))
        im = Image.open(src[144 + j]).convert("RGB")
        if target.size != im.size: target = target.resize(im.size)
        if k >= ZOOM - DIS:
            a = (k - (ZOOM - DIS) + 1) / DIS; a = a * a * (3 - 2 * a)   # smoothstep
            im = Image.blend(im, target, a)
        n += 1; im.save(os.path.join(dst, f"{n:04d}.png")); zoom_e.append(round(e_src[j], 4))
    out = os.path.join(OUT, "D-0_fast4_24.mp4"); encode(dst, out)
    json.dump({"note": "12/16 D-0 4초판: 프레임마다 e (zoom_track.json과 같은 뜻). fade = 손글씨가 흐려지는 컷 비율 구간",
               "e": zoom_e, "fade": [round((HOLD + ZOOM - DIS) / (HOLD + ZOOM), 4), 1.0]},
              open(os.path.join(OUT, "D-0_zoom.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    return out


def make_s02():
    src = frames(os.path.join(PLAY, "_prev", "S0-2.mp4") if os.path.exists(os.path.join(PLAY, "_prev", "S0-2.mp4")) else os.path.join(PLAY, "S0-2.mp4"),
                 os.path.join(OUT, "_s02_src"))
    assert len(src) == 84, len(src)
    keep = list(range(30)) + list(range(30, 54, 2)) + list(range(54, 84))
    dst = os.path.join(OUT, "_s02_new"); os.makedirs(dst, exist_ok=True)
    for f in os.listdir(dst): os.remove(os.path.join(dst, f))
    for n, k in enumerate(keep, 1): shutil.copy(src[k], os.path.join(dst, f"{n:04d}.png"))
    out = os.path.join(OUT, "S0-2_fasthead_24.mp4"); encode(dst, out)
    return out


def main():
    os.makedirs(OUT, exist_ok=True)
    prev = os.path.join(PLAY, "_prev"); os.makedirs(prev, exist_ok=True)
    for c in ("D-0", "O-3", "S0-1", "S0-2"):          # 손질 전 재생 영상 보관 (처음 한 번만)
        if not os.path.exists(os.path.join(prev, c + ".mp4")): shutil.copy(os.path.join(PLAY, c + ".mp4"), os.path.join(prev, c + ".mp4"))
    d0, s02 = make_d0(), make_s02()
    rel = lambda p: os.path.relpath(p, ROOT).replace("\\", "/")
    m = json.load(open(MANI, encoding="utf-8"))
    cuts = m["cuts"]
    old = {c: dict(cuts.get(c, {})) for c in ("D-0", "O-3", "S0-1")}
    cuts["D-0"] = {"file": rel(d0), "from": 0, "frames": HOLD + ZOOM,
                   "note": f"12/16 팀원 메모: 일기장 2초 + 곡선 줌 2초, 끝 1초 O-3으로 디졸브 (Tools/opening_memo_1216.py). 예전: {old['D-0'].get('file')}"}
    cuts["O-3"] = dict(old["O-3"], frames=120, note="12/16 팀원 메모: 5초로 (192 → 120). " + old["O-3"].get("note", ""))
    cuts["S0-1"] = dict(old["S0-1"], **{"from": 36, "frames": 61}, note="12/16 팀원 메모: 앞 멍때리기 36프레임 버림. " + old["S0-1"].get("note", ""))
    cuts["S0-2"] = {"file": rel(s02), "from": 0, "frames": 72, "note": "12/16 팀원 메모: 폰 내리고 고개 드는 30~53프레임 2배속 (84 → 72). 예전: units S0-2"}
    json.dump(m, open(MANI, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    subprocess.run([PY, P("Tools", "build_play.py")], check=True)
    # 영상에서 잰 폰 자리: t(컷 비율) → 새 길이 비율, 버려진 구간 줄은 뺌. meta의 frames · mtime 갱신(build_flow가 mtime으로 확인)
    vv = json.load(open(os.path.join(PTV, "phone_track_video.json"), encoding="utf-8"))
    vm = json.load(open(os.path.join(PTV, "phone_track_video_meta.json"), encoding="utf-8"))
    bak = os.path.join(OUT, "phone_track_video_before.json")
    if not os.path.exists(bak): shutil.copy(os.path.join(PTV, "phone_track_video.json"), bak)
    for c, (n0, n1, fn) in REMAP.items():
        if vm[c].get("frames") == n1: continue          # 이미 옮김
        rows = []
        for r in vv.get(c, []):
            f = fn(r[0] * n0)
            if f is not None: rows.append([round(f / n1, 4)] + r[1:])
        vv[c] = rows
        mp4 = os.path.join(PLAY, c + ".mp4")
        vm[c].update(frames=n1, mtime=datetime.datetime.fromtimestamp(os.path.getmtime(mp4)).strftime("%Y-%m-%d %H:%M"),
                     note_1216=f"12/16 팀원 메모 손질: {n0} → {n1}프레임, t를 새 길이로 옮김 (Tools/opening_memo_1216.py)")
        print("폰 자리 옮김", c, len(rows), "줄")
    json.dump(vv, open(os.path.join(PTV, "phone_track_video.json"), "w", encoding="utf-8"), ensure_ascii=False)
    json.dump(vm, open(os.path.join(PTV, "phone_track_video_meta.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
