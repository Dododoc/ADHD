"""대사 목소리 뽑기 (ElevenLabs 무료 요금제, 12/10).

대사 문구는 flow.json의 lines (= Tools/build_flow.py LINES)가 기준. 자막과 같은 문구를 읽고, " / "(줄바꿈 표시)는 읽지 않는다.
말하는 사람 · 말투는 아래 CAST에서 정한다. K4-1(친구들 여럿)은 사용자가 직접 녹음하므로 뺀다.
E1-2(빈칸)는 T-3 녹음에서 단어를 지워 만들므로 뺀다.

키: 환경변수 ELEVENLABS_API_KEY, 없으면 ~/.claude.json의 elevenlabs MCP 설정 (화면에 찍지 않음).

  목소리 후보 듣기:  python Tools/voice_lines.py voices                 → 한국어 목소리 목록
                     python Tools/voice_lines.py sample <목소리ID> ...  → 각 목소리로 견본 2줄 (민수 2번 · 친구 B 13번)
  전체 뽑기:         python Tools/voice_lines.py all --minsu <ID> --friend <ID> [--takes 2]
결과: Art/Audio/voice/{컷}_{순번}_{말하는사람}_t{번}.mp3, 목록 Art/Audio/voice/voice_log.txt
무료 요금제 = 비상업 + 출처 표기 → Docs/CREDITS.md에 elevenlabs.io
"""
import json, os, sys, time, urllib.request, urllib.error

R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(R, "Art", "Audio", "voice")
MODEL = os.environ.get("ELEVEN_MODEL", "eleven_v3")

# 컷 → (말하는 사람, 말투 태그). 태그는 [ ] 안 지시로 읽지 않고 말투만 바꾼다
CAST = {
    "O-3": ("minsu", "[cheerfully]"), "K0a-1": ("minsu", "[impatient]"),
    "K2-1": ("minsu", "[surprised]"), "K2h-1": ("minsu", "[hurriedly]"),
    "K2b-1": ("minsu", "[amused, disbelieving]"), "K2d-1": ("minsu", "[amused, disbelieving]"),
    "K3-1b": ("minsu", "[hurriedly]"),
    "K4-2": ("friend", "[teasing]"), "T-3": ("friend", "[sighs]"),
    "E1-1": ("friend", "[curious]"), "E2-2": ("friend", "[puzzled]"),
    "E3-1": ("friend", "[distracted]"), "E3-2": ("friend", "[amused]"),
    "E4-3": ("friend", "[gently]"), "E5-2": ("friend", "[annoyed]"),
    "E5-2c": ("friend", "[firmly]"), "E6-1": ("friend", "[casually]"), "E6-2": ("friend", "[impatient]"),
}
SAMPLE = [("K0a-1", 0), ("E3-2", 0)]


def key():
    k = os.environ.get("ELEVENLABS_API_KEY")
    if not k:
        d = json.load(open(os.path.expanduser("~/.claude.json"), encoding="utf-8"))
        k = d.get("mcpServers", {}).get("elevenlabs", {}).get("env", {}).get("ELEVENLABS_API_KEY")
    if not k or not k.startswith("sk_"):
        sys.exit("ElevenLabs 키가 없거나 'sk_'로 시작하지 않음 (키 ID가 아니라 만들 때 한 번 보이는 키를 넣어야 함)")
    return k


def call(path, body=None):
    req = urllib.request.Request("https://api.elevenlabs.io" + path, headers={"xi-api-key": key(), "Content-Type": "application/json"},
                                 data=json.dumps(body).encode() if body is not None else None)
    try:
        with urllib.request.urlopen(req, timeout=120) as r:
            return r.read()
    except urllib.error.HTTPError as e:
        sys.exit(f"{e.code} {e.read()[:300]!r}")


def lines():
    f = json.load(open(os.path.join(R, "Assets", "_Project", "Data", "flow.json"), encoding="utf-8"))
    for cut, (who, tag) in CAST.items():
        for i, l in enumerate(f["lines"].get(cut, [])):
            yield cut, i, who, tag, l["text"].replace(" / ", " ")


def say(voice, text, tag, path):
    body = {"text": f"{tag} {text}", "model_id": MODEL, "language_code": "ko"}
    audio = call(f"/v1/text-to-speech/{voice}?output_format=mp3_44100_128", body)
    open(path, "wb").write(audio)
    return len(text)


def main(a):
    os.makedirs(OUT, exist_ok=True)
    if a[0] == "voices":
        v = json.loads(call("/v2/voices?page_size=100"))
        for x in v.get("voices", []):
            lab = x.get("labels") or {}
            print(x["voice_id"], "|", x["name"], "|", lab.get("gender"), lab.get("age"), lab.get("accent"), lab.get("language"))
        s = json.loads(call("/v1/user/subscription"))
        print("credits", s.get("character_count"), "/", s.get("character_limit"))
    elif a[0] == "sample":
        L = {(c, i): (w, t, x) for c, i, w, t, x in lines()}
        for v in a[1:]:
            for c, i in SAMPLE:
                w, t, x = L[(c, i)]
                p = os.path.join(OUT, "_sample", f"{v[:8]}_{c}.mp3"); os.makedirs(os.path.dirname(p), exist_ok=True)
                say(v, x, t, p); print("SAMPLE", p, flush=True)
    elif a[0] == "all":
        voice = {"minsu": a[a.index("--minsu") + 1], "friend": a[a.index("--friend") + 1]}
        takes = int(a[a.index("--takes") + 1]) if "--takes" in a else 2
        log = open(os.path.join(OUT, "voice_log.txt"), "a", encoding="utf-8"); n = 0
        for c, i, w, t, x in lines():
            for k in range(1, takes + 1):
                p = os.path.join(OUT, f"{c}_{i + 1}_{w}_t{k}.mp3")
                n += say(voice[w], x, t, p)
                log.write(f"{time.strftime('%m/%d %H:%M')}\t{os.path.basename(p)}\t{voice[w]}\t{MODEL}\t{t} {x}\n"); print("LINE", p, flush=True)
        print("ALL_DONE chars", n)


if __name__ == "__main__":
    main(sys.argv[1:] or ["voices"])
