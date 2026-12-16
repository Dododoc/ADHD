using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public sealed class ExhibitionCalibration : MonoBehaviour
{
    [Tooltip("Enabled scene to open after the last particles fade. Leave empty for an On Completed handoff or a black ending.")]
    public string nextScene = "";
    [Tooltip("Called once after the ninth release and fit evaluation. The live tracker survives a scene change.")]
    public UnityEvent onCompleted = new UnityEvent();
    [Tooltip("Use the timed calibration for FlowFinal. Disable to compare the original pass.")]
    public bool timedArtworkCalibration = true;
    [Tooltip("어두운 얼굴은 카메라 원본 해상도에서 눈 주변 특징점을 읽습니다.")]
    public bool refineDimFaceLandmarks = true;
    [Tooltip("어두운 영상의 JPEG 품질을 96으로 높이는 비교 옵션입니다. 기본값은 88입니다.")]
    public bool preserveDarkFrameDetail;

    const string FinalScene = "Assets/_Project/Scenes/EyeTrackingDevelopment.unity";
    static string skippedScene;

    internal enum PointerMode { EyeTracking, Mouse }

    internal static PointerMode? ReadModeKey()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        if (keyboard == null) return null;
        if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) return PointerMode.Mouse;
        if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) return PointerMode.EyeTracking;
#else
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) return PointerMode.Mouse;
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) return PointerMode.EyeTracking;
#endif
        return null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetNavigation()
    {
        skippedScene = null;
    }

    internal static bool ConsumeSkip(string scenePath)
    {
        bool skipped = string.Equals(skippedScene, scenePath, StringComparison.Ordinal);
        skippedScene = null;
        return skipped;
    }

    enum Passage { Invitation, Preparing, Instruction, FirstPoint, Following, MouseFollowing, Complete, Retry }
    const float HandoffDuration = .85f;
    const float FirstPointHold = 2f;
    const float FaceLossGrace = 2f;
    public UniGazeTracker Tracker { get; private set; }
    ICalibrationParticles particles;
    ExhibitionParticleWords words;
    ExhibitionParticleWords connecting;
    ExhibitionPreparationArt preparationArt;
    Passage passage;
    double updated, burstEnds, retryAt;
    float preparationAge, readiness, stageAge, faceMissingAge;
#if UNITY_EDITOR
    double firstRingPaint;
    double visitorRingClosed = -1;
