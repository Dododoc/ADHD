using System;
using UnityEngine;

// Signals only: the original renderer owns every word, layout and animation.
public sealed partial class UpperProjectionParticles
{
    public bool CompanionMode { get; set; }
    public bool CompanionCampAllowed { get; set; }
    public event Action CompanionOpeningActivated;
    public event Action<int, int> CompanionMartSelected;
    internal event Action<int, int> CompanionMartHover;
    const int DemoMarketWord = 5;
    internal bool HasMarketChoiceFocus => dwellWord >= 0;
    internal bool CompanionMarketChoiceReady => stage == Stage.Main && fieldReleaseAt >= 0 &&
        properties != null && properties.GetFloat("_WashPhase") >= 1f;

    internal void CompanionChooseIdleMarket()
    {
        if (CompanionMarketChoiceReady)
            BeginWordBurst(DemoMarketWord, DriftingBounds(DemoMarketWord).center, PlaybackNow);
    }
    public event Action<int> CompanionMartResult;
    // 12/15: 끼어드는 생각 소리용. 글이 들어오기 0.3초 전에 한 번 (0~5)
    public event Action<int> CompanionInterruption;
    float interruptionSoundAge = float.NegativeInfinity;
    void SignalInterruption(float age)
    {
        float before = interruptionSoundAge;
        interruptionSoundAge = age;
        if (age > before && before > float.NegativeInfinity)
            for (int p = 0; p < 6; p++)
            {
                float cue = 3.8f + p * 12.3f + (p == 0 ? .82f : .18f) - .3f;
                if (before < cue && age >= cue) CompanionInterruption?.Invoke(p);
            }
    }
    internal event Action<CampChapter> CompanionCampStarted;
    public Camera CompanionCamera => projectionCamera;
    public string CompanionMainText(int word) => word < 8 ? lettering.Main[word]
        : word == 13 ? lettering.Main[8] : lettering.Ambient[word-8];
    public string CompanionStory(int branch) => lettering.Tails[branch][new[]{3,0,0,1,2,2,0,0}[branch]];

    // A demo supplies gaze positions to the SAME original dwell handlers. It does
    // not change particle parameters, timings, text, associations or geometry.
    internal void CompanionDemoTick()
    {
        if (campChapter != null) { campChapter.CompanionDemoTick(); return; }
        if (campPuzzle != null)
        {
            Vector2 pointer = campPuzzle.DemoPoint;
            SetExternalPointer(new Vector2(pointer.x,1-pointer.y),true);
            return;
        }
        if (openingActivatedAt < 0)
        {
            SetExternalPointer(openingWaiting && PlaybackNow >= nextOpeningPageAt
                ? openingSurvey.Center(openingSurvey.Stage switch { 0 => 2, 1 => 0, 2 => 2, _ => 1 })
                : new Vector2(.5f,.94f), true);
            return;
        }
        if (stage == Stage.Main && properties != null && properties.GetFloat("_WashPhase") >= 1)
        {
            Vector3 uv = projectionCamera.WorldToViewportPoint(transform.TransformPoint(DriftingBounds(DemoMarketWord).center));
            SetExternalPointer(uv, true);
        }
        else SetExternalPointer(new Vector2(.5f,.2f),true);
    }
}

internal sealed partial class CampChapter
{
    internal bool CompanionMode;
    internal event Action<int> CompanionMainSelected;
    internal event Action<int,int> CompanionCommitted;
    internal event Action<int,int> CompanionResult;
    internal bool IsChoosing => phase == Phase.Looking || phase == Phase.Following;
    internal bool HasChoiceFocus => focus >= 0 || (fringe != null && fringe.FocusedRow >= 0);

    internal void CompanionChooseIdleCamp()
    {
        if (IsChoosing) ChooseMostWatched(PlaybackTime);
    }
    internal void CompanionDemoTick()
    {
        Vector2 at = MainPosition(2);
        if (mainIndex >= 0 && fringe != null)
        {
            int row = Array.IndexOf(CampThoughts.Main[mainIndex].Connections,10);
            if (row >= 0) at = fringe.CenterAt(row);
        }
        SetExternalPointer(new Vector2(at.x,1-at.y),true);
    }
}

public sealed partial class MarketThoughtChat
{
    internal bool CompanionSurveyDone => done;
    internal void CompanionSubmitExample() => QueueSubmit();
}
