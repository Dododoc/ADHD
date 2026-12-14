using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Local JPEG capture is scoped to explicit test sessions in the editor.
[InitializeOnLoad]
internal static class FlowLiveGazeProbe
{
    const string Request = "Library/FlowLiveGaze.request";
    const string Report = "Library/FlowLiveGaze.status";
    const string BaselineSession = "FlowFinal.LiveGaze.OriginalForPlay";
    const string FriendMenu = "Eye Tracking Development/시선 측정/친구 원본 9점 비교 (숫자키 8회 + 3회)";
    const string PlusMenu = "Eye Tracking Development/시선 측정/친구 원본 개선 비교 (9점 + 숫자키 8회 + 3회)";
    const string EyePairMenu = "Eye Tracking Development/시선 측정/눈 특징점 동시 비교 (9점 + 숫자키 8회 + 3회)";
    const string TransitionMenu = "Eye Tracking Development/시선 측정/원본 1초 + 전환 전후 3점 (8회 + 3회)";
    const string WithGlasses = "Eye Tracking Development/시선 측정/고개 움직임 검사/안경 착용 (고정점 3개)";
    const string NoGlasses = "Eye Tracking Development/시선 측정/고개 움직임 검사/안경 없이 (고정점 3개)";
    const string CompareMenu = "Eye Tracking Development/시선 측정/단어 8회와 후속 질문 3회";
    const string NativeMenu = "Eye Tracking Development/시선 측정/원본 해상도 얼굴 비교 (8회 + 3회)";
    const string NativeSession = "FlowFinal.LiveGaze.NativeFaceForPlay";
    const string PeakMenu = "Eye Tracking Development/시선 측정/특징점 정밀도 비교 (8회 + 3회)";
    const string CombinedMenu = "Eye Tracking Development/시선 측정/4번 원본 얼굴 + 특징점 정밀도 (숫자키 8회 + 3회)";
    const string ParticleMenu = "Eye Tracking Development/시선 측정/파티클 반응 미리보기 (숫자키 8회 + 3회)";
    const string AnchorMenu = "Eye Tracking Development/시선 측정/1초 기준 입자 비교 (숫자키 8회 + 3회)";
    const string VisitorMenu = "Eye Tracking Development/시선 측정/관람자 고정 비교 (회전고리 + 9점 + 8회 + 3회)";
    const string PeakSession = "FlowFinal.LiveGaze.PeakForPlay";
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly Type Art = typeof(UpperProjectionParticles);
    static readonly FieldInfo Wait = Art.GetField("openingWaiting", Flags);
    static readonly FieldInfo Opt = Art.GetField("openingOption", Flags);
    static readonly FieldInfo Hold = Art.GetField("openingHold", Flags);
    static readonly FieldInfo Survey = Art.GetField("openingSurvey", Flags);
    static readonly FieldInfo Block = Art.GetField("blockedOpeningOption", Flags);
    static readonly MethodInfo Eye = Art.GetMethod("CurrentOpeningEye", Flags);
    static readonly PropertyInfo Stage = Survey.FieldType.GetProperty("Stage", Flags);
    static UniGazeTracker tracker;
    static OriginalMediaArtFlow flow;
    static double next, emit, start, findAt;
    static int n, valid, inside, page = -1;
    static Vector2 sum, squares;
    static bool active, checkedOnce;
    static string archivePath;
    static StreamWriter visitorLog;
    static double handoffWait;
    static bool visitorTrial, visitorFallback;
    static System.Text.StringBuilder movement;
    // One subscription on the persistent tracker, including frames between the two scenes.
    static System.Text.StringBuilder transitionFrames;
    static UniGazeTracker transitionSource;
    static FlowSurveyValidation transitionSurvey;
    static void RecordTransition(UniGazeReply r)
    {
        if (transitionFrames == null || !transitionSource || !transitionSource.CalibrationFinished ||
            (transitionSurvey && !transitionSurvey.ReadingTransition)) return;
        if (transitionFrames.Length > 2097152) return;
        transitionFrames.Append("TR_FRAME ").Append(FlowSurveyValidation.FrameState(r)).Append('\n');
        if (transitionFrames.Length > 2097152) transitionFrames.Append("TR_TRUNCATED\n");
    }
    static void RecordTravel(double startAt, double paint, float progress, Vector2 from, Vector2 to)
    {
        if (movement == null || movement.Length > 512000) return;
        movement.Append(FormattableString.Invariant(
            $"PATH {startAt:F6} {paint:F6} {progress:F6} {from.x:F2} {from.y:F2} {to.x:F2} {to.y:F2}\n"));
    }
    static void RecordAngle(UniGazeReply r)
    {
        if (movement == null || movement.Length > 512000) return;
        string angles = r.inputPitchYaw != null && r.inputPitchYaw.Length == 2 ?
            FormattableString.Invariant($" {r.inputPitchYaw[0]:F7} {r.inputPitchYaw[1]:F7}") : "";
        movement.Append(FormattableString.Invariant(
            $"ANGLE {r.id} {r.sampleTime:F6} {r.ageAtRead:F5} {r.point+1} {r.reason}{angles}\n"));
        if (UniGazeUnityClient.FriendPlus)
            movement.Append("CAL_STATE ").Append(r.point+1).Append(' ')
                .Append(FlowSurveyValidation.FrameState(r)).Append('\n');
    }