#endif
    double visitStarted = -1, warmStarted = -1, firstCueStarted;
    bool startAfterWarmup;
    const double WarmupLimit = 30;
    bool useBaselineOverride;
    bool TimedMode => IsFlowCalibration && timedArtworkCalibration && !Tracker.extendedCalibrationDiagnostics &&
        !useBaselineOverride;
    bool ExhibitionEntry => UniGazeTracker.Exhibition && IsFlowCalibration && Tracker.FullVisit &&
        returnToArtwork == null && !TimedMode;
    bool PrepareInAdvance => TimedMode || (ExhibitionEntry && !Application.isBatchMode);
    const float FaceSeen = .62f;
    bool logFirstRing;
    double lastViewerFrame = -1;
    int eyeFrames;
    double lastEyeFrame = -1;
    int startCameraFrame;
    bool panel;
    PointerMode mode;
    Action<PointerMode> returnToArtwork;
    float mouseHold;
    int mousePointIndex;
    double cameraHintUntil;
    const string CameraMissing = "연결된 카메라가 없습니다. 마우스로 계속할 수 있어요.";
    Vector2 invitationCenter;
    bool IsFlowCalibration => nextScene == FinalScene || nextScene == FlowFinalOriginal.FlowRehearsal.ArtworkScene ||
                              returnToArtwork != null;
    bool IsMouseInvitation => mode == PointerMode.Mouse && passage == Passage.Invitation;
    const float MouseStartHold = .85f;
    const float MousePointHold = .65f;
    Vector2 MouseTarget => ToPixels(Tracker.GetCalibrationTarget(mousePointIndex));
    Vector2 FirstEyeTarget => Tracker.UsesExtendedChecks ? Center : ToPixels(Tracker.FirstCalibrationTarget);
    WebCamDevice[] cameras = Array.Empty<WebCamDevice>();
    string preferredCamera, details, retryHint;
    static string operatorCamera;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOperatorCamera() => operatorCamera = null;
    Font font;
    GUIStyle hint, operatorText, operatorButton;
    static double Now => Time.realtimeSinceStartupAsDouble;
    FlowSurveyValidation.TransitionCheck beforeTransition;
    static float Radius => Mathf.Clamp(Mathf.Min(Screen.width, Screen.height) * .026f, 12f, 49f);
    static float InvitationRadius => Radius * 1.45f;
    static Vector2 Center => new Vector2(Screen.width * .5f, Screen.height * .5f);
    static Vector2 ToPixels(Vector2 normalized) =>
        Vector2.Scale(normalized, new Vector2(Screen.width, Screen.height));

    void Awake()
    {
        var modeAsset = Resources.Load<TextAsset>("FlowGazeMode");
        useBaselineOverride = FlowFinalOriginal.FlowRehearsal.Exhibition || modeAsset == null ||
            !string.Equals(modeAsset.text.Trim(), "enhanced", StringComparison.OrdinalIgnoreCase) ||
            Environment.GetEnvironmentVariable("FLOW_GAZE_BASELINE") == "1";
#if UNITY_EDITOR
        useBaselineOverride |= UnityEditor.SessionState.GetBool("FlowFinal.LiveGaze.OriginalForPlay", false);
#endif
        Tracker = FindFirstObjectByType<UniGazeTracker>();
        if (!Tracker)
        {
            var rig = new GameObject("UniGaze Session");
            DontDestroyOnLoad(rig);
            Tracker = rig.AddComponent<UniGazeTracker>();
        }
        else Tracker.StopCamera();
        Tracker.TrackingHeightFraction = 1f;
        Tracker.PointTransitionSeconds = ExhibitionParticleTarget.FlightDuration;
        Tracker.FullVisit = FlowFinalOriginal.FlowRehearsal.Enabled;
        if (Tracker.FullVisit) Tracker.SurveyFrameChecked+=RecordBeforeHandoff;
        Tracker.CalibrationPointAccepted += PointAccepted;
        if (UniGazeTracker.FriendTrial)
            particles = new FriendCalibrationTarget();
        else
            particles = new ExhibitionParticleTarget();
    }

    void Start()
    {
        if (PrepareInAdvance && passage == Passage.Invitation && mode == PointerMode.EyeTracking)
            WarmInvitation();
    }

    void RecordBeforeHandoff(UniGazeReply reply)
    {
        if (InPrelude && ExhibitionEntry && Tracker.Phase == UniGazeTracker.Stage.Preview)
        {
            // A blink can interrupt the eye samples while the same viewer is
            // still seated. Presence keeps the introduction, never the eye count.
            bool present = reply.ok && reply.seatTracking && reply.HasViewer &&
                reply.ageAtRead >= 0 && reply.ageAtRead <= .25;
            if (present && reply.sampleTime > lastViewerFrame) lastViewerFrame = reply.sampleTime;
            if (!present || !reply.valid)
            {
                eyeFrames = 0;
            }
            else if (reply.sampleTime > lastEyeFrame)
            {
                eyeFrames = reply.sampleTime - lastEyeFrame > .35 ? 1 : Mathf.Min(3, eyeFrames + 1);
                lastEyeFrame = reply.sampleTime;
            }
        }
        if (beforeTransition != null)
        {
            beforeTransition.ReadProbe(reply);
            if (!FlowFinalOriginal.FlowRehearsal.Exhibition)
                FlowFinalOriginal.FlowRehearsal.Note("TR_FRAME "+FlowSurveyValidation.FrameState(reply));
        }
    }
    void WarmInvitation()
    {
        if (Tracker.Phase == UniGazeTracker.Stage.Error) Tracker.StopCamera();
        warmStarted = Now;
        Tracker.WarmExhibitionModel();
    }

    internal void BeginOverlay(Action<PointerMode> resume)
    {
        returnToArtwork = resume;
        StartPassage();
    }

    void OnDestroy()
    {
        if (Tracker)
        {
            if (passage != Passage.Complete) EndTrial("cancelled");
            Tracker.SurveyFrameChecked-=RecordBeforeHandoff;
            Tracker.CalibrationPointAccepted -= PointAccepted;
            if (passage != Passage.Complete) Tracker.StopCamera();
        }
        particles?.Dispose();
        words?.Dispose();
        connecting?.Dispose();
        preparationArt?.Dispose();
        if (font) Destroy(font);
    }

    void RefreshCameras()
    {
        cameras = WebCamTexture.devices;
        if (cameras.Length == 0) return;
        string requested = IsFlowCalibration ? operatorCamera : preferredCamera;
        int index = Array.FindIndex(cameras, c => string.Equals(c.name, requested, StringComparison.OrdinalIgnoreCase));
        if (index < 0 && IsFlowCalibration)
            index = PreferredExhibitionCamera(Array.ConvertAll(cameras, device => device.name));
        if (index < 0)
            index = Array.FindIndex(cameras, c => c.name.Replace("-", "").Replace(" ", "")
                .IndexOf("LXV11", StringComparison.OrdinalIgnoreCase) >= 0);
        Tracker.cameraIndex = Mathf.Max(0, index);
        preferredCamera = cameras[Tracker.cameraIndex].name;
    }

    // Unity exposes device names but does not flag virtual Windows cameras.
    static int PreferredExhibitionCamera(string[] names)
    {
        int chosen = -1, best = int.MaxValue;
        for (int i = 0; i < names.Length; i++)
        {
            string name = (names[i] ?? "").ToLowerInvariant().Replace(" ", "").Replace("-", "");
            int rank;
            if (name.Contains("logicapture") || name.Contains("logitechcapture") ||
                name.Contains("virtual") || name.Contains("manycam") || name.Contains("snapcamera"))
                rank = 4;
            else if (name.Contains("kiyo")) rank = 0;
            else if (name.Contains("c920") || name.Contains("logi")) rank = 1;
            else if (name.Contains("lxv11")) rank = 2;
            else rank = 3;
            if (rank >= best) continue;
            best = rank;
            chosen = i;
        }
        return chosen;
    }

    void StartPassage()
    {
        // The keyboard can also request tracking while the model is cold.
        // Keep the existing in-artwork overlay and non-timed paths independent.
        if (returnToArtwork == null && TimedMode && !Tracker.ModelReady)
        {
            if (mode == PointerMode.Mouse || Tracker.Phase == UniGazeTracker.Stage.Error)
            {
                ReturnToInvitation(false);
                mode = PointerMode.EyeTracking;
                WarmInvitation();
            }
            startAfterWarmup = true;
            return;
        }
        startAfterWarmup = false;
        mode = PointerMode.EyeTracking;
        Tracker.ValidateForArtwork = IsFlowCalibration;
        // The original path takes six fresh samples after .85 s, then fits
        // without the one-pass validation or separate eye tasks.
        if (UniGazeTracker.FriendTrial) Tracker.ValidateForArtwork = false;
        visitStarted = Now;
#if UNITY_EDITOR
        firstRingPaint = -1;
        visitorRingClosed = -1;
#endif
        if (IsFlowCalibration) Debug.Log($"[FlowCalibrationTrial] mode={(TimedMode ? "B" : "A")} event=start modelReady={Tracker.ModelReady} comparison={Tracker.IsWordComparison}");
        updated = Now;
        burstEnds = 0;
        preparationAge = readiness = stageAge = faceMissingAge = 0f;
        eyeFrames = 0;
        lastEyeFrame = -1;
        lastViewerFrame = -1;
        logFirstRing = ExhibitionEntry;
        details = retryHint = null;
        passage = Passage.Preparing;
        // Show the opening before a webcam driver can block its first frame.
        startCameraFrame = Time.frameCount + 2;
    }

    void OpenSelectedCamera()
    {
        RefreshCameras();
        if (cameras.Length == 0)
        {
            details = "연결된 웹캠이 없습니다.";
            retryHint = "카메라를 연결하고 빛을 다시 눌러주세요.";
            AllowRetry();
        }
        else
        {
            Tracker.StartCamera(preferredCamera);
            Tracker.SetVisitDeadline(TimedMode ? visitStarted + 30 : 0, refineDimFaceLandmarks, preserveDarkFrameDetail);
        }
    }

    void PointAccepted(int index, Vector2 target)
    {
#if UNITY_EDITOR
        if (Tracker.FullVisit) FlowFinalOriginal.FlowRehearsal.Note($"POINT accepted={index+1}/{Tracker.PointCount}");
#endif
        // The tracker has advanced its index before notifying us.
        Vector2? destination = index + 1 < Tracker.PointCount ? Tracker.CalibrationTargetPixels : (Vector2?)null;
        FlyParticles(ToPixels(target), Radius, destination);
    }

    void FlyParticles(Vector2 source, float radius, Vector2? destination)
    {
        particles.Burst(source, radius, destination);
        burstEnds = Now + (destination.HasValue ? ExhibitionParticleTarget.FlightDuration : ExhibitionParticleTarget.BurstDuration);
    }

    void Update()
    {
        if (passage == Passage.Complete) return;
        if (IsFlowCalibration)
        {
            var requested = ReadModeKey();
            if (requested == PointerMode.Mouse)
            {
                if (returnToArtwork != null)
                {
                    ContinueWithMouse();
                    return;
                }
                if (mode != PointerMode.Mouse)
                {
                    ReturnToInvitation(false);
                    mode = PointerMode.Mouse;
                    invitationCenter = Center;
                    updated = Now;
                }
            }
            else if (requested == PointerMode.EyeTracking && (CanStart || mode == PointerMode.Mouse))
            {
                if (mode == PointerMode.Mouse && WebCamTexture.devices.Length == 0)
                    cameraHintUntil = Now + 4;
                else StartPassage();
            }
        }
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.leftArrowKey.wasPressedThisFrame && HandleNavigation(KeyCode.LeftArrow)) return;
            if (keyboard.rightArrowKey.wasPressedThisFrame && HandleNavigation(KeyCode.RightArrow)) return;
            if (keyboard.f2Key.wasPressedThisFrame) TogglePanel();
        }
        // New-input-only players don't deliver pointer or keyboard events to IMGUI.
        // Use at most one pointer edge even when touch is also emulated as a mouse.
        Vector2? press = null;
        var touch = Touchscreen.current;
        var pen = Pen.current;
        var mouse = Mouse.current;
        if (touch != null && touch.primaryTouch.press.wasPressedThisFrame) press = touch.primaryTouch.position.ReadValue();
        else if (pen != null && pen.tip.wasPressedThisFrame) press = pen.position.ReadValue();
        else if (mouse != null && mouse.leftButton.wasPressedThisFrame) press = mouse.position.ReadValue();
        if (press.HasValue) HandlePress(new Vector2(press.Value.x, Screen.height - press.Value.y));
