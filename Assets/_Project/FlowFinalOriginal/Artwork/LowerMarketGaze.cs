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
    MarketWordGathering campFilmWords;
    float campWordAge, campFade;

    void CloseCampWords()
    {
        campFilmWords?.Dispose();
        campFilmWords=null;
        campWordAge=campFade=0;
    }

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

    // Only particles traverse the film. No text or input target is added to
    // the lower canvas. Convert its actual displayed frame, not the source UV.
    void Lift(MarketWordGathering film, MarketMemory item, Vector2 viewport, bool arrival)
    {
        if(film==null || !lower.LandTarget) return;
        var frame=(RectTransform)lower.LandTarget.parent;
        var canvas=frame.GetComponentInParent<Canvas>().rootCanvas;
        var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var pixel=RectTransformUtility.WorldToScreenPoint(camera,
            frame.TransformPoint(Rect.NormalizedToPoint(frame.rect,viewport)));
        film.Lift(item,new Vector2(pixel.x/Screen.width,pixel.y/Screen.height),arrival);
    }

    void LateUpdate()
    {
        if (CalibrationPaused || !art || !lower) return;
        bool campMovie = gatherWordsAfterLandscape && (Phase=="camp/approach" || Phase=="camp/result");
        if(campFilmWords!=null && !campMovie)
        {
            if(Phase=="ending" && campFade<1f)
            {
                campFade+=Time.deltaTime/.8f;
                campWordAge+=Time.deltaTime;
            }
            else CloseCampWords();
        }
        bool arrival = gatherWordsAfterLandscape && Phase=="mart/result" &&
            (lower.CurrentCut=="C0-1" || lower.CurrentCut=="C0-2");
        if(campMovie || arrival)
        {
            // C0 is still in the mart/result coroutine. Never fall through to
            // its landed thought, including in the gap before a new cut opens.
            if(campMovie)campWordAge+=Time.deltaTime;
            var film = arrival ? art.CampArrivalFilm : campFilmWords;
            if(!playingCuts || lower.IsHolding || !TryReadLowerPointer(out var at,out var uv) ||
                lower.CampCaptionCovers(at) || lower.IsOverMemoryCaption(at,liveMarketCaption.Text))
            {
                film?.CampTrail.BreakFixation();
                return;
            }
            var item=MarketVideoLandmarks.CampHit(lower.CurrentCut,lower.CutTime01,uv,lower.IsVideo);
            if(item.Kind!=MarketMemoryKind.CampItem)
            {
                film?.CampTrail.BreakFixation();
                return;
            }
            if(campMovie && film==null)film=campFilmWords=art.StartCampReadings();
            if(film!=null && film.CampTrail.Observe(item,Time.unscaledDeltaTime))
                Lift(film,item,at,arrival);
            return;
        }
        bool afterChoice=Phase=="mart/approach" || Phase=="mart/result";
        bool recording = Phase=="opening" || (!gatherWordsAfterLandscape && Phase=="mart/choose");
        if (!afterChoice && !recording) return;
        if (afterChoice && gatherWordsAfterLandscape && art.CurrentNavigationBeat != UpperProjectionParticles.NavigationBeat.MarketFilm)
            return;
        if ((gatherWordsAfterLandscape && (!playingCuts || lower.IsHolding)) ||
            !TryReadLowerPointer(out var viewport, out var videoUv) || lower.CampCaptionCovers(viewport))
        {
            art.ObserveLower(default,afterChoice);
            return;
        }
        var caption = afterChoice ? liveMarketCaption : default;
        bool onCaption = lower.IsOverMemoryCaption(viewport, caption.Text);
        var hit = onCaption ? caption : LandmarkAt(videoUv);
        if (art.ObserveLower(hit,afterChoice) && !onCaption)
            Lift(afterChoice ? art.CampArrivalFilm : art.OpeningFilm, hit, viewport, false);
    }

    MarketMemory LandmarkAt(Vector2 videoUv) => MarketVideoLandmarks.Hit(lower.CurrentCut, lower.CutTime01, videoUv,
        gatherWordsAfterLandscape, !lower.IsVideo && !lower.IsHolding, movie:lower.IsVideo);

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

namespace ADHD.Flow
{
    public partial class LowerScreen
    {
        internal bool CampCaptionCovers(UnityEngine.Vector2 viewport)
        {
            if(!subtitle || subtitle.alpha<=.001f || !frame)return false;
            var box=(UnityEngine.RectTransform)subtitle.transform;
            var world=frame.TransformPoint(UnityEngine.Rect.NormalizedToPoint(frame.rect,viewport));
            return box.rect.Contains(box.InverseTransformPoint(world));
        }
    }
}
