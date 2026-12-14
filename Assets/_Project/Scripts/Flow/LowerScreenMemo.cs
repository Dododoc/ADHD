using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ADHD.Flow
{
    /// 플레이 중 메모 (12/15). 보다가 거슬리는 순간을 짧게 남김 → Art/Review/memos/ (README.md 참고)
    /// - ` (물결표 키) 또는 마우스 가운데 버튼: 메모 창 (Enter 저장 · Esc 취소). 화면은 누른 순간을 찍어 둠
    /// - Tab: 글 없이 바로 "여기 거슬림" 표시
    /// 에디터에서만 켜짐(memoInBuild를 켜면 빌드에서도). 한글 입력이 되도록 IMGUI TextField를 씀
    public partial class LowerScreen
    {
        [Header("플레이 중 메모 (12/15)")]
        [SerializeField] bool memoInBuild = false;

        /// 메모 창이 열려 있는 동안 다른 단축키(N · R · A …)가 먹지 않게 함
        public static bool MemoOpen { get; private set; }

        readonly List<string> memoRoute = new();
        string memoLastCut;
        string memoText = "", memoCut, memoRouteStr, memoVideo;
        float memoSec;
        DateTime memoTime;
        byte[] memoPng;
        int memoCount;
        string memoToast; float memoToastUntil;
        bool memoFocus;

        bool MemoEnabled => Application.isEditor || memoInBuild;
        static string MemoRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Art", "Review", "memos"));

        void UpdateMemo()
        {
            if (!MemoEnabled) return;
            if (shownCut != memoLastCut)
            {
                memoLastCut = shownCut;
                if (shownCut != null && (memoRoute.Count == 0 || memoRoute[memoRoute.Count - 1] != shownCut)) { memoRoute.Add(shownCut); if (memoRoute.Count > 8) memoRoute.RemoveAt(0); }
            }
            if (MemoOpen) return;
            var k = Keyboard.current; var m = Mouse.current;
            if (k != null && k.tabKey.wasPressedThisFrame) StartCoroutine(MemoGrab(false));
            else if ((k != null && k.backquoteKey.wasPressedThisFrame) || (m != null && m.middleButton.wasPressedThisFrame)) StartCoroutine(MemoGrab(true));
        }

        /// 지금 순간(컷 · 초 · 경로 · 화면)을 붙잡음. 창을 열면 글을 받고, 아니면 바로 저장
        IEnumerator MemoGrab(bool ask)
        {
            memoCut = shownCut ?? "-"; memoSec = soundClock; memoTime = DateTime.Now;
            memoRouteStr = string.Join(" > ", memoRoute);
            memoVideo = shownCut != null ? "Art/Video/play/" + shownCut + ".mp4" : "";
            if (ask) MemoOpen = true;   // 창 단축키가 같은 틀에 다른 키로 안 새게 먼저 막음 (창은 찍은 뒤 그림)
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            memoPng = tex != null ? tex.EncodeToPNG() : null;
            if (tex != null) Destroy(tex);
            if (ask) { memoText = ""; memoFocus = true; memoShowBox = true; }
            else SaveMemo("여기 거슬림");
        }

        bool memoShowBox;

        /// 메모 한 건 저장: PNG + memos.jsonl + memos.md. 저장한 PNG 경로를 돌려줌 (시험용으로도 부름)
        public string SaveMemo(string text)
        {
            try
            {
                if (memoCut == null) { memoCut = shownCut ?? "-"; memoSec = soundClock; memoTime = DateTime.Now; memoRouteStr = string.Join(" > ", memoRoute); memoVideo = shownCut != null ? "Art/Video/play/" + shownCut + ".mp4" : ""; }
                string day = memoTime.ToString("yyyy-MM-dd");
                string dir = Path.Combine(MemoRoot, day);
                Directory.CreateDirectory(dir);
                string stamp = memoTime.ToString("HHmmss");
                string png = "";
                if (memoPng != null)
                {
                    string name = $"{stamp}_{Safe(memoCut)}_{memoSec:0.0}s.png";
                    File.WriteAllBytes(Path.Combine(dir, name), memoPng);
                    png = day + "/" + name;
                }
                text = (text ?? "").Trim();
                if (text.Length == 0) text = "여기 거슬림";
                float c0 = Mathf.Max(0f, memoSec - 1.5f);
                var j = new StringBuilder("{");
                j.Append("\"time\":\"").Append(memoTime.ToString("yyyy-MM-dd HH:mm:ss")).Append("\",");
                j.Append("\"cut\":\"").Append(Esc(memoCut)).Append("\",");
                j.Append("\"sec\":").Append(memoSec.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)).Append(',');
                j.Append("\"route\":\"").Append(Esc(memoRouteStr)).Append("\",");
                j.Append("\"text\":\"").Append(Esc(text)).Append("\",");
                j.Append("\"png\":\"").Append(Esc(png)).Append("\",");
                j.Append("\"video\":\"").Append(Esc(memoVideo)).Append("\",");
                j.Append("\"clip\":[").Append(c0.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(',')
                 .Append((c0 + 3f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append("]}");
                File.AppendAllText(Path.Combine(MemoRoot, "memos.jsonl"), j + "\n", new UTF8Encoding(false));
                string md = Path.Combine(MemoRoot, "memos.md");
                if (!File.Exists(md))
                    File.WriteAllText(md, "# 플레이 중 메모\n\n| 시각 | 컷 | 초 | 메모 | 경로(최근) | 화면 |\n|---|---|---|---|---|---|\n", new UTF8Encoding(false));
                File.AppendAllText(md, $"| {memoTime:MM-dd HH:mm:ss} | {memoCut} | {memoSec:0.0} | {text.Replace("|", "/").Replace("\n", " ")} | {memoRouteStr} | {(png == "" ? "" : $"[그림]({png})")} |\n", new UTF8Encoding(false));
                memoCount++;
                memoToast = $"메모 저장됨 ({memoCount})"; memoToastUntil = Time.unscaledTime + 1.5f;
                return png;
            }
            catch (Exception e) { Debug.LogWarning("메모 저장 실패: " + e.Message); memoToast = "메모 저장 실패"; memoToastUntil = Time.unscaledTime + 1.5f; return null; }
            finally { memoCut = null; memoPng = null; }
        }

        static string Safe(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s; }
        static string Esc(string s) => (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "");

        void CloseMemo() { memoShowBox = false; MemoOpen = false; memoCut = null; memoPng = null; }

        void OnGUI()
        {
            if (!MemoEnabled) return;
            GUI.depth = -20000;
            float s = Mathf.Max(1f, Screen.height / 1080f * 0.9f);
            if (memoShowBox)
            {
                var e = Event.current;
                if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
                { SaveMemo(memoText); memoShowBox = false; MemoOpen = false; e.Use(); return; }
                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { CloseMemo(); e.Use(); return; }
                float w = 720 * s, h = 120 * s;
                var r = new Rect(24 * s, Screen.height - h - 24 * s, w, h);
                GUI.color = new Color(0, 0, 0, 0.75f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
                var head = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(16 * s) };
                GUI.Label(new Rect(r.x + 12 * s, r.y + 8 * s, w - 24 * s, 26 * s), $"메모  ·  {memoCut}  {memoSec:0.0}초   (Enter 저장 · Esc 취소)", head);
                var field = new GUIStyle(GUI.skin.textField) { fontSize = Mathf.RoundToInt(22 * s) };
                GUI.SetNextControlName("MemoField");
                memoText = GUI.TextField(new Rect(r.x + 12 * s, r.y + 44 * s, w - 24 * s, 56 * s), memoText, 300, field);
                if (memoFocus && e.type == EventType.Repaint) { GUI.FocusControl("MemoField"); memoFocus = false; }
                else if (memoFocus) GUI.FocusControl("MemoField");
            }
            if (memoToast != null && Time.unscaledTime < memoToastUntil)
            {
                var st = new GUIStyle(GUI.skin.box) { fontSize = Mathf.RoundToInt(20 * s), alignment = TextAnchor.MiddleCenter };
                GUI.Box(new Rect(24 * s, Screen.height - 180 * s, 260 * s, 44 * s), memoToast, st);
            }
        }
    }
}