#endif
        double now = Now;
        if (beforeTransition != null)
        {
            if (!beforeTransition.Finished(now,Tracker && Tracker.CalibrationFinished)) return;
            if (!Tracker || !Tracker.CalibrationFinished)
            {
                if (Tracker) ContinueWithMouse("transition-lost");
                else Complete(PointerMode.Mouse);
                return;
            }
            if (FlowFinalOriginal.FlowRehearsal.Paired)
                FlowFinalOriginal.FlowRehearsal.SetPre(beforeTransition);
            beforeTransition = null;
            FlowSurveyValidation.TransitionCheck.Log($"TR_HANDOFF {now:F6}");
            Complete(PointerMode.EyeTracking);
            return;
        }
        if (passage == Passage.Invitation && TimedMode && !IsMouseInvitation)
        {
            if (Tracker.ModelReady)
            {
                if (startAfterWarmup) StartPassage();
            }
            else if (Tracker.Phase == UniGazeTracker.Stage.Error || now - warmStarted >= WarmupLimit)
            {
                Debug.LogWarning($"[FlowCalibrationTrial] warmup failed before invitation: {Tracker.Status}");
                ReturnToInvitation(false);
                mode = PointerMode.Mouse;
                retryHint = "시선 추적 준비가 지연되어 마우스로 전환했어요. 1번으로 다시 시도할 수 있어요.";
            }
        }
        bool trackingReady = Tracker.CalibrationFinished &&
            (!TimedMode || Tracker.IsWordComparison || Tracker.GazeCoverage != "full" || Tracker.DecisionGaze.HasValue);
#if UNITY_EDITOR
        if (passage == Passage.Following && Tracker.VisitorTrial && Tracker.VisitorState == "expired")
        {
            details = "보정 중 관람자 추적이 끊겨 마우스로 진행합니다.";
            AllowRetry("visitor-lost");
            return;
        }
