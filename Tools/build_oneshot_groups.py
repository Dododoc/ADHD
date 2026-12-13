"""한 번에 뽑을 컷 묶음 (12/11).

프리비즈 타임라인(<장면>_previz_cuts.json)에서 바로 이웃한 두 컷이 화면으로 이어지면(check_frame_chain.py의 '이어짐')
같은 묶음에 넣는다. 묶음을 한 영상으로 붙여 Higgsfield에 한 번에 넣으면 이음새에서 톤 · 사람 · 손이 바뀌지 않는다.
모델마다 받는 길이가 달라 묶음을 다시 나눈다: Kling 편집은 10초까지, Seedance 2.5 편집은 30초까지.

  python Tools/build_oneshot_groups.py mart
결과: Art/Blender/previz/<장면>_oneshot_groups.json
"""
import json, os, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
sys.path.insert(0, os.path.dirname(__file__))
import check_frame_chain as ch

LIMIT = {"kling": 10.0, "seedance": 30.0}


def split(group, limit):
    out, cur, t = [], [], 0.0
    for c in group:
        if cur and t + c["sec"] > limit:
            out.append(cur); cur, t = [], 0.0
        cur.append(c); t += c["sec"]
    if cur: out.append(cur)
    return out


def main(scene):
    tab = json.load(open(os.path.join(ROOT, "Art", "Blender", "previz", f"{scene}_previz_cuts.json"), encoding="utf-8"))
    cuts = ch.load()
    groups, cur = [], [tab[0]]
    for a, b in zip(tab, tab[1:]):
        ca, cb = cuts.get(a["cut"]), cuts.get(b["cut"])
        ok = False
        if ca and cb:
            kind, _ = ch.compare(ca["end"], ca["end"].get("lens", ca["lens"]), cb["start"], cb["start"].get("lens", cb["lens"]))
            ok = kind == "이어짐"
        if ok:
            cur.append(b)
        else:
            groups.append(cur); cur = [b]
    groups.append(cur)
    res = []
    for g in groups:
        sec = round(sum(c["sec"] for c in g), 2)
        res.append({"cuts": [c["cut"] for c in g], "sec": sec, "frame": g[0]["frame"], "frames": sum(c["frames"] for c in g),
                    "kling": [[c["cut"] for c in p] for p in split(g, LIMIT["kling"])],
                    "seedance": [[c["cut"] for c in p] for p in split(g, LIMIT["seedance"])]})
    path = os.path.join(ROOT, "Art", "Blender", "previz", f"{scene}_oneshot_groups.json")
    json.dump(res, open(path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    multi = [r for r in res if len(r["cuts"]) > 1]
    print(f"{scene}: 컷 {len(tab)}개 → 묶음 {len(res)}개 (2컷 이상 {len(multi)}개)")
    for r in multi:
        print(f"  {' + '.join(r['cuts'])}  {r['sec']}초  Kling {len(r['kling'])}번 · Seedance {len(r['seedance'])}번")
    print("→", path)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "mart")
