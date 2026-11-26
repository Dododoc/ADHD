using UnityEngine;
using UnityEngine.InputSystem;

/// 웹캠 없이 개발하기 위한 마우스 시선.
/// 마우스가 위 화면(upperArea) 안에 있으면 = 위를 봄. 위 화면을 가로로 3등분해 0=왼쪽, 1=가운데, 2=오른쪽.
public class MouseGazeSource : GazeSource
{
    [SerializeField] RectTransform upperArea;   // 위 화면(생각) 영역
    [SerializeField] Camera uiCamera;           // Screen Space - Overlay 캔버스면 비워 둠

    public override bool IsLookingUp => Inside(out _);
    public override int Zone => Inside(out var x01) ? Mathf.Clamp((int)(x01 * 3f), 0, 2) : -1;
    public override Vector2 Point01 => Inside(out var x01) ? new Vector2(x01, y01) : new Vector2(0.5f, 0.5f);

    float y01;

    bool Inside(out float x01)
    {
        x01 = 0f;
        var m = Mouse.current;
        if (m == null || upperArea == null) return false;
        Vector2 p = m.position.ReadValue();
        if (!RectTransformUtility.RectangleContainsScreenPoint(upperArea, p, uiCamera)) return false;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(upperArea, p, uiCamera, out var local);
        var r = upperArea.rect;
        x01 = Mathf.InverseLerp(r.xMin, r.xMax, local.x);
        y01 = Mathf.InverseLerp(r.yMin, r.yMax, local.y);
        return true;
    }
}
