"""A 방식 이미지 생성 작업표: 회색 키프레임마다 첨부할 그림, 프롬프트, 저장 이름, 만드는 순서.

입력: Art/Renders/keyframes/{mart,camp}/{컷}_{start|end}.png (blender_cut_frames.render_cuts_async(..., grey=True)로 만듦)
출력: Art/Renders/keyframes/manifest.html (작업표, 체크 · 복사 버튼), Art/Renders/keyframes/manifest.json (영상 단계에서 씀)
사용: python Tools/build_keyframe_manifest.py

규칙
- 같은 화면(앞 컷의 끝 = 다음 컷의 시작, 허브 공유)은 이미지를 한 번만 만들고 같이 쓴다 (회색 렌더를 비교해 자동으로 묶음).
- 그림체는 11/27에 고정: 저폴리 3D, 물건마다 몇 개의 색 면, 외곽선 · 질감 없음 (시험 기록 `Art/Renders/keyframes/style_test_v4.md`).
  기준 이미지는 장면별 허브 두 장(HUB_LOCKED). 허브는 다시 만들지 않고, 나머지 모든 이미지에 3번 첨부로 붙인다.
- 조명 문장은 장면마다 다르다: 마트 = 불이 다 켜진 낮의 매장(바닥은 밝은 회색), 캠핑 = 밤(불빛 주변만), 차 안 · 주차장 = 낮 / 해 질 녘.
- 끝 프레임에는 같은 컷의 시작 결과도 붙인다.
- 손: 폰 · 물건을 든 프레임과 카트를 미는 프레임은 프롬프트에 손을 넣는다 (회색 후드 소매, 맨손).
- 카트: 바구니의 먼 쪽 테두리를 모델이 손잡이로 잘못 읽으므로(시험 v2~v6), 카트 구조를 글로 적고 허브를 따라가게 한다.
"""
import base64, html, io, json, os
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
KF = os.path.join(ROOT, "Art", "Renders", "keyframes")
FLOW = json.load(open(os.path.join(ROOT, "Assets", "_Project", "Data", "flow.json"), encoding="utf-8"))
CUTS = {}
for sc in ("mart", "camp"):
    for c in json.load(open(os.path.join(ROOT, "Art", "Blender", "layout", f"{sc}_cuts.json"), encoding="utf-8"))["cuts"]:
        c["_scene"] = sc
        CUTS[c["id"]] = c

# 고정한 허브(스타일 기준). 값 = 시험에서 고른 원본 파일. 저장 이름(Mxx_/Cxx_)으로 복사해 두고 다시 만들지 않는다.
HUB_LOCKED = {"mart": "Art/Renders/keyframes/mart/styled/M01_S1-1_end_v8.png",
              "camp": "Art/Renders/keyframes/camp/styled/C01_C0-2_end_v2.png"}
STYLE_TXT = ("Render it as a stylized low-poly 3D scene with the look of a cinematic indie adventure game: simple faceted geometry, "
             "each object shaded with only a few broad blocks of colour, semi-flat shading with soft gradients coming from the lights, "
             "no outlines, no line art, no surface textures, no reflections on the floor, no small printed details on packages or labels.")
LIGHTING = {
    "mart": ("It is mid-afternoon inside a large supermarket with every light switched on. The floor is a pale warm grey and must never be "
             "blue, navy or dark; shelves, counters and walls are off-white and light grey. Contrast comes from colour and from small crisp "
             "slate-blue shadows under shelves and objects, not from darkening the room. Wherever the ceiling is visible it is deep navy with "
             "bright white light strips, and wherever the butcher counter is visible it is washed in strong amber light from its hanging lamps. "
             "Colours are rich but slightly muted: saturated orange on labels and cartons, clear red, deep red meat, against navy, slate blue "
             "and off-white."),
    "camp": ("It is night at a campsite: most of the frame stays in deep navy darkness, and warm amber light comes only from the light sources "
             "that are visible (campfire, hanging lantern, string lights, glowing tents), pooling softly on the ground around them, with a "
             "faint haze in the air. Muted, slightly desaturated palette: deep navy, dark slate, off-white, warm amber, and a dull red for meat."),
    "day": ("It is a clear morning in daylight: soft natural light, pale greys and off-white, a warm cream on sunlit walls, and slate-blue "
            "shadows with clear shapes. The inside of the car, where it is visible, is dark navy and charcoal. Muted, slightly desaturated colours."),
    "dusk": ("It is dusk, seen from inside a car: the car interior is deep navy and charcoal, almost a silhouette, and the sky outside fades "
             "from dusty rose down to orange at the horizon, with trees as flat dark silhouettes. Muted, slightly desaturated colours."),
}
LIGHT_BY_CUT = {"K3-2": "dusk"}   # 좌표 파일만으로는 알 수 없는 조명
TEXTS = {"mart": 'No readable text except the clock "15:02" and the "1+1" sign if they are visible',
         "day": "No readable text", "camp": "No readable text", "dusk": "No readable text"}
