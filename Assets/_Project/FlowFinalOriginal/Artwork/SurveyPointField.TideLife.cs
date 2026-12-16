namespace FlowFinalOriginal
{
using ProjectionHabitats;
using UnityEngine;

internal sealed partial class SurveyPointField
{
    // The anchor follows the width of the passage. Keep body coordinates
    // in a separate frame so changing that width never stretches an animal.
    void TideLife(int variant)
    {
        if(variant>1) return;
        // The turtle follows the whale in open water. Over the coral shelf
        // leave the shallower crossing clear for the schools and moon jellies.
        if(variant==0) Turtle(new Vector3(3.63f,-1.42f,65.5f));
        MoonJelly(new Vector3(5.05f,2.68f,10.8f),.76f);
        // Leave the opening lane to the ray and the leading school. This
        // second bell passes high on the opposite side of the first one.
        MoonJelly(new Vector3(-6.85f,4.25f,20.6f),.53f);
        MoonJelly(new Vector3(-4.37f,1.69f,34.6f),.92f);
        MoonJelly(new Vector3(3.17f,2.84f,47.2f),.67f);
        MoonJelly(new Vector3(-4.72f,2.14f,60.9f),.76f);
        MoonJelly(new Vector3(5.27f,1.75f,77.6f),.87f);
    }

    // Carapace coordinates run from the nuchal notch (-X) to the tail.
    // One curved surface carries the costal plates and all their shared seams.
    void Turtle(Vector3 centre)
    {
        Color blue=RGB(0x55cce8), jade=RGB(0x73f1e3), gold=RGB(0xffdf9f), pearl=RGB(0xfff4d8);
        void Point(Vector3 q,Color hue,float strength,float size,int part=20)
            => VistaDot(centre,hue,strength,size,31,part,q.z,new Vector2(q.x,q.y));
        Vector3 Shell(float x,float v)
        {
            float w=Mathf.Sqrt(Mathf.Max(0,1-x*x));
            float z=.754f*w*v*(1-.155f*x);
            float y=.409f*w*Mathf.Sqrt(Mathf.Max(0,1-v*v))*(1-.13f*x);
            return new Vector3(x,y-.047f*x,z);
        }
        for(int i=0;i<3700;i++)
        {
            float u=Signed(),x=S(1.57f*u),v=Signed();
            var q=Shell(x,v);
            float light=.5f+.5f*C(13*x+6*v+.62f*S(10*v));
            if(i%5==0) q.y=-.145f*q.y-.063f;
            Color tint=Color.Lerp(blue,gold,Mathf.Clamp01(q.y*1.79f)*light);
            Point(q,tint,(.13f+.31f*light)*(v>0?.55f:1),Range(.68f,1.02f));
        }
        // Two fine contours enclose the corona of marginal scutes.
        for(int side=-1;side<=1;side+=2)
        {
            for(int k=0;k<610;k++)
            {
                float x=C(Mathf.PI*(k+R())/610);
                float shine=.5f+.5f*S(31*x+.8f);
                Point(Shell(x,side),Color.Lerp(blue,pearl,shine),.57f+.52f*shine,1.04f);
                Point(Shell(x,.92f*side),jade,.37f+.23f*shine,.86f);
            }
            for(int j=0;j<12;j++)
                for(int k=0;k<21;k++)
                {
                    float t=R();
                    Point(Shell(C((j+.51f+.23f*t)*Mathf.PI/12),side*(1-.08f*t*t)),
                        k%7==0 ? pearl : blue,.62f,.93f);
                }
        }
        // Five vertebrals with peaked shoulders. Two lateral sutures
        // depart each middle shoulder toward the fluted outer shell.
        for(int j=0;j<5;j++)
        {
            float x0=-.945f+.375f*j;
            for(int k=0;k<78;k++)
                Point(Shell(x0,.254f*Signed()),pearl,.59f,.95f);
            for(int side=-1;side<=1;side+=2)
            {
                for(int k=0;k<126;k++)
                {
                    float t=(k+R())/126;
                    float v=.254f+.194f*(1-Mathf.Abs(2*t-1));
                    Point(Shell(x0+.375f*t,side*v),Color.Lerp(gold,pearl,R()),.74f,.98f);
                }
                if(j==4) continue;
                for(int k=0;k<98;k++)
                {
                    float t=(k+R())/98, x=x0+.1875f+.11f*t+.08f*S(2.4f*t);
                    Point(Shell(x,side*(.448f+.472f*t)),Color.Lerp(jade,gold,1-t),.69f,.94f);
                }
            }
        }
        // Muscular neck, rounded brow and a short hooked beak. Leave
        // the pupil open, with a single small catchlight on the iris.
        for(int k=0;k<735;k++)
        {
            float u=R(),a=R()*Tau,r=.147f-.032f*S(Mathf.PI*u);
            Point(new Vector3(-.78f-.50f*u,.019f+.15f*u*u+r*C(a),r*S(a)),
                Color.Lerp(blue,pearl,.5f+.5f*C(a)),Range(.20f,.58f),.94f,21);
        }
        for(int k=0;k<1420;k++)
        {
            float u=Signed(), a=R()*Tau, r=Mathf.Sqrt(1-u*u);
            float x=-1.316f+.247f*u, y=.176f+.152f*r*C(a), zz=.168f*r*S(a);
            if((x+1.402f)*(x+1.402f)+(y-.207f)*(y-.207f)<.00156f) continue;
            float beak=Mathf.Max(0,-u-.68f);
            float line=.5f+.5f*C(6*a+3*u);
            Point(new Vector3(x-.12f*beak,y-.096f*beak,zz),y>.24f ? pearl : jade,
                .24f+.42f*line,.94f,21);
        }
        for(int side=-1;side<=1;side+=2)
        {
            for(int k=0;k<80;k++)
            {
                float angle=Tau*k/80;
                Point(new Vector3(-1.402f+.04f*C(angle),.207f+.034f*S(angle),.154f*side),
                    gold,.93f,1.03f,21);
                if(k<4) Point(new Vector3(-1.418f,.222f,side*.16f),pearl,1.42f,1.31f,21);
                float u=k/80f;
                Point(new Vector3(-1.59f+.226f*u,.139f-.016f*S(3*u),side*.15f*Mathf.Sqrt(u)),
                    pearl,.64f,.86f,21);
            }
            // Long sickle-shaped foreflippers and much shorter steering
            // paddles. Each blade has a thick leading edge and thin tip.
            for(int hind=0;hind<=1;hind++)
            {
                int count=hind==0 ? 1590 : 707;
                for(int k=0;k<count;k++)
                {
                    float u=R(),v=k%4==0 ? -1 : k%4==1 ? 1 : Signed();
                    float span=S(Mathf.PI*(.10f+.90f*u));
                    float chord=(hind==0?.239f:.164f)*Mathf.Sqrt(Mathf.Max(0,span))*(1-.39f*u);
                    float x=hind==0 ? -.59f-.43f*u+.916f*u*u : .54f+.68f*u;
                    float z=hind==0 ? .434f+1.24f*u : .36f+.41f*u;
                    float y=-.053f-.102f*u+.195f*chord*(1-v*v);
                    float pattern=Mathf.Pow(.5f+.5f*C(42*u+v*2),6);
                    bool edging=k%4<2;
                    Point(new Vector3(x+chord*v,y,side*(z-.38f*hind*chord*v)),
                        edging ? Color.Lerp(jade,gold,.5f-.5f*v) : blue,
                        edging ? .71f : .22f+.45f*pattern,edging ? .96f:.83f,22+hind);
                }
            }
        }
    }

    void MoonJelly(Vector3 centre,float scale)
    {
        Color core=RGB(0xffe7b2), cyan=RGB(0x7ef4ff), indigo=RGB(0x80b9eb);
        void Emit(Vector3 q,Color colour,float opacity,float radius,int mode)
            => VistaDot(centre,colour,opacity,radius,31,mode,q.z*scale,new Vector2(q.x,q.y)*scale);
        Vector3 BellPoint(float theta,float a)
        {
            float rim=S(theta),r=rim*(.86f+.025f*C(12*a)*rim);
            return new Vector3(r*C(a),.64f*C(theta)+.035f*rim*rim*C(12*a),r*S(a));
        }
        for(int k=0;k<1320;k++)
        {
            float a=Tau*R(), theta=Mathf.Acos(R());
            float gleam=Mathf.Pow(Mathf.Clamp01(.5f-.46f*S(theta)*C(a)+.36f*C(theta)),4);
            Emit(BellPoint(theta,a),Color.Lerp(cyan,core,gleam),.15f+.71f*gleam,.99f,24);
        }
        for(int k=0;k<510;k++)
        {
            float a=Tau*k/510;
            Emit(BellPoint(Mathf.PI*.5f,a),Color.Lerp(cyan,Pearl,R()),.85f,1.02f,24);
        }
        for(int j=0;j<12;j++)
        {
            float a=Tau*j/12;
            for(int k=0;k<57;k++)
                Emit(BellPoint(.095f+1.47f*k/57,a),j%3==0?core:cyan,.61f,.88f,24);
        }
        // Different filament lengths and helix pitches break up the skirt.
        // Each starts at the actual rim, with lag applied after contraction.
        for(int j=0;j<15;j++)
        {
            float a=Tau*j/15,length=Range(1.04f,2.64f),phase=Tau*R();
            Vector3 start=BellPoint(Mathf.PI*.5f,a);
            for(int k=0;k<95;k++)
            {
                float u=(k+R())/95, bend=u*(.17f*S(10*u+phase)-.13f);
                Vector3 q=start+new Vector3(bend*C(a),-length*u,bend*S(a)+.13f*u*C(6*u+a));
                Emit(q,Color.Lerp(cyan,indigo,u),(.35f+.18f*C(41*u+phase))*(1-.76f*u),.83f,25);
            }
        }
        for(int j=0;j<4;j++)
        {
            float length=Range(1.74f,2.42f);
            for(int k=0;k<235;k++)
            {
                float u=R(),a=Tau*j/4+6.7f*u;
                float r=.098f+.08f*S(21*u+j)+.044f*Bell();
                Vector3 q=new Vector3(r*C(a),.12f-u*length,r*S(a));
                Emit(q,Color.Lerp(cyan,core,R()*.48f),.56f*(1-.76f*u),.89f,25);
            }
        }
    }
}
}
