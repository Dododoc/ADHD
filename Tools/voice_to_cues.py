# -*- coding: utf-8 -*-
"""대사 목록(voice_lines.json) → 소리 사건(sound_cues.json의 sfx)으로 옮김 (12/15 설계, Docs/VOICE_LINES.md 4장)

  python Tools/voice_to_cues.py               # 미리보기만 (무엇이 들어가고 바뀌는지)
  python Tools/voice_to_cues.py --write       # Assets/_Project/Data/sound_cues.json에 씀
  옵션: --include-missing (파일이 아직 없는 줄도 넣기) · --reset (팀원이 타임라인에서 옮긴 초 · 음량도 덮어씀)
        --status script,proposal (넣을 상태, 기본 script = 확정 문구만)

- 사건 id = "v_<줄id>_<컷>". 이 접두어가 붙은 것만 이 도구가 관리하고, 팀원의 다른 사건 · 바탕음은 그대로 둔다.
- 초: 줄에 flow가 있으면 flow.json의 at(컷 안 비율) × 재생 영상 길이 + offset으로 새로 계산 (영상이 바뀌어도 자막 시점과 같이 감).
- 같은 id가 이미 있고 초 · 음량이 다르면 팀원이 타임라인에서 고친 것으로 보고 그대로 둔다 (--reset이면 덮어씀).
- cut이 "cue>X"인 것 = X 앞 cue_before 멈춤 동안 나는 대사. Unity에 연결이 들어가기 전까지는 타임라인 · Unity 모두 무시함.
- 쓰고 나면 python Tools/build_sound_timeline.py 로 타임라인 페이지를 다시 만든다.
"""
import argparse, json, os, subprocess

R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
P = lambda *a: os.path.join(R, *a)
SPEC = P("Art", "Audio", "voice", "voice_lines.json")
CUES = P("Assets", "_Project", "Data", "sound_cues.json")
FLOW = P("Assets", "_Project", "Data", "flow.json")
FFPROBE = os.environ.get("FFPROBE") or "ffprobe"
_dur = {}


def dur(cut):
    if cut not in _dur:
        p = P("Art", "Video", "play", cut + ".mp4")
        try:
            o = subprocess.run([FFPROBE, "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", p], capture_output=True, text=True, timeout=30)
            _dur[cut] = float(o.stdout.strip())
        except Exception:
            _dur[cut] = None
    return _dur[cut]


def flow_at(flow, ref):
    sec, cut, i = ref
    v = flow.get(sec, {}).get(cut)
    if isinstance(v, list):
        v = v[i] if i < len(v) else None
    return None if v is None else float(v["at"])


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--write", action="store_true")
    ap.add_argument("--include-missing", action="store_true")
    ap.add_argument("--reset", action="store_true")
    ap.add_argument("--status", default="script")
    a = ap.parse_args()
    want = set(a.status.split(","))
    spec = json.load(open(SPEC, encoding="utf-8"))
    flow = json.load(open(FLOW, encoding="utf-8"))
    cues = json.load(open(CUES, encoding="utf-8")) if os.path.exists(CUES) else {"version": 1, "amb": [], "sfx": []}
    old = {s["id"]: s for s in cues.get("sfx", []) if str(s.get("id", "")).startswith("v_")}
    keep = [s for s in cues.get("sfx", []) if not str(s.get("id", "")).startswith("v_")]

    new, report = [], []
    for l in spec["lines"]:
        if l["status"] not in want:
            continue
        have = os.path.exists(P(*l["file"].split("/")))
        if not have and not a.include_missing:
            report.append(f"  건너뜀(파일 없음) {l['id']}")
            continue
        for c in l["cuts"]:
            t = c["t"]
            if c.get("flow"):
                at, d = flow_at(flow, c["flow"]), dur(c["cut"])
                if at is not None and d:
                    t = round(at * d + c.get("offset", 0.0), 2)
                    if abs(t - c["t"]) > 0.05:
                        report.append(f"  초 다시 계산 {l['id']} {c['cut']}: {c['t']} → {t} (flow.json · 영상 길이 바뀜)")
            sid = f"v_{l['id']}_{c['cut']}"
            e = {"id": sid, "file": l["file"], "cut": c["cut"], "at": t, "vol": l["gain"], "fin": 0.0, "fout": 0.0, "prev": c.get("prev")}
            o = old.get(sid)
            if o and not a.reset and (abs(float(o.get("at", 0)) - t) > 0.01 or abs(float(o.get("vol", 1)) - l["gain"]) > 0.01):
                report.append(f"  팀원 값 유지 {sid}: at {o.get('at')} vol {o.get('vol')} (목록 값 at {t} vol {l['gain']})")
                e.update({k: o[k] for k in ("at", "vol", "fin", "fout", "prev") if k in o})
            elif not o:
                report.append(f"  새로 {sid} {c['cut']} {t}초 vol {l['gain']}")
            new.append(e)
    gone = set(old) - {e["id"] for e in new}
    for g in sorted(gone):
        report.append(f"  뺌 {g} (목록에 없거나 상태 · 파일 조건 밖)")
    out = {"version": cues.get("version", 1), "amb": cues.get("amb", []), "sfx": keep + new}
    print("\n".join(report) or "  바뀐 것 없음")
    print(f"대사 사건 {len(new)} (그중 cue> {sum(1 for e in new if e['cut'].startswith('cue>'))}) · 팀원 사건 {len(keep)} · 바탕 {len(out['amb'])}")
    if a.write:
        json.dump(out, open(CUES, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        print("씀 →", os.path.relpath(CUES, R), " 다음: python Tools/build_sound_timeline.py")
    else:
        print("(미리보기. 쓰려면 --write)")


if __name__ == "__main__":
    main()
