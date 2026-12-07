using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// The two reading beats and their unattended fallback still belong to the market/camp handoff.
// Positions are metres in the fixed upper camera's frame, +Z away from the visitor.
internal sealed class CampThoughtPuzzle : IDisposable
{
    internal const float Duration = 16f;
    internal const float ArrivalBlend = 1.4f;
    readonly Camera camera;
    readonly Matrix4x4 room;
    readonly Material ink;
    readonly CommandBuffer draw;
    readonly GameObject canvasObject;
    readonly RawImage image;
    RenderTexture plate;
    readonly float started;
    readonly int campWord;
    readonly Cloud landscape, echo, basket, keepsake, selected, associated, neighbour, passing, distant;
    readonly bool[] read = new bool[2];
    readonly Vector2[] readingPoints = new Vector2[2];
    readonly List<Cloud> clouds = new();
    int focus = -1;
    float focusStarted;

    internal struct Grain
    {
        internal Vector3 point;
        internal float radius;
        internal Vector3 destination;
        internal float value;
        internal Grain(Vector3 p, float r, float v)
        {
            point = p; radius = r; value = v; destination = Vector3.zero;
        }
    }

    sealed class Cloud
    {
        internal readonly ComputeBuffer grains;
        internal readonly MaterialPropertyBlock properties = new();
        internal Cloud(List<Grain> points)
        {
            if (points.Count == 0) return;
            grains = new ComputeBuffer(points.Count, 32);
            grains.SetData(points);
            properties.SetBuffer("_Grains",grains);
        }
    }

    internal CampThoughtPuzzle(Camera upper, int layer, MarketLettering lettering, string thought,
        string association, int word, int branch, ThoughtAssociations links, float now)
    {
        camera = upper;
        started = now;
        room = Matrix4x4.TRS(upper.transform.position,upper.transform.rotation,Vector3.one);
        var shader = Resources.Load<Shader>("CampThoughtPuzzle");
        if (!shader || !shader.isSupported)
            throw new InvalidOperationException("The memory particle shader is unavailable.");
        ink = new Material(shader) {hideFlags=HideFlags.DontSave, enableInstancing=true};
        draw = new CommandBuffer {name="Thought sorting volume"};
        canvasObject = new GameObject("생각 정리 공간",typeof(RectTransform),typeof(Canvas));
        canvasObject.layer = layer;
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = upper;
        canvas.targetDisplay = upper.targetDisplay;
        canvas.planeDistance = upper.nearClipPlane+.4f;
        canvas.sortingOrder = 2;
        var surface = new GameObject("입자 지형",typeof(RectTransform),typeof(RawImage));
        surface.layer = layer;
        var rect = (RectTransform)surface.transform;
        rect.SetParent(canvasObject.transform,false);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        image = surface.GetComponent<RawImage>();
        image.raycastTarget = false;
        image.color=Color.clear;
        try
        {
            // The bridge anticipates an existing thought in camp. It never chooses that branch.
            int[] campEcho = { 1,5,0,5,1,3,0,5 };
            campWord = campEcho[branch];
            string next = CampThoughts.Main[campWord].Words;
            int peer = (branch+1)%8;
            float best = -1;
            for (int i=0;i<8;i++)
            {
                if (i==branch) continue;
                float relevance = links==null ? 0 : links.Affinity(word,i)+.23f*links.Memory(i);
                if (relevance>best) { best=relevance; peer=i; }
            }
            string bystander = branch==4 ? lettering.Ambient[3] : "시식 코너";
            string aside = branch==6 ? "계산대" : "사진첩";
            lettering.Cache(thought+association+next+lettering.Main[peer]+bystander+aside);
            var goal = Glyphs(lettering,next,.48f,5.4f);
            var grainArt = new MemoryGrains(4151+word*103);
            landscape = Add(grainArt.Terrain());
            echo = Add(grainArt.Sculpture(word,branch));
            basket = Add(grainArt.Basket());
            keepsake = Add(grainArt.Handset(branch==5));
            selected = Words(lettering,thought,.59f,6.5f,goal,0);
            associated = Words(lettering,Wrap(association),.54f,6.5f,goal,1);
            neighbour = Words(lettering,lettering.Main[peer],.43f,5f,null,2);
            passing = Words(lettering,bystander,.40f,3.6f,null,3);
            distant = Words(lettering,aside,.38f,3.4f,null,4);
        }
        catch { Dispose(); throw; }
    }

