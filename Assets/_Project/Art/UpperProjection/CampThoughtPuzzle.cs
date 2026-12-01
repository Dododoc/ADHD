using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// A folded type field between the market sculpture and the first camping thought.
// Coordinates are measured from the upper-left corner, as in CampChapter.
internal sealed class CampThoughtPuzzle : IDisposable
{
    const int Columns = 10, Rows = 6, Count = Columns*Rows;
    const int Width = 1600, Height = 900;
    const float DwellSeconds = .72f, SlideSeconds = .54f;
    internal const float ArrivalSeconds = 3.35f;
    static readonly Rect Full = new(0,0,Width,Height);
    static readonly Rect[] ReadAreas = { new(.015f,.01f,.63f,.315f),new(.34f,.675f,.65f,.312f) };
    static readonly Vector2[] Corners = {new(-1,-1),new(1,-1),new(1,1),new(-1,1)};
    readonly MarketPuzzleField field=new();
    static readonly Vector2[] satellites={new(.285f,.385f),new(.65f,.59f)};
    readonly bool[] read = new bool[2];
    readonly float[] seatedAt = {float.MaxValue,float.MaxValue};
    readonly Material material;
    readonly RenderTexture surface;
    readonly Mesh board;
    readonly string thought, association;
    readonly float started;
    int hole = 25, focus = -1, lastSeated = -1, assembled;
    float focusStarted, lastAttention, settledAt;
    bool branched;
    Vector2 focusScreen, focusPage;

    internal CampThoughtPuzzle(MarketLettering lettering,string thought,string association,float now,int branch,Camera sourceCamera)
    {
        started = lastAttention = now;
        this.thought = thought;
        this.association = association;
        Shader shader=Resources.Load<Shader>("CampThoughtPuzzle");
        if(shader==null || !shader.isSupported) return;
        material=new Material(shader) { hideFlags=HideFlags.DontSave };
        var phrases=lettering.Tails[branch];
        string earlier=phrases[0]==association ? phrases[1] : phrases[0];
        string later=phrases[phrases.Length-1]==association ? phrases[phrases.Length-2] : phrases[phrases.Length-1];
        board=BuildBoard(lettering,PuzzleSculptureImprint.Capture(sourceCamera),earlier,later);
        surface=new RenderTexture(Width,Height,24,RenderTextureFormat.ARGB32)
        {
            name="Market type in movable grains", hideFlags=HideFlags.DontSave,
            wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear
        };
        surface.Create();
    }

    internal Vector2 DemoPoint
    {
        get
        {
            Vector2 center=ReadAreas[read[0] ? 1 : 0].center;
            return field.Project(center);
        }
    }
    internal bool IsReady(float now) => assembled==2 && now>=settledAt+.66f;

    internal void Update(float now,Vector2 pointer,bool valid)
    {
        float t=now-started;
        field.Step(t,-1,pointer,valid);
        if(assembled==2 || t<1.55f || now<settledAt) return;
        int hovered=-1;
        if(field.HasHit)
            for(int i=0;i<read.Length;i++)
                if(!read[i] && ReadAreas[i].Contains(field.Hit)) hovered=i;
        // A fixed eye can briefly look through a moving seam. Continue the same
        // fixation there, while a real exit or a glance at the other thought resets it.
        if(valid && hovered<0 && focus>=0 && Vector2.Distance(pointer,focusScreen)<.042f) hovered=focus;
        if(hovered!=focus)
        {
            focus=hovered; focusStarted=now; branched=false;
            if(focus>=0) { focusScreen=pointer; focusPage=field.Hit; }
        }
        if(focus>=0)
        {
            lastAttention=now;
            if(!branched && now-focusStarted>=.25f)
            {
                field.Associate(focusPage,satellites[focus],t);
                branched=true;
            }
            if(now-focusStarted>=DwellSeconds) MoveThrough(focusPage,focus,now);
        }
        else if(now-lastAttention>=10f)
        {
            int part=read[0] ? 1 : 0;
            MoveThrough(ReadAreas[part].center,part,now);
            lastAttention=now-6.3f;
        }
    }

