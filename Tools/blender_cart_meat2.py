"""카트 속 고기 두 팩을 더 둔다: '넉넉히 담자'(m_plenty)는 네 팩 (12/9, 사용자 메모 M1-3w: 넉넉히 담자면서 똑같이 두 팩만 담음).
PROP_cartvar2_meat(삼겹살) · PROP_cartvar2_xmeat(목살)는 원래 두 팩과 메시 · 재질 · 부모(PROP_cart)를 같이 쓰고, 옆과 위에 겹쳐 놓는다.
숨겨 두고 컷의 show가 켠다. 이미 있으면 아무것도 하지 않는다. 재질은 건드리지 않는다.

  blender -b Art/Blender/mart/mart_layout_v02.blend --python Tools/blender_cart_meat2.py
"""
import bpy, math

# 이름: (원본, 카트 기준 위치 이동, z 회전 더함(도))
NEW = {"PROP_cartvar2_meat": ("PROP_cartvar_meat", (-0.2, 0.08, 0.0), 9.0),
       "PROP_cartvar2_xmeat": ("PROP_cartvar_xmeat", (-0.16, -0.1, 0.085), -12.0)}


def main():
    if bpy.data.objects.get("PROP_cartvar2_meat"):
        print("CART_MEAT2 already"); return
    for name, (src, d, rz) in NEW.items():
        s = bpy.data.objects[src]
        o = bpy.data.objects.new(name, s.data)
        for c in s.users_collection: c.objects.link(o)
        o.parent = s.parent; o.matrix_parent_inverse = s.matrix_parent_inverse.copy()
        o.rotation_mode = s.rotation_mode; o.rotation_euler = s.rotation_euler.copy(); o.rotation_euler.z += math.radians(rz)
        o.scale = s.scale.copy(); o.location = (s.location.x + d[0], s.location.y + d[1], s.location.z + d[2])
        o.hide_render = s.hide_render; o.hide_viewport = s.hide_viewport
    bpy.ops.wm.save_mainfile()
    print("CART_MEAT2 saved", list(NEW))


main()
