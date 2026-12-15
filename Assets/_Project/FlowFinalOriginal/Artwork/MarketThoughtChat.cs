// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(MeshRenderer))]
public sealed partial class MarketThoughtChat : MonoBehaviour
{
    static readonly string[] Questions = {
        "최근 마트나 편의점에서 산 물건은?", "어릴 때 좋아했던 장난감은?",
        "가장 좋아하는 캐릭터는?", "친구와 캠핑 가면 가장 기대되는 건?"
    };
    static readonly string[] Examples = { "치약", "파워레인저", "푸앙이", "별 보기" };
    // 12/8: 체험 전 설문을 없앰 (꺼 두면 입력 창 없이 바로 시작하고, 답 자리에 화면 속 물건이 들어감). 켜면 원래 설문 그대로
    [SerializeField] bool surveyEnabled = false;
    static readonly string[] NoSurvey = { "라면 1+1", "어릴 때 갖고 놀던 블록", "고양이 캔맥주", "별 보기" };
    readonly List<string> answers = new List<string>();
    UpperProjectionParticles art;
    UIDocument document;
    PanelSettings settings;
    Font font;
    VisualElement transcript;
    TextField field;
    Button send, mode;
    Label helper;
    Keyboard keyboard;
    bool direct = true, composing, done, pending;
    string activeKeys = "", activeText = "";
    int activeStart;
    int compositionEnded = -100;
    // 12/16: 위 화면 문구는 늘 화면 속 물건으로 고정 (설문 답을 끌어오지 않음)
    public string Answer(int i) => NoSurveyAnswer(i);
    internal static string NoSurveyAnswer(int i) => NoSurvey[i];

    void Awake()
    {
        if (!surveyEnabled) { done = true; return; }
        art = GetComponent<UpperProjectionParticles>();
        if (art != null) art.enabled = false;
        font = MarketLettering.GetFont();
        var ui = new GameObject("마트 설문");
        ui.transform.SetParent(transform, false);
        settings = ScriptableObject.CreateInstance<PanelSettings>();
        settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("MarketPanelTheme");
        settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        settings.referenceResolution = new Vector2Int(1280, 720);
        settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        settings.match = 1f;
        document = ui.AddComponent<UIDocument>();
        document.panelSettings = settings;
        BuildPanel();
        UpdateProjectionLayout();
    }