HAND = {
    "phone": "My right hand holds a smartphone at chest height, seen from my own eyes, thumb resting on the lower edge; the phone screen is a plain, evenly dark surface with nothing on it (ignore whatever is drawn on the screen in image 2; the content is added later)",
    "meat_a": "Both of my hands hold a pack of sliced pork belly at chest height", "meat_b": "Both of my hands hold a pack of pork neck at chest height",
    "ramen": "Both of my hands hold a five-pack of instant ramen at chest height", "toybox": "Both of my hands hold a toy block box at chest height",
    "catdoll": "Both of my hands hold a small plush cat doll at chest height, its face toward me",
    "can": "My right hand holds a drink can at chest height", "samplecup": "My right hand holds a small paper sample cup of ramen",
    "tongs": "My right hand holds metal grill tongs over the grill",
}
ONE_HAND = {"phone", "can", "samplecup", "tongs"}
SLEEVE = ("Simple low-poly hands with a flat skin tone and grey hoodie sleeves, no outlines, not cartoonish, no rings or watch, "
          "natural hand size from a first-person view.")
CART_SHAPE = ("The shopping cart is a wire basket seen from behind, the way the person pushing it sees it: the far rim of the basket is thin "
              "grey wire with a small red cap on each far corner and is not a handle; the handle is a separate thick red bar at the near end, "
              "closest to me. Basket wires are a medium grey.")
