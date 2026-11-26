using ADHD.Flow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// 흐름 프로토타입 씬을 만든다: 메뉴 ADHD > 흐름 프로토타입 씬 만들기 (또는 CLI: unity command script eval "return FlowPrototypeSetup.Build();")
/// 화면: 위 = 생각(upperFraction), 아래 = 1인칭 영상 자리(16:9, 남는 칸은 검게). 실제 전시 해상도가 정해지면 upperFraction만 맞춘다.
public static class FlowPrototypeSetup
{
    const string ScenePath = "Assets/_Project/Scenes/FlowPrototype.unity";
    const float UpperFraction = 0.5f;

    [MenuItem("ADHD/흐름 프로토타입 씬 만들기")]
    static void Menu() => Debug.Log(Build());

    public static string Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera", typeof(Camera));
        camGo.tag = "MainCamera";
        var cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(11, 13, 20, 255);
        cam.orthographic = true;

        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 2160);   // 위 1920×1080 + 아래 1920×1080 (가정)
        scaler.matchWidthOrHeight = 0.5f;

        var upper = UiKit.Rect("Upper_Thoughts", canvasGo.transform, new Vector2(0, 1 - UpperFraction), Vector2.one);
        var lowerBox = UiKit.Rect("Lower_Video", canvasGo.transform, Vector2.zero, new Vector2(1, 1 - UpperFraction));
        var frame = UiKit.Rect("Frame16x9", lowerBox, Vector2.zero, Vector2.one);
        var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 16f / 9f;

        var sys = new GameObject("Flow");
        var gaze = sys.AddComponent<MouseGazeSource>();
        var selector = sys.AddComponent<GazeSelector>();
        var lower = frame.gameObject.AddComponent<LowerScreen>();
        var thoughts = upper.gameObject.AddComponent<ThoughtField>();   // 입자 미디어아트. 글자만 있는 간단한 버전은 ThoughtScreen
        var runner = sys.AddComponent<FlowRunner>();

        Set(gaze, "upperArea", upper);
        Set(selector, "source", gaze);
        Set(lower, "frame", frame);
        Set(thoughts, "area", upper);
        Set(thoughts, "gaze", gaze);
        Set(thoughts, "compute", AssetDatabase.LoadAssetAtPath<ComputeShader>("Assets/_Project/Art/Shaders/ThoughtParticles.compute"));
        Set(thoughts, "particleShader", AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Art/Shaders/ThoughtParticle.shader"));
        Set(thoughts, "inkShader", AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Art/Shaders/InkBackground.shader"));
        Set(thoughts, "fragmentsJson", AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/fragments.json"));
        Set(thoughts, "screenTextJson", AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/screen_text.json"));
        Set(runner, "flowJson", AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/flow.json"));
        Set(runner, "thoughts", thoughts);
        Set(runner, "lower", lower);

        EditorSceneManager.SaveScene(scene, ScenePath);
        return "saved " + ScenePath;
    }

    static void Set(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogError($"{target.GetType().Name}.{field} 없음"); return; }
        if (value == null) Debug.LogError($"{target.GetType().Name}.{field}에 넣을 에셋을 찾지 못함");
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
