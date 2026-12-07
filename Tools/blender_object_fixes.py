"""11/28 물체 전체 점검(`Art/Renders/keyframes/object_audit.md`)에서 다시 만든 물체들.

BlenderMCP에서: exec(open('Tools/blender_object_fixes.py', encoding='utf-8').read()) 뒤에 함수 하나씩 부른다.
각 함수는 같은 이름의 이전 결과를 지우고 다시 만든다 (여러 번 불러도 같음).
캠핑(camp_layout_v02.blend): grill_top() · pork() · tongs()
"""
import bpy, bmesh, math, random
from mathutils import Vector, Matrix


def _mat(name, rgb=None, emit=None):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name); m.use_nodes = True
        b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*rgb, 1); b.inputs["Roughness"].default_value = 0.75
        if emit:
            b.inputs["Emission Color"].default_value = (*emit[0], 1); b.inputs["Emission Strength"].default_value = emit[1]
        m.diffuse_color = (*rgb, 1)
    return m


def _kill(prefix):
    for o in [o for o in bpy.data.objects if o.name.startswith(prefix)]:
        me = o.data if o.type == "MESH" else None
        bpy.data.objects.remove(o, do_unlink=True)
        if me and me.users == 0:
            bpy.data.meshes.remove(me)


def _link(o, like):
    """like(기존 물체)와 같은 컬렉션에 넣는다."""
    for c in like.users_collection:
        c.objects.link(o)
    return o


def _mesh_obj(name, bm, like, mats):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for m in mats:
        me.materials.append(m)
    for p in me.polygons:
        p.use_smooth = False
    return _link(bpy.data.objects.new(name, me), like)


# ================================================================ 마트 (mart_layout_v02.blend)

def fridge_light():
    """음료 냉장고 속이 어두운 갈색 상자로 렌더됨 (속 빛이 발광 재질뿐이라 회색 렌더에서 꺼짐) →
    문 바로 안쪽 위에 냉장고 길이만큼 긴 면광원(차가운 흰색)을 아래로. 실제 냉장고 LED처럼 선반과 캔이 밝게 보임."""
    bpy.context.view_layer.update()                    # 방금 만든 선반의 위치가 matrix_world에 반영되게
    inner = bpy.data.objects["SET_fridge_inner"]
    b = [inner.matrix_world @ Vector(v) for v in inner.bound_box]
    y0, y1 = min(p.y for p in b), max(p.y for p in b); ztop = max(p.z for p in b)
    for o in [o for o in bpy.data.objects if o.name.startswith("LGT_fridge")]:
        bpy.data.objects.remove(o, do_unlink=True)
    zs = sorted({round((bpy.data.objects[n].matrix_world.translation.z), 2) for n in
                 [o.name for o in bpy.data.objects if o.name.startswith("SET_fridge_shelf")]})
    levels = [ztop - 0.04] + [z - 0.03 for z in zs if z > 0.3]          # 맨 위 + 칸마다 선반 바로 아래 (LED 줄)
    for k, z in enumerate(levels):
        ld = bpy.data.lights.new(f"LGT_fridge{k}", "AREA"); ld.shape = "RECTANGLE"; ld.size = 0.06; ld.size_y = y1 - y0
        ld.energy = 45; ld.color = (0.9, 0.95, 1.0)
        lo = bpy.data.objects.new(f"LGT_fridge{k}", ld)
        (bpy.data.collections.get("LGT") or bpy.context.scene.collection).objects.link(lo)
        xl = 8.86 if bpy.data.objects.get("SET_fridge2_kick") else min(p.x for p in b) - 0.1   # 다시 만든 냉장고: 문 바로 안쪽
        lo.location = (xl, (y0 + y1) / 2, z); lo.rotation_euler = (0, 0, 0)   # 아래를 봄
    return levels


def _row_mesh(name, unit_bm_fn, positions, mats):
    """unit_bm_fn(bm) 으로 만든 물건 하나를 positions마다 복사해 한 메시로 (오브젝트 수를 줄임)."""
    bm = bmesh.new()
    for p in positions:
        tmp = bmesh.new(); unit_bm_fn(tmp)
        bmesh.ops.translate(tmp, verts=tmp.verts, vec=p)
        me = bpy.data.meshes.new("_t"); tmp.to_mesh(me); tmp.free(); bm.from_mesh(me); bpy.data.meshes.remove(me)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for m in mats:
        me.materials.append(m)
    return me


def _can_unit(bm, r=0.033, h=0.122):
    bmesh.ops.create_cone(bm, cap_ends=True, segments=12, radius1=r, radius2=r, depth=h * 0.86)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, h * 0.43))
    top = bmesh.ops.create_cone(bm, cap_ends=True, segments=12, radius1=r, radius2=r * 0.82, depth=h * 0.14)
    bmesh.ops.translate(bm, verts=top["verts"], vec=(0, 0, h * 0.93))


def _bottle_unit(bm, r=0.034, h=0.21):
    bmesh.ops.create_cone(bm, cap_ends=True, segments=12, radius1=r, radius2=r, depth=h * 0.62)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, h * 0.31))
    sh = bmesh.ops.create_cone(bm, cap_ends=True, segments=12, radius1=r, radius2=0.013, depth=h * 0.24)
    bmesh.ops.translate(bm, verts=sh["verts"], vec=(0, 0, h * 0.74))
    cap = bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=0.015, radius2=0.015, depth=h * 0.1)
    bmesh.ops.translate(bm, verts=cap["verts"], vec=(0, 0, h * 0.91))


def fridge_rebuild():
    """음료 냉장고: 깊이 12cm 벽에 캔 한 줄 + 문 없이 떠 있는 짧은 손잡이(→ '이상한 회색 막대')였음 (11/28 의견) →
    깊이 60cm 냉장고: 유리문 5칸(문틀 + 위아래 가로대, 유리는 회색 렌더에서 막히지 않게 두지 않음), 문마다 1m 긴 손잡이와 받침,
    선반 5단(앞에 흰 가격 띠 + 주황 가격표), 음료를 4줄 깊이로 꽉: 남색 캔 · 은색 캔 · 흰 병 · 빨간 캔,
    가운데 칸 눈높이 한 줄만 진짜 고양이 캔(PKG_can). 칸 아래 LED 줄 조명은 fridge_light()."""
    like = bpy.data.objects["SET_fridge_body"]
    old_cat = bpy.data.objects.get("PROP_can.090")
    for o in [o for o in bpy.data.objects if o.name.startswith(("PROP_can", "SET_fridge_frame", "SET_fridge_handle", "SET_fridge_shelf",
                                                                  "SET_fridge2_", "PROP_fdrink_"))]:
        if o is not like:
            bpy.data.objects.remove(o, do_unlink=True)
    like.hide_render = True; like.hide_viewport = True
    y0, y1, xf, xb, zb, zt = 2.1, 6.5, 8.70, 9.45, 0.18, 2.08
    frame = _mat("TOON_fridge_frame", (0.16, 0.17, 0.19)); steel = _mat("TOON_co_steel", (0.74, 0.76, 0.78))
    shelfm = _mat("TOON_fridge_shelf", (0.85, 0.86, 0.87)); strip = _mat("TOON_fridge_strip", (0.95, 0.94, 0.9))
    tag = _mat("TOON_fridge_tag", (0.95, 0.6, 0.25))
    def bx(name, size, loc, mat):
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x *= size[0]; v.co.y *= size[1]; v.co.z *= size[2]
        o = _mesh_obj(name, bm, like, [mat]); o.location = loc; return o
    # 몸통: 옆판 · 바닥 · 아래 걸레받이 (뒤판은 SET_fridge_inner를 옮겨 씀)
    for k, y in enumerate((y0 - 0.03, y1 + 0.03)):
        bx(f"SET_fridge2_side{k}", (xb - xf + 0.1, 0.06, zt + 0.02), ((xf + xb) / 2 + 0.05, y, (zt + 0.02) / 2), frame)
    bx("SET_fridge2_kick", (0.1, y1 - y0, zb), (xf + 0.03, (y0 + y1) / 2, zb / 2), frame)
    bx("SET_fridge2_floor", (xb - xf, y1 - y0, 0.02), ((xf + xb) / 2, (y0 + y1) / 2, zb), shelfm)
    inner = bpy.data.objects["SET_fridge_inner"]
    inner.location.x += (xb + 0.02) - inner.matrix_world.translation.x
    # 문: 세로 문틀 6개 + 위아래 가로대, 문마다 긴 손잡이(받침 둘)
    n = 5; dw = (y1 - y0) / n
    for k in range(n + 1):
        bx(f"SET_fridge2_mull{k}", (0.05, 0.05, zt - zb), (xf - 0.02, y0 + k * dw, (zt + zb) / 2), frame)
    bx("SET_fridge2_railT", (0.05, y1 - y0 + 0.05, 0.06), (xf - 0.02, (y0 + y1) / 2, zt), frame)
    bx("SET_fridge2_railB", (0.05, y1 - y0 + 0.05, 0.06), (xf - 0.02, (y0 + y1) / 2, zb + 0.02), frame)
    for k in range(n):
        hy = y0 + k * dw + dw - 0.09
        bx(f"SET_fridge_handle_{k}", (0.025, 0.025, 1.0), (xf - 0.085, hy, 1.15), steel)
        for j, z in enumerate((0.7, 1.6)):
            bx(f"SET_fridge2_hstub{k}{j}", (0.06, 0.02, 0.02), (xf - 0.055, hy, z), steel)
    # 선반 5단 + 가격 띠
    levels = [0.25, 0.6, 0.95, 1.3, 1.65]
    for i, z in enumerate(levels):
        for k in range(n):
            ys = y0 + k * dw
            bx(f"SET_fridge_shelf_{i}{k}", (xb - xf - 0.06, dw - 0.06, 0.015), ((xf + xb) / 2 + 0.01, ys + dw / 2, z), shelfm)
            bx(f"SET_fridge2_strip{i}{k}", (0.006, dw - 0.06, 0.03), (xf + 0.035, ys + dw / 2, z - 0.005), strip)
            for t in range(3):
                bx(f"SET_fridge2_tag{i}{k}{t}", (0.004, 0.06, 0.022), (xf + 0.03, ys + 0.15 + t * 0.27, z - 0.005), tag)
    # 음료
    kinds = {"navy": (_can_unit, _mat("TOON_drink_navy", (0.15, 0.2, 0.31)), 0.072),
             "silver": (_can_unit, _mat("TOON_drink_silver", (0.7, 0.72, 0.75)), 0.072),
             "red": (_can_unit, _mat("TOON_drink_red", (0.76, 0.23, 0.18)), 0.072),
             "bottle": (_bottle_unit, _mat("TOON_drink_bottle", (0.9, 0.92, 0.93)), 0.075)}
    plan = [["bottle", "bottle", "silver", "bottle", "bottle"], ["navy", "red", "navy", "silver", "navy"],
            ["silver", "navy", "red", "navy", "red"], ["navy", "silver", "CAT", "red", "silver"], ["bottle", "navy", "bottle", "navy", "bottle"]]
    cat_me = bpy.data.meshes.get("PKG_can"); ncat = 0
    for i, z in enumerate(levels):
        for k in range(n):
            ys = y0 + k * dw; kind = plan[i][k]
            if kind == "CAT" and cat_me:
                for d in range(3):
                    for j in range(int((dw - 0.1) / 0.072)):
                        o = bpy.data.objects.new(f"PROP_can_cat{ncat:03d}", cat_me); _link(o, like); ncat += 1
                        o.location = (xf + 0.13 + d * 0.075, ys + 0.08 + j * 0.072, z + 0.0075 + 0.061)
                        o.rotation_euler = (math.radians(90), 0, math.radians(-90))     # 캔 축 +y → 위, 앞면(+z) → 통로(-x)
                continue
            fn, m, step = kinds[kind]
            pos = [Vector((xf + 0.13 + d * step, ys + 0.08 + j * step, z + 0.0075)) for d in range(4) for j in range(int((dw - 0.1) / step))]
            me = _row_mesh(f"PROP_fdrink_{i}{k}", fn, pos, [m])
            _link(bpy.data.objects.new(f"PROP_fdrink_{i}{k}", me), like)
    return ncat


