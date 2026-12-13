// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using UnityEngine;

public sealed partial class OriginalMediaArtFlow
{
    [Min(0f)]
    [SerializeField] float branchIdleSeconds = 25f;

    bool showLowerLink, trackingBranchIdle, hadBranchPointer;
    Vector3 lastBranchPointer;
    float branchIdleAge;
    GUIStyle lowerLinkStyle;
    Material wall;

    // Limit zooms, cut dissolves and captions to the same 16:9 rectangle as gaze input.
    void Awake()
    {
        if (!lower) return;
        if (!lower.TryGetComponent<UnityEngine.UI.RectMask2D>(out _))
            lower.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
        var shader = Resources.Load<Shader>("FlowFinalDustLight");
        if (shader && shader.isSupported) wall = new Material(shader) { hideFlags=HideFlags.DontSave };
    }

    // One continuous ground for the entire wall. The upper projection is light
    // drawn on black, so its radiance adds to the ground in the same pass.
    internal static void PaintWall(Material baseLight, int width, int height)
    {
        baseLight.SetVector("_Wall",new Vector4(width,height,ADHD.Output.ExhibitionOutput.FilmInset,0));
        Graphics.DrawTexture(new Rect(0,0,width,height),Texture2D.whiteTexture,baseLight,2);
    }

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
        if (!market && !camping) { ResetBranchIdle(); return; }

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
        if (market) art.CompanionChooseIdleMarket();
        else camp.CompanionChooseIdleCamp();
    }

    void OnGUI()
    {
        if (!lower || CalibrationPaused) return;
        GUI.depth = -60;
        if (wall && Event.current.type == EventType.Repaint) PaintWall(wall,Screen.width,Screen.height);
        if (!showLowerLink) return;
        string landmark = lower.TryMouseInFrame(out var uv) ? LandmarkAt(uv).Text : null;
        float pad = Screen.width * ADHD.Output.ExhibitionOutput.FilmInset;
        var block = new Rect(pad+8, Screen.height - 48, Mathf.Min(550, Screen.width-2*pad-16), 40);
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
        if (wall) Destroy(wall);
        if (lower) lower.CutStarted -= BreakLowerFixation;
    }
}
}
