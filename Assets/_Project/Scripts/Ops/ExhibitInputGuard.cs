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
            Key.UpArrow or Key.DownArrow => SceneManager.GetActiveScene().name == "FlowFinal",
            Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt => true,
            Key.F2 => SceneManager.GetActiveScene().name != "FlowFinal",   // 보정 화면 운영 판만 (FlowFinal에선 화면 색 조절)
            _ => FlowFinalOriginal.BranchAssist.AllowInPlayer(key),
        };

        void OnEvent(InputEventPtr ev, InputDevice device)
        {
            if (device is Mouse mouse) { if (ExhibitOps.ExhibitMode && (ev.IsA<StateEvent>() || ev.IsA<DeltaStateEvent>())) OnMouse(ev, mouse); return; }
            if (ExhibitOps.DebugKeys || device is not Keyboard kb) return;
            if (!ev.IsA<StateEvent>() && !ev.IsA<DeltaStateEvent>()) return;
            if (kb.rKey.ReadValueFromEvent(ev, out float r)) rDown = r > .5f;
            foreach (KeyControl key in kb.allKeys)
            {
                if (key == null || Allowed(key.keyCode)) continue;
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
            if (disp == op.OperatorDisplay && op.MapToVisitor(pos, out var visitor))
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
