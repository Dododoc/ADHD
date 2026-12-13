using ADHD.Flow;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>Routes the calibrated full-screen gaze to the two interactive surfaces in FlowFinal.</summary>
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(OriginalMediaArtFlow))]
public sealed class ExhibitionGazeRouting : MonoBehaviour
{
    const string CalibrationScene = "Assets/_Project/Scenes/EyeTrackingCalibration.unity";

    [SerializeField] LowerScreen lower;

    OriginalMediaArtFlow flow;
    UniGazeTracker tracker;
    ExhibitionCalibration.PointerMode mode;
    ExhibitionCalibration overlay;
    bool openingCalibration;
    float previousTimeScale;
    double cameraHintUntil;
    Font hintFont;
    GUIStyle hintStyle;
    GUIStyle diagnosticsStyle;
    [SerializeField] GazeVisualFilter visualFilter = new GazeVisualFilter();
    bool diagnostics;
    int lastEpoch = -1;
    double sampleFloor = double.NegativeInfinity;
    double lastDiagnosticSample = double.NaN;
    double diagnosticStart;
    int samples, validSamples;
    string rates = "";
    Vector2? measured;

    internal bool CameraAvailable => WebCamTexture.devices.Length > 0;

    void Awake()
    {
        flow = GetComponent<OriginalMediaArtFlow>();
        tracker = FindAnyObjectByType<UniGazeTracker>();
        mode = ExhibitionCalibration.ConsumeSkip(gameObject.scene.path)
            ? ExhibitionCalibration.PointerMode.Mouse : ExhibitionCalibration.PointerMode.EyeTracking;
        if (mode == ExhibitionCalibration.PointerMode.Mouse) SwitchToMouse();
        if (mode == ExhibitionCalibration.PointerMode.EyeTracking && (!tracker || !tracker.CalibrationFinished))
            OpenCalibration();
    }

    internal bool OpenCalibration()
    {
        if (openingCalibration) return true;
        // A full calibration scene starts a new visit. Invalidate the old fit
        // before loading so no gaze samples can cross the visitor handoff.
        if (tracker) tracker.StopCamera();
        if (!Application.CanStreamedLevelBeLoaded(CalibrationScene))
        {
            SwitchToMouse();
            Debug.LogError("Build Profiles의 Scene List에서 시선 보정 씬을 활성화해 주세요.", this);
            return false;
        }

        openingCalibration = true;
        SceneManager.LoadSceneAsync(CalibrationScene, LoadSceneMode.Single);
        foreach (var root in gameObject.scene.GetRootGameObjects())
            root.SetActive(false);
        return true;
    }

    void Update()
    {
        if (overlay) return;
        if (Keyboard.current != null && Keyboard.current.insertKey.wasPressedThisFrame)
        {
            diagnostics = !diagnostics;
            diagnosticStart = Time.realtimeSinceStartupAsDouble;
            samples = validSamples = 0;
            rates = "";
        }
        var art = flow.Artwork;
        if (art) art.RequireExplicitChoice = !flow.AutoPilot;
#if UNITY_EDITOR
        // During a combined survey, 1/2 belong to the answer row even before
        // the prompt appears. Preserve the calibration and exhibition shortcuts.
        var requested = art && art.CheckSurvey && tracker && tracker.IsWordComparison &&
            FlowSurveyValidation.NumericAnswers ? null : ExhibitionCalibration.ReadModeKey();
#else
        var requested = ExhibitionCalibration.ReadModeKey();
#endif
        if (requested.HasValue)
        {
            if (requested == ExhibitionCalibration.PointerMode.EyeTracking && (!tracker || !tracker.CalibrationFinished))
            {
                if (!CameraAvailable)
                {
                    SwitchToMouse();
                    cameraHintUntil = Time.realtimeSinceStartupAsDouble + 4;
                    return;
                }
                BeginCalibrationOverlay();
                return;
            }
            if (mode != requested.Value)
            {
                cameraHintUntil = 0;
                if (requested == ExhibitionCalibration.PointerMode.Mouse) SwitchToMouse();
                else
                {
                    ResetObservation();
                    mode = requested.Value;
                }
            }
            if (flow.AutoPilot) flow.AutoPilot = false;
        }

        if (mode == ExhibitionCalibration.PointerMode.Mouse || !art || !lower) return;
        if (tracker && tracker.Phase == UniGazeTracker.Stage.Error && !tracker.IsWordComparison)
        {
            SwitchToMouse();
            return;
        }
        if (tracker && lastEpoch != tracker.Epoch)
        {
            ResetObservation();
            lastEpoch = tracker.Epoch;
        }
        if (flow.AutoPilot) return;
        art.RequireExplicitChoice = true;
        art.SetMouseSuppressedForGaze(true);
        double captured = tracker ? tracker.SampleTime : double.NaN;
        measured = tracker && captured > sampleFloor ? tracker.DecisionGaze : null;
        if (diagnostics) CountObservations(captured);
        var camera = art.CompanionCamera;
        var screenPoint = Vector2.Scale(measured.GetValueOrDefault(), new Vector2(Screen.width, Screen.height));
        bool onUpper = measured.HasValue && camera && camera.pixelRect.Contains(screenPoint);
        Vector2 upperPoint = onUpper ? (Vector2)camera.ScreenToViewportPoint(screenPoint) : default;
        art.SetChoiceObservation(upperPoint, onUpper, captured);
        if (!onUpper) visualFilter.Reset();
        var visualPoint = onUpper ? visualFilter.Step(upperPoint, captured) : default;
        art.SetExternalPointer(visualPoint, onUpper, captured);
        Vector2 lowerPoint = default;
        bool onLower = measured.HasValue && !onUpper && lower.TryScreenPointInFrame(screenPoint, out lowerPoint);
        flow.SetLowerGaze(lowerPoint, onLower, captured);
    }

