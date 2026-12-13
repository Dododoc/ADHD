"""카메라에 보이는 겹친 면 찾기 (12/12). 겹친 면은 렌더에서 프레임마다 번갈아 보여 깜빡임 (O-2 마트 유리문 · 받침 띠).

  blender -b Art/Blender/previz/<scene>_previz.blend --python Tools/blender_zfight_view.py -- <out.json> [step=36] [grid_w=240] [컷 ...]
컷마다 step 프레임 간격으로 화면에 격자 광선을 쏨. 처음 맞은 면(A)의 그 자리에, 렌더에 보이는 다른 물체(B)의 면이
1mm 안에 같은 쪽을 보고 있으면 겹친 면으로 적음 (B는 물체마다 따로 광선을 쏘아 확인: 장면 광선은 가장 가까운 면 하나만 돌려줌).
결과: {컷: [[A, B, 1mm 안에 있는 광선 수, 가장 작은 틈(mm), 거리(m), [컷 안 프레임, x, y], 같은 평면인 광선 수], ...]}  (x, y는 1280x720 기준)
맨 끝 숫자(같은 평면)가 0보다 크고 두 물체의 재질이 다르면 고칠 것. 0이면 두 물체가 엇갈려 만나는 선이라 보통 괜찮음.
"""
import bpy, json, sys, os, time
import numpy as np
from collections import defaultdict
from mathutils import Vector

a = sys.argv[sys.argv.index("--") + 1:]
out = a[0]; step = int(a[1]) if len(a) > 1 else 36; GW = int(a[2]) if len(a) > 2 else 240; pick = set(a[3:])
s = bpy.context.scene; GH = round(GW * 9 / 16); BACK = 0.003
sc = os.path.basename(bpy.data.filepath).split("_")[0]
cuts = json.load(open(bpy.path.abspath(f"//{sc}_previz_cuts.json"), encoding="utf-8"))
res = {}; mats = {}; t0 = time.time()
for c in cuts:
    if pick and c["cut"] not in pick: continue
    pairs = defaultdict(lambda: {"n": 0, "gap": 9.0, "dist": 0.0, "ex": None, "co": 0})
    fl = sorted(set(list(range(c["frame"], c["frame"] + c["frames"], step)) + [c["frame"] + c["frames"] - 1]))
    for f in fl:
        s.frame_set(f); dg = bpy.context.evaluated_depsgraph_get(); cam = s.camera
        obs = [o for o in dg.objects if o.type == "MESH" and not o.original.hide_render and len(o.data.polygons)]
        mws = [o.matrix_world.copy() for o in obs]; inv = [m.inverted() for m in mws]
        inv3 = [m.to_3x3() for m in inv]; invT = [m.transposed() for m in inv3]
        for o in obs: mats.setdefault(o.name, o.data.materials[0].name if o.data.materials and o.data.materials[0] else "")
        bb = np.array([[list(m @ Vector(b)) for b in o.bound_box] for o, m in zip(obs, mws)])
        bmin = bb.min(1) - 0.002; bmax = bb.max(1) + 0.002; idx = {o.name: i for i, o in enumerate(obs)}
        tr, br, bl, tl = [Vector(v) for v in cam.data.view_frame(scene=s)]
        R = cam.matrix_world.to_3x3(); o0 = cam.matrix_world.translation.copy()
        hits = []
        for gy in range(GH):
            for gx in range(GW):
                p = tl + (tr - tl) * ((gx + 0.5) / GW) + (bl - tl) * ((gy + 0.5) / GH)
                d = (R @ p).normalized(); o = o0; tot = 0.0
                for _ in range(5):
                    hit, loc, nor, _i, ob, _m = s.ray_cast(dg, o, d)
                    if not hit: break
                    tot += (loc - o).length + 1e-5; o = loc + d * 1e-5
                    if ob.original.hide_render: continue
                    if nor.dot(d) < 0 and ob.name in idx: hits.append((idx[ob.name], loc.copy(), d, tot, gx, gy, nor.copy()))
                    break
        if not hits: continue
        P = np.array([list(h[1]) for h in hits])
        for h0 in range(0, len(hits), 2000):
            Pc = P[h0:h0 + 2000]
            inside = ((Pc[:, None, :] >= bmin[None]) & (Pc[:, None, :] <= bmax[None])).all(2)
            for r, row in enumerate(inside):
                ia, loc, d, tot, gx, gy, na = hits[h0 + r]
                for ib in np.nonzero(row)[0]:
                    if ib == ia: continue
                    ol = inv[ib] @ (loc - d * BACK); dl = inv3[ib] @ d
                    L = dl.length
                    if L < 1e-9: continue
                    hit, l2, n2, _i = obs[ib].ray_cast(ol, dl / L, distance=0.01 * L + 1e-6)
                    if not hit: continue
                    w = mws[ib] @ l2; gap = abs((w - (loc - d * BACK)).length - BACK)
                    if gap > 0.001: continue
                    nw = invT[ib] @ n2
                    if nw.dot(d) >= 0: continue
                    k = tuple(sorted((obs[ia].name, obs[ib].name))); e = pairs[k]; e["n"] += 1
                    if gap < 0.0002 and nw.normalized().dot(na) > 0.9995: e["co"] += 1   # 같은 평면(면이 나란하고 틈 0.2mm 안) = 확실히 깜빡임. 나머지는 두 면이 엇갈려 만나는 선
                    if gap < e["gap"]:
                        e["gap"] = gap; e["dist"] = tot; e["ex"] = [f - c["frame"], round((gx + 0.5) / GW * 1280), round((gy + 0.5) / GH * 720)]
    lst = sorted(([k[0], k[1], v["n"], round(v["gap"] * 1000, 3), round(v["dist"], 2), v["ex"], v["co"]] for k, v in pairs.items()), key=lambda r: (-r[6], -r[2]))
    if lst: res[c["cut"]] = lst
    print("ZV", c["cut"], len(fl), len(lst), lst[:3], round(time.time() - t0), flush=True)
    json.dump({"cuts": res, "mats": {k: v for k, v in mats.items() if any(k in (r[0], r[1]) for l in res.values() for r in l)}}, open(out, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("ZV_DONE", len(res), round(time.time() - t0))
