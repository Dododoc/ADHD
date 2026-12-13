// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System.Collections.Generic;
using UnityEngine;
using Grain = FlowFinalOriginal.CampThoughtPuzzle.Grain;

internal static class MemoryKeepsakes
{
    // Every draw uploads its own GPU buffer. The immutable rest poses can be reused on a rewind.
    private static readonly Dictionary<MarketMemoryKind, List<Grain>> models = new();

    internal static List<Grain> Create(MarketMemoryKind kind)
    {
        if (models.TryGetValue(kind, out var model)) return model;
        if (kind == MarketMemoryKind.Basket)
        {
            model = new MemoryGrains(5179).Basket();
        }
        else
        {
            var samples = ThoughtObjectSurfaces.MemoryModel(kind);
            model = Prepare(samples, kind);
        }
        models.Add(kind, model);
        return model;
    }

    private static List<Grain> Prepare(List<Vector4> samples, MarketMemoryKind kind)
    {
        var rotation = kind switch
        {
            MarketMemoryKind.Ramen or MarketMemoryKind.Sample => Quaternion.Euler(23,-9,3),
            MarketMemoryKind.Bricks => Quaternion.Euler(25,-24,-7),
            MarketMemoryKind.Checkout => Quaternion.Euler(13,-16,-3),
            MarketMemoryKind.Beer => Quaternion.Euler(9,-11,3),
            MarketMemoryKind.Phone => Quaternion.Euler(8,-17,-12),
            _ => Quaternion.Euler(7,-11,3)
        };
        var bounds = new Bounds((Vector3)samples[0], Vector3.zero);
        foreach (var sample in samples) bounds.Encapsulate((Vector3)sample);
        float span = Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z*.82f));
        float scale = 2.58f / Mathf.Max(.01f,span);
        var random = new System.Random(1697+(int)kind*173);
        int count = Mathf.Min(6800,samples.Count);
        var result = new List<Grain>(count);
        // Sample every contour and interior proportionally, including the last authored detail.
        for (int i=0;i<count;i++)
        {
            int begin = (int)((long)i*samples.Count/count);
            int end = (int)((long)(i+1)*samples.Count/count);
            Vector4 sample = samples[random.Next(begin,end)];
            Vector3 local = rotation * (((Vector3)sample-bounds.center)*scale);
            local.z = -local.z;
            float tone = sample.w - Mathf.Floor(sample.w);
            bool rear = (Mathf.FloorToInt(sample.w) & 1) != 0;
            float brightness = (.17f+.83f*Mathf.Sqrt(tone))*(rear ? .70f : 1f);
            float radius = .0092f + .0048f*(float)random.NextDouble() + .0027f*tone;
            result.Add(new Grain(local,radius,brightness));
        }
        return result;
    }
}

internal static partial class ThoughtObjectSurfaces
{
    // Storefront objects retain the geometry of the first thought. The additional keepsakes use
    // the same dot sampler, which gives their folds, wire, ceramic rims and printed marks relief.
    internal static List<Vector4> MemoryModel(MarketMemoryKind kind)
    {
        var surface = new Surface(1327+(int)kind*67);
        switch (kind)
        {
            case MarketMemoryKind.Meat: BuildGrill(surface); break;
            case MarketMemoryKind.Memo: BuildMemo(surface); break;
            case MarketMemoryKind.Bricks: BuildBrick(surface); break;
            case MarketMemoryKind.Sale: BuildTag(surface); break;
            case MarketMemoryKind.Phone: BuildPhone(surface); break;
            case MarketMemoryKind.Tent: BuildTent(surface); break;
            case MarketMemoryKind.Photos: AlbumPrints(surface); break;
            case MarketMemoryKind.Chat: Conversation(surface); break;
            case MarketMemoryKind.Ramen: NoodleBowl(surface); break;
            case MarketMemoryKind.Checkout: ShoppingCart(surface); break;
            case MarketMemoryKind.Cat: SittingCat(surface); break;
            case MarketMemoryKind.Beer: BottleAndGlass(surface); break;
            case MarketMemoryKind.Sample: SamplePlate(surface); break;
            case MarketMemoryKind.Music: MusicNotes(surface); break;
            case MarketMemoryKind.Crowd: CrowdFigures(surface); break;
            case MarketMemoryKind.Outing: WalkingShoes(surface); break;
            case MarketMemoryKind.Baby: Pram(surface); break;
            case MarketMemoryKind.Character: ToyFigurine(surface); break;
            case MarketMemoryKind.CoolerBag: PicnicCooler(surface); break;
            case MarketMemoryKind.Marshmallow: RoastingStick(surface); break;
            default: throw new System.ArgumentOutOfRangeException(nameof(kind),kind,"Unknown market keepsake");
        }
        return surface.Points;
    }

