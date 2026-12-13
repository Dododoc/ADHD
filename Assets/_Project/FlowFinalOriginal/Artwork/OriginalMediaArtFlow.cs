// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ADHD.Flow;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// The original artwork sends semantic signals. Only the lower screen is driven
// from the host flow.json. No host option text is ever written into the artwork.
public sealed partial class OriginalMediaArtFlow : MonoBehaviour
{
    [SerializeField] LowerScreen lower;
    [SerializeField] TextAsset flowJson;
    [SerializeField] GameObject rigPrefab;
    [SerializeField] GameObject rig;
    [SerializeField] float speed = 1f;
    [SerializeField] float endHoldSeconds = 6f;
    [Tooltip("풍경이 끝난 뒤 하단 영상에서 바라본 단어들을 상단에 모읍니다.")]
    [SerializeField] bool gatherWordsAfterLandscape;
    UpperProjectionParticles art;
    CampChapter camp;
    JObject data;
    bool opening, martReady, campReady;
    int martWord=-1, martBranch=-1, campMain=-1, campTail=-1, campVersion;
    float nextDemoSubmit;
    bool autoPilot, playingCuts;
    int cutSequence;
    enum StoryPart { Survey, Opening, MarketChoice, MarketApproach, MarketResult, MarketPuzzle, CampChoice, CampResult, Ending }

    public bool AutoPilot
    {
        get=>autoPilot;
        set { autoPilot=value; if(!value&&art!=null) art.SetExternalPointer(Vector2.zero,false); }
    }
    public bool HoldEnding { get; set; }
    public float Speed { get => speed; set => speed=Mathf.Clamp(value,.25f,8f); }
    public string Phase { get; private set; }
    public List<string> Log { get; } = new();
    public UpperProjectionParticles Artwork => art;
    internal bool CalibrationPaused
    {
        get => calibrationPaused;
        set
        {
            calibrationPaused = value;
            if (lower) lower.SetCalibrationPaused(value);
            if (art) art.SetCalibrationPaused(value);
        }
    }
    bool calibrationPaused;
    static readonly int[] MartInitial = {0,1,6,2,3,4,5,7};
    static readonly string[] MartTail = {"m_plenty","m_list","m_pricey","m_bag","m_yum","m_team","m_where","m_mallow"};
    // Source indices are kept verbatim; source's speaker and Minsu are 16,17.
    static readonly string[] CampTail = {"c_warm","c_wood","c_family","c_grad","c_future","c_laugh","c_child","c_asmr","c_webtoon","c_tomorrow","c_star","c_space","c_pop","c_insta","c_table","c_angry","c_speaker","c_minsu"};

    void Start()
    {
        data=JObject.Parse(flowJson.text);
        lower.SetLines(data["lines"] as JObject);
        lower.CutStarted += BreakLowerFixation;
        lower.SetPhoneTrack(data["phone_track"] as JObject);   // 12/9: 걸으며 든 폰 위에 통화 화면 (flow.json phone_track)
        Bind();
        StartCoroutine(Run());
    }

    void Bind()
    {
        art=rig.GetComponentInChildren<UpperProjectionParticles>(true);
        art.CompanionMode=true;
        art.WordGatheringEnabled=gatherWordsAfterLandscape;
        if (gatherWordsAfterLandscape) art.FilmScreen=lower;
        art.CompanionCampAllowed=false;
        art.CompanionOpeningActivated+=()=>opening=true;
        art.CompanionMartHover += PreloadMarketApproach;
        art.CompanionMartSelected+=(word,branch)=>
        {
            martWord=word;martBranch=branch;
            PreloadMarketApproach(word,branch);
            Say("원본 마트 선택: "+art.CompanionMainText(word).Replace('\n',' '));
        };
        art.CompanionMartResult+=branch=>martReady=true;
        art.CompanionCampStarted+=value=>
        {
            camp=value;camp.CompanionMode=true;
            camp.WaitForFullFlight = gatherWordsAfterLandscape;
            camp.CompanionMainSelected+=index=>
            {
                if(camp != value) return;
                campMain=index;campVersion++;
                lower.Preload(Items(data["camp"]["initial"][index]["approach"]));
                Say("원본 캠핑 선택: "+CampThoughts.Main[index].Words.Replace('\n',' '));
            };
            camp.CompanionCommitted+=(main,tail)=>
            {
                if(camp != value) return;
                if(campMain!=main){campMain=main;campVersion++;}
                campTail=tail;
            };
            camp.CompanionResult+=(main,tail)=>
            {
                if(camp != value) return;
                campMain=main;campTail=tail;campReady=true;
            };
        };
    }

