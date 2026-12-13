// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed partial class OriginalMediaArtFlow
{
    MarketMemory liveMarketCaption;
    bool lowerTracker;
    Vector2 lowerPoint;
    float lowerSampleAt;
    bool lowerSampleValid;

    /// A tracker can submit lower-display samples independently of the upper-display pointer.
    /// Coordinates are in the lower video rectangle, with (0,0) at the bottom left.
    public void SetLowerGaze(Vector2 viewport,bool valid)
    {
        lowerTracker=true;
        lowerPoint=viewport;
        lowerSampleValid=valid && viewport.x>=0 && viewport.x<=1 && viewport.y>=0 && viewport.y<=1;
        lowerSampleAt=Time.realtimeSinceStartup;
    }

    public void UseMouseForLowerGaze()
    {
        lowerTracker=false;
        lowerSampleValid=false;
    }

    void LateUpdate()
    {
        if (CalibrationPaused || !art || !lower) return;
        bool afterChoice=Phase=="mart/approach" || Phase=="mart/result";
        bool recording = Phase=="opening" || (!gatherWordsAfterLandscape && Phase=="mart/choose");
        if (!afterChoice && !recording) return;
        if (afterChoice && gatherWordsAfterLandscape && art.CurrentNavigationBeat != UpperProjectionParticles.NavigationBeat.MarketFilm)
            return;
        if (!TryReadLowerPointer(out var viewport, out var videoUv))
        {
            art.ObserveLower(default,afterChoice);
            return;
        }
        var caption = afterChoice ? liveMarketCaption : default;
        bool onCaption = lower.IsOverMemoryCaption(viewport, caption.Text);
        var hit = onCaption ? caption : LandmarkAt(videoUv);
        if (art.ObserveLower(hit,afterChoice) && !onCaption) lower.ShowMemoryCue(hit.Text,viewport);
    }

    MarketMemory LandmarkAt(Vector2 videoUv) => MarketVideoLandmarks.Hit(lower.CurrentCut, lower.CutTime01, videoUv,
        gatherWordsAfterLandscape, !lower.IsVideo && !lower.IsHolding);

    bool TryReadLowerPointer(out Vector2 viewport, out Vector2 videoUv)
    {
        viewport = videoUv = default;
        if (!lowerTracker)
        {
            if (!lower.TryMouseInFrame(out videoUv)) return false;
            return Mouse.current != null && lower.TryScreenPointInFrame(Mouse.current.position.ReadValue(), out viewport);
        }
        if (!lowerSampleValid || Time.realtimeSinceStartup - lowerSampleAt >= .20f || !lower.LandTarget)
            return false;
        viewport = lowerPoint;
        var frame = (RectTransform)lower.LandTarget.parent;
        var canvas = frame.GetComponentInParent<Canvas>().rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var pixel = RectTransformUtility.WorldToScreenPoint(camera,
            frame.TransformPoint(Rect.NormalizedToPoint(frame.rect, viewport)));
        videoUv = lower.ScreenToVideoUv(pixel);
        return videoUv.x >= 0 && videoUv.x <= 1 && videoUv.y >= 0 && videoUv.y <= 1;
    }
}
}
