"""이음새 점검 (12/14, 줄 C): 흐름(flow.json)에서 이어서 재생되는 컷 쌍마다
재생 폴더 영상의 '앞 컷 마지막 프레임 vs 뒤 컷 첫 프레임' 차이를 잰다.

  python Tools/finish_seams.py camp  [--out <폴더>] [--sheet-min 12]

- 차이 = 64×36으로 줄인 RGB의 평균 절대 차 (0~255). 영상 전체를 읽어 마지막 프레임을 쓴다
  (짧은 파일에 -sseof를 쓰면 엉뚱한 프레임이 나옴).
- 움직임 = 이음새 앞 컷 끝 6프레임 · 뒤 컷 처음 6프레임의 프레임 사이 차 평균 (그 장면이 원래 얼마나 움직이는지).
- 자세 = Blender 컷 표(layout/*_cuts.json)의 앞 컷 end 와 뒤 컷 start 카메라 위치 · 보는 곳 비교.
  같으면 '이어져야 하는 이음새', 다르면 '설계된 장면 전환'.
- 같은 생성 영상에서 앞뒤로 잘라 낸 컷이면 '같은 영상' (원래 이어짐).
- 읽기만 한다: Art/Video/play/**, flow.json, _sources.json, Blender 컷 표.
출력: <out>/seams.csv, seams.md(표), sheet_<앞>__<뒤>.png (차이가 sheet-min 이상인 쌍)
"""
import json, math, os, subprocess, sys, csv
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
P = lambda *a: os.path.join(ROOT, *a)
PLAY = P("Art", "Video", "play")
SW, SH = 64, 36          # 차이 재는 크기
VW, VH = 480, 270        # 시트에 붙일 크기


def load(path):
    return json.load(open(path, encoding="utf-8"))


FLOW = load(P("Assets", "_Project", "Data", "flow.json"))
SRC = load(os.path.join(PLAY, "_sources.json"))
POSE = {}
for sc in ("mart", "camp"):
    for c in load(P("Art", "Blender", "layout", f"{sc}_cuts.json"))["cuts"]:
        POSE[c["id"]] = c


def arr(x):
    return list(x) if isinstance(x, list) else ([x] if isinstance(x, str) else [])


def camp_pairs():
    """FlowRunner.Run의 캠핑 · 탄 고기 · 엔딩 순서를 그대로 흉내 내 이어지는 쌍을 모은다. {(a,b): [어디서]}"""
    pairs = {}
    def add(a, b, why):
        pairs.setdefault((a, b), [])
        if why not in pairs[(a, b)]: pairs[(a, b)].append(why)
    def chain(cs, why):
        for a, b in zip(cs, cs[1:]): add(a, b, why)

    seq = FLOW["sequences"]
    # 시작: 차 안(O-2) → O-3 → O-4 → 마트 주차장(S0-1)
    chain(arr(FLOW["tutorial"]["approach"]) + seq["opening"][:3], "시작")
    # 마트 → 캠핑: 계산대 카트 컷 뒤 암전 → K3-1b … C0-2(허브)
    chain(seq["to_camp"], "캠핑 가는 길")
    C = FLOW["camp"]; hub = C["hub"]; hub_start = set(FLOW["hub_start"])
    fam_end = FLOW["ending_rule"]
    mres = FLOW["mart"]["results"]
    for x0 in C["initial"]:
        ap = arr(x0["approach"]); tag = f"초기 '{x0['text'][:14]}'"
        add(hub, ap[0], f"허브 → 다가가기 ({tag})")
        chain(ap, f"다가가기 ({tag})")
        for tk in x0["tails"]:
            t = C["tails"][tk]
            route = (x0.get("routes") or {}).get(tk)
            if route: res = list(route)
            else:
                res = [c for c in t["clips"] if c not in ap]
                ret = x0.get("return")
                if ret and res and res[0] in hub_start: res.insert(0, ret)
            burnt = arr(t.get("burnt")) or seq["burnt"]
            path = ap + res + burnt
            why = f"{tag} → 꼬리 {tk}"
            chain(path, why)
            # 엔딩: 캠핑 계열 × 마트 유형 (맥주 변형은 M6, 음료 변형은 빠뜨림+drink인 결과가 있을 때만)
            fam = C["results"][t["result"]]["family"]
            for mk, m in mres.items():
                eid = fam_end[fam][m["type"]]; E = FLOW["endings"][eid]
                clips = E["clips"]
                if m.get("extra") == "맥주" and E.get("맥주"): clips = E["맥주"]
                elif m["type"] == "빠뜨림" and m.get("drink") and E.get("drink"): clips = E["drink"]
                add(path[-1], clips[0], f"탄 고기 → 엔딩 {eid}")
                chain(clips, f"엔딩 {eid}")
    return pairs


