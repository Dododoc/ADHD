#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using FlowFinalOriginal;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace ADHD.Flow
{
    /// 12/15 점검 모드 (에디터 전용). 전시 씬 FlowFinal(위+아래 화면)에서 컷 · 이음새를 바로 틀고 짧게 녹화한다.
    /// 켜는 법: 메뉴 ADHD/점검 모드/켜기 (다음 플레이부터, 끄기 전까지) 또는 Art/Review/check_1215/_job.json이 있으면 그 목록을 자동 실행.
    /// - 시선 보정 씬을 건너뛰고(마우스 모드), 위 흐름(FlowFinalOriginal.OriginalMediaArtFlow)의 진행 코루틴을 멈춘 뒤 아래 화면을 직접 돌림.
    ///   (FlowFinal에서 컷만 틀면 까맸던 이유: 흐름이 처음 '설문' 단계에서 lower.HidePictures(true)로 아래 화면을 검은 판으로 덮기 때문)
    /// - 화면 왼쪽 위 작은 판: 컷 · 시작 초 · 앞 컷(이음새)을 적고 [재생] [이음새] [녹화 5초]. 녹화는 check_1215/clips/에 mp4.
    /// - job 단계: cut / seam / diary / off / dim (README 참고)
    [DefaultExecutionOrder(-90)]
    public sealed class FlowTestMode : MonoBehaviour
    {
        public const string SceneP = "Assets/_Project/Scenes/FlowFinal.unity";
        public const string KeyOn = "ADHD.FlowTestMode.On";
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Art", "Review", "check_1215"));
        static string JobPath => Path.Combine(Dir, "_job.json");
        static string ClipDir => Path.Combine(Dir, "clips");
        static bool Wanted => File.Exists(JobPath) || UnityEditor.EditorPrefs.GetBool(KeyOn, false);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Skip()
        {
            // 예전 녹화기(ReviewRecorder)는 여기서 GetActiveScene().path를 비교했는데 이 시점엔 비어 있어 안 켜졌음 → 씬 비교는 뒤에서
            if (!Wanted) return;
            typeof(FlowFinalOriginal.ExhibitionCalibration).GetField("skippedScene", BindingFlags.NonPublic | BindingFlags.Static)?.SetValue(null, SceneP);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!Wanted || SceneManager.GetActiveScene().path != SceneP) return;
            var go = new GameObject("Flow Test Mode");
            DontDestroyOnLoad(go);
            go.AddComponent<FlowTestMode>();
        }

        FlowFinalOriginal.OriginalMediaArtFlow flow; LowerScreen lower; JObject data;
        string uiCut = "S0-1", uiFrom = "0", uiPrev = "", status = "";
        bool busy;
        public static FlowTestMode Instance { get; private set; }

        IEnumerator Start()
        {
            Instance = this;
            Application.runInBackground = true;
            bool reloaded = false;
            while (!(flow = FindAnyObjectByType<FlowFinalOriginal.OriginalMediaArtFlow>()))
            {
                // 보정 씬으로 넘어갔으면(시선 보정 건너뛰기가 안 먹은 경우) 마우스 모드로 FlowFinal을 다시 엶
                if (!reloaded && SceneManager.GetActiveScene().path.Contains("Calibration"))
                {
                    reloaded = true;
                    Skip();
                    SceneManager.LoadScene(SceneP);
                }
                yield return null;
            }
            lower = FindAnyObjectByType<LowerScreen>();
            yield return null; yield return null;       // 흐름 Start · 첫 Run 프레임
            TakeOver();
            data = JObject.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "_Project", "Data", "flow.json")));
            if (File.Exists(JobPath)) yield return RunJob(JObject.Parse(File.ReadAllText(JobPath)));
        }

        /// 위 흐름의 진행을 멈추고 아래 화면 덮개를 걷음 (위 화면 그림은 계속 돈다)
        void TakeOver()
        {
            flow.StopAllCoroutines();
            flow.AutoPilot = false;
            // 12/16 밤: 보정 → 키 에러(MarketLettering)를 고친 뒤 위 입자가 정상으로 돌며 첫 설문 화면이 녹화 전체를 덮음 → 점검 모드에서만 끔
            var up = FindAnyObjectByType<FlowFinalOriginal.UpperProjectionParticles>();
            if (up) up.enabled = false;
            lower.StopAllCoroutines();
            lower.HidePictures(false);
            lower.Clear();
            lower.SetDim(false);
            lower.Curtain(false, 0.01f);
            status = "점검 모드: 위 흐름 멈춤";
        }

        // ── job ──
        IEnumerator RunJob(JObject job)
        {
            busy = true;
            var steps = (JArray)job["steps"];
            var log = new JArray();
            foreach (JObject s in steps)
            {
                string name = (string)s["name"];
                status = "job: " + name;
                var ev = new JObject { ["name"] = name };
                yield return Step(s, ev);
                log.Add(ev);
                File.WriteAllText(Path.Combine(ClipDir, "_log.json"), log.ToString(), Encoding.UTF8);
                yield return new WaitForSecondsRealtime(0.3f);
                GC.Collect();
            }
            File.Delete(JobPath);
            File.WriteAllText(Path.Combine(ClipDir, "_done.txt"), DateTime.Now.ToString("s"));
            busy = false; status = "job 끝";
            Debug.Log("[FlowTestMode] job 끝");
        }

        IEnumerator Step(JObject s, JObject ev)
        {
            string kind = (string)s["kind"], name = (string)s["name"];
            float rec = (float?)s["rec"] ?? 5f;
            lower.StopAllCoroutines(); lower.Clear(); lower.SetDim(false);
            if (s["film"] != null && lower.Film != null) lower.Film.On = (bool)s["film"];     // 12/16 필름 영사 켜고 끈 채 녹화 (전후 비교)
            switch (kind)
            {
                case "cut":
                case "seam":
                {
                    var cuts = kind == "seam" ? new List<string> { (string)s["prev"], (string)s["next"] } : s["cuts"]?.Select(t => (string)t).ToList() ?? new List<string> { (string)s["cut"] };
                    double from = (double?)s["from"] ?? (kind == "seam" ? -((double?)s["lead"] ?? 1.5) : 0);
                    float after = (float?)s["tail"] ?? 0f;     // 마지막 컷이 끝난 뒤 더 녹화
                    var runner = StartCoroutine(PlayList(cuts));
                    // 첫 컷 영상이 붙으면 시작 초로 건너뜀
                    for (float w = 0; lower.DevVideoCut != cuts[0] && w < 8f; w += Time.unscaledDeltaTime) yield return null;
                    if (Math.Abs(from) > 0.001) { lower.DevSeek(from); yield return null; yield return null; }
                    ev["start_video_t"] = lower.DevVideoTime;
                    ev["cuts"] = new JArray(cuts);
                    yield return Record(name, rec, ev);
                    StopCoroutine(runner);
                    break;
                }
                case "diary":
                {
                    var d = lower.DevDiaryData;
                    var lines = LowerScreen.DiaryLines(d, (string)s["mart"], (string)s["extra"], (string)s["ending"]);
                    ev["lines"] = new JArray(lines);
                    string before = (string)s["before"];
                    IEnumerator Run()
                    {
                        if (before != null) { yield return lower.PlayCut(before); }
                        yield return lower.Diary(lines, 1.8f, (string)d["question"]);
                    }
                    var runner = StartCoroutine(Run());
                    if (before != null) { for (float w = 0; lower.DevVideoCut != before && w < 8f; w += Time.unscaledDeltaTime) yield return null; lower.DevSeek(-1.0); }
                    float skip = (float?)s["wait"] ?? 0f;
                    if (skip > 0) yield return new WaitForSecondsRealtime(skip);
                    yield return Record(name, rec, ev);
                    StopCoroutine(runner);
                    break;
                }
                case "off":     // 전시 시작(설문) 때처럼 아래 화면을 덮음
                    lower.HidePictures(true);
                    yield return new WaitForSecondsRealtime(0.5f);
                    yield return Record(name, rec, ev);
                    lower.HidePictures(false);
                    break;
                case "clear":   // 아래 화면에 아무것도 없을 때 (영상 없음, 덮개 없음)
                    yield return new WaitForSecondsRealtime(0.5f);
                    yield return Record(name, rec, ev);
                    break;
                case "dim":     // 분기(생각 고르기) 때: 컷 끝 프레임에서 멈추고 어둡게
                    lower.Hold((string)s["cut"]);
                    yield return new WaitForSecondsRealtime(1.5f);
                    lower.SetDim(true);
                    yield return new WaitForSecondsRealtime(1.5f);
                    yield return Record(name, rec, ev);
                    lower.SetDim(false);
                    break;
            }
        }

        IEnumerator PlayList(List<string> cuts)
        {
            foreach (var c in cuts) yield return lower.PlayCut(c);
            for (;;) yield return null;
        }

        // ── 녹화: 게임 화면 전체를 960×1080(또는 화면 절반)으로 줄여 실제 시간 24fps로 ffmpeg에 넘김 ──
        const int Fps = 24;
        IEnumerator Record(string name, float seconds, JObject ev)
        {
            Directory.CreateDirectory(ClipDir);
            int h = Screen.height / 2 / 2 * 2, w = Screen.width / 2 / 2 * 2;
            var full = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
            var small = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
            string mp4 = Path.Combine(ClipDir, name + ".mp4");
            var ff = Process.Start(new ProcessStartInfo(FfmpegPath(),
                $"-y -loglevel error -f rawvideo -pix_fmt rgba -s {w}x{h} -r {Fps} -i - -c:v libx264 -preset veryfast -crf 18 -pix_fmt yuv420p \"{mp4}\"")
            { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true });
            var pipe = ff.StandardInput.BaseStream; recording = true;
            var eof = new WaitForEndOfFrame();
            double t0 = Time.realtimeSinceStartupAsDouble; long slots = 0; byte[] last = null;
            var times = new JArray(); var lids = new JArray(); var vts = new JArray(); var cuts = new JArray();
            while (true)
            {
                yield return eof;
                double t = Time.realtimeSinceStartupAsDouble - t0;
                if (t > seconds) break;
                long due = (long)(t * Fps) + 1;
                if (due <= slots) continue;
                ScreenCapture.CaptureScreenshotIntoRenderTexture(full);
                Graphics.Blit(full, small);
                var req = AsyncGPUReadback.Request(small, 0, TextureFormat.RGBA32);
                req.WaitForCompletion();
                if (req.hasError) continue;
                last = req.GetData<byte>().ToArray();
                while (slots < due) { pipe.Write(last, 0, last.Length); slots++; }
                times.Add(Math.Round(t, 3)); lids.Add(Math.Round(lower.DevLid, 3)); vts.Add(Math.Round(lower.DevVideoTime, 3)); cuts.Add(lower.CurrentCut ?? "");
            }
            recording = false;
            if (lower.Film != null)     // 12/16 필름: 녹화 중 딸깍 · 시작 · 끝 시각 (녹화 시작 기준 초)
            {
                var fe = new JArray();
                foreach (var (ft, what) in lower.Film.DevEvents) { double r = ft - t0; if (r >= -0.05 && r <= seconds + 0.1) fe.Add(new JObject { ["t"] = Math.Round(r, 3), ["what"] = what }); }
                ev["film"] = fe; ev["film_on"] = lower.Film.On;
            }
            try { pipe.Flush(); pipe.Close(); ff.WaitForExit(30000); } catch (Exception e) { Debug.LogError(e); }
            full.Release(); small.Release(); Destroy(full); Destroy(small);
            ev["mp4"] = name + ".mp4"; ev["frames"] = slots; ev["captured"] = times.Count;
            ev["t"] = times; ev["lid"] = lids; ev["video_t"] = vts; ev["cut"] = cuts;
        }

        static string FfmpegPath()
        {
            string env = Environment.GetEnvironmentVariable("FFMPEG");
            if (!string.IsNullOrEmpty(env)) return env;
            var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WinGet", "Packages");
            if (Directory.Exists(root))
            {
                var hit = Directory.GetFiles(root, "ffmpeg.exe", SearchOption.AllDirectories).FirstOrDefault();
                if (hit != null) return hit;
            }
            return "ffmpeg";
        }

        // ── 손으로 쓰는 판 ──
        bool recording;
        void OnGUI()
        {
            if (recording) return;
            var r = new Rect(8, 8, 330, 132);
            GUI.Box(r, "점검 모드 (FlowTestMode)");
            GUI.Label(new Rect(16, 30, 40, 20), "컷"); uiCut = GUI.TextField(new Rect(56, 30, 90, 20), uiCut);
            GUI.Label(new Rect(152, 30, 40, 20), "초"); uiFrom = GUI.TextField(new Rect(180, 30, 50, 20), uiFrom);
            GUI.Label(new Rect(16, 54, 40, 20), "앞 컷"); uiPrev = GUI.TextField(new Rect(56, 54, 90, 20), uiPrev);
            GUI.enabled = !busy && lower != null;
            if (GUI.Button(new Rect(16, 80, 70, 22), "재생")) StartCoroutine(Manual(false, false));
            if (GUI.Button(new Rect(92, 80, 70, 22), "이음새")) StartCoroutine(Manual(true, false));
            if (GUI.Button(new Rect(168, 80, 80, 22), "이음새+녹화")) StartCoroutine(Manual(true, true));
            if (GUI.Button(new Rect(254, 80, 70, 22), "녹화 5초")) StartCoroutine(RecNow());
            GUI.enabled = true;
            GUI.Label(new Rect(16, 108, 310, 22), status);
        }

        IEnumerator RecNow()
        {
            busy = true; var ev = new JObject();
            string n = "manual_" + DateTime.Now.ToString("HHmmss");
            status = "녹화 중 " + n; yield return Record(n, 5f, ev); status = "저장: clips/" + n + ".mp4"; busy = false;
        }

        IEnumerator Manual(bool seam, bool rec)
        {
            busy = true;
            double.TryParse(uiFrom, out double from);
            var s = seam && uiPrev.Length > 0
                ? new JObject { ["kind"] = "seam", ["prev"] = uiPrev.Trim(), ["next"] = uiCut.Trim(), ["lead"] = 2.0, ["rec"] = 5.0, ["name"] = $"manual_{uiPrev.Trim()}_{uiCut.Trim()}" }
                : new JObject { ["kind"] = "cut", ["cut"] = uiCut.Trim(), ["from"] = from, ["rec"] = 5.0, ["name"] = $"manual_{uiCut.Trim()}_{from:0.#}" };
            if (!rec)
            {
                lower.StopAllCoroutines(); lower.Clear(); lower.SetDim(false);
                var cuts = s["kind"].ToString() == "seam" ? new List<string> { uiPrev.Trim(), uiCut.Trim() } : new List<string> { uiCut.Trim() };
                StartCoroutine(PlayList(cuts));
                for (float w = 0; lower.DevVideoCut != cuts[0] && w < 8f; w += Time.unscaledDeltaTime) yield return null;
                lower.DevSeek(seam ? -2.0 : from);
                status = "재생: " + string.Join(" > ", cuts);
            }
            else { yield return Step(s, new JObject()); status = "저장: clips/" + s["name"] + ".mp4"; }
            busy = false;
        }
    }

    static class FlowTestMenu
    {
        [UnityEditor.MenuItem("ADHD/점검 모드/켜기 (FlowFinal 플레이 때)")]
        static void On() { UnityEditor.EditorPrefs.SetBool(FlowTestMode.KeyOn, true); Debug.Log("[FlowTestMode] 켬: 다음 FlowFinal 플레이부터 점검 모드"); }
        [UnityEditor.MenuItem("ADHD/점검 모드/끄기")]
        static void Off() { UnityEditor.EditorPrefs.SetBool(FlowTestMode.KeyOn, false); Debug.Log("[FlowTestMode] 끔"); }
        [UnityEditor.MenuItem("ADHD/점검 모드/켜기 (FlowFinal 플레이 때)", true)]
        static bool OnCheck() { UnityEditor.Menu.SetChecked("ADHD/점검 모드/켜기 (FlowFinal 플레이 때)", UnityEditor.EditorPrefs.GetBool(FlowTestMode.KeyOn, false)); return true; }
    }
}
#endif
