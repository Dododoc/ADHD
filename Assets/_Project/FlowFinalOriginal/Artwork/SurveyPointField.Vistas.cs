// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using ProjectionHabitats;
using UnityEngine;

internal sealed partial class SurveyPointField
{
    // Widen or narrow the authored landscape around the walk rather than around the world origin.
    void SetWidth(Place place,float spread)
    {
        float width=SurveyFlightPath.Width(spread);
        for(int i=0;i<grains.Count;i++)
        {
            Grain g=grains[i];
            float centre=SurveyFlightPath.At(place,g.position.z).x;
            g.position.x=centre+(g.position.x-centre)*width;
            grains[i]=g;
        }
    }

    // Ellipses in metres keep the particles' apparent size coupled to depth as the
    // viewer leans or passes. The normal shader also gives these points the habitat's motion.
    void Fleck(Vector3 p,Color colour,float light,Motion motion,float group=0,float flex=0,float size=1)
    {
        float rad=Range(.008f,.015f)*size;
        grains.Add(new Grain {position=p,radius=-1,
            ink=new Vector4(colour.r,colour.g,colour.b,light*Range(.68f,1)),
            behaviour=new Vector4((int)motion,flex,R(),group),ellipse=new Vector4(rad,rad,1,0)});
    }

    void Fibre(Vector3 a,Vector3 mid,Vector3 b,int n,Color colour,float light,Motion motion,float group,float flex=0)
    {
        for(int i=0;i<n;i++)
        {
            float t=(i+R())/n, u=1-t;
            Fleck(u*u*a+2*u*t*mid+t*t*b,colour,light,motion,group,flex*t);
        }
    }

}
}
