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

// The artwork owns appearance and dwell. Its confirmed thought IDs and the
// corresponding film, cart, and ending use the same flow.json.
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
    string martTailId;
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
    [Tooltip("12/17: 끝에서 저절로 처음으로 가지 않고 R(다음 관객)을 기다림. 끄면 예전처럼 endHoldSeconds 뒤 자동")]
    [SerializeField] bool waitAtEnd = true;
    public bool EndWaiting { get; private set; }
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
    // Film/lettering order differs from the eight formation slots. The
    // ninth thought (beer, word 13) shares a sculpture slot with Lego.
    internal static int MarketInitialIndex(int word) =>
        word == 13 ? 8 : (uint)word < MartInitial.Length ? MartInitial[word] : -1;

    internal static bool AllowedMarketTail(int word,string id) =>
        !string.IsNullOrEmpty(id) && !(word == 13 && id == "m_kids"); // 12/15 retired beer-to-toys link
    internal static int CampIndex(string id) => Array.IndexOf(CampTail,id);
    // Source indices are kept verbatim; source's speaker and Minsu are 16,17.
    static readonly string[] CampTail = {"c_warm","c_wood","c_family","c_grad","c_future","c_laugh","c_child","c_asmr","c_webtoon","c_tomorrow","c_star","c_space","c_pop","c_insta","c_table","c_angry","c_speaker","c_minsu"};

    void Start()
    {
        data=JObject.Parse(flowJson.text);
        lower.SetLines(data["lines"] as JObject);
        lower.CutStarted += BreakLowerFixation;
        lower.CutStarted += OnAsideCut;   // 12/15 결과 · 탄 고기 · 엔딩 · 일기의 짧은 생각
        lower.DiaryQuestionLift += (q, fromRect) => camp?.RiseQuestion(q, fromRect);
        lower.DiaryQuestionRise += q => camp?.RiseQuestion(q);   // 12/15 마지막 질문을 위 화면이 이어받음
        foreach (var s in InterruptSfx) if (s.file != null) lower.PreloadSfx(s.file);
        lower.SetPhoneTrack(data["phone_track"] as JObject);   // 12/9: 걸으며 든 폰 위에 통화 화면 (flow.json phone_track)
        Bind();
        StartCoroutine(Run());
    }

    void Bind()
    {
        art=rig.GetComponentInChildren<UpperProjectionParticles>(true);
        art.BindThoughts(data);
        art.CompanionMode=true;
        art.WordGatheringEnabled=gatherWordsAfterLandscape;
        if (gatherWordsAfterLandscape) art.FilmScreen=lower;
        art.CompanionCampAllowed=false;
        art.CompanionOpeningActivated+=()=>
        {
            shownMarketWords.Clear();
            shownCampWords.Clear();
            opening=true;
        };
        art.CompanionMartHover += PreloadMarketApproach;
        art.CompanionTailGate = MarketTailGate;   // 12/15 MA-6: 고양이 사진은 사진을 본 뒤 꼬리 생각
        art.CompanionMartSelected+=(word,branch)=>
        {
            var id = art.SelectedMarketTail;
            if (MarketInitialIndex(word) < 0 || !AllowedMarketTail(word,id) ||
                !Items(MarketInitialFor(word,branch)["tails"]).Contains(id) ||
                data["mart"]["tails"][id] is not JObject)
            {
                Debug.LogError($"Invalid market choice {word}/{id}; no film started.");
                return;
            }
            // Keep the exact choice through rewind and the diary, even when
            // the upper artwork releases its preview or starts the next scene.
            martWord=word;martBranch=branch;martTailId=id;
            lower.MediaArtCommitted("mart");   // 12/15 (아래 화면 담당): 꼬리까지 정해진 순간 소리 (LowerScreenSound)
            PreloadMarketApproach(word,branch);
            Say("원본 마트 선택: "+art.CompanionMainText(word).Replace('\n',' '));
        };
        art.CompanionMartResult+=branch=>{ if (martTailId != null && martBranch == branch) martReady=true; };
        art.CompanionInterruption+=i=>PlayInterruptSfx(i);
        art.CompanionCampStarted+=value=>
        {
            camp=value;camp.CompanionMode=true;
            camp.CompanionInterruption+=i=>{ if(camp==value) PlayInterruptSfx(6+i); };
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
                if(camp != value || !ValidCampChoice(main,tail)) return;
                if(campMain!=main){campMain=main;campVersion++;}
                campTail=tail;
                lower.MediaArtCommitted("camp");   // 12/15 (아래 화면 담당): 꼬리까지 정해진 순간 소리 (LowerScreenSound)
            };
            camp.CompanionResult+=(main,tail)=>
            {
                if(camp != value || !ValidCampChoice(main,tail)) return;
                campMain=main;campTail=tail;campReady=true;
            };
        };
    }

    void Update()
    {
        UpdateWordSound();
        if (CalibrationPaused) return;
        TickFlowThoughts();   // 12/15 흐르는 생각 (flow.json upper_thoughts)
        lower.Speed=speed;
        UpdateEndingCurrent();
        var keyboard=Keyboard.current;
        if(keyboard!=null)
        {
            // The exhibition waits for the visitor, even if the demo shortcut is pressed.
            if(!FlowRehearsal.Exhibition && keyboard.aKey.wasPressedThisFrame) AutoPilot=!AutoPilot;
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
                    martTailId = null;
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
                    martTailId = null;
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
        preWord = -1; preReady = false;   // 12/15 MA-6: 되감으면 다가가는 컷을 처음부터 다시
        lower.StopAllCoroutines();
        lower.Clear();
        lower.SkipRequested = false;
        art.CompanionCampAllowed = (int)resume >= (int)StoryPart.MarketPuzzle;
        if (resume == StoryPart.MarketPuzzle)
            WaitScreen(Sequence("to_camp").Last());
        StartCoroutine(Run(resume));
    }

    // 12/15 (사용자 메모 MA-6 "다른 생각들이 모두 사진을 보고 나서 드는 꼬리 생각"): flow.json initial의 approach_first = true인 처음 생각은
    // 처음 생각을 고르면 아래 화면이 다가가는 컷(폰으로 고양이 사진 보기, MA-6)을 먼저 틀고, 사진이 화면에 뜬 뒤에 위 화면이 꼬리 생각을 띄운다.
    // 꼬리를 고른 뒤에는 그 컷을 다시 틀지 않고 사진 화면에서 결과로 감. 다른 처음 생각은 그대로 (바로 꼬리 생각)
    int preWord = -1; bool preReady; Coroutine preRoutine;
    bool MarketTailGate(int word)
    {
        int index = MarketInitialIndex(word);
        if (Phase != "mart/choose" || index < 0 || !((bool?)data["mart"]["initial"][index]["approach_first"] ?? false)) return true;
        if (preWord == word) return preReady;
        if (preRoutine != null) StopCoroutine(preRoutine);
        preWord = word; preReady = false;
        preRoutine = StartCoroutine(ApproachFirst(word));
        return false;
    }
    IEnumerator ApproachFirst(int word)
    {
        yield return Play(Items(MarketInitialFor(word, -1)["approach"]));
        for (float t = 0; t < 1.2f; t += Time.deltaTime) yield return null;   // 사진을 또렷이 본 채 잠깐 (폰 화면이 켜지는 데 약 0.5초)
        lower.SetDim(true);
        preReady = true; preRoutine = null;
    }

    JToken MarketInitialNode => MarketInitialFor(martWord, martBranch);
    JToken MarketInitialFor(int word, int branch) => data["mart"]["initial"][MarketInitialIndex(word)];
    JToken MarketTailNode => data["mart"]["tails"][martTailId];
    JToken MarketResultNode => data["mart"]["results"][(string)MarketTailNode["result"]];
    JToken CampTailNode => data["camp"]["tails"][CampTail[campTail]];

    bool ValidCampChoice(int main, int tail)
    {
        if (data["camp"]["initial"] is JArray choices && (uint)main < choices.Count &&
            (uint)tail < CampTail.Length && Items(choices[main]["tails"]).Contains(CampTail[tail]) &&
            data["camp"]["tails"][CampTail[tail]] is JObject) return true;
        Debug.LogError($"Invalid camp choice {main}/{tail}; no film started.");
        return false;
    }

    List<string> ChoiceClips(JToken initial, string id, JToken tail)
    {
        // A per-pair route already starts where the approach ends, including
        // any required return shot. Generic clips need those adjustments here.
        if ((initial["routes"] as JObject)?[id] is JArray route) return Items(route);
        var seen = Items(initial["approach"]);
        seen.AddRange(Items(initial["skip"]));
        return WithReturn(Items(tail["clips"]).Where(cut => !seen.Contains(cut)).ToList(),
            (string)initial["return"]);
    }

    IEnumerator Run(StoryPart start = StoryPart.Survey)
    {
        if (lower) lower.NextEnding = null;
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
                    bool shownFirst = preReady && preWord == martWord;   // 12/15 MA-6: 다가가는 컷(고양이 사진)을 꼬리 생각 전에 이미 보여 줌 → 그 끝 화면(사진) 그대로
                    if (gatherWordsAfterLandscape)
                    {
                        if (shownFirst) lower.SetDim(true); else WaitScreen((string)data["mart"]["hub"]);
                        while (art.CurrentNavigationBeat != UpperProjectionParticles.NavigationBeat.MarketFilm)
                            yield return null;
                    }
                    liveMarketCaption=art.MarketWordMemory(martWord);
                    lower.Land(liveMarketCaption.Text);
                    if (!shownFirst) yield return Play(Items(MarketInitialNode["approach"]));
                    lower.SetDim(true);
                    while (!martReady) yield return null;
                    break;
                case StoryPart.MarketResult:
                    Phase="mart/result";
                    Say("마트 결과: "+MarketTailNode["result"]+" / "+martTailId+" / "+art.CompanionStory(martWord));
                    liveMarketCaption=art.MarketStoryMemory(martWord);
                    lower.Land(liveMarketCaption.Text);
                    yield return Play(ChoiceClips(MarketInitialNode, martTailId, MarketTailNode)
                        .Concat(Sequence("to_checkout")).Concat(Items(MarketTailNode["cart"] ?? MarketResultNode["cart"]))   // 꼬리에 cart가 있으면 그것 (m_plenty 고기 두 팩)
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
                    lower.NextEnding = EndingId();   // 12/18: 탄 고기 장면의 키친타월 부탁은 그것을 잊는 엔딩(E1)일 때만
                    Say("캠핑 결과: "+CampTailNode["result"]+" / "+CampTail[campTail]+" / "+CampThoughts.TailWords(campMain,campTail).Replace('\n',' '));
                    yield return Play(ChoiceClips(initial, CampTail[campTail], CampTailNode)
                        .Concat(Items(CampTailNode["burnt"] ?? data["sequences"]["burnt"])).ToList());
                    break;
                case StoryPart.Ending:
                    yield return PlayEnding();
                    break;
            }
        }
        while(HoldEnding) yield return null;
        if (waitAtEnd)
        {   // 12/17 사용자: 질문이 흩어지고 생각 공간만 남은 채로 끝. 운영자가 R(1초 꾹)을 눌러야 처음으로 (ExhibitOps.RequestNextVisitor → Restart)
            EndWaiting = true;
            Say("끝 — R을 누르면 다음 관객");
            while (true) yield return null;
        }
        if (!lower.QuestionStageActive) yield return new WaitForSeconds(endHoldSeconds);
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

    string EndingId()
    {
        var result = data["camp"]["results"][(string)CampTailNode["result"]];
        return (string)data["ending_rule"][(string)result["family"]][(string)MarketResultNode["type"]];
    }

    IEnumerator PlayEnding()
    {
        var result = data["camp"]["results"][(string)CampTailNode["result"]];
        var market = MarketResultNode;
        string endingId=EndingId();
        var ending=data["endings"][endingId];
        var endingClips=Items(ending["clips"]);
        if((string)market["extra"]=="맥주"&&ending["맥주"]!=null)endingClips=Items(ending["맥주"]);
        else if((string)market["type"]=="빠뜨림"&&(bool)market["drink"]&&ending["drink"]!=null)endingClips=Items(ending["drink"]);
        Say("엔딩: "+endingId+" "+ending["name"]);
        currentEndingClips=endingClips;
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
        EndWaiting = false;
        // The diary timer, Right from the diary and R all end this visit.
        // A rehearsal has its own prelude and report. Both paths must release
        // the previous viewer, including after a switch to mouse input.
        if (FlowRehearsal.Enabled || gameObject.scene.path == FlowRehearsal.ArtworkScene)
        {
            FlowRehearsal.ClearPre();
            var tracker = FindAnyObjectByType<global::UniGazeTracker>();
            if (tracker) tracker.StopCamera();
            if (!TryGetComponent<ExhibitionGazeRouting>(out var exhibition))
            {
                Debug.LogError("FlowFinal cannot start the next visit without its calibration router.", this);
                return;
            }
            FlowRehearsal.Note("VISIT_END " + Phase);
            exhibition.OpenCalibration();
            return;
        }
        StopWordSound();
        StopAllCoroutines();
        playingCuts = false;
        if(rig!=null){rig.SetActive(false);Destroy(rig);}
        rig=Instantiate(rigPrefab);rig.name="Original Media Art Rig";
        opening=martReady=campReady=false;
        asideResultShown=false;currentEndingClips=null;
        martWord=martBranch=campMain=campTail=-1;campVersion=0;camp=null;
        martTailId=null; preWord=-1; preReady=false;
        liveMarketCaption=default;
        Log.Clear();Bind();StartCoroutine(Run());
    }
    // 12/15 (Docs/UPPER_TEXT_DESIGN.md): 끼어드는 생각의 소리. 0~5 = 마트 끼어들기 줄 번호, 6~9 = 캠핑 (모기 · 휴지 · 불티 · 현관문)
    static readonly (string file, float vol, float start, float len, float fout)[] InterruptSfx = {
        ("Art/Audio/freesound/mart/C-15/C-15_c3_483640_falling_box_of_objects_12_wav.mp3", .9f, 0f, 0f, 0f),
        ("Art/Audio/freesound/mart/B-03/B-03_c2_397994_noisy_rolling_metal_cart_on_rubber_wheel.mp3", 1f, 0f, 2f, .5f),
        (null,0,0,0,0),(null,0,0,0,0),(null,0,0,0,0),(null,0,0,0,0),
        ("Art/Audio/candidates/freesound/662970_mosquito-1-edit-wav_preview-hq.mp3", 1f, 1.25f, 2.5f, .6f),
        ("Art/Audio/candidates/freesound/569538_tent-fabric-blow-in-light-wind-wav_preview-hq.mp3", .9f, 3.75f, 2.5f, .7f),
        ("Art/Audio/candidates/freesound/729395_campfire-01_preview-hq.mp3", 1f, 71.85f, .7f, .25f),
        (null,0,0,0,0)
    };
    void PlayInterruptSfx(int i)
    {
        if (i < 0 || i >= InterruptSfx.Length || InterruptSfx[i].file == null) return;
        var s = InterruptSfx[i];
        Say("끼어드는 생각 소리 " + i);
        lower.PlaySfxNow(s.file, s.vol, s.start, s.len, 0f, s.fout);
    }

    bool asideResultShown;
    List<string> currentEndingClips;
    void OnAsideCut(string cut)
    {
        // During film collection only a fixation may introduce a word.
        // The diary question and the choice interruptions have separate cues.
        if (gatherWordsAfterLandscape || camp == null || cut == null) return;
        if (Phase == "camp/result" && !asideResultShown && !cut.StartsWith("T-"))
        { asideResultShown = true; StartCoroutine(Aside(2f, 0, new Vector2(.252f, .091f), 4f)); }
        else if (cut.StartsWith("T-1")) StartCoroutine(Aside(.8f, 1, new Vector2(.737f, .091f), 3.5f));
        else if (cut == "T-3") StartCoroutine(Aside(3.6f, 2, new Vector2(.224f, .891f), 4f));
        if (Phase == "ending" && currentEndingClips != null && currentEndingClips.Count > 0)
        {
            if (cut == currentEndingClips[0]) StartCoroutine(Aside(2f, 3, new Vector2(.754f, .877f), 4f));
            if (cut == currentEndingClips[currentEndingClips.Count - 1]) StartCoroutine(Aside(1.5f, 4, new Vector2(.252f, .091f), 4f));
        }
        // 12/15: 엔딩 가운데 컷 첫 1.6초 바닥 얼룩(지우지 않고 이야기로) — 얼룩이 보이는 동안 딴생각, 왼쪽 아래
        if (cut == "E6-2" || cut == "E6-2d") StartCoroutine(Aside(.1f, 6, new Vector2(.30f, .877f), 3.2f));
        if (data?["diary"]?["clip"] != null && cut == (string)data["diary"]["clip"])
            StartCoroutine(Aside(2f, 5, new Vector2(.737f, .091f), 4f));
    }
    IEnumerator Aside(float delay, int line, Vector2 at, float seconds)
    {
        var target = camp;
        yield return new WaitForSeconds(delay / Mathf.Max(.25f, speed));
        if (target != null && target == camp) target.ShowAside(CampThoughts.Asides[line], at, seconds);
    }
    void Say(string text){Log.Add(text);Debug.Log("[OriginalMediaArtFlow] "+text);}
}
}