    void Update()
    {
        UpdateWordSound();
        if (CalibrationPaused) return;
        lower.Speed=speed;
        UpdateEndingCurrent();
        var keyboard=Keyboard.current;
        if(keyboard!=null)
        {
            if(keyboard.aKey.wasPressedThisFrame) AutoPilot=!AutoPilot;
            if(!gatherWordsAfterLandscape && keyboard.lKey.wasPressedThisFrame) showLowerLink = !showLowerLink;
            if(keyboard.rKey.wasPressedThisFrame){Restart();return;}
            // The text-entry chat owns the arrows and Space while the artwork is disabled.
            if (art != null && art.isActiveAndEnabled)
            {
                if (keyboard.leftArrowKey.wasPressedThisFrame) StepBack();
                else if (keyboard.rightArrowKey.wasPressedThisFrame) StepForward(true);
                else if (keyboard.spaceKey.wasPressedThisFrame) StepForward(false);
            }
            if(keyboard.leftBracketKey.wasPressedThisFrame)Speed=speed/2;
            if(keyboard.rightBracketKey.wasPressedThisFrame)Speed=speed*2;
        }
        UpdateBranchIdle();
        if(!AutoPilot||art==null)return;
        var survey=art.GetComponent<MarketThoughtChat>();
        if(survey!=null&&!survey.CompanionSurveyDone)
        {
            if(Time.unscaledTime>=nextDemoSubmit){nextDemoSubmit=Time.unscaledTime+.3f;survey.CompanionSubmitExample();}
        }
        else art.CompanionDemoTick();
    }

    void StepForward(bool replayChoice)
    {
        if (replayChoice && gatherWordsAfterLandscape && Phase == "diary")
        {
            Restart();
            return;
        }
        bool advanced = replayChoice ? art.GoToNextBeat() : art.SkipToNextBeat();
        if (!advanced && playingCuts)
        {
            cutSequence++;
            playingCuts = false;
        }
    }

    void StepBack()
    {
        StoryPart resume;
        if (Phase == "diary" && gatherWordsAfterLandscape)
            resume = StoryPart.Ending;
        else if (Phase == "ending")
            resume = StoryPart.CampResult;
        else
        {
            if (!art.GoToPreviousBeat())
            {
                if (art.CurrentNavigationBeat == UpperProjectionParticles.NavigationBeat.Intro
                    && TryGetComponent<ExhibitionGazeRouting>(out var exhibition))
                    exhibition.OpenCalibration();
                return;
            }
            var beat = art.CurrentNavigationBeat;
            if (beat != UpperProjectionParticles.NavigationBeat.Camp)
            {
                camp = null;
                campMain = campTail = -1;
                campReady = false;
            }
            switch (beat)
            {
                case UpperProjectionParticles.NavigationBeat.Camp:
                    campMain = camp.NavigationMain;
                    campTail = camp.NavigationTail;
                    campReady = camp.NavigationResultReady;
                    campVersion++;
                    resume = campReady ? StoryPart.CampResult : StoryPart.CampChoice;
                    break;
                case UpperProjectionParticles.NavigationBeat.GatheringWords:
                    martWord = martBranch = -1;
                    martReady = false;
                    opening = true;
                    resume = StoryPart.Opening;
                    break;
                case UpperProjectionParticles.NavigationBeat.MarketFilm:
                case UpperProjectionParticles.NavigationBeat.MarketDescent:
                    martReady = true;
                    resume = StoryPart.MarketApproach;
                    break;
                case UpperProjectionParticles.NavigationBeat.MarketPuzzle:
                    martReady = true;
                    resume = StoryPart.MarketPuzzle;
                    break;
                case UpperProjectionParticles.NavigationBeat.MarketObject:
                    martReady = true;
                    resume = gatherWordsAfterLandscape ? StoryPart.MarketApproach : StoryPart.MarketResult;
                    break;
                case UpperProjectionParticles.NavigationBeat.MarketForming:
                case UpperProjectionParticles.NavigationBeat.MarketBurst:
                    martReady = false;
                    resume = StoryPart.MarketApproach;
                    break;
                default:
                    martWord = martBranch = -1;
                    martReady = false;
                    opening = beat == UpperProjectionParticles.NavigationBeat.MarketChoice ||
                        (!gatherWordsAfterLandscape && beat == UpperProjectionParticles.NavigationBeat.DissolvingLandscape);
                    if (opening) art.ForgetLowerBranch();
                    resume = opening ? StoryPart.MarketChoice : StoryPart.Survey;
                    break;
            }
        }

        StopAllCoroutines();
        cutSequence++;
        playingCuts = false;
        lower.StopAllCoroutines();
        lower.Clear();
        lower.SkipRequested = false;
        art.CompanionCampAllowed = (int)resume >= (int)StoryPart.MarketPuzzle;
        if (resume == StoryPart.MarketPuzzle)
            WaitScreen(Sequence("to_camp").Last());
        StartCoroutine(Run(resume));
    }

