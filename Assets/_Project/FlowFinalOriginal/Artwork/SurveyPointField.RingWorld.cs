// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using ProjectionHabitats;
using UnityEngine;

internal sealed partial class SurveyPointField
{
    // A single fixed planet. The visitor crosses foreground dust as the orbital plane opens in perspective.
    internal static Vector4 RingGlobe(float spread) =>
        new Vector4(Mathf.Lerp(.3f,2.25f,spread),2.05f,46f,9.6f);

    static readonly Vector3 RingEast = new Vector3(.97437f,.22495f,0).normalized;
    static readonly Vector3 RingAway = new Vector3(-.22495f*.37f,.97437f*.37f,.92903f).normalized;
    internal static readonly Vector3 RingPole = Vector3.Cross(RingAway,RingEast).normalized;

    internal static Vector3 RingViewer(float courseZ)
    {
        float end=SurveyFlightPath.DistanceAt(Place.Cosmos,32f);
        float s=Mathf.InverseLerp(SurveyFlightPath.StartZ,end,courseZ);
        return new Vector3(Mathf.Lerp(-3f,1.8f,s)-1.35f*Mathf.Sin(s*Mathf.PI),
            -.50f+1.34f*s+.33f*Mathf.Sin(s*Mathf.PI),Mathf.Lerp(-3f,6.3f,s));
    }

    void RingSystemWorld(float spread)
    {
        var globe=RingGlobe(spread);
        Vector3 center=new Vector3(globe.x,globe.y,globe.z);
        Vector3 sun=new Vector3(-.72f,.56f,-.40f).normalized;
        OrbitalStars(64);
        RingPlanetCloudDeck(center,globe.w,sun);
        RingDustBelts(center,globe.w,spread);
        RingSatellite(center, -21.6f*RingEast + 5.7f*Vector3.up + 4.3f*Vector3.forward, .66f, sun);

        // A scarcely visible curved cloud of small particles gives the short orbital approach parallax.
        // Stars retain their own sparse distribution independently of this nearby dust.
        for(int i=0;i<11500;i++)
        {
            float z=Range(-4,66),a=Range(0,Tau),r=9.4f+10f*R();
            float x=-8.5f+.20f*z+r*C(a);
            float y=-4+.10f*z+1.9f*S(a)+.65f*Bell();
            float knot=.5f+.5f*S(z*.19f+a*1.8f);
            SkyGrain(new Vector3(x,y,z),Color.Lerp(Slate,Ice,R()*.67f),
                (.035f+.14f*knot)*Range(.13f,.74f),Range(.0045f,.011f),Motion.Nebula,a);
        }
    }

    void RingPlanetCloudDeck(Vector3 center,float radius,Vector3 sun)
    {
        Color dusk=RGB(0x786f79), pearl=RGB(0xe1d4bf), sandstone=RGB(0xc39d7e);
        Color arctic=RGB(0xc0c5ca);
        Vector3 referenceEye=(new Vector3(-1f,.5f,1f)-center).normalized;
        const int samples=119000;
        for(int i=0;i<samples;i++)
        {
            // Equal-area latitude strata retain both fine cloud belts and the thin projected limb.
            float latitude=2*(i+R())/samples-1;
            float longitude=Range(0,Tau);
            float azimuth=longitude+.12f*S(4.2f*latitude);
            Vector3 eq=RingEast*C(azimuth)+RingAway*S(azimuth);
            Vector3 n=latitude*RingPole+Mathf.Sqrt(1-latitude*latitude)*eq;
            float warp=.018f*S(3*longitude+9*latitude)+.008f*S(7*longitude-17*latitude);
            float lat=latitude+warp;
            float belt=.5f+.5f*C(27*lat+1.4f*S(11*lat));
            float hair=.5f+.5f*C(114*lat+.45f*S(4*longitude));
            float temperate=Mathf.SmoothStep(.04f,.95f,Mathf.Abs(lat));
            // A small curled cloud oval and two neighbouring jets travel with different latitudes.
            // Their pigment belongs to the atmosphere; the terminator is lit in world space.
            float ovalLat=(lat-.24f-.018f*S(longitude*2f))/.080f;
            float ovalDist=ovalLat*ovalLat+2f*(1-C(longitude-4.53f))/(.25f*.25f);
            float eye=Mathf.Exp(-1.7f*ovalDist);
            float collar=Mathf.Exp(-3.6f*Mathf.Pow(ovalDist-1f,2f));
            Color col=Color.Lerp(sandstone,pearl,.12f+.63f*belt);
            col=Color.Lerp(col,arctic,.36f*temperate+.12f*hair);
            col=Color.Lerp(col,dusk,.065f+.48f*eye);
            col=Color.Lerp(col,pearl,.35f*collar);
            float thin=(.74f+.22f*hair+.12f*S(53*lat))*(.83f+.24f*belt+.24f*collar-.21f*eye);
            SkyGrain(center+n*(radius+Range(-.008f,.009f)),col,thin*Range(.72f,1.08f),
                Range(.019f,.037f),Motion.PlanetAir,longitude,true);
        }
        // Thin sunlit atmosphere: light dust hugs the outer limb without an opaque halo.
        for(int i=0;i<18000;i++)
        {
            float a=Range(0,Tau),h=Signed(),d=Mathf.Sqrt(1-h*h);
            var n=new Vector3(d*C(a),h,d*S(a));
            float grazing=1-Mathf.Abs(Vector3.Dot(n,referenceEye));
            if(grazing<.63f)continue;
            float day=Mathf.Clamp01(Vector3.Dot(n,sun)+.10f);
            float light=.11f*Mathf.Pow(grazing,8)*(.14f+.86f*day);
            SkyGrain(center+n*(radius+.015f+.10f*R()*R()),Color.Lerp(arctic,pearl,day),
                light,Range(.019f,.041f),Motion.Ground,a,true);
        }
    }