# 회색 렌더만 봐서는 무엇인지 알기 어려운 화면의 설명 (컷 ID, 또는 "컷 ID start|end"). 11/27 전체 점검에서 추가
HINT = {
    "O-3": "I am in the passenger seat of a parked car in the morning, looking down at the phone in my hand; the dark shapes around it are the dashboard, the seat and my lap.",
    "O-4": "Seen from the car seat, leaning toward the side window: a supermarket parking lot in daylight with a concrete wall, a white parking line on the asphalt, and one small dark-grey cat sitting on the ground.",
    "K3-2 start": "I am in the passenger seat of a car at dusk, looking down at a white shopping bag on my lap; lettuce and a pack of meat stick out of the bag, and my legs in jeans are below it.",
    "K3-2 end": "Looking out of the car side window: a sunset sky behind black pine tree silhouettes; the dark vertical bar is the window pillar.",
    "K4-1": "Arriving at a campsite on foot at night: a wooden entrance sign with a simple tent symbol and plain bars instead of letters, and behind it tents, string lights and a campfire.",
    "MA-3": "The sign on the pole is a sale sign with an orange starburst. The big block at the lower right is a pallet stack of white cartons with orange labels, seen from close up.",
    "M6-1 start": "The sign on the pole is a sale sign with an orange starburst. The big block at the lower right is a pallet stack of white cartons with orange labels, seen from close up.",
    "M6-1 end": "In the distance a shopper stands in front of a tall drink fridge full of dark cans; beside the fridge a small stand displays one orange cooler bag. The pale blocks at the lower left are the white cartons of the pallet stack.",
    "M6-2": "A close view into a drink fridge: shelves with rows of dark cans behind thin shelf rails.",
    "M6-2 end": "The can in my hand is orange with a plain black cat silhouette on it.",
    "M5-1 end": "I stand in front of a toy display island: three rows of colourful toy boxes with simple pictures (rabbit, robot, car, building blocks), and on top a white toy castle, a bin of plush animals and a grey plush cat with a red bow tie.",
    "M5-2": "A close view of toy boxes on a shelf: colourful boxes with simple pictures of a rabbit, a robot, a car and building blocks.",
    "M5-3": "On top of the toy display: a low bin with plush animals (a bear, a pink rabbit, a frog) and, in front of it, a grey plush cat with a red bow tie. The white shape on the left is a toy castle.",
    "M2-1 end": "A ramen sampling booth: a staff member in an orange top stands behind a black pot of ramen on a burner, with small paper cups and stacked orange ramen packs on the table; another shopper stands nearby.",
    "M2-1b": "At the ramen sampling booth, close up: a black pot of ramen on a burner, the staff member in an orange top behind it, small paper cups and stacked orange ramen packs.",
    "M2-1c": "At the ramen sampling booth, close up: a black pot of ramen on a burner, the staff member in an orange top behind it, small paper cups and stacked orange ramen packs.",
    "M2-2 start": "At the ramen sampling booth, close up: a black pot of ramen on a burner, the staff member in an orange top behind it, small paper cups and stacked orange ramen packs.",
    "M2-2 end": "Looking straight down into my wire shopping cart: an orange five-pack of instant ramen has just been put in next to a green pack of lettuce.",
    "M1-2": "An extreme close view down into the butcher showcase: rows of sliced pork in white trays, each with a small white label and a barcode (no readable text).",
    "M1-3": "Looking down into my wire shopping cart from the handle side: the thick red bar across the frame is the cart handle, and inside are two packs of meat and a green pack of lettuce.",
    "K1-1": "The aisle leads to the checkout area, where tall bright windows fill the back wall and a cashier stands at a checkout counter.",
    "K2-1": "Looking down at my wire shopping cart standing at the checkout: the red bar is its handle, and it holds only a few groceries.",
    "K2a-1": "Looking straight down into my wire shopping cart: the thick red bar across the frame is the cart handle; the groceries lie on the wire floor of the basket.",
    "K2b-1": "Looking straight down into my wire shopping cart: the thick red bar across the frame is the cart handle; the groceries lie on the wire floor of the basket.",
    "K2g-1": "Looking straight down into my wire shopping cart: the thick red bar across the frame is the cart handle; the groceries lie on the wire floor of the basket.",
    "K2d-1": "Looking straight down into my wire shopping cart: the thick red bar across the frame is the cart handle; the groceries lie on the wire floor of the basket.",
    "K3-1 start": "At the checkout: my cart is beside the checkout counter, whose edge and conveyor run along the left side of the frame.",
    "K3-1 end": "The checkout counter seen from the customer side: a black conveyor belt and card terminal in front, a cashier standing behind it, tall bright windows in the background.",
    "C4-1 end": "Looking straight up at the night sky full of small stars; the pale curving band is campfire smoke rising into the sky.",
    "C4-2": "Looking straight up at the night sky full of small stars; the pale curving band is campfire smoke rising into the sky.",
    "C1c-1 end": "Looking past our site at the neighbouring campsite: other campers' tents, chairs, a fire pit and log pile, and a person standing with their back to me.",
    "C1c-2": "The neighbouring campsite seen from close by: tents with a warm glow, an empty camp chair, a log pile, and a person standing at the left edge with their back to me.",
    "C6b-1": "I have walked over to my two friends, who stand with their backs to me at a small prep table in front of a glowing tent; on the table are a paper towel roll and a tray.",
    "C6c-1": "I have walked over to my two friends, who stand with their backs to me at a small prep table in front of a glowing tent; on the table are a paper towel roll, a tray and a small dark bluetooth speaker.",
    "T-1 end": "The meat on the grill is burnt black.", "T-2": "An extreme close view of the grill: the meat is burnt black, with only a little red left.",
    "T-3 start": "The meat on the grill is burnt black.",
    "E1-2": "A close view of the camp table after the meal: bowls, plates with a few leftovers, cups, a paper towel roll and a white plastic bag.",
    "E4-1": "A close view of the camp table after the meal: bowls, plates with a few leftovers, a cup in front, and a paper towel roll.",
    "E5-2c": "A silver camping pot now sits on the grill, on top of the meat.",
    "E6-1 end": "On the ground beside the camp table: a white cooler box with a dark handle and an olive-green backpack.",
    "E6-1d end": "On the ground beside the camp table: a white cooler box with a dark handle and an olive-green backpack.",
    "E6-3": "The ground at my feet: a spilled reddish-brown sauce stain on the dirt and a crumpled white tissue next to it.",
}
# 1차 묶음: 종류가 다른 프레임만 먼저 뽑아 그림체가 유지되는지 본다
FIRST_BATCH = [("S0-1", "end"), ("M1-1", "end"), ("M5-1", "end"), ("M5-2", "end"), ("M6-2", "end"), ("K2-1", "end"),
               ("O-3", "start"), ("O-4", "end"), ("K3-2", "end"), ("C0-1", "end"), ("C1-1", "end"), ("T-2", "end")]


