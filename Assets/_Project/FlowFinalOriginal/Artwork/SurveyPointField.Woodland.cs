namespace FlowFinalOriginal
{
using ProjectionHabitats;
using UnityEngine;

internal sealed partial class SurveyPointField
{
    // Integrating two eased speed changes keeps position and velocity continuous.
    // Leave the entire question preview untouched, coast past the stag at
    // walking speed, then recover the original pace without a catch-up jump.
    internal static float WoodlandTravelAge(float age,float pace)
    {
        static float Ramp(float t,float duration)
        {
            float u=Mathf.Clamp01(t/duration);
            return duration*u*u*u*(1f-.5f*u)+Mathf.Max(0,t-duration);
        }
        float slow=.29f+.356f*Mathf.Sqrt(Mathf.Clamp01(pace));
        float coast=Ramp(age-7.5f,4.4f)-Ramp(age-15.25f,5.6f);
        return MindSpaceProfile.TravelAge(age-slow*coast,pace);
    }

    // World metres, measured at the contact point. The creek bank is outside
    // the wet margin. The footpath and meadow widen around their own spine.
    internal static Vector4 TrailContact(MindSpaceProfile p)
    {
        bool forest=p.Family==0;
        bool creek=forest && p.Variant==1;
        var place=forest ? Place.Forest : Place.Marsh;
        float ahead=creek ? 4.65f : forest ? 8f : 5.5f;
        float age=forest && !creek ? WoodlandTravelAge(14,p.Pace) : MindSpaceProfile.TravelAge(14,p.Pace);
        float z=SurveyFlightPath.DistanceAt(place,age)+ahead;
        float axis=SurveyFlightPath.At(place,z).x;
        float x=axis+(forest ? 3.05f : -1.76f);
        if(creek)
        {
            float stream=CreekPath(z);
            x=stream+(stream>axis ? -1 : 1)*(CreekWidth(z,p.Spread)+.65f);
        }
        float y=forest ? ForestAnswerFloor(p.Variant,p.Spread,x,z) : Floor(x,z);
        if(!creek) x=axis+(x-axis)*SurveyFlightPath.Width(p.Spread);
        // Divide by the occupied fraction of each point sample's unit box.
        float scale=creek ? .37f/.78f : forest ? 1.74f/.815f : .46f/.83f;
        return new Vector4(x,y,z,scale);
    }

    // Match the *rendered* terrain, including SetWidth's bend about the trail.
    // Evaluate once per answer. A tangent plane keeps all four hooves seated
    // without shearing the head, antlers or trees with the slope.
    internal static Vector4 FootSlope(MindSpaceProfile p,Vector4 foot)
    {
        if (foot.w<=0 || (p.Family!=0 && p.Family!=5) || (p.Family==5 && p.Variant==1))
            return default;
        var place=p.Family==0 ? Place.Forest : Place.Marsh;
        float width=p.Variant==0 ? SurveyFlightPath.Width(p.Spread) : 1;
        float Ground(float x,float z)
        {
            float axis=SurveyFlightPath.At(place,z).x;
            x=axis+(x-axis)/width;
            return p.Family==0 ? ForestAnswerFloor(p.Variant,p.Spread,x,z)
                : p.Variant==2 ? FlowerSlope(x,z) : Floor(x,z);
        }
        float dx=Ground(foot.x+.25f,foot.z)-Ground(foot.x-.25f,foot.z);
        float dz=Ground(foot.x,foot.z+.25f)-Ground(foot.x,foot.z-.25f);
        return new Vector4(2*dx,2*dz,0,0);
    }

    // Use the actual ground functions and a fixed world station for each
    // close study. Distances adapt to the chosen travel speed, not the gaze.
    internal static Vector4 Landmark(MindSpaceProfile p, VistaApparition.Subject subject)
    {
        if (subject is VistaApparition.Subject.Stag or VistaApparition.Subject.Hare or VistaApparition.Subject.Mushrooms)
            return TrailContact(p);
        if (subject is not (VistaApparition.Subject.Quartz or VistaApparition.Subject.Blossom or
            VistaApparition.Subject.Falls or VistaApparition.Subject.Fern or VistaApparition.Subject.Coral or
            VistaApparition.Subject.Reed or VistaApparition.Subject.Limestone or VistaApparition.Subject.Wisteria))
            return default;
        Place place=p.Family switch { 0=>Place.Forest,1=>Place.Sea,4=>Place.Grotto,_=>Place.Marsh };
        float station=subject==VistaApparition.Subject.Fern ? 9 : subject==VistaApparition.Subject.Coral ? 11 : 15;
        float ahead=subject==VistaApparition.Subject.Falls ? 10 : subject==VistaApparition.Subject.Blossom ? 4.4f : 6.8f;
        float age=subject==VistaApparition.Subject.Fern ? WoodlandTravelAge(station,p.Pace) :
            MindSpaceProfile.TravelAge(station,p.Pace);
        float z=SurveyFlightPath.DistanceAt(place,age)+ahead;
        Vector3 path=SurveyFlightPath.At(place,z);
        float x=path.x;
        float width=p.Variant==0 ? SurveyFlightPath.Width(p.Spread) : 1f;
        switch(subject)
        {
            case VistaApparition.Subject.Fern:
                return new Vector4(x-1.93f*width,ForestAnswerFloor(0,p.Spread,x-1.93f,z),z,1.09f);
            case VistaApparition.Subject.Wisteria:
                return new Vector4(x+3.7f*width,path.y+4.65f,z,3.35f);
            case VistaApparition.Subject.Coral:
                return new Vector4(x-3.24f,path.y+ReefDepth(-3.24f,z,Mathf.Lerp(.74f,1.31f,p.Spread)),z,2.51f);
            case VistaApparition.Subject.Quartz:
                return new Vector4(x-1.85f*width,Floor(x-1.85f,z)+.19f,z,3.48f);
            case VistaApparition.Subject.Limestone:
                return new Vector4(x-2.43f*width,path.y+4.61f,z,3.93f);
            case VistaApparition.Subject.Falls:
                return new Vector4(LakeShore(z,1,p.Spread)-1.1f,LakeLevel,z,4.2f);
            case VistaApparition.Subject.Reed:
                return new Vector4(WaterCourse(z)-1.57f-1.25f*p.Spread,-1.71f,z,3f);
            default:
                return new Vector4(x+1.62f*width,FlowerSlope(x+1.62f,z),z,1.76f);
        }
    }

    // These are fixed landmarks in the terrain. A winding ground cover ties
    // them together from the first step to the last bend of the camera path.
    void WoodlandJourney(Place place, int variant, float spread)
    {
        bool forest = place == Place.Forest;
        if (!forest && place != Place.Marsh) return;
        float end = SurveyFlightPath.DistanceAt(place, 32) + 18;
        float Ground(float x, float z) => forest ? ForestAnswerFloor(variant, spread, x, z) :
            variant == 2 ? FlowerSlope(x, z) : variant == 1 ? -1.72f : Floor(x, z);
        // Broken bands of fallen leaves, grass or river gravel. Keep a faint
        // floor under the near field where the original entrance used to be.
        int coverage = variant == 0 ? 23400 : 16800;
        for (int i = 0; i < coverage; i++)
        {
            float z = i < 4200 ? Range(-2.5f, 17f) : Range(-2.5f, end);
            float axis = SurveyFlightPath.At(place, z).x;
            float side = R() < .5f ? -1 : 1;
            float offset = Signed() * Range(2.6f, 7.3f);
            bool wet = variant == 1;
            if (wet)
            {
                axis = forest ? CreekPath(z) : WaterCourse(z);
                float edge = forest ? CreekWidth(z, spread) : 1.2f + 1.25f * spread;
                offset = side * (edge + Range(-.38f, 2.8f));
                wet = Mathf.Abs(offset) < edge;
            }
            else if (i % 3 == 0)
                offset = side * (1.35f + .39f * S(.61f*z) + .48f * Bell()) + .5f*S(.36f*z);
            float x = axis + offset;
            float streak = .5f + .5f * C(3.2f*offset + 1.25f*S(.62f*z) + 1.1f*S(.75f*x+.37f*z));
            float y = Ground(x,z) + Range(.004f,.047f);
            Color tint = wet ? Color.Lerp(Brook, Ice, R()) :
                Color.Lerp(forest ? FernGreen : Olive, forest ? SunMoss : Straw, streak * R());
            bool creek=forest && wet;
            VistaDot(new Vector3(x,y,z), tint, Range(.13f,.29f) * (.65f+.93f*streak),
                Range(.68f,1.03f), creek ? 31 : 25, creek ? 35 : wet ? 1 : 0, .45f*z);
        }

        // Stagger small groups at uneven intervals. Alternate banks at bends
        // so the next silhouette appears behind the one passing the viewer.
        float z0 = 4.65f;
        for (int i = 0; i < 9; i++)
        {
            float z = z0 + Range(-.62f,.62f);
            z0 += 9.8f + 1.25f*S(1.7f*i);
            float side = ((i + variant) % 2 == 0) ? 1 : -1;
            float x = SurveyFlightPath.At(place,z).x + side * Range(2.08f,3.1f);
            if (variant == 1)
            {
                if (forest) x = CreekPath(z) + side * (CreekWidth(z,spread) - .63f);
                else x = WaterCourse(z) + side * (.79f + .58f*spread);
            }
            var root = new Vector3(x,Ground(x,z),z);
            float phase = Range(0,Tau);
            if (forest)
            {
                if (variant == 0) TrailFerns(root,phase);
                else if (variant == 1) CreekPads(root,phase,spread);
                else GladeBells(root,phase);
            }
            else
            {
                if (variant == 0) WindSeeds(root,phase);
                else if (variant == 1) BankDragonflies(root,phase);
                else HillBlossoms(root,phase);
            }
        }
        WoodlandLight(place,variant,spread,end);
        PlantStudies(place,variant,spread,end);
    }

    // A breeze travelling along the route is visible three times: in the
    // treetops or meadow heads, among the suspended seeds and on the ground.
    void WoodlandLight(Place place,int variant,float spread,float end)
    {
        bool forest=place==Place.Forest, water=variant==1;
        Color cool=forest ? RGB(0x65cbb6) : variant==2 ? RGB(0x9598ec) : RGB(0x92bd84);
        Color warm=forest ? RGB(0xf5c988) : variant==2 ? RGB(0xff99b6) : RGB(0xffcd83);
        Color tip=forest ? RGB(0xffe8b0) : variant==2 ? RGB(0xffc6ee) : RGB(0xffdfa4);
        float Axis(float z) => !water ? SurveyFlightPath.At(place,z).x : forest ? CreekPath(z) : WaterCourse(z);
        float Width(float z) => !water ? 1.38f : forest ? CreekWidth(z,spread) : 1.20f+1.25f*spread;
        float Ground(float x,float z) => forest ? ForestAnswerFloor(variant,spread,x,z) :
            water ? -1.72f : variant==2 ? FlowerSlope(x,z) : Floor(x,z);

        for(int station=0;station<14;station++)
        for(int side=-1;side<=1;side+=2)
        {
            float z0=(station+.55f)*end/14+Range(-1.3f,1.3f);
            float phase=Range(0,Tau);
            float width=Width(z0);
            // Thin, broken strokes on the actual slopes. Sweep differently
            // on each side instead of drawing parallel rails down the path.
            for(int j=0;j<8;j++)
            {
                float z1=z0+Range(-3.2f,3.2f);
                float length=Range(1.2f,3.85f), turn=Range(-1.15f,1.15f);
                float off=j<3 ? Range(.12f,.97f)*width : width+Range(.05f,3.1f);
                float seed=phase+j*2.4f;
                for(int k=0;k<109;k++)
                {
                    float u=(k+R())/109, v=2*u-1;
                    float z=z1+v*length+.072f*Bell();
                    float x=Axis(z)+side*(off+turn*v+.37f*S(5*u+seed)+.17f*Bell());
                    bool wet=water && Mathf.Abs(x-Axis(z))<Width(z);
                    bool creek=forest && wet;
                    float y=Ground(x,z)+(creek ? .014f : Range(.022f,.094f));
                    Color c=wet ? Color.Lerp(Teal,Ice,R()) : Color.Lerp(cool,warm,.5f+.44f*C(seed));
                    VistaDot(new Vector3(x,y,z),c,(1-v*v)*Range(.22f,.51f),Range(.64f,1.13f),
                        31,creek?35:30,seed,new Vector2(wet?1:0,u));
                }
            }

            // Eddies shed separate streams of pollen. Their arcs are high
            // under the canopy and skim the crests of exposed hills.
            float x0=Axis(z0)+side*(width+Range(.35f,1.6f));
            float yaw=Range(-.62f,.62f);
            float baseY=Ground(x0,z0)+(forest ? Range(2.6f,4.8f) : Range(1.83f,2.99f));
            for(int k=0;k<(forest?104:598);k++)
            {
                float u=R(), v=u*2-1, a=phase+u*5.7f;
                float r=.23f+.37f*u, loose=.032f+.16f*u*u;
                float z=z0+3.45f*v+r*C(a)+loose*Bell();
                float x=x0+v*yaw+r*side*S(a)+.84f*side*v*v+loose*Bell();
                float y=baseY+.88f*C(a+.3f)+.32f*S(2*a)+.29f*v+loose*Bell();
                var c=Color.Lerp(water ? Teal : warm,tip,.5f+.5f*S(2.2f*a));
                VistaDot(new Vector3(x,y,z),c,(1-v*v)*(forest?Range(.12f,.36f):Range(.24f,.68f)),Range(.67f,1.14f),
                    31,31,phase,new Vector2(u,r));
            }
            if(forest)
            {
                // A tapered spray of pendant leaves catches the high light.
                float x=Axis(z0)+side*(width+Range(2.3f,3.36f));
                var root=new Vector3(x,Ground(x,z0)+Range(6.75f,8.45f),z0);
                for(int j=0;j<8;j++)
                {
                    float a=(j+R())/8;
                    float reach=Range(1.1f,2.72f), drop=Range(.63f,2.62f);
                    var branch=new Vector3(-side*reach,.92f*S(a*3.14f),4.6f*(a-.5f));
                    for(int k=0;k<99;k++)
                    {
                        float u=(k+R())/99;
                        float leaf=.18f*S(u*57)*S(u*3.14f);
                        var p=root+branch*u+new Vector3(leaf,-drop*u*u+.052f*Bell(),.16f*S(9*u+phase));
                        var tint=Color.Lerp(cool,warm,.5f+.46f*S(8*a+phase+u));
                        VistaDot(p,tint,Range(.31f,.62f),Range(.72f,1.14f),
                            31,32,phase+a,new Vector2(-u*u,Mathf.Abs(leaf)));
                    }
                }
            }
            else
            {
                // Each stalk is rooted at a different point on the hill.
                // The ear bends with its stem, while the awns catch highlights.
                for(int j=0;j<24;j++)
                {
                    float z=z0+Range(-3.08f,3.08f);
                    float x=Axis(z)+side*(water ? Width(z)+Range(.04f,1.76f) : Range(.63f,4.66f));
                    var foot=new Vector3(x,Ground(x,z),z);
                    float h=water ? Range(.89f,2.11f) : Range(.39f,1.17f);
                    float lean=Range(.26f,.69f), a=phase+Range(-.48f,.48f);
                    for(int k=0;k<33;k++)
                    {
                        float u=(k+R())/33;
                        float ear=Mathf.Clamp01((u-.6f)/.4f);
                        float awn=S(ear*3.14f)*.086f;
                        var p=foot+h*new Vector3(lean*u*u+awn*Signed(),u-.125f*ear*ear,
                            .12f*u*C(a)+awn*Signed());
                        VistaDot(p,Color.Lerp(cool,tip,ear),.26f+.36f*ear,Range(.71f,1.11f),
                            31,32,a,new Vector2(u*u,ear));
                    }
                }
            }
        }
    }

    // Opposite leaflets branch from each curved midrib. The same bend
    // coefficient is applied at the joint and at the base of each blade.
    void TrailFerns(Vector3 root,float phase)
    {
        for(int j=0;j<5;j++)
        {
            float a=phase+2.4f*j, h=Range(.92f,1.76f);
            Vector3 outward=new Vector3(C(a),0,S(a)), side=new Vector3(-S(a),.22f,C(a));
            Vector3 Rib(float u) => root+h*(outward*(.86f*u*u)+Vector3.up*u*(1.79f-1.12f*u));
            for(int k=0;k<56;k++)
            {
                float u=k/55f;
                VistaDot(Rib(u),SunMoss,.47f,.83f,24,u*u*.53f,a);
            }
            for(int k=0;k<16;k++)
            {
                float u=.16f+.052f*k, span=.19f*h*S(3.14f*u);
                for(int s=-1;s<=1;s+=2)
                for(int b=0;b<14;b++)
                {
                    float v=(b+R())/14;
                    var p=Rib(u)+span*(side*s*v+outward*v*(.65f+.21f*Signed())+Vector3.up*(.35f*v-.56f*v*v));
                    VistaDot(p,Color.Lerp(FernGreen,FernSilver,.74f*v),.39f+.24f*v,.83f,24,.53f*u*u,a);
                }
            }
        }
        // A young, still-coiled frond stands above the fan.
        for(int i=0;i<186;i++)
        {
            float t=i/185f, u=Mathf.Min(1,t*2);
            float a=Mathf.Max(0,t-.5f)*18, r=.24f*(1-a/10);
            var p=root+new Vector3(.24f-r*C(a),1.42f*u+r*S(a),.014f*Bell());
            VistaDot(p,Color.Lerp(SunMoss,PetalCream,t),.67f,.91f,24,.59f*u*u,phase);
        }
    }

    // Small, notched pads follow the quiet margin. Sample the water height
    // under every point so no part of a pad floats over a change of level.
    void CreekPads(Vector3 root,float phase,float spread)
    {
        float side=Mathf.Sign(root.x-CreekPath(root.z));
        for(int i=0;i<4;i++)
        {
            float a=phase+i*2.4f;
            float z=root.z+.34f*S(a);
            float offset=side*(CreekWidth(z,spread)-.51f+.24f*C(a));
            float step=Mathf.Repeat(ShelfPosition(offset,z),1f);
            if(step>.405f && step<.50f) continue;
            float x=CreekPath(z)+offset;
            float radius=Range(.11f,.19f);
            for(int j=0;j<120;j++)
            {
                float b=Range(.19f,Tau-.19f);
                float r=(j%5==0?1:Mathf.Sqrt(R()));
                float px=x+radius*r*C(a+b), pz=z+.88f*radius*r*S(a+b);
                float d=px-CreekPath(pz);
                if(Mathf.Abs(d)>CreekWidth(pz,spread)) continue;
                float vein=Mathf.Pow(Mathf.Max(0,C(10*b)),12f);
                Color leaf=Color.Lerp(FernGreen,FernSilver,.16f+.36f*r*r+.18f*vein);
                var p=new Vector3(px,CreekLevel(d,pz)+.016f+.009f*r*r,pz);
                VistaDot(p,leaf,.22f+.11f*r+.08f*vein,.72f,31,33,phase);
            }
        }
    }

    // Nodding bells hang beneath the curved stems in sunlit openings.
    void GladeBells(Vector3 root,float phase)
    {
        for(int j=0;j<3;j++)
        {
            float h=Range(1.43f,2.61f), a=phase+2.4f*j;
            var axis=new Vector3(C(a),0,S(a));
            Vector3 Stem(float t) => root+h*(axis*(.23f*t+.25f*t*t*t)+Vector3.up*(1.46f*t-.52f*t*t*t));
            for(int k=0;k<77;k++)
            {
                float t=k/76f;
                VistaDot(Stem(t),SunMoss,.49f,.83f,24,t*t,a);
            }
            for(int k=0;k<6;k++)
            {
                float t=.55f+.086f*k, scale=.24f-.016f*k;
                var end=Stem(t);
                for(int b=0;b<125;b++)
                {
                    float angle=Range(0,Tau), u=b%4==0?1:R();
                    float r=scale*(.47f*S(2.18f*u)+.18f*u*u*u);
                    var p=end+new Vector3(C(angle)*r,-scale*u*(1+.11f*u*C(5*angle)),r*S(angle));
                    VistaDot(p,Color.Lerp(FernSilver,PetalCream,u),.39f+.38f*u,.84f,24,t*t,a);
                }
            }
        }
    }

    void WindSeeds(Vector3 root,float phase)
    {
        for(int j=0;j<2;j++)
        {
            float h=j==0?2.29f:1.37f, a=phase+j*2.4f;
            var tip=root+new Vector3(j==0?.39f:-.46f,h,.32f*S(a));
            for(int k=0;k<72;k++)
            {
                float u=k/71f;
                VistaDot(Vector3.Lerp(root,tip,u),Olive,.42f,.81f,24,u*u,a);
            }
            // Tufts are distributed over a sphere, with a thin stalk and
            // a translucent tuft of radial fibres on every seed.
            for(int k=0;k<62;k++)
            {
                float b=k*2.39996f+a, y=(k+.5f)/31-1, r=Mathf.Sqrt(1-y*y);
                var ray=new Vector3(r*C(b),y,r*S(b));
                var tangent=new Vector3(-S(b),0,C(b));
                var normal=Vector3.Cross(ray,tangent);
                for(int n=0;n<18;n++)
                {
                    float u=n<7?n/7f:1, c=n*2.4f, d=n<7?0:Range(.014f,.092f);
                    var p=tip+ray*(u*h*.18f)+d*(C(c)*tangent+S(c)*normal);
                    VistaDot(p,Color.Lerp(Straw,Pearl,u),.25f+.35f*u,.77f,24,1,a);
                }
            }
        }
        for(int i=0;i<15;i++)
        {
            var p=root+new Vector3(Range(.5f,2.45f),Range(2.35f,4.53f),Signed());
            float a=Range(0,Tau);
            for(int j=0;j<15;j++)
                VistaDot(p,Silk,.57f,.76f,26,-1,a,new Vector2(Signed()*.062f,j<5?-.018f*j:.012f*Bell()));
        }
    }

    void BankDragonflies(Vector3 root,float phase)
    {
        for(int j=0;j<2;j++)
        {
            var p=root+new Vector3(.61f*j,1.28f+.73f*j,1.54f*j);
            float a=phase+.65f*j;
            for(int s=-1;s<=1;s+=2)
            for(int pair=-1;pair<=1;pair+=2)
            for(int n=0;n<193;n++)
            {
                float t=R(), edge=n%3==0?Signed():(n%2==0?1:-1);
                float y=.058f+pair*(.034f+t*.108f)+.048f*S(t*3.14f)*edge;
                var wing=new Vector2(s*(.018f+.43f*t),y);
                VistaDot(p,Color.Lerp(Teal,Silk,t),.19f+.39f*edge*edge,.74f,26,1,a,wing);
            }
            for(int n=0;n<196;n++)
            {
                float t=R(), w=t>.85f?.026f:.011f;
                VistaDot(p,Color.Lerp(Brook,Straw,t),.64f,.83f,26,1,a,new Vector2(w*Signed(),-.32f+.49f*t));
            }
        }
        for(int k=0;k<591;k++)
        {
            float a=Range(0,Tau), r=.28f+.14f*(k%4)+.012f*Bell();
            VistaDot(root+new Vector3(r*C(a),.032f,r*S(a)),Color.Lerp(Brook,Silk,R()),.41f,.78f,25,1,phase);
        }
    }

    void HillBlossoms(Vector3 root,float phase)
    {
        for(int j=0;j<3;j++)
        {
            float a=phase+j*2.4f;
            var tip=root+new Vector3(.67f*C(a),1.86f-.39f*j,.65f*S(a));
            Color colour=j==0?PetalPink:j==1?Cornflower:PetalCream;
            for(int k=0;k<58;k++)
            {
                float t=k/57f;
                VistaDot(Vector3.Lerp(root,tip,t)+Vector3.up*(.17f*S(t*3.14f)),FernGreen,.47f,.81f,24,t*t,a);
            }
            var outward=new Vector3(.38f*C(a),.58f,-.78f).normalized;
            var side=Vector3.Cross(outward,Vector3.up).normalized;
            var up=Vector3.Cross(side,outward);
            for(int petal=0;petal<8;petal++)
            {
                float angle=a+petal*Tau/8;
                float petalLength=.31f+.045f*C(angle*3+a);
                Vector3 axis=C(angle)*side+S(angle)*up;
                Vector3 tangent=-S(angle)*side+C(angle)*up;
                for(int k=0;k<76;k++)
                {
                    float t=(k/2+R())/38, v=k%3==0 ? Signed() : k%2==0 ? -1 : 1;
                    float r=.043f+petalLength*t;
                    float span=.084f*S(Mathf.PI*Mathf.Pow(t,1.5f));
                    float cup=.046f+.086f*t*t+.028f*t*v*v+.026f*S(angle*4)*t;
                    var p=tip+r*axis+span*v*tangent+cup*outward;
                    VistaDot(p,Color.Lerp(colour,Pearl,.36f*t+.23f*v*v),.38f+.44f*t,.86f,24,1,a);
                }
            }
            for(int k=0;k<71;k++)
                VistaDot(tip+outward*.086f+.036f*(Bell()*side+Bell()*up),Straw,.85f,.90f,24,1,a);
        }
        GroveWings(root+Vector3.up*2.28f,PetalCream);
        GroveWings(root+new Vector3(-.72f,2.87f,.56f),PetalPink);
    }
}
}
