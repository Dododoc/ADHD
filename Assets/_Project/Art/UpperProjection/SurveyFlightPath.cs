using ProjectionHabitats;
using UnityEngine;

// Distances are shared by the travelling lens and the stationary groups along its route.
internal static class SurveyFlightPath
{
    internal const float VistaTime = 20.5f;
    internal const float StartZ = -2.65f;

    internal static float Pace(Place place)
    {
        return place switch {
            Place.Marsh => 3.85f, Place.Forest => 4.2f, Place.Sea => 4.35f,
            Place.Sky => 4.55f, Place.Cosmos => 6.65f, _ => 4.8f
        };
    }

    // Integral of a smoothstep. Velocity and acceleration agree at the ends.
    static float RampDistance(float time, float duration)
    {
        float u = Mathf.Clamp01(time / duration);
        return duration * u*u*u * (1f-.5f*u) + Mathf.Max(0,time-duration);
    }

    internal static float DistanceAt(Place place, float age)
    {
        float t = Mathf.Max(0,age);
        float cruise = RampDistance(t-3.2f,4.8f) - RampDistance(t-18.9f,5.2f);
        return StartZ + 1.7f*(1f-Mathf.Exp(-.27f*t)) + Pace(place)*cruise;
    }

    internal static float Width(float spread) => Mathf.Lerp(.95f,1.08f,spread);

    internal static Vector4 LateralCurve(Place place) => place switch
    {
        Place.Marsh => new Vector4(1.12f,.094f,.36f,.205f),
        Place.Forest => new Vector4(2.25f,.103f,-.65f,.175f),
        Place.Sea => new Vector4(1.48f,.092f,0f,0f),
        Place.Sky => new Vector4(1.8f,.080f,.5f,.15f),
        Place.Cosmos => new Vector4(2.3f,.060f,0f,0f),
        _ => new Vector4(2.48f,.097f,-.67f,.172f)
    };

    // The path bends around objects. Its height follows the meadow, water, cloud
    // and cave independently. Long companion screenings settle into the final vista.
    internal static Vector3 At(Place place, float z)
    {
        float d = z-StartZ;
        Vector4 curve=LateralCurve(place);
        float x=curve.x*Mathf.Sin(curve.y*d)+curve.z*Mathf.Sin(curve.w*d);
        float y;
        switch(place) {
            case Place.Marsh:
                y=-.32f+.29f*Mathf.Sin(.128f*d); break;
            case Place.Forest:
                y=.23f*Mathf.Sin(.135f*d); break;
            case Place.Sea:
                y=-1.10f+.99f*Mathf.Cos(.123f*d)+.35f*Mathf.Sin(.204f*d); break;
            case Place.Sky:
                y=1.58f*Mathf.Sin(.128f*d)-.53f*Mathf.Sin(.215f*d); break;
            case Place.Cosmos:
                y=.87f*Mathf.Sin(.078f*d); break;
            default:
                y=.50f*Mathf.Sin(.152f*d); break;
        }
        return new Vector3(x,y,z);
    }

    internal static Quaternion Look(Place place, float z)
    {
        Vector3 tangent=At(place,z+3.5f)-At(place,z);
        float yaw=Mathf.Clamp(Mathf.Atan2(tangent.x,3.5f)*Mathf.Rad2Deg*.59f,-8,8);
        float pitch=Mathf.Clamp(Mathf.Atan2(tangent.y,3.5f)*Mathf.Rad2Deg*.53f,-5,5);
        return Quaternion.Euler(-pitch,yaw,0);
    }
}
