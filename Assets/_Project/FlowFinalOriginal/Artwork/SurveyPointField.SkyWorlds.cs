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
                side*4.52f, 2.3f*C(j*2.48f)-.15f, 0);
            float radius=Range(3.5f,5.7f)*Mathf.Lerp(.84f,1.19f,spread);
            var rotation=Quaternion.Euler(Range(-18,18),Range(-22,22),Range(-39,39));
            Color heart=j%3==0?warmWhite:blueWhite;
            // Open tidal fans leave negative space between their arms. Uniform
            // arc samples avoid a singular concentration at the cluster centre.
            Color edge=j%2==0 ? RGB(0x78cefb) : RGB(0xbd93ff);
            for (int k=0;k<6410;k++)
            {
                float u=Signed(), a=j*2.40f+k%4*1.57f;
                float branch=a+u*(1.4f+.41f*S(a)), drift=.14f+.37f*u*u;
                float halo=k%5==0 ? 2.15f : 1;
                float cross=drift*halo*Bell();
                float x=1.31f*u+.14f*C(branch)+.25f*cross;
                float y=.33f*S(2.67f*u+.69f*j)+.73f*drift*C(branch)+.53f*cross;
                float depth=.61f*S(branch)+.43f*cross+.36f*Bell();
                Vector3 local=rotation*new Vector3(x,y,depth)*radius;
                float flare=Mathf.Pow(R(),8);
                SkyGrain(core+local,Color.Lerp(edge,heart,flare+.18f),
                    (.17f+.31f*(1-u*u)+.29f*flare)*Range(.46f,1),
                    Range(.0051f,.0103f)+.006f*flare,Motion.Star,a);
            }
            // Scattered bright members with fine diffraction rays amid the granular haze.
            for (int k=0;k<8;k++)
            {
                var pt=core+rotation*new Vector3(Bell()*radius,Bell()*radius*.7f,Bell()*radius*.75f);
                float size=Range(.075f,.17f);
                SkyGrain(pt,Pearl,.92f,size*.34f,Motion.Star,k);
                for (int i=0;i<38;i++)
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
