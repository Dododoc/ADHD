# -*- coding: utf-8 -*-
"""대사 목소리 뽑기 + 후처리 (12/15 설계). 기준 = Art/Audio/voice/voice_lines.json, 설명 = Docs/VOICE_LINES.md

기본은 --dry-run (아무것도 부르지 않음, 글자 수 · 크레딧 · 할 일만 출력). 실제로 뽑으려면 --go, 그리고 한 번에 한 줄(--only).

  python Tools/make_voice_lines.py                         # 전체 미리보기 (글자 수 · 크레딧 추정)
  python Tools/make_voice_lines.py gen --only V05_call_where --go           # 한 줄 1테이크 뽑기 → Art/Audio/work/voice_raw/V05_call_where_t1.mp3
  python Tools/make_voice_lines.py gen --only V05_call_where --alt 0 --go   # alts[0] 문구로 뽑기
  python Tools/make_voice_lines.py post --only V05_call_where --take 1      # 고른 테이크 → 필터 · 음량 → Art/Audio/voice/V05_call_where.mp3
  python Tools/make_voice_lines.py derive --only V19_B_memory_blank          # V17에서 단어 무음 (derive.mute 초를 json에 적은 뒤)
  python Tools/make_voice_lines.py ir                                        # 12/16 공간 울림 IR(Tools/voice_ir/) 다시 만들기

키: 환경변수 ELEVENLABS_API_KEY, 없으면 ~/.claude.json의 elevenlabs MCP 설정 (Tools/voice_lines.py와 같은 방식, 화면에 찍지 않음).
speakers의 voice_id가 비어 있으면 뽑지 않는다. 무료 요금제 = 비상업 + 출처 표기 → Docs/CREDITS.md에 elevenlabs.io
"""
import argparse, json, math, os, subprocess, sys, tempfile, time, urllib.request, urllib.error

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


# ---- 12/16 후처리 다시 짬 ("마이크 소리 같다" 메모) ----------------------------------------------
# 예전: 필터 끝의 loudnorm(한 번에 걸면 말마다 음량을 계속 밀고 당기는 자동 음량 = 방송 · 마이크 느낌)
#       + aecho 짧은 메아리(25~140 ms, 통 · 확성기 같은 울림) + 120~200 Hz 고역 통과(얇은 소리).
# 지금: 필터 = {"eq": 고르게 깎는 EQ만, "room": 공간 울림 IR 이름, "wet": 울림 비율, "lufs": 목표 음량}
#       → 울림은 합성 임펄스 응답(Tools/voice_ir/*.wav, `make_voice_lines.py ir`로 다시 만듦)을 afir로 섞고,
#       음량은 다 만든 뒤 한 번 재서 그만큼 고정으로 올리고 내림(정적 이득). 압축은 전화(phone)에만.
#       끝에 봉우리만 막는 리미터(-1.5 dBFS). 필터가 문자열이면 예전 방식 그대로 (filters_before_1216).
IR_DIR = os.path.join(R, "Tools", "voice_ir")      # 소리 목록(타임라인)에 안 뜨게 Tools 아래
IR_SPEC = {   # 이름: (앞 지연 ms, 이른 반사 [(ms, 크기)], 고음 잔향 RT60 초, 저음 잔향 RT60 초, 잔향 저역통과 Hz)
    "mart": (6, [(9, .45), (14, .35), (21, .30), (29, .22), (37, .18), (48, .12)], 0.45, 0.80, 4500),   # 마트: 넓지만 진열대가 소리를 먹는 실내
    "camp": (14, [], 0.25, 0.45, 3000),                                                            # 야외 캠핑장: 벽 없음, 나무 · 텐트에 아주 옅은 꼬리만
    "car": (1, [(2.5, .5), (4.1, .4), (6.3, .3), (8.8, .2)], 0.10, 0.16, 5000),                     # 차 안: 아주 작은 방
}