def used_order():
    """흐름 순서대로 컷 목록 (영상 제작 순서와 같음)."""
    seq = []
    add = lambda ids: [seq.append(i) for i in ids if i not in seq]
    add(FLOW["sequences"]["opening"])
    for sc in ("mart", "camp"):
        S = FLOW[sc]
        add([S["hub"]])
        for x in S["initial"]:
            add(x["approach"]); add([x["return"]] if x.get("return") else [])
        for t in S["tails"].values():
            add(t["clips"])
        if sc == "mart":
            add(FLOW["sequences"]["to_checkout"])
            for r in S["results"].values():
                add(r["cart"])
            add(FLOW["sequences"]["to_camp"])
        else:
            add(FLOW["sequences"]["burnt"])
    for e in FLOW["endings"].values():
        for k in ("clips", "맥주", "drink"):
            add(e.get(k, []))
    return [c for c in seq if c in CUTS]


def light(cut):
    if cut["id"] in LIGHT_BY_CUT:
        return LIGHT_BY_CUT[cut["id"]]
    return "day" if any(str(s).startswith("CARDAY") for s in cut.get("show", [])) else cut["_scene"]


def hands(frame):
    """손과 카트 문장. cart: "front" = 밀고 있음, "front_start" · 좌표 = 세워 둠, "none" = 없음."""
    props = [it["prop"] for it in (frame.get("chest") or {}).get("items", [])] + [it.get("prop") for it in frame.get("held", [])]
    keys, lines = [], []
    for p in props:
        key = "phone" if str(p).startswith("phone_") else p
        if key in HAND and key not in keys:
            keys.append(key); lines.append(HAND[key])
    if keys == ["meat_a", "meat_b"]:
        lines = ["My left hand holds a pack of sliced pork belly and my right hand holds a pack of pork neck, side by side at chest height"]
    cart = frame.get("cart", "none")
    pushing = cart == "front"
    if pushing and not lines:
        lines.append("Both of my hands are closed fists wrapped over the red handle bar of the shopping cart from above, knuckles up. If image 1 "
                     "shows the handle bar, my hands are on that bar; otherwise the bar and my hands lie along the very bottom edge of the frame")
    elif pushing and all(k in ONE_HAND for k in keys):
        lines.append("My left hand stays on the red handle bar of the shopping cart at the bottom edge of the frame")
    out = (" ".join(l + "." for l in lines) + " " + SLEEVE) if lines else "No hands or body parts are visible."
    if pushing:
        out += " " + CART_SHAPE
    elif cart != "none":
        out += " If a shopping cart is visible in image 1, it stands unattended exactly there and no hands touch it. " + CART_SHAPE
    return out


def hint(cut, which):
    h = HINT.get(f"{cut['id']} {which}") or HINT.get(cut["id"])
    extra = HINT.get(f"{cut['id']} {which}") and HINT.get(cut["id"])   # 컷 공통 설명 + 그 프레임만의 설명이 둘 다 있으면 이어 붙임
    if extra and extra != h:
        h = extra + " " + h
    return f"What the scene shows: {h} " if h else ""


