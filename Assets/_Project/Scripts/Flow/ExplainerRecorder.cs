#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using FlowFinalOriginal;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using Debug = UnityEngine.Debug;

namespace ADHD.Flow
{
    /// 작품 설명 영상용 녹화 (12/19, 에디터 전용 — 빌드에는 들어가지 않음).
    /// D:/Projects/ADHD/explainer/raw/_job.json이 있을 때만 FlowFinal 플레이 모드에서 켜짐. 없으면 아무 일도 하지 않음.
    /// Time.captureFramerate로 프레임 하나하나를 그려 ffmpeg에 넘기므로 PC가 느려도 끊기지 않음 (소리는 끔).
    /// 포인터는 시선 대신 외부 포인터(SetExternalPointer)로 넣고, 사람 시선처럼 옮겨 다니다 정한 생각 위에 머묾.
    /// 프레임마다 포인터 · 응시 진행 · 생각 위치를 json으로 남김 (영상 위에 그래픽을 얹는 용도).
    [DefaultExecutionOrder(-100)]
    public sealed class ExplainerRecorder : MonoBehaviour
    {
        const string Scene = "Assets/_Project/Scenes/FlowFinal.unity";
        const string JobPath = "D:/Projects/ADHD/explainer/raw/_job.json";

        [Serializable]
        class Job
        {
            public string name = "run", ffmpeg = "ffmpeg", outDir = "D:/Projects/ADHD/explainer/raw/program";
            public int fps = 30, crf = 14, height = 0;      // height 0 = 원본 크기
            public string preset = "veryfast";
            public int[] survey = { 5, 1, 1 };               // 풍경 · 움직임 · 머물 곳
            public int martWord = 0; public string martTail = "m_plenty";
            public int campMain = 1; public string campTail = "c_asmr";
            public float maxSeconds = 900, stopAfterEnd = 8, stopAt = 0;
            public string stopPhase = ""; public float stopPhaseAfter = 0;
            public int glances = 2; public int seed = 7;
            public bool exitPlay = true, flip = false, pace = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (!File.Exists(JobPath) || SceneManager.GetActiveScene().path != Scene) return;
            typeof(FlowFinalOriginal.ExhibitionCalibration).GetField("skippedScene", BindingFlags.NonPublic | BindingFlags.Static)?.SetValue(null, Scene);
            var go = new GameObject("Explainer Recorder");
            DontDestroyOnLoad(go);
            go.AddComponent<ExplainerRecorder>();
        }

        const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        static readonly Type ArtT = typeof(FlowFinalOriginal.UpperProjectionParticles), CampT = typeof(FlowFinalOriginal.CampChapter);
        static T Get<T>(object o, string field) { var f = o.GetType().GetField(field, BF); return f == null ? default : (T)f.GetValue(o); }
        static object GetO(object o, string field) => o.GetType().GetField(field, BF)?.GetValue(o);
        static readonly MethodInfo Drifting = ArtT.GetMethod("DriftingBounds", BF), Reading = ArtT.GetMethod("ReadingProgress", BF),
            MainPos = CampT.GetMethod("MainPosition", BF), CampLinks = CampT.GetMethod("Links", BF);
        static readonly PropertyInfo PlaybackNowP = ArtT.GetProperty("PlaybackNow", BF);

        Job job; FlowFinalOriginal.OriginalMediaArtFlow flow; LowerScreen lower; VideoPlayer video;
        Process ff; Stream pipe; RenderTexture full, small; int w, h;
        System.Collections.Concurrent.BlockingCollection<byte[]> queue; System.Collections.Concurrent.ConcurrentBag<byte[]> pool = new(); System.Threading.Thread writer;
        Stopwatch clock; double worst; int late; int vsyncWas, targetWas;
        long frames; bool stopping; string lastPhase, lastBeat, lastStage; float endAt = -1, phaseStopAt = -1;
        StringBuilder samples = new(), events = new(); StreamWriter log; float nextLog;
        System.Random rng;

