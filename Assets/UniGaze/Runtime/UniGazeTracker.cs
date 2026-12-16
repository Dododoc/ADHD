using System;
using System.Collections.Generic;
using UnityEngine;

// One in-place reconnect per interruption. A single late frame must not
// trigger an endless reopen loop. Rearm after two seconds of flowing video.
public sealed class GazeCaptureGuard
{
    bool recovering;
    double first, previous, lastPoll=-1, missingSince=-1;
    public void Reset() { recovering=false; first=previous=lastPoll=missingSince=-1; }
    public void Observe(double now)
    {
        lastPoll=missingSince=-1;
        if (!recovering) return;
        if (previous<0 || now-previous>.5 || now<previous) first=now;
        previous=now;
        if (now-first>=2) Reset();
    }
    public bool TryReconnect(double now,double lastFrame)
    {
        if (recovering || now<=lastFrame) return false;
        // A slow scene load may block Update itself. Give the camera a few
        // live ticks to deliver a frame before cycling an otherwise healthy device.
        if (lastPoll<0 || now<lastPoll || now-lastPoll>.5) missingSince=now;
        lastPoll=now;
        if (now-lastFrame<=2 || now-missingSince<.20) return false;
        recovering=true;
        first=previous=-1;
        return true;
    }
}

/// <summary>Owns one webcam and one UniGaze worker. Gaze coordinates use Unity viewport space.</summary>
[DefaultExecutionOrder(-100)]
public sealed class UniGazeTracker : MonoBehaviour
{
    public enum Stage { Idle, Starting, Preview, Resetting, Collecting, Fitting, Tracking, Error, MeasuringEyes, FittingEyes, Validating }

