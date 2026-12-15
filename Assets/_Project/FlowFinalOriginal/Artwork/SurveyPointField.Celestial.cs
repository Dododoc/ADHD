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
            if (variant==0) RollingBanks(spread);
            else if (variant==1) SunlitBalloons(spread);
            else MoonStorm(spread);
            CloudRims(variant,spread);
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
                float y=5.24f+.85f*C(phase)-1.8f*w*w+.76f*S(a);
                float x=side*(w*(10+spread)+1.12f*C(a));
                float depth=5.5f*S(3.8f*u+phase)+3*w;
                if(polar)
                {
                    // Fold back like the pleats of an auroral curtain.
                    y=3.42f+1.53f*S(.78f*a)+.57f*S(3*a);
                    x=side*(1.4f+8*w+1.36f*S(2.83f*a));
                    depth=5.52f*C(1.47f*a)+1.67f*S(2*a);
                }
                float taper=4*u*(1-u), fold=.48f+.38f*C(2*a);
                Vector3 at=center+new Vector3(x,y,depth);
                Vector3 span=polar ? new Vector3(.61f*C(a),3.84f+1.65f*C(2*a),1.3f*S(a))
                    : new Vector3(.55f*S(a),2.3f*C(a),2.9f*S(a));
                Color hue=Color.Lerp(ice,dusk,.5f+.5f*S(a));
                for(int k=0;k<12;k++)
                {
                    float v=R();
                    v=k<3 ? v*v*.19f : v;
                    float r=.056f+.32f*R()+v*.18f;
                    float curl=.075f*S(21*u+phase+5*v)+.049f*C(39*u-4*v);
                    v+=curl+.08f*Bell();
                    Vector3 p=at+span*(v*fold)+new Vector3(Bell(),Bell(),Bell())*r;
                    Color c=k==0 && !polar ? sun : Color.Lerp(hue,Pearl,k<2?.49f:.08f);
                    float shine=(k==0 ? .90f : k<4 ? .48f : .40f*(1-.65f*v))*
                        (.68f+.29f*S(29*u+phase+v*3));
                    VistaDot(p,c,taper*shine,Range(1.04f,1.68f),31,18,phase,new Vector2(u,v));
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
                float axis=22+3.3f*j+2.15f*kink;
                float depth=center.z+8.2f*S(a+phase)+2.6f*C(2*a);
                float width=2.9f+2.1f*C(3*a+phase);
                Color hue=Color.Lerp(cool,violet,.5f+.5f*kink);
                for(int k=0;k<14;k++)
                {
                    float v=R();
                    v=(k<5 ? v*v*.34f : v)+.066f*S(21*a+phase+v*2)+.09f*Bell();
                    float dust=.13f+.49f*R();
                    float radius=axis+v*width+dust*Bell();
                    var p=new Vector3(center.x+radius*x,center.y+radius*(.76f*y+.24f*x)+dust*Bell(),
                        depth+3.9f*v*kink+dust*Bell());
                    float shine=(k==0 ? .81f : k<5 ? .39f : .28f*(1-.54f*v))*
                        (.63f+.31f*C(13*a+phase+v*5));
                    Color c=k==0 && j%2==0 ? warm : Color.Lerp(hue,Pearl,k<2?.35f:0);
                    VistaDot(p,c,shine*4*u*(1-u),Range(1.13f,1.68f),31,18,-phase,new Vector2(u,v));
                }
            }
        }
    }

    // Blend the overlapping domes before lighting them. Sample both the
    // illuminated contour and its turning face, with parallax between them.
    void CloudRims(int variant,float spread)
    {
        Color shadow=RGB(variant==0?0x657eb0:variant==1?0x92677d:0x4e6093);
        Color gleam=RGB(variant==0?0xffecd7:variant==1?0xffe9c1:0xc1e8ff);
        Color scatter=RGB(variant==0?0xb3cedc:variant==1?0xefad91:0x85a3d4);
        var lobes=new Vector3[24]; // Horizontal position, altitude, radius.
        for(int j=0;j<18;j++)
        {
            bool high=j>=13;
            float phase=.51f+2.39f*j, side=j%2==0?1:-1, lift=high?-1:1;
            float depth=(high ? 15+18*(j-13) : 9+6.72f*j)+1.05f*S(phase);
            var center=SurveyFlightPath.At(Place.Sky,depth);
            float breadth=1.11f+.21f*C(phase*.59f);
            float tower=high?.78f:.91f+.27f*S(phase*.7f);
            for(int n=0;n<8;n++)
            {
                float x=n*1.84f+Range(-.21f,.21f);
                float r=Range(1.32f,2.12f);
                float y=.25f*S(.91f*x+phase)+.67f*C(.46f*x-phase)+.174f*x;
                lobes[n*3]=new Vector3(x,y,r);
                for(int k=1;k<=2;k++)
                {
                    float a=Range(.24f,1.18f)*(k==1 ? -1 : 1);
                    lobes[n*3+k]=new Vector3(x+.74f*r*S(a),y+.68f*r*C(a),r*Range(.29f,.56f));
                }
            }
            int samples=high?303:469;
            for(int i=0;i<samples;i++)
            {
                float u=(i+R())/samples, x=12.88f*u;
                float lip=-5, facing=0;
                foreach(var lobe in lobes)
                {
                    float dx=(x-lobe.x)/lobe.z;
                    if(Mathf.Abs(dx)>1.6f) continue;
                    // Rounded crown with a smooth skirt, avoiding vertical
                    // cuts where a small secondary lobe ends.
                    float height=lobe.y+lobe.z*(1-dx*dx*(.60f+.14f*dx*dx));
                    float blend=Mathf.Clamp01(.5f+(height-lip)/.68f);
                    lip=Mathf.Lerp(lip,height,blend)+.34f*blend*(1-blend);
                    facing=Mathf.Lerp(facing,Mathf.Clamp01(.64f-.76f*dx),blend);
                }
                float eddy=S(4.1f*x+phase+.58f*S(6.4f*x))+.28f*C(13*x-phase);
                float y=lift*((high?-6.74f:-5.45f)+lip*tower+.044f*eddy+.31f*S(phase));
                float z=1.67f*C(.38f*x+phase)-.21f*x+.13f*eddy;
                float facingSun=facing*(.65f+.35f*S(1.58f*x+phase));
                float strength=Mathf.Clamp01(5*u*(1-u))*(high?.69f:1f);
                float roll=.5f+.5f*S(1.26f*x+phase+.44f*eddy);
                float width=1.95f+.92f*roll;
                var at=center+new Vector3(side*(x*breadth+spread-(high?.2f:3.61f)),y,z);
                // A grazing contour and two receding folds. Keep their total
                // sample count close to the old single ridge.
                for(int k=0;k<14;k++)
                {
                    float a=R(); a=k<2?.18f*a:k<7?.83f*a:1.54f*a;
                    float v=1-C(a), turn=S(a);
                    float billow=.5f+.5f*C(2.79f*x+phase+1.93f*turn+.67f*S(6.5f*x+phase));
                    float back=k<9 ? 0 : 1;
                    float haze=.022f+.12f*turn+.11f*v;
                    float curl=.16f*S(2.17f*x+phase+5.3f*a)+.32f*(billow-.5f);
                    var p=at+new Vector3(.56f*turn*S(x)+haze*Bell(),
                        lift*(-width*v+turn*curl+haze*Bell()+back*(.97f*billow-.42f)),
                        -width*turn+(.07f+.28f*turn)*Bell()+curl+back*(1.37f+.47f*roll));
                    float rim=1/(1+11*v);
                    float shine=(.19f+.19f*roll+.22f*rim+.51f*rim*facingSun+.24f*turn*billow)
                        *Mathf.Clamp01(1-.94f*v)*(.92f-.22f*back);
                    Color tint=Color.Lerp(Color.Lerp(scatter,shadow,turn),gleam,rim*(.14f+.83f*facingSun));
                    VistaDot(p,tint,shine*strength,Range(.85f,1.55f),31,19,
                        high?-phase:phase,new Vector2(u,v));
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
            float wave=turn+strand*.093f;
            float plume=.06f+.55f*R()*R();
            float x=(4.6f+1.6f*spread)*S(wave)+.42f*S(.46f*z)+plume*Bell();
            float y=-2.34f+.96f*C(wave)+.46f*S(3*wave)+.24f*S(.69f*z+strand*.59f);
            var p=SurveyFlightPath.At(Place.Cosmos,z)+new Vector3(x,y+plume*Bell(),0);
            float flare=Mathf.Pow(R(),18);
            var pigment=Color.Lerp(blue,pink,.5f+.5f*S(.17f*z+strand*.32f));
            VistaDot(p,Color.Lerp(pigment,Pearl,flare),(.20f+.67f*flare)*(.96f-plume),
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
            Vector3 At(int k) => heart+tilt*new Vector3(shape[k].x,shape[k].y,.28f*C(k*1.77f))*1.29f;
            Color tint=kind==0?Ice:kind==1?Straw:Lilac;
            for(int k=0;k<shape.Length;k++)
            {
                int start=kind==2 && k>=3 ? 1 : k-1;
                if (k>0)
                    for(int i=0;i<224;i++)
                    {
                        float u=R();
                        var p=Vector3.Lerp(At(start),At(k),u)+new Vector3(Bell(),Bell(),Bell())*.012f;
                          VistaDot(p,tint,.32f,.82f,31,13,phase,new Vector2(k-1+u,0));
                    }
                if(kind==0 && k==7) continue;
                for(int i=0;i<132;i++)
                {
                    float r=.016f+.33f*Mathf.Pow(R(),4);
                    var p=At(k)+new Vector3(Bell(),Bell(),Bell())*r;
                    VistaDot(p,Color.Lerp(Pearl,tint,r*3),.68f/(1+14*r),
                        Range(.71f,1.15f),31,13,phase,new Vector2(k,1));
                }
            }
        }
    }

    // Wind shears the bright lip of each lower cloud into breaking curls.
    void RollingBanks(float spread)
    {
        Color shadow=RGB(0x8296c7), rim=RGB(0xffdfcb);
        for(int j=0;j<12;j++)
        {
            float z=6.5f+7.35f*j, phase=j*2.26f, side=j%2==0?1:-1;
            var h=SurveyFlightPath.At(Place.Sky,z)+new Vector3(side*(3.83f+spread),-1.92f+.64f*S(phase),0);
            for(int k=0;k<4320;k++)
            {
                float u=Signed(), angle=Range(-.34f,4.59f);
                float a=angle+.64f*S(4*u+phase)+.33f*Bell();
                float radius=(1.71f-.32f*angle)*(.88f+.30f*C(7*u+phase))+.11f*Bell();
                Vector3 p=h+new Vector3(side*(4.8f*u+radius*C(a)),radius*S(a)-.61f*u*u,
                    3.2f*u+1.75f*C(2*u)+.39f*Bell());
                float w=(1-u*u)*(.53f+.47f*S(a));
                VistaDot(p,Color.Lerp(shadow,rim,w),.10f+.34f*w,Range(.78f,1.41f),
                    31,14,phase,new Vector2(u,angle));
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
            var center=SurveyFlightPath.At(Place.Sky,z)+new Vector3(side*(5.18f+spread),1.80f+1.02f*C(phase+1.59f),0);
            float scale=Range(.76f,1.28f);
            void Suspend(Vector3 d,Color c,float intensity,float radius)
            {
                VistaDot(center+scale*d,c,intensity,radius,31,15,phase,new Vector2(d.x*scale,d.y*scale));
            }
            for(int k=0;k<6900;k++)
            {
                float a=Range(0,Tau), h=Range(-1.42f,Mathf.PI*.5f);
                float rib=Mathf.Pow(.5f+.5f*C(14*a),9);
                float r=C(h)*(.91f+.17f*S(h))*(1-.054f*rib);
                float y=1.11f*S(h)-.23f*Mathf.Pow(Mathf.Max(0,-S(h)),3);
                float shine=.35f+.62f*Mathf.Max(0,-side*C(a))+.26f*rib;
                var hue=Color.Lerp(gold,silk,.5f+.5f*C(7*a));
                Suspend(new Vector3(r*C(a),y,r*S(a)),hue,shine*Range(.31f,.81f),.93f);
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