        float T => frames / (float)job.fps;     // 영상 기준 초

        IEnumerator Start()
        {
            job = JsonUtility.FromJson<Job>(File.ReadAllText(JobPath));
            rng = new System.Random(job.seed);
            Directory.CreateDirectory(job.outDir);
            log = new StreamWriter(Path.Combine(job.outDir, job.name + ".log"), false, new UTF8Encoding(false)) { AutoFlush = true };
            Application.runInBackground = true;
            AudioListener.volume = 0f;
            Time.captureFramerate = job.fps;
            while (!(flow = FindAnyObjectByType<FlowFinalOriginal.OriginalMediaArtFlow>())) yield return null;
            lower = FindAnyObjectByType<LowerScreen>();
            flow.AutoPilot = false;
            lower.CutStarted += c => Note("cut", c);
            lower.CutEnded += c => Note("cutEnd", c);
            int sw = Screen.width, sh = Screen.height;
            h = job.height > 0 ? job.height / 2 * 2 : sh; w = job.height > 0 ? Mathf.RoundToInt((float)h * sw / sh / 2f) * 2 : sw;
            full = new RenderTexture(sw, sh, 0, RenderTextureFormat.ARGB32);
            if (w != sw || h != sh) small = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
            string part = Path.Combine(job.outDir, job.name + ".part.mp4");
            ff = Process.Start(new ProcessStartInfo(job.ffmpeg,
                $"-y -loglevel error -f rawvideo -pix_fmt rgba -s {w}x{h} -r {job.fps} -i - " +
                $"-vf \"{(job.flip ? "vflip," : "")}scale=in_range=pc:out_range=tv:out_color_matrix=bt709\" " + "-colorspace bt709 -color_primaries bt709 -color_trc bt709 " +
                $"-c:v libx264 -preset {job.preset} -crf {job.crf} -g {job.fps} -pix_fmt yuv420p -movflags +faststart \"{part}\"")
            { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true });
            pipe = ff.StandardInput.BaseStream;
            queue = new System.Collections.Concurrent.BlockingCollection<byte[]>(12);
            writer = new System.Threading.Thread(() =>
            {
                try { foreach (var b in queue.GetConsumingEnumerable()) { pipe.Write(b, 0, b.Length); pool.Add(b); } }
                catch (Exception e) { Debug.LogError("[ExplainerRecorder] writer " + e.Message); }
            }) { IsBackground = true };
            writer.Start();
            // 녹화 동안만: TouchDesigner로 보내는 Spout 복사를 끄고, 게임 창만 그리게 함 (프레임 시간을 줄임)
            foreach (var s in FindObjectsByType<Klak.Spout.SpoutSender>(FindObjectsSortMode.None)) s.enabled = false;
            try { GameView().maximized = true; } catch (Exception e) { Debug.LogWarning(e.Message); }
            vsyncWas = QualitySettings.vSyncCount; targetWas = Application.targetFrameRate;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            clock = Stopwatch.StartNew();
            Note("start", $"{sw}x{sh} -> {w}x{h}");
            StartCoroutine(Capture());
        }

