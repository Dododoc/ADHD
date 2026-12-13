"""폰 녹화를 컷에 붙이기 (12/11). Art/Mocap/<컷>_*.json 중 컷마다 하나를 골라 mart_cuts.json의 컷 값 mocap으로 넣는다.

  python Tools/phone_mocap/apply_takes.py            (컷마다 가장 최근 녹화)
  python Tools/phone_mocap/apply_takes.py --list     (컷마다 녹화 목록만 보기)

고르는 순서: Art/Mocap/takes.json에 {"컷": "파일 이름"}으로 정해 둔 것 > 가장 최근 녹화.
같이 쓰기: shares 표(아래)의 컷은 녹화가 없으면 짝 컷의 녹화를 씀 (예: K2-1a는 K2-1 녹화).
"off"로 정하면 그 컷의 mocap을 뺌. 붙인 뒤에는 장면을 다시 굽는다 (blender_previz_scene.py).
"""
import glob, json, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
MOC = os.path.join(ROOT, "Art", "Mocap")
CUTS = os.path.join(ROOT, "Art", "Blender", "layout", "mart_cuts.json")
SHARES = {"K2-1a": "K2-1", "K2-1k": "K2-1", "K2-1m": "K2-1", "K2-1n": "K2-1", "K3-1k": "K3-1a", "K3-1m": "K3-1a", "K3-1n": "K3-1a"}


def takes():
    out = {}
    for f in sorted(glob.glob(os.path.join(MOC, "*.json"))):
        name = os.path.basename(f)
        if name == "takes.json": continue
        try:
            d = json.load(open(f, encoding="utf-8"))
        except Exception:
            continue
        cut = d.get("cut") or name.rsplit("_", 2)[0]
        s = d.get("samples") or []
        out.setdefault(cut, []).append({"file": name, "sec": round(s[-1][0], 1) if s else 0, "n": len(s), "frame": d.get("frame", "webxr")})
    return out


def main():
    T = takes()
    if "--list" in sys.argv:
        for c, L in T.items():
            print(c, " | ".join(f"{x['file']} {x['sec']}s {x['frame']}" for x in L))
        return
    pins = json.load(open(os.path.join(MOC, "takes.json"), encoding="utf-8")) if os.path.exists(os.path.join(MOC, "takes.json")) else {}
    modes = {x["cut"]: x["mode"] for x in json.load(open(os.path.join(HERE, "shots.json"), encoding="utf-8"))}
    data = json.load(open(CUTS, encoding="utf-8"))
    n = 0
    for c in data["cuts"]:
        cid = c["id"]
        src = cid if cid in T or cid in pins else SHARES.get(cid)
        pick = pins.get(cid) or (pins.get(src) if src else None)
        if pick == "off":
            if c.pop("mocap", None): print("OFF", cid)
            continue
        if not pick and src in T:
            pick = T[src][-1]["file"]
        if not pick:
            continue
        want = {"file": f"Art/Mocap/{pick}", "mode": modes.get(cid, "look")}
        old = c.get("mocap") or {}
        want.update({k: v for k, v in old.items() if k not in ("file", "mode")})   # t0 · yaw · gain 같은 손본 값은 유지
        if old != want:
            c["mocap"] = want; n += 1
            print("SET", cid, want["file"], want["mode"])
    json.dump(data, open(CUTS, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("APPLIED", n, "cuts changed. 다음: blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_previz_scene.py")


if __name__ == "__main__":
    main()
