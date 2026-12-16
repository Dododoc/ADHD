using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ADHD.Ops
{
    /// 전시(빌드) 운영 스위치 한곳. 에디터에서는 지금처럼 개발용 키 · 운영 글자가 다 살아 있고,
    /// 빌드에서는 개발용 키를 막고 관객 화면의 운영 글자를 숨긴다. (설계: Docs/superpowers/specs/2026-12-16-exhibit-ops-design.md)
    /// 실행 인자: -exhibit (에디터 밖에서 강제로 전시 모드), -debugkeys (빌드에서 개발용 키 다시 켜기)
    public static class ExhibitOps
    {
        /// 에디터에서 빌드처럼 시험할 때만 켠다 (script eval).
        public static bool SimulateExhibitInEditor;

        static string[] args;
        static bool HasArg(string a)
        {
            args ??= Environment.GetCommandLineArgs();
            foreach (var s in args) if (string.Equals(s, a, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static bool ExhibitMode => SimulateExhibitInEditor || !Application.isEditor || HasArg("-exhibit");
        public static bool DebugKeys => !ExhibitMode || HasArg("-debugkeys");
        /// "1 시선 추적 · 2 마우스" 같은 운영자용 글을 관객 화면에 그릴지
        public static bool ShowOperatorHints => !ExhibitMode;

        /// 운영 화면 등이 다음 관객 처리를 대신하고 싶을 때 구독. 없으면 기본 처리(FlowFinal 처음으로).
        public static event Action NextVisitorRequested;
        public static int NextVisitorCount { get; private set; }

        public static void RequestNextVisitor()
        {
            NextVisitorCount++;
            Debug.Log($"[Ops] 다음 관객 ({NextVisitorCount}) · 씬 {SceneManager.GetActiveScene().name}");
            if (NextVisitorRequested != null) { NextVisitorRequested(); return; }
            if (SceneManager.GetActiveScene().name != "FlowFinal")
            {
                // 보정 화면: 진행 중이던 시선 맞추기를 그만두고 대기 화면으로 (관객이 보정 도중 떠났을 때)
                foreach (var cal in UnityEngine.Object.FindObjectsByType<global::ExhibitionCalibration>(FindObjectsSortMode.None))
                {
                    if (!cal.isActiveAndEnabled) continue;
                    var m = cal.GetType().GetMethod("ReturnToInvitation", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                    try { m?.Invoke(cal, new object[] { true }); Debug.Log("[Ops] 보정 화면 → 대기"); }
                    catch (Exception e) { Debug.LogWarning("[Ops] 보정 대기로 못 돌림: " + e.Message); }
                }
                return;
            }
            var flow = UnityEngine.Object.FindAnyObjectByType<FlowFinalOriginal.OriginalMediaArtFlow>();
            if (flow) flow.Restart();
        }

        /// 시선 추적 폴더 상태 (운영 화면 · 로그용). 빌드에서 exe 옆 unigaze_path.txt(시선폴더_찾기.bat이 적음)를 읽어
        /// UNIGAZE_MODEL_ROOT로 넘긴다 — UniGaze 코드(FindModelRoot)는 고치지 않음.
        public static string UniGazeNote { get; private set; } = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void UseUniGazePathFile()
        {
            if (Application.isEditor) return;
            AudioListener.volume = PlayerPrefs.GetFloat("ops.volume", 1f);   // 운영 화면 소리 ± (모니터 하나로 켠 날도 유지)
            var main = Screen.mainWindowDisplayInfo;
            var list = new System.Collections.Generic.List<string>();
            foreach (var d in Display.displays) list.Add($"{d.systemWidth}×{d.systemHeight}");
            Debug.Log($"[Ops] 창이 뜬 디스플레이: {main.name} {main.width}×{main.height} · 디스플레이 {string.Join(", ", list)}");
            var env = Environment.GetEnvironmentVariable("UNIGAZE_MODEL_ROOT");
            if (!string.IsNullOrWhiteSpace(env)) { UniGazeNote = "환경 변수: " + env; return; }
            var file = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "unigaze_path.txt");
            if (!File.Exists(file)) { UniGazeNote = "unigaze_path.txt 없음 (시선폴더_찾기.bat 먼저)"; Debug.LogWarning("[Ops] " + UniGazeNote); return; }
            var root = File.ReadAllText(file).Trim().Trim('\uFEFF').Trim();
            if (File.Exists(Path.Combine(root, "unity_worker.py")))
            {
                Environment.SetEnvironmentVariable("UNIGAZE_MODEL_ROOT", root);
                UniGazeNote = "시선 폴더: " + root;
                Debug.Log("[Ops] " + UniGazeNote);
            }
            else { UniGazeNote = "unigaze_path.txt의 폴더에 unity_worker.py 없음: " + root; Debug.LogWarning("[Ops] " + UniGazeNote); }
        }

        /// 프로그램 다시 켜기: 같은 exe를 같은 인자로 새로 띄우고 이 프로그램은 끈다 (운영 화면 버튼).
        public static void RestartProgram()
        {
            Debug.Log("[Ops] 프로그램 다시 켜기");
            if (Application.isEditor) return;
            try
            {
                var exe = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
                var a = Environment.GetCommandLineArgs();
                var rest = new System.Text.StringBuilder();
                for (int i = 1; i < a.Length; i++) rest.Append(" \"").Append(a[i]).Append('"');
                // 이 프로그램이 다 꺼진 뒤 뜨도록 cmd로 3초 기다렸다가 실행
                var psi = new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c ping -n 4 127.0.0.1 >nul & start \"\" \"{exe}\"{rest}")
                    { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(exe) };
                System.Diagnostics.Process.Start(psi);
            }
            catch (Exception e) { Debug.LogError("[Ops] 다시 켜기 실패: " + e.Message); return; }
            Application.Quit();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { NextVisitorRequested = null; NextVisitorCount = 0; args = null; }
    }
}