    [Tooltip("Optional absolute path to the model runtime. Empty uses automatic discovery.")]
    public string modelRoot;
    [Min(0)] public int cameraIndex;
    public bool ValidateForArtwork { get; set; }
    [Tooltip("Operator diagnostic: ask for labeled eye samples and extra target checks. Leave off for the normal nine-point exhibition opening.")]
    public bool extendedCalibrationDiagnostics;
    public bool UsesExtendedChecks => ValidateForArtwork && extendedCalibrationDiagnostics;
    bool UseNaturalEyeCalibration => ValidateForArtwork && !extendedCalibrationDiagnostics;
    public bool TimedCalibration { get; private set; }
    // The scene selects the paired path before starting the worker. This
    // assembly is also used on its own and cannot reference Assembly-CSharp.
    public static bool Exhibition { get; set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetExhibition() => Exhibition = false;
    public string VisitorState { get; private set; }
    double nextFlightCheck;
#if UNITY_EDITOR
    // With domain reload disabled, editor menu callbacks run before the next
    // SubsystemRegistration. Keep an earlier visit out of their trial flags.
    [UnityEditor.InitializeOnLoadMethod]
    static void BindExhibitionReset()
    {
        UnityEditor.EditorApplication.playModeStateChanged += state =>
        {
            if (state == UnityEditor.PlayModeStateChange.EnteredEditMode) ResetExhibition();
        };
    }
    public const string WordComparisonSessionKey = "FlowFinal.LiveGaze.CompareWordsForPlay";
    public const string FriendTrialKey = "FlowFinal.LiveGaze.FriendOriginalForPlay";
    public static bool FriendTrial => Exhibition || UnityEditor.SessionState.GetBool(WordComparisonSessionKey, false) &&
        UnityEditor.SessionState.GetBool(FriendTrialKey, false);
    public const string VisitorTrialKey = "FlowFinal.LiveGaze.VisitorTrialForPlay";
    public bool VisitorTrial { get; private set; }
    public bool VisitorRingVisible { get; set; }
    public bool VisitorWords { get; set; }
    [Serializable] sealed class VisitorProgress { public int streak = 0; }
    public float RingProgress { get; private set; }
    GUIStyle confirmationStyle;
    double firstVisitorFrame, visitorStart;
    // Include time to settle back after clicking. The visit's 30 s deadline remains in force.
    public bool VisitorTimedOut => VisitorTrial && Now >= visitorStart + 2.4;
    public void ConfirmVisitor()
    {
        if (VisitorTrial && VisitorState == "confirm" && !VisitorWords && client != null && !client.ConfirmVisitor)
        {
            client.ConfirmVisitor = true;
            Debug.Log("[FlowCalibrationTrial] event=visitor-confirm-key");
        }
    }
    void OnGUI()
    {
        if (!VisitorTrial || VisitorState != "confirm" || VisitorWords) return;
        // Listen in the Game view as well as the editor update loop. Never auto-confirm.
        var e = Event.current;
        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.F8)
        {
            ConfirmVisitor();
            e.Use();
            return;
        }
        if (e.type != EventType.Repaint) return;
        if (confirmationStyle == null)
        {
            confirmationStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            confirmationStyle.normal.textColor = Color.white;
            confirmationStyle.font = Font.CreateDynamicFontFromOSFont("Malgun Gothic", 48);
        }
        confirmationStyle.fontSize = Mathf.Max(16, Mathf.RoundToInt(Screen.width * .030f));
        int depth = GUI.depth;
        Color tint = GUI.color;
        GUI.depth = -1000;
        var area = new Rect(0, Screen.height * .15f, Screen.width, Screen.height * .18f);
        GUI.color = new Color(.02f,.02f,.03f,.98f);
        GUI.DrawTexture(area,Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(area, "보정한 분이 그대로 계시면\nF8을 눌러 측정을 이어가세요", confirmationStyle);
        GUI.color = tint;
        GUI.depth = depth;
    }
    public bool IsWordComparison => FriendTrial || UseNaturalEyeCalibration &&
        UnityEditor.SessionState.GetBool(WordComparisonSessionKey, false);
#else
    public static bool FriendTrial => Exhibition;
    public bool IsWordComparison => FriendTrial;
#endif
    public bool ModelReady => modelReady;
    public int RequiredPointSamples => TimedCalibration ? 9 : 6;
    const double TimedSettleSeconds = .50, TimedPointSeconds = 1.65, TimedFitReserve = .90;
    double visitDeadline;
    bool refineDimFaces, highQualityDarkFrames;
    const double ArtworkPointDeadline = 2.6;
    // Calibrated positions span the full logical viewport. A projection game can
    // assign these coordinates to the upper part of one physical display.
    [Range(.1f, 1f)] public float TrackingHeightFraction = 1f;
    [Min(0f), Tooltip("Seconds between accepting a point and presenting the next one.")]
    public float PointTransitionSeconds;
    public int TrackingHeightPixels => Mathf.Max(1, Mathf.RoundToInt(Screen.height * TrackingHeightFraction));
    public Vector2 CalibrationTargetPixels => Vector2.Scale(CalibrationTarget, new Vector2(Screen.width, TrackingHeightPixels));
    public Stage Phase { get; private set; }
    public string Status { get; private set; } = "";
    public bool CalibrationFinished => Phase == Stage.Tracking;
    public string GazeCoverage { get; private set; } = "none";
    public bool IsCalibrated => CalibrationFinished && GazeCoverage != "none";
    public int Epoch { get; private set; }
    public int PointIndex { get; private set; }
    public int PointSampleCount { get; private set; }
    /// <summary>Released target index and normalized top-left position, for the particle handoff.</summary>
    public event Action<int, Vector2> CalibrationPointAccepted;
    public event Action<UniGazeReply> SurveyFrameChecked;
#if UNITY_EDITOR
    public static event Action<UniGazeReply> ComparisonCalibrationRead;
    bool meterFlights;
#else
    const bool meterFlights = false;
#endif
    public bool HasCameraFrame { get; private set; }
    /// 12/17 운영 화면 미리보기용 (읽기만, 새로 열지 않음)
    public WebCamTexture CameraTexture => webcam;
    public bool FaceReady => lastFaceTime >= 0 && Now - lastFaceTime <= FaceFreshness;
#if UNITY_EDITOR
    double FaceFreshness => VisitorTrial ? .25 : .5;
#else
    const double FaceFreshness = .5;
#endif
    public double SampleTime { get; private set; }
    public string ActiveCameraName => cameraName ?? "";
    public string LastRejectionReason { get; private set; } = "idle";
    public Vector2? DecisionGaze => IsCalibrated && Now - SampleTime <= .25 ? decisionPoint : null;
    Vector2? decisionPoint;
    public Vector2? Gaze => IsCalibrated && Now - SampleTime <= .15 ? smoothedGaze : null;
    public Vector2? RawGaze => IsCalibrated && Now - SampleTime <= .15 ? rawGaze : null;
    public Quaternion? Head => Now - SampleTime <= .25 ? head : null;
    public Quaternion? StableHead => Now - SampleTime <= .25 ? stableHead : null;
    public bool LaptopMode => client != null && client.LaptopMode;
    public double? InteractionReceivedAt => LaptopMode ? receivedAt : null;
    public Vector2? InteractionGaze => LaptopMode
        ? (IsCalibrated && HasRecentReply ? interactionGaze : null) : Gaze;
    // Labels need robust fixation, independent of the responsive particle cursor.
    public Vector2? SurveyGaze => IsCalibrated && Now - SampleTime <= .25 ? surveyPoint : null;
    Vector2? surveyPoint;
    readonly SurveyMedian surveyFilter = new SurveyMedian();

    // Do not reject a good horizontal observation because the vertical
    // estimate moved. Use the current Y so the lower projection stays separate.
    sealed class SurveyMedian
    {
        readonly float[] xs = new float[5], sorted = new float[5];
        readonly double[] times = new double[5];
        int count, next;
        public void Reset() { count = next = 0; }

        public Vector2 Step(Vector2 p, double time)
        {
            if (p.y < .5f) { Reset(); return p; }
            xs[next] = p.x;
            times[next] = time;
            next = (next + 1) % xs.Length;
            count = Mathf.Min(count + 1, xs.Length);
            int n = 0;
            for (int i = 0; i < count; i++)
            {
                double age = time - times[i];
                if (age >= 0 && age <= .52) sorted[n++] = xs[i];
            }
            // Prefer the measured point to a synthetic midpoint on a saccade.
            if (n >= 3)
            {
                Array.Sort(sorted, 0, n);
                int mid = n / 2;
                if (n % 2 == 1) p.x = sorted[mid];
                else if (sorted[mid] - sorted[mid - 1] < .075f)
                    p.x = (sorted[mid] + sorted[mid - 1]) * .5f;
            }
            return p;
        }
    }
    public Quaternion? InteractionHead => LaptopMode ? (HasRecentReply ? stableHead : null) : StableHead;
    public Quaternion? InteractionRawHead => LaptopMode ? (HasRecentReply ? head : null) : Head;
    bool HasRecentReply => receivedAt.HasValue && Now - receivedAt.Value <= .25;
    // GUI space (upper-left origin), identical to the nine browser calibration targets.
    public Vector2 CalibrationTarget => GetCalibrationTarget(PointIndex);
    public Vector2 GetCalibrationTarget(int index) => targets[Mathf.Clamp(index, 0, targets.Length - 1)];
    public Vector2 FirstCalibrationTarget => GetCalibrationTarget(0);
    public int PointCount => targets.Length;

    static readonly Vector2[] targets = {
        new Vector2(.15f,.2f), new Vector2(.5f,.2f), new Vector2(.85f,.2f),
        new Vector2(.85f,.5f), new Vector2(.5f,.5f), new Vector2(.15f,.5f),
        new Vector2(.15f,.8f), new Vector2(.5f,.8f), new Vector2(.85f,.8f)
    };
    // Top-left origin. The six words exercise the narrow horizontal hit areas.
    // Off-row checks catch mount-dependent vertical and corner errors a single row can miss.
    static readonly Vector2[] checkTargets = {
        new Vector2(.105f, .29f), new Vector2(.579f, .29f), new Vector2(.895f, .29f),
        new Vector2(.263f, .29f), new Vector2(.737f, .29f), new Vector2(.421f, .29f),
        new Vector2(.5f, .70f), new Vector2(.65f, .14f),
        new Vector2(.18f, .78f), new Vector2(.82f, .78f)
    };
    static readonly string[] eyeLabels = { "open-center", "open-down", "closed" };
    readonly List<UniGazeEyeSample> eyeSamples = new List<UniGazeEyeSample>(54);
    readonly List<int> acceptedFrameIds = new List<int>(100);
    int eyeStep, checkIndex, checkTotal, checkValid, checkHits, checkRetry;
    int checkHorizontalMisses, checkVerticalMisses;
    double lastCheckSample;
    public Vector2 GuideTarget => Phase == Stage.Validating ? checkTargets[checkIndex] :
        new Vector2(.5f, eyeStep == 1 ? .75f : .5f);
    public float GuideProgress => Phase == Stage.Validating ? Mathf.Clamp01(checkValid / 8f) :
        Mathf.Clamp01((eyeSamples.Count % 18) / 18f);
    static double Now => Time.realtimeSinceStartupAsDouble;
    WebCamTexture webcam;
    UniGazeUnityClient client;
    double modelStartedAt, pointStarted, lastFaceTime = -1, lastCameraUpdate;
    string cameraName;
    bool modelReady, triedAlternateSize;
    readonly GazeCaptureGuard captureGuard = new();
    public bool FullVisit { get; set; }
    public bool WaitingOnPoint => FullVisit && FriendTrial && Phase==Stage.Collecting && Now-pointStarted>=8;
    int firstCaptureWidth;
    int captureWidth, captureHeight, captureRotation, viewportWidth, viewportHeight, trackingHeight;
    bool captureMirrored;
    Vector2? smoothedGaze, rawGaze;
    Quaternion? head;
    Quaternion? stableHead;
    readonly UniGazeHeadFilter headFilter = new UniGazeHeadFilter();

    double? receivedAt;
    Vector2? interactionGaze;
    readonly UniGazeCursorFilter slowCursor = new UniGazeCursorFilter(.45);
    readonly UniGazeCursorFilter cursorFilter = new UniGazeCursorFilter();
    FrameTimings frameTimings;

#if UNITY_EDITOR
    // Count delivery independently of eye detection. Never store pixels, positions or pose.
    EntryFeedStats entryFeed;
    sealed class EntryFeedStats
    {
        double start = Now, lastTick = Now, lastFrame = Now, maxTick, maxGap;
        int ticks, frames, replies, late, missing, closed, invalid, valid;

        public void Tick(double now, bool updated)
        {
            maxTick = Math.Max(maxTick, now - lastTick);
            lastTick = now;
            ticks++;
            maxGap = Math.Max(maxGap, now - lastFrame);
            if (!updated) return;
            lastFrame = now;
            frames++;
        }

        public void Observe(UniGazeReply r)
        {
            replies++;
            if (r.ageAtRead < 0 || r.ageAtRead > .25) late++;
            else if (!r.seatTracking || !r.HasViewer) missing++;
            else if (r.reason == "eyes-closed") closed++;
            else if (!r.valid) invalid++;
            else valid++;
        }

        public void Report(UniGazeTracker tracker, bool end)
        {
            double dt = Now - start;
            if (ticks == 0 || (!end && dt < 5)) return;
            Debug.Log(FormattableString.Invariant($"[FlowCamera] phase={tracker.Phase} dt={dt:F2} ticks={ticks} maxTick={maxTick:F3} frames={frames} maxGap={maxGap:F3} replies={replies} late={late} missing={missing} closed={closed} invalid={invalid} valid={valid} completed={tracker.PointIndex} samples={tracker.PointSampleCount}"));
            start = lastTick;
            maxGap = maxTick = 0;
            ticks = frames = replies = late = missing = closed = invalid = valid = 0;
        }
    }
#endif

    sealed class FrameTimings
    {
        readonly List<double> agesMs = new List<double>();
        double windowStart, totalCaptureToJpegMs;
        int valid, validWithin150, validWithin250;

        public void Observe(UniGazeReply frame)
        {
            double receivedAt = frame.sampleTime + frame.ageAtRead;
            if (agesMs.Count == 0) windowStart = receivedAt;
            agesMs.Add(frame.ageAtRead * 1000);
            totalCaptureToJpegMs += frame.ageAtJpeg * 1000;
            if (frame.workerValid)
            {
                valid++;
                if (frame.ageAtRead <= .15) validWithin150++;
                if (frame.ageAtRead <= .25) validWithin250++;
            }
            if (receivedAt - windowStart >= 5) Flush();
        }

        public void Flush()
        {
            int frames = agesMs.Count;
            if (frames == 0) return;
            agesMs.Sort();
            double median = (agesMs[(frames - 1) / 2] + agesMs[frames / 2]) / 2;
            double p95 = agesMs[(int)Math.Ceiling(.95 * frames) - 1];
            Debug.Log(FormattableString.Invariant($"UNIGAZE_FRAME_TIMING frames={frames} valid={valid} validWithin150ms={validWithin150} validWithin250ms={validWithin250} captureToReadMedianMs={median:F1} captureToReadP95Ms={p95:F1} captureToJpegMeanMs={totalCaptureToJpegMs / frames:F1}"));
            agesMs.Clear();
            totalCaptureToJpegMs = 0;
            valid = validWithin150 = validWithin250 = 0;
        }
    }

    void StartModel(int width, int height)
    {
        modelStartedAt = Now;
        Status = webcam == null ? "시선 모델 준비 중…" : "카메라 연결 완료 · 시선 모델 준비 중…";
        client = new UniGazeUnityClient();
        client.Start(modelRoot, width, height);
    }

    // The model warms up on its bundled fixture. No camera is opened until the visitor starts.
    public void WarmExhibitionModel()
    {
        if (client == null && Phase == Stage.Idle) StartModel(1280, 720);
    }

    public void SetVisitDeadline(double deadline, bool refineLandmarks = true, bool preserveDarkFrameDetail = false)
    {
        TimedCalibration = UseNaturalEyeCalibration && deadline > Now;
        refineDimFaces = TimedCalibration && refineLandmarks;
        highQualityDarkFrames = TimedCalibration && preserveDarkFrameDetail;
        visitDeadline = deadline;
#if UNITY_EDITOR
        VisitorTrial = !Exhibition && TimedCalibration && IsWordComparison &&
            UnityEditor.SessionState.GetBool(VisitorTrialKey, false);
        meterFlights = !Exhibition && TimedCalibration && IsWordComparison && !VisitorTrial &&
            UnityEditor.SessionState.GetBool(UniGazeUnityClient.AnchorSession, false);
        if (meterFlights) nextFlightCheck = 0;
        if (VisitorTrial)
        {
            visitorStart = deadline - 30;
            firstVisitorFrame = -1;
            nextFlightCheck = 0;
            VisitorState = "starting";
            RingProgress = 0f;
            VisitorRingVisible = true;
            VisitorWords = false;
        }
#endif
    }

    public void StartCamera()
    {
        var cameras = WebCamTexture.devices;
        if (cameraIndex < 0 || cameraIndex >= cameras.Length)
        {
            Fail("선택한 웹캠을 찾을 수 없습니다.");
            return;
        }
        StartCamera(cameras[cameraIndex].name);
    }

    public void StartCamera(string deviceName) => StartPreparedCamera(deviceName, null);

    // Unity lists this Kiyo X under the generic USB video name on the exhibition PC.
    // Pick once, before the first frame. Never renegotiate geometry during a visit.
    static int EntryCaptureWidth(string name, bool exhibitionVisit)
    {
        if (exhibitionVisit && (name.IndexOf("Kiyo X", StringComparison.OrdinalIgnoreCase) >= 0 ||
            name.Equals("USB 비디오 장치", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("USB Video Device", StringComparison.OrdinalIgnoreCase)))
            return 1280;
        return 1920;
    }

    public void StartPreparedCamera(string deviceName, WebCamTexture preview)
    {
        if (webcam != null || Phase != Stage.Idle) StopCamera();
        try
        {
            cameraName = deviceName;
            Phase = Stage.Starting;
#if UNITY_EDITOR
            if (Exhibition && FullVisit) entryFeed = new EntryFeedStats();
#endif
            if (!Exhibition && !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("UNIGAZE_FRAME_DIAGNOSTICS")))
                frameTimings = new FrameTimings();
            bool logi = cameraName.IndexOf("logi", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        cameraName.IndexOf("C920", StringComparison.OrdinalIgnoreCase) >= 0;
            if (FriendTrial)
            {
                firstCaptureWidth = EntryCaptureWidth(cameraName, Exhibition && FullVisit);
                triedAlternateSize = true; // No automatic switch to a different camera resolution.
                if (preview)
                {
                    // Reuse the invitation stream. Opening a second Kiyo stream
                    // while the first is closing can leave both without frames.
                    webcam = preview;
                    lastCameraUpdate = Now;
                    Status = "웹캠 준비 중";
                }
                else OpenCapture(firstCaptureWidth, firstCaptureWidth * 9 / 16);
                return;
            }
            firstCaptureWidth = logi ? 640 : 1280;
            OpenCapture(firstCaptureWidth, logi ? 480 : 720);
        }
        catch (Exception e) { Fail(e.Message); }
    }

    void OpenCapture(int width, int height)
    {
        CloseCapture();
        lastCameraUpdate = Now;
        Status = $"웹캠 여는 중 · {width}×{height}";
        webcam = new WebCamTexture(cameraName, width, height, 30);
        webcam.Play();
        Debug.Log($"[UniGaze] Camera opened at {width}x{height} request in {Now - lastCameraUpdate:F2}s: {cameraName}");
    }

    void CloseCapture()
    {
        if (webcam == null) return;
        webcam.Stop();
        Destroy(webcam);
        webcam = null;
    }

    public bool BeginCalibration()
    {
        if (Phase != Stage.Preview && Phase != Stage.Tracking) return false;
#if UNITY_EDITOR
        if (VisitorTrial && (Phase != Stage.Preview || !FaceReady || VisitorState != "locked")) return false;
#endif
        // Update owns the request queue. Drain the outstanding preview frame before sending reset.
        InvalidateInput();
        Phase = Stage.Resetting;
        Status = "새 보정을 준비합니다.";
        return true;
    }

    public void StopCamera()
    {
#if UNITY_EDITOR
        VisitorTrial = VisitorWords = false;
#endif
        VisitorState = null;
        nextFlightCheck = 0;
        HasCameraFrame = false;
#if UNITY_EDITOR
        entryFeed?.Report(this, true);
        entryFeed = null;
#endif
        frameTimings?.Flush();
        frameTimings = null;
        client?.Dispose();
        client = null;
        CloseCapture();
        cameraName = null;
        modelReady = triedAlternateSize = false;
        captureGuard.Reset();
        TimedCalibration = false;
        eyeSamples.Clear();
        acceptedFrameIds.Clear();
        GazeCoverage = "none";
        InvalidateInput();
        PointIndex = PointSampleCount = 0;
        Phase = Stage.Idle;
        Status = "";
    }

    void InvalidateInput()
    {
        Epoch++;
        decisionPoint = rawGaze = smoothedGaze = null;
        LastRejectionReason = "waiting";
        head = stableHead = null;
        headFilter.Reset();
        slowCursor.Reset();
        surveyFilter.Reset();
        surveyPoint = null;
        interactionGaze = null;
        receivedAt = null;
        lastFaceTime = -1;
        cursorFilter.Reset();
    }

    void Fail(string message)
    {
        Debug.LogWarning($"[UniGaze] phase={Phase} accepted={PointIndex} samples={PointSampleCount} frameAge={Now-lastCameraUpdate:F2} {message}");
        StopCamera();
        Status = message;
        Phase = Stage.Error;
    }

    void OnDisable() => StopCamera();

    void Update()
    {
        try
        {
            if (webcam == null)
            {
                if (client != null && Phase == Stage.Idle)
                {
                    if (client.TryRead(out var init)) Handle(init);
                    if (client != null && !string.IsNullOrEmpty(client.Error)) Fail(client.Error);
                }
                return;
            }
            bool updated = webcam.didUpdateThisFrame && webcam.width > 16 && webcam.height > 16;
#if UNITY_EDITOR
            if (entryFeed != null)
            {
                bool finished = Phase == Stage.Fitting || Phase == Stage.Tracking;
                entryFeed.Tick(Now, updated);
                entryFeed.Report(this, finished);
                if (finished) entryFeed = null;
            }
#endif
            if (updated)
            {
                if (!HasCameraFrame)
                    Debug.Log($"[UniGaze] First camera frame {webcam.width}x{webcam.height} after {Now - lastCameraUpdate:F2}s");
                if (!HasCameraFrame && Phase == Stage.Tracking) Status = "9점 측정 완료";
                HasCameraFrame = true;
                lastCameraUpdate = Now;
                captureGuard.Observe(lastCameraUpdate);
#if UNITY_EDITOR
                if (VisitorTrial && firstVisitorFrame < 0)
                {
                    firstVisitorFrame = lastCameraUpdate;
                    Debug.Log(FormattableString.Invariant($"[FlowCalibrationTrial] event=visitor-camera elapsed={firstVisitorFrame-visitorStart:F3}"));
                }
#endif
            }
            // A long scene activation can leave the webcam open but stop delivery.
            // Reopen this same device once per interruption, without reusing stale samples
            // or resetting the worker's fitted map. Validate geometry on its first frame.
            if (Phase == Stage.Tracking && HasCameraFrame && captureGuard.TryReconnect(Now,lastCameraUpdate))
            {
                InvalidateInput();
                HasCameraFrame = false;
                Debug.LogWarning("[UniGaze] 카메라 프레임 정지 감지 · 같은 장치로 한 번 다시 연결합니다.");
                OpenCapture(captureWidth, captureHeight);
                return;
            }
            if (Phase == Stage.Starting && !HasCameraFrame && !triedAlternateSize && Now - lastCameraUpdate > 5)
            {
                triedAlternateSize = true;
                bool try480 = firstCaptureWidth != 640;
                OpenCapture(try480 ? 640 : 1280, try480 ? 480 : 720);
                return;
            }
            if (Now - lastCameraUpdate > 12)
            {
                Fail(HasCameraFrame ? "웹캠 영상이 중단됐습니다. 카메라 연결을 확인해 주세요."
                    : "웹캠에 연결했지만 영상이 들어오지 않습니다. 카메라 사용 앱과 연결 상태를 확인해 주세요.");
                return;
            }
            if (Phase == Stage.Tracking && !HasCameraFrame) return;
            if (client == null)
            {
                if (HasCameraFrame)
                {
                    bool side = webcam.videoRotationAngle == 90 || webcam.videoRotationAngle == 270;
                    StartModel(side ? webcam.height : webcam.width, side ? webcam.width : webcam.height);
                }
                return;
            }
            if (!string.IsNullOrEmpty(client.Error)) { Fail(client.Error); return; }
            if (client.TryRead(out var response)) Handle(response);
            if (client == null) return;
            if (Phase == Stage.Starting)
            {
                if (!modelReady || !HasCameraFrame) return;
                Phase = Stage.Preview;
                Status = "얼굴과 눈 추적을 기다리는 중…";
            }
            if ((Phase == Stage.Collecting || Phase == Stage.Tracking || Phase == Stage.Fitting ||
                 Phase == Stage.MeasuringEyes || Phase == Stage.FittingEyes || Phase == Stage.Validating) &&
                (Screen.width != viewportWidth || Screen.height != viewportHeight || TrackingHeightPixels != trackingHeight || webcam.width != captureWidth ||
                 webcam.height != captureHeight || webcam.videoRotationAngle != captureRotation || webcam.videoVerticallyMirrored != captureMirrored))
            {
                Fail("화면 또는 카메라 방향이 바뀌었습니다. 새 크기에서 다시 보정해 주세요."); return;
            }
            // Never keep a visitor on one dim or poorly observed target. Even an
            // outstanding frame can finish later; its original target ID is checked.
            if (UseNaturalEyeCalibration && Phase == Stage.Collecting)
            {
                double latestRelease = pointStarted + ArtworkPointDeadline;
                if (TimedCalibration)
                {
                    int remaining = PointCount - PointIndex - 1;
                    double reserve = TimedFitReserve + remaining * (PointTransitionSeconds + TimedPointSeconds);
                    latestRelease = Math.Min(pointStarted + 2.05, visitDeadline - reserve);
                    // A late camera can exhaust the budget. Keep every light visible for a real fixation.
                    latestRelease = Math.Max(pointStarted + TimedPointSeconds, latestRelease);
                }
                if (Now >= latestRelease) ReleaseTarget();
            }
            if (client.Busy) return;
            client.AmbientLandmarks = TimedCalibration && refineDimFaces;
            client.PreserveDarkFrameDetail = TimedCalibration && highQualityDarkFrames;
            // Unlabelled observations keep the locked viewer through the
            // flight. Stop early enough to leave the first real sample free.
            if (FullVisit && FriendTrial && Phase==Stage.Collecting && Now<pointStarted+.85)
            {
                if (Now>=nextFlightCheck && Now<pointStarted+.64 && client.TryFrame(webcam,Epoch))
                    nextFlightCheck=Now+.12;
                return;
            }
#if UNITY_EDITOR
            if (meterFlights && Phase == Stage.Collecting && Now < pointStarted)
            {
                // Unlabelled diagnostic only. Leave one inference budget free before landing.
                if (Now >= nextFlightCheck && pointStarted - Now > .20 && client.TryFrame(webcam, Epoch))
                    nextFlightCheck = Now + .075;
                return;
            }
            if (VisitorTrial)
            {
                if (client.LaptopMode || !client.AmbientLandmarks)
                {
                    Fail("관람자 고정 비교에는 데스크톱 얼굴 검출 모드가 필요합니다.");
                    return;
                }
                client.VisitorStarted = visitorStart;
                client.VisitorPhase = Phase == Stage.Tracking ? (VisitorWords ? "words" : "handoff") :
                    Phase == Stage.Collecting ? "point" : VisitorRingVisible ? "ring" : "cue";
                // Follow motion during the flight. These frames have no target or training ID.
                if (Phase == Stage.Collecting && Now < pointStarted)
                {
                    client.VisitorPhase = "flight";
                    if (Now >= nextFlightCheck && pointStarted - Now > .10 && client.TryFrame(webcam, Epoch))
                        nextFlightCheck = Now + .08;
                    return;
                }
            }
#endif
            switch (Phase)
            {
                case Stage.Resetting: client.TryReset(); break;
                case Stage.MeasuringEyes:
                    if (Now - pointStarted >= 10) { Fail("눈 모양을 읽기 어렵습니다. 얼굴에 빛을 고르게 비추고 다시 시작하세요."); return; }
                    if (Now - pointStarted >= .8) client.TryFrame(webcam, Epoch);
                    break;
                case Stage.FittingEyes: client.TryFitEyes(eyeSamples.ToArray()); break;
                case Stage.Fitting: client.TryFit(ValidateForArtwork ? acceptedFrameIds.ToArray() : null, UseNaturalEyeCalibration, TimedCalibration); break;
                case Stage.Validating:
                    if (Now - pointStarted >= 5) { RetryCheck(); return; }
                    if (Now - pointStarted >= .65) client.TryFrame(webcam, Epoch);
                    break;
                case Stage.Collecting:
                    double limit = FullVisit && FriendTrial ? 30 : 8;
                    if (!UseNaturalEyeCalibration && Now - pointStarted >= limit) { Fail("해당 점에서 눈을 충분히 추적하지 못했습니다. 조명과 카메라 위치를 확인하고 다시 시작해 주세요."); return; }
                    if (Now - pointStarted >= (TimedCalibration ? 0 : .85))
                        client.TryFrame(webcam, Epoch, PointIndex, CalibrationTarget - Vector2.one * .5f, UseNaturalEyeCalibration);
                    break;
                case Stage.Preview:
                case Stage.Tracking:
                    client.TryFrame(webcam, Epoch); break;
            }
        }
        catch (Exception e) { Fail(e.Message); }
    }

    void LogNinePointResult(UniGazeReply reply)
    {
        var report = new System.Text.StringBuilder();
        report.Append($"[UniGaze] Nine-point pass complete. gazeCoverage={GazeCoverage} reason={reply.reason}");
        report.Append($" model={reply.mappingMethod} issue={reply.fitIssue}");
        if (reply.targetChecks != null)
        {
            for (int i = 0; i < reply.targetChecks.Length; ++i)
            {
                var p = reply.targetChecks[i];
                if (p == null) continue;
                string offset = p.@checked == 0 ? "n/a" : $"({p.medianDx:P1}, {p.medianDy:P1})";
                string eyeLight = p.eyeMetered == 0 ? "n/a" : $"{p.meanLeftLuma:F0}/{p.meanRightLuma:F0}";
                report.Append($"\n  light {i + 1}: frames={p.attempts} fresh={p.accepted} trainOpen={p.trainingOpen} " +
                    $"holdout={p.hits}/{p.heldOut} predicted={p.@checked} medianOffsetXY={offset} " +
                    $"eyeLightLR={eyeLight} metered={p.eyeMetered} exposure={p.exposureFrames} " +
                    $"noFace={p.noFaceFrames} multipleFaces={p.multipleFaceFrames} " +
                    $"eyeClosedSignal={p.blinkFrames} other={p.otherFrames}");
                if (TimedCalibration)
                {
                    report.Append($" trainUsed={p.trainingUsed} inTolerance={p.insideTolerance}/{p.@checked}" +
                        $" stable={p.fixationStable} spreadXY=({p.spreadX:P1}, {p.spreadY:P1}) tailMisses={p.tailMisses}" +
                        $" contrastLR={p.meanLeftContrast:F0}/{p.meanRightContrast:F0} contrastMetered={p.contrastMetered}");
                    var exposure = p.exposureDetail;
                    if (exposure != null)
                        report.Append($" exposureFrame={exposure.frame} eyeLeftOnly={exposure.left} eyeRightOnly={exposure.right}" +
                            $" eyesBoth={exposure.both} eyeRegionMissing={exposure.region}" +
                            $" rejectedImageLeft={FormatEyeMeter(exposure.leftRejected)} rejectedImageRight={FormatEyeMeter(exposure.rightRejected)}");
                }
            }
        }
        Debug.Log(report.ToString());
    }

    static string FormatEyeMeter(UniGazeEyeMeter meter) => meter == null || meter.count == 0 ? "n/a" :
        $"(frames={meter.count},medianLumaMean={meter.meanLuma:F1},p95MinusP05Mean={meter.meanContrast:F1})";

    void Handle(UniGazeReply reply)
    {
        if (reply.op=="frame" && reply.cameraSession!=Epoch) return;
        if (!reply.ok)
        {
            if (Phase == Stage.FittingEyes)
            {
                Debug.LogWarning("[UniGaze] Eye profile: " + reply.error);
                Fail("눈을 뜬 상태와 감은 상태를 구분하기 어렵습니다. 조명을 확인한 뒤 다시 시도하거나 2번으로 마우스를 선택하세요.");
            }
            else Fail(reply.error);
            return;
        }
        switch (reply.op)
        {
            case "init":
                modelReady = true;
                Debug.Log($"[UniGaze] Model ready after {Now - modelStartedAt:F2}s");
                break;
            case "reset":
                viewportWidth = Screen.width; viewportHeight = Screen.height;
                trackingHeight = TrackingHeightPixels;
                captureWidth = webcam.width; captureHeight = webcam.height;
                captureRotation = webcam.videoRotationAngle; captureMirrored = webcam.videoVerticallyMirrored;
                PointIndex = PointSampleCount = eyeStep = 0;
                eyeSamples.Clear();
                acceptedFrameIds.Clear();
                GazeCoverage = "none";
                pointStarted = Now;
                Phase = UsesExtendedChecks ? Stage.MeasuringEyes : Stage.Collecting;
                if (UsesExtendedChecks) UpdateEyeInstruction();
                else Status = "9개의 빛을 눈으로 따라가 주세요.";
                break;
            case "fit-eyes":
                eyeSamples.Clear();
                pointStarted = Now;
                Phase = Stage.Collecting;
                Status = "9개의 빛을 눈으로 따라가 주세요.";
                break;
            case "fit":
                // The visit proceeds after the original nine lights. The worker
                // returns no gaze on unsupported regions, or everywhere for "none".
                bool completedWithoutMap = UseNaturalEyeCalibration && reply.reason == "no-validated-map";
                if (!reply.calibrated && !completedWithoutMap) { Fail("보정 모델을 만들 수 없습니다."); return; }
                GazeCoverage = reply.calibrated ? (reply.gazeCoverage == "local" ? "local" : "full") : "none";
                // A successful legacy solve has no independent coverage test.
                if (FriendTrial && reply.calibrated) GazeCoverage = "original-fit";
                if (UseNaturalEyeCalibration)
                    LogNinePointResult(reply);
                if (UsesExtendedChecks)
                {
                    checkIndex = checkRetry = 0;
                    BeginCheck();
                }
                else { Phase = Stage.Tracking; Status = "9점 측정 완료"; }
                break;
            case "frame":
#if UNITY_EDITOR
                entryFeed?.Observe(reply);
#endif
                if (FullVisit && FriendTrial)
                {
                    if (!reply.seatTracking || !reply.HasViewer)
                    {
                        reply.valid=reply.hasHead=reply.probeAvailable=false;
                        lastFaceTime=-1;
                    }
                    if (reply.visitorState!=VisitorState)
                    {
                        VisitorState=reply.visitorState;
#if UNITY_EDITOR
                        if (!Exhibition)
                            Debug.Log($"[FlowCalibrationTrial] seat={VisitorState} faces={reply.measuredFaces} selected={reply.visitorSelected}");
#endif
                    }
                }
                if ((meterFlights || FriendTrial) && Phase == Stage.Collecting)
                {
#if UNITY_EDITOR
                    if (!Exhibition) ComparisonCalibrationRead?.Invoke(reply);
#endif
                    // Transit samples update the seat, never the point count.
                    if (reply.point < 0) return;
                }
#if UNITY_EDITOR
                if (VisitorTrial)
                {
                    VisitorState = reply.visitorState;
                    if (VisitorRingVisible && Phase == Stage.Preview)
                    {
                        // A completed streak alone is insufficient if this observation is stale.
                        RingProgress = 0f;
                        if (reply.ageAtRead <= .25 && !string.IsNullOrEmpty(reply.visitorTrace))
                        {
                            if (VisitorState == "locked" && reply.hasEyes) RingProgress = 1f;
                            else if (VisitorState == "acquiring")
                                RingProgress = Mathf.Clamp(JsonUtility.FromJson<VisitorProgress>(reply.visitorTrace).streak / 8f, 0f, .875f);
                        }
                    }
                    if (VisitorState != "confirm") client.ConfirmVisitor = false;
                    if (VisitorState != "locked" || reply.ageAtRead > .25 || !reply.hasEyes)
                    {
                        lastFaceTime = -1;
                        surveyFilter.Reset();
                        cursorFilter.Reset();
                        slowCursor.Reset();
                    }
                }
#endif
                ObserveFrame(reply);
                SurveyFrameChecked?.Invoke(reply);
                frameTimings?.Observe(reply);
                if (Phase == Stage.MeasuringEyes)
                {
                    if (!reply.hasEyes || reply.ageAtRead > .25 || reply.sampleTime < pointStarted + .8) return;
                    eyeSamples.Add(new UniGazeEyeSample { label = eyeLabels[eyeStep],
                        ear = new[] { reply.leftEar, reply.rightEar } });
                    if (eyeSamples.Count != (eyeStep + 1) * 18) return;
                    if (++eyeStep == eyeLabels.Length) Phase = Stage.FittingEyes;
                    else { pointStarted = Now; UpdateEyeInstruction(); }
                    return;
                }
                if (Phase == Stage.Validating) { ObserveCheck(reply); return; }
                if (Phase == Stage.Preview)
                    Status = reply.workerValid && !reply.valid
                        ? "얼굴은 보이지만 추적 결과가 늦게 도착하고 있어요. 보정을 시작하려면 0.25초 이내에 결과가 필요해요."
                        : "얼굴과 눈 추적을 기다리는 중…";
                if (Phase != Stage.Collecting || reply.point != PointIndex) return;
                double settle = TimedCalibration ? TimedSettleSeconds : .85;
                if (reply.sampleTime < pointStarted + settle || reply.ageAtRead < 0 || reply.ageAtRead > .25) return;
                if (!reply.valid && !(UseNaturalEyeCalibration && reply.calibrationCandidate)) return;
                if (ValidateForArtwork)
                {
                    if (acceptedFrameIds.Count > 0 && reply.id <= acceptedFrameIds[acceptedFrameIds.Count - 1]) return;
                    acceptedFrameIds.Add(reply.id);
                }
                // The worker count can include valid images whose replies expired in transit.
                PointSampleCount = ValidateForArtwork ? PointSampleCount + 1 : Mathf.Min(reply.count, PointSampleCount + 1);
                if (PointSampleCount < RequiredPointSamples || Now - pointStarted < (TimedCalibration ? TimedPointSeconds : 1.8)) return;
                ReleaseTarget();
                break;
        }
    }

    void ReleaseTarget()
    {
        int finished = PointIndex;
        Vector2 target = CalibrationTarget;
        PointIndex++;
        PointSampleCount = 0;
        pointStarted = Now + Mathf.Max(0f, PointTransitionSeconds);
        if (PointIndex >= targets.Length) { Phase = Stage.Fitting; Status = "시선 보정 계산 중…"; }
        CalibrationPointAccepted?.Invoke(finished, target);
    }

    void ObserveFrame(UniGazeReply reply)
    {
        SampleTime = reply.sampleTime;
        receivedAt = SampleTime + reply.ageAtRead;
        bool fresh = reply.ageAtRead >= 0 && reply.ageAtRead <= .25;
        head = fresh && reply.hasHead ? HeadOrientation(reply.headRotation) : null;
        if (head.HasValue) stableHead = headFilter.Step(head.Value, SampleTime);
        else { stableHead = null; headFilter.Reset(); }
        if (fresh && (reply.valid || (ValidateForArtwork && reply.hasEyes))) lastFaceTime = SampleTime;
        decisionPoint = null;
        LastRejectionReason = !fresh ? "stale" : !reply.valid ? reply.reason :
            !IsCalibrated ? "calibrating" : "outside-display";
        rawGaze = smoothedGaze = null;
        interactionGaze = surveyPoint = null;
        if (!IsCalibrated || !reply.valid || !reply.calibrated || !fresh) return;
        var position = new Vector2(.5f + reply.x, .5f - reply.y);
        if (!float.IsFinite(position.x) || !float.IsFinite(position.y)) return;
        // The accuracy check also measures fresh raw positions outside the game screen.
        if (reply.ageAtRead <= .15) rawGaze = position;
        if (position.x < 0 || position.y < 0 || position.x > 1 || position.y > 1) return;
        decisionPoint = position;
        // The paired path collects through SurveyFrameChecked and its own
        // dwell filter. Do not also feed the generic decision path.
        if (FriendTrial) decisionPoint = null;
        LastRejectionReason = "";
        if (rawGaze.HasValue)
            smoothedGaze = cursorFilter.Step(position, SampleTime, viewportWidth, TrackingHeightPixels);
        surveyPoint = surveyFilter.Step(position, SampleTime);
        interactionGaze = slowCursor.Step(position, SampleTime, viewportWidth, TrackingHeightPixels);
    }

    void UpdateEyeInstruction()
    {
        Status = eyeStep == 0 ? "평소처럼 눈을 뜨고 가운데 빛을 보세요." :
            eyeStep == 1 ? "머리는 편하게 두고 아래쪽 빛을 보세요." :
            "눈을 편하게 감고 다섯을 센 뒤 다시 떠 주세요.";
    }

    void BeginCheck()
    {
        Phase = Stage.Validating;
        checkTotal = checkValid = checkHits = 0;
        checkHorizontalMisses = checkVerticalMisses = 0;
        pointStarted = Now;
        lastCheckSample = double.NegativeInfinity;
        Status = $"시선 위치 확인 {checkIndex + 1}/{checkTargets.Length} · 빛을 바라봐 주세요.";
    }

    void ObserveCheck(UniGazeReply reply)
    {
        if (reply.sampleTime < pointStarted + .65 || reply.sampleTime <= lastCheckSample) return;
        lastCheckSample = reply.sampleTime;
        checkTotal++;
        if (!reply.valid || !reply.calibrated || reply.ageAtRead > .25) return;
        Vector2 offset = new Vector2(.5f + reply.x, .5f + reply.y) - checkTargets[checkIndex];
        checkValid++;
        bool xInside = Mathf.Abs(offset.x) <= .047f;
        bool yInside = Mathf.Abs(offset.y) <= .085f;
        if (!xInside) checkHorizontalMisses++;
        if (!yInside) checkVerticalMisses++;
        if (xInside && yInside) checkHits++;
        if (checkValid < 8 || reply.sampleTime - pointStarted < 1.35) return;
        float elapsed = (float)(reply.sampleTime - pointStarted - .65);
        if (checkHits < Mathf.CeilToInt(.8f * checkValid) ||
            checkValid < Mathf.CeilToInt(.6f * checkTotal) || checkValid / elapsed < 4f)
        {
            RetryCheck();
            return;
        }
        if (checkIndex == checkTargets.Length - 1)
        {
            Phase = Stage.Tracking;
            Status = "시선 위치 확인 완료";
        }
        else { checkIndex++; checkRetry = 0; BeginCheck(); }
    }

    void RetryCheck()
    {
        string issue = checkValid < 8 || checkValid < Mathf.CeilToInt(.6f * checkTotal)
            ? "눈을 안정적으로 읽기 어렵습니다."
            : checkVerticalMisses > checkHorizontalMisses ? "위아래 위치의 오차가 큽니다."
            : checkHorizontalMisses > checkVerticalMisses ? "좌우 위치의 오차가 큽니다."
            : checkValid == checkHits ? "새 시선 측정이 충분히 자주 들어오지 않습니다." : "시선 위치의 오차가 큽니다.";
        Debug.LogWarning($"[UniGaze] Position check {checkIndex + 1}/{checkTargets.Length}: {issue} " +
            $"valid={checkValid}/{checkTotal} inside={checkHits} xMiss={checkHorizontalMisses} yMiss={checkVerticalMisses}");
        if (checkRetry++ == 0)
        {
            BeginCheck();
            Status = $"시선 위치 다시 확인 {checkIndex + 1}/{checkTargets.Length} · 빛을 편하게 바라보세요.";
        }
        else Fail($"시선 위치 {checkIndex + 1}/{checkTargets.Length} · {issue} 카메라 위치와 조명을 확인하고 다시 보정하거나 2번으로 마우스를 선택하세요.");
    }

    public static Quaternion? HeadOrientation(float[] r)
    {
        if (r == null || r.Length != 9) return null;
        foreach (float component in r) if (!float.IsFinite(component)) return null;
        // The model's +Z points back into the head and +Y points down. Using both columns
        // in participant coordinates makes a right/up turn yield +X/+Y relative drag.
        var forward = new Vector3(r[2], r[5], r[8]);
        var up = new Vector3(r[1], r[4], r[7]);
        if (forward.sqrMagnitude < .01f || Vector3.Cross(forward, up).sqrMagnitude < .01f) return null;
        return Quaternion.LookRotation(forward, up);
    }

}
