using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ExhibitionCalibrationEditor
{
    public const string ScenePath = "Assets/_Project/Scenes/ExhibitionCalibration.unity";
    const string PreviousStartKey = "ParticlePrelude.PreviousPlayStart";

    [MenuItem("Exhibition/입자 프롤로그 미리보기")]
    public static void PlayCalibration()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        // Preserve importers' existing paths when Unity merges an older package by GUID.
        var path = AssetDatabase.GUIDToAssetPath("9864e63e068557b3aa7bb6a9ffa5e27b");
        var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        if (!scene) throw new InvalidOperationException("프롤로그 씬을 찾을 수 없습니다.");
        SelectExhibitionResolution();
        var previous = EditorSceneManager.playModeStartScene;
        string previousGuid = previous ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(previous)) : "";
        SessionState.SetString(PreviousStartKey, previousGuid);
        EditorSceneManager.playModeStartScene = scene;
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void WatchPreview()
    {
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

    // Unity 6 exposes fixed-size Game view presets through its editor assembly.
    [MenuItem("Exhibition/Game 뷰를 1920×2160으로 맞추기")]
    public static void SelectExhibitionResolution()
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
            if (Equals(kind.GetValue(preset), fixedKind) && (int)width.GetValue(preset) == 1920 && (int)height.GetValue(preset) == 2160) break;
        }
        if (index == total)
        {
            object preset = Activator.CreateInstance(sizeType, flags, null,
                new object[] { fixedKind, 1920, 2160, "Particle Prelude" }, null);
            groupClass.GetMethod("AddCustomSize", flags).Invoke(group, new[] { preset });
        }
        Type viewType = assembly.GetType("UnityEditor.GameView", true);
        var view = EditorWindow.GetWindow(viewType);
        viewType.GetMethod("SizeSelectionCallback", flags).Invoke(view, new object[] { index, null });
        view.Repaint();
    }
}
