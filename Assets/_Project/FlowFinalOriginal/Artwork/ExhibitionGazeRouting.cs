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
    internal static FlowRehearsal Current;
    internal static bool UsingEyes => Current != null && Current.eyes;
    public static void Note(string line)
    {
        string path=Report;
        if (path.Length==0) return;
        try { System.IO.File.AppendAllText(path,Now.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)+" "+line+"\n"); }
        catch(System.IO.IOException) { }
        catch(System.UnauthorizedAccessException) { }
    }
    static double Now => Time.realtimeSinceStartupAsDouble;

    // The same observation interval, spatial thresholds and reset rule as the paired test.
    internal sealed class Stream
    {
        readonly global::WordFixationProbe window = new();
        internal readonly global::GazeChoiceSettings settings = new();
        readonly global::GazeChoice choice = new();
        internal int Locked => choice.Locked;
        internal int Option => Valid ? choice.Option : -1;
        internal float Seconds => Valid ? choice.Seconds : 0;
        internal Vector2 Position { get; private set; }
        internal bool Valid { get; private set; }
        internal double At { get; private set; } = double.NegativeInfinity;
        int previousId;
        bool pausedBlink;
        double lastGood=double.NegativeInfinity;
        Vector2 beforeBlink;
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
                now>=t && now-t<=settings.maximumSampleAge && t-lastGood<=settings.maximumGap;
            bool resumed = pausedBlink && Valid && t-lastGood<=settings.maximumGap &&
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
        global::FlowSurveyValidation.PoseBias pose;
        public bool Active => pose!=null && pose.Ready;
        public void Fit(global::FlowSurveyValidation.PoseBias visit,float? bias)
        {
            pose=visit;
            pose.Fit(bias);
        }
        public void Clear() => pose?.Clear();
        // Work only inside the upper camera. Never translate a lower hit into a word or vice versa.
        public float Apply(ref Vector2 uv,ref bool ok,bool lower,float scale,global::UniGazeReply r)
        {
            if(!Active) return 0;
            if(lower || !ok) { Clear(); return 0; }
            ok=r.measuredFaces==1 && r.ageAtRead>=0 && r.ageAtRead<=.25 &&
                uv.x>=0 && uv.x<=1 && uv.y>=0 && uv.y<=1 && float.IsFinite(scale) && scale>0;
            if(!ok) { Clear(); return 0; }
            float dy=pose.Offset(r.id,r.sampleTime,true,r.probeRotation,r.probeFace);
            uv.y-=dy*scale;
            ok=uv.y>=0 && uv.y<=1;
            return dy;
        }
    }
    readonly UpperCorrection correction=new();
    readonly Stream stream=new();
    readonly OriginalMediaArtFlow flow;
    readonly LowerScreen lower;
    readonly global::UniGazeTracker source;
    global::FlowSurveyValidation.TransitionCheck post;
    global::MindSpaceSurvey.Question page;
    MindSpaceSurvey.Question owner;
    bool eyes, pendingPost, below, subscribed;
    double acceptAt, waitingSince=-1, hintUntil;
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
        correction.Clear();
        page=null;
        owner=null;
        waitingSince=-1;
        acceptAt=Now;
    }
    void Switch(bool enable,string reason)
    {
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
        Note("INPUT eyes="+eyes+" reason="+reason);
    }

    void Capture(global::UniGazeReply r)
    {
        if (!eyes || !source || !source.IsCalibrated || !flow || !lower || !flow.Artwork || r.sampleTime<acceptAt) return;
        var camera=flow.Artwork.CompanionCamera;
        if (!camera) return;
        if (post!=null)
        {
            post.ReadProbe(r);
            Note("TR_FRAME "+global::FlowSurveyValidation.FrameState(r));
            return;
        }
        bool ok=r.calibrated && r.valid && r.probeAvailable && float.IsFinite(r.probeX) && float.IsFinite(r.probeY);
        Vector2 screen=new Vector2((.5f+r.probeX)*Screen.width,(.5f-r.probeY)*Screen.height);
        Vector2 uv=default;
        bool isLower=false;
        if (ok && camera.pixelRect.Contains(screen))
            uv=camera.ScreenToViewportPoint(screen);
        else if (ok && page==null && lower.TryScreenPointInFrame(screen,out uv))
            isLower=true;
        else ok=false;
        if (below!=isLower) {stream.Clear(); correction.Clear();}
        float offset=correction.Apply(ref uv,ref ok,isLower,Screen.height/camera.pixelRect.height,r);
        below=isLower;
        stream.Feed(Now,r.id,r.sampleTime,r.ageAtRead,uv,ok,page,holdSeconds);
        if(page!=null || phase=="camp/choose" || phase=="mart/choose")
            Note(System.FormattableString.Invariant($"POSE {r.id} {phase} enabled={correction.Active} lower={below} dy={offset:F6} valid={stream.Valid} pos={stream.Position.x:F4},{stream.Position.y:F4}"));
        if(phase=="camp/choose" || phase=="mart/choose")
        {
            int focus=flow.SoundFocus(out float dwell);
            Note(System.FormattableString.Invariant($"FOCUS {r.id} {phase} target={focus} dwell={dwell:F3} valid={stream.Valid} lower={below} pos={stream.Position.x:F4},{stream.Position.y:F4} reason={r.reason}"));
        }
        received++;
        if (stream.Valid) samples++;
    }

    public void Tick()
    {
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
        if(key==ExhibitionCalibration.PointerMode.Mouse && eyes) Switch(false,"key2");
        if(key==ExhibitionCalibration.PointerMode.EyeTracking && !eyes && source && source.IsCalibrated)
            Switch(true,"key1");
        if (!eyes) return;
        if (!source || !source.IsCalibrated || flow.AutoPilot)
        {
            Switch(false,"lost");
            return;
        }
        bool choosing=page!=null || (phase=="mart/choose" && art.CompanionMarketChoiceReady &&
            art.CurrentNavigationBeat==UpperProjectionParticles.NavigationBeat.MarketChoice) ||
            (phase=="camp/choose" && art.RehearsalCampChoice);
        if (!choosing || post!=null) waitingSince=-1;
        else if (waitingSince<0) waitingSince=Now;
        else if (Now-waitingSince>=30) {Switch(false,"30s");return;}
        bool fresh=post==null && stream.Valid && Now>=stream.At && Now-stream.At<=stream.settings.maximumSampleAge;
        art.SetMouseSuppressedForGaze(true);
        art.SetExternalPointer(stream.Position,fresh && !below);
        flow.SetLowerGaze(stream.Position,fresh && below);
    }

    internal bool ReadQuestion(MindSpaceSurvey.Question question,float seconds,out int option,out float held)
    {
        option=-1; held=0;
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
            correction.Fit(post.pose,bias);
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
        if (post!=null) {post.Draw(Now);return;}
        if (Now>=hintUntil) return;
        var style=new GUIStyle(GUI.skin.label) {alignment=TextAnchor.MiddleCenter,
            font=global::MarketLettering.GetFont(),fontSize=Mathf.RoundToInt(Screen.height*.016f)};
        GUI.Label(new Rect(0,Screen.height*.45f,Screen.width,Screen.height*.05f),eyes?"시선 추적":"마우스로 계속해 주세요",style);
    }
    public void Close()
    {
        if(source) source.SurveyFrameChecked-=Capture;
        if(subscribed && flow && flow.Artwork)
        {
            flow.Artwork.CompanionMartSelected-=RecordMart;
            flow.Artwork.CompanionCampStarted-=RecordCamp;
        }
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
