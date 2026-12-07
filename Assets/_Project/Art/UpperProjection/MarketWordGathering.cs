using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Grain = CampThoughtPuzzle.Grain;

// The lower film contributes live fixations to this passage. Only the subsequent,
// post-sculpture passage has keepsakes. Both use the same perspective grain ink.
internal sealed class MarketWordGathering : IDisposable
{
    const float Period = 64f;
    const float PassageSeconds = 5.6f;
    const float RestSeconds = .45f;
    readonly Camera camera;
    readonly MarketLettering lettering;
    readonly CommandBuffer draw;
    readonly Material ink;
    readonly GameObject canvasObject;
    readonly RawImage surface;
    readonly ProjectionFilmEdge filmEdge;
    readonly Batch folds;
    readonly Batch innerCurrent;
    readonly bool withObjects;
    float lastRise = float.NegativeInfinity;
    internal float ReadyAt => captions.Count == 0 ? 0f : lastRise + PassageSeconds;
    internal float ClosingSeconds => .9f;
    readonly List<Caption> captions = new();
    RenderTexture depthPlate;
    float previousAge = -1f;
    int observed;

    sealed class Batch : IDisposable
    {
        internal readonly ComputeBuffer particles;
        internal readonly MaterialPropertyBlock properties = new();
        internal Batch(List<Grain> points)
        {
            if (points.Count == 0) return;
            particles = new ComputeBuffer(points.Count, 32);
            particles.SetData(points);
            properties.SetBuffer("_Grains", particles);
        }
        public void Dispose() => particles?.Release();
    }

    sealed class Caption
    {
        internal Batch glyph, form;
        internal bool sourceRelief;
        internal Vector2 anchor;
        internal float born;
        internal int reading;
    }

    // Successive passages take different paths past the viewer.
    static readonly Vector2[] Pockets = {
        new(.30f,.62f), new(.68f,.49f), new(.54f,.77f), new(.32f,.34f),
        new(.72f,.28f), new(.21f,.80f), new(.79f,.73f), new(.48f,.18f)
    };

    static readonly Vector2[] GalleryPockets = {
        new(.235f,.68f), new(.755f,.56f), new(.55f,.83f), new(.30f,.35f)
    };

    internal MarketWordGathering(Camera upper, int layer, MarketLettering lettering, ADHD.Flow.LowerScreen film, bool withObjects = false)
    {
        this.withObjects = withObjects;
        camera = upper;
        this.lettering = lettering;
        Shader shader = Resources.Load<Shader>("CampThoughtPuzzle");
        if (!shader || !shader.isSupported)
            throw new InvalidOperationException("The thought particle shader is unavailable.");
        ink = new Material(shader) { hideFlags = HideFlags.DontSave, enableInstancing = true };
        ink.SetFloat("_GatherDepth", 1f);
        draw = new CommandBuffer { name = "Collect words from lower film" };
        canvasObject = new GameObject("시선이 모은 생각", typeof(RectTransform), typeof(Canvas));
        try
        {
            canvasObject.layer = layer;
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = upper;
            canvas.targetDisplay = upper.targetDisplay;
            canvas.planeDistance = upper.nearClipPlane + .4f;
            canvas.sortingOrder = 2;
            var paper = new GameObject("단어가 머무는 공간", typeof(RectTransform), typeof(RawImage));
            paper.layer = layer;
            var rect = (RectTransform)paper.transform;
            rect.SetParent(canvasObject.transform, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            surface = paper.GetComponent<RawImage>();
            surface.raycastTarget = false;
            surface.color = Color.black;
            if (film) filmEdge = film.CreateGalleryEdge(surface,upper);
            folds = new Batch(FoldedCurrent());
            innerCurrent = new Batch(DistantCurrent());

        }
        catch { Dispose(); throw; }
    }

    static float Ease(float x) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(x));

