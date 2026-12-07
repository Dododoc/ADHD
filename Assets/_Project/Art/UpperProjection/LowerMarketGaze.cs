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

        // Calibrated viewport is relative to the lower picture only, bottom left = (0,0).
        internal bool TryMouseInFrame(out Vector2 uv)
        {
            uv=default;
            if (!frame || Mouse.current==null || !Application.isFocused) return false;
            if (!frameCanvas) frameCanvas=frame.GetComponentInParent<Canvas>().rootCanvas;
            if (Mouse.current.displayIndex.ReadValue()!=frameCanvas.targetDisplay) return false;
            var camera=frameCanvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : frameCanvas.worldCamera;
            Vector2 pixel=Mouse.current.position.ReadValue();
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(frame,pixel,camera,out var local)) return false;
            var bounds=frame.rect;
            if (!bounds.Contains(local)) return false;
            uv=Rect.PointToNormalized(bounds,local);
            return true;
        }

        internal MarketMemory MemoryUnderPointer(Vector2 uv,MarketMemory caption,out bool onCaption)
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
            var hit=MarketVideoLandmarks.Hit(shownCut,end,imageUv);
            if (!restingOnEndFrame && blend>.36f && blend<.64f &&
                MarketVideoLandmarks.Hit(shownCut,!end,imageUv).Text!=hit.Text) return default;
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
        if (!afterChoice && Phase!="opening" && Phase!="mart/choose") return;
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
        var hit=lower.MemoryUnderPointer(uv,caption,out bool onCaption);
        if (art.ObserveLower(hit,afterChoice) && !onCaption) lower.ShowMemoryCue(hit.Text,uv);
    }
}

