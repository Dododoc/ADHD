"""폰 촬영 목록 만들기 (12/11). 흐름에서 쓰는 마트 영상 컷 전부를 타임라인 순서로 → Tools/phone_mocap/shots.json

  python Tools/phone_mocap/build_shots.py

컷마다 넣는 방식(mode)을 자동으로 고른다
  layer  카트를 밀며 걷는 컷: 길 · 카트는 프리비즈 그대로, 폰 녹화의 빠른 흔들림(걸음 · 두리번)만 얹음
  look   그 밖의 컷(서서 보기 · 둘러보기 · 집기 · 카트 없이 걷기): 위치는 프리비즈 길, 고개 방향은 폰 그대로
안 찍는 컷: 폰 그림(P등급), 흐름에서 안 쓰는 컷(-), 정지 그림 컷
"""
import json, os

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))


def load(p):
    return json.load(open(os.path.join(ROOT, p), encoding="utf-8"))


def main():
    cuts = {c["id"]: c for c in load("Art/Blender/layout/mart_cuts.json")["cuts"]}
    prev = {c["cut"]: c for c in load("Art/Blender/previz/mart_previz_cuts.json")}
    plan = load("Art/Blender/previz/mart_gen_plan.json")
    custom = {x["cut"]: x for x in json.load(open(os.path.join(HERE, "guides_custom.json"), encoding="utf-8"))}   # 손으로 쓴 안내 (있으면 우선)
    out = []
    for g in plan:
        cid = g["cut"]
        if g["grade"] in ("P", "-") or cid not in cuts or cid not in prev:
            continue
        c, pv = cuts[cid], prev[cid]
        if pv.get("frames", 0) <= 1:
            continue
        st, en = c.get("start", {}), c.get("end", {})
        moves = (st.get("pos") or [0, 0])[:2] != (en.get("pos") or [0, 0])[:2] or bool(c.get("path"))
        ec = en.get("cart", "front")   # 프레임에 cart가 없으면 몸 앞 카트 (blender_cut_frames 기본)
        cart_moves = (moves and ec is not None and (ec == "front" or st.get("cart") != ec)) or bool(c.get("cart_glue"))
        mode = custom[cid].get("mode", "look") if cid in custom else ("layer" if cart_moves else "look")
        if mode == "layer":   # 12/11: 걸으며 찍으면 너무 흔들림 → 카트 밀며 걷는 컷은 프리비즈 그대로 (안 찍음)
            continue
        sec = round(pv["frames"] / 24, 1)
        steps = []
        if mode == "layer":
            steps.append(f"폰을 눈높이에 세워 들고 실제로 천천히 {sec}초 걸어요. 카트를 미는 느낌으로 양손을 모아 들면 좋아요")
            steps.append("가이드 영상(또는 3D 화면)이 도는 쪽으로 몸과 고개를 같이 돌려요. 길 · 거리는 신경 안 써도 됨 (흔들림만 씀)")
        else:
            steps.append("폰을 세로로 눈앞에 세워 들고, 3D 화면(또는 가이드 영상)을 보며 그 쪽을 사람처럼 봐요")
            if moves:
                steps.append("걷는 구간은 제자리에서 걸음만 걸어도 돼요 (위치는 프리비즈 길을 씀)")
            if c.get("linger") or c.get("look_seq") or c.get("look_mid"):
                steps.append("둘러보는 구간은 한 곳에 멈추지 말고 흘러가듯 천천히")
            if any(fr.get("held") for fr in (st, en)) or c.get("carry"):
                steps.append("물건을 집거나 드는 구간은 시선이 손보다 먼저 물건으로 가요 (손은 안 찍혀도 됨)")
        steps.append(f"끝 · 저장은 영상이 끝난 뒤({sec}초)에 눌러요")
        how = custom[cid]["how"] if cid in custom else "\n".join(f"{i + 1}) {s}" for i, s in enumerate(steps))
        out.append({"cut": cid, "sec": sec, "mode": mode, "grade": g["grade"], "group": g.get("group"),
                    "what": (c.get("title") or g.get("note") or c.get("how") or "")[:60], "scene": (c.get("how") or "")[:120],
                    "how": how})
    json.dump(out, open(os.path.join(HERE, "shots.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    from collections import Counter
    print("SHOTS", len(out), dict(Counter(x["mode"] for x in out)), round(sum(x["sec"] for x in out)), "s")


if __name__ == "__main__":
    main()