        static UnityEditor.EditorWindow GameView() => UnityEditor.EditorWindow.GetWindow(typeof(UnityEditor.EditorWindow).Assembly.GetType("UnityEditor.GameView"), false, null, false);
        static string Esc(string s) => (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ").Replace("\r", "");
        static string F(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);
        void Note(string kind, string v, string extra = null)
        {
            if (stopping || job == null) return;
            if (events.Length > 0) events.Append(",\n");
            events.Append($"{{\"t\":{F(T)},\"kind\":\"{kind}\",\"v\":\"{Esc(v)}\"{(extra == null ? "" : "," + extra)}}}");
        }

        // ── 화면 좌표 (0~1, 왼쪽 아래가 0) ↔ 작품이 쓰는 좌표 ─────────────────────────────
        // 벽 전체를 쓰는 장면(UsesWallPointer)은 화면 전체 비율, 그 밖은 위 화면 카메라의 뷰포트
        FlowFinalOriginal.UpperProjectionParticles art;
        Rect CamRect => art && art.CompanionCamera ? art.CompanionCamera.rect : new Rect(0, .5f, 1, .5f);
        bool Wall => art && art.UsesWallPointer;
        Vector2 ToScreen(Vector2 s) { if (Wall) return s; var r = CamRect; return new Vector2(r.x + s.x * r.width, r.y + s.y * r.height); }
        Vector2 FromScreen(Vector2 p) { if (Wall) return p; var r = CamRect; return new Vector2((p.x - r.x) / r.width, (p.y - r.y) / r.height); }
        Vector2 DownToScreen(Vector2 d) => ToScreen(new Vector2(d.x, 1 - d.y));     // 위가 0인 좌표(꼬리 · 캠핑)

        Rect FilmRect()      // 아래 영상이 화면에서 차지하는 자리 (0~1, 왼쪽 아래 기준)
        {
            if (!lower || !lower.LandTarget) return new Rect(.25f, .1f, .5f, .35f);
            var frame = (RectTransform)lower.LandTarget.parent;
            var canvas = frame.GetComponentInParent<Canvas>().rootCanvas;
            var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var c = new Vector3[4]; frame.GetWorldCorners(c);
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, c[0]), b = RectTransformUtility.WorldToScreenPoint(cam, c[2]);
            return Rect.MinMaxRect(a.x / Screen.width, a.y / Screen.height, b.x / Screen.width, b.y / Screen.height);
        }

        // ── 시선 흉내 ───────────────────────────────────────────────────────────────────
        Vector2 gaze = new(.5f, .75f), from = new(.5f, .75f), goal = new(.5f, .75f); float moveAt, moveDur = .3f;
        void LookAt(Vector2 p)
        {
            if ((p - goal).magnitude > .03f) { from = gaze; moveAt = T; moveDur = Mathf.Lerp(.16f, .40f, Mathf.Clamp01((p - gaze).magnitude / .7f)); }
            goal = p;
        }
        void MoveGaze()
        {
            float u = Mathf.Clamp01((T - moveAt) / moveDur);
            float s = u * u * u * (u * (6f * u - 15f) + 10f);
            Vector2 p = Vector2.LerpUnclamped(from, goal, s);
            float a = .0035f;      // 멈춰 있을 때의 잔떨림
            p += new Vector2((Mathf.PerlinNoise(T * 1.7f, 3.1f) - .5f) * 2f * a, (Mathf.PerlinNoise(9.2f, T * 1.9f) - .5f) * 2f * a * Screen.width / Screen.height);
            gaze = p;
        }

        // 둘러보기: 영상이나 빈 화면을 볼 때 0.9~2.2초씩 머무는 점
        Vector2 wanderPoint; float wanderUntil = -1; string wanderZone;
        Vector2 Wander(string zone, Rect area)
        {
            if (zone != wanderZone || T >= wanderUntil)
            {
                wanderZone = zone;
                wanderPoint = new Vector2(Mathf.Lerp(area.xMin, area.xMax, (float)rng.NextDouble()), Mathf.Lerp(area.yMin, area.yMax, (float)rng.NextDouble()));
                wanderUntil = T + Mathf.Lerp(.9f, 2.2f, (float)rng.NextDouble());
            }
            return wanderPoint;
        }
        Rect Inner(Rect r, float mx, float my) => Rect.MinMaxRect(r.xMin + r.width * mx, r.yMin + r.height * my, r.xMax - r.width * mx, r.yMax - r.height * my);

