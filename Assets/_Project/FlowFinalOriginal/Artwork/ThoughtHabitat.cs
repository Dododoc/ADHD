// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System;
using ProjectionHabitats;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed class ThoughtHabitat : IDisposable
{
    internal const float BuildTime=5.5f;
    static readonly Place[] Places={Place.Forest,Place.Sea,Place.Cosmos,Place.Sky,Place.Grotto,Place.Marsh,Place.Shallows};
    internal static readonly string[] Names={"숲속","햇살 드는 바닷속","우주","구름 위","수정 동굴","빛이 스미는 들판","끝없는 얕은 물가"};
    readonly SurveyHabitatView pointView;
    internal bool UsesSurveyDots => pointView!=null;
    internal bool NeedsHalfPlate => UsesSurveyDots || shoreSky!=null;
    readonly Mesh field;
    readonly HabitatLayers layers;
    readonly Material material;
    readonly Material shoreSky;
    VistaApparition apparition, turtle, jelly, detail;
    static VistaApparition.Subject? DetailFor(MindSpaceProfile p) => (p.Family,p.Variant) switch
    {
        (0,0) => VistaApparition.Subject.Fern,
        (0,2) => VistaApparition.Subject.Wisteria,
        (1,1) => VistaApparition.Subject.Coral,
        (2,2) => VistaApparition.Subject.Spiral,
        (3,0) => VistaApparition.Subject.Feather,
        (4,1) => VistaApparition.Subject.Limestone,
        (5,1) => VistaApparition.Subject.Reed,
        _ => null
    };
    readonly Place place;
    readonly MaterialPropertyBlock settings=new();
    MindSpaceProfile profile;
    internal void SetAnswers(MindSpaceProfile answer)
    {
        profile=answer;
        apparition?.SetAnswers(answer);
        detail?.SetAnswers(answer);
        pointView?.SetAnswers(answer);
    }
    Vector2 gaze=new(.5f,.5f);

    internal static Vector2 Center(int i)=>new(i<4 ? .14f+.24f*i : .26f+.24f*(i-4),i<4 ? .53f : .33f);

    internal static int Hit(Vector2 eye,int previous)
    {
        for(int i=0;i<Places.Length;i++){
            Vector2 d=eye-Center(i);
            float padding=i==previous ? .012f : 0;
            if(Mathf.Abs(d.x)<.115f+padding && Mathf.Abs(d.y)<.067f+padding) return i;
        }
        return -1;
    }

    internal ThoughtHabitat(int choice,MarketThoughtChat survey,MindSpaceProfile profile=default)
    {
        this.profile=profile;
        int seed=17;
        for(int i=0;i<4;i++)
            foreach(char ch in survey!=null?survey.Answer(i):string.Empty)seed=unchecked(31*seed+ch);
        place=Places[choice];
        if (place==Place.Shallows && SystemInfo.supports32bitsIndexBuffer)
        {
            var shader=Resources.Load<Shader>("ThoughtShoreline");
            if(shader && shader.isSupported){
                field=ThoughtShoreline.Build(seed,profile.Valid);
                var atmosphere=Resources.Load<Shader>("FlowFinalVista");
                if(atmosphere && atmosphere.isSupported)
                    shoreSky=new Material(atmosphere){hideFlags=HideFlags.DontSave};
                material=new Material(shader){hideFlags=HideFlags.DontSave};
                return;
            }
        }
        if (place!=Place.Shallows)
        {
            var dots=Resources.Load<Shader>("SurveyHabitatDots");
            bool useBuffer=SystemInfo.graphicsShaderLevel>=45 && SystemInfo.supportsInstancing && SystemInfo.supportsComputeShaders && dots && dots.isSupported;
            if(!useBuffer) dots=Resources.Load<Shader>("SurveyHabitatMesh");
            if(dots && dots.isSupported)
            {
                pointView=new SurveyHabitatView(place,seed,dots,profile,useBuffer);
                return;
            }
        }
        layers=new HabitatLayers(place,seed);
        field=ThoughtTraceField.Build(place,seed,null,layers.Anchors);
        material=new Material(Resources.Load<Shader>("ThoughtHabitat")){hideFlags=HideFlags.DontSave};
        layers.BindGrains(material);
    }
    // Hand off only the visitor's own field and camera. No actor buffers,
    // interactive current, or old gaze sample are needed for the reading pass.
    internal BranchLandscape TakeScenery()
    {
        if (!profile.Valid || !(pointView?.CanIsolateScenery ?? false) && !shoreSky) return null;
        apparition?.Dispose(); apparition=null;
        jelly?.Dispose(); jelly=null;
        turtle?.Dispose(); turtle=null;
        detail?.Dispose(); detail=null;
        pointView?.ReleaseCurrent();
        float age=place switch {
            Place.Forest => 9.4f, Place.Sea => 7.6f, Place.Cosmos => 11f,
            Place.Sky => 10.5f, Place.Grotto => 10f, _ => 9f
        };
        gaze=Vector2.one*.5f;
        return new BranchLandscape(this,age,profile);
    }

    internal void Draw(CommandBuffer draw,float age,float release,float aspect,Vector2 pointer,bool inside,int height,float opacity=1f,float motionAge=-1f,float previewSpread=-1f,bool resolvedPhase=false,float previewPace=-1f,bool wall=false,bool sceneryOnly=false,float openAmount=0)
    {
        float pace=previewPace>=0 ? previewPace : profile.Pace;
        float absoluteAge=motionAge>=0 ? motionAge : age;
        float phase=resolvedPhase ? absoluteAge : absoluteAge*(profile.Valid ? MindSpaceProfile.MotionRate(pace) : 1.035f);
        if(wall && profile.Valid && place!=Place.Shallows && apparition==null && !sceneryOnly)
        {
            apparition=new VistaApparition(profile);
            if(DetailFor(profile) is VistaApparition.Subject secondary)
                detail=new VistaApparition(profile,secondary);
        }
        if(pointView!=null)
        {
            pointView.Draw(draw,age,release,aspect,pointer,inside,height,opacity,motionAge,previewSpread,resolvedPhase,previewPace,wall,sceneryOnly,openAmount);
            if(sceneryOnly) return;
            if(wall) apparition?.Draw(draw,age,phase,release,aspect,height,pointer,inside,opacity,pointView);
            if(wall) detail?.Draw(draw,age,phase,release,aspect,height,pointer,inside,opacity,pointView);
            if(wall && profile.Valid && profile.Family==1 && profile.Variant==0)
            {
                turtle ??= new VistaApparition(profile,VistaApparition.Subject.Turtle);
                jelly ??= new VistaApparition(profile,VistaApparition.Subject.Jelly);
                turtle.Draw(draw,age,phase,release,aspect,height,pointer,inside,opacity);
                jelly.Draw(draw,age,phase,release,aspect,height,pointer,inside,opacity);
            }
            return;
        }
        gaze=Vector2.Lerp(gaze,inside?pointer:new Vector2(.5f,.5f),1-Mathf.Exp(-4*Time.unscaledDeltaTime));
        // Keep the shore horizon fixed to the same wall as the other habitats.
        settings.SetVector("_Look",new Vector4(gaze.x,gaze.y,inside?1:0,0));
        float reach=previewSpread>=0 ? previewSpread : profile.Valid ? profile.Spread : .5f;
        // Shore travel uses age while its water and reeds use the independent phase.
        // Legacy layered spaces receive the same motion clock in their _Walk vector.
        float travelAge = profile.Valid ? MindSpaceProfile.TravelAge(age, pace) : age;
        float environmentalAge = layers != null && (resolvedPhase || profile.Valid) ? phase : travelAge;
        settings.SetVector("_Walk",new Vector4(travelAge*.83f-3,environmentalAge,1,64));
        settings.SetFloat("_ShoreWidth", SurveyFlightPath.Width(reach));
        settings.SetVector("_HabitatAnswer",new Vector4(profile.Valid ? pace : -1f,reach,opacity,phase));
        float plateAspect=layers!=null && profile.Valid ? aspect*SurveyFlightPath.Width(.5f)/SurveyFlightPath.Width(reach) : aspect;
        settings.SetVector("_Plate",new Vector4(plateAspect,height,release,1));
        settings.SetFloat("_WallShore",wall ? 1 : 0);
        settings.SetFloat("_SceneryOnly",sceneryOnly ? 1 : 0);
        settings.SetFloat("_Gather",Mathf.SmoothStep(0,1,age/BuildTime));
        if(layers==null){
            settings.SetFloat("_ShoreLift",.54f);
            if(shoreSky)
            {
                settings.SetVector("_Vista",new Vector4(1,2,wall ? 1 : 0,0));
                settings.SetVector("_Lens",new Vector4(aspect,height,phase,release));
                settings.SetVector("_Formation",new Vector4(Mathf.Clamp01(age/BuildTime),0,pace,opacity));
                draw.DrawProcedural(Matrix4x4.identity,shoreSky,1,MeshTopology.Triangles,3,1,settings);
            }
            draw.DrawMesh(field,Matrix4x4.identity,material,0,0,settings);
            // Draw the sloop over its own stretch of sea. The camera and phase
            // must match the water exactly, including during the pace preview.
            if(wall && profile.Valid && !sceneryOnly && shoreSky && release<7.9f)
                draw.DrawProcedural(Matrix4x4.identity,shoreSky,4,MeshTopology.Triangles,6,13312,settings);
            if(wall && profile.Valid && shoreSky)
                draw.DrawProcedural(Matrix4x4.identity,shoreSky,5,MeshTopology.Triangles,6,64,settings);
            return;
        }
        settings.SetFloat("_Place",(int)place);
        float density = profile.Valid ? Mathf.Lerp(.75f,.97f,reach) : .86f;
        float current = profile.Valid ? Mathf.Lerp(.20f,.55f,pace) : .31f;
        settings.SetVector("_Space",new Vector4(density,current,.5f,profile.Valid ? reach : .64f));
        var offset=(gaze-new Vector2(.5f,.5f))*(inside?1:0);
        layers.Update(settings.GetVector("_Walk"),settings.GetVector("_Space"),settings.GetVector("_Look"),settings.GetFloat("_Gather"),
            Vector4.zero,Matrix4x4.identity,new Vector3(.60f*offset.x,.32f*offset.y,0),settings.GetVector("_Plate"),false);
        layers.Draw(draw);
        draw.DrawMesh(field,Matrix4x4.identity,material,0,0,settings);
    }
    public void Dispose()
    {
        pointView?.Dispose();
        apparition?.Dispose();
        detail?.Dispose();
        turtle?.Dispose();
        jelly?.Dispose();
        layers?.Dispose();
        if(field)UnityEngine.Object.Destroy(field);
        if(material)UnityEngine.Object.Destroy(material);
        if(shoreSky)UnityEngine.Object.Destroy(shoreSky);
    }
}

