"""레이아웃 JSON의 cameras 값(위치·목표·초점거리)을 열린 Blender 장면의 CAM_ 카메라에 다시 적용하고 저장한다.

사용 (Blender 백그라운드, 파일이 다른 Blender에서 열려 있지 않을 때):
  blender.exe -b Art/Blender/mart/mart_layout_v01.blend --python Tools/blender_sync_cameras.py
BlenderMCP로 열린 장면에 적용할 때는 이 파일 내용을 그대로 실행해도 된다.
"""
import bpy, json, os
from mathutils import Vector

scene = bpy.context.scene
root = os.path.abspath(os.path.join(os.path.dirname(bpy.data.filepath), "..", "..", ".."))
L = json.load(open(os.path.join(root, "Art", "Blender", "layout", f"{scene.name}_layout.json"), encoding="utf-8"))
col = bpy.data.collections.get("CAM")
for c in L["cameras"]:
    ob = bpy.data.objects.get(c["id"])
    if ob is None:
        cd = bpy.data.cameras.new(c["id"]); cd.sensor_width = 36; cd.sensor_fit = "HORIZONTAL"
        ob = bpy.data.objects.new(c["id"], cd); (col or scene.collection).objects.link(ob)
    ob.data.lens = c["focal"]
    ob.location = Vector(c["pos"])
    ob.rotation_euler = (Vector(c["target"]) - ob.location).to_track_quat("-Z", "Y").to_euler()
    ob["use"] = c["use"]
bpy.ops.wm.save_mainfile()
print("synced", len(L["cameras"]), "cameras")
