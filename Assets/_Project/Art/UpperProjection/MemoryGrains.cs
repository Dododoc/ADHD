using System.Collections.Generic;
using UnityEngine;
using Grain = CampThoughtPuzzle.Grain;

// Samples a volume of folded grain beds in camera-local metres. Only this volume moves.
internal sealed class MemoryGrains
{
    readonly System.Random random;
    internal MemoryGrains(int seed) { random=new System.Random(seed); }
    float U() => (float)random.NextDouble();
    float Signed() => 2f*U()-1f;
    const float Tau=2f*Mathf.PI;
    static float S(float a) => Mathf.Sin(a);
    static float C(float a) => Mathf.Cos(a);

    internal List<Grain> Terrain()
    {
        var points=new List<Grain>(222000);
        // Low asymmetric alluvial terraces. Neighbouring furrows share the same bends.
        // Sample more heavily where a crest catches light than on its recessed face.
        for(int side=-1;side<=1;side+=2)
        for(int bank=0;bank<3;bank++)
        for(int row=0;row<56;row++)
        for(int k=0;k<500;k++)
        {
            float z=-3+(k+U()*.94f)*.196f;
            float across=(row+.11f*Signed())/55f;
            float inlet=S(z*.116f+.64f*side)+.48f*S(z*.244f+1.7f*bank);
            float x=side*(1.3f+bank*3.65f+across*(3.8f+.86f*S(z*.127f+bank)))+2.15f*inlet;
            float y=-2.35f+.5f*S(z*.18f+side)+.78f*S(.55f*x+.10f*z)+.041f*x*side
                +.90f*across+.8f*C(.29f*z+bank)*across-.62f*bank;
            float fibre=.5f+.5f*C(across*Tau*3f+.32f*S(z*.24f));
            float shelf=.5f+.5f*S(z*.21f+1.2f*bank+side+1.3f*across);
            float light=(.09f+.36f*fibre*fibre+.22f*shelf*shelf+.14f*across)*(.59f+.41f*U());
            if(U()>.17f+.55f*shelf+.27f*fibre) continue;
            points.Add(new Grain(new Vector3(x,y+.016f*Signed(),z),.011f+.017f*U(),light));
        }

        // Wide irregular membranes curl over one another; their ends tear into disconnected islands.
        // The asymmetric endpoints leave open air between the forms at every depth.
        for(int patch=0;patch<14;patch++)
        {
            float z0=3+6.75f*patch;
            float phase=.83f+patch*2.17f, side=patch%3==1 ? 1 : -1;
            float cx=side*(3.9f+2.1f*S(phase)), cy=patch%3==2 ? -1.45f : 2.25f+.74f*S(phase);
            int strands=patch%3==0 ? 57 : 43;
            for(int j=0;j<strands;j++)
            for(int i=0;i<275;i++)
            {
                float u=(i+U()*.86f)/275f, v=(j+.16f*Signed())/strands-.5f;
                float fullness=Mathf.Pow(Mathf.Max(0,S(Mathf.PI*u)),.65f);
                float twist=phase+5.4f*u+1.25f*S(u*5.2f+phase)+1.75f*v;
                float span=(1.8f+2.9f*fullness)*(1+.32f*S(9.2f*u+phase));
                float x=cx+(u-.5f)*(13.8f+3.0f*C(phase))+v*span*C(twist)*.49f;
                float y=cy+1.38f*S(5.1f*u+phase)+.74f*S(u*10.1f-.62f*phase)
                    +v*span*S(twist)+.53f*v*v*C(twist*1.9f);
                float z=z0+3.7f*S(4.8f*u+.57f*phase)+v*span*C(twist)+1.4f*u;
                float edge=Mathf.Pow(Mathf.Abs(2*v),3);
                float pleat=.5f+.5f*C(v*13.4f+1.8f*S(u*6+phase));
                float facing=.5f+.5f*S(twist+.44f);
                if(U()>(.19f+.61f*fullness+.22f*edge)*(.63f+.37f*pleat)) continue;
                float l=(.10f+.22f*pleat+.29f*facing*facing+.27f*edge)*(.55f+.45f*U());
                points.Add(new Grain(new Vector3(x,y+.008f*Signed(),z),.009f+.016f*U(),l));
            }
        }
        // Fragments are broken, twisted laminae; sparse loose grains share their wakes.
        for(int i=0;i<90;i++)
        {
            var centre=new Vector3(Signed()*13,Signed()*5.8f,1+89*U());
            var turn=Quaternion.Euler(42*Signed(),52*Signed(),70*Signed());
            float scale=.13f+.73f*U()*U(), bend=Signed();
            for(int j=0;j<145;j++)
            {
                float u=Signed(), v=Signed()*(1-.63f*Mathf.Abs(u));
                if(v>.4f && u+.22f*S(4*v)> .3f) continue;
                var p=new Vector3(u*scale,v*scale*.62f,(.44f*u*u+.55f*v*u+bend*.17f*v)*scale);
                points.Add(new Grain(centre+turn*p,.008f+.011f*U(),.21f+.41f*U()));
            }
        }
        for(int i=0;i<5800;i++)
        {
            float z=93*U(), flow=S(z*.21f);
            var p=new Vector3(13*Signed()+flow,4.4f*Signed()+.77f*S(z*.17f),z);
            points.Add(new Grain(p,.008f+.016f*U()*U(),.13f+.39f*U()));
        }
        return points;
    }

