namespace FlowFinalOriginal
{
using ADHD.Flow;
using UnityEngine;
using UnityEngine.SceneManagement;

// Shared full visit. Only an explicit editor rehearsal arms reporting and test capture.
public sealed class FlowRehearsal
{
    public const string ArtworkScene = "Assets/_Project/Scenes/FlowFinal.unity";
    public const string Key = "EyeTrackingDevelopment.FlowFinal.Once";
    public const string PairedKey = Key + ".Paired";
    public static bool Exhibition => global::UniGazeTracker.Exhibition;
#if UNITY_EDITOR
    public static string Report => Exhibition ? "" : UnityEditor.SessionState.GetString(Key,"");
    public static bool Paired => Exhibition || (Report.Length != 0 && UnityEditor.SessionState.GetBool(PairedKey,false));
#else
    public static string Report => "";
    public static bool Paired => Exhibition;
#endif
    public static bool Enabled => Exhibition || Report.Length != 0;
    internal static void BeginExhibition()
    {
        ClearPre();
        global::UniGazeTracker.Exhibition = true;
    }

    static global::FlowSurveyValidation.TransitionCheck before;
    internal static void SetPre(global::FlowSurveyValidation.TransitionCheck check) => before=check;
    public static void ClearPre() => before=null;
    internal static FlowRehearsal Current;
    internal static bool UsingEyes => Current != null && Current.eyes;
    static readonly bool fixedGazeHits = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-fixedGazeHits") >= 0;
    // Branches use one margin per axis. Never compound calibration and live jitter.
    internal static Vector2 ChoiceHitScale => UsingEyes && !fixedGazeHits
        ? Vector2.Max(Vector2.Max(Current.correction.HitScale, GazePad), Vector2.one*(Current.Generous ? 1.3f : 1.1f)) : Vector2.one;   // 12/17 사용자: 분기 기본 여유 맨눈 115% · 안경 130% (곱하지 않고 큰 값)
    // 12/17 운영 화면 미리보기의 시선 동그라미 (화면 비율 0~1, 아래가 0). 읽기만 함
    internal static Vector2 OperatorGaze; internal static bool OperatorGazeGood; internal static float OperatorGazeTime = -1f;
    // 12/17 관람객별 판정 여유 (VisitorGazeSpread). 시선 모드일 때만 1이 아님. 운영 화면은 읽기만 함
    internal static Vector2 GazePad => UsingEyes ? Current.spread.Scale : Vector2.one;
    internal static Vector2 OperatorSpread => UsingEyes ? Current.spread.Sigma : Vector2.zero;
    internal static Vector2 OperatorPad => Current?.phase=="survey/intro" ? GazePad : ChoiceHitScale;
    internal static bool OperatorPoor => UsingEyes && Current.spread.NeedsRecalibration;
    internal static int OperatorSpreadCount => UsingEyes ? Current.spread.Count : 0;
    readonly VisitorGazeSpread spread = new();
    Vector2 learnedPx;   // 12/17 선택 학습 치우침 (화면 픽셀, 이 관객 동안)
    readonly System.Collections.Generic.List<Vector2> learnSamples = new();
    internal static Vector2 OperatorLearned;
    // 12/17 사용자: 보정 뒤 확인 단계. 점 3개 오차가 모두 150px 이내면 3초 뒤 자동 진행, 아니면 운영자가 Enter(진행) · 1(다시 보정)
    internal static string OperatorVerify = ""; internal static bool OperatorVerifyBad;
    bool verifyWaiting; double verifyAutoAt = -1, verifyGoodUntil = -1;
    const float VerifyGoodPx = 120f;
    void GradeVerify(global::FlowSurveyValidation.TransitionCheck check)
    {
        // 12/17 사용자: "오차는 무조건 큼" → 세 점이 같은 방향으로 치우친 공통 치우침은 위치 보정 · 선택 학습이 고치므로 빼고,
        // 점끼리 들쭉날쭉한 정도(공통 치우침을 뺀 나머지)로만 판정. 공통 치우침 크기는 따로 보여 줌
        var sb = new System.Text.StringBuilder();
        var errs = new Vector2?[3]; bool missing = false; Vector2 sum = Vector2.zero; int got = 0;
        for (int i = 0; i < 3; i++) { errs[i] = check.SlotSignedErrorPx(i); if (errs[i] == null) missing = true; else { sum += errs[i].Value; got++; } }
        Vector2 common = got > 0 ? sum / got : Vector2.zero;
        float worst = 0f;
        for (int i = 0; i < 3; i++)
        {
            if (errs[i] == null) { sb.Append($"  점{i+1} 측정 안 됨"); continue; }
            float m = (errs[i].Value - common).magnitude; worst = Mathf.Max(worst, m);
            sb.Append($"  점{i+1} {m:F0}px");
        }
        sb.Append($"  (공통 치우침 {common.magnitude:F0}px, 자동으로 고침)");
        bool good = !missing && worst <= VerifyGoodPx;
        // 12/17 사용자: 풍경 질문을 보여 주며 막지 말고, 확인 단계로. 좋으면 바로 풍경 질문, 크면 풍경 질문 대신 대기 화면 →
        // 운영자 1 = 다시 보정(뒤에 점 확인 또 함) · Enter = 이대로 진행, 20초 동안 아무것도 안 누르면 이대로 진행
        verifyWaiting = !good; verifyAutoAt = good ? -1 : Now + 20;
        OperatorVerifyBad = !good;
        OperatorVerify = good ? $"보정 확인 좋음{sb}" : $"보정 오차 큼 — 1 = 다시 보정 · Enter = 이대로 진행 (20초 뒤 자동 진행){sb}";
        verifyGoodUntil = good ? Now + 6 : -1;
        Debug.Log("[보정 확인] " + OperatorVerify);
        Note("VERIFY " + OperatorVerify);
    }
    // 12/17 사용자: 안경 쓴 관객은 관대하게, 맨눈은 적당하게. 운영자 K(또는 버튼)로 켜고 끄거나, 시선 끊김이 25%를 넘으면 자동으로 켜짐. 이 관객 동안만
    // 12/17 사용자: 판정 모드 기본 · 후함을 운영자가 켜고 끔(K · 버튼). 운영자가 정한 모드는 다음 관객에도 유지. 끊김이 많은 관객은 그 관객 동안만 자동 후함
    internal static bool GenerousPinned; internal static float ModeChangedAt = -10f;
    bool generousAuto;
    internal bool Generous => GenerousPinned || generousAuto;
    internal static bool GenerousNow => GenerousPinned || (UsingEyes && Current.generousAuto);
    internal static bool GenerousAutoNow => !GenerousPinned && UsingEyes && Current.generousAuto;
    internal static float AssistRadius => GenerousNow ? 2.5f : 2.0f;
    internal static float StillTolPx => Mathf.Max(150f, 3f*Mathf.Max(OperatorSpread.x, OperatorSpread.y)*Screen.height);   // 12/17 머무름 둘레 px   // 머무르면 가까운 것 선택: 대상 칸 반 크기 대비 거리
    internal static void ToggleGenerous() { GenerousPinned = !GenerousPinned; ModeChangedAt = Time.unscaledTime; Debug.Log("[시선 판정] 모드 " + (GenerousPinned ? "후함" : "기본")); }
    // 12/17 사용자: 안경(블루라이트 코팅) 반사로 시선이 자주 끊기는 관객을 운영자가 알아보게. 최근 4초, 얼굴이 잡힌 프레임만
    internal static float OperatorDropout; internal static bool OperatorDropoutKnown;
    readonly System.Collections.Generic.Queue<(float t,bool ok)> dropFrames = new();
    void NoteDropout(bool ok)
    {
        float now=Time.unscaledTime;
        dropFrames.Enqueue((now,ok));
        while(dropFrames.Count>0 && now-dropFrames.Peek().t>4f) dropFrames.Dequeue();
        int bad=0; foreach(var f in dropFrames) if(!f.ok) bad++;
        OperatorDropoutKnown=dropFrames.Count>=15;
        OperatorDropout=dropFrames.Count>0 ? (float)bad/dropFrames.Count : 0f;
        if(!generousAuto && OperatorDropoutKnown && OperatorDropout>.25f) { generousAuto=true; Debug.Log($"[시선 여유] 시선 끊김 {OperatorDropout:P0} → 관대한 판정으로 (이 관객 동안)"); }
    }
    internal static Vector2 OperatorSurveyStable = Vector2.one;   // 12/17 운영 화면: 공간 선택 '머묾' 상자 배율
    internal bool FreshAfter(double cutoff) => displayGood && displayTime>cutoff;
    static System.IO.StreamWriter reportWriter;
    static string openReport;
    static double nextFlush;
    public static void CloseReport()
    {
        try { reportWriter?.Dispose(); }
        catch (System.IO.IOException) { }
        finally { reportWriter=null; openReport=null; }
    }
    public static void Note(string line)
    {
        string path=Report;
        if (path.Length==0) return;
        try
        {
            if(openReport!=path)
            {
                CloseReport();
                var output=new System.IO.FileStream(path,System.IO.FileMode.Append,System.IO.FileAccess.Write,
                    System.IO.FileShare.ReadWrite,16384);
                reportWriter=new System.IO.StreamWriter(output,new System.Text.UTF8Encoding(false),8192);
                openReport=path;
                nextFlush=0;
            }
            double stamp=Now;
            reportWriter.Write(stamp.ToString("F3",System.Globalization.CultureInfo.InvariantCulture));
            reportWriter.Write(' ');
            reportWriter.WriteLine(line);
            if(stamp>=nextFlush || line=="END" || line.StartsWith("PHASE ") || line.StartsWith("INPUT "))
            {
                reportWriter.Flush();
                nextFlush=stamp+.5;
            }
        }
        catch(System.IO.IOException) { CloseReport(); }
        catch(System.UnauthorizedAccessException) { CloseReport(); }
    }
    static double Now => Time.realtimeSinceStartupAsDouble;

