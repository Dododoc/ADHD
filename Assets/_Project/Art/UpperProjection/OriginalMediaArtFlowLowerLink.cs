using UnityEngine;

public sealed partial class OriginalMediaArtFlow
{
    [Min(0f)]
    [SerializeField] float branchIdleSeconds = 25f;

    bool showLowerLink, trackingBranchIdle, hadBranchPointer;
    Vector3 lastBranchPointer;
    float branchIdleAge;
    GUIStyle lowerLinkStyle;
    double showHelpUntil;
    GUIStyle choiceHelpStyle;

    partial void NotifyLowerCutComplete(string cutId);

    void WaitScreen(string cutId)
    {
        lower.Hold(cutId);
        lower.SetDim(true);
    }

    void PreloadMarketApproach(int word, int branch)
    {
        if (Phase == "mart/choose") lower.Preload(Items(MarketInitialFor(word, branch)["approach"]));
    }

    void BreakLowerFixation(string cutId)
    {
        if (!art) return;
        art.ObserveLower(default, Phase == "mart/approach" || Phase == "mart/result");
    }

    void ResetBranchIdle()
    {
        trackingBranchIdle = hadBranchPointer = false;
        branchIdleAge = 0f;
    }

    void UpdateBranchIdle()
    {
        if (!art || AutoPilot || branchIdleSeconds <= 0f) { ResetBranchIdle(); return; }
        bool market = Phase == "mart/choose" && art.CurrentNavigationBeat == UpperProjectionParticles.NavigationBeat.MarketChoice
            && art.CompanionMarketChoiceReady;
        bool camping = (Phase == "camp/choose" || Phase == "camp/approach") &&
            !playingCuts && camp && camp.IsChoosing;
        if (!market && !camping) { ResetBranchIdle(); showHelpUntil = 0; return; }

        bool onUpper = art.ReadPointer(out Vector3 pointer);
        bool repeated = trackingBranchIdle && onUpper == hadBranchPointer;
        bool holdingAChoice = market ? art.HasMarketChoiceFocus : camp.HasChoiceFocus;
        if (!repeated || holdingAChoice ||
            (onUpper && (pointer - lastBranchPointer).sqrMagnitude > .0036f))
        {
            lastBranchPointer = pointer;
            branchIdleAge = 0f;
        }
        else branchIdleAge += Time.unscaledDeltaTime;
        trackingBranchIdle = true;
        hadBranchPointer = onUpper;
        if (branchIdleAge < branchIdleSeconds) return;
        ResetBranchIdle();
        if (art.RequireExplicitChoice)
        {
            showHelpUntil = Time.realtimeSinceStartupAsDouble + 4;
            return;
        }
        if (market) art.CompanionChooseIdleMarket();
        else camp.CompanionChooseIdleCamp();
    }

    void OnGUI()
    {
        if (!CalibrationPaused && showHelpUntil > Time.realtimeSinceStartupAsDouble && art && art.RequireExplicitChoice)
        {
            choiceHelpStyle ??= new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter, font = MarketLettering.GetFont(), wordWrap = true
            };
            choiceHelpStyle.fontSize = Mathf.Clamp(Screen.width / 95, 14, 32);
            GUI.Box(new Rect(Screen.width * .12f, Screen.height * .52f, Screen.width * .76f, choiceHelpStyle.fontSize * 2.7f),
                "원하는 생각을 골라 주세요. 선택한 단어를 확인한 뒤 들어갈 수 있어요.", choiceHelpStyle);
        }
        if (!showLowerLink || !lower || CalibrationPaused) return;
        string landmark = lower.TryMouseInFrame(out var uv) ? LandmarkAt(uv).Text : null;
        var block = new Rect(8, Screen.height - 48, Mathf.Min(550, Screen.width - 16), 40);
        string cut = lower.CurrentCut ?? "—";
        string source = lower.IsVideo ? "MP4" : "Storyboard";
        string state = lower.IsHolding ? "  HOLD" : "";
        if (lowerLinkStyle == null)
        {
            lowerLinkStyle = new GUIStyle(GUI.skin.box) { font = MarketLettering.GetFont(), alignment = TextAnchor.MiddleCenter };
        }
        GUI.Box(block, $"{cut}    {lower.CutTime01:P0}    {lower.CutLengthSeconds:F1}s    {source}{state}    {landmark ?? "—"}", lowerLinkStyle);
    }

    void OnDestroy()
    {
        if (lower) lower.CutStarted -= BreakLowerFixation;
    }
}
