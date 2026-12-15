// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using ProjectionHabitats;
using UnityEngine;

// Secondary botanical destinations have their own terrain and vegetation all the way
// to the last vista. Coordinates are expressed in metres along the visitor's route.
internal sealed partial class SurveyPointField
{
    static readonly Color FernGreen = RGB(0x7eaa78), FernSilver = RGB(0xbbceb0);
    static readonly Color Birch = RGB(0xd2c5ac), SunMoss = RGB(0xb3ac75);
    static readonly Color DryReed = RGB(0xb09768), Silk = RGB(0xe7d5b7), Brook = RGB(0x6b9191);
    static readonly Color PetalCream = RGB(0xf0e5c4), PetalPink = RGB(0xc09dba), Cornflower = RGB(0x939bc8);

    void BotanicalWorld(Place place,int variant,float spread)
    {
        float end=SurveyFlightPath.DistanceAt(place,35)+32;
        if(place==Place.Forest){
            if(variant==1) MossCreek(end,spread);
            else SunlitGlades(end,spread);
        }else if(variant==1) ReedChannel(end,spread);
        else FlowerHills(end,spread);
    }

    static float CreekPath(float z)
        => SurveyFlightPath.At(Place.Forest,z).x+2.65f*S(z*.162f+.38f)+.72f*S(z*.37f+.19f);

    static float CreekWidth(float z,float spread)
        => 2.24f+.46f*spread+.56f*S(z*.238f+.85f)+.32f*S(z*.41f-.62f);

    // Each shale shelf lifts the next pool a little. The narrow lip undulates across
    // the valley so the resulting riffle never reads as a straight weir.
    static float ShelfPosition(float offset,float z)
        => (z+4+.48f*S(offset*1.10f+.25f*z)+.24f*offset)/17.8f;

    static float CreekLevel(float offset,float z)
    {
        float step=ShelfPosition(offset,z);
        return -1.93f+.151f*(Mathf.Floor(step)+Mathf.SmoothStep(0,1,Mathf.InverseLerp(.43f,.475f,Mathf.Repeat(step,1))));
    }

    static float CreekBank(float x,float z,float spread)
    {
        float offset=x-CreekPath(z),d=Mathf.Max(0,Mathf.Abs(offset)-CreekWidth(z,spread));
        float rise=1-Mathf.Exp(-.34f*d);
        return CreekLevel(offset,z)+rise*(1.45f+.56f*S(z*.38f+x*.27f)+.62f*Mathf.PerlinNoise(x*.37f+11,z*.39f));
    }

