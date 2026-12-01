using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The three directions are alternative developments of the same seed. Their growth
// and recent attention live only for this projection's current run.
internal sealed class OpeningLandscape : IDisposable
{
    const float ReferenceAspect = 16f/9f;
    static readonly Vector2 Seed = new(.48f,.52f);
    static readonly Vector2[] Directions = {
        new(-.83f,.40f), new(.62f,.60f), new(.64f,-.47f)
    };
    static readonly Vector2[] Corners = { new(-1,-1),new(1,-1),new(1,1),new(-1,1) };
    readonly float[] bearingsMemory = new float[16];
    readonly float[] memory = new float[3];
    readonly float[] reach = new float[3];
    readonly MaterialPropertyBlock ink = new();
    readonly CommandBuffer draw = new() { name = "Thought germination" };
    readonly Material material;
    readonly Mesh mesh;
    // The skeleton stores actual positions in screen-height units. A new stroke starts
    // at the closest piece of grown wood, even after the viewer changes direction.
    const int MaxKnots = 520;
    readonly List<Vector2> knots = new(MaxKnots) { Vector2.zero };
    readonly List<Vector3> livePoints = new(110000);
    readonly List<Vector2> liveCorners = new(110000);
    readonly List<Vector4> liveRecords = new(110000), liveSamples = new(110000);
    readonly List<int> liveTriangles = new(165000);
    readonly System.Random growthRandom = new(8731);
    readonly Mesh live = new() { name="Gaze-grown branches",indexFormat=IndexFormat.UInt32 };
    float nextGrowth;
    RenderTexture plate;
    float lastDraw = -1;
    bool frozen;
    internal List<Vector2> SurfaceGrains { get; } = new();

    internal OpeningLandscape()
    {
        material = new Material(Resources.Load<Shader>("OpeningLandscape")) { hideFlags=HideFlags.DontSave };
        mesh = Build();
        live.MarkDynamic();
        SurfaceGrains.Sort((a,b)=>a.x.CompareTo(b.x));
    }

    internal static Vector2 FocusPoint(int route)
    {
        var d=Directions[route];
        return Seed+new Vector2(d.x/ReferenceAspect,d.y)*.46f;
    }

    internal int RouteAt(Vector2 eye,float aspect,int previous)
    {
        Vector2 d=eye-Seed;
        d.x*=aspect;
        if(d.sqrMagnitude<.0036f) return previous>=0 ? previous : 1;
        if(d.magnitude>.86f) return -1;
        d.Normalize();
        int best=0;
        float score=float.NegativeInfinity;
        for(int i=0;i<Directions.Length;i++)
        {
            float alignment=Vector2.Dot(d,Directions[i].normalized)+(previous==i ? .075f : 0);
            if(alignment>score) {score=alignment; best=i;}
        }
        return best;
    }

