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
        internal bool TryMouseInFrame(out Vector2 uv)
        {
            uv=default;
            if (!frame || Mouse.current==null || !Application.isFocused) return false;
            if (!frameCanvas) frameCanvas=frame.GetComponentInParent<Canvas>().rootCanvas;
            return Mouse.current.displayIndex.ReadValue()==frameCanvas.targetDisplay
                && TryScreenPointInFrame(Mouse.current.position.ReadValue(),out uv);
        }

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

        internal MarketMemory MemoryUnderPointer(Vector2 uv,MarketMemory caption,out bool onCaption,bool includeArrival = false)
        {
            onCaption=false;
            if (shownCut==null || !imgStart || !imgStart.texture || imgStart.color.a<.35f) return default;
            if (uv.x<0 || uv.y<0 || uv.x>1 || uv.y>1) return default;
            if (caption.Text!=null && landed.text==caption.Text && landed.color.a>.35f)
            {
                var local=landRect.InverseTransformPoint(frame.TransformPoint(Rect.NormalizedToPoint(frame.rect,uv)));
                var size=new Vector2(Mathf.Min(landed.preferredWidth,landRect.rect.width),landed.preferredHeight);
                if (new Rect(landRect.rect.center-size*.5f,size).Contains(local))
                {
                    onCaption=true;
                    return caption;
                }
            }
            // The two rendered frames dissolve in place. During their overlap, only use the
            // dominant image or a landmark actually shared by both images at this pixel.
            var imageUv=(uv-Vector2.one*.5f)/FrameScale+Vector2.one*.5f;
            float blend=FrameBlend;
            bool end=restingOnEndFrame || blend>=.5f;
            var hit=MarketVideoLandmarks.Hit(shownCut,end,imageUv,includeArrival);
            if (!restingOnEndFrame && blend>.36f && blend<.64f &&
                MarketVideoLandmarks.Hit(shownCut,!end,imageUv,includeArrival).Text!=hit.Text) return default;
            return hit;
        }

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
        if (!art || !lower) return;
        bool afterChoice=Phase=="mart/approach" || Phase=="mart/result";
        bool recording = Phase=="opening" || (!gatherWordsAfterLandscape && Phase=="mart/choose");
        if (!afterChoice && !recording) return;
        if (afterChoice && gatherWordsAfterLandscape && art.CurrentNavigationBeat != UpperProjectionParticles.NavigationBeat.MarketFilm)
            return;
        bool valid;
        Vector2 uv;
        if (lowerTracker)
        {
            uv=lowerPoint;
            valid=lowerSampleValid && Time.realtimeSinceStartup-lowerSampleAt<.20f;
        }
        else valid=lower.TryMouseInFrame(out uv);
        if (!valid)
        {
            art.ObserveLower(default,afterChoice);
            return;
        }
        var caption=afterChoice ? liveMarketCaption : default;
        var hit=lower.MemoryUnderPointer(uv,caption,out bool onCaption,gatherWordsAfterLandscape);
        if (art.ObserveLower(hit,afterChoice) && !onCaption) lower.ShowMemoryCue(hit.Text,uv);
    }
}