    // The same observation interval, spatial thresholds and reset rule as the paired test.
    internal sealed class Stream
    {
        readonly global::WordFixationProbe window = new();
        // 12/17 사용자: 안경 반사 등으로 시선이 짧게 끊겨도 공간 선택이 0으로 돌아가지 않게 끊김 허용 0.72 → 1.1초 (분기 ThoughtClock.ResumeSeconds와 같게)
        internal readonly global::GazeChoiceSettings settings = new() { releaseAfter = 1.1f };
        // One full-wall Y unit covers twice as many pixels as an upper-camera unit.
        readonly global::GazeChoiceSettings wallSurveySettings = new() { stableHeight = .07f, releaseAfter = 1.1f };
        internal global::GazeChoiceSettings WallSurvey => wallSurveySettings;
        readonly global::GazeChoice choice = new();
        internal int Locked => choice.Locked;
#if UNITY_EDITOR
        internal int SurveyHit {get;private set;}=-1;
        internal bool SurveyOnRow {get;private set;}
#endif
        // Covers a deliberate blink plus the first returning sample at ~10 Hz.
        // Missing people and off-screen gaze do not get this longer grace.
        internal const double BlinkSpan=.85;
        // Tolerate a short interval only across an explicit blink. No gaze
        // accrues during it and the normal .25s frame-age gate still applies.
        internal const double BlinkLink=.36;
        internal bool PausedBlink => pausedBlink;
        internal Vector2 SurveyStable = Vector2.one;
        internal bool Generous;   // 12/17 후함 모드
        internal Vector2 StillTol = new(.06f, .07f);   // 12/17 머무름 둘레 (Capture가 관객 흔들림 · 좌표 크기로 정함)
        readonly GazeDwellAssist dwellAssist = new();   // 12/17 머무르면 가까운 답
        int fixOption = -1; readonly System.Collections.Generic.List<Vector2> fixes = new();
        Vector2? lockedDelta;   // 12/17 답이 정해진 순간 (답 중심 − 머문 위치 중앙값), 포인터 좌표
        internal bool TakeLockedDelta(out Vector2 d) { d = lockedDelta ?? default; bool had = lockedDelta.HasValue; lockedDelta = null; return had; }
   // 12/17 공간 선택의 '머묾' 상자 배율 (관객별 흔들림, Capture가 정함)
        internal int Option => Valid || pausedBlink ? choice.Option : -1;
        internal float Seconds => Valid || pausedBlink ? choice.Seconds : 0;
        internal Vector2 Position { get; private set; }
        internal bool Valid { get; private set; }
        internal double At { get; private set; } = double.NegativeInfinity;
        int previousId;
        bool pausedBlink, reacquiring, haveCandidate;
        double lastGood=double.NegativeInfinity;
        Vector2 beforeBlink, candidate;
        internal void Recenter()
        {
            window.Break();
            haveCandidate=false;
        }
        public void Clear()
        {
            window.Break();
            choice.Reset();
            dwellAssist.Reset(); fixes.Clear(); fixOption=-1; lockedDelta=null;
            Valid=false;
            At=double.NegativeInfinity;
            previousId=0;
            pausedBlink=reacquiring=haveCandidate=false;
            lastGood=double.NegativeInfinity;
        }
        public void Feed(double now, int id, double t, double age, Vector2 at, bool available,
                         global::MindSpaceSurvey.Question page, float seconds,bool blink=false,bool branch=false)
        {
            if (!double.IsFinite(t) || t<=At) return;
            var settings = page?.AcrossWall == true ? wallSurveySettings : this.settings;
            bool gap = id != previousId+1 || t-At > settings.maximumGap;
            Valid=available && !blink && age>=0 && age<=settings.maximumSampleAge && now>=t &&
                now-t<=settings.maximumSampleAge && at.x>=0 && at.x<=1 && at.y>=0 && at.y<=1;
            // The old pointer may be painted during a blink, never counted as an observation.
            bool linked = id==previousId+1 && t-At<=BlinkLink;
            bool pause = blink && !Valid && linked && age>=0 && age<=settings.maximumSampleAge &&
                now>=t && now-t<=settings.maximumSampleAge && t-lastGood<=BlinkSpan;
            bool returning = pausedBlink && Valid && linked && t-lastGood<=BlinkSpan;
            if (gap || !Valid || (pausedBlink && !returning)) window.Break();
            if(branch)
            {
                // The first point after reopening can land on a neighbour. Discard the
                // pre-blink median and require two matching fresh positions before routing.
                if(!Valid || gap) { reacquiring=true;haveCandidate=false; }
                if(Valid && reacquiring)
                {
                    if(haveCandidate && Mathf.Abs(at.x-candidate.x)<=settings.stableWidth &&
                       Mathf.Abs(at.y-candidate.y)<=settings.stableHeight)
                    {
                        window.RollingPosition(At,candidate,settings);
                        reacquiring=haveCandidate=false;
                    }
                    else
                    {
                        candidate=at;
                        haveCandidate=true;
                        Valid=false;
                        pause=returning;
                    }
                }
            }
            else reacquiring=haveCandidate=false;
            pausedBlink=pause;
            At=t;
            previousId=id;
            Position=Valid ? window.RollingPosition(t,at,settings) : pause ? beforeBlink : default;
            if(Valid) {lastGood=t;beforeBlink=Position;}
            else if(!pause) lastGood=double.NegativeInfinity;
            if (page==null || Locked>=0) return;
            if (gap && !pause && !returning) choice.Step(default,default,seconds,false,false,now,settings);
            var hit=default(global::GazeChoiceHit);
            if (Valid)
            {
                var margin=Vector2.Scale(page.GazeMargin,GazePad);   // 12/17 보던 답을 놓치지 않는 여유만 관람객별로 (들어가는 칸은 그대로)
                // 12/17 사용자: 가장 가까운 답으로 판정하되 범위는 다시 줄임 (넓으면 엉뚱한 답이 잡힘). 답 칸 반 크기 대비 거리 R 안:
                // 첫 질문(6개) 기본 1.25 · 후함 1.5, 다음 질문(3개) 기본 1.15 · 후함 1.35. 보던 답은 응시할수록 +30%.
                // 그 밖이어도 한곳에 1.2초 이상 가만히 머물면 가까운 답(기본 2.0 · 후함 2.5 안)을 고름 = '머무르면 가까운 것이 선택'.
                // 두 답의 중간쯤(가까운 쪽이 15% 이상 더 가깝지 않음)은 어느 쪽도 안 셈. 이미 보던 답은 유지
                int n=page.Options.Length, best=-1, second=-1;
                float dBest=float.MaxValue, dSecond=float.MaxValue;
                for (int i=0;i<n;i++)
                {
                    var cell=page.EntryRegion(i,true,true);
                    Vector2 d=Position-cell.center;
                    float e=new Vector2(d.x/Mathf.Max(1e-4f,cell.width*.5f),d.y/Mathf.Max(1e-4f,cell.height*.5f)).magnitude;
                    if(e<dBest){second=best;dSecond=dBest;best=i;dBest=e;}
                    else if(e<dSecond){second=i;dSecond=e;}
                }
                float radius=n>=6 ? (Generous ? 1.5f : 1.25f) : (Generous ? 1.35f : 1.15f);
                if(best==choice.Option && seconds>0f) radius*=1f+.3f*Mathf.Clamp01(choice.Seconds/seconds);
                bool unique=best>=0 && (best==choice.Option || second<0 || dSecond>=dBest*1.15f);
                bool still=dwellAssist.Still(Position,(float)t,StillTol);
                bool direct=unique && dBest<=radius;
                bool clear=direct;
                if(!direct && still)
                {   // 12/17 머무름 보조: 지금 점(튈 수 있음)이 아니라 최근 1.2초 동안 모인 곳의 중앙값으로 가장 가까운 답을 잼
                    Vector2 c=dwellAssist.Center; int ab=-1; float a1=float.MaxValue, a2=float.MaxValue;
                    for (int i=0;i<n;i++)
                    {
                        var cell=page.EntryRegion(i,true,true);
                        Vector2 d=c-cell.center;
                        float e=new Vector2(d.x/Mathf.Max(1e-4f,cell.width*.5f),d.y/Mathf.Max(1e-4f,cell.height*.5f)).magnitude;
                        if(e<a1){a2=a1;a1=e;ab=i;} else if(e<a2) a2=e;
                    }
                    if(ab>=0 && a1<=(Generous ? 2.5f : 2.0f) && (ab==choice.Option || a2>=a1*1.15f)){ best=ab; clear=true; }
                }
                for (int i=0;i<n;i++)
                {
                    var cell=page.EntryRegion(i,true,true);
                    Rect region=new Rect(cell.center,Vector2.zero);   // 고르지 않은 답: 판정 없음 (보던 답의 여유만 남김)
                    if(clear && i==best)
                    {   // 고른 답: 지금 점을 담는 칸 (중심 기준 오프셋은 그대로라 '머묾' 판정이 같음)
                        Vector2 half=new Vector2(Mathf.Abs(Position.x-cell.center.x),Mathf.Abs(Position.y-cell.center.y))+Vector2.one*.002f;
                        region=new Rect(cell.center-half,half*2f);
                    }
                    hit.Include(i,Position,region,margin,choice.Option);
                }
                // 12/17 선택 학습: 보던 답에 머무는 동안의 위치를 모아, 정해지는 순간 답 중심과의 차이를 넘김 (치우침 학습)
                if(direct && best==choice.Option && best>=0)   // 12/17: 머무름 보조로 잡힌 위치는 학습에 안 씀 (옆 답이 가까워서 골라진 경우)
                {
                    if(fixOption!=best){fixOption=best;fixes.Clear();}
                    fixes.Add(Position); if(fixes.Count>40) fixes.RemoveAt(0);
                }
            }
#if UNITY_EDITOR
            SurveyHit=hit.Id;
            SurveyOnRow=false;
            for(int i=0; Valid && !SurveyOnRow && i<page.Options.Length; i++)
            {
                var row=page.EntryRegion(i,true,true);
                SurveyOnRow=Position.y>=row.yMin && Position.y<row.yMax;
            }
#endif
            // Survey release normally expires after .72 s of wall time. Keep only a
            // verified blink alive through the return sample's camera latency.
            float release=settings.releaseAfter;
            if(pause || returning) settings.releaseAfter=Mathf.Max(release,(float)BlinkSpan+settings.maximumSampleAge);
            // 12/17 사용자: 시선이 떨리는 관객은 공간 선택에서 '최근 5점이 작은 상자 안' 조건에 계속 걸림 → 관객별 흔들림만큼 상자만 넓힘
            // (어느 답인지는 여전히 답 칸 안 · 1.15초 응시로 정함. 상자는 최대 160%)
            float sw=settings.stableWidth, sh=settings.stableHeight;
            settings.stableWidth=sw*SurveyStable.x; settings.stableHeight=sh*SurveyStable.y;
            int lockedBefore=choice.Locked;
            choice.Step(new global::GazeChoiceSample(Position,Valid,t),hit,seconds,false,false,now,settings);
            if(lockedBefore<0 && choice.Locked>=0 && choice.Locked==fixOption && fixes.Count>=5)
            {   // 12/17 선택 학습용: 정해진 답 중심 − 머문 위치 중앙값
                var xs=new System.Collections.Generic.List<float>(); var ys=new System.Collections.Generic.List<float>();
                foreach(var f in fixes){xs.Add(f.x);ys.Add(f.y);} xs.Sort(); ys.Sort();
                lockedDelta=page.EntryRegion(choice.Locked,true,true).center-new Vector2(xs[xs.Count/2],ys[ys.Count/2]);
                fixes.Clear(); fixOption=-1;
            }
            settings.stableWidth=sw; settings.stableHeight=sh;
            settings.releaseAfter=release;
        }
    }
    // Only the editor rehearsal takes this path. A new reference is measured on each visit.
    internal sealed class UpperCorrection
    {
        readonly System.Collections.Generic.List<global::FlowSurveyValidation.PoseBias> poses=new();
        global::FlowSurveyValidation.PoseBias transferable;
        global::FlowSurveyValidation.TransitionCheck.Lateral lateral;
        internal float Horizontal => lateral.bias;
        // Belongs to this visit. Clearing temporary tracking state must not resize targets.
        internal Vector2 HitScale { get; private set; } = Vector2.one;
        internal float AppliedX {get;private set;}
        internal bool Adaptive => transferable!=null;
        internal bool Carried { get; private set; }
        internal void CheckTransfer(global::FlowSurveyValidation.TransitionCheck first,
                                    global::FlowSurveyValidation.TransitionCheck second)
        {
            transferable=null;
            lateral=default;
            if(first==null || second==null || first==second || !poses.Contains(first.pose))return;
            lateral=first.VerifyLateral(second);
            if(!poses.Contains(second.pose))return;
            var a=first.CheckedBias();
            var b=second.CheckedBias();
            if(lateral.bias!=0 && b.HasValue)HitScale=second.ChoiceHitScale(b.Value,lateral);
            if(a.HasValue && b.HasValue && a.Value*b.Value>0 && second.BetterTransfer(first.pose))
                transferable=first.pose;
        }
        public bool Active=>poses.Count>0;
        public int Count=>poses.Count;
        public int Used { get; private set; }=-1;
        public bool AddChecked(global::FlowSurveyValidation.TransitionCheck dots)
        {
            var bias=dots.CheckedBias();
            if(!bias.HasValue || !Fit(dots.pose,bias))return false;
            HitScale=dots.ChoiceHitScale(bias.Value,lateral);
            return true;
        }
        public bool Fit(global::FlowSurveyValidation.PoseBias visit,float? bias)
        {
            visit.Fit(bias);
            if(!visit.Ready)return false;
            lateral=default;
            if(poses.Count==4)
            {
                if(poses[0]==transferable)transferable=null;
                poses.RemoveAt(0);
            }
            poses.Add(visit);
            Clear();
            return true;
        }
        public void Clear()
        {
            Used=-1;
            Carried=false;
            AppliedX=0;
            foreach(var pose in poses)pose.Clear();
        }
        // Scores refer only to the current posture, never to the distance to a word.
        // The last accepted pose wins ties. A small hysteresis prevents oscillation.
        public float Apply(ref Vector2 uv,ref bool ok,bool lower,float scale,global::UniGazeReply r,bool branch=false)
        {
            if(lower || !ok) {Clear();return 0;}
            ok=r.HasViewer && r.ageAtRead>=0 && r.ageAtRead<=.25 &&
                uv.x>=0 && uv.x<=1 && uv.y>=0 && uv.y<=1 && float.IsFinite(scale) && scale>0;
            if(!ok){Clear();return 0;}
            float weight=0,dy=0;
            int next=-1;
            for(int i=poses.Count-1;i>=0;i--)
            {
                var p=poses[i];
                float v=p.Offset(r.id,r.sampleTime,true,r.probeRotation,r.probeFace);
                float support=p.Support*(i==Used?1.1f:1);
                if(support<=weight)continue;
                weight=support; next=i;dy=v;
            }
            Carried=false;
            // Only the first, independently checked model can carry its offset.
            // Leave a better supported measured correction alone.
            if(transferable!=null && dy*transferable.Candidate>0 &&
                Mathf.Abs(transferable.Candidate)>Mathf.Abs(dy))
            {
                dy=transferable.Candidate;
                Carried=true;
            }
            Used=next;
            AppliedX=branch ? lateral.At(r.probeFace,r.probeRotation) : 0;
            uv.x-=AppliedX;
            uv.y-=dy*scale;
            ok=uv.y>=0 && uv.y<=1 && uv.x>=0 && uv.x<=1;
            return dy;
        }
    }
    // A visitor can browse for as long as tracking is working. This clock is
    // independent of whether they enter a word or make progress on a choice.
    internal sealed class InputTimeout
    {
        double last=-1;
        double observed=-1;
        internal void Clear() => last=observed=-1;
        // Evidence of tracking is independent of dwell and collection.
        internal void Observe(double now,global::UniGazeReply r)
        {
            if (r.calibrated && r.valid && r.probeAvailable && r.HasViewer &&
                float.IsFinite(r.probeX) && float.IsFinite(r.probeY) &&
                r.ageAtRead>=0 && r.ageAtRead<=.25 && r.sampleTime>observed &&
                now>=r.sampleTime && now-r.sampleTime<=.25)
                observed=r.sampleTime;
        }
        internal bool Expired(double now,bool choosing) => Expired(now,choosing,observed>=0,observed);
        internal bool Expired(double now,bool choosing,bool usable,double sampleTime)
        {
            if(!choosing) { Clear(); return false; }
            if(last<0) last=now;
            if(usable && sampleTime>last && sampleTime<=now && now-sampleTime<=.25)
                last=sampleTime;
            return now-last>=30;
        }
    }
    readonly InputTimeout inputTimeout=new();

