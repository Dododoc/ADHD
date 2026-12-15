# -*- coding: utf-8 -*-
"""대사 테이크 듣기 페이지 (12/15). 줄마다 글 · 누구(목소리) · 컷과 초 · 모든 테이크(고른 것 ★ + 까닭) · 후처리 결과.

  python Tools/build_voice_listen.py
  → Art/Audio/work/voice_raw/listen.html (더블클릭으로 열림, 서버 없음)

고른 테이크 = voice_lines.json lines[].take (make_voice_lines.py post가 적음), 까닭 = lines[].take_note.
테이크별 받아 적기 · 길이 · 앞 무음 = Art/Audio/work/voice_raw/judge.json (12/15 whisper large-v3-turbo로 만든 것).
바꾸기: python Tools/make_voice_lines.py post --only <id> --take N → (V17이면 derive --only V19_B_memory_blank)
        → python Tools/voice_to_cues.py --write → python Tools/build_sound_timeline.py → 이 페이지 다시 만들기
"""
import html, json, os

R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
P = lambda *a: os.path.join(R, *a)
RAW = P("Art", "Audio", "work", "voice_raw")


def main():
    spec = json.load(open(P("Art", "Audio", "voice", "voice_lines.json"), encoding="utf-8"))
    jp = os.path.join(RAW, "judge.json")
    judge = json.load(open(jp, encoding="utf-8")) if os.path.exists(jp) else {}
    S = spec["speakers"]
    e = html.escape
    cards = []
    for l in spec["lines"]:
        if l["status"] != "script":
            continue
        sp = S[l["speaker"]]
        takes = sorted(n for n in os.listdir(RAW) if n.startswith(l["id"] + "_t") and n.endswith(".mp3"))
        pick = l.get("take")
        cuts = " · ".join(f"{c['cut']} {c['t']}초" for c in l["cuts"])
        rows = []
        for n in takes:
            k = int(n[len(l["id"]) + 2:-4])
            j = judge.get(n, {})
            star = "★" if k == pick else ""
            info = []
            if j.get("heard") is not None:
                info.append(f"들린 말: <b>{e(j['heard'])}</b>")
            if j.get("speech") is not None:
                info.append(f"말 {j['speech']}초")
            if j.get("note"):
                info.append(e(j["note"]))
            rows.append(f"<div class='take{' pick' if star else ''}'><span class='tn'>{star} t{k}</span>"
                        f"<audio controls preload='none' src='{e(n)}'></audio><span class='inf'>{' · '.join(info)}</span></div>")
        final = P(*l["file"].split("/"))
        fin = (f"<div class='take final'><span class='tn'>최종</span><audio controls preload='none' src='../../voice/{e(os.path.basename(final))}'></audio>"
               f"<span class='inf'>후처리(필터 {e(l['filter'])}, 음량 {l['gain']}) — 게임에서 나는 소리</span></div>") if os.path.exists(final) else ""
        oldf = os.path.join(RAW, "_ab1216", "old", os.path.basename(final))     # 12/16: 다시 뽑기 전(12/15) 최종 소리
        if os.path.exists(oldf):
            fin += (f"<div class='take'><span class='tn'>12/15</span><audio controls preload='none' src='_ab1216/old/{e(os.path.basename(final))}'></audio>"
                    f"<span class='inf'>예전 최종 (12/15 테이크 · 예전 필터){' — 12/16 다시 뽑은 줄' if l.get('web_take_1216') else ''}</span></div>")
        weak = " <span class='weak'>약함: " + e(l["weak"]) + "</span>" if l.get("weak") else ""
        if l.get("web_take_1216"):
            weak += " <span class='new'>12/16 새로</span>"
        derive = f"<div class='inf'>V17 테이크에서 만듦 (derive, 무음 {e(str(l['derive'].get('mute')))}초)</div>" if l.get("derive") else ""
        cards.append(f"""<section id="{e(l['id'])}"><h2>{e(l['id'])} <small>{e(sp['name'].split(' —')[0])} · {e(sp.get('library_voice', '').split(' (')[0])}</small>{weak}</h2>
<div class="txt">{e(l['text'])}</div><div class="tts">웹에 넣은 글: {e(l.get('text_tts') or '-')}</div>
<div class="cut">컷 · 초: {e(cuts)} · 필터 {e(l['filter'])}</div>
{''.join(rows)}{fin}{derive}
<div class="why">{'★ t' + str(pick) + ' — ' + e(l.get('take_note', '')) if pick else e(l.get('take_note', ''))}</div>
<code>python Tools/make_voice_lines.py post --only {e(l['id'])} --take N</code></section>""")
    # 12/15 밤: 민수 새 목소리 시험(같은 줄 V01을 Taek · Evan Song으로) — voice_raw/_voicetest1215/
    tdir = os.path.join(RAW, "_voicetest1215")
    if os.path.isdir(tdir):
        tj = os.path.join(tdir, "measure.json")
        tm = json.load(open(tj, encoding="utf-8")) if os.path.exists(tj) else {}
        rows = "".join(f"<div class='take'><span class='tn'>{e(n[:-4])}</span><audio controls preload='none' src='_voicetest1215/{e(n)}'></audio>"
                       f"<span class='inf'>{e(tm.get(n, ''))}</span></div>" for n in sorted(os.listdir(tdir)) if n.endswith(".mp3"))
        cards.insert(0, f"<section id='voicetest'><h2>민수 목소리 시험 <small>같은 줄(V01)을 두 목소리로 2테이크씩 · Eleven v4 · stability 0.5</small></h2>{rows}"
                        f"<div class='why'>{e(tm.get('_pick', ''))}</div></section>")
    # 12/16: 후처리 A/B (예전 필터 = _ab1216/old/ 에 남긴 12/15 최종 파일, 새 필터 = 지금 Art/Audio/voice/) — 같은 테이크라 필터만 다름
    abdir = os.path.join(RAW, "_ab1216", "old")
    if os.path.isdir(abdir):
        F = spec["filters"]; FO = spec.get("filters_before_1216", {})
        L = {l["id"]: l for l in spec["lines"]}
        ab_ids = ["V10_minsu_ramen", "V03_sampler_offer", "V02_butcher_call", "V14_minsu_sorry", "V26_B_wasntmovie", "V32_M_plate"]
        rows = []
        for i in ab_ids:
            l = L.get(i)
            if not l or not os.path.exists(os.path.join(abdir, i + ".mp3")):
                continue
            nf = F.get(l["filter"]); old_name = {"near_in": "near", "mid_in": "mid", "far_in": "far"}.get(l["filter"], l["filter"])
            use = nf.get("use", "") if isinstance(nf, dict) else ""
            rows.append(f"<div class='abrow'><div class='txt' style='font-size:15px'>{e(i)} · {e(l['text'])} <small>— {e(use)}</small></div>"
                        f"<div class='take'><span class='tn'>예전</span><audio controls preload='none' src='_ab1216/old/{e(i)}.mp3'></audio>"
                        f"<span class='inf'>{e(old_name)}: <code style='display:inline'>{e(FO.get(old_name, ''))}</code></span></div>"
                        f"<div class='take final'><span class='tn'>새것</span><audio controls preload='none' src='../../voice/{e(i)}.mp3'></audio>"
                        f"<span class='inf'>{e(l['filter'])}: EQ <code style='display:inline'>{e(nf.get('eq', '') if isinstance(nf, dict) else nf)}</code>"
                        f"{(' · 울림 ' + e(nf['room']) + ' ' + str(nf.get('wet'))) if isinstance(nf, dict) and nf.get('room') else ''} · 목표 {nf.get('lufs') if isinstance(nf, dict) else ''} LUFS</span></div></div>")
        cards.insert(0, "<section id='ab1216'><h2>12/16 후처리 A/B <small>같은 테이크 · 필터만 다름 (게임 음량 vol은 빼고 파일 그대로)</small></h2>"
                        "<div class='inf'>예전: 필터 끝 loudnorm(한 번 걸면 말 도중에도 음량을 계속 밀고 당김 → 방송 · 마이크 느낌) + aecho 짧은 메아리(25~140 ms → 통 · 확성기 울림) + 120~200 Hz 고역 통과(얇음).<br>"
                        "새것: 압축 없음(전화만), 부드러운 선반 EQ로 거리만 표현, 공간 울림은 합성 임펄스 응답(마트 = 작은 실내, 캠핑장 = 거의 없음, 차 = 아주 작은 방)을 조금 섞음, 음량은 다 만든 뒤 한 번 재서 고정으로 맞춤.</div>"
                        + "".join(rows) + "</section>")
    page = f"""<!doctype html><html lang="ko"><meta charset="utf-8"><title>대사 테이크 듣기</title>
<style>body{{font:15px/1.5 system-ui,sans-serif;background:#16181c;color:#ddd;max-width:980px;margin:24px auto;padding:0 16px}}
h1{{font-size:20px}} h2{{font-size:16px;margin:0 0 4px}} small{{color:#8a8f98;font-weight:400}}
section{{background:#1f2227;border:1px solid #2c3037;border-radius:8px;padding:12px 14px;margin:12px 0}}
.txt{{font-size:18px;color:#fff}} .tts,.cut{{color:#8a8f98;font-size:13px}}
.take{{display:flex;align-items:center;gap:10px;margin:4px 0}} .take audio{{height:30px;width:300px;flex:none}}
.tn{{width:44px;flex:none;color:#8a8f98}} .pick .tn{{color:#f5c542;font-weight:700}} .final .tn{{color:#6cc28a}}
.inf{{font-size:13px;color:#b8bcc4}} .why{{margin-top:6px;color:#f5c542;font-size:14px}} .weak{{color:#ff8a6b;font-size:13px;font-weight:400}} .new{{color:#6cc28a;font-size:13px;font-weight:400}} .abrow{{border-top:1px solid #2c3037;padding-top:6px;margin-top:6px}}
code{{display:block;margin-top:6px;color:#7fb2ff;font-size:12px;user-select:all}} .help{{background:#23272e;padding:10px 14px;border-radius:8px}}</style>
<h1>대사 테이크 듣기 (12/15 · 12/16 다시 뽑음, ElevenLabs 웹 Eleven v4 · 2테이크씩)</h1>
<div class="help">★ = 지금 게임에 들어간 테이크. 다른 테이크로 바꾸려면 아래 명령의 N을 바꿔 실행한 뒤<br>
<code>python Tools/voice_to_cues.py --write --reset</code><code>python Tools/build_sound_timeline.py</code><code>python Tools/build_voice_listen.py</code>
V17을 바꾸면 <code>python Tools/make_voice_lines.py derive --only V19_B_memory_blank</code>도 (V19는 V17에서 만듦).<br>
"들린 말" = 자동 받아 적기(whisper). 글과 다르면 발음이 뭉개졌을 수 있다는 뜻이고, 맞으면 말은 제대로 나왔다는 뜻. "최종" = 거리 · 전화 필터와 음량을 거친 소리.</div>
{''.join(cards)}</html>"""
    out = os.path.join(RAW, "listen.html")
    open(out, "w", encoding="utf-8").write(page)
    print("→", os.path.relpath(out, R), len(cards), "줄")


if __name__ == "__main__":
    main()
