using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class UpperProjectionParticles
{
    [SerializeField] GazeChoiceSettings gazeChoiceSettings = new GazeChoiceSettings();
    readonly GazeChoice visitorChoice = new GazeChoice();
    readonly GazeChoiceOverlay choiceOverlay = new GazeChoiceOverlay();
    GazeChoiceSample choiceObservation;
    bool requireExplicitChoice;

    internal bool RequireExplicitChoice
    {
        get => requireExplicitChoice;
        set
        {
            if (requireExplicitChoice == value) return;
            requireExplicitChoice = value;
            if (openingSurvey != null) openingSurvey.ReviewRequired = value;
            ResetGazeChoice();
            if (campChapter != null) campChapter.RequireExplicitChoice = value;
        }
    }

    internal void ResetGazeChoice()
    {
        surveyBurst = default;
        visitorChoice.Reset();
        choiceObservation = default;
        dwellWord = openingOption = -1;
        dwellStart = focusSince = -1f;
        openingHold = 0;
        surveyDwell.Reset();
        if (campChapter != null) campChapter.ResetVisitorChoice();
    }

    internal void SetChoiceObservation(Vector2 upperViewport, bool valid, double captureTime)
    {
        choiceObservation = new GazeChoiceSample(upperViewport, valid, captureTime);
        if (campChapter != null) campChapter.ChoiceObservation = choiceObservation;
    }

    internal string GazeChoiceStatus => campChapter != null && campChapter.IsChoosing ?
        campChapter.ChoiceStatus : visitorChoice.Option < 0 ? visitorChoice.Status :
        $"{visitorChoice.Status} · {VisitorLabel} · {visitorChoice.Seconds:F1}초";

    string VisitorLabel => openingWaiting ? openingSurvey.Options[visitorChoice.Option] :
        CompanionMainText(visitorChoice.Option);

    internal static GazeChoiceSample ChoiceInput(Camera camera, bool eyeMode, GazeChoiceSample raw, double now)
    {
        if (eyeMode) return raw;
        if (!camera || !Application.isFocused || Mouse.current == null) return default;
        Vector2 screen = Mouse.current.position.ReadValue();
#if !UNITY_EDITOR
        Vector3 display = Display.RelativeMouseAt(screen);
        if (display != Vector3.zero)
        {
            if ((int)display.z != camera.targetDisplay) return default;
            screen = display;
        }
#endif
        return new GazeChoiceSample(camera.ScreenToViewportPoint(screen), camera.pixelRect.Contains(screen), now);
    }

    internal static bool MousePressed(bool eyeMode) =>
        !eyeMode && Application.isFocused && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

    int ReadSurveyChoice(float now)
    {
#if UNITY_EDITOR
        // The operator's validation run collects a separate answer after a complete trial.
        if (CheckSurvey && visitorChoice.Locked >= 0)
        {
            openingOption = visitorChoice.Locked;
            openingHold = OpeningHoldSeconds;
            return -1;
        }
#endif
        double clock = Time.realtimeSinceStartupAsDouble;
        var sample = ChoiceInput(projectionCamera, UsesGazePointer, choiceObservation, clock);
        var hit = default(GazeChoiceHit);
        if (sample.Valid && now >= nextOpeningPageAt)
            hit = openingSurvey.ChoiceAt(sample.Position,visitorChoice.Option,UsesGazePointer);
        int picked = visitorChoice.Step(sample,hit,OpeningHoldSeconds,!UsesGazePointer,MousePressed(UsesGazePointer),clock,gazeChoiceSettings);
        openingOption = picked >= 0 ? picked : visitorChoice.Option;
        openingHold = picked >= 0 ? OpeningHoldSeconds : visitorChoice.Seconds;
        return picked;
    }

    void ReadMarketChoice(float now)
    {
        double clock = Time.realtimeSinceStartupAsDouble;
        var sample = ChoiceInput(projectionCamera, UsesGazePointer, choiceObservation, clock);
        var hit = default(GazeChoiceHit);
        if (sample.Valid && visitorChoice.Locked < 0)
        {
            Vector2 at = new Vector2(sample.Position.x, 1f - sample.Position.y);
            float age = properties.GetFloat("_ThoughtAge");
            for (int i = 0; i < thoughtOffsets.Length; i++)
            {
                if (FieldBounds(i).size.x <= 0 || age < MarketReadableAt(i)) continue;
                Rect rect = ThoughtViewportBounds(DriftingBounds(i));
                rect = Rect.MinMaxRect(rect.xMin-.009f,rect.yMin-.016f,rect.xMax+.009f,rect.yMax+.016f);
                hit.Include(i,at,rect,new Vector2(.012f,.023f),visitorChoice.Option);
            }
        }
        int picked = visitorChoice.Step(sample,hit,DwellDuration,!UsesGazePointer,MousePressed(UsesGazePointer),clock,gazeChoiceSettings);
        int current = visitorChoice.Option;
        if (current >= 0 && current != dwellWord) CompanionMartHover?.Invoke(current, BranchForWord(current));
        dwellWord = current;
        if (picked >= 0) BeginWordBurst(picked, DriftingBounds(picked).center, now);
    }

    float MarketReadableAt(int i)
    {
        if (WordGatheringEnabled) return .2f + (i*5 % 14)*.42f + 2.85f;
        float arrival = i < BranchCount ? .18f+3.95f*Mathf.Repeat(i*.618034f,1) : .22f+.79f*(i-BranchCount);
        return arrival + 2.28f;
    }

    void PaintVisitorChoice()
    {
        if (!RequireExplicitChoice || campChapter != null || visitorChoice.Option < 0) return;
#if UNITY_EDITOR
        if (openingWaiting && CheckSurvey) return;
#endif
        bool inPlace = UsesGazePointer && GazeWordGrains.Supported && (openingWaiting || visitorChoice.Seconds <= 0);
        if (UsesGazePointer && !openingWaiting && visitorChoice.Locked < 0 && visitorChoice.Seconds > 0)
            inPlace = PaintMarketStroke();
        choiceOverlay.Paint(projectionCamera,visitorChoice,VisitorLabel,openingWaiting ? OpeningHoldSeconds : DwellDuration,
            !UsesGazePointer,gazeChoiceSettings,inPlace,openingWaiting ? openingLandscape?.QuestionPrint : null);
    }

    bool PaintMarketStroke()
    {
        int id = visitorChoice.Option;
        var points = id < BranchCount ? mainGlyphs[id] : peripheralGlyphs[id-BranchCount];
        string label = VisitorLabel;
        choiceOverlay.Grains.Cache(label, points);
        Rect frame = projectionCamera.pixelRect;
        frame.y = Screen.height - frame.yMax;
        Vector2 zero = ThoughtViewport(thoughtOffsets[id]);
        Vector2 x = ThoughtViewport((Vector3)thoughtOffsets[id] + Vector3.right) - zero;
        Vector2 y = ThoughtViewport((Vector3)thoughtOffsets[id] + Vector3.up) - zero;
        Vector2 scale = new(x.x * frame.width, y.y * frame.height);
        float em = Mathf.Abs(scale.y) * (id < BranchCount ? .43f : .285f);
        return choiceOverlay.Grains.Draw(label,frame.position + Vector2.Scale(zero,frame.size),scale,frame,em,
            visitorChoice.Seconds / DwellDuration);
    }
}

