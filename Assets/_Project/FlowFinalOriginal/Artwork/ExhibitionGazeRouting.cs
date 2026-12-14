// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using ADHD.Flow;
using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
// A single play-mode visit. The regular exhibition tracker is never started in this path.
public sealed class FlowRehearsal
{
    public const string Key = "EyeTrackingDevelopment.FlowFinal.Once";
    public static string Report => UnityEditor.SessionState.GetString(Key,"");
    public static bool Enabled => Report.Length != 0;
    public const string PairedKey = Key + ".Paired";
    public static bool Paired => Enabled && UnityEditor.SessionState.GetBool(PairedKey,false);
    static global::FlowSurveyValidation.TransitionCheck before;
    internal static void SetPre(global::FlowSurveyValidation.TransitionCheck check) => before=check;
    public static void ClearPre() => before=null;
    internal static FlowRehearsal Current;
    internal static bool UsingEyes => Current != null && Current.eyes;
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
        internal readonly global::GazeChoiceSettings settings = new();
        readonly global::GazeChoice choice = new();
        internal int Locked => choice.Locked;
        const double BlinkSpan=.50;
        internal int Option => Valid || pausedBlink ? choice.Option : -1;
        internal float Seconds => Valid || pausedBlink ? choice.Seconds : 0;
        internal Vector2 Position { get; private set; }
        internal bool Valid { get; private set; }
        internal double At { get; private set; } = double.NegativeInfinity;
        int previousId;
        bool pausedBlink;
        double lastGood=double.NegativeInfinity;
        Vector2 beforeBlink;
        internal void Recenter() => window.Break();
        public void Clear()
        {
            window.Break();
            choice.Reset();
            Valid=false;
            At=double.NegativeInfinity;
            previousId=0;
            pausedBlink=false;
            lastGood=double.NegativeInfinity;
        }
        public void Feed(double now, int id, double t, double age, Vector2 at, bool available,
                         global::MindSpaceSurvey.Question page, float seconds,bool blink=false)
        {
            if (!double.IsFinite(t) || t<=At) return;
            bool gap = id != previousId+1 || t-At > settings.maximumGap;
            Valid=available && age>=0 && age<=settings.maximumSampleAge && now>=t &&
                now-t<=settings.maximumSampleAge && at.x>=0 && at.x<=1 && at.y>=0 && at.y<=1;
            // B: retain median history across a short blink only. Never award dwell for the gap.
            bool pause = blink && !Valid && !gap && age>=0 && age<=settings.maximumSampleAge &&
                now>=t && now-t<=settings.maximumSampleAge && t-lastGood<=BlinkSpan;
            bool resumed = pausedBlink && Valid && t-lastGood<=BlinkSpan &&
                Mathf.Abs(at.x-beforeBlink.x)<=settings.stableWidth &&
                Mathf.Abs(at.y-beforeBlink.y)<=settings.stableHeight;
            if (gap || (!Valid && !pause) || (pausedBlink && !pause && !resumed)) window.Break();
            pausedBlink=pause;
            if(Valid) {lastGood=t;beforeBlink=at;}
            else if(!pause) lastGood=double.NegativeInfinity;
            At=t;
            previousId=id;
            Position=Valid ? window.RollingPosition(t,at,settings) : default;
            if (page==null || Locked>=0) return;
            if (gap) choice.Step(default,default,seconds,false,false,now,settings);
            var hit=default(global::GazeChoiceHit);
            if (Valid)
            {
                var margin=new Vector2((page.Options.Length==6 ? .158f : .31f)*.10f,.027f);
                for (int i=0;i<page.Options.Length;i++)
                    hit.Include(i,Position,page.EntryRegion(i,true,true),margin,choice.Option);
            }
            choice.Step(new global::GazeChoiceSample(Position,Valid,t),hit,seconds,false,false,now,settings);
        }
    }
    // Only the editor rehearsal takes this path. A new reference is measured on each visit.
    internal sealed class UpperCorrection
    {
        readonly System.Collections.Generic.List<global::FlowSurveyValidation.PoseBias> poses=new();
        public bool Active=>poses.Count>0;
        public int Count=>poses.Count;
        public int Used { get; private set; }=-1;
        public bool AddChecked(global::FlowSurveyValidation.TransitionCheck dots)
        {
            var bias=dots.CheckedBias();
            if(!bias.HasValue)return false;
            return Fit(dots.pose,bias);
        }
        public bool Fit(global::FlowSurveyValidation.PoseBias visit,float? bias)
        {
            visit.Fit(bias);
            if(!visit.Ready)return false;
            if(poses.Count==4)poses.RemoveAt(0);
            poses.Add(visit);
            Clear();
            return true;
        }
        public void Clear()
        {
            Used=-1;
            foreach(var pose in poses)pose.Clear();
        }
        // Scores refer only to the current posture, never to the distance to a word.
        // The last accepted pose wins ties. A small hysteresis prevents oscillation.
        public float Apply(ref Vector2 uv,ref bool ok,bool lower,float scale,global::UniGazeReply r)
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
            Used=next;
            uv.y-=dy*scale;
            ok=uv.y>=0 && uv.y<=1;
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
        int previousId, previousRow=-1, other=-1;
        bool consecutive,delivered;
        internal bool Locked {get;private set;}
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
            if(open && hit!=Owner)
            {
                if(!linked || hit!=other){other=hit;switchAt=t;}
                if(t-switchAt<SwitchSeconds)return;
            }
            other=-1;
            if(Owner!=hit){Owner=hit;Held=0;}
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
    bool multiple, displayRelease, displayGood;
    double displayTime=double.NegativeInfinity;
    float displayedSeconds;

    internal bool ReadThought(int hit,ThoughtFringe.Preview preview,Vector2 pointer,float time,
                              float seconds,out int owner,out float held)
    {
        double now=Now;
        int row=preview.GazeRow(pointer,time);
        bool wasLocked=thought.Locked;
        thought.Step(now,displayId,displayTime,displayGood,displayRelease,hit,preview.Word,row,seconds);
        owner=thought.Owner;
        bool done=thought.Present(now,seconds,out float shown);
        if(owner!=displayedOwner || shown<displayedSeconds || thought.Locked || !displayGood)
            displayedSeconds=shown;
        else
            displayedSeconds=Mathf.MoveTowards(displayedSeconds,shown,Time.unscaledDeltaTime);
        held=displayedSeconds;
        displayedOwner=owner;
        if(!wasLocked && (lastTrace!=displayId || thought.Locked))
        {
            lastTrace=displayId;
            Note(System.FormattableString.Invariant($"HOLD {displayId} {phase} hit={hit} owner={owner} tail={row>=0} fresh={displayGood} clear={displayRelease} held={thought.Held:F3} commit={thought.Locked} preview={preview.Word} row={row}"));
        }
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
        Note("POSE_REFRESH accepted="+kept+" count="+correction.Count);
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
    UpperCorrection correction=new();
    readonly Stream stream=new();
    readonly OriginalMediaArtFlow flow;
    readonly LowerScreen lower;
    global::UniGazeTracker source;
    global::ExhibitionCalibration recovery;
    global::FlowSurveyValidation.TransitionCheck post;
    global::MindSpaceSurvey.Question page;
    MindSpaceSurvey.Question owner;
    bool eyes, pendingPost, below, subscribed;
    double acceptAt, hintUntil;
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
        correction.Clear();
        page=null;
        owner=null;
        inputTimeout.Clear();
        posture.Clear();
        crossing.Clear();
        acceptAt=Now;
    }
    void Switch(bool enable,string reason)
    {
        if(refreshing)FinishRefresh(true);
        eyes=enable;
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

    void Capture(global::UniGazeReply r)
    {
        if (!eyes || !source || !source.IsCalibrated || !flow || !lower || !flow.Artwork || r.sampleTime<acceptAt) return;
        inputTimeout.Observe(Now,r);
        var camera=flow.Artwork.CompanionCamera;
        if (!camera) return;
        if (post!=null)
        {
            post.ReadProbe(r);
            Note("TR_FRAME "+global::FlowSurveyValidation.FrameState(r));
            return;
        }
        bool ok=r.calibrated && r.valid && r.HasViewer && r.probeAvailable && float.IsFinite(r.probeX) && float.IsFinite(r.probeY);
        Vector2 screen=new Vector2((.5f+r.probeX)*Screen.width,(.5f-r.probeY)*Screen.height);
        Vector2 uv=default;
        bool isLower=false;
        if (ok && camera.pixelRect.Contains(screen))
            uv=camera.ScreenToViewportPoint(screen);
        else if (ok && page==null && lower.TryScreenPointInFrame(screen,out uv))
            isLower=true;
        else ok=false;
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
        float offset=correction.Apply(ref uv,ref ok,isLower,Screen.height/camera.pixelRect.height,r);
        below=isLower;
        sampleId=r.id;
        multiple=r.measuredFaces>1 && !r.HasViewer;
        bool blink=r.reason=="eyes-closed" && r.HasViewer;
        stream.Feed(Now,r.id,r.sampleTime,r.ageAtRead,uv,ok,page,holdSeconds,blink);
        if(page!=null || phase=="camp/choose" || phase=="mart/choose")
            Note(System.FormattableString.Invariant($"POSE {r.id} {phase} enabled={correction.Active} lower={below} dy={offset:F6} anchor={correction.Used} valid={stream.Valid} pos={stream.Position.x:F4},{stream.Position.y:F4}"));
        if(phase=="camp/choose" || phase=="mart/choose")
        {
            int focus=flow.SoundFocus(out float dwell);
            Note(System.FormattableString.Invariant($"FOCUS {r.id} {phase} target={focus} dwell={dwell:F3} valid={stream.Valid} lower={below} pos={stream.Position.x:F4},{stream.Position.y:F4} reason={r.reason}"));
        }
        received++;
        if (stream.Valid) samples++;
    }

    // Only a deliberate 1 after a hard loss requests a new fit.
    void RecoverInPlace()
    {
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
            if (source) source.SurveyFrameChecked+=Capture;
            bool ready=input==global::ExhibitionCalibration.PointerMode.EyeTracking &&
                       source && source.IsCalibrated && source.GazeCoverage=="original-fit";
            Switch(ready,"recovery");
            flow.CalibrationPaused=false;
        });
    }
    public void Tick()
    {
        if (recovery) return;
        var art=flow.Artwork;
        if(!art || !lower) return;
        if(!subscribed)
        {
            art.CompanionMartSelected+=RecordMart;
            art.CompanionCampStarted+=RecordCamp;
            subscribed=true;
        }
        if (phase!=flow.Phase)
        {
            Note($"PHASE {phase} -> {flow.Phase} gaze={eyes} previous_samples={samples}/{received}");
            phase=flow.Phase;
            samples=received=0;
            ResetRead();
            if(phase=="diary" && source) { source.StopCamera(); Switch(false,"diary"); hintUntil=0; }
        }
        var key=ExhibitionCalibration.ReadModeKey();
        if(CheckRefresh(key,art))return;
        if(key==ExhibitionCalibration.PointerMode.Mouse && eyes) Switch(false,"key2");
        if(key==ExhibitionCalibration.PointerMode.EyeTracking && !eyes && phase!="diary")
        {
            if(source && source.IsCalibrated) Switch(true,"key1");
            else { RecoverInPlace(); return; }
        }
        if (!eyes) return;
        if (!source || !source.IsCalibrated || flow.AutoPilot)
        {
            Note($"INTERRUPTION phase={phase} source={(source?source.Phase.ToString():"missing")} auto={flow.AutoPilot}");
            Switch(false,"lost");
            return;
        }
        bool choosing=page!=null || (phase=="mart/choose" && art.CompanionMarketChoiceReady &&
            art.CurrentNavigationBeat==UpperProjectionParticles.NavigationBeat.MarketChoice) ||
            (phase=="camp/choose" && art.RehearsalCampChoice);
        bool fresh=post==null && stream.Valid && Now>=stream.At && Now-stream.At<=stream.settings.maximumSampleAge;
        if(inputTimeout.Expired(Now,choosing && post==null))
        {
            Switch(false,"no-valid-gaze-30s");
            return;
        }
        displayId=sampleId;
        displayTime=stream.At;
        displayGood=fresh && !below;
        displayRelease=multiple || below;
        art.SetMouseSuppressedForGaze(true);
        art.SetExternalPointer(stream.Position,displayGood);
        flow.SetLowerGaze(stream.Position,fresh && below);
    }

    readonly global::MarketLettering surveyFace=new();
    global::PlaceQuestionPrint surveyPrint;
    global::MindSpaceSurvey.Question drawnPage;
    MindSpaceSurvey.Question drawnOwner;
    internal void PaintQuestion(Camera camera, MindSpaceSurvey survey, int option, float progress, float release)
    {
        if (post!=null || refreshing || pendingPost || Event.current.type!=EventType.Repaint) return;
        surveyPrint ??= new global::PlaceQuestionPrint(surveyFace, rehearsal:true);
        if (drawnOwner!=survey.Page)
        {
            drawnOwner=survey.Page;
            drawnPage=new global::MindSpaceSurvey.Question(drawnOwner.Prompt,drawnOwner.Options);
        }
        surveyPrint.DrawRehearsal(camera,drawnPage,survey.Stage,option,progress,release);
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
            if(!post.Finished(Now,source && source.IsCalibrated)) return false;
            var bias=post.BiasY();
            bool added=Paired && before!=null && correction.AddChecked(before);
            ClearPre();
            bool accepted=correction.AddChecked(post);
            if(!accepted && !added)
            {
                refreshText="9점 보정 유지   ·   필요하면 3번으로 자세 보정";
                refreshHint=(float)Now+3;
            }
            Note($"POSE_BANK pre={added} count={correction.Count} one_check={!Paired} accepted={accepted}");
            Note(System.FormattableString.Invariant($"POSE_FIT ready={correction.Active} y={bias:F7} scope=upper"));
            post=null;
        }
        if(owner!=question)
        {
            ResetRead();
            owner=question;
            page=new global::MindSpaceSurvey.Question(question.Prompt,question.Options);
            holdSeconds=seconds;
            acceptAt=Now+global::FlowSurveyValidation.Settle;
            Note("QUESTION "+question.Prompt);
        }
        if (Now<acceptAt || Now-stream.At>stream.settings.maximumSampleAge) return false;
        if (stream.Locked<0) {option=stream.Option;held=stream.Seconds;return false;}
        option=stream.Locked;
        held=seconds;
        Note($"ANSWER {option} {question.Options[option]}");
        ResetRead();
        return true;
    }

    public void Paint()
    {
        if (recovery) return;
        if (post!=null) {post.Draw(Now);return;}
        if (Now>=hintUntil && Now>=refreshHint) return;
        var style=new GUIStyle(GUI.skin.label) {alignment=TextAnchor.MiddleCenter,
            font=global::MarketLettering.GetFont(),fontSize=Mathf.RoundToInt(Screen.height*.016f)};
        string fallback=source && source.IsCalibrated ? "마우스   ·   1 시선   ·   3 자세 보정" :
            "마우스   ·   1을 누르면 현재 장면에서 시선을 다시 보정합니다";
        GUI.Label(new Rect(0,Screen.height*.45f,Screen.width,Screen.height*.05f),Now<refreshHint?refreshText:eyes?"시선 추적":fallback,style);
    }
    public void Close()
    {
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
        surveyFace.Dispose();
        if(Current==this) Current=null;
    }
}
#endif

