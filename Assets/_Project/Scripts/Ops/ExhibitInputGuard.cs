using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace ADHD.Ops
{
    /// 전시 모드에서 키보드 입력을 걸러 운영 키만 남긴다 (팀원 코드를 고치지 않으려고 입력 이벤트 단계에서 지움).
    /// 남는 키: 1 2 3 (숫자 · 숫자패드), G, M, O, F2(보정 화면에서만), Ctrl · Shift · Alt · Q.
    /// FlowFinal에서 ↑·↓는 영상 불투명도에 사용한다. 분기 선택 키는 -branchkeys로 켤 때만 허용한다.
    /// R은 모두에게서 지우고, 1초 계속 누르면 다음 관객 한 번 (키 반복이 들어와도 떼기 전엔 다시 안 됨).
    /// Ctrl+Shift+Q 2초: 프로그램 끄기.
    public sealed class ExhibitInputGuard : MonoBehaviour
    {
        public const float NextVisitorHold = 1f, QuitHold = 2f;

        static ExhibitInputGuard instance;
        bool rDown, rFired, quitFired, wasLeft;
        int rDevice = -1;
        float pressGrace;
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
            if (ExhibitOps.ExhibitMode && !Application.isEditor)
            {
                // 운영 화면(2번 창)을 클릭해 포커스가 옮겨져도 키보드 · 마우스가 꺼지지 않게 (기본값은 포커스를 잃으면 장치를 끔)
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                mainWindow = GetActiveWindow();
            }
            Application.focusChanged += f => Debug.Log($"[Ops] 창 포커스 {(f ? "들어옴" : "나감")}");
        }

        void OnEnable() { InputSystem.onEvent += OnEvent; InputSystem.onDeviceChange += OnDeviceChange; }
        void OnDisable() { InputSystem.onEvent -= OnEvent; InputSystem.onDeviceChange -= OnDeviceChange; }

        /// 장치 리셋(포커스 · 끊김)은 onEvent를 거치지 않으므로 여기서 R 누름을 푼다
        void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device is not Keyboard) return;
            if (change is InputDeviceChange.SoftReset or InputDeviceChange.HardReset or InputDeviceChange.Disabled or InputDeviceChange.Removed)
                if (device.deviceId == rDevice || rDevice < 0) rDown = false;
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("user32.dll")] static extern System.IntPtr GetActiveWindow();
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(System.IntPtr hWnd);
#else
        static System.IntPtr GetActiveWindow() => System.IntPtr.Zero;
        static bool SetForegroundWindow(System.IntPtr hWnd) => false;
