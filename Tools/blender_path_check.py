"""카메라 동선 지도 · 검사 (12/8). 프리비즈와 같은 움직임(Tools/blender_previz.py)으로 컷마다 몸 · 카트 경로를 0.25초 간격으로 뽑고,
블렌더 장면에 광선을 쏴서 부딪힘을 검사한다. 위에서 내려다본 평면도(천장 아래 2.2m에서 자른 직교 렌더)도 함께 만든다.
파일은 저장하지 않는다.

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_path_check.py
  → python Tools/path_map_draw.py mart   (평면도에 동선과 문제 표시)
결과: Art/Renders/paths/<장면>_top.png, Art/Renders/paths/<장면>_paths.json

검사 (사람 1인칭 기준)
  BODY_IN   몸(눈 아래)이 물건 안이나 위에 있음: 눈 높이에서 바로 아래로 쏜 광선이 바닥(0.25m) 위에서 걸림
  THROUGH   다음 위치까지 가는 길에 물건이 있음: 무릎(0.4m) · 허리(1.0m) 높이 수평 광선
  CART      카트 바닥 자리에 물건이 있음 (카트 중심 · 앞뒤 · 좌우 5점에서 아래로)
  FACE      보는 방향 0.3m 안에 물건 (얼굴이 붙음)
  SPEED     걷는 속도 1.1m/s 넘음      TURN   고개 도는 속도 60도/초 넘음 (12/9 규칙 2판, 예전 120)
"""
import bpy, json, math, os
from mathutils import Vector

exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "blender_previz.py"), encoding="utf-8").read().split("def main():")[0])

DT = 0.25
MAP_Z = 2.2


def ray(dg, o, d, dist):
    hit, loc, nrm, idx, ob, mx = bpy.context.scene.ray_cast(dg, o, d, distance=dist)
    return (loc, ob.name) if hit else (None, None)


