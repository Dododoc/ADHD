using System;
using UnityEngine;
using UnityEngine.Rendering;

// A small additive plate over the original type floor. It is black until the
// pointer travels and is held at release so the outgoing grains can sample it.
internal sealed class OpeningLandscape : IDisposable
{
    const int SegmentCount = 24;
    const float Interval = .05f;
    const float Lifetime = 1.10f;
    readonly Vector4[] segments = new Vector4[SegmentCount];
    readonly Vector4[] times = new Vector4[SegmentCount];
    readonly Material material;
    readonly Mesh strands;
    readonly MaterialPropertyBlock brush = new();
    readonly CommandBuffer draw = new() { name = "Opening • vertical threads" };
    RenderTexture plate;
    int next;
    Vector2 previous;
    float sampledAt, lastStroke = -10f, renderedAt = -10f;
    bool onFloor, frozen;

    public OpeningLandscape()
    {
        material = new Material(Resources.Load<Shader>("OpeningLandscape"));
        strands = BuildStrands();
    }

    public void Render(Camera camera, MaterialPropertyBlock paper, Vector2 pointer, bool valid, bool releasing)
    {
        if (frozen && releasing) return;
        float now = Time.unscaledTime;
        Vector4 frame = paper.GetVector("_OpeningFrame");
        float width = frame.z-frame.x, height = frame.w-frame.y;
        float horizon = (paper.GetFloat("_OpeningHorizon")-frame.y)/height;
        float top = horizon-.042f;
        Vector2 uv = new((pointer.x-frame.x)/width,(pointer.y-frame.y)/height);
        bool inside = valid && uv.x >= 0 && uv.x <= 1 && uv.y >= 0 && uv.y < top;
        float aspect = width/height;
        if (inside && onFloor && now-sampledAt >= Interval)
        {
            Vector2 delta = uv-previous;
            float distance = new Vector2(delta.x*aspect,delta.y).magnitude;
            if (distance > .0012f)
            {
                float speed = distance/Mathf.Max(Interval,now-sampledAt);
                float force = Mathf.SmoothStep(.40f,1f,Mathf.Clamp01(speed/1.15f));
                segments[next] = new Vector4(previous.x,previous.y,uv.x,uv.y);
                times[next] = new Vector4(sampledAt,now,force,.112f+.09f*force);
                next = (next+1)%SegmentCount;
                lastStroke = now;
                previous = uv;
                sampledAt = now;
            }
            else if (distance < .00015f)
                sampledAt = now;
        }
        else if (inside && !onFloor)
        {
            previous = uv;
            sampledAt = now;
        }
        onFloor = inside;
        frozen = releasing;
        if (now-lastStroke > Lifetime)
        {
            paper.SetTexture("_OpeningThreads",Texture2D.blackTexture);
            return;
        }
        int w = Mathf.Clamp(camera.pixelWidth,640,2560);
        int h = Mathf.Clamp(Mathf.RoundToInt(w/aspect),180,2160);
        if (plate == null || plate.width != w || plate.height != h || !plate.IsCreated())
        {
            ReleasePlate();
            plate = new RenderTexture(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear)
            {
                name = "Opening • cursor threads", filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave
            };
            plate.Create();
        }
        else if (!releasing && now-renderedAt < 1f/60f) return;
        brush.SetTexture("_OpeningFloor",paper.GetTexture("_OpeningFloor"));
        brush.SetVector("_OpeningFloorLayout",paper.GetVector("_OpeningFloorLayout"));
        brush.SetVector("_OpeningFrame",frame);
        brush.SetFloat("_OpeningHorizon",paper.GetFloat("_OpeningHorizon"));
        brush.SetVector("_OpeningFlow",paper.GetVector("_OpeningFlow"));
        brush.SetVectorArray("_Segments",segments);
        brush.SetVectorArray("_StrokeTimes",times);
        brush.SetVector("_Page",new Vector4(aspect,top,w,h));
        brush.SetFloat("_BrushTime",now);
        draw.Clear();
        draw.SetRenderTarget(plate);
        draw.ClearRenderTarget(false,true,Color.clear);
        draw.DrawMesh(strands,Matrix4x4.identity,material,0,0,brush);
        Graphics.ExecuteCommandBuffer(draw);
        paper.SetTexture("_OpeningThreads",plate);
        renderedAt = now;
    }

    static Mesh BuildStrands()
    {
        const int columns = 78, rows = 32, count = columns*rows;
        // Every twelfth filament carries a small patch cut from its own floor coordinates.
        const int patches = (count+11)/12;
        var points = new Vector3[(count+patches)*4];
        var corners = new Vector2[points.Length];
        var indices = new int[(count+patches)*6];
        var random = new System.Random(769);
        float Rand() => (float)random.NextDouble();
        for (int i=0;i<count;i++)
        {
            float x = (i%columns+.10f+.80f*Rand())/columns;
            float depth = (i/columns+.12f+.76f*Rand())/rows;
            Vector3 root = new(x,1-Mathf.Pow(1-depth,1.36f),Rand());
            AddQuad(i,root);
            if (i%12==0) { root.z+=2; AddQuad(count+i/12,root); }
        }
        void AddQuad(int index,Vector3 root)
        {
            int k = index*4, t = index*6;
            for (int j=0;j<4;j++)
            {
                points[k+j] = root;
                corners[k+j] = new Vector2((j%2)*2-1,j/2);
            }
            indices[t]=k; indices[t+1]=k+1; indices[t+2]=k+2;
            indices[t+3]=k+2; indices[t+4]=k+1; indices[t+5]=k+3;
        }
        var mesh = new Mesh { name = "Opening • floor filaments" };
        mesh.vertices=points;
        mesh.uv=corners;
        mesh.triangles=indices;
        mesh.UploadMeshData(true);
        return mesh;
    }

    void ReleasePlate()
    {
        if (plate == null) return;
        plate.Release();
        UnityEngine.Object.Destroy(plate);
        plate = null;
    }

    public void Dispose()
    {
        ReleasePlate();
        draw.Release();
        UnityEngine.Object.Destroy(strands);
        UnityEngine.Object.Destroy(material);
    }
}
