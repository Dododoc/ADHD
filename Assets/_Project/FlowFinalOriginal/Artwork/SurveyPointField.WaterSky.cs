// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using UnityEngine;

internal sealed partial class SurveyPointField
{
    static float Bed(float x,float z) => Floor(x,z)-.14f*z+.29f*S(.7f*x+.27f*z);
    void Kelp(Vector3 root,float h,int strands)
    {
        float phase=Range(0,Tau),sign=Signed();
        for(int j=0;j<strands;j++){
            float offset=Signed()*h*.17f,salt=Range(0,Tau);
            for(int i=0;i<140;i++){
                float v=R();
                var p=root+new Vector3(offset*v+.13f*h*S(v*7+salt)*v+sign*.21f*h*v*v,
                    h*v,.12f*h*S(4*v+phase)*v);
                p.x+=.04f*h*S(v*3.13f)*Signed();
                Dot(p,Teal,Ice,.60f,.94f,Motion.Kelp,v*v,phase);
            }
        }
    }
    void Fan(Vector3 baseP,float h,float angle,int depth,Color color,float phase)
    {
        var axis=new Vector3(S(angle),C(angle),.21f*S(phase+angle)*.9f);
        Vector3 end=baseP+axis*h;
        for(int i=0;i<15+depth*5;i++){
            float v=R();
            var p=Vector3.Lerp(baseP,end,v)+new Vector3(.035f*Signed(),.017f*Signed(),.021f*Signed())*(1+depth*.2f);
            Dot(p,color,Pearl,.78f,1,Motion.Coral,.22f*v,phase);
        }
        if(depth==0)return;
        Fan(end,h*Range(.62f,.80f),angle+Range(.19f,.55f),depth-1,color,phase+.19f);
        Fan(end,h*Range(.58f,.82f),angle-Range(.15f,.59f),depth-1,color,phase+.17f);
    }
    void Jellyfish(Vector3 centre,float size)
    {
        float group=Range(0,Tau);
        for(int i=0;i<520;i++){
            float a=Range(0,Tau),lat=Range(.04f,1.60f),r=size*S(lat);
            var p=centre+new Vector3(C(a)*r,.64f*size*C(lat),.66f*S(a)*r);
            Dot(p,Ice,Pearl,.65f,1,Motion.Jelly,.2f,group);
        }
        for(int j=0;j<14;j++){
            float a=Tau*j/14, l=size*Range(1.6f,3.3f);
            for(int i=0;i<38;i++){
                float v=(i+R())/38;
                var p=centre+new Vector3(size*C(a)*(1-.42f*v)+size*.61f*v*v+.16f*size*S(8*v+a)*v,
                                          -l*v,size*.56f*S(a));
                Dot(p,Teal,Pearl,.58f,.87f,Motion.Jelly,v,group);
            }
        }
    }
    void Ocean()
    {
        // Short crests at multiple depths overlap overhead, leaving open water underneath.
        for(int j=0;j<62;j++){
            float z0=Range(4,49),phase=Range(0,Tau);
            for(int i=0;i<480;i++){
                float x=Signed()*z0*.99f,z=z0+Signed()*.5f+.55f*S(x*.69f+phase);
                float y=1.18f+.29f*z + .30f*S(x*.65f+z*.45f)+.18f*C(x*1.34f-z*.30f);
                float l=.34f+.68f*Mathf.Exp(-.36f*Mathf.Abs(x-z*.11f));
                Dot(new Vector3(x,y,z),Teal,Pearl,l,.93f,Motion.Surface,1,phase);
            }
        }
        for(int i=0;i<13500;i++){
            float z=Range(3,50),x=Signed()*z;
            float line=.31f+.60f*Mathf.Pow(.5f+.5f*S(x*1.2f+z*.7f),3);
            Dot(new Vector3(x,Bed(x,z)+Signed()*.07f,z),Teal,Ice,line,.84f,Motion.Ground);
        }
        for(int i=0;i<58;i++){
            float z=Range(5,35),x=(i%2==0?1:-1)*Range(.36f,.98f)*z;
            var p=new Vector3(x,Bed(x,z),z);
            Kelp(p,Range(1.0f,3.4f),3);
            if(i%4==0)Fan(p,Range(.38f,.85f),Signed()*.20f,4,i%3==0?Rose:Teal,Range(0,Tau));
        }
        Kelp(new Vector3(-4.2f,-3.55f,7.7f),4.1f,6);
        Fan(new Vector3(4.5f,-3.13f,8f),.92f,-.1f,6,Rose,2.4f);
        Jellyfish(Anchor(.35f,.26f,13),.46f);
        for(int j=0;j<7;j++){
            float z=Range(14,24);var centre=Anchor(Range(-.69f,-.13f),Range(-.12f,.23f),z);
            for(int i=0;i<95;i++){
                float a=Range(0,Tau),v=Range(-1,1),width=Mathf.Sqrt(1-v*v);
                var p=centre+new Vector3(.40f*v,.12f*width*C(a),.16f*width*S(a));
                if(i<24)p=centre+new Vector3(-.41f-.13f*R(),Signed()*.11f,0);
                Dot(p,Teal,Ice,.44f,.88f,Motion.Fish,v,centre.z);
            }
        }
        for(int i=0;i<1400;i++){
            float z=Range(2,44);
            var p=Anchor(Signed(),Signed(),z);
            Dot(p,Ice,Teal,Range(.22f,.78f),Range(.65f,1.30f),Motion.Current,1,Range(0,Tau));
        }
    }

