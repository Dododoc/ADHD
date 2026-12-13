// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Three currents of silver dust close around a shared centre as the camera becomes ready.</summary>
public sealed class ExhibitionPreparationArt : IDisposable
{
    const float Extent = 1.34f;
    readonly Mesh grains;
    readonly Material material;
    readonly CommandBuffer commands;
    RenderTexture surface;

    public ExhibitionPreparationArt()
    {
        var shader = Resources.Load<Shader>("ParticlePrelude/PreparationCurrents");
        if (!shader || !shader.isSupported)
            throw new InvalidOperationException("준비 화면의 입자 셰이더를 불러올 수 없습니다.");
        material = new Material(shader) { name = "Silver currents", hideFlags = HideFlags.HideAndDontSave };
        grains = MakeGrains();
        commands = new CommandBuffer { name = "Silver preparation currents" };
    }

    static Mesh MakeGrains()
    {
        const int perCurrent = 360, total = 3 * perCurrent + 1;
        var points = new Vector3[total * 4];
        var corners = new Vector2[points.Length];
        var seeds = new Color32[points.Length];
        var indices = new int[total * 6];
        var random = new System.Random(1703);
        Vector2[] quad = { new Vector2(-1,-1), new Vector2(1,-1), new Vector2(1,1), new Vector2(-1,1) };
        for (int i = 0; i < total; i++)
        {
            float ordinal = (i % perCurrent + (float)random.NextDouble()) / perCurrent;
            var point = new Vector3(ordinal, i / perCurrent, (float)random.NextDouble());
            var seed = new Color32((byte)random.Next(256), (byte)random.Next(256),
                (byte)random.Next(256), (byte)random.Next(256));
            int v = 4 * i, face = 6 * i;
            for (int j = 0; j < quad.Length; j++)
            {
                points[v + j] = point;
                corners[v + j] = quad[j];
                seeds[v + j] = seed;
            }
            indices[face] = indices[face + 3] = v;
            indices[face + 1] = v + 1;
            indices[face + 2] = indices[face + 4] = v + 2;
            indices[face + 5] = v + 3;
        }
        var mesh = new Mesh { name = "Preparation grains", hideFlags = HideFlags.HideAndDontSave };
        mesh.vertices = points;
        mesh.uv = corners;
        mesh.colors32 = seeds;
        mesh.triangles = indices;
        mesh.UploadMeshData(true);
        return mesh;
    }

    // Pixel coordinates are measured from the upper left, just like the nine points.
    public void Draw(Vector2 center, Vector2 firstTarget, float radius, float secondsSinceClick,
        float readiness, float handoff)
    {
        if (Event.current.type != EventType.Repaint || radius <= 0f || handoff >= 1f) return;
        float open = Mathf.SmoothStep(0f, 1f, secondsSinceClick / 1.15f);
        float travel = Mathf.SmoothStep(0f, 1f, handoff);
        float orbitRadius = Mathf.Max(radius, Mathf.Min(Screen.width, Screen.height) * .19f);
        float size = Mathf.Lerp(Mathf.Lerp(radius * 1.4f, orbitRadius, open), radius, travel);
        var position = Vector2.Lerp(center, firstTarget, travel);
        position.y -= orbitRadius * .24f * Mathf.Sin(Mathf.PI * travel);
        float side = size * 2f * Extent;
        var rect = new Rect(position.x - side * .5f, position.y - side * .5f, side, side);

        // The same small surface follows the artwork. Its storage never changes as it contracts.
        EnsureSurface(Mathf.Clamp(Mathf.CeilToInt(orbitRadius * 2f * Extent), 96, 896));
        var projection = Matrix4x4.Ortho(-Extent, Extent, Extent, -Extent, -1f, 1f);
        material.SetMatrix("_PixelToClip", GL.GetGPUProjectionMatrix(projection, true));
        material.SetVector("_State", new Vector4(Mathf.Repeat(secondsSinceClick, 180f) * (2f * Mathf.PI / 180f),
            Mathf.Clamp01(readiness), travel, open));
        material.SetFloat("_UnitPixels", size);
        material.SetFloat("_ArrivalOpacity", 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.8f, 1f, handoff)));
        commands.Clear();
        commands.SetRenderTarget(surface);
        commands.ClearRenderTarget(false, true, new Color(1f, 1f, 1f, 0f));
        commands.DrawMesh(grains, Matrix4x4.identity, material, 0, 0);
        Graphics.ExecuteCommandBuffer(commands);
        GUI.DrawTexture(rect, surface, ScaleMode.StretchToFill, true);
    }

    void EnsureSurface(int side)
    {
        if (surface && surface.width == side && surface.IsCreated()) return;
        ReleaseSurface();
        surface = new RenderTexture(side, side, 0, RenderTextureFormat.ARGB32) {
            name = "Preparation currents", hideFlags = HideFlags.HideAndDontSave,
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
        if (Application.isPlaying) UnityEngine.Object.Destroy(item);
        else UnityEngine.Object.DestroyImmediate(item);
    }

    public void Dispose()
    {
        ReleaseSurface();
        commands.Dispose();
        Destroy(grains);
        Destroy(material);
    }
}
}
