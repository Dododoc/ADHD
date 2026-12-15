using System;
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
            if (SceneManager.GetActiveScene().name != "FlowFinal") return;   // 보정 화면은 이미 대기 상태
            var flow = UnityEngine.Object.FindAnyObjectByType<FlowFinalOriginal.OriginalMediaArtFlow>();
            if (flow) flow.Restart();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { NextVisitorRequested = null; NextVisitorCount = 0; args = null; }
    }
}