#endif
        static System.IntPtr mainWindow;
        float refocusUntil;

        static bool Allowed(Key key) => key switch
        {
            Key.Digit1 or Key.Digit2 or Key.Digit3 or Key.Numpad1 or Key.Numpad2 or Key.Numpad3 => true,
            Key.G or Key.M or Key.O or Key.Q or Key.K => true,   // 12/17 K = 안경 관객(관대한 판정)
            Key.UpArrow or Key.DownArrow => SceneManager.GetActiveScene().name == "FlowFinal",
            Key.Enter or Key.NumpadEnter => SceneManager.GetActiveScene().name == "FlowFinal",   // 12/17 보정 확인: Enter 진행
            Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt => true,
            Key.F2 => SceneManager.GetActiveScene().name != "FlowFinal",   // 보정 화면 운영 판만 (FlowFinal에선 화면 색 조절)
            _ => FlowFinalOriginal.BranchAssist.AllowInPlayer(key),
        };

        void OnEvent(InputEventPtr ev, InputDevice device)
        {
            if (device is Mouse mouse) { if (ExhibitOps.ExhibitMode && (ev.IsA<StateEvent>() || ev.IsA<DeltaStateEvent>())) OnMouse(ev, mouse); return; }
            if (ExhibitOps.DebugKeys || device is not Keyboard kb) return;
            if (!ev.IsA<StateEvent>() && !ev.IsA<DeltaStateEvent>()) return;
            if (kb.rKey.ReadValueFromEvent(ev, out float r) && (r > .5f || kb.deviceId == rDevice)) { rDown = r > .5f; rDevice = kb.deviceId; }
            // 12/17 사용자: 장면 앞뒤 넘기기(← → Space)는 Ctrl과 함께 누를 때만 (실수로 눌려 넘어가지 않게)
            bool ctrl = (kb.leftCtrlKey.ReadValueFromEvent(ev, out float lc) && lc > .5f) || (kb.rightCtrlKey.ReadValueFromEvent(ev, out float rc) && rc > .5f);
            bool flow = SceneManager.GetActiveScene().name == "FlowFinal";
            foreach (KeyControl key in kb.allKeys)
            {
                if (key == null || Allowed(key.keyCode)) continue;
                if (ctrl && flow && key.keyCode is Key.LeftArrow or Key.RightArrow or Key.Space) continue;
                if (key.ReadValueFromEvent(ev, out float v) && v > 0f) key.WriteValueIntoEvent(0f, ev);
            }
        }

        /// 운영 화면이 떠 있으면 관객 화면 마우스는 미리보기 클릭으로만 (운영 화면 위 버튼 클릭 · 프로젝터 쪽 커서가 작품을 건드리지 않게)
        static readonly Vector2 Parked = new Vector2(-10000f, -10000f);
        void OnMouse(InputEventPtr ev, Mouse mouse)
        {
            var op = OperatorScreen.Instance;
            if (!OperatorScreen.Active || op == null) return;
            if (!mouse.position.ReadValueFromEvent(ev, out Vector2 pos)) return;
            int disp = mouse.displayIndex.ReadValueFromEvent(ev, out int d) ? d : 0;
            // 디스플레이 번호가 안 오는 환경: 주 화면 밖 좌표면 Display.RelativeMouseAt으로 판별
            if (disp == 0 && (pos.x < 0 || pos.y < 0 || pos.x > Screen.width || pos.y > Screen.height))
            {
                var rel = Display.RelativeMouseAt(new Vector3(pos.x, pos.y, 0));
                if (rel != Vector3.zero) { disp = (int)rel.z; pos = rel; }
            }
            bool left = mouse.leftButton.ReadValueFromEvent(ev, out float l) && l > .5f;
            OperatorScreen.SetRaw(disp, pos, left);
            float now = Time.realtimeSinceStartup;
            if (disp == op.OperatorDisplay && !left && wasLeft) refocusUntil = now + 1f;
            wasLeft = left;
            if (left) pressGrace = now + .3f;
            // 누르고 있는 동안(+0.3초)만 관객 화면으로 넘김: 커서를 올려만 둬도 골라지거나 시선이 마우스로 바뀌지 않게
            if ((left || now < pressGrace) && disp == op.OperatorDisplay && op.MapToVisitor(pos, out var visitor))
            {
                mouse.position.WriteValueIntoEvent(visitor, ev);
                mouse.displayIndex.WriteValueIntoEvent(0, ev);
                return;
            }
            mouse.position.WriteValueIntoEvent(Parked, ev);
            mouse.delta.WriteValueIntoEvent(Vector2.zero, ev);
            mouse.leftButton.WriteValueIntoEvent(0f, ev);
            mouse.rightButton.WriteValueIntoEvent(0f, ev);
            mouse.scroll.WriteValueIntoEvent(Vector2.zero, ev);
        }

        void Update()
        {
            if (ExhibitOps.DebugKeys) { rHeld = quitHeld = 0f; return; }
            // 운영 화면 클릭 뒤 주 창이 포커스를 잃었으면 되돌림 (팀원 코드가 포커스 없을 때 마우스를 버림)
            if (!Application.isFocused && mainWindow != System.IntPtr.Zero && Time.realtimeSinceStartup < refocusUntil)
            { refocusUntil = 0; SetForegroundWindow(mainWindow); Debug.Log("[Ops] 주 창으로 포커스 되돌림"); }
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
