using UnityEngine;
using UnityEngine.InputSystem;

/// 웹캠 없이 개발하기 위한 가짜 시선.
/// Space 누르고 있기 = 위를 봄, 1/2/3 = 왼쪽/가운데/오른쪽 구역.
public class KeyboardGazeSource : GazeSource
{
    int zone = 1;

    public override bool IsLookingUp => Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
    public override int Zone => zone;

    void Update()
    {
        var k = Keyboard.current;
        if (k == null) return;
        if (k.digit1Key.wasPressedThisFrame) zone = 0;
        if (k.digit2Key.wasPressedThisFrame) zone = 1;
        if (k.digit3Key.wasPressedThisFrame) zone = 2;
    }
}