    static bool FullViewport(Vector2 p) => p.x>=0 && p.x<1 && p.y>=0 && p.y<1;
    static int Cell(Vector2 p) => Mathf.Clamp(Mathf.FloorToInt(p.x*Columns),0,Columns-1)
                                  +Columns*Mathf.Clamp(Mathf.FloorToInt(p.y*Rows),0,Rows-1);
    static Vector2 CellOrigin(int i) => new((i%Columns)/(float)Columns,(i/Columns)/(float)Rows);

    void MoveThrough(Vector2 at,int part,float now)
    {
        int target=Cell(at);
        int steps=Math.Abs(target%Columns-hole%Columns)+Math.Abs(target/Columns-hole/Columns);
        hole=target;
        field.Commit(at,satellites[part],now-started);
        read[part]=true;
        lastSeated=part;
        assembled++;
        settledAt=now+Mathf.Max(0,steps-1)*.095f+SlideSeconds;
        seatedAt[part]=settledAt-started;
        lastAttention=now;
        focus=-1;
    }

    internal void PaintBoard(float now) => Paint(now,-1);
    internal void FollowArrival(float age,Vector2 pointer,bool valid) =>
        field.Step(settledAt+.66f-started+age,age,pointer,valid);
    internal void PaintArrival(float age) => Paint(settledAt+.66f+age,age);
    internal static float ArrivalPrint(float age) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.47f,3.25f,age));

    void Paint(float now,float arrival)
    {
        if(surface==null)
        {
            var style=new GUIStyle(GUI.skin.label) {fontSize=44,alignment=TextAnchor.MiddleCenter,wordWrap=true};
            for(int i=0;i<2;i++)
            {
                Rect r=ReadAreas[i];
                GUI.Label(new Rect(r.x*Width,r.y*Height,r.width*Width,r.height*Height),i==0 ? thought : association,style);
            }
            return;
        }
        field.Bind(material);
        float charge=focus<0 ? 0 : Mathf.Clamp01((now-focusStarted)/DwellSeconds);
        material.SetVector("_Read",new Vector4(seatedAt[0],seatedAt[1],focus,charge));
        material.SetVector("_TimeOnPage",new Vector4(now-started,arrival,lastSeated,assembled));
        RenderTexture old=RenderTexture.active;
        try
        {
            RenderTexture.active=surface;
            GL.Clear(true,true,Color.clear);
            if(material.SetPass(0)) Graphics.DrawMeshNow(board,Matrix4x4.identity,0);
            if(material.SetPass(1)) Graphics.DrawMeshNow(board,Matrix4x4.identity,1);
            if(material.SetPass(2)) Graphics.DrawMeshNow(board,Matrix4x4.identity,2);
        }
        finally { RenderTexture.active=old; }

        GUI.color=Color.white;
        GUI.DrawTexture(Full,surface,ScaleMode.StretchToFill,true);
        GUI.color=Color.white;
    }

    static (string,string) Divide(string phrase)
    {
        var text=phrase.Trim();
        int pos=text.IndexOf('\n');
        if(pos<0)
        {
            int midpoint=text.Length/2, best=int.MaxValue;
            for(int i=1;i<text.Length-1;i++)
                if(text[i]==' ' && Math.Abs(i-midpoint)<best) { best=Math.Abs(i-midpoint); pos=i; }
        }
        return pos>0 ? (text.Substring(0,pos).Trim(),text.Substring(pos+1).Trim()) : (text,"");
    }

    Mesh BuildBoard(MarketLettering lettering,List<Vector2> sculpture,string earlier,string later)
    {
        var vertices=new List<Vector3>();
        var corners=new List<Vector2>();
        var ink=new List<Vector4>();
        var ends=new List<Vector4>();
        var memory=new List<Vector4>();
        var sky=new List<int>();
        var parents=new[]{new List<Vector2>(),new List<Vector2>()};
        var panels=new List<int>();
        var print=new List<int>();
        var random=new System.Random(9413);
        var camp=new List<Vector3>();
        lettering.Cache(earlier+later+thought+association+CampChapter.OpeningThought+"사진첩 진동 시식 코너 계산대");
        lettering.Typeset(camp,CampChapter.OpeningThought,Vector2.zero,CampChapter.OpeningTypeSize,
            CampChapter.OpeningTypeWidth-8);
        sculpture.Sort((a,b)=>(a.x+.19f*a.y).CompareTo(b.x+.19f*b.y));
        float Rand() => (float)random.NextDouble();

        void Face(int v,List<int> indices)
        {
            indices.Add(v); indices.Add(v+1); indices.Add(v+2);
            indices.Add(v); indices.Add(v+2); indices.Add(v+3);
        }
        void Panel(int id,int side)
        {
            int v=vertices.Count;
            for(int k=0;k<4;k++)
            {
                Vector2 c=side<0 ? Corners[k] : Corners[(side+(k==1 || k==2 ? 1 : 0))%4];
                vertices.Add(new Vector3(c.x*.5f,c.y*.5f,side>=0 && k>=2 ? -.027f : 0));
                corners.Add(c);
                ink.Add(new Vector4(id,side,0,0)); ends.Add(Vector4.zero); memory.Add(Vector4.zero);
            }
            Face(v,panels);
        }
        void Quad(Vector2 point,int cell,int kind,float radius,float tone,List<int> indices)
        {
            float seed=Rand();
            Vector3 p=camp.Count>0 ? camp[random.Next(camp.Count)] : Vector3.zero;
            Vector2 end=CampChapter.OpeningCenter+new Vector2(p.x/Width,-p.y/Height);
            float rank=Mathf.Clamp01(.80f*point.x+.16f*point.y+(Rand()-.5f)*.15f);
            Vector2 source=sculpture.Count>0 ? sculpture[Mathf.RoundToInt(rank*(sculpture.Count-1))] :
                new Vector2(.5f+.15f*Mathf.Cos(seed*80),.49f+.09f*Mathf.Sin(seed*109));
            Vector2 parent=point;
            if(kind>=0 && kind<2) parents[kind].Add(point);
            if(kind==3 || kind==4)
            {
                var bank=parents[kind-3];
                if(bank.Count>0) parent=bank[random.Next(bank.Count)];
            }
            int v=vertices.Count;
            foreach(var c in Corners)
            {
                vertices.Add(point); corners.Add(c);
                ink.Add(new Vector4(cell,kind,radius,seed)); ends.Add(new Vector4(end.x,end.y,tone,0));
                memory.Add(new Vector4(source.x,source.y,parent.x,parent.y));
            }
            Face(v,indices);
        }
        for(int i=0;i<Count;i++)
            for(int side=-1;side<4;side++) Panel(i,side);

        // Sample actual Hangul outlines on a jittered screen. Small type uses finer
        // grain, so its counters and letter spacing survive at exhibition distance.
        void SetType(string text,Vector2 center,int width,int height,float em,int kind,float pitch)
        {
            if(string.IsNullOrWhiteSpace(text)) return;
            var mask=new byte[width*height];
            Rect area=new(-width*.5f,-height*.5f,width,height);
            lettering.Typeset(null,text,Vector2.zero,em,width-6,0,
                (c,x,y,size)=>lettering.StampGlyph(mask,0,width,width,height,area,c,x,y,size));
            for(float y=pitch*.5f;y<height;y+=pitch)
            for(float x=pitch*.5f;x<width;x+=pitch)
            {
                float sx=x+(Rand()-.5f)*pitch*.59f, sy=y+(Rand()-.5f)*pitch*.59f;
                int mx=Mathf.Clamp((int)sx,0,width-1), my=Mathf.Clamp((int)sy,0,height-1);
                byte coverage=mask[my*width+mx];
                if(coverage<45) continue;
                Vector2 p=center+new Vector2((sx-width*.5f)/Width,(height*.5f-sy)/Height);
                if(!FullViewport(p)) continue;
                Quad(p,Cell(p),kind,pitch*(.47f+.24f*Rand()),coverage/255f,print);
            }
        }
        var (headline,subhead)=Divide(thought);
        var (recall,ending)=Divide(association);
        SetType(headline,new Vector2(.34f,.123f),935,148,135,0,2.9f);
        SetType(subhead,new Vector2(.34f,.273f),940,133,121,0,2.85f);
        SetType(recall,new Vector2(.64f,.745f),967,132,127,1,2.85f);
        SetType(ending,new Vector2(.64f,.893f),966,130,121,1,2.85f);
        SetType("진동",new Vector2(.815f,.147f),365,110,92,2,3.0f);
        SetType("시식 코너",new Vector2(.82f,.387f),430,92,77,2,2.6f);
        SetType("사진첩",new Vector2(.13f,.57f),328,100,87,2,2.7f);
        SetType("계산대",new Vector2(.14f,.84f),324,111,86,2,2.7f);
        SetType(earlier,satellites[0],645,75,38,3,1.50f);
        SetType(later,satellites[1],665,76,38,4,1.48f);
        // Each strand has ordered samples. The shader sends blue grains along
        // the same cubic as the red thread and the outgoing letter strokes.
        for(int route=0;route<MarketPuzzleField.Routes;route++)
        for(int strand=0;strand<8;strand++)
        for(int j=0;j<240;j++)
            Quad(new Vector2((j+Rand())/240,(strand+.5f)/8),route,strand<6 ? 6 : 7,
                strand==0 ? 1.28f : .80f,1,print);
        Quad(Vector2.zero,0,-3,0,1,sky);
        for(int i=0;i<24000;i++)
            Quad(new Vector2(Rand(),Rand()),i%Count,8,.65f+Rand()*.65f,.88f,sky);
        for(int i=0;i<7000;i++)
        {
            Vector2 p=new(Rand(),Rand());
            Quad(p,Cell(p),9,1.1f+Rand()*1.6f,.9f,print);
        }
        for(int i=0;i<12500;i++) Quad(new Vector2(Rand(),Rand()),i%Count,11,.67f+Rand()*.93f,.86f,print);
        for(int i=0;i<280;i++) Quad(new Vector2(Rand(),Rand()),i%Count,10,1+Rand()*2,.75f,print);
        var mesh=new Mesh {name="Movable type and paper grain",indexFormat=IndexFormat.UInt32,hideFlags=HideFlags.DontSave};
        mesh.SetVertices(vertices); mesh.SetUVs(0,corners); mesh.SetUVs(1,ink); mesh.SetUVs(2,ends);
        mesh.SetUVs(3,memory);
        mesh.subMeshCount=3;
        mesh.SetTriangles(sky,0,false);
        mesh.SetTriangles(panels,1,false);
        mesh.SetTriangles(print,2,false);
        mesh.bounds=new Bounds(Vector3.zero,Vector3.one*10);
        mesh.UploadMeshData(true);
        return mesh;
    }

    internal static void PlaceCanvas(Camera camera)
    {
        Rect view=camera.pixelRect;
        GUI.matrix=Matrix4x4.TRS(new Vector3(view.x,Screen.height-view.yMax,0),
            Quaternion.identity,new Vector3(view.width/Width,view.height/Height,1));
    }

    public void Dispose()
    {
        if(surface!=null) {surface.Release();Object.Destroy(surface);}
        if(board!=null) Object.Destroy(board);
        if(material!=null) Object.Destroy(material);
    }
}