        // 고르는 장면: 잠깐 멈칫 → 이미 떠오른 다른 생각 한두 개를 훑어봄 → 정한 생각이 다 떠오르면 그 위에 머묾
        string planKey; int planLook = -1, planLeft; float planUntil; bool planOnChosen;
        int PlanTarget(string key, int chosen, List<int> readableOthers, bool chosenReadable)
        {
            if (key != planKey)
            {
                planKey = key; planLook = -1; planUntil = T + .55f + .3f * (float)rng.NextDouble(); planLeft = job.glances; planOnChosen = false;
            }
            if (planOnChosen) return chosen;
            if (T < planUntil) return planLook;
            if (chosenReadable && planLeft <= 0) { planOnChosen = true; Note("commit", key); return chosen; }
            readableOthers.Remove(planLook);
            if (readableOthers.Count > 0)
            {
                planLook = readableOthers[rng.Next(readableOthers.Count)];
                planUntil = T + Mathf.Lerp(.6f, 1.05f, (float)rng.NextDouble());
                if (planLeft > 0) planLeft--;
                return planLook;
            }
            if (chosenReadable) { planOnChosen = true; Note("commit", key); return chosen; }
            planLook = -1; planUntil = T + .3f;
            return -1;
        }
        static readonly MethodInfo MartReadable = ArtT.GetMethod("MarketReadable", BF), CampChoiceAt = CampT.GetMethod("ChoiceAt", BF);
        int logSeen;

        readonly List<(string id, string text, Vector2 at, Vector2 size)> targets = new();
        string focusId = ""; float progress; string zoneNow = "upper";

        void Update()
        {
            if (flow == null || stopping || pipe == null || clock == null) return;
            art = flow.Artwork;
            if (flow.Phase != lastPhase)
            {
                lastPhase = flow.Phase; Note("phase", lastPhase);
                if (job.stopPhase != "" && lastPhase == job.stopPhase) phaseStopAt = T + job.stopPhaseAfter;
            }
            if (flow.EndWaiting && endAt < 0) { endAt = T + job.stopAfterEnd; Note("end", ""); }
            if ((endAt >= 0 && T >= endAt) || (phaseStopAt >= 0 && T >= phaseStopAt) || (job.stopAt > 0 && T >= job.stopAt)) { Finish("done"); return; }
            if (T > job.maxSeconds) { Finish("timeout"); return; }
            if (art == null) return;
            if (video == null && lower) { video = lower.GetComponent<VideoPlayer>(); if (video) { video.timeUpdateMode = VideoTimeUpdateMode.GameTime; } }
            LockClocks();
            string beat = art.CurrentNavigationBeat.ToString();
            if (beat != lastBeat) { lastBeat = beat; Note("beat", beat); }
            try { Drive(); } catch (Exception e) { if (T >= nextLog) log.WriteLine("DRIVE ERROR " + e); }
            MoveGaze();
            Vector2 s = FromScreen(gaze);
            art.SetExternalPointer(s, true);
            Rect film = FilmRect();
            bool onFilm = zoneNow == "film" && film.Contains(gaze);
            flow.SetLowerGaze(onFilm ? new Vector2((gaze.x - film.xMin) / film.width, (gaze.y - film.yMin) / film.height) : default, onFilm);
            Sample(film);
            if (T >= nextLog)
            {
                nextLog = T + 1f;
                log.WriteLine($"{T:F2} phase={flow.Phase} beat={beat} stage={lastStage} wall={Wall} cam={CamRect} gaze={gaze} zone={zoneNow} focus={focusId} prog={progress:F2} cut={lower.CurrentCut} video={(video && video.isPrepared ? video.time.ToString("F2") : "-")} real={clock.Elapsed.TotalSeconds:F2} drift={clock.Elapsed.TotalSeconds - T:F2} worst={worst * 1000:F0}ms late={late} q={queue.Count}");
                worst = 0; late = 0;
            }
        }

