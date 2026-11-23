using UnityEngine;

/// 시선 입력의 공통 규약. 게임은 이 클래스만 봄.
/// 구현: KeyboardGazeSource(개발용) / MediaPipe 버전(전준호) / Plan B면 TD에서 OSC로 받는 버전.
/// 구현이 바뀌어도 게임 코드는 그대로임.
public abstract class GazeSource : MonoBehaviour
{
    /// 관객이 위 벽면(생각 스크린)을 보는 중인지
    public abstract bool IsLookingUp { get; }

    /// 보는 구역. 0=왼쪽, 1=가운데, 2=오른쪽, -1=판단 불가(얼굴 없음 등)
    public abstract int Zone { get; }
}