def booth_fix():
    """시식대 (M09 · M11 · M19~M22): 직원이 카메라를 정면으로 봐 얼굴이 그려질 위험 → 뒤쪽 냄비 선반 쪽으로 몸을 돌려 옆 · 뒷모습만 보이게.
    테이블 끝의 흰 판(PROP_booth_board)이 무엇인지 모름 → 작은 이젤 안내판: 크림색 판 + 주황 띠 + 김 나는 라면 그릇 그림(입체, 글자 없음)."""
    s = bpy.data.objects["CHR_staff_sample"]
    s.rotation_euler.z = math.radians(165)            # face_deg -15 (+y에서 +x로 15도): 카메라(남동쪽)에서 등 · 왼쪽 옆이 보임
    b = bpy.data.objects["PROP_booth_board"]
    if b.get("easel"):
        return "done"
    c = b.matrix_world.translation.copy(); like = b
    b.hide_render = True; b.hide_viewport = True; b["easel"] = 1
    cream = _mat("TOON_easel_board", (0.95, 0.92, 0.85)); band = _mat("TOON_easel_band", (0.95, 0.6, 0.25))
    ink = _mat("TOON_easel_ink", (0.1, 0.11, 0.14)); soup = _mat("TOON_easel_soup", (0.78, 0.33, 0.18)); wood = _mat("TOON_easel_wood", (0.55, 0.38, 0.22))
    def slab(name, size, loc, mat, rot=(0, 0, 0)):
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x *= size[0]; v.co.y *= size[1]; v.co.z *= size[2]
        o = _mesh_obj(name, bm, like, [mat]); o.location = loc; o.rotation_euler = rot; return o
    base_z = 0.94; tilt = math.radians(-12)            # 손님(-y) 쪽으로 살짝 뒤로 기운 판
    p0 = Vector((c.x, c.y, base_z))
    for k, dx in enumerate((-0.13, 0.13)):              # 이젤 다리
        slab(f"PROP_booth_easel_leg{k}", (0.015, 0.015, 0.42), p0 + Vector((dx, 0.04, 0.2)), wood, (tilt, 0, 0))
    slab("PROP_booth_easel_board", (0.3, 0.015, 0.36), p0 + Vector((0, 0.0, 0.24)), cream, (tilt, 0, 0))
    slab("PROP_booth_easel_band", (0.3, 0.017, 0.06), p0 + Vector((0, -0.006, 0.38)), band, (tilt, 0, 0))
    # 그림: 그릇(반원) + 국물 + 김 세 줄, 판 앞면(-y)에 1cm 튀어나옴
    rot = Matrix.Rotation(tilt, 4, "X")
    def decal(name, pts, mat, dz=0.0, d=0.01):
        bm = bmesh.new()
        f = [bm.verts.new(p0 + rot @ Vector((x, -0.0075 - d, 0.24 + z + dz))) for x, z in pts]
        bk = [bm.verts.new(p0 + rot @ Vector((x, -0.0075, 0.24 + z + dz))) for x, z in pts]
        bm.faces.new(f); bm.faces.new(bk[::-1])
        for i in range(len(pts)):
            j = (i + 1) % len(pts); bm.faces.new((f[i], f[j], bk[j], bk[i]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        return _mesh_obj(name, bm, like, [mat])
    bowl = [(0.09 * math.cos(t), -0.03 - 0.07 * math.sin(t)) for t in [math.pi * k / 14 for k in range(15)]]
    decal("PROP_booth_easel_bowl", bowl, ink)
    decal("PROP_booth_easel_soup", [(0.085 * math.cos(t), -0.03 + 0.014 * math.sin(t)) for t in [math.tau * k / 20 for k in range(20)]], soup, d=0.013)
    for k, x in enumerate((-0.04, 0.0, 0.04)):
        pts = [(x + 0.008 * math.sin(i * 1.4), 0.0 + i * 0.016) for i in range(6)]
        decal(f"PROP_booth_easel_steam{k}", [(px - 0.004, pz) for px, pz in pts] + [(px + 0.004, pz) for px, pz in pts[::-1]], ink, d=0.008)
    return c[:]


def camp_goods():
    """캠핑 용품 매대 (M11): 랜턴(PROP_camp_lantern)이 검은 상자 + 주황 창이라 '휴대폰'처럼 보였음 →
    캠핑 랜턴: 넓은 받침 + 유리 갓(밝은 원통) + 위 뚜껑 + 고리 손잡이. 마시멜로 봉지(PROP_camp_mallow)는 부푼 베개 봉지 + 앞 창에 흰 마시멜로."""
    lan = [o for o in bpy.data.objects if o.name.startswith("PROP_camp_lantern") and o.type == "MESH"]
    if lan and not lan[0].data.get("v2"):
        dark = _mat("TOON_lantern_body", (0.12, 0.13, 0.15)); glass = _mat("EMIT_lantern_glass", (1.0, 0.85, 0.55), emit=((1.0, 0.8, 0.5), 2.0))
        bm = bmesh.new()
        def cyl(r1, r2, h, z, mi, seg=16):
            res = bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r1, radius2=r2, depth=h)
            bmesh.ops.translate(bm, verts=res["verts"], vec=(0, 0, z + h / 2))
            for f in {f for v in res["verts"] for f in v.link_faces}: f.material_index = mi
        cyl(0.05, 0.045, 0.04, 0.0, 0)          # 받침
        cyl(0.035, 0.035, 0.1, 0.04, 1)         # 유리 갓
        cyl(0.045, 0.02, 0.035, 0.14, 0)        # 뚜껑
        res = bmesh.ops.create_circle(bm, cap_ends=False, segments=16, radius=0.04)   # 고리 손잡이 (반원 철사)
        vs = [v for v in res["verts"] if v.co.y >= -1e-6]
        bmesh.ops.delete(bm, geom=[v for v in res["verts"] if v.co.y < -1e-6], context="VERTS")
        for v in vs:
            v.co = Vector((v.co.x, 0.0, 0.175 + v.co.y))
        bmesh.ops.extrude_edge_only(bm, edges=[e for e in bm.edges if all(v in vs for v in e.verts)])
        me = bpy.data.meshes.new("PROP_camp_lantern_v2"); bm.to_mesh(me); bm.free()
        me.materials.append(dark); me.materials.append(glass); me["v2"] = 1
        for o in lan:
            old = o.data; o.data = me
            o.location.z += (old.vertices and min(v.co.z for v in old.vertices) or 0) * o.scale.z
    mal = [o for o in bpy.data.objects if o.name.startswith("PROP_camp_mallow") and not o.name.startswith("PROP_camp_mallowlabel") and o.type == "MESH"]
    if mal and not mal[0].data.get("v2"):
        bagm = _mat("TOON_mallow_bag", (0.9, 0.55, 0.7)); white = _mat("TOON_mallow_white", (0.97, 0.96, 0.94))
        old = mal[0].data
        xs = [v.co.x for v in old.vertices]; ys = [v.co.y for v in old.vertices]; zs = [v.co.z for v in old.vertices]
        W, D, H = max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs); cz = (max(zs) + min(zs)) / 2
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=0.5)
        for v in bm.verts:
            v.co.x *= W; v.co.y *= D; v.co.z = cz + v.co.z * H * 0.92
            v.co.x *= 1.0 - 0.15 * abs(v.co.z - cz) / (H / 2 + 1e-6)
        for f in bm.faces: f.material_index = 0
        crimp = bmesh.ops.create_cube(bm, size=1.0)                    # 위 접힌 부분
        for v in crimp["verts"]:
            v.co = Vector((v.co.x * W * 0.3, v.co.y * D * 1.02, cz + H * 0.47 + v.co.z * H * 0.08))
        win_axis = 0 if W < D else 1                                    # 앞면 = 얇은 쪽 방향
        for k in range(5):                                              # 앞 창 속 마시멜로
            r = bmesh.ops.create_cube(bm, size=1.0)
            for v in r["verts"]:
                v.co *= 0.028
                off = Vector((0, 0, cz - 0.02 + (k // 3) * 0.035))
                if win_axis == 0:
                    off.x = -W * 0.5 - 0.004; off.y = (k % 3 - 1) * 0.035
                else:
                    off.y = -D * 0.5 - 0.004; off.x = (k % 3 - 1) * 0.035
                v.co += off
            for f in {f for v in r["verts"] for f in v.link_faces}: f.material_index = 1
        me = bpy.data.meshes.new("PROP_camp_mallow_v2"); bm.to_mesh(me); bm.free()
        me.materials.append(bagm); me.materials.append(white); me["v2"] = 1
        for p in me.polygons: p.use_smooth = True
        for o in mal:
            o.data = me
    return len(lan), len(mal)


def escalator():
    """SET_escalator가 높이 4m 검은 상자 하나라 '알 수 없는 검은 판'으로 보였음 →
    같은 자리에 오르는 에스컬레이터: 아래 발판 → 기울어진 계단 띠 → 위 발판, 양옆 유리 난간 + 검은 손잡이, 옆 몸통은 밝은 회색 판."""
    old = bpy.data.objects["SET_escalator"]
    if old.get("rebuilt"):
        return "done"
    b = [old.matrix_world @ Vector(v) for v in old.bound_box]
    x0, x1 = min(p.x for p in b), max(p.x for p in b); y0, y1 = min(p.y for p in b), max(p.y for p in b); H = max(p.z for p in b)
    for o in [o for o in bpy.data.objects if o.name.startswith("SET_esc_")]:
        bpy.data.objects.remove(o, do_unlink=True)
    side = _mat("TOON_esc_side", (0.78, 0.79, 0.8)); step = _mat("TOON_esc_step", (0.35, 0.36, 0.38))
    glass = _mat("TOON_esc_glass", (0.75, 0.84, 0.88)); rail = _mat("TOON_esc_rail", (0.07, 0.07, 0.08))
    land = 1.2; run0, run1 = y0 + land, y1 - land       # 아래 · 위 평평한 구간
    W = x1 - x0; cx = (x0 + x1) / 2
    def slab(name, pts_yz, xa, xb, mat):
        bm = bmesh.new()
        L = [bm.verts.new((xa, y, z)) for y, z in pts_yz]; R = [bm.verts.new((xb, y, z)) for y, z in pts_yz]
        bm.faces.new(L[::-1]); bm.faces.new(R)
        n = len(pts_yz)
        for i in range(n):
            j = (i + 1) % n; bm.faces.new((L[i], L[j], R[j], R[i]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        return _mesh_obj(name, bm, old, [mat])
    t = 0.35                                              # 몸통 두께
    body = [(y0, 0.0), (y1, 0.0), (y1, H), (run1, H), (run0, t), (y0, t)]
    slab("SET_esc_truss", body, x0 + 0.12, x1 - 0.12, side)
    # 계단: 경사 구간에 계단 단을 깎아 놓음
    nstep = int((run1 - run0) / 0.4)
    pts = [(y0, t), (run0, t)]
    for i in range(nstep):
        ya = run0 + (run1 - run0) * i / nstep; yb = run0 + (run1 - run0) * (i + 1) / nstep
        za = t + (H - t) * (i + 1) / nstep
        pts += [(ya, za), (yb, za)]
    pts += [(y1, H), (y1, H + 0.02), (y0, t + 0.02)]
    pts = [pts[0]] + [p for k, p in enumerate(pts[1:], 1) if p != pts[k - 1]]
    slab("SET_esc_steps", [(y, z + 0.005) for y, z in pts[:-2]] + [(y1, H - 0.05), (run1, H - 0.05), (run0, t - 0.05), (y0, t - 0.05)], x0 + 0.2, x1 - 0.2, step)
    # 양옆 난간: 유리 판 (높이 0.9) + 위 검은 손잡이 띠
    for k, xs in enumerate((x0 + 0.08, x1 - 0.08)):
        g = [(y0 + 0.2, t), (run0, t), (run1, H), (y1 - 0.2, H), (y1 - 0.2, H + 0.9), (run1, H + 0.9), (run0, t + 0.9), (y0 + 0.2, t + 0.9)]
        slab(f"SET_esc_glass{k}", g, xs - 0.01, xs + 0.01, glass)
        r = [(y0 + 0.15, t + 0.88), (run0, t + 0.88), (run1, H + 0.88), (y1 - 0.15, H + 0.88), (y1 - 0.15, H + 0.98), (run1, H + 0.98), (run0, t + 0.98), (y0 + 0.15, t + 0.98)]
        slab(f"SET_esc_rail{k}", r, xs - 0.05, xs + 0.05, rail)
    slab("SET_esc_plate", [(y0 - 0.3, 0.0), (y0 + 0.2, 0.0), (y0 + 0.2, 0.02), (y0 - 0.3, 0.02)], x0, x1, _mat("TOON_esc_plate", (0.6, 0.6, 0.62)))
    old.hide_render = True; old.hide_viewport = True; old["rebuilt"] = 1
    return (x0, x1, y0, y1, H)


def checkout_detail():
    """계산대 4줄(SET_co_1~4)이 '긴 상자 + 기둥'으로만 읽혔음 (참고 사진 Art/Renders/keyframes/mart/마트계산대.jpeg) →
    줄마다: 컨베이어 양옆 은색 난간, 계산원 쪽 계산기(POS)와 돈통, 줄 입구 쪽 작은 껌 · 사탕 진열대(손님 쪽을 봄),
    끝 포장대의 비닐봉투 걸이, 기둥 위 표시등을 큰 라이트박스로. 카메라도 손님 통로로 옮김 (mart_cuts.json K1-1~K3-1)."""
    steel = _mat("TOON_co_steel", (0.74, 0.76, 0.78)); dark = _mat("TOON_co_dark", (0.16, 0.17, 0.19))
    rackm = _mat("TOON_co_rack", (0.86, 0.85, 0.82))
    goods = [_mat(f"TOON_co_good{k}", c) for k, c in enumerate(((0.95, 0.65, 0.35), (0.76, 0.23, 0.18), (0.48, 0.61, 0.43), (0.15, 0.2, 0.31)))]
    light = bpy.data.materials.get("EMIT_lane") or _mat("EMIT_lane", (1, 0.9, 0.6))
    for o in [o for o in bpy.data.objects if o.name.startswith("SET_cox_")]:
        bpy.data.objects.remove(o, do_unlink=True)
    n = 0
    def bx(name, size, loc, mat, like, bevel=0.0):
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x *= size[0]; v.co.y *= size[1]; v.co.z *= size[2]
        o = _mesh_obj(name, bm, like, [mat]); o.location = loc
        if bevel:
            b = o.modifiers.new("b", "BEVEL"); b.width = bevel; b.segments = 2
        return o
    for i in range(1, 5):
        body = bpy.data.objects.get(f"SET_co_{i}_body")
        if body is None:
            continue
        b = [body.matrix_world @ Vector(v) for v in body.bound_box]
        x0, x1 = min(p.x for p in b), max(p.x for p in b); y0, y1 = min(p.y for p in b), max(p.y for p in b)
        cx = (x0 + x1) / 2; top = 0.88; p = f"SET_cox_{i}_"
        belt = bpy.data.objects[f"SET_co_{i}_belt"]; bb_ = [belt.matrix_world @ Vector(v) for v in belt.bound_box]
        bx0, bx1 = min(q.x for q in bb_), max(q.x for q in bb_); by0, by1 = min(q.y for q in bb_), max(q.y for q in bb_)
        for k, x in enumerate((bx0 - 0.015, bx1 + 0.015)):                     # 컨베이어 난간
            bx(p + f"rail{k}", (0.025, by1 - by0, 0.04), (x, (by0 + by1) / 2, top + 0.02), steel, body)
        bx(p + "pos", (0.34, 0.28, 0.1), (x1 - 0.2, -12.55, top + 0.05), dark, body, 0.01)          # 계산기 · 돈통
        bx(p + "keys", (0.26, 0.14, 0.02), (x1 - 0.2, -12.5, top + 0.11), _mat("TOON_co_key", (0.55, 0.56, 0.58)), body, 0.004)
        # 줄 입구(계산대 머리, 북쪽)에 붙은 작은 껌 · 사탕 진열대. 손님 통로를 막지 않게 계산대 폭 안에.
        rx = cx - 0.08; ry = y1 + 0.16
        bx(p + "rack", (0.5, 0.3, 1.1), (rx, ry, 0.55), rackm, body, 0.01)
        for s in range(4):
            z = 0.28 + s * 0.24
            bx(p + f"rshelf{s}", (0.48, 0.06, 0.015), (rx, ry + 0.16, z), rackm, body)
            for g in range(5):
                bx(p + f"rg{s}{g}", (0.07, 0.04, 0.1 + 0.02 * ((g + s) % 3)), (rx - 0.19 + g * 0.095, ry + 0.155, z + 0.06 + 0.01 * ((g + s) % 3)), goods[(g + s + i) % 4], body, 0.006)
        # 포장대 끝 비닐봉투 걸이 (세운 막대 + 둥근 봉투 뭉치)
        bx(p + "bagpole", (0.03, 0.03, 0.45), (cx, y0 + 0.12, top + 0.22), steel, body)
        bx(p + "bagroll", (0.3, 0.06, 0.2), (cx, y0 + 0.12, top + 0.32), _mat("TOON_co_bag", (0.93, 0.93, 0.9)), body, 0.03)
        # 기둥 위 표시등: 큰 라이트박스 (글자 없음)
        lamp = bpy.data.objects.get(f"SET_co_{i}_lamp")
        if lamp:
            lp = lamp.matrix_world.translation.copy(); lamp.hide_render = True
            bx(p + "signbox", (0.5, 0.14, 0.34), (lp.x, lp.y, lp.z + 0.05), dark, body, 0.01)
            bx(p + "signface", (0.44, 0.15, 0.27), (lp.x, lp.y, lp.z + 0.05), light, body)
        n += 1
    return n


# ---------------------------------------------------------------- 차 안: 무릎 위 장바구니

def _limb(name, a, b, ra, rb, like, mat, seg=12):
    """a→b를 잇는 원뿔대(양 끝 반지름 ra, rb) + 끝을 덮는 납작한 구."""
    bm = bmesh.new()
    d = (b - a); L = d.length
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=ra, radius2=rb, depth=L)
    q = d.to_track_quat("Z", "Y")
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=q.to_matrix())
    bmesh.ops.translate(bm, verts=bm.verts, vec=(a + b) / 2)
    o = _mesh_obj(name, bm, like, [mat])
    for p in o.data.polygons: p.use_smooth = True
    return o


def car_lap():
    """조수석에 앉은 내 다리: 예전 다리(CAR_knee_*)는 좌석 속에 묻혀 봉지 아래 작은 막대 두 개로만 보였음.
    좌석 위 허벅지(청바지, 지름 16cm) → 무릎 → 바닥까지 정강이 + 운동화, 장바구니는 허벅지 위에 얹힘."""
    like = bpy.data.objects.get("CAR_knee_l") or bpy.data.objects["CAR_leg_thigh_l"]
    jeans = like.data.materials[0]; shoe = _mat("TOON_sneaker", (0.85, 0.84, 0.8))
    tmp = bpy.data.objects.new("_tmp_leg", None); _link(tmp, like)
    _kill("CAR_knee_"); _kill("CAR_leg_")
    cx = 30.0; seat_top = 0.54
    for s, sx in (("l", -0.105), ("r", 0.105)):
        hip = Vector((cx + sx, -30.33, seat_top + 0.075)); knee = Vector((cx + sx * 1.05, -29.84, seat_top + 0.1))
        ankle = Vector((cx + sx * 1.1, -29.7, 0.3))
        _limb(f"CAR_leg_thigh_{s}", hip, knee, 0.085, 0.065, tmp, jeans)
        _limb(f"CAR_leg_knee_{s}", knee + Vector((0, -0.01, 0)), knee + Vector((0, 0.035, -0.02)), 0.064, 0.058, tmp, jeans)
        _limb(f"CAR_leg_shin_{s}", knee + Vector((0, 0.02, -0.03)), ankle, 0.058, 0.045, tmp, jeans)
        f = _bbox(f"CAR_leg_shoe_{s}", (0.1, 0.26, 0.09), (ankle.x, ankle.y + 0.07, 0.275), shoe, tmp, None, bevel=0.03)
    bpy.data.objects.remove(tmp)
    return car_bag(Vector((cx, -29.82, seat_top + 0.165)))


def car_bag(base):
    """무릎 위 장바구니: 둥근 통 + 원판 두 개라 얼굴처럼 읽혔음 →
    위가 열린 천 장바구니(사다리꼴) + 고리 손잡이 두 개 + 위로 비어져 나온 상추 다발과 고기 팩. base = 바닥 가운데."""
    like = bpy.data.objects["CAR_bag"]
    canvas = like.data.materials[0]; leaf = _mat("TOON_cleaf", (0.42, 0.6, 0.32))
    tray = _mat("PKG_tray_w", (0.93, 0.92, 0.9)); meat = _mat("TOON_cmeat", (0.85, 0.47, 0.42))
    tmp = bpy.data.objects.new("_tmp_bag", None); _link(tmp, like)
    hidden = like.hide_render
    _kill("CAR_bag")
    # 몸통: 바닥 34x18, 입구 38x21, 높이 26, 윗면 없음
    bm = bmesh.new(); H = 0.26
    bot = [bm.verts.new((x, y, 0)) for x, y in ((-0.17, -0.09), (0.17, -0.09), (0.17, 0.09), (-0.17, 0.09))]
    top = [bm.verts.new((x, y, H)) for x, y in ((-0.19, -0.105), (0.19, -0.105), (0.19, 0.105), (-0.19, 0.105))]
    bm.faces.new(bot[::-1])
    for i in range(4):
        j = (i + 1) % 4; bm.faces.new((bot[i], bot[j], top[j], top[i]))
    body = _mesh_obj("CAR_bag", bm, tmp, [canvas]); body.location = base
    s = body.modifiers.new("wall", "SOLIDIFY"); s.thickness = 0.006
    b = body.modifiers.new("soft", "BEVEL"); b.width = 0.02; b.segments = 2
    # 손잡이: 앞 · 뒤 입구에서 위로 둥글게 (지름 2cm 띠)
    for k, y in enumerate((-0.1, 0.1)):
        cu = bpy.data.curves.new(f"CAR_bag_handle_{k}", "CURVE"); cu.dimensions = "3D"
        cu.bevel_depth = 0.009; cu.bevel_resolution = 2
        sp = cu.splines.new("POLY"); pts = [Vector((math.cos(t) * 0.09, y, H + math.sin(t) * 0.13)) for t in [math.pi * i / 12 for i in range(13)]]
        sp.points.add(len(pts) - 1)
        for p, q in zip(sp.points, pts):
            p.co = (*(base + q), 1)
        o = _link(bpy.data.objects.new(f"CAR_bag_handle_{k}", cu), tmp); cu.materials.append(canvas)
    if not bpy.data.objects.get("LGT_k32_fill"):          # 앞 유리로 드는 노을빛 (장바구니 앞면이 새까맣지 않게)
        ld = bpy.data.lights.new("LGT_k32_fill", "AREA"); ld.energy = 12; ld.size = 0.6; ld.color = (1.0, 0.72, 0.5)
        lo = bpy.data.objects.new("LGT_k32_fill", ld); _link(lo, bpy.data.objects.get("LGT_neighbor") or tmp)
        lo.location = (base.x + 0.05, base.y + 0.55, base.z + 0.45)
        lo.rotation_euler = (Vector((0, -0.55, -0.35))).to_track_quat("-Z", "Y").to_euler()
    # 상추 다발 (왼쪽 뒤): 비스듬히 선 잎 여러 장
    rnd = random.Random(3)
    for i in range(9):
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=6, radius=0.5)
        for v in bm.verts:
            v.co.x *= 0.12; v.co.y *= 0.03; v.co.z *= 0.16
        o = _mesh_obj(f"CAR_bag_leaf_{i}", bm, tmp, [leaf])
        a = i / 9 * math.tau
        o.location = base + Vector((-0.08 + 0.04 * math.cos(a), 0.02 + 0.04 * math.sin(a), H + 0.02))
        o.rotation_euler = (rnd.uniform(-0.5, 0.5), rnd.uniform(-0.4, 0.4), a)
    # 고기 팩 (오른쪽): 흰 트레이 + 분홍 고기, 비스듬히 기대어 반쯤 나옴
    pk = _bbox("CAR_bag_pack", (0.16, 0.03, 0.22), base + Vector((0.09, -0.02, H - 0.02)), tray, tmp, None, bevel=0.008)
    pk.rotation_euler = (0.35, -0.2, 0.1)
    mt = _bbox("CAR_bag_pack_meat", (0.13, 0.012, 0.18), Vector((0, -0.02, 0)), meat, tmp, pk, bevel=0.004)
    for o in [o for o in bpy.data.objects if o.name.startswith("CAR_bag")]:
        o.hide_render = hidden
    bpy.data.objects.remove(tmp)
    return base[:]


# ---------------------------------------------------------------- 차 사이드미러

def car_mirror():
    """창밖 왼쪽의 흰 공(CARV_mirror) → 차 바깥으로 뻗은 하우징(차체색) + 뒤를 보는 거울면 + 문에 붙는 받침.
    차 앞 = +y, 오른쪽 문 바깥 = +x."""
    old = bpy.data.objects["CARV_mirror"]
    if old.get("rebuilt"):
        return "done"
    c = old.matrix_world.translation.copy()
    door = bpy.data.objects["CARV_door"]
    dx = max((door.matrix_world @ Vector(v)).x for v in door.bound_box)   # 문 바깥면
    c.x = dx + 0.07                                    # 하우징 가운데 = 문에서 16cm 바깥 (아래에서 +0.09)
    trim = old.data.materials[0]; glass = _mat("TOON_mirror_glass", (0.62, 0.7, 0.78))
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 0.2; v.co.y *= 0.085; v.co.z *= 0.13
        if v.co.y > 0:            # 앞쪽은 조금 좁게 (물방울 하우징)
            v.co.z *= 0.8; v.co.x *= 0.92
    bm.to_mesh(old.data); bm.free()
    old.location = (c.x + 0.09, c.y, c.z); old.rotation_euler = (0, 0, 0); old.scale = (1, 1, 1)
    b = old.modifiers.new("bevel", "BEVEL"); b.width = 0.025; b.segments = 3
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 0.17; v.co.y *= 0.006; v.co.z *= 0.1
    g = _mesh_obj("CARV_mirror_glass", bm, old, [glass]); g.location = (c.x + 0.09, c.y - 0.045, c.z)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 0.06; v.co.y *= 0.05; v.co.z *= 0.035
    a = _mesh_obj("CARV_mirror_arm", bm, old, [trim]); a.location = (c.x - 0.03, c.y + 0.01, c.z - 0.04)
    old["rebuilt"] = 1
    return c[:]


# ---------------------------------------------------------------- 배낭

def _bbox(name, size, loc, mat, like, parent, bevel=0.02, seg=3, taper=1.0):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= size[0]; v.co.y *= size[1]; v.co.z *= size[2]
        if v.co.z > 0:
            v.co.x *= taper
    o = _mesh_obj(name, bm, like, [mat]); o.parent = parent; o.location = loc
    if bevel:
        b = o.modifiers.new("bevel", "BEVEL"); b.width = bevel; b.segments = seg; b.limit_method = "ANGLE"
    return o


def backpack():
    """배낭 (PROP_bp 아래): 공을 쌓은 달걀 모양이었음 → 각진 몸통 + 덮개 + 앞주머니 · 버클 + 옆 물병 주머니 + 뒤 어깨끈 + 손잡이."""
    root = bpy.data.objects["PROP_bp"]; like = bpy.data.objects["PROP_bp_body"]
    tmp = bpy.data.objects.new("_tmp_bp", None); _link(tmp, like)
    for c in list(root.children):
        me = c.data; bpy.data.objects.remove(c, do_unlink=True)
        if me and me.users == 0: bpy.data.meshes.remove(me)
    body = _mat("TOON_backpack", (0.3, 0.36, 0.28)); dark = _mat("TOON_cdark", (0.12, 0.12, 0.13))
    _bbox("PROP_bp_body", (0.32, 0.18, 0.44), (0, 0, 0.23), body, tmp, root, bevel=0.045, taper=0.9)
    _bbox("PROP_bp_top", (0.3, 0.2, 0.06), (0, -0.005, 0.46), body, tmp, root, bevel=0.025)
    _bbox("PROP_bp_flap", (0.25, 0.015, 0.15), (0, -0.098, 0.39), body, tmp, root, bevel=0.006)
    for k, x in enumerate((-0.07, 0.07)):
        _bbox(f"PROP_bp_buckle{k}", (0.035, 0.012, 0.03), (x, -0.108, 0.32), dark, tmp, root, bevel=0.003)
    _bbox("PROP_bp_pocket", (0.24, 0.06, 0.17), (0, -0.115, 0.13), body, tmp, root, bevel=0.03)
    _bbox("PROP_bp_zip", (0.2, 0.008, 0.008), (0, -0.147, 0.205), dark, tmp, root, bevel=0)
    for k, x in enumerate((-0.175, 0.175)):
        _bbox(f"PROP_bp_side{k}", (0.04, 0.12, 0.14), (x, 0, 0.09), body, tmp, root, bevel=0.012)
        _bbox(f"PROP_bp_strap{k}", (0.05, 0.022, 0.38), (x * 0.47, 0.1, 0.25), dark, tmp, root, bevel=0.006)
    _bbox("PROP_bp_handle", (0.08, 0.015, 0.035), (0, 0.04, 0.505), dark, tmp, root, bevel=0.005)
    bpy.data.objects.remove(tmp)
    return len(root.children)


# ---------------------------------------------------------------- 캠핑장 입구 표지판

def _prism(name, pts2d, depth, like, mat, origin, plane="XZ"):
    """2D 윤곽(가로, 세로)을 depth만큼 앞(-Y)으로 돌출한 판. origin = 뒷면 위치."""
    bm = bmesh.new()
    back = [bm.verts.new((origin[0] + x, origin[1], origin[2] + z)) for x, z in pts2d]
    front = [bm.verts.new((origin[0] + x, origin[1] - depth, origin[2] + z)) for x, z in pts2d]
    bm.faces.new(back); bm.faces.new(front[::-1])
    n = len(pts2d)
    for i in range(n):
        j = (i + 1) % n; bm.faces.new((back[i], back[j], front[j], front[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return _mesh_obj(name, bm, like, [mat])


def gate_sign():
    """입구 표지판: 판에 '줄 세 개 + 세모'만 있어 무슨 표지인지 몰랐음 →
    나무 판자 세 장 + 작은 박공지붕 + 둥근 통나무 기둥, 앞면에 텐트 · 소나무 · 모닥불 그림과 들어가는 방향 화살표 (모두 입체, 글자 없음)."""
    sc = bpy.context.scene
    old = bpy.data.objects.get("SET_gate_board")
    if old:                                            # 처음: 옛 판의 자리 · 너비를 장면에 적어 둔다
        sc["gate_sign"] = [*old.matrix_world.translation, old.dimensions.x]
    else:                                              # 두 번째부터: 적어 둔 값과 판자 하나를 기준으로
        old = bpy.data.objects["SET_gate_plank0"]
    c = Vector(sc["gate_sign"][:3]); W = sc["gate_sign"][3]
    like = old
    tmp = bpy.data.objects.new("_tmp_gate", None); _link(tmp, like)
    for n in ("SET_gate_board", "SET_gate_icon", "SET_gate_line0", "SET_gate_line1", "SET_gate_line2"):
        o = bpy.data.objects.get(n)
        if o: bpy.data.objects.remove(o, do_unlink=True)
    _kill("SET_gate_plank"); _kill("SET_gate_roof"); _kill("SET_gate_pic")
    wood = _mat("TOON_signboard", (0.45, 0.3, 0.18)); dark = _mat("TOON_gate_dark", (0.24, 0.16, 0.1))
    cream = _mat("TOON_coff", (0.92, 0.88, 0.78))
    yb = c.y + 0.025                                   # 판 뒷면
    for i, (zc, inset) in enumerate(((c.z + 0.2, 0.0), (c.z, 0.03), (c.z - 0.2, 0.01))):
        h = 0.18; w = W - inset
        _prism(f"SET_gate_plank{i}", [(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)], 0.05, tmp, wood, (c.x, yb, zc))
    # 박공지붕 (판 위 15cm, 양쪽으로 10cm 더 넓게)
    zr = c.z + 0.33; half = W / 2 + 0.12
    _prism("SET_gate_roof", [(-half, 0), (half, 0), (half - 0.05, 0.04), (0.0, 0.2), (-half + 0.05, 0.04)], 0.16, tmp, dark, (c.x, yb + 0.05, zr))
    # 그림 (앞면에서 1.5cm 튀어나옴)
    yf = yb - 0.05
    def pic(name, pts, ox, oz, mat=cream):
        return _prism(f"SET_gate_pic_{name}", pts, 0.015, tmp, mat, (c.x + ox, yf, c.z + oz))
    pic("tent", [(-0.2, -0.17), (0.2, -0.17), (0.0, 0.17)], -0.38, 0.0)
    pic("tentdoor", [(-0.06, -0.17), (0.06, -0.17), (0.0, 0.0)], -0.38, 0.0, dark)
    for k, (w2, z2) in enumerate(((0.13, -0.05), (0.1, 0.05), (0.07, 0.14))):
        pic(f"tree{k}", [(-w2, z2 - 0.08), (w2, z2 - 0.08), (0.0, z2 + 0.06)], -0.05, 0.0)
    pic("trunk", [(-0.015, -0.19), (0.015, -0.19), (0.015, -0.13), (-0.015, -0.13)], -0.05, 0.0)
    pic("fire", [(-0.055, -0.14), (0.055, -0.14), (0.075, -0.09), (0.07, -0.03), (0.045, 0.03), (0.012, 0.12),
                 (-0.015, 0.05), (-0.045, 0.01), (-0.075, -0.07)], 0.18, 0.0)          # 끝이 하나인 불꽃
    pic("log0", [(-0.1, -0.2), (0.08, -0.15), (0.075, -0.13), (-0.105, -0.18)], 0.18, 0.0)   # 엇갈린 장작 두 개
    pic("log1", [(-0.08, -0.15), (0.1, -0.2), (0.105, -0.18), (-0.075, -0.13)], 0.18, 0.0)
    pic("arrow", [(-0.12, -0.03), (0.04, -0.03), (0.04, -0.08), (0.13, 0.0), (0.04, 0.08), (0.04, 0.03), (-0.12, 0.03)], 0.45, 0.0)
    # 둥근 통나무 기둥 (네모 기둥 대신)
    for pn in ("SET_gate_post-5", "SET_gate_post5"):
        p = bpy.data.objects.get(pn)
        if p and not p.get("round"):
            pl = p.matrix_world.translation.copy(); h = p.dimensions.z
            me = p.data; bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=0.065, radius2=0.06, depth=h)
            bm.to_mesh(me); bm.free(); p["round"] = 1
    # 등: 지붕을 뚫고 있었음 → 오른쪽 기둥 바깥 처마 밑에 매달기 (빛 LGT_gate도 같이)
    lamp, arm, lgt = (bpy.data.objects.get(n) for n in ("SET_gate_lamp", "SET_gate_lamp_arm", "LGT_gate"))
    if lamp and not lamp.get("moved"):
        d = Vector((c.x + W / 2 + 0.2, c.y, c.z + 0.24)) - lamp.location
        lamp.location += d
        if lgt: lgt.location += d
        arm.location = (c.x + W / 2 + 0.1, c.y, c.z + 0.33); arm.rotation_euler = (0, 0, math.pi / 2)
        lamp["moved"] = 1
    bpy.data.objects.remove(tmp)
    return c[:]


# ---------------------------------------------------------------- 도끼

def axe(view_from=(0.0, 0.0), angle=38):
    """장작 받침(PROP_stump) 위에 날이 박힌 도끼. 넓은 날 면이 view_from(카메라 자리) 쪽을 보게 돌려 윤곽이 도끼로 읽히게.
    날 = 넓게 퍼지는 쐐기(어두운 쇠 + 밝은 날끝), 자루 = 60cm 나무, 끝에 손잡이 혹."""
    stump = bpy.data.objects["PROP_stump"]; top = bpy.data.objects["PROP_stump_top"]
    like = bpy.data.objects["PROP_axe_handle"]
    tmp = bpy.data.objects.new("_tmp_axe", None); _link(tmp, like)
    _kill("PROP_axe_")
    steel = _mat("TOON_axe_steel", (0.16, 0.17, 0.19)); edge = _mat("TOON_axe_edge", (0.78, 0.8, 0.82))
    wood = _mat("TOON_axe_wood", (0.62, 0.43, 0.24))
    root = bpy.data.objects.new("PROP_axe_root", None); _link(root, tmp)
    # 날: 로컬 XZ 평면 윤곽, 두께는 Y. 자루 축 = +X, 날은 -Z로 뻗음
    prof = [(-0.032, 0.035), (0.032, 0.035), (0.036, -0.055), (0.07, -0.165), (0.0, -0.18), (-0.075, -0.165), (-0.036, -0.055)]
    def thick(z):   # 눈(위) 1.8cm → 날끝 0.3cm
        return 0.009 if z > -0.06 else max(0.0015, 0.009 * (1 - (-0.06 - z) / 0.12))
    bm = bmesh.new()
    F = [bm.verts.new((x, -thick(z), z)) for x, z in prof]; B = [bm.verts.new((x, thick(z), z)) for x, z in prof]
    bm.faces.new(F[::-1]); bm.faces.new(B)
    n = len(prof)
    for i in range(n):
        j = (i + 1) % n; f = bm.faces.new((F[i], F[j], B[j], B[i])); f.material_index = 1 if i in (3, 4) else 0
    head = _mesh_obj("PROP_axe_head", bm, tmp, [steel, edge]); head.parent = root
    # 자루: 살짝 가늘어지는 8각 기둥 + 끝 혹
    bm = bmesh.new(); seg = 8; rings = []
    for x, r in ((-0.05, 0.016), (0.3, 0.014), (0.56, 0.015), (0.6, 0.02), (0.62, 0.012)):
        rings.append([bm.verts.new((x, r * math.cos(k / seg * math.tau), r * math.sin(k / seg * math.tau))) for k in range(seg)])
    for a, b in zip(rings, rings[1:]):
        for k in range(seg):
            bm.faces.new((a[k], a[(k + 1) % seg], b[(k + 1) % seg], b[k]))
    bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1])
    handle = _mesh_obj("PROP_axe_handle", bm, tmp, [wood]); handle.parent = root
    # 놓기: 날 면이 카메라를 보게 (자루가 시선에 수직), 자루는 angle도 들림, 날끝 3cm 박힘
    c = stump.matrix_world.translation; ztop = top.matrix_world.translation.z
    v = Vector((c.x - view_from[0], c.y - view_from[1], 0)).normalized()
    perp = Vector((v.y, -v.x, 0))                       # 시선에 수직인 가로 방향 = 자루가 뻗는 방향
    yaw = math.atan2(perp.y, perp.x)
    root.rotation_euler = (0, -math.radians(angle), yaw)
    bpy.context.view_layer.update()
    lowest = min((root.matrix_world @ Vector((x, 0, z))).z for x, z in prof)
    root.location = (c.x - perp.x * 0.05, c.y - perp.y * 0.05, ztop - 0.03 - lowest)
    bpy.data.objects.remove(tmp)
    return root.location[:]


# ---------------------------------------------------------------- 그릴 · 고기 · 집게

def _ring(o, width=0.02):
    """원판 메시를 같은 바깥 지름 · 두께의 고리로 바꾼다 (메시 원점 기준, 로컬 XY 평면)."""
    if o is None or o.get("ring"):
        return
    vs = [v.co for v in o.data.vertices]
    cx = sum(v.x for v in vs) / len(vs); cy = sum(v.y for v in vs) / len(vs)
    R = max(math.hypot(v.x - cx, v.y - cy) for v in vs)
    z0 = min(v.z for v in vs); z1 = max(v.z for v in vs)
    bm = bmesh.new(); seg = 32; rows = []
    for r in (R, R - width):
        for z in (z0, z1):
            rows.append([bm.verts.new((cx + r * math.cos(i / seg * math.tau), cy + r * math.sin(i / seg * math.tau), z)) for i in range(seg)])
    ob, ot, ib, it = rows
    for i in range(seg):
        j = (i + 1) % seg
        bm.faces.new((ob[i], ob[j], ot[j], ot[i])); bm.faces.new((it[i], it[j], ib[j], ib[i]))
        bm.faces.new((ot[i], ot[j], it[j], it[i])); bm.faces.new((ib[i], ib[j], ob[j], ob[i]))
    bm.to_mesh(o.data); bm.free(); o["ring"] = 1


def _open_top(o):
    """맨 위(로컬 z 최대)의 가로 면을 지워 통 입구를 연다."""
    if o is None or o.get("open_top"):
        return
    bm = bmesh.new(); bm.from_mesh(o.data)
    zmax = max(v.co.z for v in bm.verts)
    top = [f for f in bm.faces if all(abs(v.co.z - zmax) < 1e-4 for v in f.verts) and len(f.verts) > 4]
    bmesh.ops.delete(bm, geom=top, context="FACES_ONLY")
    bm.to_mesh(o.data); bm.free(); o["open_top"] = len(top)
    if not any(m.type == "SOLIDIFY" for m in o.modifiers):
        s = o.modifiers.new("wall", "SOLIDIFY"); s.thickness = 0.008


def grill_top():
    """석쇠가 뚜껑처럼 보이던 문제: 재받이 판을 그릇 안 깊이 내리고, 그 위에 숯 덩이를 놓아 석쇠 살 사이로 숯이 보이게."""
    hole = bpy.data.objects["PROP_grill_hole"]; coal = bpy.data.objects["PROP_grill_coal"]
    hole.location.z += (0.535 - hole.matrix_world.translation.z)
    coal.location.z += (0.548 - coal.matrix_world.translation.z)
    for o in bpy.data.objects:
        if o.name.startswith("PROP_grill_ember_"):
            o.location.z += (0.575 - o.matrix_world.translation.z)
    for o in bpy.data.objects:                      # 석쇠 살은 조금 굵게 (1cm)
        if o.name.startswith("PROP_grill_bar_") and not o.get("thick10"):
            o.scale.x *= 1.25; o.scale.z *= 1.6; o["thick10"] = 1
    for bn in ("PROP_grill_bowl", "POST_grill_bowl"):   # 그릴 통이 윗면까지 닫힌 원통이라 숯을 가렸음 → 윗면 삭제
        _open_top(bpy.data.objects.get(bn))
    for rn in ("PROP_grill_rim", "POST_grill_rim"):  # 테두리가 꽉 찬 원판이라 뚜껑처럼 보였음 → 고리로
        _ring(bpy.data.objects.get(rn))
    _kill("PROP_grill_lump_")
    cx, cy = 0.05, 1.15
    lit, dark = bpy.data.materials["EMIT_coal"], _mat("TOON_coal_dark", (0.07, 0.065, 0.06))
    rnd = random.Random(7)
    n = 0
    for i in range(70):
        r = 0.19 * math.sqrt(rnd.random()); a = rnd.random() * math.tau
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
        s = (0.03 + rnd.random() * 0.015, 0.03 + rnd.random() * 0.015, 0.022)
        bmesh.ops.scale(bm, vec=s, verts=bm.verts)
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.006, segments=1, affect="EDGES")
        o = _mesh_obj(f"PROP_grill_lump_{n:02d}", bm, coal, [lit if rnd.random() < 0.45 else dark])
        o.location = (cx + r * math.cos(a), cy + r * math.sin(a), 0.555 + rnd.random() * 0.012)
        o.rotation_euler = (rnd.uniform(-0.3, 0.3), rnd.uniform(-0.3, 0.3), rnd.random() * math.pi)
        n += 1
    return n


def _pork_strip(name, like, L=0.17, W=0.055, T=0.013, wave=0.0018, burnt=False, seed=0):
    """삼겹살 한 줄: 길게, 살코기와 비계가 길이 방향 띠로 번갈아 보이고, 비계 띠는 조금 도톰하게, 길이 방향으로 살짝 물결."""
    rnd = random.Random(seed)
    bands = [(0.0, 0.32, "m"), (0.32, 0.47, "f"), (0.47, 0.78, "m"), (0.78, 1.0, "f")]   # 폭 방향 비율
    meat = _mat("TOON_burnt") if burnt else _mat("TOON_cmeat")
    fat = _mat("TOON_char_edge") if burnt else _mat("TOON_cfat")
    bm = bmesh.new(); nx = 14
    ph = rnd.random() * math.tau
    for b0, b1, kind in bands:
        raise_ = 0.0018 if kind == "f" else 0.0
        top = []
        for i in range(nx + 1):
            u = i / nx; x = (u - 0.5) * L
            z = T + raise_ + wave * math.sin(u * math.tau * 1.3 + ph)
            row = [bm.verts.new((x, (b - 0.5) * W, z)) for b in (b0, b1)]
            top.append(row)
        bm.verts.ensure_lookup_table()
        for i in range(nx):
            f = bm.faces.new((top[i][0], top[i + 1][0], top[i + 1][1], top[i][1])); f.material_index = 0 if kind == "m" else 1
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    o = _mesh_obj(name, bm, like, [meat, fat])
    sol = o.modifiers.new("thick", "SOLIDIFY"); sol.thickness = T; sol.offset = -1
    return o


def pork():
    """그릴 위 삼겹살 4줄 (PROP_pork_*)과 탄 삼겹살 4줄 (PROP_burntpork_*)을 같은 자리에 다시 만든다.
    예전 판 모양(고기 판 + 위에 얹은 비계 판)은 지운다."""
    spots = {}
    for i in range(4):
        o = bpy.data.objects.get(f"PROP_pork_{i}")
        if o:
            spots[i] = (o.matrix_world.translation.copy(), o.matrix_world.to_euler().z)
    like = bpy.data.objects["PROP_pork_0"]
    like_b = bpy.data.objects.get("PROP_burntpork_0a") or bpy.data.objects["PROP_burntpork_0"]
    vis = {"PROP_pork_0": like.hide_render, "PROP_burntpork_0a": like_b.hide_render}
    tmp_p = bpy.data.objects.new("_tmp_p", None); _link(tmp_p, like)
    tmp_b = bpy.data.objects.new("_tmp_b", None); _link(tmp_b, like_b)
    _kill("PROP_porkfat_"); _kill("PROP_pork_"); _kill("PROP_burntpork_")
    for i, (p, rz) in spots.items():
        a = _pork_strip(f"PROP_pork_{i}", tmp_p, seed=i)
        a.location = (p.x, p.y, 0.613); a.rotation_euler = (0, 0, rz)
        a.hide_render = vis["PROP_pork_0"]
        b = _pork_strip(f"PROP_burntpork_{i}", tmp_b, burnt=True, wave=0.004, L=0.155, seed=10 + i)  # 타서 오그라듦
        b.location = (p.x, p.y, 0.613); b.rotation_euler = (0, 0, rz + 0.08)
        b.hide_render = vis["PROP_burntpork_0a"]
    bpy.data.objects.remove(tmp_p); bpy.data.objects.remove(tmp_b)
    return len(spots)


def tongs():
    """손에 든 집게 (HELD_tongs): 두 팔이 V자로 벌어지고, 손잡이 쪽 10cm는 어두운 고무, 끝은 넓은 집게 날. 길이 41cm."""
    root = bpy.data.objects["HELD_tongs"]
    keep_hidden = root.hide_render
    for c in list(root.children):
        me = c.data; bpy.data.objects.remove(c, do_unlink=True)
        if me and me.users == 0: bpy.data.meshes.remove(me)
    steel = _mat("TOON_cmetal"); grip = _mat("TOON_cdark")
    L = 0.41
    for k, side in enumerate((-1, 1)):
        bm = bmesh.new()
        pts = [(0.0, 0.004), (0.10, 0.008), (0.33, 0.022), (0.41, 0.026)]   # (길이, 가운데에서 벌어진 거리)
        widths = [0.016, 0.016, 0.016, 0.026]
        rows = []
        for (y, off), w in zip(pts, widths):
            x = side * off
            rows.append([bm.verts.new((x - w / 2, y, 0)), bm.verts.new((x + w / 2, y, 0))])
        for i in range(len(rows) - 1):
            f = bm.faces.new((rows[i][0], rows[i + 1][0], rows[i + 1][1], rows[i][1])); f.material_index = 1 if i == 0 else 0
        me = bpy.data.meshes.new(f"HELD_tongs_arm{k}"); bm.to_mesh(me); bm.free()
        me.materials.append(steel); me.materials.append(grip)
        o = bpy.data.objects.new(f"HELD_tongs_arm{k}", me); _link(o, root)
        o.parent = root; o.location = (0, 0, side * 0.004)
        sol = o.modifiers.new("thick", "SOLIDIFY"); sol.thickness = 0.004
        o.visible_shadow = False; o.hide_render = keep_hidden
    return L


# ================================================================ 캠핑 4 · 5차 생성 전 점검 (11/28)

def _lathe(name, profile, like, mats, seg=20, mat_of=None):
    """profile [(r, z), ...] 을 로컬 z축 둘레로 돌린 메시. r=0은 중심점. mat_of(i) → i번째 띠의 재질 번호."""
    bm = bmesh.new(); rings = []
    for r, z in profile:
        rings.append([bm.verts.new((0, 0, z))] if r < 1e-6 else
                     [bm.verts.new((r * math.cos(math.tau * k / seg), r * math.sin(math.tau * k / seg), z)) for k in range(seg)])
    for i, (a, b) in enumerate(zip(rings, rings[1:])):
        for k in range(seg):
            j = (k + 1) % seg
            if len(a) == 1 and len(b) == 1:
                continue
            f = (bm.faces.new((a[0], b[k], b[j])) if len(a) == 1 else
                 bm.faces.new((a[k], a[j], b[0])) if len(b) == 1 else bm.faces.new((a[k], a[j], b[j], b[k])))
            f.material_index = mat_of(i) if mat_of else 0
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return _mesh_obj(name, bm, like, mats)


def _bowl_profile(R, h, wall=0.008, foot=0.62):
    return [(0, 0), (R * foot, 0), (R, h), (R - wall, h), (R * foot - wall * 0.6, wall + 0.004), (0, wall + 0.004)]


def post_table():
    """식사 뒤 식탁 근접(E1-2 · E4-1 · E4-2): 그릇이 윗면이 막힌 통 + 납작한 조각이라 뚜껑 덮인 냄비처럼 보임 →
    식사 뒤에는 속이 빈 그릇(POST_bowl_*)으로 바꾸고 바닥에 남은 상추 잎 · 쌈장 자국 · 마늘 조각을 둠. 식사 전 그릇은 STATE_pre로.
    공 모양 휴지는 구겨진 종이 덩어리로."""
    random.seed(7)
    pre = bpy.data.collections["STATE_pre"]; like = bpy.data.objects["POST_plate_0"]
    for p in ("POST_bowl_", "POST_leaf", "POST_kimchi", "POST_garlic"):
        _kill(p)
    metal = bpy.data.materials["TOON_cmetal"]; leafm = bpy.data.materials["TOON_cleaf"]; kim = bpy.data.materials["TOON_ckimchi"]
    garm = bpy.data.objects["PROP_garlic"].data.materials[0]
    inner = {}
    for key in ("lettuce", "kimchi", "garlic"):
        src = bpy.data.objects[f"PROP_bowl_{key}"]
        for c in list(src.users_collection):          # 식사 전 그릇은 식사 전 묶음에만
            if c is not pre:
                c.objects.unlink(src)
        if pre not in src.users_collection:
            pre.objects.link(src)
        R = src.dimensions.x / 2; h = src.dimensions.z; z0 = src.location.z - h / 2
        o = _lathe(f"POST_bowl_{key}", _bowl_profile(R, h), like, [metal], seg=24)
        o.location = (src.location.x, src.location.y, z0)
        inner[key] = (src.location.x, src.location.y, z0 + 0.013, R * 0.62 - 0.01)
    # 남은 상추 잎: 물결치는 잎 두 장 (한 장은 그릇 벽에 기대 걸침)
    x, y, z, r = inner["lettuce"]
    for k, (dx, dy, rz, tilt, L) in enumerate([(-0.02, 0.01, 0.6, 0.0, 0.12), (0.055, -0.03, 2.3, 0.55, 0.10)]):
        bm = bmesh.new(); nx, ny = 7, 5; W = L * 0.7; grid = []
        for i in range(nx):
            row = []
            for j in range(ny):
                u = i / (nx - 1) - 0.5; v = j / (ny - 1) - 0.5
                w = W * (1 - (2 * u) ** 2 * 0.75)                      # 끝이 좁아지는 잎
                zz = 0.008 * math.sin(i * 1.9 + j) + 0.012 * abs(v) * 2 + random.uniform(-0.002, 0.002)   # 가장자리가 들린 주름
                row.append(bm.verts.new((u * L, v * w, zz)))
            grid.append(row)
        for i in range(nx - 1):
            for j in range(ny - 1):
                bm.faces.new((grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]))
        o = _mesh_obj(f"POST_leaf_{k}", bm, like, [leafm])
        s = o.modifiers.new("thick", "SOLIDIFY"); s.thickness = 0.004
        o.location = (x + dx, y + dy, z + 0.004 + 0.02 * tilt); o.rotation_euler = (0, -tilt, rz)
    # 쌈장 자국: 바닥에 남은 얇은 덩어리
    x, y, z, r = inner["kimchi"]
    bm = bmesh.new(); n = 14
    vs = [bm.verts.new((r * 0.8 * (0.75 + 0.25 * random.random()) * math.cos(math.tau * k / n),
                        r * 0.8 * (0.75 + 0.25 * random.random()) * math.sin(math.tau * k / n), 0)) for k in range(n)]
    bm.faces.new(vs)
    o = _mesh_obj("POST_kimchi_smear", bm, like, [kim]); o.location = (x, y, z)
    s = o.modifiers.new("thick", "SOLIDIFY"); s.thickness = 0.006; s.offset = 1
    # 마늘 조각 두 개
    x, y, z, r = inner["garlic"]
    for k, (dx, dy) in enumerate([(-0.012, 0.008), (0.015, -0.01)]):
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
        bmesh.ops.scale(bm, vec=(0.022, 0.016, 0.008), verts=bm.verts)
        o = _mesh_obj(f"POST_garlic_{k}", bm, like, [garm]); o.location = (x + dx, y + dy, z + 0.004); o.rotation_euler = (0, 0, k * 1.1)
    # 구겨진 휴지
    for k in range(3):
        o = bpy.data.objects[f"POST_tissue_{k}"]
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=2, radius=0.04)
        for v in bm.verts:
            v.co *= random.uniform(0.62, 1.12)
            v.co.z *= 0.8
        zmin = min(v.co.z for v in bm.verts)
        for v in bm.verts:
            v.co.z -= zmin + 0.03                     # 바닥이 식탁 윗면(물체 원점 - 3cm)에 닿게
        bm.to_mesh(o.data); bm.free()
        for m in list(o.modifiers):
            o.modifiers.remove(m)
        for p in o.data.polygons:
            p.use_smooth = False
    return list(inner)


