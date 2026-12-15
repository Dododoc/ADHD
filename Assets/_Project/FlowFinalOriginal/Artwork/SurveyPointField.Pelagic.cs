namespace FlowFinalOriginal
{
using ProjectionHabitats;
using UnityEngine;

internal sealed partial class SurveyPointField
{
    static float SeaBed(float x,float z)
    {
        float bank=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.45f,6.9f,Mathf.Abs(x)));
        float fold=S(.46f*x+.24f*z+1.44f*S(.16f*x-.13f*z));
        return -3.02f+.24f*fold+.23f*C(.17f*z-.5f*x)+bank*(.38f+.41f*S(.55f*x+.3f*z));
    }

    void PelagicJourney(int variant,float spread)
    {
        if(variant>1) return;
        ReefLife(variant,spread);
        TideLife(variant);
        bool reef=variant==1;
        float opening=Mathf.Lerp(.74f,1.31f,spread);
        Color aqua=reef ? RGB(0x79d9c7) : RGB(0x7fbccd);
        Color silver=RGB(0xcfe6ed);
        // Wind-driven contours at the *same* water surface. Crests are
        // distributed in world metres; crossing one reveals the trough behind it.
        for(int i=0;i<112;i++)
        {
            float z0=-1.7f+i*.9f+Range(-.2f,.2f);
            float x0=Signed()*4.8f, width=Range(4.8f,13.5f), phase=Range(0,Tau);
            for(int j=0;j<286;j++)
            {
                float u=Signed(),x=x0+u*width;
                float z=z0+.44f*S(.64f*x+.51f*z0)+.30f*S(.33f*x-.22f*z0)
                    +.19f*u*C(phase)+Bell()*(j%4==0?.43f:.043f);
                float crest=(1-u*u)*(.55f+.43f*C(1.14f*x+.22f*z0+phase));
                VistaDot(new Vector3(x,3.91f+.018f*Bell(),z),Color.Lerp(aqua,silver,crest),
                    (.16f+.66f*crest)*(reef?.76f:1),Range(.68f,1.08f),31,5,phase);
            }
        }
        // Broken ripples of sand continue under the camera for the whole dive.
        // The ridge coordinate bends across and along the seabed independently.
        for(int i=0;i<415;i++)
        {
            float z0=-3+i*.246f, x0=Signed()*4.65f;
            float phase=Range(0,Tau),width=Range(1.2f,5.9f);
            for(int j=0;j<92;j++)
            {
                float u=Signed(), x=x0+width*u;
                float z=z0+.31f*S(.74f*x+.38f*z0)+.64f*S(.27f*x-.18f*z0)
                      +.12f*S(x*1.5f+z0*.56f)+Bell()*(j%3==0?.11f:.023f);
                float y=reef ? ReefDepth(x,z,opening) : SeaBed(x,z);
                Vector3 p=SurveyFlightPath.At(Place.Sea,z)+new Vector3(x,y+.018f*Bell(),0);
                float warmth=.5f+.5f*S(.81f*x+.32f*z);
                float light=(.17f+.49f*(1-u*u))*(.69f+.3f*C(phase+5*u));
                VistaDot(p,Color.Lerp(aqua,silver,warmth),light,Range(.69f,1.12f),31,6,phase);
            }
        }
        // A bait ball opens into a moving arch. Each small fish banks as a
        // unit; from outside the shoal only the flash of its flank is visible.
        for(int i=0;i<5;i++)
        {
            float station=15f+i*14.8f;
            int side=i%2==0 ? 1 : -1;
            int count=reef ? 40 : 64;
            for(int j=0;j<count;j++)
            {
                float a=Range(-1.92f,2.3f),r=1+.19f*Bell();
                float x=side*(3.2f-2.82f*r*C(a)), y=.45f+1.48f*r*S(a);
                float z=station+1.52f*Bell()+a*1.35f;
                Vector3 centre=SurveyFlightPath.At(Place.Sea,z)+new Vector3(x,y,0);
                float length=Range(.16f,.38f),phase=a+.47f*i+.09f*Bell();
                for(int k=0;k<37;k++)
                {
                    float u=Signed(),w=.098f*(1-u*u)*Signed();
                    if(k>28) {u=-.8f-.45f*R();w=.34f*(u+.8f)*Signed();}
                    var local=new Vector2(.5f*u*length,w*length);
                    VistaDot(centre,Color.Lerp(aqua,silver,R()),Range(.26f,.65f),
                        .77f,31,8,side*(4f+phase),local);
                }
            }
        }
        // Fine luminous plankton convects between the larger forms.
        for(int i=0;i<6100;i++)
        {
            float z=Range(-3,100),x=Signed()*6.3f;
            var p=SurveyFlightPath.At(Place.Sea,z)+new Vector3(x,Range(-2.4f,3.22f),0);
            VistaDot(p,i%9==0?Pearl:aqua,Range(.10f,.38f),Range(.61f,1.12f),31,7,Range(0,Tau));
        }
    }
}
}
