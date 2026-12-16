// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using ProjectionHabitats;
using UnityEngine;

internal sealed partial class SurveyPointField
{
    // These rooms are built from the ground up. Their materials, waterline and silhouettes
    // occupy actual positions along the same camera track as the rest of the installation.
    void WaterWorld(Place place,int variant,float spread)
    {
        float extent=SurveyFlightPath.DistanceAt(place,32f)+33f;
        if(place==Place.Sea) ReefGarden(extent,spread);
        else if(variant==1) CalciteArcade(extent,spread);
        else StillLake(extent,spread);
    }

    static readonly Color ReefGreen=RGB(0x649493), ReefRose=RGB(0xcd9b96), ReefHoney=RGB(0xc7b18b),
        WetStone=RGB(0x718080), CreamCalcite=RGB(0xe0ccb4), PoolLight=RGB(0x94c9c5);

    static float ReefDepth(float cross,float z,float opening)
    {
        float shelf=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1f,4.4f*opening,Mathf.Abs(cross)));
        return -2.85f+shelf*(1f+.42f*S(.76f*cross+.18f*z)+.25f*C(cross*.4f-.72f*z));
    }

    void ReefGarden(float extent,float spread)
    {
        float opening=Mathf.Lerp(.74f,1.31f,spread);
        for(int n=0;n<46000;n++)
        {
            float z=Range(-5,extent),x=Signed()*Range(4,12);
            Vector3 route=SurveyFlightPath.At(Place.Sea,z);
            float floor=ReefDepth(x,z,opening);
            float caustic=.5f+.5f*C(2.3f*x+.58f*z+1.6f*S(.41f*z-.27f*x));
            float grain=.125f+.39f*Mathf.Pow(caustic,8);
            Fleck(route+new Vector3(x,floor+.026f*Bell(),0),Color.Lerp(ReefGreen,Ice,.33f),grain,Motion.Ground,0,0,.94f);
        }
        int island=0;
        for(float z=5.8f;z<=extent;z+=Range(5.1f,7.8f),island++)
        {
            int sign=island%2==0?-1:1;
            for(int bank=0;bank<2;bank++)
            {
                float pz=z+(bank==0?0:Range(1.1f,5.1f)),side=bank==0?sign:-sign;
                Vector3 route=SurveyFlightPath.At(Place.Sea,pz);
                float x=side*(bank==0?Range(3.25f,4.7f):Range(5.0f,7.4f))*opening;
                Vector3 root=route+new Vector3(x,ReefDepth(x,pz,opening)-.06f,0);
                float h=bank==0?Range(2.1f,2.86f):Range(1.35f,2.54f);
                h=Mathf.Min(h,Mathf.Min(.64f*Mathf.Abs(x),route.y-root.y+.42f));
                if((island+bank)%3==0)
                    LaceFan(root,h,Color.Lerp(ReefRose,CreamCalcite,R()*.22f));
                else if((island+bank)%3==1)
                    FingerColony(root,h,Color.Lerp(ReefHoney,Ice,.2f));
                else
                    RosetteCoral(root,h*.78f,Color.Lerp(ReefGreen,PoolLight,.42f));
                for(int k=0;k<3;k++)
                {
                    float dis=Range(.7f,1.9f);
                    // The shelf curves in both directions. Anchor each colony on
                    // its own contour, including the secondary plates downhill.
                    float lx=x+side*Range(-.45f,1.0f),lz=pz+dis*(k-1);
                    Vector3 low=SurveyFlightPath.At(Place.Sea,lz)+new Vector3(lx,ReefDepth(lx,lz,opening)-.038f,0);
                    RosetteCoral(low,Range(.54f,1.28f),Color.Lerp(ReefHoney,ReefGreen,R()*.75f));
                }
            }
        }
        for(int k=0;k<2400;k++){
            float z=Range(-3,extent);
            Vector3 p=SurveyFlightPath.At(Place.Sea,z)+new Vector3(Signed()*13,Range(-1,5),0);
            Fleck(p,Ice,Range(.12f,.45f),Motion.Current,Range(0,Tau),.18f,.66f);
        }
    }

    void LaceFan(Vector3 foot,float height,Color colour)
    {
        float yaw=Range(-.68f,.68f),phase=Range(0,Tau),lean=Range(-.21f,.22f);
        var side=new Vector3(C(yaw),0,S(yaw));
        var normal=new Vector3(-side.z,0,side.x);
        Vector3 FanPoint(float angle,float u)
        {
            float crown=1f+.08f*S(5*angle+phase)+.07f*S(9*angle-phase);
            float across=.96f*S(angle)*Mathf.Pow(u,1.18f)+lean*u;
            float up=u*(.12f+.91f*C(.80f*angle))*crown;
            float fold=u*u*(.18f*S(3.4f*angle+phase)+.15f*S(6*u-2*angle));
            return foot+height*(side*across+Vector3.up*up+normal*fold);
        }
        const int ribs=41;
        for(int rib=0;rib<ribs;rib++)
        {
            float a=Mathf.Lerp(-1.42f,1.42f,rib/(ribs-1f));
            for(int segment=0;segment<62;segment++){
                float u=(segment+R())/62f;
                float shortWiggle=.017f*S(rib*.48f+u*17)*u;
                Vector3 p=FanPoint(a+shortWiggle,u);
                Fleck(p,colour,.18f+.75f*u,Motion.Coral,phase,u*.57f,.84f);
            }
            // Staggered crossbars make open, hexagonal lace between curved ribs.
            if(rib==ribs-1)continue;
            for(int row=1;row<=12;row++)
            {
                float u=row/13f+.014f*S(rib*.9f+row);
                float a1=a+2.84f/(ribs-1);
                Vector3 start=FanPoint(a,u),end=FanPoint(a1,u+(rib%2==0?.025f:-.025f));
                Fibre(start,(start+end)*.5f+.014f*height*Vector3.up,end,5,colour,.22f+.20f*u,Motion.Coral,phase,.45f*u);
            }
        }
    }

    void FingerColony(Vector3 root,float h,Color colour)
    {
        float phase=Range(0,Tau);
        void Arm(Vector3 from,Vector3 d,float length,float r,int remaining)
        {
            var normal=d.normalized; var side=Vector3.Cross(normal,Vector3.forward).normalized;
            Vector3 wide=Vector3.Cross(side,normal),bend=side*(Signed()*.14f*length);
            Vector3 end=from+d*length+bend;
            int count=remaining==2?155:remaining==1?89:45;
            for(int i=0;i<count;i++){
                float u=R(),a=Range(0,Tau);
                float radius=r*(1f-.60f*u)*(1f+.11f*C(6*a));
                Vector3 p=from+u*d*length+bend*(u*u)+radius*(C(a)*side+S(a)*wide);
                Fleck(p,colour,.35f+.51f*Mathf.Pow(Mathf.Abs(C(a+.38f)),2),Motion.Coral,phase,.21f*u,.91f);
            }
            if(remaining==0)return;
            for(int k=0;k<2;k++){
                float turn=(k==0?-1:1)*Range(.32f,.68f);
                Vector3 dir=(normal+turn*side+Signed()*.36f*wide+Vector3.up*.16f).normalized;
                Arm(end,dir,length*Range(.59f,.79f),r*.59f,remaining-1);
            }
        }
        for(int j=0;j<8;j++){
            float a=j*2.40f+phase; Vector3 radial=new Vector3(C(a),0,S(a));
            Arm(root+radial*.17f*h,(Vector3.up+radial*Range(.27f,1.1f)).normalized,h*Range(.38f,.56f),h*.033f,2);
        }
    }

    void RosetteCoral(Vector3 basePoint,float h,Color colour)
    {
        float phase=Range(0,Tau),tilt=Range(-.27f,.31f);
        for(int tier=0;tier<4;tier++)
        {
            float radius=h*(1-.15f*tier);
            Vector3 origin=basePoint+Vector3.up*(h*(.12f+tier*.18f));
            for(int i=0;i<156;i++){
                float a=Range(0,Tau);
                float rim=1+.19f*S(4*a+phase+.72f*tier)+.09f*C(7*a-phase);
                float u=i%3==0?Mathf.Sqrt(R()):Range(.91f,1.0f);
                float r=u*radius*rim;
                Vector3 p=origin+new Vector3(r*C(a),radius*(.19f*u*u+.048f*C(6*a)*u)+tilt*r*C(a),r*.71f*S(a));
                Fleck(p,colour,(u>.91f?.80f:.29f),Motion.Coral,phase,.12f*u,.87f);
            }
        }
    }

    // The roof is scalloped lengthwise. Drops of stone share the same attachment
    // surface as the compositional ribs; the viewer sees the negative space between them.
    static float VaultWidth(float z,float spread)=>Mathf.Lerp(4.8f,7.75f,spread)+.72f*S(.21f*z)+.31f*S(.55f*z);
    static float VaultCeiling(float x,float z,float width)
    {
        float lateral=Mathf.Clamp01(Mathf.Abs(x)/width);
        return 4.05f+.42f*S(.32f*z+.19f*x)-3.95f*lateral*lateral+.19f*C(2.4f*x+.63f*z);
    }

    void CalciteArcade(float extent,float spread)
    {
        Color clay=Color.Lerp(WetStone,CreamCalcite,.46f), highlight=Color.Lerp(CreamCalcite,Pearl,.21f);
        for(int n=0;n<52000;n++)
        {
            float z=Range(-5,extent),width=VaultWidth(z,spread),x=Signed()*width;
            Vector3 route=SurveyFlightPath.At(Place.Grotto,z);
            float roof=VaultCeiling(x,z,width);
            float stratum=Mathf.Pow(.5f+.5f*C(3.3f*x+.8f*z+1.2f*S(.27f*z)),7);
            if(n%4==0)
                Fleck(route+new Vector3(x,-2.20f+.14f*S(.74f*x+.22f*z),0),clay,.13f+.22f*stratum,Motion.Cave,0,0,.83f);
            else
                Fleck(route+new Vector3(x,roof+.055f*Bell(),0),clay,.12f+.43f*stratum,Motion.Cave,0,0,.94f);
        }
        for(float z=-.3f;z<extent;z+=Range(3.5f,5.9f))
        {
            for(int side=-1;side<=1;side+=2)
            {
                float pz=z+Range(-1.2f,1.35f),width=VaultWidth(pz,spread);
                Vector3 centre=SurveyFlightPath.At(Place.Grotto,pz);
                float x=side*width*Range(.53f,.77f);
                float roof=VaultCeiling(x,pz,width);
                Vector3 top=centre+new Vector3(x,roof,0);
                float h=Mathf.Min(roof+Range(.45f,2.45f),roof+2.20f-.14f*S(.74f*x+.22f*pz)),radius=Range(.47f,.94f);
                Flowstone(top,h,radius,-1,clay,highlight,1500);
                // Smaller soda-straw pendant tips around the main fluted pillar.
                for(int k=0;k<7;k++){
                    float px=x+Range(-1.6f,1.6f),dz=Range(-1.38f,1.2f);
                    Vector3 p=centre+new Vector3(px,VaultCeiling(px,pz+dz,width),dz);
                    Flowstone(p,Range(.50f,2.3f),Range(.13f,.38f),-1,clay,highlight,198);
                }
                if(R()<.65f)
                {
                    float foot=x+Signed()*.36f;
                    Flowstone(centre+new Vector3(foot,-2.20f+.14f*S(.74f*foot+.22f*pz),0),
                        Range(.8f,2.15f),radius*.82f,1,clay,highlight,576);
                }
            }
            float x0=Signed()*1.42f;
            Vector3 c=SurveyFlightPath.At(Place.Grotto,z+1.6f);
            for(int k=0;k<5;k++){
                float px=x0+Signed()*2.20f,roof=VaultCeiling(px,c.z,VaultWidth(c.z,spread));
                Flowstone(c+new Vector3(px,roof,Signed()*.41f),Range(.46f,1.54f),Range(.12f,.3f),-1,clay,highlight,192);
            }
        }
    }

    void Flowstone(Vector3 root,float height,float width,float sign,Color mid,Color rim,int count)
    {
        float phase=Range(0,Tau),bend=Range(-.22f,.22f)*width;
        float direction=Range(-.45f,.45f)*width;
        for(int n=0;n<count;n++){
            float u=R(),a=Range(0,Tau);
            float fold=.5f+.5f*C(7*a+phase+1.15f*u+.42f*S(3*a+.7f*u));
            float r=width*Mathf.Pow(1-u,.75f)*(1+.41f*Mathf.Exp(-6*u))*(.73f+.39f*fold);
            Vector3 p=root+new Vector3(r*C(a)+bend*u*u,sign*u*height,r*S(a)+direction*u);
            float lit=Mathf.Pow(fold,3)*(.46f+.49f*Mathf.Abs(C(a-.44f)));
            Fleck(p,Color.Lerp(mid,rim,lit),.22f+.90f*lit,Motion.Cave,phase,0,.95f);
        }
    }

    const float LakeLevel=-1.39f;
    static float LakeShore(float z,int side,float spread)
    {
        float wave=1.65f*S(z*.16f+side*1.63f)+.82f*C(.39f*z+side);
        return SurveyFlightPath.At(Place.Grotto,z).x+side*(Mathf.Lerp(6.15f,10.80f,spread)+wave);
    }

    void LakeRipple(Vector3 p,Color colour,float value,float aspect)
    {
        float width=Range(.009f,.017f);
        grains.Add(new Grain{position=p,radius=-1, ink=new Vector4(colour.r,colour.g,colour.b,value*Range(.64f,1f)),
            behaviour=new Vector4((int)Motion.Surface,0,R(),0),ellipse=new Vector4(width*aspect,width*.72f,1,0)});
    }

    void StillLake(float extent,float spread)
    {
        Color blue=Color.Lerp(WetStone,PoolLight,.71f),edge=Color.Lerp(PoolLight,Pearl,.40f);
        // Low shafts open on the banks. Each paints its own narrow, broken reflection.
        for(float z=9f;z<extent;z+=Range(13.1f,18.7f))
        {
            int side=S(.43f*z)>.18f?1:-1;
            float x=LakeShore(z,side,spread),height=Range(1.9f,3.0f),width=Range(1.35f,2.2f);
            for(int i=0;i<2500;i++){
                float u=Range(-1,1),t=R(),along=width*1.65f*u;
                float broken=.5f+.5f*C(8.2f*u+2.2f*S(3*u));
                float lip=(1f-u*u)*(.48f+.20f*C(.5f*z+4.8f*u)+.11f*S(9*u));
                float cliff=LakeShore(z+along,side,spread);
                float y=height*(lip+.035f*S(19*u))+.035f;
                Vector3 p=new Vector3(cliff+side*(.14f+.38f*t),LakeLevel+y+t*t*.32f,z+along+.05f*Bell());
                Fleck(p,Color.Lerp(Ice,CreamCalcite,.23f),(.14f+.68f*broken)*(1-.74f*t),Motion.Cave,u,0,.89f);
            }
            for(int i=0;i<4100;i++){
                float trail=R(),k=Range(-1,1);
                float px=x-side*trail*Range(3.0f,5.5f)+k*(.20f+.74f*trail);
                float pz=z-9.4f*trail+(.24f+.68f*trail)*Bell();
                float dash=.5f+.5f*C(15.0f*pz+.73f*px+2*S(px*.93f+.21f*pz));
                if(dash<.61f)continue;
                LakeRipple(new Vector3(px,LakeLevel,pz),edge,.29f+.61f*dash,2.35f);
            }
        }
        for(int i=0;i<64000;i++)
        {
            float z=Range(-5,extent);
            float left=LakeShore(z,-1,spread),right=LakeShore(z,1,spread);
            float x=Mathf.Lerp(left,right,R());
            float wave=.5f+.5f*S(8.5f*z+.46f*x+.83f*S(1.22f*x-.37f*z));
            float window=.5f+.5f*C(.82f*x-.22f*z+.75f*S(.42f*z));
            float level=.045f+.65f*Mathf.Pow(wave,7)*window;
            LakeRipple(new Vector3(x,LakeLevel+.012f*S(1.8f*x+2.5f*z),z),blue,level,1.60f);
        }
        for(float z=-3;z<extent;z+=Range(.38f,.85f)){
            float side=Signed(),phase=Range(0,Tau),length=Range(.68f,3.25f);
            float x=SurveyFlightPath.At(Place.Grotto,z).x+side*4.75f;
            for(int k=0;k<68;k++){
                float u=Signed();
                float dz=.11f*C(2.3f*u+phase)+.045f*S(5.1f*u+phase)+.03f*Bell();
                LakeRipple(new Vector3(x+length*u,LakeLevel+.014f,z+dz),edge,
                    (.28f+.43f*C(u*1.5f))*(.37f+.63f*Mathf.Abs(S(phase))),2f);
            }
        }
        for(int i=0;i<68000;i++)
        {
            float z=Range(-5,extent);
            int side=i%2==0?-1:1;
            float bank=LakeShore(z,side,spread),u=R(),step=Mathf.Pow(u,.69f);
            float height=3.8f+2.6f*(.5f+.5f*S(.21f*z+side))+.94f*C(.46f*z);
            float ledge=.46f*S(9.7f*u+.26f*z)+.30f*S(17*u-.33f*z);
            float x=bank+side*(2.7f*step+ledge*step);
            float y=LakeLevel+u*height;
            float seam=Mathf.Pow(.5f+.5f*C(31*u+.21f*z+.88f*S(z*.4f)),8);
            float face=.40f+.60f*Mathf.Pow(.5f+.5f*S(.45f*z+side),2);
            Fleck(new Vector3(x,y,z),Color.Lerp(WetStone,Ice,seam*.34f),(.10f+.65f*seam)*face,Motion.Cave,0,0,.99f);
            if(i%3==0){
                float offset=side*Range(-.27f,.1f);
                Fleck(new Vector3(bank+offset,LakeLevel+.025f*Mathf.Abs(offset),z),edge,Range(.30f,.73f)*face,Motion.Surface,0,0,.78f);
            }
        }
        // The vault is much higher here. Its faint asymmetric strata frame a broad open waterline.
        for(int n=0;n<24000;n++){
            float z=Range(-5,extent),x=Mathf.Lerp(LakeShore(z,-1,spread)-2,LakeShore(z,1,spread)+2,R());
            float roof=8.2f-1.65f*S(z*.14f)-.035f*x*x+.41f*S(.83f*x+.32f*z);
            float ribs=Mathf.Pow(.5f+.5f*C(.66f*x+.47f*z+.76f*S(.52f*x)),7);
            Fleck(new Vector3(x,roof,z),WetStone,.075f+.31f*ribs,Motion.Cave,0,0,.91f);
        }
    }
}
}