def kopel():
    """그릴 위 코펠(E5-2c): 물이 가장자리까지 찬 통 + 곧은 막대라 닫힌 북처럼 보임 →
    속이 빈 냄비(말린 테두리) + 테두리 아래 물 + 양옆 접이식 철사 손잡이.
    고기 위에 올라가 있던 것도 고침: 코펠은 그릴 왼쪽 뒤, 고기 세 줄은 오른쪽 · 앞으로 치움 (PROP_campvar_pot_pork*)."""
    old = bpy.data.objects["PROP_campvar_pot"]
    x, y = -0.045, 1.17; z0 = 0.62                    # 그릴 왼쪽 뒤 반쪽 (석쇠 위). 고기는 오른쪽 · 앞으로 치움
    coll = old.users_collection[0]; hid = old.hide_render
    metal = old.data.materials[0]; dark = bpy.data.materials["TOON_cdark"]; water = bpy.data.materials["TOON_water"]
    anchor = next(o for o in coll.objects if not o.name.startswith("PROP_campvar_pot"))
    _kill("PROP_campvar_pot")
    R, h = 0.115, 0.115
    prof = [(0, 0), (R - 0.012, 0), (R, 0.012), (R, h - 0.006), (R + 0.006, h), (R - 0.004, h + 0.002), (R - 0.006, h - 0.004),
            (R - 0.006, 0.012), (0, 0.008)]
    body = _lathe("PROP_campvar_pot", prof, anchor, [metal], seg=28); body.location = (x, y, z0)
    w = _lathe("PROP_campvar_pot_water", [(0, 0), (R - 0.007, 0)], anchor, [water], seg=28); w.location = (x, y, z0 + h - 0.03)
    for side in (-1, 1):                              # 철사 손잡이: 옆으로 펼친 ㄷ자
        bm = bmesh.new()
        pts = [(R - 0.002, -0.04), (R + 0.06, -0.04), (R + 0.06, 0.04), (R - 0.002, 0.04)]
        for (ax, ay), (bx, by) in zip(pts, pts[1:]):
            m = bmesh.ops.create_cube(bm, size=1.0)["verts"]
            L = math.hypot(bx - ax, by - ay)
            bmesh.ops.scale(bm, vec=(L + 0.007 if ay == by else 0.007, 0.007 if ay == by else L + 0.007, 0.007), verts=m)
            bmesh.ops.translate(bm, vec=((ax + bx) / 2 * side, (ay + by) / 2, 0), verts=m)
        o = _mesh_obj(f"PROP_campvar_pot_handle{side}", bm, anchor, [dark]); o.location = (x, y, z0 + h - 0.03)
    # 코펠 옆으로 치운 고기 세 줄 (이 컷에서는 원래 고기 PROP_pork를 숨김: camp_cuts.json E5-2c hide)
    src = bpy.data.objects["PROP_pork_0"]
    for k, (px, py, rz) in enumerate([(0.150, 1.13, math.pi / 2), (0.212, 1.17, math.pi / 2), (0.02, 1.005, 0.12)]):
        o = src.copy(); o.name = f"PROP_campvar_pot_pork{k}"; anchor.users_collection[0].objects.link(o)
        o.location = (px, py, src.location.z); o.rotation_euler = (src.rotation_euler.x, src.rotation_euler.y, rz)
    for o in [o for o in bpy.data.objects if o.name.startswith("PROP_campvar_pot")]:
        o.hide_render = hid
    return z0


