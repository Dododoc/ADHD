"""할인 팔레트(1+1 안내판) 맨 위에 라면 묶음을 진열한다 (12/8 밤 2차).
사용자 결정: S1 생각을 "저기 라면 1+1 행사하네?"로. 팔레트에는 흰 상자만 있어 '라면 1+1'로 읽히지 않았고,
세일 꼬리('아 이거 담을까 말까')의 결과(M2)가 라면이라 팔레트에 라면이 보여야 이어짐.
시식대 라면 묶음과 같은 모델(PKG_ramen, 메시 공유)을 상자 맨 윗단(z 1.27) 위에 4 x 5 x 2단으로 둔다.
재질은 건드리지 않는다. 이미 놓았으면 아무것도 하지 않는다.

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_sale_ramen.py
"""
import bpy

TOP = 1.27                       # 팔레트 상자 맨 윗단 높이
X0, X1, Y0, Y1 = 2.01, 3.19, 4.715, 5.685
POLE = (2.25, 4.90)              # 안내판 기둥 자리 (이 칸은 비움)
COLS, ROWS, LAYERS = 4, 5, 2


def main():
    if bpy.data.objects.get("PROP_sale_ramen_00"):
        print("SALE_RAMEN already"); return
    src = bpy.data.objects["PROP_booth_ramen_0"]
    me = src.data
    sx, sy, sz = src.dimensions          # 로컬 크기 0.29 x 0.19 x 0.08 (회전 0이면 x로 길게 놓임)
    col = src.users_collection[0]
    dx, dy = (X1 - X0) / COLS, (Y1 - Y0) / ROWS
    n = 0
    for k in range(LAYERS):
        for i in range(COLS):
            for j in range(ROWS):
                cx, cy = X0 + dx * (i + 0.5), Y0 + dy * (j + 0.5)
                if abs(cx - POLE[0]) < dx / 2 and abs(cy - POLE[1]) < dy / 2:
                    continue
                o = bpy.data.objects.new(f"PROP_sale_ramen_{n:02d}", me)
                col.objects.link(o)
                o.rotation_euler = (0.0, 0.0, 0.0 if k == 0 else 0.03 * ((i + j) % 3 - 1))   # 윗단은 살짝 흐트러지게
                o.location = (cx, cy, TOP + sz * k + sz / 2)   # 높이는 아래에서 바닥에 맞춤
                n += 1
    bpy.context.view_layer.update()
    # 바닥이 상자 윗면에 닿게 맞춤
    for o in bpy.data.objects:
        if o.name.startswith("PROP_sale_ramen_"):
            zmin = min((o.matrix_world @ v.co).z for v in o.data.vertices)
            lay = round((o.location.z - TOP) / sz - 0.5)
            o.location.z += (TOP + sz * lay) - zmin
    bpy.ops.wm.save_mainfile()
    print("SALE_RAMEN saved", n, "packs", round(sx, 3), round(sy, 3), round(sz, 3))


main()