    // Exactly one branch can own the open captions. Crossings preserve the
    // layout, but only consecutive observations inside a readable label count.
    internal sealed class ThoughtClock
    {
        internal const double ResumeSeconds=1.1;
        const double ExploreSeconds=2, SwitchSeconds=.45;
        internal int Owner {get;private set;}=-1;
        internal double Held {get;private set;}
        double lastHit=double.NegativeInfinity, lastFresh=double.NegativeInfinity;
        double previous=double.NegativeInfinity, switchAt, lockedAt;
        // Several fresh observations distinguish a deliberate change of tail
        // from a saccade. Never credit a blink or transfer time to another row.
        internal bool ReadingTails;
        int previousId, previousRow=-1, other=-1;
        bool consecutive,delivered;
        internal bool Locked {get;private set;}
        internal void PauseForMotion()
        {
            if(Locked) return;
            consecutive=false;
            other=-1;
            // Keep a short excursion recoverable, but a nearly finished
            // choice must be confirmed on the new, settled head pose.
            double duration=ReadingTails ? ThoughtFringe.TailDwell : ThoughtFringe.ExhibitionDwell;
            Held=System.Math.Min(Held,duration-.35);
        }
        public void Clear()
        {
            Owner=other=previousRow=-1; Held=0;
            lastHit=previous=lastFresh=double.NegativeInfinity;
            consecutive=Locked=delivered=false; previousId=0;
        }
        internal void Step(double now,int id,double t,bool fresh,bool release,int hit,int shown,int row,float duration)
        {
            if(Locked)return;
            if(release || !double.IsFinite(now)) { Clear(); return; }
            bool open=Owner>=0 && shown==Owner;
            double grace=open ? ExploreSeconds : ResumeSeconds;
            if(!double.IsFinite(t) || now<t || now-t>.25 || t<=previous)
            {
                if(!fresh || now-t>.25 || now<t) { consecutive=false; other=-1; }
                if(now-lastHit>grace+.25 || now-lastFresh>ResumeSeconds+.25)Clear();
                return;
            }
            if(t-lastHit>grace || t-lastFresh>ResumeSeconds)
            {
                Owner=other=-1; Held=0; consecutive=open=false;
            }
            double delta=t-previous;
            bool linked=id==previousId+1 && delta<=.25;
            bool count=linked && consecutive && row==previousRow;
            previous=t;previousId=id;consecutive=false;
            if(!fresh){other=-1;return;}
            lastFresh=t;
            if(row!= -1)
            {
                other=-1;
                if(!open || row<0 || (hit>=0 && hit!=Owner))return;
                hit=Owner;
            }
            if(hit<0){other=-1;return;}
            double newHold=0;
            if(Owner>=0 && hit!=Owner)
            {
                if(!linked || hit!=other){other=hit;switchAt=t;}
                // One noisy point cannot erase an established main or tail.
                // Only time spent on the new target belongs to that target.
                if(t-switchAt<(ReadingTails ? .18 : open ? SwitchSeconds : .10))return;
                if(!open || ReadingTails)newHold=t-switchAt;
            }
            other=-1;
            if(Owner!=hit){Owner=hit;Held=newHold;}
            else if(count)Held+=delta;
            lastHit=t;
            previousRow=row;
            consecutive=true;
            if(Held>=duration && count) { Locked=true; lockedAt=now; }
        }

