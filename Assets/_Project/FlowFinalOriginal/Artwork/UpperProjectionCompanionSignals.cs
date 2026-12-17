// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System;
using System.Linq;
using Newtonsoft.Json.Linq;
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
    internal bool MarketTailStage => marketPreview.TailStage;   // 12/17 꼬리 응시 소리
    internal bool MarketTailFocus(out int row, out float held) => marketPreview.TailFocus(out row, out held);
    internal bool CompanionMarketChoiceReady => stage == Stage.Main && fieldReleaseAt >= 0 &&
        properties != null && properties.GetFloat("_WashPhase") >= 1f;

    public event Action<int> CompanionMartResult;
    // 12/15: 끼어드는 생각이 뜰 때 한 번 (MarketLettering.Interruptions 줄 번호). 소리용
    public event Action<int> CompanionInterruption;
    void SignalInterruption(int row) => CompanionInterruption?.Invoke(row);
    internal event Action<CampChapter> CompanionCampStarted;
    public Camera CompanionCamera => projectionCamera;
    public string CompanionMainText(int word) => word < 8 ? lettering.Main[word]
        : word == 13 ? lettering.Main[8] : lettering.Ambient[word-8];
    // The eight sculpture slots do not identify the nine market thoughts.
    // Resolve the text and its ID together, in the order supplied by flow.json.
    internal string SelectedMarketTail { get; private set; }
    // 12/15 (사용자 메모 MA-6): 처음 생각을 고른 뒤 꼬리 생각을 바로 띄우지 않고, 아래 화면이 먼저 보여 줄 때까지 기다림 (고양이 사진).
    // 흐름이 false를 돌려주는 동안은 그 처음 생각에 머문 채(다른 생각 고르기 없음) 기다림. null = 늘 바로 띄움 (원래 동작)
    internal Func<int,bool> CompanionTailGate;
    int pendingTailWord=-1;
    internal int PendingTailWord => pendingTailWord;
    readonly string[][] marketTailIds = new string[14][];
    readonly string[][] marketLabels = new string[14][];
    int[][] campLinks;
    internal void BindThoughts(JObject data)
    {
        ThoughtObjectTracks.BindDiaryZoom(data["diary"]?["zoom"]);
        var market=data["mart"];
        for(int word=0; word<marketTailIds.Length; word++)
        {
            int initial=OriginalMediaArtFlow.MarketInitialIndex(word);
            if(initial<0)continue;
            var ids=market["initial"][initial]["tails"].Values<string>()
                .Where(id=>OriginalMediaArtFlow.AllowedMarketTail(word,id)).ToArray();
            marketTailIds[word]=ids;
            marketLabels[word]=ids.Select(id=>(string)market["tails"][id]["text"]).ToArray();
        }
        campLinks=new int[CampThoughts.Main.Length][];
        for(int i=0;i<campLinks.Length;i++)
            campLinks[i]=data["camp"]["initial"][i]["tails"].Values<string>()
                .Select(OriginalMediaArtFlow.CampIndex).ToArray();
        CacheChoiceLetters();
    }

    void CacheChoiceLetters()
    {
        if(lettering!=null && campLinks!=null)
            lettering.Cache(string.Concat(marketLabels.Where(lines=>lines!=null).SelectMany(lines=>lines)));
    }
    public string CompanionStory(int word)
    {
        if(marketTailIds[word]==null) return "";
        int row=Array.IndexOf(marketTailIds[word],SelectedMarketTail);
        return row>=0 ? marketLabels[word][row] : "";
    }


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
                ? openingSurvey.Center(openingSurvey.Stage switch { 0 => 2, 1 => 0, _ => 1 })
                : new Vector2(.5f,.94f), true);
            return;
        }
        if (stage == Stage.Main && properties != null && properties.GetFloat("_WashPhase") >= 1)
        {
            if(marketPreview.Active!=null)
            {
                int row=Array.IndexOf(marketTailIds[marketPreview.Word],"m_team");
                if(row<0)return;
                var at=marketPreview.Active.CenterAt(row);
                SetExternalPointer(new Vector2(at.x,1-at.y),true);
                return;
            }
            Vector3 uv = projectionCamera.WorldToViewportPoint(transform.TransformPoint(DriftingBounds(DemoMarketWord).center));
            SetExternalPointer(uv, true);
        }
        else SetExternalPointer(new Vector2(.5f,.2f),true);
    }
}

internal sealed partial class CampChapter
{
    internal int[][] ExhibitionLinks;
    int[] Links(int main) => ExhibitionLinks?[main] ?? CampThoughts.Main[main].Connections;
    internal bool CompanionMode;
    internal event Action<int> CompanionMainSelected;
    internal event Action<int,int> CompanionCommitted;
    internal event Action<int,int> CompanionResult;
    internal bool IsChoosing => phase == Phase.Looking;
    internal bool HasChoiceFocus => focus >= 0;
    internal bool TailStage => preview.TailStage;   // 12/17 꼬리 응시 소리
    internal bool TailFocus(out int row, out float held) => preview.TailFocus(out row, out held);

    internal void CompanionDemoTick()
    {
        Vector2 at = DemoPoint(2,10);
        SetExternalPointer(new Vector2(at.x,1-at.y),true);
    }
}

public sealed partial class MarketThoughtChat
{
    internal bool CompanionSurveyDone => done;
    internal void CompanionSubmitExample() => QueueSubmit();
}
}