    static readonly ThoughtPlate[] Motifs={ThoughtPlate.Meat,ThoughtPlate.Memo,ThoughtPlate.Bricks,
        ThoughtPlate.Sale,ThoughtPlate.Ramen,ThoughtPlate.Phone,ThoughtPlate.Feline,ThoughtPlate.Tent};

    internal List<Grain> Sculpture(int word,int branch)
    {
        var motif=word==13 ? ThoughtPlate.Beer : Motifs[branch];
        var data=Resources.Load<TextAsset>("ThoughtGrains/"+motif);
        var result=new List<Grain>(12000);
        if(!data) return result;
        var bytes=data.GetData<byte>();
        if(bytes.Length<16 || bytes[0]!='G' || bytes[1]!='R' || bytes[2]!='N') return result;
        int stride=bytes[3]=='2' ? 16 : 12;
        // Isolate the actual subject of the preceding performance, preserving the original
        // grains and ink values. Do not carry the rectangular plate or its background ribbons.
        Vector2 center=motif switch {
            ThoughtPlate.Feline => new Vector2(.14f,.51f), ThoughtPlate.Bricks => new Vector2(.56f,.48f),
            ThoughtPlate.Tent => new Vector2(.55f,.49f), ThoughtPlate.Beer => new Vector2(.54f,.43f),
            _ => new Vector2(.50f,.50f)
        };
        Vector2 extent=motif switch {
            ThoughtPlate.Feline => new Vector2(.15f,.36f), ThoughtPlate.Bricks => new Vector2(.28f,.27f),
            ThoughtPlate.Tent => new Vector2(.31f,.30f), ThoughtPlate.Beer => new Vector2(.18f,.36f),
            ThoughtPlate.Phone => new Vector2(.22f,.37f), _ => new Vector2(.30f,.34f)
        };
        int count=(bytes.Length-4)/stride;
        for(int i=0;i<count;i++)
        {
            int o=4+i*stride;
            float x=(bytes[o]+bytes[o+1]*256)/65535f, y=(bytes[o+2]+bytes[o+3]*256)/65535f;
            var at=new Vector2((x-center.x)/extent.x,(y-center.y)/extent.y);
            float r=at.sqrMagnitude;
            if(r>1.20f || U()>.29f*Mathf.Clamp01((1.2f-r)*5)) continue;
            if(stride==16 && bytes[o+12]>=128) continue;
            float tone=(.52f*bytes[o+4]+.38f*bytes[o+5]+.10f*bytes[o+6])/255f;
            float relief=-.54f*Mathf.Sqrt(Mathf.Max(0,1-r))-.21f*tone+.050f*Signed();
            var p=new Vector3((x-center.x)*8.9f,(y-center.y)*5.0f,relief);
            result.Add(new Grain(p,.010f+.011f*bytes[o+7]/255f,.26f+.66f*tone));
        }
        return result;
    }

    internal List<Grain> Basket()
    {
        var points=new List<Grain>(3700);
        // Rounded wire loops taper toward the base, leaving open space through the basket.
        for(int wire=0;wire<45;wire++)
        {
            bool horizontal=wire<6;
            for(int j=0;j<(horizontal?265:58);j++)
            {
                float h=horizontal ? wire/5f : U();
                float a=Tau*(horizontal ? (j+U())/265f : (wire-6)/39f);
                float ca=C(a), sa=S(a);
                Vector3 p=new(Mathf.Sign(ca)*Mathf.Pow(Mathf.Abs(ca),.39f)*(.88f+.35f*h),
                    h-.5f,Mathf.Sign(sa)*Mathf.Pow(Mathf.Abs(sa),.45f)*(.48f+.22f*h));
                points.Add(new Grain(p,.012f+.010f*U(),.42f+.44f*U()));
            }
        }
        for(int i=0;i<420;i++)
        {
            float a=Mathf.PI*U();
            points.Add(new Grain(new Vector3(1.19f*C(a),.48f+.86f*S(a),.13f*S(a)),.019f,.58f+.28f*U()));
        }
        return points;
    }

    internal List<Grain> Handset(bool photograph)
    {
        var points=new List<Grain>(3300);
        for(int i=0;i<3450;i++)
        {
            float x=Signed(), y=Signed();
            float rx=photograph ? 1.02f : .53f, ry=photograph ? .76f : 1.04f;
            float border=Mathf.Max(Mathf.Abs(x),Mathf.Abs(y));
            float edge=Mathf.Pow(Mathf.Abs(x),10)+Mathf.Pow(Mathf.Abs(y),10);
            if(edge>1.08f) continue;
            float light=border>.92f ? .82f : .27f;
            if(photograph && Mathf.Abs(y+.36f-.30f*S(x*4.5f))<.08f) light=.72f;
            if(!photograph && y>.78f && Mathf.Abs(x)<.38f) light=.84f;
            points.Add(new Grain(new Vector3(rx*x,ry*y,border>.90f ? U()*.14f : 0),.014f,light*(.69f+.31f*U())));
        }
        return points;
    }
}

