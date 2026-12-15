// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System.Collections.Generic;
using ProjectionHabitats;
using UnityEngine;

internal sealed partial class SurveyPointField
{
    // A window selects one form from the authored entrance volume. The placement
    // tells where the fragment curves, turns and occupies depth further along the path.
    struct Window
    {
        public Vector2 centre, extent;
        public float depth;
        public Window(float x,float y,float w,float h,float z)
        { centre=new Vector2(x,y); extent=new Vector2(w,h); depth=z; }
    }

    struct Placement
    {
        public Window window;
        public Vector3 centre, size;
        public float cosine,sine,pigment;
    }

    readonly List<Placement> passage = new List<Placement>();
    Place passagePlace;
    bool addingPassage;
    float distanceScale;

    // Ground is sampled in the authored coordinate system, before SetWidth.
    // The sea floor follows the dive path. Dry terrain stays in world metres.
    static float PassageFloor(Place place, float x, float z)
    {
        if(place!=Place.Sea) return Floor(x,z);
        var path=SurveyFlightPath.At(place,z);
        return path.y+SeaBed(x-path.x,z);
    }

    static Vector3 Grounded(Place place,Vector3 point)
    {
        point.y=PassageFloor(place,point.x,point.z);
        return point;
    }

    void SetForm(Window window,float station,float side,float altitude,float width,float height,
                 float thickness,float yaw,float pigment=1)
    {
        float angle=yaw*Mathf.Deg2Rad;
        var centre=SurveyFlightPath.At(passagePlace,station);
        passage.Add(new Placement {window=window,centre=centre+new Vector3(side,altitude,0),
            size=new Vector3(width,height,thickness),cosine=Mathf.Cos(angle),sine=Mathf.Sin(angle),pigment=pigment});
    }