def read_all(path):
    """영상 전체를 읽어 (작은 프레임 목록, 첫 프레임 큰 것, 마지막 프레임 큰 것)"""
    cmd = ["ffmpeg", "-v", "error", "-i", path, "-vf", f"scale={VW}:{VH}:flags=area", "-fps_mode", "passthrough",
           "-f", "rawvideo", "-pix_fmt", "rgb24", "-"]
    p = subprocess.Popen(cmd, stdout=subprocess.PIPE)
    n = VW * VH * 3; small = []; first = last = None
    while True:
        b = p.stdout.read(n)
        if len(b) < n: break
        f = np.frombuffer(b, np.uint8).reshape(VH, VW, 3)
        if first is None: first = f.copy()
        last = f
        small.append(np.asarray(Image.fromarray(f).resize((SW, SH), Image.BOX), np.float32))
    p.wait()
    return small, first, (last.copy() if last is not None else None)


_cache = {}
def clip(cut):
    if cut not in _cache:
        f = os.path.join(PLAY, f"{cut}.mp4")
        _cache[cut] = read_all(f) if os.path.exists(f) else None
    return _cache[cut]


POSE_GAP = {}
def pose_gap(a, b):
    """앞 컷 end vs 뒤 컷 start: (위치 차 m, 보는 방향 각도 차 도). 표에 없으면 None"""
    if a not in POSE or b not in POSE: return None
    e, s = POSE[a].get("end") or {}, POSE[b].get("start") or {}
    if "pos" not in e or "pos" not in s: return None
    pe, ps = np.array(e["pos"], float), np.array(s["pos"], float)
    de, ds = np.array(e["target"], float) - pe, np.array(s["target"], float) - ps
    cosv = float(de @ ds / (np.linalg.norm(de) * np.linalg.norm(ds) + 1e-9))
    return float(np.linalg.norm(pe - ps)), math.degrees(math.acos(max(-1, min(1, cosv))))


def same_source(a, b):
    sa, sb = SRC.get(a, {}), SRC.get(b, {})
    return (sa.get("file") and sa.get("file") == sb.get("file") and sa.get("from") is not None
            and sa["from"] + sa["frames"] == sb.get("from"))


FONT = None
def font(sz):
    for f in ("C:/Windows/Fonts/malgunbd.ttf", "C:/Windows/Fonts/malgun.ttf"):
        if os.path.exists(f): return ImageFont.truetype(f, sz)
    return ImageFont.load_default()


def sheet(a, b, fa, fb, lines, out):
    pad, top = 8, 30
    W = VW * 2 + pad * 3; H = VH + top + pad + 22 * len(lines) + pad
    im = Image.new("RGB", (W, H), (24, 24, 24)); d = ImageDraw.Draw(im)
    f1, f2 = font(18), font(16)
    d.text((pad, 6), f"{a} 마지막 프레임", fill=(255, 220, 120), font=f1)
    d.text((pad * 2 + VW, 6), f"{b} 첫 프레임", fill=(140, 220, 255), font=f1)
    if fa is not None: im.paste(Image.fromarray(fa), (pad, top))
    if fb is not None: im.paste(Image.fromarray(fb), (pad * 2 + VW, top))
    y = top + VH + pad
    for ln in lines:
        d.text((pad, y), ln, fill=(230, 230, 230), font=f2); y += 22
    im.save(out)


