// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System.Collections.Generic;
using UnityEngine;

// All chapters use the same drawing space as the gaze graph (positive Y is up).
// One atlas supplies both the satellite words and the white ink used for the threads.
internal sealed class ThoughtWeave : System.IDisposable
{
    static readonly Vector2 Canvas = ThoughtFringe.CanvasSize;
    static readonly string[] Market = {"숯불","목록","블록","봉투","한 입","진동","사진","텐트","음악","통로","바깥","계산대","아이","기억"};
    static readonly string[] Camp = {"가족","불씨","연기","내일","음악","식탁","밤"};
    static readonly string[] MarketWords = {"삼겹살","장바구니","장난감","보냉백","냄새","단톡","주차장","마시멜로","노래","사람","바람","계산","웃음소리","캠핑"};
    static readonly string[] CampWords = {"웃음소리","장작","별자리","웹툰","스피커","캠핑","졸업"};
    // Captions belong to the exhibition's tail IDs, independent of wrapping,
    // question order and the chapter's wording of the same thought.
    static readonly Dictionary<string,string> LinkNames = new()
    {
        ["m_color"]="때깔", ["m_howmuch"]="계산", ["m_list"]="장보기", ["m_plenty"]="넉넉히",
        ["m_smell"]="냄새", ["m_taste"]="시식", ["m_yum"]="궁합", ["m_put"]="망설임",
        ["m_shop"]="장바구니", ["m_katalk"]="카톡", ["m_homework"]="과제", ["m_team"]="답장",
        ["m_notice"]="성적", ["m_mallow"]="마시멜로", ["m_where"]="사진첩", ["m_longtime"]="추억",
        ["m_pricey"]="가격표", ["m_kids"]="캐릭터", ["m_catdoll"]="닮은꼴", ["m_s2"]="블록",
        ["m_bag"]="1+1", ["m_dmart"]="한정판", ["m_cute"]="귀여움",   // 12/15 밤 문구 바뀜 (Dododoc). 예전 보냉백 · 오늘만
        ["m_catdoll_q"]="인형 찾기", ["m_longtime_n"]="추억 알림",   // 12/15 처음 생각별 문구 (Dododoc)
        ["m_catbeer_q"]="캔맥주", ["m_catcamp"]="캠핑 고양이", ["m_catsend"]="자랑",   // 12/15 고양이 사진 쪽 새 꼬리 (Dododoc)
        ["m_katalk_memo"]="카톡 확인", ["m_notice_memo"]="학교 공지",   // 12/15 밤 폰 메모 쪽 새 꼬리 (Dododoc)
        ["c_warm"]="화력", ["c_wood"]="도끼질", ["c_family"]="가족여행", ["c_grad"]="졸업",
        ["c_future"]="앞날", ["c_laugh"]="웃음소리", ["c_child"]="어린 날", ["c_asmr"]="모닥불",
        ["c_webtoon"]="제목", ["c_tomorrow"]="내일", ["c_star"]="별자리", ["c_space"]="우주",
        ["c_pop"]="팝송", ["c_insta"]="저장함", ["c_table"]="테이블", ["c_angry"]="지각",
        ["c_speaker"]="스피커", ["c_minsu"]="민수"
    };
    internal static string CampLinkId(int tail)
    {
        foreach (string id in LinkNames.Keys)
            if (tail>=0 && OriginalMediaArtFlow.CampIndex(id)==tail) return id;
        return string.Empty;
    }
    readonly Dictionary<string,int> linkTiles = new();
    bool showingTails;
    readonly Vector2 tileSize;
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
    RenderTexture fallback;
    internal RenderTexture Room => OnWall ? Scenery.Wall : fallback;
    internal bool OnWall => Scenery?.Wall != null;
    internal BranchLandscape Scenery { get; set; }
    Material atmosphere;
    MindSpaceProfile landscape;
    float roomTime;
    bool roomTravel, roomReading;
    float roomExposure;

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
        var satelliteWords=camp ? CampWords : MarketWords;
        var tiles=new List<string>(words);
        tiles.AddRange(satelliteWords);
        foreach(var link in LinkNames)
        {
            if ((link.Key[0]=='c')!=camp) continue;
            linkTiles.Add(link.Key,tiles.Count);
            tiles.Add(link.Value);
        }
        int rows=(tiles.Count+3)/4;
        int width=tile*4, height=h*rows;
        tileSize=new Vector2(.25f,1f/rows);
        var pixels=new byte[width*height];
        font.Cache(string.Concat(tiles));
        for (int i=0;i<tiles.Count;i++)
        {
            int offset=(i%4)*tile+(i/4)*h*width;
            var word=tiles[i];
            font.Typeset(null,word,Vector2.zero,32,116,0,(c,x,y,size)=>
                font.StampGlyph(pixels,offset,width,tile,h,new Rect(-64,-24,128,48),c,x,y,size));
        }
        pixels[pixels.Length-1]=255;
        white=new Vector2((width-.5f)/width,(height-.5f)/height);
        atlas=new Texture2D(width,height,TextureFormat.R8,false,true){wrapMode=TextureWrapMode.Clamp};
        atlas.SetPixelData(pixels,0); atlas.Apply(false,true);
        material=new Material(Resources.Load<Shader>("ThoughtWeave")){hideFlags=HideFlags.DontSave};
        material.mainTexture=atlas;
        mesh=new Mesh{name="생각을 잇는 실",hideFlags=HideFlags.DontSave};
        mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.MarkDynamic();
        material.SetVector("_PageSize",Canvas);
        Surface=new RenderTexture(Mathf.RoundToInt(Canvas.x),Mathf.RoundToInt(Canvas.y),0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear)
            {filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
        Surface.Create();
    }

