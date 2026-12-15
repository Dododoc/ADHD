# -*- coding: utf-8 -*-
"""대사 목소리 뽑기 + 후처리 (12/15 설계). 기준 = Art/Audio/voice/voice_lines.json, 설명 = Docs/VOICE_LINES.md

기본은 --dry-run (아무것도 부르지 않음, 글자 수 · 크레딧 · 할 일만 출력). 실제로 뽑으려면 --go, 그리고 한 번에 한 줄(--only).

  python Tools/make_voice_lines.py                         # 전체 미리보기 (글자 수 · 크레딧 추정)
  python Tools/make_voice_lines.py gen --only V05_call_where --go           # 한 줄 1테이크 뽑기 → Art/Audio/work/voice_raw/V05_call_where_t1.mp3
  python Tools/make_voice_lines.py gen --only V05_call_where --alt 0 --go   # alts[0] 문구로 뽑기
  python Tools/make_voice_lines.py post --only V05_call_where --take 1      # 고른 테이크 → 필터 · 음량 → Art/Audio/voice/V05_call_where.mp3
  python Tools/make_voice_lines.py derive --only V19_B_memory_blank          # V17에서 단어 무음 (derive.mute 초를 json에 적은 뒤)

키: 환경변수 ELEVENLABS_API_KEY, 없으면 ~/.claude.json의 elevenlabs MCP 설정 (Tools/voice_lines.py와 같은 방식, 화면에 찍지 않음).
speakers의 voice_id가 비어 있으면 뽑지 않는다. 무료 요금제 = 비상업 + 출처 표기 → Docs/CREDITS.md에 elevenlabs.io
"""
import argparse, json, os, subprocess, sys, time, urllib.request, urllib.error

R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SPEC = os.path.join(R, "Art", "Audio", "voice", "voice_lines.json")
RAW = os.path.join(R, "Art", "Audio", "work", "voice_raw")      # 테이크 (타임라인 목록에 안 뜨는 곳)
LOG = os.path.join(R, "Art", "Audio", "voice", "voice_log.txt")
FFMPEG = os.environ.get("FFMPEG") or "ffmpeg"


def key():
    k = os.environ.get("ELEVENLABS_API_KEY")
    if not k:
        try:
            d = json.load(open(os.path.expanduser("~/.claude.json"), encoding="utf-8"))
            k = d.get("mcpServers", {}).get("elevenlabs", {}).get("env", {}).get("ELEVENLABS_API_KEY")
        except Exception:
            k = None
    if not k or not k.startswith("sk_"):
        sys.exit("ElevenLabs 키가 없음 (환경변수 ELEVENLABS_API_KEY 또는 ~/.claude.json elevenlabs MCP)")
    return k


def tts(voice_id, text, s):
    body = {"text": text, "model_id": s.get("model", "eleven_v3"), "language_code": "ko",
            "voice_settings": {"stability": s.get("stability", 0.5), "similarity_boost": s.get("similarity_boost", 0.75),
                               "style": s.get("style", 0.0), "use_speaker_boost": True}}
    if s.get("model") != "eleven_v3" and s.get("speed", 1.0) != 1.0:     # v3는 speed를 안 받음
        body["voice_settings"]["speed"] = s["speed"]
    req = urllib.request.Request(f"https://api.elevenlabs.io/v1/text-to-speech/{voice_id}?output_format=mp3_44100_128",
                                 headers={"xi-api-key": key(), "Content-Type": "application/json"}, data=json.dumps(body).encode())
    try:
        with urllib.request.urlopen(req, timeout=120) as r:
            return r.read()
    except urllib.error.HTTPError as e:
        sys.exit(f"ElevenLabs {e.code}: {e.read()[:300]!r}")


def load():
    return json.load(open(SPEC, encoding="utf-8"))


def text_of(line, alt):
    if alt is None:
        return line["text_tts"]
    return line["alts"][alt]


def credits(text, model):
    # v3 · multilingual v2 = 1글자 1크레딧, flash · turbo = 0.5 (웹 기준. 태그 [ ]도 글자로 셈)
    return len(text) * (0.5 if "flash" in model or "turbo" in model else 1.0)


def next_take(lid):
    k = 1
    while os.path.exists(os.path.join(RAW, f"{lid}_t{k}.mp3")):
        k += 1
    return k