def speaker():
    """조리대 위 스피커(C6c-1의 목적지): 누운 원통뿐이라 무엇인지 모름 →
    양 끝이 들어간 진동판, 위쪽 버튼 세 개, 한쪽 끝 고리 끈이 있는 원통형 블루투스 스피커."""
    old = bpy.data.objects["PROP_speaker2"]; loc = old.location.copy(); rz = old.rotation_euler.z
    dark = old.data.materials[0]; metal = bpy.data.materials["TOON_cmetal"]
    anchor = bpy.data.objects["PROP_ktowel"]
    _kill("PROP_speaker2")
    r, L = 0.047, 0.20; e = 0.008
    prof = [(0, -L / 2 + e), (r - 0.012, -L / 2 + e), (r - 0.010, -L / 2), (r, -L / 2 + 0.004), (r, L / 2 - 0.004), (r - 0.010, L / 2),
            (r - 0.012, L / 2 - e), (0, L / 2 - e)]
    body = _lathe("PROP_speaker2", prof, anchor, [dark, metal], seg=20, mat_of=lambda i: 1 if i in (0, 6) else 0)
    body.data.transform(Matrix.Rotation(math.pi / 2, 4, "Y"))           # 축을 로컬 X로 눕힘
    body.location = loc; body.rotation_euler = (0, 0, rz)
    for k in range(3):                                        # 버튼
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
        bmesh.ops.scale(bm, vec=(0.018, 0.018, 0.006), verts=bm.verts)
        o = _mesh_obj(f"PROP_speaker2_btn{k}", bm, anchor, [metal]); o.parent = body; o.location = ((k - 1) * 0.032, 0, r + 0.001)
    bm = bmesh.new(); seg = 14; rr = 0.03                     # 고리 끈
    for i in range(seg):
        am = math.tau * (i + 0.5) / seg
        m = bmesh.ops.create_cube(bm, size=1.0)["verts"]
        bmesh.ops.scale(bm, vec=(rr * math.tau / seg * 1.15, 0.004, 0.012), verts=m)
        bmesh.ops.rotate(bm, cent=(0, 0, 0), matrix=Matrix.Rotation(am + math.pi / 2, 4, "Z"), verts=m)
        bmesh.ops.translate(bm, vec=(rr * math.cos(am), rr * math.sin(am), 0), verts=m)
    o = _mesh_obj("PROP_speaker2_strap", bm, anchor, [dark]); o.parent = body; o.location = (L / 2 + rr * 0.7, 0, -r + 0.008)
    return tuple(loc)