/// <summary>Routes the calibrated full-screen gaze to the two interactive surfaces in FlowFinal.</summary>
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(OriginalMediaArtFlow))]
public sealed class ExhibitionGazeRouting : MonoBehaviour
{
    const string CalibrationScene = "Assets/_Project/Scenes/ExhibitionCalibration.unity";

    [SerializeField] LowerScreen lower;

#if UNITY_EDITOR
    FlowRehearsal rehearsal;
#endif
    OriginalMediaArtFlow flow;
    UniGazeTracker tracker;
    ExhibitionCalibration.PointerMode mode;
    ExhibitionCalibration overlay;
    float previousTimeScale;
    double cameraHintUntil;
    Font hintFont;
    GUIStyle hintStyle;

    internal bool CameraAvailable => WebCamTexture.devices.Length > 0;

    void Awake()
    {
        flow = GetComponent<OriginalMediaArtFlow>();
#if UNITY_EDITOR
        if (FlowRehearsal.Enabled)
        {
            rehearsal=new FlowRehearsal(flow,lower);
            return;
        }
#endif
        tracker = FindAnyObjectByType<UniGazeTracker>();
        mode = ExhibitionCalibration.ConsumeSkip(gameObject.scene.path)
            ? ExhibitionCalibration.PointerMode.Mouse : ExhibitionCalibration.PointerMode.EyeTracking;
        if (mode == ExhibitionCalibration.PointerMode.EyeTracking && (!tracker || !tracker.IsCalibrated))
            OpenCalibration();
    }

