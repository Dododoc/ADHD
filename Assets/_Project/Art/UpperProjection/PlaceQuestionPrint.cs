using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

internal sealed class PlaceQuestionPrint : IDisposable
{
    const float LeaveSeconds = .14f;
    const float EnterSeconds = .38f;
    const int SheetHeight = 64;
    readonly Dictionary<string, Texture2D[]> prints = new Dictionary<string, Texture2D[]>();
    readonly List<Vector3> marks = new List<Vector3>();
    readonly MarketLettering face;
    MindSpaceSurvey.Question current, previous;
    float changedAt;

    public PlaceQuestionPrint(MarketLettering face)
    {
        this.face = face;
        var alphabet = new StringBuilder(MindSpaceSurvey.Instruction);
        alphabet.Append(MindSpaceSurvey.PreviewInstruction);
        foreach (var page in MindSpaceSurvey.Questions)
        {
            alphabet.Append(page.Prompt);
            foreach (string option in page.Options) alphabet.Append(option);
        }
        face.Cache(alphabet.ToString());
    }

    Texture2D[] Print(string text)
    {
        if (prints.TryGetValue(text, out var sheets)) return sheets;
        marks.Clear();
        face.Typeset(marks, text, Vector2.zero, 44, 1400);
        float extent = 0f;
        foreach (Vector3 mark in marks) extent = Mathf.Max(extent, Mathf.Abs(mark.x));
        int width = Mathf.Max(8, Mathf.CeilToInt(2f * extent) + 6);
        var layers = new[] { new Color32[width * SheetHeight], new Color32[width * SheetHeight] };
        for (int i = 0; i < marks.Count; i++)
        {
            Vector2 at = (Vector2)marks[i] + new Vector2(width * .5f, SheetHeight * .5f);
            Color32[] ink = layers[i % 3 == 1 ? 1 : 0];
            for (int y = Mathf.Max(0, Mathf.FloorToInt(at.y - 1.3f)); y <= Mathf.Min(SheetHeight - 1, Mathf.CeilToInt(at.y + 1.3f)); y++)
            for (int x = Mathf.Max(0, Mathf.FloorToInt(at.x - 1.3f)); x <= Mathf.Min(width - 1, Mathf.CeilToInt(at.x + 1.3f)); x++)
            {
                float distance = Vector2.Distance(new Vector2(x + .5f, y + .5f), at);
                byte alpha = (byte)(255 * Mathf.Clamp01(1.63f - distance));
                int index = y * width + x;
                if (alpha > ink[index].a) ink[index] = new Color32(255, 255, 255, alpha);
            }
        }
        sheets = new Texture2D[2];
        for (int i = 0; i < sheets.Length; i++)
        {
            var sheet = new Texture2D(width, SheetHeight, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave
            };
            sheet.SetPixels32(layers[i]);
            sheet.Apply(false, true);
            sheets[i] = sheet;
        }
        prints.Add(text, sheets);
        return sheets;
    }

    internal void Draw(Camera camera, MindSpaceSurvey survey, int hover, float dwell)
    {
        if (!camera || survey == null || Event.current.type != EventType.Repaint) return;
        if (current != survey.Page)
        {
            previous = current;
            current = survey.Page;
            changedAt = Time.unscaledTime;
            Print(current.Prompt);
            foreach (string option in current.Options) Print(option);
        }
        float age = Time.unscaledTime - changedAt;
        bool leaving = previous != null && age < LeaveSeconds;
        var visible = leaving ? previous : current;
        float amount = leaving ? 1f - age / LeaveSeconds :
            Mathf.Clamp01((age - (previous != null ? LeaveSeconds : 0f)) / EnterSeconds);
        float fade = Mathf.SmoothStep(0f, 1f, amount);
        Rect view = camera.pixelRect;
        view.y = Screen.height - view.yMax;
        Color previousColor = GUI.color;
        GUI.BeginGroup(view);
        try
        {
            bool previewingAnswer = survey.Stage == 1 || survey.Stage == 2;
            GUI.color = new Color(0f, 0f, 0f, previewingAnswer ? .22f : .44f);
            GUI.DrawTexture(new Rect(0f, 0f, view.width, view.height), Texture2D.whiteTexture);
            DrawLine(view, visible.Prompt, new Vector2(.5f, .74f), .054f, .88f, fade, .97f, 0, false, 0f);
            for (int i = 0; i < visible.Options.Length; i++)
            {
                bool focused = !leaving && i == hover;
                DrawLine(view, visible.Options[i], visible.Center(i), .041f, .256f, fade,
                    focused ? 1f : .86f, i + 1, focused, Mathf.Clamp01(dwell));
            }
            string instruction = previewingAnswer ? MindSpaceSurvey.PreviewInstruction : MindSpaceSurvey.Instruction;
            DrawLine(view, instruction, new Vector2(.5f, .14f), .026f, .76f,
                1f, .72f, 0, false, 0f);
        }
        finally
        {
            GUI.EndGroup();
            GUI.color = previousColor;
        }
    }

    void DrawLine(Rect view, string text, Vector2 anchor, float fontHeight, float maxWidth, float fade,
        float opacity, int row, bool focused, float dwell)
    {
        Texture2D[] sheet = Print(text);
        float scale = Mathf.Min(view.height * fontHeight / 44f, view.width * maxWidth / sheet[0].width);
        Vector2 size = new Vector2(sheet[0].width, SheetHeight) * scale;
        float t = Time.unscaledTime;
        Vector2 centre = new Vector2(view.width * anchor.x, view.height * (1f - anchor.y));
        centre.y += (1f - fade) * size.y * .13f;
        centre.y += Mathf.Sin(.54f * t + row) * size.y * .026f;
        Color tint = focused ? new Color(1f, .87f, .69f) : new Color(.97f, .94f, .89f);
        for (int i = 0; i < sheet.Length; i++)
        {
            Vector2 drift = new Vector2(Mathf.Cos(.61f * t + row), Mathf.Sin(.54f * t + row));
            drift *= i * scale * (1.1f + 6f * (1f - fade)) * (focused ? 1f - dwell : 1f);
            tint.a = opacity * fade * (i == 1 && row > 0 ? Mathf.Lerp(.72f, 1f, focused ? dwell : 0f) : 1f);
            GUI.color = tint;
            GUI.DrawTexture(new Rect(centre + drift - size * .5f, size), sheet[i]);
        }
        if (focused)
        {
            GUI.color = new Color(1f, .79f, .55f, .86f * fade);
            GUI.DrawTexture(new Rect(centre.x - size.x * .42f, centre.y + size.y * .51f,
                size.x * .84f * dwell, Mathf.Max(1f, scale * 1.4f)), Texture2D.whiteTexture);
        }
    }

    public void Dispose()
    {
        foreach (Texture2D[] sheet in prints.Values)
            foreach (Texture2D texture in sheet)
                if (texture) UnityEngine.Object.Destroy(texture);
        prints.Clear();
    }
}
