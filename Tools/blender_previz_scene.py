"""프리비즈 블렌더 파일 (12/8): 렌더 없이 블렌더 화면에서 바로 재생해 보는 전체 프리비즈.
장면의 모든 컷을 flow.json 순서대로 한 타임라인에 잇고, 카메라 · 카트 · 손에 든 물건 · 컷마다 켜고 끄는 물건을 키프레임으로 넣는다.
타임라인 마커 = 컷 이름. 확정된 그림에서 잰 색(palette)을 재질에 넣어 저장한다. 레이아웃 파일(_layout_v02.blend)은 바꾸지 않는다.
최종 렌더(팀원 PC)도 이 파일을 애니메이션으로 렌더하면 된다.

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_previz_scene.py
결과: Art/Blender/previz/<장면>_previz.blend, Art/Blender/previz/<장면>_previz_cuts.json (컷마다 시작 프레임 · 길이 · 구간)
보는 법: 파일을 열고 Space(재생). 화면은 카메라 시점 · 단색(Solid, 재질 색)으로 저장됨. 타임라인의 마커를 눌러 컷으로 이동

움직임 규칙은 Tools/blender_previz.py와 같다 (시작 → 끝을 사람 몸처럼, 걷는 흔들림, 든 물건이 아래에서 올라오고 내려감).
12/9부터 1인칭 팔(회색 후드 소매 + 맨손)이 들어감 (blender_fp_arms.py, --no-arms로 끔).
아직 없는 것: 사람 · 손동작 연기, 시계 숫자 바꾸기, S0-1 · S0-2 · S1-1의 손으로 만든 움직임(여기서는 기본 움직임)
"""
import bpy, json, math, os, sys
from mathutils import Vector, Matrix, Euler
from bpy_extras import anim_utils

exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "blender_previz.py"), encoding="utf-8").read().split("class Stage:")[0])
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "blender_palette_apply.py"), encoding="utf-8").read())

FPS = 24
INTERP = {"CONSTANT": 0, "LINEAR": 1}


def flow_order(root, scene_cut_ids):
    """Tools/previz_assemble.py의 order()와 같은 순서. 이 장면의 컷만, 흐름에 없는 컷은 맨 뒤."""
    f = json.load(open(os.path.join(root, "Assets", "_Project", "Data", "flow.json"), encoding="utf-8"))
    out = []

    def add(ids, sec):
        for i in ids or []:
            if i and i in scene_cut_ids and i not in [o[0] for o in out]:
                out.append((i, sec))
    add(f.get("tutorial", {}).get("approach"), "차 안")
    add(f["sequences"]["opening"], "오프닝")
    for place, label in (("mart", "마트"), ("camp", "캠핑장")):
        hub = f[place]
        if place == "camp":
            add(f["sequences"]["to_checkout"], "계산대"); add(f["sequences"]["to_camp"], "캠핑장 가는 길")
        for k, ini in enumerate(hub["initial"], 1):
            sec = f"{label} 생각 {k}: {ini['text']}"
            add(ini.get("approach"), sec); add([ini.get("return")], sec)
            for tail in ini.get("tails", []):
                tl = hub["tails"].get(tail, {})
                add(ini.get("routes", {}).get(tail) or tl.get("clips"), sec + f" → {tl.get('text', tail)}")
    add(f["sequences"]["burnt"], "탄 고기")
    for e, v in f["endings"].items():
        for key, ids in v.items():
            if isinstance(ids, list):
                add(ids, f"엔딩 {e} {v['name']}" + ("" if key == "clips" else f" ({key})"))
    add([c for c in scene_cut_ids if c not in [o[0] for o in out]], "흐름에 없는 컷")
    return out