    internal void OpenCalibration()
    {
#if UNITY_EDITOR
        if (rehearsal!=null)
        {
            SceneManager.LoadSceneAsync("Assets/_Project/Scenes/EyeTrackingCalibration.unity");
            return;
        }
#endif
        // Loading FlowFinal directly must take the same path as launching the build.
        // Suspend the artwork before Start can play its opening beneath the prelude.
        if (!Application.CanStreamedLevelBeLoaded(CalibrationScene))
        {
            flow.enabled = false;
            Debug.LogError("Build Profiles의 Scene List에서 시선 보정 씬을 활성화해 주세요.", this);
            return;
        }

        SceneManager.LoadSceneAsync(CalibrationScene, LoadSceneMode.Single);
        foreach (var root in gameObject.scene.GetRootGameObjects())
            root.SetActive(false);
    }

    void Update()
    {
#if UNITY_EDITOR
        if (rehearsal!=null) { rehearsal.Tick(); return; }
#endif
        if (overlay) return;
        var requested = ExhibitionCalibration.ReadModeKey();
        if (requested.HasValue)
        {
            if (requested == ExhibitionCalibration.PointerMode.EyeTracking && (!tracker || !tracker.IsCalibrated))
            {
                if (!CameraAvailable)
                {
                    SwitchToMouse();
                    cameraHintUntil = Time.realtimeSinceStartupAsDouble + 4;
                    return;
                }
                BeginCalibrationOverlay();
                return;
            }
            if (mode != requested.Value)
            {
                cameraHintUntil = 0;
                if (requested == ExhibitionCalibration.PointerMode.Mouse) SwitchToMouse();
                else mode = requested.Value;
            }
            if (flow.AutoPilot) flow.AutoPilot = false;
        }

        var art = flow.Artwork;
        if (mode == ExhibitionCalibration.PointerMode.Mouse || !art || !lower) return;
        var gaze = tracker ? tracker.InteractionGaze : null;
        var camera = art.CompanionCamera;
        Vector2 screenPoint = gaze.HasValue
            ? Vector2.Scale(gaze.Value, new Vector2(Screen.width, Screen.height))
            : default;
        bool onUpper = gaze.HasValue && camera && camera.pixelRect.Contains(screenPoint);
        if (!flow.AutoPilot)
        {
            art.SetMouseSuppressedForGaze(true);
            art.SetExternalPointer(onUpper ? (Vector2)camera.ScreenToViewportPoint(screenPoint) : default, onUpper);
        }

        Vector2 lowerPoint = default;
        bool onLower = gaze.HasValue && !onUpper && lower.TryScreenPointInFrame(screenPoint, out lowerPoint);
        flow.SetLowerGaze(lowerPoint, onLower);
    }