        // 위 화면의 큰 시간표(PlaybackNow · 캠핑의 PlaybackTime)는 실제 시계(Time.unscaledTime)로 가서, 프레임을 그리는 데 오래 걸리면 영상보다 앞서 감.
        // 작품이 원래 갖고 있는 '멈춘 시간 빼기' 값(playbackOffset · pausedTime)을 매 프레임 맞춰, 영상 한 프레임에 정확히 1/fps초씩만 가게 함
        static readonly FieldInfo ArtOffset = ArtT.GetField("playbackOffset", BF), ArtPause = ArtT.GetField("calibrationPauseAt", BF),
            CampPaused = CampT.GetField("pausedTime", BF), CampPause = CampT.GetField("calibrationPauseAt", BF);
        static readonly PropertyInfo CampTime = CampT.GetProperty("PlaybackTime", BF);
        object clockArt, clockCamp; float artBase, artT0, campBase, campT0, lastU = -1;
        void LockClocks()
        {
            float u = Time.unscaledTime;
            float extra = lastU > 0 ? Mathf.Max(0f, u - lastU - 1f / job.fps) : 0f;      // 처음 본 프레임이 오래 걸렸으면 그만큼 뺌
            lastU = u;
            if (!ReferenceEquals(clockArt, art)) { clockArt = art; artBase = (float)PlaybackNowP.GetValue(art) - extra; artT0 = T; }
            else if ((float)ArtPause.GetValue(art) < 0f) ArtOffset.SetValue(art, artBase + (T - artT0) - u);
            var camp = GetO(art, "campChapter") as FlowFinalOriginal.CampChapter;
            if (camp == null) { clockCamp = null; return; }
            if (!ReferenceEquals(clockCamp, camp)) { clockCamp = camp; campBase = (float)CampTime.GetValue(camp) - extra; campT0 = T; }
            else if ((float)CampPause.GetValue(camp) < 0f) CampPaused.SetValue(camp, u - (campBase + (T - campT0)));
        }

