// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using ADHD.Flow;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Routes the calibrated full-screen gaze to the two interactive surfaces in FlowFinal.</summary>
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(OriginalMediaArtFlow))]
public sealed class ExhibitionGazeRouting : MonoBehaviour
{
    const string CalibrationScene = "Assets/_Project/Scenes/ExhibitionCalibration.unity";

    [SerializeField] LowerScreen lower;

    OriginalMediaArtFlow flow;
    UniGazeTracker tracker;
    ExhibitionCalibration.PointerMode mode;
    ExhibitionCalibration overlay;
    float previousTimeScale;
    double cameraHintUntil;
    Font hintFont;
    GUIStyle hintStyle;

    internal bool CameraAvailable => WebCamTexture.devices.Length > 0;

    void Awake()
    {
        flow = GetComponent<OriginalMediaArtFlow>();
        tracker = FindAnyObjectByType<UniGazeTracker>();
        mode = ExhibitionCalibration.ConsumeSkip(gameObject.scene.path)
            ? ExhibitionCalibration.PointerMode.Mouse : ExhibitionCalibration.PointerMode.EyeTracking;
        if (mode == ExhibitionCalibration.PointerMode.EyeTracking && (!tracker || !tracker.IsCalibrated))
            OpenCalibration();
    }

    internal void OpenCalibration()
    {
        // Loading FlowFinal directly must take the same path as launching the build.
        // Suspend the artwork before Start can play its opening beneath the prelude.
        if (!Application.CanStreamedLevelBeLoaded(CalibrationScene))
        {
            flow.enabled = false;
            Debug.LogError("Build Profiles의 Scene List에서 시선 보정 씬을 활성화해 주세요.", this);
            return;
        }

        SceneManager.LoadSceneAsync(CalibrationScene, LoadSceneMode.Single);
        foreach (var root in gameObject.scene.GetRootGameObjects())
            root.SetActive(false);
    }

    void Update()
    {
        if (overlay) return;
        var requested = ExhibitionCalibration.ReadModeKey();
        if (requested.HasValue)
        {
            if (requested == ExhibitionCalibration.PointerMode.EyeTracking && (!tracker || !tracker.IsCalibrated))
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
                else mode = requested.Value;
            }
            if (flow.AutoPilot) flow.AutoPilot = false;
        }

        var art = flow.Artwork;
        if (mode == ExhibitionCalibration.PointerMode.Mouse || !art || !lower) return;
        var gaze = tracker ? tracker.InteractionGaze : null;
        var camera = art.CompanionCamera;
        Vector2 screenPoint = gaze.HasValue
            ? Vector2.Scale(gaze.Value, new Vector2(Screen.width, Screen.height))
            : default;
        bool onUpper = gaze.HasValue && camera && camera.pixelRect.Contains(screenPoint);
        if (!flow.AutoPilot)
        {
            art.SetMouseSuppressedForGaze(true);
            art.SetExternalPointer(onUpper ? (Vector2)camera.ScreenToViewportPoint(screenPoint) : default, onUpper);
        }

        Vector2 lowerPoint = default;
        bool onLower = gaze.HasValue && !onUpper && lower.TryScreenPointInFrame(screenPoint, out lowerPoint);
        flow.SetLowerGaze(lowerPoint, onLower);
    }

    void BeginCalibrationOverlay()
    {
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
        mode = input;
        if (mode == ExhibitionCalibration.PointerMode.Mouse) RestoreMouse();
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
        mode = ExhibitionCalibration.PointerMode.Mouse;
        flow.AutoPilot = false;
        RestoreMouse();
    }

    void OnGUI()
    {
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
            "카메라를 연결한 뒤 1을 누르세요. 현재 마우스로 조작 중입니다.", hintStyle);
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
}