    private static void AlbumPrints(Surface s)
    {
        for (int i=0;i<3;i++)
        {
            float offset = i-1;
            var turn = Quaternion.Euler(offset*3,-offset*5,offset*14);
            var centre = new Vector3(offset*.20f,i*.066f,i*.15f);
            Vector3 Sheet(float u,float v)
            {
                float curl = .12f*u*u+.075f*u*v+.024f*v*v;
                return centre+turn*new Vector3(u*.98f,v*.69f,curl);
            }
            s.Patch((u,v)=>Sheet(u*2-1,v*2-1),840,0,.33f,true);
            foreach (float side in new[]{-1f,1f})
            {
                s.Tube(t=>Sheet(2*t-1,side),t=>.012f,180,0,.96f);
                s.Tube(t=>Sheet(side,2*t-1),t=>.012f,148,0,.96f);
            }
            if (i!=2) continue;
            Vector3 Print(float u,float v) => Sheet(u*.84f,(v*.70f)+.11f)+Vector3.forward*.017f;
            foreach (float side in new[]{-1f,1f})
            {
                s.Tube(t=>Print(2*t-1,side),t=>.009f,155,0,.69f);
                s.Tube(t=>Print(side,2*t-1),t=>.009f,125,0,.69f);
            }
            float Peaks(float x) => Mathf.Max(-.73f,.63f-Mathf.Abs(x+.40f)*2.25f,.32f-Mathf.Abs(x-.47f)*2.05f);
            s.Patch((u,v)=>Print(u*2-1,Mathf.Lerp(-.97f,Peaks(u*2-1),v)),810,0,.66f,true);
            s.Tube(t=>Print(2*t-1,Peaks(2*t-1)), t=>.015f,285,0,1f);
            s.Ellipsoid(Print(.57f,.57f),new Vector3(.10f,.10f,.014f),175,0,.94f,true);
        }
    }

    private static void Conversation(Surface s)
    {
        void Bubble(Vector3 c,float size,int side,bool ellipsis)
        {
            float w=.87f*size,h=.47f*size;
            s.RoundedWall(c,w,h,.17f*size,-.085f,.085f,750,0,.75f);
            s.RoundedEdge(c+Vector3.forward*.087f,w,h,.17f*size,640,0,1f);
            s.Patch((u,v)=>c+new Vector3((2*u-1)*w*.93f,(2*v-1)*h*.86f,.074f),650,0,.21f,true);
            var a=c+new Vector3(.27f*size*side,-h+.025f,.09f);
            var b=c+new Vector3(.67f*size*side,-h-.26f*size,.09f);
            var e=c+new Vector3(.58f*size*side,-h+.02f,.09f);
            s.Line(a,b,95,.98f); s.Line(b,e,92,.98f);
            if (ellipsis)
                for(int dot=-1;dot<=1;dot++) s.Ellipsoid(c+new Vector3(dot*.28f*size,.013f,.12f),Vector3.one*.073f*size,115,0,1f,true);
        }
        Bubble(new Vector3(-.44f,.32f,-.23f),.85f,-1,false);
        Bubble(new Vector3(.25f,-.06f,.20f),1.04f,1,true);
    }

