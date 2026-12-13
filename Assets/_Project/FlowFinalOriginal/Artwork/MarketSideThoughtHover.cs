// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public sealed class MarketSideThoughtHover : MonoBehaviour
{
    private static readonly int HoverCue = Shader.PropertyToID("_MarketHoverCue");

    private MeshRenderer projection;
    private MaterialPropertyBlock properties;
    private UpperProjectionParticles artwork;
    private int cue = -1;
    private float started;
    private float visibility;

    private void OnEnable()
    {
        artwork = GetComponent<UpperProjectionParticles>();
        projection = GetComponent<MeshRenderer>();
        properties = new MaterialPropertyBlock();
    }

    private void LateUpdate()
    {
        int hovered = artwork ? artwork.HoveredMarketCaption() : -1;
        float now = Time.unscaledTime;
        if (hovered >= 0 && (hovered != cue || visibility <= 0f))
        {
            cue = hovered;
            started = now;
            visibility = 0f;
        }
        visibility = Mathf.MoveTowards(visibility, hovered >= 0 ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        projection.GetPropertyBlock(properties);
        properties.SetVector(HoverCue, new Vector4(cue, now - started, visibility, 0f));
        projection.SetPropertyBlock(properties);
    }

}
}