    static string Wrap(string text)
    {
        if (text.Contains("\n") || text.Length<13) return text;
        int split=text.LastIndexOf(' ',Mathf.Min(text.Length-1,text.Length/2+2));
        return split>2 ? text.Substring(0,split)+"\n"+text.Substring(split+1) : text;
    }

    static List<Vector3> Glyphs(MarketLettering face,string text,float size,float width)
    {
        var points=new List<Vector3>();
        face.Typeset(points,text,Vector2.zero,size,width);
        return points;
    }

    Cloud Add(List<Grain> points)
    {
        var cloud=new Cloud(points);
        clouds.Add(cloud);
        return cloud;
    }

    Cloud Words(MarketLettering face,string text,float size,float width,List<Vector3> goal,int salt)
    {
        var glyph=Glyphs(face,text,size,width);
        var rng=new System.Random(617+salt);
        // Stratify target samples so both phrases leave a legible sentence at the far bank.
        int count=goal==null ? glyph.Count : Mathf.Max(glyph.Count,(goal.Count+1)/2);
        var grains=new List<Grain>(count);
        for(int i=0;i<count && glyph.Count>0;i++)
        {
            Vector3 p=glyph[(int)((long)i*glyph.Count/count)];
            float n=(float)rng.NextDouble();
            p.z=.022f*(n-.5f)+.015f*Mathf.Sin(p.x*2f);
            var g=new Grain(p,size*(.023f+.009f*n),.65f+.30f*n);
            if(goal!=null && goal.Count!=0)
            {
                int index=(int)((long)i*goal.Count/count)+salt;
                g.destination=goal[index%goal.Count];
            }
            grains.Add(g);
        }
        return Add(grains);
    }

    static float Ramp(float lo,float hi,float t) =>
        Mathf.SmoothStep(0,1,Mathf.InverseLerp(lo,hi,t));

    // Integral of the forward velocity. The last stretch brakes to a drift.
    static float Distance(float t)
    {
        t=Mathf.Max(0,t);
        float lead=Mathf.Min(t,9.5f);
        float first=3.35f*(lead-1.35f*(1-Mathf.Exp(-lead/1.35f)));
        float tail=Mathf.Max(0,t-9.5f);
        return first+8.11f*(1-Mathf.Exp(-tail/2.45f))+.04f*tail;
    }

    internal Vector2 DemoPoint => readingPoints[read[0] ? 1 : 0];
    internal bool IsReady(float now) => now-started>=Duration && read[0] && read[1];

    internal void Update(float now,Vector2 pointer,bool valid)
    {
        float age=now-started;
        Paint(age,1);
        int part=read[0] ? 1 : 0;
        if (read[part] || age<(part==0 ? 1.6f : 5.6f)) return;
        Vector2 d=pointer-readingPoints[part];
        bool hit=valid && Mathf.Abs(d.x)<.13f && Mathf.Abs(d.y)<.075f;
        if(!hit || focus!=part) { focusStarted=now; focus=hit ? part : -1; }
        if ((hit && now-focusStarted>=.72f) || age>=(part==0 ? 8f : 13.5f))
        { read[part]=true; focus=-1; }
    }

    internal void PaintArrival(float age) => Paint(Duration+age,1-Ramp(0,ArrivalBlend,age));

