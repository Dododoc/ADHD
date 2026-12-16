// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Grain = FlowFinalOriginal.CampThoughtPuzzle.Grain;

// The lower film contributes live fixations to this passage. Only the subsequent,
// post-sculpture passage has keepsakes. Both use the same perspective grain ink.
internal sealed class MarketWordGathering : IDisposable
{
    // Keep input dwell and the lower film on real time. Only the upper
    // flight, glyph opening and the gaps between keepsakes speed up.
    const float PassageSeconds = 5.6f / ThoughtTiming.CollectionRate;
    const float GalleryStep = 1.95f / ThoughtTiming.CollectionRate;
    const float LiftSeconds = 1.38f / ThoughtTiming.CollectionRate;
    Material riseInk;
    readonly Dictionary<(MarketMemoryKind,string),Vector2> launches = new();
    float lastReplay = float.NegativeInfinity;
    readonly Camera camera;
    readonly MarketLettering lettering;
    readonly CommandBuffer draw;
    readonly Material ink;
    readonly GameObject canvasObject;
    readonly RawImage surface;
    readonly Texture2D dust;
    readonly Material light;
    readonly bool withObjects;
    float lastRise = float.NegativeInfinity;
    internal float ReadyAt => Mathf.Max(captions.Count == 0 ? 0f : lastRise + PassageSeconds,
        arrival?.ReadyAt ?? 0f);
    internal float ClosingSeconds => .9f / ThoughtTiming.CollectionRate;
    readonly List<Caption> captions = new();
    RenderTexture depthPlate;
    float previousAge = -1f;
    int observed;
    internal readonly MarketMemoryTrail CampTrail = new();
    MarketWordGathering arrival;
    float arrivalAt=float.PositiveInfinity;
    internal void EnterCamp()
    {
        if(float.IsPositiveInfinity(arrivalAt))arrivalAt=Mathf.Max(0,previousAge);
    }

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
        internal Vector2 origin, destination;
        internal Vector4 glyphAxes;
        internal bool live;
        internal float age, strength;
        internal int paintedFrame = -1;
        internal int reading;
        internal int seat=-1;
        internal float width;
    }

    // Successive passages take different paths past the viewer.
    static readonly Vector2[] Pockets = {
        new(.30f,.62f), new(.68f,.49f), new(.54f,.77f), new(.32f,.34f),
        new(.72f,.28f), new(.21f,.80f), new(.79f,.73f), new(.48f,.18f)
    };

    static readonly Vector2[] GalleryPockets = {
        new(.235f,.68f), new(.755f,.56f), new(.55f,.83f), new(.30f,.35f)
    };

    // Camp reuses the host's sky, command buffer and render target.
    internal MarketWordGathering(Camera upper, MarketLettering lettering)
    {
        camera = upper;
        withObjects = true;
        this.lettering = lettering;
        Shader shader = Resources.Load<Shader>("CampThoughtPuzzle");
        if (!shader || !shader.isSupported)
            throw new InvalidOperationException("The thought particle shader is unavailable.");
        ink = new Material(shader) { hideFlags = HideFlags.DontSave, enableInstancing = true };
        ink.SetFloat("_GatherDepth", 1f);
    }

    internal MarketWordGathering(Camera upper, int layer, MarketLettering lettering, ADHD.Flow.LowerScreen film, bool withObjects = false)
        : this(upper,lettering)
    {
        this.withObjects = withObjects;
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
            dust = Resources.Load<Texture2D>("FlowFinalDust");
            var lighting = Resources.Load<Shader>("FlowFinalDustLight");
            if (lighting && lighting.isSupported)
                light = new Material(lighting) { hideFlags = HideFlags.DontSave };

        }
        catch { Dispose(); throw; }
    }

    static float Ease(float x) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(x));

    internal void Lift(MarketMemory item,Vector2 from,bool campsite)
    {
        if(campsite)
        {
            arrival ??= new MarketWordGathering(camera,lettering);
            arrival.Lift(item,from,false);
            return;
        }
        launches[(item.Kind,item.Text)]=from;
    }

    // Composite the flight over the film and the actual projected glyph.
    internal void DrawRises()
    {
        arrival?.DrawRises();
        foreach(var c in captions)
        {
            if(c.paintedFrame!=Time.frameCount || !c.live || c.age<0 || c.age>=LiftSeconds || c.strength<=0) continue;
            if(!riseInk)
            {
                var shader=Resources.Load<Shader>("FlowFinalWordRise");
                if(!shader || !shader.isSupported) return;
                riseInk=new Material(shader){hideFlags=HideFlags.DontSave};
            }
            riseInk.SetVector("_Ends",new Vector4(c.origin.x,c.origin.y,c.destination.x,c.destination.y));
            riseInk.SetVector("_GlyphAxes",c.glyphAxes);
            riseInk.SetVector("_Pulse",new Vector4(c.age/LiftSeconds,c.reading*1.756f,c.strength,Screen.height));
            riseInk.SetBuffer("_Grains",c.glyph.particles);
            riseInk.SetInt("_Count",c.glyph.particles.count);
            if(riseInk.SetPass(0))
                Graphics.DrawProceduralNow(MeshTopology.Triangles,6,Mathf.Min(960,c.glyph.particles.count));
        }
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
        float width=0;
        foreach (Vector3 dot in dots)
        {
            width=Mathf.Max(width,2*Mathf.Abs(dot.x));
            float angle = U() * 2f * Mathf.PI, radius = .30f + Mathf.Sqrt(U()) * 2.35f;
            var g = new Grain(new Vector3(dot.x, dot.y, .02f * (U() - .5f)),
                .022f + .008f * U(), .67f + .3f * U());
            // At the deep end each actual glyph opens into a loose spiral of seeds.
            g.destination = new Vector3(radius * Mathf.Cos(angle), radius * .65f * Mathf.Sin(angle), 2f * U());
            grains.Add(g);
        }
        // Historical keepsakes pass on staggered lanes. A live fixation
        // bypasses that queue so the object and the response stay connected.
        bool live=launches.TryGetValue((memory.Kind,memory.Text),out Vector2 from);
        float born=age;
        if(!live && draw!=null)
        {
            born=Mathf.Max(age,lastReplay+GalleryStep);
            lastReplay=born;
        }
        lastRise=Mathf.Max(lastRise,born);
        var kind=MemoryKeepsakes.FormKind(memory);
        List<Grain> sculpture = null;
        bool sourceRelief = withObjects && GalleryReliefs.TryGet(kind, out sculpture);
        if (withObjects && !sourceRelief) sculpture = MemoryKeepsakes.Create(kind);
        captions.Add(new Caption { glyph = new Batch(grains), born = born, reading = index, live=live, origin=from,
            sourceRelief = sourceRelief, form = withObjects ? new Batch(sculpture) : null,
            anchor = Pocket(captions.Count), width=width });
    }

    Vector2 Pocket(int index)
    {
        if (withObjects) return GalleryPockets[index % GalleryPockets.Length];
        if (index < Pockets.Length) return Pockets[index];
        // Additional fixations get their own depth pocket. Earlier words keep their bearings.
        float turn = (index - Pockets.Length) * 2.39996f + .4f;
        return new Vector2(.5f + .25f*Mathf.Sin(turn), .49f + .25f*Mathf.Cos(turn));
    }

    // Shared by collection, result, closing monologue and diary. Hold the
    // same view under all of them, including the last stretch of a dissolve.
    internal const float UnfoldSeconds = 5.8f;
    internal static void DrawCurrent(CommandBuffer draw, RenderTexture target, Texture2D dust,
        Material light, float elapsed, float brightness, bool afterFlight = false, RenderTexture wall = null)
    {
        if (wall)
        {
            draw.Blit(wall,target,new Vector2(1,.5f),new Vector2(0,.5f));
            return;
        }
        if (!light) { draw.Blit(dust, target); return; }
        float frame = (float)target.width / target.height;
        light.SetFloat("_Unfold", afterFlight ? Mathf.Clamp01(elapsed / UnfoldSeconds) : 1f);
        light.SetVector("_Dust", new Vector4(elapsed, brightness, frame, frame*dust.height/dust.width));
        draw.Blit(dust, target, light, 0);
        draw.SetRenderTarget(target);
        const int grainsPerFold = 6800;
        draw.DrawProcedural(Matrix4x4.identity, light, 1, MeshTopology.Triangles, 6*5*grainsPerFold);
    }

    void Gather(float elapsed, IReadOnlyList<MarketMemory> readings)
    {
        if (previousAge > elapsed || observed > readings.Count)
        {
            ClearCaptions();
            lastRise = lastReplay = float.NegativeInfinity;
            observed = 0;
            previousAge = -1f;
        }
        while (observed < readings.Count)
        {
            Collect(readings[observed], observed, elapsed);
            observed++;
        }
        if (launches.Count!=0)
        {
            // Returning to an earlier object animates the same entry without
            // duplicating it in the visitor's final collection.
            foreach(var c in captions)
            {
                var memory=readings[c.reading];
                if(!launches.TryGetValue((memory.Kind,memory.Text),out var from)) continue;
                if(!c.live || elapsed-c.born>=PassageSeconds)
                {
                    c.live=true;
                    c.seat=-1;
                    c.origin=from;
                    c.born=elapsed;
                }
            }
            launches.Clear();
            lastRise=float.NegativeInfinity;
            foreach(var c in captions)lastRise=Mathf.Max(lastRise,c.born);
        }
        previousAge = elapsed;
    }

    internal void AppendCampWords(CommandBuffer buffer, RenderTexture target, float elapsed, float alpha = 1f,
        FilmAperture surround=null)
    {
        if (CampTrail.Readings.Count == 0 || !camera || (!target && surround==null)) return;
        Gather(elapsed,CampTrail.Readings);
        if(elapsed >= ReadyAt || alpha<=.001f)return;
        if(surround==null) buffer.SetRenderTarget(target);
        RecordWords(buffer,surround!=null ? Screen.height : target.height,elapsed,CampTrail.Readings,alpha,surround);
    }

    internal void Paint(float elapsed, IReadOnlyList<MarketMemory> readings, float closing = 0f, float currentAge = 0f,
        BranchLandscape scenery = null)
    {
        Gather(elapsed,readings);
        closing = Mathf.Clamp01(closing);
        float gain=withObjects ? Ease(currentAge/ThoughtTiming.FilmDelay) : Ease(elapsed/1.25f);
        if(!withObjects) scenery?.Aperture.Arrive(scenery);
        // Before contact the formation still owns the open wall. Sampling
        // Hold here would close its lens and reset exposure under the star.
        bool descending=withObjects && currentAge<ThoughtTiming.FilmDelay &&
            scenery?.Aperture.Available==true && scenery.Wall;
        var wall=descending ? scenery.Wall : scenery?.Hold(withObjects ? gain : 1f);
        float fade=1-Ease((closing-.72f)/.28f);
        var surround=wall && scenery.Aperture.Available ? scenery.Aperture : null;
        surface.enabled=surround==null;
        if(surround!=null)
        {
            draw.Clear();
            RecordWords(draw,Screen.height,elapsed,readings,fade,surround);
            if(CampTrail.Readings.Count>0)
            {
                arrival ??= new MarketWordGathering(camera,lettering);
                arrival.Gather(elapsed,CampTrail.Readings);
                arrival.RecordWords(draw,Screen.height,elapsed,CampTrail.Readings,1f-Ease(closing),surround);
            }
            Graphics.ExecuteCommandBuffer(draw);
            return;
        }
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

        surface.color = new Color(1, 1, 1, wall ? 1 : fade);
        draw.Clear();
        draw.SetRenderTarget(depthPlate);
        draw.ClearRenderTarget(true, true, Color.black);
        if (dust || wall)
        {
            DrawCurrent(draw, depthPlate, dust, light, withObjects ? currentAge : elapsed,
                (withObjects ? 1f : gain)*(1-.60f*closing),withObjects,wall);
            draw.SetRenderTarget(depthPlate);
            draw.ClearRenderTarget(true, false, Color.black);
        }
        RecordWords(draw,height,elapsed,readings,wall ? fade : 1f);
        if (CampTrail.Readings.Count>0)
        {
            arrival ??= new MarketWordGathering(camera,lettering);
            arrival.Gather(elapsed,CampTrail.Readings);
            arrival.RecordWords(draw,height,elapsed,CampTrail.Readings,1f-Ease(closing));
        }
        Graphics.ExecuteCommandBuffer(draw);
    }

    void RecordWords(CommandBuffer buffer, int height, float elapsed, IReadOnlyList<MarketMemory> readings, float opacity,
        FilmAperture surround=null)
    {
        var cameraFrame = Matrix4x4.TRS(camera.transform.position, camera.transform.rotation, Vector3.one);
        var view = camera.worldToCameraMatrix;
        var lens=camera.projectionMatrix;
        if(surround!=null) lens.m11*=.5f;
        var projection = GL.GetGPUProjectionMatrix(lens, true);
        bool bound=false;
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
            props.SetVector("_Playback", new Vector4(elapsed, alpha*opacity, 0, morph));
            props.SetVector("_Lens", new Vector4(height, role, travelZ, 3.5f));
            buffer.DrawProcedural(Matrix4x4.identity, ink, 0, MeshTopology.Triangles, 6, batch.particles.count, props);
        }

        float fieldHeight = 2f / Mathf.Abs(camera.projectionMatrix.m11);
        for (int i = 0; i < captions.Count; i++)
        {
            Caption word = captions[i];
            float seconds = elapsed - word.born;
            if (seconds < 0f || seconds >= PassageSeconds) continue;
            float progress = seconds / PassageSeconds;
            float age = seconds * ThoughtTiming.CollectionRate;
            float rise = Ease(age / 1.95f);
            float open = word.live ? Ease((age-.58f)/1.12f) : Ease(age / 1.65f);
            float bloom = .30f * Ease((progress-.82f)/.18f);
            float phase = i * 2.13f;
            // Every reading crosses the same depth landmarks exactly once, in reading order.
            float run = 13f*Ease(progress);
            float z = 29f-run;
            float referenceDepth = 19f;
            float metreHeight = fieldHeight*referenceDepth;
            Vector2 lane = word.anchor-new Vector2(.5f,.5f);
            Vector3 local = new Vector3(lane.x*camera.aspect, lane.y,0)*metreHeight;
            local.y -= (1-rise)*(.12f*fieldHeight*z);
            float bend = 3f*Mathf.Sin(.065f*run+phase);
            local = Quaternion.Euler(0,0,bend)*local;
            local.x += .18f*Mathf.Sin(run*.12f+phase);
            local.y += .12f*Mathf.Sin(run*.17f-phase);
            local.z = z;
            float em = withObjects ? .053f : .044f;
            float scale = em*metreHeight;
            if(surround!=null)
            {
                // Keep the perspective of the glyphs, not the old vanishing
                // point inside the movie. Anchor each lane at its own depth.
                Vector2 from=word.live ? word.origin : word.anchor;
                Vector2 at=surround.Reserve(ref word.seat,from,word.width<=6f);
                if(word.seat<0) continue;
                if(!bound) {surround.BeginCollection(buffer); bound=true;}
                bool side=word.seat>=8;
                float size=Mathf.Min(withObjects ? .024f : .025f,
                    (side ? .096f : .202f)*(Screen.width/(float)Screen.height)/Mathf.Max(1,word.width));
                float near=Ease(progress);
                Vector2 outward=(at-Vector2.one*.5f).normalized;
                at+=outward*((near-.5f)*(side ? .004f : .017f));
                at.y+=.004f*Mathf.Sin(phase+progress*3.5f)+(withObjects ? .032f : 0);
                local.x=(at.x-.5f)*fieldHeight*camera.aspect*z;
                local.y=(at.y-.5f)*fieldHeight*2*z;
                scale=size*fieldHeight*2*z*Mathf.Lerp(.78f,1,near);
            }
            var tilt = Quaternion.Euler(3f*Mathf.Sin(phase+.12f*run),
                10f*Mathf.Sin(.12f*run+phase), .18f*bend);
            var frame = Place(local,tilt,scale);
            float attention = Mathf.Clamp01(readings[word.reading].Attention / 2f);
            float visibility = (word.live ? Ease((age-.65f)/.74f) : Ease(age/(withObjects ? 1.40f : .75f)))
                *(1f-Ease((progress-.84f)/.16f));
            if(word.live && seconds<LiftSeconds && word.glyph.particles!=null)
            {
                // Use the same moving projection as the point lettering. The
                // last few grains land on their own letter even at the sides.
                Vector2 Project(Vector3 v)
                {
                    var point=frame.MultiplyPoint3x4(v);
                    if(surround!=null)
                    {
                        Vector4 clip=lens*(view*new Vector4(point.x,point.y,point.z,1));
                        return new Vector2(.5f+.5f*clip.x/clip.w,.5f+.5f*clip.y/clip.w);
                    }
                    Vector3 screen=camera.WorldToScreenPoint(point);
                    return new Vector2(screen.x/Screen.width,screen.y/Screen.height);
                }
                word.destination=Project(Vector3.zero);
                Vector2 x=Project(Vector3.right)-word.destination, y=Project(Vector3.up)-word.destination;
                word.glyphAxes=new Vector4(x.x,x.y,y.x,y.y);
                word.paintedFrame=Time.frameCount;
                word.age=seconds;
                word.strength=opacity;
            }
            // A landing sentence may have been queued before the drive. Only
            // landmark readings (Word == -1) can travel on into the campsite.
            if(withObjects && readings[word.reading].Word>=0 && elapsed>=arrivalAt)
                visibility*=1f-Ease((elapsed-arrivalAt)/.6f);
            visibility *= Mathf.Lerp(.63f,1f,Ease(progress/.45f));
            // The launch and the last radial bloom each stay in this word's own pocket.
            word.glyph.properties.SetVector("_PocketBloom",new Vector4(open, bloom, phase, 1));
            Show(word.glyph, frame, frame, (.53f + .13f * attention) * visibility, 0, 0, 0);
            if (word.form != null)
            {
                Vector3 at = local + tilt*new Vector3(0,-.153f*metreHeight,.61f);
                float formScale = scale*(word.sourceRelief ? 1.53f : 1.31f);
                if(surround!=null)
                {
                    at=local+new Vector3(0,-.128f*fieldHeight*z,.12f);
                    if(word.seat>=8) formScale*=.75f;
                }
                var spin = Quaternion.Euler(-2f + 6f*Mathf.Sin(elapsed*.29f+phase),
                    3f + 21f*Mathf.Sin(elapsed*.29f+phase), 4f*Mathf.Cos(elapsed*.20f-phase));
                var objectFrame = Place(at, tilt * spin, formScale);
                Show(word.form, objectFrame, frame, .64f * visibility * Ease((age-.86f)/1.63f),
                    0, word.sourceRelief ? -2 : -1, 0);
            }
        }
    }

    void ClearCaptions()
    {
        foreach (Caption word in captions) { word.glyph.Dispose(); word.form?.Dispose(); }
        captions.Clear();
    }

    public void Dispose()
    {
        arrival?.Dispose();
        arrival = null;
        CampTrail.Clear();
        ClearCaptions();
        if (light) UnityEngine.Object.Destroy(light);
        if (riseInk) UnityEngine.Object.Destroy(riseInk);
        draw?.Release();
        if (canvasObject) { canvasObject.SetActive(false); UnityEngine.Object.Destroy(canvasObject); }
        if (depthPlate) { depthPlate.Release(); UnityEngine.Object.Destroy(depthPlate); }
        if (ink) UnityEngine.Object.Destroy(ink);
    }
}
}
