using System.Collections.Generic;
using UnityEngine;

namespace ProjectionHabitats
{
    internal sealed partial class PassageHabitat
    {
        // Bands 0..15 are solid material IDs. The sampler reserves the next 16 for lifted surface flecks.
        const int Leaf = 7, Quartz = 9, Water = 10, Stem = 11, Limestone = 12, Coral = 13, Kelp = 14, Sand = 15;

        internal static Mesh BuildWalk(Place place, int seed, List<SurfaceSite> sites)
        {
            sites.Clear();
            var habitat = new PassageHabitat(place, seed);
            switch (place)
            {
                case Place.Forest:
                    habitat.Ground(); habitat.Trunks(true); habitat.Undergrowth();
                    break;
                case Place.Sea:
                    habitat.WaterBed(false); habitat.Sea(); habitat.Reef(); habitat.ShelfCorals();
                    break;
                case Place.Shallows:
                    habitat.WaterBed(true); habitat.Shoals();
                    break;
                case Place.Cosmos:
                    habitat.Space(false);
                    habitat.Body(new Vector3(26,-22,46),Vector3.one*17.5f,8,new Color(.38f,.32f,.42f),.0015f);
                    break;
                case Place.Grotto:
                    habitat.Karst();
                    break;
                case Place.Marsh:
                    habitat.Meadow(); habitat.ReedHeads();
                    break;
                case Place.Sky:
                    // Knots in the drifting banks are used by the chapter lettering.
                    for (int i=0;i<600;i++)
                    {
                        float z=64*habitat.R(), x=habitat.S()*19;
                        sites.Add(new SurfaceSite {position=new Vector3(x,-.8f+1.5f*Mathf.Sin(z*.12f+x*.18f),z),
                            normal=Vector3.up,band=new Vector2(z,0),ink=new Color(.65f,.69f,.76f)});
                    }
                    return null;
                default:
                    return null;
            }
            return habitat.Finish(sites);
        }

        void LeafSpray(Vector3 end,Vector3 joint)
        {
            // A twig protrudes beyond the canopy. Folded, pointed leaves alternate along it.
            var axis=(end-joint).normalized;
            Vector3 twig=end+axis*(.8f+R()*.55f);
            Limb(end,twig,.031f,.007f,1,bark);
            for(int j=0;j<8;j++){
                Vector3 at=Vector3.Lerp(end,twig,(j+.4f)/9);
                Vector3 mid=Vector3.Cross(axis,Vector3.up).normalized*(j%2==0?1:-1);
                Vector3 tip=at+.30f*mid+.16f*axis-Vector3.up*.055f;
                Patch(2,3,(u,v)=>Vector3.Lerp(at,tip,v)
                    +axis*((u-.5f)*.17f*Mathf.Sin(v*Mathf.PI))
                    +Vector3.up*(.032f*Mathf.Sin(v*Mathf.PI)*(1-Mathf.Abs(2*u-1))),end.z,Leaf,moss);
            }
        }

        void Shoals()
        {
            for(int i=0;i<52;i++){
                float z=R()*64,x=(i%2==0?-1:1)*(2.3f+R()*12);
                float r=.08f+.38f*Mathf.Pow(R(),2);
                Body(new Vector3(x,.075f+.10f*R(),z),new Vector3(r*1.4f,r*.77f,r),3,
                    Color.Lerp(new Color(.29f,.33f,.31f),new Color(.53f,.47f,.40f),R()),.13f);
            }
        }

        void Undergrowth()
        {
            // Roots leave the buttresses; leaf blades fold about a raised midrib.
            for (int i=0;i<180;i++)
            {
                Vector3 basePoint=new((i%2==0?-1:1)*(2.2f+R()*7),.05f,R()*64);
                for(int j=0;j<3;j++)
                {
                    float a=R()*6.28f;
                    Vector3 dir=new(Mathf.Cos(a),0,Mathf.Sin(a));
                    Vector3 tip=basePoint+dir*(.4f+R()*.7f);
                    Patch(2,3,(u,v)=>Vector3.Lerp(basePoint,tip,v)+Vector3.up*(.2f+.85f*Mathf.Sin(v*2.4f)+.05f*(1-Mathf.Abs(u*2-1)))
                        +Vector3.Cross(dir,Vector3.up)*((u-.5f)*.29f*Mathf.Sin(v*Mathf.PI)),basePoint.z,Leaf,Color.Lerp(moss,new Color(.45f,.52f,.25f),R()));
                }
            }
        }