    void PlanPassage(Place place)
    {
        switch(place)
        {
            case Place.Marsh:
                var ears=new Window(.845f,.41f,.165f,.49f,14);
                var blades=new Window(.34f,.24f,.34f,.23f,23);
                var ridge=new Window(.43f,.39f,.36f,.094f,31);
                SetForm(ears,25,-4,-.9f,-4.8f,4.0f,2.2f,25);
                SetForm(blades,36,7,-1.7f,8,2.4f,4,-36);
                SetForm(ridge,45,-7,-2,12,1.7f,5,28);
                SetForm(ears,53,3.8f,-.55f,3.4f,3.9f,2,-34);
                SetForm(blades,65,-5,-1.4f,-9,2.2f,3.4f,18);
                SetForm(ridge,76,8,-1.9f,-12,2.2f,5,-19);
                SetForm(ears,85,-7,-1,-6.2f,5.5f,3,32);
                SetForm(blades,99,6,-2,15,3.7f,5,-28);
                break;
            case Place.Forest:
                var trunk=new Window(.125f,.53f,.13f,.49f,13);
                var fern=new Window(.196f,.17f,.154f,.141f,12);
                var oak=new Window(.83f,.57f,.20f,.48f,15);
                var crown=new Window(.31f,.835f,.265f,.169f,19);
                SetForm(trunk,26,-4.1f,1.5f,2.9f,6,1.7f,20);
                SetForm(crown,34,1.8f,4.9f,-7,2.8f,3,8);
                SetForm(fern,38,3,-2.2f,-3.5f,1.6f,1,-31);
                SetForm(oak,49,5.2f,2.2f,5,7.4f,3.3f,-37);
                SetForm(fern,58,-3.4f,-1.9f,4.3f,2,2,22);
                SetForm(trunk,68,-4.6f,1.4f,-3.5f,7.8f,3,43);
                SetForm(crown,76,-2,5.4f,8.3f,3,3,-29);
                SetForm(oak,88,7,2.4f,-7,9,4,16);
                SetForm(fern,97,3,-2,5.4f,2.7f,3,-14);
                break;
            case Place.Sea:
                var fan=new Window(.903f,.30f,.12f,.172f,14);
                var kelp=new Window(.075f,.40f,.085f,.34f,15);
                var reef=new Window(.155f,.14f,.16f,.20f,19);
                var bell=new Window(.674f,.55f,.065f,.116f,18);
                SetForm(kelp,26,-4,-.7f,1.9f,4.3f,1.8f,22);
                SetForm(fan,33,4,-1.9f,3.7f,2.8f,1.2f,-26);
                SetForm(reef,51,-5.4f,-2.2f,4.1f,3.2f,2,34);
                SetForm(bell,58,2.1f,1.1f,-1.25f,1.65f,1,-21);
                SetForm(kelp,68,5,-1.1f,-2.9f,4.7f,2,-37);
                SetForm(fan,75,-4.5f,-1.7f,-5.2f,3.3f,1.4f,38);
                SetForm(reef,96,6,-2.3f,-7.3f,4.2f,3,-29);
                SetForm(bell,109,-.6f,1.5f,2.1f,2.5f,1.2f,11);
                break;
            case Place.Sky:
                var near=new Window(.18f,.21f,.21f,.135f,14);
                var wisp=new Window(.26f,.75f,.24f,.12f,26);
                var bank=new Window(.79f,.35f,.23f,.13f,23);
                var cirrus=new Window(.837f,.69f,.18f,.10f,27);
                SetForm(near,24,-2.7f,-1.3f,6.8f,2.2f,4,36);
                SetForm(cirrus,34,6,3.7f,5.7f,1.5f,3,-19);
                SetForm(bank,42,2.1f,-.4f,8.2f,2.5f,6,-34);
                SetForm(wisp,52,-8,3,7.2f,1.8f,4,24);
                SetForm(near,62,-3.0f,-.65f,-8,2.6f,7,40);
                SetForm(cirrus,73,6.7f,2.4f,-6,1.5f,3,-22);
                SetForm(bank,83,3,-2.1f,-12.5f,3.7f,7,20);
                SetForm(wisp,98,-5,4.3f,-12,2.7f,6,-34);
                SetForm(near,111,-10,-2,15,3.4f,8,12);
                break;
            case Place.Cosmos:
                var ribbon=new Window(.45f,.48f,.28f,.16f,36);
                var knot=new Window(.77f,.64f,.17f,.16f,41);
                var haze=new Window(.095f,.27f,.15f,.17f,34);
                SetForm(haze,32,-7,1.5f,9,4.3f,5,-38,.73f);
                SetForm(ribbon,48,1,1.8f,14,3.8f,7,31,.79f);
                SetForm(knot,65,5,-2.2f,-10,5.6f,6,-33);
                SetForm(haze,81,-7,-.7f,-11,6.2f,8,24,.9f);
                SetForm(ribbon,94,-3.4f,3.3f,-16,5.5f,8,-32);
                SetForm(knot,121,-9,1.8f,15,7.7f,9,33);
                SetForm(ribbon,143,12,-2.7f,23,8,11,-20,.81f);
                break;
            case Place.Grotto:
                var spire=new Window(.097f,.49f,.101f,.317f,11);
                var shards=new Window(.89f,.37f,.112f,.182f,15);
                var tooth=new Window(.21f,.837f,.12f,.177f,14);
                var arch=new Window(.605f,.45f,.22f,.20f,32);
                SetForm(spire,26,-4,-.5f,2.9f,4.5f,1.7f,32);
                SetForm(tooth,33,2.8f,4.1f,3.9f,2.9f,2,-30);
                SetForm(shards,40,4,-2.2f,-4.1f,3.3f,3,-18);
                SetForm(arch,48,-1,.6f,7.7f,4.4f,3,14,.91f);
                SetForm(tooth,58,-4.3f,5.2f,-5.7f,3.3f,3,22);
                SetForm(spire,68,4.8f,.2f,-4,6.5f,2.3f,-39);
                SetForm(shards,78,-5,-1.8f,6.3f,4.5f,3,27);
                SetForm(arch,91,2.5f,1.6f,-13,7.8f,6,-16);
                SetForm(tooth,105,1.5f,6,7.1f,4.2f,4,22);
                break;
        }
    }