SAME_POSE_M, SAME_POSE_DEG = 0.05, 3.0
KEEP_MAX, XFADE_MAX = 5.0, 15.0
# 사람이 시트를 보고 적은 메모 (12/14). 규칙만으로는 원인을 알 수 없는 쌍
NOTES = {
    "CA-4r": "재생 폴더의 CA-4r이 거꾸로 된 판(_rev: 허브 → 폰을 듦)이다. 바른 판 gen/CA-4r_sd25_v1.mp4(폰 → 허브)로 바꾸면 C4-1 3.1 · C2-1 2.5로 줄어 그대로 둬도 됨 (play_sources.json은 줄 A 담당)",
    "K3-3>K4-1": "한 화면으로 이어지게 설계했지만 K4-1 앞 2.7초(0.54초에 화면이 튐)를 잘라 내 1.2m 앞에서 시작. 원본 11프레임이 K3-3 끝과 가장 비슷(6.4)하지만 13프레임에서 튀므로 자르는 점으로는 못 고침",
    "C1c-2": "C1c-2는 아직 렌더(생성 전 임시). 생성 영상이 오면 다시 잼",
    "T-1": "고기를 태운 순간으로 시간이 건너뜀. T-1 시작 자세는 하나인데 결과 컷마다 끝 자세가 달라 자세부터 다름",
    "C1-1>": "'타닥타닥' 다가가기(C1-1)는 불 가까이에서 끝나는데 뒤 결과 컷은 허브 정면에서 시작. 이 초기 생각에는 되돌아오는 컷(return)이 없음",
    "C3-1": "C3-1은 불 가까이(C1-1 끝 자세)에서 시작하는데 앞 컷은 허브 정면 · 가족 쪽에서 끝남",
    "E": "엔딩 시작: 탄 고기 장면에서 시간이 지나 다른 장면으로 넘어감(설계)",
    "E5": "엔딩 E5 안의 컷 바꿈(그릴 → 손에 든 것). Blender 설계부터 다른 자세라 툭 끊기는 컷으로 둘 수도 있음 — 사용자 확인",
    "O-4>S0-1": "차 안 → 마트 안 (설계된 장소 바꿈, 마트 쪽 컷)",
    "K3-2s>K3-3": "차에서 잠듦 → 눈을 뜨면 캠핑장 (설계된 전환, '눈을 뜨면')",
}


def note_for(a, b):
    k = f"{a}>{b}"
    if k in NOTES: return NOTES[k]
    if a == "CA-4r": return NOTES["CA-4r"]
    if "C1c-2" in (a, b): return NOTES["C1c-2"]
    if a == "C1-1" and b != "C3-1": return NOTES["C1-1>"]
    if b == "C3-1": return NOTES["C3-1"]
    if b == "T-1": return NOTES["T-1"] if (POSE_GAP.get((a, b)) or (0, 99))[1] > SAME_POSE_DEG else "고기를 태운 순간으로 시간이 건너뜀 (자세는 같음)"
    if a == "T-3": return NOTES["E"]
    if a.startswith("E5") and b.startswith("E5"): return NOTES["E5"]
    return ""


