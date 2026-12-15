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

        const string SoundCuesPath = "Assets/_Project/Data/sound_cues.json";

        class Sfx { public string id, file, cut, prev; public float at, vol = 1f, fin, fout; }
        class Amb { public string id, file; public HashSet<string> cuts = new(); public float vol = 1f, fade = 1.5f; public AudioSource src; public float cur; }
        class Voice { public AudioSource src; public float vol, fin, fout, t, len; public bool on; }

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
                var s = new Sfx { id = (string)o["id"], file = (string)o["file"], cut = (string)o["cut"], prev = (string)o["prev"],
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
                if (s.cut == soundCut && (string.IsNullOrEmpty(s.prev) || s.prev == soundPrevCut) && s.at >= soundClock - 0.05f) sfxPending.Add(s);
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
                v.src.volume = v.vol * g * master;
            }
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
                a.src.volume = a.cur * master;
            }
        }

        /// 12/15: 컷 시계와 상관없이 지금 한 번 틂 (위 화면 끼어드는 생각 소리). start · len 초로 파일의 한 부분만
        public void PreloadSfx(string relFile) { if (!string.IsNullOrEmpty(relFile)) RequestClip(relFile); }
        public void PlaySfxNow(string relFile, float vol = 1f, float start = 0f, float len = 0f, float fin = 0f, float fout = 0f)
        {
            if (string.IsNullOrEmpty(relFile)) return;
            if (!clipCache.TryGetValue(relFile, out var clip)) { RequestClip(relFile); Debug.Log("[소리] 아직 못 읽어 건너뜀 " + relFile); return; }
            var v = PlayVoice(clip, new Sfx { file = relFile, vol = vol, fin = fin, fout = fout }, start);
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
            v.src.time = v.t; v.src.volume = s.fin > 0f ? 0f : s.vol * (soundOn ? soundMaster : 0f); v.on = true;
            v.src.Play();
            return v;
        }
    }
}