        void Drive()
        {
            targets.Clear(); focusId = ""; progress = 0; zoneNow = "upper";
            float now = (float)PlaybackNowP.GetValue(art);
            Rect film = FilmRect();
            var camp = GetO(art, "campChapter") as FlowFinalOriginal.CampChapter;
            var puzzle = GetO(art, "campPuzzle") as FlowFinalOriginal.CampThoughtPuzzle;
            bool filmOn = lower && lower.IsVideo && !lower.IsHolding;
            string stage;

            if (camp != null)
            {
                int tail = FlowFinalOriginal.OriginalMediaArtFlow.CampIndex(job.campTail);
                if (camp.IsChoosing)
                {
                    var preview = GetO(camp, "preview") as FlowFinalOriginal.ThoughtFringe.Preview;
                    int main = camp.NavigationMain;
                    if (preview != null && preview.Active != null && main == job.campMain)
                    {
                        stage = "camp/tail";
                        var fringe = preview.Active; int[] links = (int[])CampLinks.Invoke(camp, new object[] { main });
                        int row = Array.IndexOf(links, tail);
                        if (row < 0) row = 0;
                        var others = new List<int>(); float age = (float)CampTime.GetValue(camp) - preview.Since;
                        for (int i = 0; i < fringe.Count; i++)
                        {
                            Rect b = fringe.BoundsAt(i);
                            targets.Add(("c_tail_" + i, CampThoughts.TailWords(main, links[i]), DownToScreen(b.center), SizeToScreen(b.size)));
                            if (i != row && fringe.Arrival(i, age) >= 1) others.Add(i);
                        }
                        int pick = PlanTarget(stage, row, others, fringe.Arrival(row, age) >= 1);
                        if (pick >= 0) LookAt(DownToScreen(fringe.CenterAt(pick))); else LookAt(Wander("arrive", new Rect(.42f, .42f, .16f, .16f)));
                        if (camp.TailFocus(out int fr, out float held)) { focusId = "c_tail_" + fr; progress = Mathf.Clamp01(held / FlowFinalOriginal.ThoughtFringe.TailDwell); }
                    }
                    else
                    {
                        stage = "camp/main";
                        var others = new List<int>(); bool wantReadable = false;
                        for (int i = 0; i < CampThoughts.Main.Length; i++)
                        {
                            Vector2 at = (Vector2)MainPos.Invoke(camp, new object[] { i });
                            targets.Add(("c_main_" + i, CampThoughts.Main[i].Words, DownToScreen(at), Vector2.zero));
                            bool readable = (int)CampChoiceAt.Invoke(camp, new object[] { at, false }) == i;
                            if (i == job.campMain) wantReadable = readable; else if (readable) others.Add(i);
                        }
                        int pick = PlanTarget(stage, job.campMain, others, wantReadable);
                        if (pick >= 0) LookAt(DownToScreen((Vector2)MainPos.Invoke(camp, new object[] { pick }))); else LookAt(Wander("arrive", new Rect(.3f, .35f, .4f, .3f)));
                        int focus = Get<int>(camp, "focus");
                        if (focus >= 0) { focusId = "c_main_" + focus; progress = Mathf.Clamp01(Get<float>(camp, "focusAge") / camp.ChoiceDwellSeconds); }
                    }
                }
                else { stage = filmOn ? "camp/film" : "camp/upper"; Idle(filmOn, film); }
            }
            else if (puzzle != null)
            {
                stage = "puzzle";
                LookAt(DownToScreen(puzzle.DemoPoint));
            }
            else if (Get<float>(art, "openingActivatedAt") < 0)
            {
                var survey = GetO(art, "openingSurvey") as FlowFinalOriginal.MindSpaceSurvey;
                bool waiting = Get<bool>(art, "openingWaiting") && now >= Get<float>(art, "nextOpeningPageAt");
                if (survey != null && waiting && !survey.Completed)
                {
                    stage = "survey/" + survey.Stage;
                    int want = Mathf.Clamp(job.survey[Mathf.Min(survey.Stage, job.survey.Length - 1)], 0, survey.Count - 1);
                    var others = new List<int>();
                    for (int i = 0; i < survey.Count; i++)
                    {
                        targets.Add(("q" + survey.Stage + "_" + i, survey.Options[i], ToScreen(survey.Center(i)), Vector2.zero));
                        if (i != want) others.Add(i);
                    }
                    int pick = PlanTarget(stage, want, others, true);
                    if (pick >= 0) LookAt(ToScreen(survey.Center(pick)));
                    if (art.SurveyFocus(out int option, out float t01)) { focusId = "q" + survey.Stage + "_" + option; progress = t01; }
                }
                else { stage = "survey/wait"; LookAt(Wander("upperwait", new Rect(.38f, .62f, .24f, .16f))); }
            }
            else if (art.CompanionMarketChoiceReady)
            {
                var preview = GetO(art, "marketPreview") as FlowFinalOriginal.ThoughtFringe.Preview;
                var labels = GetO(art, "marketLabels") as string[][]; var ids = GetO(art, "marketTailIds") as string[][];
                if (preview != null && preview.Active != null)
                {
                    stage = "mart/tail";
                    var fringe = preview.Active; int word = preview.Word;
                    int row = Array.IndexOf(ids[word], job.martTail);
                    if (row < 0) row = 0;
                    var others = new List<int>(); float age = now - preview.Since;
                    for (int i = 0; i < fringe.Count; i++)
                    {
                        Rect b = fringe.BoundsAt(i);
                        targets.Add((ids[word][i], labels[word][i], DownToScreen(b.center), SizeToScreen(b.size)));
                        if (i != row && fringe.Arrival(i, age) >= 1) others.Add(i);
                    }
                    int pick = PlanTarget(stage, row, others, fringe.Arrival(row, age) >= 1);
                    if (pick >= 0) LookAt(DownToScreen(fringe.CenterAt(pick))); else LookAt(Wander("arrive", new Rect(.42f, .42f, .16f, .16f)));
                    if (art.MarketTailFocus(out int fr, out float held)) { focusId = ids[word][fr]; progress = Mathf.Clamp01(held / FlowFinalOriginal.ThoughtFringe.TailDwell); }
                }
                else if (art.PendingTailWord >= 0) { stage = "mart/approach-first"; Idle(true, film); }
                else
                {
                    stage = "mart/main";
                    var others = new List<int>(); bool wantReadable = false;
                    foreach (int i in new[] { 0, 1, 2, 3, 4, 5, 6, 7, 13 })
                    {
                        var b = (Bounds)Drifting.Invoke(art, new object[] { i });
                        if (b.size.sqrMagnitude <= 0) continue;
                        Vector2 at = MartPoint(b.center);
                        Vector2 lo = MartPoint(b.min), hi = MartPoint(b.max);
                        targets.Add(("m_main_" + i, art.CompanionMainText(i), at, new Vector2(Mathf.Abs(hi.x - lo.x), Mathf.Abs(hi.y - lo.y))));
                        bool readable = (bool)MartReadable.Invoke(art, new object[] { i });
                        if (i == job.martWord) wantReadable = readable; else if (readable) others.Add(i);
                    }
                    int pick = PlanTarget(stage, job.martWord, others, wantReadable);
                    if (pick >= 0) LookAt(MartPoint(((Bounds)Drifting.Invoke(art, new object[] { pick })).center)); else LookAt(Wander("arrive", new Rect(.3f, .35f, .4f, .3f)));
                    int dwell = Get<int>(art, "dwellWord");
                    if (dwell >= 0) { focusId = "m_main_" + dwell; progress = (float)Reading.Invoke(art, new object[] { now }); }
                }
            }
            else { stage = filmOn ? "film" : "upper"; Idle(filmOn, film); }

            if (stage != lastStage) { lastStage = stage; Note("stage", stage); if (!stage.Contains("/main") && !stage.Contains("/tail") && !stage.StartsWith("survey/")) planKey = null; }
            for (; logSeen < flow.Log.Count; logSeen++) Note("log", flow.Log[logSeen]);
        }

