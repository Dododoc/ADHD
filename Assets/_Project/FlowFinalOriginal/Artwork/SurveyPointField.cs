// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using ProjectionHabitats;
using UnityEngine;

// One record per grain. All scene geometry is built in metres; screen coordinates below
// only mark a few compositional anchors, back-projected at their own depth.
internal sealed partial class SurveyPointField
{
    // Ordering is shared with SurveyHabitatDots.shader.
    enum Motion { Ground, Blade, Seed, Wood, Leaf, Litter, Surface, Kelp, Coral, Current, Cloud, Nebula, Star, Facet, Cave, Fish, Jelly, Shaft, CloudCore, OrbitGrain, FallingLeaf, CreekCurrent, PlanetAir, OrbitMoon }
    [StructLayout(LayoutKind.Sequential)]
    internal struct Grain { internal Vector3 position; internal float radius; internal Vector4 ink, behaviour, ellipse; }
    readonly List<Grain> grains = new List<Grain>(95000);
    readonly System.Random rng;
    float R() => (float)rng.NextDouble();
    float Range(float lo,float hi) => Mathf.Lerp(lo,hi,R());
    float Signed() => 2*R()-1;
    float Bell() => (R()+R()+R()-1.5f)*1.65f;
    const float Tau = Mathf.PI*2;
    static Vector3 Anchor(float x,float y,float depth) => new Vector3(.92f*x*depth,.52f*y*depth,depth);
    static float S(float x) => Mathf.Sin(x);
    static float C(float x) => Mathf.Cos(x);
    static Color RGB(int hex) => new Color(((hex>>16)&255)/255f,((hex>>8)&255)/255f,(hex&255)/255f);
    static readonly Color Olive=RGB(0x89964b), Straw=RGB(0xf1d19e), Bark=RGB(0xc4ad90), Moss=RGB(0x7f803c),
        Teal=RGB(0x78c9ce), Pearl=RGB(0xe4e8e4), Rose=RGB(0xc5a7be), Ice=RGB(0x9abacb),
        Lilac=RGB(0xb99ecc), Slate=RGB(0x7388b8);
    SurveyPointField(int seed) { rng=new System.Random(seed); }
    internal static Grain[] Create(Place place,int seed,Transform entry,MindSpaceProfile profile=default,bool living=false)
    {
        var f=new SurveyPointField(seed);
        if (profile.Valid && (profile.Variant > 0 || place == Place.Sky))
        {
            f.proceduralOnly = true;
            f.referenceFrame = entry;
            if (place == Place.Forest || place == Place.Marsh) f.BotanicalWorld(place,profile.Variant,profile.Spread);
            else if (place == Place.Sea || place == Place.Grotto) f.WaterWorld(place,profile.Variant,profile.Spread);
            else f.SkyWorld(place,profile.Variant,profile.Spread);
            f.AddReachDetails(place, profile);
            if (living) f.AddLivingDetails(place,profile);
            return f.grains.ToArray();
        }
        var strokes=Resources.Load<TextAsset>("SurveyVolumes"+place);
        f.proceduralOnly=strokes==null;
        f.referenceFrame=entry;
        switch(place) {
            case Place.Marsh:f.Meadow();break;
            case Place.Forest:f.Forest();break;
            case Place.Sea:f.Ocean();break;
            case Place.Sky:f.Clouds();break;
            case Place.Cosmos:f.Galaxy();break;
            case Place.Grotto:f.Cavern();break;
            default:throw new ArgumentOutOfRangeException(nameof(place));
        }
        int start=f.grains.Count;
        if(strokes) f.PopulateVolumes(strokes,entry);
        int entranceEnd=f.grains.Count;
        f.Extend(place,entry,start);
        if(strokes) f.BlendEntrance(entry,start,entranceEnd,place);
        if(place==Place.Forest) f.CanopyLeafFall(false);
        if(profile.Valid)
        {
            f.AddReachDetails(place, profile);
            if (living) f.AddLivingDetails(place,profile);
            f.SetWidth(place, profile.Spread);
        }
        return f.grains.ToArray();
    }
    // Encode visibility on complete forms so a partly selected sapling or sunbeam
    // fades as a unit. The low five bits still describe its physical motion.
    enum ReachLayer { Common, Loop, Branch, Connected }
    static Grain WithReach(Grain g, ReachLayer layer)
    {
        g.behaviour.x = ((int)g.behaviour.x & 31) + 32 * (int)layer;
        return g;
    }

