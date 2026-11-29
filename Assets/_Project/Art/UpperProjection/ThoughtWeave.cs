using System.Collections.Generic;
using UnityEngine;

// All chapters use the same drawing space as the gaze graph (positive Y is up).
// One atlas supplies both the satellite words and the white ink used for the threads.
internal sealed class ThoughtWeave : System.IDisposable
{
    static readonly Vector2 Canvas = new(1600,900);
    static readonly string[] Market = {"숯불","목록","블록","봉투","한 입","진동","사진","텐트","음악","통로","바깥","계산대","아이","기억"};
    static readonly string[] Camp = {"가족","불씨","연기","내일","음악","식탁","밤"};
    readonly List<Vector3> vertices = new(18000);
    readonly List<Color32> colors = new(18000);
    readonly List<Vector2> uvs = new(18000);
    readonly List<int> indices = new(27000);
    readonly Mesh mesh;
    readonly Material material;
    readonly bool campSpace;
    readonly Texture2D atlas;
    readonly Vector2[] hubs, currents;
    readonly float[] activity;
    readonly Vector4[] clearances=new Vector4[14];
    readonly Vector2[] trace = new Vector2[32];
    readonly float[] stamped = new float[32];
    readonly bool[] joined = new bool[32];
    int next;
    bool connected;
    float nextDraw = -1;
    readonly List<Vector2Int> edges = new();
    readonly List<Vector2Int> bridges = new();
    readonly ThoughtAssociations graph;
    readonly Vector2 white;
    internal RenderTexture Surface { get; }

