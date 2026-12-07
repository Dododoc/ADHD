using System;
using UnityEngine;

// The projected artwork and its input share one letterboxed camera rectangle.
internal abstract class ProjectedMarketPicture : IDisposable
{
    readonly RectTransform screen;
    readonly float born;
    readonly int layer;
    Vector2 look;
    float attention;

    protected RectTransform Page { get; }
    internal bool Ready => Page.sizeDelta.x > 0 && Page.sizeDelta.y > 0;

    protected ProjectedMarketPicture(Camera camera, Transform owner, float now, string title)
    {
        born = now;
        layer = owner.gameObject.layer;
        var go = new GameObject(title, typeof(RectTransform), typeof(Canvas));
        screen = (RectTransform)go.transform;
        screen.SetParent(owner, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.targetDisplay = camera.targetDisplay;
        canvas.planeDistance = camera.nearClipPlane + .3f;
        canvas.sortingOrder = 5;
        Page = new GameObject("빛의 물결", typeof(RectTransform)).GetComponent<RectTransform>();
        Page.SetParent(screen, false);
        Page.anchorMin = Page.anchorMax = Page.pivot = new Vector2(.5f, .5f);
        Page.sizeDelta = Vector2.zero;
    }

    protected void FitArtwork(Vector2 size)
    {
        Page.sizeDelta = size;
        foreach (var child in screen.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = layer;
    }

    internal void Draw(float now, Vector2 viewport, bool inside, float release)
    {
        if (!Ready) return;
        Vector2 frame = screen.rect.size;
        Vector2 size = Page.sizeDelta;
        float fit = Mathf.Min(frame.x / size.x, frame.y / size.y);
        if (fit <= 0) return;
        Page.localScale = Vector3.one * fit;
        Vector2 point = Vector2.Scale(viewport - new Vector2(.5f, .5f), frame) / fit;
        bool onImage = inside && Page.rect.Contains(point);
        float dt = Mathf.Min(.1f, Time.unscaledDeltaTime);
        float ease = 1 - Mathf.Exp(-3.4f * dt);
        look = Vector2.Lerp(look, onImage ? point : Vector2.zero, ease);
        attention = Mathf.Lerp(attention, onImage ? 1 : 0, ease);
        var eye = new Vector2(2 * look.x / size.x, 2 * look.y / size.y);
        Render(now - born, dt, point, onImage, eye, look, attention, release);
    }

    protected abstract void Render(float age, float dt, Vector2 point, bool onImage,
        Vector2 eye, Vector2 look, float attention, float release);
    protected abstract void Release();

    public void Dispose()
    {
        screen.gameObject.SetActive(false);
        Release();
        UnityEngine.Object.Destroy(screen.gameObject);
    }
}
