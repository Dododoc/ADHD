using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ExhibitionCalibrationEditor
{
    public const string ScenePath = "Assets/_Project/Scenes/ExhibitionCalibration.unity";
    const string PreviousStartKey = "ParticlePrelude.PreviousPlayStart";

    const string Artwork = "Assets/_Project/Scenes/FlowFinal.unity";
    const string Development = "Assets/_Project/Scenes/EyeTrackingDevelopment.unity";
    const string DevelopmentPrelude = "Assets/_Project/Scenes/EyeTrackingCalibration.unity";

    [MenuItem("FlowFinal/통합 작품 씬 열기", false, 1)]
    public static void OpenOriginal() => OpenScene(Artwork);

    [MenuItem("FlowFinal/처음부터 전체 재생", false, 2)]
    public static void PlayOriginal() => PlayCalibration(true);

    [MenuItem("Eye Tracking Development/개발 씬 열기", false, 1)]
    public static void OpenDevelopment() => OpenScene(Development);

    [MenuItem("Eye Tracking Development/개발판 전체 재생", false, 2)]
    public static void PlayDevelopment() => PlayDevelopment(true);

    [MenuItem("FlowFinal/통합 작품 씬 열기", true)]
    [MenuItem("FlowFinal/처음부터 전체 재생", true)]
    [MenuItem("Eye Tracking Development/개발 씬 열기", true)]
    [MenuItem("Eye Tracking Development/개발판 전체 재생", true)]
    static bool Ready() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

    static void OpenScene(string path)
    {
        if (!Ready() || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(path);
    }

    [MenuItem("Exhibition/입자 프롤로그 미리보기")]
    public static void PlayCalibration() => PlayCalibration(true);
    public static void PlayCalibration(bool useExhibitionResolution) => Play(ScenePath, useExhibitionResolution);
    public static void PlayDevelopment(bool useExhibitionResolution) => Play(DevelopmentPrelude, useExhibitionResolution);

    static void Play(string path, bool useExhibitionResolution)
    {
        if (!Ready()) return;
        var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        if (!scene) throw new InvalidOperationException("프롤로그 씬을 찾을 수 없습니다.");
        if (useExhibitionResolution) SelectForScene(path);
        var previous = EditorSceneManager.playModeStartScene;
        string previousGuid = previous ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(previous)) : "";
        SessionState.SetString(PreviousStartKey, previousGuid);
        EditorSceneManager.playModeStartScene = scene;
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void WatchPreview()
    {
        if (!Application.isBatchMode)
        {
            EditorSceneManager.sceneOpened += (scene, mode) =>
            {
                if (mode == OpenSceneMode.Single && Ready()) SelectForScene(scene.path);
            };
            EditorApplication.delayCall += () =>
            {
                if (Ready()) SelectForScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
            };
        }
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode && state != PlayModeStateChange.EnteredEditMode) return;
            string previous = SessionState.GetString(PreviousStartKey, "-");
            if (previous == "-") return;
            SessionState.EraseString(PreviousStartKey);
            EditorSceneManager.playModeStartScene = previous.Length == 0 ? null :
                AssetDatabase.LoadAssetAtPath<SceneAsset>(AssetDatabase.GUIDToAssetPath(previous));
        };
    }

    static void SelectForScene(string path)
    {
        if (path == Artwork || path == ScenePath) SelectExhibitionResolution();
        else if (path == Development || path == DevelopmentPrelude) SelectDevelopmentResolution();
    }

    [MenuItem("FlowFinal/프로젝터 화면 2496×2160", false, 3)]
    [MenuItem("Exhibition/Game 뷰를 2496×2160으로 맞추기")]
    public static void SelectExhibitionResolution() => SelectSize(ADHD.Output.ExhibitionOutput.WallWidth, "FlowFinal");

    [MenuItem("Eye Tracking Development/개발 화면 1920×2160", false, 3)]
    public static void SelectDevelopmentResolution() => SelectSize(1920, "Eye Tracking");

    static void SelectSize(int pixels, string label)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var assembly = typeof(EditorWindow).Assembly;
        Type sizesType = assembly.GetType("UnityEditor.GameViewSizes", true);
        Type groupType = assembly.GetType("UnityEditor.GameViewSizeGroupType", true);
        Type sizeType = assembly.GetType("UnityEditor.GameViewSize", true);
        Type kindType = assembly.GetType("UnityEditor.GameViewSizeType", true);
        object sizes = sizesType.BaseType.GetProperty("instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(null);
        object group = sizesType.GetMethod("GetGroup", flags).Invoke(sizes, new[] { Enum.Parse(groupType, "Standalone") });
        var groupClass = group.GetType();
        var get = groupClass.GetMethod("GetGameViewSize", flags);
        var count = groupClass.GetMethod("GetTotalCount", flags);
        var width = sizeType.GetProperty("width", flags);
        var height = sizeType.GetProperty("height", flags);
        var kind = sizeType.GetProperty("sizeType", flags);
        object fixedKind = Enum.Parse(kindType, "FixedResolution");
        int index = 0, total = (int)count.Invoke(group, null);
        for (; index < total; index++)
        {
            object preset = get.Invoke(group, new object[] { index });
            if (Equals(kind.GetValue(preset), fixedKind) && (int)width.GetValue(preset) == pixels && (int)height.GetValue(preset) == ADHD.Output.ExhibitionOutput.WallHeight) break;
        }
        if (index == total)
        {
            object preset = Activator.CreateInstance(sizeType, flags, null,
                new object[] { fixedKind, pixels, ADHD.Output.ExhibitionOutput.WallHeight, label }, null);
            groupClass.GetMethod("AddCustomSize", flags).Invoke(group, new[] { preset });
        }
        Type viewType = assembly.GetType("UnityEditor.GameView", true);
        var view = EditorWindow.GetWindow(viewType);
        viewType.GetMethod("SizeSelectionCallback", flags).Invoke(view, new object[] { index, null });
        view.Repaint();
    }
}