    private static void NoodleBowl(Surface s)
    {
        s.Revolve(new Vector3(0,-.80f,0),1.16f,.73f,3800,0,.68f,h=>.36f+.64f*Mathf.Sqrt(h));
        s.Ring(new Vector3(0,-.062f,0),1.16f,.036f,650,0,1f);
        s.Ring(new Vector3(0,-.80f,0),.40f,.025f,250,0,.77f);
        for(int i=0;i<16;i++)
        {
            float phase=i*2.39996f,r=.42f+.043f*(i%12);
            s.Tube(t=>{
                float a=t*6.28319f+phase, ring=r+.095f*Mathf.Sin(3*a+phase);
                return new Vector3(Mathf.Cos(a)*ring,-.091f+.042f*Mathf.Sin(4*a+phase),Mathf.Sin(a)*ring);
            },t=>.018f,170,0,.75f);
        }
        s.Ellipsoid(new Vector3(-.52f,.005f,.30f),new Vector3(.33f,.115f,.25f),450,0,.77f);
        s.Ellipsoid(new Vector3(-.54f,.105f,.32f),new Vector3(.14f,.050f,.12f),190,0,1f);
        for(int strand=0;strand<8;strand++)
        {
            float a=strand*.84f;
            s.Tube(t=>new Vector3(.03f+.26f*t+.085f*Mathf.Sin(8.7f*t+a),.83f*t,
                .07f+.09f*Mathf.Cos(6*t+a)), t=>.019f,145,0,.96f);
        }
        for(int stick=0;stick<2;stick++)
        {
            float depth=stick*.14f-.065f;
            s.Tube(t=>new Vector3(.09f+1.47f*t,.82f+.45f*t+depth*.17f,depth+.25f*t),t=>.018f+.022f*t,280,0,.92f);
        }
    }

    private static void SamplePlate(Surface s)
    {
        s.Revolve(new Vector3(0,-.39f,0),1.18f,.20f,1200,0,.74f,h=>.56f+.44f*h);
        s.Ring(new Vector3(0,-.19f,0),1.18f,.031f,560,0,1f);
        s.Revolve(new Vector3(0,-.23f,0),1.06f,.012f,430,0,.38f,t=>Mathf.Sqrt(t),true);
        for(int bite=0;bite<3;bite++)
        {
            float x=(bite-1)*.61f, z=bite==1 ? -.32f : .21f;
            var c=new Vector3(x,.02f,z);
            s.Ellipsoid(c,new Vector3(.36f,.25f,.30f),850,0,.68f);
            for(int fold=-2;fold<=2;fold++)
            {
                float f=fold*.086f;
                s.Tube(t=>c+new Vector3(f+.06f*Mathf.Sin(t*3),.21f*Mathf.Sin(t*Mathf.PI)+.028f,.28f*(2*t-1)),
                    t=>.012f,68,0,.89f);
            }
            var at=c+new Vector3(.03f,.17f,.03f);
            s.Tube(t=>at+new Vector3((bite-1)*.116f+.16f,.57f,.02f)*t,t=>.012f,125,0,.90f);
        }
    }

    private static void ShoppingCart(Surface s)
    {
        Vector3 Rail(float x,float y,float side) =>
            new Vector3(Mathf.Lerp(-.72f-.24f*y,.77f+.22f*y,x),Mathf.Lerp(-.18f,.54f,y),
                side*Mathf.Lerp(.36f,.47f,y));
        foreach(float side in new[]{-1f,1f})
        {
            for(int i=0;i<=12;i++)
            {
                float x=i/12f; s.Line(Rail(x,0,side),Rail(x,1,side),72,.79f);
            }
            for(int i=0;i<5;i++)
            {
                float h=i/4f; s.Line(Rail(0,h,side),Rail(1,h,side),155,i==4 ? 1f : .68f);
            }
            var handle=Rail(0,1,side)+new Vector3(-.29f,.26f,0);
            s.Line(Rail(0,1,side),handle,100,.98f);
            var axle0=new Vector3(-.64f,-.56f,side*.37f);
            var axle1=new Vector3(.66f,-.56f,side*.37f);
            s.Line(Rail(0,.45f,side),axle0,100,.79f);
            s.Line(axle0,axle1,140,.81f);
            s.Line(axle1,Rail(.75f,0,side),90,.79f);
            s.RingXY(axle0+Vector3.down*.115f,.14f,220,0,.93f);
            s.RingXY(axle1+Vector3.down*.115f,.14f,220,0,.93f);
        }
        for(int i=0;i<6;i++)
        {
            float width=(i/5f)*2-1; s.Line(Rail(1,0,width),Rail(1,1,width),65,.73f);
        }
        s.Line(Rail(0,1,-1)+new Vector3(-.29f,.26f,0),Rail(0,1,1)+new Vector3(-.29f,.26f,0),160,1f);
        s.Line(Rail(1,1,-1),Rail(1,1,1),140,.96f);
    }