    static Color Gray(float n) => new Color(n,n,n);
    static Label Line(string text, int size, Color color)
    {
        var label = new Label(text);
        label.style.fontSize = size;
        label.style.color = color;
        label.style.unityFontStyleAndWeight = FontStyle.Bold;
        label.style.whiteSpace = WhiteSpace.Normal;
        return label;
    }
    static Button Control(string text, Action action)
    {
        var button = new Button(action) { text = text };
        button.style.fontSize = 17;
        button.style.color = Gray(.94f);
        button.style.backgroundColor = Gray(.16f);
        button.style.paddingLeft = button.style.paddingRight = 15;
        button.style.height = 44;
        return button;
    }
    void BuildPanel()
    {
        var root = document.rootVisualElement;
        root.style.flexGrow = 0;
        // The viewport determines full-screen authoring vs. upper-half integration.
        root.style.alignItems = Align.Center;
        root.style.justifyContent = Justify.Center;
        root.style.backgroundColor = Gray(.035f);
        root.style.unityFontDefinition = FontDefinition.FromFont(font);
        var column = new VisualElement();
        column.style.width = Length.Percent(78);
        column.style.maxWidth = 780;
        root.Add(column);
        column.Add(Line("마트에 들어가기 전", 35, Color.white));
        var sub = Line("입력한 답은 이번 재생 화면에 표시돼요. 이름이나 연락처는 적지 말아 주세요.", 17, Gray(.67f));
        sub.style.marginBottom = 18;
        column.Add(sub);
        transcript = new VisualElement();
        column.Add(transcript);
        var row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.Center;
        row.style.marginTop = 10;
        column.Add(row);
        field = new TextField { maxLength = 64, multiline = false, isDelayed = false };
        field.style.flexGrow = 1;
        field.style.minWidth = 90;
        field.style.height = 46;
        field.style.fontSize = 22;
        field.style.unityFontDefinition = FontDefinition.FromFont(font);
        row.Add(field);
        var editable = field.Q(className: TextField.inputUssClassName);
        if (editable != null)
        {
            editable.style.flexGrow = 1;
            editable.style.color = Color.white;
            editable.style.backgroundColor = Gray(.14f);
            editable.style.paddingLeft = 12;
            editable.style.unityTextAlign = TextAnchor.MiddleLeft;
        }
        field.RegisterValueChangedCallback(e => {
            if (direct && !composing) ComposeEdit(e.previousValue ?? "", e.newValue ?? "");
            UpdateHint();
        });
        field.RegisterCallback<KeyDownEvent>(e => {
            if (e.keyCode != KeyCode.Return && e.keyCode != KeyCode.KeypadEnter) return;
            if (composing || Time.frameCount <= compositionEnded + 1) return;
            QueueSubmit();
            e.StopImmediatePropagation();
        }, TrickleDown.TrickleDown);
        send = Control("보내기", QueueSubmit);
        row.Add(send);
        helper = Line("", 17, Gray(.77f));
        helper.style.minHeight = 29;
        column.Add(helper);
        mode = Control("영문 키로 한글 입력", () => {
            direct = !direct;
            activeKeys = activeText = "";
            UpdateHint(); Refocus();
        });
        mode.style.alignSelf = Align.FlexStart;
        mode.style.height = 32;
        mode.style.fontSize = 14;
        column.Add(mode);
        Refresh();
    }
    void Refocus()
    {
        field.schedule.Execute(() => {
            if(done) return;
            field.Focus();
            keyboard?.SetIMEEnabled(true);
        });
    }
    void Refresh()
    {
        transcript.Clear();
        for (int i=0;i<=answers.Count && i<Questions.Length;i++)
        {
            var question = Line(Questions[i],20,Gray(.90f));
            question.style.marginTop = 6;
            transcript.Add(question);
            if (i >= answers.Count) break;
            var reply = Line(answers[i],20,Gray(.74f));
            reply.style.alignSelf = Align.FlexEnd;
            transcript.Add(reply);
        }
        send.text = answers.Count == 3 ? "입장하기" : "보내기";
        activeKeys = activeText = "";
        field.SetValueWithoutNotify("");
        UpdateHint(); Refocus();
    }
    void UpdateHint()
    {
        if (helper == null || done) return;
        helper.text = "예시   " + Examples[answers.Count] + "   ·   비워 두면 예시가 들어가요.";
        if (mode != null && mode.parent != null) mode.RemoveFromHierarchy();
    }
    void ComposeEdit(string before, string after)
    {
        int start = 0;
        while(start < before.Length && start < after.Length && before[start] == after[start]) start++;
        int end = 0;
        while(end < before.Length-start && end < after.Length-start &&
            before[before.Length-1-end] == after[after.Length-1-end]) end++;
        string inserted = after.Substring(start,after.Length-start-end);
        bool append = activeKeys.Length > 0 && start == activeStart+activeText.Length
            && before.Length-start == end;
        bool undoKey = activeKeys.Length > 0 && inserted.Length == 0 &&
            start+1 == activeStart+activeText.Length && before.Length-after.Length == 1;
        if(undoKey) activeKeys=activeKeys.Substring(0,activeKeys.Length-1);
        else
        {
            if(inserted.Length == 0 || !System.Array.TrueForAll(inserted.ToCharArray(),
                c => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')))
            {
                activeKeys = activeText = "";
                return;
            }
            if(!append) { activeStart=start; activeKeys=""; }
            activeKeys += inserted;
        }
        activeText = KoreanKeys.Compose(activeKeys);
        string value = after.Substring(0,activeStart) + activeText + after.Substring(after.Length-end);
        int cursor=activeStart+activeText.Length;
        field.SetValueWithoutNotify(value);
        field.SelectRange(cursor,cursor);
    }
    void QueueSubmit()
    {
        if (pending || done) return;
        // Read the committed value on the next panel update, including a final IME syllable.
        pending = true;
        field.schedule.Execute(() => {
            pending = false;
            if (done || composing) { Refocus(); return; }
            string answer = field.value.Trim();
            if (answer.Length > 20) answer = answer.Substring(0,20).TrimEnd();
            answers.Add(answer.Length == 0 ? Examples[answers.Count] : answer);
            if (answers.Count < Questions.Length) { Refresh(); return; }
            done = true;
            Unbind();
            document.gameObject.SetActive(false);
            if (art != null) art.enabled = true;
        });
    }
    void Update()
    {
        UpdateProjectionLayout();
        if (done || keyboard == Keyboard.current) return;
        Unbind();
        keyboard = Keyboard.current;
        if(keyboard == null) return;
        keyboard.onIMECompositionChange += Composition;
        keyboard.SetIMEEnabled(true);
    }
    Rect configuredViewport = new Rect(-1,-1,-1,-1);
    void UpdateProjectionLayout()
    {
        if (settings == null || document == null) return;
        Rect viewport = art != null && art.CompanionCamera != null
            ? art.CompanionCamera.rect : new Rect(0,0,1,1);
        if (viewport == configuredViewport) return;
        configuredViewport = viewport;
        settings.referenceResolution = new Vector2Int(
            Mathf.RoundToInt(1280 * ThoughtFringe.WidthRatio / Mathf.Max(.01f,viewport.width)),
            Mathf.RoundToInt(720 / Mathf.Max(.01f,viewport.height)));
        var root = document.rootVisualElement;
        root.style.position = Position.Absolute;
        root.style.left = Length.Percent(viewport.x * 100);
        root.style.top = Length.Percent((1 - viewport.yMax) * 100);
        root.style.width = Length.Percent(viewport.width * 100);
        root.style.height = Length.Percent(viewport.height * 100);
    }

    void Composition(IMECompositionString value)
    {
        if(composing && value.Count == 0) compositionEnded = Time.frameCount;
        composing = value.Count != 0;
    }
    void Unbind()
    {
        if(keyboard != null) keyboard.onIMECompositionChange -= Composition;
        keyboard = null;
        composing = false;
    }
    void OnDestroy()
    {
        Unbind();
        if (document != null) Destroy(document.gameObject);
        if (settings != null) Destroy(settings);
    }
}
}
