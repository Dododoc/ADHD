// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using ProjectionHabitats;
using UnityEngine;

internal sealed partial class SurveyPointField
{
    void SkyWorld(Place place, int variant, float spread)
    {
        if (place == Place.Sky)
        {
            LitCloudWorld(variant,spread);
            return;
        }
        if (variant == 1)
        {
            RingSystemWorld(spread);
            return;
        }
        float end = SurveyFlightPath.DistanceAt(place,32f);
        OrbitalStars(end);
        OpenClusters(end,spread);
    }

    // A physical radius gives close cloud droplets, orbital dust and distant suns
    // different apparent sizes. Background stars can shine beyond the soft local haze.
    void SkyGrain(Vector3 at, Color pigment, float emission, float sigma, Motion motion,
                  float group, bool distant = false, float flex = .35f)
    {
        grains.Add(new Grain {
            position = at, radius = distant ? 1f : -1f,
            ink = new Vector4(pigment.r, pigment.g, pigment.b, emission),
            ellipse = new Vector4(sigma, sigma, 1, 0),
            behaviour = new Vector4((int)motion, flex, R(), group)
        });
    }

    void OrbitalStars(float end)
    {
        for (int i = 0; i < 17000; i++)
        {
            var p = new Vector3(Range(-54, 54), Range(-33, 33), Range(-5, end + 85));
            float glint = Mathf.Pow(R(), 8);
            SkyGrain(p, Color.Lerp(Ice, Pearl, R()), .23f + .66f*glint,
                Range(.008f, .016f) + .041f*glint, Motion.Star, Range(0, Tau), true);
        }
    }

    void OpenClusters(float end, float spread)
    {
        Color blueWhite = RGB(0xb6c7dd), warmWhite = RGB(0xead8b8);
        for (int j = 0; ; j++)
        {
            float z = 13f + 10.8f*j;
            if (z > end+40) break;
            float side = j%2==0 ? -1f : 1f;
            Vector3 core = SurveyFlightPath.At(Place.Cosmos,z) + new Vector3(
                side*Range(3.25f,5.8f), 2.3f*C(j*2.48f)-.15f, 0);
            float radius=Range(1.85f,3.35f)*Mathf.Lerp(.75f,1.28f,spread);
            float tilt=Range(-1.2f,1.2f);
            var rotation=Quaternion.Euler(Range(-25,25),Range(-25,25),tilt*Mathf.Rad2Deg);
            Color heart=j%3==0?warmWhite:blueWhite;
            // A compact aggregate with tidal tails and an uneven, sparse outer halo.
            for (int k=0;k<11300;k++)
            {
                float a=Range(0,Tau), y=Signed(), d=Mathf.Sqrt(1-y*y);
                Vector3 dir=new Vector3(d*C(a),y,d*S(a));
                float dist=radius*Mathf.Min(2.2f, .43f*Mathf.Sqrt(R()/Mathf.Max(.031f,R())));
                Vector3 local = rotation*Vector3.Scale(dir*dist,new Vector3(1.12f,.84f,.98f));
                float shell=Mathf.Clamp01(dist/(radius*2.2f));
                float tail=local.x/radius;
                local.y+=.21f*tail*Mathf.Abs(tail)*radius;
                SkyGrain(core+local,Color.Lerp(heart,Slate,.12f+.66f*shell),
                    (.27f+.61f*(1-shell))*Range(.32f,1),Range(.009f,.023f),
                    Motion.Star,a);
            }
            // Scattered bright members with fine diffraction rays amid the granular haze.
            for (int k=0;k<8;k++)
            {
                var pt=core+rotation*new Vector3(Bell()*radius,Bell()*radius*.7f,Bell()*radius*.75f);
                float size=Range(.075f,.17f);
                SkyGrain(pt,Pearl,.92f,size*.34f,Motion.Star,k);
                for (int i=0;i<76;i++)
                {
                    float l=Signed(), arm=i%2==0 ? .68f : 2.25f;
                    Vector3 offset=new Vector3(C(arm)*l,S(arm)*l,0)*size;
                    SkyGrain(pt+offset,Pearl,(1-Mathf.Abs(l))*.36f,
                             .006f+.005f*(1-Mathf.Abs(l)),Motion.Star,k);
                }
            }
        }
    }
}
}