        void ReedHeads()
        {
            for(int i=0;i<240;i++)
            {
                float z=R()*64,x=(i%2==0?-1:1)*(2.1f+R()*8), h=1.5f+.9f*R();
                var foot=new Vector3(x,.18f,z);
                var head=foot+new Vector3(.22f,h,0);
                Limb(foot,head,.014f,.01f,Stem,moss);
                for(int j=0;j<5;j++)
                {
                    float a=j*2.4f, level=j*.045f;
                    var joint=head+Vector3.up*level;
                    var end=joint+new Vector3(.16f*Mathf.Cos(a),.13f,.16f*Mathf.Sin(a));
                    Limb(joint,end,.022f,.003f,Stem,new Color(.68f,.55f,.35f));
                }
            }
        }

        static float Seafloor(float x,float z,bool shallow)
        {
            float ripples=.055f*Mathf.Sin(x*2.2f+Mathf.Sin(z*.41f)+z*.45f);
            if(shallow)return -.05f+ripples+.05f*Mathf.Sin(x*.22f+z*.19f);
            return -.94f+.34f*Mathf.Sin(x*.42f+z*.17f)+.33f*Mathf.Sin(z*.32f-x*.18f)+ripples;
        }

        void WaterBed(bool shallow)
        {
            for(int bay=0;bay<16;bay++)
            {
                float start=bay*4;
                Patch(90,12,(u,v)=>{
                    float x=(u-.5f)*72,z=start+4*v;
                    return new Vector3(x,Seafloor(x,z,shallow),z);
                },start+2,Sand,new Color(.66f,.62f,.45f));
                Patch(52,8,(u,v)=>new Vector3((u-.5f)*84,shallow?.29f:5.25f,start+4*v),
                    start+2,Water,new Color(.4f,.68f,.66f));
            }
        }

        void Reef()
        {
            for(int i=0;i<74;i++)
            {
                float x=(i%2==0?-1:1)*(2.15f+R()*8), z=R()*64;
                var basePoint=new Vector3(x,Seafloor(x,z,false),z);
                float size=.48f+1.25f*R();
                if(i%3!=0)
                {
                    // Flat kelp blades have a broad middle, a bent spine and a tapered tip.
                    for(int j=0;j<8;j++){
                        float a=R()*6.28f,h=size*(.6f+1.3f*R()),phase=R()*5,w=.09f+.12f*R();
                        Vector3 axis=new(Mathf.Cos(a),0,Mathf.Sin(a));
                        Patch(2,10,(u,v)=>basePoint+Vector3.up*(v*h)+axis*(.15f+.47f*v*v+.17f*Mathf.Sin(6*v+phase)*v)
                            +Vector3.Cross(axis,Vector3.up)*((u-.5f)*w*Mathf.Sin(v*Mathf.PI)*(1+.16f*Mathf.Sin(v*30)))
                            +axis*(.048f*Mathf.Sin(v*Mathf.PI)*(1-Mathf.Abs(u*2-1))),z,Kelp,
                            Color.Lerp(new Color(.09f,.28f,.22f),new Color(.47f,.52f,.24f),R()));
                    }
                }
                else
                {
                    // A flattened fan of forks grows from a shared base into the current.
                    Vector3 axis=Quaternion.Euler(0,S()*45f,0)*Vector3.right;
                    Color pigment=Color.Lerp(new Color(.52f,.32f,.30f),new Color(.70f,.53f,.40f),R());
                    for(int j=-3;j<=3;j++){
                        var end=basePoint+size*(Vector3.up*(1.1f-.12f*Mathf.Abs(j))+axis*j*.23f);
                        Limb(basePoint,end,.060f*size,.018f*size,Coral,pigment);
                        for(int k=0;k<3;k++){
                            var joint=Vector3.Lerp(basePoint,end,.32f+k*.20f);
                            float side=k%2==0?1:-1;
                            var fork=joint+(Vector3.up*.3f+axis*.17f*side)*size;
                            Limb(joint,fork,.021f*size,.006f*size,Coral,pigment);
                        }
                    }
                }
            }
        }