    void ResetObservation()
    {
        visualFilter.Reset();
        sampleFloor = Time.realtimeSinceStartupAsDouble;
        measured = null;
        samples = validSamples = 0;
        diagnosticStart = sampleFloor;
        lastDiagnosticSample = double.NaN;
        rates = "";
        if (flow && flow.Artwork) flow.Artwork.ResetGazeChoice();
    }

    void CountObservations(double captured)
    {
        double now = Time.realtimeSinceStartupAsDouble;
        if (double.IsFinite(captured) && captured > sampleFloor && captured != lastDiagnosticSample)
        {
            lastDiagnosticSample = captured;
            samples++;
            if (measured.HasValue) validSamples++;
        }
        double elapsed = now - diagnosticStart;
        if (elapsed < 2) return;
        rates = $"유효 {validSamples / elapsed:0.0} / 전체 {samples / elapsed:0.0} 표본/초";
        diagnosticStart = now;
        samples = validSamples = 0;
    }

    void BeginCalibrationOverlay()
    {
        ResetObservation();
        cameraHintUntil = 0;
        flow.CalibrationPaused = true;
        flow.AutoPilot = false;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        overlay = new GameObject("Artwork Gaze Calibration").AddComponent<ExhibitionCalibration>();
        overlay.BeginOverlay(ResumeArtwork);
    }

    void ResumeArtwork(ExhibitionCalibration.PointerMode input)
    {
        tracker = overlay.Tracker;
        overlay = null;
        ResetObservation();
        mode = input;
        if (mode == ExhibitionCalibration.PointerMode.Mouse) SwitchToMouse();
        Time.timeScale = previousTimeScale;
        flow.CalibrationPaused = false;
        // Install the new input in the same frame that the pause ends.
        if (mode == ExhibitionCalibration.PointerMode.EyeTracking)
        {
            flow.SetLowerGaze(default, false);
            if (flow.Artwork) flow.Artwork.SetMouseSuppressedForGaze(true);
        }
    }

    void OnDisable()
    {
        if (overlay)
        {
            Destroy(overlay.gameObject);
            overlay = null;
            Time.timeScale = previousTimeScale;
            if (flow) flow.CalibrationPaused = false;
        }
        RestoreMouse();
    }

    void SwitchToMouse()
    {
        ResetObservation();
        mode = ExhibitionCalibration.PointerMode.Mouse;
        cameraHintUntil = Time.realtimeSinceStartupAsDouble + 4;
        flow.AutoPilot = false;
        RestoreMouse();
    }

    void OnGUI()
    {
        if (diagnostics && !overlay && flow && flow.Artwork)
        {
            diagnosticsStyle ??= new GUIStyle(GUI.skin.box)
            {
                font = MarketLettering.GetFont(), alignment = TextAnchor.MiddleLeft, wordWrap = true
            };
            diagnosticsStyle.fontSize = Mathf.Clamp(Screen.width / 105, 14, 28);
            var point = measured.HasValue ? measured.Value.ToString("F2") : "—";
            var label = mode == ExhibitionCalibration.PointerMode.Mouse ? "마우스"
                : $"{tracker?.ActiveCameraName} · 위치 보정 {tracker?.GazeCoverage} · {rates}\n화면 좌표 {point} · {tracker?.LastRejectionReason}";
            GUI.Box(new Rect(12, 12, Mathf.Min(Screen.width - 24, diagnosticsStyle.fontSize * 35),
                    diagnosticsStyle.fontSize * 5), $"{label}\n{flow.Artwork.GazeChoiceStatus}", diagnosticsStyle);
        }
        double remaining = cameraHintUntil - Time.realtimeSinceStartupAsDouble;
        if (remaining <= 0) return;
        if (hintStyle == null)
        {
            hintFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Arial" }, 24);
            hintStyle = new GUIStyle(GUI.skin.label)
            {
                font = hintFont,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
        }
        hintStyle.fontSize = Mathf.RoundToInt(Mathf.Clamp(Screen.width * .018f, 13f, 28f));
        hintStyle.normal.textColor = new Color(.94f, .92f, .86f, Mathf.Clamp01((float)remaining * 2f));
        GUI.Label(new Rect(Screen.width * .1f, Screen.height * .04f, Screen.width * .8f, hintStyle.fontSize * 2.5f),
            "마우스로 진행합니다. 원하는 답을 가리킨 뒤 확인해 주세요.", hintStyle);
    }

    void OnDestroy()
    {
        if (hintFont) Destroy(hintFont);
    }

    void RestoreMouse()
    {
        if (!flow) return;
        flow.UseMouseForLowerGaze();
        var art = flow.Artwork;
        if (!art) return;
        art.SetMouseSuppressedForGaze(false);
        art.SetExternalPointer(default, false);
    }
}
