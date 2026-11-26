using System;
using System.Linq;
using ADHD.Flow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MediaArtIntegrationSetup
{
    public const string ScenePath="Assets/_Project/Scenes/FlowPrototype_MediaArt.unity";
    const string Root="Assets/_Project/Art/UpperProjection";
    [MenuItem("ADHD/내 미디어아트 통합 씬 열기")]
    public static void Open()
    {
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene(ScenePath);
    }
    public static string Build()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())throw new InvalidOperationException("Scene save cancelled.");
        var host=EditorSceneManager.OpenScene("Assets/_Project/Scenes/FlowPrototype.unity",OpenSceneMode.Single);
        // Save as the separate integration scene before changing any objects.
        EditorSceneManager.SaveScene(host,ScenePath);
        var originalCam=UnityEngine.Object.FindAnyObjectByType<Camera>();
        originalCam.tag="Untagged";originalCam.cullingMask=0;originalCam.depth=-10;
        var audio=originalCam.GetComponent<AudioListener>();if(audio!=null)audio.enabled=false;
        var imported=EditorSceneManager.OpenScene(Root+"/MediaArtSource.unity",OpenSceneMode.Additive);
        var art=imported.GetRootGameObjects().Select(g=>g.GetComponent<UpperProjectionParticles>()).First(v=>v!=null);
        var camera=imported.GetRootGameObjects().Select(g=>g.GetComponent<Camera>()).First(v=>v!=null);
        SceneManager.MoveGameObjectToScene(camera.gameObject,host);
        SceneManager.MoveGameObjectToScene(art.gameObject,host);
        SceneManager.SetActiveScene(host);
        var rig=new GameObject("Original Media Art Rig");
        camera.transform.SetParent(rig.transform,true);art.transform.SetParent(rig.transform,true);
        camera.rect=new Rect(0,.5f,1,.5f);camera.depth=1;camera.cullingMask=1<<31;
        art.gameObject.layer=31;
        // Preserve the original survey, hover component and all scene values.
        var prefab=PrefabUtility.SaveAsPrefabAsset(rig,Root+"/OriginalMediaArtRig.prefab");
        if(prefab==null)throw new InvalidOperationException("Could not save the original-art rig.");
        EditorSceneManager.CloseScene(imported,true);
        var previous=UnityEngine.Object.FindAnyObjectByType<ThoughtField>();
        if(previous!=null)UnityEngine.Object.DestroyImmediate(previous);
        var runner=UnityEngine.Object.FindAnyObjectByType<FlowRunner>();
        runner.enabled=false;
        var selector=UnityEngine.Object.FindAnyObjectByType<GazeSelector>();
        if(selector!=null)selector.enabled=false;
        var companion=runner.gameObject.AddComponent<OriginalMediaArtFlow>();
        Set(companion,"lower",UnityEngine.Object.FindAnyObjectByType<LowerScreen>());
        Set(companion,"flowJson",AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/flow.json"));
        Set(companion,"rigPrefab",prefab);Set(companion,"rig",rig);
        EditorSceneManager.MarkSceneDirty(host);EditorSceneManager.SaveScene(host);AssetDatabase.SaveAssets();
        Selection.activeGameObject=art.gameObject;
        return Validate();
    }
    static void Set(UnityEngine.Object obj,string field,UnityEngine.Object value)
    {
        if(value==null)throw new InvalidOperationException("Missing "+field);
        var serialized=new SerializedObject(obj);serialized.FindProperty(field).objectReferenceValue=value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
    public static string Validate()
    {
        var scene=SceneManager.GetActiveScene();
        var art=UnityEngine.Object.FindAnyObjectByType<UpperProjectionParticles>();
        var flow=UnityEngine.Object.FindAnyObjectByType<OriginalMediaArtFlow>();
        var runner=UnityEngine.Object.FindAnyObjectByType<FlowRunner>();
        if(scene.path!=ScenePath||art==null||flow==null||runner==null||runner.enabled)
            throw new InvalidOperationException("Incorrect original-art integration wiring.");
        if(art.CompanionCamera.rect!=new Rect(0,.5f,1,.5f))throw new InvalidOperationException("Incorrect upper viewport.");
        if(art.GetComponent<MarketThoughtChat>()==null||art.GetComponent<MarketSideThoughtHover>()==null)
            throw new InvalidOperationException("Original survey or hover was removed.");
        if(scene.GetRootGameObjects().Sum(g=>g.GetComponentsInChildren<Transform>(true)
            .Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)))!=0)
            throw new InvalidOperationException("Missing scripts.");
        return "PASS: original survey, hover, artwork rig and upper viewport; lower-screen-only flow connection.";
    }
}
