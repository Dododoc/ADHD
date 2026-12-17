using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ADHD.EditorTools
{
    /// 메뉴 ADHD/전시 빌드: 플레이어 빌드 → 실행 중 디스크에서 읽는 파일(영상 · 소리 · 소리 시간표)을 exe 옆에 같은 상대 경로로 복사
    /// → 빠진 파일 점검(BUILD_CHECK.txt) → 실행 · 시선 폴더 찾기 배치 파일 복사.
    /// 설계: Docs/superpowers/specs/2026-12-16-exhibit-ops-design.md 4-1
    public static class ExhibitBuild
    {
        public const string OutRoot = "D:/ADHD_Build";
        static readonly string[] Scenes =
        {
            "Assets/_Project/Scenes/ExhibitionCalibration.unity",
            "Assets/_Project/Scenes/FlowFinal.unity",
        };
        /// 코드 안에 적힌 디스크 경로를 찾을 파일 (끼어드는 생각 소리 · 미디어아트 소리)
        static readonly string[] PathSources =
        {
            "Assets/_Project/FlowFinalOriginal/Artwork/OriginalMediaArtFlow.cs",
            "Assets/_Project/Scripts/Flow/LowerScreenSound.cs",
            "Assets/_Project/Scripts/Flow/ThinkAmbPlayer.cs",
        };

        static string Repo => Directory.GetParent(Application.dataPath).FullName.Replace('\\', '/');

        [MenuItem("ADHD/전시 빌드")]
        static void Menu() => Build();

        /// CLI: unity command script eval --code 'return ADHD.EditorTools.ExhibitBuild.Build();' --timeout 1800
        public static string Build()
        {
            string dir = $"{OutRoot}/ADHD_{DateTime.Now:MMdd_HHmm}";
            Directory.CreateDirectory(dir);
            bool splash = PlayerSettings.SplashScreen.show;
            BuildReport report;
            try
            {
                PlayerSettings.SplashScreen.show = false;
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = Scenes,
                    locationPathName = dir + "/ADHD.exe",
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None,
                });
            }
            finally { PlayerSettings.SplashScreen.show = splash; }
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[ExhibitBuild] 빌드 실패: {report.summary.result} · 에러 {report.summary.totalErrors}");
                return "FAILED " + report.summary.result;
            }
            int missing = CopyAndCheck(dir);
            string msg = $"[ExhibitBuild] OUT {dir} · 빠짐 {missing} · {SizeMb(dir):F0} MB";
            if (missing > 0) Debug.LogError(msg); else Debug.Log(msg);
            return msg;
        }

        /// 빌드 없이 복사 · 점검만 (이미 만든 빌드 폴더를 갱신할 때)
        public static int CopyAndCheck(string dir)
        {
            var log = new StringBuilder();
            var need = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            var missing = new List<string>();

            // 1) 영상: 재생 폴더의 mp4 전부
            foreach (var f in Directory.GetFiles(Path.Combine(Repo, "Art/Video/play"), "*.mp4")) need.Add(Rel(f));
            // 2) 대사 · 팀원 소리 · 소리 폴더 전부 (.meta 빼고)
            AddTree(need, "Art/Audio/voice");
            AddTree(need, "Art/Audio/team");
            AddTree(need, "Assets/_Project/Audio");
            need.Add("Assets/_Project/Data/sound_cues.json");
            // 3) 소리 시간표가 가리키는 파일
            var cues = File.ReadAllText(Path.Combine(Repo, "Assets/_Project/Data/sound_cues.json"));
            foreach (Match m in Regex.Matches(cues, "\"file\"\\s*:\\s*\"([^\"]+)\"")) need.Add(m.Groups[1].Value);
            // 4) 코드에 적힌 소리 경로
            foreach (var src in PathSources)
                foreach (Match m in Regex.Matches(File.ReadAllText(Path.Combine(Repo, src)), "\"((?:Art|Assets)/[^\"]+\\.(?:mp3|wav|ogg|json))\""))
                    need.Add(m.Groups[1].Value);

            int copied = 0;
            foreach (var rel in need)
            {
                string from = Path.Combine(Repo, rel), to = Path.Combine(dir, rel);
                if (!File.Exists(from)) { missing.Add(rel + "  (저장소에도 없음)"); continue; }
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                var fi = new FileInfo(from);
                if (!File.Exists(to) || new FileInfo(to).Length != fi.Length || File.GetLastWriteTimeUtc(to) < fi.LastWriteTimeUtc) { File.Copy(from, to, true); copied++; }
            }

            // 5) 흐름의 컷 이름마다 영상이 있는지 (flow.json의 문자열 중 컷 이름 모양)
            //    keep_numbers(번호 보관) · hub_start(장면 시작 표시)는 재생 목록이 아니라 뺌
            var flow = (Newtonsoft.Json.Linq.JContainer)Newtonsoft.Json.Linq.JToken.Parse(File.ReadAllText(Path.Combine(Repo, "Assets/_Project/Data/flow.json")));
            var cutIds = new SortedSet<string>();
            var cutRx = new Regex("^[A-Z]{1,3}[0-9]{0,2}[a-z]{0,2}-[0-9]+[a-z]{0,3}[0-9]?$");
            foreach (var t in flow.Descendants())
            {
                if (t.Path.Contains("keep_numbers") || t.Path.Contains("hub_start")) continue;
                string v = t is Newtonsoft.Json.Linq.JProperty prop ? prop.Name
                    : t.Type == Newtonsoft.Json.Linq.JTokenType.String ? (string)t : null;
                if (v != null && cutRx.IsMatch(v)) cutIds.Add(v);
            }
            foreach (var id in cutIds)
                if (!File.Exists(Path.Combine(dir, "Art/Video/play", id + ".mp4"))) missing.Add($"Art/Video/play/{id}.mp4  (flow.json 컷)");

            // 5-1) 아래 영상 물건 추적: 빌드는 StreamingAssets에서 읽음 (ThoughtObjectTracks)
            string objSrc = Path.Combine(Repo, "Art/Review/thought_objects_1215/thought_objects.json");
            string objDst = Path.Combine(dir, "ADHD_Data/StreamingAssets/thought_objects.json");
            if (File.Exists(objSrc)) { Directory.CreateDirectory(Path.GetDirectoryName(objDst)); File.Copy(objSrc, objDst, true); }
            else missing.Add("Art/Review/thought_objects_1215/thought_objects.json  (물건 추적)");

            // 6) 실행 도우미
            var helper = Path.Combine(Repo, "Tools/exhibit");
            foreach (var f in Directory.GetFiles(helper, "*", SearchOption.AllDirectories))
            {
                var to = Path.Combine(dir, f.Substring(helper.Length + 1));
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                File.Copy(f, to, true);
            }

            log.AppendLine($"ADHD 전시 빌드 점검 {DateTime.Now:yyyy-MM-dd HH:mm}");
            log.AppendLine($"커밋 {Git("rev-parse --short HEAD")}  ·  파일 {need.Count}개 (새로 복사 {copied})  ·  flow.json 컷 {cutIds.Count}개");
            log.AppendLine(missing.Count == 0 ? "빠짐 0 — OK" : $"빠짐 {missing.Count}:");
            foreach (var m in missing) log.AppendLine("  " + m);
            File.WriteAllText(Path.Combine(dir, "BUILD_CHECK.txt"), log.ToString(), new UTF8Encoding(true));
            return missing.Count;
        }

        static void AddTree(SortedSet<string> need, string rel)
        {
            var abs = Path.Combine(Repo, rel);
            if (!Directory.Exists(abs)) return;
            foreach (var f in Directory.GetFiles(abs, "*", SearchOption.AllDirectories))
                if (!f.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) need.Add(Rel(f));
        }

        static string Rel(string abs) => abs.Replace('\\', '/').Substring(Repo.Length + 1);

        static double SizeMb(string dir) =>
            Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length) / 1048576.0;

        static string Git(string args)
        {
            try
            {
                var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("git", args)
                    { WorkingDirectory = Repo, RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true });
                string s = p.StandardOutput.ReadToEnd().Trim(); p.WaitForExit(); return s;
            }
            catch { return "?"; }
        }
    }
}
