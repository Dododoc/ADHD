using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

internal sealed class ThoughtResultProjection : MonoBehaviour
{
    private VideoPlayer player;
    private RenderTexture frame;
    private RawImage image;

    internal static ThoughtResultProjection Play(Transform owner, int upperDisplay, VideoClip clip)
    {
        if (clip == null || Display.displays.Length < 2) return null;
        int lowerDisplay = upperDisplay == 0 ? 1 : 0;
        if (lowerDisplay != 0) Display.displays[lowerDisplay].Activate();

        var screen = new GameObject("하단 프로젝션 · 결과 영상", typeof(Canvas));
        screen.transform.SetParent(owner, false);
        Canvas canvas = screen.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.targetDisplay = lowerDisplay;
        canvas.sortingOrder = 10;
        var panel = new GameObject(clip.name, typeof(RectTransform), typeof(RawImage));
        panel.transform.SetParent(screen.transform, false);
        RawImage image = panel.GetComponent<RawImage>();
        image.raycastTarget = false;
        image.rectTransform.anchorMin = Vector2.zero;
        image.rectTransform.anchorMax = Vector2.one;
        image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
        image.enabled = false;

        var result = screen.AddComponent<ThoughtResultProjection>();
        result.image = image;
        result.frame = new RenderTexture(1920, 1080, 0) { name = clip.name };
        image.texture = result.frame;
        VideoPlayer player = screen.AddComponent<VideoPlayer>();
        result.player = player;
        player.playOnAwake = false;
        player.clip = clip;
        player.isLooping = true;
        player.audioOutputMode = VideoAudioOutputMode.None;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = result.frame;
        player.aspectRatio = VideoAspectRatio.FitInside;
        player.Play();
        return result;
    }

    private void Update()
    {
        if (!image.enabled && player.frame >= 0) image.enabled = true;
    }

    private void OnDestroy()
    {
        if (player != null) player.Stop();
        if (frame == null) return;
        frame.Release();
        Destroy(frame);
    }
}
