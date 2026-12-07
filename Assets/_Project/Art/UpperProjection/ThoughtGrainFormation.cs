using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

internal enum ThoughtPlate { Meat, Memo, Sale, Phone, Bricks, Tent, Beer, Family, Fire, Smoke, Calendar, Music, Table, Solitude, Feline, Ramen }

internal sealed class ThoughtGrainFormation : IDisposable
{
    internal const int Width = 1920, Height = 1080;
    internal RenderTexture Surface { get; private set; }
    readonly ProjectionPointerWake wake = new();
    ComputeBuffer grains, sources;
    Material material;
    int count;
    bool twoScreens;
    CommandBuffer commands;
    Vector2 pointer;
    float attention;

    internal static Vector2 PageUV(Vector2 viewportUV, float aspect)
    {
        float ratio = aspect / ((float)Width / Height);
        Vector2 scale = new(Mathf.Max(1, ratio), Mathf.Max(1, 1 / ratio));
        return Vector2.Scale(viewportUV - Vector2.one * .5f, scale) + Vector2.one * .5f;
    }

    internal static ThoughtGrainFormation Create(ThoughtPlate plate, Vector2[] glyph)
    {
        var data = Resources.Load<TextAsset>("ThoughtGrains/" + plate);
        var shader = Resources.Load<Shader>("ThoughtGrainFormation");
        if (!shader || !shader.isSupported || !data) return null;
        byte[] bytes = data.bytes;
        if (bytes.Length < 16) return null;
        int stride = bytes[3] == '2' ? 4 : 3;
        if ((bytes.Length - 4) % (stride * sizeof(uint)) != 0 ||
            bytes[0] != 'G' || bytes[1] != 'R' || bytes[2] != 'N' || (bytes[3] != '1' && bytes[3] != '2')) return null;
        var result = new ThoughtGrainFormation();
        try
        {
            result.Prepare(plate, shader, bytes, glyph, stride);
            return result;
        }
        catch (Exception error)
        {
            result.Dispose();
            Debug.LogWarning("파티클 형체화를 준비하지 못했습니다. " + plate + " " + error.Message);
            return null;
        }
    }

    void Prepare(ThoughtPlate plate, Shader shader, byte[] bytes, Vector2[] glyph, int stride)
    {
        var words = new uint[(bytes.Length - 4) / sizeof(uint)];
        Buffer.BlockCopy(bytes, 4, words, 0, words.Length * sizeof(uint));
        grains = new ComputeBuffer(words.Length, sizeof(uint));
        grains.SetData(words);
        if (glyph == null || glyph.Length == 0) glyph = new[] { new Vector2(.5f, .5f) };
        sources = new ComputeBuffer(glyph.Length, 2 * sizeof(float));
        sources.SetData(glyph);
        material = new Material(shader) { hideFlags = HideFlags.DontSave };
        bool traced = plate == ThoughtPlate.Feline || plate == ThoughtPlate.Ramen;
        if (traced)
        {
            string path = "ThoughtGrains/" + plate;
            var laneHeights = Resources.Load<Texture2D>(path + "Lanes");
            var visibility = Resources.Load<Texture2D>(path + "Visibility");
            if (!laneHeights || !visibility) throw new InvalidOperationException("Missing ribbon map for " + plate);
            material.EnableKeyword("TRACED_THOUGHT");
            material.SetTexture("_LaneHeights", laneHeights);
            material.SetTexture("_LaneVisibility", visibility);
        }
        else material.SetTexture("_RibbonChannels",Resources.Load<Texture2D>("ThoughtRibbonChannels"));
        int baseGrains = words.Length / stride;
        material.SetInt("_BaseGrains",baseGrains);
        material.SetBuffer("_Grains", grains);
        material.SetBuffer("_Sources", sources);
        material.SetInt("_SourceCount", glyph.Length);
        material.SetInt("_Plate", (int)plate);
        material.SetInt("_GrainStride", stride);
        const int grainsPerRibbon = 384 * 64;
        int lanes = plate == ThoughtPlate.Sale || plate == ThoughtPlate.Bricks || plate == ThoughtPlate.Family ||
            plate == ThoughtPlate.Smoke || plate == ThoughtPlate.Table ? 2 : 3;
        count = traced ? baseGrains : baseGrains + grainsPerRibbon * lanes;
        SetSurface(false);
    }

