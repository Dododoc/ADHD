"""짧은 폰 화면 컷(마트 12 + 캠핑 3)을 '앞 영상 마지막 장면 + 손떨림' 영상으로 만든다 (12/14).

왜: 12/14 사용자 결정(DESIGN_LOG '마트 남은 영상 진행 방식' ①) — 폰 화면 컷(M3-1 · c · g · n · s · sp, M4-1 · g · gp · gt · p · t)은
영상을 뽑지 않고, 바로 앞 '폰을 드는' 생성 영상의 마지막 프레임(검은 폰 화면)에 미세한 손떨림만 준다. 화면은 Unity가 덮는다.
이 결정이 재생 폴더에 반영되지 않아 예전 프리비즈 · 콘티가 남아 있었음.
  python Tools/make_phone_stills.py            → Art/Video/A_1211/still_phone/{컷}.mp4 + play_sources.json cuts에 등록
그 뒤: python Tools/build_play.py → python Tools/phone_track_from_video.py (폰 위치) → python Tools/build_flow.py
"""
import json, os, subprocess, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PLAY = os.path.join(ROOT, "Art", "Video", "play")
OUT = os.path.join(ROOT, "Art", "Video", "A_1211", "still_phone")
SOURCES = os.path.join(ROOT, "Art", "Video", "play_sources.json")

# 컷: (바로 앞 컷(마지막 프레임을 씀), 프레임 수)
STILLS = {
    "M3-1": ("MA-5", 72), "M3-1c": ("MA-5", 72), "M3-1g": ("MA-5", 72), "M3-1n": ("MA-5", 72), "M3-1s": ("MA-5", 72),
    "M3-1sp": ("M3-0sp", 60),
    "M4-1": ("MA-6", 72), "M4-1g": ("MA-6", 72),
    "C5-1i": ("CA-4", 72), "C5-1m": ("CA-4", 72), "C5-1s": ("CA-4", 72),   # 캠핑: 인별 저장 · 팝송 · 테이블 검색 (CA-4 = 폰을 드는 컷)
    "O-3": ("Art/Concept/phone_photos_1214/E_car_phone.png", 192),   # 차 안 약 알림: 앞 영상에 폰이 없어 ChatGPT 그림 (카드 E), 렌더와 같은 8초
    # 12/11 밤 결정: 캠핑 근접 컷(엔딩 · 탄 고기)은 영상으로 뽑지 않고 정지 그림 + 흔들림 → 12/14에야 만듦 (렌더와 같은 2.5초)
    # 12/14 사용자: 엔딩의 예전 근접 그림은 뺌 → E1-2 = 앞 테이블 장면(E1-1) 마지막 화면이 멈춘 그림 ("뭐였더라?" 생각 · 대사 자리)
    "E1-2": ("E1-1", 60),
    "E1-2d": ("E1-1d", 60),
    "T-2": ("Art/Renders/keyframes/camp/styled/C30_T-2_end.png", 60),
    "E4-1": ("Art/Renders/keyframes/camp/styled/C49_E4-1_end.png", 60),
    "E4-1d": ("Art/Renders/keyframes/camp/styled/C66_E4-1d_end.png", 60),
    "E4-2": ("Art/Renders/keyframes/camp/styled/C50_E4-2_end.png", 60),
    "E4-2d": ("Art/Renders/keyframes/camp/styled/C67_E4-2d_end.png", 60),
    "M4-1p": ("M4-0p", 60), "M4-1gp": ("M4-0gp", 60), "M4-1gt": ("M4-0gt", 72), "M4-1t": ("M4-0gt", 72),
}
# 흔들림을 주는 컷 = 폰이 없는 캠핑 근접 컷만. 폰 화면 컷은 멈춘 그림 (12/14 사용자)
SHAKE = {"T-2", "E4-1", "E4-1d", "E4-2", "E4-2d"}
UP = 4   # 손떨림을 1/4픽셀 단위로 (zoompan은 정수 픽셀로 움직여 떨림이 계단처럼 보임)


def size(path):
    out = subprocess.run(["ffprobe", "-v", "error", "-select_streams", "v:0", "-show_entries", "stream=width,height", "-of", "csv=p=0", path],
                         capture_output=True, text=True, check=True).stdout.strip()
    w, h = out.split(",")[:2]
    return int(w), int(h)


def main():
    os.makedirs(OUT, exist_ok=True)
    src = json.load(open(SOURCES, encoding="utf-8"))
    only = sys.argv[1:]   # 컷 이름을 주면 그 컷만
    for cut, (prev, n) in STILLS.items():
        if only and cut not in only: continue
        png = os.path.join(OUT, f"_{cut}_last.png")
        if prev.endswith(".png"):   # 그림 한 장에서
            w, h = 1280, 720
            if not os.path.exists(os.path.join(ROOT, prev)): print(cut, "그림 없음", prev); continue
            subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", os.path.join(ROOT, prev), "-vf", f"scale={w}:{h}:force_original_aspect_ratio=increase,crop={w}:{h}", png], check=True)
        else:
            pv = os.path.join(PLAY, prev + ".mp4")
            w, h = size(pv)
            subprocess.run(["ffmpeg", "-v", "error", "-y", "-sseof", "-0.05", "-i", pv, "-frames:v", "1", "-update", "1", png], check=True)
        # 첫 프레임은 앞 영상 끝과 똑같고(배율 1, 움직임 0), 0.5초에 걸쳐 손떨림이 들어옴 (가로 약 3px · 세로 약 2.5px, 느린 두 겹 흔들림)
        r = "min(on/12,1)"
        z = f"1+0.012*{r}"
        x = f"iw/2-iw/zoom/2+{UP}*{r}*(3*sin(2*PI*on/24*0.37)+1.4*sin(2*PI*on/24*0.83+1))"
        y = f"ih/2-ih/zoom/2+{UP}*{r}*(2.4*sin(2*PI*on/24*0.29+2)+1.1*sin(2*PI*on/24*0.71))"
        vf = f"scale=iw*{UP}:ih*{UP}:flags=lanczos,zoompan=z='{z}':x='{x}':y='{y}':d=1:s={w}x{h}:fps=24,format=yuv420p"
        if cut not in SHAKE:    # 12/14 사용자: 폰을 보는 동안 화면이 흔들리면 폰 화면이 따로 놂 → 폰 컷은 완전히 멈춘 그림
            vf = f"scale={w}:{h},fps=24,format=yuv420p"
        dst = os.path.join(OUT, cut + ".mp4")
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-loop", "1", "-i", png, "-vf", vf, "-frames:v", str(n), "-r", "24",
                        "-c:v", "libx264", "-crf", "16", "-preset", "slow", "-an", dst], check=True)
        os.remove(png)
        src["cuts"][cut] = {"file": os.path.relpath(dst, ROOT).replace("\\", "/"), "from": 0, "frames": n,
                            "note": f"12/14 폰 화면 컷: {prev} 마지막 장면{' + 손떨림' if cut in SHAKE else ' 멈춘 그림'} (Tools/make_phone_stills.py, 화면은 Unity)"}
        print(cut, "←", prev, n, "프레임")
    json.dump(src, open(SOURCES, "w", encoding="utf-8"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    sys.exit(main())