    private static void SittingCat(Surface s)
    {
        s.Ellipsoid(new Vector3(-.12f,-.31f,0),new Vector3(.51f,.67f,.40f),1750,0,.66f);
        s.Ellipsoid(new Vector3(.12f,.40f,.10f),new Vector3(.45f,.40f,.37f),1250,0,.76f);
        for(int side=-1;side<=1;side+=2)
        {
            float sign=side;
            var ear=new Vector3(.12f+sign*.28f,.65f,.08f);
            s.Ear(ear+new Vector3(-.16f,0,.16f),ear+new Vector3(sign*.13f,.39f,.01f),ear+new Vector3(.16f,0,.16f),1);
            s.Ellipsoid(new Vector3(.09f+sign*.17f,-.89f,.23f),new Vector3(.14f,.11f,.21f),230,0,.83f);
            var eye=new Vector3(.12f+sign*.20f,.45f,.406f);
            s.Tube(t=>eye+new Vector3((t-.5f)*.135f,.035f*Mathf.Sin(t*Mathf.PI),0),t=>.014f,95,0,.98f);
            for(int i=0;i<3;i++)
            {
                float row=i-1;
                s.Tube(t=>new Vector3(.12f+sign*(.15f+.46f*t),.31f+row*.025f+row*.11f*t+.028f*t*t,.448f+.045f*t),
                    t=>.005f,74,0,.88f);
            }
        }
        s.Ellipsoid(new Vector3(.12f,.335f,.47f),new Vector3(.067f,.044f,.042f),85,0,.90f);
        s.Tube(t=>new Vector3(-.42f-.52f*Mathf.Sin(t*2.8f),-.77f+1.05f*t-.20f*Mathf.Sin(t*6.28f),-.05f+.13f*t),
            t=>.14f-.075f*t,980,0,.78f);
    }

    private static void MusicNotes(Surface s)
    {
        void Note(Vector3 foot,float height,float scale)
        {
            s.Ellipsoid(foot,new Vector3(.23f,.155f,.10f)*scale,510,0,1f);
            var stem=foot+new Vector3(.175f*scale,.045f*scale,0);
            s.Tube(t=>stem+Vector3.up*(height*t),t=>.022f*scale,235,0,.96f);
        }
        var left=new Vector3(-.85f,-.44f,.03f);
        var right=new Vector3(-.10f,-.23f,.03f);
        Note(left,1.06f,1f); Note(right,1.06f,1f);
        var bridge=left+new Vector3(.175f,1.10f,0);
        s.Patch((u,v)=>bridge+(right-left)*u+Vector3.down*(.145f*v),680,0,.97f,true);
        s.Tube(t=>bridge+(right-left)*t,t=>.018f,135,0,1f);
        var high=new Vector3(.62f,-.01f,-.28f);
        Note(high,.90f,.78f);
        s.Patch((u,v)=>high+new Vector3(.137f+.31f*Mathf.Sin(u*2.30f)*Mathf.Lerp(.7f,1f,v),
            .93f-.46f*u-.12f*v,.055f*Mathf.Sin(u*Mathf.PI)),520,0,.96f,true);
    }

