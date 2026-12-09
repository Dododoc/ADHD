using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

public sealed class ExhibitionCalibration : MonoBehaviour
{
    [Tooltip("Enabled scene to open after the last particles fade. Leave empty for an On Completed handoff or a black ending.")]
    public string nextScene = "";
    [Tooltip("Called once after the ninth release and a successful fit. The live tracker survives a scene change.")]
    public UnityEvent onCompleted = new UnityEvent();

    static string skippedScene;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearSkip() => skippedScene = null;

    internal static bool ConsumeSkip(string scenePath)
    {
        bool skipped = string.Equals(skippedScene, scenePath, StringComparison.Ordinal);
        ClearSkip();
        return skipped;
    }

    enum Passage { Invitation, Preparing, Instruction, FirstPoint, Following, Complete, Retry }
    const float HandoffDuration = .85f;
    const float FirstPointHold = 2f;
    const float FaceLossGrace = 2f;
    public UniGazeTracker Tracker { get; private set; }
    ExhibitionParticleTarget particles;
    ExhibitionParticleWords words;
    ExhibitionPreparationArt preparationArt;
    Passage passage;
    double updated, burstEnds, retryAt;
    float preparationAge, readiness, previewAge, stageAge, faceMissingAge;
    int startCameraFrame;
    bool panel;
    WebCamDevice[] cameras = Array.Empty<WebCamDevice>();
    string preferredCamera, details, retryHint;
    Font font;
    GUIStyle hint, operatorText, operatorButton;
    static double Now => Time.realtimeSinceStartupAsDouble;
    static float Radius => Mathf.Clamp(Mathf.Min(Screen.width, Screen.height) * .026f, 12f, 49f);
    static float InvitationRadius => Radius * 1.45f;
    static Vector2 Center => new Vector2(Screen.width * .5f, Screen.height * .5f);
    static Vector2 ToPixels(Vector2 normalized) =>
        Vector2.Scale(normalized, new Vector2(Screen.width, Screen.height));

    void Awake()
    {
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
        Tracker.CalibrationPointAccepted += PointAccepted;
        particles = new ExhibitionParticleTarget();
        words = new ExhibitionParticleWords();
        preparationArt = new ExhibitionPreparationArt();
    }

    void OnDestroy()
    {
        if (Tracker)
        {
            Tracker.CalibrationPointAccepted -= PointAccepted;
            if (passage != Passage.Complete) Tracker.StopCamera();
        }
        particles?.Dispose();
        words?.Dispose();
        preparationArt?.Dispose();
        if (font) Destroy(font);
    }

    void RefreshCameras()
    {
        cameras = WebCamTexture.devices;
        if (cameras.Length == 0) return;
        int index = Array.FindIndex(cameras, c => c.name == preferredCamera);
        if (index < 0)
            index = Array.FindIndex(cameras, c => c.name.Replace("-", "").Replace(" ", "")
                .IndexOf("LXV11", StringComparison.OrdinalIgnoreCase) >= 0);
        Tracker.cameraIndex = Mathf.Max(0, index);
        preferredCamera = cameras[Tracker.cameraIndex].name;
    }

    void StartPassage()
    {
        updated = Now;
        burstEnds = 0;
        preparationAge = readiness = previewAge = stageAge = faceMissingAge = 0f;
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
        else Tracker.StartCamera();
    }

    void PointAccepted(int index, Vector2 target)
    {
        // The tracker has advanced its index before notifying us.
        Vector2? destination = index + 1 < Tracker.PointCount ? Tracker.CalibrationTargetPixels : (Vector2?)null;
        particles.Burst(ToPixels(target), Radius, destination);
        burstEnds = Now + (destination.HasValue ? ExhibitionParticleTarget.FlightDuration : ExhibitionParticleTarget.BurstDuration);
    }

