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
public sealed class OriginalMediaArtFlow : MonoBehaviour
{
    [SerializeField] LowerScreen lower;
    [SerializeField] TextAsset flowJson;
    [SerializeField] GameObject rigPrefab;
    [SerializeField] GameObject rig;
    [SerializeField] float speed = 1f;
    [SerializeField] float endHoldSeconds = 6f;
    UpperProjectionParticles art;
    CampChapter camp;
    JObject data;
    bool opening, martReady, campReady;
    int martWord=-1, martBranch=-1, campMain=-1, campTail=-1, campVersion;
    float nextDemoSubmit;
    bool autoPilot;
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
    static readonly int[] MartInitial = {0,1,6,2,3,4,5,7};
    static readonly string[] MartTail = {"m_plenty","m_list","m_pricey","m_bag","m_yum","m_team","m_where","m_mallow"};
    // Source indices are kept verbatim; source's speaker and Minsu are 16,17.
    static readonly string[] CampTail = {"c_warm","c_wood","c_family","c_grad","c_future","c_laugh","c_child","c_asmr","c_webtoon","c_tomorrow","c_star","c_space","c_pop","c_insta","c_table","c_angry","c_speaker","c_minsu"};

    void Start()
    {
        data=JObject.Parse(flowJson.text);
        Bind();
        StartCoroutine(Run());
    }

    void Bind()
    {
        art=rig.GetComponentInChildren<UpperProjectionParticles>(true);
        art.CompanionMode=true;
        art.CompanionCampAllowed=false;
        art.CompanionOpeningActivated+=()=>opening=true;
        art.CompanionMartSelected+=(word,branch)=>
        {
            martWord=word;martBranch=branch;
            Say("원본 마트 선택: "+art.CompanionMainText(word).Replace('\n',' '));
        };
        art.CompanionMartResult+=branch=>martReady=true;
        art.CompanionCampStarted+=value=>
        {
            camp=value;camp.CompanionMode=true;
            camp.CompanionMainSelected+=index=>
            {
                campMain=index;campVersion++;
                Say("원본 캠핑 선택: "+CampThoughts.Main[index].Words.Replace('\n',' '));
            };
            camp.CompanionCommitted+=(main,tail)=>
            {
                if(campMain!=main){campMain=main;campVersion++;}
                campTail=tail;
            };
            camp.CompanionResult+=(main,tail)=>{campMain=main;campTail=tail;campReady=true;};
        };
    }

    void Update()
    {
        lower.Speed=speed;
        var keyboard=Keyboard.current;
        if(keyboard!=null)
        {
            if(keyboard.aKey.wasPressedThisFrame) AutoPilot=!AutoPilot;
            if(keyboard.rKey.wasPressedThisFrame){Restart();return;}
            if(keyboard.rightArrowKey.wasPressedThisFrame)lower.SkipRequested=true;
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

    IEnumerator Run()
    {
        Phase="survey/intro"; lower.Clear();lower.SetDim(true);
        while(!opening)yield return null;
        Phase="opening";
        yield return Play(Sequence("opening"));
        Phase="mart/choose";
        lower.Hold((string)data["mart"]["hub"]);lower.SetDim(true);
        while(martWord<0)yield return null;
        int initialIndex=martWord==13?8:MartInitial[martBranch];
        var initial=data["mart"]["initial"][initialIndex];
        var approach=Items(initial["approach"]);
        lower.Land(art.CompanionMainText(martWord));
        Phase="mart/approach";yield return Play(approach);
        lower.SetDim(true);
        while(!martReady)yield return null;
        string tailId=martWord==13?"m_kids":MartTail[martBranch];
        var tail=data["mart"]["tails"][tailId];
        var market=data["mart"]["results"][(string)tail["result"]];
        Say("마트 결과: "+tail["result"]+" / 원본 연상: "+art.CompanionStory(martBranch));
        lower.Land(art.CompanionStory(martBranch));
        Phase="mart/result";
        yield return Play(WithReturn(Items(tail["clips"]).Except(approach).ToList(),(string)initial["return"])
            .Concat(Sequence("to_checkout")).Concat(Items(market["cart"])).Concat(Sequence("to_camp")).ToList());

        Phase="mart/puzzle";
        art.CompanionCampAllowed=true;
        while(camp==null) yield return null;
        Phase="camp/choose";lower.ClearLand();
        lower.Hold((string)data["camp"]["hub"]);lower.SetDim(true);
        int seenVersion=-1;
        Coroutine preview=null;
        bool previewDone=true;
        List<string> campApproach=new();
        string previousReturn=null;
        while(!campReady)
        {
            if(campMain>=0&&campVersion!=seenVersion)
            {
                if(preview!=null)StopCoroutine(preview);
                var current=data["camp"]["initial"][campMain];
                campApproach=Items(current["approach"]);
                var clips=new List<string>();
                if(previousReturn!=null)clips.Add(previousReturn);
                clips.AddRange(campApproach);
                previousReturn=(string)current["return"];
                previewDone=false;
                preview=StartCoroutine(Preview(clips,()=>previewDone=true));
                seenVersion=campVersion;
            }
            yield return null;
        }
        while(!previewDone)yield return null;
        var campInitial=data["camp"]["initial"][campMain];
        var campTail=data["camp"]["tails"][CampTail[this.campTail]];
        var result=data["camp"]["results"][(string)campTail["result"]];
        Say("캠핑 결과: "+campTail["result"]+" / 원본 꼬리 생각: "+CampThoughts.TailWords(campMain,this.campTail).Replace('\n',' '));
        Phase="camp/result";
        yield return Play(WithReturn(Items(campTail["clips"]).Except(campApproach).ToList(),(string)campInitial["return"])
            .Concat(Sequence("burnt")).ToList());
        string endingId=(string)data["ending_rule"][(string)result["family"]][(string)market["type"]];
        var ending=data["endings"][endingId];
        var endingClips=Items(ending["clips"]);
        if((string)market["extra"]=="맥주"&&ending["맥주"]!=null)endingClips=Items(ending["맥주"]);
        else if((string)market["type"]=="빠뜨림"&&(bool)market["drink"]&&ending["drink"]!=null)endingClips=Items(ending["drink"]);
        Say("엔딩: "+endingId+" "+ending["name"]);
        Phase="ending";lower.ClearLand();yield return Play(endingClips);
        while(HoldEnding)yield return null;
        yield return new WaitForSeconds(endHoldSeconds);
        Restart();
    }

    IEnumerator Preview(List<string> clips,Action done)
    {
        Phase="camp/approach";yield return Play(clips);lower.SetDim(true);done();
    }
    IEnumerator Play(List<string> clips)
    {
        lower.SetDim(false);
        foreach(string clip in clips)yield return lower.PlayCut(clip);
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
        StopAllCoroutines();
        if(rig!=null){rig.SetActive(false);Destroy(rig);}
        rig=Instantiate(rigPrefab);rig.name="Original Media Art Rig";
        opening=martReady=campReady=false;
        martWord=martBranch=campMain=campTail=-1;campVersion=0;camp=null;
        Log.Clear();Bind();StartCoroutine(Run());
    }
    void Say(string text){Log.Add(text);Debug.Log("[OriginalMediaArtFlow] "+text);}
}