    void Paint(float age,float handoff)
    {
        int width=Mathf.Clamp(camera.pixelWidth,32,2560);
        int height=Mathf.Max(1,Mathf.RoundToInt(width*(float)camera.pixelHeight/Mathf.Max(1,camera.pixelWidth)));
        if(!plate || plate.width!=width || plate.height!=height)
        {
            if(plate){ plate.Release(); UnityEngine.Object.Destroy(plate); }
            plate=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB)
            {name="Thought sorting depth",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            plate.Create();
            image.texture=plate;
        }
        draw.Clear();
        draw.SetRenderTarget(plate);
        draw.ClearRenderTarget(true,true,Color.black);
        image.color=new Color(1,1,1,handoff);
        var view=camera.worldToCameraMatrix;
        var projection=GL.GetGPUProjectionMatrix(camera.projectionMatrix,true);
        float travel=Distance(age);
        float join=Ramp(8.4f,14.3f,age);
        float clear=Ramp(.08f,1.9f,age);
        float finish=Ramp(13.4f,16.8f,age);
        var want=CampThoughts.MainPositions[campWord];
        float alignment=Mathf.Lerp(.54f,1f,Ramp(12.3f,15.8f,age));
        Vector3 goal=camera.ViewportToWorldPoint(new Vector3(Mathf.Lerp(.5f,want.x,alignment),
            Mathf.Lerp(.54f,1-want.y,alignment),13.5f));
        Matrix4x4 landing=Matrix4x4.TRS(goal,camera.transform.rotation,Vector3.one);
        void Show(Cloud cloud,Vector3 pos,Vector3 angles,float opacity,float scatter=0,float morph=0,bool field=false)
        {
            if(cloud?.grains==null || opacity*clear<.001f) return;
            var props=cloud.properties;
            props.SetMatrix("_Frame",room*Matrix4x4.TRS(pos,Quaternion.Euler(angles),Vector3.one));
            props.SetMatrix("_Landing",landing);
            props.SetVector("_Playback",new Vector4(age,Mathf.Clamp01(opacity*clear),scatter,morph));
            props.SetVector("_Lens",new Vector4(plate.height,field ? 1 : 0,0,0));
            props.SetMatrix("_MemoryView",view);
            props.SetMatrix("_MemoryProjection",projection);
            draw.DrawProcedural(Matrix4x4.identity,ink,0,MeshTopology.Triangles,6,cloud.grains.count,props);
        }

        Show(landscape,new Vector3(0,0,-travel),Vector3.zero,.98f-.58f*finish,field:true);
        // A piece of the previous sculpture detaches; its relief turns as it passes the visitor.
        Show(echo,new Vector3(1.65f+.064f*travel,-.63f+.25f*Mathf.Sin(age*.36f),11.6f-.35f*travel),
            new Vector3(-6f,Mathf.Lerp(-16f,27f,Ramp(0,11,age)),4f),1-Ramp(8.1f,12.7f,age),Ramp(5.3f,10.6f,age)*.94f);
        Show(basket,new Vector3(-4.7f,-.91f,24.8f-travel),new Vector3(13,22+age*1.9f,-9),
            Ramp(1.7f,4.2f,age)*(1-Ramp(9.7f,13f,age)));
        Show(keepsake,new Vector3(4.4f,1.45f,34f-travel),new Vector3(-12,-28+age*1.3f,13),
            Ramp(2.4f,5.4f,age)*(1-Ramp(11.4f,14.7f,age)));

        Vector3 parent=new(-2.7f+.45f*join,1.05f+.12f*Mathf.Sin(age*.55f),13.5f-.20f*travel);
        Vector3 story=new(3.9f-1.25f*join,.92f-.52f*join,26.3f-.48f*travel);
        readingPoints[0]=PagePoint(parent);
        readingPoints[1]=PagePoint(story);
        float gather=Ramp(read[0] ? 8.3f : 9.3f,14.65f,age);
        Show(selected,parent,new Vector3(1,-9,2),Ramp(.8f,2.7f,age),0,gather);
        Show(associated,story,new Vector3(-3,12,-2),Ramp(2.6f,5.8f,age),0,Ramp(read[1]?9.6f:10.5f,14.9f,age));
        Show(neighbour,new Vector3(-4.4f,-1.65f,26.7f-.86f*travel),new Vector3(7,-20,4),
            Ramp(1.5f,4.1f,age)*(.84f-.64f*join),Ramp(6.6f,10.6f,age));
        Show(passing,new Vector3(5.8f,-1.3f,21.8f-travel),new Vector3(2,19,-6),
            .64f*(1-Ramp(6.2f,9.2f,age)),Ramp(4.5f,8.1f,age));
        Show(distant,new Vector3(-5.1f,2.4f,43f-travel),new Vector3(4,-14,7),
            .62f*Ramp(2,6,age)*(1-.77f*finish),.25f*join);
        Graphics.ExecuteCommandBuffer(draw);
    }

    Vector2 PagePoint(Vector3 p)
    {
        Vector3 uv=camera.WorldToViewportPoint(room.MultiplyPoint3x4(p));
        return new Vector2(uv.x,1-uv.y);
    }

    public void Dispose()
    {
        foreach(var c in clouds) c.grains?.Release();
        clouds.Clear();
        draw?.Release();
        if(canvasObject){ canvasObject.SetActive(false); UnityEngine.Object.Destroy(canvasObject); }
        if(plate){ plate.Release(); UnityEngine.Object.Destroy(plate); }
        if(ink) UnityEngine.Object.Destroy(ink);
    }
}

