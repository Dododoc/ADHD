"""구워 둔 사람(MPFB → 메쉬)을 같은 옷 · 머리 · 신발 · 색으로 다시 만든다 (12/9).

사람은 리그 없이 메쉬로 굳혀 두어서 자세나 옷 한 벌만 바꿀 수 없다. 그래서 지금 메쉬에서 사양을 읽어 내고
(옷 · 머리 · 신발 = 정점 수로 MPFB 에셋을 찾음, 색 = 재질, 키 = 뿌리 배율, 밤 조명 여부 = 재질 문턱값)
바꿀 것만 덮어써서 blender_people.py의 person()으로 다시 만든다. 뿌리 이름 · 자리 · 방향은 그대로라 컷의 actors · 숨김 목록이 그대로 맞는다.

  다른 스크립트에서: exec(open("Tools/blender_people_rebuild.py").read()); spec = read_spec("CHR_x"); rebuild("CHR_x", pose="stand")
  고치기 (저장함):  blender -b Art/Blender/{장소}/{장소}_layout_v02.blend --python Tools/blender_people_rebuild.py -- fix
  사양만 적기:      ... -- specs        → Art/Blender/layout/{장소}_people_specs.json

12/9 고친 것 (FIXES): 마트 친구 = 민수 (전화 건 친구가 계산대 · 캠핑에 같은 옷으로), 마트 친구 팔 (blender_friend_arms_down.py의
메쉬 비틀기 대신 '선 자세'로 다시 만듦), 냉장고 앞 손님 배가 드러난 운동복 → 보통 옷, 계산원 반바지 → 긴바지, 캠핑 친구 C 윗옷 짙은 빨강.
"""
import bpy, json, math, os, re, sys

_ROOT = os.path.abspath(os.path.join(os.path.dirname(bpy.data.filepath), "..", "..", ".."))
exec(open(os.path.join(_ROOT, "Tools", "blender_people.py"), encoding="utf-8").read())

FRIEND_LOOK = {"clothes": "male_casualsuit04", "shoes": None, "hair": None,   # 마트 친구 옷 = 민수 옷 (None = 마트 친구에서 읽음)
               "colors": None, "height": 1.75}

FIXES = {
    "mart": {
        "CHR_friend": {"pose": "stand", "split": 0.93},
        "CHR_shopper_fridge": {"clothes": "female_casualsuit01"},
        "CHR_staff_cashier": {"clothes": "female_casualsuit01"},
    },
    "camp": {
        "CHR_friend_minsu": {"like_mart_friend": True},
        "CHR_friend_c": {"recolor": {"top": "#7A2E2E"}},
    },
}


def _obj_count(mhclo):
    d = os.path.dirname(mhclo)
    for ln in open(mhclo, encoding="utf-8", errors="ignore"):
        if ln.startswith("obj_file"):
            p = os.path.join(d, ln.split(None, 1)[1].strip())
            return sum(1 for l in open(p, encoding="utf-8", errors="ignore") if l.startswith("v "))
    return None


_TABLE = None


def _table():
    global _TABLE
    if _TABLE is None:
        _TABLE = {}
        for kind in ("clothes", "hair"):
            for p in AssetService.list_mhclo_assets(kind):
                p = str(p); n = _obj_count(p)
                stem = os.path.splitext(os.path.basename(p))[0]
                _TABLE.setdefault((kind, n), []).append(stem)
    return _TABLE


def _find(kind, n, prefer=""):
    c = _table().get((kind, n), [])
    c = sorted(c, key=lambda s: (not s.startswith(prefer), s))
    return c[0] if c else None


def _lin(m):
    return tuple(m.diffuse_color[:3]) + (1.0,)


def _night(m):
    try:
        r = next(n for n in m.node_tree.nodes if n.type == "VALTORGB").color_ramp
        return r.elements[1].position < 0.05
    except Exception:
        return False


