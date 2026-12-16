using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// The decision happens before the visual transition. Default is always inactive.
internal readonly struct SurveyWordBurst
{
    internal const float Duration = .58f;
    readonly int token;
    readonly float started;
    internal readonly Vector2 Center;
    internal bool Active => token > 0;
    internal int Option => token - 1;
    internal SurveyWordBurst(int option,Vector2 center,float now)
    {
        token = option + 1;
        Center = center;
        started = now;
    }
    internal bool Finished(float now) => Active && now >= started + Duration;
    internal float Progress(float now) => Active ? Mathf.Clamp01((now - started) / Duration) : -1f;
}

internal sealed class PlaceQuestionPrint : IDisposable
{
    const float LeaveSeconds = .14f;
    const float EnterSeconds = .38f;
    const int SheetHeight = 64;
    readonly Dictionary<string, Texture2D[]> prints = new Dictionary<string, Texture2D[]>();
    readonly List<Vector3> marks = new List<Vector3>();
    readonly MarketLettering face;
    readonly string alphabet;
    CampDotType branchType;
    GUIStyle hint;
    bool legacyCached;
    MindSpaceSurvey.Question current, previous;
    float changedAt;
    readonly float[] gathered = new float[6];
    bool releasedPage;

    public PlaceQuestionPrint(MarketLettering face, bool rehearsal = false)
    {
        this.face = face;
        var alphabet = new StringBuilder();
        alphabet.Append(MindSpaceSurvey.Instruction(true, false));
        alphabet.Append(MindSpaceSurvey.Instruction(true, true));
        alphabet.Append(MindSpaceSurvey.Instruction(false, false));
        alphabet.Append(MindSpaceSurvey.Instruction(false, true));
        alphabet.Append(MindSpaceSurvey.ReviewInstruction(true));
        alphabet.Append(MindSpaceSurvey.ReviewInstruction(false));
        foreach (var page in MindSpaceSurvey.Questions)
        {
            alphabet.Append(page.Prompt);
            foreach (string option in page.Options) alphabet.Append(option);
        }
        // The exhibition and comparison scenes have different follow-up text.
        if (rehearsal)
            foreach (var page in FlowFinalOriginal.MindSpaceSurvey.Questions)
            {
                alphabet.Append(page.Prompt);
                foreach (string option in page.Options) alphabet.Append(option);
            }
        this.alphabet = alphabet.ToString();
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

    internal void Draw(Camera camera, MindSpaceSurvey survey, int hover, float dwell, bool gaze, float release)
    {
        if (!camera || survey == null || Event.current.type != EventType.Repaint) return;
        if (survey.ReviewRequired || gaze)
            branchType ??= new CampDotType(face, alphabet, surveyInk: true);
        else if (!legacyCached)
        {
            face.Cache(alphabet);
            legacyCached = true;
        }
        if (current != survey.Page || (releasedPage && release < 0))
        {
            // A released page is already gone. Do not flash the old words back in.
            previous = releasedPage ? null : current;
            Array.Clear(gathered,0,gathered.Length);
            current = survey.Page;
            changedAt = Time.unscaledTime;
        }
        releasedPage = release >= 0;
        float age = Time.unscaledTime - changedAt;
        bool leaving = previous != null && age < LeaveSeconds;
        var visible = leaving ? previous : current;
        float amount = leaving ? 1f - age / LeaveSeconds :
            Mathf.Clamp01((age - (previous != null ? LeaveSeconds : 0f)) / EnterSeconds);
        float fade = Mathf.SmoothStep(0f, 1f, amount);
        Rect view = camera.pixelRect;
        view.y = Screen.height - view.yMax;
        Color previousColor = GUI.color;
        if (survey.ReviewRequired || gaze)
        {
            try { DrawBranchQuestion(view, visible, survey.Stage, leaving ? -1 : hover, dwell, gaze, fade, survey.ReviewRequired,release); }
            finally { GUI.color = previousColor; }
            return;
        }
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
                DrawLine(view, visible.Options[i], visible.Center(i, gaze), gaze ? .048f : .041f, gaze && visible.Options.Length == 6 ? .136f : .256f, fade,
                    focused ? 1f : .86f, i + 1, focused, Mathf.Clamp01(dwell));
            }
            string instruction = MindSpaceSurvey.Instruction(gaze, previewingAnswer);
            DrawLine(view, instruction, new Vector2(.5f, .14f), .026f, .76f,
                1f, .72f, 0, false, 0f);
        }
        finally
        {
            GUI.EndGroup();
            GUI.color = previousColor;
        }
    }

    internal void DrawRehearsal(Camera camera, MindSpaceSurvey.Question page, int stage,
        int hover, float dwell, float release)
    {
        if (!camera || page == null || Event.current.type != EventType.Repaint) return;
        branchType ??= new CampDotType(face, alphabet, surveyInk: true);
        if (current != page)
        {
            current = page;
            changedAt = Time.unscaledTime;
            Array.Clear(gathered,0,gathered.Length);
        }
        Rect view = page.AcrossWall ? new Rect(0, 0, Screen.width, Screen.height) : camera.pixelRect;
        view.y = Screen.height - view.yMax;
        Color saved = GUI.color;
        float fade = Mathf.SmoothStep(0,1,(Time.unscaledTime-changedAt)/EnterSeconds);
        // Use exactly the same bounded two-axis regions as Stream.Feed. The
        // decision is made there, so the page never requests a second action.
        try { DrawBranchQuestion(view,page,stage,hover,dwell,true,fade,true,release,true); }
        finally { GUI.color = saved; }
    }

    void DrawBranchQuestion(Rect view, MindSpaceSurvey.Question page, int stage, int hover,
        float dwell, bool gaze, float fade, bool reviewed, float release, bool rehearsal=false)
    {
        float rest = 1f - Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.08f,.79f,release));
        GUI.color = new Color(0, 0, 0, stage == 1 || stage == 2 ? .28f : .54f);
        // The FlowFinal landscape continues below the calibrated question area.
        var backdrop = view;
        if (rehearsal) backdrop.yMax = Screen.height;
        GUI.DrawTexture(backdrop, Texture2D.whiteTexture);
        Vector2 prompt = Anchor(view, new Vector2(.5f, page.PromptY));
        float typeHeight = page.AcrossWall ? view.height * .5f : view.height;
        DrawBranchLine(page.Prompt, prompt, typeHeight * (page.Wall ? .069f : .056f),
            view.width * .86f, 1f, .91f * fade * rest, 0f, 0f, clarity: page.Wall ? 1f : 0f);

        bool six = page.Options.Length == 6;
        for (int i = 0; i < page.Options.Length; i++)
        {
            bool focused = i == hover;
            bool releasing = focused && release >= 0;
            // Smooth the drawing only, never the dwell clock or the chosen answer.
            float target = focused ? Mathf.Lerp(.14f,1f,dwell) : 0f;
            float rate = target > gathered[i] ? 18f : 8f;
            gathered[i] = releasing ? 1f : Mathf.Lerp(gathered[i],target,1f-Mathf.Exp(-rate*Time.unscaledDeltaTime));
            float settle = gathered[i];
            float em = typeHeight * (six ? .074f : .060f);
            if (page.Wall) em *= 1.18f;
            float width = view.width * (six && gaze ? .138f : .268f);
            // Most grains already define the word. The same outer grains settle as dwell accrues.
            float assembly = Mathf.Lerp(page.Wall ? (six ? .942f : .967f) : .47f, 1f, settle);
            float opacity = Mathf.Lerp(.86f,1f,settle) * (releasing ? 1f : rest);
            Rect area = page.EntryRegion(i,gaze,reviewed);
            Rect field = new Rect(Anchor(view,new Vector2(area.xMin,area.yMax)),Vector2.Scale(area.size,view.size));
            Vector2 center = Anchor(view,page.Center(i,gaze));
            // Fit the complete typeset line inside the entry area. Its edges
            // guide the drifting specks only. They must never cut a syllable.
            width = Mathf.Min(width,field.width * .95f);
            float scatter = Mathf.Min(typeHeight*.21f,.94f*Mathf.Min(center.x-view.xMin,view.xMax-center.x));
            DrawBranchLine(page.Options[i],center,em,width,assembly,opacity*fade,settle,
                Mathf.Lerp(.30f,.05f,settle),field,releasing ? release : -1f,scatter,page.Wall ? (six ? .72f : 1f) : 0f);
        }
        if (rehearsal) return;
        hint ??= new GUIStyle(GUI.skin.label) { font = MarketLettering.GetFont(),
            alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip, wordWrap = true };
        hint.fontSize = Mathf.Max(11, Mathf.RoundToInt(view.height * .027f));
        hint.normal.textColor = new Color(.81f, .79f, .74f, .88f * rest * fade);
        GUI.color = Color.white;
        GUI.Label(new Rect(view.x + view.width * .08f, view.y + view.height * .81f,
            view.width * .84f, view.height * .10f), reviewed ? MindSpaceSurvey.ReviewInstruction(gaze) :
            MindSpaceSurvey.Instruction(gaze, stage == 1 || stage == 2), hint);
    }

    static Vector2 Anchor(Rect view, Vector2 uv) =>
        view.position + Vector2.Scale(new Vector2(uv.x, 1f - uv.y), view.size);

    internal void DrawReviewedWord(Rect rect, string word)
    {
        Color previousColor = GUI.color;
        try { DrawBranchLine(word, rect.center, rect.height * .245f, rect.width * .94f, 1f, 1f, 1f, .04f); }
        finally { GUI.color = previousColor; }
    }

    void DrawBranchLine(string text, Vector2 center, float emPixels, float maxWidth,
        float assembly, float alpha, float focus, float motion, Rect? field = null, float burst=-1f, float scatter=0f, float clarity=0f)
    {
        if (alpha <= 0f) return;
        // Both the in-place word and its confirmation reuse one cached, resolution-independent mesh.
        const int em = 44;
        var label = branchType.Get(text, em, 1500);
        float scale = Mathf.Min(emPixels / em, maxWidth / label.Size.x);
        Vector2 size = label.Size * scale;
        var rect = new Rect(center - size * .5f, size);
        // A negative survey signal draws a soft underprint from the cached
        // glyph points. The landscape stays visible between words and letters.
        if (clarity > 0 && burst < 0)
            label.PaintFloating(rect,assembly,alpha,focus,-clarity,motion,field);
        if (label.PaintFloating(rect,assembly,alpha,focus,clarity,motion,field,burst,scatter)) return;
        if (burst >= 0f)
        {
            float u=Mathf.SmoothStep(0,1,burst);
            rect.size *= 1f + .45f*u;
            rect.center = center;
            alpha *= 1f-u;
        }
        GUI.color = new Color(.96f, .90f, .80f, alpha);
        GUI.DrawTexture(rect, label.Texture);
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
        branchType?.Dispose();
    }
}