def tent_shoes():
    """텐트 앞 신발: 납작한 판 네 개라 널빤지처럼 보임 → 밑창 + 발등 + 발목 테두리 + 끈이 있는 운동화."""
    out = []
    for o in [o for o in bpy.data.objects if o.name.startswith("SET_tent2_shoe_") and o.name[-1].isdigit()]:
        Lh, Wh, z0 = 0.125, 0.048, -0.025              # 반 길이 · 반 너비 · 밑바닥 (원점 기준)
        bm = bmesh.new(); n = 11; arc = 7; secs = []
        for i in range(n):
            t = i / (n - 1); yy = -Lh + 2 * Lh * t      # 뒤꿈치(-y) → 앞코(+y)
            w = Wh * max(0.18, (1 - abs(2 * t - 1) ** 3.2))
            hh = 0.075 if t < 0.35 else 0.075 - (t - 0.35) / 0.65 * 0.04      # 발목 쪽이 높고 앞코가 낮음
            hh *= max(0.35, (1 - abs(2 * t - 1) ** 6))
            secs.append([bm.verts.new((w * math.cos(math.pi * (1 - a / (arc - 1))), yy, z0 + 0.02 + hh * math.sin(math.pi * a / (arc - 1))))
                         for a in range(arc)])
        for a, b in zip(secs, secs[1:]):
            for k in range(arc - 1):
                bm.faces.new((a[k], a[k + 1], b[k + 1], b[k]))
        bm.faces.new(secs[0]); bm.faces.new(list(reversed(secs[-1])))
        sole = bmesh.ops.create_cube(bm, size=1.0)["verts"]                    # 밑창 (발등보다 조금 넓음)
        bmesh.ops.scale(bm, vec=(Wh * 2 + 0.008, Lh * 2 + 0.006, 0.022), verts=sole)
        bmesh.ops.translate(bm, vec=(0, 0, z0 + 0.011), verts=sole)
        for k in range(3):                                                     # 끈
            m = bmesh.ops.create_cube(bm, size=1.0)["verts"]
            bmesh.ops.scale(bm, vec=(0.05, 0.012, 0.008), verts=m)
            bmesh.ops.translate(bm, vec=(0, 0.0 + k * 0.028, z0 + 0.02 + 0.064 - k * 0.011), verts=m)
        col = bmesh.ops.create_cube(bm, size=1.0)["verts"]                     # 발목 테두리
        bmesh.ops.scale(bm, vec=(0.066, 0.085, 0.012), verts=col)
        bmesh.ops.translate(bm, vec=(0, -0.07, z0 + 0.02 + 0.073), verts=col)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(o.data); bm.free()
        for p in o.data.polygons:
            p.use_smooth = False
        out.append(o.name)
    return out