    internal ThoughtWeave(ThoughtAssociations graph,MarketLettering font,bool camp)
    {
        this.graph = graph;
        campSpace = camp;
        var words = camp ? Camp : Market;
        hubs = new Vector2[words.Length];
        currents = new Vector2[words.Length];
        activity = new float[words.Length];
        for (int i=0;i<words.Length;i++)
            for (int j=0;j<i;j++)
            {
                if (graph.Affinity(i,j)>0) edges.Add(new(i,j));
                else
                    for (int k=0;k<words.Length;k++)
                        if (graph.Affinity(i,k)>.6f && graph.Affinity(k,j)>.6f)
                        {
                            bridges.Add(new(i,j));
                            break;
                        }
            }
        const int tile=128, h=48;
        int width=tile*4, height=h*4;
        var pixels=new byte[width*height];
        font.Cache(string.Concat(words));
        for (int i=0;i<words.Length;i++)
        {
            int offset=(i%4)*tile+(i/4)*h*width;
            font.Typeset(null,words[i],Vector2.zero,32,116,0,(c,x,y,size)=>
                font.StampGlyph(pixels,offset,width,tile,h,new Rect(-64,-24,128,48),c,x,y,size));
        }
        pixels[pixels.Length-1]=255;
        white=new Vector2((width-.5f)/width,(height-.5f)/height);
        atlas=new Texture2D(width,height,TextureFormat.R8,false,true){wrapMode=TextureWrapMode.Clamp};
        atlas.SetPixelData(pixels,0); atlas.Apply(false,true);
        material=new Material(Resources.Load<Shader>("ThoughtWeave")){hideFlags=HideFlags.DontSave};
        material.mainTexture=atlas;
        mesh=new Mesh{name="생각을 잇는 실",hideFlags=HideFlags.DontSave};
        mesh.MarkDynamic();
        Surface=new RenderTexture(1600,900,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear)
            {filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
        Surface.Create();
    }

    internal void Render(float time,UpperProjectionFlowField flow,Vector2 eye,bool inside,int selected,float release,ThoughtFringe tails=null,float tailAge=0)
    {
        if (!inside) connected=false;
        if (time<nextDraw) return;
        nextDraw=time+1f/30f;
        Vector2 cursor=Vector2.Scale(eye,Canvas);
        if (inside)
        {
            int last=(next+trace.Length-1)%trace.Length;
            if (!connected || (trace[last]-cursor).sqrMagnitude>49)
            {
                trace[next]=cursor; stamped[next]=time;
                joined[next]=connected && (trace[last]-cursor).sqrMagnitude<420*420 && time-stamped[last]<.45f;
                next=(next+1)%trace.Length;
                connected=true;
            }
        }
        vertices.Clear(); uvs.Clear(); colors.Clear(); indices.Clear();
        for(int i=0;i<hubs.Length;i++)
        {
            var uv=graph.Position(i);
            Vector2 extent=graph.HalfSize(i);
            clearances[i]=new Vector4(uv.x,uv.y,extent.x,extent.y);
            var v=flow.Sample(uv);
            currents[i]=Vector2.Scale(new Vector2(v.x,v.y),Canvas);
            float angle=i*2.39996f+.21f*Mathf.Sin(time*.21f+i);
            Vector2 offset=new(Mathf.Cos(angle)*(33+8*(i%4)),Mathf.Sin(angle)*16+(i%2==0?30:-30));
            if (campSpace)
            {
                Vector2 outward=offset.normalized;
                Vector2 half=Vector2.Scale(extent,Canvas);
                float margin=Mathf.Min(half.x/Mathf.Max(.01f,Mathf.Abs(outward.x)),
                    half.y/Mathf.Max(.01f,Mathf.Abs(outward.y)));
                offset=outward*(margin+13);
            }
            hubs[i]=Vector2.Scale(uv,Canvas)+offset+currents[i]*.16f;
            activity[i]=Mathf.Clamp01(graph.Memory(i)+.8f*graph.Signal(i)+
                (inside ? .36f*Mathf.Clamp01(1-Vector2.Distance(cursor,hubs[i])/190):0));
        }
        Vector2 sink=selected>=0 && selected<hubs.Length?hubs[selected]:Canvas*.5f;
        for(int i=0;i<hubs.Length;i++)
        {
            float r=Mathf.SmoothStep(0,1,Mathf.Clamp01((release-.13f*(i%4))/.61f));
            hubs[i]=Vector2.Lerp(hubs[i],sink+new Vector2(Mathf.Sin(i*2.4f)*80,-60-(i%4)*22),r);
        }
        foreach(var e in edges) DrawEdge(e.x,e.y,time,release,1);
        foreach(var e in bridges)
        {
            float echo=Mathf.Max(graph.Memory(e.x)*graph.Signal(e.y),graph.Memory(e.y)*graph.Signal(e.x));
            if (echo>.055f) DrawEdge(e.x,e.y,time,release,Mathf.SmoothStep(0,1,(echo-.055f)*4));
        }
        if(tails!=null && selected>=0)
        {
            for(int row=0;row<tails.Count;row++)
            {
                Vector2 end=tails.CenterAt(row);
                end=Vector2.Scale(new Vector2(end.x,1-end.y),Canvas);
                Vector2 start=hubs[selected], delta=end-start;
                Vector2 side=new Vector2(-delta.y,delta.x).normalized;
                Vector2 prev=start;
                for(int k=1;k<=28;k++)
                {
                    float u=k/28f;
                    if(u>tails.Arrival(row,tailAge)) break;
                    float arch=Mathf.Sin(u*Mathf.PI);
                    Vector2 pt=start+delta*u+side*(arch*(16+row*7)*Mathf.Sin(u*4+time*.41f+row));
                    pt+=currents[selected]*arch*.33f;
                    if(k%6!=0) Segment(prev,pt,1.05f,.38f*arch);
                    if(k%4==0) Dot(pt,1.6f,.54f*arch);
                    prev=pt;
                }
            }
        }
        for(int i=0;i<hubs.Length;i++) DrawNest(i,time,release);
        for(int n=0;n<trace.Length;n++)
        {
            int i=(next+n)%trace.Length, j=(i+31)%32;
            float age=time-stamped[i];
            if(n==0 || !joined[i] || age>2.6f) continue;
            float weight=Mathf.Pow(1-age/2.6f,2);
            Vector2 curl=new(Mathf.Sin(i*.7f+age),Mathf.Cos(i*.44f+age));
            Segment(trace[j]+curl*(age*6),trace[i]+curl*(age*6.4f),.85f,.48f*weight);
            Dot(trace[i]+curl*(age*10),1.35f,.62f*weight);
        }
        mesh.Clear();mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,uvs);
        mesh.SetTriangles(indices,0,false);mesh.bounds=new Bounds((Vector3)(Canvas*.5f),new Vector3(3600,2200,10));
        material.SetVectorArray("_Clearances",clearances);
        material.SetInt("_WordCount",hubs.Length);
        material.SetFloat("_ClearanceWeight",1-release);
        var prior=RenderTexture.active;
        try{RenderTexture.active=Surface;GL.Clear(false,true,Color.black);
            if(material.SetPass(0)) Graphics.DrawMeshNow(mesh,Matrix4x4.identity);}
        finally{RenderTexture.active=prior;}
    }

