using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Each grain keeps the position and colour of a real point in the source artwork.
internal sealed class RamenLightGrains : MaskableGraphic
{
    struct Grain { internal Vector2 point; internal Color32 colour; }
    readonly List<Grain> samples = new List<Grain>(5500);

    internal void Sample(Texture2D source)
    {
        samples.Clear();
        var pixels = source.GetPixels32();
        var random = new System.Random(473);
        for (int y = 0; y < source.height; ++y)
        for (int x = 0; x < source.width; ++x)
        {
            Color32 colour = pixels[y * source.width + x];
            int light = Mathf.Max(colour.r, Mathf.Max(colour.g, colour.b));
            if (light < 23 || random.NextDouble() >= .11 + .32 * light / 255.0) continue;
            samples.Add(new Grain {
                point = new Vector2(x + .5f - source.width * .5f, y + .5f - source.height * .5f),
                colour = colour
            });
        }
        SetVerticesDirty();
    }

    static void AddGrain(VertexHelper vh, Vector2 home, Color32 colour, float route, float seed)
    {
        // UV1 carries an unscaled home position or a route and a stable phase.
        int i = vh.currentVertCount;
        var v = UIVertex.simpleVert;
        v.position = home;
        v.color = colour;
        v.uv1 = new Vector4(home.x, home.y, route, seed);
        v.uv0 = Vector2.zero;
        vh.AddVert(v);
        v.uv0 = Vector2.up;
        vh.AddVert(v);
        v.uv0 = Vector2.one;
        vh.AddVert(v);
        v.uv0 = Vector2.right;
        vh.AddVert(v);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i, i + 2, i + 3);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        foreach (Grain sample in samples)
            AddGrain(vh, sample.point, sample.colour, 0, 0);

        const int grainsPerRoute = 96;
        for (int route = 1; route <= 4; route++)
        for (int i = 0; i < grainsPerRoute; i++)
        {
            float seed = Mathf.Repeat((i + .5f) * .61803399f + route * .271f, 1);
            AddGrain(vh, Vector2.zero, Color.white, route, seed);
        }
    }
}
