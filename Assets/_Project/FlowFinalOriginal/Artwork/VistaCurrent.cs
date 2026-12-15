namespace FlowFinalOriginal
{
using System;
using UnityEngine;
using UnityEngine.Rendering;

// A small velocity grid shared by particles at different depths of one vista.
// No feedback from the render path enters the calibrated gaze signal.
internal sealed class VistaCurrent : IDisposable
{
    const int Width=112, Height=96;
    static readonly int Source=Shader.PropertyToID("_Source"), Target=Shader.PropertyToID("_Target");
    readonly ComputeShader solver;
    readonly RenderTexture a,b;
    readonly int carry, divergence, relax, project;
    Vector2 last;
    float stamp=-1;
    bool awake;

    internal VistaCurrent()
    {
        if(!SystemInfo.supportsComputeShaders ||
            !SystemInfo.SupportsRandomWriteOnRenderTextureFormat(RenderTextureFormat.ARGBHalf)) return;
        solver=Resources.Load<ComputeShader>("FlowFinalCurrent");
        if(!solver) return;
        carry=solver.FindKernel("Carry");
        divergence=solver.FindKernel("Divergence");
        relax=solver.FindKernel("Relax");
        project=solver.FindKernel("Project");
        a=Grid(); b=Grid();
    }

    static RenderTexture Grid()
    {
        var rt=new RenderTexture(Width,Height,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear)
        {
            hideFlags=HideFlags.HideAndDontSave, name="Vista · drift",
            filterMode=FilterMode.Bilinear, wrapMode=TextureWrapMode.Clamp, enableRandomWrite=true
        };
        rt.Create();
        return rt;
    }

    void Run(CommandBuffer cmd,int kernel,RenderTexture read,RenderTexture write)
    {
        cmd.SetComputeTextureParam(solver,kernel,Source,read);
        cmd.SetComputeTextureParam(solver,kernel,Target,write);
        cmd.DispatchCompute(solver,kernel,Width/8,Height/8,1);
    }

    internal void Step(CommandBuffer cmd,MaterialPropertyBlock block,float t,Vector2 aim,float presence)
    {
        if(!solver || !a.IsCreated() || !b.IsCreated())
        {
            block.SetFloat("_CurrentOn",0);
            return;
        }
        bool reset=stamp<0 || t<stamp || t-stamp>.45f;
        if(reset || t>stamp)
        {
            float dt=reset ? .0167f : Mathf.Min(.05f,t-stamp);
            Vector2 sweep=reset || !awake ? Vector2.zero :
                Vector2.ClampMagnitude((aim-last)/Mathf.Max(.004f,dt),1.55f);
            cmd.SetComputeVectorParam(solver,"_Step",new Vector4(1f/Width,1f/Height,dt,t));
            cmd.SetComputeVectorParam(solver,"_Wake",new Vector4(aim.x,aim.y,sweep.x,sweep.y));
            cmd.SetComputeFloatParam(solver,"_Signal",reset ? -1 : presence);
            Run(cmd,carry,a,b);
            Run(cmd,divergence,b,a);
            // Seven Jacobi iterations, warm starting each frame with the last pressure.
            for(int i=0;i<3;i++) { Run(cmd,relax,a,b); Run(cmd,relax,b,a); }
            Run(cmd,relax,a,b);
            Run(cmd,project,b,a);
            awake=presence>.2f;
            stamp=t;
            last=aim;
        }
        block.SetTexture("_VistaVelocity",a);
        block.SetFloat("_CurrentOn",1);
    }

    public void Dispose()
    {
        if(a) UnityEngine.Object.Destroy(a);
        if(b) UnityEngine.Object.Destroy(b);
    }
}
}
