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
    readonly Mesh field;
    readonly HabitatLayers layers;
    readonly Material material;
    readonly Place place;
    readonly MaterialPropertyBlock settings=new();
    MindSpaceProfile profile;
    internal void SetAnswers(MindSpaceProfile answer)
    {
        profile=answer;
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
                field=ThoughtShoreline.Build(seed);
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
    internal void Draw(CommandBuffer draw,float age,float release,float aspect,Vector2 pointer,bool inside,int height,float opacity=1f,float motionAge=-1f,float previewSpread=-1f,bool resolvedPhase=false,float previewPace=-1f)
    {
        if(pointView!=null)
        {
            pointView.Draw(draw,age,release,aspect,pointer,inside,height,opacity,motionAge,previewSpread,resolvedPhase,previewPace);
            return;
        }
        gaze=Vector2.Lerp(gaze,inside?pointer:new Vector2(.5f,.5f),1-Mathf.Exp(-4*Time.unscaledDeltaTime));
        settings.SetVector("_Look",new Vector4(gaze.x,gaze.y,inside?1:0,0));
        float pace=previewPace>=0 ? previewPace : profile.Pace;
        float reach=previewSpread>=0 ? previewSpread : profile.Valid ? profile.Spread : .5f;
        float absoluteAge=motionAge>=0 ? motionAge : age;
        float phase=resolvedPhase ? absoluteAge : absoluteAge*(profile.Valid ? MindSpaceProfile.MotionRate(pace) : 1.035f);
        // Shore travel uses age while its water and reeds use the independent phase.
        // Legacy layered spaces receive the same motion clock in their _Walk vector.
        float travelAge = profile.Valid ? MindSpaceProfile.TravelAge(age, pace) : age;
        float environmentalAge = layers != null && (resolvedPhase || profile.Valid) ? phase : travelAge;
        settings.SetVector("_Walk",new Vector4(travelAge*.83f-3,environmentalAge,1,64));
        settings.SetFloat("_ShoreWidth", SurveyFlightPath.Width(reach));
        settings.SetVector("_HabitatAnswer",new Vector4(profile.Valid ? pace : -1f,reach,opacity,phase));
        float plateAspect=layers!=null && profile.Valid ? aspect*SurveyFlightPath.Width(.5f)/SurveyFlightPath.Width(reach) : aspect;
        settings.SetVector("_Plate",new Vector4(plateAspect,height,release,1));
        settings.SetFloat("_Gather",Mathf.SmoothStep(0,1,age/BuildTime));
        if(layers==null){
            draw.DrawMesh(field,Matrix4x4.identity,material,0,0,settings);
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
        layers?.Dispose();
        if(field)UnityEngine.Object.Destroy(field);
        if(material)UnityEngine.Object.Destroy(material);
    }
}
}