    // The folds join at both ends in XYZ as well as in their first derivative.
    // Four instances share this one GPU buffer, so a slow reader can stay indefinitely.
    static List<Grain> FoldedCurrent()
    {
        var random = new System.Random(91697);
        float U() => (float)random.NextDouble();
        var points = new List<Grain>(85000);
        const float turn = 2f * Mathf.PI;
        const int slices = 760, threads = 48;
        for (int sheet = 0; sheet < 5; sheet++)
        {
            float seed = sheet * 1.271f;
            for (int k = 0; k < slices; k++)
            {
                float phase = turn * k / slices;
                float ridge = 6.9f + .92f * Mathf.Sin(2f * phase + seed) + .55f * Mathf.Cos(3f * phase - seed);
                float bearing = phase + seed + .41f * Mathf.Sin(phase + 2f * seed)
                    + .24f * Mathf.Sin(3f * phase - seed);
                float breadth = .78f + .26f * Mathf.Cos(phase - seed);
                float centreX = .85f * Mathf.Sin(phase) + .50f * Mathf.Cos(2f * phase);
                float centreY = .61f * Mathf.Cos(phase + .5f);
                for (int j = 0; j < threads; j++)
                {
                    float v = 2f * ((j + U() * .8f) / threads) - 1f;
                    float lip = Mathf.Exp(-15f * (1f - Mathf.Abs(v)));
                    float fibre = .5f + .5f * Mathf.Cos(21f * v + .83f * Mathf.Sin(2f * phase + seed));
                    if (U() > .36f + .36f * lip + .32f * fibre) continue;
                    float a = bearing + breadth * v;
                    float r = ridge + .83f * Mathf.Cos(v * 3.4f + phase) + .33f * v * Mathf.Sin(phase + seed);
                    float z = Period * (k + U() * .8f) / slices;
                    float energy = (.21f + .37f * fibre * fibre + .52f * lip) * (.67f + .33f * U());
                    var grain = new Grain(new Vector3(centreX + 1.19f * r * Mathf.Cos(a),
                        centreY + .83f * r * Mathf.Sin(a), z), .016f + .019f * U() + .012f * lip, energy);
                    grain.destination = new Vector3(.32f + .47f * (.5f + .5f * Mathf.Cos(phase + seed)),
                        .1f + .18f * lip, lip > .55f ? .25f : 0f);
                    points.Add(grain);
                }
            }
        }
        return points;
    }

    // Distant turns overlap at different depths. A diffuse ember lights the narrowing end.
    static List<Grain> DistantCurrent()
    {
        var random = new System.Random(7531);
        float U() => (float)random.NextDouble();
        var points = new List<Grain>(24000);
        // Paint the translucent light first, so faint foreground specks do not
        // punch black holes into it through the depth buffer.
        foreach (float radius in new[]{11.0f, 4.6f, 1.35f})
        {
            var glow = new Grain(new Vector3(-1.75f,-.45f,124f+radius*.1f),radius,.19f+.53f/(1f+radius));
            glow.destination = new Vector3(1,0,2);
            points.Add(glow);
        }
        float[] origins = { .22f, 2.36f, 4.72f };
        for (int arm = 0; arm < origins.Length; arm++)
        for (int j = 0; j < 7300; j++)
        {
            float u = U(), v = U()-.5f, grain = U();
            float angle = origins[arm]+(4.2f+.39f*arm)*u+.49f*Mathf.Sin(4.7f*u+arm)
                +v*(.75f+.48f*u);
            float ridge = Mathf.Exp(-48f*(v-.20f)*(v-.20f));
            float radius = .8f+14.2f*u*u+(.71f+2.8f*u)*v+.33f*Mathf.Sin(angle*2+arm);
            float end = Mathf.SmoothStep(.08f,1,Mathf.Clamp01(u/.21f));
            var grainAt = new Vector3(-1.75f+radius*Mathf.Cos(angle),-.45f+.89f*radius*Mathf.Sin(angle),
                110f-46f*u+2.5f*v);
            var dot = new Grain(grainAt,(.027f+.040f*grain+.025f*ridge)*end,
                end*(.30f+.34f*grain+.34f*ridge));
            dot.destination = new Vector3(.65f,0,1);
            if (U() < end) points.Add(dot);
        }
        for (int i=0;i<3100;i++)
        {
            float a=U()*Mathf.PI*2, r=4.5f*Mathf.Pow(U(),.73f);
            float light=Mathf.Exp(-.16f*r*r);
            var p=new Vector3(-1.75f+r*Mathf.Cos(a),-.45f+.83f*r*Mathf.Sin(a),106f+5f*U());
            var dot=new Grain(p,.018f+.05f*U()*light,.23f+.72f*light*U());
            dot.destination=new Vector3(.8f,0,1);
            points.Add(dot);
        }
        return points;
    }

