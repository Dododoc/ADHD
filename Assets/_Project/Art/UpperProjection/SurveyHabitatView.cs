using System;
using ProjectionHabitats;
using UnityEngine;
using UnityEngine.Rendering;

// This camera travels in the point cloud. Its view is drawn into the existing opening
// render target, leaving the physical projector's calibrated view and input untouched.
internal sealed class SurveyHabitatView : IDisposable
{
    readonly Camera traveller;
    readonly ComputeBuffer grains;
    readonly Mesh[] meshGrains;
    readonly Material material;
    readonly Place place;
    readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
    MindSpaceProfile profile;
    readonly float bakedWidth;
    internal void SetAnswers(MindSpaceProfile answer) { profile=answer; }
    bool RingScene => place==Place.Cosmos && profile.Valid && profile.Variant==1;
    Vector2 focus, after, head;
    float interest;
    bool tracking;

    internal SurveyHabitatView(Place place,int seed,Shader shader,MindSpaceProfile profile=default,bool useBuffer=true)
    {
        this.place=place;
        this.profile=profile;
        bakedWidth=profile.Valid && profile.Variant==0 ? SurveyFlightPath.Width(profile.Spread) : 1f;
        var go=new GameObject("생각 공간 · 이동 카메라"){hideFlags=HideFlags.HideAndDontSave};
        traveller=go.AddComponent<Camera>();
        traveller.enabled=false;
        traveller.cullingMask=0;
        traveller.fieldOfView=55;
        traveller.nearClipPlane=.10f;
        traveller.farClipPlane=220;
        Move(5.2f, false);
        var points=SurveyPointField.Create(place,seed,traveller.transform,profile);
        material=new Material(shader){hideFlags=HideFlags.DontSave};
        if (useBuffer)
        {
            grains=new ComputeBuffer(points.Length,64,ComputeBufferType.Structured);
            grains.SetData(points);
            material.SetBuffer("_Grains",grains);
        }
        else meshGrains=SurveyGrainMesh.Build(points);
        if (place==Place.Sky && profile.Valid && profile.Variant>0)
            material.SetVector("_CloudLuminary",profile.Variant==1 ? SurveyPointField.SurveySun : SurveyPointField.SurveyMoon);
        material.SetVector("_LateralCurve",SurveyFlightPath.LateralCurve(place));
        if (RingScene)
        {
            material.SetVector("_RingGlobe",SurveyPointField.RingGlobe(profile.Spread));
            material.SetVector("_RingPole",SurveyPointField.RingPole);
        }
        material.SetFloat("_SightRange",place==Place.Cosmos ? 60 : 44);
        float pigment=place switch {
            Place.Sea=>.69f, Place.Grotto=>.69f, Place.Forest=>.73f,
            Place.Sky=>.75f, Place.Cosmos=>.93f, _=>.77f
        };
        material.SetFloat("_Pigment",pigment);
        // Calibrate the linear emission of the inhabited volumes with the projection exposure.
        float exposure=place switch {
            Place.Marsh=>.83f, Place.Forest=>.86f, Place.Sea=>.97f,
            Place.Sky=>1.06f, Place.Cosmos=>1.06f, _=>1.03f
        };
        material.SetFloat("_VolumeExposure",exposure);
    }

    void Move(float age, bool walk=true)
    {
        float travelAge = walk && profile.Valid ? MindSpaceProfile.TravelAge(age, profile.Pace) : age;
        float z = SurveyFlightPath.DistanceAt(place, travelAge);
        float height=0, tilt=0;
        if (profile.Valid && place==Place.Forest)
        {
            height=profile.Variant==2 ? 1.0f : profile.Variant==1 ? -.22f : 0;
            tilt=profile.Variant==2 ? 7f : 0;
        }
        else if (place==Place.Sky && profile.Valid && profile.Variant==1)
        {
            height=.70f;
            tilt=-1.5f;
        }
        Vector3 path=RingScene ? SurveyPointField.RingViewer(z) : SurveyFlightPath.At(place,z);
        var forward=RingScene ? Quaternion.identity : SurveyFlightPath.Look(place,z);
        var offset=new Vector3(.48f*head.x,height+.25f*head.y,0);
        traveller.transform.SetPositionAndRotation(path+forward*offset,
            forward*Quaternion.Euler(tilt-1.95f*head.y,3.0f*head.x,0));
    }

