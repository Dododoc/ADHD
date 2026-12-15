// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System.Collections.Generic;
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

    // Extract clouds with different grain scales from the existing volumetric brushwork.
    // Position holds normalised coordinates on the patch and the grain's own depth.
    List<Grain>[] CloudStamps()
    {
        var stamps = new[] { new List<Grain>(), new List<Grain>(), new List<Grain>() };
        var asset = Resources.Load<TextAsset>("SurveyVolumesSky");
        if (!asset || !referenceFrame) return stamps;
        PopulateVolumes(asset, referenceFrame);
        var toLocal = referenceFrame.worldToLocalMatrix;
        var centres = new[] { new Vector2(.18f,.16f), new Vector2(.82f,.34f), new Vector2(.27f,.74f) };
        var extents = new[] { new Vector2(.31f,.17f), new Vector2(.27f,.16f), new Vector2(.22f,.145f) };
        foreach (var original in grains)
        {
            Vector3 p = toLocal.MultiplyPoint3x4(original.position);
            if (p.z<.1f) continue;
            Vector2 uv = new Vector2(.5f+p.x/(1.851f*p.z), .5f+p.y/(1.04113f*p.z));
            // The photographed volume ends at the original framing. When it becomes a
            // freestanding bank, taper those cropped sides like detached wisps.
            float border=Mathf.Min(Mathf.Min(uv.x,1-uv.x),Mathf.Min(uv.y,1-uv.y));
            float fray=.008f*S(53*uv.y+2*S(31*uv.x));
            float borderFade=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.016f,.116f,border+fray));
            for (int i=0; i<stamps.Length; i++)
            {
                Vector2 delta = uv-centres[i];
                float x=delta.x/extents[i].x, y=delta.y/extents[i].y;
                float edge = x*x+y*y;
                if (edge>=1) continue;
                Grain g=original;
                g.position = new Vector3(x,y,p.z);
                g.ink.w *= borderFade*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.48f,1,edge)));
                stamps[i].Add(g);
            }
        }
        grains.Clear();
        return stamps;
    }

    void LitCloudWorld(int variant, float spread)
    {
        bool night = variant==2;
        var stamps=CloudStamps();
        float end=SurveyFlightPath.DistanceAt(Place.Sky,32);
        var lightEnds=night ? MoonbeamEnds : new [] { SunbeamFoot(0,spread),SunbeamFoot(3,spread),SunbeamFoot(6,spread) };
        // Banks approach at different angles, above and below the lens. Each has an
        // actual near and far rim. They keep moving past the eye throughout the walk.
        for(int k=0; k<8; k++)
        {
            float z=8.6f + 14.8f*k + (k==0 ? 0 : Range(-2.5f,2.5f));
            float side=k%2==0 ? -1f : 1f;
            float x=side*(Mathf.Lerp(4.8f,8.6f,spread) + 1.4f*S(k*1.27f));
            float y=night ? 4.45f+.83f*S(k*1.43f) : -3.04f+.71f*C(.97f*k);
            var c=SurveyFlightPath.At(Place.Sky,z)+new Vector3(x,y,0);
            CloudBank(stamps[k%2], c, side*(10.1f+1.7f*C(k*.84f)),
                night ? -2.58f : 2.23f, 4.8f, side*.25f + .12f*S(k), k+.4f, night, true,lightEnds);

            float secondZ=z+Range(5,10);
            c=SurveyFlightPath.At(Place.Sky,secondZ)+new Vector3(-x*1.21f,night?-3.2f:5.15f,0);
            CloudBank(stamps[night ? k%2 : 2],c,-side*(night?12.9f:14.7f),
                night?1.83f:1.88f, 5.4f,-side*.19f+.13f*S(k*2.3f), k+3.65f, night, false,lightEnds);
        }
        CloudSeaHorizon(night,spread,end,lightEnds);
        if (night) MoonThroughClouds();
        else SunThroughClouds(spread);
    }

    // The authored grain width and tangent are transformed along with the relief.
    // Highlights stay on the edges of individual fibres, and a bank never acquires a solid fill.
    void CloudBank(List<Grain> stamp, Vector3 c, float span, float rise, float depth,
                   float yaw, float phase, bool night, bool main,Vector3[] lightEnds)
    {
        if (stamp.Count==0) return;
        int limit=main ? 14900 : 7300;
        float near=phase<1 ? 1.1f : 1;
        int samples=Mathf.Min(stamp.Count,Mathf.RoundToInt(limit*near));
        float step=stamp.Count/(float)samples, cs=C(yaw), sn=S(yaw);
        var warm=RGB(0xffdbac); var moon=RGB(0xdedcef);
        var cool=night ? RGB(0x69798b) : RGB(0x9ba4ae);
        for (int j=0;j<samples;j++)
        {
            Grain g=stamp[Mathf.Min(stamp.Count-1,(int)((j+R())*step))];
            float x=g.position.x,y=g.position.y,z=g.position.z;
            float relief=(z-17f)/10f;
            float v=depth*(relief/(1+Mathf.Abs(relief))+.36f*x*x+.13f*S(4*x+phase));
            float w=x*span;
            float seam=.26f*S(4*x+phase)+.13f*S(7.5f*x+phase*1.7f);
            g.position=c+new Vector3(cs*w+sn*v, rise*(y+seam)+.24f*x*x, -sn*w+cs*v);
            float luminosity=Mathf.Max(g.ink.x,Mathf.Max(g.ink.y,g.ink.z));
            float facing=night ? .48f+.35f*C(2.65f*x+phase)+.13f*y
                               : .55f+.34f*C(2.26f*x-.80f*y+phase);
            facing=Mathf.Clamp01(facing);
            float rim=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.70f,luminosity));
            Color pigment=Color.Lerp(cool,night?moon:warm,.22f+.72f*rim*facing);
            float level=night ? Mathf.Lerp(.61f,1.23f,rim)*(.66f+.48f*facing)
                              : (main ? .94f : .84f)+.38f*rim*facing;
            pigment*=Mathf.Min(1.05f,Mathf.Pow(luminosity,night?.84f:.89f)*level);
            float reflection=LightThroughBreaks(g.position,night?SurveyMoon:SurveySun,lightEnds)*rim;
            pigment=Color.Lerp(pigment,night?moon:warm,(night?.21f:.07f)*reflection);
            g.ink=new Vector4(pigment.r,pigment.g,pigment.b,g.ink.w*(main ? 1.02f : .92f)*(1+.31f*reflection));
            float sx=span/(.53f*z),sy=rise/(.17f*z);
            var axis=new Vector2(g.ellipse.z*sx,g.ellipse.w*sy);
            var normal=new Vector2(-g.ellipse.w*sx,g.ellipse.z*sy);
            float len=Mathf.Max(.001f,axis.magnitude);
            float cap=Mathf.Lerp(.138f,.038f,rim);
            g.ellipse=new Vector4(Mathf.Min(cap,g.ellipse.x*len),
                Mathf.Min(cap,g.ellipse.y*normal.magnitude),axis.x/len,axis.y/len);
            g.radius=0;
            // A continuous phase per bank lets its wisps billow together.
            g.behaviour.x=(int)Motion.Cloud;
            g.behaviour.y=(night ? -2f : -1f) - (reflection>.11f ? 2f : 0);
            g.behaviour.w=phase+.32f*x+.18f*y;
            grains.Add(g);
        }
    }

    void SkyMote(Vector3 p,Color ink,float light,float sx,float sy,float a,Motion motion,float group,float flex=0)
    {
        grains.Add(new Grain {position=p,radius=0,ink=new Vector4(ink.r,ink.g,ink.b,light),
            ellipse=new Vector4(sx,sy,C(a),S(a)),behaviour=new Vector4((int)motion,flex,R(),group)});
    }

    // Fine stratus trails and their broken upper lip join otherwise separate nearby
    // volumes. Variable folds in a 3D sheet keep the horizon from becoming flat stripes.
    void CloudSeaHorizon(bool night,float spread,float end,Vector3[] lightEnds)
    {
        var silver=night ? RGB(0x939cae) : RGB(0xd9c9b4);
        var blue=night ? RGB(0x677583) : RGB(0x959ea6);
        for(int i=0;i<48500;i++)
        {
            float z=Range(3,end+62);
            float x=Signed()*Range(9,48);
            float wave=.32f*S(x*.43f+z*.13f)+.16f*S(x*.71f-z*.33f)+.09f*C(x*1.13f+z*.77f);
            float crest=.5f+.5f*S(z*.43f+1.5f*S(x*.13f)+wave);
            float y= -3.6f+Mathf.Lerp(-.65f,.65f,spread)+.72f*C(z*.21f+x*.13f)+.74f*crest+wave;
            if(night) y-=.68f+.39f*C(x*.21f);
            float grain=R(),light=.064f+.27f*Mathf.Pow(crest,3)*grain;
            var col=Color.Lerp(blue,silver,crest*grain);
            float reflection=crest*LightThroughBreaks(new Vector3(x,y,z),night?SurveyMoon:SurveySun,lightEnds);
            light*=1+(night?.95f:.32f)*reflection;
            SkyMote(new Vector3(x,y+.26f*Bell(),z),col,light,Range(.012f,.020f),Range(.009f,.017f),
                wave*.13f,Motion.Cloud,z*.021f,(night ? -2f : -1f) - (reflection>.18f ? 2f : 0));
        }
    }

    void SunThroughClouds(float spread)
    {
        // All shafts subtend one sun. A wide, staggered spread of endpoints makes
        // them fan out in perspective throughout the forward passage.
        var sun=SurveySun;
        const float radius=3.70f;
        var ivory=RGB(0xffe9c5); var honey=RGB(0xf4ba79); var amber=RGB(0xdc9c5e);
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

        // Thin cirrus immediately in front of the low sun, with silver-gold
        // illuminated upper hems; tapered ends avoid a straight horizon stripe.
        for(int layer=0;layer<2;layer++)
        {
            for(int i=0;i<6200;i++)
            {
                float u=Signed(),fold=Bell();
                float x=20.8f+u*24+7*layer;
                float z=151+6*layer+S(4*u)+.7f*fold;
                float y=sun.y*z/sun.z-2.4f+1.9f*layer+.55f*S(7*u+layer)+.64f*S(3*u-.5f*layer)
                         +fold*(.5f+.3f*C(6*u));
                float rim=.19f+.81f*Mathf.Pow(.5f+.5f*C(9*fold+u*4+S(7*u)),2);
                float sigma=Range(.039f,.078f);
                SkyMote(new Vector3(x,y,z),Color.Lerp(amber,ivory,rim),.18f*(1-u*u)*rim,
                    2.1f*sigma,.53f*sigma,.035f*C(3*u),Motion.Cloud,.7f+layer+.23f*u,rim>.45f ? -3 : -1);
            }
        }

        for(int ray=0;ray<8;ray++)
        {
            int first=grains.Count;
            float across=ray/7f;
            float phase=.39f+across*5.1f;
            var foot=SunbeamFoot(ray,spread);
            var axis=foot-sun;
            float strength=ray==3 ? 1.42f : .66f+.34f*C(2.3f*ray-.5f);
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
        // Thin, advected filaments cross the moon's lower edge and extend into
        // surrounding darkness, revealing the intervening cloud layer in parallax.
        for(int i=0;i<8900;i++)
        {
            float u=Signed(),v=Bell();
            float x=22+u*13, y=12.5f-.96f*u+.71f*S(4*u+.5f)+v*(.62f+.29f*C(3*u));
            float z=101+1.65f*S(u*3.1f)+.49f*Bell();
            float striation=.5f+.5f*C(13*v+u*4+.66f*S(9*u));
            float sigma=Range(.030f,.068f);
            SkyMote(new Vector3(x,y,z),slate,.19f*(1-u*u)*striation,
                1.8f*sigma,.62f*sigma,-.06f,Motion.Cloud,.46f+.26f*u,striation>.57f ? -4 : -2);
        }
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