    void DrawEdge(int a,int b,float time,float release,float envelope)
    {
        Vector2 start=hubs[a], end=hubs[b], chord=end-start;
        Vector2 normal=new Vector2(-chord.y,chord.x).normalized;
        int id=a*17+b;
        float excited=Mathf.Max(activity[a],activity[b]);
        float cycle=.5f+.5f*Mathf.Sin(time*(.12f+.023f*(id%6))+id);
        float energy=(.05f+.23f*cycle+.43f*excited)*envelope;
        int strands=id%4==0?5:2;
        for(int strand=0;strand<strands;strand++)
        {
            Vector2 prev=start;
            for(int k=1;k<=36;k++)
            {
                float u=k/36f, arch=4*u*(1-u);
                float wave=Mathf.Sin(u*(3.3f+id%4)+id+time*.31f);
                float weave=Mathf.Sin(u*11+strand*.7f+id+time*.47f);
                float spread=(strand-(strands-1)*.5f)*(5+14*cycle);
                float bow=arch*(wave*(22+id%73)+spread*weave);
                Vector2 pt=start+chord*u+normal*bow+Vector2.Lerp(currents[a],currents[b],u)*arch*.69f;
                float parcel=Mathf.Repeat(u-time*(.09f+.012f*(id%5))+strand*.11f+id*.13f,1);
                float pulse=Mathf.Clamp01(1-Mathf.Abs(parcel-.5f)*15);
                float ink=energy*(strand==0?1:.46f)*(.65f+.35f*wave*wave);
                if(release<.01f || Mathf.Repeat(k*.382f+id*.29f,1)>release*.95f)
                    Segment(prev,pt,.76f+excited*.43f,ink);
                if(parcel<.065f || (strand==0 && k%8==0))
                    Dot(pt,1.0f+1.2f*excited,ink+.18f*envelope);
                if(pulse>.70f) Dot(pt,1.18f,ink+pulse*.27f*envelope);
                prev=pt;
            }
        }
    }