        Vector2 MartPoint(Vector3 local) => ToScreen((Vector2)art.CompanionCamera.WorldToViewportPoint(art.transform.TransformPoint(local)));
        Vector2 SizeToScreen(Vector2 size) { if (Wall) return size; var r = CamRect; return new Vector2(size.x * r.width, size.y * r.height); }
        void Idle(bool filmOn, Rect film)
        {
            if (filmOn) { zoneNow = "film"; LookAt(Wander("film", Inner(film, .22f, .25f))); }
            else LookAt(Wander("upper", new Rect(.3f, .6f, .4f, .2f)));
        }

        void Sample(Rect film)
        {
            if (samples.Length > 0) samples.Append(",\n");
            samples.Append($"{{\"t\":{F(T)},\"x\":{F(gaze.x)},\"y\":{F(1 - gaze.y)},\"zone\":\"{zoneNow}\",\"stage\":\"{lastStage}\",\"focus\":\"{Esc(focusId)}\",\"prog\":{F(progress)}," +
                $"\"film\":[{F(film.xMin)},{F(1 - film.yMax)},{F(film.width)},{F(film.height)}],\"cut\":\"{Esc(lower ? lower.CurrentCut : "")}\"");
            if (targets.Count > 0 && frames % 3 == 0)
            {
                samples.Append(",\"targets\":[");
                for (int i = 0; i < targets.Count; i++)
                {
                    var g = targets[i];
                    samples.Append($"{(i > 0 ? "," : "")}{{\"id\":\"{Esc(g.id)}\",\"text\":\"{Esc(g.text)}\",\"x\":{F(g.at.x)},\"y\":{F(1 - g.at.y)},\"w\":{F(g.size.x)},\"h\":{F(g.size.y)}}}");
                }
                samples.Append("]");
            }
            samples.Append("}");
        }

