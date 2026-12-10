"""자리 표시용 마네킹을 사람 모델로 바꾼다 (MPFB + MakeHuman CC0 옷·머리). 평면 3단 색으로 칠한다.

BlenderMCP에서 exec(open(이 파일).read()) 뒤
  person(name, x, y, face_deg, sex="male", height=1.72, clothes=[...], hair="short02", pose="stand", colors={...})
pose: "stand"(팔을 내림) / "work"(팔꿈치를 굽혀 앞으로) / "push"(두 팔을 앞으로 뻗음) / "pocket"(한 손은 내림, 한 손은 굽힘)
      / "search"(허리와 고개를 숙이고 두 손을 아래 상자 속으로, 무언가 찾는 자세)
      / "sit"(캠핑 의자에 기대앉음: 허벅지는 앞으로, 정강이는 아래로, 팔꿈치를 굽혀 팔걸이에) 또는 뼈 회전 사전을 직접 넘김
dz: 뿌리의 높이 (앉은 자세는 -0.335 = 엉덩이 관절이 의자 앉는 면 위 12cm에 오게, 키 1.62 기준). SIT_DZ
reach: {"L" 또는 "R": [x, y, z]} 그 손목을 장면 좌표의 그 점에 닿게 함 (팔 IK). 남의 무릎에 손을 얹는 자세 등
만든 뒤 뿌리에 hand_L · hand_R (손 가운데의 장면 좌표)를 적어 둔다: 컵 같은 소품을 손에 맞춰 놓을 때 씀
age: 0~1 (MPFB 나이 값, 0.5 = 25세쯤). 아이는 0.1~0.2에 height 1.0~1.2
만든 뒤 메쉬로 굳혀 리그를 지운다 (가벼움). 얼굴은 보이지 않게 배치하는 규칙은 그대로.
"""
import bpy, math, os
from mathutils import Euler, Matrix, Vector

exec(open(os.path.join(os.path.dirname(bpy.data.filepath), "..", "..", "..", "Tools", "blender_toon_lib.py"), encoding="utf-8").read())
from bl_ext.blender_org.mpfb.services.assetservice import AssetService
from bl_ext.blender_org.mpfb.services.humanservice import HumanService


def _asset(kind, stem):
    for p in AssetService.list_mhclo_assets(kind):
        if os.path.basename(p).startswith(stem):
            return str(p)
    return None


POSES = {   # 뼈 이름 → (x, y, z) 도. MPFB 기본 리그의 쉼 자세는 팔이 45도 벌어진 A자세 (측정값으로 맞춤)
    "stand": {"upperarm01.L": (0, 0, -32), "upperarm01.R": (0, 0, 32)},
    "work": {"upperarm01.L": (0, 0, -40), "upperarm01.R": (0, 0, 40), "lowerarm01.L": (60, 0, 0), "lowerarm01.R": (60, 0, 0)},
    "push": {"upperarm01.L": (25, 0, -38), "upperarm01.R": (25, 0, 38), "lowerarm01.L": (35, 0, 0), "lowerarm01.R": (35, 0, 0)},
    "pocket": {"upperarm01.L": (0, 0, -32), "upperarm01.R": (0, 0, 40), "lowerarm01.R": (70, 0, 0)},
    # 11/27 '민수 뭐 찾는 것 같은데'가 허브에서 읽히도록: 상체를 숙여 상자 안을 뒤적임
    "search": {"spine03": (18, 0, 0), "spine02": (14, 0, 0), "spine01": (10, 0, 0), "neck01": (14, 0, 0), "head": (16, 0, 0),
               "upperarm01.L": (38, 0, -30), "upperarm01.R": (30, 0, 34), "lowerarm01.L": (28, 0, 0), "lowerarm01.R": (42, 0, 0)},
    # 12/7 엔딩에서 가까이 앉은 친구. 측정: 허벅지 x -90 = 앞으로 수평, 정강이 x +90 = 무릎을 굽힘, 척추 x - = 뒤로 기댐, y + = 왼쪽으로 틂
    "sit": {"upperleg01.L": (-86, 0, 0), "upperleg01.R": (-86, 0, 0), "lowerleg01.L": (84, 0, 0), "lowerleg01.R": (84, 0, 0),
            "spine01": (-5, 0, 0), "spine03": (-5, 0, 0), "neck01": (6, 0, 0),
            "upperarm01.L": (12, 0, -30), "upperarm01.R": (12, 0, 30), "lowerarm01.L": (50, 0, 0), "lowerarm01.R": (50, 0, 0)},
}
SIT_DZ = -0.335