def floor_stain():
    """바닥 얼룩(E6-3): 두께 0인 면이라 회색 렌더에 전혀 안 보임 → 두께 6mm 덩어리로 (가장자리 그림자가 생김)."""
    out = []
    for o in [o for o in bpy.data.objects if o.name.startswith("PROP_floor_stain")]:
        if not any(m.type == "SOLIDIFY" for m in o.modifiers):
            s = o.modifiers.new("thick", "SOLIDIFY"); s.thickness = 0.009 if o.name.endswith("_hi") else 0.006; s.offset = 1
        out.append(o.name)
    return out


# ================================================================ 11/30 놓인 집게

REST_TONGS_DIR = {"PROP_tongs": (0.76, -0.65, 0), "POST_tongs": (0.96, 0.28, 0)}


def rest_tongs():
    """그릴 위에 놓인 집게 (PROP_tongs_*, POST_tongs_*)를 손에 든 집게(HELD_tongs)와 같은 모양으로 다시 만든다.

    예전 것은 46cm 막대 두 개가 그릴 밖으로 28cm 나가 공중에 떠 있었다.
    손잡이 끝을 그릴 테(오른쪽 앞)에 걸치고 집게 날은 고기 위에 얹는다. 테 밖으로는 6cm만 나간다.
    """
    held = [o for o in bpy.data.objects["HELD_tongs"].children]
    done = []
    for prefix, rim_name in (("PROP_tongs", "PROP_grill_rim"), ("POST_tongs", "POST_grill_rim")):
        old = [o for o in bpy.data.objects if o.name.startswith(prefix)]
        rim = bpy.data.objects.get(rim_name)
        if not old or rim is None:
            continue
        like = old[0]; hidden = like.hide_render; cols = list(like.users_collection)
        for o in old:                                            # 먼저 지워야 같은 이름으로 다시 만들 수 있다
            bpy.data.objects.remove(o, do_unlink=True)
        d0 = Vector(REST_TONGS_DIR[prefix]).normalized()         # 그릴 가운데에서 손잡이 쪽
        rl = rim.matrix_basis.translation                        # 꺼진 컬렉션은 matrix_world가 갱신되지 않아 basis를 쓴다
        cx, cy = rl.x, rl.y
        R = max(rim.dimensions.x, rim.dimensions.y) / 2
        ztop = rl.z + rim.dimensions.z / 2
        hand = Vector((cx, cy, ztop + 0.006)) + d0 * (R + 0.06)   # 손잡이 끝: 테 위, 6cm 밖
        tip = Vector((cx, cy, ztop + 0.032)) - d0 * (0.41 - R - 0.06)   # 날: 고기 위
        y = (tip - hand).normalized(); x = y.cross(Vector((0, 0, 1))).normalized(); z = x.cross(y)
        M = Matrix((x, y, z)).transposed().to_4x4(); M.translation = hand
        root = bpy.data.objects.new(prefix, None); root.empty_display_size = 0.05
        [c.objects.link(root) for c in cols]; root.matrix_world = M; root.hide_render = hidden
        for k, a in enumerate(sorted(held, key=lambda o: o.name)):
            o = bpy.data.objects.new(f"{prefix}_arm{k}", a.data); [c.objects.link(o) for c in cols]
            o.parent = root; o.location = a.location; o.hide_render = hidden
            sol = o.modifiers.new("thick", "SOLIDIFY"); sol.thickness = 0.004
        done.append((prefix, [round(v, 3) for v in hand], [round(v, 3) for v in tip]))
    return done