internal sealed partial class CampChapter
{
    internal bool RequireExplicitChoice { get; set; }
    internal GazeChoiceSettings ChoiceSettings { private get; set; }
    internal GazeChoiceSample ChoiceObservation { private get; set; }
    readonly GazeChoice visitorChoice = new GazeChoice();
    readonly GazeChoiceOverlay choiceOverlay = new GazeChoiceOverlay();
    internal string ChoiceStatus => visitorChoice.Option < 0 ? visitorChoice.Status :
        $"{visitorChoice.Status} · {VisitorLabel} · {visitorChoice.Seconds:F1}초";
    string VisitorLabel => visitorChoice.Option < CampThoughts.Main.Length ?
        CampThoughts.Main[visitorChoice.Option].Words :
        CampThoughts.TailWords(mainIndex,CampThoughts.Main[mainIndex].Connections[visitorChoice.Option-CampThoughts.Main.Length]);

    internal void ResetVisitorChoice()
    {
        visitorChoice.Reset();
        ChoiceObservation = default;
        focus = -1;
        focusAge = 0;
        fringe?.ResetFocus();
    }

    void ReadCampChoice(float now)
    {
        double clock = Time.realtimeSinceStartupAsDouble;
        var sample = UpperProjectionParticles.ChoiceInput(projectionCamera, SuppressMouseForGaze, ChoiceObservation, clock);
        var hit = default(GazeChoiceHit);
        fringe?.MoveUnfocused(Mathf.Min(.1f,Time.unscaledDeltaTime));
        int tailStart = CampThoughts.Main.Length;
        if (sample.Valid && visitorChoice.Locked < 0)
        {
            Vector2 at = new Vector2(sample.Position.x,1f-sample.Position.y);
            Vector2 margin = new Vector2(.012f,.025f);
            for (int i = 0; i < tailStart; i++)
            {
                if (i != mainIndex && ChoiceArrival(i) > .55f)
                    hit.Include(i,at,MainBounds(i),margin,visitorChoice.Option);
            }
            if (fringe != null)
                for (int row = 0; row < fringe.Count; row++)
                    if (fringe.Arrival(row,now-tailsOpened) >= .68f)
                        hit.Include(tailStart+row,at,fringe.BoundsAt(row),margin,visitorChoice.Option);
        }
        int picked = visitorChoice.Step(sample,hit,ChoiceDwellSeconds,!SuppressMouseForGaze,
            UpperProjectionParticles.MousePressed(SuppressMouseForGaze),clock,ChoiceSettings);
        int id = visitorChoice.Option;
        focus = id < tailStart ? id : -1;
        focusAge = focus >= 0 ? visitorChoice.Seconds : 0;
        fringe?.SetVisitorFocus(id >= tailStart ? id-tailStart : -1, visitorChoice.Seconds);
        if (picked < 0) return;
        if (picked < tailStart) OpenMain(picked,now);
        else Commit(mainIndex,CampThoughts.Main[mainIndex].Connections[picked-tailStart],now);
    }