    JToken MarketInitialNode => MarketInitialFor(martWord, martBranch);
    JToken MarketInitialFor(int word, int branch) => data["mart"]["initial"][word == 13 ? 8 : MartInitial[branch]];
    JToken MarketTailNode => data["mart"]["tails"][martWord == 13 ? "m_kids" : MartTail[martBranch]];
    JToken MarketResultNode => data["mart"]["results"][(string)MarketTailNode["result"]];
    JToken CampTailNode => data["camp"]["tails"][CampTail[campTail]];

    IEnumerator Run(StoryPart start = StoryPart.Survey)
    {
        for (var part = start; (int)part <= (int)StoryPart.Ending; part++)
        {
            switch (part)
            {
                case StoryPart.Survey:
                    Phase="survey/intro"; lower.Clear(); lower.SetDim(true);
                    if (gatherWordsAfterLandscape) lower.HidePictures(true);
                    while (!opening) yield return null;
                    break;
                case StoryPart.Opening:
                    Phase="opening";
                    if (gatherWordsAfterLandscape) lower.HidePictures(false);
                    yield return Play(Sequence("opening"));
                    art.FinishOpeningVideo();
                    if (gatherWordsAfterLandscape)
                    {
                        Phase="mart/gathered";
                        art.ObserveLower(default, false);
                        while (art.CurrentNavigationBeat == UpperProjectionParticles.NavigationBeat.GatheringWords)
                            yield return null;
                    }
                    break;
                case StoryPart.MarketChoice:
                    Phase="mart/choose";
                    WaitScreen((string)data["mart"]["hub"]);
                    while (martWord < 0) yield return null;
                    break;
                case StoryPart.MarketApproach:
                    Phase="mart/approach";
                    if (gatherWordsAfterLandscape)
                    {
                        WaitScreen((string)data["mart"]["hub"]);
                        while (art.CurrentNavigationBeat != UpperProjectionParticles.NavigationBeat.MarketFilm)
                            yield return null;
                    }
                    liveMarketCaption=art.MarketWordMemory(martWord);
                    lower.Land(liveMarketCaption.Text);
                    yield return Play(Items(MarketInitialNode["approach"]));
                    lower.SetDim(true);
                    while (!martReady) yield return null;
                    break;
                case StoryPart.MarketResult:
                    Phase="mart/result";
                    Say("마트 결과: "+MarketTailNode["result"]+" / 원본 연상: "+art.CompanionStory(martBranch));
                    liveMarketCaption=art.MarketStoryMemory(martWord,martBranch);
                    lower.Land(liveMarketCaption.Text);
                    yield return Play(WithReturn(Items(MarketTailNode["clips"]).Except(Items(MarketInitialNode["approach"])).ToList(),
                        (string)MarketInitialNode["return"]).Concat(Sequence("to_checkout")).Concat(Items(MarketTailNode["cart"] ?? MarketResultNode["cart"]))   // 꼬리에 cart가 있으면 그것 (m_plenty 고기 두 팩)
                        .Concat(Sequence("to_camp")).ToList());
                    break;
                case StoryPart.MarketPuzzle:
                    Phase="mart/puzzle";
                    art.CompanionCampAllowed=true;
                    while (camp == null) yield return null;
                    break;
                case StoryPart.CampChoice:
                    yield return WaitForCampChoice();
                    break;
                case StoryPart.CampResult:
                    Phase="camp/result";
                    var initial = data["camp"]["initial"][campMain];
                    Say("캠핑 결과: "+CampTailNode["result"]+" / 원본 꼬리 생각: "+CampThoughts.TailWords(campMain,campTail).Replace('\n',' '));
                    yield return Play(WithReturn(Items(CampTailNode["clips"]).Except(Items(initial["approach"])).ToList(),
                        (string)initial["return"]).Concat(Sequence("burnt")).ToList());
                    break;
                case StoryPart.Ending:
                    yield return PlayEnding();
                    break;
            }
        }
        while(HoldEnding) yield return null;
        yield return new WaitForSeconds(endHoldSeconds);
        Restart();
    }