#endif
        if (visitStarted >= 0 && TimedMode && (InPrelude || passage == Passage.Following) &&
            now > visitStarted + 30)
        {
            if (passage == Passage.Following && trackingReady)
            {
                Finish();
                return;
            }
            details = $"30초 안에 작품에 사용할 시선 좌표를 확보하지 못했습니다. phase={Tracker.Phase} completed={Tracker.PointIndex}/{Tracker.PointCount} samples={Tracker.PointSampleCount}";
            AllowRetry("timeout");
            return;
        }
        float dt = Mathf.Min(.1f, (float)(now - updated));
        updated = now;
        if (IsMouseInvitation && !panel)
            UpdateMouseInvitation(dt);
        else if (passage == Passage.MouseFollowing && now >= burstEnds)
        {
            if (mousePointIndex == Tracker.PointCount) ContinueWithMouse();
            else if (!panel) UpdateMousePoint(dt);
        }
        else if (InPrelude) UpdatePreparation(dt);
        else if (passage == Passage.Following)
        {
            if (Tracker.Phase == UniGazeTracker.Stage.Error) { AllowRetry(); return; }
            if (trackingReady && now >= burstEnds) Finish();
        }
    }

    static Vector2? ReadMouse()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            Vector2 screen = Mouse.current.position.ReadValue();
            return new Vector2(screen.x, Screen.height - screen.y);
        }
#else
        if (Input.mousePresent)
        {
            Vector2 screen = Input.mousePosition;
            return new Vector2(screen.x, Screen.height - screen.y);
        }
