using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ADHD.Flow
{
    public partial class LowerScreen
    {
        string shownCut;
        bool restingOnEndFrame;
        Text memoryCue;
        float indicatedAt;
        Canvas frameCanvas;
        Image pictureCover;

        RawImage fallingInk;

        internal ProjectionFilmEdge CreateGalleryEdge(RawImage artwork, Camera camera, bool fit = false)
        {
            // Keep the lower film's camera push-in inside its original frame.
            if (imgStart.transform.parent == frame)
            {
                var crop = UiKit.Rect("영상 표시 영역",frame,Vector2.zero,Vector2.one);
                crop.SetSiblingIndex(imgStart.transform.GetSiblingIndex());
                crop.gameObject.AddComponent<RectMask2D>();
                imgStart.rectTransform.SetParent(crop,false);
                imgEnd.rectTransform.SetParent(crop,false);
            }
            var box = UiKit.Rect("상하단 색 조정",frame,Vector2.one*.5f,Vector2.one*.5f);
            var edge = box.gameObject.AddComponent<ProjectionFilmEdge>();
            edge.Configure((RectTransform)frame.parent,imgStart,imgEnd,dim);
            edge.Follow(artwork,camera,fit);
            return edge;
        }

        internal void ShowFallingInk(Texture ink)
        {
            if (!ink)
            {
                if (fallingInk) { fallingInk.texture = null; fallingInk.enabled = false; }
                return;
            }
            if (!fallingInk)
            {
                var area = UiKit.Rect("상단에서 내려오는 입자", frame, Vector2.zero, Vector2.one);
                fallingInk = area.gameObject.AddComponent<RawImage>();
                fallingInk.raycastTarget = false;
            }
            // The lower 1920 pixels occupy the centre of a 2496-wide wall.
            // Crop the shared render target instead of squeezing it at the seam.
            float width = Mathf.Min(1f, ADHD.Output.ExhibitionOutput.FilmWidth/(float)ink.width);
            fallingInk.uvRect = new Rect(.5f-.5f*width,0,width,.5f);
            fallingInk.transform.SetAsLastSibling();
            fallingInk.texture = ink;
            fallingInk.enabled = true;
        }

        // Frame16x9 can be letterboxed. Cover its whole lower viewport during the landscape.
        internal void HidePictures(bool hide)
        {
            if (!pictureCover && hide)
                pictureCover = UiKit.Fill("풍경 재생 중", frame.parent, Color.black);
            if (pictureCover) pictureCover.enabled = hide;
        }

        // Calibrated viewport is relative to the lower picture only, bottom left = (0,0).
        internal bool TryScreenPointInFrame(Vector2 pixel,out Vector2 uv)
        {
            uv=default;
            if (!frame) return false;
            if (!frameCanvas) frameCanvas=frame.GetComponentInParent<Canvas>().rootCanvas;
            var camera=frameCanvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : frameCanvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(frame,pixel,camera,out var local)) return false;
            var bounds=frame.rect;
            if (!bounds.Contains(local)) return false;
            uv=Rect.PointToNormalized(bounds,local);
            return true;
        }

        internal bool IsOverMemoryCaption(Vector2 viewport, string caption)
        {
            if (caption == null || landed.text != caption || landed.color.a <= .35f) return false;
            var local = landRect.InverseTransformPoint(frame.TransformPoint(Rect.NormalizedToPoint(frame.rect, viewport)));
            var size = new Vector2(Mathf.Min(landed.preferredWidth,landRect.rect.width),landed.preferredHeight);
            return new Rect(landRect.rect.center-size*.5f,size).Contains(local);
        }

        internal LowerFilmPresentation CapturePresentation(double now, MarketMemory caption)
        {
            if (!frame || !imgStart || !imgEnd || !frame.gameObject.activeInHierarchy ||
                frame.rect.width <= 0f || frame.rect.height <= 0f || (pictureCover && pictureCover.isActiveAndEnabled))
                return new LowerFilmPresentation(now, null, 0f, false, false, 1f, false, default, default);
            bool movie = IsVideo;
            Rect captionBounds = default;
            if (landRect && landed && caption.Text != null && landed.text == caption.Text && landed.color.a > .35f)
            {
                var area = landRect.rect;
                var size = new Vector2(Mathf.Min(landed.preferredWidth, area.width), landed.preferredHeight);
                var min = frame.InverseTransformPoint(landRect.TransformPoint(area.center - size * .5f));
                var max = frame.InverseTransformPoint(landRect.TransformPoint(area.center + size * .5f));
                captionBounds = Rect.MinMaxRect((min.x - frame.rect.xMin) / frame.rect.width,
                    (min.y - frame.rect.yMin) / frame.rect.height, (max.x - frame.rect.xMin) / frame.rect.width,
                    (max.y - frame.rect.yMin) / frame.rect.height);
            }
            bool visible = imgStart && imgStart.texture && imgStart.color.a >= .35f;
            return new LowerFilmPresentation(now, CurrentCut, CutTime01, movie, !movie && !IsHolding,
                movie ? 1f : Mathf.Max(.001f, FrameScale), visible, captionBounds, caption);
        }

        partial void PublishLinkedCutState();

        internal void ShowMemoryCue(string text,Vector2 uv)
        {
            if (!memoryCue)
            {
                var box=UiKit.Rect("시선 기억",frame,Vector2.zero,Vector2.zero);
                memoryCue=UiKit.Label("단어",box,25,TextAnchor.MiddleCenter,Color.clear);
            }
            var rect=(RectTransform)memoryCue.transform.parent;
            float y=uv.y>.68f ? uv.y-.085f : uv.y+.075f;
            rect.anchorMin=rect.anchorMax=new Vector2(Mathf.Clamp(uv.x,.16f,.84f),Mathf.Clamp(y,.105f,.69f));
            rect.sizeDelta=new Vector2(frame.rect.width*.30f,frame.rect.height*.07f);
            memoryCue.text=text;
            indicatedAt=Time.unscaledTime;
            memoryCue.enabled=true;
        }

        void LateUpdate()
        {
            PublishLinkedCutState();
            if (!memoryCue || !memoryCue.enabled) return;
            float age=Time.unscaledTime-indicatedAt;
            if (age>.96f) {memoryCue.enabled=false;return;}
            float alpha=Mathf.SmoothStep(0,.81f,age/.14f)*(1-Mathf.SmoothStep(0,1,(age-.44f)/.52f));
            memoryCue.color=new Color(1,.92f,.80f,alpha);
        }
    }
}

