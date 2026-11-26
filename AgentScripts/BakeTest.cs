using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public static class BakeTest
{
    public static string Run()
    {
        var cam = GameObject.Find("BakeCamera")?.GetComponent<Camera>();
        var cv = GameObject.Find("BakeCanvas");
        if (cam == null || cv == null) return "no rig";
        var text = cv.GetComponentInChildren<Text>();
        var rt = Resources.FindObjectsOfTypeAll<RenderTexture>().First(r => r.name == "FragmentA");
        string info = $"cam pos {cam.transform.position} enabled {cam.enabled} ortho {cam.orthographicSize} mask {cam.cullingMask} | canvas pos {cv.transform.position} scale {cv.transform.lossyScale} active {cv.activeInHierarchy} | text '{text.text}' size {text.fontSize} best {text.cachedTextGenerator.fontSizeUsedForBestFit} rect {text.rectTransform.rect} color {text.color} verts {text.cachedTextGenerator.vertexCount}";
        text.text = "테스트"; Canvas.ForceUpdateCanvases();
        cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
        info += $" | after verts {text.cachedTextGenerator.vertexCount} best {text.cachedTextGenerator.fontSizeUsedForBestFit}";
        return info;
    }
}
