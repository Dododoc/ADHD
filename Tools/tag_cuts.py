"""컷마다 제작 종류와 난이도를 붙인다 (좌표 파일의 kind · level · how).

사용: python Tools/tag_cuts.py
kind  video  = 영상으로 생성
      insert = 가까운 정지 이미지 + Unity의 미세한 흔들림 (2~3초, 넓은 화면에는 쓰지 않음)
      phone  = 폰 근접 이미지(엄지가 가장자리에 걸친 손) + Unity가 화면 내용을 그림. 폰을 드는 영상은 장면마다 하나를 같이 씀 (마트는 주머니에서 꺼냄, 차는 손에 든 채, 캠핑은 테이블에서 듦)
level 쉬움 = 카메라만 움직임 (걷기, 고개 돌리기, 일어나기, 거의 안 움직임)
      보통 = 손에 든 물건이 화면에 들어옴
      어려움 = 손이 물건을 다룸, 시간이 빨리 흐름, 사람이 다가옴
"""
import json, os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))

INSERT = {"K2a-1", "K2b-1", "K2d-1", "K2g-1", "M1-3", "T-2", "E1-2", "E4-1", "E4-2"}
PHONE = {"S0-1", "M1-1m", "M3-1", "M3-1s", "M3-1c", "M3-1g", "M3-1n", "M4-1", "M4-1g", "M4-2", "MA-2", "MA-5", "MA-6",
         "K0-1", "O-3", "CA-4", "C5-1m", "C5-1i", "C5-1s"}
HARD = {
 "M2-1b": "라면 시식: 컵이 입 쪽으로 올라오다 컷 → M2-1c",
 "M2-1c": "컵이 내려가며 '맛있네'. 컵 하나만 움직임",
 "M2-2": "라면 묶음을 들어 봄 → 물건을 따라 카트로 시선이 내려감. 손은 물건을 쥔 채 한 방향으로만",
 "M3-2": "시간이 빨리 흐름: 고정 카메라 + 시계 숫자와 진열 변화. 빨리 감기는 편집으로",
 "M6-2": "냉장고 문을 열고 캔을 꺼냄: 문이 열리다 컷 → 캔이 화면으로 들어옴",
 "E5-2": "봉지를 들어 올려 뜯기 시작하다 컷 → E5-2c",
 "E5-2c": "코펠이 그릴 위에 놓임. 물건 하나만 내려감",
 "E5-2b": "캔을 따는 순간 컷 → 캔을 들어 올려 건배 (맥주 버전)",
 "T-3": "친구(마네킹 자리)가 조리대 쪽에서 다가옴. 얼굴 없음, 화면 가장자리까지만",
}
MEDIUM_HELD = {"M1-1", "M2-1b", "M5-2", "M5-3", "M6-2", "C0-1", "C0-2", "E3-1", "E3-1b", "E5-2", "E5-2b", "S0-2"}


def tag(c):
    cid = c["id"]
    if cid in PHONE:
        lift = "주머니에서 폰을 꺼내 드는 영상" if cid[0] in "SMK" and cid != "K3-2" else "폰을 드는 영상"   # 마트: 폰은 주머니 속 (카트에 두지 않음)
        return "phone", "보통", lift + "(장면 공용) → 폰 근접 이미지 + Unity 화면. 넘김은 화면 내용이 움직이고, 누를 때만 엄지 조각이 움직임"
    if cid in INSERT:
        return "insert", "쉬움", "가까운 정지 이미지 + Unity 흔들림 (E4는 흔들림이 연출 자체)"
    if cid in HARD:
        return "video", "어려움", HARD[cid]
    held = any(c[k].get("held") for k in ("start", "end"))
    if held or cid in MEDIUM_HELD:
        return "video", "보통", "손에 든 물건은 화면 아래에서 한 방향으로만 움직임"
    return "video", "쉬움", "카메라만 움직임"


if __name__ == "__main__":
    flow = json.load(open(os.path.join(ROOT, "Assets", "_Project", "Data", "flow.json"), encoding="utf-8"))
    used = set(sum(flow["sequences"].values(), []))
    for sc in ("mart", "camp"):
        for i in flow[sc]["initial"]: used.update(i["approach"])
        for t in flow[sc]["tails"].values(): used.update(t["clips"])
    for r in flow["mart"]["results"].values(): used.update(r["cart"])
    for t in flow["mart"]["tails"].values(): used.update(t.get("cart", []))
    for sc in ("mart", "camp"):
        for ini in flow[sc]["initial"]:
            for v in ini.get("routes", {}).values(): used.update(v)
        for t in flow[sc]["tails"].values(): used.update(t.get("burnt", []))
    for e in flow["endings"].values():
        for k in ("clips", "맥주", "drink"): used.update(e.get(k, []))
    count = {}
    for sc in ("mart", "camp"):
        p = os.path.join(ROOT, "Art", "Blender", "layout", f"{sc}_cuts.json"); d = json.load(open(p, encoding="utf-8"))
        for c in d["cuts"]:
            c["kind"], c["level"], c["how"] = tag(c)
            if c["id"] in used:
                count[(c["kind"], c["level"])] = count.get((c["kind"], c["level"]), 0) + 1
        json.dump(d, open(p, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    for k in sorted(count): print(k, count[k])
    print("영상:", sum(v for (k, _), v in count.items() if k == "video"), "/ 근접 이미지:", count.get(("insert", "쉬움"), 0), "/ 폰 화면 컷:", sum(v for (k, _), v in count.items() if k == "phone"))
