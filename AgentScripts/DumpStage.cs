// 위 화면 무대(ThoughtStageRT)를 원래 해상도 PNG로 저장. 사용: unity command script run --file AgentScripts/DumpStage.cs --entry DumpStage.Save --args '["Screenshots/a.png"]'
using System.IO;
using System.Linq;
using UnityEngine;

public static class DumpStage
{
    public static string Save(string path) => SaveNamed("ThoughtStageRT", path);

    public static string Log()
    {
        var r = Object.FindFirstObjectByType<ADHD.Flow.FlowRunner>();
        return r == null ? "no runner" : string.Join(" | ", r.Log) + " | t=" + Time.time.ToString("0.0");
    }

    public static string SaveNamed(string name, string path)
    {
        var rt = Resources.FindObjectsOfTypeAll<RenderTexture>().FirstOrDefault(r => r.name == name);
        if (rt == null) return "no stage";
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        RenderTexture.active = prev;
        string full = Path.Combine(Directory.GetParent(Application.dataPath).FullName, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full));
        File.WriteAllBytes(full, tex.EncodeToPNG());
        Object.Destroy(tex);
        return full;
    }
}
