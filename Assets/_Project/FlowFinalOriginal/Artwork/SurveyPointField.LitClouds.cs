// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using ProjectionHabitats;
using UnityEngine;

internal sealed partial class SurveyPointField
{
    internal static readonly Vector3 SurveyMoon=new Vector3(34,22,167);
    internal static readonly Vector3 SurveySun=new Vector3(28,27,186);
    // Moonlight passes three irregular clearings in the same banks. The exact
    // centre lines also locate the silver patches on the receiving cloud lips.
    static readonly Vector3[] MoonbeamEnds={
        new Vector3(-19,-6.2f,34), new Vector3(-6.5f,-4.5f,68), new Vector3(14,-3.4f,97)
    };

    static Vector3 SunbeamFoot(int ray,float spread)
    {
        float across=ray/7f;
        float x=Mathf.Lerp(-25f,11f+3f*spread,across)+1.4f*S(2.38f*ray);
        return new Vector3(x,-7.6f+2.1f*S(ray*1.8f),30+9*ray+8*S(1.32f*ray));
    }

    static float LightThroughBreaks(Vector3 p,Vector3 source,Vector3[] footprints)
    {
        float light=0;
        foreach (var foot in footprints)
        {
            float along=(source.z-p.z)/(source.z-foot.z);
            if(along<.16f || along>1.12f) continue;
            Vector3 axis=source+(foot-source)*along;
            float dx=(p.x-axis.x)/(1.2f+3.7f*along);
            float dy=(p.y-axis.y)/(1.6f+2.9f*along);
            float beam=Mathf.Clamp01(1-dx*dx-dy*dy);
            light=Mathf.Max(light,beam*beam*(3-2*beam));
        }
        return light;
    }

