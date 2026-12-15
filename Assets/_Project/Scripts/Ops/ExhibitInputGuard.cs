using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace ADHD.Ops
{
    /// 전시 모드에서 키보드 입력을 걸러 운영 키만 남긴다 (팀원 코드를 고치지 않으려고 입력 이벤트 단계에서 지움).
    /// 남는 키: 1 2 3 (숫자 · 숫자패드), G, M, O, F2(보정 화면에서만), Ctrl · Shift · Alt · Q.
    /// R은 모두에게서 지우고, 1초 계속 누르면 다음 관객 한 번 (키 반복이 들어와도 떼기 전엔 다시 안 됨).
    /// Ctrl+Shift+Q 2초: 프로그램 끄기.
    public sealed class ExhibitInputGuard : MonoBehaviour
    {
        public const float NextVisitorHold = 1f, QuitHold = 2f;

        static ExhibitInputGuard instance;
        bool rDown, rFired, quitFired;
        float rHeld, quitHeld;

        /// 0~1, 운영 화면 진행 막대용
        public static float RHoldProgress => instance ? Mathf.Clamp01(instance.rHeld / NextVisitorHold) : 0f;
        public static float QuitHoldProgress => instance ? Mathf.Clamp01(instance.quitHeld / QuitHold) : 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (instance) return;
            var go = new GameObject("Exhibit Input Guard");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ExhibitInputGuard>();
        }

        void OnEnable() => InputSystem.onEvent += OnEvent;
        void OnDisable() => InputSystem.onEvent -= OnEvent;

        static bool Allowed(Key key) => key switch
        {
            Key.Digit1 or Key.Digit2 or Key.Digit3 or Key.Numpad1 or Key.Numpad2 or Key.Numpad3 => true,
            Key.G or Key.M or Key.O or Key.Q => true,
            Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt => true,
            Key.F2 => SceneManager.GetActiveScene().name != "FlowFinal",   // 보정 화면 운영 판만 (FlowFinal에선 화면 색 조절)
            _ => false,
        };

        void OnEvent(InputEventPtr ev, InputDevice device)
        {
            if (ExhibitOps.DebugKeys || device is not Keyboard kb) return;
            if (!ev.IsA<StateEvent>() && !ev.IsA<DeltaStateEvent>()) return;
            if (kb.rKey.ReadValueFromEvent(ev, out float r)) rDown = r > .5f;
            foreach (KeyControl key in kb.allKeys)
            {
                if (key == null || Allowed(key.keyCode)) continue;
                if (key.ReadValueFromEvent(ev, out float v) && v > 0f) key.WriteValueIntoEvent(0f, ev);
            }
        }

        void Update()
        {
            if (ExhibitOps.DebugKeys) { rHeld = quitHeld = 0f; return; }
            if (!Application.isFocused && !Application.isEditor) rDown = false;   // 빌드: 창 밖으로 나가면 누름 풀기 (에디터는 CLI 시험 때 포커스가 없어서 제외)
            float dt = Time.unscaledDeltaTime;

            if (rDown)
            {
                rHeld += dt;
                if (!rFired && rHeld >= NextVisitorHold) { rFired = true; ExhibitOps.RequestNextVisitor(); }
            }
            else { rHeld = 0f; rFired = false; }

            var kb = Keyboard.current;
            bool quit = kb != null && kb.ctrlKey.isPressed && kb.shiftKey.isPressed && kb.qKey.isPressed;
            if (quit)
            {
                quitHeld += dt;
                if (!quitFired && quitHeld >= QuitHold)
                {
                    quitFired = true;
                    Debug.Log("[Ops] Ctrl+Shift+Q → 끄기");
                    if (!Application.isEditor) Application.Quit();
                }
            }
            else { quitHeld = 0f; quitFired = false; }
        }
    }
}
