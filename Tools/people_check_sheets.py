"""사람 확인 시트 (12/11 밤): 렌더 영상 위에 '이 기둥 = 누구' 이름표를 그려 사용자가 확인.
  python Tools/people_check_sheets.py <렌더 폴더> [장면=mart] [컷 ...]
결과: Art/Video/previz/review/people_<장면>/<컷>.png  (사람이 나오는 때 최대 4장, 이름표 = 상자 + 한글 이름)
상자는 Blender에서 잰 화면 위치 (<장면>_people_in_cuts.json). 렌더 영상은 컷 시작 = 0초.
"""
import json, os, subprocess, sys
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
src = sys.argv[1]; scene = sys.argv[2] if len(sys.argv) > 2 else "mart"; only = set(sys.argv[3:])
people = json.load(open(os.path.join(ROOT, "Art", "Blender", "previz", f"{scene}_people_in_cuts.json"), encoding="utf-8"))
out = os.path.join(ROOT, "Art", "Video", "previz", "review", f"people_{scene}"); os.makedirs(out, exist_ok=True)
KO = {"staff_butcher": "정육 직원", "staff_sample": "시식 직원", "staff_cashier": "계산원", "friend": "친구", "k2ffriend": "친구",
      "shopper_fridge": "손님 단발 여자", "shopper_queue": "손님 회색티 남자", "shopper_toy": "손님 회청셔츠 남자", "shopper_wall": "손님 긴머리 여자",
      "friend_minsu": "민수", "friend_b": "친구 B", "friend_c": "친구 C"}
COL = {"staff": (255, 140, 0), "friend": (40, 200, 90), "shopper": (60, 120, 255)}
try: font = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 34)
except Exception: font = ImageFont.load_default()

for cut, d in people.items():
    if only and cut not in only: continue
    mp4 = os.path.join(src, f"{cut}.mp4")
    if not d or not os.path.exists(mp4): continue
    times = sorted({b[0] for v in d.values() for b in v["boxes"]})
    # 보이는 사람 수가 많은 때를 고르게 4장
    score = {t: sum(1 for v in d.values() for b in v["boxes"] if b[0] == t) for t in times}
    picks = sorted(sorted(times, key=lambda t: -score[t])[:12])
    picks = [picks[int(i * (len(picks) - 1) / 3)] for i in range(4)] if len(picks) >= 4 else picks
    picks = sorted(set(picks))
    tiles = []
    for t in picks:
        png = os.path.join(out, f"_{cut}_{t}.png")
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-ss", str(t), "-i", mp4, "-frames:v", "1", png], check=True)
        im = Image.open(png).convert("RGB"); W, H = im.size; dr = ImageDraw.Draw(im)
        for nm, v in d.items():
            for b in v["boxes"]:
                if b[0] != t: continue
                c = COL["staff"] if nm.startswith("staff") else (COL["friend"] if "friend" in nm or nm in ("friend_minsu",) else COL["shopper"])
                x0, y0, x1, y1 = b[1] * W, b[2] * H, b[3] * W, b[4] * H
                dr.rectangle([x0, y0, x1, y1], outline=c, width=3)
                lab = KO.get(nm, nm); tw = dr.textlength(lab, font=font)
                ty = max(0, y0 - 28); dr.rectangle([x0, ty, x0 + tw + 8, ty + 26], fill=c); dr.text((x0 + 4, ty + 1), lab, fill=(255, 255, 255), font=font)
        dr.text((10, H - 34), f"{cut}  {t:.1f}s", fill=(255, 255, 0), font=font)
        tiles.append(im.resize((W // 2, H // 2))); os.remove(png)
    if not tiles: continue
    w, h = tiles[0].size; sheet = Image.new("RGB", (w * 2, h * ((len(tiles) + 1) // 2)), "black")
    for i, im in enumerate(tiles): sheet.paste(im, ((i % 2) * w, (i // 2) * h))
    sheet.save(os.path.join(out, f"{cut}.png")); print("SHEET", cut, len(tiles))