def prompt(cut, which, refs):
    L = light(cut)
    p = ("Image 1 is a grey 3D render of my scene from a first-person camera. Keep its exact camera angle, composition, and the position, "
         f"size and shape of every object. Do not add or remove any object. {hint(cut, which)}{STYLE_TXT} {LIGHTING[L]} "
         "People are simplified low-poly figures seen from the back or side, with no facial features. "
         f"{hands(cut[which])} {TEXTS[L]}."
         " Image 2 is a rough colour sketch of the same frame: use it only to know which objects are dark, light, orange or red, and where "
         "stains, labels and screens are; ignore its drawing style.")
    if L == "camp":
        p += " If a tall curving ribbon rises above the grill, it is campfire smoke: draw it as soft translucent smoke."
    n = 3
    for a in refs:
        if a["kind"] == "hub":
            p += (f" Image {n} is a finished frame of the same place in the final look: match its rendering style, colours, lighting and the "
                  "look of every object that appears in both" + (" (including the shopping cart and my hands)" if L == "mart" else "")
                  + ", but keep the composition of image 1.")
        elif a["kind"] == "style":
            p += (f" Image {n} is a finished frame from another scene of the same film: match only its rendering style (low-poly shapes, "
                  "broad colour blocks, the way hands are drawn), not its lighting, colours or objects.")
        else:
            p += f" Image {n} is the first frame of this same shot: match it exactly except for the camera change."
        n += 1
    return p + " Widescreen 16:9, like a film still."


def frame_key(cid, which):
    """같은 화면인지는 좌표 파일로 정한다: 카메라 · 렌즈 · 카트 · 손에 든 것 · 숨김 · 상태가 모두 같으면 같은 이미지.
    폰은 화면 내용(Unity가 그림)만 다르므로 종류를 무시한다. 렌더 잡음으로 픽셀이 조금 달라도 영향 없음."""
    c = CUTS[cid]; fr = dict(c[which])
    rnd = lambda v: [round(x, 3) for x in v] if isinstance(v, list) else v
    ch = fr.get("chest")
    if ch:
        ch = dict(ch); ch["items"] = [dict(it, prop="phone" if str(it["prop"]).startswith("phone_") else it["prop"]) for it in ch["items"]]
    key = {"scene": c["_scene"], "lens": c.get("lens"), "pos": rnd(fr.get("pos")), "target": rnd(fr.get("target")), "cart": fr.get("cart"),
           "chest": ch, "held": fr.get("held"), "hide": sorted(fr.get("hide", [])), "state": c.get("state", "pre"), "show": sorted(c.get("show", []))}
    return json.dumps(key, sort_keys=True, ensure_ascii=False)


def thumb(path, w=280):
    im = Image.open(path).convert("RGB"); im.thumbnail((w, w))
    b = io.BytesIO(); im.save(b, "JPEG", quality=72)
    return "data:image/jpeg;base64," + base64.b64encode(b.getvalue()).decode()


