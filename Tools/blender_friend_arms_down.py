"""마트 친구(CHR_friend)의 팔을 내린다 (12/9, 렌더 점검: 계산대에서 카트 옆에 서 있는 친구가 두 손을 가슴 앞으로 내민 채 허공에 떠 있음).
친구 메시는 MPFB에서 구워 둔 것이라 뼈대가 없다. 팔꿈치(가슴 높이 z 1.15, 몸 앞 y 0)에서 앞으로 뻗은 아래팔 · 손 정점(피부)만
x축으로 돌려 아래로 늘어뜨린다. 팔꿈치 가까이는 조금만 돌려 이음매가 찢어지지 않게 한다.
한 번만 적용한다 (CHR_friend["arms_down"] 표시).

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_friend_arms_down.py
"""
import bpy, math

ANGLE = 72.0          # 도. 90이면 바로 아래, 72면 손이 몸 앞에 조금 남음
PIVOT_Y, PIVOT_Z = 0.0, 1.15


def _w(y):
    t = min(1.0, max(0.0, (PIVOT_Y - y) / 0.09))   # 팔꿈치(y 0)에서 0, 앞으로 9cm부터 1
    return t * t * (3 - 2 * t)


def main():
    r = bpy.data.objects["CHR_friend"]
    if r.get("arms_down"):
        print("ARMS already"); return
    inv = r.matrix_world.inverted(); n = 0
    for m in [c for c in r.children if c.type == "MESH" and "_skin" in c.name]:   # 윗옷은 건드리지 않음 (가슴 옆이 같이 돌아 부풂)
        if m.data.users > 1:
            m.data = m.data.copy()
        to_r = inv @ m.matrix_world; to_m = to_r.inverted()
        P = [to_r @ v.co for v in m.data.vertices]
        nb = [[] for _ in P]
        for e in m.data.edges:
            i, j = e.vertices; nb[i].append(j); nb[j].append(i)
        ok = lambda i: P[i].y < PIVOT_Y - 0.005 and abs(P[i].x) > 0.08 and 0.9 < P[i].z < 1.4
        # 손끝(앞으로 30cm 넘게 나온 정점)에서 모서리로 이어진 아래팔만 고른다. 가슴 · 어깨 살은 팔꿈치(y 0) 뒤로 이어져 있어 안 잡힘
        todo = [i for i, p in enumerate(P) if p.y < -0.3 and ok(i)]; arm = set(todo)
        while todo:
            i = todo.pop()
            for j in nb[i]:
                if j not in arm and ok(j):
                    arm.add(j); todo.append(j)
        for i in arm:
            p = P[i]; a = math.radians(ANGLE) * _w(p.y)
            dy, dz = p.y - PIVOT_Y, p.z - PIVOT_Z
            p.y = PIVOT_Y + dy * math.cos(a) - dz * math.sin(a)
            p.z = PIVOT_Z + dy * math.sin(a) + dz * math.cos(a)
            m.data.vertices[i].co = to_m @ p; n += 1
        m.data.update()
    r["arms_down"] = ANGLE
    bpy.ops.wm.save_mainfile()
    print("ARMS saved", n)


main()
