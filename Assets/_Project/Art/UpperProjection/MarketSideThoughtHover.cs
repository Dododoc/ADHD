using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(MeshRenderer))]
public sealed class MarketSideThoughtHover : MonoBehaviour
{
    private static readonly int HoverCue = Shader.PropertyToID("_MarketHoverCue");
    private static readonly Rect[] CaptionBounds =
    {
        new Rect(-5.73f, 3.58f, 3.76f, .54f),
        new Rect(1.98f, 3.58f, 3.34f, .54f),
        new Rect(-6.12f, -4.07f, 4.54f, .52f),
        new Rect(2.35f, -4.07f, 2.60f, .52f),
        new Rect(.88f, -3.49f, 4.62f, .46f)
    };

    private MeshRenderer projection;
    private MaterialPropertyBlock properties;
    private Camera projectionCamera;
    private UpperProjectionParticles artwork;
    private int cue = -1;
    private float started;
    private float visibility;

    private void OnEnable()
    {
        artwork = GetComponent<UpperProjectionParticles>();
        projection = GetComponent<MeshRenderer>();
        properties = new MaterialPropertyBlock();
        projectionCamera = Camera.main;
        if (projectionCamera == null)
            projectionCamera = FindAnyObjectByType<Camera>();
    }

    private void LateUpdate()
    {
        int hovered = GetHoveredCaption();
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

    private int GetHoveredCaption()
    {
        if (artwork && artwork.UsesGazePointer)
            return artwork.ReadPointer(out var local) ? CaptionAt(local) : -1;

        if (!Application.isFocused || Mouse.current == null || projectionCamera == null)
            return -1;

        Vector2 pixel = Mouse.current.position.ReadValue();
        if (!projectionCamera.pixelRect.Contains(pixel))
            return -1;

        Ray ray = projectionCamera.ScreenPointToRay(pixel);
        var plane = new Plane(transform.forward, transform.position);
        if (!plane.Raycast(ray, out float distance))
            return -1;

        return CaptionAt(transform.InverseTransformPoint(ray.GetPoint(distance)));
    }

    private static int CaptionAt(Vector2 point)
    {
        for (int i = 0; i < CaptionBounds.Length; i++)
            if (CaptionBounds[i].Contains(point))
                return i;
        return -1;
    }
}