    void Collect(MarketMemory memory, int index, float age)
    {
        if (string.IsNullOrWhiteSpace(memory.Text)) return;
        string text = memory.Text;
        if (text.Length > 13 && !text.Contains("\n"))
        {
            int space = text.LastIndexOf(' ', text.Length / 2 + 2);
            if (space > 2) text = text.Substring(0, space) + "\n" + text.Substring(space + 1);
        }
        lettering.Cache(text);
        var dots = new List<Vector3>();
        lettering.Typeset(dots, text, Vector2.zero, 1f, 8f);
        var random = new System.Random(613 + index * 113);
        float U() => (float)random.NextDouble();
        var grains = new List<Grain>(dots.Count);
        foreach (Vector3 dot in dots)
        {
            float angle = U() * 2f * Mathf.PI, radius = .30f + Mathf.Sqrt(U()) * 2.35f;
            var g = new Grain(new Vector3(dot.x, dot.y, .02f * (U() - .5f)),
                .022f + .008f * U(), .67f + .3f * U());
            // At the deep end each actual glyph opens into a loose spiral of seeds.
            g.destination = new Vector3(radius * Mathf.Cos(angle), radius * .65f * Mathf.Sin(angle), 2f * U());
            grains.Add(g);
        }
        lastRise = Mathf.Max(age, lastRise + PassageSeconds + RestSeconds);
        List<Grain> sculpture = null;
        bool sourceRelief = withObjects && GalleryReliefs.TryGet(memory.Kind, out sculpture);
        if (withObjects && !sourceRelief) sculpture = MemoryKeepsakes.Create(memory.Kind);
        captions.Add(new Caption { glyph = new Batch(grains), born = lastRise, reading = index,
            sourceRelief = sourceRelief, form = withObjects ? new Batch(sculpture) : null,
            anchor = Pocket(captions.Count) });
    }

    Vector2 Pocket(int index)
    {
        if (withObjects) return GalleryPockets[index % GalleryPockets.Length];
        if (index < Pockets.Length) return Pockets[index];
        // Additional fixations get their own depth pocket. Earlier words keep their bearings.
        float turn = (index - Pockets.Length) * 2.39996f + .4f;
        return new Vector2(.5f + .25f*Mathf.Sin(turn), .49f + .25f*Mathf.Cos(turn));
    }