#endif
        return null;
    }

    static bool NearTarget(Vector2 pointer, Vector2 target, float radius)
        => (pointer - target).sqrMagnitude <= radius * radius;

    void UpdateMouseInvitation(float dt)
    {
        var pointer = ReadMouse();
        Vector2 offset = pointer.HasValue ? pointer.Value - Center : Vector2.zero;
        bool near = pointer.HasValue && NearTarget(pointer.Value, Center, InvitationRadius * 1.2f);
        Vector2 target = Center + (near ? offset * .22f : Vector2.zero);
        invitationCenter = Vector2.Lerp(invitationCenter, target, 1f - Mathf.Exp(-12f * dt));
        mouseHold = near ? mouseHold + dt : 0f;
        if (mouseHold >= MouseStartHold) BeginMousePoints();
    }

    void BeginMousePoints()
    {
        if (!CanLoadNextScene()) return;
        mousePointIndex = 0;
        mouseHold = 0f;
        passage = Passage.MouseFollowing;
        FlyParticles(invitationCenter, InvitationRadius, MouseTarget);
    }

    void UpdateMousePoint(float dt)
    {
        var pointer = ReadMouse();
        bool near = pointer.HasValue && NearTarget(pointer.Value, MouseTarget, Radius * 1.25f);
        mouseHold = near ? mouseHold + dt : 0f;
        if (mouseHold >= MousePointHold) AcceptMousePoint();
    }

    void AcceptMousePoint()
    {
        Vector2 source = MouseTarget;
        mousePointIndex++;
        mouseHold = 0f;
        FlyParticles(source, Radius, mousePointIndex < Tracker.PointCount ? MouseTarget : (Vector2?)null);
    }

    void UpdatePreparation(float dt)
    {
        preparationAge += dt;
        if (startCameraFrame >= 0)
        {
            if (Time.frameCount < startCameraFrame) return;
            startCameraFrame = -1;
            OpenSelectedCamera();
            if (passage != Passage.Preparing) return;
        }
        if (Tracker.Phase == UniGazeTracker.Stage.Error) { AllowRetry(); return; }
        bool modelReady = Tracker.Phase == UniGazeTracker.Stage.Preview;
        bool ready = modelReady && Tracker.HasCameraFrame && Tracker.FaceReady;
        if (ExhibitionEntry)
        {
            if (Now - lastEyeFrame > .35) eyeFrames = 0;
            ready &= eyeFrames == 3 && Tracker.VisitorState == "locked";
        }
        if (TimedMode)
        {
#if UNITY_EDITOR
            if (Tracker.VisitorTrial)
            {
                // Hold the original orbit at the centre until the eighth frame has
                // actually returned. Only then let it travel to the first light.
                bool locked = ready && Tracker.VisitorState == "locked" && Tracker.RingProgress == 1f;
                if (Tracker.VisitorState == "expired" || (!locked && Tracker.VisitorTimedOut))
                {
                    details = "관람자를 안정적으로 구분할 수 없어 마우스로 진행합니다.";
                    AllowRetry("visitor-unconfirmed");
                    return;
                }
                passage = Passage.FirstPoint;
                if (!locked)
                {
                    visitorRingClosed = -1;
                    // Keep the orbit visible as the visitor settles. Never show a complete
                    // ring until the tracker has actually locked.
                    float target = .30f + .60f * Tracker.RingProgress;
                    readiness = Mathf.MoveTowards(readiness, target, dt * (target > readiness ? 3f : .60f));
                    stageAge = 0f;
                    return;
                }
                readiness = 1f;
                if (visitorRingClosed < 0)
                {
                    visitorRingClosed = Now;
                    Debug.Log(FormattableString.Invariant($"[FlowCalibrationTrial] event=ring-locked elapsed={Now-visitStarted:F3}"));
                }
                // Leave the complete ring visible before the normal .85 s handoff.
                // Reclaim late acquisition time only from the approach to light 1.
                // Do not shorten any fixation or any of the eight flights between lights.
                float approach = Mathf.Clamp(2.45f - (float)(visitorRingClosed - visitStarted) - .12f,
                                             .18f, HandoffDuration);
                stageAge = Mathf.Max(0f, (float)(Now - visitorRingClosed) - .12f) * HandoffDuration / approach;
                if (stageAge >= HandoffDuration && Tracker.BeginCalibration())
                {
                    Tracker.VisitorRingVisible = false;
                    double visible = firstRingPaint < 0 ? -1 : Now - firstRingPaint;
                    Debug.Log(FormattableString.Invariant($"[FlowCalibrationTrial] event=ring-end elapsed={Now-visitStarted:F3} paintedSeconds={visible:F3}"));
                    Debug.Log(FormattableString.Invariant($"[FlowCalibrationTrial] event=visitor-ready elapsed={Now-visitStarted:F3}"));
                    firstCueStarted = Now;
                    passage = Passage.Following;
                }
                return;
            }
#endif
            // Hand off to the first stationary light while the camera opens. Its cue and
            // exposure settling share the same time; only fresh post-settle frames train.
            readiness = Mathf.MoveTowards(readiness, ready ? 1f : .35f, dt);
            if (passage == Passage.Preparing) { passage = Passage.FirstPoint; stageAge = 0f; }
            stageAge += dt;
            if (stageAge >= HandoffDuration && ready && Tracker.BeginCalibration())
            {
                firstCueStarted = Now - (stageAge - HandoffDuration);
                passage = Passage.Following;
            }
            return;
        }
        if (passage == Passage.Preparing)
        {
            float level = ready ? 1f : .08f + (Tracker.HasCameraFrame ? .32f : 0f) + (modelReady ? .34f : 0f);
            if (ExhibitionEntry && !ready)
                level = Tracker.VisitorState == "locked" ? .68f + .1f * Mathf.Min(2, eyeFrames) :
                    Tracker.VisitorState == "acquiring" ? FaceSeen : Tracker.HasCameraFrame ? .38f : .25f;
            readiness = Mathf.MoveTowards(readiness, level, dt * (ExhibitionEntry ? 1.65f : 1f));
            if (ready && readiness >= 1f)
            {
                if (ExhibitionEntry)
                    Debug.Log(FormattableString.Invariant($"[FlowEntry] eyes ready after {Now - visitStarted:F3}s"));
                stageAge = 0f;
                passage = returnToArtwork != null ? Passage.FirstPoint : Passage.Instruction;
                if (UniGazeTracker.FriendTrial) passage = Passage.Instruction;
            }
            return;
        }

        // A blink shouldn't interrupt reading. If the visitor steps away, give the
        // next person the whole introduction before accepting calibration samples.
        bool present = ExhibitionEntry
            ? modelReady && Tracker.HasCameraFrame && Tracker.VisitorState == "locked" &&
                lastViewerFrame >= 0 && Now - lastViewerFrame <= .5
            : ready;
        faceMissingAge = present ? 0f : faceMissingAge + dt;
        if (faceMissingAge >= FaceLossGrace)
        {
            faceMissingAge = stageAge = 0f;
            if (ExhibitionEntry) readiness = .25f;
            passage = Passage.Preparing;
            return;
        }

        stageAge += dt;
        if (passage == Passage.Instruction)
        {
            if (stageAge >= ExhibitionParticleWords.Duration)
            {
                stageAge = 0f;
                passage = Passage.FirstPoint;
            }
            return;
        }
        if (stageAge >= HandoffDuration + FirstPointHold && ready && Tracker.BeginCalibration())
        {
            passage = Passage.Following;
            if (ExhibitionEntry) Debug.Log(FormattableString.Invariant($"[FlowEntry] calibration started after {Now-visitStarted:F3}s"));
        }
    }

    void EndTrial(string outcome)
    {
        if (IsFlowCalibration && visitStarted >= 0)
        {
            string handoff = Tracker.IsWordComparison && Tracker.CalibrationFinished ? " handoff=word-comparison" : "";
            Debug.Log(FormattableString.Invariant($"[FlowCalibrationTrial] mode={(TimedMode ? "B" : "A")} event=end outcome={outcome} elapsed={Now - visitStarted:F3} coverage={Tracker.GazeCoverage}{handoff}"));
        }
        visitStarted = -1;
    }

    void AllowRetry(string outcome = "unavailable")
    {
        // A failed first calibration must not silently launch the artwork
        // for the next visitor. Operator-requested mouse mode remains available.
        if (FlowFinalOriginal.FlowRehearsal.Exhibition && IsFlowCalibration &&
            returnToArtwork == null && visitStarted >= 0)
        {
            Debug.LogWarning($"[FlowCalibrationTrial] {details ?? Tracker.Status}");
            EndTrial(outcome);
            ReturnToInvitation();
            retryHint = "시선 보정을 마치지 못했어요. 다시 시작해 주세요.";
            retryAt = Now;
            return;
        }
#if UNITY_EDITOR
        // A rehearsal without a stream cannot measure gaze. Leave the invitation
        // available, keeping the normal exhibition and explicit mouse paths intact.
        if (FlowFinalOriginal.FlowRehearsal.Report.Length != 0 && IsFlowCalibration &&
            (InPrelude || passage == Passage.Following) && visitStarted >= 0 && outcome == "unavailable")
        {
            details ??= Tracker.Status;
            Debug.LogWarning($"[FlowCalibrationTrial] {details}");
            bool duringPoints=passage==Passage.Following;
            EndTrial(duringPoints ? "calibration-retry" : "camera-retry");
            Tracker.StopCamera();
            retryHint = duringPoints ? "시선 보정이 중단됐어요. 빛을 눌러 다시 시작해 주세요." :
                "카메라 연결과 다른 앱의 미리보기를 확인한 뒤 빛을 다시 눌러주세요.";
            retryAt = Now;
            passage = Passage.Retry;
            return;
        }
#endif
        if (IsFlowCalibration && visitStarted >= 0)
        {
            Debug.LogWarning($"[FlowCalibrationTrial] {details ?? Tracker.Status}");
            ContinueWithMouse(outcome);
            return;
        }
        details = details ?? Tracker.Status;
        retryHint = retryHint ?? details ?? "시선 보정을 다시 시작하려면 빛을 눌러주세요.";
        EndTrial(outcome);
        retryAt = Now;
        passage = Passage.Retry;
    }

    bool HandleNavigation(KeyCode key)
    {
        if (passage == Passage.Complete) return false;
        if (key == KeyCode.LeftArrow)
        {
            if (passage == Passage.Invitation) return false;
            ReturnToInvitation();
            return true;
        }

        if (key != KeyCode.RightArrow || (returnToArtwork == null && !CanLoadNextScene())) return false;
        ContinueWithMouse();
        return true;
    }

    void ReturnToInvitation(bool warm = true)
    {
        CancelTransition();
        startAfterWarmup = false;
        EndTrial("cancelled");
        Tracker.StopCamera();
        warmStarted = -1;
        startCameraFrame = -1;
        passage = Passage.Invitation;
        panel = false;
        details = retryHint = null;
        mouseHold = 0f;
        invitationCenter = Center;
        if (warm && PrepareInAdvance && mode == PointerMode.EyeTracking) WarmInvitation();
    }

    void ContinueWithMouse(string outcome = "cancelled")
    {
        EndTrial(outcome);
        Tracker.StopCamera();
        Complete(PointerMode.Mouse);
    }

    bool CanLoadNextScene()
    {
        if (string.IsNullOrWhiteSpace(nextScene)) return false;
        if (Application.CanStreamedLevelBeLoaded(nextScene)) return true;
        details = "다음 씬을 Build Profiles의 Scene List에 추가해 주세요. " + nextScene;
        Debug.LogWarning(details, this);
        return false;
    }

    void Finish()
    {
        if (FlowFinalOriginal.FlowRehearsal.Exhibition && Tracker.GazeCoverage != "original-fit")
        {
            ContinueWithMouse("unavailable-mouse");
            return;
        }
        if (IsFlowCalibration && !Tracker.IsWordComparison && Tracker.GazeCoverage != "full")
        {
            ContinueWithMouse(Tracker.GazeCoverage == "local" ? "partial-mouse" : "unavailable-mouse");
            return;
        }
        EndTrial(Tracker.GazeCoverage == "original-fit" ? "original-fit" :
            Tracker.GazeCoverage == "full" ? "usable" : Tracker.GazeCoverage == "local" ? "partial" : "unavailable");
        // The paired full visit keeps its first three measurements across the scene change.
        if (returnToArtwork == null && IsFlowCalibration && Tracker.IsWordComparison && FlowSurveyValidation.TransitionTrial &&
            (!FlowFinalOriginal.FlowRehearsal.Enabled || FlowFinalOriginal.FlowRehearsal.Paired))
        {
            beforeTransition = new FlowSurveyValidation.TransitionCheck(true,Now);
            return;
        }
        Complete(PointerMode.EyeTracking);
    }

    void Complete(PointerMode input)
    {
        CancelTransition();
        if (returnToArtwork == null) skippedScene = input == PointerMode.Mouse ? nextScene : null;
        passage = Passage.Complete;
        panel = false;
        if (input == PointerMode.EyeTracking) onCompleted?.Invoke();
        if (returnToArtwork != null)
        {
            var resume = returnToArtwork;
            returnToArtwork = null;
            resume(input);
            Destroy(gameObject);
        }
#if UNITY_EDITOR
        else if (FlowFinalOriginal.FlowRehearsal.Report.Length != 0 && nextScene==FinalScene)
        {
            FlowFinalOriginal.FlowRehearsal.Note($"HANDOFF mode={input} coverage={Tracker.GazeCoverage}");
            SceneManager.LoadSceneAsync(FlowFinalOriginal.FlowRehearsal.ArtworkScene,LoadSceneMode.Single);
        }
#endif
        else if (CanLoadNextScene()) SceneManager.LoadSceneAsync(nextScene, LoadSceneMode.Single);
    }

    void CancelTransition()
    {
        if (beforeTransition == null) return;
        beforeTransition = null;
        FlowSurveyValidation.TransitionCheck.Log($"TR_ABORT pre {Now:F6} cancelled");
        // EndTrial already closed the timed nine-point block. Also close the
        // optional comparison on a manual skip so it cannot mask mouse input.
        Debug.Log("[FlowCalibrationTrial] event=transition-cancelled");
    }

    void TogglePanel()
    {
        panel = !panel;
        if (panel && CanStart) RefreshCameras();
    }

    bool HandlePress(Vector2 position)
    {
        if (passage == Passage.Complete) return false;
        if (panel)
        {
            if (!PanelButton.Contains(position)) return false;
            if (CanStart)
            {
                RefreshCameras();
                if (cameras.Length > 1)
                {
                    Tracker.cameraIndex = (Tracker.cameraIndex + 1) % cameras.Length;
                    preferredCamera = cameras[Tracker.cameraIndex].name;
                    if (IsFlowCalibration) operatorCamera = preferredCamera;
                }
            }
            else
            {
                ReturnToInvitation();
                RefreshCameras();
            }
            return true;
        }
        if (passage == Passage.MouseFollowing)
        {
            if (Now < burstEnds || mousePointIndex >= Tracker.PointCount || !NearTarget(position, MouseTarget, Radius * 1.25f))
                return false;
            AcceptMousePoint();
            return true;
        }

        if (!CanStart) return false;
        // The whole invitation accepts a click in FlowFinal gaze mode. Mouse
        // calibration and the other scenes still use their original hit targets.
        bool startEyes = IsFlowCalibration && mode == PointerMode.EyeTracking && returnToArtwork == null;
        if (!startEyes && (!NearTarget(position, Center, InvitationRadius * 1.2f) || ShowingWarmup))
            return false;
        if (IsMouseInvitation) BeginMousePoints();
        else StartPassage();
        return true;
    }

    void OnGUI()
    {
#if !ENABLE_INPUT_SYSTEM || ENABLE_LEGACY_INPUT_MANAGER
        var ev = Event.current;
        if (ev.type == EventType.KeyDown && HandleNavigation(ev.keyCode)) ev.Use();
        else if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.F2)
        {
            TogglePanel();
            ev.Use();
        }
        else if (ev.type == EventType.MouseDown && ev.button == 0 && HandlePress(ev.mousePosition)) ev.Use();