public sealed partial class OriginalMediaArtFlow
{
    MarketMemory liveMarketCaption;
    bool lowerTracker;
    Vector2 lowerPoint;
    double lowerSampleAt;
    bool lowerSampleValid;
    double lastLowerSample = double.NaN;
    readonly LowerFilmHistory lowerHistory = new();

    /// A tracker can submit lower-display samples independently of the upper-display pointer.
    /// Coordinates are in the lower video rectangle, with (0,0) at the bottom left.
    public void SetLowerGaze(Vector2 viewport,bool valid)
        => SetLowerGaze(viewport, valid, Time.realtimeSinceStartupAsDouble);

    public void SetLowerGaze(Vector2 viewport, bool valid, double captureTime)
    {
        if (!lowerTracker) ClearLowerGaze();
        lowerTracker=true;
        lowerPoint=viewport;
        lowerSampleValid=valid && viewport.x>=0 && viewport.x<=1 && viewport.y>=0 && viewport.y<=1;
        lowerSampleAt=captureTime;
    }

    public void UseMouseForLowerGaze()
    {
        if (lowerTracker) ClearLowerGaze();
        lowerTracker=false;
        lowerSampleValid=false;
    }

    void ClearLowerGaze()
    {
        if (art) art.BreakLowerReadings();
        lastLowerSample = double.NaN;
        lowerHistory.Clear();
    }

    void LateUpdate()
    {
        if (!art || !lower) return;
        bool afterChoice=Phase=="mart/approach" || Phase=="mart/result";
        bool recording = Phase=="opening" || (!gatherWordsAfterLandscape && Phase=="mart/choose");
        if (CalibrationPaused || (!afterChoice && !recording) ||
            (afterChoice && gatherWordsAfterLandscape && art.CurrentNavigationBeat != UpperProjectionParticles.NavigationBeat.MarketFilm))
        {
            if (lowerTracker && lowerHistory.HasFrames) ClearLowerGaze();
            return;
        }
        var caption = afterChoice ? liveMarketCaption : default;
        if (lowerTracker)
        {
            ObserveLowerCamera(afterChoice, caption);
            return;
        }
        if (!lower.TryMouseInFrame(out var videoUv) || Mouse.current == null ||
            !lower.TryScreenPointInFrame(Mouse.current.position.ReadValue(), out var viewport))
        {
            art.ObserveLower(default,afterChoice);
            return;
        }
        bool onCaption = lower.IsOverMemoryCaption(viewport, caption.Text);
        var hit = onCaption ? caption : LandmarkAt(videoUv);
        if (art.ObserveLower(hit,afterChoice) && !onCaption) lower.ShowMemoryCue(hit.Text,viewport);
    }

