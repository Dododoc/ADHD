// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System.Collections.Generic;
using UnityEngine;

internal sealed class CampDotType
{
    internal sealed class Label
    {
        public Texture2D Texture;
        public Vector2 Size;
        public List<Vector3> Points;
        internal Mesh Grains;
        internal Material Ink;
        internal float Phase;

        internal bool PaintFloating(Rect image,float assembly,float opacity,float focus,float signal,float motion=1,
            Vector4 flight=default, Rect? clipPixels=null)
        {
            if (Grains==null || Ink==null) return false;
            Vector2 scale=image.size/Size;
            var transform=GUI.matrix*Matrix4x4.TRS(image.center,Quaternion.identity,new Vector3(scale.x,-scale.y,1));
            Ink.SetVector("_Ink",new Vector4(assembly,opacity,focus,signal));
            Ink.SetVector("_Rhythm",new Vector4(Time.unscaledTime,Phase,motion,0));
            Ink.SetVector("_Flight",flight);
            Vector2 topLeft = GUI.matrix.MultiplyPoint3x4(Vector3.zero);
            Vector2 bottomRight = GUI.matrix.MultiplyPoint3x4(ThoughtFringe.CanvasSize);
            if (clipPixels is Rect strip) { topLeft = strip.min; bottomRight = strip.max; }
            Ink.SetVector("_Page",new Vector4(topLeft.x,topLeft.y,bottomRight.x,bottomRight.y));
            GL.PushMatrix();
            try
            {
                GL.LoadPixelMatrix(0,Screen.width,Screen.height,0);
                if (!Ink.SetPass(0)) return false;
                Graphics.DrawMeshNow(Grains,transform);
            }
            finally { GL.PopMatrix(); }
            return true;
        }
    }

    private readonly MarketLettering lettering;
    private readonly Dictionary<(string, int, int, float), Label> labels = new();
    private const float SampleScale = 2f;
    private readonly bool paper;
    private readonly Material floatingInk;
    private static readonly Vector2[] Corners={ new(-1,-1),new(1,-1),new(1,1),new(-1,1) };

    internal CampDotType(MarketLettering lettering, string alphabet, bool paper = false)
    {
        this.lettering = lettering;
        this.paper = paper;
        if (!string.IsNullOrEmpty(alphabet)) lettering.Cache(alphabet);
        if (!paper)
        {
            var shader=Resources.Load<Shader>("FlowFinalCampBuoyantType");
            if (shader!=null && shader.isSupported)
                floatingInk=new Material(shader){hideFlags=HideFlags.DontSave};
        }
    }

    internal string WrapAtSize(string words, int em, int maxWidth) =>
        lettering.WrapAtSize(words, em, maxWidth-8);

    internal Label Get(string words, int em, int maxWidth, float density=1f)
    {
        var key = (words,em,maxWidth,density);
        if (labels.TryGetValue(key,out Label art)) return art;

        var points = new List<Vector3>();
        var frames = floatingInk!=null ? new List<Vector4>() : null;
        lettering.Typeset(points,words,Vector2.zero,em,maxWidth-8,tagWords:frames!=null,frames:frames);
        // Thin the actual mesh once. Keep the same sample mask for every repaint.
        if (density < 1f)
        {
            int kept = 0;
            float carry = .5f;
            for (int i = 0; i < points.Count; i++)
            {
                carry += density;
                if (carry < 1f) continue;
                carry -= 1f;
                points[kept] = points[i];
                if (frames != null) frames[kept] = frames[i];
                kept++;
            }
            frames?.RemoveRange(kept, points.Count - kept);
            points.RemoveRange(kept, points.Count - kept);
        }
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
        if (frames!=null && points.Count>0)
        {
            int hash=17;
            foreach(char c in words) hash=unchecked(hash*31+c);
            art.Phase=(hash & 65535)*(.000096f);
            art.Ink=floatingInk;
            art.Grains=BuildGrains(points,frames,hash);
        }
        labels.Add(key,art);
        return art;
    }

    private static Mesh BuildGrains(List<Vector3> points,List<Vector4> frames,int seed)
    {
        var random=new System.Random(seed);
        int count=points.Count*4;
        var vertices=new Vector3[count];
        var corners=new Vector2[count];
        var glyphFrames=new Vector4[count];
        var noise=new Vector2[count];
        var triangles=new int[points.Count*6];
        for(int i=0;i<points.Count;i++)
        {
            var at=points[i];
            var grain=new Vector2((float)random.NextDouble(),(float)random.NextDouble());
            int first=i*4, index=i*6;
            for(int j=0;j<4;j++)
            {
                vertices[first+j]=at;
                corners[first+j]=Corners[j];
                glyphFrames[first+j]=frames[i];
                noise[first+j]=grain;
            }
            triangles[index]=first; triangles[index+1]=first+1; triangles[index+2]=first+2;
            triangles[index+3]=first; triangles[index+4]=first+2; triangles[index+5]=first+3;
            // Sculpture and connecting-thread callers use flat positions in the original layout.
            points[i]=new Vector3(at.x,at.y,0);
        }
        var mesh=new Mesh {name="Camp thought grains",hideFlags=HideFlags.DontSave};
        if(count>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices=vertices; mesh.uv=corners;
        mesh.SetUVs(1,glyphFrames); mesh.SetUVs(2,noise);
        mesh.SetIndices(triangles,MeshTopology.Triangles,0);
        mesh.UploadMeshData(true);
        return mesh;
    }

    internal void Dispose()
    {
        foreach (Label art in labels.Values)
        {
            Object.Destroy(art.Texture);
            if (art.Grains!=null) Object.Destroy(art.Grains);
        }
        if (floatingInk!=null) Object.Destroy(floatingInk);
        labels.Clear();
    }
}
}
