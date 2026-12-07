using UnityEngine;
using UnityEngine.Rendering;

// Only the upper artwork camera receives the rising wave.
internal sealed class ChoiceWave
{
    private const float CrestSettles = 11.63f;
    private const float End = 20.5f;
    Material ink;

    internal void Paint(Camera camera,float seconds,float exit=0,bool overThoughts=false)
    {
        if(seconds<=0 || !camera) return;
        if(!ink)
        {
            var shader=Resources.Load<Shader>("ChoiceWave");
            var frames=Resources.Load<Texture2D>("ChoiceWaveFibres");
            if(!shader || !shader.isSupported || !frames) return;
            ink=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            ink.SetTexture("_Fibres",frames);
        }
        Rect upper=camera.pixelRect;
        ink.SetVector("_ViewSize",new Vector4(upper.width,upper.height,0,0));
        ink.SetFloat("_Seconds",seconds);
        ink.SetFloat("_Read",Mathf.InverseLerp(CrestSettles,End,seconds));
        ink.SetFloat("_Exit",Mathf.Clamp01(exit));
        // Screen blending leaves white type and thread highlights intact; black contributes no ink.
        ink.SetInt("_DstBlend",(int)(overThoughts ? BlendMode.OneMinusSrcColor : BlendMode.OneMinusSrcAlpha));
        // IMGUI uses a top-left origin; camera.pixelRect uses bottom-left.
        Rect area=new(upper.x,Screen.height-upper.yMax,upper.width,upper.height);
        Matrix4x4 previous=GUI.matrix;
        GUI.matrix=Matrix4x4.identity;
        try { Graphics.DrawTexture(area,Texture2D.whiteTexture,ink); }
        finally { GUI.matrix=previous; }
    }

    internal void Release()
    {
        if(ink) Object.Destroy(ink);
        ink=null;
    }
}