// One path across films and choices. Keep the breeze and the tide independent
// of the dolly speed, especially when a held frame opens into a choice.
internal sealed class BranchLandscape : IDisposable
{
    const float Entry=6.8f, Span=11.5f, Overlap=1.35f;
    // Open the lens across the actual wall, including the two strips beside
    // the film. Its top half also supplies the background behind the words.
    const int Width=1664, Height=1440;
    readonly CommandBuffer draw=new() { name="FlowFinal | visitor landscape" };
    internal readonly FilmAperture Aperture=new();
    readonly ThoughtHabitat field;
    readonly MindSpaceProfile profile;
    readonly Material atmosphere;
    readonly float speed;
    float age, phase, ambient, velocity;
    int lastFrame=-1, manualFrame=-1;
    double sampledAt=-1, changedAt;
    float openFrom, openTo;
    float heldExposure=-1;
    internal int Family => profile.Family;
    internal float OpenAmount { get; private set; }
    internal RenderTexture Frame { get; private set; }
    internal RenderTexture Next { get; private set; }
    internal RenderTexture Wall { get; private set; }
    internal float Blend { get; private set; }
    bool disposed;

    internal BranchLandscape(ThoughtHabitat field,float entry,MindSpaceProfile profile)
    {
        this.field=field;
        this.profile=profile;
        age=phase=ambient=entry;
        speed=Mathf.Lerp(.52f,.74f,profile.Pace);
        velocity=speed*.21f;
        var shader=Resources.Load<Shader>("FlowFinalQuietSpace");
        if(shader && shader.isSupported)
            atmosphere=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
    }
    static RenderTexture View()
    {
        var format=SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)
            ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32;
        return new RenderTexture(Width,Height,0,format,RenderTextureReadWrite.Linear) {
            name="FlowFinal | travelling landscape",filterMode=FilterMode.Bilinear,
            wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave };
    }
    void Project(RenderTexture target,float distance)
    {
        draw.SetRenderTarget(target);
        draw.ClearRenderTarget(false,true,Color.black);
        field.Draw(draw,distance,-1,(float)Width/Height,Vector2.one*.5f,false,Height,
            motionAge:ambient,wall:true,sceneryOnly:true,openAmount:OpenAmount);
    }
    // The entrance can direct the opening before handing it to the branch
    // state. A reversal starts from the current blend, never an endpoint.
    internal void SetOpening(float amount)
    {
        manualFrame=Time.frameCount;
        openFrom=openTo=OpenAmount=Mathf.Clamp01(amount);
    }

    // The film clears before the last airborne grains settle into the lettering.
    // OpenAmount is eased, so send the matching position on that same curve.
    const float ReleaseSeconds = 4.60f;
    internal const float FilmClearSeconds = 3.15f;
    internal static readonly float FilmClear = Mathf.SmoothStep(0,1,FilmClearSeconds/ReleaseSeconds);

    void UpdateOpening(bool moving,bool reading)
    {
        if(manualFrame==Time.frameCount) return;
        double now=Time.unscaledTimeAsDouble;
        float target=moving || reading ? 1 : 0;
        if(target!=openTo)
        {
            changedAt=now;
            openFrom=OpenAmount;
            openTo=target;
        }
        float elapsed=(float)(now-changedAt);
        // Only the word page uses the long film-to-landscape dissolve.
        float duration=reading ? ReleaseSeconds : moving ? 1.15f : 2.45f;
        OpenAmount=Mathf.SmoothStep(openFrom,openTo,elapsed/duration);
    }

    // A film holds the subject, not the landscape. Sample the slow glide at
    // up to 30 Hz, keeping the higher cadence for transitions and choices.
    internal RenderTexture Hold(float exposure=1, float motionRate=1)
    {
        if(disposed || !atmosphere) return null;
        if(heldExposure==exposure && Wall && Wall.IsCreated() && manualFrame!=Time.frameCount &&
            openTo==0 && OpenAmount==0 && Time.unscaledTimeAsDouble-sampledAt<1.0/30-.0001) return Wall;
        return Present(0,false,null,0,exposure,motionRate:motionRate) ? Wall : null;
    }

    internal bool Present(float time,bool moving,Vector4[] clearances,int count,float exposure=1,bool reading=false,float motionRate=1)
    {
        UpdateOpening(moving,reading);
        if(!atmosphere || !Advance(time,moving,motionRate)) return false;
        if(!Wall) Wall=View();
        if(!Wall.IsCreated() && !Wall.Create()) return false;
        atmosphere.SetTexture("_Scenery",Frame);
        atmosphere.SetTexture("_NextScenery",Blend>0 ? (Texture)Next : Texture2D.blackTexture);
        atmosphere.SetFloat("_SceneryBlend",Blend);
        atmosphere.SetFloat("_Retained",1);
        atmosphere.SetFloat("_WallExposure",exposure);
        atmosphere.SetFloat("_OpenAmount",OpenAmount);
        atmosphere.SetVector("_Realm",new Vector4(profile.Family,profile.Variant,
            Mathf.Lerp(ambient,phase,.22f)*Mathf.Lerp(.31f,.69f,profile.Pace),profile.Spread));
        if(count>0) atmosphere.SetVectorArray("_Clearances",clearances);
        atmosphere.SetInt("_WordCount",count);
        draw.Clear();
        draw.SetRenderTarget(Wall);
        draw.DrawProcedural(Matrix4x4.identity,atmosphere,0,MeshTopology.Triangles,3);
        Graphics.ExecuteCommandBuffer(draw);
        heldExposure=clearances==null ? exposure : -1;
        return true;
    }

    internal bool Advance(float time,bool moving=true,float motionRate=1)
    {
        if(disposed) return false;
        bool valid=Frame && Frame.IsCreated() && (Blend<=0 || (Next && Next.IsCreated()));
        if(valid && lastFrame==Time.frameCount) return true;
        lastFrame=Time.frameCount;
        double now=Time.unscaledTimeAsDouble;
        // Do not fast-forward through frames in which formation owned the wall.
        float dt=sampledAt<0 ? 0 : Mathf.Clamp((float)(now-sampledAt),0,.10f);
        dt*=motionRate;
        ambient+=dt;
        sampledAt=now;
        // Integrate the velocity ramp on one clock. Film and branch clocks
        // restart independently on seeks, MA-6, and the market/camp handoff.
        float target=speed*(moving ? 1f : .21f);
        float delta=(target-velocity)*(1-Mathf.Exp(-dt/.42f));
        age+=target*dt-.42f*delta;
        velocity+=delta;
        phase+=dt*.83f;
        if(age>=Entry+Span+Overlap) age-=Span;
        if(!Frame) Frame=View();
        if(!Frame.IsCreated() && !Frame.Create()) return false;
        Blend=Mathf.SmoothStep(0,1,(age-Entry-Span)/Overlap);
        draw.Clear();
        Project(Frame,age);
        if(Blend>0)
        {
            if(!Next) Next=View();
            if(Next.IsCreated() || Next.Create()) Project(Next,age-Span);
            else Blend=0;
        }
        Graphics.ExecuteCommandBuffer(draw);
        return true;
    }
    public void Dispose()
    {
        if(disposed) return;
        disposed=true;
        Aperture.Dispose();
        draw.Release();
        if(Frame){ Frame.Release(); UnityEngine.Object.Destroy(Frame); }
        if(Next){ Next.Release(); UnityEngine.Object.Destroy(Next); }
        if(Wall){ Wall.Release(); UnityEngine.Object.Destroy(Wall); }
        if(atmosphere) UnityEngine.Object.Destroy(atmosphere);
        field.Dispose();
    }
}
}
