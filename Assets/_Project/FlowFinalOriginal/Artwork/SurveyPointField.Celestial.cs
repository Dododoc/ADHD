namespace FlowFinalOriginal
{
using ProjectionHabitats;
using UnityEngine;

internal sealed partial class SurveyPointField
{
    // Distant discs and cloud decks already belong to the sky. Place these
    // encounters along the actual camera track so the viewer flies past them.
    void CelestialJourney(Place place,int variant,float spread)
    {
        if (place==Place.Cosmos)
        {
            if (variant==0) MilkyWayShoals(spread);
            else if (variant==1) RingFragments(spread);
            else StarFigures(spread);
            if (variant==1) Magnetosphere(spread);
            else StellarTides(variant,spread);
        }
        else if (place==Place.Sky)
        {
            if (variant==1) SunlitBalloons(spread);
            else if (variant==2) MoonStorm(spread);
        }
    }

    // Dust winds cross above the observer. A fine pair of twisted leading
    // threads opens into a broad, translucent plume on each turn.
    void StellarTides(int variant,float spread)
    {
        bool polar=variant==2;
        Color dusk=RGB(polar?0x9980fd:0xc783cf), ice=RGB(polar?0x52edea:0x75dfff);
        Color sun=RGB(0xffcf81);
        for(int j=0;j<8;j++)
        {
            float z=10+j*15.4f, side=(j&1)==0?1:-1, phase=2.4f*j+.7f;
            Vector3 center=SurveyFlightPath.At(Place.Cosmos,z);
            for(int n=0;n<870;n++)
            {
                float u=(n+R())/870, w=2*u-1, a=phase+5.6f*u;
                float y=5.46f+.65f*C(phase)-1.66f*w*w+.58f*S(a);
                float x=side*(w*(10+spread)+1.12f*C(a));
                float depth=5.5f*S(3.8f*u+phase)+3*w;
                if(polar)
                {
                    // Fold back like the pleats of an auroral curtain.
                    y=3.96f+1.15f*S(.78f*a)+.39f*S(2*a);
                    x=side*(1.24f+8.15f*w+.89f*S(1.61f*a));
                    depth=4.62f*C(1.15f*a)+1.42f*S(2*a);
                }
                float taper=4*u*(1-u), fold=.64f+.27f*C(2*a);
                Vector3 at=center+new Vector3(x,y,depth);
                Vector3 span=polar ? new Vector3(.61f*C(a),3.84f+1.65f*C(2*a),1.3f*S(a))
                    : new Vector3(.55f*S(a),2.3f*C(a),2.9f*S(a));
                Color hue=Color.Lerp(ice,dusk,.5f+.5f*S(a));
                for(int k=0;k<12;k++)
                {
                    float v=R();
                    // Separate the two bright strands with a dark dust lane.
                    // Feather only the plume, so its leading lip stays legible.
                    bool fibre=k<4;
                    v=fibre ? (k%2==0?.035f:.29f+.062f*S(2*a))+.04f*v : .39f+.78f*v;
                    float r=fibre ? .031f+.058f*R() : .092f+.27f*R()+v*.17f;
                    float curl=.075f*S(21*u+phase+5*v)+.049f*C(39*u-4*v);
                    v+=curl+(fibre?.018f:.09f)*Bell();
                    Vector3 p=at+span*(v*fold)+new Vector3(Bell(),Bell(),Bell())*r;
                    Color c=k==0 && !polar ? sun : Color.Lerp(hue,Pearl,k<2?.49f:.08f);
                    float shine=(k==0 ? .78f : k<4 ? .49f : .36f*(1-.55f*v))*
                        (.68f+.29f*S(29*u+phase+v*3));
                    VistaDot(p,c,taper*shine,Range(1.03f,1.48f),31,18,phase,new Vector2(u,v));
                }
            }
        }
    }

    // Large arcs in the outer magnetic field. The inner edge is kept
    // clear of the planet's limb even at the start of the short fly-by.
    void Magnetosphere(float spread)
    {
        Vector4 center=RingGlobe(spread);
        Color cool=RGB(0x75e2ff), violet=RGB(0xb49cf6), warm=RGB(0xffce88);
        for(int j=0;j<4;j++)
        {
            float phase=1.45f*j+.4f;
            for(int i=0;i<1480;i++)
            {
                float u=(i+R())/1480, a=-.46f+u*3.78f+.18f*j;
                float x=C(a), y=S(a), kink=S(4*a+phase);
                // Nested magnetic arcs follow the same pole as the planet.
                // Neighbouring wisps share a tide, leaving the planet's rim clear.
                float axis=22+3.45f*j+1.34f*S(3*a+.29f*j);
                float depth=center.z+6.1f*S(a+.23f*j)+2.6f*C(2*a);
                float width=1.72f+.94f*C(3*a+phase);
                Color hue=Color.Lerp(cool,violet,.5f+.5f*kink);
                for(int k=0;k<14;k++)
                {
                    float v=R();
                    v=(k<5 ? v*v*.34f : v)+.066f*S(21*a+phase+v*2)+.09f*Bell();
                    float dust=.079f+.53f*R();
                    float radius=axis+v*width+dust*Bell();
                    var p=new Vector3(center.x+radius*x,center.y+radius*(.76f*y+.24f*x)+dust*Bell(),
                        depth+3.9f*v*kink+dust*Bell());
                    float shine=(k==0 ? .76f : k<5 ? .26f : .19f*(1-.54f*v))*
                        (.63f+.31f*C(13*a+phase+v*5));
                    Color c=k==0 && j%2==0 ? warm : Color.Lerp(hue,Pearl,k<2?.35f:0);
                    VistaDot(p,c,shine*4*u*(1-u),Range(1.13f,1.68f),31,18,-phase,new Vector2(u,v));
                }
            }
        }
    }

    // The observer crosses two separated arms of a nearby stellar stream.
    // The ridges are pinpricks, the surrounding volume much fainter.
    void MilkyWayShoals(float spread)
    {
        Color blue=RGB(0x79d0ed), pink=RGB(0xe9adca);
        float extent=SurveyFlightPath.DistanceAt(Place.Cosmos,32)+19;
        for(int i=0;i<53200;i++)
        {
            int strand=i%7;
            float z=Range(1,extent);
            float turn=z*.119f+.53f*S(.21f*z);
            float wave=turn+strand*.084f+(strand>2?.15f:0f);
            float plume=strand%3==0?.048f+.10f*R():.17f+.52f*R()*R();
            float x=(4.6f+1.6f*spread)*S(wave)+.42f*S(.46f*z)+plume*Bell();
            float y=-2.56f+.96f*C(wave)+.46f*S(3*wave)+.18f*S(.69f*z+strand*.59f);
            var p=SurveyFlightPath.At(Place.Cosmos,z)+new Vector3(x,y+plume*Bell(),0);
            float flare=Mathf.Pow(R(),12);
            var pigment=Color.Lerp(blue,pink,.5f+.5f*S(.17f*z+strand*.32f));
            VistaDot(p,Color.Lerp(pigment,Pearl,flare),(.28f+.71f*flare)*(.98f-plume),
                .76f+.94f*flare,31,10,turn,new Vector2(wave,plume));
        }
    }

    // RingViewer travels only nine metres. Loose ice and broken, rotating
    // fragments cross the near end of that arc, well below the planet.
    void RingFragments(float spread)
    {
        Vector3 IceLane(float x,float z) => new Vector3(x,-3.8f+.18f*x-.096f*z+.37f*S(.66f*x),z);
        Color frost=RGB(0xa7c8dc), edge=RGB(0xffdea9);
        for(int i=0;i<17600;i++)
        {
            float x=Range(-14,14);
            float z=8.6f+.32f*x+(i%3)*1.34f+Bell()*(.69f+.61f*spread);
            Vector3 p=IceLane(x,z)+Vector3.up*(.11f*Bell());
            VistaDot(p,Color.Lerp(frost,edge,R()),Range(.11f,.32f),Range(.68f,1.23f),
                31,12,.29f*x,new Vector2(z,.5f));
        }
        for(int j=0;j<28;j++)
        {
            float x=-12+24*(j+R())/28, z=Range(4.2f,16.6f)+.18f*x;
            float phase=Range(0,Tau), size=.09f+.48f*Mathf.Pow(R(),3);
            Vector3 center=IceLane(x,z)+Vector3.up*Range(-.59f,1.18f);
            var spin=Quaternion.Euler(Range(-34,34),Range(-90,90),Range(-66,66));
            // Each fragment has a jagged equator joining two unequal poles.
            Vector3 Edge(int n)
            {
                float angle=Tau*n/7;
                float r=.90f+.28f*S(3*angle+phase);
                return new Vector3(C(angle)*r,.18f*S(2*angle+phase),S(angle)*r);
            }
            for(int face=0;face<14;face++)
            {
                int side=face<7 ? 1 : -1;
                Vector3 a=spin*Edge(face%7), b=spin*Edge(face%7+1);
                Vector3 c=spin*new Vector3(.26f*side,side>0?.83f:-.53f,.06f);
                Vector3 n=Vector3.Cross(c-a,b-a).normalized*side;
                float sun=Mathf.Max(0,Vector3.Dot(n,new Vector3(-.72f,.56f,-.40f)));
                int count=Mathf.RoundToInt(18+111*size);
                for(int k=0;k<count;k++)
                {
                    float u=Mathf.Sqrt(R());
                    Vector3 d=Vector3.Lerp(c,Vector3.Lerp(a,b,R()),u)*size;
                    VistaDot(center+d,Color.Lerp(frost,edge,sun),(.13f+.71f*sun)*Range(.52f,1),
                        .87f,31,11,phase,new Vector2(d.x,d.z));
                }
            }
        }
    }

    // The dipper, Cassiopeia and the Northern Cross. The branching star
    // figures have real depth; the thread and each endpoint share a pulse.
    void StarFigures(float spread)
    {
        Vector2[][] shapes={
            new Vector2[]{new(-2,.38f),new(-1.31f,.56f),new(-.62f,.22f),new(.14f,.05f),
                new(1.72f,.18f),new(1.42f,-.73f),new(.39f,-.80f),new(.14f,.05f)},
            new Vector2[]{new(-1.64f,.43f),new(-.88f,-.54f),new(0,.36f),new(.84f,-.46f),new(1.38f,.86f)},
            new Vector2[]{new(-1.11f,-1.26f),new(0,.07f),new(.76f,1.22f),new(-.97f,.75f),new(.89f,-.68f)}
        };
        for(int j=0;j<7;j++)
        {
            int kind=j%3;
            Vector2[] shape=shapes[kind];
            float z=9.7f+j*16.8f, side=j%2==0 ? -1 : 1, phase=2.68f*j;
            var heart=SurveyFlightPath.At(Place.Cosmos,z)+new Vector3(side*(3.8f+spread),-2.52f+.75f*C(j*1.4f),0);
            var tilt=Quaternion.Euler(16*side,side*27f,18*C(phase));
            // The bowl closes on the same star in depth as well as XY.
            Vector3 At(int k) => heart+tilt*new Vector3(shape[k].x,shape[k].y,
                .28f*C((kind==0 && k==7?3:k)*1.77f))*1.29f;
            Color tint=kind==0?Ice:kind==1?Straw:Lilac;
            for(int k=0;k<shape.Length;k++)
            {
                int start=kind==2 && k>=3 ? 1 : k-1;
                if (k>0)
                    for(int i=0;i<224;i++)
                    {
                        float u=(i+R())/224;
                        var p=Vector3.Lerp(At(start),At(k),u)+new Vector3(Bell(),Bell(),Bell())*.009f;
                        VistaDot(p,tint,.24f,.82f,31,13,phase,new Vector2(k-1+u,0));
                    }
                if(kind==0 && k==7) continue;
                for(int i=0;i<132;i++)
                {
                    // Each star has a small core and two thin diffraction rays.
                    // The outer dust stays sparse when the viewer approaches.
                    float r=.013f+.33f*Mathf.Pow(R(),2);
                    Vector3 ray=new Vector3(Bell(),Bell(),Bell())*r;
                    if(i<64)
                    {
                        float angle=.25f+i%2*Mathf.PI*.5f;
                        float dist=Signed()*(i%2==0?.18f:.11f);
                        ray=dist*new Vector3(C(angle),S(angle),0)+.005f*ray;
                        r=Mathf.Abs(dist);
                    }
                    VistaDot(At(k)+ray,Color.Lerp(Pearl,tint,r*3),.81f/(1+15*r),
                        Range(.79f,1.21f),31,13,phase,new Vector2(k,1));
                }
            }
        }
    }

    // The fluted envelope, suspension cables and basket share one wind,
    // with each burner briefly illuminating the balloon from below.
    void SunlitBalloons(float spread)
    {
        Color gold=RGB(0xffbd69), silk=RGB(0xffefce), umber=RGB(0xcca789);
        for(int j=0;j<6;j++)
        {
            float z=12+j*14.5f, side=j%2==0?-1:1, phase=j*2.37f;
            var center=SurveyFlightPath.At(Place.Sky,z)+new Vector3(side*(5.18f+spread),2.58f+.61f*C(phase+1.59f),0);
            float scale=Range(.76f,1.28f);
            void Suspend(Vector3 d,Color c,float intensity,float radius)
            {
                VistaDot(center+scale*d,c,intensity,radius,31,15,phase,new Vector2(d.x*scale,d.y*scale));
            }
            for(int k=0;k<6900;k++)
            {
                float a=Range(0,Tau), h=Range(-1.42f,Mathf.PI*.5f);
                bool seam=k%5==0;
                if(seam) a=Tau*((k/5)%14)/14+.003f*S(a);
                float rib=Mathf.Pow(.5f+.5f*C(14*a),9);
                float r=C(h)*(.91f+.17f*S(h))*(1-.054f*rib);
                float y=1.11f*S(h)-.23f*Mathf.Pow(Mathf.Max(0,-S(h)),3);
                float shine=.35f+.62f*Mathf.Max(0,-side*C(a))+.26f*rib;
                var hue=seam?silk:Color.Lerp(gold,silk,.42f+.33f*C(7*a));
                Suspend(new Vector3(r*C(a),y,r*S(a)),hue,shine*Range(.31f,.81f)*(seam?1.45f:.86f),.93f);
            }
            for(int k=0;k<524;k++)
            {
                float a=(k%4)*Tau/4+.56f;
                var d=new Vector3(C(a),0,S(a))*.16f;
                if(k<224) d.y=Range(-1.61f,-1.27f);
                else { d=Vector3.Lerp(d,Quaternion.Euler(0,90,0)*d,R());d.y=Range(-1.82f,-1.61f); }
                Suspend(d,umber,.52f,.85f);
            }
        }
    }

    void MoonStorm(float spread)
    {
        Color beam=RGB(0xb6e1ff), haze=RGB(0x808dcc);
        for(int j=0;j<6;j++)
        {
            float z=14+14.7f*j, side=j%2==0?-1:1, phase=2.40f*j;
            var crown=SurveyFlightPath.At(Place.Sky,z)+new Vector3(side*(4.8f+spread),5.9f,0);
            // Branches split from a bent leader and taper inside the cloud.
            void Filament(Vector3 root,Vector3 step,int count,bool leader)
            {
                for(int k=0;k<count;k++)
                {
                    Vector3 end=root+step+new Vector3(.13f*Bell(),.04f*Bell(),.11f*Bell());
                    float u=k/(float)count;
                    if (leader && k%6==2)
                        Filament(root,new Vector3(Signed()*.29f,-.10f,Signed()*.1f),9,false);
                    for(int i=0;i<(leader?74:22);i++)
                    {
                        float r=.004f+.14f*Mathf.Pow(R(),4);
                        var p=Vector3.Lerp(root,end,R())+new Vector3(Bell(),Bell(),Bell())*r;
                        VistaDot(p,Color.Lerp(beam,haze,6*r),(1-u*.81f)*(leader?.75f:.44f)/(1+19*r),
                            leader?1:.69f,31,16,phase,new Vector2((crown.y-p.y)*.15f,r));
                    }
                    root=end;
                }
            }
            Filament(crown,new Vector3(.042f*side,-.166f,.062f),36,true);
            for(int k=0;k<4590;k++)
            {
                float x=Signed();
                var p=crown+new Vector3(4.77f*x,-.9f+.26f*Bell(),2.46f*Bell());
                VistaDot(p,Color.Lerp(haze,beam,R()),.32f*(1-x*x),Range(.78f,1.20f),
                    31,17,phase,new Vector2(x,R()));
            }
        }
    }
}
}
