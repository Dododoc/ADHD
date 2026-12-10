"""전체 컷 점검용 (12/10): 컷마다 고르게 8장만 빠른 초안(Workbench, 480x270)으로 뽑는다. 파일은 저장하지 않는다.

previz_quick_frames.py는 모든 프레임을 뽑아 오래 걸리고 용량이 크다 (마트+캠핑장 2만 5천 장).
동선 · 사람 자리 · 시선 · 든 물건 · 카트를 훑어보는 데는 컷당 8장이면 충분하다.

  blender -b Art/Blender/previz/{mart|camp}_previz.blend --python Tools/previz_review_frames.py [-- 컷ID ...]
  → Art/Video/previz/review/<장면>/<컷>_<k>.png  (k = 0..7, 시간 순)
  → 묶기: Tools/previz_review_sheets.sh <장면>  (컷마다 4x2 한 장: review/<장면>/sheet_<컷>.png)
"""
import bpy, json, os, sys, shutil, time

N = 8
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
s = bpy.context.scene
scene = os.path.basename(bpy.data.filepath).split("_previz")[0]
root = os.path.abspath(os.path.join(os.path.dirname(bpy.data.filepath), "..", "..", ".."))
cuts = json.load(open(os.path.join(os.path.dirname(bpy.data.filepath), f"{scene}_previz_cuts.json"), encoding="utf-8"))
if argv: cuts = [c for c in cuts if c["cut"] in argv]
out = os.path.join(root, "Art", "Video", "previz", "review", scene)
if not argv: shutil.rmtree(out, ignore_errors=True)
os.makedirs(out, exist_ok=True)

def node_color(m):
    """previz_quick_frames.py와 같은 화면용 색 (Workbench는 화면용 색만 씀)."""
    if not m.use_nodes or not m.node_tree: return None
    ns = m.node_tree.nodes
    for t in ("VALTORGB",):
        for n in ns:
            if n.type == t: return tuple(n.color_ramp.elements[-1].color)
    for n in ns:
        if n.type in ("BSDF_PRINCIPLED", "BSDF_DIFFUSE", "EMISSION"): return tuple(n.inputs[0].default_value)
    for n in ns:
        if n.type == "RGB": return tuple(n.outputs[0].default_value)
    return None


for m in bpy.data.materials:
    c = node_color(m)
    if c: m.diffuse_color = (c[0], c[1], c[2], 1.0)
s.render.engine = "BLENDER_WORKBENCH"
sh = s.display.shading; sh.light = "STUDIO"; sh.color_type = "MATERIAL"; sh.show_shadows = False; sh.show_cavity = False
s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = 480, 270, 100
im = s.render.image_settings; im.media_type = "IMAGE"; im.file_format = "PNG"; im.color_mode = "RGB"

clk = bpy.data.objects.get("SET_clock_num"); clk0 = clk.data.body if clk else None
t0 = time.time()
for n, c in enumerate(cuts, 1):
    if clk: clk.data.body = c.get("clock") or clk0
    a, L = c["frame"], c["frames"]
    for k in range(N):
        s.frame_set(a + round(k * (L - 1) / (N - 1)))
        s.render.filepath = os.path.join(out, f"{c['cut']}_{k}.png")
        bpy.ops.render.render(write_still=True)
    print("REVIEW", f"{n}/{len(cuts)}", c["cut"], f"{(time.time() - t0) / 60:.1f}min", flush=True)
json.dump([{k: c.get(k) for k in ("cut", "sec", "title", "note", "how")} for c in cuts],
          open(os.path.join(out, "cuts.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("REVIEW_DONE", scene, len(cuts), flush=True)
