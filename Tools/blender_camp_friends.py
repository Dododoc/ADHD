"""엔딩에서 가까이 있는 친구를 캠핑 장면에 넣는다 (12/7).

1인칭이라 친구가 말할 때 그 친구가 화면 근처에 있어야 한다. 얼굴 규칙(뒷모습 · 옆모습, 또는 머리가 화면 위로 잘림)은 그대로.
만드는 것 (모두 렌더에서 꺼 둠. 컷의 show로 켠다):
  VAR_fsit    식탁 건너편에 앉은 친구(초록 윗옷, T-3에서 내 식탁까지 왔던 친구). 남색 의자를 식탁 쪽으로 당겨 모닥불 쪽으로 돌려 앉음
              → 내 자리에서는 오른쪽 어깨와 등이 보임 (비스듬한 뒷모습). 오른손에 종이컵. 의자 = VAR_fchair1 (PROP_rchair_1의 복사, 겉옷 포함)
              쓰는 컷: E1 · E2 · E3 · E5 · E6. 이 컷들은 원래 의자(PROP_rchair_1)와 서 있던 친구(CHR_friend_b)를 숨김
  VAR_fside   내 오른쪽 옆자리에 앉은 친구 (E4). 의자 = VAR_fchair2 (PROP_rchair_friend의 복사를 내 쪽으로 당김)
  VAR_freach  같은 자리에서 왼손을 내 오른쪽 무릎에 얹은 자세 (E4-3 "왜 이렇게 바빠?")

실행 (캠핑 장면을 연 Blender에서): exec(open('Tools/blender_camp_friends.py', encoding='utf-8').read()); build_ending_friends()
다시 실행하면 같은 이름의 것을 지우고 새로 만든다. 자리 값은 아래 SEATS.
"""
import bpy, math, os
from mathutils import Vector

_ROOT = os.path.abspath(os.path.join(os.path.dirname(bpy.data.filepath), "..", "..", ".."))
exec(open(os.path.join(_ROOT, "Tools", "blender_people.py"), encoding="utf-8").read())

FRIEND_B = dict(sex="female", height=1.62, clothes=("female_sportsuit01", "shoes03"), hair="ponytail01")   # CHR_friend_b와 같은 사람
_SIT = POSES["sit"]
SEATS = {
    # 이름: 의자 원본, 의자 복사 이름, 의자 자리 (x, y), 보는 방향(0 = +y, 90 = -x), 자세, 손 닿을 곳, 컵을 쥔 손
    "VAR_fsit": dict(src="PROP_rchair_1", chair="VAR_fchair1", xy=(-0.35, 2.87), face=-40, cup="R",
                     pose=dict(_SIT, **{"upperarm01.R": (22, 0, 26), "lowerarm01.R": (62, 0, 0), "neck01": (2, 0, 0)})),
    # 12/12: 0.68 → 0.88. 의자 x 0.31~1.06이 내 의자(x -0.3~0.3)에 붙어 팔걸이가 겹쳐 보였음 (E4-0 · E4-3)
    "VAR_fside": dict(src="PROP_rchair_friend", chair="VAR_fchair2", xy=(0.88, 0.5), face=35,
                      pose=dict(_SIT, **{"upperarm01.L": (28, 0, -24), "lowerarm01.L": (30, 0, 0)})),
    "VAR_freach": dict(src=None, chair="VAR_fchair2", xy=(0.88, 0.5), face=35, reach={"L": (0.17, 0.45, 0.6)},
                       pose=dict(_SIT, **{"spine03": (16, 10, -14), "spine02": (12, 6, -14), "spine01": (10, 6, 0)})),
}
HIP_BACK = 0.10     # 엉덩이 관절은 의자 중심에서 등받이 쪽으로 10cm


def _wipe(prefix):
    for o in list(bpy.data.objects):
        if o.name == prefix or o.name.startswith(prefix + "_"):
            bpy.data.objects.remove(o, do_unlink=True)


