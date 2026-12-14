#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using FlowFinalOriginal;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace ADHD.Flow
{
    /// 검토 페이지용 녹화 (12/15). Art/Review/review/rec/_job.json이 있을 때만 FlowFinal 플레이 모드에서 켜짐.
    /// 위+아래 화면 전체를 실제 시간 15fps로 ffmpeg에 넘겨 경로 하나를 통째로 녹화하고, 컷이 시작한 초를 json에 적음.
    /// 고르기는 원본 데모(CompanionDemoTick)와 같은 방식(시선 대신 포인터 위치)으로, 정한 마트 단어 · 캠핑 생각을 바라봄.
    /// 자르기 · 페이지 연결은 Tools/review_rec.py.
    [DefaultExecutionOrder(-100)]
    public sealed class ReviewRecorder : MonoBehaviour
    {
        const string Scene = "Assets/_Project/Scenes/FlowFinal.unity";
        const int Fps = 15;
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Art", "Review", "review", "rec"));
        static string JobPath => Path.Combine(Dir, "_job.json");

        [Serializable] class Job { public string name; public int m; public int c; public string ffmpeg; public float maxSeconds = 900; }
        [Serializable] class Ev { public float t; public string kind; public string v; }
        [Serializable] class Rec { public string name; public int m; public int c; public int width; public int height; public float seconds; public string status; public List<Ev> events = new(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (!File.Exists(JobPath) || SceneManager.GetActiveScene().path != Scene) return;
            // 시선 보정 씬으로 가지 않고 마우스(=외부 포인터) 모드로 시작
            typeof(FlowFinalOriginal.ExhibitionCalibration).GetField("skippedScene", BindingFlags.NonPublic | BindingFlags.Static)?.SetValue(null, Scene);
            var go = new GameObject("Review Recorder");
            DontDestroyOnLoad(go);
            go.AddComponent<ReviewRecorder>();
        }

        Job job; Rec rec; FlowFinalOriginal.OriginalMediaArtFlow flow; LowerScreen lower;
        Process ff; Stream pipe; RenderTexture full, small; int w, h;
        double t0; long slots; bool stopping; string lastPhase; byte[] last;
        static readonly MethodInfo Drifting = typeof(FlowFinalOriginal.UpperProjectionParticles).GetMethod("DriftingBounds", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly FieldInfo CampField = typeof(FlowFinalOriginal.UpperProjectionParticles).GetField("campChapter", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly MethodInfo MainPos = typeof(FlowFinalOriginal.CampChapter).GetMethod("MainPosition", BindingFlags.NonPublic | BindingFlags.Instance);

        IEnumerator Start()
        {
            job = JsonUtility.FromJson<Job>(File.ReadAllText(JobPath));
            rec = new Rec { name = job.name, m = job.m, c = job.c, status = "recording" };
            while (!(flow = FindAnyObjectByType<FlowFinalOriginal.OriginalMediaArtFlow>())) yield return null;
            lower = FindAnyObjectByType<LowerScreen>();
            flow.AutoPilot = false;
            lower.CutStarted += c => Note("cut", c);
            lower.CutEnded += c => Note("cutEnd", c);
            Application.runInBackground = true;
            h = 1080; w = Mathf.RoundToInt(1080f * Screen.width / Screen.height / 2f) * 2;
            full = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
            small = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
            rec.width = w; rec.height = h;
            Directory.CreateDirectory(Path.Combine(Dir, "routes"));
            string outMp4 = Path.Combine(Dir, "routes", job.name + ".part.mp4");
            ff = Process.Start(new ProcessStartInfo(job.ffmpeg,
                $"-y -loglevel error -f rawvideo -pix_fmt rgba -s {w}x{h} -r {Fps} -i - -vf vflip -c:v libx264 -preset ultrafast -crf 20 -pix_fmt yuv420p \"{outMp4}\"")
            { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true });
            pipe = ff.StandardInput.BaseStream;
            t0 = Time.realtimeSinceStartupAsDouble;
            Note("start", $"{Screen.width}x{Screen.height}");
            StartCoroutine(Capture());
        }

        float Now => (float)(Time.realtimeSinceStartupAsDouble - t0);
        void Note(string kind, string v) { if (rec != null && !stopping) rec.events.Add(new Ev { t = Now, kind = kind, v = v }); }

        void Update()
        {
            if (flow == null || stopping) return;
            if (flow.Phase != lastPhase) { lastPhase = flow.Phase; Note("phase", lastPhase); if (lastPhase == "diary") StartCoroutine(StopAfter(20f)); }
            if (Now > job.maxSeconds) { rec.status = "timeout"; Finish(); return; }
            var art = flow.Artwork;
            if (art == null) return;
            var survey = art.GetComponent<MarketThoughtChat>();
            if (survey != null && !survey.CompanionSurveyDone)
            {
                if (Time.frameCount % 20 == 0) survey.CompanionSubmitExample();
                return;
            }
            art.CompanionDemoTick();   // 원본 데모: 오프닝 · 퍼즐 등은 그대로
            var camp = CampField.GetValue(art) as FlowFinalOriginal.CampChapter;
            if (camp != null)
            {
                if (camp.IsChoosing)
                {
                    var at = (Vector2)MainPos.Invoke(camp, new object[] { job.c });
                    camp.SetExternalPointer(new Vector2(at.x, 1 - at.y), true);
                }
            }
            else if (art.CompanionMarketChoiceReady)
            {
                int word = job.m == 8 ? 13 : job.m;
                var b = (Bounds)Drifting.Invoke(art, new object[] { word });
                Vector3 uv = art.CompanionCamera.WorldToViewportPoint(art.transform.TransformPoint(b.center));
                art.SetExternalPointer(uv, true);
            }
        }

        IEnumerator StopAfter(float s) { yield return new WaitForSecondsRealtime(s); rec.status = "done"; Finish(); }

        IEnumerator Capture()
        {
            var eof = new WaitForEndOfFrame();
            while (!stopping)
            {
                yield return eof;
                if (stopping) break;
                double t = Time.realtimeSinceStartupAsDouble - t0;
                long due = (long)(t * Fps) + 1;
                if (due <= slots) continue;
                ScreenCapture.CaptureScreenshotIntoRenderTexture(full);
                Graphics.Blit(full, small);
                var req = AsyncGPUReadback.Request(small, 0, TextureFormat.RGBA32);
                req.WaitForCompletion();
                if (req.hasError) continue;
                last = req.GetData<byte>().ToArray();
                // 느린 프레임이면 같은 그림을 반복해 실제 시간을 맞춤
                while (slots < due) { pipe.Write(last, 0, last.Length); slots++; }
            }
        }

        void Finish()
        {
            if (stopping) return;
            rec.seconds = Now;
            stopping = true;
            try { if (pipe != null) { pipe.Flush(); pipe.Close(); ff.WaitForExit(60000); } } catch (Exception e) { Debug.LogError(e); }
            string part = Path.Combine(Dir, "routes", job.name + ".part.mp4"), mp4 = Path.Combine(Dir, "routes", job.name + ".mp4");
            if (rec.status == "done") { if (File.Exists(mp4)) File.Delete(mp4); File.Move(part, mp4); }
            if (flow != null) rec.events.Add(new Ev { t = rec.seconds, kind = "log", v = string.Join(" | ", flow.Log) });
            File.WriteAllText(Path.Combine(Dir, "routes", job.name + ".json"), JsonUtility.ToJson(rec, true), Encoding.UTF8);
            File.Delete(JobPath);
            Debug.Log($"[ReviewRecorder] {job.name} {rec.status} {rec.seconds:F0}s");
        }

        void OnDestroy()
        {
            if (!stopping && rec != null) { rec.status = "aborted"; Finish(); }
            if (full) full.Release(); if (small) small.Release();
        }
    }
}
#endif
