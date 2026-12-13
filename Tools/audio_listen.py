"""소리를 Claude가 '듣는' 보조 도구: 한 줄 설명(캡션)과 영상 싱크 확인 그림.

earshot(태그 · 음량 · 그림)이 못 하는 두 가지만 맡는다.
  caption  : 소리를 영어 한 문장으로 설명 (wsntxxn/effb2-trm-audiocaps-captioning, 14M, CPU)
  sync     : 영상의 사건 프레임과 소리의 시작(onset)을 한 그림에 나란히 그려 어긋남을 ms · 프레임으로 잰다
             (--mux를 주면 소리를 그 자리에 얹은 미리보기 mp4도 만든다: 사용자가 직접 들어 보는 용)
  fetch    : 캡션 모델을 고정된 버전으로 받아 둔다 (약 60 MB, Tools/audio_env/models/)

실행은 오디오 venv의 파이썬으로:
  Tools/audio_env/venv/Scripts/python.exe Tools/audio_listen.py caption FILE [FILE ...] [--seg 2.0]
  Tools/audio_env/venv/Scripts/python.exe Tools/audio_listen.py sync --audio A [--video V] [--offset 0]
        [--event 2.1 ...] [--start S --end E] [--frames 8] -o out.png [--mux preview.mp4]
설명서: Docs/AUDIO_LISTEN_TOOLS.md
"""
import argparse, json, os, subprocess, sys, tempfile

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
ENV = os.path.join(ROOT, "Tools", "audio_env")
MODEL_DIR = os.path.join(ENV, "models", "effb2_caption")
TOK_DIR = os.path.join(ENV, "models", "audiocaps_tokenizer")
# 12/14에 코드(hf_wrapper.py)를 읽고 확인한 버전. 바꾸면 그 파일을 다시 읽는다.
MODEL_REPO, MODEL_REV = "wsntxxn/effb2-trm-audiocaps-captioning", "47c316d70ca9f217e7d6569483571774b4594e03"
TOK_REPO = "wsntxxn/audiocaps-simple-tokenizer"


def fetch(_args=None):
    from huggingface_hub import snapshot_download, HfApi
    snapshot_download(MODEL_REPO, revision=MODEL_REV, local_dir=MODEL_DIR,
                      allow_patterns=["config.json", "hf_wrapper.py", "model.safetensors", "README.md"])
    tok_rev = HfApi().model_info(TOK_REPO).sha
    snapshot_download(TOK_REPO, revision=tok_rev, local_dir=TOK_DIR,
                      allow_patterns=["*.json", "*.txt", "README.md"])
    print(f"model {MODEL_REPO}@{MODEL_REV[:8]} -> {MODEL_DIR}")
    print(f"tokenizer {TOK_REPO}@{tok_rev[:8]} -> {TOK_DIR}")


def _load_mono(path, sr):
    import librosa
    y, _ = librosa.load(path, sr=sr, mono=True)
    return y


def _load_captioner():
    """transformers 5의 from_pretrained는 모델을 meta 장치에서 만들어 torchaudio 멜 필터 생성이 깨진다.
    그래서 받아 둔 hf_wrapper.py의 클래스를 CPU에서 직접 만들고 safetensors 가중치를 넣는다."""
    import importlib.util
    from safetensors.torch import load_file
    spec = importlib.util.spec_from_file_location("effb2_hf_wrapper", os.path.join(MODEL_DIR, "hf_wrapper.py"))
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    with open(os.path.join(MODEL_DIR, "config.json"), encoding="utf-8") as f:
        cfg = {k: v for k, v in json.load(f).items() if k not in ("_name_or_path", "auto_map", "architectures")}
    model = mod.Effb2TrmCaptioningModel(mod.Effb2TrmConfig(**cfg))
    missing, unexpected = model.load_state_dict(load_file(os.path.join(MODEL_DIR, "model.safetensors")), strict=False)
    dec = model.model.model.decoder
    dec.word_embedding.weight = dec.classifier.weight   # 원본 from_pretrained가 하는 가중치 묶기
    bad = [k for k in missing if "word_embedding" not in k]
    if bad or unexpected:
        sys.exit(f"캡션 모델 가중치가 맞지 않음: missing {bad[:5]} unexpected {list(unexpected)[:5]}")
    return model.eval()


