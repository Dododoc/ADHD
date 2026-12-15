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

    // Keep the original CampItem classification for hit testing and gallery captions.
    // Only the model cache needs a stable per-object identity.
    internal static MarketMemoryKind FormKind(MarketMemory memory)
    {
        if (memory.Kind != MarketMemoryKind.CampItem) return memory.Kind;
        return memory.Text switch
        {
            "모닥불" => MarketMemoryKind.Campfire,
            "장작" => MarketMemoryKind.Firewood,
            "전구" => MarketMemoryKind.StringLights,
            "별자리" => MarketMemoryKind.Constellation,
            "연기" => MarketMemoryKind.Smoke,
            "캠핑 테이블" => MarketMemoryKind.CampTable,
            "캠핑 의자" => MarketMemoryKind.CampChair,
            "탄 고기" => MarketMemoryKind.CharredMeat,
            "불판" => MarketMemoryKind.Grill,
            "고기" => MarketMemoryKind.Meat,
            "텐트" => MarketMemoryKind.Tent,
            "휴대폰" => MarketMemoryKind.Phone,
            "보냉백" => MarketMemoryKind.CoolerBag,
            "집게" => MarketMemoryKind.Tongs,
            "랜턴" => MarketMemoryKind.Lantern,
            "타프" => MarketMemoryKind.Tarp,
            "접시" => MarketMemoryKind.Plates,
            "종이컵" => MarketMemoryKind.PaperCup,
            "상추" => MarketMemoryKind.Lettuce,
            "소나무" => MarketMemoryKind.Pine,
            "옆자리 가족" => MarketMemoryKind.Family,
            "친구들" => MarketMemoryKind.Friends,
            "민수" => MarketMemoryKind.Camper,
            "스피커" => MarketMemoryKind.Speaker,
            "무릎" => MarketMemoryKind.Knees,
            "고양이 캔맥주" => MarketMemoryKind.CatCan,
            "바닥 얼룩" => MarketMemoryKind.Spill,
            "캠핑 사진" => MarketMemoryKind.CampPrint,
            _ => MarketMemoryKind.CampItem
        };
    }

    internal static List<Grain> Create(MarketMemoryKind kind)
    {
        if (models.TryGetValue(kind, out var model)) return model;
        if (kind >= MarketMemoryKind.MeatCounter && GalleryReliefs.TryGet(kind, out var sketch))
        {
            // The older puzzle pass expects intensity instead of packed normals.
            model = sketch.ConvertAll(g => new Grain(g.point, g.radius,
                Vector3.Dot(g.destination, new Vector3(.32f, .53f, .15f))));
        }
        else if (kind == MarketMemoryKind.Basket)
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
            MarketMemoryKind.CampTable or MarketMemoryKind.CampChair => Quaternion.Euler(18,-23,0),
            MarketMemoryKind.Plates or MarketMemoryKind.Grill => Quaternion.Euler(25,-16,2),
            MarketMemoryKind.CharredMeat => Quaternion.Euler(41,21,-7),
            MarketMemoryKind.ParkedCar => Quaternion.Euler(11,-22,1),
            MarketMemoryKind.Clock => Quaternion.Euler(5,-8,0),
            MarketMemoryKind.Tarp => Quaternion.Euler(13,-18,0),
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
            // Unknown future campsite labels retain the night's star motif.
            case MarketMemoryKind.CampItem:
            case MarketMemoryKind.Constellation: Dipper(surface); break;
            case MarketMemoryKind.Campfire: CampLogs(surface,true); break;
            case MarketMemoryKind.Firewood: CampLogs(surface,false); break;
            case MarketMemoryKind.StringLights: FairyLights(surface); break;
            case MarketMemoryKind.Smoke: SmokeColumn(surface); break;
            case MarketMemoryKind.CampTable: FoldingFurniture(surface,false); break;
            case MarketMemoryKind.CampChair: FoldingFurniture(surface,true); break;
            case MarketMemoryKind.CharredMeat: SearMarks(surface); break;
            case MarketMemoryKind.Grill: RoundGrate(surface); break;
            case MarketMemoryKind.Tongs: BarbecueTongs(surface); break;
            case MarketMemoryKind.Lantern: StormLantern(surface); break;
            case MarketMemoryKind.Tarp: Awning(surface); break;
            case MarketMemoryKind.Plates: EnamelPlates(surface); break;
            case MarketMemoryKind.PaperCup: DisposableCup(surface); break;
            case MarketMemoryKind.Lettuce: SaladLeaves(surface,false); break;
            case MarketMemoryKind.Pine: PineBoughs(surface); break;
            case MarketMemoryKind.ParkedCar: FamilyCar(surface); break;
            case MarketMemoryKind.Cabbage: SaladLeaves(surface,true); break;
            case MarketMemoryKind.WaterBottle: MineralWater(surface); break;
            case MarketMemoryKind.Clock: AisleClock(surface); break;
            case MarketMemoryKind.Chiller: ChilledDrinks(surface); break;
            case MarketMemoryKind.ShoppingBag: PaperShopper(surface); break;
            case MarketMemoryKind.Rabbit: PlushRabbit(surface); break;
            default: throw new System.ArgumentOutOfRangeException(nameof(kind),kind,"Unknown market keepsake");
        }
        return surface.Points;
    }

    // Split ends carry their growth rings on the cut plane, even when crossed under a fire.
    private static void LogSegment(Surface s,Vector3 from,Vector3 end,float r)
    {
        var axis=(end-from).normalized;
        var across=Vector3.Cross(Vector3.up,axis).normalized;
        var up=Vector3.Cross(axis,across);
        Vector3 Bark(float t,float fraction)
        {
            float a=t*2*Mathf.PI;
            return (across*Mathf.Cos(a)+up*Mathf.Sin(a))*(r*fraction*(1+.052f*Mathf.Sin(7*a)+.031f*Mathf.Cos(13*a)));
        }
        s.Patch((u,v)=>Vector3.Lerp(from,end,v)+Bark(u,1),410,0,.64f,false,
            tone:(u,v)=>.78f+.22f*Mathf.Cos(u*76+Mathf.Sin(v*8)));
        foreach (float ring in new[]{.42f,.72f,1f})
            s.Tube(t=>end+Bark(t,ring),t=>.009f,95,0,.98f);
        s.Patch((u,v)=>end+Bark(u,Mathf.Sqrt(v)),110,0,.54f,true);
    }

    private static void CampLogs(Surface s,bool fire)
    {
        if(!fire)
        {
            for(int y=0;y<3;y++)
            for(int x=0;x<3-y;x++)
            {
                var c=new Vector3((x-1+y*.5f)*.57f,(y-1)*.49f,.07f*Mathf.Sin(x*11+y));
                var axis=new Vector3(.56f,-.12f,.77f);
                LogSegment(s,c-axis,c+axis,.28f);
            }
            return;
        }
        foreach(float sign in new[]{-1f,1f})
            LogSegment(s,new Vector3(-sign*.76f,-.60f,-.53f),new Vector3(sign*.76f,-.71f,.53f),.165f);
        for(int i=0;i<5;i++)
        {
            float x=(i-2)*.23f, h=1.74f-.42f*Mathf.Abs(i-2), phase=i*2.4f;
            s.Patch((u,v)=>{
                float a=2*Mathf.PI*u;
                float r=.32f*(1-v)*Mathf.Sin(2.66f*v+.22f);
                return new Vector3(x+.13f*Mathf.Sin(v*7+phase)+r*Mathf.Cos(a),
                    -.58f+h*v,.17f*Mathf.Cos(phase)+r*.75f*Mathf.Sin(a));
            },735,0,1f,true,tone:(u,v)=>1-.45f*v);
            s.Tube(t=>new Vector3(x+.17f*Mathf.Sin(phase+5*t),.42f+.69f*t,.21f*Mathf.Cos(phase)),
                t=>.036f,24,0,.97f);
        }
    }

    private static void FairyLights(Surface s)
    {
        Vector3 Cord(float t)=>new Vector3(2.45f*(t-.5f),.56f-.50f*Mathf.Sin(t*Mathf.PI),.23f*Mathf.Cos(4*t));
        s.Tube(Cord,t=>.019f,580,0,.82f);
        for(int i=0;i<5;i++)
        {
            var p=Cord(i*.21f+.08f)-Vector3.up*(.19f+(i%2)*.12f);
            s.Line(Cord(i*.21f+.08f),p,68,.82f);
            s.Revolve(p,.076f,.11f,175,0,.73f,t=>1);
            s.Ring(p,.076f,.01f,84,0,.96f);
            s.Ellipsoid(p+Vector3.down*.149f,new Vector3(.142f,.175f,.142f),550,0,.76f);
            for(int j=-1;j<=1;j+=2)
                s.Line(p+Vector3.down*.032f,p+new Vector3(.06f*j,-.19f,.03f),67,1f);
            s.Line(p+new Vector3(-.06f,-.19f,.03f),p+new Vector3(.06f,-.19f,.03f),61,1f);
        }
    }

    private static void Dipper(Surface s)
    {
        Vector3[] stars={new(-1.15f,.48f,-.2f),new(-.74f,.51f,-.04f),new(-.35f,.27f,.21f),
            new(0,.04f,.07f),new(.24f,-.49f,-.25f),new(1,-.35f,.09f),new(1.15f,.25f,.15f)};
        for(int i=0;i<stars.Length;i++)
        {
            var c=stars[i];
            s.Line(c,stars[i==6?3:i+1],120,.49f);
            s.Ellipsoid(c,Vector3.one*(i==1||i==6?.080f:.055f),220,0,.98f);
            foreach(var axis in new[]{Vector3.up,Vector3.right,Vector3.forward})
                s.Tube(t=>c+axis*((t-.5f)*.35f),t=>.027f*(1-Mathf.Abs(t*2-1)),73,0,1);
        }
    }

    private static void SmokeColumn(Surface s)
    {
        for(int i=0;i<4;i++)
        {
            float phase=i*1.57f;
            Vector3 Path(float t,float a)
            {
                float r=.09f+.38f*t, spin=a+phase+7*t;
                return new Vector3(.25f*Mathf.Sin(9*t)+r*Mathf.Cos(spin),
                    t*2-1+.10f*Mathf.Sin(spin),r*Mathf.Sin(spin)+.16f*Mathf.Cos(8*t));
            }
            s.Patch((u,v)=>Path(u,(v-.5f)*1.35f),890,0,.58f,true,tone:(u,v)=>1-.76f*u);
            s.Tube(t=>Path(t,0),t=>.011f+.041f*t,225,0,.86f);
        }
    }

    private static void FoldingFurniture(Surface s,bool chair)
    {
        float w=chair?.63f:1.12f,y=chair?-.10f:.31f;
        foreach(float side in new[]{-1f,1f})
        {
            float z=side*.47f;
            foreach(float dir in new[]{-1f,1f})
            {
                float x=w*.90f*dir;
                s.Tube(t=>new Vector3(x*(2*t-1),Mathf.Lerp(-.89f,y,t),z+.022f*dir),t=>.031f,370,0,.81f);
                s.Ellipsoid(new Vector3(x,-.89f,z),new Vector3(.067f,.041f,.05f),88,0,.75f);
            }
            s.RingXY(new Vector3(0,(y-.89f)*.5f,z*1.08f),.052f,70,0,.98f);
            s.Line(new Vector3(-w,y,z),new Vector3(w,y,z),240,.89f);
            if(!chair) continue;
            s.Line(new Vector3(w*side,y,-.47f),new Vector3(w*side,1.06f,-.77f),190,.93f);
            s.Line(new Vector3(w*side,y,.4f),new Vector3(w*side,.30f,.40f),90,.88f);
            s.Tube(t=>new Vector3(w*side,.30f,.42f-t),t=>.04f,190,0,.92f);
        }
        if(chair)
        {
            Vector3 Fabric(float u,float v)=>new Vector3((2*u-1)*w,.24f+.78f*v-.1f*Mathf.Sin(Mathf.PI*u),
                -.56f-.20f*v-.14f*Mathf.Sin(Mathf.PI*u));
            s.Patch(Fabric,1260,0,.69f,true);
            s.Tube(t=>Fabric(t,1),t=>.019f,212,0,.95f);
            s.Patch((u,v)=>new Vector3((2*u-1)*w,y-.13f*Mathf.Sin(u*Mathf.PI),(.5f-v)*.94f),880,0,.76f,true);
        }
        else for(int i=0;i<6;i++)
            s.Box(new Vector3(0,y+.025f,(i-2.5f)*.16f),new Vector3(w,.032f,.073f),465);
    }

    private static void RoundGrate(Surface s)
    {
        s.Revolve(new Vector3(0,-.40f,0),1,.6f,1340,0,.67f,t=>Mathf.Sqrt(.42f+.58f*t));
        s.Ring(Vector3.up*.20f,1,.033f,660,0,.98f);
        for(int i=-7;i<=7;i++)
        {
            float x=i*.13f,z=Mathf.Sqrt(1-x*x);
            s.Line(new Vector3(x,.2f,-z),new Vector3(x,.2f,z),151,.88f);
        }
        foreach(float sign in new[]{-1f,1f})
        {
            s.Line(new Vector3(sign*.54f,-.34f,0),new Vector3(sign*.74f,-.80f,0),142,.86f);
            s.Tube(t=>new Vector3(sign*(.98f+.22f*Mathf.Sin(t*Mathf.PI)),.13f,t*.55f-.275f),t=>.03f,174,0,.94f);
        }
    }

    private static void SearMarks(Surface s)
    {
        Vector3 Steak(float a,float r)
        {
            float x=Mathf.Cos(a)*r,z=Mathf.Sin(a)*r;
            return new Vector3(x*(1+.14f*Mathf.Sin(a*3)),.16f-.08f*r*r+.012f*Mathf.Cos(34*x),z*.8f+.14f*x);
        }
        s.Patch((u,v)=>Steak(2*Mathf.PI*u,Mathf.Sqrt(v)),2900,0,.57f,true,
            tone:(u,v)=>.32f+.62f*Mathf.Abs(Mathf.Sin(Steak(2*Mathf.PI*u,Mathf.Sqrt(v)).x*15)));
        s.Patch((u,v)=>Steak(u*2*Mathf.PI,1)-Vector3.up*(.32f*v),1290,0,.58f,true);
        s.Tube(t=>Steak(t*2*Mathf.PI,1),t=>.027f,586,0,.98f);
        for(int i=-2;i<=2;i++)
        {
            float x=i*.29f;
            s.Tube(t=>new Vector3(x+.075f*Mathf.Sin(t*7+x),.14f+.67f*t,.22f*Mathf.Cos(i*2+t*3)),
                t=>.014f+.056f*t,165,0,.50f);
        }
    }

    private static void BarbecueTongs(Surface s)
    {
        foreach(float side in new[]{-1f,1f})
        {
            Vector3 Arm(float u)=>new Vector3(1.05f-1.83f*u,.40f-.95f*u+side*.38f*u,.09f*side*u);
            s.Tube(Arm,t=>.037f,610,0,.88f);
            s.Tube(t=>Arm(.09f+t*.44f),t=>.076f,660,0,.63f);
            Vector3 Jaw(float t,float v)
            {
                float a=t*2*Mathf.PI;
                float wave=1+.1f*Mathf.Cos(11*a);
                return Arm(1)+new Vector3(-.19f+.27f*v*Mathf.Cos(a)*wave,
                    -.085f+side*.08f*v*v+.095f*v*Mathf.Cos(a),.19f*v*Mathf.Sin(a)*wave);
            }
            s.Patch((u,v)=>Jaw(u,Mathf.Sqrt(v)),645,0,.82f,true);
            s.Tube(t=>Jaw(t,1),t=>.016f,218,0,.98f);
        }
        s.RingXY(new Vector3(1.12f,.42f,0),.1f,159,0,.96f);
    }

    private static void StormLantern(Surface s)
    {
        s.Revolve(Vector3.down*.89f,.49f,.29f,735,0,.78f,t=>1-.26f*t*t);
        s.Ellipsoid(Vector3.down*.13f,new Vector3(.42f,.65f,.42f),1080,0,.36f);
        s.Revolve(Vector3.up*.34f,.53f,.33f,918,0,.77f,t=>.42f+.58f*(1-t)*(1-t));
        s.Ring(Vector3.up*.34f,.53f,.025f,327,0,.98f);
        s.Ring(Vector3.down*.62f,.37f,.026f,279,0,.98f);
        s.Tube(t=>new Vector3(.55f*Mathf.Cos(t*Mathf.PI),.26f+.93f*Mathf.Sin(t*Mathf.PI),0),t=>.018f,424,0,.94f);
        foreach(float side in new[]{-1f,1f})
        {
            s.Tube(t=>new Vector3(side*(.35f+.18f*Mathf.Sin(t*Mathf.PI)),1.25f*t-.78f,0),t=>.055f,388,0,.84f);
            s.Tube(t=>new Vector3(side*(t-.5f)*.65f,t*.85f-.52f,.42f*Mathf.Sin(t*2.5f+.45f)),t=>.012f,175,0,.84f);
        }
        s.Tube(t=>new Vector3(.06f*Mathf.Sin(t*6),-.58f+.67f*t,0),t=>.139f*Mathf.Sin(t*Mathf.PI)*(1-t),540,0,.98f);
    }

    private static void Awning(Surface s)
    {
        Vector3 Fly(float u,float v)
        {
            float x=u*2-1,z=v*2-1;
            return new Vector3(x*1.19f,.45f-.38f*x*z-.19f*Mathf.Sin(Mathf.PI*u)*Mathf.Sin(Mathf.PI*v),z*.94f);
        }
        s.Patch(Fly,2430,0,.68f,true);
        for(int i=0;i<=4;i++)
        {
            float k=i*.25f;
            s.Tube(t=>Fly(k,t),t=>.013f,232,0,.86f);
            s.Tube(t=>Fly(t,k),t=>.013f,232,0,.86f);
        }
        for(int x=0;x<=1;x++)
        for(int z=0;z<=1;z++)
        {
            var top=Fly(x,z);
            var ground=new Vector3(top.x,-.83f,top.z);
            s.Line(ground,top,192,.93f);
            s.Line(top,new Vector3(top.x*1.38f,ground.y,top.z*1.21f),148,.64f);
        }
    }

    private static void EnamelPlates(Surface s)
    {
        for(int i=0;i<4;i++)
        {
            var c=new Vector3(.02f*Mathf.Sin(i*3),-.44f+i*.17f,0);
            s.Revolve(c,1,.23f,794,0,.66f,t=>.54f+.46f*Mathf.Sqrt(t));
            s.Ring(c+Vector3.up*.23f,1,.022f,478,0,.99f);
            s.Ring(c,.54f,.013f,164,0,.79f);
        }
    }

    private static void DisposableCup(Surface s)
    {
        var c=Vector3.down*.84f;
        s.Revolve(c,.76f,1.68f,2940,0,.65f,t=>.67f+.33f*t);
        s.Ring(c,.51f,.027f,431,0,.86f);
        s.Ring(-c,.76f,.035f,570,0,.99f);
        for(int i=0;i<3;i++)
            s.Ring(Vector3.up*(i*.08f-.44f),.57f+i*.012f,.009f,243,0,.81f);
        s.Revolve(Vector3.up*.51f,.71f,.33f,690,0,.51f,t=>.92f+.08f*t);
    }

    private static void SaladLeaves(Surface s,bool round)
    {
        for(int i=0;i<10;i++)
        {
            float phase=i*2.39996f, open=.22f+i*.08f;
            Vector3 Leaf(float v,float side)
            {
                float r=round ? open*Mathf.Sin(v*2.91f) : v*open;
                float w=Mathf.Sin(v*Mathf.PI)*side;
                float arc=phase+w*(round?1.10f:.81f);
                float edge=.047f*w*w*Mathf.Sin(v*46+phase);
                return new Vector3((r+edge)*Mathf.Cos(arc),
                    (round?-Mathf.Cos(v*2.9f)*open:v*(2.28f-open))+.12f*w*w+edge,(r+edge)*Mathf.Sin(arc));
            }
            s.Patch((u,v)=>Leaf(u,v*2-1),359,0,.64f,true);
            for(int j=-1;j<=1;j++)
            {
                float side=j;
                s.Tube(t=>Leaf(t,side),t=>.009f,86,0,.91f);
            }
        }
        if(!round) s.Ring(Vector3.up*.27f,.17f,.033f,267,0,.91f);
    }

    private static void PineBoughs(Surface s)
    {
        s.Tube(t=>Vector3.up*t*2.45f,t=>.08f*(1-.95f*t),482,0,.72f);
        for(int i=0;i<44;i++)
        {
            float u=i/44f,a=i*2.39996f,r=.97f*(1-u)+.05f;
            Vector3 Bough(float t,float fan)
            {
                float arc=a+fan*.26f*Mathf.Sin(t*2.9f);
                return new Vector3(r*t*Mathf.Cos(arc),.57f+u*1.84f-r*(.38f*t+.09f*Mathf.Sin(4*t))+.10f*t,
                    r*t*Mathf.Sin(arc));
            }
            s.Tube(t=>Bough(t,0),t=>.013f,42,0,.68f);
            s.Patch((x,y)=>Bough(x,2*y-1)+Vector3.up*(.039f*Mathf.Sin(x*32+y*4)),94,0,.87f,true);
        }
    }

    private static void FamilyCar(Surface s)
    {
        s.Box(Vector3.zero,new Vector3(1.15f,.28f,.55f),1685);
        Vector3 Roof(float u,float side)=>new Vector3(-.96f+1.75f*u,
            .26f+.46f*Mathf.Min(1,Mathf.Min(u*6,(1-u)*3.3f)),side*(.52f-.058f*Mathf.Sin(u*Mathf.PI)));
        s.Patch((u,v)=>Roof(u,v*2-1),945,0,.57f,true);
        foreach(float side in new[]{-1f,1f})
        {
            s.Tube(t=>Roof(t,side),t=>.026f,341,0,.97f);
            foreach(float u in new[]{.27f,.56f})
                s.Line(Roof(u,side),new Vector3(Roof(u,side).x,.26f,side*.54f),78,.92f);
            foreach(float end in new[]{-1f,1f})
            {
                var axle=new Vector3(end*.75f,-.24f,side*.55f);
                s.Tube(t=>axle+new Vector3(.22f*Mathf.Cos(t*6.283f),.22f*Mathf.Sin(t*6.283f),0),t=>.061f,339,0,.73f);
                s.RingXY(axle+Vector3.forward*(side*.054f),.148f,146,0,.94f);
                s.Ellipsoid(new Vector3(end*1.13f,.116f,side*.42f),new Vector3(.05f,.075f,.11f),115,0,.98f);
            }
        }
    }

    private static void MineralWater(Surface s)
    {
        float Profile(float t)=>1-.62f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.72f,.90f,t))
            -.054f*Mathf.Sin(t*85)*Mathf.Clamp01((.32f-t)*8);
        s.Revolve(Vector3.down,.48f,2f,2650,0,.55f,Profile);
        s.Revolve(Vector3.up*.84f,.213f,.21f,493,0,.82f,t=>1);
        foreach(float f in new[]{.025f,.13f,.23f,.36f,.63f,.72f,.92f,1.02f})
            s.Ring(Vector3.up*(2*f-1),.48f*Profile(f),.016f,215,0,.95f);
        s.Revolve(Vector3.down*.27f,.49f,.52f,925,0,.76f,t=>1);
    }

    private static void AisleClock(Surface s)
    {
        s.RoundedWall(Vector3.zero,1.21f,.54f,.09f,-.18f,.18f,950,0,.70f);
        s.RoundedEdge(Vector3.forward*.18f,1.21f,.54f,.09f,650,0,.92f);
        // The aisle display is frozen at 15:02.
        int[] masks={0x06,0x6d,0x3f,0x5b};
        for(int i=0;i<4;i++)
        {
            var c=new Vector3((i-1.5f)*.46f+(i<2?-.098f:.098f),0,.185f);
            for(int k=0;k<7;k++)
            {
                if((masks[i]&(1<<k))==0) continue;
                bool flat=k==0||k==3||k==6;
                var mid=flat?new Vector3(0,.34f*(1-k/3),0):new Vector3(k<3?.17f:-.17f,k==1||k==5?.17f:-.17f,0);
                s.Tube(t=>c+mid+(flat?Vector3.right:Vector3.up)*(.30f*(t-.5f)),t=>.027f,161,0,1);
            }
        }
        for(int i=-1;i<=1;i+=2) s.Ellipsoid(new Vector3(0,i*.124f,.19f),Vector3.one*.041f,95,0,.98f);
    }

    private static void ChilledDrinks(Surface s)
    {
        var face=Vector3.forward*.41f;
        s.RoundedWall(Vector3.zero,.71f,1.14f,.06f,-.41f,.41f,907,0,.68f);
        s.RoundedEdge(face,.71f,1.14f,.06f,672,0,.94f);
        s.RoundedEdge(face,.63f,.94f,.04f,638,0,.9f);
        s.Box(face+new Vector3(.55f,0,.03f),new Vector3(.025f,.28f,.034f),159);
        for(int i=0;i<4;i++)
        {
            var shelf=new Vector3(0,-.91f+.45f*i,.19f);
            s.Line(shelf-Vector3.right*.62f,shelf+Vector3.right*.62f,173,.85f);
            for(int j=-2;j<=2;j++)
            {
                var p=shelf+Vector3.right*(j*.225f);
                s.Revolve(p,.085f,.35f,111,0,.74f,t=>i%2==0?1:1-.58f*Mathf.SmoothStep(0,1,(t-.64f)*4));
                s.Ring(p+Vector3.up*.117f,.086f,.009f,46,0,.96f);
            }
        }
    }

    private static void PaperShopper(Surface s)
    {
        s.Box(Vector3.down*.14f,new Vector3(.74f,.76f,.34f),2507);
        foreach(float sign in new[]{-1f,1f})
        {
            float z=sign*.34f;
            s.Line(new Vector3(-.74f,.62f,z),new Vector3(.74f,.62f,z),248,.95f);
            s.Tube(t=>new Vector3(.34f*Mathf.Cos(t*Mathf.PI),.56f+.61f*Mathf.Sin(t*Mathf.PI),z),t=>.029f,441,0,.92f);
            foreach(float side in new[]{-1f,1f})
                s.Line(new Vector3(sign*.74f,-.5f,0),new Vector3(sign*.74f,-.9f,.34f*side),156,.82f);
            s.Line(new Vector3(sign*.74f,-.5f,0),new Vector3(sign*.74f,.62f,0),166,.83f);
        }
    }

    private static void PlushRabbit(Surface s)
    {
        s.Ellipsoid(new Vector3(0,.26f,0),new Vector3(.52f,.435f,.43f),1543,0,.73f);
        s.Ellipsoid(new Vector3(0,-.44f,0),new Vector3(.43f,.49f,.37f),1034,0,.65f);
        s.Ellipsoid(new Vector3(0,.165f,.415f),new Vector3(.068f,.055f,.043f),115,0,.98f);
        foreach(float side in new[]{-1f,1f})
        {
            s.Ellipsoid(new Vector3(side*.21f,.98f,0),new Vector3(.146f,.47f,.136f),619,0,.79f);
            s.Ellipsoid(new Vector3(side*.21f,.99f,.096f),new Vector3(.077f,.342f,.046f),216,0,.52f);
            s.Ellipsoid(new Vector3(side*.219f,.31f,.39f),Vector3.one*.048f,85,0,.99f);
            s.Ellipsoid(new Vector3(side*.34f,-.75f,.22f),new Vector3(.197f,.22f,.26f),347,0,.83f);
            s.Ellipsoid(new Vector3(side*.43f,-.34f,.10f),new Vector3(.125f,.26f,.17f),217,0,.72f);
        }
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
