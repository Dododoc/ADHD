# -*- coding: utf-8 -*-
"""motion.json → 컷마다 1/6초 한 글자: W 앞으로 감(확대) · T 제자리 돎(옆으로 밀림, 확대 없음) · . 가만 · b 뒤로/줌아웃 · ? 흔들림
python classify.py [cut ...]"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
M = json.load(open(os.path.join(HERE, "motion.json")))
WALK_S, TURN_TX = 0.9, 2.5

def med3(xs):
    return [sorted(xs[max(0, i - 1):i + 2])[len(xs[max(0, i - 1):i + 2]) // 2] for i in range(len(xs))]

def line(c):
    r = M[c]; s = med3(r["s"]); tx = r["tx"]; d = r["d"]
    out = ""
    for i in range(len(s)):
        if s[i] > WALK_S: out += "W"
        elif s[i] < -WALK_S: out += "b"
        elif abs(tx[i]) > TURN_TX: out += "T"
        elif d[i] > 6: out += "?"
        else: out += "."
    return out

def spans(l, ch="W", fps=6):
    out, i = [], 0
    while i < len(l):
        if l[i] == ch:
            j = i
            while j < len(l) and l[j] == ch: j += 1
            out.append((round(i / fps, 1), round(j / fps, 1))); i = j
        else: i += 1
    return out

if __name__ == "__main__":
    for c in sys.argv[1:] or sorted(M):
        l = line(c)
        w = l.count("W") / max(1, len(l))
        print(f"{c:8s} {len(l)/6:5.1f}s W{w:4.0%} {l}")
