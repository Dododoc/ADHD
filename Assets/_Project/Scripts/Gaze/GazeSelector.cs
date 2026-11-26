using System;
using UnityEngine;

/// 같은 구역을 dwellSeconds 동안 계속 보면 그 구역을 "선택"함.
/// 아트 쪽은 Progress(0~1)로 문장 커지는 연출, OnSelected로 선택 연출을 붙이면 됨.
public class GazeSelector : MonoBehaviour
{
    [SerializeField] GazeSource source;
    [SerializeField] float dwellSeconds = 1.5f;

    public event Action<int> OnSelected;   // 선택된 구역 번호
    public int CurrentZone { get; private set; } = -1;
    public float Progress { get; private set; }  // 0~1

    float timer;
    bool firedForThisDwell;

    /// 새 선택지가 뜰 때 부름: 같은 구역을 계속 보고 있어도 처음부터 다시 잰다
    public void ResetDwell()
    {
        timer = 0f;
        firedForThisDwell = false;
        Progress = 0f;
    }

    void Update()
    {
        int zone = source.IsLookingUp ? source.Zone : -1;

        if (zone != CurrentZone)
        {
            CurrentZone = zone;
            timer = 0f;
            firedForThisDwell = false;
        }

        if (zone < 0 || firedForThisDwell) { Progress = 0f; return; }

        timer += Time.deltaTime;
        Progress = Mathf.Clamp01(timer / dwellSeconds);

        if (Progress >= 1f)
        {
            firedForThisDwell = true;   // 같은 구역 계속 봐도 한 번만 선택. 다른 곳 봤다 돌아와야 다시 선택 가능
            OnSelected?.Invoke(zone);
        }
    }

#if UNITY_EDITOR || DEBUG
    void OnGUI()
    {
        GUI.Label(new Rect(10, 10, 400, 20),
            $"up={source.IsLookingUp}  zone={CurrentZone}  progress={Progress:0.00}");
    }
#endif
}
