// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// World coordinates are local to the opening plate so the installation's calibrated camera stays fixed.
internal sealed class OpeningLandscape : IDisposable
{
    internal const float RevealTime = 16f;
    static readonly Vector2[] Corners = { new(-1,-1),new(1,-1),new(1,1),new(-1,1) };
    static readonly Vector3 Heart = new(.19f,.08f,2.72f);
    readonly float[] memory = new float[3];
    readonly MaterialPropertyBlock ink = new();
    readonly CommandBuffer draw = new() { name="Passage through thought fibres" };
    readonly Material material;
    readonly Mesh mesh;
    readonly MarketLettering face;
    PlaceQuestionPrint question;
    RenderTexture plate;
    float lastDraw = -1;
    bool frozen;
    internal List<Vector2> SurfaceGrains { get; } = new();

    internal RenderTexture Texture=>plate;
    readonly bool liveArbor;
    internal OpeningLandscape(MarketLettering lettering,bool liveArbor=false)
    {
        this.liveArbor=liveArbor;
        material=new Material(Resources.Load<Shader>("OpeningLandscape")) { hideFlags=HideFlags.DontSave };
        material.SetFloat("_RadialArbor",liveArbor ? 1 : 0);
        material.SetFloat("_UpperMind", liveArbor && lettering != null ? 1 : 0);
        material.SetFloat("_FlowArbor", liveArbor && lettering != null ? 1 : 0);
        if(liveArbor) radialFront=new float[RadialCount];
        mesh=Build();face=lettering;
        SurfaceGrains.Sort((a,b)=>a.x.CompareTo(b.x));
    }

    internal void PaintQuestion(Camera camera,MindSpaceSurvey survey,int option,float progress){
        question??=new PlaceQuestionPrint(face);
        question.Draw(camera,survey,option,progress);
    }

    internal static Vector2 FocusPoint(int route) => ThoughtHabitat.Center(route);
    internal int RouteAt(Vector2 eye,float aspect,int previous) => ThoughtHabitat.Hit(eye,previous);
    ThoughtHabitat habitat, familyPreview, fadingPreview;
    internal BranchLandscape TakeScenery()
    {
        var scene=habitat?.TakeScenery();
        if(scene!=null)
        {
            // The selected field survives the opening. Unselected previews do not.
            fadingPreview?.Dispose();
            fadingPreview=null;
            habitat=null;
        }
        return scene;
    }
    readonly ThoughtHabitat[] previewRooms = new ThoughtHabitat[3];
    float changeAt = -10f, fadingAge;
    MindSpaceProfile previewProfile;
    const float PreviewEntryAge = 5.1f;
    float previewStart, previewAge, carriedAge;
    float previewPhase, previewTick, roomStartPhase;
    Vector2 response = Vector2.one * .5f, targetResponse = Vector2.one * .5f, gazeOffset;
    int surveyStage;
    float responseClock;

    internal void SetAnswers(MindSpaceProfile profile, int stage)
    {
        targetResponse = new Vector2(profile.Pace, profile.Spread);
        surveyStage = stage;
    }

    internal void PreviewFamily(MindSpaceProfile profile, MarketThoughtChat survey, float elapsed)
    {
        if (!profile.Valid) return;
        if (familyPreview!=null && previewProfile.Family==profile.Family && previewProfile.Variant==profile.Variant)
        {
            if (profile.Pace!=previewProfile.Pace || profile.Spread!=previewProfile.Spread)
                familyPreview.SetAnswers(profile);
            previewProfile=profile;
            return;
        }
        if (familyPreview==null)
        {
            previewStart=previewTick=elapsed;
            previewPhase=PreviewEntryAge*MindSpaceProfile.MotionRate(profile.Pace);
        }
        fadingPreview = familyPreview;
        fadingAge = previewAge;
        changeAt = elapsed;
        roomStartPhase = previewPhase;
        previewProfile = profile;
        familyPreview = previewRooms[profile.Variant] ??= new ThoughtHabitat(profile.Route,survey,profile);
        familyPreview.SetAnswers(profile);
        previewAge = PreviewEntryAge;
    }
    // Only the final installation compresses the journey. Keep the authored
    // distances, the preview's exit velocity and the gaze dwell independent.
    const float PreviewRate=.225f;
    float TravelRate => liveArbor ? 1.20f : 1f;
    internal float MinimumTravelSeconds => habitat!=null && habitat.UsesSurveyDots ? SurveyFlightPath.VistaTime/TravelRate : 0;
    internal void Select(int place,MarketThoughtChat survey,MindSpaceProfile profile=default)
    {
        if (habitat != null) return;
        if (familyPreview != null && profile.Valid && profile.Variant == previewProfile.Variant && profile.Family == previewProfile.Family)
        {
            habitat = familyPreview;
            carriedAge = previewAge;
            habitat.SetAnswers(profile);
        }
        else habitat = new ThoughtHabitat(place,survey,profile);
        familyPreview = null;
        for (int i=0; i<previewRooms.Length; i++)
        {
            var room = previewRooms[i];
            if (room != habitat && room != fadingPreview) room?.Dispose();
            previewRooms[i]=null;
        }
    }

