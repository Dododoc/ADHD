using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The waterline is shared by the wet sand, breakers, reed beds and half-submerged stones.
internal sealed class ThoughtShoreline
{
    enum Surface { Bank, Water, Foam, Reeds, Stone, Distance, Bottom, Eddy, Tideway, Distributary, Gull, Spray }
    readonly System.Random random;
    readonly List<Vector3> vertices = new();
    readonly List<Vector2> corners = new();
    readonly List<Vector4> attributes = new();
    readonly List<Color32> colours = new();
    readonly List<int> indices = new();
    readonly List<Vector4> wetStones = new(); // x, z, cross-shore and alongshore radii
    static readonly Vector2[] Triangle = { new(-1,-1), new(3,-1), new(-1,3) };
    static readonly Color Deep = new Color32(50,88,107,255), Pool = new Color32(111,178,181,255),
        Silver = new Color32(223,232,221,255), Sand = new Color32(166,131,98,255),
        Ochre = new Color32(220,193,144,255), Rock = new Color32(93,103,112,255);
    // The wash keeps a trace of turquoise; reflections farther out pick up a cooler blue.
    static readonly Color Wash = new Color32(101,180,189,255), FoamTip = new Color32(213,234,231,255),
        WaterShadow = new Color32(48,90,120,255), BlueGlint = new Color32(205,231,239,255);
    ThoughtShoreline(int seed) { random=new System.Random(seed); }
    float R() => (float)random.NextDouble();
    float Between(float a,float b) => Mathf.Lerp(a,b,R());
    float Spread() => R()+R()-1;
    static float S(float x) => Mathf.Sin(x);
    static float C(float x) => Mathf.Cos(x);
    static float Coast(float z) => -1.25f+1.88f*S(.205f*z-.9f)+.77f*S(.59f*z+.4f)+.32f*C(.97f*z);
    static float BankHeight(float inland) => .02f+.11f*Mathf.Max(0,inland);
    float Station() => -4+75*Mathf.Pow(R(),1.34f);

    void Grain(Vector3 point,Color pigment,float intensity,float size,Surface surface,float detail=0)
    {
        int start=vertices.Count;
        Color32 ink=pigment;
        ink.a=(byte)Mathf.RoundToInt(255*Mathf.Clamp01(intensity*Between(.60f,1)));
        Vector4 props=new((int)surface,size,R(),detail);
        for(int i=0;i<3;i++){
            vertices.Add(point);colours.Add(ink);corners.Add(Triangle[i]);attributes.Add(props);indices.Add(start+i);
        }
    }

    void TidalEdge()
    {
        // Broken, nearly parallel lace. Each segment has its own width and length.
        for(int i=0;i<460;i++){
            float z0=Station(), length=Between(.50f,4.9f);
            float lane=Mathf.Pow(R(),2.4f)*2.1f, phase=Between(0,6.28f);
            int count=(int)(length*Between(30,68));
            for(int n=0;n<count;n++){
                float u=R(), z=z0+u*length;
                float w=lane+.09f*S(z*2.7f+phase)+.13f*S(3.14f*u)+Spread()*(.018f+.065f*lane);
                float edge=Mathf.Sin(Mathf.PI*u);
                Grain(new Vector3(Coast(z)+w,.015f,z),Color.Lerp(Wash,FoamTip,R()*.74f),(.23f+.69f*edge)/(1+lane*.86f),Between(.60f,1.21f),Surface.Foam,lane);
            }
        }
        // Water farther out carries long cross-ripples, interrupted by darker pools.
        for(int i=0;i<890;i++){
            float z0=Station(),x0=Coast(z0)+Between(.3f,36), length=Between(.48f,5.8f);
            float phase=Between(0,6.28f), brightness=Between(.22f,.97f);
            for(int n=0,nMax=(int)(32*length);n<nMax;n++){
                float u=R(),x=x0+length*(u-.5f);
                float z=z0+.20f*S(1.1f*x+phase)+.19f*(x-x0)+Spread()*.068f;
                if(x<Coast(z)+.15f)continue;
                float l=brightness*(.22f+.78f*S(Mathf.PI*u));
                Grain(new Vector3(x,.018f,z),Color.Lerp(WaterShadow,BlueGlint,.21f+.76f*l),l*.82f,Between(.64f,1.33f),Surface.Water);
            }
        }
    }

