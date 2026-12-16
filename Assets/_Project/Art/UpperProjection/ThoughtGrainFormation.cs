using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

internal enum ThoughtPlate { Meat, Memo, Sale, Phone, Bricks, Tent, Beer, Family, Fire, Smoke, Calendar, Music, Table, Solitude, Feline, Ramen }

internal sealed class ThoughtGrainFormation : IDisposable
{
    internal const int Width = 1920, Height = 1080;
    internal const float WallFlightSeconds = 15f;
    // Both chapters use the same flight clock. The first moving cut overlaps
    // the particle stream as its core crosses into the lower picture.
    // Keep the cut on its original cue. Let the last flakes drift over the new shot.
    internal const float DropSeconds = 4.6f;
    internal const float FilmDelay = 2.04f;
    internal const float FilmContact = FilmDelay / DropSeconds;
    internal const float FilmAt = WallFlightSeconds + FilmDelay;
    // The authored coordinates (including all animation and pointer forces)
    // remain in the original 1920-wide picture. Only the viewing window widens.
    int surfaceWidth;
    internal RenderTexture Surface { get; private set; }
    readonly ProjectionPointerWake wake = new();
    ComputeBuffer grains, sources;
    Material material;
    int count;
    // The full-wall camera spans two panels even before the descent begins.
    bool fullWall;
    bool twoScreens;
    bool spatial;
    bool layeredStill;
    ThoughtFlightSettings flightSettings;
    CommandBuffer commands;
    Vector2 pointer;
    float attention;

    internal static Vector2 PageUV(Vector2 viewportUV, float aspect)
    {
        float ratio = aspect / ((float)Width / Height);
        Vector2 scale = new(Mathf.Max(1, ratio), Mathf.Max(1, 1 / ratio));
        return Vector2.Scale(viewportUV - Vector2.one * .5f, scale) + Vector2.one * .5f;
    }

    internal static ThoughtGrainFormation Create(ThoughtPlate plate, Vector2[] glyph, int surfaceWidth = Width, bool fullWall = false)
    {
        var composition = Resources.Load<TextAsset>("ThoughtGrains/Compositions/" + plate);
        var data = composition ? composition : Resources.Load<TextAsset>("ThoughtGrains/" + plate);
        var shader = Resources.Load<Shader>("ThoughtGrainFormation");
        if (!shader || !shader.isSupported || !data) return null;
        byte[] bytes = data.bytes;
        if (bytes.Length < 16) return null;
        bool spatial = composition != null && bytes[3] == '3';
        int stride = bytes[3] == '2' || spatial ? 4 : 3;
        int header = spatial ? 8 : 4;
        if (bytes.Length < header + stride * sizeof(uint) ||
            (bytes.Length - header) % (stride * sizeof(uint)) != 0 ||
            bytes[0] != 'G' || bytes[1] != 'R' || bytes[2] != 'N' || (bytes[3] != '1' && bytes[3] != '2' && !spatial)) return null;
        var result = new ThoughtGrainFormation { surfaceWidth = Mathf.Max(Width,surfaceWidth), fullWall = fullWall };
        try
        {
            result.spatial = spatial;
            result.Prepare(plate, shader, bytes, glyph, stride, composition != null);
            return result;
        }
        catch (Exception error)
        {
            result.Dispose();
            Debug.LogWarning("파티클 형체화를 준비하지 못했습니다. " + plate + " " + error.Message);
            return null;
        }
    }

