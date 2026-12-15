// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// The two reading beats and their unattended fallback still belong to the market/camp handoff.
// Positions are metres in the fixed upper camera's frame, +Z away from the visitor.
internal sealed class CampThoughtPuzzle : IDisposable
{
    internal const float Duration = 28f;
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
    readonly Cloud landscape, echo, uncuedArrival;
    readonly List<Encounter> encounters = new();
    // Separate passing shelves from the two slow exhibits that can be read at eye level.
    static readonly Vector2[] PassingPlaces = {
        new(-2.15f,-2.15f),new(2.55f,2.13f),new(-5.45f,2.23f),new(5.75f,-1.98f)
    };

    sealed class Encounter
    {
        internal Cloud form, letters;
        internal float seed, crossing, attention;
    }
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

    internal CampThoughtPuzzle(Camera upper, int layer, MarketLettering lettering, int word,
        int branch, MarketMemory[] memories, float now)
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
            // A visit is frozen on entry. Only fixations from this visit become floating exhibits.
            // Hold the two most-read exhibits within reading distance; let the others fly past.
            var ranked = memories.Where(memory => !string.IsNullOrWhiteSpace(memory.Text))
                .OrderByDescending(memory => memory.Attention).ToList();
            lettering.Cache(next + string.Concat(ranked.ConvertAll(memory => memory.Text)));
            var goal = Glyphs(lettering,next,.48f,5.4f);
            var grainArt = new MemoryGrains(4151+word*103);
            landscape = Add(grainArt.Terrain());
            echo = Add(grainArt.Sculpture(word,branch));
            var forms = new Dictionary<MarketMemoryKind,Cloud>();
            for (int i=0; i<ranked.Count; i++)
            {
                var memory=ranked[i];
                var kind=MemoryKeepsakes.FormKind(memory);
                if (!forms.TryGetValue(kind,out var form))
                {
                    form=Add(MemoryKeepsakes.Create(kind));
                    forms.Add(kind,form);
                }
                var letters=Words(lettering,Wrap(memory.Text),i<2 ? .55f : .45f,
                    i<2 ? 5.6f : 4.7f,i<2 ? goal : null,i);
                float along=ranked.Count<=3 ? .48f : (i-2f)/(ranked.Count-3f);
                encounters.Add(new Encounter {
                    form=form, letters=letters, seed=.83f+2.4f*i+.19f*(int)memory.Kind,
                    crossing=Distance(Mathf.Lerp(4.4f,21.6f,along)),
                    attention=Mathf.Clamp01(memory.Attention/3f)
                });
            }
            if (encounters.Count==0)
                uncuedArrival=Words(lettering,next,.48f,5.4f,goal,0);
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
        int count=goal==null ? glyph.Count : Mathf.Max(glyph.Count,goal.Count);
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
        const float brakeAt=22.2f, topSpeed=8.7f;
        float run=Mathf.Min(t,brakeAt);
        float cruise=topSpeed*(run-1.10f*(1-Mathf.Exp(-run/1.10f)));
        // Two slight surges on the long flight, retaining a continuous velocity at the brake.
        const float swell=.55f;
        cruise+=swell*(1-Mathf.Cos(run*.57f))/.57f;
        float tail=Mathf.Max(0,t-brakeAt);
        float entrySpeed=topSpeed+swell*Mathf.Sin(brakeAt*.57f);
        return cruise+(entrySpeed-.14f)*2.05f*(1-Mathf.Exp(-tail/2.05f))+.14f*tail;
    }

    internal Vector2 DemoPoint => encounters.Count==0 ? new Vector2(.5f,.5f)
        : readingPoints[read[0] && encounters.Count>1 ? 1 : 0];
    internal bool IsReady(float now) => now-started>=Duration;

    internal void Update(float now,Vector2 pointer,bool valid)
    {
        float age=now-started;
        Paint(age,1);
        int part=read[0] ? 1 : 0;
        if(part>=encounters.Count || read[part] || age<(part==0 ? 1.8f : 3.0f)) return;
        Vector2 d=pointer-readingPoints[part];
        bool hit=valid && Mathf.Abs(d.x)<.12f && Mathf.Abs(d.y)<.075f;
        if(!hit || focus!=part) { focusStarted=now; focus=hit ? part : -1; }
        if ((hit && now-focusStarted>=.72f) || age>=(part==0 ? 11f : 17f))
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
        float speed=(Distance(age+.025f)-travel)/.025f;
        float clear=Ramp(0,1.45f,age);
        float finish=Ramp(23.2f,28.9f,age);
        var want=CampThoughts.MainPositions[campWord];
        float alignment=Mathf.Lerp(.54f,1f,Ramp(22.2f,27.8f,age));
        Vector3 goal=camera.ViewportToWorldPoint(new Vector3(Mathf.Lerp(.5f,want.x,alignment),
            Mathf.Lerp(.54f,1-want.y,alignment),13.5f));
        Matrix4x4 landing=Matrix4x4.TRS(goal,camera.transform.rotation,Vector3.one);
        void Show(Cloud cloud,Vector3 pos,Vector3 angles,float opacity,float scatter=0,float morph=0,float role=0,float scale=1)
        {
            if(cloud?.grains==null || opacity*clear<.001f) return;
            var props=cloud.properties;
            props.SetMatrix("_Frame",room*Matrix4x4.TRS(pos,Quaternion.Euler(angles),Vector3.one*scale));
            props.SetMatrix("_Landing",landing);
            props.SetVector("_Playback",new Vector4(age,Mathf.Clamp01(opacity*clear),scatter,morph));
            props.SetVector("_Lens",new Vector4(plate.height,role,travel,speed));
            props.SetMatrix("_MemoryView",view);
            props.SetMatrix("_MemoryProjection",projection);
            draw.DrawProcedural(Matrix4x4.identity,ink,0,MeshTopology.Triangles,6,cloud.grains.count,props);
        }

        float roll=travel*.105f+2.8f*Mathf.Sin(travel*.025f);
        Show(landscape,new Vector3(0,0,-travel),new Vector3(0,0,roll),1-.58f*finish,role:1);
        // Only the previous sculpture lingers at the entrance, as it comes apart.
        Show(echo,new Vector3(1.50f+travel*.11f,-.62f,12.5f-.52f*travel),
            new Vector3(-5,age*8-18,-5+roll),.83f*(1-Ramp(1.35f,3.9f,age)),Ramp(.35f,3.2f,age),role:-1);

        for (int i=0;i<encounters.Count;i++)
        {
            var memory=encounters[i];
            bool held=i<2;
            float side=(i%2==0) ? -1 : 1;
            float phase=memory.seed;
            float z=held
                ? Mathf.Lerp(22.0f+3.8f*i,12.0f+1.4f*i,Ramp(.65f,23f,age))
                : 15.7f+(memory.crossing-travel)*.57f;
            if(z<.55f || z>92) continue;

            // Neighboring objects are carried by the same circulating current. Their own
            // buoyancy and slow tumble are independent, and their labels stay easy to read.
            Vector2 lane=held ? new Vector2(side*4.65f,side*.83f-.48f) :
                PassingPlaces[(i-2)%PassingPlaces.Length];
            float x=lane.x+.47f*Mathf.Sin(.28f*age+phase);
            float y=lane.y+.53f*Mathf.Sin(.37f*age+phase);
            float orbit=.22f*Mathf.Sin(travel*.019f+phase)+.095f*Mathf.Sin(.43f*age+phase);
            Vector3 centre=new(x*Mathf.Cos(orbit)-y*Mathf.Sin(orbit),
                y*Mathf.Cos(orbit)+x*Mathf.Sin(orbit), z+.40f*Mathf.Sin(.34f*age+phase));
            if (!held)
            {
                // Carry near memories past the edge before their letters fill the centre.
                float pass=1f-Ramp(4.0f,13.0f,z);
                centre.x+=Mathf.Sign(lane.x)*5.8f*pass;
                centre.y+=Mathf.Sign(lane.y)*1.5f*pass;
            }
            var tilt=new Vector3(7*Mathf.Sin(.61f*age+phase),19*Mathf.Sin(.42f*age+phase),
                8*Mathf.Sin(.49f*age+phase)+side*4);
            float appear=Ramp(held ? .25f+1.15f*i : .7f,held ? 2.6f+1.15f*i : 3.1f,age);
            float leave=held ? Ramp(20.5f+memory.attention,25.5f+memory.attention,age) : Ramp(21.8f,26f,age);
            var objectOrigin=centre;
            objectOrigin.x+=side*.045f*(held ? Mathf.Max(0,travel-Distance(19f)) : 0);
            objectOrigin.z-=leave*(held ? 7f : 1f);
            Show(memory.form,objectOrigin,tilt,appear*(1-leave),.68f*leave,role:-1,scale:held ? 1.06f : 1.18f);
            bool below=!held && lane.y>0;
            Vector3 caption=centre+new Vector3(.16f*Mathf.Sin(.54f*age+phase),
                below ? -1.87f : 2.08f,-.36f);
            var letteringAngle=new Vector3(2*Mathf.Sin(phase+age*.28f),
                side*8f+3*Mathf.Sin(age*.25f+phase),side*3f+2.4f*Mathf.Sin(.48f*age+phase));
            if(held)
            {
                readingPoints[i]=PagePoint(caption);
                float gather=Ramp(20.5f+i*.47f+(read[i] ? 0 : .7f),26.4f+i*.35f,age);
                Show(memory.letters,caption,letteringAngle,appear,0,gather);
            }
            else Show(memory.letters,caption,letteringAngle,appear*(1-leave)*.94f*Ramp(5f,10f,z),.72f*leave);
        }
        if(uncuedArrival!=null)
            Show(uncuedArrival,Vector3.zero,Vector3.zero,Ramp(23.8f,27.2f,age),morph:1);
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
}
