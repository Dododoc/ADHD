using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Sample the finished pose from the upper camera alone. This preserves the selected
// model, its current rotation, secondary motion and the visitor's deformation.
internal static class PuzzleSculptureImprint
{
    internal static List<Vector2> Capture(Camera camera)
    {
        const int width=480,height=270;
        var cloud=new List<Vector2>(12000);
        if(!camera) return cloud;
        var frame=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
        Rect viewport=camera.rect;
        var original=camera.targetTexture;
        var active=RenderTexture.active;
        var readback=new Texture2D(width,height,TextureFormat.RGBA32,false);
        try
        {
            camera.rect=new Rect(0,0,1,1);
            var request=new RenderPipeline.StandardRequest { destination=frame };
            if(RenderPipeline.SupportsRenderRequest(camera,request)) RenderPipeline.SubmitRenderRequest(camera,request);
            else if(GraphicsSettings.currentRenderPipeline==null){ camera.targetTexture=frame;camera.Render(); }
            else return cloud;
            RenderTexture.active=frame;
            readback.ReadPixels(new Rect(0,0,width,height),0,0,false);
            var pixels=readback.GetRawTextureData<Color32>();
            var random=new System.Random(512);
            for(int y=0;y<height;y++)
            for(int x=0;x<width;x++)
            {
                int value=pixels[x+width*y].g;
                if(value<9) continue;
                // Bright grains supply more carriers. Subpixel offsets prevent
                // a downsampled camera grid from being visible as the ink lifts.
                int n=1+value/34;
                for(int k=0;k<n;k++)
                    cloud.Add(new Vector2((x+(float)random.NextDouble())/width,1-(y+(float)random.NextDouble())/height));
            }
        }
        catch(System.Exception e) when(e is UnityException || e is System.InvalidOperationException)
        {
            Debug.LogWarning("Upper projection could not sample the sculpture camera: "+e.Message,camera);
        }
        finally
        {
            camera.targetTexture=original; camera.rect=viewport;
            RenderTexture.active=active; RenderTexture.ReleaseTemporary(frame);
            Object.Destroy(readback);
        }
        return cloud;
    }
}
