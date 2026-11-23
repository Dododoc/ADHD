"""Blender 장면의 모든 CAM_ 카메라를 빠른 회색(Workbench)으로 렌더한다. 블록아웃 검수용.

사용 (Blender 백그라운드):
  blender.exe -b Art/Blender/mart/mart_layout_v01.blend --python Tools/blender_camera_sheet.py
출력: Art/Renders/{장면 이름}/cams/{카메라}.png  (640x360)
이어서 Tools/camera_sheet.sh 가 ffmpeg로 한 장(contact sheet)으로 합친다.
"""
import bpy, os

scene = bpy.context.scene
root = os.path.abspath(os.path.join(os.path.dirname(bpy.data.filepath), "..", "..", ".."))
out = os.path.join(root, "Art", "Renders", scene.name, "cams")
os.makedirs(out, exist_ok=True)

scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.color_type = "MATERIAL"
scene.display.shading.show_shadows = True
scene.display.shading.show_cavity = True
scene.render.resolution_x, scene.render.resolution_y = 640, 360
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"

cams = sorted((o for o in scene.objects if o.type == "CAMERA" and o.name.startswith("CAM_")), key=lambda o: o.name)
for cam in cams:
    scene.camera = cam
    scene.render.filepath = os.path.join(out, cam.name + ".png")
    bpy.ops.render.render(write_still=True)
    print("rendered", cam.name)
print("done", len(cams), out)