        // Reserve the existing return animation until the gaze decision is complete.
        // The visitor can keep reading a caption right through the last sample.
        internal bool Present(double now,float seconds,out float shown)
        {
            float end=seconds-ThoughtFringe.ReturnSeconds;
            float start=ThoughtFringe.ShowAfter;
            shown=(float)Held;
            if(!Locked)
            {
                if(shown>start)shown=Mathf.Lerp(start,end,Mathf.InverseLerp(start,seconds,shown));
                return false;
            }
            shown=Mathf.Min(seconds,end+(float)(now-lockedAt));
            if(delivered || now-lockedAt<ThoughtFringe.ReturnSeconds)return false;
            delivered=true;
            return true;
        }
    }
    readonly ThoughtClock thought=new();
    int sampleId, displayId, displayedOwner=-1;
#if UNITY_EDITOR
    // Direct Play has no rehearsal file. Keep a few aggregate counters in the
    // editor log, without storing camera frames, pose vectors or gaze points.
    struct InputSummary
    {
        public int upper,lower,visitor,blink,invalid,stale,motion,away,wait,blocked;
        public int mainHits,tailHits,oneEye,bothEyes;
        public int surveyIn,surveyOffRow,surveyBetween,surveyGaps,surveyPicks;
        public float surveyMax;
        public bool mainDone,tailDone;
        public float mainHold,tailHold;
        public double started, lastInput;
        public int lastSample;
    }
    InputSummary stats;
    void ReportInput(string boundary)
    {
        if(!Exhibition || stats.started<=0) return;
        var s=stats;
        Debug.Log(FormattableStringInvariant(s,boundary));
        stats=default;
    }
    string FormattableStringInvariant(InputSummary s,string tag) => System.FormattableString.Invariant(
        $"[FlowInput] {phase} {tag} dt={s.lastInput-s.started:F2} upper={s.upper} lower={s.lower} missing={s.visitor} eyesClosed={s.blink} invalid={s.invalid} stale={s.stale} moving={s.motion} away={s.away} waiting={s.wait} blocked={s.blocked} mainHits={s.mainHits} mainMax={s.mainHold:F2} mainCommit={s.mainDone} tailHits={s.tailHits} tailMax={s.tailHold:F2} tailCommit={s.tailDone} oneEye={s.oneEye} bothEyes={s.bothEyes} surveyIn={s.surveyIn} surveyOffRow={s.surveyOffRow} surveyBetween={s.surveyBetween} surveyGaps={s.surveyGaps} surveyMax={s.surveyMax:F2} surveyPicks={s.surveyPicks}");
    void CountInput(global::UniGazeReply r, bool waiting)
    {
        if(!Exhibition) return;
        if(stats.started<=0) stats.started=Now;
        stats.lastInput=Now;
        if(waiting)stats.wait++;
        if(r.ageAtRead<0 || r.ageAtRead>.25 || Now-r.sampleTime>.25)stats.stale++;
        else if(!r.HasViewer)stats.visitor++;
        else if(r.reason=="eyes-closed")
        {
            stats.blink++;
            if(r.measuredEar!=null && r.measuredEar.Length>=2)
            {
                bool left=r.measuredEar[0]<.2f, right=r.measuredEar[1]<.2f;
                if(left && right)stats.bothEyes++;
                else if(left || right)stats.oneEye++;
            }
        }
        else if(!r.valid || !r.calibrated || !r.probeAvailable)stats.invalid++;
        else if(motion.Moving)stats.motion++;
        else if(screenReturn.Away)stats.away++;
        else if(waiting || !stream.Valid)stats.blocked++;
        else if(below)stats.lower++;
        else
        {
            stats.upper++;
            if(page!=null)
            {
                if(stream.SurveyHit>=0) stats.surveyIn++;
                else if(stream.SurveyOnRow) stats.surveyBetween++;
                else stats.surveyOffRow++;
                stats.surveyMax=Mathf.Max(stats.surveyMax,stream.Seconds);
            }
        }
        if(Now-stats.started>=10)ReportInput("interval");
    }
#endif
    bool multiple, displayRelease, displayGood;
    double displayTime=double.NegativeInfinity;
    float displayedSeconds;

    internal void ResetMain()
    {
        thought.Clear();
        displayedOwner=-1;
        displayedSeconds=0;
    }

    internal bool ReadMain(int hit,out int owner,out float held) =>
        ReadChoice(hit, ThoughtFringe.ExhibitionDwell, false, out owner, out held);

    internal bool ReadTail(int hit,out int owner,out float held) =>
        ReadChoice(hit, ThoughtFringe.TailDwell, true, out owner, out held);

    // A new stage always starts with an empty clock. Camera samples, not render
    // frames, determine dwell. Looking back at the parent cannot select a tail.
    bool ReadChoice(int hit,float seconds,bool tail,out int owner,out float held)
    {
        double now=Now;
        if(thought.ReadingTails!=tail)
        {
            // Never smooth the first new targets with a fixation on the parent.
            ResetMain();
            stream.Clear();
            displayGood=false;
        }
        thought.ReadingTails=tail;
        thought.Step(now,displayId,displayTime,displayGood,displayRelease,hit,-1,-1,seconds);
        owner=thought.Owner;
        bool done=thought.Locked;
        float shown=(float)thought.Held;
#if UNITY_EDITOR
        if(Exhibition && stats.started>0)
        {
            bool seen=displayId!=stats.lastSample && displayGood && hit>=0;
            stats.lastSample=displayId;
            if(tail)
            {
                if(seen)stats.tailHits++;
                stats.tailHold=Mathf.Max(stats.tailHold,shown);
                stats.tailDone|=done;
            }
            else
            {
                if(seen)stats.mainHits++;
                stats.mainHold=Mathf.Max(stats.mainHold,shown);
                stats.mainDone|=done;
            }
        }
#endif
        if(owner!=displayedOwner || shown<displayedSeconds || done || !displayGood)
            displayedSeconds=shown;
        else
            displayedSeconds=Mathf.MoveTowards(displayedSeconds,shown,Time.unscaledDeltaTime);
        held=displayedSeconds;
        displayedOwner=owner;
        if(!Exhibition && (lastTrace!=displayId || done))
        {
            lastTrace=displayId;
            Note(System.FormattableString.Invariant($"HOLD {displayId} {phase} hit={hit} owner={owner} tail={tail} fresh={displayGood} clear={displayRelease} held={thought.Held:F3} commit={done}"));
        }
        if(done)ResetMain();
        return done;
    }
    int lastTrace=-1;