def make_ir(name, force=False):
    import numpy as np, wave
    p = os.path.join(IR_DIR, name + ".wav")
    if os.path.exists(p) and not force:
        return p
    from scipy.signal import butter, lfilter
    sr = 44100; pre, taps, rt_hi, rt_lo, lp = IR_SPEC[name]
    n = int(sr * (max(rt_lo, rt_hi) * 1.2 + 0.06))
    rng = np.random.default_rng(1216)
    t = np.arange(n) / sr
    hi = rng.standard_normal(n) * np.exp(-6.91 * t / rt_hi)
    lo = lfilter(*butter(2, lp / (sr / 2)), rng.standard_normal(n)) * np.exp(-6.91 * t / rt_lo)
    tail = (0.5 * hi + lo) * np.clip(t / 0.012, 0, 1)           # 꼬리는 12 ms에 걸쳐 차오름
    ir = np.zeros(n + int(sr * 0.06))
    d0 = int(sr * pre / 1000)
    ir[d0:d0 + n] += tail / np.sqrt(np.sum(tail ** 2)) * 0.8
    for ms, g in taps:                                         # 이른 반사: 조금 번진 점(짧은 저역통과 노이즈 덩어리)
        k = d0 + int(sr * ms / 1000)
        blip = lfilter(*butter(2, 6000 / (sr / 2)), np.r_[1.0, np.zeros(63)])
        ir[k:k + 64] += g * blip
    ir = lfilter(*butter(2, 150 / (sr / 2), "high"), ir)         # 웅웅거림 방지
    ir /= np.sqrt(np.sum(ir ** 2))                             # 에너지 1 = 울림만 들었을 때 원래 소리와 비슷한 크기
    os.makedirs(IR_DIR, exist_ok=True)
    pcm = (ir / max(1.0, np.abs(ir).max()) * 32000).astype("<i2")
    with wave.open(p, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr); w.writeframes(pcm.tobytes())
    with open(p + ".scale", "w") as f:                          # 16비트로 줄이며 바꾼 크기 (afir에서 되돌림)
        f.write(str(max(1.0, float(np.abs(ir).max()))))
    return p


def lufs(path):
    o = subprocess.run([FFMPEG, "-hide_banner", "-nostats", "-i", path, "-af", "ebur128=peak=true", "-f", "null", "-"],
                       capture_output=True, text=True, encoding="utf-8", errors="replace").stderr
    i = o.rfind("Integrated loudness:")
    import re
    m = re.search(r"I:\s+(-?[\d.]+) LUFS", o[i:]) if i >= 0 else None
    return float(m.group(1)) if m else -70.0


def source_wav(src, l, td):
    """테이크 → 손질한 원본 wav: squeeze(말 사이 쉼 줄이기) → trim_start → tempo(빠르기, 음높이 그대로) → 앞뒤 무음 자르기."""
    cur = src
    # 12/16: squeeze = [[시작초, 끝초, 남길초], ...] (테이크 원본 기준 초) → 그 구간(말 사이 쉼)을 남길초만 남기고 줄임.
    if l.get("squeeze"):
        cuts, t = [], 0.0
        for s0, s1, keep in sorted(l["squeeze"]):
            h = float(keep) / 2
            cuts.append((t, float(s0) + h)); t = float(s1) - h
        parts = "".join(f"[0:a]atrim=start={a0}" + (f":end={a1}" if a1 is not None else "") + f",asetpts=PTS-STARTPTS[p{i}];"
                        for i, (a0, a1) in enumerate(cuts + [(t, None)]))
        n = len(cuts) + 1
        out = os.path.join(td, "sq.wav")
        ff(["-i", cur, "-filter_complex", parts + "".join(f"[p{i}]" for i in range(n)) + f"concat=n={n}:v=0:a=1[o]",
            "-map", "[o]", "-ar", "44100", "-ac", "1", out])
        cur = out
    pre = f"atrim=start={l['trim_start']},asetpts=PTS-STARTPTS," if l.get("trim_start") else ""
    tempo = f"atempo={l['tempo']}," if l.get("tempo") else ""
    out = os.path.join(td, "src.wav")
    ff(["-i", cur, "-af", pre + tempo + "silenceremove=start_periods=1:start_threshold=-45dB,areverse,"
        "silenceremove=start_periods=1:start_threshold=-45dB,areverse", "-ar", "44100", "-ac", "1", out])
    return out


def render_chain(src, f, out):
    """거리 · 공간 필터 하나를 걸고 목표 음량(f.lufs)에 정적으로 맞춤. f가 문자열이면 예전 방식(-af 그대로)."""
    if isinstance(f, str):
        ff(["-i", src, "-af", f, "-ar", "44100", "-ac", "1", out])
        return out
    tmp = out[:-4] + "_raw.wav"
    eq = f.get("eq") or "anull"
    if f.get("room") and f.get("wet", 0) > 0:
        ir = make_ir(f["room"]); sc = float(open(ir + ".scale").read())
        # 울림 꼬리가 잘리지 않게 뒤에 여유를 붙인 뒤 [원래 소리] + wet × [울림]
        fc = (f"[0:a]{eq},apad=pad_dur=0.8,asplit=2[d][w];[1:a]volume={sc}[ir];"
              f"[w][ir]afir=dry=1:wet=1:irnorm=-1:irgain=1:gtype=none[r];"
              f"[d][r]amix=inputs=2:weights='1 {f['wet']}':normalize=0:duration=first[o]")
        ff(["-i", src, "-i", ir, "-filter_complex", fc, "-map", "[o]", "-ar", "44100", "-ac", "1", tmp])
    else:
        ff(["-i", src, "-af", eq, "-ar", "44100", "-ac", "1", tmp])
    g = float(f.get("lufs", -20)) - lufs(tmp)
    ff(["-i", tmp, "-af", f"volume={g:.2f}dB", "-ar", "44100", "-ac", "1", "-c:a", "pcm_f32le", out])
    return out