    void LakeBed()
    {
        // Refraction traces only pieces of the light network on the submerged sand.
        // Their tips taper away where the bed drops out of sight.
        for(int i=0;i<150000;i++){
            float z=Station(),off=13*Mathf.Pow(R(),1.48f),x=Coast(z)+off;
            float depth=.055f+.35f*(1-Mathf.Exp(-off*.34f));
            float lens=S(2.6f*x+.88f*S(1.57f*z))+.71f*C(2.18f*z+.94f*S(1.61f*x))+.40f*S(1.17f*x-1.69f*z);
            float ridge=Mathf.Exp(-10.5f*Mathf.Abs(lens-.13f));
            float patch=.5f+.5f*S(.93f*x+.50f*z+.78f*S(.73f*z));
            float light=(.055f+.82f*ridge)*(.20f+.80f*patch)*Mathf.Exp(-off*.092f);
            if(light<.075f)continue;
            Grain(new Vector3(x,-depth,z),Color.Lerp(WaterShadow,Wash,.32f+.57f*ridge),light,Between(.65f,1.15f),Surface.Bottom);
        }
    }

    void Sandbar()
    {
        for(int i=0;i<52000;i++){
            float z=Station(),inland=Between(-2.4f,13),x=Coast(z)-inland;
            float band=.5f+.5f*C(8.8f*inland+1.8f*S(z*.81f)+.69f*S(z*2.3f));
            float light=.10f+.51f*Mathf.Pow(band,4.6f);
            float height=inland<0 ? inland*.10f : BankHeight(inland);
            Grain(new Vector3(x,height+.018f*band,z),Color.Lerp(inland<0?Rock:Sand,Ochre,R()*.72f),light,Between(.53f,1.23f),Surface.Bank);
        }
    }

    void Boulder(float x,float z,float scale)
    {
        float w=scale*Between(.77f,1.5f), d=scale*Between(.7f,1.12f), h=scale*Between(.34f,.65f);
        float baseY=BankHeight(Coast(z)-x)-.045f,angle=Between(0,6.28f);
        int nMax=(int)Mathf.Clamp(65+scale*scale*2300,70,4000);
        for(int n=0;n<nMax;n++){
            float theta=Between(0,6.28f),v=R(),ring=Mathf.Sqrt(1-v*v);
            float nx=C(theta)*ring,nz=S(theta)*ring,edge=1+.055f*S(3*theta+angle)*ring;
            float px=x+nx*w*edge,pz=z+nz*d*edge;
            float light=Mathf.Clamp01(.36f*v-.35f*nx+.30f*nz+.12f);
            float seam=.5f+.5f*C(18*v+3*nx+S(theta+angle));
            Grain(new Vector3(px,baseY+v*h*edge,pz),Color.Lerp(Rock,Silver,light),.11f+.70f*light+.11f*seam,Between(.58f,1.18f),Surface.Stone);
        }
        // A small broken meniscus sits level around each stone that meets the water.
        if(x<Coast(z))return;
        if (scale>=.48f) wetStones.Add(new Vector4(x,z,w,d));
        for(int i=0;i<(int)(190*scale);i++){
            float a=Between(0,6.28f),ring=Between(1.04f,1.2f);
            Grain(new Vector3(x+C(a)*w*ring,.02f,z+S(a)*d*ring),Pool,Between(.22f,.65f),.76f,Surface.Water);
        }
    }

    void ShorePlants(float x,float z,float scale)
    {
        float h0=BankHeight(Coast(z)-x);
        for(int reed=0;reed<18;reed++){
            float dx=Between(-.26f,.26f),dz=Between(-.20f,.20f),h=scale*Between(.40f,1.32f);
            float bend=Between(-.46f,.44f), tip=Between(.75f,.84f);
            for(int i=0;i<47;i++){
                float u=(i+R())/47;
                float plume=i%2==0 && reed%4==0 && u>tip ? .025f*S(Mathf.PI*(u-tip)/(1-tip)) : 0;
                Grain(new Vector3(x+dx+h*bend*u*u+Spread()*plume,h0+h*u,z+dz+.12f*h*u*u),
                    Color.Lerp(Sand,Ochre,u),.29f+.50f*u,plume>0?1.2f:.77f,Surface.Reeds,u*u);
            }
        }
    }