        void ShelfCorals()
        {
            // Shingled plates on each outcrop share a foot; their pale feeding rims face the open channel.
            for(int colony=0;colony<32;colony++){
                float side=colony%2==0?-1:1,z=(colony+.48f*R())*2f;
                float x=side*(3.6f+3.6f*R()), bed=Seafloor(x,z,false);
                float scale=.62f+.75f*R();
                var foot=new Vector3(x,bed+.32f*scale,z);
                Body(foot,new Vector3(1.38f,.76f,1.25f)*scale,3,new Color(.16f,.26f,.29f),.19f);
                for(int shelf=0;shelf<5;shelf++){
                    float turn=R()*6.28f,rad=scale*(.72f+.55f*R())*(1-.084f*shelf);
                    var axis=new Vector3(-side,0,.42f*S()).normalized;
                    var cross=Vector3.Cross(Vector3.up,axis);
                    var at=foot+new Vector3(-side*.15f*shelf,.15f+.24f*shelf,.22f*S())*scale;
                    Color c=colony%3==0?new Color(.52f,.26f,.37f):new Color(.22f,.52f,.47f);
                    Patch(25,5,(u,v)=>{
                        float angle=(u-.5f)*4.8f;
                        float r=rad*v*(1+.11f*Mathf.Sin(angle*5+turn)+.10f*Mathf.Cos(angle*3));
                        float crest=.068f*Mathf.Sin(angle*5+turn)*v*v+.11f*v*v;
                        return at+r*(axis*Mathf.Cos(angle)+cross*Mathf.Sin(angle))+Vector3.up*scale*(crest+.09f*v);
                    },at.z,13,c);
                }
            }
        }

        static float Chamber(float z)
        {
            return 4.25f+2.25f*Mathf.SmoothStep(0,1,.5f+.5f*Mathf.Sin(z*Mathf.PI/16-1f));
        }

        static float WallRadius(float a,float z)=>Chamber(z)+.38f*Mathf.Sin(5*a+z*.29f)+.23f*Mathf.Cos(9*a-z*.62f);

        void Karst()
        {
            for(int bay=0;bay<16;bay++)
            {
                float start=bay*4;
                Patch(42,12,(u,v)=>{
                    float a=u*2*Mathf.PI,z=start+4*v;
                    float r=WallRadius(a,z);
                    return new Vector3(r*Mathf.Cos(a),1.25f+r*.80f*Mathf.Sin(a),z);
                },start+2,Limestone,new Color(.29f,.26f,.29f));
            }
            for(int i=0;i<125;i++)
            {
                float z=R()*64, side=i%2==0?-1:1;
                float a=-.35f-1.0f*R();
                if(side<0)a=Mathf.PI-a;
                if(i%5==0)a=Mathf.PI*.5f+.77f*S();
                float radius=WallRadius(a,z)+.19f;
                var origin=new Vector3(radius*Mathf.Cos(a),1.25f+radius*.8f*Mathf.Sin(a),z);
                float scale=.42f+1.64f*Mathf.Pow(R(),2);
                if(i%16==0)scale*=1.55f;
                Body(origin,new Vector3(.72f,.46f,.77f)*Mathf.Lerp(.75f,1.1f,scale*.5f),Limestone,new Color(.27f,.25f,.29f),.20f);
                for(int j=0;j<4+(i%4);j++){
                    Vector3 foot=origin+new Vector3(.32f*S(),-.22f,.46f*S());
                    var axis=new Vector3(-Mathf.Cos(a)*(.24f+.62f*R())+.23f*S(),(Mathf.Sin(a)>.4f?-1:1)*(.60f+R()),.62f*S()).normalized;
                    Crystal(foot,axis,scale*(.65f+1.22f*R()),scale*(.105f+.13f*R()));
                }
            }
        }

        void Crystal(Vector3 foot,Vector3 axis,float height,float radius)
        {
            Vector3 tangent=Vector3.Cross(axis,Vector3.forward).normalized;
            Vector3 bitangent=Vector3.Cross(axis,tangent);
            float turn=R()*6.28f, shoulder=.72f+R()*.13f;
            Vector3 tip=foot+axis*height+tangent*radius*.48f;
            Color tint=Color.Lerp(new Color(.26f,.34f,.43f),new Color(.55f,.47f,.58f),R());
            for(int face=0;face<6;face++)
            {
                float a=turn+face*Mathf.PI/3,b=a+Mathf.PI/3;
                Vector3 left=radius*(tangent*Mathf.Cos(a)+bitangent*Mathf.Sin(a));
                Vector3 right=radius*(tangent*Mathf.Cos(b)+bitangent*Mathf.Sin(b));
                Color shade=tint*(.78f+.33f*R());
                Patch(1,1,(u,v)=>foot+Vector3.Lerp(left,right,u)*(1-.12f*v)+axis*(height*shoulder*v),foot.z,Quartz,shade);
                Patch(1,1,(u,v)=>Vector3.Lerp(foot+axis*(height*shoulder)+Vector3.Lerp(left,right,u)*.88f,tip,v),foot.z,Quartz,shade);
            }
        }
    }
}

