# -*- coding: utf-8 -*-
"""12/16 속도 손질 2차 덧붙임 (Tools/pace_1216.py를 돌린 뒤 지금 재생 영상에서 한 번 더 뺌)
  K0a-1 110~139 (pace_1216 뒤 번호): 사용자 "카트 손잡이 바뀌는 장면 있는데, 잡기 전에 장면 전환 해 버리자 깜빡임 넣고"
     → 손잡이가 생기기(113~116) 전 110에서 이미 있던 컷 안 깜빡임 자리(139)로 바로. 깜빡임은 하나 (110 = 5.79 → 4.583초)
pace_1216.py의 CUTS는 두 번을 합친 값으로 고쳐 둠(원래 523프레임 기준 (164, 360)) → team_sound_1216의 shift_sec도 같은 결과.
하는 일: 재생 영상 → Art/Video/A_1211/pace1216/<컷>_pace.mp4 다시 · play_sources · build_play · 소리 · 대사 · 영상에서 잰 폰 자리 · _done.json
  python Tools/pace_1216b.py
"""
import datetime, json, os, shutil, subprocess, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import pace_1216 as p

STAGE = {"K0a-1": (302, 110, 139)}     # 컷: (지금 프레임 수, 시작, 끝)


def f2(c, f):
    n, a, b = STAGE[c]
    return a if a <= f < b else (f - (b - a) if f >= b else f)


def main():
    done = json.load(open(os.path.join(p.OUT, "_done.json"), encoding="utf-8"))
    m = json.load(open(p.MANI, encoding="utf-8"))
    for c, (n, a, b) in STAGE.items():
        if done[c]["frames"][1] != n: sys.exit(f"{c}: 이미 했거나 길이가 다름 {done[c]['frames']}")
        p.CUTS[c] = (n, [(a, b, "blink")])           # remake가 지금 재생 영상(n프레임)에서 뺌
        shutil.copy(os.path.join(p.PLAY, c + ".mp4"), os.path.join(p.OUT, c + "_before_b.mp4"))
        dst = p.remake(c)
        m["cuts"][c].update(frames=n - (b - a), note=m["cuts"][c]["note"] + f" + 12/16 손잡이 잡기 전 {a}~{b} 뺌 (Tools/pace_1216b.py)")
        print("영상", c, n, "→", n - (b - a), dst)
    json.dump(m, open(p.MANI, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    subprocess.run([sys.executable, p.P("Tools", "build_play.py")], check=True)
    sc = json.load(open(p.CUES, encoding="utf-8"))
    for s in sc["sfx"]:
        if s["cut"] in STAGE:
            t = round(f2(s["cut"], s["at"] * 24) / 24, 2)
            if t != s["at"]: print("소리", s["id"], s["at"], "→", t); s["at"] = t
    json.dump(sc, open(p.CUES, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    vl = json.load(open(p.VOICE, encoding="utf-8"))
    for l in vl["lines"]:
        for x in l.get("cuts", []):
            if x["cut"] in STAGE and "t" in x:
                t = round(f2(x["cut"], x["t"] * 24) / 24, 2)
                if t != x["t"]: x["note_1216b"] = f"12/16 손잡이 앞 자름 {x['t']} → {t}"; x["t"] = t
    json.dump(vl, open(p.VOICE, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    vv = json.load(open(os.path.join(p.PTV, "phone_track_video.json"), encoding="utf-8"))
    vm = json.load(open(os.path.join(p.PTV, "phone_track_video_meta.json"), encoding="utf-8"))
    for c, (n, a, b) in STAGE.items():
        n1 = n - (b - a)
        if c in vv:
            vv[c] = [[round(f2(c, r[0] * n) / n1, 4)] + r[1:] for r in vv[c] if not a <= r[0] * n < b]
            vm[c].update(frames=n1, mtime=datetime.datetime.fromtimestamp(os.path.getmtime(os.path.join(p.PLAY, c + ".mp4"))).strftime("%Y-%m-%d %H:%M"))
            print("폰 자리", c, len(vv[c]), "줄")
        done[c] = {"frames": [done[c]["frames"][0], n1], "mid_blink": [round(a / 24, 3)]}
    json.dump(vv, open(os.path.join(p.PTV, "phone_track_video.json"), "w", encoding="utf-8"), ensure_ascii=False)
    json.dump(vm, open(os.path.join(p.PTV, "phone_track_video_meta.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    json.dump(done, open(os.path.join(p.OUT, "_done.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