    void Headland()
    {
        for(int i=0;i<23000;i++){
            float x=Between(-90,91);
            // The banks open into a channel in the middle of the horizon.
            float left=Mathf.Exp(-Mathf.Pow((x+50)/26,2));
            float right=Mathf.Exp(-Mathf.Pow((x-60)/21,2));
            float ridge=(8*left+5*right)*(.79f+.13f*S(.23f*x)+.07f*S(.75f*x));
            if(ridge<.06f)continue;
            float top=R(),v=top<.25f?Between(.968f,1f):R();
            float z=Between(95,98)+1.7f*S(x*.22f);
            Grain(new Vector3(x,ridge*v,z),Color.Lerp(Deep,Pool,v*.51f),(.16f+.32f*v)*(top<.25f?1:.38f),Between(.64f,1.15f),Surface.Distance);
        }
    }

    void TidalChannels()
    {
        // The same waterline feeds a slow eddy behind a stone, an alongshore
        // ribbon of foam, or two additional tidal fingers opening out to sea.
        // Short bundles of dots follow the water surface through the whole walk.
        for (int bend=0; bend<8; bend++)
        {
            float z0=4.2f+7.1f*bend;
            float phase=.82f*bend;
            // A sheltered rock leaves a crescent on its seaward side. In an
            // opening between stones, the same wash pools in the shallow bed.
            Vector4 stone=new Vector4(Coast(z0)+2.15f,z0,1.12f,1.25f);
            float nearest=2.9f;
            foreach (Vector4 wet in wetStones)
            {
                float distance=Mathf.Abs(wet.y-z0);
                if (distance>=nearest) continue;
                nearest=distance;
                stone=wet;
            }
            for (int lane=0; lane<4; lane++)
            {
                bool eddy=lane==0;
                float side=lane==2 ? -1f : 1f;
                Surface kind=eddy ? Surface.Eddy : lane==1 ? Surface.Tideway : Surface.Distributary;
                int samples=eddy ? 920 : 770;
                for (int i=0; i<samples; i++)
                {
                    float u=R(), filament=Spread(), taper=S(Mathf.PI*u);
                    float x,z;
                    if (eddy)
                    {
                        float angle=4.95f*u+.83f;
                        float radius=1.69f-.44f*u+.10f*S(3*angle+phase)+.11f*filament;
                        x=stone.x+radius*C(angle)*stone.z;
                        z=stone.y+radius*S(angle)*stone.w;
                    }
                    else
                    {
                        z=z0-1.7f+7.7f*u;
                        float width=1.48f+.34f*S(.38f*z+phase);
                        if (lane>1)
                        {
                            float branch=u*u*(3-2*u);
                            width+=branch*(side<0 ? 1.8f : 4.8f);
                            z-=branch*(side<0 ? 2.2f : 4.25f);
                        }
                        x=Coast(z)+width+.16f*S(4.1f*u+phase)+filament*(.06f+.14f*taper);
                    }
                    if (x<=Coast(z)+.07f) continue;
                    float crease=.5f+.5f*C(8*filament+1.23f*S(6.6f*u+phase));
                    float broken=.42f+.58f*Mathf.Pow(.5f+.5f*S(19*u+.92f*phase),2);
                    float light=(.16f+.64f*crease)*taper*broken;
                    Grain(new Vector3(x,.028f,z),Color.Lerp(Wash,FoamTip,.34f+.50f*crease),
                        light,Between(.75f,1.25f),kind,u);
                }
            }
        }
    }

