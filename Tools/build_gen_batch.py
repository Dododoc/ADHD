"""생성 묶음 만들기 (12/11 밤): requests.json + units/media_ids.json → generate_video_batch 요청 목록.

  python Tools/build_gen_batch.py 단위 [단위 ...] > 묶음.json
이어짐 잠금: media_ids.json의 start_lock / end_lock = 앞 · 뒤 영상의 실제 프레임(올린 그림)을 start_image / end_image로 넣음.
이음새 하나마다 한쪽만 잠그면 됨 (뒤 컷을 먼저 뽑았으면 앞 컷의 end_image로).
"""
import json, os, sys
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
U = os.path.join(ROOT, "Art/Video/A_1211/units")
R = json.load(open(os.path.join(U, "requests.json"), encoding="utf-8"))
M = json.load(open(os.path.join(U, "media_ids.json"), encoding="utf-8"))
out = []
for i, u in enumerate(sys.argv[1:]):
    r = R[u]; med = [{"role": "video_references", "value": M["video"][u]}]
    med += [{"role": "image_references", "value": s} for s in r["sheets"]]
    # 시작 · 끝 그림은 참조 그림 뒤에 (앞에 두면 @Image 번호가 밀릴 수 있음)
    if u in M["start_lock"]: med.append({"role": "start_image", "value": M["lock"][M["start_lock"][u]]})
    if u in M["end_lock"]: med.append({"role": "end_image", "value": M["lock"][M["end_lock"][u]]})
    p = r["prompt"]
    if u in M["end_lock"]:
        p += "\nThe final frame must match the given end image exactly (same people, same places, same phone)."
    if u in M["start_lock"]:
        p += "\nThe first frame must match the given start image exactly."
    out.append({"index": i, "params": {"model": r["model"], "mode": "omni_reference", "resolution": "480p", "duration": r["duration"],
                                        "aspect_ratio": "16:9", "generate_audio": False, "prompt": p, "medias": med}})
print(json.dumps(out, ensure_ascii=False))
