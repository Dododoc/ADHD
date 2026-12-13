// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System.Collections.Generic;
using UnityEngine;
using Grain = FlowFinalOriginal.CampThoughtPuzzle.Grain;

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

    // Five long, torn folds turn around a winding opening. The longitudinal weave
    // is sampled in metres; approaching each fold reveals its actual backside.
    internal List<Grain> Terrain()
    {
        var points = new List<Grain>(285000);
        const float length = 334f;
        const int columns = 1800, rows = 46;
        for (int fold=0; fold<5; fold++)
        {
            float seed = fold*2.317f;
            float side = fold%2==0 ? 1f : -1f;
            for (int k=0; k<columns; k++)
            {
                float z = -5f + length*k/columns;
                float phase = seed + z*.056f + .55f*S(.049f*z-.56f*seed);
                float baseAngle = fold*Tau/5f + z*.073f + .41f*S(.074f*z+seed)
                    + .27f*S(.119f*z-.43f*seed);
                float breadth = .64f + .27f*S(phase*.83f+seed) + .16f*C(.106f*z+seed);
                float ridge = 5.95f + 1.12f*S(phase*1.31f) + .79f*C(phase*2.12f+seed);
                float facing = .5f+.5f*S(phase+.72f*C(phase*1.57f));
                float light = .63f + .34f*facing;
                float twist = .73f + .58f*C(phase*1.15f);
                float x0 = -1.25f + 1.38f*S(z*.039f) + .40f*S(z*.101f);
                float y0 = -.31f + .83f*C(z*.041f-.5f) + .35f*S(z*.092f);
                for (int j=0; j<rows; j++)
                {
                    float u = (j+.33f+.39f*Signed())/rows;
                    float v = 2f*u-1f;
                    float hem = Mathf.Exp(-15.5f*(1f-Mathf.Abs(v)));
                    float fibre = .5f+.5f*C(22f*u+.74f*S(phase*1.63f)+1.1f*v*v);
                    float gap = .5f+.5f*S(.14f*z+seed+3.4f*v+1.4f*S(z*.077f-seed));
                    if (U()>.23f+.24f*gap+.15f*fibre+.28f*hem+.12f*facing) continue;
                    float a = baseAngle+v*breadth+.16f*side*S(v*2.7f+phase);
                    float radius = ridge + v*twist + .62f*C(v*3.55f+phase*.91f)
                        + .32f*fibre + .31f*S(3f*a-.081f*z);
                    float x = x0+1.16f*radius*C(a);
                    float y = y0+.83f*radius*S(a)+.32f*S(2f*a+phase);
                    float depth = z+side*(1.15f*v+.69f*S(v*3.0f+phase))+.135f*Signed();
                    float sparkle = U(), powder = .60f+.40f*U();
                    float sheen = Mathf.Pow(Mathf.Max(0,C(.84f*phase+6.1f*u+seed)),7);
                    float tone = (.070f+.24f*fibre*fibre+.61f*hem+.34f*sheen+.075f*gap)*light*powder;
                    if (sparkle>.976f) tone += .28f;
                    float size = .009f+.016f*U()+.007f*sheen+.008f*hem+(sparkle>.976f ? .012f : 0);
                    var grain = new Grain(new Vector3(x,y,depth),size,Mathf.Min(.99f,tone));
                    grain.destination = new Vector3(.52f*facing+.23f*side+.2f*fibre,
                        sparkle>.88f ? .32f+.60f*U() : .09f,0);
                    points.Add(grain);
                }
                // A thin strand of glints follows the folded lip. Its fine spacing
                // remains visible when a coarse row opens out in the foreground.
                float lit = .5f+.5f*C(phase*.91f+.54f*S(z*.12f+seed));
                for (int j=0;j<4;j++)
                {
                    float dz = (j+U())*(length/columns)/4f;
                    float v = side*(.91f+.042f*S(z*.080f+phase)+.011f*Signed());
                    float a = baseAngle+dz*.073f+v*breadth+.16f*side*S(v*2.7f+phase);
                    float r = ridge+v*twist+.62f*C(v*3.55f+phase*.91f)
                        +.32f*(.5f+.5f*C(11f*(v+1f)+.74f*S(phase*1.63f)+1.1f*v*v))
                        +.31f*S(3f*a-.081f*z);
                    if (U()>.35f+.57f*lit) continue;
                    var lip = new Vector3(x0+1.16f*r*C(a),y0+.83f*r*S(a)+.32f*S(2f*a+phase),
                        z+dz+side*(1.15f*v+.69f*S(v*3.0f+phase))+.030f*Signed());
                    var grain = new Grain(lip,.013f+.008f*U(),.48f+.46f*lit+.055f*U());
                    grain.destination = new Vector3(.39f+.48f*facing,.14f,.25f);
                    points.Add(grain);
                }
            }
        }

        // Loose islands and small curling sheets break the five-fold rhythm and
        // cross the visitor's periphery at different angles and distances.
        for (int i=0; i<55; i++)
        {
            float z0 = -1f+(i+.55f*U())*6f;
            float a0 = U()*Tau+.073f*z0;
            float radius = 3.0f+4f*U();
            float lengthwise = 3.3f+6.9f*U();
            float turn = .35f+.83f*U(), bend = Signed();
            for (int j=0; j<630; j++)
            {
                float u=U(), v=Signed();
                float width=.20f+.85f*S(Mathf.PI*u);
                float a=a0+u*turn+v*width*.32f;
                float r=radius+u*bend+v*width*.71f+.47f*S(5.3f*u);
                float z=z0+lengthwise*u+v*.63f*C(4f*u);
                float edge=Mathf.Pow(Mathf.Abs(v),4);
                if (U()>.53f+.29f*edge) continue;
                var pos=new Vector3(-.77f+1.1f*r*C(a),-.38f+.90f*r*S(a),z);
                var grain=new Grain(pos,.009f+.017f*U(),(.24f+.35f*edge+.27f*u)*(.65f+.35f*U()));
                grain.destination=new Vector3(.45f+.24f*bend,.18f,0);
                points.Add(grain);
            }
        }

        // Dust concentrates in the slips between the folds. A fraction catches
        // enough light for a short velocity-aligned streak in the foreground.
        for (int i=0; i<14000; i++)
        {
            float z=-3f+333f*U();
            float r=2.0f+11f*U(), a=Tau*U()+.073f*z;
            float bright=U();
            var p=new Vector3(-.8f+r*1.14f*C(a),r*.81f*S(a),z);
            var grain=new Grain(p,.007f+.011f*U()+(bright>.977f ? .019f : 0),
                bright>.977f ? .71f+.24f*U() : .08f+.24f*U());
            grain.destination=new Vector3(U(),bright>.91f ? .44f+.50f*U() : .035f,-1);
            points.Add(grain);
        }

        // Small torn sheets curl off the outer banks. The illuminated, unclosed
        // hem carries their silhouette while most of their interior is empty.
        for(int sheet=0;sheet<31;sheet++)
        {
            float z=3f+(sheet+.8f*U())*10.4f;
            float a=Tau*U()+z*.071f, r=4.2f+4.1f*U();
            var centre=new Vector3(-.8f+1.12f*r*C(a),-.38f+.78f*r*S(a),z);
            var turn=Quaternion.Euler(48f*Signed(),53f*Signed(),60f*Signed());
            float width=.22f+.37f*U(), height=.14f+.27f*U(), curl=Signed();
            for(int j=0;j<210;j++)
            {
                float u=Signed(), v=Signed();
                bool hem=j<120;
                if(hem){
                    if (j%2==0) v=j%4==0 ? 1 : -1;
                    else u=j%4==1 ? -1 : 1;
                }
                float bent=height*(.58f*u*u-.55f*u*v+.31f*v*v*curl);
                var loc=new Vector3(width*u,height*v*(.81f+.19f*u)+.13f*height*u*u,bent);
                var grain=new Grain(centre+turn*loc,.008f+.006f*U(),
                    (hem ? .69f+.23f*U() : .16f+.29f*U())*(.85f+.15f*u));
                grain.destination=new Vector3(.55f+.32f*curl,.075f,-.43f);
                points.Add(grain);
            }
        }

        // Three light volumes share the depth and motion of the far aperture. Their
        // soft projection stays behind the passing objects and leaves the outer air black.
        for(int layer=0;layer<3;layer++)
        {
            float radius=layer==0 ? 7.8f : layer==1 ? 3.3f : 1.15f;
            var glow=new Grain(new Vector3(-1.75f,-.45f,130f-layer*.5f),
                radius,layer==0 ? .16f : layer==1 ? .60f : .98f);
            glow.destination=new Vector3(1,0,2);
            points.Add(glow);
        }
        // The distant opening is the continuation beyond the sampled sections.
        // Distant curved filaments subtend progressively smaller angles toward its heart.
        const int threads=9;
        for(int thread=0;thread<threads;thread++)
        for(int j=0;j<990;j++)
        {
            float u=U(), v=Signed();
            float r=.26f+9.0f*u*u;
            float a=thread*Tau/threads+.24f*S(thread*2.41f)-(5.4f+1.23f*S(thread))*u
                +.48f*S(5f*u+thread)+(.046f+.122f*u)*v;
            float z=126f-21f*u+v*.43f;
            Vector3 p=new(-1.75f+r*C(a),-.45f+.85f*r*S(a),z);
            float l=(.61f+.38f*(1-u))*(.77f+.23f*U());
            var grain=new Grain(p,.025f+.025f*U()+.027f*(1-u),l);
            grain.destination=new Vector3(.83f+.14f*U(),.02f,1);
            points.Add(grain);
        }
        for(int i=0; i<2300; i++)
        {
            float a=U()*Tau, u=U(), r=2.22f*u*u;
            var p=new Vector3(-1.75f+r*C(a),-.45f+.9f*r*S(a),126.4f+.5f*U());
            var grain=new Grain(p,.030f+.042f*U(),(.72f+.28f*U())*(1-.64f*u*u));
            grain.destination=new Vector3(.92f+.08f*U(),0,1);
            points.Add(grain);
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
}
}