    internal void Render(float time,UpperProjectionFlowField flow,Vector2 eye,bool inside,int selected,float release,ThoughtFringe.Preview preview,
        MindSpaceProfile profile=default,bool travel=true,bool wallReading=false)
    {
        bool reading=preview.Active!=null;
        if (!inside) connected=false;
        if (showingTails!=reading)
        {
            // Never bridge the preceding bank of words to the new orbit.
            System.Array.Clear(joined,0,joined.Length);
            connected=false;
            next=0;
        }
        if (time<nextDraw && nextDraw-time<.05f && showingTails==reading && roomTravel==travel && roomReading==wallReading && landscape.Valid==profile.Valid &&
            landscape.Family==profile.Family && landscape.Variant==profile.Variant) return;
        showingTails=reading;
        landscape=profile;
        roomTime=time;
        roomTravel=travel;
        roomReading=wallReading;
        roomExposure=wallReading ? 1 : 1-Mathf.SmoothStep(0,1,release*1.6f);
        nextDraw=time+1f/30f;
        vertices.Clear(); uvs.Clear(); colors.Clear(); indices.Clear();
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
        if (reading)
        {
            var tails=preview.Active;
            float returning=preview.ReturnProgress(time);
            float age=time-preview.Since;
            DrawLinks(tails,age,returning);
            Vector2 hub=ThoughtFringe.Hub;
            clearances[0]=new Vector4(hub.x,hub.y,tails.ParentSize.x*.5f,tails.ParentSize.y*.5f);
            for(int i=0;i<tails.Count;i++)
            {
                Rect area=tails.VisibleBounds(i);
                clearances[i+1]=new Vector4(area.center.x,1-area.center.y,area.width*.5f,area.height*.5f);
            }
            // Keep the same hand-drawn path, even in the spaces between
            // captions. No pen stroke participates in the dwell decision.
            DrawTrace(time,Mathf.SmoothStep(0,1,(age-.42f)/.62f)*(1-returning),tails);
            Flush(tails.Count+1,1);
            return;
        }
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
        DrawReadThread(time,release);
        foreach(var e in edges) DrawEdge(e.x,e.y,time,release,1);
        foreach(var e in bridges)
        {
            float echo=Mathf.Max(graph.Memory(e.x)*graph.Signal(e.y),graph.Memory(e.y)*graph.Signal(e.x));
            if (echo>.055f) DrawEdge(e.x,e.y,time,release,Mathf.SmoothStep(0,1,(echo-.055f)*4));
        }
        for(int i=0;i<hubs.Length;i++) DrawNest(i,time,release);
        DrawTrace(time,1,null);
        Flush(hubs.Length,1-release);
    }