def finish(src, dst, post_af=None, fade_in=True):
    """봉우리만 막는 리미터(-1.5 dBFS) + 끝 무음 자르기 + 짧은 페이드 → mp3."""
    pa = (post_af + ",") if post_af else ""
    af = (pa + "alimiter=limit=0.84:attack=3:release=60:level=disabled,"
          "areverse,silenceremove=start_periods=1:start_threshold=-60dB,areverse,"
          + ("afade=t=in:d=0.01," if fade_in else "") + "areverse,afade=t=in:d=0.15,areverse,apad=pad_dur=0.15")
    ff(["-i", src, "-af", af, "-ar", "44100", "-ac", "1", "-c:a", "libmp3lame", "-b:a", "160k", dst])


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("cmd", nargs="?", default="plan", choices=["plan", "gen", "post", "derive", "webgen", "ir"])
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

    if a.cmd == "ir":
        for n in IR_SPEC:
            print("IR", make_ir(n, force=True))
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
        with tempfile.TemporaryDirectory() as td:
            s = source_wav(src, l, td)
            # filter_split = {"at": 초, "to": 필터, "xf": 교차초} → at초까지 filter, 그 뒤 to 필터로 xf초 교차 (V17: 멀리서 외치다 가까워짐)
            sp_ = l.get("filter_split")
            if sp_:
                wa = render_chain(s, F[l["filter"]], os.path.join(td, "a.wav"))
                wb = render_chain(s, F[sp_["to"]], os.path.join(td, "b.wav"))
                t0 = float(sp_["at"]); t1 = t0 + float(sp_.get("xf", 0.3))
                fa = f"volume='if(lt(t,{t0}),1,if(lt(t,{t1}),({t1}-t)/{t1 - t0},0))':eval=frame"
                fb = f"volume='if(lt(t,{t0}),0,if(lt(t,{t1}),(t-{t0})/{t1 - t0},1))':eval=frame"
                mixed = os.path.join(td, "m.wav")
                ff(["-i", wa, "-i", wb, "-filter_complex", f"[0:a]{fa}[x];[1:a]{fb}[y];[x][y]amix=inputs=2:normalize=0:duration=longest[o]",
                    "-map", "[o]", "-ar", "44100", "-ac", "1", mixed])
            else:
                mixed = render_chain(s, F[l["filter"]], os.path.join(td, "a.wav"))
            finish(mixed, dst, l.get("post_af"))
        if l.get("take") != a.take:     # 12/15: 고른 테이크를 json에 남김 (듣기 페이지 Tools/build_voice_listen.py가 ★로 표시)
            l["take"] = a.take
            open(SPEC, "w", encoding="utf-8").write(json.dumps(spec, ensure_ascii=False, indent=1))
        print("후처리", l["filter"] + (f"→{sp_['to']}" if sp_ else ""), f"t{a.take} →", l["file"], f"(파일 {lufs(dst):.1f} LUFS, 게임 vol {l['gain']} → 실효 {lufs(dst) + 20 * math.log10(l['gain']):.1f})")

    elif a.cmd == "derive":
        d = l.get("derive") or sys.exit("derive 줄이 아님")
        base = lines[d["from"]]; src = os.path.join(R, *base["file"].split("/"))
        if not os.path.exists(src):
            sys.exit(f"먼저 {d['from']}을 post까지 해야 함")
        if not d.get("mute"):
            sys.exit("derive.mute = [시작초, 끝초] ('키친타월' 구간)을 voice_lines.json에 적은 뒤 다시")
        s0, s1 = d["mute"]; st = d.get("keep_from") or 0
        dst = os.path.join(R, *l["file"].split("/"))
        with tempfile.TemporaryDirectory() as td:
            m = os.path.join(td, "mute.wav")
            ff(["-i", src, "-af", f"volume=enable='between(t,{s0},{s1})':volume=0,atrim=start={st},asetpts=PTS-STARTPTS",
                "-ar", "44100", "-ac", "1", m])
            finish(render_chain(m, F[l["filter"]], os.path.join(td, "a.wav")), dst, None, fade_in=False)
        print("derive", d["from"], f"무음 {s0}~{s1}초 →", l["file"], f"({lufs(dst):.1f} LUFS)")


if __name__ == "__main__":
    main()