    internal void Draw(CommandBuffer cmd,float age,float release,float aspect,Vector2 pointer,bool inside,int height,float opacity=1f,float motionAge=-1f,float previewSpread=-1f,bool resolvedPhase=false,float previewPace=-1f)
    {
        float dt=Mathf.Min(.12f,Time.unscaledDeltaTime);
        if(inside && !tracking)focus=after=pointer;
        if(inside){
            focus=Vector2.Lerp(focus,pointer,1-Mathf.Exp(-dt*9));
            after=Vector2.Lerp(after,focus,1-Mathf.Exp(-dt*2.1f));
        }
        Vector2 target=inside?(pointer-Vector2.one*.5f)*2f:Vector2.zero;
        head=Vector2.Lerp(head,Vector2.ClampMagnitude(target,1.2f),1-Mathf.Exp(-dt*2.65f));
        tracking=inside;
        interest=Mathf.Lerp(interest,inside?1:0,1-Mathf.Exp(-dt*3.6f));
        Move(age);
        if (RingScene) properties.SetVector("_GrainEye",traveller.transform.position);
        traveller.aspect=aspect;
        // A wide installation can see into the side volume without exposing its far edge.
        // A uniform lens adjustment preserves round grains and undistorted silhouettes.
        float framing=Mathf.Min(1,2.05f/aspect);
        traveller.fieldOfView=2*Mathf.Atan(.520567f*framing)*Mathf.Rad2Deg;
        properties.SetFloat("_FocalScale",1/framing);
        var view=traveller.worldToCameraMatrix;
        var projection=GL.GetGPUProjectionMatrix(traveller.projectionMatrix,true);
        properties.SetMatrix("_HabitatVP",projection*view);
        float absoluteAge=motionAge>=0 ? motionAge : age;
        float pace = previewPace >= 0 ? previewPace : profile.Pace;
        float phase=resolvedPhase ? absoluteAge : absoluteAge*(profile.Valid ? MindSpaceProfile.MotionRate(pace) : 1.035f);
        // Variant 0 is generated around this same centreline. A neutral preview
        // can become the final room without regenerating a single particle.
        float reach=previewSpread>=0 ? previewSpread : profile.Valid ? profile.Spread : .5f;
        float widthRatio=1;
        if (profile.Valid && profile.Variant==0)
            widthRatio=SurveyFlightPath.Width(reach)/bakedWidth;
        float widthDelta=Mathf.Abs(widthRatio-1)>.0001f ? widthRatio-1 : 0f;
        properties.SetVector("_Reach",new Vector4(widthDelta,SurveyFlightPath.StartZ,reach,0));
        properties.SetVector("_Lens",new Vector4(aspect,height,phase,release));
        properties.SetVector("_Attention",new Vector4(focus.x,focus.y,after.x,after.y));
        properties.SetVector("_Formation",new Vector4(Mathf.Clamp01(age/ThoughtHabitat.BuildTime),interest,profile.Valid ? pace : -1f,opacity));
        if (meshGrains!=null)
            foreach(var mesh in meshGrains) cmd.DrawMesh(mesh,Matrix4x4.identity,material,0,0,properties);
        else cmd.DrawProcedural(Matrix4x4.identity,material,0,MeshTopology.Triangles,6,grains.count,properties);
    }
    public void Dispose()
    {
        grains?.Release();
        if (meshGrains!=null) foreach(var mesh in meshGrains) UnityEngine.Object.Destroy(mesh);
        UnityEngine.Object.Destroy(material);
        UnityEngine.Object.Destroy(traveller.gameObject);
    }
}
