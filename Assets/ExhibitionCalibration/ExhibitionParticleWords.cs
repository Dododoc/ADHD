using System;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>The visitor instruction is a fixed cloud sampled from Korean letterforms.</summary>
public sealed class ExhibitionParticleWords : IDisposable
{
    const float FadeIn = .55f, Hold = 3f, FadeOut = .7f;
    public const float Duration = FadeIn + Hold + FadeOut;

    readonly Mesh glyphs;
    readonly Material material;
    readonly CommandBuffer render;
    readonly float aspect;
    RenderTexture surface;

    public ExhibitionParticleWords(string phrase = "FollowInstruction")
    {
        var positions = Resources.Load<TextAsset>("ParticlePrelude/" + phrase);
        var shader = Resources.Load<Shader>("ParticlePrelude/ParticleWords");
        if (!positions || !shader || !shader.isSupported)
            throw new InvalidOperationException("입자 안내 문장 에셋 또는 셰이더를 불러올 수 없습니다.");
        glyphs = BuildMesh(positions.bytes, out aspect);
        glyphs.name = phrase;
        material = new Material(shader) { name = "Particle lettering", hideFlags = HideFlags.HideAndDontSave };
        render = new CommandBuffer { name = "Particle prelude lettering" };
    }

    static int UInt16(byte[] bytes, int offset) => bytes[offset] | (bytes[offset + 1] << 8);

    static Mesh BuildMesh(byte[] bytes, out float aspect)
    {
        // PWR1 stores a 16-bit point count, height/width, and a top-left XY pair per dot.
        if (bytes.Length < 8 || bytes[0] != 'P' || bytes[1] != 'W' || bytes[2] != 'R' || bytes[3] != '1')
            throw new FormatException("Invalid particle lettering header.");
        int count = UInt16(bytes, 4);
        if (count == 0 || bytes.Length != 8 + count * 4)
            throw new FormatException("Invalid particle lettering coordinates.");
        aspect = UInt16(bytes, 6) / 65535f;
        var vertices = new Vector3[count * 4];
        var corners = new Vector2[vertices.Length];
        var seeds = new Color32[vertices.Length];
        var indices = new int[count * 6];
        var random = new System.Random(2317);
        Vector2[] quad = { new Vector2(-1,-1), new Vector2(1,-1), new Vector2(1,1), new Vector2(-1,1) };
        for (int i = 0; i < count; i++)
        {
            int pos = 8 + 4 * i;
            var anchor = new Vector3(UInt16(bytes, pos) / 65535f - .5f,
                UInt16(bytes, pos + 2) / 65535f - aspect * .5f, 0f);
            var seed = new Color32((byte)random.Next(256), (byte)random.Next(256),
                (byte)random.Next(256), (byte)random.Next(256));
            int first = i * 4;
            for (int k = 0; k < quad.Length; k++)
            {
                vertices[first + k] = anchor;
                corners[first + k] = quad[k];
                seeds[first + k] = seed;
            }
            int face = i * 6;
            indices[face] = indices[face + 3] = first;
            indices[face + 1] = first + 1;
            indices[face + 2] = indices[face + 4] = first + 2;
            indices[face + 5] = first + 3;
        }
        var mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        if (vertices.Length > 65535) mesh.indexFormat = IndexFormat.UInt32;
        mesh.vertices = vertices;
        mesh.uv = corners;
        mesh.colors32 = seeds;
        mesh.triangles = indices;
        mesh.UploadMeshData(true);
        return mesh;
    }

    public void Draw(float ageSeconds)
    {
        if (Event.current.type != EventType.Repaint || ageSeconds <= 0f || ageSeconds >= Duration) return;
        int w = Screen.width, h = Screen.height;
        if (w < 1 || h < 1) return;
        // On the exhibition canvas the lettering is about 37 pixels tall.
        // Keep it readable on smaller standalone previews as well.
        float wordWidth = Mathf.Min(w * .88f, Mathf.Max(320f, Mathf.Min(w * .35f, h * .65f)));
        float opacity = Mathf.SmoothStep(0f, 1f, Mathf.Min(ageSeconds / FadeIn, (Duration - ageSeconds) / FadeOut));
        DrawLine(ageSeconds, opacity, .12f, wordWidth, false);
    }

    public void DrawCaption(float ageSeconds, float opacity, float y, float height)
    {
        if (Event.current.type != EventType.Repaint || opacity <= 0f) return;
        float px = Mathf.Max(17f, Mathf.Min(Screen.width, Screen.height) * height);
        DrawLine(ageSeconds, Mathf.Clamp01(opacity), y, Mathf.Min(Screen.width * .88f, px / aspect), true);
    }

    void DrawLine(float ageSeconds, float opacity, float y, float wordWidth, bool caption)
    {
        int w = Screen.width, h = Screen.height;
        if (w < 1 || h < 1 || wordWidth <= 0) return;
        var center = new Vector2(w * .5f, h * y);
        var half = new Vector2(wordWidth * .5f, wordWidth * aspect * .5f);
        var margin = Vector2.one * (wordWidth * (caption ? .03f : .006f) + 3f);
        var lo = center - half - margin;
        var hi = center + half + margin;
        var rect = Rect.MinMaxRect(Mathf.Max(0, Mathf.Floor(lo.x)), Mathf.Max(0, Mathf.Floor(lo.y)),
            Mathf.Min(w, Mathf.Ceil(hi.x)), Mathf.Min(h, Mathf.Ceil(hi.y)));
        EnsureSurface(rect);

        // A small offscreen surface keeps the mesh in the same IMGUI draw order as the
        // target and its black backdrop, including when the host uses a render pipeline.
        var projection = Matrix4x4.Ortho(rect.xMin, rect.xMax, rect.yMax, rect.yMin, -1f, 1f);
        material.SetMatrix("_PixelToClip", GL.GetGPUProjectionMatrix(projection, true));
        material.SetVector("_Layout", new Vector4(center.x, center.y, wordWidth, 0f));
        material.SetVector("_Motion", new Vector4(ageSeconds, opacity, caption ? 1f : 0f, 0f));
        render.Clear();
        render.SetRenderTarget(surface);
        render.ClearRenderTarget(false, true, new Color(1f, 1f, 1f, 0f));
        render.DrawMesh(glyphs, Matrix4x4.identity, material, 0, 0);
        Graphics.ExecuteCommandBuffer(render);
        GUI.DrawTexture(rect, surface, ScaleMode.StretchToFill, true);
    }

    void EnsureSurface(Rect rect)
    {
        float scale = Mathf.Min(1f, 1536f / Mathf.Max(rect.width, rect.height));
        int width = Mathf.Max(1, Mathf.CeilToInt(rect.width * scale));
        int height = Mathf.Max(1, Mathf.CeilToInt(rect.height * scale));
        if (surface && surface.width == width && surface.height == height && surface.IsCreated()) return;
        ReleaseSurface();
        surface = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32) {
            name = "Particle lettering surface", hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
        };
        surface.Create();
    }

    void ReleaseSurface()
    {
        if (!surface) return;
        surface.Release();
        Destroy(surface);
        surface = null;
    }

    static void Destroy(UnityEngine.Object item)
    {
        if (!item) return;
        if (Application.isPlaying) UnityEngine.Object.Destroy(item);
        else UnityEngine.Object.DestroyImmediate(item);
    }

    public void Dispose()
    {
        ReleaseSurface();
        render.Dispose();
        Destroy(glyphs);
        Destroy(material);
    }
}