    void PassingGulls()
    {
        // A loose echelon above the low sun. Each wing has a swept leading
        // edge, overlapping flight feathers and a narrow, trailing tip.
        for (int i=0;i<7;i++)
        {
            int rank=(i+1)/2, side=i%2==0 ? 1 : -1;
            float span=Between(1.05f,1.48f);
            float z=46f+rank*4.7f+side*rank*.82f;
            Vector3 centre=new(5.6f+rank*side*5.12f+Spread(),8.31f+.74f*rank+Spread()*1.32f+side*.79f,z);
            for (int wing=-1;wing<=1;wing+=2)
            for (int k=0;k<202;k++)
            {
                float u=(k+R())/202, feather=R();
                float chord=(.245f+.043f*C(39*u)*u)*(1-u*u*u);
                var p=new Vector3(wing*u,.119f*S(4.15f*u)-.043f*feather+.025f*Spread(),
                    -.14f*S(u*3.67f)+.24f*u*u+chord*feather);
                // Store the shared flight phase in the integer part and
                // signed wing span in the fraction. Body points stay centred.
                Grain(centre+p*span,Color.Lerp(Silver,Ochre,feather*.7f),.71f-.22f*feather,.96f,
                    Surface.Gull,i+.5f+wing*u*span*.30f);
            }
            for (int k=0;k<71;k++)
            {
                float u=R(), w=.096f*(1-u)+.13f*u*u*u;
                Grain(centre+span*new Vector3(w*Spread(),-.06f+.047f*Spread(),.68f*u-.24f),
                    Silver,.58f,.83f,Surface.Gull,i+.5f);
            }
        }
    }

    void SprayAndShingle()
    {
        // Strands of spray lift off the same travelling crest, with a
        // different air time and height for every droplet.
        for (int i=0;i<128;i++)
        {
            float station=Between(-3,54), lane=Between(.07f,.69f);
            for (int j=0;j<52;j++)
            {
                float z=station+.66f*Spread();
                var p=new Vector3(Coast(z)+lane+.16f*Spread(),.039f,z);
                Grain(p,Color.Lerp(FoamTip,Ochre,.43f*R()),Between(.24f,.78f),Between(.61f,1.08f),
                    Surface.Spray,.08f+.36f*R()*R());
            }
        }
        // Slender remnants of the previous wash left on the exposed sand.
        for (int i=0;i<94;i++)
        {
            float station=Between(-3,54), lane=Between(.38f,3.6f), length=Between(.6f,3.25f);
            for (int j=0;j<78;j++)
            {
                float u=R(),z=station+u*length;
                float inland=lane+.31f*S(Mathf.PI*u)+.12f*Spread();
                Grain(new Vector3(Coast(z)-inland,BankHeight(inland)+.02f,z),
                    Color.Lerp(Sand,Ochre,R()),.12f+.25f*S(Mathf.PI*u),Between(.72f,1.12f),Surface.Bank);
            }
        }
    }

    internal static Mesh Build(int seed, bool exhibition=false)
    {
        var s=new ThoughtShoreline(seed);
        s.TidalEdge();s.Sandbar();s.Headland();
        for(int i=0;i<31;i++){
            float z=i*2.2f+s.Between(-.8f,.8f),x=Coast(z)+s.Between(-3.5f,4.1f);
            for(int j=0;j<4;j++)s.Boulder(x+s.Spread()*1.2f,z+s.Spread()*.95f,s.Between(.14f,j==0?.88f:.46f));
            if(i%2==0)s.ShorePlants(Coast(z)-s.Between(.65f,3.7f),z,s.Between(.73f,1.35f));
        }
        s.Boulder(-2.5f,4.4f,.79f);s.Boulder(3.45f,6.95f,.92f);
        s.ShorePlants(-4.8f,4.9f,1.35f);
        s.LakeBed();
        s.TidalChannels();
        if (exhibition) { s.PassingGulls(); s.SprayAndShingle(); }
        var mesh=new Mesh{name="얕은 물가 · 물결과 젖은 모래",indexFormat=IndexFormat.UInt32,hideFlags=HideFlags.DontSave};
        mesh.SetVertices(s.vertices);mesh.SetColors(s.colours);
        mesh.SetUVs(0,s.corners);mesh.SetUVs(1,s.attributes);
        mesh.SetIndices(s.indices,MeshTopology.Triangles,0);
        mesh.UploadMeshData(true);
        return mesh;
    }
}