# ================================================================ 11/30 계산대 뒤 통로와 출구

def checkout_exit(dy=-3.0, door_x=-1.99, door_w=1.86):
    """계산대 끝이 남쪽 창문 벽에 붙어 통로가 막혀 있던 것을 고친다 (mart_layout_v02.blend).

    남쪽 벽 · 창 · 입구를 dy만큼 뒤로 밀고 바닥 · 천장 · 옆벽을 그만큼 늘려 계산대 뒤에 지나갈 길을 만든다.
    2 · 3번 계산대 사이 통로 정면의 창 한 칸을 열린 자동문으로 바꾼다 (계산하고 그대로 나가는 길).
    여러 번 불러도 같다 (이미 밀었으면 다시 밀지 않는다).
    """
    D = bpy.data.objects
    wall = D["SET_wall_S"]
    if not wall.get("exit_done"):
        for o in D:
            if o.name == "SET_wall_S" or o.name.startswith("SET_winS_") or o.name == "SET_entrance":
                o.location.y += dy
        for n in ("SET_floor", "SET_ceiling", "SET_wall_E", "SET_wall_W"):
            o = D[n]; o.scale.y += -dy; o.location.y += dy / 2
        for o in D:
            if o.name.startswith("SET_beam_x"):
                o.scale.y *= (29.0 - dy) / 29.0; o.location.y += dy / 2
        wall["exit_done"] = True
    _kill("SET_exit_")
    like = D["SET_winS_sill"]; wy = like.location.y            # 창틀 면
    dark = _mat("TOON_dark"); ink = _mat("TOON_ink"); day = _mat("EMIT_daylight")
    glass = _mat("TOON_exitglass", (0.72, 0.80, 0.86)); mat_ = _mat("TOON_exitmat", (0.20, 0.22, 0.26))
    green = _mat("EMIT_exitsign", (0.20, 0.62, 0.36), emit=((0.20, 0.62, 0.36), 1.2))

    def bx(name, size, loc, mat):
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
        o = _mesh_obj("SET_exit_" + name, bm, like, [mat]); o.location = loc
        return o

    # 문 자리의 창턱을 없앤다: 창턱을 문 왼쪽 · 오른쪽 두 조각으로
    x0, x1 = door_x - door_w / 2, door_x + door_w / 2
    sx0, sx1 = like.location.x - 6.6, like.location.x + 6.6
    like.hide_render = True; like.hide_viewport = True
    bx("sill_L", (x0 - sx0, 0.12, 0.2), ((sx0 + x0) / 2, wy, 0.7), dark)
    bx("sill_R", (sx1 - x1, 0.12, 0.2), ((x1 + sx1) / 2, wy, 0.7), dark)
    # 문 뒤 밝은 바깥 (바닥부터)
    bx("out", (door_w, 0.04, 0.8), (door_x, wy - 0.05, 0.4), day)
    # 문틀, 옆으로 열린 유리문 두 짝, 문턱 깔개, 문 위 초록 표시등 (글자 없음)
    bx("post_L", (0.10, 0.16, 2.5), (x0, wy + 0.02, 1.25), ink)
    bx("post_R", (0.10, 0.16, 2.5), (x1, wy + 0.02, 1.25), ink)
    bx("head", (door_w + 0.1, 0.16, 0.12), (door_x, wy + 0.02, 2.5), ink)
    for s, xe in ((-1, x0), (1, x1)):
        cx = xe + s * 0.40
        bx(f"leaf{s}", (0.86, 0.03, 2.3), (cx, wy + 0.12, 1.2), glass)
        bx(f"leaf{s}_rail", (0.90, 0.05, 0.10), (cx, wy + 0.12, 0.08), dark)
        bx(f"leaf{s}_stile", (0.06, 0.05, 2.3), (xe - s * 0.02, wy + 0.12, 1.2), dark)
    bx("mat", (door_w - 0.2, 1.1, 0.012), (door_x, wy + 0.75, 0.006), mat_)
    bx("sign", (0.60, 0.10, 0.22), (door_x, wy + 0.06, 2.78), green)
    return {"wall_y": round(wall.location.y, 2), "door": (round(x0, 2), round(x1, 2))}