    void PaintVisitorChoice()
    {
        int id = visitorChoice.Option;
        if (!RequireExplicitChoice || !IsChoosing || id < 0) return;
        bool inPlace = SuppressMouseForGaze && GazeWordGrains.Supported && visitorChoice.Seconds <= 0;
        if (SuppressMouseForGaze && visitorChoice.Locked < 0 && visitorChoice.Seconds > 0)
        {
            bool main = id < CampThoughts.Main.Length;
            int row = id - CampThoughts.Main.Length;
            if (main || (fringe != null && row < fringe.Count))
            {
                var label = main ? dots.Get(VisitorLabel, MainEm[id], 432) : fringe.LabelAt(row);
                Vector2 centre = main ? MainPosition(id) : fringe.CenterAt(row);
                float labelScale = main ? 1f : fringe.LabelScale;
                Rect frame = projectionCamera.pixelRect;
                frame.y = Screen.height - frame.yMax;
                Vector2 scale = labelScale * frame.size / Reference;
                choiceOverlay.Grains.Cache(VisitorLabel,label.Points);
                inPlace = choiceOverlay.Grains.Draw(VisitorLabel,frame.position + Vector2.Scale(centre,frame.size),
                    new Vector2(scale.x,-scale.y),frame,(main ? MainEm[id] : ThoughtFringe.TypeSize)*scale.y,
                    visitorChoice.Seconds/ChoiceDwellSeconds);
            }
        }
        choiceOverlay.Paint(projectionCamera,visitorChoice,VisitorLabel,ChoiceDwellSeconds,!SuppressMouseForGaze,ChoiceSettings,inPlace);
    }
}