    internal void Render(Camera camera,MaterialPropertyBlock scene,float elapsed,float release,
        Vector2 eye,bool inside,int route,bool ready,float hold)
    {
        if(frozen) return;
        float dt=Time.unscaledDeltaTime;
        for(int i=0;i<memory.Length;i++)
        {
            float target=i==route ? 1 : 0;
            memory[i]=Mathf.Lerp(memory[i],target,1-Mathf.Exp(-(target>memory[i] ? 2.8f : .80f)*dt));
            reach[i]=Mathf.Clamp01(reach[i]+target*dt*.27f);
        }
        int width=Mathf.Clamp(camera.pixelWidth,640,2560);
        float aspect=Mathf.Max(.25f,camera.pixelRect.width/Mathf.Max(1,camera.pixelRect.height));
        if(inside && release<0)
        {
            Vector2 direction=eye-Seed;
            direction.x*=aspect;
            if(direction.sqrMagnitude>.0036f)
            {
                float bearing=Mathf.Atan2(direction.y,direction.x);
                for(int i=0;i<bearingsMemory.Length;i++)
                {
                    float align=Mathf.Cos(bearing-i*(2*Mathf.PI/bearingsMemory.Length));
                    float energy=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.60f,.98f,align));
                    bearingsMemory[i]=Mathf.Clamp01(bearingsMemory[i]+energy*dt*.69f);
                }
            }
        }
        int height=Mathf.Clamp(Mathf.RoundToInt(width/aspect),180,2160);
        if(plate==null || plate.width!=width || plate.height!=height || !plate.IsCreated())
        {
            ReleasePlate();
            plate=new RenderTexture(width,height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear) {
                name="Growing fibres",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,
                hideFlags=HideFlags.DontSave
            };
            plate.Create();
        }
        else if(elapsed>=lastDraw && elapsed-lastDraw<1f/45f) return;
        lastDraw=elapsed;
        if(inside && elapsed>1 && release<0 && elapsed>=nextGrowth && knots.Count<MaxKnots)
        {
            float interval=Mathf.Clamp(elapsed-nextGrowth+.052f,.052f,.12f);
            nextGrowth=elapsed+.052f;
            Vector2 delta=eye-Seed;
            delta.x*=aspect;
            GrowToward(delta,elapsed,interval);
        }
        ink.SetFloatArray("_Bearings",bearingsMemory);
        ink.SetVector("_Seed",new Vector4(Seed.x,Seed.y,0,0));
        ink.SetVector("_Passage",new Vector4(elapsed,release,ready ? 1 : 0,hold));
        ink.SetVector("_Voices",new Vector4(memory[0],memory[1],memory[2],0));
        ink.SetVector("_Reach",new Vector4(reach[0],reach[1],reach[2],0));
        ink.SetVector("_Eye",new Vector4(eye.x,eye.y,inside ? 1 : 0,aspect));
        ink.SetVector("_Sweep",scene.GetVector("_AttentionSweep"));
        draw.Clear(); draw.SetRenderTarget(plate); draw.ClearRenderTarget(false,true,Color.black);
        draw.DrawMesh(mesh,Matrix4x4.identity,material,0,0,ink);
        if(livePoints.Count>0 && release<4)
            draw.DrawMesh(live,Matrix4x4.identity,material,0,0,ink);
        Graphics.ExecuteCommandBuffer(draw);
        scene.SetTexture("_OpeningThreads",plate);
        // The same landing positions supply the first moving grains of the next pass.
        frozen=release>=14.9f;
    }

    float NextGrain() => (float)growthRandom.NextDouble();

    void LivingGrain(Vector2 point,float birth,float shade,float size)
    {
        int k=livePoints.Count;
        Vector4 record=new(6,0,birth,shade);
        Vector4 sample=new(size,NextGrain(),0,0);
        foreach(var corner in Corners)
        {
            livePoints.Add(point); liveCorners.Add(corner);
            liveRecords.Add(record); liveSamples.Add(sample);
        }
        liveTriangles.Add(k); liveTriangles.Add(k+1); liveTriangles.Add(k+2);
        liveTriangles.Add(k); liveTriangles.Add(k+2); liveTriangles.Add(k+3);
    }

    void GrowToward(Vector2 target,float now,float dt)
    {
        int parent=0;
        float nearest=(target-knots[0]).sqrMagnitude;
        for(int i=1;i<knots.Count;i++)
        {
            float d=(target-knots[i]).sqrMagnitude;
            if(d<nearest) { parent=i; nearest=d; }
        }
        if(nearest<.00009f) return;
        Vector2 start=knots[parent];
        Vector2 direction=(target-start).normalized;
        Vector2 normal=new(-direction.y,direction.x);
        float arc=.39f*Mathf.Sin(start.x*17+start.y*8)+.23f*Mathf.Sin(start.y*31-start.x*9+1);
        Vector2 end=start+(direction+normal*arc).normalized*Mathf.Min(Mathf.Sqrt(nearest),dt*.25f);
        int index=knots.Count;
        knots.Add(end);
        float width=Mathf.Lerp(.007f,.0025f,Mathf.Clamp01(start.magnitude*1.6f));
        for(int j=0;j<44;j++)
        {
            float u=NextGrain(), v=2*NextGrain()-1;
            Vector2 point=Vector2.Lerp(start,end,u)+normal*width*v*(.36f+.64f*NextGrain());
            LivingGrain(point,now+u*dt,.38f+.56f*(1-Mathf.Abs(v)),.65f+.72f*NextGrain());
        }
        if(index%3==0)
        {
            // A fine fork unfolds behind its travelling tip. Its birth time is
            // retained with its grains so later input cannot rotate or erase it.
            float side=index%2==0 ? 1 : -1;
            float length=.024f+.067f*NextGrain();
            for(int j=0;j<62;j++)
            {
                float u=j/61f;
                float bend=(.24f+.95f*u)*u+.05f*Mathf.Sin(u*8);
                Vector2 p=end+length*(direction*u+normal*side*bend);
                float scatter=(NextGrain()-.5f)*width*(1-u);
                LivingGrain(p+normal*scatter,now+.41f*u,.41f+.30f*(1-u),.57f+.55f*NextGrain());
                if(j>33 && j%2==0)
                    LivingGrain(p-direction*length*(u-.52f)*.8f,now+.49f*u,.43f,.65f);
            }
        }
        live.SetVertices(livePoints); live.SetUVs(0,liveCorners); live.SetUVs(1,liveRecords);
        live.SetUVs(2,liveSamples); live.SetTriangles(liveTriangles,0,false);
        live.bounds=new Bounds(Vector3.zero,Vector3.one*8);
    }

    enum Layer { Seed, Nerve, Veil, Curtain, Dust, Filament }

    Mesh Build()
    {
        var vertices=new List<Vector3>(270000);
        var corners=new List<Vector2>(vertices.Capacity);
        var records=new List<Vector4>(vertices.Capacity);
        var samples=new List<Vector4>(vertices.Capacity);
        var indices=new List<int>(410000);
        var rng=new System.Random(19471);
        float Rand()=>(float)rng.NextDouble();
        float Signed()=>2*Rand()-1;
        Vector2 Landing(float u,float v,float seed)
        {
            // A pair of torn, folded silk banks with a passage between them.
            float x=2*u-1;
            float bend=.10f*Mathf.Sin(x*4.8f+v*2)+.037f*Mathf.Cos(x*9.1f-v);
            float y=.47f + bend + (v-.5f)*(.11f+.18f*Mathf.Pow(Mathf.Cos(x*3.5f+v),2));
            float slit=(v>.55f ? 1 : -1)*Mathf.Exp(-x*x*8)*(.072f+.020f*seed);
            return new Vector2(.50f+.54f*x,y+slit);
        }
        void Quad(Vector3 p,Layer layer,int route,float birth,float light,float radius,float v,Vector2 dest)
        {
            int k=vertices.Count;
            Vector4 data=new((float)layer,route,birth,light);
            Vector4 sample=new(radius,v,dest.x,dest.y);
            foreach(var corner in Corners)
            {
                vertices.Add(p);corners.Add(corner);records.Add(data);samples.Add(sample);
            }
            indices.Add(k);indices.Add(k+1);indices.Add(k+2);
            indices.Add(k);indices.Add(k+2);indices.Add(k+3);
            if((k/4)%14==0 && layer!=Layer.Seed) SurfaceGrains.Add(dest);
        }

        void Grow(Vector3 root,float angle,float length,float zSlope,int level,int route,float birth)
        {
            float turn=Signed()*(level==0 ? .93f : 1.22f);
            float phase=Rand()*6.283f;
            float edge=level==0 ? .013f : .0054f/(level*.78f);
            int knots=Mathf.Max(13,Mathf.CeilToInt(length*145));
            var path=new Vector3[knots+1];
            var heading=new float[knots+1];
            path[0]=root;
            for(int i=0;i<=knots;i++)
            {
                float t=i/(float)knots;
                heading[i]=angle+turn*t+.45f*Mathf.Sin(t*6.3f+phase)*Mathf.Sin(t*Mathf.PI)
                    +.18f*Mathf.Sin(t*17+phase*1.7f)+.09f*Mathf.Sin(t*37+phase);
                if(i==0) continue;
                path[i]=path[i-1]+new Vector3(Mathf.Cos(heading[i]),Mathf.Sin(heading[i]),
                    zSlope+.14f*Mathf.Sin(t*5+phase))*(length/knots);
            }
            int count=Mathf.Max(22,Mathf.RoundToInt(length*(level==0 ? 1780 : 1150)));
            for(int i=0;i<count;i++)
            {
                float t=(i+Rand())/count;
                float at=t*knots;
                int k=Mathf.Min((int)at,knots-1);
                Vector3 p=Vector3.Lerp(path[k],path[k+1],at-k);
                float s=Rand(),w=edge*(1-.73f*t);
                float normal=(.42f*Mathf.Sin(t*18+phase)+.57f*Signed())*w;
                if(s>.90f) normal+=Signed()*w*3.7f;
                p+=new Vector3(-Mathf.Sin(heading[k])*normal,Mathf.Cos(heading[k])*normal,s*w);
                Quad(p,Layer.Nerve,route,birth+length*t,.46f+.54f*s,(.58f+.70f*s)/(1+.10f*level),
                    s,Landing(Mathf.Clamp01(.5f+p.x*.74f+.08f*Signed()),Rand(),s));
            }
            // A continuous hairline remains visible between the stippled knots.
            int start=vertices.Count;
            for(int i=0;i<=knots;i++)
            {
                float t=i/(float)knots;
                Vector2 normal=new(-Mathf.Sin(heading[i]),Mathf.Cos(heading[i]));
                for(int side=-1;side<=1;side+=2)
                {
                    vertices.Add(path[i]);corners.Add(normal*side);
                    records.Add(new Vector4((int)Layer.Filament,route,birth+length*t,.44f/(1+.24f*level)));
                    samples.Add(new Vector4((.61f-.25f*t)/(1+.21f*level),t,.5f,.5f));
                }
                if(i==0) continue;
                int k=start+2*i;
                indices.Add(k-2);indices.Add(k-1);indices.Add(k);
                indices.Add(k);indices.Add(k-1);indices.Add(k+1);
            }
            if(level>=3) return;
            int children=level==0 ? 5 : (level==1 ? 3 : 2);
            float sideSign=Rand()<.5f ? -1 : 1;
            for(int j=0;j<children;j++)
            {
                float t=.21f+.74f*(j+.17f+.57f*Rand())/children;
                int k=Mathf.Clamp(Mathf.RoundToInt(t*knots),1,knots);
                float split=sideSign*(.38f+.66f*Rand());
                Grow(path[k],heading[k]+split,length*(.30f+.29f*Rand()),
                    zSlope*.46f+.28f*Signed(),level+1,route,birth+length*k/knots);
                sideSign=-sideSign;
            }
        }

        Quad(Vector3.zero,Layer.Seed,1,0,1,1,0,new Vector2(.50f,.47f));
        float[] bearings={2.82f,2.28f,3.53f,1.34f,.43f,-.09f,-.79f,-1.55f,-2.26f};
        for(int n=0;n<bearings.Length;n++)
        {
            float angle=bearings[n];
            int route=n/3;
            float length=.38f+.33f*Rand();
            Grow(Vector3.zero,angle,length,.37f*Signed(),0,route,0);
            // Strands form the folds of each lobe. The spaces between folds remain open.
            int lanes=44+(n%3)*7;
            float skew=.70f+.45f*Rand(), drift=Signed()*.62f;
            for(int lane=0;lane<lanes;lane++)
            {
                float v=(lane+Rand())/lanes, across=2*v-1;
                for(int j=0;j<93;j++)
                {
                    float u=(j+Rand())/93, s=Rand(), envelope=Mathf.Sin(u*Mathf.PI);
                    float yaw=angle+skew*(1-u)*(1-u)*1.85f+across*(.10f+.41f*envelope)+drift*u;
                    float radius=.018f+length*u*(.65f+.19f*Mathf.Cos(across*2.3f+u*4));
                    float fold=.092f*across*envelope*Mathf.Sin(4.7f*u+across*2.5f+n*.91f);
                    Vector3 p=new(Mathf.Cos(yaw)*radius-Mathf.Sin(yaw)*fold,
                        Mathf.Sin(yaw)*radius+Mathf.Cos(yaw)*fold,
                        envelope*(.17f*Mathf.Sin(u*5+3.1f*v+n)+.18f*across));
                    float ridge=.5f+.5f*Mathf.Cos(yaw+n*.28f+across*4.7f+u*6);
                    Quad(p,Layer.Veil,route,.055f+u*length,.17f+.64f*ridge*ridge,
                        .54f+.69f*s,v,Landing(Mathf.Clamp01(.5f+p.x*.86f+Signed()*.05f),v,s));
                }
            }
        }

        for(int i=0;i<16400;i++)
        {
            float u=Rand(),v=Rand(),s=Rand();
            float x=(u-.5f)*2.26f;
            float wave=.17f*Mathf.Sin(x*3.8f+.7f)+.054f*Mathf.Sin(x*8-v*3);
            float z=-.43f+v*.26f+.20f*Mathf.Cos(x*4+v*3);
            Vector3 p=new(x,wave+(v-.5f)*(.28f+.16f*Mathf.Cos(x*3-v))+Signed()*.018f,z);
            int route=x<-.16f ? 0 : (v>.49f ? 1 : 2);
            Quad(p,Layer.Curtain,route,.38f+.34f*s,.12f+.34f*s,.50f+.60f*s,v,Landing(u,v,s));
        }
        for(int i=0;i<1400;i++)
        {
            float u=Rand(),v=Rand(),s=Rand();
            Vector3 p=new((u-.5f)*2.6f,(v-.5f)*1.45f,Signed()*.71f);
            Quad(p,Layer.Dust,i%3,.38f+.46f*s,.07f+.18f*s,.58f+s,s,Landing(u,v,s));
        }
        var result=new Mesh {name="Branching silk and particle curtain",indexFormat=IndexFormat.UInt32};
        result.SetVertices(vertices);result.SetUVs(0,corners);result.SetUVs(1,records);result.SetUVs(2,samples);
        result.SetTriangles(indices,0,false);result.bounds=new Bounds(Vector3.zero,Vector3.one*64);
        result.UploadMeshData(true);
        return result;
    }

    void ReleasePlate()
    {
        if(plate==null) return;
        plate.Release(); UnityEngine.Object.Destroy(plate); plate=null;
    }

    public void Dispose()
    {
        ReleasePlate(); draw.Release();
        UnityEngine.Object.Destroy(live); UnityEngine.Object.Destroy(mesh); UnityEngine.Object.Destroy(material);
    }
}