def build():
    order = used_order()
    frames, missing = [], []
    by_scene = {}
    for cid in order:
        cut = CUTS[cid]; sc = cut["_scene"]
        whiches = ["end"] if cut.get("kind") == "insert" else ["start", "end"]
        for w in whiches:
            g = os.path.join(KF, sc, f"{cid}_{w}.png")
            if not os.path.exists(g):
                missing.append(f"{cid}_{w}"); continue
            s = frame_key(cid, w)
            hit = next((f for f in by_scene.get(sc, []) if f["_sig"] == s), None)
            if hit:
                hit["uses"].append(f"{cid} {w}"); continue
            f = {"scene": sc, "cut": cid, "which": w, "grey": os.path.relpath(g, ROOT).replace("\\", "/"), "_sig": s,
                 "uses": [f"{cid} {w}"], "light": light(cut), "kind": cut.get("kind", "video"), "title": cut.get("title") or cut.get("note", "")}
            by_scene.setdefault(sc, []).append(f); frames.append(f)
    hub = {"mart": FLOW["mart"]["hub"], "camp": FLOW["camp"]["hub"]}
    mart_hub_save = None
    out = []
    for sc in ("mart", "camp"):
        fs = by_scene.get(sc, [])
        hubf = next((f for f in fs if f"{hub[sc]} end" in f["uses"]), None)
        if hubf:   # 허브를 맨 앞으로
            fs.remove(hubf); fs.insert(0, hubf)
        for i, f in enumerate(fs, 1):
            f["no"] = f"{'M' if sc == 'mart' else 'C'}{i:02d}"
            f["save"] = f"Art/Renders/keyframes/{sc}/styled/{f['no']}_{f['cut']}_{f['which']}.png"
        for f in fs:
            cut = CUTS[f["cut"]]
            guide = f"Art/Renders/conti/{f['cut']}_{f['which']}.png"   # 같은 프레임의 색 콘티 (색으로만 있는 정보: 얼룩, 고기 색, 라벨)
            if f is hubf and sc == "mart":
                mart_hub_save = f["save"]
            if f is hubf:   # 허브는 이미 골라 고정함. 다시 만들지 않는다
                f["locked"] = HUB_LOCKED[sc]
                f["attach"] = [f["grey"], guide]
                f["prompt"] = "(고정한 허브. 다시 만들지 않음. 만든 과정은 Art/Renders/keyframes/style_test_v4.md)"
                out.append(f); continue
            refs = []
            if hubf and f["light"] == light(CUTS[hubf["cut"]]):
                refs.append({"kind": "hub", "file": hubf["save"]})
            else:   # 조명이 다른 프레임(차 안 · 주차장)은 그림체만 따라감
                refs.append({"kind": "style", "file": mart_hub_save})
            if f["which"] == "end":
                st = next((g for g in fs if f"{f['cut']} start" in g["uses"]), None)
                if st and st is not f and st is not hubf:
                    refs.append({"kind": "start", "file": st["save"]})
            f["attach"] = [f["grey"], guide] + [a["file"] for a in refs]
            f["prompt"] = prompt(cut, f["which"], refs)
            out.append(f)
    want = set()
    for cid, w in FIRST_BATCH:   # 끝 프레임이면 그 컷의 시작도 같이 (끝 프레임 첨부에 필요)
        want.add(f"{cid} {w}")
        if w == "end":
            want.add(f"{cid} start")
    for f in out:
        f["batch1"] = (not f.get("locked")) and any(u in want for u in f["uses"])
    return out, missing