    MarketMemory LandmarkAt(Vector2 videoUv) => MarketVideoLandmarks.Hit(lower.CurrentCut, lower.CutTime01, videoUv,
        gatherWordsAfterLandscape, !lower.IsVideo && !lower.IsHolding);

    void ObserveLowerCamera(bool afterChoice, MarketMemory caption)
    {
        double now = Time.realtimeSinceStartupAsDouble;
        var presentation = lower.CapturePresentation(now, caption);
        if (lowerHistory.Record(presentation, afterChoice, Screen.width, Screen.height))
            art.BreakLowerReadings();
        double age = now - lowerSampleAt;
        if (!lowerSampleValid || !double.IsFinite(age) || age < 0 || age > .25)
        {
            art.BreakLowerReadings();
            return;
        }
        if (lowerSampleAt <= lastLowerSample) return;
        lastLowerSample = lowerSampleAt;
        if (!lowerHistory.AtCapture(lowerSampleAt, out var shown))
        {
            art.BreakLowerReadings();
            return;
        }
        bool onCaption = shown.Caption.Text != null && shown.CaptionBounds.Contains(lowerPoint);
        Vector2 uv = (lowerPoint - Vector2.one * .5f) / shown.Scale + Vector2.one * .5f;
        var hit = onCaption ? shown.Caption : MarketVideoLandmarks.Hit(shown.Cut, shown.Time01, uv,
            gatherWordsAfterLandscape, shown.StoryboardOverlap, unique: true);
        if (art.ObserveLowerGaze(hit, afterChoice, lowerSampleAt) && !onCaption)
            lower.ShowMemoryCue(hit.Text, lowerPoint);
    }
}

internal readonly struct LowerFilmPresentation
{
    internal readonly double Timestamp;
    internal readonly string Cut;
    internal readonly float Time01, Scale;
    internal readonly bool Video, StoryboardOverlap, Visible;
    internal readonly Rect CaptionBounds;
    internal readonly MarketMemory Caption;

    internal LowerFilmPresentation(double timestamp, string cut, float time, bool video, bool storyboard,
        float scale, bool visible, Rect captionBounds, MarketMemory caption)
    {
        Timestamp = timestamp;
        Cut = cut;
        Time01 = time;
        Video = video;
        StoryboardOverlap = storyboard;
        Scale = scale;
        Visible = visible;
        CaptionBounds = captionBounds;
        Caption = caption;
    }
}

// The webcam reply describes an earlier frame. Keep only presentations from the current
// cut so that a reply for the previous film can never collect a word in the next film.
internal sealed class LowerFilmHistory
{
    readonly LowerFilmPresentation[] frames = new LowerFilmPresentation[128];
    int count, next, width, height;
    bool postChoice;
    internal bool HasFrames => count != 0;

    internal void Clear() { count = 0; next = 0; }

    internal bool Record(LowerFilmPresentation frame, bool afterChoice, int screenWidth, int screenHeight)
    {
        bool changed = false;
        if (count > 0)
        {
            var previous = frames[(next - 1 + frames.Length) % frames.Length];
            changed = frame.Cut != previous.Cut || frame.Video != previous.Video ||
                frame.Time01 < previous.Time01 - .01f || frame.Timestamp < previous.Timestamp ||
                afterChoice != postChoice || screenWidth != width || screenHeight != height;
            if (changed) Clear();
        }
        frames[next] = frame;
        next = (next + 1) % frames.Length;
        count = Mathf.Min(count + 1, frames.Length);
        postChoice = afterChoice;
        width = screenWidth;
        height = screenHeight;
        return changed;
    }

    internal bool AtCapture(double timestamp, out LowerFilmPresentation found)
    {
        for (int i = 1; i <= count; i++)
        {
            found = frames[(next - i + frames.Length) % frames.Length];
            if (found.Timestamp > timestamp) continue;
            return found.Visible && found.Cut != null && timestamp - found.Timestamp <= .25;
        }
        found = default;
        return false;
    }
}
