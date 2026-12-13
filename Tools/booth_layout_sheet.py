"""화면 나누기 후보 그림 (12/12). 프로젝터 1대(LG HU715QW, 16:9, 최대 120인치 = 266×149cm)로 위 화면 + 아래 영상을 같이 쏠 때.
  python Tools/booth_layout_sheet.py <벽 가로cm> <벽 세로cm> <out.png> [화면 아래 끝 높이cm=48] [예시 영상=...mp4] [초=3.5]
프로젝터는 120인치로 쏘고 벽 폭만 씀(양옆 넘치는 곳은 검은 화면). 위 화면 그림과 문장은 자리 표시."""
import subprocess, io, random, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
WW, WH = float(sys.argv[1]), float(sys.argv[2]); OUT = sys.argv[3]
B = float(sys.argv[4]) if len(sys.argv) > 4 else 48
SRC = sys.argv[5] if len(sys.argv) > 5 else 'Art/Handoff/Upscaled_seedVR2_00001_.mp4'; T = sys.argv[6] if len(sys.argv) > 6 else '3.5'
PH = 149; K = 2.5; PADX = 70
vid = Image.open(io.BytesIO(subprocess.check_output(['ffmpeg', '-v', 'error', '-ss', T, '-i', SRC, '-frames:v', '1', '-vf', 'scale=1920:1080', '-f', 'image2pipe', '-vcodec', 'png', '-']))).convert('RGB')
F = lambda s: ImageFont.truetype('C:/Windows/Fonts/malgun.ttf', s); FB = lambda s: ImageFont.truetype('C:/Windows/Fonts/malgunbd.ttf', s)
TH = ["오늘 재밌겠다", "다들 벌써 와 있으려나", "맞다, 약을 못 먹었네", "뭐 사 오라고 했더라", "저건 뭐지?", "빨리 가야 하는데", "어쩔 수 없지...", "잠깐만", "고기는 샀나", "친구가 기다릴 텐데", "아 맞다"]
inch = lambda w, h: round((w * w + h * h) ** .5 / 2.54)

def art(w, h, seed=3, text_h=None):   # text_h: 문장은 위에서 이 높이까지만 (양옆은 바탕만)
    r = random.Random(seed); im = Image.new('RGB', (w, h), (12, 14, 30)); d = ImageDraw.Draw(im)
    for i in range(9):
        cx, cy = r.random() * w, r.random() * h; rad = r.randint(40, 110); c = r.choice([(60, 70, 170), (120, 60, 150), (40, 110, 150), (150, 90, 60)])
        d.ellipse((cx - rad, cy - rad * 0.6, cx + rad, cy + rad * 0.6), fill=c)
    im = im.filter(ImageFilter.GaussianBlur(38)); d = ImageDraw.Draw(im)
    th_ = text_h or h
    for i in range(max(3, int(w * th_ / 5200))):
        t = TH[r.randrange(len(TH))]; fs = r.choice([12, 14, 17]); tw = d.textlength(t, font=F(fs))
        if tw > w - 10 or th_ < fs + 8: continue
        a = r.choice([1, .7, .45]); d.text((4 + r.random() * (w - tw - 8), 3 + r.random() * max(1, th_ - fs - 8)), t, font=F(fs), fill=tuple(int(c * a) for c in (225, 230, 255)))
    return im