def read_spec(name):
    r = bpy.data.objects[name]
    s = {"name": name, "x": r.location.x, "y": r.location.y, "dz": r.location.z,
         "face_deg": round(math.degrees(r.rotation_euler.z) - 180, 3), "height": round(r.scale[0] * 1.75, 4),
         "colors": {}, "clothes": None, "shoes": None, "hair": None, "night": False, "extra": []}
    for c in r.children:
        if c.type != "MESH":
            continue
        m = re.match(re.escape(name) + r"_(skin|top|shoes|hair)_\d+$", c.name)
        if not m:
            s["extra"].append(c.name); continue
        key, nv = m.group(1), len(c.data.vertices)
        mats = c.data.materials
        if key == "top":
            s["clothes"] = _find("clothes", nv)
            s["colors"]["top"] = _lin(mats[0]); s["colors"]["bottom"] = _lin(mats[1]) if len(mats) > 1 else _lin(mats[0])
            s["night"] = _night(mats[0])
        elif key == "shoes":
            s["shoes"] = _find("clothes", nv, "shoes"); s["colors"]["shoes"] = _lin(mats[0])
        elif key == "hair":
            s["hair"] = _find("hair", nv); s["colors"]["hair"] = _lin(mats[0])
        else:
            s["colors"]["skin"] = _lin(mats[0])
    s["sex"] = "female" if (s["clothes"] or "").startswith("female") else "male"
    return s


SPLIT_BY = {"male_casualsuit04": 0.92, "male_casualsuit06": 0.92}   # 셔츠 뒷자락이 z 0.98 아래로 내려와 바지 색 자국이 생기는 옷 (12/9)


def resplit(name, z):
    """구워 둔 사람의 윗옷/아랫옷 색 경계만 다시 나눈다 (메쉬 좌표 = 사람을 만들 때의 좌표, person()과 같은 기준)."""
    for c in bpy.data.objects[name].children:
        if c.type == "MESH" and re.search(r"_top_\d+$", c.name) and len(c.data.materials) > 1:
            me = c.data
            for p in me.polygons:
                p.material_index = 1 if me.vertices[p.vertices[0]].co.z < z else 0


def cover_torso(name):
    """운동복(female_sportsuit01)은 허리가 드러나 몸통 맨살이 보임: 몸 메쉬의 몸통 면에 윗옷 재질 (blender_camp_friends._cover_torso와 같은 처리)."""
    top = bpy.data.materials.get(f"TOON_{name}_top")
    for o in bpy.data.objects[name].children:
        if o.type == "MESH" and re.search(r"_skin_\d+$", o.name) and top:
            if top.name not in [m.name for m in o.data.materials]:
                o.data.materials.append(top)
            ti = [m.name for m in o.data.materials].index(top.name)
            for p in o.data.polygons:
                c = p.center
                if 0.74 < c.z < 1.35 and abs(c.x) < 0.2 and c.y > -0.19:
                    p.material_index = ti


def rebuild(name, pose="stand", new_name=None, at=None, split=None, keep_rig=False, **over):
    """사양을 읽어 덮어쓸 것만 바꿔 다시 만든다. new_name/at을 주면 원본은 두고 그 이름 · 자리에 새로 만든다 (시트 렌더용)."""
    s = read_spec(name)
    for k, v in over.items():
        if k == "colors":
            s["colors"].update(v)
        elif v is not None:
            s[k] = v
    s["sex"] = over.get("sex") or ("female" if (s["clothes"] or "").startswith("female") else "male")
    out = new_name or name
    r0 = bpy.data.objects[name]
    victims = [o.name for o in bpy.data.objects if (o.name == out or o.name.startswith(out + "_")) and o is not r0 and o.parent is not r0]
    if victims and not new_name:   # person()은 이 이름으로 시작하는 것을 모두 지움: 남의 물건이 걸리면 멈춤
        raise RuntimeError(f"{out}: 이름이 겹치는 다른 물건 {victims}")
    keep = []
    if not new_name:   # 옷 · 몸 말고 붙어 있던 것(가방 등)은 떼어 두었다가 다시 붙임
        for en in s["extra"]:
            o = bpy.data.objects[en]; mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
            o.name = "_keep_" + en; keep.append((o, en))
    x, y = (at or (s["x"], s["y"]))
    split = split or SPLIT_BY.get(s["clothes"], 0.98)
    root = person(out, x, y, s["face_deg"], sex=s["sex"], height=s["height"], clothes=(s["clothes"], s["shoes"] or "shoes01"),
                  hair=s["hair"], pose=pose, colors=s["colors"], night=s["night"], dz=s["dz"] if not at else 0.0, split=split, keep_rig=keep_rig)
    for o, en in keep:
        mw = o.matrix_world.copy(); o.name = en; o.parent = root; o.matrix_world = mw
    if s["clothes"] == "female_sportsuit01":
        cover_torso(out)
    root["rebuilt_1209"] = json.dumps({k: s[k] for k in ("clothes", "shoes", "hair", "sex", "height")}, ensure_ascii=False)
    return root, s