    void BeginCalibrationOverlay()
    {
        cameraHintUntil = 0;
        flow.CalibrationPaused = true;
        flow.AutoPilot = false;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        overlay = new GameObject("Artwork Gaze Calibration").AddComponent<ExhibitionCalibration>();
        overlay.BeginOverlay(ResumeArtwork);
    }

    void ResumeArtwork(ExhibitionCalibration.PointerMode input)
    {
        tracker = overlay.Tracker;
        overlay = null;
        mode = input;
        if (mode == ExhibitionCalibration.PointerMode.Mouse) RestoreMouse();
        Time.timeScale = previousTimeScale;
        flow.CalibrationPaused = false;
        // Install the new input in the same frame that the pause ends.
        if (mode == ExhibitionCalibration.PointerMode.EyeTracking)
        {
            flow.SetLowerGaze(default, false);
            if (flow.Artwork) flow.Artwork.SetMouseSuppressedForGaze(true);
        }
    }

    void OnDisable()
    {
#if UNITY_EDITOR
        if (rehearsal!=null) { rehearsal.Close(); rehearsal=null; }
#endif
        if (overlay)
        {
            Destroy(overlay.gameObject);
            overlay = null;
            Time.timeScale = previousTimeScale;
            if (flow) flow.CalibrationPaused = false;
        }
        RestoreMouse();
    }

    void SwitchToMouse()
    {
        mode = ExhibitionCalibration.PointerMode.Mouse;
        flow.AutoPilot = false;
        RestoreMouse();
    }

    void OnGUI()
    {
#if UNITY_EDITOR
        if (rehearsal!=null) { rehearsal.Paint(); return; }
#endif
        double remaining = cameraHintUntil - Time.realtimeSinceStartupAsDouble;
        if (remaining <= 0) return;
        if (hintStyle == null)
        {
            hintFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Arial" }, 24);
            hintStyle = new GUIStyle(GUI.skin.label)
            {
                font = hintFont,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
        }
        hintStyle.fontSize = Mathf.RoundToInt(Mathf.Clamp(Screen.width * .018f, 13f, 28f));
        hintStyle.normal.textColor = new Color(.94f, .92f, .86f, Mathf.Clamp01((float)remaining * 2f));
        GUI.Label(new Rect(Screen.width * .1f, Screen.height * .04f, Screen.width * .8f, hintStyle.fontSize * 2.5f),
            "카메라를 연결한 뒤 1을 누르세요. 현재 마우스로 조작 중입니다.", hintStyle);
    }

    void OnDestroy()
    {
        if (hintFont) Destroy(hintFont);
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
