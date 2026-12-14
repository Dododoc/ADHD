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
    /// - 창이 열린 동안 전체를 멈춤(아래 영상 · 소리 · 컷 시계 · Time.timeScale=0 → 위 화면 · 흐름). 저장/취소하면 이어짐
    /// - 글은 에디터 창(Editor/MemoWindow.cs)에서 받음: 화면 고르기 · 글칸 · 저장(Enter) · 취소(Esc)
    /// 에디터에서만 켜짐(memoInBuild를 켜면 빌드에서도).
    /// 한글: 이 프로젝트는 새 Input System만 씀(activeInputHandler 1) → 옛 Input.imeCompositionMode · IMGUI TextField의 IME가 안 붙음.
    /// 그래서 Keyboard.SetIMEEnabled(true) + onTextInput(확정 글자) + onIMECompositionChange(조합 중 글자)로 직접 받음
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

        static readonly string[] MemoScreens = { "아래 화면", "위 화면", "둘 다" };
        static readonly string[] MemoScreenIds = { "lower", "upper", "both" };
        int memoScreen;
        string memoComp = "", memoUpper = "";
        bool memoPausedFlow, memoInputHooked;
        float memoPrevTimeScale = 1f;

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
            var k = Keyboard.current; var m = Mouse.current;
            if (MemoOpen)
            {
                return;
            }
            if (k != null && k.tabKey.wasPressedThisFrame) StartCoroutine(MemoGrab(false));
            else if ((k != null && k.backquoteKey.wasPressedThisFrame) || (m != null && m.middleButton.wasPressedThisFrame)) StartCoroutine(MemoGrab(true));
        }

        /// 지금 순간(컷 · 초 · 경로 · 화면)을 붙잡음. 창을 열면 글을 받고, 아니면 바로 저장
        IEnumerator MemoGrab(bool ask)
        {
            memoCut = shownCut ?? "-"; memoSec = soundClock; memoTime = DateTime.Now;
            memoRouteStr = string.Join(" > ", memoRoute);
            memoVideo = shownCut != null ? "Art/Video/play/" + shownCut + ".mp4" : "";
            memoUpper = ReadUpperText();
            if (ask) MemoOpen = true;   // 창 단축키가 같은 틀에 다른 키로 안 새게 먼저 막음 (창은 찍은 뒤 그림)
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            memoPng = tex != null ? tex.EncodeToPNG() : null;
            if (tex != null) Destroy(tex);
            if (ask)
            {
                memoText = ""; memoComp = ""; memoScreen = 0; memoShowBox = true; MemoPause(true);
                // 12/15: 게임 뷰 안 입력은 한글 IME가 안 붙고 에디터 단축키가 먹음 → 에디터 창(Editor/MemoWindow.cs)에서 받음
                if (OpenMemoWindow != null) OpenMemoWindow(this); else { SaveMemo("여기 거슬림"); CloseMemo(); }
            }
            else SaveMemo("여기 거슬림");
        }

        bool memoShowBox;

        /// 찍은 뒤에 멈춤 (먼저 멈추면 화면은 같지만 소리 · 시계가 그 틀에 이미 흘러갔을 수 있어 순서를 지킴)
        void MemoPause(bool on)
        {
            if (on)
            {
                memoPausedFlow = !calibrationPaused;
                if (memoPausedFlow) SetCalibrationPaused(true);   // 아래 영상 멈춤 + 컷 재생 · 소리 시계 멈춤
                memoPrevTimeScale = Time.timeScale; Time.timeScale = 0f;   // 흐름 타이머 · 위 화면
                AudioListener.pause = true;                       // 모든 AudioSource
            }
            else
            {
                AudioListener.pause = false;
                Time.timeScale = memoPrevTimeScale <= 0f ? 1f : memoPrevTimeScale;
                if (memoPausedFlow) SetCalibrationPaused(false);
                memoPausedFlow = false;
            }
        }

        void MemoHookInput(bool on)
        {
            var k = Keyboard.current;
            if (k == null || memoInputHooked == on) return;
            memoInputHooked = on;
            if (on) { k.onTextInput += MemoChar; k.onIMECompositionChange += MemoCompose; k.SetIMEEnabled(true); k.SetIMECursorPosition(new Vector2(40, Screen.height - 120)); }
            else { k.onTextInput -= MemoChar; k.onIMECompositionChange -= MemoCompose; k.SetIMEEnabled(false); }
        }

        void MemoCompose(UnityEngine.InputSystem.LowLevel.IMECompositionString c) => memoComp = c.ToString();

        void MemoChar(char c)
        {
            if (!memoShowBox) return;
            if (c == '\b') { if (memoComp.Length == 0 && memoText.Length > 0) memoText = memoText.Substring(0, memoText.Length - 1); return; }
            if (c == '\r' || c == '\n') { SaveMemo(memoText); CloseMemo(); return; }
            if (c < ' ' || c == 127) return;
            if (memoText.Length < 300) memoText += c;
            memoComp = "";
        }

        /// 위 화면에 지금 떠 있는 안내 문구 (ThoughtView의 hint 글). 못 읽으면 빈 칸
        string ReadUpperText()
        {
            try
            {
                var sb = new StringBuilder();
                foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude))
                {
                    var t = mb.GetType();
                    if (!(t.Name.Contains("Thought") && t.BaseType != null && t.BaseType.Name == "ThoughtView")) continue;
                    var f = t.GetField("hint", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                    var h = f?.GetValue(mb);
                    var txt = h?.GetType().GetProperty("text")?.GetValue(h) as string;
                    if (!string.IsNullOrWhiteSpace(txt)) { if (sb.Length > 0) sb.Append(" / "); sb.Append(txt.Trim().Replace("\n", " ")); }
                }
                return sb.ToString();
            }
            catch { return ""; }
        }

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
                j.Append("\"screen\":\"").Append(MemoScreenIds[memoScreen]).Append("\",");
                j.Append("\"upper\":\"").Append(Esc(memoUpper)).Append("\",");
                j.Append("\"text\":\"").Append(Esc(text)).Append("\",");
                j.Append("\"png\":\"").Append(Esc(png)).Append("\",");
                j.Append("\"video\":\"").Append(Esc(memoVideo)).Append("\",");
                j.Append("\"clip\":[").Append(c0.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(',')
                 .Append((c0 + 3f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append("]}");
                File.AppendAllText(Path.Combine(MemoRoot, "memos.jsonl"), j + "\n", new UTF8Encoding(false));
                string md = Path.Combine(MemoRoot, "memos.md");
                if (!File.Exists(md))
                    File.WriteAllText(md, "# 플레이 중 메모\n\n| 시각 | 화면 | 컷 | 초 | 메모 | 위 화면 문구 | 경로(최근) | 그림 |\n|---|---|---|---|---|---|---|---|\n", new UTF8Encoding(false));
                File.AppendAllText(md, $"| {memoTime:MM-dd HH:mm:ss} | {MemoScreens[memoScreen]} | {memoCut} | {memoSec:0.0} | {text.Replace("|", "/").Replace("\n", " ")} | {memoUpper.Replace("|", "/")} | {memoRouteStr} | {(png == "" ? "" : $"[그림]({png})")} |\n", new UTF8Encoding(false));
                memoCount++;
                memoToast = $"메모 저장됨 ({memoCount})"; memoToastUntil = Time.unscaledTime + 1.5f;
                return png;
            }
            catch (Exception e) { Debug.LogWarning("메모 저장 실패: " + e.Message); memoToast = "메모 저장 실패"; memoToastUntil = Time.unscaledTime + 1.5f; return null; }
            finally { memoCut = null; memoPng = null; memoScreen = 0; }
        }

        static string Safe(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s; }
        static string Esc(string s) => (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "");

        /// 에디터 창이 받아서 띄움 (Editor/MemoWindow.cs가 [InitializeOnLoad]에서 채움). 빌드에는 없음
        public static Action<LowerScreen> OpenMemoWindow;
        public string MemoCut => memoCut;
        public float MemoSec => memoSec;
        public string MemoUpper => memoUpper;
        public static string[] MemoScreenNames => MemoScreens;
        /// 에디터 창의 [저장]
        public void SubmitMemo(string text, int screen) { if (!memoShowBox) return; memoScreen = Mathf.Clamp(screen, 0, 2); SaveMemo(text); CloseMemo(); }
        /// 에디터 창의 [취소] (창을 그냥 닫아도)
        public void CancelMemo() { if (memoShowBox) CloseMemo(); }

        void CloseMemo()
        {
            if (memoShowBox) { MemoHookInput(false); MemoPause(false); }
            memoShowBox = false; MemoOpen = false; memoCut = null; memoPng = null; memoComp = "";
        }

        void OnDisable() { if (memoShowBox) CloseMemo(); }

        void OnGUI()
        {
            if (!MemoEnabled) return;
            GUI.depth = -20000;
            float s = Mathf.Max(1f, Screen.height / 1080f * 0.9f);
            if (memoShowBox)
            {
                var hs = new GUIStyle(GUI.skin.box) { fontSize = Mathf.RoundToInt(18 * s), alignment = TextAnchor.MiddleCenter };
                GUI.Box(new Rect(24 * s, Screen.height - 70 * s, 420 * s, 40 * s), $"멈춤 · 메모 창에 적는 중 ({memoCut} {memoSec:0.0}초)", hs);
            }
            if (memoToast != null && Time.unscaledTime < memoToastUntil)
            {
                var st = new GUIStyle(GUI.skin.box) { fontSize = Mathf.RoundToInt(20 * s), alignment = TextAnchor.MiddleCenter };
                GUI.Box(new Rect(24 * s, Screen.height - 180 * s, 260 * s, 44 * s), memoToast, st);
            }
        }
    }
}
