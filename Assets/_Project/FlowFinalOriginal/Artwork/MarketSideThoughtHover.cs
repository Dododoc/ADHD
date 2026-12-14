namespace FlowFinalOriginal
{
using UnityEngine;
using UnityEngine.Rendering;

// Purely visual. No branch, selection timer or result is sent from this component.
[RequireComponent(typeof(MeshRenderer))]
public sealed class MarketSideThoughtHover : MonoBehaviour
{
    const int CloudSize=8192, Memories=5;
    static readonly int Hover=Shader.PropertyToID("_MarketHoverCue");
    static readonly int Box=Shader.PropertyToID("_SideMemoryBox");
    static readonly int Light=Shader.PropertyToID("_SideMemory");
    readonly Vector4[] words=new Vector4[14];
    MeshRenderer projection;
    MaterialPropertyBlock properties;
    UpperProjectionParticles artwork;
    Material grains;
    ComputeBuffer points;
    RenderTexture layer;
    CommandBuffer draw;
    int cue=-1;
    float age, open, away;
    Vector4 box;

    void OnEnable()
    {
        artwork=GetComponent<UpperProjectionParticles>();
        projection=GetComponent<MeshRenderer>();
        properties=new MaterialPropertyBlock();
        if (!SystemInfo.supportsComputeShaders) return;
        var shader=Resources.Load<Shader>("FlowFinalSideMemories");
        var packed=Resources.Load<TextAsset>("FlowFinalSideMemories");
        if (!shader || !shader.isSupported || !packed || packed.dataSize!=Memories*CloudSize*16) return;
        points=new ComputeBuffer(CloudSize*Memories,16);
        points.SetData(packed.GetData<Vector4>());
        grains=new Material(shader){ hideFlags=HideFlags.DontSave };
        grains.SetBuffer("_Points",points);
        draw=new CommandBuffer {name="Market side memories"};
        layer=new RenderTexture(384,384,0,RenderTextureFormat.R8,RenderTextureReadWrite.Linear)
        {
            wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear,
            hideFlags=HideFlags.DontSave, name="Side memory grains"
        };
        layer.Create();
    }

    // Rank free gaps just once per new thought. Follow its drift without
    // jumping between pockets of space. The shader protects every moving label.
    internal static Vector4 Place(int index,Vector4[] bounds,Vector4 page)
    {
        Vector2 origin=bounds[index+8];
        Vector4 best=default;
        float score=float.MaxValue;
        for(int scale=0;scale<3;scale++)
        {
            float size=2.55f-.35f*scale;
            float radius=size*.5f;
            if(page.z-page.x<size || page.w-page.y<size)continue;
            for(int y=-6;y<=6;y++)
            for(int x=-9;x<=9;x++)
            {
                Vector2 center=new Vector2(Mathf.Clamp(origin.x+x*.49f,page.x+radius,page.z-radius),
                    Mathf.Clamp(origin.y+y*.49f,page.y+radius,page.w-radius));
                float cost=(center-origin).sqrMagnitude*.22f+.87f*scale;
                if(cost>=score)continue;
                foreach(Vector4 line in bounds)
                {
                    float dx=Mathf.Max(0,Mathf.Abs(center.x-line.x)-line.z-.16f);
                    float dy=Mathf.Max(0,Mathf.Abs(center.y-line.y)-line.w-.16f);
                    float overlap=Mathf.Max(0,radius*.91f-Mathf.Sqrt(dx*dx+dy*dy));
                    cost+=26*overlap*overlap;
                }
                if(cost<score)
                {
                    score=cost;
                    best=new Vector4(center.x,center.y,size,1);
                }
            }
        }
        return best;
    }

    Vector2 offset;
    void LateUpdate()
    {
        int hit=artwork && artwork.isActiveAndEnabled ? artwork.HoveredMarketCaption() : -1;
        if(hit<0 && cue<0)return;
        float dt=Mathf.Min(Time.unscaledDeltaTime,.075f);
        if(!artwork || !artwork.isActiveAndEnabled || !artwork.CanShowMarketMemory)
        {
            ClearCue();
            return;
        }
        Vector4 frame=artwork.MemoryLayout(words);
        if(cue<0 && hit>=0)
        {
            cue=hit;
            box=Place(cue,words,frame);
            offset=(Vector2)box-(Vector2)words[8+cue];
            age=open=away=0;
        }
        age+=dt;
        away=hit==cue ? 0 : away+dt;
        bool here=hit==cue || (hit<0 && away<.13f);
        open=Mathf.MoveTowards(open,here ? 1 : 0,dt/(here ? .72f : hit<0 ? .48f : .19f));
        if(open<=0){ ClearCue(); return; }

        float strength=Mathf.SmoothStep(0,1,open);
        projection.GetPropertyBlock(properties);
        properties.SetVector(Hover,new Vector4(cue,age,strength,0));
        if(grains && box.z>0)
        {
            Vector2 target=(Vector2)words[8+cue]+offset;
            float r=box.z*.5f;
            box.x=Mathf.Clamp(target.x,frame.x+r,frame.z-r);
            box.y=Mathf.Clamp(target.y,frame.y+r,frame.w-r);
            box.w=strength;
            grains.SetVector("_Box",box);
            grains.SetVector("_Life",new Vector4(age,open,cue,CloudSize));
            grains.SetVectorArray("_Words",words);
            draw.Clear();
            draw.SetRenderTarget(layer);
            draw.ClearRenderTarget(false,true,Color.black);
            draw.DrawProcedural(Matrix4x4.identity,grains,0,MeshTopology.Triangles,6*CloudSize);
            Graphics.ExecuteCommandBuffer(draw);
            properties.SetTexture(Light,layer);
            properties.SetVector(Box,box);
        }
        projection.SetPropertyBlock(properties);
    }

    void ClearCue()
    {
        cue=-1;
        if(!projection || properties==null)return;
        projection.GetPropertyBlock(properties);
        properties.SetVector(Hover,Vector4.zero);
        properties.SetVector(Box,Vector4.zero);
        properties.SetTexture(Light,Texture2D.blackTexture);
        projection.SetPropertyBlock(properties);
    }

    void OnDisable()
    {
        ClearCue();
        draw?.Release(); draw=null;
        points?.Release(); points=null;
        if(layer){ layer.Release(); Destroy(layer); }
        if(grains)Destroy(grains);
    }
}
}
