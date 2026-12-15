"""팀원이 옛 소리 타임라인(zip)에서 내보낸 sound_cues.json을 지금 저장소 것과 합친다 (12/15 밤).

팀원 zip은 대사(v_)를 넣기 전에 만들어서, 팀원 json을 그대로 덮으면 대사 70개가 사라진다. 그래서
  - 바탕(amb)과 효과음(v_가 아닌 사건)은 팀원 것을 그대로 쓰고
  - 대사(id가 v_로 시작)는 지금 저장소 것을 그대로 남긴다.
팀원이 자기 PC에서 끌어 온 소리(file이 Art/Audio/team/…)는 --files 폴더에서 같은 이름을 찾아 Art/Audio/team/에 복사한다.

쓰는 법:
  python Tools/merge_team_cues.py <팀원 sound_cues.json> [--files <팀원이 보낸 소리 폴더>]          # 미리 보기
  python Tools/merge_team_cues.py <팀원 sound_cues.json> [--files <폴더>] --write                  # 쓰기 (이전 것은 Art/Audio/work/team_merge/에 백업)
  그다음 python Tools/build_sound_timeline.py 로 타임라인 페이지를 다시 만든다.
"""
import json, os, shutil, sys, time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
P = lambda *a: os.path.join(ROOT, *a)
CUES = P("Assets", "_Project", "Data", "sound_cues.json")


def key(s):
    return (s.get("cut"), round(float(s.get("at", 0)), 2), s.get("file"))


def main():
    args = [a for a in sys.argv[1:]]
    if not args or args[0].startswith("--"):
        print(__doc__); sys.exit(1)
    team_path, write = args[0], "--write" in args
    files_dir = args[args.index("--files") + 1] if "--files" in args else None

    team = json.load(open(team_path, encoding="utf-8"))
    cur = json.load(open(CUES, encoding="utf-8"))
    voice = [s for s in cur.get("sfx", []) if str(s.get("id", "")).startswith("v_")]
    team_sfx = [s for s in team.get("sfx", []) if not str(s.get("id", "")).startswith("v_")]
    cur_sfx = [s for s in cur.get("sfx", []) if not str(s.get("id", "")).startswith("v_")]

    # 무엇이 바뀌는지
    cur_by_id = {s["id"]: s for s in cur_sfx}
    team_by_id = {s["id"]: s for s in team_sfx}
    added = [s for s in team_sfx if s["id"] not in cur_by_id]
    removed = [s for s in cur_sfx if s["id"] not in team_by_id]
    changed = [s for s in team_sfx if s["id"] in cur_by_id and key(s) != key(cur_by_id[s["id"]])]
    print(f"효과음: 팀원 {len(team_sfx)} (새로 {len(added)} · 빠짐 {len(removed)} · 옮김/바꿈 {len(changed)}) · 대사 {len(voice)}개는 지금 것 그대로")
    for s in added: print(f"  + {s['cut']} {s['at']:.2f}s {os.path.basename(s['file'])} vol {s.get('vol')}")
    for s in removed: print(f"  - {s['cut']} {s['at']:.2f}s {os.path.basename(s['file'])}")
    for s in changed:
        o = cur_by_id[s["id"]]
        print(f"  ~ {s['id']}: {o['cut']} {o['at']:.2f}s {os.path.basename(o['file'])} → {s['cut']} {s['at']:.2f}s {os.path.basename(s['file'])}")
    ca = {a["id"]: a for a in cur.get("amb", [])}; ta = {a["id"]: a for a in team.get("amb", [])}
    print(f"바탕: 팀원 {len(ta)} (지금 {len(ca)}) · 새로 {len(set(ta) - set(ca))} · 빠짐 {len(set(ca) - set(ta))} · 바꿈 {sum(1 for k in ta if k in ca and ta[k] != ca[k])}")

    # 컷 · 파일 점검
    play = P("Art", "Video", "play")
    cuts = {n[:-4] for n in os.listdir(play) if n.endswith(".mp4")}
    bad_cut = sorted({s["cut"] for s in team_sfx if s.get("cut") not in cuts} | {c for a in ta.values() for c in a.get("cuts", []) if c not in cuts})
    if bad_cut: print("  ! 지금 재생 폴더에 없는 컷:", ", ".join(bad_cut))
    copy, missing = [], []
    for f in sorted({s["file"] for s in team_sfx} | {a["file"] for a in ta.values()}):
        if os.path.exists(P(*f.split("/"))): continue
        src = os.path.join(files_dir, os.path.basename(f)) if files_dir else None
        (copy if src and os.path.exists(src) else missing).append((f, src))
    for f, _ in copy: print(f"  복사할 팀원 소리: {f}")
    for f, _ in missing: print(f"  ! 파일 없음 (팀원에게 '내 소리 파일 받기'로 받은 파일을 --files로): {f}")

    # 대사와 겹치는 효과음 (참고만)
    for s in added + changed:
        for v in voice:
            if v["cut"] == s["cut"] and abs(float(v["at"]) - float(s["at"])) < 0.5:
                print(f"  참고: {s['cut']} {s['at']:.2f}s 효과음이 대사 {v['id']}({v['at']:.2f}s)와 0.5초 안")

    if not write:
        print("미리 보기만 했어요. 쓰려면 --write"); return
    if missing:
        print("파일이 없는 소리가 있어 쓰지 않았어요."); sys.exit(2)
    for f, src in copy:
        dst = P(*f.split("/")); os.makedirs(os.path.dirname(dst), exist_ok=True); shutil.copy2(src, dst)
    bdir = P("Art", "Audio", "work", "team_merge"); os.makedirs(bdir, exist_ok=True)
    shutil.copy2(CUES, os.path.join(bdir, "sound_cues_before_" + time.strftime("%m%d_%H%M") + ".json"))
    out = {"version": cur.get("version", 1), "amb": team.get("amb", []),
           "sfx": sorted(team_sfx + voice, key=lambda s: (s["cut"], float(s["at"])))}
    open(CUES, "w", encoding="utf-8").write(json.dumps(out, ensure_ascii=False, indent=1))
    print(f"씀 → {os.path.relpath(CUES, ROOT)} (효과음 {len(team_sfx)} + 대사 {len(voice)}, 바탕 {len(out['amb'])}). 다음: python Tools/build_sound_timeline.py")


if __name__ == "__main__":
    main()
