"""팀원 PC용 컷 렌더 (12/8). 프리비즈 .blend 하나를 컷마다 MP4 한 개로 렌더한다. 끝난 컷은 건너뛰어서 중간에 꺼도 다시 켜면 이어 간다.

  blender.exe -b mart_previz_render.blend --python render_cuts.py --               (전체)
  blender.exe -b mart_previz_render.blend --python render_cuts.py -- --test        (시험: 여기저기 5컷의 3프레임만, 1/4 크기 → renders_test/)
  blender.exe -b mart_previz_render.blend --python render_cuts.py -- M1-2 K1-1     (고른 컷만)

결과: .blend 옆 renders/<컷ID>.mp4 (1280x720, 24fps, H.264), renders/render_log.txt
12/9: 검토 · 메모용과 Seedance 움직임 참고 영상용이라 720p · 16샘플 (1080p · 32샘플보다 3~4배 빠름). 최종 그림이 필요한 컷만 따로 1080p로
컷 목록은 .blend 안의 텍스트 'previz_cuts.json'(없으면 옆의 같은 이름 파일)에서 읽는다.
"""
import bpy, json, os, sys, time, glob

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
TEST = "--test" in argv
PICK = [a for a in argv if not a.startswith("--")]

s = bpy.context.scene
here = os.path.dirname(bpy.data.filepath)
txt = bpy.data.texts.get("previz_cuts.json")
data = json.loads(txt.as_string()) if txt else json.load(open(os.path.join(here, "previz_cuts.json"), encoding="utf-8"))
cuts = data["cuts"] if isinstance(data, dict) else data
if PICK:
    cuts = [c for c in cuts if c["cut"] in PICK]
elif TEST:
    cuts = cuts[::12]   # 여기저기서 5컷

out = os.path.join(here, "renders_test" if TEST else "renders")
os.makedirs(out, exist_ok=True)
log = open(os.path.join(out, "render_log.txt"), "a", encoding="utf-8")


def say(*a):
    line = time.strftime("%H:%M:%S ") + " ".join(str(x) for x in a)
    print(line, flush=True); log.write(line + "\n"); log.flush()


r = s.render
r.resolution_x, r.resolution_y = 1280, 720
r.resolution_percentage = 25 if TEST else 100
r.fps = 24; r.fps_base = 1.0
r.use_motion_blur = False
s.eevee.taa_render_samples = 8 if TEST else 16
im = r.image_settings
im.media_type = "VIDEO"; im.file_format = "FFMPEG"
r.ffmpeg.format = "MPEG4"; r.ffmpeg.codec = "H264"
r.ffmpeg.constant_rate_factor = "HIGH"; r.ffmpeg.ffmpeg_preset = "GOOD"; r.ffmpeg.gopsize = 12
r.ffmpeg.audio_codec = "NONE"
r.use_overwrite = True; r.use_placeholder = False

total = sum(min(c["frames"], 3) if TEST else c["frames"] for c in cuts)
done_frames, rendered, t0 = 0, 0, time.time()
say("START", len(cuts), "cuts", total, "frames", "TEST" if TEST else "FULL", "->", out)
for n, c in enumerate(cuts, 1):
    cid = c["cut"]; final = os.path.join(out, f"{cid}.mp4")
    nf = min(c["frames"], 3) if TEST else c["frames"]
    if os.path.exists(final) and os.path.getsize(final) > 0:
        say(f"[{n}/{len(cuts)}] {cid} SKIP (already done)"); done_frames += nf; continue
    for old in glob.glob(os.path.join(out, f"_part_{cid}_*")):
        os.remove(old)
    s.frame_start = c["frame"]; s.frame_end = c["frame"] + nf - 1
    r.filepath = os.path.join(out, f"_part_{cid}_")
    t1 = time.time()
    bpy.ops.render.render(animation=True)
    parts = sorted(glob.glob(os.path.join(out, f"_part_{cid}_*.mp4")))
    if not parts:
        say(f"[{n}/{len(cuts)}] {cid} ERROR no video written"); continue
    os.replace(parts[-1], final)
    done_frames += nf; rendered += nf
    per = (time.time() - t1) / nf
    left = (total - done_frames) * (time.time() - t0) / max(rendered, 1) / 60
    say(f"[{n}/{len(cuts)}] {cid} OK {nf} frames, {per:.1f}s/frame, about {left:.0f} min left")
missing = [c["cut"] for c in cuts if not os.path.exists(os.path.join(out, c["cut"] + ".mp4"))]
if missing:
    say("NOT_DONE", len(missing), "cuts missing:", " ".join(missing), "-> run again")
else:
    say("ALL_DONE", len(cuts), "cuts in", f"{(time.time() - t0) / 60:.0f} min", "->", out)
