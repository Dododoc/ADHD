using System;
using System.Linq;
using System.Reflection;
using ADHD.Flow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class UpperProjectionWorkspaceSetup
{
    public const string ScenePath="Assets/_Project/Scenes/UpperProjection.unity";
    const string RigPath="Assets/_Project/Art/UpperProjection/OriginalMediaArtRig.prefab";
    static UpperProjectionWorkspaceSetup()
    {
        EditorSceneManager.sceneOpened+=OnSceneOpened;
        EditorApplication.delayCall+=()=>OnSceneOpened(SceneManager.GetActiveScene(),OpenSceneMode.Single);
    }
    static void OnSceneOpened(Scene scene,OpenSceneMode mode)
    {
        if(scene.path==ScenePath)SetPreviewSize(1920,1080);
        else if(scene.path==MediaArtIntegrationSetup.ScenePath)SetPreviewSize(1920,2160);
    }

    [MenuItem("ADHD/상단 프로젝션 작업 씬 열기")]
    public static void Open()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)==null){Create();return;}
        EditorSceneManager.OpenScene(ScenePath);SetPreviewSize(1920,1080);
    }

    public static string Create()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())throw new InvalidOperationException("Scene save cancelled.");
        if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)!=null){Open();return Validate();}
        var prefabContents=PrefabUtility.LoadPrefabContents(RigPath);
        try
        {
            var layout=prefabContents.GetComponent<UpperProjectionViewport>();
            if(layout==null)layout=prefabContents.AddComponent<UpperProjectionViewport>();
            var serialized=new SerializedObject(layout);
            serialized.FindProperty("projectionCamera").objectReferenceValue=prefabContents.GetComponentInChildren<Camera>(true);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(prefabContents,RigPath);
        }
        finally{PrefabUtility.UnloadPrefabContents(prefabContents);}
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(RigPath);
        var host=EditorSceneManager.OpenScene(MediaArtIntegrationSetup.ScenePath);
        var flow=UnityEngine.Object.FindAnyObjectByType<OriginalMediaArtFlow>();
        var binding=new SerializedObject(flow);
        var rig=(GameObject)binding.FindProperty("rig").objectReferenceValue;
        if(!PrefabUtility.IsPartOfPrefabInstance(rig))
        {
            var settings=new ConvertToPrefabInstanceSettings
            {
                recordPropertyOverridesOfMatches=true,
                componentsNotMatchedBecomesOverride=true,
                gameObjectsNotMatchedBecomesOverride=true,
                changeRootNameToAssetName=false,
                logInfo=false
            };
            PrefabUtility.ConvertToPrefabInstance(rig,prefab,settings,InteractionMode.AutomatedAction);
        }
        binding.Update();binding.FindProperty("rig").objectReferenceValue=rig;
        binding.FindProperty("rigPrefab").objectReferenceValue=prefab;binding.ApplyModifiedPropertiesWithoutUndo();
        if(!PrefabUtility.IsPartOfPrefabInstance(rig))throw new InvalidOperationException("Host artwork is not linked to the shared prefab.");
        EditorSceneManager.MarkSceneDirty(host);EditorSceneManager.SaveScene(host);
        MediaArtIntegrationSetup.Validate();

        var workspace=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,workspace);
        instance.name="Upper Projection (Shared Artwork)";
        EditorSceneManager.SaveScene(workspace,ScenePath);AssetDatabase.SaveAssets();
        SetPreviewSize(1920,1080);Selection.activeGameObject=instance;
        return Validate();
    }

    public static string Validate()
    {
        var scene=SceneManager.GetActiveScene();
        var art=UnityEngine.Object.FindAnyObjectByType<UpperProjectionParticles>();
        if(scene.path!=ScenePath||art==null)throw new InvalidOperationException("Not the upper projection workspace.");
        if(UnityEngine.Object.FindAnyObjectByType<OriginalMediaArtFlow>()!=null||UnityEngine.Object.FindAnyObjectByType<LowerScreen>()!=null)
            throw new InvalidOperationException("Lower-screen flow leaked into the upper workspace.");
        if(!PrefabUtility.IsPartOfPrefabInstance(art))throw new InvalidOperationException("Artwork is not a shared prefab instance.");
        if(art.CompanionCamera.rect!=new Rect(0,0,1,1))throw new InvalidOperationException("Upper workspace must use the full screen.");
        if(scene.GetRootGameObjects().Sum(g=>g.GetComponentsInChildren<Transform>(true)
            .Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)))!=0)
            throw new InvalidOperationException("Missing scripts.");
        return "PASS: full-screen original artwork, shared prefab, no lower projection or video flow.";
    }

    // Editor preview size follows the scene; camera/design parameters stay shared.
    static void SetPreviewSize(int width,int height)
    {
        var assembly=typeof(Editor).Assembly;
        const BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
        var sizesType=assembly.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance",flags).GetValue(null);
        var group=sizesType.GetProperty("currentGroup",flags).GetValue(sizes);
        var groupType=group.GetType();
        int builtIn=(int)groupType.GetMethod("GetBuiltinCount",flags).Invoke(group,null);
        int custom=(int)groupType.GetMethod("GetCustomCount",flags).Invoke(group,null);
        int selected=-1;
        for(int i=0;i<builtIn+custom;i++)
        {
            var size=groupType.GetMethod("GetGameViewSize",flags).Invoke(group,new object[]{i});
            var type=size.GetType();
            if((int)type.GetProperty("width",flags).GetValue(size)==width&&
               (int)type.GetProperty("height",flags).GetValue(size)==height){selected=i;break;}
        }
        if(selected<0)
        {
            var sizeType=assembly.GetType("UnityEditor.GameViewSize");
            var kind=assembly.GetType("UnityEditor.GameViewSizeType");
            var size=Activator.CreateInstance(sizeType,new object[]{Enum.ToObject(kind,1),width,height,"Projection "+width+"x"+height});
            groupType.GetMethod("AddCustomSize",flags).Invoke(group,new[]{size});
            selected=builtIn+custom;
        }
        var viewType=assembly.GetType("UnityEditor.GameView");
        var view=EditorWindow.GetWindow(viewType);
        viewType.GetProperty("selectedSizeIndex",flags).SetValue(view,selected);view.Repaint();
    }
}
