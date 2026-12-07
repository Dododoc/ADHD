"""게임이 실제로 이어 붙이는 컷 순서 (12/8). FlowRunner.cs와 같은 규칙으로 flow.json에서 마트 · 캠핑 경로를 뽑는다.

  python Tools/flow_routes.py            → 경로 목록 출력
  from flow_routes import routes; routes("mart") → [{"key", "label", "cuts": [...]}, ...]
경로 = 허브 → 초기 생각의 다가가는 컷 → (꼬리 생각) 결과 컷(routes가 있으면 그것, 없으면 clips 중 다가가는 컷에 없는 것 + 필요하면 return)
마트는 뒤에 계산대(to_checkout) · 결과별 카트 컷을 붙인다.
"""
import json, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def flow():
    return json.load(open(os.path.join(ROOT, "Assets", "_Project", "Data", "flow.json"), encoding="utf-8"))


def _arr(x):
    return [] if x is None else (list(x) if isinstance(x, list) else [x])


def routes(scene, with_tail=True):
    F = flow(); S = F[scene]; hub_start = _arr(F.get("hub_start")); out = []
    for i, ini in enumerate(S["initial"], 1):
        ap = _arr(ini.get("approach"))
        for tk in ini["tails"]:
            tail = S["tails"][tk]
            r = (ini.get("routes") or {}).get(tk)
            if r is not None:
                res = list(r)
            else:
                res = [c for c in _arr(tail.get("clips")) if c not in ap]
                ret = ini.get("return")
                if isinstance(ret, str) and res and res[0] in hub_start:
                    res.insert(0, ret)
            cuts = [S["hub"]] + ap + res
            if scene == "mart" and with_tail:
                R = S["results"][tail["result"]]
                cuts += _arr(F["sequences"]["to_checkout"]) + _arr(tail.get("cart") or R.get("cart"))
            out.append({"key": f"{scene}{i}-{tk}", "label": f"생각 {i}: {ini['text']} → {tail['text']}", "cuts": cuts,
                        "split": 1 + len(ap)})   # cuts[split]부터가 꼬리 생각 뒤
    return out


if __name__ == "__main__":
    import sys
    for sc in sys.argv[1:] or ["mart"]:
        for r in routes(sc):
            print(r["key"], " → ".join(r["cuts"]))
