using ADHD.Flow;
using UnityEditor;
using UnityEngine;

/// 12/15 플레이 중 메모 창. 게임 뷰에서 ` (또는 마우스 가운데)를 누르면 LowerScreen이 화면을 찍고 전체를 멈춘 뒤 이 창을 띄움.
/// 에디터 IMGUI 글칸은 Windows 한글 IME를 받고, 포커스가 여기 있으면 에디터 단축키도 안 먹음.
/// 저장(Enter) · 취소(Esc) → 창을 닫고 게임 뷰로 돌아가 이어서 재생
[InitializeOnLoad]
public class MemoWindow : EditorWindow
{
    static MemoWindow() { LowerScreen.OpenMemoWindow = Open; }

    LowerScreen target;
    string text = "";
    int screen;
    bool focusField, done;

    static void Open(LowerScreen ls)
    {
        var w = CreateInstance<MemoWindow>();
        w.target = ls; w.text = ""; w.screen = 0; w.focusField = true;
        w.titleContent = new GUIContent("메모");
        var main = EditorGUIUtility.GetMainWindowPosition();
        var size = new Vector2(560, 170);
        w.position = new Rect(main.x + (main.width - size.x) / 2, main.y + main.height - size.y - 120, size.x, size.y);
        w.ShowUtility();
        w.Focus();
    }

    /// 시험용: 글을 넣고 저장 (eval에서 부름)
    public static bool TestSubmit(string t, int scr)
    {
        foreach (var w in Resources.FindObjectsOfTypeAll<MemoWindow>()) { w.text = t; w.screen = scr; w.Submit(); return true; }
        return false;
    }

    void OnGUI()
    {
        if (target == null) { Close(); return; }
        var e = Event.current;
        if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)) { Submit(); e.Use(); return; }
        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { Cancel(); e.Use(); return; }

        EditorGUILayout.LabelField($"멈춤 · 컷 {target.MemoCut}  {target.MemoSec:0.0}초", EditorStyles.boldLabel);
        if (!string.IsNullOrEmpty(target.MemoUpper)) EditorGUILayout.LabelField("위 화면: " + target.MemoUpper, EditorStyles.miniLabel);
        screen = GUILayout.Toolbar(screen, LowerScreen.MemoScreenNames);
        GUI.SetNextControlName("MemoText");
        var st = new GUIStyle(EditorStyles.textField) { fontSize = 16 };
        text = EditorGUILayout.TextField(text, st, GUILayout.Height(30));
        if (focusField) { EditorGUI.FocusTextInControl("MemoText"); focusField = false; }
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("저장 (Enter)", GUILayout.Height(26))) Submit();
        if (GUILayout.Button("취소 (Esc)", GUILayout.Height(26))) Cancel();
        GUILayout.EndHorizontal();
    }

    void Submit() { if (done) return; done = true; if (target != null) target.SubmitMemo(text, screen); Finish(); }
    void Cancel() { if (done) return; done = true; if (target != null) target.CancelMemo(); Finish(); }

    void Finish()
    {
        Close();
        EditorApplication.delayCall += () => EditorApplication.ExecuteMenuItem("Window/General/Game");   // 게임 뷰로 포커스
    }

    void OnDestroy() { if (!done && target != null) target.CancelMemo(); }
}