    void Prepare(ThoughtPlate plate, Shader shader, byte[] bytes, Vector2[] glyph, int stride, bool composition)
    {
        int header = spatial ? 8 : 4;
        var words = new uint[(bytes.Length - header) / sizeof(uint)];
        Buffer.BlockCopy(bytes, header, words, 0, words.Length * sizeof(uint));
        grains = new ComputeBuffer(words.Length, sizeof(uint));
        grains.SetData(words);
        if (glyph == null || glyph.Length == 0) glyph = new[] { new Vector2(.5f, .5f) };
        sources = new ComputeBuffer(glyph.Length, 2 * sizeof(float));
        sources.SetData(glyph);
        material = new Material(shader) { hideFlags = HideFlags.DontSave };
        material.SetFloat("_SheetScale",Width/(float)surfaceWidth);
        material.SetFloat("_FullWall",fullWall ? 1 : 0);
        material.SetFloat("_WallFlightSeconds", WallFlightSeconds);
        material.SetFloat("_DropSeconds", DropSeconds);
        // Beer has an animated 2D rig rather than a GRN3 depth channel. Let the
        // exhibition shader place it in depth for the full spatial hold.
        layeredStill = surfaceWidth > Width && !composition && plate == ThoughtPlate.Beer;
        if (layeredStill)
        {
            flightSettings = Resources.Load<ThoughtFlightSettings>("ThoughtFlightSettings");
            material.SetVector("_ThoughtFlightAnchor", new Vector4(.5f,.5f,0,0));
        }
        bool traced = !composition && (plate == ThoughtPlate.Feline || plate == ThoughtPlate.Ramen);
        if (composition) material.EnableKeyword("EXHIBITION_COMPOSITION");
        else if (traced)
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
        count = traced || composition ? baseGrains : baseGrains + grainsPerRibbon * lanes;
        if (spatial)
        {
            flightSettings = Resources.Load<ThoughtFlightSettings>("ThoughtFlightSettings");
            var flightAnchor = new Vector4(
                BitConverter.ToUInt16(bytes,4) / 65535f, BitConverter.ToUInt16(bytes,6) / 65535f, 0, 0);
            material.SetVector("_ThoughtFlightAnchor",flightAnchor);
            float paletteExposure = plate switch
            {
                ThoughtPlate.Meat => 1.14f,
                ThoughtPlate.Memo => .72f,
                ThoughtPlate.Sale => .93f,
                ThoughtPlate.Phone => .86f,
                ThoughtPlate.Bricks => 1.06f,
                ThoughtPlate.Tent => .88f,
                ThoughtPlate.Family => .78f,
                ThoughtPlate.Fire => .73f,
                ThoughtPlate.Smoke => .75f,
                ThoughtPlate.Calendar => 1.14f,
                ThoughtPlate.Music => .90f,
                ThoughtPlate.Table => 1.18f,
                ThoughtPlate.Solitude => .92f,
                ThoughtPlate.Feline => 1.56f,
                ThoughtPlate.Ramen => 1.16f,
                _ => 1f,
            };
            material.SetFloat("_ThoughtGradeGain", paletteExposure);
            int spacing = ThoughtFlightSettings.TrailSpacing;
            int samples = ThoughtFlightSettings.TrailSamples;
            int trailCount = ((baseGrains + spacing - 1) / spacing) * samples;
            int splinterSpacing = ThoughtFlightSettings.SplinterSpacing;
            int splinters = ThoughtFlightSettings.SplintersPerGrain;
            material.SetInt("_ThoughtTrailSpacing",spacing);
            material.SetInt("_ThoughtTrailSamples",samples);
            material.SetInt("_ThoughtTrailCount",trailCount);
            material.SetInt("_ThoughtSplinterSpacing",splinterSpacing);
            material.SetInt("_ThoughtSplintersPerGrain",splinters);
            count += trailCount + ((baseGrains + splinterSpacing - 1) / splinterSpacing) * splinters;
        }
        // This last group is procedural, outside the packed image and its trails.
        material.SetInt("_HorizonStart", count);
        if (surfaceWidth > Width && (spatial || layeredStill)) count += 8400;
        SetSurface(false);
    }

