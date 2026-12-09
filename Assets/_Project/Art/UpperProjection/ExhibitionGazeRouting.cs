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

    void Awake()
    {
        flow = GetComponent<OriginalMediaArtFlow>();
        tracker = FindAnyObjectByType<UniGazeTracker>();
        bool skipped = ExhibitionCalibration.ConsumeSkip(gameObject.scene.path);
        if (tracker && tracker.IsCalibrated) return;
        if (skipped)
        {
            // This visit uses the artwork's usual mouse input after a keyboard skip.
            tracker = null;
            return;
        }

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
        var art = flow.Artwork;
        if (!tracker || !art || !lower) return;

        var gaze = tracker.InteractionGaze;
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

    void OnDisable()
    {
        if (!tracker || !flow) return;
        flow.UseMouseForLowerGaze();
        var art = flow.Artwork;
        if (!art) return;
        art.SetMouseSuppressedForGaze(false);
        art.SetExternalPointer(default, false);
    }
}
