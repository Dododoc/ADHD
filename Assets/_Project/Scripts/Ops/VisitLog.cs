using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ADHD.Ops
{
    /// 하루 관객 기록 (운영 화면의 오늘 관객 수 · 평균 시간용). 체험 씬(FlowFinal)에 들어가서 나올 때 한 줄.
    /// persistentDataPath/visits_yyyyMMdd.csv : 시작, 길이(초), 마지막 단계. 얼굴 · 이미지 · 개인 정보는 저장하지 않음.
    public static class VisitLog
    {
        public static int TodayCount { get; private set; }
        public static float TodayAverage => TodayCount == 0 ? -1 : total / TodayCount;
        static float total, start = -1;
        static DateTime startClock;
        static string lastPhase = "";
        static string day;

        static string FilePath => Path.Combine(Application.persistentDataPath, $"visits_{DateTime.Now:yyyyMMdd}.csv");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (!ExhibitOps.ExhibitMode) return;
            Load();
            SceneManager.activeSceneChanged -= OnScene;
            SceneManager.activeSceneChanged += OnScene;
            Application.quitting += () => End("quit");
        }

        static void Load()
        {
            day = DateTime.Now.ToString("yyyyMMdd"); TodayCount = 0; total = 0;
            try
            {
                if (!File.Exists(FilePath)) return;
                foreach (var line in File.ReadAllLines(FilePath))
                {
                    var c = line.Split(',');
                    // 12/17 사용자: 끝까지 완주(일기장까지)한 관객만 셈. 테스트 · 다시 시작은 기록만 남고 세지 않음
                    if (c.Length >= 3 && Completed(c[2]) && float.TryParse(c[1], out float s)) { TodayCount++; total += s; }
                }
            }
            catch (Exception e) { Debug.LogWarning("[Ops] 관객 기록 읽기: " + e.Message); }
        }

        /// 운영 화면이 매 초 알려 줌 (끝날 때 어디까지 갔는지 적으려고)
        public static void NotePhase(string phase) { if (!string.IsNullOrEmpty(phase)) lastPhase = phase; }

        static void OnScene(Scene from, Scene to)
        {
            if (to.name == "FlowFinal") { start = Time.unscaledTime; startClock = DateTime.Now; lastPhase = ""; }
            else End("next");
        }

        static void End(string why)
        {
            if (start < 0) return;
            float len = Time.unscaledTime - start; start = -1;
            if (len < 20f) return;   // 시험 · 잘못 들어간 것
            if (day != DateTime.Now.ToString("yyyyMMdd")) Load();
            if (Completed(lastPhase)) { TodayCount++; total += len; }   // 12/17: 완주한 관객만 셈 (기록 파일에는 모두 남김)
            try { File.AppendAllText(FilePath, $"{startClock:HH:mm:ss},{len:F0},{lastPhase.Replace(',', ' ')},{why}\n"); }
            catch (Exception e) { Debug.LogWarning("[Ops] 관객 기록 쓰기: " + e.Message); }
        }

        /// 12/17 사용자: 운영 화면 '오늘 기록 초기화'(2초). 오늘 파일은 지우지 않고 visits_yyyyMMdd_초기화HHmmss.csv로 옮기고 0명부터
        public static void ResetToday()
        {
            try
            {
                if (File.Exists(FilePath))
                    File.Move(FilePath, Path.Combine(Application.persistentDataPath, $"visits_{DateTime.Now:yyyyMMdd}_초기화{DateTime.Now:HHmmss}.csv"));
            }
            catch (Exception e) { Debug.LogWarning("[Ops] 관객 기록 초기화: " + e.Message); }
            day = DateTime.Now.ToString("yyyyMMdd"); TodayCount = 0; total = 0;
            Debug.Log("[Ops] 오늘 관객 기록 초기화");
        }

        /// 완주 = 마지막 단계가 일기장(diary)
        static bool Completed(string phase) => phase != null && phase.Trim().StartsWith("diary");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { TodayCount = 0; total = 0; start = -1; lastPhase = ""; }
    }
}