    // The 3-dot check is explicit. It never derives an anchor from the word under the pointer.
    bool refreshing;
    float refreshHint;
    string refreshText;
    void FinishRefresh(bool cancel)
    {
        if(!refreshing)return;
        bool kept=!cancel && correction.AddChecked(post);
        if(kept)spread.Clear();
        Note("POSE_REFRESH accepted="+kept+" count="+correction.Count+" hits="+ChoiceHitScale);
        flow.CalibrationPaused=false;
        refreshing=false;
        post=null;
        ResetRead();
        refreshHint=(float)Now+2;
        refreshText=kept?"자세 보정 완료":"기존 보정 유지";
    }
    bool CheckRefresh(ExhibitionCalibration.PointerMode? key,UpperProjectionParticles art)
    {
        if(refreshing)
        {
            if(key==ExhibitionCalibration.PointerMode.Mouse) {FinishRefresh(true);Switch(false,"key2");}
            else if(!source || !source.IsCalibrated){FinishRefresh(true);Switch(false,"lost");}
            else if(post.Finished(Now,true))FinishRefresh(false);
            return true;
        }
        var kb=UnityEngine.InputSystem.Keyboard.current;
        if(kb==null || !(kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) ||
           post!=null || pendingPost || !source || !source.IsCalibrated || source.GazeCoverage!="original-fit" ||
           !((phase=="survey/intro" && (page!=null || (!eyes && art.RehearsalOpeningChoice))) ||
             (phase=="mart/choose" && art.CompanionMarketChoiceReady &&
              art.CurrentNavigationBeat==UpperProjectionParticles.NavigationBeat.MarketChoice) ||
             (phase=="camp/choose" && art.RehearsalCampChoice)))return false;
        if(thought.Locked || art.RehearsalReleasing)return false;
        if(!eyes)Switch(true,"key3");
        ResetRead();
        art.SetMouseSuppressedForGaze(false);
        art.SetMouseSuppressedForGaze(true);
        art.SetExternalPointer(default,false);
        flow.SetLowerGaze(default,false);
        flow.CalibrationPaused=true;
        refreshing=true;
        post=new global::FlowSurveyValidation.TransitionCheck(false,Now,true);
        Note("POSE_REFRESH start "+phase);
        return true;
    }
    // Match the present posture against measured references only. After a
    // sustained move, stop averaging the old screen position into the new one.
    internal sealed class Posture
    {
        bool known, moving;
        Vector4 baseline;
        double seen;
        internal void Clear() { known=moving=false; }
        internal bool Changed(global::UniGazeReply r)
        {
            var f=r.probeFace;
            var h=r.probeRotation;
            if(f==null || f.Length<3 || h==null || h.Length==0 || !(f[2]>0) ||
                !float.IsFinite(f[0]+f[1]+f[2]+h[0])) { Clear();return false; }
            var pose=new Vector4(f[0],f[1],f[2],h[0]);
            bool prior=known && r.sampleTime>seen && r.sampleTime-seen<=.50;
            seen=r.sampleTime;
            if(!prior) { known=true;moving=false;baseline=pose;return false; }
            bool away=Mathf.Abs(pose.x-baseline.x)>.025f || Mathf.Abs(pose.y-baseline.y)>.02f ||
                Mathf.Abs(pose.z-baseline.z)>baseline.z*.12f || Mathf.Abs(pose.w-baseline.w)>.14f;
            bool changed=away && moving;
            if(changed)baseline=pose;
            moving=away && !changed;
            return changed;
        }
    }
    // Suppress unstable motion across both screens. Keep the fitted camera
    // and require fresh samples at the new posture before allowing dwell.
    internal sealed class MotionGate
    {
        Vector3 reference;
        Vector3 rotation, previousRotation;
        bool linkedBefore, known;
        double anchorTime;
        int previous, count, occludedId;
        double since,last,occludedAt=double.NegativeInfinity;
        internal bool Moving { get; private set; }
        internal void Clear(){ Moving=false;count=0;linkedBefore=known=false;occludedAt=double.NegativeInfinity; }
        bool Shifted(Vector3 current, Vector3 angles, bool measureRotation)
        {
            float dx=(current.x-reference.x)/.025f,dy=(current.y-reference.y)/.020f;
            float dz=(current.z-reference.z)/(.12f*reference.z);
            return dx*dx+dy*dy+dz*dz>1f ||
                (measureRotation && (Mathf.Abs(angles.x-rotation.x)>.14f ||
                                     Mathf.Abs(angles.y-rotation.y)>.14f ||
                                     Mathf.Abs(angles.z-rotation.z)>.16f));
        }
        internal bool Pause(global::UniGazeReply r)
        {
            var f=r.probeFace;var h=r.probeRotation;
            bool closed=r.reason=="eyes-closed";
            if(!r.HasViewer || !r.calibrated || (!closed && (!r.valid || !r.probeAvailable)) ||
                f==null || f.Length<3 || h==null || h.Length==0 ||
                !float.IsFinite(f[0]+f[1]+f[2]+h[0]) || f[2]<=0 ||
                !double.IsFinite(r.sampleTime) || !(r.ageAtRead>=0 && r.ageAtRead<=.25))
            {
                occludedAt=double.NegativeInfinity;
                count=0;
                return Moving;
            }
            // Interocular distance is a depth cue, not a measured distance.
            // Rotation can also shorten it. Never scale gaze by this value.
            var current=new Vector3(f[0],f[1],f[2]);
            var angles=new Vector3(h[0],h.Length>1 && float.IsFinite(h[1])?h[1]:0,
                                   h.Length>2 && float.IsFinite(h[2])?h[2]:0);
            // The tracker can return head landmarks while withholding the gaze.
            // A single blink can perturb those landmarks. Only two consecutive
            // displaced poses can start a pause, and neither can end one.
            if(closed)
            {
                count=0;
                if(known && r.sampleTime>last && Shifted(current,angles,h.Length>=3))
                {
                    if(r.id==occludedId+1 && r.sampleTime>occludedAt && r.sampleTime-occludedAt<=.25)
                        Moving=true;
                    occludedId=r.id;
                    occludedAt=r.sampleTime;
                }
                else occludedAt=double.NegativeInfinity;
                return Moving;
            }
            occludedAt=double.NegativeInfinity;
            bool linked=count>0 && previous+1==r.id && r.sampleTime>last && r.sampleTime-last<=.25;
            // A turn, nod or lean can occur entirely between two usable eye frames.
            // Preserve the pose reference across the gap, never the old gaze point.
            if(!linked && known && r.sampleTime>last && Shifted(current,angles,true)) Moving=true;
            known=true;
            previous=r.id;last=r.sampleTime;
            if(!linked)
            {
                count=1;reference=current;since=anchorTime=last;
                rotation=previousRotation=angles;linkedBefore=false;
                return Moving;
            }
            // Cancel alternating landmark jitter. Compare to a short fixed
            // baseline, so a sequence of small diagonal moves is visible.
            var smoothed=.5f*(previousRotation+angles);
            previousRotation=angles;
            bool shifted=Shifted(current,smoothed,linkedBefore);
            linkedBefore=true;
            if(shifted)
            {
                reference=current;rotation=smoothed;since=anchorTime=last;count=1;
                Moving=true;
                return true;
            }
            count++;
            if(Moving && count>=3 && last-since>=.12)Moving=false;
            if(!Moving && last-anchorTime>=.45)
            { reference=current;rotation=smoothed;anchorTime=last; }
            return Moving;
        }
    }

    // No old dwell or median may carry across an excursion off both displays.
    // Only fresh, explicitly closed eyes on the same tracked visitor count as a blink.
    internal sealed class ScreenReturn
    {
        double lastVisible=double.NaN,lastBlink=double.NegativeInfinity,previous,first;
        int id,count;
        internal bool Away {get;private set;}
        internal void Clear(){lastVisible=double.NaN;lastBlink=double.NegativeInfinity;Away=false;count=0;}
        internal bool Pause(global::UniGazeReply r,bool visible,bool moving=false)
        {
            double t=r.sampleTime;
            bool tracked=r.HasViewer && double.IsFinite(t) && r.ageAtRead>=0 && r.ageAtRead<=.25;
            bool closed=tracked && !moving && r.reason=="eyes-closed";
            bool fresh=visible && tracked && !closed && r.valid && r.calibrated && r.probeAvailable;
            bool linked= t>lastBlink && t-lastBlink<=Stream.BlinkLink;
            bool blink=!Away && !moving && (closed && (t-lastVisible<=Stream.BlinkLink || linked) || fresh && linked);
            lastBlink=closed && blink ? t : double.NegativeInfinity;
            if(!Away && t-lastVisible>(blink ? Stream.BlinkSpan : .50)) {Away=true;count=0;}
            if(!fresh){count=0;return Away;}
            if(Away)
            {
                if(count==0 || r.id!=id+1 || t<=previous || t-previous>.25)
                {first=t;count=0;}
                previous=t;id=r.id;
                // Confirm screen visibility while motion settles. Both gates
                // must pass on this sample before gaze can resume.
                if(++count<3 || t-first<.12 || moving)return true;
                Away=false;
            }
            if(!moving)lastVisible=t;
            return false;
        }
    }

    // An idle mouse must not pick a word when the backup becomes available.
    internal sealed class ReturnGate
    {
        int previous,count;
        double first,last;
        Vector2 mouseAt;
        bool hasMouse;
        internal bool Waiting { get; private set; }
        internal void Cancel(){ Waiting=false;count=0; }
        internal void Begin(Vector2? cursor)
        {
            Waiting=true;count=0;hasMouse=cursor.HasValue;mouseAt=cursor.GetValueOrDefault();
        }
        internal bool MouseUsed(Vector2? cursor,bool pressed)
        {
            if(!Waiting)return false;
            if(pressed)return true;
            if(!cursor.HasValue)return false;
            if(!hasMouse){hasMouse=true;mouseAt=cursor.Value;}
            return (mouseAt-cursor.Value).sqrMagnitude>=36;
        }
        internal void Observe(double now,global::UniGazeReply r,bool onScreen)
        {
            if(!Waiting)return;
            if(!onScreen || !r.seatTracking || !r.HasViewer || !r.valid || !r.calibrated ||
               !r.probeAvailable || !(r.ageAtRead>=0 && r.ageAtRead<=.25) ||
               !(now>=r.sampleTime && now-r.sampleTime<=.25))
            {count=0;return;}
            if(count==0 || r.id!=previous+1 || r.sampleTime<=last || r.sampleTime-last>.25)
            {count=0;first=r.sampleTime;}
            count++;previous=r.id;last=r.sampleTime;
        }
        internal bool Ready(double now) => Waiting && count>=5 && last-first>=.35 && now>=last && now-last<=.25;
    }
    internal sealed class LowerCrossing
    {
        double first=double.NegativeInfinity;
        int previous=-1;
        internal void Clear(){first=double.NegativeInfinity;previous=-1;}
        internal bool Confirm(int id,double t,bool lower)
        {
            if(!lower){Clear();return false;}
            if(id<=previous)return false;
            bool confirmed=id==previous+1 && t>first && t-first<=.25;
            previous=id; first=t;
            return confirmed;
        }
    }
    readonly LowerCrossing crossing=new();
    readonly Posture posture=new();
    readonly MotionGate motion=new();
    readonly ScreenReturn screenReturn=new();
    readonly ReturnGate returning=new();
    readonly bool follow=Paired;
    UpperCorrection correction=new();
    readonly Stream stream=new();
    readonly OriginalMediaArtFlow flow;
    readonly LowerScreen lower;
    global::UniGazeTracker source;
    global::ExhibitionCalibration recovery;
    global::FlowSurveyValidation.TransitionCheck post;
    global::MindSpaceSurvey.Question page;
    MindSpaceSurvey.Question owner;
    bool eyes, pendingPost, below, subscribed, wallPointer;
    double acceptAt, hintUntil, assistQuietUntil;
    float holdSeconds;
    int samples, received;
    string phase;
    public FlowRehearsal(OriginalMediaArtFlow flow,LowerScreen lower)
    {
        Current=this;
        this.flow=flow;
        this.lower=lower;
        source=Object.FindAnyObjectByType<global::UniGazeTracker>();
        eyes=source && source.IsCalibrated && source.GazeCoverage=="original-fit";
        pendingPost=eyes;
        if (source) source.SurveyFrameChecked+=Capture;
        flow.AutoPilot=false;
        if (!eyes) hintUntil=Now+4;
        Note($"FLOW {Screen.width}x{Screen.height} eyes={eyes} camera={(source ? source.ActiveCameraName : "-")}");
    }
    void RecordMart(int word,int branch) => Note($"MART word={word} branch={branch} gaze={eyes}");
    void RecordCamp(CampChapter camp)
    {
        camp.CompanionCommitted+=(main,tail)=>Note($"CAMP main={main} tail={tail} gaze={eyes}");
    }