    void RingDustBelts(Vector3 center,float radius,float spread)
    {
        Color shade=RGB(0x9a989c),lit=RGB(0xe2d8c7),copper=RGB(0xcfb5a4);
        const int rows=143, circle=880;
        float outEdge=Mathf.Lerp(1.99f,2.12f,spread);
        for(int lane=0;lane<rows;lane++)
        {
            float phase=R();
            for(int k=0;k<circle;k++)
            {
                // Every lane samples the entire orbit. Shadowing by the globe is evaluated
                // separately from view-dependent occultation in SurveyHabitatGrain.
                float u=(lane+R())/rows;
                float a=Tau*(k+phase+.68f*R())/circle;
                float radial=Mathf.Lerp(1.195f,outEdge,u);
                Vector3 rvec=(RingEast*C(a)+RingAway*S(a))*radial*radius;
                float main=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.04f,.24f,u));
                float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1,.94f,u));
                // The broad division, a thin outer gap and an icy rim stay
                // concentric with the globe during the oblique approach.
                float division=1-.97f*Mathf.Exp(-Mathf.Pow((u-.678f)/.029f,2));
                division*=1-.83f*Mathf.Exp(-Mathf.Pow((u-.887f)/.011f,2));
                float frost=Mathf.Exp(-Mathf.Pow((u-.921f)/.016f,2));
                float grooves=.73f+.18f*C(96*u+.7f*S(23*u))+.085f*C(243*u);
                float density=(.10f+.64f*main+.41f*frost)*edge*division*grooves;
                float thread=.5f+.5f*C(48*u+2*S(19*u));
                Color pigment=Color.Lerp(copper,lit,.18f+.61f*thread);
                // Shallow concentrations of fine ice follow a handful of neighbouring lanes.
                // These give the orbit a legible rhythm while keeping every lane continuous.
                float spiral=a-.72f*u+.10f*S(a*3+u*12);
                float strand=.5f+.5f*C(4*spiral+.52f*S(3*a));
                float patch=Mathf.Pow(strand,6);
                float braid=Mathf.Exp(-Mathf.Pow((u-.40f-.045f*S(2*spiral))/.090f,2))
                          +.62f*Mathf.Exp(-Mathf.Pow((u-.80f-.018f*S(3*spiral))/.047f,2));
                density*=.96f+.36f*patch*braid;
                pigment=Color.Lerp(Color.Lerp(shade,pigment,.85f+.15f*patch),Pearl,.74f*frost);
                var p=center+rvec+RingPole*Range(-.021f,.021f);
                SkyGrain(p,pigment,density*Range(.39f,.87f),
                    Range(.012f,.027f),Motion.OrbitGrain,a,true);
            }
        }
    }

    void RingSatellite(Vector3 planet,Vector3 moonOffset,float radius,Vector3 sun)
    {
        Color stone=RGB(0xa5abb0),silver=RGB(0xd5d2c9);
        // Only the in-plane components move. All grains share this displacement, so the
        // moon keeps its shape, size and sunward lighting as its centre follows an arc.
        float east=Vector3.Dot(moonOffset,RingEast);
        float tangent=Vector3.Dot(moonOffset,Vector3.Cross(RingPole,RingEast));
        Vector3 center=planet+moonOffset;
        for(int i=0;i<2650;i++)
        {
            float h=Signed(),a=Range(0,Tau),d=Mathf.Sqrt(1-h*h);
            Vector3 n=new Vector3(d*C(a),h,d*S(a));
            float day=Mathf.Clamp01(Vector3.Dot(n,sun));
            float mare=.5f+.5f*S(5*h+2*S(3*a));
            SkyGrain(center+n*radius,Color.Lerp(stone,silver,day*(.38f+.62f*mare)),
                (.055f+.39f*day)*Range(.60f,1f),Range(.011f,.023f),Motion.OrbitMoon,tangent,true,east);
        }
    }
}
}
