"""캠핑: 집게를 그릴에 올려 두지 않고 오른손에 계속 들고 있게 한다 (12/5 결정).

BlenderMCP에서 (camp_layout_v02.blend를 연 채로):
  exec(open('Tools/blender_tongs_in_hand.py', encoding='utf-8').read())
  print(tongs_survey())          # 프레임마다 집게 든 손이 화면에 보이는 비율과 held 값 (좌표 파일은 건드리지 않음)
  tongs_apply()                  # 좌표 파일에 반영: 그릴 위 집게(PROP_tongs)를 숨기고, 손이 화면에 보이면 held에 집게를 넣음

자세는 몸에 붙어 있다: 눈(카메라 위치)에서 오른쪽 · 앞 · 아래로 정해진 자리에 손잡이, 집게 끝은 그릴 오른쪽 가장자리 쪽.
카메라가 고개를 돌려도 손은 그 자리에 있으므로, 화면에 보이는지는 프레임마다 다르다 (보이지 않으면 held에 넣지 않음 → 그림 프롬프트에 손이 들어가지 않음).
"""
import bpy, json, math, os, re
from mathutils import Vector, Matrix
from bpy_extras.object_utils import world_to_camera_view

GRIP = Vector((0.40, 0.50, -0.35))     # 눈에서 본 손잡이 끝 (오른쪽, 앞, 위). 몸은 그릴 쪽(+y)을 향해 앉아 있음
TIP = Vector((0.24, 0.93, -0.33))      # 눈에서 본 집게 끝
SHOW_MIN = 0.45                        # 집게의 이만큼이 화면 안에 있어야 손에 든 것으로 그림에 넣음
# 집게를 집어 든 뒤(C0-1 끝)부터 고기가 타는 장면(T-*)까지. 그 전(K4-*, C0-1 시작)은 아직 그릴 가장자리에 놓여 있음
BEFORE = {"K4-1 start", "K4-1 end", "K4-2 start", "K4-2 end", "C0-1 start"}
KEEP = {"C0-1 end", "C0-2 start", "T-2 start", "T-2 end"}   # 그릴 위에서 집게로 고기를 집는 자세 (이미 held에 있음)
SKIP_CUT = re.compile(r"^(O-|K3-)")    # 차 안
ENDING = re.compile(r"^E")             # 엔딩: 오른손이 다른 일을 하므로(봉지 뜯기 · 캔) 집게 든 손은 화면 아래로 내려가 있음 → 그릴 위에서도, 화면에서도 보이지 않음


def _root():
    return os.path.abspath(os.path.join(os.path.dirname(bpy.data.filepath), "..", "..", ".."))


def _cuts_path():
    return os.path.join(_root(), "Art", "Blender", "layout", "camp_cuts.json")


def _pose(pos):
    """눈 위치에서 손잡이와 끝의 세계 좌표, 그리고 HELD_tongs(길이 방향 +y, 납작한 면 +z)의 세계 행렬."""
    eye = Vector(pos)
    g, t = eye + GRIP, eye + TIP
    y = (t - g).normalized(); x = y.cross(Vector((0, 0, 1))).normalized(); z = x.cross(y)
    m = Matrix((x, y, z)).transposed().to_4x4(); m.translation = g
    return g, t, m


def tongs_survey():
    """컷 도구의 카메라 배치를 그대로 쓰되 렌더는 하지 않고, 프레임마다 손에 든 집게의 값을 구한다."""
    src = open(os.path.join(_root(), "Tools", "blender_cut_frames.py"), encoding="utf-8").read()
    assert "bpy.ops.render.render(write_still=True)" in src
    src = src.replace("bpy.ops.render.render(write_still=True)", "_TONGS_HOOK(cut, which, cam, fr)")
    rows = []

    def hook(cut, which, cam, fr):
        bpy.context.view_layer.update()
        g, t, m = _pose(fr["pos"])
        pts = [g.lerp(t, k / 8) for k in range(9)]
        s = bpy.context.scene
        keep = s.camera; s.camera = cam
        vis = 0
        for p in pts:
            c = world_to_camera_view(s, cam, p)
            vis += c.z > 0 and 0 <= c.x <= 1 and 0 <= c.y <= 1
        s.camera = keep
        rel = cam.matrix_world.inverted() @ m
        e = rel.to_euler("XYZ")
        rows.append({"key": cut["id"] + " " + which, "vis": round(vis / len(pts), 2),
                     "held": {"prop": "tongs", "xyz": [round(rel.translation.x, 4), round(rel.translation.y, 4), round(-rel.translation.z, 4)],
                              "rot": [round(math.degrees(v), 2) for v in e], "rest": True}})   # rest: 고기를 집는 자세가 아니라 옆에 들고 있는 자세 (그림 프롬프트가 구분)

    ns = {"_TONGS_HOOK": hook}
    exec(src, ns)
    ns["_render_cuts"](None, 19, 8, os.path.join(_root(), "Art", "Renders", "conti"))
    return rows


def tongs_apply(dry=False):
    rows = {r["key"]: r for r in tongs_survey()}
    path = _cuts_path()
    data = json.load(open(path, encoding="utf-8"))
    changed = []
    for cut in data["cuts"]:
        if SKIP_CUT.match(cut["id"]) or cut.get("state") == "post":
            continue
        for which in ("start", "end"):
            key = cut["id"] + " " + which
            if key in BEFORE or key in KEEP:
                continue
            fr = cut[which]
            hide = [h for h in fr.get("hide", []) if h != "PROP_tongs"] + ["PROP_tongs"]
            held = [h for h in fr.get("held", []) if h.get("prop") != "tongs"]
            r = rows[key]
            show = r["vis"] >= SHOW_MIN and not ENDING.match(cut["id"])
            if show:
                held.append(r["held"])
            new = dict(fr); new["hide"] = hide
            if held: new["held"] = held
            else: new.pop("held", None)
            if new != fr:
                cut[which] = new; changed.append(key + (" 손에 든 집게 보임 %.2f" % r["vis"] if show else " 집게 화면 밖"))
    if not dry:
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            json.dump(data, f, ensure_ascii=False, indent=1)
    return changed