    void MossCreek(float end,float spread)
    {
        var mistStones=new System.Collections.Generic.List<Vector3>();
        float lastMistStone=-8f;
        Color deep=RGB(0x37635f),reflected=RGB(0x7bafa4),foam=RGB(0xc8d9ca);
        Color ground=RGB(0x535b3c),lichen=RGB(0xa7b783);
        for(int i=0;i<58500;i++){
            float z=Range(-6,end+4),width=CreekWidth(z,spread),o=Signed()*width;
            float x=CreekPath(z)+o,level=CreekLevel(o,z);
            float mirror=Mathf.PerlinNoise(94+.55f*x,.48f*z)*.65f+.35f*Mathf.PerlinNoise(27+x*1.5f,z*.84f);
            float light=.10f+.47f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.38f,.72f,mirror));
            CreekSurface(new Vector3(x,level,z),Color.Lerp(deep,reflected,mirror),light,.70f);
        }
        // Reflections break into ragged wavelets, picking up the pale canopy and the grey sky.
        for(int i=0;i<Mathf.CeilToInt(end*14);i++){
            float z=Range(-4,end+3),o=Signed()*CreekWidth(z,spread)*.96f,x=CreekPath(z)+o;
            float span=Range(.14f,.72f),az=Range(-.74f,.64f),shine=Range(.26f,.75f),phase=Range(0,Tau);
            int grainsPerWave=12+(int)(span*22);
            for(int j=0;j<grainsPerWave;j++){
                float u=(j+R())/grainsPerWave-.5f,px=x+span*u*2,pz=z+az*span*u+.028f*S(u*4+phase);
                float offset=px-CreekPath(pz);
                if(Mathf.Abs(offset)>CreekWidth(pz,spread))continue;
                float brightness=shine*(1-1.9f*u*u)*Range(.50f,1);
                CreekSurface(new Vector3(px,CreekLevel(offset,pz)+.009f,pz),
                    Color.Lerp(reflected,foam,.39f+.31f*C(phase)),brightness,.63f);
            }
        }
        for(int n=0;n<37200;n++){
            float z=Range(-6,end+8),d=Mathf.Pow(R(),1.52f)*12;
            float x=CreekPath(z)+(R()<.5f?-1:1)*(CreekWidth(z,spread)+d);
            float moss=Mathf.PerlinNoise(17+.48f*x,.53f*z);
            Fleck(new Vector3(x,CreekBank(x,z,spread),z),Color.Lerp(ground,lichen,.73f*moss),
                .14f+.39f*moss*moss,Motion.Ground,0,0,.69f);
        }
        // Embedded boulder groups alternate with gravel bars. Leave pockets of water
        // beside the bigger stones for their curving, downstream wakes.
        for(float z=-1.7f;z<end+4;z+=Range(1.12f,2.00f)){
            float side=R()<.5f?-1:1,bank=CreekWidth(z,spread),shore=CreekPath(z)+side*bank;
            for(int k=0;k<6;k++){
                float pz=z+Range(-.9f,.9f),stride=k==0?Range(-.82f,.24f):Range(-.46f,3.65f);
                float px=shore+side*stride,w=k==0?Range(.55f,1.25f):Range(.17f,1.05f);
                float d=px-CreekPath(pz);
                float y=Mathf.Abs(d)<CreekWidth(pz,spread)?CreekLevel(d,pz)-.18f*w:CreekBank(px,pz,spread)-.08f*w;
                Vector3 foot=new Vector3(px,y,pz);
                CreekStone(foot,w,Mathf.CeilToInt(128+380*w),lichen);
                if(k==0 && Mathf.Abs(d)<CreekWidth(pz,spread)+.12f){
                    CreekWake(foot,w,spread,reflected,foam);
                    if(w>.72f && pz-lastMistStone>6.5f){mistStones.Add(foot);lastMistStone=pz;}
                }
            }
            for(int k=0;k<16;k++){
                float pz=z+Range(-1.45f,1.35f),off=side*CreekWidth(pz,spread)*Range(.40f,1.14f);
                float w=Range(.045f,.16f),level=CreekLevel(off,pz);
                CreekStone(new Vector3(CreekPath(pz)+off,level-Range(.0f,.095f),pz),w,20,lichen);
            }
        }
        for(int step=0;step*17.8f<end+5;step++){
            float z=(step+.448f)*17.8f-4;
            for(int n=0;n<12;n++){
                float o=Signed()*CreekWidth(z,spread),pz=z-.46f*S(1.1f*o+.25f*z)-.24f*o+Range(-.22f,.2f);
                float w=Range(.23f,.56f);
                Vector3 stone=new Vector3(CreekPath(pz)+o,CreekLevel(o,pz)-.13f,pz);
                CreekStone(stone,w,235,lichen);
                CreekWake(stone,w,spread,reflected,foam);
            }
            for(int n=0;n<940;n++){
                float o=Signed()*CreekWidth(z,spread)*.93f,pz=z-.48f*S(1.10f*o+.25f*z)-.24f*o+Bell()*.32f;
                CreekGlint(o,pz,spread,Color.Lerp(reflected,foam,R()),Range(.31f,.64f));
            }
        }
        for(float z=.6f;z<end+5;z+=Range(2.2f,3.8f)){
            float side=R()<.5f?-1:1;
            float x=CreekPath(z)+side*(CreekWidth(z,spread)+Range(2.1f,5.2f));
            GladeTree(new Vector3(x,CreekBank(x,z,spread),z),Range(4.8f,7.8f),Range(0,Tau),Range(.48f,.72f));
        }
        CanopyLeafFall(true,spread);
        CreekMist(mistStones,spread);
    }

    // Shallow pools keep a few lanes of cool air just above their shaded margins.
    // Give each wisp a three-dimensional cross section and a feathered, broken end.
    void CreekMist(System.Collections.Generic.List<Vector3> stones,float spread)
    {
        Color shade=RGB(0x8da49a),silver=RGB(0xc3d2c6);

        foreach(Vector3 stone in stones){
            float station=stone.z-Range(.33f,.92f);
            float shore=Mathf.Clamp((stone.x-CreekPath(stone.z))/CreekWidth(stone.z,spread),-.85f,.85f);
            float phase=Range(0,Tau),length=Range(2.35f,4.25f);
            float across=Range(.42f,.79f),rise=Range(.10f,.22f);
            for(int j=0;j<1450;j++){
                float u=Signed(),taper=1-u*u;
                float z=station+u*length,width=CreekWidth(z,spread);
                float lane=width*(shore*.75f+.19f*S(2.8f*u+phase));
                float cross=Bell()*(.17f+across*taper);
                float offset=lane+cross;
                if(Mathf.Abs(offset)>width*.99f)continue;
                float x=CreekPath(z)+offset;
                float veil=Mathf.PerlinNoise(27.6f+z*1.25f,x*.84f+15.3f);
                float crown=.18f+rise*taper*(.55f+.45f*S(4.2f*u+1.2f*cross+phase));
                float h=Mathf.Max(.07f,crown+Bell()*(.052f+.088f*taper)+.045f*S(2*x+phase));
                float core=Mathf.Exp(-.67f*cross*cross-.42f*(h-crown)*(h-crown)/.016f);
                float mist=taper*core*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.20f,.78f,veil));
                Color tint=Color.Lerp(shade,silver,.20f+.51f*mist);
                float sx=Range(.017f,.032f),sy=sx*Range(.48f,.79f);
                grains.Add(new Grain{position=new Vector3(x,CreekLevel(offset,z)+h,z),radius=-1,
                    ink=new Vector4(tint.r,tint.g,tint.b,(.012f+.135f*mist)*Range(.54f,1)),
                    behaviour=new Vector4((int)Motion.Cloud,.28f,R(),phase+.13f*u),
                    ellipse=new Vector4(sx,sy,1,0)});
            }
        }
    }

    // Keep the bed and reflections in metre-space. The woodland shader bends
    // them together, independent of gusts moving the canopy above the water.
    void CreekSurface(Vector3 p,Color hue,float light,float size)
    {
        float r=Range(.008f,.015f)*size;
        grains.Add(new Grain {position=p,radius=-1,
            ink=new Vector4(hue.r,hue.g,hue.b,light*Range(.68f,1)),
            behaviour=new Vector4(31,35,R(),0),ellipse=new Vector4(r,r,1,0)});
    }

    // Advect across a short stretch of the actual shelf, holding the same
    // fraction of the channel width through a bend. Never launch droplets.
    void CreekGlint(float offset,float z,float spread,Color hue,float light)
    {
        float distance=Range(.31f,.53f);
        float nextZ=z-distance;
        float nextOffset=offset*CreekWidth(nextZ,spread)/CreekWidth(z,spread);
        Vector3 p=new Vector3(CreekPath(z)+offset,CreekLevel(offset,z)+.014f,z);
        Vector2 drift=new Vector2(CreekPath(nextZ)+nextOffset-p.x,CreekLevel(nextOffset,nextZ)+.014f-p.y);
        VistaDot(p,hue,light,Range(.68f,.96f),31,34,distance,drift);
    }

    void CreekWake(Vector3 foot,float radius,float spread,Color water,Color foam)
    {
        for(int arc=0;arc<3;arc++){
            float w=radius*(1.10f+.22f*arc);
            for(int j=0;j<56;j++){
                float a=Range(.15f,3.0f),px=foot.x+w*C(a),pz=foot.z-w*(.49f+.13f*arc)*S(a)-.20f*arc*radius;
                float offset=px-CreekPath(pz);
                if(Mathf.Abs(offset)>CreekWidth(pz,spread))continue;
                Vector3 p=new Vector3(px,CreekLevel(offset,pz)+.011f,pz);
                CreekSurface(p,Color.Lerp(water,foam,.29f+.46f*S(a)),.25f+.31f*S(a),.62f);
                if(j%3==0)CreekGlint(offset,pz,spread,foam,.46f);
            }
        }
    }

    void CreekStone(Vector3 foot,float w,int count,Color moss)
    {
        Color slate=RGB(0x686d66),wet=RGB(0xa4b4ad),deepMoss=RGB(0x526741);
        float h=w*Range(.47f,.78f),len=w*Range(.74f,1.28f),angle=Range(0,Tau),tilt=Range(-.22f,.22f);
        for(int j=0;j<count;j++){
            float nY=R(),a=Range(0,Tau),r=Mathf.Sqrt(1-nY*nY),nx=r*C(a),nz=r*S(a);
            // Broken, flattened schist faces with a wet, dark undercut and patches of moss above.
            float shoulder=.89f+.19f*Mathf.Min(1,1.24f-.63f*Mathf.Abs(C(3*a+angle)))*r+.05f*S(5*a+angle);
            float dx=w*nx*shoulder,dz=len*nz*shoulder;
            Vector3 p=foot+new Vector3(C(angle)*dx-S(angle)*dz,h*(Mathf.Pow(nY,.68f)+tilt*nz),S(angle)*dx+C(angle)*dz);
            float rim=Mathf.Clamp01(.62f*nY-.27f*nx-.40f*nz);
            float patch=nY+.22f*S(3*a+angle)+.09f*C(nz*12+nx*7);
            float cover=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.54f,.85f,patch));
            float stria=Mathf.Pow(.5f+.5f*C(nY*26+3*nx+2*nz+angle),7);
            Color ink=Color.Lerp(Color.Lerp(slate,wet,rim*.76f),Color.Lerp(deepMoss,moss,rim),cover);
            Fleck(p,ink,.16f+rim*(.43f+.14f*cover)+.15f*stria*(1-cover),Motion.Ground,0,0,.67f);
        }
    }

    static Vector3 FernArc(Vector3 root,Vector3 bend,Vector3 tip,float t)
    {
        float u=1-t;
        return u*u*root+2*u*t*bend+t*t*tip;
    }

    void FernFrond(Vector3 root,Vector3 bend,Vector3 tip,float phase,float breadth,bool mature)
    {
        var tint=Color.Lerp(FernGreen,FernSilver,Range(.04f,.54f));
        int ribs=mature?15:9,spine=mature?56:28;
        for(int i=0;i<spine;i++){
            float t=(i+R())/spine;
            Fleck(FernArc(root,bend,tip,t),Color.Lerp(Moss,tint,.35f+.62f*t),.63f,Motion.Leaf,phase,t*.26f,.64f);
        }
        // Each pinna branches from the rachis. Its cutting plane rolls along it;
        // the next leaflet begins above the previous one, keeping black slivers between rows.
        for(int j=0;j<ribs;j++){
            for(int hand=-1;hand<=1;hand+=2){
                float t=.17f+.81f*(j+.47f+.20f*hand)/ribs;
                Vector3 along=Vector3.Lerp(bend-root,tip-bend,t).normalized;
                Vector3 normal=new Vector3(.46f*S(phase+1.8f*t),.37f+.40f*C(phase+.9f*t),-.91f);
                Vector3 across=Vector3.Cross(along,normal).normalized;
                float v=(t-.14f)/.86f;
                float span=breadth*Mathf.Pow(S(Mathf.PI*Mathf.Pow(v,.73f)),.75f);
                Vector3 attach=FernArc(root,bend,tip,t);
                int steps=mature?8:5;
                for(int k=0;k<steps;k++){
                    float u=(k+.5f)/steps;
                    Vector3 vein=attach+span*(across*(hand*u)+along*(.56f*u*u+.12f*u));
                    float halfLeaf=span*(.16f+.035f*C(j))*(1-u)*Mathf.Sin(Mathf.PI*Mathf.Sqrt(u));
                    Fleck(vein,tint,.59f+.14f*u,Motion.Leaf,phase,t*.26f,.61f);
                    // Paired pinnules and a thin edge produce a finely serrated feather.
                    for(int edge=-1;edge<=1;edge+=2){
                        Vector3 point=vein+along*(edge*halfLeaf)+across*(hand*halfLeaf*.24f);
                        Color pigment=edge>0?Color.Lerp(tint,FernSilver,.26f):Color.Lerp(FernGreen,tint,.57f);
                        Fleck(point,pigment,.53f+.18f*u,Motion.Leaf,phase,t*.26f,.62f);
                    }
                }
            }
        }
    }

    void ForestStone(Vector3 root,float w,int count,Color moss)
    {
        float h=w*Range(.37f,.62f),l=w*Range(.61f,1.12f),phase=Range(0,Tau);
        for(int j=0;j<count;j++){
            float y=R(),a=Range(0,Tau),r=Mathf.Sqrt(1-y*y);
            Vector3 n=new Vector3(r*C(a),y,r*S(a));
            float lump=1+.09f*S(3*a+phase)*r+.04f*S(7*a+y*6);
            Vector3 p=root+new Vector3(w*n.x,h*n.y,l*n.z)*lump;
            float rim=Mathf.Pow(Mathf.Max(0,.58f*n.y-.73f*n.x-.28f*n.z),3);
            Color c=Color.Lerp(Color.Lerp(Bark,moss,.72f),FernSilver,.42f*rim);
            Fleck(p,c,.15f+.52f*rim,Motion.Ground,phase,0,.66f);
        }
    }

    static float GladeGround(float x,float z)
        => -2.08f+.17f*S(.37f*x+.15f*z)+.085f*C(.62f*z-.31f*x)+.19f*S(.18f*z-.16f*x);

    void SunlitGlades(float end,float spread)
    {
        // Light falls on continuous moss. Bare earth, grass and tree roots bridge pools
        // along the walk so the footprints of the canopy never turn into separate platforms.
        for(int i=0;i<50800;i++){
            float z=Range(-6,end+12),x=SurveyFlightPath.At(Place.Forest,z).x+Signed()*Range(5,18);
            float patch=Mathf.PerlinNoise(20+x*.45f,z*.53f);
            Fleck(new Vector3(x,GladeGround(x,z),z),Color.Lerp(Moss,Bark,.31f*patch),.11f+.22f*patch,Motion.Ground,0,0,.65f);
        }
        float phase=Range(0,Tau);
        int cell=0;
        for(float z=12.5f;z<end+15;z+=Range(18.5f,23.0f)+2*spread,cell++){
            float x=SurveyFlightPath.At(Place.Forest,z).x+(cell%2==0?1:-1)*Range(.9f,3.1f);
            float rx=Range(5.5f,7.55f)+1.3f*spread,rz=Range(5.9f,8.5f);
            phase+=2.4f;
            GladeFloorLight(x,z,rx,rz,phase);
            FallingGladeLeaves(x,z,rx,rz);
            for(int j=0;j<14;j++){
                float a=(j+Range(-.45f,.45f))*Tau/14f;
                float bx=x+(rx+Range(.3f,3.0f))*C(a),bz=z+(rz+Range(.8f,3.4f))*S(a);
                if(Mathf.Abs(bx-SurveyFlightPath.At(Place.Forest,bz).x)<2.35f)continue;
                GladeTree(new Vector3(bx,GladeGround(bx,bz),bz),Range(5.5f,9.7f),a+phase,
                    .7f+.22f*(.5f+.5f*C(a+phase)));
            }
            for(int j=0;j<20;j++){
                float a=Range(0,Tau);
                float bx=x+(rx+Range(-.4f,1.4f))*C(a),bz=z+(rz+Range(-.5f,1.6f))*S(a);
                if(j%3==0) ForestStone(new Vector3(bx,GladeGround(bx,bz)-.05f,bz),Range(.29f,.74f),210,SunMoss);
                else {
                    float h=Range(.24f,.58f),at=Range(0,Tau);
                    var foot=new Vector3(bx,GladeGround(bx,bz),bz);
                    for(int stem=0;stem<3;stem++){
                        float az=at+2.18f*stem;
                        FernFrond(foot,foot+Vector3.up*h,foot+new Vector3(C(az)*.8f,.57f,S(az)*.8f)*h,at,.15f*h,false);
                    }
                }
            }
        }
    }

    void FallingGladeLeaves(float x,float z,float rx,float rz)
    {
        for(int i=0;i<24;i++){
            float a=Range(0,Tau),r=Range(.24f,.98f),px=x+rx*r*C(a),pz=z+rz*r*S(a);
            float height=Range(3.4f,6.2f);
            FallingLeafBlade(new Vector3(px,GladeGround(px,pz)+height+.06f,pz),height,1);
        }
    }

    // Sample the foliage after the authored entrance and its extensions are placed.
    // One independent source per side and depth interval keeps the fall sparse even
    // when a photograph-derived crown contains tens of thousands of points.
    void CanopyLeafFall(bool creek,float spread=.5f)
    {
        float spacing=creek?5.4f:4.1f;
        float end=SurveyFlightPath.DistanceAt(Place.Forest,35)+32;
        int bands=2*Mathf.CeilToInt((end+2)/spacing);
        var crowns=new Vector3[bands];
        var candidates=new int[bands];
        int stride=Mathf.Max(1,grains.Count/18000);
        for(int i=(int)(R()*stride);i<grains.Count;i+=stride){
            Grain g=grains[i];
            if((int)g.behaviour.x!=(int)Motion.Leaf || g.ink.w<.12f)continue;
            Vector3 p=g.position;
            if(p.z< -2 || p.z>=end || p.y<1.20f || p.y>6.5f)continue;
            float side=p.x-SurveyFlightPath.At(Place.Forest,p.z).x;
            if(Mathf.Abs(side)<.52f || Mathf.Abs(side)>6.6f)continue;
            int slot=2*(int)((p.z+2)/spacing)+(side<0?0:1);
            if(R()<1f/++candidates[slot])crowns[slot]=p;
        }
        for(int i=0;i<bands;i++){
            if(candidates[i]==0)continue;
            Vector3 top=crowns[i];
            float y=Floor(top.x,top.z);
            if(creek){
                float offset=top.x-CreekPath(top.z);
                y=Mathf.Abs(offset)<CreekWidth(top.z,spread)?CreekLevel(offset,top.z):CreekBank(top.x,top.z,spread);
            }
            FallingLeafBlade(top,Mathf.Max(.5f,top.y-y-.09f),creek?.74f:.82f);
        }
    }

    void FallingLeafBlade(Vector3 top,float height,float strength)
    {
        // The whole blade banks around its own centre as it descends.
        float phase=Range(0,Tau),len=Range(.105f,.21f),roll=Range(-.78f,.78f),width=len*Range(.22f,.35f);
        Vector2 spine=new Vector2(S(roll),C(roll)),across=new Vector2(spine.y,-spine.x);
        Color hue=Color.Lerp(RGB(0xa69d65),RGB(0xd7c99a),R());
        for(int j=0;j<10;j++){
            float t=(j+.5f)/10f,silhouette=S(Mathf.PI*t),bow=.13f*len*silhouette;
            for(int row=-1;row<=1;row++){
                Vector2 local=spine*((t-.5f)*len)+across*(bow+row*width*silhouette);
                Vector3 p=top+new Vector3(local.x,local.y,0);
                float rad=Range(.0055f,.0083f);
                grains.Add(new Grain{position=p,radius=-1,
                    ink=new Vector4(hue.r,hue.g,hue.b,(row==0?.69f:.54f)*strength),
                    behaviour=new Vector4((int)Motion.FallingLeaf,height,R(),phase),ellipse=new Vector4(rad,rad,local.x,local.y)});
            }
        }
    }

    void GladeFloorLight(float x,float z,float rx,float rz,float phase)
    {
        Color sage=Color.Lerp(FernGreen,Silk,.41f),ivory=Color.Lerp(Silk,FernSilver,.53f);
        for(int i=0;i<24000;i++){
            float nx=Signed()*1.2f,nz=Signed()*1.2f,r=Mathf.Sqrt(nx*nx+nz*nz);
            if(r>1.27f)continue;
            float bx=x+rx*nx,bz=z+rz*nz,y=GladeGround(bx,bz);
            float foliage=Mathf.PerlinNoise(43f+bx*.32f,bz*.37f);
            float leaf=Mathf.PerlinNoise(17f+.88f*bx+.36f*bz,24f+.89f*bz);
            float opening=(1-r)*2.65f+.5f*foliage+.18f*S(nx*4+nz*5+phase);
            float dapples=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.37f,.73f,.65f*foliage+.35f*leaf));
            float sun=Mathf.Clamp01(opening)*(.18f+.82f*dapples);
            // Broad feathered penumbra and a few irregular bright islands within it.
            if(R()>.13f+.80f*Mathf.Clamp01(opening))continue;
            var pos=new Vector3(bx,y+Range(.012f,.042f),bz);
            Color hue=Color.Lerp(Color.Lerp(Moss,sage,.52f*leaf),ivory,.75f*sun);
            Fleck(pos,hue,.14f+sun*(.51f+.24f*leaf),Motion.Ground,phase,0,.62f+.21f*sun);
            if(i%5==0 && leaf>.43f){
                float a=Range(0,Tau),len=Range(.04f,.19f),lean=Range(.28f,.67f);
                Vector3 axis=new Vector3(C(a)*lean,1,S(a)*lean)*len;
                for(int j=0;j<4;j++){
                    float t=(j+R())/4;
                    Fleck(pos+t*axis+Vector3.right*(.29f*len*t*t),hue,.22f+.48f*sun,
                        Motion.Blade,phase+.14f*bx,t*.14f,.50f);
                }
            }
        }
        // The taller undergrowth forms broken banks under the surrounding crowns.
        for(int n=0;n<720;n++){
            float a=Range(0,Tau),r=Range(.76f,1.22f);
            float bx=x+rx*r*C(a),bz=z+rz*r*S(a);
            float cluster=Mathf.PerlinNoise(bx*.64f+24,bz*.55f+13);
            if(cluster<.36f)continue;
            float h=Range(.09f,.39f)*(.4f+cluster);
            Vector3 foot=new Vector3(bx,GladeGround(bx,bz),bz);
            Color tint=Color.Lerp(Moss,sage,cluster);
            for(int j=0;j<3;j++){
                float dir=Range(0,Tau);
                Vector3 across=new Vector3(C(dir)*h,0,S(dir)*h);
                for(int k=0;k<6;k++){
                    float t=(k+R())/6;
                    Vector3 blade=foot+across*(t*t*.65f)+Vector3.up*(h*(1.1f*t-.23f*t*t));
                    Fleck(blade,tint,.25f+.29f*t,Motion.Blade,phase+.12f*bz,t*.30f,.58f);
                }
            }
        }
    }

    void GladeTree(Vector3 root,float h,float phase,float intensity)
    {
        float radius=h*Range(.024f,.047f);
        var lean=new Vector3(C(phase),0,S(phase));
        Vector3 crotch=root+Vector3.up*(h*.53f)+lean*h*.08f;
        Vector3 crown=root+Vector3.up*h+lean*(h*.22f)+Vector3.right*(.12f*h*S(phase));
        for(int i=0;i<1100;i++){
            float t=R(),a=Range(0,Tau);
            float r=radius*(.10f+.74f*(1-t)+.56f*Mathf.Exp(-12*t)*(.54f+.46f*C(5*a+phase)));
            Vector3 p=FernArc(root,crotch,crown,t)+r*new Vector3(C(a),0,S(a));
            float stria=.5f+.5f*C(a*20+.8f*S(5*t+phase)+.3f*C(58*t));
            float rim=Mathf.Pow(.5f+.5f*C(a-phase),2);
            Fleck(p,Color.Lerp(Bark,Birch,.47f*stria+.3f*rim),intensity*(.13f+.58f*rim+.2f*stria),Motion.Wood,phase,0,.74f);
        }
        for(int b=0;b<7;b++){
            float a=phase+b*2.4f+Range(-.32f,.32f),t=Range(.37f,.85f);
            var dir=new Vector3(C(a),0,S(a));
            Vector3 joint=FernArc(root,crotch,crown,t);
            Vector3 shoulder=joint+dir*(h*Range(.10f,.21f))+Vector3.up*(h*.055f);
            Vector3 tip=shoulder+dir*(h*.16f)+Vector3.up*(h*Range(.11f,.27f));
            Fibre(joint,shoulder,tip,42,Bark,.60f*intensity,Motion.Wood,phase);
            for(int twig=0;twig<4;twig++){
                float ang=a+Range(-1.25f,1.25f);
                var start=Vector3.Lerp(shoulder,tip,Range(.25f,.84f));
                var end=start+new Vector3(C(ang)*.13f,Range(.045f,.13f),S(ang)*.13f)*h;
                Fibre(start,Vector3.Lerp(start,end,.55f)-Vector3.up*.23f,end,20,Birch,.44f*intensity,Motion.Wood,phase);
                float branchLight=intensity*Range(.79f,1.09f);
                for(int spray=0;spray<2;spray++){
                    float az=ang+(spray==0?-1:1)*Range(.42f,1.05f);
                    Vector3 joint2=Vector3.Lerp(start,end,spray==0?.61f:.91f);
                    float len=h*Range(.13f,.20f);
                    Vector3 shoot=new Vector3(C(az),Range(-.26f,.33f),S(az))*len;
                    Vector3 sag=Vector3.up*len*Range(.065f,.19f);
                    Fibre(joint2,joint2+shoot*.49f+sag,joint2+shoot,13,SunMoss,branchLight*.42f,Motion.Leaf,phase,.38f);
                    Vector3 side=new Vector3(-S(az),Range(-.45f,.15f),C(az)).normalized;
                    for(int leaf=0;leaf<8;leaf++){
                        float u=.12f+.84f*leaf/7f,hand=leaf%2==0?1:-1;
                        Vector3 stem=joint2+shoot*u+sag*2*u*(1-u);
                        Vector3 axis=(shoot.normalized*(.30f+.30f*u)+side*(hand*(.86f-.19f*u))+
                            Vector3.down*Range(.16f,.66f)).normalized;
                        float length=h*Range(.029f,.060f)*(1-.23f*u);
                        // Thin leaves have two pointed ends, a faceted blade and an interrupted central vein.
                        Vector3 lateral=Vector3.Cross(axis,new Vector3(.18f,Range(.36f,.92f),-.44f)).normalized;
                        float halfWidth=length*Range(.22f,.39f),curve=length*Range(.08f,.24f);
                        float sun=Mathf.Clamp01(.45f+.26f*C(phase+az)+.20f*hand+.14f*u);
                        Color face=Color.Lerp(RGB(0x648058),RGB(0xb7c98b),sun);
                        Color edge=Color.Lerp(face,Silk,.19f+.19f*sun);
                        for(int k=0;k<5;k++){
                            float v=.045f+.91f*k/4f,bulge=Mathf.Sin(Mathf.PI*v);
                            Vector3 mid=stem+axis*length*v+Vector3.up*(bulge*curve);
                            Fleck(mid,face,(.50f+.23f*sun)*branchLight,Motion.Leaf,phase,.37f,.80f);
                            if(k==0 || k==4)continue;
                            for(int j=-1;j<=1;j+=2){
                                Vector3 p=mid+lateral*(j*halfWidth*bulge)+Vector3.down*(halfWidth*.25f*bulge);
                                Fleck(p,j>0?edge:face,(.54f+.39f*sun)*branchLight,Motion.Leaf,phase,.38f,.81f);
                            }
                        }
                    }
                }
            }
        }
    }

    static float WaterCourse(float z) => SurveyFlightPath.At(Place.Marsh,z).x+1.25f*S(z*.18f+.4f);
    void ReedChannel(float end,float spread)
    {
        float width=1.2f+1.25f*spread;
        for(int i=0;i<31700;i++){
            float z=Range(-4,end),offset=Signed()*width, x=WaterCourse(z)+offset;
            float line=.5f+.5f*C(z*11f+1.7f*S(x*1.8f)+.24f*x);
            if(i%5==0)
            {
                // The channel used to end at a hard luminous cut. Keep the
                // base of each bank continuous through to the first reeds.
                float side=offset<0?-1:1;
                float shore=WaterCourse(z)+side*(width-.055f+2.25f*Mathf.Abs(offset)/width);
                Fleck(new Vector3(shore,-1.73f+.023f*line,z),Color.Lerp(Olive,DryReed,line),
                    .19f+.26f*line,Motion.Ground,0,0,.88f);
                continue;
            }
            Fleck(new Vector3(x,-1.74f+.018f*S(z*3+x),z),Color.Lerp(Brook,Silk,.34f*line),
                .045f+.60f*Mathf.Pow(line,9),Motion.Surface,0,0,.71f);
        }
        int clumps=Mathf.CeilToInt(end*2.40f);
        for(int i=0;i<clumps;i++){
            float z=Range(-2,end),side=i%2==0?1:-1;
            float bank=width+.12f+Mathf.Pow(R(),1.4f)*8.9f;
            var foot=new Vector3(WaterCourse(z)+side*bank,-1.73f+Range(-.036f,.005f),z);
            int stalks=4+(int)(R()*3);
            for(int j=0;j<stalks;j++){
                var baseP=foot+new Vector3(Signed()*.54f,0,Signed()*.53f);
                float h=Range(1.9f,3.65f)*(1+.13f*S(z*.29f));
                Reed(baseP,h,Range(0,Tau));
            }
        }
    }

    void Reed(Vector3 foot,float h,float phase)
    {
        float lean=h*(.09f+.10f*C(phase));
        var tip=foot+new Vector3(lean,h,.14f*S(phase)*h);
        var bend=Vector3.Lerp(foot,tip,.55f)+Vector3.left*lean*.29f;
        Fibre(foot,bend,tip,28,DryReed,.53f,Motion.Blade,phase,.66f);
        for(int blade=0;blade<2;blade++){
            var root=Vector3.Lerp(foot,tip,Range(.20f,.58f));
            float hand=blade==0?1:-1;
            var end=root+new Vector3(hand*Range(.41f,.87f),Range(.19f,.59f),S(phase)*.35f);
            Fibre(root,Vector3.Lerp(root,end,.49f)+Vector3.up*.29f,end,15,Moss,.45f,Motion.Blade,phase,.62f);
        }
        float head=h*Range(.18f,.27f);
        Vector3 rise=new Vector3(.53f,1,.12f*S(phase))*head;
        for(int ear=0;ear<16;ear++){
            float t=(ear+.5f)/16, a=ear*2.39996f+phase;
            var baseP=tip+rise*t;
            float awn=head*(.24f+.56f*S(Mathf.PI*t))*(1-.47f*t);
            var end=baseP+new Vector3(C(a)*awn,awn*.67f,S(a)*awn*.56f);
            Fibre(baseP,.51f*baseP+.49f*end+Vector3.up*.055f,end,6,Silk,.66f,Motion.Blade,phase,.83f);
        }
    }

    static float FlowerSlope(float x,float z)
        => -1.88f+.75f*S(.24f*x+.14f*z)+.49f*S(.32f*x-.105f*z+.8f)+.22f*C(.39f*z);
    void FlowerHills(float end,float spread)
    {
        for(int i=0;i<43200;i++){
            float z=Range(-3,end),x=SurveyFlightPath.At(Place.Marsh,z).x+Signed()*Range(4,15), y=FlowerSlope(x,z);
            float bands=.5f+.5f*S(x*2.18f+.77f*z+.6f*S(z*.34f));
            Fleck(new Vector3(x,y,z),Color.Lerp(Moss,FernGreen,.56f*bands),.15f+.24f*bands,Motion.Ground,0,0,.79f);
        }
        int patches=Mathf.CeilToInt(end*2.5f);
        for(int i=0;i<patches;i++){
            float z=Range(-1,end),x=SurveyFlightPath.At(Place.Marsh,z).x+Signed()*Range(3,15);
            int count=6+(int)(R()*7);
            Color hue=i%6==0?Cornflower:(i%3==0?PetalPink:PetalCream);
            for(int j=0;j<count;j++){
                float bx=x+Bell()*(.53f+spread*1.3f),bz=z+Bell()*(.62f+spread);
                var root=new Vector3(bx,FlowerSlope(bx,bz),bz);
                Flower(root,Range(.44f,1.13f),hue,Range(0,Tau));
            }
        }
    }

    void Flower(Vector3 foot,float h,Color hue,float phase)
    {
        Vector3 head=foot+new Vector3(.18f*h*C(phase),h,.16f*h*S(phase));
        Fibre(foot,Vector3.Lerp(foot,head,.52f)+Vector3.left*.065f,head,14,FernGreen,.47f,Motion.Blade,phase,.45f);
        var leaf=Vector3.Lerp(foot,head,.42f);
        var blade=leaf+new Vector3(.21f*C(phase),.12f,.20f*S(phase));
        Fibre(leaf,Vector3.Lerp(leaf,blade,.49f)+Vector3.up*.035f,blade,6,Olive,.49f,Motion.Blade,phase,.22f);
        Vector3 side=new Vector3(C(phase),0,S(phase));
        float tilt=Range(.38f,.86f);
        Vector3 up=(Vector3.up*tilt+new Vector3(-side.z,0,side.x)*(1-tilt)).normalized;
        int petals=6+(int)(R()*4);
        float radius=Range(.083f,.144f)*(h*.5f+.54f);
        for(int j=0;j<petals;j++){
            float a=Tau*j/petals, len=radius*Range(.83f,1.12f);
            Vector3 axis=C(a)*side+S(a)*up, tangent=C(a)*up-S(a)*side;
            for(int k=0;k<6;k++){
                float t=(k+R())/6;
                Vector3 p=head+len*(axis*(.18f+.82f*t)+tangent*(.17f*S(Mathf.PI*t)*Signed()));
                Fleck(p,hue,.64f+.22f*t,Motion.Blade,phase,.45f,.60f);
            }
        }
        Fleck(head,Straw,.86f,Motion.Blade,phase,.45f,.92f);
    }
}
}
