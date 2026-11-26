"""A 방식 이미지 생성 작업표: 회색 키프레임마다 첨부할 그림, 프롬프트, 저장 이름, 만드는 순서.

입력: Art/Renders/keyframes/{mart,camp}/{컷}_{start|end}.png (blender_cut_frames.render_cuts_async(..., grey=True)로 만듦)
출력: Art/Renders/keyframes/manifest.html (작업표, 체크 · 복사 버튼), Art/Renders/keyframes/manifest.json (영상 단계에서 씀)
사용: python Tools/build_keyframe_manifest.py

규칙
- 같은 화면(앞 컷의 끝 = 다음 컷의 시작, 허브 공유)은 이미지를 한 번만 만들고 같이 쓴다 (회색 렌더를 비교해 자동으로 묶음).
- 장면마다 허브 화면을 먼저 만들어 고정하고, 이후 모든 이미지에 레퍼런스로 붙여 색 · 물건 모양을 맞춘다.
- 끝 프레임에는 같은 컷의 시작 결과도 붙인다.
- 손: 폰 · 물건을 든 프레임과 카트를 미는 프레임은 프롬프트에 손을 넣는다 (회색 후드 소매, 맨손).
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

STYLE = {"mart": "Art/Concept/style_test/mart_flat_s2_v01.png", "day": "Art/Concept/style_test/mart_flat_s2_v01.png",
         "camp": "Art/Concept/style_test/camp_flat_s2_v01.png"}
PALETTE = {
    "mart": "near-black navy, greys and off-white, with warm orange only from light sources, the butcher counter glow and the meat",
    "day": "soft daylight greys and off-white with near-black navy shadows, warm orange only on sunlit highlights",
    "camp": "deep navy night, dark greys and off-white, with warm orange only from the fire, the lantern and the string lights",
}
TEXTS = {"mart": 'No readable text except the clock "15:02" and the "1+1" sign if they are visible',
         "day": "No readable text", "camp": "No readable text"}
HAND = {
    "phone": "My right hand holds a smartphone at chest height, seen from my own eyes, thumb resting on the lower edge; the phone screen is a plain dark surface (its content is added later)",
    "meat_a": "Both of my hands hold a pack of sliced pork belly at chest height", "meat_b": "Both of my hands hold a pack of pork neck at chest height",
    "ramen": "Both of my hands hold a five-pack of instant ramen at chest height", "toybox": "Both of my hands hold a toy block box at chest height",
    "catdoll": "Both of my hands hold a small plush cat doll at chest height, its face toward me",
    "can": "My right hand holds a drink can at chest height", "samplecup": "My right hand holds a small paper sample cup of ramen",
    "tongs": "My right hand holds metal grill tongs over the grill",
}
SLEEVE = "Grey hoodie sleeves, bare hands, no rings or watch, natural hand size from a first-person view."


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
    return "day" if any(str(s).startswith("CARDAY") for s in cut.get("show", [])) else cut["_scene"]


def hands(frame):
    props = [it["prop"] for it in (frame.get("chest") or {}).get("items", [])] + [it.get("prop") for it in frame.get("held", [])]
    lines = []
    for p in props:
        key = "phone" if str(p).startswith("phone_") else p
        if key in HAND and HAND[key] not in lines:
            lines.append(HAND[key])
    cart = frame.get("cart", "none") != "none"
    if cart and not lines:
        lines.append("Both of my hands grip the red shopping cart handle at the bottom edge of the frame")
    elif cart:
        lines.append("The shopping cart handle stays at the bottom of the frame")
    return (" ".join(l + "." for l in lines) + " " + SLEEVE) if lines else "No hands or body parts are visible."


def prompt(cut, which, anchors):
    L = light(cut)
    p = ("Image 1 is a grey 3D render of my scene from a first-person camera. Keep its exact camera angle, composition, and the position, "
         "size and shape of every object. Repaint it in the visual style of image 2: flat 2D motion-graphic illustration, cel shading with "
         f"2-3 tones, {PALETTE[L]}. Do not add or remove any object. People stay small, seen from the back or side, with no facial details. "
         f"{hands(cut[which])} {TEXTS[L]}. 16:9."
         " Image 3 is a rough color sketch of the same frame: follow its color placement (which objects are dark, light, orange or red, "
         "stains, labels and screens), but not its blocky shapes.")
    if L == "camp":
        p += " If a tall curving ribbon rises above the grill, it is campfire smoke: draw it as soft translucent smoke."
    n = 4
    for a in anchors:
        p += (f" Image {n} is a finished frame of the same place: match its colors, shading and the look of every object that appears in both."
              if a["kind"] == "hub" else f" Image {n} is the first frame of this same shot: match it exactly except for the camera change.")
        n += 1
    return p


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
            anchors = []
            if hubf and f is not hubf and f["light"] == light(CUTS[hubf["cut"]]):
                anchors.append({"kind": "hub", "file": hubf["save"]})
            if f["which"] == "end" and f is not hubf:   # 허브는 처음 만드는 이미지라 레퍼런스 없음
                st = next((g for g in fs if f"{f['cut']} start" in g["uses"]), None)
                if st and st is not f:
                    anchors.append({"kind": "start", "file": st["save"]})
            guide = f"Art/Renders/conti/{f['cut']}_{f['which']}.png"   # 같은 프레임의 색 콘티 (색으로만 있는 정보: 얼룩, 고기 색, 라벨)
            f["attach"] = [f["grey"], STYLE[f["light"]], guide] + [a["file"] for a in anchors]
            f["prompt"] = prompt(cut, f["which"], anchors)
            out.append(f)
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
    .hub{background:#FBE1D8;color:#9A3412}ol{margin:4px 0 6px 18px;padding:0}code{background:#F1EFEA;padding:1px 5px;border-radius:4px;font-size:12px}
    textarea{width:100%;height:92px;font:12px/1.45 Consolas,monospace;border:1px solid #DDD9D2;border-radius:6px;padding:6px}
    button{border:0;background:#0B0D14;color:#fff;border-radius:6px;padding:4px 10px;cursor:pointer;margin-right:6px}label{cursor:pointer}
    h2{margin:26px 0 6px}@media(max-width:760px){.card{grid-template-columns:1fr}}"""
    h = [f"<!doctype html><html lang=ko><meta charset=utf-8><meta name=viewport content='width=device-width,initial-scale=1'><title>키프레임 이미지 작업표</title><style>{css}</style>",
         "<header><h1>키프레임 이미지 작업표 (A 방식 1단계)</h1>",
         f"<p>회색 렌더 → 이미지 모델로 비주얼 입히기. 같은 화면은 한 번만 만들고 같이 씀. 만들 이미지: 마트 {n['mart']}장 · 캠핑 {n['camp']}장 = {len(frames)}장 (약 {len(frames) * 2}크레딧)</p></header><main>",
         "<div class=box><b>모든 이미지 공통</b><ol>"
         "<li>모델: GPT Image 2.6 · 품질 high · 2K · 16:9</li>"
         "<li>첨부는 <b>적힌 순서대로</b> (1 = 회색 렌더, 2 = 스타일, 3 = 같은 프레임의 색 콘티, 4~ = 이미 만든 이미지)</li>"
         "<li>장면마다 <span class='chip hub'>허브</span> 이미지를 <b>제일 먼저</b> 만들고 마음에 들 때까지 고정 (이후 모든 이미지가 허브를 따라감)</li>"
         "<li>결과는 적힌 이름으로 저장 → 체크. 체크는 이 브라우저에 기억됨</li>"
         "<li>받으면 확인: 카메라 · 물건 위치가 회색 렌더와 같은가, 허브와 색이 같은가, 손가락 수, 얼굴 · 글자가 생기지 않았나. 다르면 그 장만 다시 (최대 2번)</li></ol></div>"]
    if missing:
        h.append(f"<div class=box style='color:#9A3412'>회색 렌더가 아직 없는 프레임 {len(missing)}개: {E(', '.join(missing[:30]))}</div>")
    cur = None
    for f in frames:
        if f["scene"] != cur:
            cur = f["scene"]; h.append(f"<h2>{'마트' if cur == 'mart' else '캠핑장 (시작 장면의 차 안 · 주차장 포함)'}</h2>")
            os.makedirs(os.path.join(KF, cur, "styled"), exist_ok=True)
        hubchip = "<span class='chip hub'>허브 · 먼저</span>" if f["no"].endswith("01") else ""
        uses = " ".join(f"<span class=chip>{E(u)}</span>" for u in f["uses"])
        att = "".join(f"<li><code>{E(a)}</code></li>" for a in f["attach"])
        h.append(f"<div class=card id={f['no']}><div class=pic><img src='{thumb(os.path.join(ROOT, f['grey']))}'>{E(f['title'][:60])}</div><div class=body>"
                 f"<div><span class=no>{f['no']}</span>{hubchip}<label><input type=checkbox data-k={f['no']}> 다 만듦</label></div>"
                 f"<div>쓰는 곳: {uses}</div><div>첨부</div><ol>{att}</ol>"
                 f"<div>저장: <code>{E(f['save'])}</code></div>"
                 f"<textarea readonly>{E(f['prompt'])}</textarea><button onclick='navigator.clipboard.writeText(this.previousElementSibling.value)'>프롬프트 복사</button></div></div>")
    h.append("""<script>document.querySelectorAll('input[data-k]').forEach(c=>{const k='kf_'+c.dataset.k;try{c.checked=localStorage.getItem(k)==='1'}catch(e){}
    const card=c.closest('.card');card.classList.toggle('done',c.checked);c.onchange=()=>{try{localStorage.setItem(k,c.checked?'1':'0')}catch(e){}card.classList.toggle('done',c.checked)}})</script></main></html>""")
    open(os.path.join(KF, "manifest.html"), "w", encoding="utf-8").write("".join(h))
    return n


if __name__ == "__main__":
    fr, miss = build()
    print(write(fr, miss), "frames", len(fr), "missing", len(miss))