    internal void Paint(float elapsed, IReadOnlyList<MarketMemory> readings, float closing = 0f)
    {
        if (previousAge > elapsed || observed > readings.Count)
        {
            ClearCaptions();
            lastRise = float.NegativeInfinity;
            observed = 0;
            previousAge = -1f;
        }
        while (observed < readings.Count)
        {
            Collect(readings[observed], observed, elapsed);
            observed++;
        }
        previousAge = elapsed;
        int width = Mathf.Clamp(camera.pixelWidth, 32, 2560);
        int height = Mathf.Max(1, Mathf.RoundToInt((float)width * camera.pixelHeight / Mathf.Max(1, camera.pixelWidth)));
        if (!depthPlate || depthPlate.width != width || depthPlate.height != height)
        {
            if (depthPlate) { depthPlate.Release(); UnityEngine.Object.Destroy(depthPlate); }
            depthPlate = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            { name = "Live thought depth", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            depthPlate.Create();
            surface.texture = depthPlate;
        }

        closing = Mathf.Clamp01(closing);
        surface.color = new Color(1, 1, 1, 1 - Ease((closing - .72f) / .28f));
        draw.Clear();
        draw.SetRenderTarget(depthPlate);
        draw.ClearRenderTarget(true, true, Color.black);
        var cameraFrame = Matrix4x4.TRS(camera.transform.position, camera.transform.rotation, Vector3.one);
        var view = camera.worldToCameraMatrix;
        var projection = GL.GetGPUProjectionMatrix(camera.projectionMatrix, true);
        float travel = 3.5f * (elapsed - .8f * (1f - Mathf.Exp(-elapsed / .8f)));
        float roll = elapsed * 1.5f + 3f * Mathf.Sin(elapsed * .14f);
        float current = Ease(elapsed / .85f) * (1f - .55f * closing);
        var rotation = Quaternion.Euler(0, 0, roll);
        Matrix4x4 Place(Vector3 p, Quaternion q, float scale = 1f)
            => cameraFrame * Matrix4x4.TRS(p, q, Vector3.one * scale);
        void Show(Batch batch, Matrix4x4 frame, Matrix4x4 landing, float alpha, float morph, float role, float travelZ)
        {
            if (batch.particles == null || alpha < .001f) return;
            var props = batch.properties;
            props.SetMatrix("_Frame", frame);
            props.SetMatrix("_Landing", landing);
            props.SetMatrix("_MemoryView", view);
            props.SetMatrix("_MemoryProjection", projection);
            props.SetVector("_Playback", new Vector4(elapsed, alpha, 0, morph));
            props.SetVector("_Lens", new Vector4(height, role, travelZ, 3.5f));
            draw.DrawProcedural(Matrix4x4.identity, ink, 0, MeshTopology.Triangles, 6, batch.particles.count, props);
        }

        Show(innerCurrent, Place(Vector3.zero, rotation), cameraFrame, .83f * current, 0, 1, 0);
        float offset = Mathf.Repeat(travel, Period);
        for (int tile = 3; tile >= 0; tile--)
        {
            float z = offset - tile * Period;
            if (-z >= 132f) continue;
            Show(folds, Place(new Vector3(0, 0, -z), rotation), cameraFrame, .79f * current, 0, 1, z);
        }
        float fieldHeight = 2f / Mathf.Abs(camera.projectionMatrix.m11);
        for (int i = 0; i < captions.Count; i++)
        {
            Caption word = captions[i];
            float age = elapsed - word.born;
            if (age < 0f || age >= PassageSeconds) continue;
            float progress = age / PassageSeconds;
            float rise = Ease(age / 1.95f);
            float open = Ease(age / 1.65f);
            float bloom = Ease((progress-.82f)/.18f);
            float phase = i * 2.13f;
            // Every reading crosses the same depth landmarks exactly once, in reading order.
            float run = 36f*(.79f*progress+.21f*progress*progress);
            float z = 43f-run;
            float referenceDepth = 19f;
            float metreHeight = fieldHeight*referenceDepth;
            Vector2 lane = word.anchor-new Vector2(.5f,.5f);
            Vector3 local = new Vector3(lane.x*camera.aspect, lane.y,0)*metreHeight;
            local.y -= (1-rise)*(.29f*fieldHeight*z);
            float bend = 11f*Mathf.Sin(.065f*run+phase)+15f*Mathf.Sin(roll*Mathf.Deg2Rad);
            local = Quaternion.Euler(0,0,bend)*local;
            local.x += .44f*Mathf.Sin(run*.12f+phase);
            local.y += .30f*Mathf.Sin(run*.17f-phase);
            local.z = z;
            float em = withObjects ? .053f : .044f;
            float scale = em*metreHeight;
            var tilt = Quaternion.Euler(3f*Mathf.Sin(phase+.12f*run),
                10f*Mathf.Sin(.12f*run+phase), .18f*bend);
            var frame = Place(local,tilt,scale);
            float attention = Mathf.Clamp01(readings[word.reading].Attention / 2f);
            float visibility = Ease(age/.75f)*(1f-Ease((progress-.84f)/.16f));
            visibility *= Mathf.Lerp(.63f,1f,Ease(progress/.45f));
            // The launch and the last radial bloom each stay in this word's own pocket.
            word.glyph.properties.SetVector("_PocketBloom",new Vector4(open, bloom, phase, 1));
            Show(word.glyph, frame, frame, (.79f + .18f * attention) * visibility, 0, 0, 0);
            if (word.form != null)
            {
                Vector3 at = local + tilt*new Vector3(0,-.153f*metreHeight,.61f);
                float formScale = scale*(word.sourceRelief ? 1.53f : 1.31f);
                var spin = Quaternion.Euler(-2f + 6f*Mathf.Sin(elapsed*.29f+phase),
                    3f + 21f*Mathf.Sin(elapsed*.29f+phase), 4f*Mathf.Cos(elapsed*.20f-phase));
                var objectFrame = Place(at, tilt * spin, formScale);
                Show(word.form, objectFrame, frame, .97f * visibility * Ease((age-.16f)/1.25f),
                    0, word.sourceRelief ? -2 : -1, 0);
            }
        }
        Graphics.ExecuteCommandBuffer(draw);
    }

    void ClearCaptions()
    {
        foreach (Caption word in captions) { word.glyph.Dispose(); word.form?.Dispose(); }
        captions.Clear();
    }

    public void Dispose()
    {
        ClearCaptions();
        folds?.Dispose();
        innerCurrent?.Dispose();
        draw?.Release();
        if (filmEdge) { filmEdge.enabled = false; UnityEngine.Object.Destroy(filmEdge.gameObject); }
        if (canvasObject) { canvasObject.SetActive(false); UnityEngine.Object.Destroy(canvasObject); }
        if (depthPlate) { depthPlate.Release(); UnityEngine.Object.Destroy(depthPlate); }
        if (ink) UnityEngine.Object.Destroy(ink);
    }
}