def panel(no, title, sub, vw, ratio, note, rec=False, side_black=False):
    """vw: 벽에 보이는 아래 영상 가로 cm. ratio: 보이는 영상의 가로/세로 (16/9면 안 자름)"""
    vh = vw / ratio; cut = max(0.0, 1 - (16 / 9) / ratio); uh = PH - vh
    W = int(WW * K) + PADX * 2; H = int(WH * K) + 175; im = Image.new('RGB', (W, H), (245, 245, 242)); d = ImageDraw.Draw(im)
    ox = PADX; oy = 92; fy = oy + WH * K; X = lambda x: ox + x * K; Y = lambda y: fy - y * K
    d.text((16, 8), f"{no}. {title}", font=FB(21), fill=(20, 90, 40) if rec else (20, 20, 20)); d.text((16, 38), sub, font=F(15), fill=(70, 70, 70))
    d.rectangle((X(0), Y(WH), X(WW), Y(0)), fill=(226, 226, 221)); d.rectangle((X(0), Y(B + PH), X(WW), Y(B)), fill=(0, 0, 0))
    im.paste(art(round(WW * K), round(PH * K), text_h=round(uh * K) - 24), (round(X(0)), round(Y(B + PH))))   # 미디어아트 바탕이 화면 전체에 깔리고 영상이 그 위에 놓임 (양옆도 같은 바탕)
    if side_black: d.rectangle((X(0), Y(B + vh), X(WW), Y(B)), fill=(0, 0, 0))   # 아래 영상 양옆을 비움
    d.text((X(0) + 6, Y(B + vh) - 21), f"위 화면 {round(WW)}×{round(uh)}cm", font=FB(14), fill=(255, 220, 120))
    ch = round(1080 * (1 - cut)); top = round((1080 - ch) * 0.7); src = vid.crop((0, top, 1920, top + ch))
    vx = (WW - vw) / 2; im.paste(src.resize((round(vw * K), round(vh * K)), Image.LANCZOS), (round(X(vx)), round(Y(B + vh))))
    d.rectangle((X(vx), Y(B + vh), X(vx + vw), Y(B)), outline=(255, 255, 255), width=2)
    lab = f"아래 영상 {round(vw)}×{round(vh)}cm"
    d.rectangle((X(vx) + 4, Y(B) - 27, X(vx) + 12 + d.textlength(lab, font=FB(14)), Y(B) - 4), fill=(0, 0, 0)); d.text((X(vx) + 8, Y(B) - 25), lab, font=FB(14), fill=(255, 255, 255))
    for xx in range(int(X(0)) - 40, int(X(WW)) + 40, 14): d.line((xx, Y(120), xx + 7, Y(120)), fill=(255, 60, 60), width=2)
    d.text((X(WW) + 5, Y(120) - 16), "눈높이", font=F(11), fill=(255, 60, 60)); d.text((X(WW) + 5, Y(120) + 2), "120cm", font=F(11), fill=(255, 60, 60))
    d.rectangle((X(0), Y(WH), X(WW), Y(0)), outline=(90, 90, 90), width=2); d.line((X(0) - 30, fy, X(WW) + 30, fy), fill=(60, 60, 60), width=3)
    tw, th = 176, 99; tx, ty = round(X(0)) + 10, round(Y(B)) + 12; t = vid.resize((tw, th))
    if cut > 0.005:
        t2 = Image.blend(t, Image.new('RGB', (tw, th), (0, 0, 0)), 0.72); k0 = round(top / 1080 * th); k1 = round((top + ch) / 1080 * th); t2.paste(t.crop((0, k0, tw, k1)), (0, k0)); t = t2
    im.paste(t, (tx, ty)); d.rectangle((tx, ty, tx + tw, ty + th), outline=(120, 120, 120))
    if cut > 0.005:
        d.rectangle((tx, ty + k0, tx + tw, ty + k1), outline=(255, 210, 0), width=2)
        d.text((tx + tw + 10, ty + 6), "원본 16:9에서 노란 칸만 씀", font=F(13), fill=(60, 60, 60)); d.text((tx + tw + 10, ty + 28), f"세로 {round(cut * 100)}%를 잘라냄", font=FB(14), fill=(180, 40, 40)); d.text((tx + tw + 10, ty + 52), "(자르는 위치는 컷마다 조정)", font=F(12), fill=(110, 110, 110))
    else:
        d.text((tx + tw + 10, ty + 6), "원본 16:9를 그대로 씀", font=F(13), fill=(60, 60, 60)); d.text((tx + tw + 10, ty + 28), "잘라내는 것 없음", font=FB(14), fill=(20, 90, 40))
    share = round((1 - vw * vh / (WW * PH)) * 100)
    d.text((16, fy + 10), note.format(uh=round(uh), side=round((WW - vw) / 2)), font=F(15), fill=(20, 90, 40) if rec else (60, 60, 60))
    if side_black: share = round(uh / PH * 100)
    v = round(vw * vh / (WW * PH) * 100)
    d.text((16, fy + 34), f"미디어아트가 화면의 {share}% · 영상 {v}%" + (f" · 빈 곳 {100 - share - v}%" if side_black else ""), font=FB(15), fill=(90, 60, 150))
    return im