    void ResetRead()
    {
        stream.Clear();
        thought.Clear();
        displayedOwner=-1;
        displayTime=double.NegativeInfinity;
        displayGood=displayRelease=multiple=false;
        if (flow && flow.Artwork) flow.Artwork.SetLowerWallGaze(default,false);
        correction.Clear();
        page=null;
        owner=null;
        inputTimeout.Clear();
        posture.Clear();
        motion.Clear();
        screenReturn.Clear();
        crossing.Clear();
        acceptAt=Now;
    }
    void Switch(bool enable,string reason)
    {
#if UNITY_EDITOR
        ReportInput(reason);
#endif
        returning.Cancel();
        if(refreshing)FinishRefresh(true);
        eyes=enable;
        if (pendingPost || post != null) ClearPre();
        post=null;
        pendingPost=false;
        ResetRead();
        flow.AutoPilot=false;
        if(flow.Artwork)
        {
            flow.Artwork.SetMouseSuppressedForGaze(eyes);
            flow.Artwork.SetExternalPointer(default,false);
        }
        if(eyes) flow.SetLowerGaze(default,false);
        else flow.UseMouseForLowerGaze();
        hintUntil=Now+3;
        refreshHint=0;
        Note("INPUT eyes="+eyes+" reason="+reason);
    }

    // Branch words share one bottom-up viewport across both projectors.
    // Preserve out-of-wall samples as misses, including mouse positions.
    internal static bool WallPoint(Vector2 pixel,out Vector2 uv)
    {
        int w=Screen.width, h=Screen.height;
        uv=default;
        if(!(pixel.x>=0 && pixel.x<w && pixel.y>=0 && pixel.y<h)) return false;
        uv=new Vector2(pixel.x/w,pixel.y/h);
        return true;
    }

    void Capture(global::UniGazeReply r)
    {
        if (!eyes || !source || !source.IsCalibrated || !flow || !lower || !flow.Artwork || r.sampleTime<acceptAt) return;
        inputTimeout.Observe(Now,r);
        var camera=flow.Artwork.CompanionCamera;
        if (!camera) return;
        if (post!=null)
        {
            post.ReadProbe(r);
            if (!Exhibition) Note("TR_FRAME "+global::FlowSurveyValidation.FrameState(r));
            return;
        }
        // The tracker callback can precede Tick on a handoff frame.
        if(wallPointer!=flow.Artwork.UsesWallPointer) return;
        bool ok=r.calibrated && r.valid && r.reason!="eyes-closed" && r.HasViewer && r.probeAvailable && float.IsFinite(r.probeX) && float.IsFinite(r.probeY);
        if(r.HasViewer) NoteDropout(ok);   // 12/17 운영 화면 '시선 끊김 %' (얼굴은 잡혔는데 눈을 못 읽은 프레임 비율, 최근 4초)
        Vector2 screen=new Vector2((.5f+r.probeX)*Screen.width,(.5f-r.probeY)*Screen.height);
        Vector2 uv=default;
        bool isLower=false;
        // Choices and their subsequent flight use the same continuous wall.
        // Dwell remains gated by the actual choice state.
        if (wallPointer)
            ok=ok && WallPoint(screen,out uv);
        else if (ok && lower.Centred && page==null && !flow.Artwork.WallOpening &&
                 lower.TryScreenPointInFrame(screen,out uv))
            isLower=true;
        else if (ok && camera.pixelRect.Contains(screen))
            uv=camera.ScreenToViewportPoint(screen);
        else if (ok && flow.Artwork.WallOpening && screen.x >= 0 && screen.x < Screen.width &&
                 screen.y >= 0 && screen.y < camera.pixelRect.yMin)
        {
            // Lower scenery is interactive, but never an answer or a film object.
            uv=new Vector2(screen.x/Screen.width,screen.y/camera.pixelRect.yMin);
            isLower=true;
        }
        else if (ok && page==null && lower.TryScreenPointInFrame(screen,out uv))
            isLower=true;
        else ok=false;
        if(follow)
        {
            bool wasMoving=motion.Moving;
            bool onScreen=ok && Now>=r.sampleTime && Now-r.sampleTime<=.25;
            // Keep the last surface while in transit. An unconfirmed crossing
            // must neither clear a preview nor start collecting on the video.
            if(motion.Pause(r)){ok=false;isLower=below;}
            if(wasMoving!=motion.Moving)
            {
                if(motion.Moving) thought.PauseForMotion();
                stream.Recenter();
                posture.Clear();
                correction.Clear();
                crossing.Clear();
                Note($"MOTION {r.id} {phase} moving={motion.Moving}");
            }
            if(returning.Waiting)
            {
                returning.Observe(Now,r,ok);
#if UNITY_EDITOR
                CountInput(r,true);
#endif
                return;
            }
            bool away=screenReturn.Away;
            if(screenReturn.Pause(r,onScreen,motion.Moving))
            {ok=false;isLower=below;}
            if(away!=screenReturn.Away)
            {
                if(!thought.Locked)thought.Clear();
                if(stream.Locked<0)stream.Clear();
                posture.Clear();correction.Clear();crossing.Clear();
                Note($"SCREEN {r.id} {phase} away={screenReturn.Away}");
            }
        }
        bool branch=phase=="mart/choose" || phase=="camp/choose";
        bool lowerConfirmed=crossing.Confirm(r.id,r.sampleTime,isLower && ok && r.HasViewer &&
            r.ageAtRead>=0 && r.ageAtRead<=.25);
        if(branch && !below && isLower && !lowerConfirmed)
        {
            // One noisy frame across the seam neither collects below nor erases a thought.
            ok=isLower=false;
        }
        if (below!=isLower) {stream.Clear(); correction.Clear();posture.Clear();}
        if(ok && !isLower && r.HasViewer && r.ageAtRead>=0 && r.ageAtRead<=.25 && posture.Changed(r))
        {
            stream.Recenter();
            correction.Clear();
            Note($"POSTURE {r.id} {phase} recenter");
        }
        bool hadCorrection=correction.Used>=0;
        float scale=wallPointer ? 1f : Screen.height/camera.pixelRect.height;
        // Survey answers can use the same independently verified
        // lateral correction as the branches, without snapping to a word.
        float offset=correction.Apply(ref uv,ref ok,isLower,scale,r,follow && (branch || page!=null));
        if(ok && !isLower && learnedPx!=Vector2.zero)
        {   // 12/17 선택 학습: 풍경 질문에서 배운 치우침을 위 화면 · 벽 시선에 되돌려 적용 (화면 픽셀 → 지금 좌표)
            Vector2 space=wallPointer ? new Vector2(Screen.width,Screen.height) : camera.pixelRect.size;
            uv+=new Vector2(learnedPx.x/Mathf.Max(1f,space.x),learnedPx.y/Mathf.Max(1f,space.y));
            ok=uv.x>=0 && uv.x<=1 && uv.y>=0 && uv.y<=1;
        }
        // A pose fit needs three fresh frames after interruption. Do not let the
        // uncorrected warm-up coordinates dominate the recovered screen position.
        if(branch && !hadCorrection && correction.Used>=0) stream.Recenter();
        below=isLower;
        sampleId=r.id;
        multiple=r.measuredFaces>1 && !r.HasViewer;
        bool blink=r.reason=="eyes-closed" && r.HasViewer && !motion.Moving;
#if UNITY_EDITOR
        if(Exhibition && page!=null && double.IsFinite(stream.At) && r.sampleTime-stream.At>stream.settings.maximumGap)
            stats.surveyGaps++;
#endif
        if(page!=null)
        {   // 12/17 공간 선택 '머묾' 상자: 흔들림(68% 백분위)의 3배가 들어가게, 100~160%. 40샘플 전에는 100%
            var ss=page.AcrossWall ? stream.WallSurvey : stream.settings;
            Vector2 boxPx=wallPointer ? new Vector2(ss.stableWidth*Screen.width,ss.stableHeight*Screen.height)
                : Vector2.Scale(new Vector2(ss.stableWidth,ss.stableHeight),camera.pixelRect.size);
            Vector2 need=spread.Count>=40 ? 3f*spread.Sigma*Screen.height : Vector2.zero;
            stream.SurveyStable=new Vector2(Mathf.Clamp(need.x/Mathf.Max(1f,boxPx.x),1f,1.6f),Mathf.Clamp(need.y/Mathf.Max(1f,boxPx.y),1f,1.6f));
            OperatorSurveyStable=stream.SurveyStable;
        }
        stream.Generous=Generous;
        stream.StillTol=GazeDwellAssist.Tol(wallPointer ? new Vector2(Screen.width,Screen.height) : camera.pixelRect.size);
        stream.Feed(Now,r.id,r.sampleTime,r.ageAtRead,uv,ok,isLower ? null : page,holdSeconds,blink,branch && !isLower);
        if(stream.TakeLockedDelta(out var lockDelta))
        {   // 12/17 사용자: 동그라미가 문구 오른쪽 위로 가 있는 관객 → 정해진 답으로 치우침을 배움 (60%씩, 축마다 최대 180px, 너무 큰 차이는 무시)
            Vector2 space=wallPointer ? new Vector2(Screen.width,Screen.height) : camera.pixelRect.size;
            Vector2 px=Vector2.Scale(lockDelta,space);
            if(Mathf.Abs(px.x)<=260f && Mathf.Abs(px.y)<=260f)
            {   // 12/17 사용자: "잘못 골라진 답으로 배우면 계속 꼬임" → 답마다 '그때 필요했던 전체 치우침'(지금 보정 + 차이)을 모으고,
                // 두 답 이상이 서로 100px 안으로 같은 방향일 때만 그 평균을 적용. 혼자 다른 답(잘못 고른 것)은 무시. 최대 150px
                learnSamples.Add(learnedPx+px);
                Vector2 bestMean=default; int bestCount=0;
                foreach(var a in learnSamples)
                {
                    Vector2 sum=Vector2.zero; int c=0;
                    foreach(var b in learnSamples) if((a-b).magnitude<=100f){sum+=b;c++;}
                    if(c>bestCount){bestCount=c;bestMean=sum/c;}
                }
                if(bestCount>=2)
                {
                    learnedPx=new Vector2(Mathf.Clamp(bestMean.x,-150f,150f),Mathf.Clamp(bestMean.y,-150f,150f));
                    OperatorLearned=learnedPx;
                }
                Debug.Log(System.FormattableString.Invariant($"[선택 학습] 차이 {px.x:F0},{px.y:F0}px · 모은 {learnSamples.Count}개 중 같은 방향 {bestCount}개 → 치우침 보정 {learnedPx.x:F0},{learnedPx.y:F0}px"));
                Note(System.FormattableString.Invariant($"LEARN {px.x:F0},{px.y:F0} agree={bestCount}/{learnSamples.Count} -> {learnedPx.x:F0},{learnedPx.y:F0}"));
            }
        }
        if(stream.Valid && !isLower && !blink && !motion.Moving)
        {   // 12/17 관람객별 흔들림: 이번 점과 최근 중앙값의 차이를 화면 높이 비율로 (위 화면 좌표 · 벽 좌표 모두 픽셀로 맞춤)
            Vector2 px=wallPointer ? new Vector2(Screen.width,Screen.height) : camera.pixelRect.size;
            Vector2 before=spread.Scale;
            spread.Add(Vector2.Scale(uv-stream.Position,px)/Mathf.Max(1f,Screen.height),
                thought.Owner>=0);   // 12/17: 분기 문구를 보는 동안만 고정 (공간 선택에선 늘 답을 보고 있어 값이 안 생겼음)
            if(Mathf.Abs(spread.Scale.x-before.x)>.04f || Mathf.Abs(spread.Scale.y-before.y)>.04f)
                Debug.Log(System.FormattableString.Invariant($"[시선 여유] 흔들림 가로 {spread.Sigma.x*Screen.height:F0}px 세로 {spread.Sigma.y*Screen.height:F0}px → 판정 여유 가로 {OperatorPad.x:P0} 세로 {OperatorPad.y:P0} (샘플 {spread.Count}, 재보정 권장 {spread.NeedsRecalibration})"));
        }
        if(!Exhibition && (page!=null || phase=="camp/choose" || phase=="mart/choose"))
            Note(System.FormattableString.Invariant($"POSE {r.id} {phase} enabled={correction.Active} lower={below} dy={offset:F6} anchor={correction.Used} valid={stream.Valid} carry={correction.Carried} moving={motion.Moving} pos={stream.Position.x:F4},{stream.Position.y:F4} dx={correction.AppliedX:F6} away={screenReturn.Away}"));
        if(!Exhibition && (phase=="camp/choose" || phase=="mart/choose"))
        {
            int focus=flow.SoundFocus(out float dwell);
            Note(System.FormattableString.Invariant($"FOCUS {r.id} {phase} target={focus} dwell={dwell:F3} valid={stream.Valid} lower={below} pos={stream.Position.x:F4},{stream.Position.y:F4} reason={r.reason}"));
        }
        received++;
#if UNITY_EDITOR
        CountInput(r,false);
#endif
        if (stream.Valid) samples++;
    }