    private static void CrowdFigures(Surface s)
    {
        void Person(Vector3 feet,float h,float lean)
        {
            Vector3 P(float x,float y,float z) => feet + new Vector3(x+lean*y,y,z)*h;
            s.Ellipsoid(P(0,.87f,0),new Vector3(.097f,.127f,.10f)*h,480,0,.87f);
            s.Patch((u,v)=>{
                float a=u*2*Mathf.PI;
                float width=.108f+.069f*Mathf.Sin(v*2.20f)+.036f*Mathf.Sin(v*Mathf.PI*2);
                return P(width*Mathf.Cos(a),.39f+.36f*v,width*.60f*Mathf.Sin(a));
            },940,0,.61f,false);
            foreach (float side in new[]{-1f,1f})
            {
                s.Tube(t=>P(side*(.065f+.042f*t),.42f-.395f*t,.022f*side*t),
                    t=>h*Mathf.Lerp(.054f,.034f,t),210,0,.63f);
                s.Tube(t=>P(side*(.135f+.066f*Mathf.Sin(t*1.94f)),.70f-.30f*t,.034f*t),
                    t=>h*Mathf.Lerp(.043f,.026f,t),170,0,.76f);
            }
        }
        Person(new Vector3(-.79f,-.83f,-.26f),1.67f,.03f);
        Person(new Vector3(.79f,-.78f,-.36f),1.59f,-.035f);
        Person(new Vector3(.36f,-.66f,-.81f),1.99f,.035f);
        Person(new Vector3(-.10f,-1.01f,.41f),1.91f,-.025f);
    }

