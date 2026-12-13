// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using UnityEngine;

// Screen layout belongs to the host scene, not to the shared artwork design.
// This also runs before the original survey builds its UI at runtime.
[ExecuteAlways, DefaultExecutionOrder(-1000)]
public sealed class UpperProjectionViewport : MonoBehaviour
{
    [SerializeField] Camera projectionCamera;
    void Awake() => Apply();
    void OnEnable() => Apply();
    void Update() => Apply();
    void Apply()
    {
        if(projectionCamera==null||!gameObject.scene.IsValid()||!gameObject.scene.isLoaded)return;
        bool integrated=false;
        foreach(var root in gameObject.scene.GetRootGameObjects())
            if(root.GetComponentInChildren<OriginalMediaArtFlow>(true)!=null){integrated=true;break;}
        Rect viewport=integrated?new Rect(0,.5f,1,.5f):new Rect(0,0,1,1);
        if(projectionCamera.rect!=viewport)projectionCamera.rect=viewport;
    }
}
}