    void DrawTrace(float time,float opacity,ThoughtFringe tails)
    {
        if (opacity<=0) return;
        for(int n=0;n<trace.Length;n++)
        {
            int i=(next+n)%trace.Length, j=(i+31)%32;
            float age=time-stamped[i];
            if(n==0 || !joined[i] || age>2.6f) continue;
            float weight=opacity*Mathf.Pow(1-age/2.6f,2);
            Vector2 curl=new(Mathf.Sin(i*.7f+age),Mathf.Cos(i*.44f+age));
            // An afterimage splits towards a nearby thought and loosens as the eye moves on.
            if (tails==null && (i%3)==0)
            {
                int nearest=0;
                for (int h=1;h<hubs.Length;h++)
                    if ((hubs[h]-trace[i]).sqrMagnitude<(hubs[nearest]-trace[i]).sqrMagnitude) nearest=h;
                Vector2 to=hubs[nearest]-trace[i];
                float proximity=Mathf.Clamp01(1-to.magnitude/260f);
                Vector2 direction=new Vector2(-to.y,to.x).normalized;
                Vector2 foot=trace[i]+curl*age*6;
                for(int k=1;k<=12 && proximity>.03f;k++)
                {
                    float u=k/12f, arch=4*u*(1-u);
                    Vector2 tip=trace[i]+to*u+direction*arch*(17*Mathf.Sin(i+time*.56f+u*4)+age*6);
                    Segment(foot,tip,.85f,proximity*weight*(.36f-.21f*u));
                    if(k==8) Dot(tip,1.25f,weight*proximity*.58f);
                    foot=tip;
                }
            }
            Vector2 start=trace[j]+curl*(age*6), tipAt=trace[i]+curl*(age*6.4f);
            if(tails!=null)
            {
                Vector2 side=new Vector2(start.y-tipAt.y,tipAt.x-start.x).normalized;
                Vector2 mid=(start+tipAt)*.5f+side*(1.8f+age*2.4f);
                Segment(start,mid,.82f,.38f*weight);
                Segment(mid,tipAt,.82f,.38f*weight);
            }
            Segment(start,tipAt,tails!=null?1.24f:.85f,(tails!=null?.82f:.48f)*weight);
            Dot(trace[i]+curl*(age*10),1.35f,.62f*weight);
        }
    }

    // This layer has no actors, picking or camera input. Use the same live
    // word envelopes as the links, including the moving tail layout.
    void PaintRoom(int wordCount)
    {
        if (Scenery!=null && Scenery.Present(roomTime,roomTravel,clearances,wordCount,roomExposure,roomReading))
            return;
        if (!landscape.Valid)
        {
            if (fallback) { RenderTexture.active=fallback; GL.Clear(false,true,Color.black); }
            return;
        }
        if (!atmosphere)
        {
            var shader=Resources.Load<Shader>("FlowFinalQuietSpace");
            if (!shader || !shader.isSupported) return;
            atmosphere=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            var format=SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)
                ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32;
            fallback=new RenderTexture(Mathf.RoundToInt(Canvas.x*.80f),Mathf.RoundToInt(Canvas.y*.80f),0,
                format,RenderTextureReadWrite.Linear){
                filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            fallback.Create();
        }
        RenderTexture.active=fallback;
        atmosphere.SetVector("_Realm",new Vector4(landscape.Family,landscape.Variant,
            roomTime*Mathf.Lerp(.31f,.69f,landscape.Pace),landscape.Spread));
        atmosphere.SetVectorArray("_Clearances",clearances);
        atmosphere.SetInt("_WordCount",wordCount);
        if (atmosphere.SetPass(0)) Graphics.DrawProceduralNow(MeshTopology.Triangles,3);
    }

