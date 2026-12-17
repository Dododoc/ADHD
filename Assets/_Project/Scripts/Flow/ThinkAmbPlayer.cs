using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace ADHD.Flow
{
    /// 12/17 사용자: 생각 공간 바탕 소리를 amb_think.wav(팀원 곡)의 장면별 구간으로 (Art/Audio/work/amb_think_1217/segments.json).
    /// 보정 화면(ExhibitionOutput)과 위 화면 흐름(LowerScreen)이 매 프레임 Want로 "이 장면을 이 크기로"를 넣으면, 여기 한 곳에서만 튼다.
    /// - 같은 장면이면 한 소리가 그대로 이어짐 (보정 → 풍경 질문, 분기 → 영상 → 꼬리 분기). 두 곳이 같은 곡을 따로 틀어 겹치는 일 없음
    /// - 장면이 바뀌면 두 소리를 2초 겹쳐 넘김 (등전력), 구간 끝은 3초 겹쳐 반복 지점으로 — 뚝 끊기거나 건너뛰는 일 없음
    /// 되돌리기: Enabled = false → 예전 바탕 판(ma_pad_warm_A) 그대로
    public sealed class ThinkAmbPlayer : MonoBehaviour
    {
        public static bool Enabled = true;

        public static readonly Dictionary<string, (string file, float loopStart)> Files = new()
        {
            { "intro", ("Assets/_Project/Audio/MediaArt/ma_think_intro.ogg", 25f) },   // 0:00~ (조용히 열림), 반복은 25초로
            { "mart",  ("Assets/_Project/Audio/MediaArt/ma_think_mart.ogg", 0f) },     // 4:56~ 잔잔
            { "camp",  ("Assets/_Project/Audio/MediaArt/ma_think_camp.ogg", 0f) },     // 7:50~ 잔잔
            { "diary", ("Assets/_Project/Audio/MediaArt/ma_think_diary.ogg", 0f) },    // 10:00~ 고조
            { "end",   ("Assets/_Project/Audio/MediaArt/ma_think_end.ogg", 0f) },      // 11:20~ 잔잔 (끝 대기)
        };

        const float SwitchFade = 2f, LoopFade = 3f;

        static ThinkAmbPlayer inst;
        static ThinkAmbPlayer I
        {
            get
            {
                if (inst) return inst;
                var go = new GameObject("Think Amb Player"); DontDestroyOnLoad(go);
                return inst = go.AddComponent<ThinkAmbPlayer>();
            }
        }

        /// 이번 프레임에 이 장면 바탕을 이 크기(0~1)로. 여러 곳이 넣으면 가장 큰 것
        public static void Want(string key, float volume)
        {
            if (!Enabled || string.IsNullOrEmpty(key) || !Files.ContainsKey(key)) return;
            var p = I;
            if (p.wantFrame != Time.frameCount) { p.wantFrame = Time.frameCount; p.wantKey = null; p.wantVol = 0f; }
            if (p.wantKey == null || volume > p.wantVol) { p.wantKey = key; p.wantVol = volume; }
        }

        /// 새 관객: 장면별 이어 틀 위치를 비움 (보정 화면이 처음 열릴 때)
        public static void NewVisit() { if (inst) inst.pos.Clear(); }

        public static void Preload() { if (Enabled) foreach (var k in Files.Keys) I.Load(k); }

        readonly AudioSource[] src = new AudioSource[2];
        readonly float[] gain = new float[2];
        readonly string[] keyOf = new string[2];
        readonly Dictionary<string, AudioClip> clips = new();
        readonly HashSet<string> loading = new();
        readonly Dictionary<string, float> pos = new();
        int cur = -1, wantFrame = -1; string wantKey; float wantVol, vol, fadeSec = SwitchFade;

        void Awake()
        {
            for (int i = 0; i < 2; i++)
            {
                src[i] = gameObject.AddComponent<AudioSource>();
                src[i].playOnAwake = false; src[i].loop = false; src[i].spatialBlend = 0f; src[i].volume = 0f;
            }
        }

        void Load(string key)
        {
            if (clips.ContainsKey(key) || loading.Contains(key)) return;
            loading.Add(key); StartCoroutine(LoadClip(key));
        }

        IEnumerator LoadClip(string key)
        {
            string root = Directory.GetParent(Application.dataPath).FullName;
            string abs = Path.Combine(root, Files[key].file.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(abs)) { Debug.LogWarning("[소리] 생각 공간 바탕 파일 없음: " + abs); yield break; }
            using var req = UnityWebRequestMultimedia.GetAudioClip("file:///" + abs.Replace('\\', '/'), AudioType.OGGVORBIS);
            ((DownloadHandlerAudioClip)req.downloadHandler).streamAudio = false;
            yield return req.SendWebRequest();
            loading.Remove(key);
            if (req.result != UnityWebRequest.Result.Success) { Debug.LogWarning("[소리] 생각 공간 바탕 못 읽음: " + key + " " + req.error); yield break; }
            var c = DownloadHandlerAudioClip.GetContent(req); c.name = "think_" + key; clips[key] = c;
        }

        void StartOn(int slot, string key, float at, float fade)
        {
            var c = clips[key];
            src[slot].Stop(); src[slot].clip = c; src[slot].time = Mathf.Clamp(at, 0f, Mathf.Max(0f, c.length - LoopFade - .5f));
            src[slot].Play(); gain[slot] = 0f; keyOf[slot] = key; cur = slot; fadeSec = fade;
        }

        void LateUpdate()   // 부르는 쪽(Update)이 다 넣은 뒤
        {
            float dt = Time.unscaledDeltaTime;
            bool fresh = wantFrame == Time.frameCount;
            string key = fresh ? wantKey : null;
            float target = fresh ? wantVol : 0f;
            vol = target;   // 크기 곡선은 부르는 쪽(S자 · 천천히)이 이미 매끄럽게 만듦
            if (key != null) Load(key);

            if (cur >= 0 && src[cur].isPlaying) pos[keyOf[cur]] = src[cur].time;

            if (key != null && vol > 0f && clips.ContainsKey(key))
            {
                bool playing = cur >= 0 && src[cur].isPlaying;
                if (!playing || keyOf[cur] != key)
                {   // 처음이거나 장면이 바뀜 → 그 장면이 멈췄던 자리부터, 지금 소리와 2초 겹쳐
                    float at = pos.TryGetValue(key, out var p) ? p : 0f;
                    bool silent = !playing;
                    StartOn(cur < 0 ? 0 : 1 - cur, key, at, SwitchFade);
                    if (silent) gain[cur] = 1f;   // 아무것도 안 나던 중이면 크기 곡선(부르는 쪽)만으로 올라옴
                }
                else if (src[cur].clip && src[cur].time >= src[cur].clip.length - LoopFade - .05f)
                    StartOn(1 - cur, key, Files[key].loopStart, LoopFade);   // 구간 끝 → 반복 지점과 3초 겹침
            }

            for (int i = 0; i < 2; i++)
            {
                gain[i] = Mathf.MoveTowards(gain[i], i == cur ? 1f : 0f, dt / fadeSec);
                src[i].volume = vol * Mathf.Sin(gain[i] * Mathf.PI * .5f);   // 등전력 겹침
                if (src[i].isPlaying && i != cur && gain[i] <= 0f) src[i].Stop();
            }
            if (vol <= 0f && cur >= 0)
            {   // 크기가 0으로 내려옴(영상 중 등) → 멈추고 자리만 기억
                for (int i = 0; i < 2; i++) { src[i].Stop(); gain[i] = 0f; }
                cur = -1;
            }
        }
    }
}
