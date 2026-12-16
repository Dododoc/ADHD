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
        // During formation the held movie remains behind the lower mask.
        // Switch its real UI frame before the next cue becomes visible.
        bool inFilm=art.OpeningFilm!=null || art.CampArrivalFilm!=null || art.PendingTailWord>=0 ||
            art.WallPage || currentAge>0 || Phase is "opening" or "mart/gathered" or "mart/result" or "camp/result" or "ending" or "diary";
        lower.CentreMovie(inFilm && wall && art.VisitorLandscape?.Aperture.Available==true);
        if(lower.Centred && !art.WallOpening && !art.WallPage && art.isActiveAndEnabled)
            art.VisitorLandscape.Aperture.AdjustOpacity();
        // Diary drives the lower player directly, outside the cut coroutine.
        bool diaryFilm = Phase=="diary" && lower.CurrentCut=="D-0r" && lower.IsVideo && !lower.IsHolding;
        bool campMovie = gatherWordsAfterLandscape && (Phase=="camp/approach" || Phase=="camp/result" ||
            Phase=="ending" || Phase=="diary");
        if(campFilmWords!=null && !campMovie) CloseCampWords();
        bool arrival = gatherWordsAfterLandscape && Phase=="mart/result" &&
            (lower.CurrentCut=="C0-1" || lower.CurrentCut=="C0-2");
        if(campMovie || arrival)
        {
            // C0 is still in the mart/result coroutine. Never fall through to
            // its landed thought, including in the gap before a new cut opens.
            if(campMovie)
            {
                campWordAge+=Time.deltaTime;
                // Leave the final handwritten question clear once the film stops.
                campFade = Phase=="diary" && !diaryFilm ? Mathf.Min(1f,campFade+Time.deltaTime/.8f) : 0f;
            }
            var film = arrival ? art.CampArrivalFilm : campFilmWords;
            if((!playingCuts && !diaryFilm) || lower.IsHolding || !TryReadLowerPointer(out var at,out var uv) ||
                lower.CampCaptionCovers(at) || lower.IsOverMemoryCaption(at,liveMarketCaption.Text))
            {
                film?.CampTrail.BreakFixation();
                return;
            }
            var item=MarketVideoLandmarks.CampHit(lower.CurrentCut,lower.CutTime01,uv,lower.IsVideo);
            if (lower.IsVideo) item=ReviewedObject(uv,item,out at);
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
        if (!onCaption && gatherWordsAfterLandscape && lower.IsVideo)
            hit=ReviewedObject(videoUv,hit,out viewport);
        if (art.ObserveLower(hit,afterChoice) && !onCaption)
            Lift(afterChoice ? art.CampArrivalFilm : art.OpeningFilm, hit, viewport, false);
    }

    MarketMemory ReviewedObject(Vector2 uv, MarketMemory fallback, out Vector2 origin)
    {
        // CutLengthSeconds is wall time, while the review uses source MP4 seconds.
        float seconds=lower.CutTime01*lower.CutLengthSeconds*Mathf.Clamp(lower.Speed,.1f,8f);
        return ThoughtObjectTracks.Resolve(lower.CurrentCut,seconds,uv,lowerTracker,fallback,out origin);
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