    // Only a deliberate 1 after a hard loss requests a new fit.
    void RecoverInPlace()
    {
        if (recovery) return;   // 12/18: 같은 프레임에 두 번 열리지 않게
        if (source) source.SurveyFrameChecked-=Capture;
        flow.CalibrationPaused=true;
        ClearPre();
        recovery=new GameObject("FlowFinal camera recovery").AddComponent<global::ExhibitionCalibration>();
        Note("RECOVER start "+phase);
        recovery.BeginOverlay(input =>
        {
            source=recovery.Tracker;
            recovery=null;
            correction=new UpperCorrection();
            spread.Clear();
            if (source) source.SurveyFrameChecked+=Capture;
            bool ready=input==global::ExhibitionCalibration.PointerMode.EyeTracking &&
                       source && source.IsCalibrated && source.GazeCoverage=="original-fit";
            Switch(ready,"recovery");
            if(ready) pendingPost=true;   // 12/17: 다시 보정한 뒤에도 보정 확인 한 번 더
            flow.CalibrationPaused=false;
        });
    }
    public void Tick()
    {
        if (recovery) return;
        var art=flow.Artwork;
        if(!art || !lower) return;
        if(!Exhibition && !subscribed)
        {
            art.CompanionMartSelected+=RecordMart;
            art.CompanionCampStarted+=RecordCamp;
            subscribed=true;
        }
        // MA-6 temporarily restores the film without leaving mart/choose.
        // Discard samples from the previous coordinate system on both edges.
        bool wasWall=wallPointer;
        wallPointer=art.UsesWallPointer;
        if(wallPointer!=wasWall) below=false;
        if (phase!=flow.Phase)
        {
#if UNITY_EDITOR
            ReportInput("next");
#endif
            Note($"PHASE {phase} -> {flow.Phase} gaze={eyes} previous_samples={samples}/{received}");
            phase=flow.Phase;
            if(phase=="survey/intro") { spread.Clear(); stream.SurveyStable=Vector2.one; OperatorSurveyStable=Vector2.one; learnedPx=Vector2.zero; OperatorLearned=Vector2.zero; learnSamples.Clear(); }   // 12/17 다음 관객은 처음부터 다시 잼
            samples=received=0;
            ResetRead();
            if(phase=="diary" && source) { source.StopCamera(); Switch(false,"diary"); hintUntil=0; }
        }
        else if(wallPointer!=wasWall) ResetRead();
        var key=ExhibitionCalibration.ReadModeKey();
        if (key.HasValue) assistQuietUntil=0;
        if(!returning.Waiting && CheckRefresh(key,art))return;
        if(key==ExhibitionCalibration.PointerMode.Mouse && eyes) Switch(false,"key2");
        // 12/18 사용자: "1번이 중간에 시선 보정하는 걸로 알고 있는데 안 됨" — 예전엔 마우스 모드일 때만(보정이 있으면 시선으로만 바꿈) 받았음.
        // 이제 일기장이 아니면 시선 · 마우스 어느 때든 1 = 그 자리에서 9점 다시 보정 (끝나면 보정 확인 한 번 더). 보정 확인 대기 중의 1은 ReadQuestion이 받음
        if(key==ExhibitionCalibration.PointerMode.EyeTracking && phase!="diary" && !verifyWaiting)
        {
            Note($"KEY1 recalibrate phase={phase} eyes={eyes}");
            RecoverInPlace(); return;
        }
        if (!eyes) return;
        if (!source || !source.IsCalibrated || flow.AutoPilot)
        {
            Note($"INTERRUPTION phase={phase} source={(source?source.Phase.ToString():"missing")} auto={flow.AutoPilot}");
            Switch(false,"lost");
            return;
        }
        if(returning.Waiting)
        {
            var mouse=UnityEngine.InputSystem.Mouse.current;
            if(returning.MouseUsed(mouse?.position.ReadValue(),mouse!=null && mouse.leftButton.wasPressedThisFrame))
                Switch(false,"mouse-after-loss");
            else if(returning.Ready(Now))
                Switch(true,"viewer-returned");
            return;
        }
        bool choosing=page!=null || (phase=="mart/choose" && art.CompanionMarketChoiceReady &&
            art.CurrentNavigationBeat==UpperProjectionParticles.NavigationBeat.MarketChoice) ||
            (phase=="camp/choose" && art.RehearsalCampChoice);
        bool fresh=post==null && stream.Valid && Now>=stream.At && Now-stream.At<=stream.settings.maximumSampleAge;
        if(inputTimeout.Expired(Now,choosing && post==null))
        {
            if(follow && source.GazeCoverage=="original-fit" && !thought.Locked)
            {
                ResetRead();
                returning.Begin(UnityEngine.InputSystem.Mouse.current?.position.ReadValue());
                art.SetExternalPointer(default,false);
                flow.SetLowerGaze(default,false);
                Note("WAIT viewer-or-mouse "+phase);
                return;
            }
            Switch(false,"no-valid-gaze-30s");
            return;
        }
        displayId=sampleId;
        displayTime=stream.At;
        displayGood=fresh && !below;
        displayRelease=multiple || below;
        art.SetMouseSuppressedForGaze(true);
        // Freeze the line at the last observed word. ReadChoice still sees displayGood=false,
        // so neither a blink nor its tentative first returning point can advance the timer.
        bool frozen=thought.Owner>=0 && stream.PausedBlink && !displayRelease && post==null &&
                    Now>=stream.At && Now-stream.At<=stream.settings.maximumSampleAge;
        art.SetExternalPointer(stream.Position,displayGood || frozen);
        OperatorGaze=stream.Position; OperatorGazeGood=displayGood || frozen; OperatorGazeTime=Time.unscaledTime;
        art.SetLowerWallGaze(stream.Position,fresh && below && art.WallOpening);
        flow.SetLowerGaze(stream.Position,fresh && below && !art.WallOpening);
    }

    internal bool CheckingPose => pendingPost || post!=null || refreshing || verifyWaiting;   // 12/17: 보정 확인 대기 중엔 풍경 질문을 그리지 않음
    internal bool CanAssist(bool camp) => Exhibition && flow && !flow.AutoPilot &&
        !recovery && !CheckingPose && !flow.CalibrationPaused && flow.Artwork &&
        flow.Artwork.isActiveAndEnabled && flow.Phase==(camp ? "camp/choose" : "mart/choose");
    global::MarketLettering surveyFace;
    global::PlaceQuestionPrint surveyPrint;
    internal void PaintQuestion(Camera camera, MindSpaceSurvey survey, int option, float progress, float release)
    {
        if (CheckingPose || Event.current.type!=EventType.Repaint) return;
        surveyFace ??= new global::MarketLettering();
        surveyPrint ??= new global::PlaceQuestionPrint(surveyFace, rehearsal:true);
        surveyPrint.DrawRehearsal(camera,survey.Page.GazePage,survey.Stage,option,progress,release);
    }

