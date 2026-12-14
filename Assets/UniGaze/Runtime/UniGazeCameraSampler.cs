using System;
using UnityEngine;

// Reuses the caller's webcam. No Play/Stop calls and no independent capture stream.
public sealed class UniGazeCameraSampler : IDisposable
{
    Texture2D image;
    Color32[] pixels, oriented, halfSizePixels;
    public bool LaptopMode { get; set; } = Environment.GetEnvironmentVariable("UNIGAZE_LAPTOP_MODE") == "1";
    WebCamTexture lastCamera;
    int lastFrame = -1;

    public bool TryCapture(WebCamTexture camera, out byte[] jpeg, bool preserveShadowDetail = false)
    {
        jpeg = null;
        if (!TryPixels(camera, out var source, out int outputWidth, out int outputHeight)) return false;
        if (image == null || image.width != outputWidth || image.height != outputHeight)
        {
            if (image != null) UnityEngine.Object.Destroy(image);
            image = new Texture2D(outputWidth, outputHeight, TextureFormat.RGBA32, false);
        }
        image.SetPixels32(source);
        jpeg = image.EncodeToJPG(Quality(source, outputWidth, outputHeight, preserveShadowDetail));
        return jpeg != null && jpeg.Length > 0;
    }

    static int Quality(Color32[] source, int width, int height, bool preserve) =>
        preserve && IsDim(source, width, height) ? 96 : 88;

#if UNITY_EDITOR
    // Borrowed until the client's only outstanding request completes. The task
    // keeps the array alive even when the sampler is disposed during shutdown.
    internal readonly struct Frame
    {
        readonly Color32[] rgba;
        readonly int width, height, quality;
        internal Frame(Color32[] source, int w, int h, bool preserve)
        {
            rgba = source;
            width = w;
            height = h;
            quality = Quality(source, w, h, preserve);
        }
        internal bool Present => rgba != null;
        internal byte[] Encode() => ImageConversion.EncodeArrayToJPG(rgba,
            UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm,
            (uint)width, (uint)height, (uint)width * 4u, quality);
    }
    internal bool TryBorrow(WebCamTexture camera, out Frame frame, bool preserve)
    {
        frame = default;
        if (!TryPixels(camera, out var source, out int w, out int h)) return false;
        frame = new Frame(source, w, h, preserve);
        return true;
    }
#endif

    // Texture access and orientation stay on the Unity thread for every mode.
    bool TryPixels(WebCamTexture camera, out Color32[] source, out int outputWidth, out int outputHeight)
    {
        source = null;
        outputWidth = outputHeight = 0;
        if (camera == null || !camera.isPlaying || !camera.didUpdateThisFrame ||
            camera.width <= 16 || camera.height <= 16) return false;
        if (camera == lastCamera && Time.frameCount == lastFrame) return false;
        lastCamera = camera;
        lastFrame = Time.frameCount;

        int width = camera.width, height = camera.height;
        int rotation = camera.videoRotationAngle;
        bool sideways = rotation == 90 || rotation == 270;
        int uprightWidth = sideways ? height : width;
        int uprightHeight = sideways ? width : height;
        bool halfSize = LaptopMode && Math.Max(width, height) >= 960 && width % 2 == 0 && height % 2 == 0;
        outputWidth = halfSize ? uprightWidth / 2 : uprightWidth;
        outputHeight = halfSize ? uprightHeight / 2 : uprightHeight;
        // The capture and encoded image can change sizes independently.
        if (pixels == null || pixels.Length != width * height)
        {
            pixels = new Color32[width * height];
            oriented = new Color32[pixels.Length];
        }

        camera.GetPixels32(pixels);
        source = pixels;
        if (rotation != 0 || camera.videoVerticallyMirrored)
        {
            OrientPixels(pixels, oriented, width, height, rotation, camera.videoVerticallyMirrored);
            source = oriented;
        }
        if (halfSize)
        {
            if (halfSizePixels == null || halfSizePixels.Length != outputWidth * outputHeight)
                halfSizePixels = new Color32[outputWidth * outputHeight];
            DownsampleByTwo(source, halfSizePixels, uprightWidth, uprightHeight);
            source = halfSizePixels;
        }
        return true;
    }

    // Sample the middle half, where a seated visitor is expected. This controls
    // transfer compression only; visibility and eye openness are checked downstream.
    static bool IsDim(Color32[] source, int width, int height)
    {
        int dark = 0;
        for (int row = 0; row < 7; row++)
        {
            int y = height * (15 + 2 * row) / 42;
            for (int col = 0; col < 9; col++)
            {
                int x = width * (10 + 2 * col) / 36;
                Color32 pixel = source[y * width + x];
                if (77 * pixel.r + 150 * pixel.g + 29 * pixel.b < 32 * 256) dark++;
            }
        }
        return dark > (7 * 9) / 2;
    }

    // Each destination pixel covers a 2x2 block of the upright, bottom-left-origin image.
    static void DownsampleByTwo(Color32[] source, Color32[] destination, int width, int height)
    {
        int dest = 0;
        for (int y = 0; y < height; y += 2)
        {
            int row = y * width;
            for (int x = 0; x < width; x += 2)
            {
                int i = row + x;
                Color32 a = source[i], b = source[i + 1], c = source[i + width], d = source[i + width + 1];
                destination[dest++] = new Color32(
                    (byte)((a.r + b.r + c.r + d.r + 2) / 4),
                    (byte)((a.g + b.g + c.g + d.g + 2) / 4),
                    (byte)((a.b + b.b + c.b + d.b + 2) / 4),
                    (byte)((a.a + b.a + c.a + d.a + 2) / 4));
            }
        }
    }

    // Unity exposes bottom-left rows, a source-space vertical mirror flag, and a clockwise
    // rotation required for display. Keep the feed unmirrored horizontally for inference.
    public static void OrientPixels(Color32[] source, Color32[] destination, int w, int h, int rotation, bool verticalMirror)
    {
        if (rotation != 0 && rotation != 90 && rotation != 180 && rotation != 270)
            throw new ArgumentException("Unsupported webcam rotation: " + rotation);
        for (int row = 0; row < h; row++)
        {
            int y = verticalMirror ? h - 1 - row : row;
            for (int x = 0; x < w; x++)
            {
                int index;
                switch (rotation)
                {
                    case 90: index = (w - 1 - x) * h + y; break;
                    case 180: index = (h - 1 - y) * w + w - 1 - x; break;
                    case 270: index = x * h + h - 1 - y; break;
                    default: index = y * w + x; break;
                }
                destination[index] = source[row * w + x];
            }
        }
    }

    public void Dispose()
    {
        if (image != null) UnityEngine.Object.Destroy(image);
        image = null;
        pixels = oriented = halfSizePixels = null;
        lastCamera = null;
        lastFrame = -1;
    }
}