def classify(r):
    """(분류, 근거) — 그대로 둠 / 4~6프레임 겹쳐 넘김 / 눈 깜빡임 / 다시 뽑기 후보 / 측정 못 함"""
    if r["diff"] is None:
        return "측정 못 함", "한쪽이 영상 없음(콘티 그림) — 그림 · 영상이 들어오면 다시 잼"
    if r["same_src"]:
        return "그대로 둠", "같은 생성 영상에서 앞뒤로 잘라 낸 컷 (원래 이어짐)"
    if "render" in (r["kind_a"], r["kind_b"]) or "previz" in (r["kind_a"], r["kind_b"]):
        return "임시 (다시 잼)", "한쪽이 렌더 임시 영상"
    same_pose = r["pose_m"] is not None and r["pose_m"] <= SAME_POSE_M and r["pose_deg"] <= SAME_POSE_DEG
    if r["a"] == "CA-4r" and r["diff"] > XFADE_MAX:
        return "재생 파일 바꾸기", "잘못된 방향의 파일 (다시 뽑을 필요 없음)"
    if same_pose or r["pose_m"] is None:
        if r["diff"] <= KEEP_MAX: return "그대로 둠", f"자세 같음, 차이 {r['diff']} ≤ {KEEP_MAX}"
        if r["diff"] <= XFADE_MAX: return "4~6프레임 겹쳐 넘김", f"자세 같음, 구도는 같고 다시 그려진 차이 {r['diff']}"
        return "다시 뽑기 후보", f"자세 같은데 차이 {r['diff']} > {XFADE_MAX}"
    # 자세가 다른 쌍 = Blender 설계부터 화면이 바뀜
    if r["diff"] <= KEEP_MAX: return "그대로 둠", f"자세는 조금 다르지만 화면 차이 {r['diff']}"
    if r["a"] == "T-3" or f"{r['a']}>{r['b']}" == "O-4>S0-1":
        return "그대로 둠 (설계된 장면 전환)", f"장면 · 시간이 바뀌는 자리 (자세 차 {r['pose_m']}m {r['pose_deg']}°)"
    return "눈 깜빡임", f"자세 차 {r['pose_m']}m {r['pose_deg']}° — 겹쳐 넘기면 두 화면이 섞여 보임"


def write_md(rows, out, smin):
    order = ["재생 파일 바꾸기", "다시 뽑기 후보", "눈 깜빡임", "4~6프레임 겹쳐 넘김", "임시 (다시 잼)", "그대로 둠 (설계된 장면 전환)", "그대로 둠", "측정 못 함"]
    L = ["# 캠핑 · 엔딩 이음새 (재생 폴더 기준, 12/14)", "",
         "`python Tools/finish_seams.py camp` 로 만든 표. 차이 = 앞 컷 마지막 프레임과 뒤 컷 첫 프레임을 64×36으로 줄인 RGB 평균 절대 차(0~255).",
         "움직임 = 이음새 앞뒤 6프레임의 프레임 사이 차 평균(그 장면이 원래 한 프레임에 얼마나 바뀌는지). 자세 차 = Blender 컷 표의 앞 컷 끝 · 뒤 컷 시작 카메라 위치 · 보는 방향 차.",
         f"분류 규칙: 같은 영상에서 자른 쌍 → 그대로 / 자세 같음: 차이 ≤{KEEP_MAX} 그대로, ≤{XFADE_MAX} 겹쳐 넘김, 그보다 크면 다시 뽑기 후보 / 자세 다름(설계부터 화면이 바뀜): 장면 · 시간이 바뀌는 자리는 그대로, 같은 장소 안에서 자세가 튀면 눈 깜빡임.",
         f"시트(sheet_*.png)는 차이 {smin} 이상인 쌍만.", ""]
    for cat in order:
        rs = [r for r in rows if r["cls"] == cat]
        if not rs: continue
        L += [f"## {cat} ({len(rs)}쌍)", "", "| 앞 → 뒤 | 차이 | 움직임 | 자세 차 | 출처 | 경로 수 | 근거 · 메모 | 시트 |", "| --- | --- | --- | --- | --- | --- | --- | --- |"]
        for r in rs:
            pose = "-" if r["pose_m"] is None else f"{r['pose_m']}m {r['pose_deg']}°"
            memo = r["why"] + (" · " + r["note"] if r["note"] else "")
            L.append(f"| {r['a']} → {r['b']} | {r['diff'] if r['diff'] is not None else '-'} | {r['motion'] if r['motion'] is not None else '-'} | {pose} | "
                     f"{r['kind_a']}→{r['kind_b']} | {r['n_paths']} | {memo} | {r.get('sheet', '')} |")
        L.append("")
    open(os.path.join(out, "seams.md"), "w", encoding="utf-8").write("\n".join(L))