    internal void SetSurface(bool joined)
    {
        bool reuse = Surface && (fullWall || twoScreens == joined);
        twoScreens = joined;
        if (reuse) return;
        var previous = Surface;
        commands?.Release();
        Surface = new RenderTexture(surfaceWidth, (fullWall || joined) ? Height*2 : Height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
        { name = joined ? "두 화면을 잇는 입자" : "생각의 빛 입자", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        if (!Surface.Create()) throw new InvalidOperationException("RenderTexture");
        commands = new CommandBuffer { name = Surface.name };
        commands.SetRenderTarget(Surface);
        commands.ClearRenderTarget(false, true, fullWall || joined ? Color.clear : Color.black);
        commands.DrawProcedural(Matrix4x4.identity, material, 0, MeshTopology.Triangles, 6, count);
        if (previous) { previous.Release(); UnityEngine.Object.Destroy(previous); }
    }

    internal void Render(float age, float dt, Vector2 uv, bool inside, float release = 0, float flightAge = -1)
    {
        float half = .5f*surfaceWidth/Width;
        inside &= Mathf.Abs(uv.x-.5f)<=half && uv.y >= 0 && uv.y <= 1;
        // The pointer arrives normalized to the visible wall. Keep the grain
        // simulation in authored units (1080 px per vertical unit).
        if (fullWall) uv.y = .5f + 2f * (uv.y - .5f);
        // Let a fading stroke stay where the viewer actually left it.
        if (inside) pointer = uv;
        attention = Mathf.Lerp(attention, inside ? 1 : 0, 1 - Mathf.Exp(-12 * dt));
        float clock = flightAge < 0 ? age : flightAge;
        var moment = new Vector4(Mathf.Max(0, age), Mathf.Clamp01(release), twoScreens ? 1 : 0, clock);
        material.SetVector("_Moment",moment);
        if (spatial || layeredStill)
        {
            Vector4 motion = flightSettings ? flightSettings.Motion : ThoughtFlightSettings.DefaultMotion;
            float lifetime = flightSettings ? flightSettings.Lifetime : ThoughtFlightSettings.DefaultLifetime;
            float burst = flightSettings ? flightSettings.Burst : ThoughtFlightSettings.DefaultBurst;
            material.SetVector("_ThoughtFlight",motion);
            material.SetVector("_ThoughtRelease", flightSettings ? flightSettings.Release : ThoughtFlightSettings.DefaultRelease);
            material.SetFloat("_ThoughtLifetime",lifetime);
            material.SetFloat("_ThoughtBurst",burst);
            material.SetFloat("_ThoughtFlightAge",clock);
        }
        material.SetVector("_Pointer", new Vector4(pointer.x, pointer.y, attention, .092f));
        material.SetVectorArray("_Wake", wake.Update(uv, inside, .087f));
        material.SetVectorArray("_Travel", wake.Directions);
        Graphics.ExecuteCommandBuffer(commands);
    }

    internal void RenderDescent(float progress, float dt)
    {
        float elapsed = Mathf.Clamp01(progress) * DropSeconds;
        float coast = .44f * (1f - Mathf.Exp(-elapsed/.44f));
        Render(WallFlightSeconds + elapsed, dt, Vector2.zero, false, progress, WallFlightSeconds + coast);
    }

    internal bool UsesSpatialFlight => spatial || layeredStill;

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

    internal ProjectedGrainPicture(Camera camera, Transform owner, float now, ThoughtPlate motif, Vector2[] source,
        int surfaceWidth = ThoughtGrainFormation.Width, bool fullWall = false)
        : base(camera, owner, now, "생각의 입자 · " + motif)
    {
        formation = ThoughtGrainFormation.Create(motif, source, surfaceWidth, fullWall);
        if (formation == null) return;
        view = Page.gameObject.AddComponent<RawImage>();
        view.texture = formation.Surface;
        view.raycastTarget = false;
        FitArtwork(new Vector2(formation.Surface.width, ThoughtGrainFormation.Height));
    }

    internal bool UsesSpatialFlight => formation != null && formation.UsesSpatialFlight;

    protected bool Falling { get; private set; }
    float lastFlightAge;
    ProjectionFilmEdge edge;

    internal void JoinFilm(ADHD.Flow.LowerScreen film, Camera camera)
    {
        edge = film.CreateGalleryEdge(view,camera,true);
    }

    internal Texture StartDescent()
    {
        Falling = true;
        formation.SetSurface(true);
        view.texture = formation.Surface;
        view.uvRect = new Rect(0,.5f,1,.5f);
        return formation.Surface;
    }

    protected override void Render(float age, float dt, Vector2 point, bool onImage,
        Vector2 eye, Vector2 look, float attention, float release)
    {
        Vector2 uv = new(.5f + point.x / ThoughtGrainFormation.Width, .5f + point.y / ThoughtGrainFormation.Height);
        view.color = new Color(1,1,1,Falling ? 1 : 1-release);
        if (edge) edge.strength = Falling ? 1-Mathf.SmoothStep(0,1,Mathf.Clamp01(release*3)) : 1;
        if (Falling && formation.Surface.width > ThoughtGrainFormation.Width && formation.UsesSpatialFlight)
        {
            formation.RenderDescent(release,dt);
            return;
        }
        if (!Falling) lastFlightAge = age;
        float coast = Falling && formation.Surface.width > ThoughtGrainFormation.Width
            ? .72f * (1 - Mathf.Exp(-Mathf.Max(0,age-lastFlightAge)/.72f)) : 0f;
        formation.Render(age, dt, uv, onImage, release, lastFlightAge + coast);
    }

    protected override void Release()
    {
        if (edge) { edge.enabled = false; UnityEngine.Object.Destroy(edge.gameObject); }
        formation?.Dispose();
    }
}