    // Each bank is a single volume, rooted to a condensation level. Large
    // updrafts feed smaller turrets. The gaps are actual gaps in world space.
    void LitCloudWorld(int variant,float spread)
    {
        bool night=variant==2;
        var source=night ? SurveyMoon : variant==1 ? SurveySun : new Vector3(-38,26,179);
        var beams=night ? MoonbeamEnds : new [] { SunbeamFoot(0,spread),SunbeamFoot(3,spread),SunbeamFoot(6,spread) };
        float end=SurveyFlightPath.DistanceAt(Place.Sky,32);
        for(int row=0;row*12<end+32;row++)
        {
            float z=8.5f+row*12;
            float tallSide=(row%2==0 ? 1f : -1f);
            if(variant==1 && row>=3 && row<=6) tallSide=-tallSide;
            for(int sign=-1;sign<=1;sign+=2)
            {
                bool tower=sign==tallSide;
                float depth=z+(tower ? 3.4f : -.8f)+Range(-1.4f,1.4f);
                float reach=Range(5.5f,6.6f)+.84f*spread;
                float x=sign*(reach+Range(.40f,1.75f));
                float lift=tower ? Range(6.15f,8.65f) : Range(2.8f,4.15f);
                float baseY=Range(-4.9f,-3.85f);
                if(variant==1)
                {
                    // The cloud behind a balloon can project over its basket
                    // long before the camera reaches the balloon itself.
                    // Shape the lower deck all along that line of sight.
                    for(int j=0;j<6;j++)
                    {
                        if(sign!=(j%2==0 ? -1 : 1)) continue;
                        float dz=depth-(12+j*14.5f);
                        float lane=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(7,14,Mathf.Abs(dz-5)));
                        if(lane<=0) continue;
                        baseY-=.68f*lane;
                        lift=Mathf.Lerp(lift,Mathf.Min(lift,2.65f),lane);
                        x+=sign*lane*1.15f;
                    }
                }
                var at=SurveyFlightPath.At(Place.Sky,depth)+new Vector3(x,baseY,0);
                Cumulus(at,reach,lift,sign,variant,source,beams,tower ? 27300 : 18200);
            }
            // A broken lower layer crosses under the flight path. Stagger it
            // in depth so its rounded backs can be seen between the towers.
            var low=SurveyFlightPath.At(Place.Sky,z+5.7f)+new Vector3(-tallSide*Range(.3f,2.9f),-5.75f,0);
            Cumulus(low,Range(5.7f,8.2f),Range(2.15f,3.25f),tallSide,variant,source,beams,17200);
            // Frame the clearing with higher banks. They favour different
            // sides on consecutive passes, leaving daylight over the path.
            if(row%3!=2)
            {
                float side=(row%3==0 ? 1f : -1f)*(night ? -1 : 1);
                float depth=z+(side>0 ? 6.5f : 3.1f);
                float offset=side*(variant==1 ? 12.25f : 10.9f);
                float y=side>0 ? 4.65f : 5.55f;
                var high=SurveyFlightPath.At(Place.Sky,depth)+new Vector3(offset,y,0);
                Cumulus(high,side>0 ? 6.3f : 8.3f,night ? 4.9f : 4.1f,
                    side,variant,source,beams,14600);
            }
        }
        if(night) MoonThroughClouds();
        else if(variant==1) SunThroughClouds(spread);
    }

    void Cumulus(Vector3 centre,float width,float height,float side,int variant,
        Vector3 source,Vector3[] beams,int budget)
    {
        // The four components encode a lobe centre and its radius. The broad
        // lobes are connected near the base; the smaller ones break the rim.
        var lobes=new Vector4[24];
        float peak=Range(-.11f,.48f);
        float phase=Range(0,Tau);
        float slope=Range(-.23f,.23f);
        float totalArea=0;
        for(int j=0;j<6;j++)
        {
            float u=(j-2.5f)*.28f+.045f*Signed();
            float v=Mathf.Clamp01(1-1.18f*Mathf.Abs(u-peak));
            float r=Range(.82f,1.16f)*(.86f+.72f*v);
            float x=u*5*side;
            float y=r*(.14f+.77f*v)+.15f*Signed();
            float z=Range(-.52f,.52f)+slope*x;
            int i=4*j;
            lobes[i]=new Vector4(x,y,z,r);
            lobes[i+1]=new Vector4(x+.44f*r*side,y+(.51f+.26f*v)*r,z-.28f*r,r*Range(.42f,.66f));
            lobes[i+2]=new Vector4(x-.56f*r*side,y+.43f*r,z-.53f*r,r*Range(.37f,.61f));
            lobes[i+3]=new Vector4(x+.16f*r*side,y-.31f*r,z-.87f*r,r*Range(.46f,.72f));
            for(int k=i;k<i+4;k++) totalArea+=lobes[k].w*lobes[k].w;
        }

        bool night=variant==2;
        Color shadow=RGB(night ? 0x43577c : variant==1 ? 0x536d91 : 0x587393);
        Color middle=RGB(night ? 0x9dbcdc : variant==1 ? 0xadc6df : 0xbad4df);
        Color silver=RGB(night ? 0xe3f4ff : variant==1 ? 0xffe5b9 : 0xfff4de);
        var scale=new Vector3(width/5f,height/3.08f,1.6f);
        var sun=(source-centre).normalized;
        // Scattering near the top broadens the nearly horizontal source.
        var key=(sun+Vector3.up*.69f).normalized;
        var ray=new Vector3(key.x/scale.x,key.y/scale.y,key.z/scale.z).normalized;
        for(int j=0;j<lobes.Length;j++)
        {
            var l=lobes[j];
            int count=Mathf.RoundToInt(budget*l.w*l.w/totalArea);
            for(int k=0;k<count;k++)
            {
                // Jittered equal-area samples prevent both bald patches and
                // noisy grain piles on the larger, sparsely sampled caps.
                // Full azimuth jitter avoids radial spokes on the near bank.
                float angle=phase+Tau*R();
                float nz=-1+1.51f*(k+R())/count;
                float ring=Mathf.Sqrt(1-nz*nz);
                var n=new Vector3(ring*C(angle),ring*S(angle),nz);
                var p=new Vector3(l.x,l.y,l.z)+n*l.w;
                if(p.y<-.62f) continue;

                // Remove buried surfaces and integrate the occlusion of the
                // light ray by neighbouring lobes. Soft shoulders avoid a
                // necklace of bright circles at the overlaps.
                float gap=1, transmission=1;
                for(int i=0;i<lobes.Length;i++)
                {
                    if(i==j) continue;
                    var b=lobes[i];
                    float dx=b.x-p.x,dy=b.y-p.y,dz=b.z-p.z;
                    float d=dx*dx+dy*dy+dz*dz-b.w*b.w;
                    if(d<0) { gap=-1; break; }
                    gap=Mathf.Min(gap,d/(.46f*b.w));
                    float h=dx*ray.x+dy*ray.y+dz*ray.z;
                    if(h>0)
                        transmission=Mathf.Min(transmission,.58f+(d-h*h)/(.82f*b.w*b.w+.08f*h*h));
                }
                if(gap<0) continue;
                transmission=Mathf.Clamp01(transmission);
                float bed=Mathf.Clamp01(.54f+.96f*p.y);
                float top=Mathf.Clamp01((p.y+.35f)*.35f);
                // Turbulence is a spatial field, never a fresh random sample
                // per frame. It wrinkles the common hull without tearing it.
                float a=p.x+.58f*p.z+phase, b0=p.y-.41f*p.z+phase;
                float rough=.25f*(Mathf.PerlinNoise(1.65f*a,1.65f*b0)-.5f)
                           +.082f*(Mathf.PerlinNoise(5.16f*a,5.16f*b0)-.5f);
                float fleck=Bell()*(.018f+.037f*(1-top));
                bool mist=k%5==0;
                if(mist) fleck*=2.6f;
                p+=n*((rough+fleck)*(.44f+.56f*gap));
                if(p.y<0) p.y*=.57f;
                var pos=centre+Vector3.Scale(p,scale);
                // Under non-uniform scaling the surface normal transforms by
                // the inverse transpose. Shade the actual, stretched dome.
                var normal=new Vector3(n.x/scale.x,n.y/scale.y,n.z/scale.z).normalized;
                float dot=Vector3.Dot(normal,key);
                float light=Mathf.Clamp01(.47f+.62f*dot);
                float edge=Mathf.Clamp01(1-Mathf.Abs(normal.z)*3.04f);
                float rim=edge*edge*Mathf.Clamp01(.34f+.79f*normal.y)*transmission;
                float beam=variant==0 ? 0 : LightThroughBreaks(pos,source,beams);
                float scatter=(.21f+.34f*top+.45f*light)*(.47f+.53f*transmission);
                var tone=Color.Lerp(shadow,middle,scatter);
                tone=Color.Lerp(tone,silver,.67f*scatter*scatter+rim+.19f*beam);
                float strength=bed*(.62f+.38f*gap)*(.102f+.42f*scatter+.52f*rim+.079f*beam);
                strength*=(night ? .81f : 1)*Range(.77f,1.14f);
                // Sparse, low-energy soft grains give the shaded interior
                // volume. The light-facing skin resolves into fine dots.
                float radius=mist ? Range(.033f,.056f) : Range(.0081f,.0133f);
                SkyMote(pos,tone,strength*(mist ? .112f : 1),radius,radius,0,Motion.Cloud,phase,.125f);
            }
        }
    }

    void SkyMote(Vector3 p,Color ink,float light,float sx,float sy,float a,Motion motion,float group,float flex=0)
    {
        grains.Add(new Grain {position=p,radius=0,ink=new Vector4(ink.r,ink.g,ink.b,light),
            ellipse=new Vector4(sx,sy,C(a),S(a)),behaviour=new Vector4((int)motion,flex,R(),group)});
    }

    // High ice forms ragged streamers. Three curls sit below and beside
    // the disc rather than a luminous stripe cutting through its centre.
    void CirrusAroundDisc(Vector3 disc, bool night)
    {
        Color silver=RGB(night ? 0xbfdbf4 : 0xffedcf);
        Color shadow=RGB(night ? 0x6e88af : 0xaea4a7);
        for(int layer=0;layer<3;layer++)
        {
            float side=layer==1 ? 1 : -1;
            float z0=(night ? 114f : 145f)+layer*5.5f;
            float width=(layer==2 ? 11 : 16)*(night ? .79f : 1);
            float x0=disc.x*z0/disc.z+side*width*(layer==1 ? .84f : 1.09f);
            float y0=disc.y*z0/disc.z+(layer==2 ? 4.1f : layer==0 ? -3.8f : -2.95f);
            int count=night ? 2800 : 3650;
            float phase=layer*2.4f;
            for(int i=0;i<count;i++)
            {
                float u=Signed(), fold=Bell(), taper=1-u*u;
                float billow=.55f+.34f*C(5*u+phase)+.17f*S(13*u-phase);
                float x=x0+u*width;
                float z=z0+1.12f*S(4*u+phase)+.57f*fold;
                float curl=1.05f*S(2.9f*u+phase)+.37f*S(8*u+phase);
                float y=y0+curl+fold*(.26f+1.4f*billow)+side*.85f*u;
                float rim=.19f+.81f*Mathf.Pow(.5f+.5f*C(8*fold+u*4+S(7*u)),2);
                float sigma=Range(.038f,.073f);
                float energy=(.064f+.089f*billow)*taper*rim*(night ? .69f : 1);
                float flex=night ? -2 : -1;
                SkyMote(new Vector3(x,y,z),Color.Lerp(shadow,silver,rim),energy,
                    1.74f*sigma,.69f*sigma,.21f*C(3*u+phase),Motion.Cloud,phase+.23f*u,
                    rim>.54f ? flex-2 : flex);
            }
        }
    }

    void SunThroughClouds(float spread)
    {
        // All shafts subtend one sun. A wide, staggered spread of endpoints makes
        // them fan out in perspective throughout the forward passage.
        var sun=SurveySun;
        const float radius=3.70f;
        var ivory=RGB(0xffeed4); var honey=RGB(0xf8ce92);
        for(int i=0;i<14400;i++)
        {
            bool corona=i>=10000;
            float a=Range(0,Tau),u=R();
            float r=corona ? 1f+.62f*u*u : Mathf.Sqrt(u);
            float limb=Mathf.Sqrt(Mathf.Max(0,1-r*r));
            Vector3 shell=sun+radius*new Vector3(r*C(a),r*S(a),-limb);
            float sigma=corona ? Range(.054f,.109f) : Range(.039f,.073f);
            float texture=.92f+.08f*S(14f*r*C(a)+1.5f*S(11f*r*S(a)));
            float light=corona ? .026f*(1-u)*(1-u) : (.28f+.47f*limb)*texture*Range(.75f,1.1f);
            SkyMote(shell,Color.Lerp(honey,ivory,limb),light,sigma,sigma,0,Motion.Ground,sun.y,-1);
        }

        CirrusAroundDisc(sun,false);

        for(int ray=0;ray<8;ray++)
        {
            int first=grains.Count;
            float across=ray/7f;
            float phase=.39f+across*5.1f;
            var foot=SunbeamFoot(ray,spread);
            var axis=foot-sun;
            float strength=ray==3 ? 1.08f : .54f+.30f*C(2.3f*ray-.5f);
            for(int i=0;i<5400;i++)
            {
                float along=R(),width=.27f+2.1f*along;
                float scatter=Bell();
                var p=sun+along*axis+new Vector3(width*scatter,.28f*width*Bell(),2.8f*along*Bell());
                // Motes show most strongly in wisps caught between banks. The
                // spatial variation lives in the air, so the light isn't striped.
                float fog=.5f+.5f*S(.52f*p.y+.073f*p.z+1.1f*S(.19f*p.x+.04f*p.z));
                float density=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.045f,.27f,along))
                    *(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.72f,1,along)));
                float sigma=Range(.030f,.079f);
                float intensity=(.03f+.11f*R()*R())*(.38f+.62f*fog)*density*strength;
                SkyMote(p,Color.Lerp(honey,ivory,.22f+.64f*(1-along)),intensity,
                    sigma,sigma*.69f,.45f+.5f*across,Motion.Shaft,phase,-1f-along);
            }
            MarkReach(first,ray==3 ? ReachLayer.Connected : ReachLayer.Branch);
        }
    }

    void MoonThroughClouds()
    {
        // A single distant moon stays in the same sector of sky as the banks pass
        // the camera. Its gradated terminator and maria are inked in fine grains.
        var centre=SurveyMoon;
        const float radius=6.45f;
        var ivory=RGB(0xe6dfc9); var slate=RGB(0x929cab);
        Vector3 sun=new Vector3(-.88f,.26f,-.35f).normalized;
        for(int i=0;i<17200;i++)
        {
            float a=Range(0,Tau),h=Signed(),r=Mathf.Sqrt(1-h*h);
            Vector3 n=new Vector3(r*C(a),h,r*S(a));
            if(n.z>.20f)continue;
            float day=Mathf.Max(0,Vector3.Dot(n,sun));
            float maria=.77f+.18f*S(10*n.x+5*n.y+1.7f*C(12*n.y))+.08f*C(18*n.y-5*n.x);
            float level=.012f+.61f*Mathf.Pow(day,.68f)*maria;
            float size=Range(.030f,.068f);
            SkyMote(centre+radius*n,Color.Lerp(slate,ivory,day*.86f),level,size,size,0,Motion.Ground,centre.y,-2);
        }
        CirrusAroundDisc(centre,true);
        var pearl=RGB(0xdce4ed); var dusk=RGB(0x929fb7);
        for(int beam=0;beam<MoonbeamEnds.Length;beam++)
        {
            // Sparse veils below breaks in the high cloud. Some lit vapour is
            // nearer the viewer than the moon, with a gradual return to darkness.
            int first=grains.Count;
            Vector3 span=MoonbeamEnds[beam]-centre;
            float group=.46f+.59f*beam;
            for(int i=0;i<6300;i++)
            {
                float along=Range(.09f,.98f), edge=Bell();
                Vector3 p=centre+span*along;
                p.x+=edge*(.36f+1.72f*along);
                p.y+=(1.42f*Bell()-.29f*edge)*(.48f+along);
                p.z+=2.7f*along*Bell();
                float layer=.5f+.5f*C(.39f*p.y+.054f*p.z+.57f*S(.22f*p.x+.035f*p.z));
                float taper=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.09f,.98f,along));
                float intensity=(.022f+.085f*R()*R())*taper*(.18f+.82f*layer)*(beam==1 ? 1.48f : 1f);
                float sigma=Range(.035f,.078f);
                SkyMote(p,Color.Lerp(dusk,pearl,.38f+.52f*layer),intensity,
                    sigma,sigma*.71f,.58f,Motion.Shaft,group,-3f-along);
            }
            MarkReach(first,beam==1 ? ReachLayer.Connected : ReachLayer.Branch);
        }
    }
}
}
