using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace ADHD.Flow
{
    /// 아래 화면 소리 (12/15). 팀원이 소리 타임라인 페이지(Art/Audio/timeline/sound_timeline.html)에서 놓고 내보낸
    /// Assets/_Project/Data/sound_cues.json을 그대로 읽어 튼다. 옮겨 적는 단계 없음.
    /// - 시간 = 컷 시계: 그 컷이 화면에 뜬 순간부터의 초(Speed 반영). 영상 끝을 넘는 초 = 끝 화면에서 멈춘 동안.
    /// - sfx: cut + at에 한 번. prev가 있으면 바로 앞 컷이 그것일 때만(이음새). 컷을 넘기거나 다시 틀면 예정은 새로.
    /// - amb: 지금 컷이 cuts에 있으면 vol, 아니면 0으로 fade초 동안 이동. 같은 바탕이 이어지는 컷 사이는 끊기지 않음.
    /// - 소리 파일은 저장소 경로 그대로 실행 중에 읽음(영상 VideoPath와 같은 방식). 파일이 없으면 그 소리만 빠짐.
    /// - 파일이 바뀌면(2초마다 확인) 다시 읽음 → 플레이 중에 받은 파일을 넣어도 바로 들림.
    public partial class LowerScreen
    {
        [Header("소리 (12/15, sound_cues.json)")]
        [SerializeField] bool soundOn = true;
        [Range(0f, 1f)] [SerializeField] float soundMaster = 1f;
        [SerializeField] bool soundLog = false;
        [Tooltip("12/15 대사(Art/Audio/voice/)가 나는 동안 바탕(amb)을 이만큼 줄임 (dB). 0이면 끔. 생각 고르기 덕킹(duckDb)과 곱해짐")]
        [Range(-18f, 0f)] [SerializeField] float voiceDuckDb = -6f;
        float voiceDuckGain = 1f; bool voiceDuckLogged;

        const string SoundCuesPath = "Assets/_Project/Data/sound_cues.json";

        class Sfx { public string id, file, cut, prev, onlyEnding, skipEnding; public float at, vol = 1f, fin, fout; }
        /// 12/18 사용자: "키친타월 좀 갖다줘"가 안 나와야 할 곳에도 나옴 — 그 부탁을 받는 엔딩(E1)이 아닐 때는 뺀다.
        /// 캠핑 결과가 정해질 때 흐름이 다음 엔딩을 넣음(null = 아직 모름 → 예전처럼 다 틂). sound_cues의 only_ending · skip_ending, upper_thoughts의 only_ending이 이것을 봄
        public string NextEnding { get; set; }
        public bool EndingAllows(string only, string skip) =>
            (string.IsNullOrEmpty(only) || NextEnding == null || NextEnding == only) &&
            (string.IsNullOrEmpty(skip) || (NextEnding != null && NextEnding != skip));
        class Amb { public string id, file; public HashSet<string> cuts = new(); public float vol = 1f, fade = 1.5f; public AudioSource src; public float cur; }
        class Voice { public AudioSource src; public float vol, fin, fout, t, len; public bool on, external, talk; }   // external = PlaySfxNow (위 화면 사건, 덕킹 안 함) · talk = 대사 파일(Art/Audio/voice/) → 바탕을 voiceDuckDb만큼 줄임

        // ---- 12/15 생각 고르기 소리 (Docs/MEDIAART_SOUND_1215.md) ----
        // 파일을 바꾸려면 아래 경로 한 줄만 고친다. 빈 문자열 = 그 소리 없음. 저장소 경로 그대로 실행 중에 읽음.
        public const string MediaArtPadFile = "Assets/_Project/Audio/MediaArt/ma_pad_warm_A.wav";   // 고르는 동안 바탕 판 (루프, -30 LUFS)
        public const string MediaArtGazeFile = "Assets/_Project/Audio/MediaArt/ma_gaze_air.wav";      // 응시 소리: 파일 초 = 바라본 초 (4초 응시에 맞춘 파일). 12/15 사용자: 경험치 느낌(ma_gaze_xp)은 버리고 바람 차오름 gz1_air_swell (끄려면 "")
        public const string MediaArtSelectFile = "Assets/_Project/Audio/MediaArt/ma_select_whoosh.wav";    // 고르는 소리: 처음 생각이 정해진 순간(응시 4초) 한 번. 알갱이가 가운데로 날아가 1.2초에 내려앉음. 12/15 사용자 승인: 공기 휙 selw1_strainer (Freesound 742833, CC0)
        public const string MediaArtCommitFile = "Assets/_Project/Audio/MediaArt/ma_select_whoosh.wav";   // 12/17 사용자: 깨지는 소리 같아 안 어울림 → 주 생각이 터질 때 소리(고르는 소리)와 같게. 예전 ma_commit_burst.wav    // 확정 소리: 꼬리까지 정해진 순간(위 화면 생각이 바깥으로 터짐) 한 번. 12/15 사용자 승인: 바깥으로 퍼짐 cm1_burst_out
        const float MediaArtLockSeconds = 4f;

        // 12/17 사용자: 생각 공간 바탕은 ThinkAmbPlayer(amb_think 장면별 구간)로. 되돌리기: ThinkAmbPlayer.Enabled = false
        /// 지금 장면: intro(보정 · 풍경 질문) · mart · camp · diary · end(끝 대기). 위 화면 흐름이 매 프레임 넣음
        public string PadScene { get; set; } = "intro";           // = ThoughtFringe.ExhibitionDwell (위 화면 응시 시간)

        [Header("생각 고르기 (12/15): 아래 소리 줄이기 · 바탕 판")]
        [SerializeField] float duckDb = -60f;           // 고르는 동안 아래 화면 바탕 · 컷 소리. 12/17 사용자: 분기 때 마트 소리는 빼기로 → -10 → -60 (안 들림)
        [SerializeField] float duckDownSeconds = 1f, duckUpSeconds = 1f;
        [Range(0f, 1f)] [SerializeField] float mediaPadVol = 1f, mediaGazeVol = 1f, mediaSelectVol = 1f;

        float duckT;            // 0 = 평소, 1 = 다 줄어든 상태. 곡선은 0.5-0.5cos (S자)
        float duckGain = 1f;    // 지금 아래 소리에 곱하는 값
        AudioSource padSrc, gazeSrc;
        bool duckLogged;
        int gazeKey; float gazeLastAge, gazeVolNow; bool gazePaused, gazeLeaving;
        int lockKey; float lockPrevAge = -1f;   // 처음 생각이 정해지는 순간(age가 4에 닿음)을 찾는 데 씀

        readonly List<Sfx> sfxAll = new();
        readonly List<Amb> ambAll = new();
        readonly List<Sfx> sfxPending = new();
        readonly List<Voice> voices = new();
        readonly Dictionary<string, AudioClip> clipCache = new();
        readonly HashSet<string> clipLoading = new(), clipFailed = new();
        string soundCut, soundPrevCut;
        float soundClock;
        System.DateTime cuesStamp;
        float cuesCheckAt;

        string SoundAbs(string rel) => Path.Combine(ContiLibrary.RepoRoot, rel.Replace('/', Path.DirectorySeparatorChar));

        void LoadSoundCues()
        {
            sfxAll.Clear();
            foreach (var a in ambAll) if (a.src != null) Destroy(a.src);
            ambAll.Clear();
            var path = SoundAbs(SoundCuesPath);
            if (!File.Exists(path)) { cuesStamp = default; return; }
            cuesStamp = File.GetLastWriteTimeUtc(path);
            JObject root;
            try { root = JObject.Parse(File.ReadAllText(path)); }
            catch (System.Exception e) { Debug.LogWarning("[소리] sound_cues.json을 못 읽음: " + e.Message); return; }
            foreach (var o in (root["sfx"] as JArray ?? new JArray()).OfType<JObject>())
            {
                var s = new Sfx { id = (string)o["id"], file = (string)o["file"], cut = (string)o["cut"], prev = (string)o["prev"], onlyEnding = (string)o["only_ending"], skipEnding = (string)o["skip_ending"],
                                  at = (float?)o["at"] ?? 0f, vol = (float?)o["vol"] ?? 1f, fin = (float?)o["fin"] ?? 0f, fout = (float?)o["fout"] ?? 0f };
                if (!string.IsNullOrEmpty(s.file) && !string.IsNullOrEmpty(s.cut)) { sfxAll.Add(s); RequestClip(s.file); }
            }
            foreach (var o in (root["amb"] as JArray ?? new JArray()).OfType<JObject>())
            {
                var a = new Amb { id = (string)o["id"], file = (string)o["file"], vol = (float?)o["vol"] ?? 1f, fade = (float?)o["fade"] ?? 1.5f };
                foreach (var c in (o["cuts"] as JArray ?? new JArray())) a.cuts.Add((string)c);
                if (string.IsNullOrEmpty(a.file)) continue;
                a.src = gameObject.AddComponent<AudioSource>(); a.src.playOnAwake = false; a.src.loop = true; a.src.spatialBlend = 0f; a.src.volume = 0f;
                ambAll.Add(a); RequestClip(a.file);
            }
            if (soundCut != null) PrepareSfx();
            foreach (var f in new[] { MediaArtPadFile, MediaArtGazeFile, MediaArtSelectFile, MediaArtCommitFile }) if (!string.IsNullOrEmpty(f)) RequestClip(f);
            ThinkAmbPlayer.Preload();
            if (soundLog) Debug.Log($"[소리] 읽음: 사건 {sfxAll.Count} · 바탕 {ambAll.Count}");
        }

        void RequestClip(string rel)
        {
            if (clipCache.ContainsKey(rel) || clipLoading.Contains(rel) || clipFailed.Contains(rel)) return;
            var abs = SoundAbs(rel);
            if (!File.Exists(abs)) { clipFailed.Add(rel); Debug.LogWarning("[소리] 파일 없음: " + rel); return; }
            clipLoading.Add(rel);
            StartCoroutine(LoadClip(rel, abs));
        }

        IEnumerator LoadClip(string rel, string abs)
        {
            var ext = Path.GetExtension(abs).ToLowerInvariant();
            var type = ext == ".mp3" ? AudioType.MPEG : ext == ".ogg" ? AudioType.OGGVORBIS : AudioType.WAV;
            using var req = UnityWebRequestMultimedia.GetAudioClip("file:///" + abs.Replace('\\', '/'), type);
            ((DownloadHandlerAudioClip)req.downloadHandler).streamAudio = false;
            yield return req.SendWebRequest();
            clipLoading.Remove(rel);
            if (req.result != UnityWebRequest.Result.Success) { clipFailed.Add(rel); Debug.LogWarning("[소리] 못 읽음: " + rel + " " + req.error); yield break; }
            var clip = DownloadHandlerAudioClip.GetContent(req);
            clip.name = Path.GetFileNameWithoutExtension(abs);
            clipCache[rel] = clip;
        }

        /// 컷이 화면에 뜬 순간 (PlayOne의 영상 · 사진 · 시험 영상 경로에서 SetLabel 바로 뒤)
        void SoundCutStart(string cutId)
        {
            soundPrevCut = soundCut; soundCut = cutId; soundClock = 0f;
            PrepareSfx();
        }

        void PrepareSfx()
        {
            sfxPending.Clear();
            foreach (var s in sfxAll)
                if (s.cut == soundCut && (string.IsNullOrEmpty(s.prev) || s.prev == soundPrevCut) && s.at >= soundClock - 0.05f && EndingAllows(s.onlyEnding, s.skipEnding)) sfxPending.Add(s);
        }

        /// 12/15 컷 시계 밖에서 나는 대사: cue_before 멈춤("cue>" + 다음 컷). sound_cues.json의 cut이 key와 같은 사건을 바로 튼다 (at은 무시)
        public void SoundCue(string key)
        {
            foreach (var s in sfxAll)
                if (s.cut == key && clipCache.TryGetValue(s.file, out var clip)) PlayVoice(clip, s, 0f);
        }

        void SoundStop()
        {
            soundCut = soundPrevCut = null; sfxPending.Clear();
            foreach (var v in voices) if (v.src != null) v.src.Stop();
            foreach (var v in voices) v.on = false;
        }

        void UpdateSound()
        {
            if (Time.unscaledTime >= cuesCheckAt)
            {
                cuesCheckAt = Time.unscaledTime + 2f;
                var path = SoundAbs(SoundCuesPath);
                var stamp = File.Exists(path) ? File.GetLastWriteTimeUtc(path) : default;
                if (stamp != cuesStamp) LoadSoundCues();
            }
            float dt = Time.deltaTime * Mathf.Max(0.05f, Speed);
            if (soundCut != null && !calibrationPaused && !eyeHold) soundClock += dt;   // 12/15: 눈 감은 채 첫 프레임에 멈춘 동안은 소리 시계도 멈춤 (영상 초에 맞춤)
            float master = soundOn ? soundMaster : 0f;
            UpdateMediaArtDuck(master);
            for (int i = sfxPending.Count - 1; i >= 0; i--)
            {
                var s = sfxPending[i];
                if (soundClock < s.at) continue;
                sfxPending.RemoveAt(i);
                if (!clipCache.TryGetValue(s.file, out var clip)) { if (soundLog) Debug.Log($"[소리] 아직 못 읽어 건너뜀 {s.file}"); continue; }
                PlayVoice(clip, s, soundClock - s.at);
                if (soundLog) Debug.Log($"SOUND play {s.file} cut={soundCut} at={s.at:0.00} clock={soundClock:0.00}");
            }
            foreach (var v in voices)
            {
                if (!v.on) continue;
                v.t += dt;
                if (!v.src.isPlaying || v.t >= v.len) { v.on = false; v.src.Stop(); continue; }
                float g = 1f;
                if (v.fin > 0f) g *= Mathf.Clamp01(v.t / v.fin);
                if (v.fout > 0f) g *= Mathf.Clamp01((v.len - v.t) / v.fout);
                v.src.volume = v.vol * g * master * (v.external ? 1f : duckGain);
            }
            bool talking = false;
            foreach (var v in voices) if (v.on && v.talk) { talking = true; break; }
            float vMin = Mathf.Pow(10f, Mathf.Min(0f, voiceDuckDb) / 20f);   // 말이 시작되면 0.15초에 내리고, 끝나면 0.6초에 돌아옴
            voiceDuckGain = Mathf.MoveTowards(voiceDuckGain, talking ? vMin : 1f, Time.deltaTime * (1f - vMin) / (talking ? 0.15f : 0.6f));
            if (soundLog && talking != voiceDuckLogged) { voiceDuckLogged = talking; Debug.Log($"SOUND voice duck {(talking ? "down" : "up")} cut={soundCut} clock={soundClock:0.00}"); }
            foreach (var a in ambAll)
            {
                float target = soundCut != null && a.cuts.Contains(soundCut) ? a.vol : 0f;
                a.cur = Mathf.MoveTowards(a.cur, target, Time.deltaTime * Mathf.Max(0.05f, a.vol) / Mathf.Max(0.05f, a.fade));
                if (a.cur > 0f && !a.src.isPlaying && clipCache.TryGetValue(a.file, out var clip))
                {
                    a.src.clip = clip; a.src.time = Random.Range(0f, clip.length * 0.9f); a.src.Play();
                    if (soundLog) Debug.Log($"SOUND amb {a.file} cut={soundCut}");
                }
                if (a.cur <= 0f && a.src.isPlaying) a.src.Stop();
                a.src.volume = a.cur * master * duckGain * voiceDuckGain;
            }
        }

        /// 12/15 생각 고르기: SetDim(true) + 끝 화면에 멈춤(IsHolding)일 때만 = 마트 첫 생각 · 마트 꼬리 생각 · 캠핑 고르기.
        /// 맨 처음 설문 화면은 아래 컷이 없어(IsHolding 거짓) 해당 없음. 열리면 duckDownSeconds 동안 S자로 duckDb까지,
        /// SetDim(false)(고른 뒤 영상 시작) 뒤 duckUpSeconds 동안 돌아옴. 바탕 판은 같은 곡선으로 0 → mediaPadVol.
        /// 12/17: 분기가 아니어도 바탕 판을 깔 때 (풍경 질문). 위 화면 흐름이 매 프레임 넣음
        public bool PadExtra { get; set; }

        void UpdateMediaArtDuck(float master)
        {
            bool branch = (dimOn && IsHolding) || PadExtra;
            duckT = Mathf.MoveTowards(duckT, branch ? 1f : 0f, Time.deltaTime / Mathf.Max(0.05f, branch ? duckDownSeconds : duckUpSeconds));
            float s = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * duckT);
            duckGain = Mathf.Pow(10f, duckDb * s / 20f);
            if (soundLog && branch != duckLogged)
            {
                duckLogged = branch;
                Debug.Log($"SOUND duck {(branch ? "down" : "up")} cut={CurrentCut} t={Time.time:0.00}");
            }
            if (ThinkAmbPlayer.Enabled) { ThinkAmbPlayer.Want(PadScene ?? "intro", mediaPadVol * s * master); return; }   // 12/17 amb_think 장면별 구간
            if (string.IsNullOrEmpty(MediaArtPadFile)) return;
            if (!clipCache.ContainsKey(MediaArtPadFile)) RequestClip(MediaArtPadFile);
            if (padSrc == null) { padSrc = gameObject.AddComponent<AudioSource>(); padSrc.playOnAwake = false; padSrc.loop = true; padSrc.spatialBlend = 0f; padSrc.volume = 0f; }
            if (s > 0f && !padSrc.isPlaying && clipCache.TryGetValue(MediaArtPadFile, out var clip))
            {
                padSrc.clip = clip; padSrc.time = Random.Range(0f, clip.length * 0.9f); padSrc.Play();
                if (soundLog) Debug.Log($"SOUND pad start {MediaArtPadFile} cut={CurrentCut}");
            }
            padSrc.volume = mediaPadVol * s * master;
            if (s <= 0f && padSrc.isPlaying) { padSrc.Stop(); if (soundLog) Debug.Log("SOUND pad stop"); }
        }

        /// 12/15 응시 소리. 위 화면 코드가 매 프레임 부름 (OriginalMediaArtFlow.UpdateWordSound의 SoundFocus 값 그대로):
        /// key = 0이면 아무것도 안 봄, 양수 = 마트 생각, 음수 = 캠핑 생각. age = 그 생각을 바라본 초(꼬리 생각을 읽는 동안은 멈춤).
        /// 파일 초 = age로 맞춰 틂 → 4초 응시에 맞춘 파일이 응시와 같이 차오름. 떠나면 0.2초에 빠지고, 꼬리를 읽는 동안은 잠깐 멈춤.
        public void GazeFocus(int key, float age)
        {
            // 처음 생각이 정해진 순간: 위 화면엔 이벤트가 없어서, 같은 생각의 age가 4 아래에서 4로 올라서는 프레임을 잡음
            // (정해진 뒤 꼬리 생각을 고르는 동안 age는 4에 머묾 → 다시 울리지 않음)
            // 12/17: 꼬리(200~299)는 다 차도 고르는 소리를 내지 않음 — 확정 소리(같은 휙)가 곧 울려 두 번 겹치지 않게
            bool tailKey = Mathf.Abs(key) >= 200 && Mathf.Abs(key) < 300;
            if (key != 0 && !tailKey && key == lockKey && lockPrevAge >= 0f && lockPrevAge < MediaArtLockSeconds - 0.02f && age >= MediaArtLockSeconds - 0.02f)
                MediaArtSelected(key > 0 ? "mart" : "camp");
            lockKey = key; lockPrevAge = key != 0 ? age : -1f;
            if (string.IsNullOrEmpty(MediaArtGazeFile)) return;
            float dt = Time.unscaledDeltaTime;
            if (gazeSrc == null) { gazeSrc = gameObject.AddComponent<AudioSource>(); gazeSrc.playOnAwake = false; gazeSrc.loop = false; gazeSrc.spatialBlend = 0f; }
            float master = soundOn ? soundMaster : 0f;
            if (key == 0)
            {
                if (gazeKey != 0)
                {
                    // 정해진 직후 떠남(위 화면이 다음으로 넘어감): 끝 굴림 꼬리는 끝까지 울리고 저절로 멈춤
                    bool justLocked = gazeLastAge >= MediaArtLockSeconds - 0.02f;
                    gazeLeaving = !justLocked; gazeKey = 0;
                    if (soundLog) Debug.Log(justLocked ? "SOUND gaze leave (정해진 뒤, 꼬리 울림)" : "SOUND gaze leave");
                }
                if (gazeLeaving)
                {
                    gazeVolNow = Mathf.MoveTowards(gazeVolNow, 0f, dt / 0.2f);
                    gazeSrc.volume = gazeVolNow * mediaGazeVol * master;
                    if (gazeVolNow <= 0f) { gazeSrc.Stop(); gazeLeaving = false; }
                }
                return;
            }
            if (!clipCache.TryGetValue(MediaArtGazeFile, out var clip)) { RequestClip(MediaArtGazeFile); return; }
            if (key != gazeKey || age < gazeLastAge - 0.08f)
            {
                // 이미 정해진 생각이 다시 잡힘(age가 4 그대로): 응시 소리를 다시 틀지 않음
                if (age >= MediaArtLockSeconds - 0.02f) { gazeKey = key; gazeLastAge = age; gazeLeaving = false; return; }
                gazeKey = key; gazeLastAge = age; gazePaused = false; gazeLeaving = false; gazeVolNow = 0f;
                gazeSrc.clip = clip; gazeSrc.time = Mathf.Min(age, clip.length - 0.01f); gazeSrc.volume = 0f; gazeSrc.Play();
                if (soundLog) Debug.Log($"SOUND gaze start key={key} age={age:0.00}");
                return;
            }
            bool reading = age <= gazeLastAge;       // 꼬리 생각을 읽는 동안 응시 시계가 멈춤 → 소리도 잠깐 멈춤
            gazeLastAge = age;
            if (reading && age >= MediaArtLockSeconds - 0.02f)
            {
                // 정해진 뒤(age가 4에 머묾): 끝 굴림 꼬리가 끝까지 울리게 둠 (떠나면 위 key == 0 쪽에서 0.2초에 빠짐)
            }
            else if (reading)
            {
                gazeVolNow = Mathf.MoveTowards(gazeVolNow, 0f, dt / 0.1f);
                if (gazeVolNow <= 0f && !gazePaused) { gazeSrc.Pause(); gazePaused = true; }
            }
            else
            {
                if (gazePaused) { gazeSrc.time = Mathf.Min(age, clip.length - 0.01f); gazeSrc.UnPause(); gazePaused = false; }
                gazeVolNow = Mathf.MoveTowards(gazeVolNow, 1f, dt / 0.06f);
            }
            gazeSrc.volume = gazeVolNow * mediaGazeVol * master;
        }

        /// 12/15 고르는 소리: 처음 생각이 정해진 순간 (GazeFocus가 age 4를 잡아 부름, where = "mart" · "camp"). 덕킹하지 않음 (위 화면 사건)
        public void MediaArtSelected(string where)
        {
            if (soundLog) Debug.Log($"SOUND select {where} file={(string.IsNullOrEmpty(MediaArtSelectFile) ? "(빈 자리)" : MediaArtSelectFile)} t={Time.time:0.00}");
            if (!string.IsNullOrEmpty(MediaArtSelectFile)) PlaySfxNow(MediaArtSelectFile, mediaSelectVol);
        }

        /// 12/15 확정 소리: 꼬리까지 정해져 위 화면 생각이 터지는 순간. 위 화면 코드가 부름
        /// (OriginalMediaArtFlow.Bind의 CompanionMartSelected · camp.CompanionCommitted, where = "mart" · "camp")
        public void MediaArtCommitted(string where)
        {
            if (soundLog) Debug.Log($"SOUND commit {where} file={(string.IsNullOrEmpty(MediaArtCommitFile) ? "(빈 자리)" : MediaArtCommitFile)} t={Time.time:0.00}");
            if (!string.IsNullOrEmpty(MediaArtCommitFile)) PlaySfxNow(MediaArtCommitFile, mediaSelectVol);
        }

        /// 12/15: 컷 시계와 상관없이 지금 한 번 틂 (위 화면 끼어드는 생각 소리). start · len 초로 파일의 한 부분만
        public void PreloadSfx(string relFile) { if (!string.IsNullOrEmpty(relFile)) RequestClip(relFile); }
        public void PlaySfxNow(string relFile, float vol = 1f, float start = 0f, float len = 0f, float fin = 0f, float fout = 0f)
        {
            if (string.IsNullOrEmpty(relFile)) return;
            if (!clipCache.TryGetValue(relFile, out var clip)) { RequestClip(relFile); Debug.Log("[소리] 아직 못 읽어 건너뜀 " + relFile); return; }
            var v = PlayVoice(clip, new Sfx { file = relFile, vol = vol, fin = fin, fout = fout }, start);
            v.external = true; v.src.volume = fin > 0f ? 0f : vol * (soundOn ? soundMaster : 0f);
            if (len > 0f) v.len = Mathf.Min(clip.length, start + len);
            if (soundLog) Debug.Log($"SOUND now {relFile} start={start:0.00} len={len:0.00}");
        }

        Voice PlayVoice(AudioClip clip, Sfx s, float late)
        {
            Voice v = null;
            foreach (var x in voices) if (!x.on) { v = x; break; }
            if (v == null)
            {
                v = new Voice { src = gameObject.AddComponent<AudioSource>() };
                v.src.playOnAwake = false; v.src.spatialBlend = 0f; voices.Add(v);
            }
            v.src.clip = clip; v.vol = s.vol; v.fin = s.fin; v.fout = s.fout; v.len = clip.length; v.t = Mathf.Clamp(late, 0f, clip.length);
            v.external = false; v.talk = s.file != null && s.file.StartsWith("Art/Audio/voice/");
            v.src.time = v.t; v.src.volume = s.fin > 0f ? 0f : s.vol * (soundOn ? soundMaster : 0f) * duckGain; v.on = true;
            v.src.Play();
            return v;
        }
    }
}
