"""프리비즈 .blend를 빠른 초안(Workbench, 640x360, 24fps)으로 컷마다 프레임을 뽑는다 (12/8). 브라우저 보기(previz_view.html)용.
사용자: 블렌더 화면으로 보기 힘들고, 컷을 골라 가며 보고 싶음.

  blender -b Art/Blender/previz/mart_previz.blend --python Tools/previz_quick_frames.py -- [컷ID ...]
  → python Tools/previz_assemble.py   (컷 영상 · 전체 영상 · Art/Video/previz/previz_view.html)

결과: Art/Video/previz/frames/<컷>/f_####.png, Art/Video/previz/<장면>_plan.json
정지 그림 컷은 한 장만. 파일은 저장하지 않는다.
"""
import bpy, json, os, sys, shutil, time

STILL_KEYS = ("정지 이미지", "근접 그림")
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
s = bpy.context.scene
scene = os.path.basename(bpy.data.filepath).split("_previz")[0]
root = os.path.abspath(os.path.join(os.path.dirname(bpy.data.filepath), "..", "..", ".."))
pv = os.path.join(root, "Art", "Video", "previz")
cuts = json.load(open(os.path.join(os.path.dirname(bpy.data.filepath), f"{scene}_previz_cuts.json"), encoding="utf-8"))
if argv:
    cuts = [c for c in cuts if c["cut"] in argv]


def node_color(m):
    """노드의 실제 색을 화면용 색으로 (Workbench는 화면용 색만 씀)."""
    if not m.use_nodes or not m.node_tree: return None
    ns = m.node_tree.nodes
    for n in ns:
        if n.type == "VALTORGB": return tuple(n.color_ramp.elements[-1].color)
    for n in ns:
        if n.type in ("BSDF_PRINCIPLED", "BSDF_DIFFUSE"): return tuple(n.inputs[0].default_value)
    for n in ns:
        if n.type == "EMISSION": return tuple(n.inputs[0].default_value)
    for n in ns:
        if n.type == "RGB": return tuple(n.outputs[0].default_value)
    return None


for m in bpy.data.materials:
    c = node_color(m)
    if c: m.diffuse_color = (c[0], c[1], c[2], 1.0)
s.render.engine = "BLENDER_WORKBENCH"
sh = s.display.shading; sh.light = "STUDIO"; sh.color_type = "MATERIAL"; sh.show_shadows = False; sh.show_cavity = False
s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = 640, 360, 100
im = s.render.image_settings; im.media_type = "IMAGE"; im.file_format = "PNG"; im.color_mode = "RGB"
s.render.use_overwrite = True

pp = os.path.join(pv, f"{scene}_plan.json")
plan = json.load(open(pp, encoding="utf-8")) if os.path.exists(pp) and argv else {}
t0 = time.time()
clk = bpy.data.objects.get("SET_clock_num"); clk0 = clk.data.body if clk else None
for n, c in enumerate(cuts, 1):
    cid = c["cut"]; d = os.path.join(pv, "frames", cid)
    if clk: clk.data.body = c.get("clock") or clk0   # 시간이 지난 컷(15:39 · 15:42). 글자는 키프레임이 안 됨 (12/9)
    shutil.rmtree(d, ignore_errors=True); os.makedirs(d)
    still = any(k in (c.get("how") or "") for k in STILL_KEYS)
    s.frame_start = c["frame"] + (c["frames"] // 2 if still else 0)
    s.frame_end = s.frame_start if still else c["frame"] + c["frames"] - 1
    s.render.filepath = os.path.join(d, "f_")
    bpy.ops.render.render(animation=True)
    for k, f in enumerate(sorted((x for x in os.listdir(d) if x.endswith(".png")), key=lambda x: int(x[2:-4]))):   # f_0720.png → f_0000.png. 숫자로 정렬 (12/9: 9999 → 10000을 넘는 컷은 글자 순서로 뒷부분이 앞에 옴)
        os.replace(os.path.join(d, f), os.path.join(d, f"tmp_{k:04d}.png"))
    for f in os.listdir(d):
        os.replace(os.path.join(d, f), os.path.join(d, f.replace("tmp_", "f_")))
    plan[cid] = {"sec": c["sec"], "frames": c["frames"], "fps": 24, "still": still, "how": c.get("how", ""), "note": c.get("note", ""), "title": c.get("title", "")}
    json.dump(plan, open(pp, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("QUICK", f"{n}/{len(cuts)}", cid, f"{(time.time() - t0) / 60:.1f}min", flush=True)
print("QUICK_DONE", scene, len(cuts), flush=True)