def ff(args):
    subprocess.run([FFMPEG, "-v", "error", "-y", *args], check=True)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("cmd", nargs="?", default="plan", choices=["plan", "gen", "post", "derive"])
    ap.add_argument("--only", help="줄 id 하나 (gen은 반드시)")
    ap.add_argument("--alt", type=int, help="alts[번호] 문구로 뽑기")
    ap.add_argument("--take", type=int, default=1, help="post: 쓸 테이크 번호")
    ap.add_argument("--go", action="store_true", help="실제로 ElevenLabs를 부름 (없으면 dry-run)")
    ap.add_argument("--all-status", action="store_true", help="plan: proposal · question 줄도 합계에 넣기")
    a = ap.parse_args()
    spec = load(); S = spec["speakers"]; F = spec["filters"]
    lines = {l["id"]: l for l in spec["lines"]}

    if a.cmd == "plan":
        tot = {"script": 0, "proposal": 0, "question": 0, "dropped": 0}
        print(f"{'id':24} {'누구':8} {'상태':9} {'우선':5} 글자  컷수  문구")
        for l in spec["lines"]:
            t = l["text_tts"]; n = len(t)
            if not t:
                print(f"{l['id']:24} {l['speaker']:8} {l['status']:9} {l['priority']:5}    -  {len(l['cuts']):3}  (derive {l['derive']['from']})"); continue
            tot[l["status"]] += credits(t, S[l["speaker"]].get("model", "eleven_v3"))
            print(f"{l['id']:24} {l['speaker']:8} {l['status']:9} {l['priority']:5} {n:4}  {len(l['cuts']):3}  {t}")
        print("크레딧(1테이크):", {k: int(v) for k, v in tot.items()}, "합", int(sum(tot.values())))
        miss = [k for k, v in S.items() if not v.get("voice_id")]
        if miss:
            print("voice_id 비어 있음:", ", ".join(miss), "→ 목소리를 고른 뒤 voice_lines.json speakers에 적기")
        return

    if not a.only or a.only not in lines:
        sys.exit("--only <줄 id>가 필요함 (한 번에 한 줄)")
    l = lines[a.only]; sp = S[l["speaker"]]

    if a.cmd == "gen":
        text = text_of(l, a.alt)
        if not text:
            sys.exit("이 줄은 뽑지 않고 derive로 만듦")
        k = next_take(l["id"]); dst = os.path.join(RAW, f"{l['id']}_t{k}.mp3")
        c = credits(text, sp.get("model", "eleven_v3"))
        print(f"[{'GO' if a.go else 'DRY'}] {l['id']} ({sp['name']}) {sp.get('model')} stab={sp.get('stability')} ~{int(c)}크레딧\n  글: {text}\n  → {os.path.relpath(dst, R)}")
        if not a.go:
            return
        if not sp.get("voice_id"):
            sys.exit(f"speakers.{l['speaker']}.voice_id가 비어 있음")
        os.makedirs(RAW, exist_ok=True)
        open(dst, "wb").write(tts(sp["voice_id"], text, sp))
        with open(LOG, "a", encoding="utf-8") as f:
            f.write(f"{time.strftime('%m/%d %H:%M')}\t{os.path.basename(dst)}\t{sp['voice_id']}\t{sp.get('model')}\t{text}\n")
        print("저장", os.path.relpath(dst, R))

    elif a.cmd == "post":
        src = os.path.join(RAW, f"{l['id']}_t{a.take}.mp3")
        if not os.path.exists(src):
            sys.exit("테이크 없음: " + os.path.relpath(src, R))
        dst = os.path.join(R, *l["file"].split("/"))
        # 앞뒤 무음 자르기 → 거리 · 전화 필터 → 음량 맞춤. 끝에 0.15초 페이드아웃 (클릭 방지)
        trim = "silenceremove=start_periods=1:start_threshold=-45dB,areverse,silenceremove=start_periods=1:start_threshold=-45dB,areverse"
        af = f"{trim},{F[l['filter']]},afade=t=in:d=0.01,areverse,afade=t=in:d=0.15,areverse,apad=pad_dur=0.15"
        ff(["-i", src, "-af", af, "-ar", "44100", "-ac", "1", "-c:a", "libmp3lame", "-b:a", "160k", dst])
        print("후처리", l["filter"], "→", l["file"])

    elif a.cmd == "derive":
        d = l.get("derive") or sys.exit("derive 줄이 아님")
        base = lines[d["from"]]; src = os.path.join(R, *base["file"].split("/"))
        if not os.path.exists(src):
            sys.exit(f"먼저 {d['from']}을 post까지 해야 함")
        if not d.get("mute"):
            sys.exit("derive.mute = [시작초, 끝초] ('키친타월' 구간)을 voice_lines.json에 적은 뒤 다시")
        s0, s1 = d["mute"]; st = d.get("keep_from") or 0
        af = f"volume=enable='between(t,{s0},{s1})':volume=0,atrim=start={st},asetpts=PTS-STARTPTS,{F[l['filter']]}"
        dst = os.path.join(R, *l["file"].split("/"))
        ff(["-i", src, "-af", af, "-ar", "44100", "-ac", "1", "-c:a", "libmp3lame", "-b:a", "160k", dst])
        print("derive", d["from"], f"무음 {s0}~{s1}초 →", l["file"])


if __name__ == "__main__":
    main()