    [MenuItem(CompareMenu, true)]
    static bool CanStartComparison() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

    [MenuItem(CompareMenu)]
    static void StartComparison() => StartWordTrial(false);
    [MenuItem(NativeMenu, true)]
    static bool CanStartNative() => CanStartComparison();
    [MenuItem(NativeMenu)]
    static void StartNative() => StartWordTrial(true);
    [MenuItem(PeakMenu, true)]
    static bool CanStartPeak() => CanStartComparison();
    [MenuItem(PeakMenu)]
    static void StartPeak() => StartWordTrial(false,true);
    [MenuItem(CombinedMenu, true)]
    static bool CanStartCombined() => CanStartComparison();
    [MenuItem(CombinedMenu)]
    static void StartCombined() => StartWordTrial(true, true);
    [MenuItem(ParticleMenu, true)]
    static bool CanPreviewParticles() => CanStartComparison();
    [MenuItem(ParticleMenu)]
    static void PreviewParticles() => StartWordTrial(true,true,true);
    [MenuItem(VisitorMenu, true)]
    static bool CanTestVisitor() => CanStartComparison();
    [MenuItem(VisitorMenu)]
    static void TestVisitor() => StartWordTrial(true,true,true,true);
    [MenuItem(AnchorMenu, true)]
    static bool CanTestAnchor() => CanStartComparison();
    [MenuItem(AnchorMenu)]
    static void TestAnchor() => StartWordTrial(true, true, true, anchor:true);
    [MenuItem(FriendMenu, true)]
    static bool CanTestFriend() => CanStartComparison();
    [MenuItem(FriendMenu)]
    static void TestFriend() => StartWordTrial(false, preview:true, friend:true);
    [MenuItem(PlusMenu, true)]
    static bool CanTestPlus() => CanStartComparison();
    [MenuItem(PlusMenu)]
    static void TestPlus() => StartWordTrial(false, preview:true, friend:true, plus:true);
    [MenuItem(EyePairMenu, true)]
    static bool CanTestEyePair() => CanStartComparison();
    [MenuItem(EyePairMenu)]
    static void TestEyePair() => StartWordTrial(false, preview:true, friend:true, plus:true, eyePair:true);
    [MenuItem(TransitionMenu, true)]
    static bool CanTestTransition() => CanStartComparison();
    [MenuItem(TransitionMenu)]
    static void TestTransition() => StartWordTrial(false, preview:true, friend:true, plus:true, transition:true);
    [MenuItem(WithGlasses, true)]
    [MenuItem(NoGlasses, true)]
    static bool CanMeasureHead() => CanStartComparison();
    [MenuItem(WithGlasses)]
    static void MeasureWithGlasses() => StartWordTrial(false, friend:true, plus:true, head:"glasses");
    [MenuItem(NoGlasses)]
    static void MeasureNoGlasses() => StartWordTrial(false, friend:true, plus:true, head:"bare");
    static void StartWordTrial(bool native, bool peaks=false, bool preview=false, bool visitor=false, bool anchor=false, bool friend=false, bool plus=false, string head="", bool eyePair=false, bool transition=false)
    {
        if (!CanStartComparison()) return;
        SessionState.SetBool(UniGazeTracker.FriendTrialKey, friend);
        SessionState.SetBool(UniGazeUnityClient.FriendPlusKey, friend && plus);
        SessionState.SetBool(UniGazeUnityClient.EyePairKey, eyePair && friend && plus && preview);
        SessionState.SetBool(FlowSurveyValidation.TransitionKey, transition && preview && friend && plus && !eyePair && !anchor && head.Length == 0);
        SessionState.SetString(FlowSurveyValidation.HeadSession, head);
        SessionState.SetBool(NativeSession, native);
        SessionState.SetBool(PeakSession, peaks);
        SessionState.SetBool(UniGazeTracker.VisitorTrialKey, visitor);
        SessionState.SetBool(UniGazeUnityClient.AnchorSession, anchor);
        SessionState.SetBool(FlowSurveyValidation.ParticleSession,preview);
        SessionState.SetBool(UniGazeTracker.WordComparisonSessionKey, true);
        try { ExhibitionCalibrationEditor.PlayDevelopment(false); }
        catch
        {
            SessionState.EraseBool(UniGazeTracker.FriendTrialKey);
            SessionState.EraseBool(UniGazeUnityClient.FriendPlusKey);
            SessionState.EraseBool(UniGazeUnityClient.EyePairKey);
            SessionState.EraseBool(FlowSurveyValidation.TransitionKey);
            SessionState.EraseString(FlowSurveyValidation.HeadSession);
            SessionState.EraseBool(UniGazeUnityClient.AnchorSession);
            SessionState.EraseBool(UniGazeTracker.VisitorTrialKey);
            SessionState.EraseBool(FlowSurveyValidation.ParticleSession);
            SessionState.EraseBool(NativeSession);
            SessionState.EraseBool(PeakSession);
            SessionState.EraseBool(UniGazeTracker.WordComparisonSessionKey);
            throw;
        }
    }

// This entry point belongs only to the editor. Do not start the numbered test driver.
    const string RunOnce = "Eye Tracking Development/FlowFinal 전체 시선 리허설 (9점 + 빛 3개 한 번)";
    const string RunPair = "Eye Tracking Development/FlowFinal 전체 시선 리허설 (9점 + 전환 전후 3점씩)";
    [MenuItem(RunPair, true)]
    static bool ReadyForPairedArt() => ReadyForArt();
    [MenuItem(RunPair, false, 4)]
    static void RunPairedArtwork() => LaunchArtwork(true);
    [MenuItem(RunOnce, true)]
    static bool ReadyForArt() => CanStartComparison() && !EditorApplication.isUpdating;
    [MenuItem(RunOnce, false, 5)]
    static void RunArtwork() => LaunchArtwork(false);
    static void LaunchArtwork(bool paired)
    {
        if (!ReadyForArt()) return;
        if (!Array.Exists(EditorBuildSettings.scenes,s => s.enabled && s.path == "Assets/_Project/Scenes/FlowFinal.unity"))
            throw new InvalidOperationException("FlowFinal 씬을 찾을 수 없습니다.");
        string path = "Library/FlowLiveGazeHistory/full-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff") + "Z.status";
        Directory.CreateDirectory(Path.GetDirectoryName(path));
                var checks = paired ? "transition pre/post | posture follow v2" : "post only";
        File.WriteAllText(path, $"FlowFinal | rehearsal | original 9pt | {checks} | upper pose bank | observed dwell | rolling 1s | no numeric answers\n");
        FlowFinalOriginal.FlowRehearsal.ClearPre();
        SessionState.SetBool(FlowFinalOriginal.FlowRehearsal.PairedKey,paired);
        SessionState.SetString(FlowFinalOriginal.FlowRehearsal.Key,path);
        try
        {
            SessionState.SetBool(BaselineSession,true);
            ExhibitionCalibrationEditor.SelectExhibitionResolution();
            TestTransition();
        }
        catch { Disarm(); throw; }
    }

    static void Disarm()
    {
        FlowFinalOriginal.FlowRehearsal.CloseReport();
        FlowFinalOriginal.FlowRehearsal.ClearPre();
        SessionState.EraseBool(FlowFinalOriginal.FlowRehearsal.PairedKey);
        FlowSurveyValidation.ReleaseLights();
        SessionState.EraseString(FlowFinalOriginal.FlowRehearsal.Key);
        SessionState.EraseBool(BaselineSession);
        SessionState.EraseBool(UniGazeTracker.WordComparisonSessionKey);
        SessionState.EraseBool(UniGazeTracker.FriendTrialKey);
        SessionState.EraseBool(UniGazeUnityClient.FriendPlusKey);
        SessionState.EraseBool(FlowSurveyValidation.TransitionKey);
        SessionState.EraseBool(UniGazeUnityClient.EyePairKey);
        SessionState.EraseString(FlowSurveyValidation.HeadSession);
        SessionState.EraseBool(UniGazeUnityClient.AnchorSession);
        SessionState.EraseBool(UniGazeTracker.VisitorTrialKey);
        SessionState.EraseBool(FlowSurveyValidation.ParticleSession);
        SessionState.EraseBool(NativeSession);
        SessionState.EraseBool(PeakSession);
        Application.logMessageReceived -= RehearsalLog;
    }
    static void RehearsalLog(string message,string stack,LogType type)
    {
        if (message.StartsWith("[FlowCalibrationTrial] ")) FlowFinalOriginal.FlowRehearsal.Note(message);
    }

    const string FramesMenu = "Eye Tracking Development/테스트 카메라 입력 저장 (이 PC)";
    [MenuItem(FramesMenu, false, 7)]
    static void SwitchFrames()
    {
        SessionState.SetBool(FlowTestFrames.OptOut,!SessionState.GetBool(FlowTestFrames.OptOut,false));
    }
    [MenuItem(FramesMenu, true)]
    static bool FramesEnabled()
    {
        Menu.SetChecked(FramesMenu,!SessionState.GetBool(FlowTestFrames.OptOut,false));
        return CanStartComparison();
    }
    static FlowLiveGazeProbe()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state==PlayModeStateChange.ExitingPlayMode || state==PlayModeStateChange.EnteredEditMode)
                FlowTestFrames.End();
            // Normal FlowFinal shares the paired gaze algorithm. Only a rehearsal
            // explicitly armed by LaunchArtwork has a report or camera recorder.
            if (FlowFinalOriginal.FlowRehearsal.Report.Length != 0)
            {
                if (state==PlayModeStateChange.EnteredPlayMode)
                    FlowTestFrames.Begin(FlowFinalOriginal.FlowRehearsal.Report);
                if (state==PlayModeStateChange.EnteredPlayMode)
                    Application.logMessageReceived += RehearsalLog;
                if (state==PlayModeStateChange.EnteredEditMode)
                {
                    FlowFinalOriginal.FlowRehearsal.Note("END");
                    Disarm();
                    if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="EyeTrackingDevelopment")
                        ExhibitionCalibrationEditor.SelectDevelopmentResolution();
                }
                return;
            }
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                // Direct Play can still be loading the calibration scene. Ignore
                // pending development requests even before the tracker is ready.
                var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
                if (FlowFinalOriginal.FlowRehearsal.Exhibition || scene == FlowFinalOriginal.FlowRehearsal.ArtworkScene ||
                    scene == ExhibitionCalibrationEditor.ScenePath) return;
            }
            bool requestedInMenu = SessionState.GetBool(UniGazeTracker.WordComparisonSessionKey, false);
            if (state == PlayModeStateChange.ExitingEditMode)
                SessionState.SetBool(BaselineSession, UniGazeTracker.FriendTrial || !requestedInMenu && FreshRequest() &&
                    File.ReadAllText(Request).StartsWith("light-only A;", StringComparison.Ordinal));
            if (state == PlayModeStateChange.EnteredPlayMode && (requestedInMenu || FreshRequest()))
            {
                if (!requestedInMenu)
                {
                    SessionState.SetBool(UniGazeTracker.WordComparisonSessionKey,
                        File.ReadAllText(Request).StartsWith("compare-words;", StringComparison.Ordinal));
                    File.Move(Request, Request + "." + DateTime.UtcNow.Ticks + ".used");
                }
                bool preview = requestedInMenu && SessionState.GetBool(FlowSurveyValidation.ParticleSession,false);
                string mode = preview ? "particle preview B median3" : "numeric comparison";
                visitorTrial = preview && SessionState.GetBool(UniGazeTracker.VisitorTrialKey,false);
                visitorFallback = false;
                bool anchor = preview && SessionState.GetBool(UniGazeUnityClient.AnchorSession,false);
                if (anchor) mode += " | anchor=upper-centre-1s";
                bool friend = UniGazeTracker.FriendTrial;
                if (friend) mode = "friend a513a500 + archived AngleScreenMap | original 9pt | shared median3 preview";
                if (UniGazeUnityClient.FriendPlus) mode = "friend+ | archived 9pt | median3 vs rolling1s with movement reset";
                string prefix = UniGazeUnityClient.FriendPlus ? "friendplus" : friend ? "friend" : anchor ? "anchor" : visitorTrial ? "visitor" : preview ? "preview" : "words";
                string condition = FlowSurveyValidation.HeadCondition;
                if (UniGazeUnityClient.EyePair)
                {
                    mode = "eye-pair-v1 | friend 9pt | visible=median3 | native-pose shadow only";
                    prefix = "eyepair";
                }
                if (FlowSurveyValidation.TransitionTrial)
                {
                    mode = "transition-v1 | friend 9pt | visible=rolling1s | shadow=median3 | pre/post 3 points";
                    prefix = "transition";
                    transitionFrames = new System.Text.StringBuilder(262144);
                }
                if (condition.Length > 0)
                {
                    mode = $"fixed head-motion test | eyewear={condition} | friend 9pt | no answers";
                    prefix = "pose-" + condition;
                }
                File.WriteAllText(Report, SessionState.GetBool(UniGazeTracker.WordComparisonSessionKey,false)
                    ? $"Eye Tracking Development | editor-only | {mode} | nativeFaceRequested={SessionState.GetBool(NativeSession,false)} peaksRequested={SessionState.GetBool(PeakSession,false)}\n"
                    : "Eye Tracking Development | editor-only | per-window counts, q1 aggregate only\n");
                archivePath = SessionState.GetBool(UniGazeTracker.WordComparisonSessionKey, false)
                    ? Path.Combine("Library", "FlowLiveGazeHistory", $"{prefix}-{DateTime.UtcNow:yyyyMMdd-HHmmss-fffffff}Z.status")
                    : null;
                if (requestedInMenu) FlowTestFrames.Begin(archivePath);
                next = emit = findAt = start = EditorApplication.timeSinceStartup;
                active = true;
                checkedOnce = false;
                handoffWait = -1;
                if (anchor || friend)
                {
                    movement = new System.Text.StringBuilder(65536);
                    if (anchor) ExhibitionParticleTarget.FlightPainted += RecordTravel;
                    UniGazeTracker.ComparisonCalibrationRead += RecordAngle;
                }
                if (visitorTrial)
                {
                    try
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(archivePath));
                        visitorLog = new StreamWriter(Path.ChangeExtension(archivePath, "jsonl"), false)
                            { AutoFlush = true };
                        UniGazeUnityClient.VisitorObserved += WriteVisitor;
                        File.AppendAllText(Report, "VISITOR trial=" + Path.GetFileNameWithoutExtension(archivePath) + "\n");
                    }
                    catch (Exception ex) { CloseVisitorLog(); Debug.LogWarning(ex.Message); }
                }
                Application.logMessageReceived += LogCalibration;
                EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.ExitingPlayMode) Stop();
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                FlowFinalOriginal.FlowRehearsal.ClearPre();
                FlowSurveyValidation.ReleaseLights();
                SessionState.EraseBool(BaselineSession);
                SessionState.EraseBool(UniGazeUnityClient.FriendPlusKey);
                SessionState.EraseBool(UniGazeUnityClient.EyePairKey);
                SessionState.EraseBool(FlowSurveyValidation.TransitionKey);
                SessionState.EraseString(FlowSurveyValidation.HeadSession);
                SessionState.EraseBool(UniGazeTracker.FriendTrialKey);
                SessionState.EraseBool(UniGazeUnityClient.AnchorSession);
                SessionState.EraseBool(UniGazeTracker.VisitorTrialKey);
                SessionState.EraseBool(FlowSurveyValidation.ParticleSession);
                SessionState.EraseBool(NativeSession);
                SessionState.EraseBool(PeakSession);
                SessionState.EraseBool(UniGazeTracker.WordComparisonSessionKey);
            }
        };
    }

    static bool FreshRequest() => File.Exists(Request) &&
        (DateTime.UtcNow - File.GetLastWriteTimeUtc(Request)).TotalMinutes < 15;

    static void WriteVisitor(UniGazeReply reply)
    {
        // Numeric, frame-local detections only. Include late frames and rejected observations.
        try
        {
            visitorLog.WriteLine(FormattableString.Invariant(
                $"{{\"ageMs\":{reply.ageAtRead*1000:F2},\"sample\":{reply.visitorTrace}}}"));
        }
        catch (Exception ex) { CloseVisitorLog(); Debug.LogWarning(ex.Message); }
    }

    static void CloseVisitorLog()
    {
        UniGazeUnityClient.VisitorObserved -= WriteVisitor;
        try { visitorLog?.Dispose(); }
        catch (IOException ex) { Debug.LogWarning(ex.Message); }
        visitorLog = null;
    }

    static void FinishWordComparison() => ExitWordComparison("completed");

    static void ExitWordComparison(string outcome)
    {
        if (!active || !SessionState.GetBool(UniGazeTracker.WordComparisonSessionKey, false)) return;
        try { Stop(outcome); }
        finally { EditorApplication.ExitPlaymode(); }
    }

    static void LogCalibration(string message, string stack, LogType type)
    {
        if (movement != null && message.StartsWith("[FlowCalibrationTrial] ", StringComparison.Ordinal)
            && message.Contains("event=start "))
        {
            movement.Clear();
            movement.Append(FormattableString.Invariant($"BEGIN {Time.realtimeSinceStartupAsDouble:F6}\n"));
        }
        if ((visitorTrial || UniGazeTracker.FriendTrial) && message.StartsWith("[FlowCalibrationTrial] ", StringComparison.Ordinal)
            && (message.Contains("event=end ") && !message.Contains("handoff=word-comparison") ||
                message.Contains("event=transition-cancelled")))
            visitorFallback = true;
        bool comparison = SessionState.GetBool(UniGazeTracker.WordComparisonSessionKey, false);
        if (message.StartsWith("[FlowCalibrationTrial] ", StringComparison.Ordinal) ||
            (comparison && (message.StartsWith("[UniGaze paired fit]", StringComparison.Ordinal) ||
                            message.StartsWith("[UniGaze] Nine-point pass complete.", StringComparison.Ordinal))))
            File.AppendAllText(Report, message + "\n");
    }

    static void Stop(string comparisonOutcome = "interrupted")
    {
        if (!active) return;
        FlowTestFrames.End();
        EditorApplication.update -= Tick;
        ExhibitionParticleTarget.FlightPainted -= RecordTravel;
        UniGazeTracker.ComparisonCalibrationRead -= RecordAngle;
        if (transitionSource) transitionSource.SurveyFrameChecked -= RecordTransition;
        transitionSource = null;
        transitionSurvey = null;
        var frames = transitionFrames;
        transitionFrames = null;
        var trace = movement;
        movement = null;
        CloseVisitorLog();
        Application.logMessageReceived -= LogCalibration;
        active = false;
        try
        {
            string end = archivePath == null ? "" : $"[FlowWordComparison] end={comparisonOutcome}\n";
            File.AppendAllText(Report, (trace?.ToString() ?? "") + frames?.ToString() + end + "stopped\n");
            if (archivePath != null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(archivePath));
                File.Copy(Report, archivePath);
            }
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            Debug.LogWarning("[FlowLiveGaze] 검사 기록 저장을 마치지 못했습니다. " + error.Message);
        }
    }

    static void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        if (visitorFallback)
        {
            Stop(UniGazeTracker.FriendTrial ? "friend-mouse" : "visitor-mouse");
            SessionState.EraseBool(UniGazeUnityClient.EyePairKey);
            SessionState.EraseBool(FlowSurveyValidation.TransitionKey);
            SessionState.EraseBool(UniGazeUnityClient.FriendPlusKey);
            SessionState.EraseString(FlowSurveyValidation.HeadSession);
            SessionState.EraseBool(UniGazeTracker.FriendTrialKey);
            SessionState.EraseBool(BaselineSession);
            SessionState.EraseBool(UniGazeTracker.VisitorTrialKey);
            SessionState.EraseBool(UniGazeTracker.WordComparisonSessionKey);
            SessionState.EraseBool(FlowSurveyValidation.ParticleSession);
            return;
        }
        if (visitorTrial && tracker && tracker.VisitorState == "confirm" &&
            !EditorApplication.isPaused && UnityEngine.InputSystem.Keyboard.current?.f8Key.wasPressedThisFrame == true)
            tracker.ConfirmVisitor();
        if (now < next || EditorApplication.isPaused || !EditorApplication.isPlaying) return;
        next = now + .045;
        if (now - start > 900)
        {
            if (SessionState.GetBool(UniGazeTracker.WordComparisonSessionKey, false)) ExitWordComparison("timeout");
            else Stop();
            return;
        }
        if (now >= findAt)
        {
            findAt = now + .55;
            if (!tracker) tracker = UnityEngine.Object.FindAnyObjectByType<UniGazeTracker>();
            if (!flow && tracker && tracker.CalibrationFinished)
                flow = UnityEngine.Object.FindAnyObjectByType<OriginalMediaArtFlow>();
        }
        if (!tracker) return;
        if (transitionFrames != null && transitionSource != tracker)
        {
            if (transitionSource) transitionSource.SurveyFrameChecked -= RecordTransition;
            transitionSource = tracker;
            transitionFrames.Append(FormattableString.Invariant($"TR_SOURCE {Time.realtimeSinceStartupAsDouble:F6}\n"));
            transitionSource.SurveyFrameChecked += RecordTransition;
        }
        if (visitorTrial && tracker.VisitorTrial && tracker.CalibrationFinished &&
            tracker.VisitorState == "expired")
        {
            ExitWordComparison("visitor-lost");
            return;
        }
        var art = flow ? flow.Artwork : null;
        var survey = art ? Survey.GetValue(art) : null;
        int q = survey != null && (bool)Wait.GetValue(art) ? (int)Stage.GetValue(survey) + 1 : 0;
        if (q == 1 && !checkedOnce && tracker.CalibrationFinished)
        {
            if (visitorTrial)
            {
                // Require a fresh post-load observation before starting the first timed question.
                if (handoffWait < 0) handoffWait = Time.realtimeSinceStartupAsDouble;
                if (Time.realtimeSinceStartupAsDouble - handoffWait > 12)
                {
                    ExitWordComparison("visitor-handoff-timeout");
                    return;
                }
                if (!tracker.VisitorTrial || tracker.SampleTime <= handoffWait ||
                    tracker.VisitorState != "locked" || !tracker.FaceReady) return;
                tracker.VisitorWords = true;
            }
            checkedOnce = true;
            var validation = flow.gameObject.AddComponent<FlowSurveyValidation>();
            if (transitionFrames != null) transitionSurvey = validation;
            if (SessionState.GetBool(UniGazeTracker.WordComparisonSessionKey, false))
                validation.OnComparisonFinished += () => ExitWordComparison(validation.FinishReason);
            validation.Begin(tracker, art);
        }
        if (q != page)
        {
            n = valid = inside = 0;
            sum = squares = Vector2.zero;
            page = q;
            emit = now;
        }
        n++;
        if (tracker.CalibrationFinished ? tracker.SurveyGaze.HasValue : tracker.FaceReady) valid++;
        if (q == 1 && tracker.SurveyGaze.HasValue)
        {
            var uv = (Vector2)Eye.Invoke(art, null);
            if (uv.x >= 0 && uv.y >= 0)
            {
                inside++;
                sum += uv;
                squares += Vector2.Scale(uv, uv);
            }
        }
        if (now < emit) return;
        emit = now + (q > 0 ? .35 : tracker.Phase == UniGazeTracker.Stage.Collecting ? .7 : 1.5);
        string line = $"{now-start:F1}s {tracker.Phase} cam={(tracker.HasCameraFrame ? 1 : 0)} valid={valid}/{n}";
        if (tracker.Phase == UniGazeTracker.Stage.Collecting)
            line += $" point={tracker.PointIndex+1}/{tracker.PointCount} samples={tracker.PointSampleCount}";
        if (q > 0)
        {
            line += $" Q{q} opt={Opt.GetValue(art)} hold={(float)Hold.GetValue(art):F2} block={Block.GetValue(art)}";
            if (inside >= 3)
            {
                var mean = sum / inside;
                var varXY = squares / inside - Vector2.Scale(mean, mean);
                line += $" mean={mean.x:F2},{mean.y:F2} sd={Mathf.Sqrt(Mathf.Abs(varXY.x)):F2},{Mathf.Sqrt(Mathf.Abs(varXY.y)):F2}";
            }
        }
        File.AppendAllText(Report, line + "\n");
        n = valid = inside = 0;
        sum = squares = Vector2.zero;
    }
}
