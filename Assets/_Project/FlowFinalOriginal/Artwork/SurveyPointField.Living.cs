namespace FlowFinalOriginal
{
using ProjectionHabitats;
using UnityEngine;

internal sealed partial class SurveyPointField
{
    // Detail kinds 24..31 occupy the remaining five-bit motion slots.
    // The projector's reach layers use the upper bits, as before.
    void AddLivingDetails(Place place,MindSpaceProfile profile)
    {
        if (place==Place.Forest || place==Place.Marsh)
            GroveDetails(place,profile.Variant,profile.Spread);
        else if (place==Place.Sea || place==Place.Grotto)
            TideDetails(place,profile.Variant,profile.Spread);
        else HaloDetails(place,profile.Variant,profile.Spread);
        if(place==Place.Marsh && profile.Variant==1) ReedReflections(profile.Spread);
        if(place==Place.Marsh && profile.Variant==2) DriftPetals();
        if(place==Place.Grotto && profile.Variant==1) MineralPools();
        if(place==Place.Forest || place==Place.Grotto) CrepuscularShafts(place,profile.Variant);
        if(place==Place.Sea) PelagicJourney(profile.Variant,profile.Spread);
        else if(place==Place.Grotto) KarstJourney(profile.Variant,profile.Spread);
        else if(place==Place.Forest || place==Place.Marsh) WoodlandJourney(place,profile.Variant,profile.Spread);
        else CelestialJourney(place,profile.Variant,profile.Spread);
    }

    void VistaDot(Vector3 p,Color c,float brightness,float radius,int kind,float flex,float group,Vector2 local=default)
    {
        grains.Add(new Grain {
            position=p,radius=radius,ink=new Vector4(c.r,c.g,c.b,brightness),
            behaviour=new Vector4(kind,flex,R(),group),ellipse=new Vector4(0,0,local.x,local.y)
        });
    }

    // A grove is built in the same metre-space as the surveyed terrain. In
    // particular the water flecks turn with the brook, not with the viewer.
    void GroveDetails(Place place,int variant,float spread)
    {
        bool forest=place==Place.Forest, water=variant==1;
        float last=SurveyFlightPath.DistanceAt(place,32)+22;
        Color ember=RGB(0xffdd8c), mist=RGB(0xacd8cf);
        for(float z=2.7f;z<last;z+=5.4f)
        {
            for(int side=-1;side<=1;side+=2)
            {
                float station=z+Range(-1.3f,1.3f);
                float axis=SurveyFlightPath.At(place,station).x;
                if(forest)
                {
                    // Flexible ends hang down from a bough on either bank.
                    float x=axis+side*Range(3.2f,6);
                    if(water) x=CreekPath(station)+side*(CreekWidth(station,spread)+Range(1.1f,2.4f));
                    var root=new Vector3(x,ForestAnswerFloor(variant,spread,x,station)
                        +Range(4.9f,6.6f)+(variant==2 ? 1.35f:0),station);
                    GroveBough(root,-side,water?mist:SunMoss);
                }
                else
                {
                    for(int j=0;j<3;j++)
                    {
                        float depth=station+Signed()*.51f;
                        float x=axis+side*Range(1.45f,4.6f);
                        if(water) x=WaterCourse(depth)+side*(1.29f+1.25f*spread+Range(.03f,1.03f));
                        float y=water?-1.69f:variant==2?FlowerSlope(x,depth):Floor(x,depth);
                        float h=water?Range(2.05f,3.37f):variant==2?Range(.72f,1.47f):Range(1.36f,2.25f);
                        GrovePlume(new Vector3(x,y,depth),h,variant);
                    }
                }
            }

            // Broken transverse reflections or moving flecks of leaf-filtered light.
            for(int j=0;j<54;j++)
            {
                float depth=z+Range(-2.7f,2.7f);
                float axis=SurveyFlightPath.At(place,depth).x;
                float width=water?(forest?CreekWidth(depth,spread):1.2f+1.25f*spread):5.1f;
                if(water) axis=forest?CreekPath(depth):WaterCourse(depth);
                float x=axis+Signed()*.89f*width;
                float phase=Range(0,Tau);
                float span=water?Range(.11f,.53f):Range(.3f,1.14f);
                Color hue=water?Color.Lerp(mist,Silk,R()):forest?Color.Lerp(FernGreen,SunMoss,R()):Color.Lerp(Olive,Straw,R());
                for(int k=0;k<19;k++)
                {
                    float u=2*(k+R())/19-1;
                    float xx=x+span*u,zz=depth+(water?.047f*Bell()+.106f*u*S(phase):.42f*Bell());
                    float y=forest?ForestAnswerFloor(variant,spread,xx,zz):water?-1.74f:
                        variant==2?FlowerSlope(xx,zz):Floor(xx,zz);
                    if(!water) y+=.02f+.082f*R();
                    VistaDot(new Vector3(xx,y+.024f,zz),hue,(.26f-.16f*u*u)*Range(.5f,1.05f),
                        Range(.63f,1.06f),25,water?1:0,phase);
                }
            }

            // Fireflies linger above openings. A few moths cross the route
            // obliquely, their wings hinging around a single moving thorax.
            float center=SurveyFlightPath.At(place,z).x;
            var light=water?mist:ember;
            for(int j=0;j<120;j++)
            {
                float x=center+Signed()*6.5f;
                float depth=z+Signed()*2.7f;
                float y=forest?ForestAnswerFloor(variant,spread,x,depth):
                    water?-1.7f:variant==2?FlowerSlope(x,depth):Floor(x,depth);
                var origin=new Vector3(x,y+Range(.45f,4.85f),depth);
                float phase=Range(0,Tau);
                VistaDot(origin,light,Range(.26f,.87f),Range(.82f,1.88f),26,0,phase);
                VistaDot(origin,light,.11f,2.46f,26,0,phase);
            }
            if(R()<.77f)
            {
                float x=center+(R()<.5f?1:-1)*Range(1.2f,2.85f);
                float y=forest?ForestAnswerFloor(variant,spread,x,z)+Range(1.95f,3.06f):
                    water?Range(.28f,1.4f):variant==2?FlowerSlope(x,z)+1.66f:Floor(x,z)+2.37f;
                GroveWings(new Vector3(x,y,z),water?RGB(0x97e0dc):variant==2?RGB(0xffb384):Silk);
            }
        }
    }

    void GrovePlume(Vector3 foot,float height,int variant)
    {
        float phase=Range(0,Tau),lean=Range(.11f,.30f)*height;
        var tip=foot+new Vector3(lean,height,.08f*height*C(phase));
        for(int i=0;i<41;i++)
        {
            float u=i/40f;
            var p=Vector3.Lerp(foot,tip,u)+Vector3.left*(lean*u*(1-u));
            VistaDot(p,Color.Lerp(Moss,DryReed,u),.47f,.74f,24,u*u,phase);
        }
        if(variant==2)
        {
            Color tint=R()<.4f?PetalCream:R()<.46f?PetalPink:Cornflower;
            float radius=Range(.116f,.20f);
            for(int j=0;j<9;j++)
            {
                float a=j*Tau/9+phase;
                var axis=new Vector3(C(a),.68f*S(a),.73f*S(a));
                var tangent=new Vector3(-S(a),.68f*C(a),.73f*C(a));
                for(int k=0;k<17;k++)
                {
                    float q=R(),v=Signed()*.33f*S(q*Mathf.PI);
                    var p=tip+radius*((.12f+.88f*q)*axis+v*tangent+Vector3.up*(q*q*.19f));
                    VistaDot(p,tint,.61f+.19f*q,.78f,24,1,phase);
                }
            }
            for(int j=0;j<15;j++)
                VistaDot(tip+new Vector3(Signed(),Signed(),0)*.033f,Straw,.94f,.85f,24,1,phase);
            return;
        }
        // Individual hanging awns grow along the curved rachis.
        float length=height*(variant==1?.30f:.26f);
        for(int j=0;j<18;j++)
        {
            float q=j/18f,a=phase+2.4f*j;
            var rib=tip+length*new Vector3(.21f*q+.68f*q*q,.84f*q-.34f*q*q*q,.17f*q*S(phase));
            float extent=length*(.12f+.25f*S(3.14f*q))*(1-.38f*q);
            for(int k=0;k<10;k++)
            {
                float v=(k+R())*.10f;
                var p=rib+extent*v*new Vector3(.55f+.55f*C(a),.65f-.89f*v+.41f*C(a),.48f*S(a));
                VistaDot(p,Color.Lerp(variant==1?Silk:Straw,Pearl,v),
                    Range(.49f,.84f),.81f,24,1+.22f*q,phase);
            }
        }
    }

    void GroveBough(Vector3 root,int side,Color tint)
    {
        float phase=Range(0,Tau);
        var end=root+new Vector3(side*Range(1.55f,2.95f),Range(-.79f,-.25f),Range(-1.65f,1.65f));
        for(int j=0;j<105;j++)
        {
            float u=j/104f;
            var p=Vector3.Lerp(root,end,u)+Vector3.up*(.17f*S(u*3.14f));
            VistaDot(p,Bark,.37f,.72f,24,-.15f*u,phase);
        }
        for(int j=0;j<8;j++)
        {
            float u=(j+R())/8;
            Vector3 start=Vector3.Lerp(root,end,u)+Vector3.up*(.17f*S(u*3.14f));
            float length=Range(.57f,1.82f);
            for(int k=0;k<11;k++)
            {
                float v=k/11f;
                var joint=start+length*new Vector3(.08f*S(3.7f*v),-v,.08f*v*C(j));
                float width=(1-.51f*v)*Range(.14f,.29f);
                float a=phase+2.4f*k+j;
                var mid=new Vector3(.79f*C(a),-.54f,.79f*S(a));
                var sideLeaf=new Vector3(-S(a),.45f,C(a));
                for(int n=0;n<12;n++)
                {
                    float f=(n+R())/12;
                    var leaf=joint+width*(mid*f+sideLeaf*(.26f*Signed()*S(3.14f*f)));
                    VistaDot(leaf,Color.Lerp(FernGreen,tint,f),.30f+.28f*f,.78f,24,-(.15f*u+.57f*v),phase);
                }
            }
        }
    }

    void GroveWings(Vector3 origin,Color hue)
    {
        float phase=Range(0,Tau),span=Range(.13f,.22f);
        for(int side=-1;side<=1;side+=2)
        {
            for(int j=0;j<115;j++)
            {
                float a=j*Tau/115;
                float r=(.74f+.26f*C(3*a+.35f))*(R()<.4f?1:Mathf.Sqrt(R()));
                Vector2 wing=new Vector2(side*(.56f+.52f*r*C(a)),.53f*r*S(a)+.14f*r*C(a))*span;
                VistaDot(origin,Color.Lerp(hue,Pearl,r*r),.48f+.25f*r,.77f,26,1,phase,wing);
            }
        }
    }

    // Geometry lives in the same metre-scale volumes as the reef, vault and
    // basalt shelf. The signed phases keep a whole animal on a common clock.
    void TideDetails(Place place, int variant, float spread)
    {
        if (place == Place.Sea)
        {
            bool reef = variant == 1;
            if (variant > 1) return;
            for (int i = 0; i < (reef ? 9 : 6); i++)
            {
                float z = reef ? 8.4f + 9.5f*i : 9.8f + 14.7f*i;
                int side = (i & 1)==0 ? -1 : 1;
                float phase = 1.41f + 2.4f*i;
                Vector3 p = SurveyFlightPath.At(place,z);
                if (reef)
                {
                    // Follow the edge of a coral shelf in a loose, rising school.
                    p += new Vector3(side*2.5f, .89f+.41f*S(phase), 0);
                    for (int j=0;j<9;j++)
                    {
                        float delay = j*.40f;
                        Vector3 offset = new Vector3(side*delay, .48f*Bell()+.28f*S(delay), .84f*Bell()+.48f*delay);
                        TideFish(p+offset, -side, j==0?.91f:Range(.42f,.78f), phase+.13f*delay, (i+j)%4==0);
                    }
                }
                else
                {
                    p += new Vector3(side*(2.28f+.51f*C(phase)),1.48f+.45f*C(phase),0);
                    TideRay(p,-side,Range(.88f,1.16f),phase);
                }
            }
            // Air pearls detach from a contour of the seabed; offset their
            // clocks so the delicate chains open out as they ascend.
            for (int i=0;i<21;i++)
            {
                float z=4.9f+i*4.27f, x=(i%2==0?1:-1)*Range(2.05f,4.8f);
                Vector3 anchor=SurveyFlightPath.At(place,z);
                anchor+=new Vector3(x,reef ? ReefDepth(x,z,Mathf.Lerp(.74f,1.31f,spread)) : -2.6f,0);
                for (int bead=0;bead<22;bead++)
                {
                    float phase=Range(.01f,Tau), r=Range(.013f,.053f), bend=.11f*Bell();
                    Vector3 centre=anchor+new Vector3(bend,.12f,.23f*Bell());
                    for(int k=0;k<15;k++)
                    {
                        float a=Range(0,Tau);
                        VistaDot(centre+r*new Vector3(C(a),S(a),0),Ice,.09f+.38f*Mathf.Pow(Mathf.Abs(S(a+.7f)),5),.68f,28,-1,phase);
                    }
                }
            }
            return;
        }
        if (place != Place.Grotto) return;
        if (variant == 0)
        {
            for (int i=0;i<13;i++)
            {
                float z=6.0f+7.03f*i;
                float side=(i%2==0?1:-1);
                Vector3 p=SurveyFlightPath.At(place,z);
                p.x+=side*Range(2.45f,3.94f);
                p.y=Floor(p.x,z)-.18f;
                for(int j=0;j<6;j++)
                {
                    float yaw=j*2.4f+.7f*i;
                    float reach=j==0 ? 0 : Range(.29f,.72f);
                    Vector3 radial=new Vector3(C(yaw),0,S(yaw));
                    TidePrism(p+reach*radial, (Vector3.up+radial*reach).normalized,
                        j==0 ? Range(1.64f,2.63f) : Range(.46f,1.74f),
                        Color.Lerp(Teal,Lilac,.5f+.5f*C(.7f*i+1.2f*reach)), z*.38f+reach);
                }
            }
        }
        else if (variant==1)
        {
            for(int i=0;i<19;i++)
            {
                float z=4.7f+4.84f*i, sign=i%2==0?-1:1;
                float x=sign*Range(.33f,.64f)*VaultWidth(z,spread);
                Vector3 p=SurveyFlightPath.At(place,z)+new Vector3(x,0,0);
                float y=VaultCeiling(x,z,VaultWidth(z,spread));
                // An off-centre comb of thin, fluted stalactites. Each wet
                // tip releases a separate drop onto the stone below.
                for(int j=0;j<7;j++)
                {
                    Vector3 d=p+new Vector3(.11f*Bell(),0,.23f*(j-3));
                    float h=Range(.29f,1.75f), phase=Range(.02f,Tau);
                    float baseY=y-h, floor=-2.20f+.14f*S(.74f*x+.22f*d.z);
                    for(int k=0;k<191;k++)
                    {
                        float u=R(), a=Range(0,Tau);
                        float r=(.013f+.11f*u*u)*(.8f+.2f*C(5*a+2*u));
                        VistaDot(d+new Vector3(r*C(a),baseY+h*u,r*S(a)),CreamCalcite,
                            .29f+.45f*Mathf.Abs(S(a)),.84f,28,u,phase);
                    }
                    d.y+=floor;
                    for(int k=0;k<32;k++)
                        VistaDot(d+.012f*new Vector3(Bell(),Bell(),Bell()),Pearl,.68f,1.10f,29,baseY-floor,phase,new Vector2(k/32f,0));
                    for(int k=0;k<50;k++)
                    {
                        float a=Range(0,Tau);
                        VistaDot(d,PoolLight,.53f,.98f,29,-.26f,phase,new Vector2(C(a),S(a)));
                    }
                }
            }
        }
        else
        {
            for(int i=0;i<8;i++)
            {
                int side=i%2==0 ? 1 : -1;
                float z=10.7f+11.9f*i;
                float phase=Range(.1f,Tau);
                // Runnels break over the ledge, fan into fine droplets, then
                // form a shallow, wind-broken reflection on the lake.
                for(int j=0;j<23;j++)
                {
                    float u=(j-11)/11f, pz=z+u*1.62f;
                    float bank=LakeShore(pz,side,spread);
                    float height=2.85f+.77f*C(z*.19f)+.42f*C(u*3.1f);
                    float width=Range(.91f,1.35f), band=.48f+.38f*C(10*u+phase)+.13f*C(31*u);
                    for(int k=0;k<205;k++)
                    {
                        float phi=Range(.01f,Tau);
                        Vector3 p=new Vector3(bank-side*(.035f+.046f*Bell()),LakeLevel,pz+.046f*Bell());
                        VistaDot(p,Color.Lerp(PoolLight,Pearl,R()),band*.84f,.95f,29,height,-phi,
                            new Vector2(-side*width, .12f*Bell()));
                    }
                    for(int k=0;k<88;k++)
                    {
                        Vector3 p=new Vector3(bank-side*width,LakeLevel,pz+.08f*Bell());
                        float a=Range(0,Tau);
                        VistaDot(p,Ice,.31f+.53f*band,.99f,29,-Range(.14f,.78f),-Range(.02f,Tau),new Vector2(C(a),S(a)));
                    }
                }
            }
        }
    }

    void TidePrism(Vector3 foot,Vector3 axis,float h,Color tint,float phase)
    {
        Vector3 across=Vector3.Cross(axis,Vector3.forward).normalized;
        Vector3 depth=Vector3.Cross(axis,across);
        Vector3 peak=foot+h*(axis+.035f*across);
        for(int face=0;face<6;face++)
        {
            float a=face*Tau/6+phase, r=.148f*h;
            Vector3 sideA=(C(a)*across+S(a)*depth)*r;
            Vector3 sideB=(C(a+Tau/6)*across+S(a+Tau/6)*depth)*r;
            float shoulder=.68f+.068f*S(a);
            float value=.31f+.58f*Mathf.Abs(C(a+.36f));
            for(int k=0;k<93;k++)
            {
                float v=R(), u=k<43 ? 0 : R();
                Vector3 side=Vector3.Lerp(sideA,sideB,u);
                Vector3 waist=foot+axis*(h*shoulder)+side;
                Vector3 point=v<.71f ? Vector3.Lerp(foot+side,waist,v/.71f) : Vector3.Lerp(waist,peak,(v-.71f)/.29f);
                VistaDot(point,Color.Lerp(tint,Pearl,v*v*.65f),value*(k<43?1f:.34f),.94f,28,v,phase);
            }
        }
    }

    void TideRay(Vector3 origin, int direction, float scale, float phase)
    {
        Color indigo=RGB(0x648ba1), light=RGB(0xb7ebe4);
        // Span and chord retained per grain let a stroke propagate from
        // the muscular shoulder to the long, swept wingtips.
        void Skin(float x,float y,float span,Color colour,float opacity,float radius)
        {
            var p=origin+scale*new Vector3(direction*(x+.18f*span),y+.44f*span,.91f*span-.16f*x);
            VistaDot(p,colour,opacity,radius,27,direction*scale,phase,new Vector2(x,span));
        }
        for(int i=0;i<5230;i++)
        {
            float u=Signed(), wing=Mathf.Abs(u), span=2.48f*u;
            float front=.93f-1.52f*wing*wing-.071f*C(wing*7);
            float rear=-1.18f+.66f*wing+.17f*S(wing*5.23f);
            float v=i%7==0 ? 1 : i%7==1 ? 0 : R();
            float x=Mathf.Lerp(front,rear,v);
            float thick=.25f*Mathf.Exp(-wing*5)*S(v*Mathf.PI);
            float y=(R()>.52f ? 1 : -1)*thick+.095f*S(v*3.14f)*(1-wing);
            float sheen=.45f+.37f*S(v*4f)+.18f*C(wing*8);
            bool spot=S(37*x+1.4f*C(12*span))*S(22*span+2.1f*S(x*13))>.83f;
            bool edge=v==1 || v==0;
            Skin(x,y,span,edge || spot ? light : Color.Lerp(indigo,Ice,sheen),
                edge ? .81f : spot ? .95f : .24f+.42f*sheen,.87f);
        }
        // Cephalic fins curl forward on either side of the mouth.
        for(int side=-1;side<=1;side+=2)
        {
            for(int i=0;i<207;i++)
            {
                float u=R(), a=Range(0,Tau);
                float radius=.095f*(1-.45f*u);
                Skin(.72f+.51f*u,.09f*S(u*4)+radius*C(a),
                    side*(.39f-.13f*u*u)+radius*S(a),light,.57f,.87f);
            }
        }
        for(int k=0;k<233;k++)
        {
            float u=k/233f;
            Skin(-1.05f-2.01f*u, .12f*u*u,.11f*S(u*6)*u,Ice,.65f-.34f*u,.83f);
        }
    }

    void TideFish(Vector3 centre,int direction,float length,float phase,bool golden)
    {
        Color hue=golden ? RGB(0xe3b47c) : RGB(0x76cfc9);
        Color rim=golden ? RGB(0xffe5af) : RGB(0xc3eff2);
        for(int k=0;k<528;k++)
        {
            float u=Signed(), a=Range(0,Tau);
            float r=Mathf.Sqrt(1-u*u)*(.88f+.23f*u);
            float x=.405f*u, y=.218f*r*C(a), z=.071f*r*S(a);
            float stripe=.5f+.5f*C(x*41+2.3f*y+1.6f*C(y*8));
            float shine=1-Mathf.Abs(S(a));
            if(k>=420)
            {
                float v=R(), fork=Signed();
                x=-.32f-v*(.19f+.13f*Mathf.Abs(fork));
                y=.159f*v*fork; z=.011f*Signed(); shine=.55f;
            }
            else if(k>=350)
            {
                float slope=R();
                x=.09f-.34f*slope;
                y=(k%2==0 ? 1 : -1)*(.172f+.10f*slope*R());
                z=.016f*Signed(); shine=.85f;
            }
            Vector3 p=centre+length*new Vector3(direction*x,y+.065f*x,z-.25f*x);
            VistaDot(p,Color.Lerp(hue,rim,shine),(.48f+.40f*shine)*(.47f+.53f*stripe),
                .92f,27,direction*length,-phase,new Vector2(x,y));
        }
        VistaDot(centre+length*new Vector3(.25f*direction,.076f,-.13f),Pearl,1.42f,1.53f,
            27,direction*length,-phase,new Vector2(.25f,.06f));
    }

    // Flocks and curtains are built in metres along the same path as the
    // banks. Their movement clock is shared with the visitor's chosen wind.
    void HaloDetails(Place place, int variant, float spread)
    {
        if (place==Place.Sky)
        {
            HaloClouds(variant,spread);
            return;
        }
        if (variant==1) HaloPole(spread);
        else if (variant==0) HaloSpiral(spread);
        else HaloClusters(spread);
        HaloMeteors(variant);
        // Folded curtains pass below the traveller. The path crosses layers at
        // independent depths, leaving the hero planet and galaxy unobstructed.
        int bands=variant==1 ? 1 : 4;
        for(int layer=0;layer<bands;layer++)
        {
            float z=variant==1 ? 23 : 24+layer*32;
            for(int i=0;i<16800;i++)
            {
                float u=Signed(), strand=R(), edge=Bell();
                float weave=3.4f*u+.74f*layer;
                float fold=S(weave+strand*.94f);
                float y=-10.7f+3.7f*fold+u*2.8f+edge*(.10f+.45f*strand);
                var p=new Vector3(u*25,y,z+3.8f*C(weave)+6.3f*strand+edge*.63f);
                Color tint=Color.Lerp(Teal,Lilac,.5f+.5f*S(weave+strand*1.8f));
                float energy=.08f+.37f*(1-strand)*(1-strand);
                VistaDot(p,tint,energy*Range(.37f,1),Range(.64f,1.48f),31,3,layer,new Vector2(u,strand));
            }
        }
    }

    void HaloClouds(int variant,float spread)
    {
        bool night=variant==2;
        Color rim=night ? RGB(0x95c7dc) : variant==1 ? RGB(0xffdfa3) : RGB(0xffdfd5);
        Color veil=night ? RGB(0x9179c5) : variant==1 ? RGB(0xc98d6d) : RGB(0x98afce);
        // Brushes vary in depth, with narrower luminous edges near the
        // foot of the aurora and stratified filaments in the daylight sky.
        for(int band=0; band<5; band++)
        {
            float z=25+19.5f*band;
            Vector3 basePoint=SurveyFlightPath.At(Place.Sky,z);
            float phase=band*2.37f;
            float direction=band%2==0 ? -1 : 1;
            for (int i=0;i<7600;i++)
            {
                float u=Signed(), h=R(); h*=h;
                float amp=.5f+.5f*C(6*u+phase+1.12f*S(4*u-phase));
                float x=u*(17+6*spread)+direction*8;
                float bend=S(3.4f*u+phase)+.24f*S(8*u-phase);
                float y=4.9f+2.4f*bend-direction*1.8f*u;
                float depth=6*C(4*u+phase)+.47f*Bell();
                if (night)
                {
                    y+=h*(2.8f+5.1f*amp)+Bell()*.13f;
                    x-=h*1.2f;
                    depth+=2.6f*S(8*u+phase);
                }
                else
                {
                    y+=(.37f+amp)*(Bell()*.25f+1.4f*h)+.28f*S(13*u+phase);
                    x+=2*h;
                }
                float edge=1-u*u;
                float strength=edge*(.25f+.75f*amp)*(1-.78f*h)*Range(.08f,night?.30f:.40f);
                var p=basePoint+new Vector3(x,y,depth);
                VistaDot(p,Color.Lerp(rim,veil,h),strength,Range(.64f,1.23f),30,
                    night ? -2 : -1,phase,new Vector2(u,h));
            }
        }

        // Stagger the flight line in all three axes. Local coordinates
        // follow the bird's anatomy even when the whole flock banks.
        for(int flock=0;flock<5;flock++)
        {
            float z=18+16.6f*flock, side=(flock+variant)%2==0 ? -1 : 1;
            Vector3 lead=SurveyFlightPath.At(Place.Sky,z)
                +new Vector3(side*3.22f,1.17f+.73f*C(flock*2.1f),0);
            for(int j=0;j<(night ? 2 : 3+flock%2);j++)
            {
                float back=(j+1)/2;
                float flank=j%2==0 ? 1 : -1;
                var at=lead+new Vector3(back*flank*2.05f,.32f*Bell()+back*flank*.51f,-back*1.86f+.35f*flank);
                float span=Range(.60f,.82f);
                float phase=flock*1.7f+j*2.38f+.89f*variant;
                for(int k=0;k<435;k++)
                {
                    float u=Signed(), v=Mathf.Abs(u);
                    float along,height,shine;
                    if(k<313)
                    {
                        float feather=R();
                        float chord=(.215f+.08f*S(v*3.8f))*(1-v*v*v);
                        along=.08f+.14f*S(v*3.69f)-.22f*v*v-feather*chord;
                        height=.095f*S(v*4.15f)+.041f*S(feather*3.14f)-.029f*feather+.011f*Bell();
                        shine=.71f-.35f*feather-.12f*v;
                    }
                    else
                    {
                        along=Range(-.49f,.42f);
                        float width=along<-.24f ? -.29f*along : .076f-.10f*Mathf.Abs(along);
                        u*=width;
                        height=.037f*Bell()+.095f*along-.018f;
                        shine=.55f;
                    }
                    var p=at+Vector3.up*(height*span);
                    VistaDot(p,Color.Lerp(veil,Pearl,shine+.25f*R()),shine*Range(.45f,.89f),
                        Range(.82f,1.11f),30,flock,phase,new Vector2(u*span,along*span));
                }
            }
        }
    }

    void HaloPole(float spread)
    {
        Vector4 globe=RingGlobe(spread);
        Vector3 center=new Vector3(globe.x,globe.y,globe.z);
        // The planet occludes the far side of the oval in the shared shader.
        for (int i=0;i<34500;i++)
        {
            float a=R()*Tau, altitude=R(); altitude*=altitude;
            float shell=.61f+.057f*S(3*a)+.023f*S(7*a)+.053f*Bell();
            Vector3 normal=RingPole*C(shell)+(RingEast*C(a)+RingAway*S(a))*S(shell);
            float ray=.52f+.24f*C(11*a)+.16f*C(23*a)+.07f*C(59*a);
            float h=.11f+altitude*(.39f+1.52f*ray);
            Color tint=Color.Lerp(RGB(0x89d6ce),Lilac,altitude);
            VistaDot(center+normal*(globe.w+h),tint,
                (.09f+.40f*ray)*(1-altitude)*Range(.34f,1),Range(.75f,1.36f),
                31,1,a,new Vector2(altitude,ray));
        }
    }

    void HaloSpiral(float spread)
    {
        // Distant tilted disc seen through the nearby Milky Way volume.
        Vector3 core=new Vector3(-14,7,145);
        for (int i=0;i<45700;i++)
        {
            float u=R();
            float a=(i%3)*Tau/3+5.2f*u+.53f*Bell()*(1.35f-u);
            float r=(31+12*spread)*u;
            float x=r*C(a), z=r*S(a);
            var p=core+new Vector3(x, .30f*x+.38f*z+Bell()*(.46f+.74f*u),z);
            float dust=.57f+.43f*S(a*3+23*u);
            var tint=Color.Lerp(Straw,Color.Lerp(Lilac,Ice,dust),Mathf.Clamp01(u*3));
            VistaDot(p,tint,(.29f+.58f*dust)*(1-.68f*u)*Range(.27f,1),
                Range(.80f,1.41f),31,0,a,new Vector2(x,z));
        }
    }

    void HaloClusters(float spread)
    {
        // A pair of torn tidal streams curves around each cluster. The
        // same stations determine the density peaks in OpenClusters.
        for (int j=0;j<13;j++)
        {
            float z=13+10.8f*j, side=j%2==0 ? -1 : 1;
            Vector3 core=SurveyFlightPath.At(Place.Cosmos,z)
                +new Vector3(side*4.52f,2.3f*C(j*2.48f)-.15f,0);
            for(int k=0;k<3130;k++)
            {
                float u=Signed(), a=2.8f*u+1.7f*j;
                float r=(1.15f+2.5f*Mathf.Abs(u))*(.80f+.32f*spread);
                r+=(k%2==0 ? .23f : -.25f)+Bell()*.17f;
                Vector3 p=core+new Vector3(r*C(a),.58f*r*S(a)+u*1.08f+.18f*Bell(),u*4.4f);
                VistaDot(p,Color.Lerp(Ice,Straw,R()*R()),Range(.14f,.40f)*(1-u*u),
                    Range(.61f,1.08f),31,2,j,new Vector2(u,a));
            }
        }
    }

    void HaloMeteors(int variant)
    {
        int count=variant==1 ? 4 : 12;
        for (int j=0;j<count;j++)
        {
            float z=variant==1 ? Range(28,66) : 23+10.3f*j;
            float side=j%2==0 ? -1 : 1;
            Vector3 p=new Vector3(side*Range(9,21),Range(1.3f,11),z);
            for (int k=0;k<515;k++)
            {
                float u=R(); u*=u;
                float drift=(.015f+.19f*u);
                var dust=new Vector3(Bell(),Bell(),Bell())*drift;
                VistaDot(p+dust,Color.Lerp(Pearl,Ice,u),Range(.20f,.75f)*(1-u),
                    Range(.68f,1.18f),31,-1,j,new Vector2(u,side));
            }
        }
    }


    // Small calcite terraces follow the cave floor. Light runs around each
    // lip and is broken up by the shallow water inside it.
    void MineralPools()
    {
        for(int i=0;i<41;i++)
        {
            float z=5.2f+2.07f*i;
            var station=SurveyFlightPath.At(Place.Grotto,z);
            float x=station.x+Range(.4f,2.8f)*(i%2==0?1:-1);
            float phase=Range(0,Tau), size=Range(.77f,1.94f);
            for(int k=0;k<756;k++)
            {
                float a=Range(0,Tau);
                float edge=1+.17f*S(3*a+phase)+.066f*C(7*a)+.034f*C(13*a+phase);
                bool lip=k<402;
                float r=edge*size*(lip?1+.034f*Bell():Mathf.Sqrt(R()));
                float yy=station.y-2.18f+.039f*S(phase)+.05f*(lip?Bell():0);
                var p=new Vector3(x+C(a)*r,yy,z+S(a)*r*.63f);
                VistaDot(p,Color.Lerp(PoolLight,CreamCalcite,lip?.76f:.24f),
                    lip?.63f:.25f,Range(.63f,1.22f),25,1,phase);
            }
        }
    }

    // Loose petals rotate around their own curved centre while a current
    // carries them through the quieter middle of the flower field.
    void DriftPetals()
    {
        for(int j=0;j<390;j++)
        {
            float z=Range(5,91), x=SurveyFlightPath.At(Place.Marsh,z).x+Signed()*5.9f;
            float phase=Range(0,Tau);
            Vector3 p=new Vector3(x,FlowerSlope(x,z)+Range(.73f,4.75f),z);
            float size=Range(.026f,.083f);
            Color colour=j%3==0?PetalPink:j%3==1?PetalCream:Cornflower;
            for(int i=0;i<31;i++)
            {
                float v=R(), u=S(Mathf.PI*v)*.46f*Signed();
                VistaDot(p,colour,.57f,.81f,26,-1,phase,new Vector2(u,v-.5f)*size);
            }
        }
    }

    // Horizontal glints run across just the exposed part of the winding
    // water, separate from the sway of seed heads on the two banks.
    void ReedReflections(float spread)
    {
        float width=1.20f+1.25f*spread;
        for (int i=0;i<1520;i++)
        {
            float z=Range(1,83), x=Signed()*.94f, phase=Range(0,Tau);
            float run=Range(.064f,.47f)*(1-.61f*Mathf.Abs(x));
            Color hue=Color.Lerp(RGB(0x81b3bd),RGB(0xffdfac),.2f+.73f*Mathf.Pow(1-Mathf.Abs(x+.18f),2));
            for(int j=0;j<13;j++)
            {
                float dx=Signed(), dz=z+.018f*Bell()+dx*.03f*S(phase);
                var p=new Vector3(WaterCourse(dz)+width*x+dx*run,-1.713f,dz);
                VistaDot(p,hue,.55f*(1-dx*dx),Range(.72f,1.19f),25,1,phase);
            }
        }
    }

    // Filaments of dust in clearings and mist at openings in the rock.
    // They widen away from their world-space source as they approach the floor.
    void CrepuscularShafts(Place place,int variant)
    {
        bool forest=place==Place.Forest;
        Color tint=forest ? RGB(variant==1?0xb0e4c6:0xffe3a0) :
            RGB(variant==0?0xd1aaff:variant==1?0xc4aa8c:0x80dce1);
        for(int cluster=0;cluster<8;cluster++)
        {
            float z=11.6f+cluster*11.2f;
            Vector3 anchor=SurveyFlightPath.At(place,z);
            float side=(cluster%2==0?1:-1);
            for(int ray=0;ray<11;ray++)
            {
                float phase=Range(0,Tau);
                float lateral=Bell()*.57f;
                Vector3 origin=anchor+new Vector3(side*(3.6f+lateral),forest?6.8f:5.5f,Range(-1,1));
                Vector3 foot=anchor+new Vector3(lateral*1.7f-side*.8f,-1.80f,2*Bell());
                for(int i=0;i<258;i++)
                {
                    float u=R();
                    Vector3 p=Vector3.Lerp(origin,foot,u)+new Vector3(Bell(),0,Bell())*(.055f+.31f*u);
                    float w=S(u*Mathf.PI);
                    VistaDot(p,tint,(.063f+.23f*R())*w,Range(.63f,1.27f),25,-2,phase);
                }
            }
        }
    }
}
}
