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
                fallingInk.uvRect = new Rect(0,0,1,.5f);
            }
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