    void Update()
    {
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
        float dt = Mathf.Min(.1f, (float)(now - updated));
        updated = now;
        if (InPrelude) UpdatePreparation(dt);
        else if (passage == Passage.Following)
        {
            if (Tracker.Phase == UniGazeTracker.Stage.Error) { AllowRetry(); return; }
            if (Tracker.IsCalibrated && now >= burstEnds) Finish();
        }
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
        if (passage == Passage.Preparing)
        {
            if (modelReady) previewAge += dt;
            float level = ready ? 1f : .08f + (Tracker.HasCameraFrame ? .32f : 0f) + (modelReady ? .34f : 0f);
            readiness = Mathf.MoveTowards(readiness, level, dt);
            if (ready && readiness >= 1f)
            {
                stageAge = 0f;
                passage = Passage.Instruction;
            }
            return;
        }

        // A blink shouldn't interrupt reading. If the visitor steps away, give the
        // next person the whole introduction before accepting calibration samples.
        faceMissingAge = ready ? 0f : faceMissingAge + dt;
        if (faceMissingAge >= FaceLossGrace)
        {
            faceMissingAge = stageAge = previewAge = 0f;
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
            passage = Passage.Following;
    }

    void AllowRetry()
    {
        details = details ?? Tracker.Status;
        retryHint = retryHint ?? "잠시 얼굴을 빛 쪽으로 향하고, 입자를 다시 눌러주세요.";
        retryAt = Now;
        passage = Passage.Retry;
    }

    bool HandleNavigation(KeyCode key)
    {
        if (passage == Passage.Complete) return false;
        if (key == KeyCode.LeftArrow)
        {
            if (passage == Passage.Invitation) return false;
            Tracker.StopCamera();
            passage = Passage.Invitation;
            panel = false;
            details = retryHint = null;
            return true;
        }

        if (key != KeyCode.RightArrow || !CanLoadNextScene()) return false;
        Tracker.StopCamera();
        skippedScene = nextScene;
        passage = Passage.Complete;
        panel = false;
        SceneManager.LoadSceneAsync(nextScene, LoadSceneMode.Single);
        return true;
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
        passage = Passage.Complete;
        panel = false;
        onCompleted?.Invoke();
        if (CanLoadNextScene()) SceneManager.LoadSceneAsync(nextScene, LoadSceneMode.Single);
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
                }
            }
            else
            {
                Tracker.StopCamera();
                details = null;
                passage = Passage.Invitation;
                RefreshCameras();
            }
            return true;
        }
        if (!CanStart || (position - Center).sqrMagnitude > Mathf.Pow(InvitationRadius * 1.2f, 2f)) return false;
        StartPassage();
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
        // The scene camera clears to black. Release the artwork overlay for the next scene.
        if (passage == Passage.Complete)
        {
            if (panel) DrawOperatorPanel();
            return;
        }
        var previous = GUI.color;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = previous;
        var center = Center;
        float radius = Radius;
        if (CanStart)
        {
            particles.DrawTarget(center, InvitationRadius, 1f);
            if (passage == Passage.Retry) DrawHint(retryHint, (float)(Now - retryAt));
        }
        else if (InPrelude)
        {
            var first = ToPixels(Tracker.FirstCalibrationTarget);
            float handoff = passage == Passage.FirstPoint ? Mathf.Clamp01(stageAge / HandoffDuration) : 0f;
            preparationArt.Draw(center, first, radius, preparationAge, readiness, handoff);
            if (handoff > .8f)
                particles.DrawTarget(first, radius, 0f, Mathf.SmoothStep(0f, 1f, (handoff - .8f) / .2f));
            if (handoff >= 1f)
                particles.DrawFirstPointCue(first, radius, stageAge - HandoffDuration, FirstPointHold);
            if (passage == Passage.Instruction) words.Draw(stageAge);
            else if (passage == Passage.Preparing && previewAge >= 7f && !Tracker.FaceReady)
                DrawHint("얼굴을 살짝 들어 빛을 바라봐 주세요.", previewAge - 7f);
        }
        else
        {
            particles.DrawBursts();
            if (Tracker.Phase == UniGazeTracker.Stage.Collecting && Now >= burstEnds)
                particles.DrawTarget(Tracker.CalibrationTargetPixels, radius, Tracker.PointSampleCount / 6f);
            else if (Tracker.Phase == UniGazeTracker.Stage.Resetting)
                particles.DrawTarget(ToPixels(Tracker.FirstCalibrationTarget), radius, 0f);
        }
        if (panel) DrawOperatorPanel();
    }

    bool CanStart => passage == Passage.Invitation || passage == Passage.Retry;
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

    void DrawHint(string message, float age)
    {
        const float duration = 5f;
        if (age < 0f || age >= duration) return;
        PrepareType();
        float alpha = Mathf.SmoothStep(0, 1, age / .4f) * Mathf.SmoothStep(0, 1, (duration - age) / .75f);
        hint.normal.textColor = new Color(.76f, .77f, .8f, alpha);
        hint.fontSize = Mathf.RoundToInt(Mathf.Clamp(Screen.width * .017f, 13f, 32f));
        GUI.Label(new Rect(Screen.width * .08f, Screen.height * .12f, Screen.width * .84f, hint.fontSize * 3f), message, hint);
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