def main():
    s = bpy.context.scene; root = _root()
    cuts = json.load(open(os.path.join(root, "Art", "Blender", "layout", f"{s.name}_cuts.json"), encoding="utf-8"))["cuts"]
    out = os.path.join(root, "Art", "Renders", "paths"); os.makedirs(out, exist_ok=True)
    cart = bpy.data.objects.get("PROP_cart")
    skip = set()
    if cart: skip.update([cart.name] + [c.name for c in cart.children_recursive])
    foot = None
    if cart:   # 카트 바닥 둘레 (카트 기준 좌표, 손잡이 쪽까지): 카트 몸체와 자식의 bound box를 카트 좌표로
        inv = cart.matrix_world.inverted(); pts = []
        for o in [cart] + list(cart.children_recursive):
            if o.type == "MESH" and o.name.startswith("PROP_cart_"):   # 바구니 · 바퀴만 (카트 속 물건은 자리 값이 달라 빼고)
                pts += [inv @ (o.matrix_world @ Vector(c)) for c in o.bound_box]
        if pts:
            x0, x1 = min(p.x for p in pts), max(p.x for p in pts); y0, y1 = min(p.y for p in pts), max(p.y for p in pts)
            foot = [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
            print("CART_FOOT", [round(v, 2) for v in (x0, x1, y0, y1)], flush=True)
    hc = bpy.data.collections.get("HELD")
    if hc: skip.update(o.name for o in hc.all_objects)
    res = {"scene": s.name, "cuts": []}
    for cut in cuts:
        _state(cut.get("state", "pre"), cut.get("show", []))
        for o in bpy.data.objects:   # 광선은 화면 표시 기준이라 렌더 표시와 맞춤. 카트 · 손에 든 물건은 빼고
            o.hide_viewport = o.hide_render or o.name in skip
        A, B = resolve(cut, "start"), resolve(cut, "end")
        still = any(k in (cut.get("how") or "") for k in STILL_KEYS)
        sec = seconds(cut, A, B, still)
        dg = bpy.context.evaluated_depsgraph_get()
        samples, issues, phase, prev = [], [], 0.0, None
        n = int(round(sec / DT)) + 1
        for i in range(n):
            t = min(i * DT, sec)
            phase += 2 * math.pi * 0.9 * DT * step_v(A, B, t, sec)
            st = mix(A, B, t, sec, phase)
            p = st["loc"]; fwd = st["quat"] @ Vector((0, 0, -1))
            smp = {"t": round(t, 2), "x": round(p.x, 3), "y": round(p.y, 3), "z": round(p.z, 3), "fx": round(fwd.x, 3), "fy": round(fwd.y, 3), "fz": round(fwd.z, 3)}
            if st["cart"]:
                smp["cx"], smp["cy"], smp["cr"] = round(st["cart"][0].x, 3), round(st["cart"][0].y, 3), round(st["cart"][1], 3)
            samples.append(smp)
            hl, hn = ray(dg, p - Vector((0, 0, 0.05)), Vector((0, 0, -1)), 3.0)
            if hl is not None and hl.z > 0.25:
                issues.append({"t": smp["t"], "kind": "BODY_IN", "obj": hn, "x": p.x, "y": p.y})
            fl, fn = ray(dg, p, fwd, 0.3)
            if fl is not None and not st["items"]:
                issues.append({"t": smp["t"], "kind": "FACE", "obj": fn, "x": p.x, "y": p.y})
            if st["cart"]:
                c0, r = st["cart"]; f2 = Vector((-math.sin(r), math.cos(r), 0)); s2 = Vector((math.cos(r), math.sin(r), 0))
                hit = None
                for off in (Vector((0, 0, 0)), f2 * 0.35, -f2 * 0.35, s2 * 0.25, -s2 * 0.25):
                    q = Vector((c0.x, c0.y, 2.1)) + off   # 2.1m에서 (예전 1.1m는 키 큰 선반 안에서 쏘아 놓쳤음, 12/8 M6-1w)
                    cl, cn = ray(dg, q, Vector((0, 0, -1)), 2.2)
                    if cl is not None and cl.z > 0.12:
                        hit = (cn, q); break
                if hit is None and foot:   # 카트 둘레(바구니 높이 3곳)를 따라 수평 광선: 옆으로 물건을 뚫고 지나가는지
                    cs = [Vector((c0.x, c0.y, 0)) + s2 * x + f2 * y for x, y in foot]
                    for h in (0.3, 0.6, 0.95):
                        for k in range(4):
                            u, w = cs[k], cs[(k + 1) % 4]; d = w - u
                            cl, cn = ray(dg, Vector((u.x, u.y, h)), d.normalized(), d.length)
                            if cl is not None:
                                hit = (cn, cl); break
                        if hit: break
                if hit:
                    issues.append({"t": smp["t"], "kind": "CART", "obj": hit[0], "x": hit[1].x, "y": hit[1].y})
            if prev is not None:
                seg = Vector((p.x - prev.x, p.y - prev.y, 0))
                if seg.length > 0.02:
                    for h in (0.4, 1.0):
                        tl, tn = ray(dg, Vector((prev.x, prev.y, h)), seg.normalized(), seg.length)
                        if tl is not None:
                            issues.append({"t": smp["t"], "kind": "THROUGH", "obj": tn, "x": tl.x, "y": tl.y}); break
                    if seg.length / DT > 1.1:
                        issues.append({"t": smp["t"], "kind": "SPEED", "obj": f"{seg.length / DT:.2f}m/s", "x": p.x, "y": p.y})
                ang = math.degrees(math.acos(max(-1, min(1, Vector((samples[-2]["fx"], samples[-2]["fy"], samples[-2]["fz"])).dot(fwd)))))
                if ang / DT > 60:   # 12/9 1인칭 규칙 2판: 120 → 60 (영상 생성 한계, Docs/FIRST_PERSON_RULES.md)
                    issues.append({"t": smp["t"], "kind": "TURN", "obj": f"{ang / DT:.0f}deg/s", "x": p.x, "y": p.y})
            prev = p
        kinds = sorted({x["kind"] for x in issues})
        res["cuts"].append({"id": cut["id"], "sec": sec, "kind": cut.get("kind"), "title": cut.get("title", ""), "note": cut.get("note", ""),
                            "samples": samples, "issues": issues, "issue_kinds": kinds})
        print("PATH", cut["id"], sec, kinds, flush=True)
    # 평면도: 2.2m 높이의 직교 카메라가 아래를 봄 (그 위의 천장 · 조명 · 간판은 카메라 뒤라 안 보임)
    fl = bpy.data.objects.get("SET_floor") or bpy.data.objects.get("SET_ground")
    bb = [fl.matrix_world @ Vector(c) for c in fl.bound_box]
    x0, x1 = min(v.x for v in bb), max(v.x for v in bb); y0, y1 = min(v.y for v in bb), max(v.y for v in bb)
    xs = [q["x"] for c in res["cuts"] for q in c["samples"]]; ys = [q["y"] for c in res["cuts"] for q in c["samples"]]
    x0, x1 = max(x0, min(xs) - 6), min(x1, max(xs) + 6); y0, y1 = max(y0, min(ys) - 6), min(y1, max(ys) + 6)
    for o in bpy.data.objects: o.hide_render = o.hide_render or o.name in skip
    _state("pre", [])
    cd = bpy.data.cameras.new("CAM_map"); cd.type = "ORTHO"; cd.ortho_scale = max(x1 - x0, y1 - y0); cd.clip_start = 0.01; cd.clip_end = 20
    cam = bpy.data.objects.new("CAM_map", cd); s.collection.objects.link(cam); s.camera = cam
    cam.location = ((x0 + x1) / 2, (y0 + y1) / 2, MAP_Z); cam.rotation_euler = (0, 0, 0)
    W = 2400; s.render.resolution_percentage = 100
    if x1 - x0 >= y1 - y0: s.render.resolution_x, s.render.resolution_y = W, int(W * (y1 - y0) / (x1 - x0))
    else: s.render.resolution_x, s.render.resolution_y = int(W * (x1 - x0) / (y1 - y0)), W
    s.render.engine = "BLENDER_WORKBENCH"; sh = s.display.shading; sh.light = "FLAT"; sh.color_type = "MATERIAL"; sh.show_shadows = False
    s.render.filepath = os.path.join(out, f"{s.name}_top.png"); s.render.image_settings.file_format = "PNG"
    bpy.ops.render.render(write_still=True)
    res["map"] = {"cx": (x0 + x1) / 2, "cy": (y0 + y1) / 2, "scale": cd.ortho_scale, "w": s.render.resolution_x, "h": s.render.resolution_y}
    json.dump(res, open(os.path.join(out, f"{s.name}_paths.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=0)
    print("PATH_DONE", s.name, sum(1 for c in res["cuts"] if c["issues"]), "cuts with issues", flush=True)


main()
