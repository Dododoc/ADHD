# -*- coding: utf-8 -*-
"""소리 타임라인 페이지를 만든다 (12/15). 팀원이 경로 영상을 보며 소리를 컷 + 초에 놓고 sound_cues.json으로 내보냄.

  python Tools/build_sound_timeline.py
  → Art/Audio/timeline/sound_timeline.html (더블클릭으로 열림, 서버 없음)

넣는 것: flow.json(경로 규칙 · 대사 · 생각), 재생 영상 길이(Art/Video/play/*.mp4), 소리 파일 목록
(Assets/_Project/Audio, Art/Audio 아래 wav · mp3 · ogg), 지금의 Assets/_Project/Data/sound_cues.json.
Unity 쪽: Assets/_Project/Scripts/Flow/LowerScreenSound.cs가 같은 sound_cues.json을 그대로 읽음.
설계: Docs/superpowers/specs/2026-12-15-sound-timeline-design.md
"""
import json, os, subprocess

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
P = lambda *a: os.path.join(ROOT, *a)
OUT = P("Art", "Audio", "timeline", "sound_timeline.html")
FFPROBE = os.environ.get("FFPROBE") or "ffprobe"
AUDIO_DIRS = ["Assets/_Project/Audio", "Art/Audio/team", "Art/Audio/candidates", "Art/Audio/freesound", "Art/Audio/voice", "Art/Audio/edit"]   # 저장소에 올라간 폴더만 (work는 시험용이라 뺌)
AUDIO_EXT = (".wav", ".mp3", ".ogg")


def probe(path):
    try:
        out = subprocess.run([FFPROBE, "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", path],
                             capture_output=True, text=True, timeout=30)
        return round(float(out.stdout.strip()), 2)
    except Exception:
        return None


def main():
    flow = json.load(open(P("Assets", "_Project", "Data", "flow.json"), encoding="utf-8"))
    keep = ["tutorial", "sequences", "mart", "camp", "ending_rule", "endings", "flowing", "lines", "cue_before", "hub_start"]
    F = {k: flow[k] for k in keep if k in flow}
    F["diary"] = {k: v for k, v in flow["diary"].items() if k != "zoom"}

    dur = {}
    play = P("Art", "Video", "play")
    for n in sorted(os.listdir(play)):
        if n.endswith(".mp4"):
            d = probe(os.path.join(play, n))
            if d:
                dur[n[:-4]] = d

    files = []
    for base in AUDIO_DIRS:
        top = P(*base.split("/"))
        if not os.path.isdir(top):
            continue
        for dp, _, fs in os.walk(top):
            for n in sorted(fs):
                if n.lower().endswith(AUDIO_EXT):
                    full = os.path.join(dp, n)
                    rel = os.path.relpath(full, ROOT).replace("\\", "/")
                    files.append({"p": rel, "d": probe(full) or 0})

    cues_path = P("Assets", "_Project", "Data", "sound_cues.json")
    cues = json.load(open(cues_path, encoding="utf-8")) if os.path.exists(cues_path) else {"version": 1, "amb": [], "sfx": []}

    tpl = open(P("Tools", "sound_timeline_template.html"), encoding="utf-8").read()
    page = (tpl.replace("__FLOW__", json.dumps(F, ensure_ascii=False))
               .replace("__DUR__", json.dumps(dur))
               .replace("__FILES__", json.dumps(files, ensure_ascii=False))
               .replace("__CUES__", json.dumps(cues, ensure_ascii=False)))
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    open(OUT, "w", encoding="utf-8").write(page)
    print(f"영상 {len(dur)}개 · 소리 파일 {len(files)}개 · 지금 소리 사건 {len(cues.get('sfx', []))} · 바탕 {len(cues.get('amb', []))} → {os.path.relpath(OUT, ROOT)}")


if __name__ == "__main__":
    main()