    void Flush(int wordCount,float clearance)
    {
        mesh.Clear();mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,uvs);
        mesh.SetTriangles(indices,0,false);mesh.bounds=new Bounds((Vector3)(Canvas*.5f),new Vector3(3600,2200,10));
        material.SetVectorArray("_Clearances",clearances);
        material.SetInt("_WordCount",wordCount);
        material.SetFloat("_ClearanceWeight",clearance);
        var prior=RenderTexture.active;
        try{
            PaintRoom(wordCount);
            RenderTexture.active=Surface;GL.Clear(false,true,Color.black);
            if(indices.Count>0 && material.SetPass(0)) Graphics.DrawMeshNow(mesh,Matrix4x4.identity);}
        finally{RenderTexture.active=prior;}
    }

    // The old graph and the reading graph share one 30 Hz mesh and one atlas.
    // Stop at the edge of the actual typeset boxes, even as a tail swells.
    void DrawLinks(ThoughtFringe tails,float age,float returning)
    {
        float fade=1-Mathf.SmoothStep(0,1,returning);
        float focus=Mathf.SmoothStep(0,1,tails.FocusProgress);
        for(int row=0;row<tails.Count;row++)
        {
            float arrival=tails.Arrival(row,age);
            if (arrival<=0) continue;
            var (a,b,knot,bend,turn)=tails.Link(row,age);
            Vector2 chord=b-a;
            Vector2 normal=new Vector2(-chord.y,chord.x).normalized;
            bool active=tails.FocusedRow==row;
            float strength=fade*(active ? 1+.64f*focus : 1-.80f*focus);
            float grow=Mathf.SmoothStep(0,1,arrival*1.25f);
            float phase=2.39996f*row;
            float wave=Mathf.Sin(age*.52f+phase);
            float wave2=Mathf.Cos(age*.38f-phase);
            float labelInk=Mathf.SmoothStep(0,1,(arrival-.45f)/.48f)*strength;
            bool label=linkTiles.TryGetValue(tails.LinkId(row),out int tile);
            // A pair of fine filaments and one broken strand. Keep a quiet gap
            // around the small word rather than painting over the strokes.
            for(int strand=0;strand<3;strand++)
            {
                Vector2 prev=a;
                float arc=bend*(turn+(strand-1)*(.33f+.15f*wave));
                float pulse=Mathf.Repeat(age*.32f+phase+strand*.29f,1);
                const int steps=48;
                for(int k=1;k<=steps;k++)
                {
                    float u=k/(float)steps;
                    if(u>grow)break;
                    float taper=Mathf.Sin(u*Mathf.PI);
                    float curl=bend*(.24f+.07f*wave2)*Mathf.Sin(u*6.283f+strand*.87f+phase+age*.4f);
                    Vector2 p=a+chord*u+normal*((arc+curl)*taper);
                    Vector2 d=(p+prev)*.5f-knot;
                    float clearance=label ? Mathf.SmoothStep(0,1,Mathf.Max(Mathf.Abs(d.x)-36,Mathf.Abs(d.y)-12)/9) : 1;
                    float spark=Mathf.Clamp01(1-Mathf.Abs(pulse-u)*14);
                    float ink=strength*clearance*(.68f+.32f*taper);
                    if (strand!=2 || (k+row)%7>=2)
                        Segment(prev,p,strand==1 ? 1.07f : .82f,ink*((strand==1 ? .46f : .21f)+.31f*spark));
                    if (spark>.81f || (k+row*3+strand)%13==0)
                        Dot(p,1.12f+.88f*spark,ink*(.48f+.38f*spark));
                    prev=p;
                }
            }
            Dot(a,1.65f,strength*grow*.74f);
            Dot(b,1.85f,labelInk*.64f);
            if(label)
            {
                Vector2 span=new(77,29);
                Word(knot-span*.5f,span,tile,labelInk*.74f);
            }
        }
    }

    // A reader can sew two unrelated sentences together. Keep the winding of
    // their recent stroke as the thread grows, then let its strands drift apart.
    float recordedThread = -1;
    Vector2 threadBend;
    void DrawReadThread(float time,float release)
    {
        int a=graph.ThreadFrom, b=graph.ThreadTo;
        float age=time-graph.ThreadStarted;
        if (a<0 || b<0 || age>4.2f) return;
        Vector2 start=hubs[a], chord=hubs[b]-start;
        Vector2 normal=new Vector2(-chord.y,chord.x).normalized;
        if (recordedThread != graph.ThreadStarted)
        {
            recordedThread=graph.ThreadStarted;
            float furthest=0;
            for (int i=0;i<trace.Length;i++)
            {
                if (!joined[i] || time-stamped[i]>1.5f) continue;
                float u=Vector2.Dot(trace[i]-start,chord)/Mathf.Max(1,chord.sqrMagnitude);
                if (u<.10f || u>.90f) continue;
                float deviation=Vector2.Dot(trace[i]-start,normal);
                if (Mathf.Abs(deviation)>Mathf.Abs(furthest)) furthest=deviation;
            }
            threadBend=normal*(Mathf.Clamp(furthest,-145,145)+27*Mathf.Sin(a*2.4f+b));
        }
        float front=Mathf.SmoothStep(0,1,age/.76f);
        float ink=(1-Mathf.SmoothStep(0,1,(age-1.35f)/2.85f))*(1-release);
        for (int strand=0;strand<3;strand++)
        {
            Vector2 prev=start;
            for (int k=1;k<=32;k++)
            {
                float u=front*k/32f, arch=4*u*(1-u);
                float phase=u*8.7f+age*1.6f+strand*1.8f;
                Vector2 point=start+chord*u+arch*(threadBend
                    +normal*(strand-1)*(5+age*4)*Mathf.Sin(phase)
                    +Vector2.Lerp(currents[a],currents[b],u)*.34f);
                if (strand==1 || k%5!=0) Segment(prev,point,.98f,ink*(strand==1?.61f:.31f));
                if (k==32 || Mathf.Repeat(u-age*.37f+strand*.23f,1)<.045f)
                    Dot(point,k==32?2.15f:1.45f,ink*.92f);
                prev=point;
            }
        }
    }

    void DrawEdge(int a,int b,float time,float release,float envelope)
    {
        Vector2 start=hubs[a], end=hubs[b], chord=end-start;
        Vector2 normal=new Vector2(-chord.y,chord.x).normalized;
        int id=a*17+b;
        float excited=Mathf.Max(activity[a],activity[b]);
        float cycle=.5f+.5f*Mathf.Sin(time*(.12f+.023f*(id%6))+id);
        float energy=(.05f+.23f*cycle+.43f*excited)*envelope;
        float front=graph.WaveFront(a,b,0,time), echo=graph.WaveFront(a,b,1,time);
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
                float separation=Mathf.Min(Mathf.Abs(front-u),Mathf.Abs(echo-u));
                float leading=Mathf.Clamp01(1-separation*7.4f);
                leading*=leading;
                float bow=arch*(wave*(22+id%73)+spread*weave+leading*(12+strand*3));
                Vector2 pt=start+chord*u+normal*bow+Vector2.Lerp(currents[a],currents[b],u)*arch*.69f;
                float parcel=Mathf.Repeat(u-time*(.09f+.012f*(id%5))+strand*.11f+id*.13f,1);
                float pulse=Mathf.Clamp01(1-Mathf.Abs(parcel-.5f)*15);
                float ink=energy*(strand==0?1:.46f)*(.65f+.35f*wave*wave);
                ink+=leading*envelope*(.64f-.08f*strand);
                // The mid-distance words sit on separate folds of a live connection.
                // A passing pulse pulls the upper fragment across the lower one.
                if(strand==0 && k==14+id%10 && id%3==1)
                {
                    Vector2 foot=pt+normal*(8+11*cycle+leading*12);
                    Vector2 span=new Vector2(64,24)*(.65f+.31f*cycle);
                    Word(foot,span,hubs.Length+(id%2==0?a:b),
                        (.20f+.33f*excited+.32f*leading)*envelope*(1-release));
                    Vector2 shard=foot+normal*(14+9*cycle);
                    Segment(pt,shard,.79f,ink*.68f);
                    Segment(shard,shard+chord.normalized*12,.83f,ink*.78f);
                }
                if(leading>.48f) Dot(pt+normal*leading*strand,1.28f,ink);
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
        // Parallax separates a few fragments of the association from the legible sentence.
        if (i%3==0)
        {
            for(int layer=0;layer<3;layer++)
            {
                float d=.48f+.24f*layer;
                Vector2 basePoint=center+axis*(reach*(1.16f+.47f*layer))
                    +side*(23*Mathf.Sin(i+layer*2.1f+time*.24f))+currents[i]*(.42f*d);
                Vector2 along=axis*(9+layer*8), across=side*(3+2*layer);
                float ink=(.18f+.38f*signal)*d*(1-release);
                Segment(basePoint,basePoint+along,.95f,ink);
                Segment(basePoint+along,basePoint+along+across,.85f,ink*.81f);
                Dot(basePoint-across,1.05f,ink);
                int peer=graph.Neighbour(i);
                Vector2 sz=new Vector2(47,17)*d;
                Vector2 at=basePoint+across+new Vector2(2,1);
                Word(at,sz,layer==1 ? hubs.Length+peer : peer,ink);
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
        Word(label,span,i,(.36f+.35f*signal)*(1-release));
    }

    void Word(Vector2 at,Vector2 size,int tile,float ink)
    {
        if(roomReading)
        {
            // The links span two screens, their labels still have square pixels.
            at.y+=size.y*.25f;
            size.y*=.5f;
        }
        Vector2 uv=Vector2.Scale(new Vector2(tile%4,tile/4),tileSize);
        Quad(at,at+new Vector2(size.x,0),at+size,at+new Vector2(0,size.y),uv,uv+tileSize,ink);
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
        if (fallback) { fallback.Release();Object.Destroy(fallback); }
        if (atmosphere) Object.Destroy(atmosphere);
        Surface.Release(); Object.Destroy(Surface);Object.Destroy(material);Object.Destroy(mesh);Object.Destroy(atlas);
    }
}
}
