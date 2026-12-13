"""팀원 Higgsfield 시험 묶음 (12/11): 안내문 · 문장 · 참조 그림 · 바탕 렌더 · 지난 결과 · 한 번에 뽑기 묶음을 한 폴더 + zip으로.

  python Tools/handoff/make_higgsfield_bundle.py
결과: Art/Handoff/mart_higgsfield_1211/ 와 .zip
"""
import os, shutil, json

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
NAME = "mart_higgsfield_1211"
OUT = os.path.join(ROOT, "Art", "Handoff", NAME)
J = lambda *p: os.path.join(ROOT, *p)

FILES = {
    "HIGGSFIELD_안내문.md": J("Tools", "handoff", "HIGGSFIELD_안내문_mart.md"),
    "prompts.txt": J("Tools", "handoff", "HIGGSFIELD_prompts_mart.txt"),
    "oneshot_groups.json": J("Art", "Blender", "previz", "mart_oneshot_groups.json"),
    "refs/style/mart_tone_style_card.png": J("Art", "Concept", "mart_tone", "mart_tone_style_card.png"),
    "refs/style/mart_tone_full.jpg": J("Art", "Concept", "mart_tone", "mart_tone_1210.jpg"),
    "base/S0-2.mp4": J("Art", "Video", "test_1211", "render", "S0-2.mp4"),
    "base/S1-1.mp4": J("Art", "Video", "test_1210", "render", "S1-1.mp4"),
    "base/S0-2+S1-1.mp4": J("Art", "Video", "test_1211", "render", "S0-2+S1-1.mp4"),
    "results_1210/S1-1_kedit_1210.mp4": J("Art", "Video", "test_1210", "gen", "S1-1_kedit_1210.mp4"),
    "results_1210/S0-2_kedit_1210.mp4": J("Art", "Video", "test_1210", "gen", "S0-2_kedit_1210.mp4"),
    "results_1210/S0-2_kedit_1210_t2.mp4": J("Art", "Video", "test_1210", "gen", "S0-2_kedit_1210_t2.mp4"),
    "results_1210/seam_t1_preview.mp4": J("Art", "Video", "test_1210", "gen", "seam_t1_preview.mp4"),
    "results_1210/seam_t2_preview.mp4": J("Art", "Video", "test_1210", "gen", "seam_t2_preview.mp4"),
}
CHR = J("Art", "Concept", "characters")

if os.path.exists(OUT):
    shutil.rmtree(OUT)
missing = []
for dst, src in FILES.items():
    if not os.path.exists(src):
        missing.append(src); continue
    d = os.path.join(OUT, dst); os.makedirs(os.path.dirname(d), exist_ok=True); shutil.copy2(src, d)
os.makedirs(os.path.join(OUT, "refs", "characters"), exist_ok=True)
for f in sorted(os.listdir(CHR)):
    if f.startswith("CHR_") and "_sheet" in f and f.endswith(".png"):
        shutil.copy2(os.path.join(CHR, f), os.path.join(OUT, "refs", "characters", f))
os.makedirs(os.path.join(OUT, "결과"), exist_ok=True)
z = shutil.make_archive(OUT, "zip", OUT)
print("MISSING", missing)
print("BUNDLE", z, round(os.path.getsize(z) / 1e6, 1), "MB")
