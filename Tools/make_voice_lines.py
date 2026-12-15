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
    ap.add_argument("cmd", nargs="?", default="plan", choices=["plan", "gen", "post", "derive", "webgen"])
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

    if a.cmd == "webgen":       # Art/Audio/voice/WEB_GEN.md 다시 만들기 (웹 무료 = 내 목소리 3칸 → 사람 순서대로 묶음)
        order = spec.get("speaker_order") or list(S)
        st = {0.0: "Creative (0)", 0.5: "Natural (0.5)", 1.0: "Robust (1)"}
        out = ["# 웹에서 대사 뽑기 (ElevenLabs 무료, 12/15)", "",
               "`python Tools/make_voice_lines.py webgen`으로 다시 만듦 (기준 `Art/Audio/voice/voice_lines.json`). 필수(must) 줄만.", "",
               "1. elevenlabs.io → Voices → Library에서 아래 voice id로 찾아 **Add to my voices**. 무료는 내 목소리 **3칸**이라 묶음 1(주인공 · 민수 · 여자 친구)을 다 뽑은 뒤 지우고 묶음 2(남자 친구 · 정육 · 시식), 묶음 3(계산원) 순서로 바꿔 넣기",
               "2. Text to Speech → 모델 **Eleven v4** (12/15 실제로 쓴 모델), Stability는 표의 값. Speed · Style 칸은 기본값",
               "3. 글을 [ ] 태그까지 그대로 붙여 넣고 2~3번 뽑아 제일 자연스러운 것을 `Art/Audio/work/voice_raw/<id>_t1.mp3`로 저장(다음은 _t2 …)",
               "4. `python Tools/make_voice_lines.py post --only <id> --take 1` → `Art/Audio/voice/<id>.mp3`",
               "5. 다 되면 `python Tools/voice_to_cues.py --write` → `python Tools/build_sound_timeline.py`",
               "6. AI로 어색한 줄은 json의 `record_by_teammate`를 true로 → 팀원 녹음. V19(기억 속 부탁)는 V17을 post한 뒤 `derive`",
               "", "무료 요금제는 비상업 + 출처 표기 → 쓰면 `Docs/CREDITS.md`에 elevenlabs.io 한 줄.", ""]
        total = 0
        for gi, grp in enumerate([order[i:i + 3] for i in range(0, len(order), 3)], 1):
            out += [f"## 묶음 {gi}: " + " · ".join(S[k]["name"].split(" —")[0] for k in grp), "",
                    "목소리: " + " / ".join(f"{S[k]['name'].split(' —')[0]} = {S[k]['library_voice'].split(' (')[0]} `{S[k]['voice_id']}`" for k in grp), "",
                    "| 줄 id | 누구 | 붙여 넣을 글 | Stability | 저장 이름 | 컷 · 초 |", "|---|---|---|---|---|---|"]
            for k in grp:
                for l in spec["lines"]:
                    if l["speaker"] != k or l["status"] != "script" or l.get("priority") != "must" or not l["text_tts"]:
                        continue
                    total += len(l["text_tts"])
                    cuts = ", ".join(f"{c['cut']} {c['t']}초" for c in l["cuts"][:2]) + (" …" if len(l["cuts"]) > 2 else "")
                    out.append(f"| {l['id']} | {S[k]['name'].split(' —')[0]} | {l['text_tts']} | {st.get(S[k].get('stability'), S[k].get('stability'))} | `Art/Audio/work/voice_raw/{l['id']}_t1.mp3` | {cuts} |")
            out.append("")
        out.append(f"합 약 {total}글자 (1번씩).")
        open(os.path.join(R, "Art", "Audio", "voice", "WEB_GEN.md"), "w", encoding="utf-8").write("\n".join(out) + "\n")
        print("WEB_GEN.md", total, "글자")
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
        # 12/16: squeeze = [[시작초, 끝초, 남길초], ...] (테이크 원본 기준 초) → 그 구간(말 사이 쉼)을 남길초만 남기고 줄임.
        #        구간 앞쪽 절반 · 뒤쪽 절반을 남겨 이어 붙임 (쉼 안이라 이음매 소리 없음). trim_start보다 먼저 적용
        if l.get("squeeze"):
            import tempfile
            cuts, t = [], 0.0
            for s0, s1, keep in sorted(l["squeeze"]):
                h = float(keep) / 2
                cuts.append((t, float(s0) + h)); t = float(s1) - h
            parts = "".join(f"[0:a]atrim=start={a0}" + (f":end={a1}" if a1 is not None else "") + f",asetpts=PTS-STARTPTS[p{i}];"
                            for i, (a0, a1) in enumerate(cuts + [(t, None)]))
            n = len(cuts) + 1
            tmp = os.path.join(tempfile.gettempdir(), f"_sq_{l['id']}.wav")
            ff(["-i", src, "-filter_complex", parts + "".join(f"[p{i}]" for i in range(n)) + f"concat=n={n}:v=0:a=1[o]",
                "-map", "[o]", "-ar", "44100", "-ac", "1", tmp])
            src = tmp
        # 12/16: post_af = 거리 필터 뒤에 더 거는 ffmpeg 필터 (V09: 압축 + 음량 올림 + 리미터. Unity vol은 1.0이 끝이라)
        post_af = ("," + l["post_af"]) if l.get("post_af") else ""
        # 앞뒤 무음 자르기 → 거리 · 전화 필터 → 음량 맞춤. 끝에 0.15초 페이드아웃 (클릭 방지)
        # 12/15: trim_start = 테이크 앞 N초 버림 (앞 웃음 숨 등), filter_split = {"at": 초, "to": 필터, "xf": 교차초}
        #        → at초까지 filter, 그 뒤 to 필터로 xf초 교차 (V17: 멀리서 외치다 가까워짐 far → mid)
        pre = f"atrim=start={l['trim_start']},asetpts=PTS-STARTPTS," if l.get("trim_start") else ""
        trim = pre + "silenceremove=start_periods=1:start_threshold=-45dB,areverse,silenceremove=start_periods=1:start_threshold=-45dB,areverse"
        tail = "afade=t=in:d=0.01,areverse,afade=t=in:d=0.15,areverse,apad=pad_dur=0.15"
        sp_ = l.get("filter_split")
        if sp_:
            t0 = float(sp_["at"]); t1 = t0 + float(sp_.get("xf", 0.3))
            fa = f"volume='if(lt(t,{t0}),1,if(lt(t,{t1}),({t1}-t)/{t1 - t0},0))':eval=frame"
            fb = f"volume='if(lt(t,{t0}),0,if(lt(t,{t1}),(t-{t0})/{t1 - t0},1))':eval=frame"
            fc = (f"[0:a]{trim},asplit=2[a][b];[a]{F[l['filter']]},aresample=44100,{fa}[x];"
                  f"[b]{F[sp_['to']]},aresample=44100,{fb}[y];[x][y]amix=inputs=2:normalize=0{post_af},{tail}[o]")
            ff(["-i", src, "-filter_complex", fc, "-map", "[o]", "-ar", "44100", "-ac", "1", "-c:a", "libmp3lame", "-b:a", "160k", dst])
        else:
            af = f"{trim},{F[l['filter']]}{post_af},{tail}"
            ff(["-i", src, "-af", af, "-ar", "44100", "-ac", "1", "-c:a", "libmp3lame", "-b:a", "160k", dst])
        if l.get("take") != a.take:     # 12/15: 고른 테이크를 json에 남김 (듣기 페이지 Tools/build_voice_listen.py가 ★로 표시)
            l["take"] = a.take
            open(SPEC, "w", encoding="utf-8").write(json.dumps(spec, ensure_ascii=False, indent=1))
        print("후처리", l["filter"], f"t{a.take} →", l["file"])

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