        IEnumerator Capture()
        {
            var eof = new WaitForEndOfFrame();
            int size = w * h * 4; double lastReal = 0;
            while (!stopping)
            {
                yield return eof;
                if (stopping) break;
                ScreenCapture.CaptureScreenshotIntoRenderTexture(full);
                RenderTexture src = full;
                if (small) { Graphics.Blit(full, small); src = small; }
                AsyncGPUReadback.Request(src, 0, TextureFormat.RGBA32, req =>
                {
                    if (queue == null || queue.IsAddingCompleted) return;
                    if (!pool.TryTake(out var b)) b = new byte[size];
                    if (req.hasError) Array.Clear(b, 0, size); else req.GetData<byte>().CopyTo(b);
                    queue.Add(b);
                });
                frames++;
                // 실제 시계(Time.unscaledTime — 위 화면이 씀)와 영상 시계가 같이 가도록, 프레임 n은 실제 n/fps초에 맞춤
                if (job.pace)
                {
                    double due = frames / (double)job.fps, real = clock.Elapsed.TotalSeconds;
                    if (real < due) { int ms = (int)((due - real) * 1000) - 1; if (ms > 0) System.Threading.Thread.Sleep(ms); while (clock.Elapsed.TotalSeconds < due) { } }
                    real = clock.Elapsed.TotalSeconds;
                    double frame = real - lastReal; lastReal = real;
                    if (frame > worst) worst = frame;
                    if (real - due > 0.004) late++;
                }
            }
        }

        void Finish(string status)
        {
            if (stopping) return;
            float seconds = T;
            Note("finish", status);
            stopping = true;
            try
            {
                AsyncGPUReadback.WaitAllRequests();
                queue.CompleteAdding(); writer.Join(120000);
                if (pipe != null) { pipe.Flush(); pipe.Close(); ff.WaitForExit(180000); }
            }
            catch (Exception e) { Debug.LogError(e); }
            QualitySettings.vSyncCount = vsyncWas; Application.targetFrameRate = targetWas;
            try { GameView().maximized = false; } catch (Exception) { }
            string part = Path.Combine(job.outDir, job.name + ".part.mp4"), mp4 = Path.Combine(job.outDir, job.name + ".mp4");
            if (File.Exists(mp4)) File.Delete(mp4);
            if (File.Exists(part)) File.Move(part, mp4);
            var sb = new StringBuilder();
            sb.Append($"{{\"name\":\"{Esc(job.name)}\",\"status\":\"{status}\",\"fps\":{job.fps},\"width\":{w},\"height\":{h},\"seconds\":{F(seconds)},\"frames\":{frames},\n");
            sb.Append($"\"choices\":{{\"survey\":[{string.Join(",", job.survey)}],\"martWord\":{job.martWord},\"martTail\":\"{job.martTail}\",\"campMain\":{job.campMain},\"campTail\":\"{job.campTail}\"}},\n");
            sb.Append($"\"log\":\"{Esc(flow ? string.Join(" | ", flow.Log) : "")}\",\n");
            sb.Append("\"events\":[\n").Append(events).Append("\n],\n\"samples\":[\n").Append(samples).Append("\n]}\n");
            File.WriteAllText(Path.Combine(job.outDir, job.name + ".json"), sb.ToString(), new UTF8Encoding(false));
            File.Delete(JobPath);
            log?.WriteLine($"FINISH {status} {seconds:F1}s frames={frames}"); log?.Dispose(); log = null;
            Time.captureFramerate = 0; AudioListener.volume = 1f;
            Debug.Log($"[ExplainerRecorder] {job.name} {status} {seconds:F0}s");
            if (job.exitPlay) UnityEditor.EditorApplication.isPlaying = false;
        }

        void OnDestroy()
        {
            if (!stopping && job != null && pipe != null && queue != null) Finish("aborted");
            Time.captureFramerate = 0;
            if (full) full.Release(); if (small) small.Release();
        }
    }
}
#endif