def _copy_chair(src_name, new_name, xy, face):
    """의자(빈 물체 + 자식들)를 데이터는 같이 쓰는 복사로 만들어 새 자리에 놓는다. 의자는 회전 0일 때 +y를 봄."""
    src = bpy.data.objects[src_name]
    _wipe(new_name)
    c = coll("PROP_variant")
    root = bpy.data.objects.new(new_name, None); c.objects.link(root)
    root.location = (xy[0], xy[1], src.location.z); root.rotation_euler = (0, 0, math.radians(face)); root.scale = src.scale
    m = {src: root}
    for o in src.children_recursive:
        n = o.copy(); n.name = new_name + o.name[len(src_name):]; c.objects.link(n); m[o] = n
    for o, n in m.items():
        if o is not src:
            n.parent = m[o.parent]; n.matrix_parent_inverse = o.matrix_parent_inverse.copy()
    return root


def _same_look(name, like="CHR_friend_b"):
    """새로 만든 사람의 재질을 원래 친구의 재질로 바꾼다 (색이 같아야 같은 사람으로 읽힘)."""
    for o in bpy.data.objects:
        if o.name.startswith(name + "_") and o.type == "MESH":
            for i, mt in enumerate(o.data.materials):
                key = mt.name.rsplit("_", 1)[-1] if mt else None
                old = bpy.data.materials.get(f"TOON_{like}_{key}")
                if old:
                    o.data.materials[i] = old
    for mt in list(bpy.data.materials):
        if mt.name.startswith(f"TOON_{name}_") and mt.users == 0:
            bpy.data.materials.remove(mt)


def _cover_torso(name):
    """운동복은 허리가 드러나는 옷이라 몸통 맨살이 보인다: 몸 메쉬의 몸통 면에 윗옷 재질을 입힌다 (CHR_friend_b와 같은 처리)."""
    top = bpy.data.materials.get("TOON_CHR_friend_b_top")
    for o in bpy.data.objects:
        if o.name.startswith(name + "_skin") and o.type == "MESH" and top:
            if top.name not in [m.name for m in o.data.materials]:
                o.data.materials.append(top)
            ti = [m.name for m in o.data.materials].index(top.name)
            M = o.matrix_local   # 뿌리 기준 = 사람을 만들 때의 좌표 (z는 키 1.75 기준, 사람은 -y를 봄)
            for p in o.data.polygons:
                c = M @ p.center
                if 0.74 < c.z < 1.35 and abs(c.x) < 0.2 and c.y > -0.19:
                    p.material_index = ti


def build_ending_friends(only=None):
    made = []
    for name, s in SEATS.items():
        if only and name not in only:
            continue
        if s.get("src"):
            _copy_chair(s["src"], s["chair"], s["xy"], s["face"])
        f = math.radians(s["face"]); fwd = Vector((-math.sin(f), math.cos(f)))
        px, py = s["xy"][0] - fwd.x * HIP_BACK, s["xy"][1] - fwd.y * HIP_BACK
        root = person(name, px, py, s["face"], pose=s["pose"], dz=SIT_DZ, reach=s.get("reach"), **FRIEND_B)
        _same_look(name); _cover_torso(name)
        if s.get("cup"):   # 손에 든 종이컵: 식탁의 컵과 같은 모양
            cup = bpy.data.objects["PROP_cup_2"].copy(); cup.name = name + "_cup"; coll("CHR").objects.link(cup)
            h = Vector(root[f"hand_{s['cup']}"]); cup.parent = None
            cup.location = (h.x + fwd.x * 0.03, h.y + fwd.y * 0.03, h.z + 0.01)
        made.append(name)
    for o in bpy.data.objects:   # 평소에는 꺼 둠
        if o.name.startswith(("VAR_fsit", "VAR_fside", "VAR_freach", "VAR_fchair")):
            o.hide_render = True
    return made