    static float Ease(float a,float b,float time) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,time));

    // The travelling camera shares this centreline with the axon bundles.
    static Vector3 Spine(float z) => new(.20f*Mathf.Sin(1.8f*z),.12f*Mathf.Sin(2.6f*z),z);

    // Each knot is committed once, as the tip reaches it. Turning steers only new growth.
    const int KnotCount = 25;
    const float GuidedDepth = 1.55f, RootTime = .08f, GrowthTime = 3.65f;
    readonly Vector4[] trail = new Vector4[KnotCount];
    int committed;
    bool hasHeading;
    Vector2 heading = new(.32f,.18f);

    const int RadialCount=24;
    const float FrontSpeed=.86f;
    const float MaxGrowthStep=1f/15f;
    readonly float[] radialFront;

    static float Bearing(int sector) =>
        (sector+.23f*Mathf.Sin(2.71f*sector))*2*Mathf.PI/RadialCount;

    // Each bearing has its own irreversible growth front. A change of gaze can
    // open another part of the crown without transporting any deposited fibre.
    void GrowRadially(float time,Vector2 pointer,bool inside,float aspect)
    {
        // A camera reopen or a late frame must not deposit a whole limb at once.
        // Keep the survey and the camera move on the original presentation clock.
        float dt=Mathf.Clamp(time-Mathf.Max(0,lastDraw),0,MaxGrowthStep)*FrontSpeed;
        Vector2 aim=Vector2.Scale(pointer-new Vector2(.5f,.5f),new Vector2(aspect,1));
        float weight=inside ? Ease(.035f,.17f,aim.magnitude) : 0;
        aim.Normalize();
        for(int i=0;i<RadialCount;i++)
        {
            float a=Bearing(i);
            float alignment=Vector2.Dot(aim,new Vector2(Mathf.Cos(a),Mathf.Sin(a)));
            float fan=Ease(-.38f,.81f,alignment);
            float rate=Mathf.Lerp(.185f,.063f+.38f*fan,weight);
            radialFront[i]=Mathf.Min(1.85f,radialFront[i]+dt*rate);
        }
        ink.SetFloatArray("_RadialFront",radialFront);
    }

    void Grow(float time,Vector2 pointer,bool inside,float aspect)
    {
        int end = Mathf.FloorToInt(Mathf.Clamp01((time-RootTime)/GrowthTime)*(KnotCount-1));
        var direction = Vector2.Scale(pointer-Vector2.one*.5f,new Vector2(aspect,1));
        if (inside && direction.sqrMagnitude>.001f)
        {
            Vector2 target = direction.normalized*Mathf.Lerp(.42f,.97f,Mathf.Clamp01(direction.magnitude*2));
            float dt=Mathf.Max(0,time-lastDraw);
            heading = hasHeading ? Vector2.Lerp(heading,target,1-Mathf.Exp(-dt*8)) : target;
            hasHeading = true;
        }
        while (committed<end)
        {
            int i=++committed;
            float u=i/(float)(KnotCount-1);
            var tangent=heading + new Vector2(-heading.y,heading.x)*(.19f*Mathf.Sin(9*u));
            trail[i]=trail[i-1]+new Vector4(tangent.x,tangent.y,0,0)*(GuidedDepth/(KnotCount-1));
        }
        // Predict the short uncommitted interval for sub-knot motion.
        for (int i=committed+1;i<KnotCount;i++)
            trail[i]=trail[committed]+new Vector4(heading.x,heading.y,0,0)*((i-committed)*GuidedDepth/(KnotCount-1));
        ink.SetVectorArray("_RootTrail",trail);
        ink.SetVector("_Growth",new Vector4(RootTime,GrowthTime,GuidedDepth,KnotCount-1));
    }

    Vector3 PathOffset(float z)
    {
        if(liveArbor)return Vector3.zero;
        float f=Mathf.Clamp01(z/GuidedDepth)*(KnotCount-1);
        int i=Mathf.FloorToInt(f);
        Vector4 p=Vector4.Lerp(trail[i],trail[Mathf.Min(i+1,KnotCount-1)],f-i);
        return new Vector3(p.x,p.y,0)*(1-Ease(GuidedDepth,2.72f,z));
    }

    void SetView(float time,float release)
    {
        float launch=liveArbor ? 5.15f : 3.6f;
        float run=Ease(launch,10.6f,time);
        float z=Mathf.Lerp(-.93f,1.95f,run);
        var eye=Vector3.Lerp(new Vector3(0,0,z),Spine(z)+PathOffset(z),run)+new Vector3(.08f*run,-.035f*run,0);
        var look=Vector3.Lerp(Vector3.zero,Spine(z+.72f)+PathOffset(z+.72f),Ease(launch,7.0f,time));
        float pull=Ease(9.2f,RevealTime,time);
        // Retreat to the side as well as backwards. The fibres we just crossed stay in view.
        var centre=new Vector3(.04f,.03f,1.65f)+PathOffset(1.17f)*.52f;
        var wide=centre+new Vector3(1.26f+.065f*Mathf.Sin(time*.18f),.48f,-1.75f);
        eye=Vector3.Lerp(eye,wide,pull);
        look=Vector3.Lerp(look,centre,pull);
        float dive=Ease(0,3.45f,release);
        eye=Vector3.Lerp(eye,Heart+new Vector3(.07f,.025f,-.29f),dive);
        look=Vector3.Lerp(look,Heart,dive);
        if (liveArbor && face != null)
        {
            var basis = Quaternion.LookRotation(look-eye, Vector3.up);
            Vector3 shift = basis * new Vector3(gazeOffset.x*.13f, gazeOffset.y*.075f, 0);
            eye += shift;
            look += shift*.18f;
        }
        var rotation=Quaternion.LookRotation(look-eye,Vector3.up);
        viewEye=eye; viewRotation=rotation;
        ink.SetVector("_TravelEye",eye);
        ink.SetVector("_TravelRight",rotation*Vector3.right);
        ink.SetVector("_TravelUp",rotation*Vector3.up);
        ink.SetVector("_TravelForward",rotation*Vector3.forward);
    }

    internal Vector3 ProjectFibre(Vector3 point,float aspect){
        Vector3 v=Quaternion.Inverse(viewRotation)*(point+PathOffset(point.z)-viewEye);
        float lens=.89f/Mathf.Max(.12f,v.z);
        return new Vector3(.5f+lens*v.x/aspect,.5f+lens*v.y,v.z);
    }

    Vector3 viewEye;
    Quaternion viewRotation;
    readonly List<(Vector3 root, Vector3 end,float born)> shoots = new();
    Vector2 lastAim;
    float lastShoot=-1;

    // Unproject a cursor hit into the volume. Each new shoot starts on the existing arbor.
    void Sprout(Vector2 aim,float aspect,float time)
    {
        if(shoots.Count>=24 || time-lastShoot<.18f) return;
        Vector2 delta=Vector2.Scale(aim-new Vector2(.5f,.5f),new Vector2(aspect,1));
        if(delta.sqrMagnitude<.0025f) return;
        if(shoots.Count>0 && Vector2.Scale(aim-lastAim,new Vector2(aspect,1)).sqrMagnitude<.0064f &&
            time-lastShoot<.48f) return;
        float depth=Mathf.Max(.65f,Vector3.Dot(-viewEye,viewRotation*Vector3.forward))+.13f;
        Vector3 target=viewEye+viewRotation*new Vector3(delta.x/.89f,delta.y/.89f,1)*depth;
        if(shoots.Count>0){
            float sweep=shoots.Count*2.39996f;
            target+=viewRotation*new Vector3(.20f*Mathf.Cos(sweep),.18f*Mathf.Sin(sweep),.08f*Mathf.Sin(2*sweep))*depth;
        }
        Vector3 root=Vector3.zero;
        float best=(target-root).sqrMagnitude;
        foreach(var shoot in shoots)
        {
            if(time-shoot.born<.25f) continue;
            foreach(float u in ShootJoints)
            {
                Vector3 joint=Vector3.Lerp(shoot.root,shoot.end,u);
                float distance=(target-joint).sqrMagnitude;
                if(distance<best){best=distance;root=joint;}
            }
        }
        if(best<.012f) return;
        Vector3 reach=Vector3.ClampMagnitude((target-root)*1.20f,1.04f);
        Vector3 normal=Vector3.Cross(viewRotation*Vector3.forward,reach).normalized;
        // A gaze opens a fan in depth: neighbouring tips explore either side of its axis.
        for(int i=-1;i<=1;i++){
            float flank=i*(.52f+.20f*Mathf.Sin(time*3.1f));
            Vector3 end=root+reach*(1-.18f*Mathf.Abs(i))+normal*(flank*reach.magnitude)
                +viewRotation*Vector3.forward*(.13f*i*reach.magnitude);
            shoots.Add((root,end,time+.065f*Mathf.Abs(i)));
        }
        lastShoot=time; lastAim=aim;
    }

    static readonly float[] ShootJoints={0,.5f,1};

    internal OpeningLandscape(int route, MarketThoughtChat survey, MindSpaceProfile profile=default)
    {
        Select(route,survey,profile);
    }

    bool PreparePlate(Camera camera,float aspect)
    {
        int width=Mathf.Clamp(camera.pixelWidth,640,2560);
        int height=Mathf.Clamp(Mathf.RoundToInt(width/aspect),180,2160);
        // Faint shafts and cloud interiors accumulate in linear light below one 8-bit step.
        var format=(habitat?.NeedsHalfPlate == true || familyPreview?.NeedsHalfPlate == true) && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)
            ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32;
        if(!plate || plate.format!=format || plate.width!=width || plate.height!=height || !plate.IsCreated())
        {
            ReleasePlate();
            plate=new RenderTexture(width,height,24,format,RenderTextureReadWrite.Linear) {
                name="Thought fibres", wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,hideFlags=HideFlags.DontSave };
            plate.Create();
            return true;
        }
        return false;
    }

    internal void RenderReturn(Camera camera,float age,float release,Vector2 eye,bool inside)
    {
        float aspect=Mathf.Max(.25f,camera.pixelRect.width/Mathf.Max(1,camera.pixelRect.height));
        PreparePlate(camera,aspect);
        draw.Clear();
        draw.SetRenderTarget(plate);
        draw.ClearRenderTarget(true,true,Color.black);
        habitat.Draw(draw,age,release,aspect,eye,inside,plate.height);
        Graphics.ExecuteCommandBuffer(draw);
    }

    internal void Render(Camera camera,MaterialPropertyBlock scene,float elapsed,float release,
        Vector2 eye,bool inside,int route,bool ready,float hold,float dispersal=-1f,float plateAspect=0)
    {
        if(frozen) return;
        for(int i=0;i<memory.Length;i++)
            memory[i]=Mathf.Lerp(memory[i],inside && route==i ? 1 : 0,1-Mathf.Exp(-Time.unscaledDeltaTime*2));
        float aspect=plateAspect>0 ? plateAspect : Mathf.Max(.25f,camera.pixelRect.width/Mathf.Max(1,camera.pixelRect.height));
        bool resized=PreparePlate(camera,aspect);
        bool wall = plateAspect > 0 && liveArbor && face != null;
        ink.SetFloat("_WholeWall",wall ? 1 : 0);
        int height=plate.height;
        // Avoid quantising a 60 Hz forward glide to every other display frame.
        float step=liveArbor && (elapsed<RevealTime || (wall && release>=0)) ? 1f/90f : 1f/45f;
        if(!resized && elapsed>=lastDraw && elapsed-lastDraw<step) return;
        float previousPace=response.x;
        if(liveArbor){
            ink.SetFloat("_RadialPixel",1f/height);
            GrowRadially(elapsed,eye,inside,aspect);
        }
        else Grow(elapsed,eye,inside,aspect);
        if (liveArbor && (face != null || familyPreview != null))
        {
            float dt = Mathf.Max(0,elapsed - Mathf.Max(0,lastDraw));
            response = Vector2.Lerp(response,targetResponse,1-Mathf.Exp(-dt*4));
            responseClock += dt*Mathf.Lerp(.65f,1.45f,response.x);
            gazeOffset = Vector2.Lerp(gazeOffset, inside ? (eye-Vector2.one*.5f)*2 : Vector2.zero,1-Mathf.Exp(-dt*3.8f));
            ink.SetVector("_MindResponse",new Vector4(response.x,response.y,surveyStage,responseClock));
        }
        if (familyPreview!=null)
        {
            // Integrate the rate so changing answers never rewinds the current gust or tide.
            float dt=Mathf.Max(0,elapsed-previewTick);
            previewPhase+=dt*MindSpaceProfile.MotionRate(.5f*(previousPace+response.x));
            previewTick=elapsed;
        }
        lastDraw=elapsed;
        SetView(elapsed,Mathf.Min(release,2.5f));
        ink.SetVector("_Passage",new Vector4(elapsed,Mathf.Min(release,1.9f),ready ? 1 : 0,hold));
        ink.SetVector("_Voices",new Vector4(memory[0],memory[1],memory[2],0));
        ink.SetVector("_Eye",new Vector4(eye.x,eye.y,inside ? 1 : 0,aspect));
        draw.Clear();
        draw.SetRenderTarget(plate);
        draw.ClearRenderTarget(true,true,Color.black);
        float previewReveal = familyPreview != null || carriedAge > 0 ? Ease(0,.65f,elapsed-previewStart) : 0;
        ink.SetFloat("_HabitatReveal",Mathf.Max(previewReveal,Ease(0,2.8f,release)));
        if(release<2.8f && previewReveal<1f)
        {
            draw.DrawMesh(mesh,Matrix4x4.identity,material,0,0,ink);
            // Fibre, fold and air cannot wake before 3.75+.68*.3-.42-.55 s.
            if(liveArbor && (elapsed>=2.95f || release>=0))
                draw.DrawMesh(mesh,Matrix4x4.identity,material,1,0,ink);
        }
        if(!liveArbor && inside && release<0 && elapsed<6f) Sprout(eye,aspect,elapsed);
        if(release<2.8f) foreach(var shoot in shoots)
        {
            Vector3 axis=shoot.end-shoot.root;
            Vector3 side=Vector3.Cross(Vector3.forward,axis).normalized*axis.magnitude;
            ink.SetVector("_ShootRoot",new Vector4(shoot.root.x,shoot.root.y,shoot.root.z,shoot.born));
            ink.SetVector("_ShootAxis",axis);
            ink.SetVector("_ShootSide",side);
            draw.DrawMesh(mesh,Matrix4x4.identity,material,1,0,ink);
        }
        float blend = Ease(0,.58f,elapsed-changeAt);
        float phase=previewPhase+Mathf.Max(0,release)*MindSpaceProfile.MotionRate(previewProfile.Pace);
        if (fadingPreview != null && blend < 1f)
            fadingPreview.Draw(draw,fadingAge,-1,aspect,eye,inside,height,1f-blend,phase,response.y,true,response.x,wall);
        else if (fadingPreview != null && habitat != null)
        {
            fadingPreview.Dispose();
            fadingPreview = null;
        }
        if (familyPreview != null)
        {
            float dwell = Mathf.Max(0,previewPhase-roomStartPhase);
            // Stay near the entrance while the viewer considers the next question.
            previewAge = PreviewEntryAge+1.6f*(1-Mathf.Exp(-PreviewRate*dwell));
            familyPreview.Draw(draw,previewAge,-1,aspect,eye,inside,height,blend,previewPhase,response.y,true,response.x,wall);
        }
        if(habitat!=null && release>=0)
        {
            if (carriedAge>0)
            {
                // Match the preview's derivative and accelerate continuously.
                // Dwell time, the dissolve and the lower player keep their own clocks.
                float speed=PreviewRate*(PreviewEntryAge+1.6f-carriedAge)*MindSpaceProfile.MotionRate(previewProfile.Pace);
                float glide=release*TravelRate-.88f*(TravelRate-speed)*(1-Mathf.Exp(-release/.88f));
                habitat.Draw(draw,carriedAge+glide,dispersal,aspect,eye,inside,height,blend,phase,-1,true,wall:wall);
            }
            else
                habitat.Draw(draw,release*TravelRate,dispersal,aspect,eye,inside,height,blend,wall:wall);
        }
        Graphics.ExecuteCommandBuffer(draw);
        scene.SetTexture("_OpeningThreads",plate);
        frozen=dispersal>=14.9f;
    }

    enum Layer { Kernel, Fibre, Fold, Air, Word, GrowingBranch, Shoot }

    Mesh Build()
    {
        // One allocation per channel instead of recopying ~900k vertices at scene entry.
        int capacity=liveArbor ? 230000 : 0;
        var vertices=new List<Vector3>(4*capacity);
        var corners=new List<Vector2>(4*capacity);
        var records=new List<Vector4>(4*capacity);
        var samples=new List<Vector4>(4*capacity);
        var tangents=new List<Vector3>(4*capacity);
        var indices=new List<int>(6*capacity);
        if(liveArbor) SurfaceGrains.Capacity=capacity/14+1;
        var random=new System.Random(19471);
        float R()=>(float)random.NextDouble();
        float S()=>2*R()-1;
        void Grain(Vector3 p,Vector3 travel,Layer layer,float birth,float light,float size,float route)
        {
            float u=.5f+.46f*Mathf.Sin(1.68f*p.x+.75f*(p.z-1.5f)+.32f*S()), v=R();
            var dest=new Vector2(.5f+1.08f*(u-.5f),.47f+.1f*Mathf.Sin(u*9+2*v)+(v-.5f)*.21f);
            var sample=new Vector4(size,R(),dest.x,dest.y);
            var data=new Vector4((float)layer,route,birth,light);
            int k=vertices.Count;
            foreach(var corner in Corners)
            {
                vertices.Add(p);corners.Add(corner);records.Add(data);samples.Add(sample);tangents.Add(travel);
            }
            indices.Add(k);indices.Add(k+1);indices.Add(k+2);indices.Add(k);indices.Add(k+2);indices.Add(k+3);
            if((k/4)%14==0 && layer!=Layer.Word && layer!=Layer.Shoot) SurfaceGrains.Add(dest);
        }
        // Deposit loose grains along the path, with a tangent for independent bidirectional flow.
        void Strand(Func<float,Vector3> path,int count,Layer layer,float start,float duration,float width,float brightness,int route,float nib=1)
        {
            Vector3 a=path(0);
            for(int i=0;i<count;i++)
            {
                Vector3 b=path((i+1f)/count);
                float u=(i+.5f)/count;
                var scatter=new Vector3(S(),S(),S())*width*(.18f+R()*R());
                Grain(Vector3.Lerp(a,b,R())+scatter,(b-a).normalized,layer,start+duration*u,
                      brightness*(.38f+.62f*R()),(.59f+.55f*R())*nib,route);
                a=b;
            }
        }

        Grain(Vector3.zero,Vector3.up,Layer.Kernel,0,liveArbor ? .72f : 1,liveArbor ? 1.45f : 3.2f,1);
        for(int i=0;i<250;i++)
        {
            // Preserve the random sequence used by the rest of the landscape.
            float u=R(),v=S(),w=S();
            if(liveArbor)
            {
                // Root filaments curl outward into the 24 bearings. Vary the reach
                // and taper the loose edge so there is no square or ring boundary.
                float a=Bearing(i%RadialCount);
                float r=(.003f+.048f*u)*(.78f+.21f*Mathf.Sin(5*a)+.12f*w);
                a+=.6f*(1-u)*(1-u)+v*(.04f+.20f*(1-u));
                var root=new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,w*.016f);
                Grain(root,root.normalized,Layer.Kernel,.05f+u*.74f+.28f*R(),
                    (.18f+.40f*R())*(1-.67f*u),.51f+.46f*R(),i%3);
            }
            else
            {
                var p=new Vector3(2*u-1,v,w)*.026f;
                Grain(p,p.normalized,Layer.Kernel,.1f+2.1f*R(),.55f+.45f*R(),.8f+.7f*R(),i%3);
            }
        }
        // A tapering trunk and recursively forked tips share the live centreline.
        void Twig(float foot,float span,Vector2 offset,Vector2 slope,int order)
        {
            float phase=R()*6.28f;
            Vector2 normal=new(-slope.y,slope.x);
            Vector2 Offset(float u)=>offset+span*u*(slope+normal*.19f*Mathf.Sin(u*3+phase));
            Vector3 Point(float u)
            {
                Vector2 xy=Offset(u);
                return new Vector3(xy.x,xy.y,GuidedDepth*(foot+span*u));
            }
            int grains=Mathf.CeilToInt(780*span);
            Strand(Point,grains,Layer.GrowingBranch,RootTime+GrowthTime*foot,GrowthTime*span,
                .0008f*order,.74f+.055f*order,0,.27f+.15f*order);
            if (order<=1) return;
            for (int side=-1;side<=1;side+=2)
            {
                float at=.48f+.31f*R();
                Twig(foot+span*at,span*(.46f+.13f*R()),Offset(at),
                    slope*.91f+normal*(side*(.44f+.36f*R())),order-1);
            }
        }
        // The opening fan is authored in image-height units as seen from the
        // stationary eye. Lay each joint into depth without changing its bearing.
        Vector3 IntoDepth(Vector3 p)
        {
            float size=(.93f+p.z)/.89f;
            return new Vector3(size*p.x,size*p.y,p.z);
        }
        void Limb(int sector,Vector3 root,float angle,float length,float dz,
            int order,float birth,float duration,float turn)
        {
            Vector2 forward=new(Mathf.Cos(angle),Mathf.Sin(angle));
            Vector2 side=new(-forward.y,forward.x);
            float curl=S()*.062f,phase=R()*2*Mathf.PI;
            Vector3 Path(float t)
            {
                float bow=turn*t*t+curl*Mathf.Sin(t*Mathf.PI);
                float grain=.025f*Mathf.Sin(8*t+phase)*t*t+
                    .014f*Mathf.Sin(13*t+phase)*Mathf.Sin(Mathf.PI*t);
                Vector2 xy=length*(forward*t+side*(bow+grain));
                return root+new Vector3(xy.x,xy.y,dz*t);
            }
            Vector3 Surface(float t)=>IntoDepth(Path(t));
            Strand(Surface,Mathf.Max(18,Mathf.CeilToInt(1050*length)),Layer.GrowingBranch,
                birth,duration,.00055f*order,.53f+.095f*order,sector,.23f+.18f*order);
            if(order==4){
                // Fine companion threads bind into the main stem, then peel apart.
                for(int k=0;k<2;k++){
                    float sign=k==0?-1:1;
                    Strand(t=>Surface(t)+(Vector3)side*(sign*.0048f*Mathf.Sin(Mathf.PI*t)*(1+.4f*Mathf.Sin(7*t))),
                        Mathf.CeilToInt(630*length),Layer.GrowingBranch,birth+.012f,duration,
                        .0007f,.56f,sector,.49f);
                }
            }
            if(order==1)return;
            int forks=order==4?5:2;
            float flank=R()<.5f?-1:1;
            for(int j=0;j<forks;j++,flank=-flank)
            {
                float at=order==4 ? .15f+j*.17f+.055f*R() : .36f+.36f*j+.10f*R();
                Vector3 tangent=Path(at+.002f)-Path(at-.002f);
                float dir=Mathf.Atan2(tangent.y,tangent.x)+flank*(.22f+.38f*R());
                float ratio=(order==4?.28f:.40f)+.18f*R();
                Limb(sector,Path(at),dir,length*ratio,dz*ratio+.08f*S(),order-1,
                    birth+duration*at,duration*ratio,flank*(.16f+.19f*R()));
            }
        }
        if(liveArbor)
        {
            for(int i=0;i<RadialCount;i++)
            {
                float a=Bearing(i);
                float dx=Mathf.Cos(a)/1.7857f,dy=Mathf.Sin(a);
                float length=(.35f+.095f*R())/Mathf.Sqrt(dx*dx+dy*dy);
                Limb(i,Vector3.zero,a,length,.26f+.74f*R(),4,.03f+.055f*R(),
                    .86f+.23f*R(),.20f*S());
            }
        }
        else for(int strand=0;strand<10;strand++)
        {
            float angle=strand*2.39996f;
            Vector2 side=new(Mathf.Cos(angle),Mathf.Sin(angle));
            float foot=.055f+strand*.066f;
            Twig(foot,.21f+.085f*R(),Vector2.zero,side*(.46f+.25f*R()),4);
            Strand(u=>new Vector3(side.x*.007f*Mathf.Sin(u*4),side.y*.007f*Mathf.Sin(u*4),GuidedDepth*u),
                660,Layer.GrowingBranch,RootTime,GrowthTime,.002f,.80f,0);
        }
        int arborIndices=indices.Count;
        // Each primary fibre leaves the same nucleus and rejoins the far cluster.
        for(int bundle=0;bundle<12;bundle++)
        {
            float angle=bundle*2.39996f, spread=.28f+.50f*R(), twist=.4f+.85f*R();
            Vector3 Track(float u,float lane)
            {
                float phase=angle+twist*u+.16f*Mathf.Sin(8*u+angle);
                float envelope=Mathf.Sin(Mathf.PI*u);
                var basePoint=Spine(2.72f*u);
                basePoint+=(Heart-Spine(2.72f))*(u*u);
                return basePoint+envelope*(spread+lane*.019f)*new Vector3(Mathf.Cos(phase),
                    Mathf.Sin(phase)*.78f,.12f*Mathf.Sin(phase*2))+envelope*lane*.012f*
                    new Vector3(Mathf.Sin(u*14+angle),Mathf.Cos(u*10+angle),0);
            }
            for(int lane=0;lane<5;lane++)
            {
                float offset=lane-2;
                Strand(u=>Track(u,offset),250,Layer.Fibre,.6f+bundle*.09f,5.4f,.0026f,.85f,bundle%3,lane==2 ? 1 : .52f);
            }
            for(int fork=0;fork<7;fork++)
            {
                float foot=.08f+.8f*R();
                Vector3 start=Track(foot,0);
                Vector3 side=new Vector3(Mathf.Cos(angle+S()),Mathf.Sin(angle+S()),S())*(.12f+.28f*R());
                Strand(u=>start+side*u+new Vector3(.04f*Mathf.Sin(7*u),.05f*Mathf.Sin(5*u),.28f*u)*u,
                    136,Layer.Fibre,1.4f+6.2f*foot,.65f,.0012f,.74f,bundle%3,.47f);
            }
        }
        // Two interleaved fields of folded fibres; varying depth and incomplete arcs suggest the outer volume.
        for(int fold=0;fold<224;fold++)
        {
            int side=fold%2==0 ? -1 : 1;
            float phi=R()*6.283f, latitude=S()*1.12f, sweep=(.6f+R()*2.4f)*(R()>.5f ? 1 : -1);
            float shell=.53f+.47f*Mathf.Sqrt(R()), offset=R()*6.28f;
            Vector3 Fold(float u)
            {
                float a=phi+sweep*u, lat=latitude+.19f*Mathf.Sin(a*3+offset);
                float ridge=shell*(1+.066f*Mathf.Sin(5*a+3*lat)+.05f*Mathf.Sin(9*lat-a));
                float ring=Mathf.Cos(lat)*ridge;
                return new Vector3(side*(.49f+.48f*ring*Mathf.Cos(a)),.81f*ridge*Mathf.Sin(lat)+.12f*Mathf.Cos(a),
                                   1.66f+1.44f*ring*Mathf.Sin(a));
            }
            Strand(Fold,135,Layer.Fold,4+R()*5,1.7f,.007f,.43f+.32f*R(),fold%3);
        }
        // Collaterals cross the folds and bifurcate again at three nested scales.
        void Collateral(Vector3 joint,Vector3 axis,Vector3 normal,int depth,float born)
        {
            float wave=R()*6.28f;
            Vector3 Point(float u)=>joint+axis*u+axis.magnitude*normal*
                (.085f*Mathf.Sin(6*u+wave)+.048f*Mathf.Sin(12*u))*Mathf.Sin(Mathf.PI*u);
            Strand(Point,Mathf.CeilToInt(510*axis.magnitude),Layer.Fold,born,.82f,
                depth*.00072f,.92f,depth%3,.34f+.26f*depth);
            if(depth<=1) return;
            for(int side=-1;side<=1;side+=2){
                float foot=.48f+.27f*R();
                Vector3 next=axis*(.41f+.21f*R())+side*axis.magnitude*normal*(.23f+.25f*R());
                Collateral(Point(foot),next,Vector3.Cross(next,Vector3.forward).normalized,depth-1,born+.82f*foot);
            }
        }
        for(int i=0;i<24;i++)
        {
            float z=.52f+.09f*i, a=i*2.39996f;
            Vector3 lateral=new(Mathf.Cos(a),Mathf.Sin(a)*.70f,0);
            Vector3 normal=new(-Mathf.Sin(a),Mathf.Cos(a),.16f);
            Collateral(Spine(z),lateral*(.38f+.32f*R())+Vector3.forward*.31f,normal,3,8+.12f*i);
        }
        for(int i=0;i<2300;i++)
        {
            Vector3 p=new(2.7f*S(),1.7f*S(),1.2f+2.8f*S());
            Grain(p,new Vector3(S(),S(),S()).normalized,Layer.Air,.3f+4*R(),.14f+.25f*R(),.48f+.65f*R(),i%3);
        }

        if(liveArbor){
            // The camera has reached the clearing. New capillaries open on the far side
            // while the near threads continue to respond to the visitor.
            for(int i=0;i<32;i++){
                float angle=i*2.39996f, z=.65f+2.05f*R();
                Vector3 axis=new Vector3(Mathf.Cos(angle),.78f*Mathf.Sin(angle),.94f*S())*(.36f+.44f*R());
                Vector3 side=Vector3.Cross(axis,Vector3.forward).normalized;
                Collateral(Spine(z),axis,side,3,12.4f+i*.245f);
            }
        }
        // Submesh 1 holds the delayed volume for the live intro, or the cursor
        // shoot in the separate non-radial version.
        int landscapeIndices=liveArbor ? arborIndices : indices.Count;
        // An instanced shoot has a firm midrib, staggered hairline forks and loose periferal grains.
        // x runs root to tip; the axis and width are supplied by each recorded cursor hit.
        Vector3 Rib(float u)=>new(u,.026f*Mathf.Sin(6.283f*u)*Mathf.Sin(12.566f*u),0);
        if(!liveArbor)Strand(Rib,850,Layer.Shoot,0,.43f,.0028f,.94f,0,1.0f);
        void Fork(Vector3 start,float reach,float angle,int order,float birth)
        {
            Vector3 dir=new(Mathf.Cos(angle),Mathf.Sin(angle),.13f*Mathf.Sin(angle*4));
            Vector3 side=new(-dir.y,dir.x,0);
            Vector3 Point(float u)=>start+reach*u*dir+reach*side*(.09f*Mathf.Sin(8*u)*u);
            Strand(Point,Mathf.CeilToInt(1100*reach),Layer.Shoot,birth,reach*.76f,
                .0012f*order,.61f+.10f*order,0,.21f+.17f*order);
            if(order==1) return;
            for(int i=0;i<2;i++){
                float at=.46f+.30f*R();
                Fork(Point(at),reach*(.44f+.23f*R()),angle+(i==0?-1:1)*(.39f+.67f*R()),
                    order-1,birth+reach*.76f*at);
            }
        }
        for(int i=0;!liveArbor && i<12;i++){
            float at=.07f+.071f*i;
            Fork(Rib(at),(.15f+.20f*R())*(1-.42f*at),(i%2==0?-1:1)*(.31f+.63f*R()),3,.43f*at);
        }
        var result=new Mesh {name="Interior thought fibres and spatial type",indexFormat=IndexFormat.UInt32};
        result.SetVertices(vertices);result.SetUVs(0,corners);result.SetUVs(1,records);result.SetUVs(2,samples);
        result.SetUVs(3,tangents);result.subMeshCount=2;
        result.SetTriangles(indices,0,landscapeIndices,0,false);
        result.SetTriangles(indices,landscapeIndices,indices.Count-landscapeIndices,1,false);
        result.bounds=new Bounds(Vector3.zero,Vector3.one*64);result.UploadMeshData(true);
        return result;
    }

    void ReleasePlate()
    {
        if(!plate) return;
        plate.Release(); UnityEngine.Object.Destroy(plate); plate=null;
    }

    public void Dispose()
    {
        foreach (var room in previewRooms) room?.Dispose();
        if (habitat != null) fadingPreview?.Dispose();
        question?.Dispose();habitat?.Dispose(); ReleasePlate(); draw.Release(); UnityEngine.Object.Destroy(mesh); UnityEngine.Object.Destroy(material);
    }
}
}