def caption(args):
    import numpy as np, torch
    from transformers import PreTrainedTokenizerFast
    if not os.path.exists(os.path.join(MODEL_DIR, "model.safetensors")):
        sys.exit("캡션 모델이 없음: 먼저 `audio_listen.py fetch`")
    torch.set_num_threads(max(1, min(4, (os.cpu_count() or 2) // 2)))
    model = _load_captioner()
    tok = PreTrainedTokenizerFast.from_pretrained(TOK_DIR, local_files_only=True)
    sr = model.config.sample_rate

    def one(y):
        with torch.no_grad():
            idx = model(audio=torch.from_numpy(y.astype(np.float32))[None], audio_length=[len(y)])
        return tok.decode(idx[0], skip_special_tokens=True)

    out = []
    for path in args.files:
        y = _load_mono(path, sr)
        rec = {"file": path, "dur": round(len(y) / sr, 2), "caption": one(y)}
        if args.seg:
            n = int(args.seg * sr)
            rec["segments"] = [{"t": round(i / sr, 2), "caption": one(y[i:i + n])}
                               for i in range(0, len(y), n) if len(y[i:i + n]) > sr * 0.5]
        out.append(rec)
        print(f"{os.path.basename(path)} ({rec['dur']} s): {rec['caption']}")
        for s in rec.get("segments", []):
            print(f"  {s['t']:6.2f} s  {s['caption']}")
    if args.json:
        with open(args.json, "w", encoding="utf-8") as f:
            json.dump(out, f, ensure_ascii=False, indent=1)


def _fps(video):
    r = subprocess.run(["ffprobe", "-v", "error", "-select_streams", "v:0", "-show_entries", "stream=r_frame_rate",
                        "-of", "csv=p=0", video], capture_output=True, text=True).stdout.strip()
    a, b = (r.split("/") + ["1"])[:2]
    return float(a) / float(b)


def _frame(video, t, path, width=320):
    subprocess.run(["ffmpeg", "-v", "error", "-nostdin", "-y", "-ss", f"{max(0.0, t):.3f}", "-i", video,
                    "-frames:v", "1", "-vf", f"scale={width}:-2", path], check=True)


def sync(args):
    import numpy as np, librosa, librosa.display
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    sr = 22050
    y = _load_mono(args.audio, sr)
    dur_a = len(y) / sr
    off = args.offset
    events = args.event or []
    fps = _fps(args.video) if args.video else None
    t0 = args.start if args.start is not None else (min(events) - 1.0 if events else off)
    t1 = args.end if args.end is not None else (max(events) + 1.0 if events else off + dur_a)
    t0 = max(t0, 0.0)

    # 소리의 시작점: 에너지가 튀는 곳(onset)을 앞쪽으로 당겨(backtrack) 실제 시작에 가깝게
    on = librosa.onset.onset_detect(y=y, sr=sr, units="time", backtrack=True, delta=args.delta) + off
    rms = librosa.feature.rms(y=y)[0]
    on_in = [float(t) for t in on if t0 <= t <= t1]

    lines = [f"audio {os.path.basename(args.audio)} {dur_a:.2f} s, placed at {off:+.3f} s on the video timeline",
             f"window {t0:.2f} ~ {t1:.2f} s" + (f", video {fps:.3f} fps" if fps else ""),
             "onsets in window (s): " + ", ".join(f"{t:.3f}" for t in on_in)]
    result = {"audio": args.audio, "video": args.video, "offset": off, "fps": fps, "window": [t0, t1],
              "onsets": on_in, "events": []}
    for e in events:
        if len(on):
            near = float(on[np.argmin(np.abs(on - e))])
            d = near - e
            fr = f", {d * fps:+.1f} frames" if fps else ""
            lines.append(f"event {e:.3f} s: nearest onset {near:.3f} s -> sound is {d * 1000:+.0f} ms{fr} "
                         f"({'late' if d > 0 else 'early' if d < 0 else 'exact'})")
            result["events"].append({"event": e, "onset": near, "delta_ms": round(d * 1000, 1),
                                     "delta_frames": round(d * fps, 2) if fps else None})

    rows = 3 if args.video else 2
    fig, ax = plt.subplots(rows, 1, figsize=(14, 2.4 * rows + 0.6), sharex=True,
                           gridspec_kw={"height_ratios": ([1.4] if args.video else []) + [0.8, 1.4]})
    ax = list(np.atleast_1d(ax))
    if args.video:
        a = ax.pop(0)
        n = max(2, args.frames)
        times = np.linspace(t0, t1, n)
        w = (t1 - t0) / n
        with tempfile.TemporaryDirectory() as td:
            for i, t in enumerate(times):
                p = os.path.join(td, f"f{i}.png")
                _frame(args.video, t, p)
                im = plt.imread(p)
                a.imshow(im, extent=[t - w * 0.48, t + w * 0.48, 0, 1], aspect="auto")
                a.text(t, -0.02, f"{t:.2f}s" + (f" f{int(round(t * fps))}" if fps else ""), ha="center",
                       va="top", fontsize=7)
        a.set_ylim(-0.12, 1)
        a.set_yticks([])
        a.set_title("video frames", fontsize=9, loc="left")
    tw = np.arange(len(rms)) * 512 / sr + off
    ax[0].plot(tw, 20 * np.log10(np.maximum(rms, 1e-6)), lw=0.8, color="k")
    ax[0].set_ylabel("RMS dB")
    ax[0].set_ylim(-70, 0)
    S = librosa.amplitude_to_db(np.abs(librosa.stft(y, n_fft=2048, hop_length=256)), ref=np.max)
    librosa.display.specshow(S, sr=sr, hop_length=256, x_axis="time", y_axis="log", ax=ax[1], cmap="magma",
                             x_coords=np.arange(S.shape[1]) * 256 / sr + off)
    ax[1].set_ylabel("Hz (log)")
    for a in ax:
        for t in on_in:
            a.axvline(t, color="c", ls="--", lw=0.8)
        for e in events:
            a.axvline(e, color="r", lw=1.4)
    if args.video:
        for e in events:
            fig.axes[0].axvline(e, color="r", lw=1.4)
    ax[-1].set_xlim(t0, t1)
    ax[-1].set_xlabel("video time (s)   red = event frame, cyan dashed = detected sound onset")
    fig.suptitle(" | ".join(lines[:2]), fontsize=9)
    fig.tight_layout()
    os.makedirs(os.path.dirname(os.path.abspath(args.o)), exist_ok=True)
    fig.savefig(args.o, dpi=110)
    lines.append(f"sheet -> {args.o}")

    if args.mux and args.video:
        ms = int(round(max(off, 0) * 1000))
        trim = f"atrim=start={-off:.3f}," if off < 0 else ""
        subprocess.run(["ffmpeg", "-v", "error", "-nostdin", "-y", "-i", args.video, "-i", args.audio,
                        "-filter_complex", f"[1:a]{trim}adelay={ms}:all=1,apad[a]", "-map", "0:v", "-map", "[a]",
                        "-shortest", "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "20", "-c:a", "aac",
                        "-b:a", "192k", args.mux], check=True)
        lines.append(f"preview -> {args.mux}")
    print("\n".join(lines))
    if args.json:
        with open(args.json, "w", encoding="utf-8") as f:
            json.dump(result, f, ensure_ascii=False, indent=1)


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = p.add_subparsers(dest="cmd", required=True)
    sub.add_parser("fetch").set_defaults(fn=fetch)
    c = sub.add_parser("caption")
    c.add_argument("files", nargs="+")
    c.add_argument("--seg", type=float, help="이 길이(초)마다 나눠서도 설명")
    c.add_argument("--json")
    c.set_defaults(fn=caption)
    s = sub.add_parser("sync")
    s.add_argument("--audio", required=True)
    s.add_argument("--video")
    s.add_argument("--offset", type=float, default=0.0, help="영상 시간축에서 소리가 시작하는 초")
    s.add_argument("--event", type=float, action="append", help="사건이 일어나는 영상 초 (여러 번 가능)")
    s.add_argument("--start", type=float)
    s.add_argument("--end", type=float)
    s.add_argument("--frames", type=int, default=8)
    s.add_argument("--delta", type=float, default=0.07, help="onset 민감도 (작을수록 많이 잡음)")
    s.add_argument("-o", required=True, help="그림 png")
    s.add_argument("--mux", help="소리를 얹은 미리보기 mp4")
    s.add_argument("--json")
    s.set_defaults(fn=sync)
    a = p.parse_args()
    a.fn(a)


if __name__ == "__main__":
    main()