    void MarkReach(int start, ReachLayer layer)
    {
        for (int i = start; i < grains.Count; i++)
            grains[i] = WithReach(grains[i], layer);
    }

    void AddReachDetails(Place place, MindSpaceProfile answer)
    {
        switch (place)
        {
            case Place.Forest: ForestAnswers(answer.Variant, answer.Spread); break;
            case Place.Sea:
            case Place.Sky: SkySeaAnswers(place, answer.Variant, answer.Spread); break;
            default: LandAnswers(place, answer.Variant, answer.Spread); break;
        }
    }

    bool proceduralOnly;
    Transform referenceFrame;
    void Dot(Vector3 p,Color a,Color b,float brightness,float radius,Motion type,float freedom=0,float group=0)
    {
        // Additional walk-through structures fill side views and newly uncovered depths.
        if(addingPassage){
            if(R()>.69f) return;
            Color pigment=Color.Lerp(a,b,R()*R());
            float sigma=radius*Range(.0075f,.0145f);
            grains.Add(new Grain{position=p,radius=-1,
                ink=new Vector4(pigment.r,pigment.g,pigment.b,brightness*Range(.51f,.95f)),
                behaviour=new Vector4((int)type,freedom,R(),group),
                ellipse=new Vector4(sigma,sigma,1,0)});
            return;
        }
        if(!proceduralOnly){
            if(R()>.155f) return;
            Vector3 local=referenceFrame.InverseTransformPoint(p);
            // Reserve the opening vista for its authored forms. Continue the habitat
            // beyond the frame so the traveller can reveal new sides of the world.
            if(local.z>0 && Mathf.Abs(local.x)<local.z*.99f && Mathf.Abs(local.y)<local.z*.57f) return;
            brightness*=.24f;
        }
        Color c=Color.Lerp(a,b,R()*R());
        float light=brightness*Range(.63f,1.12f);
        grains.Add(new Grain{position=p,radius=radius*Range(.72f,1.27f),
            ink=new Vector4(c.r,c.g,c.b,light),behaviour=new Vector4((int)type,freedom,R(),group)});
    }
    static float Floor(float x,float z) => -2.38f+.24f*S(x*.51f+z*.18f)+.22f*C(z*.46f)+.13f*S(x*.76f-z*.23f);
    void Soil(int n, Color c, Color b, Motion motion,float strength)
    {
        for(int i=0;i<n;i++){
            float z=Range(2,53),x=Signed()*(2+z*.96f);
            float furrow=.48f+.42f*S(x*1.7f+z*.61f+2*S(z*.3f));
            Dot(new Vector3(x,Floor(x,z)+Range(-.025f,.045f),z),c,b,strength*(.25f+furrow),.78f,motion);
        }
    }
    void GrassTuft(Vector3 foot,float scale,int blades,bool ears)
    {
        float group=Range(0,Tau);
        for(int j=0;j<blades;j++){
            var root=foot+new Vector3(Signed()*.46f,0,Signed()*.36f)*scale;
            root.y=Floor(root.x,root.z)-.015f;
            float h=scale*Range(.56f,1.22f),sweep=Range(-.62f,.37f)*h;
            float line=Range(.30f,.95f);
            int steps=ears?32:19;
            for(int i=0;i<steps;i++){
                float v=(i+R())/steps;
                var p=root+new Vector3(sweep*v*v,.98f*h*v,.14f*h*v*v);
                Dot(p,Olive,Straw,line,.96f,Motion.Blade,v*v,group);
            }
            if(!ears)continue;
            var tip=root+new Vector3(sweep,.98f*h,.14f*h);
            float dir=sweep>0 ? 1:-1;
            int awns=14;
            for(int k=0;k<awns;k++){
                float t=(k+.5f)/awns;
                var spine=tip+new Vector3(dir*.34f*t,.18f*S(t*2.7f),.035f*t)*h;
                float length=h*.17f*(.24f+.76f*S(t*3.12f));
                for(int i=0;i<7;i++){
                    float v=(i+R())/7;
                    var p=spine+new Vector3(dir*length*v,-length*v*v*.68f,.05f*length*Signed());
                    Dot(p,Straw,Pearl,line*1.16f,1.04f,Motion.Blade,.93f,group);
                }
                if(R()<.16f)Dot(spine,Straw,Pearl,.82f,1.20f,Motion.Seed,1,group);
            }
        }
    }
    void Meadow()
    {
        Soil(9600,Moss,Straw,Motion.Ground,.54f);
        for(int i=0;i<440;i++){
            float z=Range(3,48),x=Signed()*(z*.88f+.75f);
            var foot=new Vector3(x,Floor(x,z),z);
            float h=Range(.38f,1.42f)*(.87f+.18f*S(x+z));
            GrassTuft(foot,h,(int)Range(4,9),false);
        }
        for(int i=0;i<62;i++){
            float z=Range(5,35),side=i%2==0?1:-1;
            float x=side*Range(.23f,.96f)*z*.91f;
            GrassTuft(new Vector3(x,Floor(x,z),z),Range(1.25f,2.8f),3,true);
        }
        GrassTuft(new Vector3(4.65f,-2.7f,7.4f),4.45f,5,true);
        GrassTuft(new Vector3(-4.0f,-2.48f,7.3f),2.58f,4,true);
    }
    // Broken rings follow the cross-section of each tapered limb. Leaf masses
    // are attached to its actual endpoint, so they stay on branches during wind.
    void Limb(Vector3 a,Vector3 b,float r0,float r1,int count,Color col,float value,float bend,float group)
    {
        var axis=(b-a).normalized;
        var side=Vector3.Cross(axis,Mathf.Abs(axis.y)>.83f?Vector3.forward:Vector3.up).normalized;
        var cross=Vector3.Cross(axis,side);
        for(int j=0;j<count;j++){
            float h=R(),theta=Range(0,Tau);
            float radius=Mathf.Lerp(r0,r1,h)*(.96f+.06f*S(theta*7+group));
            var n=side*C(theta)+cross*S(theta);
            var p=Vector3.Lerp(a,b,h)+radius*n;
            float light=.35f+.69f*Mathf.Pow(Mathf.Abs(n.x*.81f-n.z*.43f),2)+.23f*S(11*theta+group);
            Dot(p,col,Pearl,value*light,.94f,Motion.Wood,bend*h,group);
        }
    }
    void Tree(Vector3 root,float h,float r,float light)
    {
        float group=Range(0,Tau), lean=Signed()*.12f*h;
        var mid=root+new Vector3(lean*.29f,h*.49f,0);
        var top=root+new Vector3(lean,h,.06f*h);
        Limb(root,mid,r,r*.68f,1150,Bark,light,0,group);
        Limb(mid,top,r*.68f,r*.24f,690,Bark,light,.04f,group);
        for(int j=0;j<10;j++){
            float v=Range(.40f,.89f),ang=Range(0,Tau);
            var baseP=Vector3.Lerp(root,top,v);
            var axis=new Vector3(C(ang),0,S(ang));
            float l=h*Range(.23f,.52f);
            var joint=baseP+axis*l*.56f+Vector3.up*(.16f*h);
            Limb(baseP,joint,r*.34f,.045f,142,Bark,light,.11f,group);
            for(int k=0;k<3;k++){
                var end=joint+axis*l*.45f+new Vector3(Signed()*.11f,Range(.035f,.19f),Signed()*.11f)*h;
                Limb(joint,end,.052f,.009f,59,Bark,light,.30f,group);
                for(int n=0;n<72;n++){
                    var local=new Vector3(Bell()*.083f,Bell()*.034f,Bell()*.072f)*h;
                    Dot(end+local,Moss,Straw,light*Range(.45f,1.08f),1.03f,Motion.Leaf,.88f,group);
                }
                if(R()<.48f)Dot(end,Straw,Moss,light,1.2f,Motion.Litter,1,group);
            }
        }
        for(int k=0;k<4;k++){
            float a=Range(0,Tau);
            Limb(root+Vector3.up*.23f,root+new Vector3(C(a)*r*3,-.1f,S(a)*r*3),r*.37f,.024f,85,Moss,light*.61f,0,group);
        }
    }
    void Forest()
    {
        Soil(11800,Moss,Bark,Motion.Ground,.52f);
        for(int j=0;j<12;j++){
            float z=6.6f+1.5f*j+1.35f*j*j/11;
            for(int side=-1;side<=1;side+=2){
                float x=side*(j==0?4.7f:Range(3.5f,8.9f)) + .85f*S(z*.17f);
                float pz=z+Range(-.75f,.85f);
                Tree(new Vector3(x,Floor(x,pz),pz),j==0?9.0f:Range(6,11),j==0?.52f:Range(.19f,.44f),j==0?.94f:Range(.42f,.76f));
            }
        }
        for(int i=0;i<75;i++){
            float z=Range(4,35),x=(i%2==0?1:-1)*Range(2.0f,9.6f);
            GrassTuft(new Vector3(x,Floor(x,z),z),Range(.30f,1.05f),5,false);
        }
    }
}
}