def main():
    scene = sys.argv[1] if len(sys.argv) > 1 else "camp"
    out = sys.argv[sys.argv.index("--out") + 1] if "--out" in sys.argv else P("Art", "Video", "A_1211", "check", f"seams_{scene}_1214")
    smin = float(sys.argv[sys.argv.index("--sheet-min") + 1]) if "--sheet-min" in sys.argv else 12.0
    os.makedirs(out, exist_ok=True)
    pairs = camp_pairs()
    designed = set(FLOW.get("seams", []))
    rows = []
    for (a, b), whys in pairs.items():
        ka, kb = SRC.get(a, {}).get("kind", "-"), SRC.get(b, {}).get("kind", "-")
        ca, cb = clip(a), clip(b)
        pg = pose_gap(a, b); POSE_GAP[(a, b)] = pg
        r = {"a": a, "b": b, "kind_a": ka, "kind_b": kb, "where": " / ".join(whys[:3]) + (f" 외 {len(whys)-3}" if len(whys) > 3 else ""),
             "n_paths": len(whys), "oneshot": f"{a}>{b}" in designed, "same_src": bool(same_source(a, b)),
             "pose_m": None if pg is None else round(pg[0], 2), "pose_deg": None if pg is None else round(pg[1], 1),
             "diff": None, "motion": None, "ratio": None}
        if ca and cb and ca[0] and cb[0]:
            sa, sb = ca[0], cb[0]
            r["diff"] = round(float(np.abs(sa[-1] - sb[0]).mean()), 2)
            mv = [np.abs(x - y).mean() for x, y in zip(sa[-7:], sa[-6:])] + [np.abs(x - y).mean() for x, y in zip(sb[:6], sb[1:7])]
            r["motion"] = round(float(np.mean(mv)), 2)
            r["ratio"] = round(r["diff"] / max(r["motion"], 0.5), 1)
            r["len_a"], r["len_b"] = len(sa), len(sb)
            if r["diff"] >= smin:
                fn = os.path.join(out, f"sheet_{a}__{b}.png")
                sheet(a, b, ca[2], cb[1], [
                    f"차이 {r['diff']} (움직임 {r['motion']}, {r['ratio']}배) · 자세 차 {r['pose_m']}m {r['pose_deg']}° · {ka}→{kb}",
                    f"어디서: {r['where']}"], fn)
                r["sheet"] = os.path.basename(fn)
        r["cls"], r["why"] = classify(r)
        r["note"] = note_for(a, b)
        rows.append(r)
    rows.sort(key=lambda r: -(r["diff"] or -1))
    write_md(rows, out, smin)
    keys = ["a", "b", "cls", "diff", "motion", "ratio", "pose_m", "pose_deg", "oneshot", "same_src", "kind_a", "kind_b", "n_paths", "why", "note", "where", "sheet"]
    with open(os.path.join(out, "seams.csv"), "w", newline="", encoding="utf-8-sig") as f:
        w = csv.DictWriter(f, keys, extrasaction="ignore"); w.writeheader(); w.writerows(rows)
    json.dump(rows, open(os.path.join(out, "seams.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    for r in rows:
        print(f"{r['a']:>7} > {r['b']:<7} diff={r['diff']} motion={r['motion']} ratio={r['ratio']} pose={r['pose_m']}m/{r['pose_deg']}° "
              f"one={int(r['oneshot'])} same={int(r['same_src'])} {r['kind_a']}>{r['kind_b']} | {r['where'][:60]}")
    print(len(rows), "쌍")


if __name__ == "__main__":
    main()
