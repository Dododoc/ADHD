using System.Collections.Generic;
using UnityEngine;

internal sealed class CampDotType
{
    internal sealed class Label
    {
        public Texture2D Texture;
        public Vector2 Size;
        public List<Vector3> Points;
    }

    private readonly MarketLettering lettering;
    private readonly Dictionary<(string, int, int), Label> labels = new();
    private const float SampleScale = 2f;
    private readonly bool paper;

    internal CampDotType(MarketLettering lettering, string alphabet, bool paper = false)
    {
        this.lettering = lettering;
        this.paper = paper;
        lettering.Cache(alphabet);
    }

    internal Label Get(string words, int em, int maxWidth)
    {
        var key = (words,em,maxWidth);
        if (labels.TryGetValue(key,out Label art)) return art;

        var points = new List<Vector3>();
        lettering.Typeset(points,words,Vector2.zero,em,maxWidth - 8);
        Vector2 extent = Vector2.one * 4;
        foreach (Vector3 p in points)
        {
            extent.x = Mathf.Max(extent.x,Mathf.Abs(p.x) + 4);
            extent.y = Mathf.Max(extent.y,Mathf.Abs(p.y) + 4);
        }
        int width = Mathf.CeilToInt(extent.x * 2 * SampleScale);
        int height = Mathf.CeilToInt(extent.y * 2 * SampleScale);
        Color32[] pixels = new Color32[width * height];
        var random = new System.Random(words.Length * 83 + em * 49 + maxWidth);
        float dotRadius = Mathf.Clamp(em * .033f,.78f,1.94f) * SampleScale;
        if (paper) dotRadius = em*.021f*SampleScale;

        foreach (Vector3 p in points)
        {
            float x = width * .5f + p.x * SampleScale + ((float)random.NextDouble() - .5f) * .84f;
            float y = height * .5f + p.y * SampleScale + ((float)random.NextDouble() - .5f) * .84f;
            float radius = dotRadius * (.88f + .26f * (float)random.NextDouble());
            float light = .88f + .12f * (float)random.NextDouble();
            int left = Mathf.Max(0,Mathf.FloorToInt(x-radius));
            int right = Mathf.Min(width-1,Mathf.CeilToInt(x+radius));
            int bottom = Mathf.Max(0,Mathf.FloorToInt(y-radius));
            int top = Mathf.Min(height-1,Mathf.CeilToInt(y+radius));
            for (int row = bottom; row <= top; row++)
            for (int column = left; column <= right; column++)
            {
                float distance = new Vector2(column+.5f-x,row+.5f-y).magnitude;
                byte alpha = (byte)Mathf.RoundToInt(255 * light * Mathf.Clamp01((radius+.3f-distance) / 1.17f));
                int pixel = row * width + column;
                if (alpha > pixels[pixel].a) pixels[pixel] = new Color32(255,255,255,alpha);
            }
        }
        if (paper)
        {
            var mask = new byte[width*height];
            Rect area = new(-width/(2*SampleScale),-height/(2*SampleScale),width/SampleScale,height/SampleScale);
            lettering.Typeset(null,words,Vector2.zero,em,maxWidth-8,0,
                (c,x,y,size) => lettering.StampGlyph(mask,0,width,width,height,area,c,x,y,size));
            for (int i = 0; i < pixels.Length; i++) pixels[i].r = mask[i];
        }
        var texture = new Texture2D(width,height,TextureFormat.RGBA32,paper,paper)
        {
            name = "캠핑장 생각 도트", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
        };
        texture.SetPixels32(pixels);
        texture.Apply(paper,true);
        art = new Label { Texture = texture, Size = new Vector2(width,height) / SampleScale, Points = points };
        labels.Add(key,art);
        return art;
    }

    internal void Dispose()
    {
        foreach (Label art in labels.Values) Object.Destroy(art.Texture);
        labels.Clear();
    }
}