    void DrawNest(int i,float time,float release)
    {
        Vector2 center=hubs[i];
        float signal=activity[i], depth=.60f+.19f*(i%4);
        float reach=(20+(i*17)%51)*depth*(1+.28f*signal);
        float tilt=i*2.39996f+.12f*Mathf.Sin(time*.32f+i);
        Vector2 axis=new(Mathf.Cos(tilt),Mathf.Sin(tilt));
        Vector2 side=new(-axis.y,axis.x);
        int loops=2+(i*7)%5;
        for(int l=0;l<loops;l++)
        {
            Vector2 prev=center;
            for(int k=0;k<=38;k++)
            {
                float u=k/38f;
                float t=u*6.28f + l*.23f;
                float fold=Mathf.Sin(t*2+i*.82f+time*.29f);
                Vector2 pt=center+axis*(reach*(Mathf.Cos(t)+.24f*fold))
                    +side*(reach*(.18f+.045f*l)*Mathf.Sin(t+.8f*fold)+l*1.6f)
                    +currents[i]*Mathf.Sin(t)*.27f;
                float ink=(.18f+.4f*signal)*depth*(.42f+.58f*u);
                if(k>0 && (k+l+i)%13>1 && release<.65f) Segment(prev,pt,.85f,ink);
                if(k%4==0) Dot(pt,1.05f+signal*.65f,ink+.10f);
                prev=pt;
            }
        }
        // The denser pockets grow feather-like branches along the fold. Leave
        // the smaller, more distant words with just a few loops and empty space.
        if (i%3==0 || signal>.27f)
        {
            int ribs=i%3==0 ? 22 : 12;
            float amplitude=depth*(.50f+.65f*signal)*(1-release);
            for (int j=0;j<ribs;j++)
            {
                float u=j/(float)ribs;
                float arc=Mathf.Sin(u*Mathf.PI);
                Vector2 foot=center+axis*((u-.45f)*reach*2.4f)
                    +side*(Mathf.Sin(u*5.4f+tilt+time*.31f)*reach*.21f);
                Vector2 branch=axis*(reach*(.16f+.19f*u))+side*(reach*arc*(j%2==0 ? .65f:-.48f));
                Vector2 prev=foot;
                for(int k=1;k<=7;k++)
                {
                    float t=k/7f;
                    Vector2 point=foot+branch*t + axis*(Mathf.Sin(t*Mathf.PI)*reach*.18f)
                        + side*(t*t*4*Mathf.Sin(u*17+time*.57f));
                    Segment(prev,point,.83f,amplitude*(.49f-.27f*t));
                    prev=point;
                }
                Dot(prev,1.05f,amplitude*.62f);
            }
        }
        Vector2 satellite=center+axis*(reach+14);
        if(i%4==1)
        {
            Vector2 size=new(5+i%3,4+i%2);
            Segment(satellite-size,satellite+new Vector2(size.x,-size.y),1,.42f);
            Segment(satellite-size,satellite+new Vector2(-size.x,size.y),1,.42f);
            Segment(satellite+size,satellite+new Vector2(size.x,-size.y),1,.25f);
            Segment(satellite+size,satellite+new Vector2(-size.x,size.y),1,.25f);
        }
        Vector2 label=satellite+new Vector2(7,9);
        Vector2 span=new Vector2(62,23)*depth;
        Vector2 uv=new Vector2(i%4,i/4)*.25f;
        Quad(label,label+new Vector2(span.x,0),label+span,label+new Vector2(0,span.y),
            uv,uv+Vector2.one*.25f,(.36f+.35f*signal)*(1-release));
    }

    void Dot(Vector2 p,float r,float light)
    {
        Quad(p+Vector2.left*r,p+Vector2.down*r,p+Vector2.right*r,p+Vector2.up*r,white,white,light);
    }
    void Segment(Vector2 a,Vector2 b,float width,float light)
    {
        Vector2 d=b-a;
        Vector2 n=new Vector2(-d.y,d.x)*(width*.5f/Mathf.Max(.001f,d.magnitude));
        Quad(a-n,b-n,b+n,a+n,white,white,light);
    }
    void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Vector2 lo,Vector2 hi,float light)
    {
        int v=vertices.Count;
        vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
        uvs.Add(lo);uvs.Add(new Vector2(hi.x,lo.y));uvs.Add(hi);uvs.Add(new Vector2(lo.x,hi.y));
        Color32 ink=new Color(1,1,1,Mathf.Clamp01(light));
        for(int i=0;i<4;i++)colors.Add(ink);
        indices.Add(v);indices.Add(v+1);indices.Add(v+2);indices.Add(v);indices.Add(v+2);indices.Add(v+3);
    }
    public void Dispose()
    {
        Surface.Release(); Object.Destroy(Surface);Object.Destroy(material);Object.Destroy(mesh);Object.Destroy(atlas);
    }
}
