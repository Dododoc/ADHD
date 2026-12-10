"""콘티(컷마다 시작 · 끝 그림)를 프리비즈 장면의 첫 · 끝 프레임에서 뽑는다 (12/8 밤).
예전 콘티(Tools/blender_cut_frames.py render_cuts)는 컷 파일의 자세만 보고 따로 그려서, 프리비즈 엔진의 규칙
(손에 든 물건 자리 · 카트 자리 · 이어받는 자세 · 숨김/보임)이 빠져 프리비즈 영상과 그림이 달랐다
(예: M1-2 시작은 고기가 화면을 꽉 채움, K2a-1은 K2-1a 끝보다 훨씬 가까움). 이제 프리비즈와 같은 그림이 나온다.
렌더 설정(EEVEE · 재질 · 색)은 프리비즈 파일 그대로, 크기 · 샘플만 예전 콘티와 같게. 파일은 저장하지 않는다.

  blender -b Art/Blender/previz/mart_previz.blend --python Tools/previz_conti.py -- [컷ID ...]

결과: Art/Renders/conti/{컷}_start.png, {컷}_end.png (정지 그림 컷은 두 장이 같은 프레임)
"""
import bpy, json, os, sys, time

PCT, SAMPLES = 19, 8                      # 예전 콘티와 같은 크기 · 샘플 (2560x1440의 19%)
STILL_KEYS = ("정지 이미지", "근접 그림")
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
s = bpy.context.scene
scene = os.path.basename(bpy.data.filepath).split("_previz")[0]
root = os.path.abspath(os.path.join(os.path.dirname(bpy.data.filepath), "..", "..", ".."))
out = os.path.join(root, "Art", "Renders", "conti"); os.makedirs(out, exist_ok=True)
cuts = json.load(open(os.path.join(os.path.dirname(bpy.data.filepath), f"{scene}_previz_cuts.json"), encoding="utf-8"))
if argv:
    cuts = [c for c in cuts if c["cut"] in argv]

s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = 2560, 1440, PCT
try:
    s.eevee.taa_render_samples = SAMPLES
except AttributeError:
    pass
im = s.render.image_settings; im.media_type = "IMAGE"; im.file_format = "PNG"; im.color_mode = "RGB"
print("CONTI engine", s.render.engine, flush=True)
t0 = time.time()
clk = bpy.data.objects.get("SET_clock_num"); clk0 = clk.data.body if clk else None
for n, c in enumerate(cuts, 1):
    if clk: clk.data.body = c.get("clock") or clk0   # 시간이 지난 컷(15:39 · 15:42). 글자는 키프레임이 안 됨 (12/9)
    still = any(k in (c.get("how") or "") for k in STILL_KEYS)
    a, b = c["frame"], c["frame"] + c["frames"] - 1
    if still:
        a = b = c["frame"] + c["frames"] // 2
    for which, f in (("start", a), ("end", b)):
        s.frame_set(f)
        s.render.filepath = os.path.join(out, f"{c['cut']}_{which}.png")
        bpy.ops.render.render(write_still=True)
    print("CONTI", f"{n}/{len(cuts)}", c["cut"], f"{(time.time() - t0) / 60:.1f}min", flush=True)
print("CONTI_DONE", scene, len(cuts), flush=True)