def camp_1201():
    """12/1 팀원 점검: 바닥 얼룩을 그릴 밑에서 테이블 앞 바닥으로, 식사 전 테이블 끝의 휴지를 컵으로 (휴지는 식사 후에만)."""
    from mathutils import Vector
    d = Vector((-0.42, 0.2, 0))
    for o in bpy.data.objects:
        if o.name.startswith("PROP_floor_stain") and o.parent is None and not o.get("moved_1201"):
            o.matrix_basis.translation += d; o["moved_1201"] = 1
    pre = bpy.data.collections["STATE_pre"]; post = bpy.data.collections["STATE_post"]
    for nm in ("PROP_tissue", "PROP_tissue_core"):
        o = bpy.data.objects[nm]
        if post not in o.users_collection:
            for c in list(o.users_collection): c.objects.unlink(o)
            post.objects.link(o)
    if "PROP_cup_2" not in bpy.data.objects:
        src = bpy.data.objects["PROP_cup_1"]; c = src.copy(); c.name = "PROP_cup_2"; pre.objects.link(c)
        c.matrix_basis.translation = Vector((0.27, 2.28, src.matrix_basis.translation.z))


# ---------------------------------------------------------------- 차 문 안쪽 · 사이드미러 (12/6)

def car_door_detail():
    """조수석에서 옆 창으로 내다보는 컷(O-4)에 보이는 문 안쪽이 판 한 장 + 흰 타원뿐이고, 창턱과 문 사이가 떠서 바닥이 보이고,
    사이드미러가 공중에 뜬 덩어리로 보임 → 창턱 덮개 · 위쪽 패드 · 손잡이 홈과 레버 · 창문 스위치 · 문 주머니 · 잠금 핀,
    미러는 창 앞 아래 모서리의 세모 받침에 붙이고 테두리 안에 거울면. 차 앞 = +y, 문 바깥 = +x. 이름은 CARV_d_*."""
    _kill("CARV_d_")
    like = bpy.data.objects["CARV_door"]
    M = bpy.data.materials
    trim, seat, dash = M["TOON_car_trim"], M["TOON_car_seat"], M["TOON_car_dash"]
    ink = M.get("TOON_cink") or _mat("TOON_cink", (0.03, 0.03, 0.04)); metal = M.get("TOON_cmetal") or _mat("TOON_cmetal", (0.6, 0.62, 0.66))
    glass = _mat("CAR_mirror_face2", (0.10, 0.13, 0.18)); sky = _mat("CAR_mirror_sky2", (0.26, 0.36, 0.48))

    def box(name, loc, size, mat, bevel=0.0, rot=(0, 0, 0)):
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x *= size[0]; v.co.y *= size[1]; v.co.z *= size[2]
        o = _mesh_obj("CARV_d_" + name, bm, like, [mat]); o.location = loc; o.rotation_euler = rot
        if bevel:
            b = o.modifiers.new("bevel", "BEVEL"); b.width = bevel; b.segments = 2
        o.visible_shadow = False
        return o

    X = 30.57                                                    # 문 안쪽 면
    for n in ("CARV_sill", "CARV_handle"):                       # 렌즈 모양으로 줄어든 창턱, 흰 타원 손잡이는 새것으로 바꿈
        if n in bpy.data.objects:
            bpy.data.objects[n].hide_render = True; bpy.data.objects[n].hide_viewport = True
    box("cap", (30.565, -30.05, 0.9), (0.15, 1.64, 0.08), trim, 0.015)                    # 창턱 덮개: 문 위를 덮어 틈이 없게 (유리 바깥으로는 나가지 않음: 창밖 아래를 가리지 않게)
    box("pad", (X - 0.012, -30.0, 0.79), (0.03, 1.42, 0.13), seat, 0.012)                 # 위쪽 부드러운 패드
    box("cup", (X - 0.004, -29.62, 0.8), (0.012, 0.2, 0.07), ink, 0.006)                  # 손잡이 홈
    box("lever", (X - 0.016, -29.62, 0.8), (0.014, 0.13, 0.028), metal, 0.006)            # 손잡이 레버
    box("switch", (30.53, -29.86, 0.763), (0.08, 0.17, 0.012), ink, 0.004)                # 팔걸이 위 창문 스위치 판
    for k in range(2):
        box(f"key{k}", (30.53, -29.9 + 0.08 * k, 0.772), (0.045, 0.03, 0.01), metal, 0.003)
    box("pocket", (X - 0.02, -29.95, 0.38), (0.05, 0.95, 0.13), dash, 0.012)              # 문 주머니
    box("pocket_in", (X - 0.02, -29.95, 0.445), (0.03, 0.89, 0.006), ink)
    box("seam", (X - 0.002, -30.0, 0.62), (0.006, 1.42, 0.008), ink)                      # 패널 이음선
    box("pin", (30.6, -30.45, 0.955), (0.014, 0.014, 0.03), ink, 0.004)                   # 잠금 핀
    box("corner", (30.6, -29.13, 0.6), (0.2, 0.3, 0.68), trim, 0.015)                     # 문과 대시보드 사이 모서리를 반듯하게
    # 사이드미러: 창 앞 아래 모서리의 세모 받침 + 몸체 + 테두리 안의 거울면
    for n in ("CARV_mirror", "CARV_mirror_glass", "CARV_mirror_arm"):
        if n in bpy.data.objects:
            bpy.data.objects[n].hide_render = True; bpy.data.objects[n].hide_viewport = True
    bm = bmesh.new()
    pts = [(-0.05, -0.1, 0.0), (-0.05, 0.1, 0.0), (-0.05, 0.1, 0.2), (0.07, -0.1, 0.0), (0.07, 0.1, 0.0), (0.07, 0.1, 0.2)]
    vs = [bm.verts.new(q) for q in pts]
    for f in ((0, 2, 1), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (0, 3, 5, 2)):
        bm.faces.new([vs[i] for i in f])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = _mesh_obj("CARV_d_mirror_base", bm, like, [trim]); o.location = (30.66, -29.33, 0.94); o.scale = (1, 0.8, 0.6); o.visible_shadow = False
    box("mirror_arm", (30.75, -29.31, 0.99), (0.1, 0.06, 0.045), trim, 0.012)
    box("mirror_body", (30.87, -29.3, 1.03), (0.2, 0.09, 0.135), trim, 0.035)
    box("mirror_rim", (30.87, -29.347, 1.03), (0.16, 0.006, 0.098), ink, 0.0)
    box("mirror_glass", (30.87, -29.351, 1.03), (0.145, 0.006, 0.083), glass, 0.0)
    box("mirror_sky", (30.87, -29.353, 1.052), (0.145, 0.004, 0.036), sky, 0.0)                # 거울에 비친 하늘 띠
    return len([o for o in bpy.data.objects if o.name.startswith("CARV_d_")])


# ---------------------------------------------------------------- 준비 테이블의 상자 날개 (12/6)

def prep_box_flaps():
    """준비 테이블 위 초록 상자(PROP_prep_box)의 날개 두 장이 상자 폭의 절반인 작은 판으로 상자 위 공중에 떠 있어,
    그림에서 정체 모를 작은 네모가 됨 → 상자 폭과 같은 날개를 앞 · 뒤 윗모서리에 붙여 바깥으로 벌어지게."""
    box = bpy.data.objects["PROP_prep_box"]
    bb = [box.matrix_world @ Vector(c) for c in box.bound_box]
    x0, x1 = min(v.x for v in bb), max(v.x for v in bb); y0, y1 = min(v.y for v in bb), max(v.y for v in bb); top = max(v.z for v in bb)
    h = (y1 - y0) * 0.5
    for sy, y in ((-1, y0), (1, y1)):
        o = bpy.data.objects[f"PROP_prep_box_flap{sy}"]
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x *= (x1 - x0); v.co.y *= 0.012; v.co.z = (v.co.z + 0.5) * h      # 원점 = 아래 모서리 (경첩)
        bm.to_mesh(o.data); bm.free()
        o.modifiers.clear()
        o.location = ((x0 + x1) / 2, y, top); o.rotation_euler = (math.radians(-38 * sy), 0, 0); o.scale = (1, 1, 1)
    return (round(x1 - x0, 2), round(h, 2), round(top, 2))


def bag_knot():
    """테이블 위 비닐봉지: 따로 떠 보이던 막대 두 개를 묶은 매듭 + 벌어진 귀 두 장으로 (12/6)."""
    bag = bpy.data.objects["PROP_bag"]
    cx, cy = bag.location.x, bag.location.y
    top = max((bag.matrix_world @ v.co).z for v in bag.data.vertices)
    knot = bpy.data.objects.get("PROP_bag_knot")
    if knot is None:
        knot = bpy.data.objects.new("PROP_bag_knot", bpy.data.meshes.new("PROP_bag_knot"))
        for c in bag.users_collection: c.objects.link(knot)
        knot.data.materials.append(bag.data.materials[0])
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.5)
    for v in bm.verts:
        v.co.x *= 0.06; v.co.y *= 0.05; v.co.z *= 0.05
    bm.to_mesh(knot.data); bm.free()
    knot.location = (cx, cy, top + 0.012)
    for k in (-1, 1):
        o = bpy.data.objects[f"PROP_bag_handle_{k}"]
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:       # 아래는 좁고 위로 갈수록 넓은 납작한 귀, 원점은 매듭
            z = v.co.z + 0.5
            v.co.x *= 0.022 + 0.03 * z; v.co.y *= 0.012; v.co.z = z * 0.085
        bm.to_mesh(o.data); bm.free()
        o.modifiers.clear()
        o.location = (cx + 0.008 * k, cy, top + 0.02); o.rotation_euler = (0, math.radians(38 * k), 0); o.scale = (1, 1, 1)


def drop_pre_chopsticks():
    """식사 전 테이블에 놓인 젓가락: 넓은 그림에는 안 보이다가 가까운 그림에서만 나타나므로 뺀다 (12/6)."""
    col = bpy.data.collections.get("STATE_unused") or bpy.data.collections.new("STATE_unused")
    if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
    col.hide_render = True; col.hide_viewport = True
    for n in ("PROP_chopsticks_0", "PROP_chopsticks_1"):
        o = bpy.data.objects[n]
        for c in list(o.users_collection): c.objects.unlink(o)
        col.objects.link(o)