    void Extend(Place place,Transform entry,int start)
    {
        passagePlace=place;
        PlanPassage(place);
        int end=grains.Count;
        Matrix4x4 worldToEntry=entry.worldToLocalMatrix;
        for(int i=start;i<end;i++)
        {
            Grain origin=grains[i];
            Vector3 local=worldToEntry.MultiplyPoint3x4(origin.position);
            if(local.z<=0) continue;
            Vector2 uv=new Vector2(.5f+local.x/(1.851f*local.z),.5f+local.y/(1.04113f*local.z));
            for(int j=0;j<passage.Count;j++)
            {
                Placement site=passage[j];
                Window window=site.window;
                float x=(uv.x-window.centre.x)/window.extent.x;
                float y=(uv.y-window.centre.y)/window.extent.y;
                float edge=x*x+y*y;
                if(edge>=1 || R()>.58f) continue;
                float envelope=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.49f,1,edge));
                float relief=(local.z-window.depth)/Mathf.Max(3,.35f*window.depth);
                float z=site.size.z*(relief/(1+Mathf.Abs(relief))+.19f*x*y+.10f*x*x);
                float lateral=x*site.size.x;
                Grain g=origin;
                g.position=site.centre+new Vector3(site.cosine*lateral+site.sine*z,
                    site.size.y*(y+.035f*x*x),-site.sine*lateral+site.cosine*z);
                // Refit the two principal axes after resizing or mirroring the form.
                float sx=site.size.x*site.cosine/(1.851f*window.extent.x*local.z);
                float sy=site.size.y/(1.04113f*window.extent.y*local.z);
                Vector2 major=new Vector2(g.ellipse.z*sx,g.ellipse.w*sy);
                Vector2 minor=new Vector2(-g.ellipse.w*sx,g.ellipse.z*sy);
                float length=Mathf.Max(.001f,major.magnitude);
                g.ellipse=new Vector4(g.ellipse.x*length,g.ellipse.y*minor.magnitude,major.x/length,major.y/length);
                g.ink.w*=1.55f*envelope*site.pigment;
                if(place!=Place.Cosmos && place!=Place.Sky)
                {
                    // Repeated entrance patches can contain part of the original
                    // horizon. Only the connected bed below supplies terrain here.
                    if((int)g.behaviour.x==(int)Motion.Ground) continue;
                    float above=g.position.y-PassageFloor(place,g.position.x,g.position.z);
                    g.ink.w*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.1f,.22f,above));
                }
                g.behaviour.w+=j*.74f;
                g.radius=-1; // Secondary volumes share distance haze with the connecting terrain.
                grains.Add(g);
            }
        }

        addingPassage=true;
        distanceScale=SurveyFlightPath.Pace(place);
        BuildTerrain(place);
        addingPassage=false;
    }

    // All points and landmarks are resident before the first moving frame.
    // A few isolated groves, banks and chambers are joined by continuous terrain.
    void BuildTerrain(Place place)
    {
        float reach=distanceScale*25+19;
        PassageSurface(place,reach);
        int scattered=place==Place.Cosmos?2600:16500;
        for(int i=0;i<scattered;i++)
        {
            float z=Range(6,reach);
            Vector3 spine=SurveyFlightPath.At(place,z);
            float x=Signed()*Range(3.2f,17);
            float ridge=.36f*S(x*.7f+z*.23f)+.19f*S(x*1.35f-z*.47f);
            var pos=spine+new Vector3(x,0,0);
            switch(place)
            {
                case Place.Cosmos:
                    pos.y=spine.y+Signed()*15;
                    Dot(pos,Ice,Lilac,.18f+.63f*R(),.52f+R()*R(),Motion.Star,1,Range(0,Tau));
                    break;
                case Place.Sky:
                    // Eddies mark the approach to the two banks that cut across the route.
                    if(Mathf.Abs(x)<3 && Mathf.Cos(z*.19f)<.35f) continue;
                    pos.y=spine.y-2.4f+1.25f*S(z*.18f+x*.27f)+Bell()*.46f;
                    Dot(pos,Ice,Pearl,.14f+.29f*R(),.79f,Motion.Cloud,.44f,.07f*z);
                    break;
                case Place.Sea:
                    if(i%5==0){
                        pos.y=spine.y+Signed()*4.6f;
                        Dot(pos,Teal,Ice,Range(.18f,.54f),.62f,Motion.Current,1,Range(0,Tau));
                    }else if(i%3==0){
                        pos.y=3.91f+.12f*S(x*.41f+z*.49f)+.09f*C(x*.76f-z*.35f);
                        Dot(pos,Teal,Pearl,.41f,.88f,Motion.Surface,1,z*.1f);
                    }else{
                        pos.y=spine.y+SeaBed(x,z);
                        Dot(pos,Teal,Ice,.30f+.18f*ridge,.8f,Motion.Ground);
                    }
                    break;
                case Place.Grotto:
                    float arch=Range(-.14f,3.29f);
                    float span=6.8f+2.55f*S(z*.105f)+.77f*C(z*.32f);
                    if(i%4!=0){
                        pos.x=spine.x+span*C(arch)+.31f*S(z*.65f+arch*8);
                        pos.y=Floor(pos.x,z)+(4.8f+1.2f*C(z*.09f))*S(arch);
                    }else pos.y=Floor(pos.x,z);
                    Dot(pos,Ice,Teal,.18f+.32f*R(),.85f,Motion.Cave);
                    break;
                default:
                    pos.y=Floor(pos.x,z)+.042f*ridge;
                    Dot(pos,Moss,place==Place.Marsh?Straw:Bark,.27f+.22f*R(),.81f,Motion.Ground);
                    break;
            }
        }

        float station=16;
        int cluster=0;
        while(station<reach-5)
        {
            float side=cluster%2==0?-1:1;
            var centre=SurveyFlightPath.At(place,station);
            var bank=centre+new Vector3(side*Range(2.7f,5.8f),-2.6f,0);
            float phase=Range(0,Tau);
            switch(place)
            {
                case Place.Marsh:
                    for(int j=0;j<18;j++){
                        Vector3 foot=bank+new Vector3(Signed()*3.7f,Range(-.3f,.25f),Signed()*3.8f);
                        GrassTuft(Grounded(place,foot),Range(.9f,2.5f),j%6==0?3:6,j%6==0);
                    }
                    break;
                case Place.Forest:
                    Tree(Grounded(place,bank),Range(6.7f,10.1f),Range(.28f,.54f),Range(.55f,.86f));
                    for(int j=0;j<5;j++) GrassTuft(Grounded(place,bank+new Vector3(Signed()*2,0,Signed()*2)),Range(.4f,1),4,false);
                    break;
                case Place.Sea:
                    Fan(Grounded(place,bank),Range(.54f,1.02f),side*.23f,5,cluster%3==0?Rose:Teal,phase);
                    Kelp(Grounded(place,bank+new Vector3(.8f*side,0,-1.4f)),Range(2.1f,4.4f),5);
                    if(cluster%4==2) Jellyfish(centre+new Vector3(-2.3f*side,1.2f,2.5f),.68f);
                    break;
                case Place.Sky:
                    Vector3 edge=centre+new Vector3(side*Range(2,5),-2.7f+1.6f*S(station*.20f),0);
                    Bank(edge,new Vector3(Range(4,7),Range(1.1f,2.6f),Range(3.5f,5.2f)),4700,.82f,phase);
                    break;
                case Place.Cosmos:
                    // A curved filament threads the route; the spacing of stars stays irregular.
                    for(int j=0;j<2700;j++){
                        float u=Signed(),r=Bell(),s=u*11;
                        Vector3 dust=centre+new Vector3(side*5+s,2.0f*S(u*3+phase)+r*.50f+side*.24f*s,
                            4.0f*C(u*2.4f+phase)+2.0f*Bell());
                        Dot(dust,cluster%3==0?Lilac:Slate,Ice,Range(.27f,.84f),.80f,Motion.Nebula,1,phase);
                    }
                    break;
                case Place.Grotto:
                    for(int j=0;j<3;j++){
                        float h=Range(1.2f,4.2f);
                        Crystal(Grounded(place,bank+new Vector3(Signed(),0,Signed())),h,.16f*h,side*Range(-.4f,.3f),false,
                            cluster%3==0?Lilac:Teal,phase);
                    }
                    if(cluster%3==1) Crystal(centre+new Vector3(-side*2.2f,4.3f,1),2.4f,.33f,side*.16f,true,Ice,phase);
                    break;
            }
            station+=Range(6.5f,11.4f)*(place==Place.Cosmos?1.3f:1);
            cluster++;
        }
    }
    // Continuous beds and suspended banks span the gaps between the individual
    // groves and reefs. A single ridge winds through several stations.
    void PassageSurface(Place place,float reach)
    {
        if(place==Place.Cosmos) return;
        int count=place==Place.Sky ? 76000 : 46500;
        for(int i=0;i<count;i++)
        {
            // Open the near field all the way under the entrance. Retain wide
            // slopes, concentrating half the samples along the travelled lane.
            bool sky=place==Place.Sky;
            float z=Range(sky?17:-3,reach), x=Signed();
            x*=(sky || (i&2)==0) ? 18 : 4.65f;
            Vector3 spine=SurveyFlightPath.At(place,z);
            float fold=S(.62f*x+.22f*z+1.2f*S(.19f*x-.11f*z));
            float hill=S(.24f*x+.12f*z)+.58f*C(.43f*x-.19f*z);
            Vector3 p=spine+new Vector3(x,0,0);
            if(place==Place.Forest || place==Place.Marsh)
                p.y=Floor(p.x,z)+.027f*fold;
            Motion role=Motion.Ground;
            Color hue=Moss,light=Bark;
            float grain=Range(.006f,.020f);
            float value=.17f+.40f*Mathf.Pow(.5f+.5f*fold,4);
            switch(place)
            {
                case Place.Sky:
                    float plume=Mathf.PerlinNoise(.115f*x+9,.11f*z);
                    float contour=hill+.78f*plume;
                    p.y=spine.y-3.6f+1.4f*contour+.36f*fold;
                    float edge=Mathf.Clamp01(.36f+.57f*contour);
                    if(R()>.32f+.65f*edge) continue;
                    if(i%7==0){
                        p.y-=Range(.1f,1.35f);
                        grain=Range(.10f,.25f); value=.017f*edge; role=Motion.CloudCore;
                    }else{ value=.08f+.47f*edge*edge;grain*=1.22f;role=Motion.Cloud; }
                    hue=Ice;light=(x>2?Lilac:Pearl);break;
                case Place.Sea:
                    hue=Teal;light=Ice;
                    if(i%4==0){
                        p.y=3.91f+.11f*hill+.06f*fold;
                        role=Motion.Surface;value*=1.35f;
                    }else p.y=spine.y+SeaBed(x,z);
                    break;
                case Place.Grotto:
                    hue=Teal;light=Lilac;role=Motion.Cave;
                    float span=6.8f+2.55f*S(z*.105f)+.77f*C(z*.32f);
                    if(i%2==0){
                        float a=Range(-.13f,3.27f);
                        p.x=spine.x+span*C(a)+.31f*S(z*.65f+a*8);
                        p.y=Floor(p.x,z)+(4.8f+1.2f*C(z*.09f))*S(a);
                        value*=.69f;
                    }else p.y=Floor(p.x,z)+.023f*fold;
                    break;
                case Place.Marsh:
                    hue=Olive;light=Straw;
                    break;
            }
            Color c=Color.Lerp(hue,light,.17f+.63f*R());
            if(place==Place.Forest)
            {
                // Feather the inner verge, picking up moss and dapple on both sides.
                float trail=Mathf.Abs(x-.51f*S(.36f*z))-.38f*S(.61f*z);
                float verge=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.1f,1.15f,Mathf.Abs(trail-1.35f)));
                c=Color.Lerp(FernGreen,Silk,.24f+.31f*verge+.12f*fold);
                value*=1+.57f*verge;
            }
            grains.Add(new Grain{ position=p,radius=-1,ink=new Vector4(c.r,c.g,c.b,value),
                behaviour=new Vector4((int)role,.43f,R(),.14f*z),
                ellipse=new Vector4(grain*(role==Motion.Ground?1.65f:1),grain,1,0)});
        }
    }

}
}