def person(name, x, y, face_deg, sex="male", height=1.72, clothes=("male_casualsuit01", "shoes01"), hair="short02",
           pose="stand", colors=None, collection="CHR", night=False, age=None, dz=0.0, reach=None, split=0.98, keep_rig=False):
    """keep_rig=True (12/10): 메쉬로 굳히지 않고 뼈대를 남김 (컷 안에서 팔을 움직일 사람, 예: K2f-1 친구). 뼈대 = <이름>_rig, 뿌리 아래"""
    colors = colors or {}
    k = height / 1.75
    place = Matrix.Translation((x, y, dz)) @ Matrix.Rotation(math.radians(face_deg + 180), 4, "Z") @ Matrix.Scale(k, 4)   # 뿌리의 변환 (아래에서 뿌리에 그대로 넣음)
    for o in list(bpy.data.objects):
        if o.name == name or o.name.startswith(name + "_"):
            bpy.data.objects.remove(o, do_unlink=True)
    before = set(bpy.data.objects)
    bpy.ops.mpfb.create_human()
    basemesh = next(o for o in bpy.data.objects if o not in before and o.type == "MESH")
    # 체형(성별 · 나이): 이 MPFB 버전에는 set_character_value가 없어 매크로 값을 직접 넣고 다시 적용한다 (11/27)
    if age is not None or sex == "female":
        from bl_ext.blender_org.mpfb.entities.objectproperties import HumanObjectProperties
        from bl_ext.blender_org.mpfb.services.targetservice import TargetService
        HumanObjectProperties.set_value("gender", 1.0 if sex == "male" else 0.0, entity_reference=basemesh)
        if age is not None:
            HumanObjectProperties.set_value("age", age, entity_reference=basemesh)
        TargetService.reapply_macro_details(basemesh)
    bpy.context.view_layer.objects.active = basemesh
    bpy.ops.mpfb.add_standard_rig()
    bpy.context.view_layer.objects.active = basemesh
    for c in clothes:
        p = _asset("clothes", c)
        if p:
            bpy.ops.mpfb.load_library_clothes(filepath=p, object_type="Clothes", material_type="MAKESKIN")
    if hair:
        p = _asset("hair", hair)
        if p:
            bpy.ops.mpfb.load_library_clothes(filepath=p, object_type="Hair", material_type="MAKESKIN")
    rig = next((o for o in bpy.data.objects if o not in before and o.type == "ARMATURE"), None)
    hands = {}
    if rig:
        for bn, rot in (POSES.get(pose, {}) if isinstance(pose, str) else pose).items():
            b = rig.pose.bones.get(bn)
            if b:
                b.rotation_mode = "XYZ"; b.rotation_euler = Euler(tuple(math.radians(a) for a in rot))
        for side, world in (reach or {}).items():   # 손목을 장면의 한 점에 닿게: 사람은 아직 원점에 있으므로 그 점을 사람 기준으로 옮겨 IK 목표로 둠
            e = bpy.data.objects.new(f"_ik_{side}", None); bpy.context.scene.collection.objects.link(e)
            e.location = place.inverted() @ Vector(world)
            c = rig.pose.bones[f"lowerarm02.{side}"].constraints.new("IK"); c.target = e; c.chain_count = 4
        bpy.context.view_layer.update()
        dg0 = bpy.context.evaluated_depsgraph_get(); re = rig.evaluated_get(dg0)
        for side in ("L", "R"):
            w = re.pose.bones.get(f"wrist.{side}")
            if w:
                hands[side] = place @ (re.matrix_world @ ((w.head + w.tail) / 2))
    bpy.context.view_layer.update()
    # 메쉬로 굳히기: 몸·옷·머리를 평가된 메쉬로 복사, 원본과 리그는 지움
    kw = dict(t_dark=0.02, t_lit=0.16) if night else {}
    col = {"skin": colors.get("skin", "#C9A48A"), "top": colors.get("top", "#6E727A"), "bottom": colors.get("bottom", "#3A3D45"),
           "hair": colors.get("hair", "#1E2129"), "shoes": colors.get("shoes", "#1E2129")}
    dg = bpy.context.evaluated_depsgraph_get()
    new_objs = [o for o in bpy.data.objects if o not in before and o.type == "MESH"]
    parts = []
    for o in new_objs:
        if keep_rig:   # 원본 메쉬에 재질만 바꿔 그대로 씀 (뼈대 변형 유지)
            me = o.data
        else:
            me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
        n = o.name.lower()
        key = "hair" if ("hair" in n or hair and hair in n) else "shoes" if "shoe" in n else "skin" if o == basemesh else "top"
        me.materials.clear()
        if key == "top":   # 옷은 높이로 위아래 색을 나눈다 (허리 아래 = 하의)
            me.materials.append(toon(f"TOON_{name}_top", col["top"], **kw)); me.materials.append(toon(f"TOON_{name}_bottom", col["bottom"], **kw))
            zs = [v.co.z for v in me.vertices]; zc = min(zs) + (max(zs) - min(zs)) * 0.0 if zs else 0
            for p in me.polygons:
                p.material_index = 1 if (o.matrix_world @ me.vertices[p.vertices[0]].co).z < split else 0   # split: 윗옷/아랫옷 색 경계 높이 (셔츠 뒷자락이 내려오는 옷은 낮춤)
        else:
            me.materials.append(toon(f"TOON_{name}_{key}", col[key], **kw))
        for p in me.polygons:
            p.use_smooth = True
        if keep_rig:
            ob = o; ob.name = f"{name}_{key}_{len(parts)}"
            for uc in list(ob.users_collection): uc.objects.unlink(ob)
            coll(collection).objects.link(ob); parts.append(ob)
        else:
            ob = bpy.data.objects.new(f"{name}_{key}_{len(parts)}", me); coll(collection).objects.link(ob)
            ob.matrix_world = o.matrix_world.copy(); parts.append(ob)
    if keep_rig and rig:
        rig.name = f"{name}_rig"
        for uc in list(rig.users_collection): uc.objects.unlink(rig)
        coll(collection).objects.link(rig)
        for bn in [b for b in rig.pose.bones for c in b.constraints if c.type == "IK"]:
            for c in list(bn.constraints):
                if c.type == "IK": bn.constraints.remove(c)
        parts.append(rig)
    for o in [o for o in bpy.data.objects if o not in before and o not in parts]:
        bpy.data.objects.remove(o, do_unlink=True)
    root = bpy.data.objects.new(name, None); coll(collection).objects.link(root)
    for ob in parts:
        if keep_rig and ob.parent in parts:
            continue   # 뼈대 · 몸에 붙은 메쉬는 부모를 따라감
        ob.parent = root
    root.scale = (k, k, k); root.location = (x, y, dz); root.rotation_euler.z = math.radians(face_deg + 180)   # MPFB 사람은 -y를 봄. face_deg 0 = +y를 봄 (마네킹과 같은 규칙)
    for side, p in hands.items():
        root[f"hand_{side}"] = [round(v, 4) for v in p]
    root["placeholder"] = "사람 모델(MPFB, MakeHuman CC0). 이미지 생성 때 캐릭터 레퍼런스로 다듬음"
    return root