    internal void SetSurface(bool joined)
    {
        if (Surface && twoScreens == joined) return;
        twoScreens = joined;
        var previous = Surface;
        commands?.Release();
        Surface = new RenderTexture(Width, joined ? Height*2 : Height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
        { name = joined ? "두 화면을 잇는 입자" : "생각의 빛 입자", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        if (!Surface.Create()) throw new InvalidOperationException("RenderTexture");
        commands = new CommandBuffer { name = Surface.name };
        commands.SetRenderTarget(Surface);
        commands.ClearRenderTarget(false, true, joined ? Color.clear : Color.black);
        commands.DrawProcedural(Matrix4x4.identity, material, 0, MeshTopology.Triangles, 6, count);
        if (previous) { previous.Release(); UnityEngine.Object.Destroy(previous); }
    }

    internal void Render(float age, float dt, Vector2 uv, bool inside, float release = 0)
    {
        inside &= uv.x >= 0 && uv.x <= 1 && uv.y >= 0 && uv.y <= 1;
        // Let a fading stroke stay where the viewer actually left it.
        if (inside) pointer = uv;
        attention = Mathf.Lerp(attention, inside ? 1 : 0, 1 - Mathf.Exp(-12 * dt));
        material.SetVector("_Moment", new Vector4(Mathf.Max(0, age), Mathf.Clamp01(release), twoScreens ? 1 : 0, 0));
        material.SetVector("_Pointer", new Vector4(pointer.x, pointer.y, attention, .092f));
        material.SetVectorArray("_Wake", wake.Update(uv, inside, .087f));
        material.SetVectorArray("_Travel", wake.Directions);
        Graphics.ExecuteCommandBuffer(commands);
    }

    public void Dispose()
    {
        commands?.Release();
        grains?.Release();
        sources?.Release();
        if (material) UnityEngine.Object.Destroy(material);
        if (Surface) { Surface.Release(); UnityEngine.Object.Destroy(Surface); }
        Surface = null;
    }
}

internal class ProjectedGrainPicture : ProjectedMarketPicture
{
    readonly ThoughtGrainFormation formation;
    readonly RawImage view;

    internal ProjectedGrainPicture(Camera camera, Transform owner, float now, ThoughtPlate motif, Vector2[] source)
        : base(camera, owner, now, "생각의 입자 · " + motif)
    {
        formation = ThoughtGrainFormation.Create(motif, source);
        if (formation == null) return;
        view = Page.gameObject.AddComponent<RawImage>();
        view.texture = formation.Surface;
        view.raycastTarget = false;
        FitArtwork(new Vector2(ThoughtGrainFormation.Width, ThoughtGrainFormation.Height));
    }

    bool falling;
    ProjectionFilmEdge edge;

    internal void JoinFilm(ADHD.Flow.LowerScreen film, Camera camera)
    {
        edge = film.CreateGalleryEdge(view,camera,true);
    }

    internal Texture StartDescent()
    {
        falling = true;
        formation.SetSurface(true);
        view.texture = formation.Surface;
        view.uvRect = new Rect(0,.5f,1,.5f);
        return formation.Surface;
    }

    protected override void Render(float age, float dt, Vector2 point, bool onImage,
        Vector2 eye, Vector2 look, float attention, float release)
    {
        Vector2 uv = new(.5f + point.x / ThoughtGrainFormation.Width, .5f + point.y / ThoughtGrainFormation.Height);
        view.color = new Color(1,1,1,falling ? 1 : 1-release);
        if (edge) edge.strength = falling ? 1-Mathf.SmoothStep(0,1,Mathf.Clamp01(release*3)) : 1;
        formation.Render(age, dt, uv, onImage, release);
    }

    protected override void Release()
    {
        if (edge) { edge.enabled = false; UnityEngine.Object.Destroy(edge.gameObject); }
        formation?.Dispose();
    }
}