    private static void WalkingShoes(Surface s)
    {
        for(int i=0;i<2;i++)
        {
            float side=i==0 ? -1f : 1f;
            var c=new Vector3(side*.31f,side*.27f,side*.22f);
            var turn=Quaternion.Euler(11,side*19f,side*8f-4f);
            Vector3 P(float x,float y,float z) => c+turn*new Vector3(x,y,z);
            float Width(float u) => .22f+.057f*Mathf.Sin(Mathf.PI*u);
            float Height(float u) => .18f+.34f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.69f,u)));
            Vector3 Edge(float a,float lift)
            {
                float cs=Mathf.Cos(a), sn=Mathf.Sin(a);
                return P(.82f*Mathf.Sign(cs)*Mathf.Pow(Mathf.Abs(cs),.62f),lift,
                    .275f*Mathf.Sign(sn)*Mathf.Pow(Mathf.Abs(sn),.72f));
            }
            s.Patch((t,v)=>Edge(t*2*Mathf.PI,.115f*v),750,0,.69f,false);
            s.Tube(t=>Edge(t*2*Mathf.PI,.114f),t=>.014f,320,0,.96f);
            s.Tube(t=>Edge(t*2*Mathf.PI,.012f),t=>.014f,230,0,.83f);
            Vector3 Upper(float u,float sideAngle)
            {
                float arch=Mathf.Clamp01(Mathf.Sin(Mathf.PI*u)*4.5f);
                float top=Mathf.Sin(sideAngle);
                return P(Mathf.Lerp(-.805f,.805f,u),.115f+arch*Height(u)*top,
                    Width(u)*Mathf.Cos(sideAngle)*Mathf.Lerp(.49f,1f,arch));
            }
            s.Patch((u,v)=>Upper(u,v*Mathf.PI),1700,0,.57f,true,
                contains:(u,v)=>u>.30f||Mathf.Abs(v-.50f)>.13f);
            for(int lace=0;lace<4;lace++)
            {
                float u=.28f+lace*.082f;
                s.Tube(t=>Upper(u+.043f*t,Mathf.Lerp(.26f, .74f,t)*Mathf.PI)+Vector3.up*.016f,
                    t=>.014f,100,0,.95f);
                s.Tube(t=>Upper(u+.043f*t,Mathf.Lerp(.74f, .26f,t)*Mathf.PI)+Vector3.up*.016f,
                    t=>.013f,95,0,.90f);
            }
            s.Tube(t=>Upper(.69f+.23f*t,.82f*Mathf.PI),t=>.009f,65,0,.85f);
        }
    }

    private static void Pram(Surface s)
    {
        var c=new Vector3(0,-.08f,0);
        s.Patch((u,v)=>{
            float a=u*2*Mathf.PI;
            return c+new Vector3((.64f+.17f*v)*Mathf.Cos(a),.46f*v-.16f,(.29f+.11f*v)*Mathf.Sin(a));
        },1200,0,.69f,false);
        s.Tube(t=>c+new Vector3(.81f*Mathf.Cos(t*2*Mathf.PI),.30f,.40f*Mathf.Sin(t*2*Mathf.PI)),
            t=>.024f,370,0,.94f);
        Vector3 Hood(float u,float v)
        {
            float a=Mathf.Lerp(-.10f,1.78f,u), arc=Mathf.PI*v;
            return c+new Vector3(-.53f+.67f*Mathf.Sin(a)*Mathf.Sin(arc),
                .30f+.59f*Mathf.Cos(a)*Mathf.Sin(arc),.42f*Mathf.Cos(arc));
        }
        s.Patch(Hood,1300,0,.65f,true);
        for(int rib=0;rib<4;rib++)
        {
            float x=rib/3f;s.Tube(t=>Hood(x,t),t=>.014f,165,0,.94f);
        }
        foreach(float side in new[]{-1f,1f})
        {
            float z=.36f*side;
            var a=new Vector3(-.58f,-.68f,z); var b=new Vector3(.55f,-.68f,z);
            s.RingXY(a,.20f,265,0,.91f); s.RingXY(b,.18f,250,0,.91f);
            s.Line(a,new Vector3(.47f,.11f,z),136,.84f); s.Line(b,new Vector3(-.59f,.12f,z),139,.82f);
            s.Line(new Vector3(-.45f,.11f,z),new Vector3(-.95f,.60f,z),106,.90f);
        }
        s.Line(new Vector3(-.95f,.60f,-.36f),new Vector3(-.95f,.60f,.36f),135,.91f);
    }

    private static void ToyFigurine(Surface s)
    {
        s.Revolve(new Vector3(0,-1.02f,0),.57f,.091f,510,0,.64f,t=>1f);
        s.Ring(new Vector3(0,-.928f,0),.56f,.018f,220,0,.85f);
        s.Ellipsoid(new Vector3(0,-.25f,0),new Vector3(.31f,.36f,.24f),930,0,.70f);
        s.Ellipsoid(new Vector3(0,.44f,0),new Vector3(.54f,.54f,.44f),1800,0,.75f);
        foreach(float side in new[]{-1f,1f})
        {
            s.Ellipsoid(new Vector3(side*.50f,.43f,0),new Vector3(.11f,.15f,.13f),160,0,.78f);
            s.Ellipsoid(new Vector3(side*.20f,.52f,.383f),new Vector3(.060f,.10f,.052f),130,0,.96f,true);
            s.Ellipsoid(new Vector3(side*.15f,-.68f,0),new Vector3(.113f,.22f,.13f),230,0,.64f);
            s.Ellipsoid(new Vector3(side*.16f,-.84f,.065f),new Vector3(.15f,.08f,.20f),184,0,.88f);
            s.Ellipsoid(new Vector3(side*.33f,-.22f,0),new Vector3(.12f,.195f,.13f),185,0,.74f);
        }
        s.Tube(t=>new Vector3((t-.5f)*.19f,.32f-.045f*Mathf.Sin(t*Mathf.PI),.437f),
            t=>.014f,90,0,.96f);
        s.Tube(t=>new Vector3(-.16f+.36f*t,.85f+.23f*Mathf.Sin(Mathf.PI*t),0),t=>.11f*(1-.92f*t),240,0,.78f);
        s.RingXY(new Vector3(0,-.25f,.249f),.090f,100,0,.91f);
    }

    private static void PicnicCooler(Surface s)
    {
        Vector3 Edge(float t,float h)
        {
            float cs=Mathf.Cos(t*2*Mathf.PI),sn=Mathf.Sin(t*2*Mathf.PI);
            float w=.88f+.105f*Mathf.Sin(Mathf.PI*h);
            return new Vector3(w*Mathf.Sign(cs)*Mathf.Pow(Mathf.Abs(cs),.34f),h-.55f,
                .42f*Mathf.Sign(sn)*Mathf.Pow(Mathf.Abs(sn),.37f));
        }
        s.Patch(Edge,2040,0,.65f,false);
        foreach(float h in new[]{.04f,.78f,.85f,.99f})
            s.Tube(t=>Edge(t,h),t=>.017f,290,0,.97f);
        s.Patch((u,v)=>new Vector3((u-.5f)*1.66f,.451f+.025f*Mathf.Sin(u*Mathf.PI),
            (v-.5f)*.78f),560,0,.66f,true);
        foreach(float side in new[]{-1f,1f})
        {
            float z=side*.42f;
            s.Tube(t=>new Vector3((t-.5f)*.88f,.34f+.57f*Mathf.Sin(Mathf.PI*t),z-side*.077f*Mathf.Sin(Mathf.PI*t)),
                t=>.037f,295,0,.96f);
            foreach(float end in new[]{-1f,1f})
                s.Line(new Vector3(end*.44f,.34f,z),new Vector3(end*.44f,-.39f,z),130,.79f);
        }
        s.RingXY(new Vector3(.68f,.18f,.433f),.063f,115,0,.99f);
    }

    private static void RoastingStick(Surface s)
    {
        var axis=new Vector3(.92f,.42f,-.06f).normalized;
        var up=new Vector3(-axis.y,axis.x,0).normalized;
        var across=Vector3.Cross(axis,up);
        s.Tube(t=>axis*Mathf.Lerp(-1.27f,1.15f,t)+up*(.016f*Mathf.Sin(5*t)),t=>.017f+.008f*t,320,0,.85f);
        for(int i=0;i<3;i++)
        {
            var centre=axis*(-.22f+i*.47f);
            float phase=i*.72f;
            Vector3 Puff(float u,float v)
            {
                float a=u*2*Mathf.PI+phase;
                float r=.217f*(.79f+.21f*Mathf.Sin(Mathf.PI*v))*(1+.04f*Mathf.Sin(3*a+phase));
                return centre+axis*((v-.5f)*.46f)+r*(up*Mathf.Cos(a)+across*Mathf.Sin(a));
            }
            s.Patch(Puff,740,0,.83f,false,tone:(a,h)=>.69f+.25f*Mathf.Abs(Mathf.Sin(a*15+h*4+phase)));
            foreach(float end in new[]{.015f,.985f})
            {
                s.Tube(t=>Puff(t,end),t=>.011f,130,0,.97f);
                var cap=centre+axis*((end-.5f)*.46f);
                s.Patch((u,v)=>Vector3.Lerp(cap,Puff(u,end),Mathf.Sqrt(v)),185,0,.74f,false);
            }
        }
    }

    private static void BottleAndGlass(Surface s)
    {
        var bottle=new Vector3(.39f,-.97f,-.12f);
        s.Revolve(bottle,.37f,1.94f,1750,0,.62f,t=>1f-.56f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,.76f,t)));
        s.Ring(bottle+Vector3.up*1.94f,.18f,.026f,230,0,.99f);
        s.Ring(bottle+Vector3.up*.057f,.36f,.018f,185,0,.81f);
        s.Revolve(bottle+Vector3.up*.41f,.375f,.57f,550,0,.80f,t=>1f);
        var glass=new Vector3(-.40f,-.99f,.21f);
        float Radius(float t)=>.27f+.085f*t;
        s.Revolve(glass,1f,1.03f,1100,0,.64f,Radius);
        s.Ring(glass+Vector3.up*1.03f,.356f,.016f,270,0,.98f);
        s.Ring(glass+Vector3.up*.041f,.269f,.021f,165,0,.89f);
        for(int i=0;i<8;i++)
        {
            float a=i*2.39996f, r=.22f*Mathf.Sqrt(i/8f);
            s.Ellipsoid(glass+new Vector3(r*Mathf.Cos(a),1.008f+.029f*Mathf.Sin(a),r*Mathf.Sin(a)),
                new Vector3(.144f,.089f,.126f),110,0,.86f);
        }
    }
}
}