def fcurve_set(idb, path, index, frames, values, interp="LINEAR"):
    """키프레임을 한꺼번에 넣는다 (keyframe_insert를 수천 번 부르지 않게). 값이 하나인 속성은 index=-1."""
    if not frames:
        return
    idb.keyframe_insert(path, index=index, frame=frames[0])
    ad = idb.animation_data
    cb = anim_utils.action_get_channelbag_for_slot(ad.action, ad.action_slot)
    fc = cb.fcurves.find(path, index=max(index, 0))
    fc.keyframe_points.clear()
    fc.keyframe_points.add(len(frames))
    co = []
    for fr, v in zip(frames, values):
        co += [fr, float(v)]
    fc.keyframe_points.foreach_set("co", co)
    fc.keyframe_points.foreach_set("interpolation", [INTERP[interp]] * len(frames))
    fc.update()


class Track:
    """값이 바뀔 때만 적어 두는 켜고 끄기 기록. hidden[이름] = [(프레임, 숨김)]"""

    def __init__(self):
        self.ev = {}
        self.last = {}

    def set(self, key, frame, hidden):
        if self.last.get(key) != hidden:
            self.ev.setdefault(key, []).append((frame, hidden)); self.last[key] = hidden


def main():
    s = bpy.context.scene; root = _root()
    data = json.load(open(os.path.join(root, "Art", "Blender", "layout", f"{s.name}_cuts.json"), encoding="utf-8"))
    cuts = {c["id"]: c for c in data["cuts"]}
    seq = flow_order(root, list(cuts))
    apply_palette()
    # 화면에서도 렌더와 같은 것만 보이게
    for o in bpy.data.objects:
        o.hide_viewport = o.hide_render
    cd = bpy.data.cameras.new("CAM_previz"); cd.sensor_width = 36
    cam = bpy.data.objects.new("CAM_previz", cd); s.collection.objects.link(cam); s.camera = cam
    cam.rotation_mode = "QUATERNION"
    cart = bpy.data.objects.get("PROP_cart"); cart_z = cart.location.z if cart else 0
    cart_fam = [o for o in ([cart] + list(cart.children_recursive) if cart else []) if not o.name.startswith(("PROP_phone_glow", "PROP_cartvar"))]
    hc = bpy.data.collections.get("HELD")
    held_objs = list(hc.all_objects) if hc else []
    held_roots = {o.name[5:]: o for o in held_objs if o.name.startswith("HELD_") and (o.parent is None or o.parent not in held_objs)}
    for o in held_roots.values():
        o.rotation_mode = "QUATERNION"
    colls = {n: bpy.data.collections.get(n) for n in ("STATE_pre", "STATE_post")}
    # 식사 전 · 후 묶음: 컬렉션의 켜고 끄기는 키프레임이 안 되어 (12/8) 묶음은 켜 두고 안의 물체마다 키프레임을 넣는다
    pre_set = {o.name for o in colls["STATE_pre"].all_objects} if colls["STATE_pre"] else set()
    post_set = {o.name for o in colls["STATE_post"].all_objects} if colls["STATE_post"] else set()
    for c in colls.values():
        if c: c.hide_render = False; c.hide_viewport = False
    all_objs = list(bpy.data.objects)
    base_hidden = {o.name: o.hide_render for o in all_objs}

    vis = Track()
    camk = {"f": [], "loc": [], "q": [], "lens": []}
    cartk = {"f": [], "loc": [], "rz": []}
    heldk = {p: {"f": [], "loc": [], "q": [], "sc": []} for p in held_roots}
    movek = {}
    # 컷 값 actors로 움직이는 물체 (친구 · 친구 손): 모든 프레임에 자리를 넣고, 그 컷 밖에서는 원래 자리 (12/8 밤 2차)
    act_objs = {}
    for cid, _ in seq:
        for ac in cuts[cid].get("actors") or []:
            o = bpy.data.objects.get(ac["obj"])
            if o and o.name not in act_objs:
                o.rotation_mode = "XYZ"; act_objs[o.name] = (tuple(o.location), tuple(o.rotation_euler))
    actk = {nm: {"f": [], "v": []} for nm in act_objs}
    table = []
    f0 = 0; q_prev = None
    for cid, label in seq:
        cut = cuts[cid]
        state = cut.get("state", "pre"); show = cut.get("show", []) or []
        A, B = resolve(cut, "start"), resolve(cut, "end")
        still = any(k in (cut.get("how") or "") for k in STILL_KEYS)
        sec = seconds(cut, A, B, still)
        n = int(round(sec * FPS))
        table.append({"cut": cid, "frame": f0, "frames": n, "sec": sec, "section": label, "title": cut.get("title", ""), "note": cut.get("note", ""), "how": cut.get("how", ""),
                      "clock": (cut.get("end") or {}).get("clock") or (cut.get("start") or {}).get("clock")})   # 시계 글자는 키프레임이 안 되어 컷마다 빠른 렌더가 바꿈 (12/9)
        s.timeline_markers.new(cid, frame=f0)
        phase = 0.0; last_sig = None
        for i in range(n):
            t = i / FPS; fr = f0 + i
            if not still:
                phase += 2 * math.pi * 0.9 / FPS * step_v(A, B, t, sec)
            st = mix(A, B, 0 if still else t, sec, phase)
            q = st["quat"]
            if q_prev is not None and q.dot(q_prev) < 0: q = -q
            q_prev = q
            camk["f"].append(fr); camk["loc"].append(tuple(st["loc"])); camk["q"].append(tuple(q)); camk["lens"].append(st["lens"])
            for nm, (l0, r0) in act_objs.items():
                av = st.get("actors", {}).get(nm)
                actk[nm]["f"].append(fr); actk[nm]["v"].append(tuple(av) if av else l0 + r0)
            if cart:
                hid = st["cart"] is None
                for o in cart_fam: vis.set(o.name, fr, hid)
                if not hid:
                    cartk["f"].append(fr); cartk["loc"].append((st["cart"][0].x, st["cart"][0].y, cart_z)); cartk["rz"].append(st["cart"][1])
            cmw = Matrix.Translation(st["loc"]) @ q.to_matrix().to_4x4()
            shown = set()
            for it in st["items"]:
                r = held_roots.get(it["prop"])
                if not r: continue
                x, y, d = it["xyz"]; rot = [math.radians(v) for v in it.get("rot", [0, 0, 0])]
                mw = cmw @ Matrix.Translation((x, y, -d)) @ Euler(rot, "XYZ").to_matrix().to_4x4()
                loc, rq, sc = mw.decompose()
                k = heldk[it["prop"]]; k["f"].append(fr); k["loc"].append(tuple(loc)); k["q"].append(tuple(rq)); k["sc"].append(tuple(sc))
                shown.add(r.name); shown.update(c.name for c in r.children_recursive)
            for o in held_objs: vis.set(o.name, fr, o.name not in shown)
            # 컷의 show + 프레임의 hide / show (바뀌는 때는 mix가 정함: 가운데, 집기 시작, 다 내려놓은 뒤)
            sig = (tuple(st["hide"]), tuple(st["show"]), str(st["move"]))
            if i == 0 or i == n - 1 or sig != last_sig:
                last_sig = sig
                for o in all_objs:
                    nm = o.name
                    if nm in shown or o in cart_fam or o in held_objs: continue
                    h = base_hidden[nm] or (nm in pre_set and state == "post") or (nm in post_set and state != "post")
                    if show and _hit(nm, show): h = False
                    if st["hide"] and _hit(nm, st["hide"]): h = True
                    if st["show"] and _hit(nm, st["show"]): h = False
                    if h != base_hidden[nm] or nm in vis.last: vis.set(nm, fr, h)
                mv = st["move"]
                if mv:
                    nr = mv.get("near")
                    for o in all_objs:
                        if o.parent is None and (o.name.startswith(tuple(mv["prefix"])) or (nr and o.type == "LIGHT" and (Vector((o.location.x - nr[0], o.location.y - nr[1])).length <= nr[2]))):
                            movek.setdefault(o.name, {})[fr] = tuple(o.location + Vector(mv["by"]))
                for nm, kv in movek.items():
                    if fr not in kv:
                        kv[fr] = tuple(bpy.data.objects[nm].location)
        print("SCENE_CUT", cid, sec, f0, flush=True)
        f0 += n
    # 키프레임 쓰기
    for j in range(3): fcurve_set(cam, "location", j, camk["f"], [v[j] for v in camk["loc"]])
    for j in range(4): fcurve_set(cam, "rotation_quaternion", j, camk["f"], [v[j] for v in camk["q"]])
    fcurve_set(cam.data, "lens", -1, camk["f"], camk["lens"])
    if cart and cartk["f"]:
        for j in range(3): fcurve_set(cart, "location", j, cartk["f"], [v[j] for v in cartk["loc"]])
        fcurve_set(cart, "rotation_euler", 2, cartk["f"], cartk["rz"])
    for p, k in heldk.items():
        if not k["f"]: continue
        r = held_roots[p]
        for j in range(3): fcurve_set(r, "location", j, k["f"], [v[j] for v in k["loc"]], "CONSTANT")
        for j in range(4): fcurve_set(r, "rotation_quaternion", j, k["f"], [v[j] for v in k["q"]], "CONSTANT")
        for j in range(3): fcurve_set(r, "scale", j, k["f"], [v[j] for v in k["sc"]], "CONSTANT")
    for nm, k in actk.items():
        o = bpy.data.objects[nm]
        for j in range(3): fcurve_set(o, "location", j, k["f"], [v[j] for v in k["v"]])
        for j in range(3): fcurve_set(o, "rotation_euler", j, k["f"], [v[3 + j] for v in k["v"]])
    for nm, ev in vis.ev.items():
        o = bpy.data.objects[nm]
        if ev[0][0] != 0: ev = [(0, base_hidden[nm])] + ev
        for path in ("hide_viewport", "hide_render"):
            fcurve_set(o, path, -1, [e[0] for e in ev], [e[1] for e in ev], "CONSTANT")
    for nm, kv in movek.items():
        o = bpy.data.objects[nm]
        kv.setdefault(0, tuple(o.location))   # 처음 옮기는 컷 전까지는 원래 자리 (12/8: 빠지면 O-2부터 차가 캠핑장 입구에 가 있었음)
        frs = sorted(kv)
        for j in range(3): fcurve_set(o, "location", j, frs, [kv[f][j] for f in frs], "CONSTANT")
    s.frame_start, s.frame_end = 0, f0 - 1; s.render.fps = FPS; s.frame_current = 0
    try:
        s.sync_mode = "FRAME_DROP"   # 화면 재생이 느리면 프레임을 건너뛰어 제 속도로
    except Exception:
        pass
    for scr in bpy.data.screens:
        for area in scr.areas:
            if area.type == "VIEW_3D":
                sp = area.spaces[0]
                sp.region_3d.view_perspective = "CAMERA"
                sp.shading.type = "SOLID"; sp.shading.color_type = "MATERIAL"; sp.shading.light = "FLAT"
                sp.overlay.show_overlays = False
    out = os.path.join(root, "Art", "Blender", "previz"); os.makedirs(out, exist_ok=True)
    json.dump(table, open(os.path.join(out, f"{s.name}_previz_cuts.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    if "--no-arms" not in sys.argv:   # 1인칭 팔 (12/9): 카메라 · 카트 · 든 물건 키를 읽어 손 목표를 키로 넣음 (Tools/blender_fp_arms.py)
        _ns = {"__name__": "fp_arms"}
        exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "blender_fp_arms.py"), encoding="utf-8").read(), _ns)
        _ns["add_fp_arms"]()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, f"{s.name}_previz.blend"))
    print("SCENE_DONE", s.name, len(seq), "cuts", f0, "frames", flush=True)


main()