def write(frames, missing):
    os.makedirs(KF, exist_ok=True)
    js = [{k: v for k, v in f.items() if not k.startswith("_")} for f in frames]
    json.dump({"frames": js, "missing": missing}, open(os.path.join(KF, "manifest.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    E = html.escape
    n = {sc: sum(1 for f in frames if f["scene"] == sc) for sc in ("mart", "camp")}
    css = """*{box-sizing:border-box}body{margin:0;font:14px/1.5 'Pretendard','Malgun Gothic',sans-serif;background:#F4F2EE;color:#1E2129}
    header{background:#0B0D14;color:#F4F2EE;padding:24px 18px}header h1{margin:0 0 6px;font-size:22px}header p{margin:2px 0;opacity:.8}
    main{max-width:1180px;margin:0 auto;padding:16px}.box{background:#fff;border-radius:10px;padding:14px 18px;margin:12px 0}
    .card{background:#fff;border-radius:10px;margin:10px 0;display:grid;grid-template-columns:280px 1fr;overflow:hidden}
    .card.done{opacity:.45}.pic{background:#0B0D14;padding:8px;color:#cfd2d8;font-size:12px}.pic img{width:100%;border-radius:5px;display:block}
    .body{padding:10px 14px}.no{font-size:18px;font-weight:800;margin-right:8px}.chip{display:inline-block;border-radius:999px;padding:0 9px;font-size:12px;background:#E7EAF2;margin:0 4px 2px 0}
    .hub{background:#FBE1D8;color:#9A3412}.b1{background:#DCEBDD;color:#1F5A2A}ol{margin:4px 0 6px 18px;padding:0}code{background:#F1EFEA;padding:1px 5px;border-radius:4px;font-size:12px}
    textarea{width:100%;height:92px;font:12px/1.45 Consolas,monospace;border:1px solid #DDD9D2;border-radius:6px;padding:6px}
    button{border:0;background:#0B0D14;color:#fff;border-radius:6px;padding:4px 10px;cursor:pointer;margin-right:6px}label{cursor:pointer}
    h2{margin:26px 0 6px}@media(max-width:760px){.card{grid-template-columns:1fr}}"""
    h = [f"<!doctype html><html lang=ko><meta charset=utf-8><meta name=viewport content='width=device-width,initial-scale=1'><title>키프레임 이미지 작업표</title><style>{css}</style>",
         "<header><h1>키프레임 이미지 작업표 (A 방식 1단계)</h1>",
         f"<p>회색 렌더 → 이미지 모델로 비주얼 입히기. 같은 화면은 한 번만 만들고 같이 씀. 전체: 마트 {n['mart']}장 · 캠핑 {n['camp']}장 = {len(frames)}장, 그중 허브 2장은 완료. 남은 {len(frames) - 2}장 (Higgsfield로 뽑으면 약 {(len(frames) - 2) * 2}크레딧)</p></header><main>",
         "<div class=box><b>모든 이미지 공통</b><ol>"
         "<li>모델: GPT Image 2.6 · 품질 high · 16:9. <b>가로 1920 이상</b>으로 받을 것 (시험 때 쓴 내장 도구는 1672×941로 나왔음)</li>"
         "<li>첨부는 <b>적힌 순서대로</b>: 1 = 회색 렌더, 2 = 같은 프레임의 색 콘티, 3 = 스타일 기준(그 장면의 허브), 4 = 같은 컷의 시작 이미지(끝 프레임일 때만)</li>"
         "<li><span class='chip hub'>허브</span> 두 장은 11/27에 골라 <b>고정</b>했음. 다시 만들지 않음</li>"
         f"<li><span class='chip b1'>1차</span> 표시가 붙은 {sum(1 for f in frames if f.get('batch1'))}장을 먼저 뽑아 그림체가 유지되는지 확인한 뒤 나머지를 진행</li>"
         "<li>결과는 적힌 이름으로 저장 → 체크. 체크는 이 브라우저에 기억됨</li>"
         "<li>받으면 확인: 카메라 · 물건 위치가 회색 렌더와 같은가, 허브와 색이 같은가, 손가락 수, 얼굴 · 글자가 생기지 않았나. 다르면 그 장만 다시 (최대 2번)</li></ol></div>"]
    if missing:
        h.append(f"<div class=box style='color:#9A3412'>회색 렌더가 아직 없는 프레임 {len(missing)}개: {E(', '.join(missing[:30]))}</div>")
    cur = None
    for f in frames:
        if f["scene"] != cur:
            cur = f["scene"]; h.append(f"<h2>{'마트' if cur == 'mart' else '캠핑장 (시작 장면의 차 안 · 주차장 포함)'}</h2>")
            os.makedirs(os.path.join(KF, cur, "styled"), exist_ok=True)
        hubchip = ("<span class='chip hub'>허브 · 고정됨</span>" if f.get("locked") else "") + ("<span class='chip b1'>1차</span>" if f.get("batch1") else "")
        uses = " ".join(f"<span class=chip>{E(u)}</span>" for u in f["uses"])
        att = "".join(f"<li><code>{E(a)}</code></li>" for a in f["attach"])
        h.append(f"<div class=card id={f['no']}><div class=pic><img src='{thumb(os.path.join(ROOT, f['grey']))}'>{E(f['title'][:60])}</div><div class=body>"
                 f"<div><span class=no>{f['no']}</span>{hubchip}<label><input type=checkbox data-k={f['no']}> 다 만듦</label></div>"
                 f"<div>쓰는 곳: {uses}</div><div>{'회색 렌더 · 색 콘티' if f.get('locked') else '첨부'}</div><ol>{att}</ol>"
                 f"<div>저장: <code>{E(f['save'])}</code></div>"
                 f"<textarea readonly>{E(f['prompt'])}</textarea><button onclick='navigator.clipboard.writeText(this.previousElementSibling.value)'>프롬프트 복사</button></div></div>")
    h.append("""<script>document.querySelectorAll('input[data-k]').forEach(c=>{const k='kf2_'+c.dataset.k;try{c.checked=localStorage.getItem(k)==='1'}catch(e){}
    const card=c.closest('.card');card.classList.toggle('done',c.checked);c.onchange=()=>{try{localStorage.setItem(k,c.checked?'1':'0')}catch(e){}card.classList.toggle('done',c.checked)}})</script></main></html>""")
    open(os.path.join(KF, "manifest.html"), "w", encoding="utf-8").write("".join(h))
    return n


if __name__ == "__main__":
    fr, miss = build()
    print(write(fr, miss), "frames", len(fr), "missing", len(miss))