    internal bool ReadQuestion(MindSpaceSurvey.Question question,float seconds,out int option,out float held)
    {
        option=-1; held=0;
        if(refreshing)return false;
        if (pendingPost)
        {
            pendingPost=false;
            post=new global::FlowSurveyValidation.TransitionCheck(false,Now);
            ResetRead();
        }
        if(post!=null)
        {
            if(!post.Finished(Now,source && source.IsCalibrated))
            {
                int slot=post.Slot;
                OperatorVerify=slot>=0 ? $"보정 확인 중 · 점 {slot+1}/3 을 보는 중" : "보정 확인 준비 중";
                OperatorVerifyBad=false;
                return false;
            }
            GradeVerify(post);
            var bias=post.BiasY();
            bool added=Paired && before!=null && correction.AddChecked(before);
            bool accepted=correction.AddChecked(post);
            if(added)correction.CheckTransfer(before,post);
            ClearPre();
            if(!accepted && !added)
            {
                refreshText=Paired ? "9점 보정 유지" : "9점 보정 유지   ·   필요하면 3번으로 자세 보정";
                refreshHint=(float)Now+3;
            }
            Note($"POSE_BANK pre={added} count={correction.Count} one_check={!Paired} accepted={accepted} hits={ChoiceHitScale}");
            if(Paired)Note(System.FormattableString.Invariant($"POSE_FOLLOW checked_transfer={correction.Adaptive} checked_horizontal={correction.Horizontal:F6}"));
            Note(System.FormattableString.Invariant($"POSE_FIT ready={correction.Active} y={bias:F7} scope=upper"));
            post=null;
        }
        if(verifyWaiting && Now>=verifyAutoAt)
        { verifyWaiting=false; verifyAutoAt=-1; OperatorVerify=""; OperatorVerifyBad=false; Note("VERIFY auto-continue"); }
        if(verifyWaiting)
        {   // 12/17 사용자: 보정 확인 결과를 운영자가 보고 정함 (좋으면 3초 뒤 자동). Enter 진행 · 1 다시 보정
            var kb=UnityEngine.InputSystem.Keyboard.current;
            if(kb!=null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            { verifyWaiting=false; verifyAutoAt=-1; OperatorVerify=""; OperatorVerifyBad=false; Note("VERIFY continue"); }
            else if(kb!=null && (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame))
            { verifyWaiting=false; verifyAutoAt=-1; OperatorVerify="다시 보정 중"; OperatorVerifyBad=false; Note("VERIFY recalibrate"); RecoverInPlace(); return false; }
            else return false;
        }
        if(verifyGoodUntil>0 && Now>=verifyGoodUntil) { verifyGoodUntil=-1; OperatorVerify=""; }
        if(owner!=question)
        {
            ResetRead();
            owner=question;
            page=question.GazePage;
            holdSeconds=seconds;
            acceptAt=Now+global::FlowSurveyValidation.Settle;
            Note("QUESTION "+question.Prompt);
        }
        if (Now<acceptAt || Now-stream.At>stream.settings.maximumSampleAge) return false;
        if (stream.Locked<0) {option=stream.Option;held=stream.Seconds;return false;}
        option=stream.Locked;
        held=seconds;
#if UNITY_EDITOR
        if(Exhibition)stats.surveyPicks++;
#endif
        Note($"ANSWER {option} {question.Options[option]}");
        ResetRead();
        return true;
    }

    global::ExhibitionParticleWords headHint, choiceHint, verifyHint;
    double verifyShownAt = -1; bool verifyHintFailed;
    double guideStarted = -1;
    void PaintEntryGuide()
    {
        if (!Exhibition || !eyes || !flow.Artwork || Event.current.type != EventType.Repaint ||
            flow.Artwork.CurrentNavigationBeat != UpperProjectionParticles.NavigationBeat.Intro) return;
        if (guideStarted < 0) guideStarted = Now;
        float age = (float)(Now - guideStarted);
        if (age < .55f || age >= 8f) return;
        float fade = 1f - Mathf.SmoothStep(0f, 1f, (age - 7.2f) / .8f);
        headHint ??= new global::ExhibitionParticleWords("EntryHead");
        choiceHint ??= new global::ExhibitionParticleWords("EntryChoose");
        headHint.DrawCaption(age, .95f * fade * Mathf.SmoothStep(0f, 1f, (age - .55f) / .6f), .709f, .022f);
        choiceHint.DrawCaption(age, fade * Mathf.SmoothStep(0f, 1f, (age - 1.4f) / .65f), .765f, .025f);
    }
    public void Paint()
    {
        if (recovery) return;
        if (post!=null) {post.Draw(Now);return;}
        if (verifyWaiting)
        {   // 12/17 보정 확인 대기 화면: 보정 화면 안내와 같은 입자 글자 (ParticlePrelude/VerifyWait, Pretendard Bold, Tools/make_particle_phrase.py)
            if (Event.current.type!=EventType.Repaint) return;
            if (verifyShownAt < 0) verifyShownAt = Now;
            float age=(float)(Now-verifyShownAt);
            try { verifyHint ??= new global::ExhibitionParticleWords("VerifyWait"); verifyHint.DrawCaption(age, Mathf.SmoothStep(0f,1f,age/.8f), .5f, .026f); }
            catch (System.Exception e) { if (!verifyHintFailed) { verifyHintFailed=true; Debug.LogWarning("[보정 확인] 입자 문구 못 그림: "+e.Message); } }
            return;
        }
        verifyShownAt = -1;
        if (flow && flow.Phase == "survey/intro" && !returning.Waiting)
        {
            PaintEntryGuide();
            return;
        }
        // Keep a loss/recovery hint from flashing between the assisted main,
        // a photo pre-roll and the return of its tail. Explicit controls still win.
        if (flow && flow.Artwork && flow.Artwork.AssistingChoice) assistQuietUntil=Now+10;
        if (Now<assistQuietUntil && Now>=refreshHint) return;
        if (!returning.Waiting && Now>=hintUntil && Now>=refreshHint) return;
        if (!global::ADHD.Ops.ExhibitOps.ShowOperatorHints) return;   // 12/16 전시 빌드에선 입력 방식 토스트 숨김 (운영 화면에 표시)
        var style=new GUIStyle(GUI.skin.label) {alignment=TextAnchor.MiddleCenter,
            font=global::MarketLettering.GetFont(),fontSize=Mathf.RoundToInt(Screen.height*.016f)};
        string fallback=source && source.IsCalibrated ? "마우스   ·   1 시선   ·   3 자세 보정" :
            "마우스   ·   1을 누르면 현재 장면에서 시선을 다시 보정합니다";
        var line=returning.Waiting ? "시선을 다시 찾고 있어요   ·   마우스를 움직이거나 2번을 눌러 계속할 수 있어요" :
            Now<refreshHint?refreshText:eyes?"시선 추적":fallback;
        GUI.Label(new Rect(0,Screen.height*.45f,Screen.width,Screen.height*.05f),line,style);
    }
    public void Close()
    {
        headHint?.Dispose();
        choiceHint?.Dispose();
        headHint = choiceHint = null;
#if UNITY_EDITOR
        ReportInput("close");
#endif
        ClearPre();
        if(recovery)
        {
            Object.Destroy(recovery.gameObject);
            recovery=null;
            if(flow)flow.CalibrationPaused=false;
        }
        if(refreshing && flow)flow.CalibrationPaused=false;
        if(source) source.SurveyFrameChecked-=Capture;
        if(subscribed && flow && flow.Artwork)
        {
            flow.Artwork.CompanionMartSelected-=RecordMart;
            flow.Artwork.CompanionCampStarted-=RecordCamp;
        }
        surveyPrint?.Dispose();
        surveyPrint=null;
        surveyFace?.Dispose();
        if (Exhibition) global::FlowSurveyValidation.ReleaseLights();
        if(Current==this) Current=null;
    }
}

/// <summary>Routes the calibrated full-screen gaze to the two interactive surfaces in FlowFinal.</summary>
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(OriginalMediaArtFlow))]
public sealed class ExhibitionGazeRouting : MonoBehaviour
{
    const string CalibrationScene = "Assets/_Project/Scenes/ExhibitionCalibration.unity";

    [SerializeField] LowerScreen lower;

    FlowRehearsal visit;
    OriginalMediaArtFlow flow;

    void Awake()
    {
        flow = GetComponent<OriginalMediaArtFlow>();
        if (FlowRehearsal.Report.Length == 0)
        {
            // Direct Play has no handoff. A completed mouse prelude must not loop back here.
            bool mouse = global::ExhibitionCalibration.ConsumeSkip(gameObject.scene.path) ||
                         ExhibitionCalibration.ConsumeSkip(gameObject.scene.path);
            var source = FindAnyObjectByType<global::UniGazeTracker>();
            if (!mouse && (!FlowRehearsal.Exhibition || !source || !source.IsCalibrated ||
                           source.GazeCoverage != "original-fit"))
            {
                OpenCalibration();
                return;
            }
            if (!FlowRehearsal.Exhibition) FlowRehearsal.BeginExhibition();
        }
        visit = new FlowRehearsal(flow,lower);
    }

    internal void OpenCalibration()
    {
        string target = CalibrationScene;
#if UNITY_EDITOR
        if (FlowRehearsal.Report.Length != 0)
            target = "Assets/_Project/Scenes/EyeTrackingCalibration.unity";
#endif
        if (!Application.CanStreamedLevelBeLoaded(target))
        {
            Debug.LogError("Missing calibration scene in Build Profiles: " + target, this);
            return;
        }
        SceneManager.LoadSceneAsync(target, LoadSceneMode.Single);
        foreach (var root in gameObject.scene.GetRootGameObjects())
            root.SetActive(false);
    }

    void Update() => visit?.Tick();
    void OnGUI() => visit?.Paint();

    void OnDisable()
    {
        visit?.Close();
        visit = null;
        RestoreMouse();
    }

    void RestoreMouse()
    {
        if (!flow) return;
        flow.UseMouseForLowerGaze();
        var art = flow.Artwork;
        if (!art) return;
        art.SetMouseSuppressedForGaze(false);
        art.SetExternalPointer(default, false);
    }
}
}
