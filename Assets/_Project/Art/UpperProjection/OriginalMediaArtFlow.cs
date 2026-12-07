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
    // 방향키로 컷 넘기기 · 돌아가기 (12/7): 본 컷을 차례로 적어 두고, ← 는 앞 컷부터 다시 틀어 지금 자리까지 이어서 돌아온다
    readonly List<string> played=new();
    int pending;            // 아직 처리 안 한 방향키: + 넘기기, - 돌아가기
    bool busy,dimmed;       // busy = 컷을 트는 중
    string held;            // 지금 멈춰 있는 화면의 컷 (다시 보기가 끝나면 이 화면으로)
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
        lower.SetLines(data["lines"] as JObject);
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
            if(keyboard.rightArrowKey.wasPressedThisFrame)Step(1);
            if(keyboard.leftArrowKey.wasPressedThisFrame)Step(-1);
            if(keyboard.leftBracketKey.wasPressedThisFrame)Speed=speed/2;
            if(keyboard.rightBracketKey.wasPressedThisFrame)Speed=speed*2;
        }
        if(busy&&pending>0)lower.SkipRequested=true;       // 컷이 준비되는 동안 누른 것도 놓치지 않게 매 프레임 건넴
        else if(busy&&pending<0)lower.StopRequested=true;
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
        Phase="survey/intro"; lower.Clear();Dim(true);
        yield return Wait(()=>opening);
        Phase="opening";
        yield return Play(Sequence("opening"));
        Phase="mart/choose";
        HoldAt((string)data["mart"]["hub"]);Dim(true);
        yield return Wait(()=>martWord>=0);
        int initialIndex=martWord==13?8:MartInitial[martBranch];
        var initial=data["mart"]["initial"][initialIndex];
        var approach=Items(initial["approach"]);
        lower.Land(art.CompanionMainText(martWord));
        Phase="mart/approach";yield return Play(approach);
        Dim(true);
        yield return Wait(()=>martReady);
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
        yield return Wait(()=>camp!=null);
        Phase="camp/choose";lower.ClearLand();
        HoldAt((string)data["camp"]["hub"]);Dim(true);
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
            else if(previewDone)
            {
                if(pending<0&&played.Count>0){previewDone=false;preview=StartCoroutine(ReviewThen(()=>previewDone=true));}
                else pending=0;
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
        // 엔딩 뒤 일기장 (12/5 결정): 겪은 경로대로 문장이 적히고 질문 한 줄. 문구는 flow.json의 diary
        pending=0;
        if(data["diary"] is JObject diary)
        {
            Phase="diary";
            var lines=LowerScreen.DiaryLines(diary,(string)tail["result"],(string)market["extra"],endingId);
            Say("일기: "+string.Join(" ",lines));
            yield return lower.Diary(lines,1.8f/Mathf.Max(1f,speed),(string)diary["question"]);
        }
        while(HoldEnding)yield return null;
        yield return new WaitForSeconds(endHoldSeconds);
        Restart();
    }

    IEnumerator Preview(List<string> clips,Action done)
    {
        Phase="camp/approach";yield return Play(clips);Dim(true);done();
    }
    IEnumerator Play(List<string> clips)
    {
        Dim(false);held=null;
        foreach(string clip in clips){played.Add(clip);yield return Replay(played.Count-1);}
    }
    /// 방향키 한 번. +1 = 지금 컷 넘기기, -1 = 앞 컷으로 (멈춘 화면에서는 방금 본 컷). 여러 번 누르면 그만큼
    public void Step(int direction)
    {
        pending=direction>0?Mathf.Max(pending,0)+1:Mathf.Min(pending,0)-1;
    }
    // 적어 둔 컷을 from번째부터 끝까지 튼다. 트는 중에 → 는 그 컷을 넘기고, ← 는 한 컷씩 더 앞으로 간다
    IEnumerator Replay(int from)
    {
        int cursor=from;
        while(cursor<played.Count)
        {
            lower.Note=cursor<played.Count-1?$"  [다시 보기 {cursor+1}/{played.Count} · → 넘기기 · ← 더 앞으로]":"";
            busy=true;
            yield return lower.PlayCut(played[cursor]);
            busy=false;
            if(pending<0){cursor=Mathf.Max(0,cursor+pending);pending=0;}
            else{if(pending>0)pending--;cursor++;}
        }
        lower.Note="";
    }
    // 멈춘 화면(생각 고르기 등)에서 ← : 방금 본 컷부터 다시 보고 멈춘 화면으로 돌아온다
    IEnumerator Review()
    {
        int from=Mathf.Max(0,played.Count+pending);pending=0;
        lower.SetDim(false);
        yield return Replay(from);
    }
    IEnumerator ReviewThen(Action done){yield return Review();Resume();done();}
    void Resume(){if(held!=null)lower.Hold(held);lower.SetDim(dimmed);}
    IEnumerator Wait(Func<bool> ready)
    {
        while(!ready())
        {
            if(pending<0&&played.Count>0){yield return Review();if(!ready())Resume();}
            pending=0;
            yield return null;
        }
    }
    void Dim(bool on){dimmed=on;lower.SetDim(on);}
    void HoldAt(string cut){held=cut;lower.Hold(cut);}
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
        played.Clear();pending=0;busy=false;held=null;lower.Note="";
        Log.Clear();Bind();StartCoroutine(Run());
    }
    void Say(string text){Log.Add(text);Debug.Log("[OriginalMediaArtFlow] "+text);}
}