    IEnumerator WaitForCampChoice()
    {
        Phase="camp/choose";lower.ClearLand();
        WaitScreen((string)data["camp"]["hub"]);
        if (gatherWordsAfterLandscape)
        {
            // Commit preloads the approach. Keep the hub still until the upper
            // artwork signals completion, including after a rewind or skip.
            while (!campReady) yield return null;
            Phase = "camp/approach";
            yield return Play(Items(data["camp"]["initial"][campMain]["approach"]));
            yield break;
        }
        int seenVersion=-1;
        Coroutine preview=null;
        bool previewDone=true;
        string previousReturn=null;
        while(!campReady)
        {
            if(campMain>=0&&campVersion!=seenVersion)
            {
                if(preview!=null)StopCoroutine(preview);
                var current=data["camp"]["initial"][campMain];
                var clips=new List<string>();
                if(previousReturn!=null)clips.Add(previousReturn);
                clips.AddRange(Items(current["approach"]));
                previousReturn=(string)current["return"];
                previewDone=false;
                preview=StartCoroutine(Preview(clips,()=>previewDone=true));
                seenVersion=campVersion;
            }
            yield return null;
        }
        while(!previewDone)yield return null;
    }

    IEnumerator PlayEnding()
    {
        var result = data["camp"]["results"][(string)CampTailNode["result"]];
        var market = MarketResultNode;
        string endingId=(string)data["ending_rule"][(string)result["family"]][(string)market["type"]];
        var ending=data["endings"][endingId];
        var endingClips=Items(ending["clips"]);
        if((string)market["extra"]=="맥주"&&ending["맥주"]!=null)endingClips=Items(ending["맥주"]);
        else if((string)market["type"]=="빠뜨림"&&(bool)market["drink"]&&ending["drink"]!=null)endingClips=Items(ending["drink"]);
        Say("엔딩: "+endingId+" "+ending["name"]);
        Phase="ending";lower.ClearLand();yield return Play(endingClips);
        // 엔딩 뒤 일기장 (12/5 결정): 겪은 경로대로 문장이 적히고 질문 한 줄. 문구는 flow.json의 diary
        if(data["diary"] is JObject diary)
        {
            Phase="diary";
            var lines=LowerScreen.DiaryLines(diary,(string)MarketTailNode["result"],(string)market["extra"],endingId);
            Say("일기: "+string.Join(" ",lines));
            yield return lower.Diary(lines,1.8f/Mathf.Max(1f,speed),(string)diary["question"]);
        }
    }

    IEnumerator Preview(List<string> clips,Action done)
    {
        Phase="camp/approach";yield return Play(clips);lower.SetDim(true);done();
    }
    IEnumerator Play(List<string> clips)
    {
        lower.SetDim(false);
        int sequence = ++cutSequence;
        playingCuts = clips.Count > 0;
        foreach (string clip in clips)
        {
            // When the artwork is waiting, forward lands on the last frame of this group.
            var cut = lower.PlayCut(clip);
            while (sequence == cutSequence)
            {
                if (CalibrationPaused) { yield return null; continue; }
                if (!cut.MoveNext())
                {
                    NotifyLowerCutComplete(clip);
                    break;
                }
                yield return cut.Current;
            }
            if (sequence != cutSequence)
            {
                lower.Hold(clips[clips.Count-1]);
                yield break;
            }
        }
        playingCuts = false;
    }
    List<string> Sequence(string name)=>Items(data["sequences"][name]);
    static List<string> Items(JToken token)=>token==null||token.Type==JTokenType.Null?new():token.Select(t=>(string)t).ToList();
    List<string> WithReturn(List<string> clips,string returnClip)
    {
        if(returnClip!=null&&clips.Count>0&&Items(data["hub_start"]).Contains(clips[0]))clips.Insert(0,returnClip);
        return clips;
    }
    public void Restart()
    {
        StopWordSound();
        StopAllCoroutines();
        playingCuts = false;
        if(rig!=null){rig.SetActive(false);Destroy(rig);}
        rig=Instantiate(rigPrefab);rig.name="Original Media Art Rig";
        opening=martReady=campReady=false;
        martWord=martBranch=campMain=campTail=-1;campVersion=0;camp=null;
        liveMarketCaption=default;
        ResetBranchIdle();
        Log.Clear();Bind();StartCoroutine(Run());
    }
    void Say(string text){Log.Add(text);Debug.Log("[OriginalMediaArtFlow] "+text);}
}
}