R = 16 / 9
def shrink(no, frac, ratio=R, rec=False):
    vw = round(WW * frac); vh = vw / ratio; cutp = round(max(0, 1 - R / ratio) * 100)
    t = f"줄여서 가운데 ({inch(vw, vw / R)}인치 폭)" + (f" + 세로 {cutp}% 자름" if cutp else ", 자르지 않음")
    return panel(no, t, "미디어아트가 위와 양옆에서 영상을 감쌈", vw, ratio, "위 {uh}cm · 양옆 {side}cm씩" + (" · 영상이 온전함" if not cutp else ""), rec=rec)
P = [
    panel(1, "가로 가득, 세로 조금 자름 (2:1)", "영상이 가장 큼 · 양옆 없음", WW, 2.0, "위 {uh}cm. 손 · 머리가 거의 남음"),
    panel(2, "가로 가득, 세로 많이 자름 (2.4:1)", "양옆 없이 위 화면을 키움", WW, 2.4, "위 {uh}cm. 얼굴 · 손이 잘리는 컷이 생김"),
    shrink(3, 0.82),
    shrink(4, 0.70, rec=True),
    shrink(5, 0.62),
    shrink(6, 0.82, 2.0),
]
if len(sys.argv) > 7 and sys.argv[7] == "upper169":   # 위 화면이 벽 가로를 다 쓰는 16:9일 때 남는 높이에 아래 영상(16:9)
    vh0 = PH - WW / R; vw0 = vh0 * R
    P = [panel(1, "위 화면 16:9 가로 가득 + 아래 영상 16:9", f"위가 {round(WW)}×{round(WW / R)}cm를 쓰고, 남는 높이 {round(vh0)}cm에 아래 영상", vw0, R, "위 {uh}cm · 아래 영상 양옆 {side}cm씩 비움 (" + f"{inch(vw0, vh0)}인치)", side_black=True)]
    P[0].save(OUT); print(P[0].size, round(vw0, 1), round(vh0, 1)); sys.exit()
if len(sys.argv) > 7 and sys.argv[7] == "half":   # 위 · 아래가 높이를 절반씩
    hh = PH / 2; vw0 = hh * R
    P = [panel(1, "절반씩 · 아래 영상 16:9, 양옆 비움", f"위 · 아래 높이 {round(hh)}cm씩", vw0, R, "아래 영상 " + f"{inch(vw0, hh)}인치" + " · 양옆 {side}cm씩 비움", side_black=True),
         panel(2, "절반씩 · 아래 영상 16:9, 양옆은 미디어아트", "양옆까지 미디어아트 바탕이 이어짐", vw0, R, "아래 영상 " + f"{inch(vw0, hh)}인치" + " · 양옆 {side}cm씩 미디어아트"),
         panel(3, "절반씩 · 아래 영상을 가로 가득 (세로 자름)", f"영상을 {WW / hh:.1f}:1로 잘라 벽 폭을 다 씀", WW, WW / hh, "양옆 없음 · 얼굴 · 손이 잘리는 컷이 생김")]
    if len(sys.argv) > 8: P[int(sys.argv[8]) - 1].save(OUT); sys.exit()   # 한 칸만
    pw, ph = P[0].size; O = Image.new('RGB', (pw * 3 + 40, ph + 10), (245, 245, 242))
    for i, p in enumerate(P): O.paste(p, (i * (pw + 20), 0))
    O.save(OUT); print(O.size, round(vw0, 1), round(hh, 1)); sys.exit()
pw, ph = P[0].size; O = Image.new('RGB', (pw * 3 + 40, ph * 2 + 70), (245, 245, 242)); d = ImageDraw.Draw(O)
d.text((16, 12), f"화면 나누기 후보 — 프로젝터 1대 (120인치로 쏘고 벽 {round(WW)}cm 폭만 사용, 쓸 수 있는 화면 {round(WW)}×{PH}cm) · 밝은 회색 = 벽 {round(WW)}×{round(WH)}cm · 위 화면 그림은 자리 표시", font=FB(17), fill=(40, 40, 40))
for i, p in enumerate(P): O.paste(p, ((i % 3) * (pw + 20), 50 + (i // 3) * (ph + 10)))
O.save(OUT); print(O.size)