#endif
        if (beforeTransition != null) { beforeTransition.Draw(Now); return; }
        // The scene camera clears to black. Release the artwork overlay for the next scene.
        if (passage == Passage.Complete)
        {
            if (panel) DrawOperatorPanel();
            return;
        }
        GUI.depth = -100;
        var previous = GUI.color;
        GUI.color = returnToArtwork == null ? Color.black : new Color(0, 0, 0, .91f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = previous;
        var center = Center;
        float radius = Radius;
        if (CanStart)
        {
            if (ShowingWarmup)
            {
                if (Now - warmStarted >= ExhibitionParticleWords.Duration)
                    DrawStatus(startAfterWarmup ? "시선 추적을 준비하고 있어요. 곧 보정을 시작합니다." :
                        "시선 추적을 준비하고 있어요. 빛이 나타나면 눌러 주세요.");
                else if (Event.current.type == EventType.Repaint)
                {
                    words ??= new ExhibitionParticleWords();
                    words.Draw((float)(Now - warmStarted));
                }
            }
            else
            {
                particles.DrawTarget(IsMouseInvitation ? invitationCenter : center, InvitationRadius,
                    IsMouseInvitation ? mouseHold / MouseStartHold : 1f);
                if (passage == Passage.Invitation && !IsMouseInvitation && retryHint != null && Now - retryAt < 2.5)
                    DrawStatus(retryHint, .8f);
                else if (IsFlowCalibration && !IsMouseInvitation && passage == Passage.Invitation && !panel)
                    DrawStatus("1번 키를 누르거나 화면을 클릭해 시선 추적을 시작해 주세요.", .8f);
            }
            if (passage == Passage.Retry) DrawStatus(retryHint, Mathf.Clamp01((float)(Now - retryAt) / .25f));
            else if (IsMouseInvitation && !string.IsNullOrEmpty(retryHint)) DrawStatus(retryHint);
        }
        else if (InPrelude)
        {
            var first = FirstEyeTarget;
            float handoff = passage == Passage.FirstPoint ? Mathf.Clamp01(stageAge / HandoffDuration) : 0f;
            if (Event.current.type == EventType.Repaint)
            {
#if UNITY_EDITOR
                if (firstRingPaint < 0 && handoff < 1f) firstRingPaint = Now;
#endif
                preparationArt ??= new ExhibitionPreparationArt();
                preparationArt.Draw(center, first, radius, preparationAge, readiness, handoff);
                if (logFirstRing)
                {
                    logFirstRing = false;
                    Debug.Log(FormattableString.Invariant($"[FlowEntry] ring after {Now-visitStarted:F3}s"));
                }
            }
            if (handoff > .8f)
                particles.DrawTarget(first, radius, 0f, Mathf.SmoothStep(0f, 1f, (handoff - .8f) / .2f));
            if (handoff >= 1f)
                particles.DrawFirstPointCue(first, radius, stageAge - HandoffDuration, FirstPointHold);
#if UNITY_EDITOR
            if (Tracker.VisitorTrial && preparationAge >= .6f &&
                (Tracker.VisitorState == "ambiguous" || Tracker.VisitorState == "off-seat"))
                DrawStatus("가운데 한 분만 카메라 가까이 앉아 주세요.", 1f);
#endif
            if (passage == Passage.Instruction && Event.current.type == EventType.Repaint)
            {
                words ??= new ExhibitionParticleWords();
                words.Draw(stageAge);
            }
            else if (passage == Passage.Preparing && ExhibitionEntry)
                DrawStatus(EntryStatus(), .92f);
            else if (passage == Passage.Preparing && !Tracker.FaceReady && preparationAge > .35f)
                DrawStatus(string.IsNullOrEmpty(Tracker.Status) ? "카메라를 준비하고 있습니다…" : Tracker.Status);
            if (ExhibitionEntry && Event.current.type == EventType.Repaint &&
                (passage == Passage.Preparing || (passage == Passage.Instruction && stageAge < .82f)))
            {
                // No extra delay. The caption follows the real lock into the existing cue.
                float age = (float)(Now - visitStarted);
                float alpha = passage == Passage.Preparing ? Mathf.SmoothStep(.64f, 1f, age / .21f)
                    : 1f - Mathf.SmoothStep(0f, 1f, stageAge / .82f);
                connecting ??= new ExhibitionParticleWords("EntryConnect");
                connecting.DrawCaption(age, alpha, .74f, .027f);
            }
        }
        else
        {
            particles.DrawBursts();
            if (passage == Passage.MouseFollowing && mousePointIndex < Tracker.PointCount && Now >= burstEnds)
                particles.DrawTarget(MouseTarget, Radius, mouseHold / MousePointHold);
            else if (Tracker.Phase == UniGazeTracker.Stage.MeasuringEyes || Tracker.Phase == UniGazeTracker.Stage.Validating)
            {
                particles.DrawTarget(ToPixels(Tracker.GuideTarget), radius, Tracker.GuideProgress);
                DrawStatus(Tracker.Status);
            }
            else if (Tracker.Phase == UniGazeTracker.Stage.Collecting && Now >= burstEnds)
                particles.DrawTarget(Tracker.CalibrationTargetPixels, radius, Tracker.PointSampleCount / (float)Tracker.RequiredPointSamples);
            else if (Tracker.Phase == UniGazeTracker.Stage.Resetting)
                particles.DrawTarget(FirstEyeTarget, radius, 0f);
            if (Tracker.WaitingOnPoint)
                DrawStatus($"얼굴을 카메라에 맞추고 이 빛을 조금 더 바라봐 주세요.   {Tracker.PointIndex+1}/{Tracker.PointCount}");
            if (TimedMode && passage == Passage.Following && Tracker.PointIndex == 0 &&
                Now - firstCueStarted < FirstPointHold)
                particles.DrawFirstPointCue(FirstEyeTarget, radius, (float)(Now - firstCueStarted), FirstPointHold);
        }
        if (IsFlowCalibration && global::ADHD.Ops.ExhibitOps.ShowOperatorHints) DrawModeHint();   // 12/16 전시 빌드에선 운영 글자 숨김 (운영 화면에 표시)
        if (Now < cameraHintUntil) DrawHint(CameraMissing, 4f - (float)(cameraHintUntil - Now));
        if (panel) DrawOperatorPanel();
    }

    string EntryStatus()
    {
        if (!Tracker.ModelReady)
            return "시선 추적을 준비하고 있어요. 정면을 바라봐 주세요.";
        if (Tracker.VisitorState == "ambiguous" || Tracker.VisitorState == "off-seat")
            return "가운데 한 분만 앉아 주세요.";
        if (Tracker.VisitorState == "locked")
            return "편하게 고리 가운데를 바라봐 주세요.";
        return "얼굴을 찾고 있어요. 정면을 바라봐 주세요.";
    }

    void DrawModeHint()
    {
        PrepareType();
        hint.fontSize = Mathf.RoundToInt(Mathf.Clamp(Screen.width * .016f, 13f, 28f));
        hint.normal.textColor = new Color(.76f, .77f, .8f, .82f);
        string text;
        if (passage == Passage.MouseFollowing)
            text = $"마우스로 빛을 따라가세요  ·  {Mathf.Min(mousePointIndex + 1, Tracker.PointCount)}/{Tracker.PointCount}\n1 시선 추적   ·   2 마우스";
        else if (IsMouseInvitation)
            text = "빛 위에 마우스를 잠시 올리거나 클릭해 시작하세요.\n1 시선 추적   ·   2 마우스";
        else if (returnToArtwork != null)
            text = "현재 장면의 시선 보정  ·  2 마우스로 돌아가기";
        else text = "1 시선 추적   ·   2 마우스";
        GUI.Label(new Rect(Screen.width * .08f, Screen.height * .84f, Screen.width * .84f, hint.fontSize * 3.5f), text, hint);
    }

    bool CanStart => passage == Passage.Invitation || passage == Passage.Retry;
    bool ShowingWarmup => passage == Passage.Invitation && TimedMode && !IsMouseInvitation && !Tracker.ModelReady;
    bool InPrelude => passage == Passage.Preparing || passage == Passage.Instruction || passage == Passage.FirstPoint;

    void PrepareType()
    {
        if (hint != null) return;
        font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Arial" }, 24);
        hint = new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.UpperCenter, wordWrap = true };
        hint.normal.textColor = new Color(.76f, .77f, .8f);
        operatorText = new GUIStyle(GUI.skin.label) { font = font, wordWrap = true };
        operatorButton = new GUIStyle(GUI.skin.button) { font = font };
    }

    void DrawStatus(string message, float alpha = 1f)
    {
        PrepareType();
        hint.normal.textColor = new Color(.76f, .77f, .8f, alpha);
        hint.fontSize = Mathf.RoundToInt(Mathf.Clamp(Screen.width * .017f, 13f, 32f));
        GUI.Label(new Rect(Screen.width * .08f, Screen.height * .12f, Screen.width * .84f, hint.fontSize * 3f), message, hint);
    }

    void DrawHint(string message, float age)
    {
        const float duration = 5f;
        if (age < 0f || age >= duration) return;
        float alpha = Mathf.SmoothStep(0, 1, age / .4f) * Mathf.SmoothStep(0, 1, (duration - age) / .75f);
        DrawStatus(message, alpha);
    }

    static float PanelScale => Mathf.Clamp(Mathf.Min(Screen.width / 900f, Screen.height / 600f), .65f, 2f);
    static Rect PanelArea => new Rect(6f, 6f, Mathf.Min(Screen.width - 12f, 530f * PanelScale),
        Mathf.Min(Screen.height - 12f, 214f * PanelScale));
    static Rect PanelButton
    {
        get
        {
            var area = PanelArea;
            float margin = 8f * PanelScale;
            float height = Mathf.Min(area.height * .35f, 38f * PanelScale);
            return new Rect(area.x + margin, area.yMax - margin - height, area.width - margin * 2f, height);
        }
    }

    void DrawOperatorPanel()
    {
        PrepareType();
        var area = PanelArea;
        var button = PanelButton;
        float scale = PanelScale;
        GUI.Box(area, GUIContent.none);
        operatorText.fontSize = operatorButton.fontSize = Mathf.RoundToInt(16 * scale);
        float titleHeight = 29f * scale;
        var title = new Rect(button.x, area.y + 5f * scale, button.width, titleHeight);
        GUI.Label(title, "운영 설정  ·  F2 닫기", operatorText);
        GUI.Label(new Rect(title.x, title.yMax, title.width, button.y - title.yMax), details ?? Tracker.Status, operatorText);
        if (passage == Passage.Complete) return;
        string action = CanStart ? "카메라  ·  " + (cameras.Length == 0 ? "다시 찾기" : preferredCamera) : "처음으로";
        GUI.Box(button, action, operatorButton);
    }
}
