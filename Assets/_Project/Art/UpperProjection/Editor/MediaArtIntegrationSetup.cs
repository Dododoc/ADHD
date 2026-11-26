using System;
using System.Linq;
using ADHD.Flow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MediaArtIntegrationSetup
{
    public const string ScenePath="Assets/_Project/Scenes/FlowPrototype.unity";
    const string Root="Assets/_Project/Art/UpperProjection";
    [MenuItem("ADHD/내 미디어아트 통합 씬 열기")]
    public static void Open()
    {
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene(ScenePath);
    }
    public static string Build()
    {
        Open();
        return Validate();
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
