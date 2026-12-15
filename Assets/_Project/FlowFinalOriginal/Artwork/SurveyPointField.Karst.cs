namespace FlowFinalOriginal
{
using ProjectionHabitats;
using UnityEngine;

internal sealed partial class SurveyPointField
{
    // Each chamber lives on the same twisting centreline as the traveller.
    // Flex and phase drive local glints, falling drops and their impact rings.
    void KarstJourney(int variant,float spread)
    {
        float end=SurveyFlightPath.DistanceAt(Place.Grotto,32f)+19;
        if(variant==2)
        {
            LakeConstellations(end,spread);
            StarGalleries(end,spread);
            return;
        }
        MineralBed(end,variant==0);
        if(variant==0)
        {
            AmethystRibs(end,spread);
            SeleniteFans(end);
        }
        else
        {
            CalciteCurtains(end,spread);
            TravertineSteps(end,spread);
        }
    }

    // Broad twinned blades of selenite split along the grain. Fracture lines
    // share the same lattice as the facets, even as the observer passes them.
    void SeleniteFans(float end)
    {
        Color tourmaline=RGB(0x6ef5dc), opal=RGB(0xf996c2), blue=RGB(0x7984ef);
        for(int i=0;i<11;i++)
        {
            float z=4.6f+(end-7)*i/10f+.64f*Signed(), side=i%2==0?-1:1;
            float x=SurveyFlightPath.At(Place.Grotto,z).x+side*Range(2.32f,3.16f);
            Vector3 root=new Vector3(x,Floor(x,z)+.06f,z);
            float phase=R()*Tau, span=Range(.74f,1.13f);
            Color tint=i%3==0 ? opal : tourmaline;
            for(int j=0;j<14;j++)
            {
                float u=(j%7-3)/3f, a=u*1.09f+.12f*Signed()-.14f*side;
                Vector3 axis=new Vector3(S(a),C(a),j<7?.38f:-.52f).normalized;
                Vector3 cross=new Vector3(C(a),-S(a),0), normal=Vector3.Cross(axis,cross);
                float h=span*Range(1.02f,1.84f)*(1-.24f*u*u)*(j<7?1:.68f);
                Vector3 foot=root+cross*(.19f*u)+new Vector3(.03f*Bell(),0,.05f*Bell());
                float shift=Range(-.6f,.4f);
                for(int k=0;k<272;k++)
                {
                    bool rim=k<124;
                    float s=rim ? (k%2==0 ? -1 : 1) : Signed();
                    float v=rim ? (k+R())/124 :
                        k<187 ? .39f+.14f*((k-124)%4)+.048f*s : R();
                    float cap=Mathf.Clamp01((v-.68f)/.32f);
                    float width=.152f*(.58f+.42f*v)*(1-cap);
                    Vector3 p=foot+h*(axis*v+cross*(width*s+.087f*shift*cap)
                               +normal*(width*.44f*(1-Mathf.Abs(s))));
                    float strength=(rim?.72f:k<187?.42f:.23f)*(.34f+.66f*v);
                    Color pigment=Color.Lerp(blue,tint,.48f*v+.34f+.14f*s);
                    VistaDot(p,Color.Lerp(pigment,Pearl,cap*cap*.70f),strength,
                        rim?1.18f:.99f,31,40,phase+u,new Vector2(v,s));
                }
            }
            // Broken traces of refracted colour follow the rippled floor.
            for(int j=0;j<1040;j++)
            {
                float u=R(), dx=x-side*u*2.7f, pz=z-1.82f*u+.3f*Bell();
                float bright=.5f+.5f*C(pz*18+1.48f*S(dx*2.9f));
                VistaDot(new Vector3(dx,Floor(dx,pz)+.04f,pz),Color.Lerp(tint,blue,u),
                    (.12f+.45f*bright*bright)*(1-u),1.16f,31,41,phase,new Vector2(u,0));
            }
        }
    }

    // Calcite dams advance from the bank in shelves. The outer lip breaks
    // into fine spillways above the next basin. Each pool has a level surface.
    void TravertineSteps(float end,float spread)
    {
        Color water=RGB(0x55ead4), straw=RGB(0xffc17e);
        for(int i=0;i<14;i++)
        {
            int side=i%2==0?1:-1;
            float z=5.1f+(end-7)*i/13f+.47f*Signed(), phase=Tau*R();
            var station=SurveyFlightPath.At(Place.Grotto,z);
            float span=Range(1.72f,2.82f), bank=Mathf.Min(4.26f,VaultWidth(z,spread)*.64f);
            for(int step=0;step<3;step++)
            {
                float offset=bank-.90f*step, level=-1.40f-.304f*step;
                float length=span*(1+.12f*step);
                for(int k=0;k<1360;k++)
                {
                    float u=Signed(), t=R(), a=phase+2.61f*u+.34f*step;
                    float arc=Mathf.Sqrt(1-u*u);
                    float edge=arc*(1.04f+.14f*S(3*a)+.086f*S(9*a)+.028f*C(24*a));
                    bool lip=k<490, spill=k>=490 && k<758;
                    float width=lip ? edge+.019f*Bell() : spill ? edge+.067f*t : t*edge;
                    float y=level+(lip?.026f*Bell():spill?-.338f*t:0);
                    var p=station+new Vector3(side*(offset-width),y,u*length);
                    float bright=.5f+.5f*S(2*a+.5f*S(3.7f*a));
                    Color tint=lip ? Color.Lerp(straw,Pearl,.28f+.48f*bright) :
                        Color.Lerp(water,Ice,spill?.38f:.13f);
                    float value=lip?.51f+.36f*bright:spill?.16f+.59f*bright*bright:.36f+.19f*bright;
                    VistaDot(p,tint,value,lip?1.26f:1.15f,31,lip?40:spill?42:41,
                        phase,new Vector2(u,t));
                }
            }
        }
    }

    // Receding cathedrals of glowworms trace the long span between the two
    // shores. The light travels down a strand, then glitters on broken water.
    void StarGalleries(float end,float spread)
    {
        Color cyan=RGB(0x48dcf4), violet=RGB(0xb194fb), honey=RGB(0xffd6a1);
        for(int n=0;n<8;n++)
        {
            float z0=Mathf.Lerp(11.1f,end,n/7f), phase=R()*Tau;
            for(int j=0;j<126;j++)
            {
                float u=2*(j+R())/126-1;
                float z=z0+u*3.64f*S(phase)+1.25f*C(5*u+phase)+.21f*Bell();
                float x=Mathf.Lerp(LakeShore(z,-1,spread),LakeShore(z,1,spread),.5f+.44f*u);
                float roof=8.2f-1.65f*S(z*.14f)-.035f*x*x+.41f*S(.83f*x+.32f*z);
                float length=(1.07f+.42f*S(7*u+phase)+.20f*C(18*u))*(1.74f+u*u);
                length=Mathf.Max(.45f,Mathf.Min(roof-1.91f,length+.33f*Bell()));
                float angle=phase+u*5.9f, band=.5f+.5f*S(2.4f*angle);
                Color hue=Color.Lerp(violet,cyan,band);
                bool amber=(j+7*n)%9==0;
                if(amber) hue=honey;
                for(int k=0;k<37;k++)
                {
                    float v=(k+R())/37;
                    Vector3 p=new Vector3(x+.062f*S(3*v+angle),roof-v*length,z+.061f*C(3*v+angle));
                    bool bead=k==36 || k%8==1;
                    float brightness=(bead?.74f:.21f)*(.4f+.6f*v);
                    VistaDot(p,hue,brightness,k==36?1.82f:bead?1.28f:.89f,
                        31,43,angle,new Vector2(v,length));
                }
                for(int k=0;k<21;k++)
                {
                    float v=R(), pz=z-v*6.4f;
                    float dx=.21f*Bell()+.26f*S(pz*4.3f+angle);
                    var p=new Vector3(x*(1-.52f*v)+dx,LakeLevel+.028f,pz);
                    VistaDot(p,hue,(.58f-.39f*v)*(amber?1.4f:1),1.24f,
                        31,41,angle,new Vector2(u,v));
                }
            }
        }
    }

    // Thin bands of agate exposed by a meandering channel. Every seam follows
    // the bedrock in three dimensions and steps up into the adjoining bank.
    void MineralBed(float end,bool quartz)
    {
        Color deep=quartz ? RGB(0x8e82c6) : RGB(0xb2855d);
        Color rim=quartz ? RGB(0x9bdfef) : CreamCalcite;
        int count=quartz ? 31900 : 21300;
        for(int i=0;i<count;i++)
        {
            // Extra samples near the entrance maintain a floor below the
            // authored crystal volume, including the first still survey view.
            float z=Range(-1f,i%11==0 ? 13f : end);
            Vector3 path=SurveyFlightPath.At(Place.Grotto,z);
            float axis=.76f*S(.29f*z)+.38f*C(.53f*z);
            float channel=1.02f+.28f*S(.53f*z+.43f*S(z))+.18f*C(.89f*z);
            int side=i%2==0 ? -1 : 1;
            int band=(i/2)%6;
            bool seam=(i/12)%5<3;
            float line=channel+.079f*band*band+.14f*C(1.37f*z+side+.44f*band)
                +.056f*S(3.7f*z+side)+.038f*Bell();
            float radius=seam ? line : Range(0,5.8f);
            float dx=axis+side*radius, x=path.x+dx;
            float floor=quartz ? Floor(x,z) : path.y-2.20f+.14f*S(.74f*dx+.22f*z);
            // Mineral veins sit just proud of the same rock that supports
            // the crystals and receives falling drops on the vault floor.
            float y=floor+.019f*Bell()+(seam?.028f:0);
            float wet=.5f+.5f*S(.92f*z+.56f*dx+.74f*S(dx+z*.72f));
            Color pigment=Color.Lerp(deep,rim,.18f+.62f*wet);
            float intensity=seam ? (.38f+.63f*wet)*(1-.085f*band) : Range(.15f,.41f);
            VistaDot(new Vector3(x,y,z),pigment,intensity,Range(.92f,1.67f),
                seam ? 28 : 25,seam ? .24f*band : 0,.57f*z+.47f*band+side);
        }
    }

    // Cross-sections of eroded geodes. Broken, tilted shells start in the
    // wall and reach overhead. Small prisms grow inward along the fracture.
    void AmethystRibs(float end,float spread)
    {
        for(int i=0;i<7;i++)
        {
            float z=Mathf.Lerp(7.2f,end-.8f,i/6f)+Range(-.65f,.65f);
            float side=i%2==0 ? -1 : 1;
            float phase=Range(0,Tau), width=4.28f+spread*.85f;
            float height=Range(4.6f,6.5f);
            Color tint=Color.Lerp(Lilac,Teal,i%3==0 ? .71f : .23f);
            Vector3 Rim(float a,float band)
            {
                float stratum=1+.043f*S(7*a+phase)+.027f*C(13*a)+.024f*band;
                float pz=z+side*2.6f*S(a+.48f)+.27f*C(5*a+phase)+.14f*band;
                return SurveyFlightPath.At(Place.Grotto,pz)+new Vector3(
                    side*width*stratum*C(a),height*stratum*S(a)-1.98f,0);
            }
            for(int j=0;j<1760;j++)
            {
                float a=Range(.02f,1.55f+.34f*S(phase));
                float band=j%5+.12f*Bell();
                Vector3 p=Rim(a,band)+new Vector3(Bell(),Bell(),Bell())*.034f;
                float vein=.55f+.45f*C(4*a+phase+.39f*band);
                VistaDot(p,Color.Lerp(tint,Ice,vein),(.16f+.48f*vein)*(1-.12f*band),
                    Range(.80f,1.16f),28,a,phase);
            }
            for(int j=0;j<2;j++)
            {
                float a=.48f+.42f*j+Range(-.15f,.12f);
                Vector3 axis=new Vector3(-side*C(a),-S(a),.28f*Bell()).normalized;
                TidePrism(Rim(a,0),axis,Range(.67f,1.62f),tint,phase+j);
            }
        }
    }

    // Translucent, deeply fluted draperies fuse into the vault at the top.
    // Their trailing hem feeds a necklace of differently phased droplets.
    void CalciteCurtains(float end,float spread)
    {
        Color amber=RGB(0xffcb87);
        for(int i=0;i<10;i++)
        {
            int side=i%2==0 ? 1 : -1;
            float z0=Mathf.Lerp(8.2f,end-.5f,i/9f), phase=Range(0,Tau);
            float span=Range(1.98f,3.42f);
            for(int j=0;j<67;j++)
            {
                float u=(j+R())/67f, z=z0+(u-.5f)*span;
                float fold=Tau*(6*u+.28f*S(7*u+phase));
                float width=VaultWidth(z,spread);
                float x=side*(width*(.57f+.09f*C(4.6f*u+phase))+.23f*C(fold));
                float roof=VaultCeiling(x,z,width);
                float floor=-2.20f+.14f*S(.74f*x+.22f*z);
                float h=(roof-floor)*(.28f+.46f*S(Mathf.PI*u)+.12f*S(fold));
                Vector3 path=SurveyFlightPath.At(Place.Grotto,z);
                float sheen=.5f+.5f*C(fold-.85f);
                float lean=side*(.58f*S(3.3f*u+phase)-.19f);
                for(int k=0;k<37;k++)
                {
                    bool edge=k<6;
                    float v=edge ? 1f-.022f*R() : R();
                    Vector3 p=path+new Vector3(x+lean*v*v,roof-v*h,.076f*S(fold)+.025f*Bell());
                    float light=(edge?.82f:.34f)*(.48f+.64f*sheen);
                    VistaDot(p,Color.Lerp(amber,Pearl,sheen),light,.98f,28,v,phase+1.6f*u);
                }
                if(j%13!=0) continue;
                Vector3 impact=path+new Vector3(x+lean,floor,.076f*S(fold));
                float cycle=Range(.01f,Tau);
                for(int k=0;k<16;k++)
                    VistaDot(impact,Pearl,.68f,1.18f,29,roof-h-floor,cycle,new Vector2(k/16f,0));
                for(int k=0;k<59;k++)
                {
                    float a=k*Tau/59;
                    VistaDot(impact,PoolLight,.67f,1.02f,29,-.44f,cycle,new Vector2(C(a),S(a)));
                }
            }
        }
    }

    // Beaded glowworm threads hang at different depths under the uneven
    // limestone. A broken pool of turquoise light sits below each colony.
    void LakeConstellations(float end,float spread)
    {
        Color blue=RGB(0x64b8e1), jade=RGB(0x85f8e1);
        for(int i=0;i<12;i++)
        {
            int side=i%2==0 ? -1 : 1;
            float z0=Mathf.Lerp(8.7f,end,i/11f), phase=Range(0,Tau);
            float span=Range(1.52f,2.34f);
            for(int j=0;j<61;j++)
            {
                float u=Signed(), z=z0+u*span+.19f*Bell();
                float centre=SurveyFlightPath.At(Place.Grotto,z).x;
                float x=Mathf.Lerp(centre,LakeShore(z,side,spread),.52f+.18f*S(3*u+phase))+.53f*Bell();
                float roof=8.2f-1.65f*S(z*.14f)-.035f*x*x+.41f*S(.83f*x+.32f*z);
                float length=Range(.26f,2.35f)*(1-.54f*u*u);
                float bend=.13f*Bell(), start=phase+1.5f*u;
                Color tint=Color.Lerp(blue,jade,R());
                for(int k=0;k<41;k++)
                {
                    float v=k<5 ? 1 : R();
                    Vector3 p=new Vector3(x+bend*v*v+.009f*Bell(),roof-length*v,z+.036f*S(v*5+u));
                    float bead=.5f+.5f*C(v*length*29+start);
                    VistaDot(p,tint,k<5 ? .93f : .11f+.52f*bead*bead,
                        k<5 ? 1.57f : .88f,28,v,start);
                }
                for(int k=0;k<28;k++)
                {
                    float d=R();
                    Vector3 p=new Vector3(x-side*d*1.3f+Bell()*.27f,LakeLevel+.015f,z-d*4.5f);
                    float dash=.5f+.5f*S(p.z*19+1.67f*S(p.x)+phase);
                    VistaDot(p,tint,(.14f+.63f*dash*dash)*(1-.72f*d),1.01f,25,1,start);
                }
            }
        }
    }
}
}