    void Bank(Vector3 centre,Vector3 extent,int count,float shade,float group)
    {
        // A rumpled surface with an interior, not a row of opaque spherical billboards.
        float seed=Range(15,90);
        for(int i=0;i<count;i++){
            float u=Range(-1,1),w=Range(-1,1);
            float ellipse=1-u*u-w*w;
            if(ellipse<=0) continue;
            float n=Mathf.PerlinNoise(seed+3.4f*u,seed+2.8f*w);
            float detail=Mathf.PerlinNoise(seed+9*u,3+8*w);
            float cap=Mathf.Sqrt(ellipse)*(.29f+.98f*n+.29f*detail);
            float inner=R();
            float skin=inner<.71f ? 1-Range(0,.08f) : Range(-.88f,1);
            var p=centre+Vector3.Scale(extent,new Vector3(u,cap*skin+.13f*S(5*u+4*w),w));
            float ridge=Mathf.Clamp01(.28f+.88f*n+.5f*(detail-.5f));
            float light=shade*Mathf.Lerp(.12f,1.04f,ridge*ridge)*Mathf.Lerp(.28f,1,(skin+1)*.5f);
            Dot(p,group%2<1?Ice:Lilac,Pearl,light,Range(.69f,1.18f),Motion.Cloud,1-Mathf.Clamp01(ellipse)+.19f,group);
        }
    }
    void Clouds()
    {
        for(int j=0;j<18;j++){
            float z=5.5f+1.7f*j,side=j%2==0?-1:1;
            var centre=Anchor(side*Range(.34f,1.02f),Range(-.98f,-.56f),z);
            Bank(centre,new Vector3(z*Range(.37f,.78f),z*Range(.085f,.16f),z*.24f),4700,Range(.59f,1.14f),j*.71f);
        }
        for(int j=0;j<12;j++){
            float z=Range(24,55);
            Bank(Anchor(Signed()*.98f,Range(-.28f,-.09f),z),new Vector3(z*.41f,z*.059f,z*.12f),2550,.60f,j+1.4f);
        }
        Bank(Anchor(-.66f,.46f,17),new Vector3(5.5f,.91f,2.1f),5300,.80f,2.6f);
        Bank(Anchor(.76f,.32f,21),new Vector3(5.7f,.99f,2.5f),4800,.81f,3.5f);
    }
    void Galaxy()
    {
        for(int j=0;j<9;j++){
            float phase=Range(0,Tau),za=Range(22,48),slope=.61f+.07f*Signed(),branch=(j-4)*.052f;
            for(int i=0;i<5700;i++){
                float x=Range(-1.34f,1.34f);
                float knot=.5f+.5f*S(x*12+1.05f*S(4*x+.4f));
                float width=.010f+.050f*knot*knot+.020f*(.5f+.5f*S(8*x+phase));
                float y=slope*x-.071f+.062f*S(x*6)+branch*S(3.4f*x+phase)+Bell()*width;
                float z=za+3.2f*S(3*x+phase)+Bell()*width*22;
                float light=(.28f+.69f*knot*knot)*(.58f+.42f*C(5.7f*x+phase)*C(5.7f*x+phase));
                Dot(Anchor(x,y,z),j%3==0?Lilac:Slate,Pearl,light,Range(.64f,1.12f),Motion.Nebula,1,phase);
            }
        }
        for(int i=0;i<3100;i++){
            float z=Range(3,82),l=R();
            Dot(Anchor(Signed()*1.18f,Signed()*1.24f,z),Ice,Lilac,l*l*.91f+.17f,.69f+1.20f*l*l*l*l,Motion.Star,1,Range(0,Tau));
        }
    }
}
}