def recolor(name, **cols):
    r = bpy.data.objects[name]
    for c in r.children:
        for m in (c.data.materials if c.type == "MESH" else []):
            for key, hx in cols.items():
                if m.name == f"TOON_{name}_{key}":
                    ramp = next(n for n in m.node_tree.nodes if n.type == "VALTORGB").color_ramp
                    toon(m.name, hx, t_dark=ramp.elements[1].position, t_lit=ramp.elements[2].position)


def _scene():
    return "mart" if "mart" in os.path.basename(bpy.data.filepath) else "camp"


def main(argv):
    sc = _scene()
    if "specs" in argv:
        out = {o.name: read_spec(o.name) for o in bpy.data.objects
               if o.type == "EMPTY" and o.name.startswith(("CHR_", "VAR_")) and any(re.search(r"_skin_\d+$", c.name) for c in o.children)}
        p = os.path.join(_ROOT, "Art", "Blender", "layout", f"{sc}_people_specs.json")
        json.dump(out, open(p, "w", encoding="utf-8"), ensure_ascii=False, indent=1, default=lambda v: [round(a, 4) for a in v])
        print("SPECS", sc, len(out), p); return
    if "resplit" in argv:   # 12/9 둘째: 셔츠 뒷자락 자국 (이미 구워 둔 사람은 다시 만들지 않고 색 경계만)
        for o in [o for o in bpy.data.objects if o.type == "EMPTY" and o.name.startswith("CHR_")]:
            sp = read_spec(o.name)
            if sp["clothes"] in SPLIT_BY:
                resplit(o.name, SPLIT_BY[sp["clothes"]]); print("RESPLIT", o.name, sp["clothes"])
        bpy.ops.wm.save_mainfile(); print("FIX_SAVED", bpy.data.filepath); return
    if "fix" in argv:
        mart_friend = None
        if sc == "camp":
            fp = os.path.join(_ROOT, "Art", "Blender", "layout", "mart_people_specs.json")
            mart_friend = json.load(open(fp, encoding="utf-8"))["CHR_friend"]
        for name, f in FIXES[sc].items():
            if name not in bpy.data.objects:
                print("FIX_MISSING", name); continue
            if "recolor" in f:
                recolor(name, **f["recolor"]); print("FIX_RECOLOR", name, f["recolor"]); continue
            if f.get("like_mart_friend"):
                cur = read_spec(name)
                col = {k: tuple(v[:3]) + (1.0,) for k, v in mart_friend["colors"].items()}
                root, s = rebuild(name, pose="search", clothes=mart_friend["clothes"], shoes=mart_friend["shoes"],
                                  hair=mart_friend["hair"], height=mart_friend["height"], colors=col, night=cur["night"])
            else:
                root, s = rebuild(name, pose=f.get("pose", "stand" if "staff" not in name else "work"),
                                  split=f.get("split"), clothes=f.get("clothes"))
            print("FIX_DONE", name, root["rebuilt_1209"])
        bpy.ops.wm.save_mainfile()
        print("FIX_SAVED", bpy.data.filepath)


if __name__ == "__main__" and "--" in sys.argv:
    main(sys.argv[sys.argv.index("--") + 1:])
