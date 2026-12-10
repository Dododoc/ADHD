"""팀원이 공유 HTML(Art/Handoff/share/ADHD_마트_경로.html)에서 '메모 파일로 저장'한 .json을 메모 처리 상태에 넣는다 (12/9).

  python Tools/import_share_memos.py <ADHD_메모_*.json ...>

- Tools/previz_memo_status.json에 '대기'(done false)로 추가한다. 같은 메모(id)는 두 번 넣지 않는다.
- 적힌 것: 컷, 메모 글, 경로, 컷 안의 초, 남긴 사람(파일에 적힌 이름 · 별명), 날짜.
- 다음에 build_share_html.py로 HTML을 다시 만들면 '메모 처리 상태'에 대기로 보이고, 반영하면 done · note를 채운다.
"""
import json, os, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ST = os.path.join(ROOT, "Tools", "previz_memo_status.json")


def main(paths):
    status = json.load(open(ST, encoding="utf-8"))
    have = {s.get("id") for s in status if s.get("id")}
    added = 0
    for p in paths:
        d = json.load(open(p, encoding="utf-8"))
        if d.get("kind") != "adhd_share_memos":
            print("SKIP (메모 파일이 아님)", p); continue
        for m in d.get("memos", []):
            if m.get("id") in have:
                continue
            status.append({"id": m["id"], "cut": m["cut"], "text": m["text"], "done": False, "date": m.get("date", ""),
                           "note": "", "who": m.get("who", ""), "route": m.get("route_label") or m.get("route", ""),
                           "t": m.get("t"), "src": "share"})
            have.add(m["id"]); added += 1
            print("ADD", m["cut"], f'{m.get("t", 0):.1f}s', m["text"][:60])
    json.dump(status, open(ST, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("IMPORT_DONE", added, "added,", len(status), "total")


if __name__ == "__main__":
    main(sys.argv[1:])
