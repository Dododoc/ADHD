// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

[DisallowMultipleComponent]
internal sealed partial class CampChapter : MonoBehaviour
{
    private enum Phase { Arrival, Looking, Interrupted, Gathering, Forming, Result }

    private const float DisperseSeconds = 8f;
    // The puzzle destroys the camp renderer. Only the visited decisions need to survive that boundary.
    internal sealed class VisitHistory
    {
        private readonly (Phase phase, int main, int tail, bool interrupted)[] visited;

        internal VisitHistory(CampChapter camp) => visited = camp.beats.ToArray();

        internal void RestoreInto(CampChapter camp)
        {
            if (camp.phase != Phase.Arrival || visited.Length == 0) return;
            camp.beats.Clear();
            camp.beats.AddRange(visited);
            camp.beatIndex = 0;
        }
    }

    private readonly ChoiceWave campEntrance = new();
    internal bool ShowChoiceWave { get; set; } = true;
    internal float ChoiceDwellSeconds { get; set; } = ThoughtFringe.ExhibitionDwell;
    private const float InterruptAt = 14f;
    private const float GatherSeconds = ThoughtFringe.OverlapSeconds;
    private static readonly int PhraseCount = CampThoughts.Main.Length + CampThoughts.Ambient.Length + 1;
    private static readonly float PictureAt = ThoughtFringe.PictureAt(PhraseCount);
    private float paperScale;
    private readonly ThoughtFringe.Preview preview = new();
    private float GatheringAge(float now) => (now-phaseStarted)/(PictureAt+GatherSeconds);
    internal bool WaitForFullFlight { get; set; }
    internal ADHD.Flow.LowerScreen FilmScreen { private get; set; }
    private bool fallingToFilm;
    private bool HasWallFlight => WaitForFullFlight && colourFormation != null && colourFormation.UsesSpatialFlight;
    private float ShapeSeconds => HasWallFlight
        ? (FilmScreen ? ThoughtTiming.FilmAt : ThoughtTiming.FlightSeconds) : 6.35f;
    private static readonly Vector2 Reference = ThoughtFringe.CanvasSize;
    private const float MainSwell = ThoughtFringe.MainSwell;

    private readonly Vector2[] driftOffsets = new Vector2[CampThoughts.Main.Length];
    private readonly Vector2[] driftTravel = new Vector2[CampThoughts.Main.Length];
    private Phase phase;
    // Checkpoints describe what the visitor actually saw, including switched words and interruptions.
    private readonly List<(Phase phase, int main, int tail, bool interrupted)> beats = new();
    private int beatIndex = -1, arrivalRoute;
    private MindSpaceProfile arrivalProfile;
    private bool enterFromSorting;
    // The integrated projection uses the same stagger and reading gate as MarketWordAge.
    private bool MarketEntrance => enterFromSorting && !ShowChoiceWave;
    private const float PuzzleHandoff = CampThoughtPuzzle.ArrivalBlend + 1f;
    private const float BloomSeconds = 3.30f;
    private static float BloomDelay(int phrase) => ThoughtFringe.Cue(phrase);
    private float BackdropAge(float now) => Mathf.Max(0,now-selectionStarted-(MarketEntrance ? PuzzleHandoff : 0));
    internal int NavigationMain => mainIndex;
    internal int NavigationTail => selectedTail;
    internal bool NavigationResultReady => phase == Phase.Result;
    internal float ResultFormationAge => phase == Phase.Result || phase == Phase.Forming
        ? PlaybackTime - formationStarted : 0f;
    private float began, phaseStarted, selectionStarted, focusAge, formationStarted;
    private int mainIndex = -1, selectedTail = -1, focus = -1, interruption;
    private float lastSeen;
    private bool interrupted, waitForMovement;
    private readonly PassingThoughts passingThoughts = new();
    private Vector2 cursor = new(-1,-1), previousFocus, externalViewport;
    private bool externalValid, useMouse;
    private bool suppressMouseForGaze;
    internal bool SuppressMouseForGaze
    {
        get => suppressMouseForGaze;
        set
        {
            if (suppressMouseForGaze == value) return;
            CancelCampAssist();
            suppressMouseForGaze = value;
            // A camera/mouse handoff invalidates the unfinished dwell, not a chosen main.
            if (preview.Active != null) preview.ResetTail();
            else ResetMainFocus();
        }
    }
    private string personalThought;
    private Material upperScene, tailMaterial;
    private CampDotType dots;
    private CampFormation formation;
    private ThoughtGrainFormation colourFormation;
    private ThoughtPassage passage;
    private OpeningLandscape arrivalLandscape;
    private ThoughtWeave campWeave;
    // Match market styles for equivalent short and long phrases.
    private static readonly int[] MarketStyle = { 1, 0, 7, 3, 6, 4, 5 };
    private readonly int[] mainEm = new int[CampThoughts.Main.Length];
    private int mainWidth;
    private readonly Vector2[] mainHitSizes = new Vector2[CampThoughts.Main.Length];
    private static readonly Vector2 MainPadding = new(.024f,.023f);
    // FlowFinal uses the expanded wall. Keep its placement local to the artwork,
    // including where the preceding animation hands off to the live words.
    internal static readonly Vector2[] ChoiceCenters = {
        new(.188f,.292f), new(.481f,.175f), new(.807f,.232f), new(.172f,.582f),
        new(.452f,.453f), new(.735f,.464f), new(.807f,.719f)
    };
    private readonly Vector2[] backgroundSizes = new Vector2[CampThoughts.Ambient.Length+1];
    private static readonly Vector2 PersonalCenter=new(.343f,.763f);
    private static readonly Vector2 AmbientTravel=new(.033f,.014f);
    private UpperProjectionFlowField gazeFlow;
    private Shader formationShader;
    private VideoClip[] resultClips;
    private ThoughtResultProjection resultProjection;
    private Camera projectionCamera;
    private int upperDisplay;

    internal void Begin(string wish, int previousThought, VideoClip[] clips, Camera upperCamera,
        MarketLettering lettering, bool allowMouse, UpperProjectionFlowField sharedFlow, int spaceRoute, MindSpaceProfile profile = default,
        bool enterFromSorting = false, BranchLandscape scenery = null)
    {
        arrivalRoute = spaceRoute;
        arrivalProfile = profile;
        this.enterFromSorting = enterFromSorting;
        if (!enterFromSorting) arrivalLandscape = new OpeningLandscape(arrivalRoute,GetComponent<MarketThoughtChat>(),arrivalProfile);
        gazeFlow = sharedFlow;
        resultClips = clips;
        upperDisplay = upperCamera.targetDisplay;
        projectionCamera = upperCamera;
        useMouse = allowMouse;
        wish = (wish ?? "").Trim().Replace('\n', ' ').Replace('\r', ' ');
        if (wish.Length == 0) wish = "별 보기";
        StringInfo graphemes = new(wish);
        if (graphemes.LengthInTextElements > 22) wish = graphemes.SubstringByTextElements(0,22) + "…";
        personalThought = "캠핑 오면 ‘" + wish + "’ 하고 싶었지";
        interruption = Mathf.Max(0, previousThought) % CampThoughts.Interruptions.Length;
        var alphabet = new StringBuilder();
        alphabet.Append(personalThought).Append(CampThoughts.Graduation);
        foreach (var thought in CampThoughts.Main) alphabet.Append(thought.Words);
        foreach (string thought in CampThoughts.Tail) alphabet.Append(thought);
        foreach (string thought in CampThoughts.Ambient) alphabet.Append(thought);
        foreach (string thought in CampThoughts.Interruptions) alphabet.Append(thought);
        foreach (string thought in CampThoughts.Asides) alphabet.Append(thought);
        campLettering = lettering;
        lettering.Cache(alphabet.ToString(),field:MarketEntrance);
        dots = new CampDotType(lettering,null);
        float distanceToPaper=projectionCamera.WorldToViewportPoint(transform.position).z;
        paperScale=.5f*Reference.y*Mathf.Abs(projectionCamera.projectionMatrix.m11)/
            (projectionCamera.orthographic ? 1 : Mathf.Max(.1f,distanceToPaper));
        mainWidth = MarketLettering.ProjectedWidth(paperScale);
        for (int i = 0; i < driftTravel.Length; i++)
        {
            mainEm[i] = MarketLettering.ProjectedEm(MarketStyle[i],paperScale);
            Vector2 center = ChoiceCenters[i];
            Vector2 size = dots.Get(CampThoughts.Main[i].Words,mainEm[i],mainWidth).Size;
            fieldExtents[i]=size*(.5f/paperScale);
            mainHitSizes[i] = size/Reference + MainPadding;
            float roomX = Mathf.Min(center.x,1-center.x)-size.x/(2*Reference.x)-.025f;
            float roomY = Mathf.Min(center.y,1-center.y)-size.y/(2*Reference.y)-.025f;
            driftTravel[i] = new Vector2(Mathf.Clamp(roomX,0,.106f),Mathf.Clamp(roomY,0,.079f));
        }
        for (int i=0;i<CampThoughts.Ambient.Length;i++)
            backgroundSizes[i]=dots.Get(CampThoughts.Ambient[i],33,468).Size/Reference;
        backgroundSizes[CampThoughts.Ambient.Length]=dots.Get(personalThought,32,560).Size/Reference;
        // Reserve at least one separating axis between neighbouring selectable labels.
        for (int i=0;i<driftTravel.Length;i++)
        for (int j=0;j<i;j++)
        {
            Vector2 delta=ChoiceCenters[i]-ChoiceCenters[j];
            Vector2 clearance=new Vector2(Mathf.Abs(delta.x),Mathf.Abs(delta.y))
                -(mainHitSizes[i]+mainHitSizes[j])*.5f-new Vector2(.066f,.113f);
            Vector2 span=driftTravel[i]+driftTravel[j];
            if (clearance.x>=span.x || clearance.y>=span.y) continue;
            int axis=clearance.x/Mathf.Max(.001f,span.x)>clearance.y/Mathf.Max(.001f,span.y) ? 0 : 1;
            float scale=Mathf.Clamp01(clearance[axis]/Mathf.Max(.001f,span[axis]));
            driftTravel[i][axis]*=scale;
            driftTravel[j][axis]*=scale;
        }
        // Keep even the trailing edge of a background remark clear of the
        // neighbouring choice as the two layers drift independently.
        for(int i=0;i<driftTravel.Length;i++)
        for(int j=0;j<backgroundSizes.Length;j++)
        {
            bool personal=j==CampThoughts.Ambient.Length;
            Vector2 delta=ChoiceCenters[i]-(personal ? PersonalCenter : CampThoughts.AmbientPositions[j]);
            Vector2 free=new Vector2(Mathf.Abs(delta.x),Mathf.Abs(delta.y))
                -(mainHitSizes[i]+backgroundSizes[j])*.5f-new Vector2(.035f,.049f)
                -(personal ? Vector2.zero : AmbientTravel);
            if(free.x>=driftTravel[i].x || free.y>=driftTravel[i].y)continue;
            int axis=free.x*Reference.x>free.y*Reference.y ? 0 : 1;
            driftTravel[i][axis]=Mathf.Max(0,free[axis]);
        }
        BuildCampAssociations();
        BuildChoiceField();
        campWeave = new ThoughtWeave(campAssociations,lettering,true) { Scenery=scenery };
        ThoughtFringe.Warm(dots, CampThoughts.Tail);
        dots.Get(PassingThoughts.CampCaption(interruption),42,466);
        tailMaterial = ThoughtFringe.CreateMaterial();
        formationShader = Resources.Load<Shader>("CampFormation");
        Shader environment = Resources.Load<Shader>("CampDusk");
        if (environment != null && environment.isSupported)
            upperScene = new Material(environment) { hideFlags = HideFlags.DontSave };
        began = phaseStarted = selectionStarted = PlaybackTime;
        RememberBeat();
    }

    internal void SetExternalPointer(Vector2 viewport, bool valid)
    {
        externalViewport = viewport;
        externalValid = valid;
    }

    // Automated preview supplies a pointer and waits for the same two dwell gates.
    internal Vector2 DemoPoint(int main, int tail)
    {
        if (preview.Active == null || mainIndex != main) return MainPosition(main);
        int row = System.Array.IndexOf(Links(main), tail);
        return row >= 0 ? preview.Active.CenterAt(row) : MainPosition(main);
    }

    internal bool SkipToNextBeat(bool replayChoice = false, bool chooseNew = false)
    {
        float now = PlaybackTime;
        switch (phase)
        {
            case Phase.Looking:
                if (!replayChoice) return false;
                if (beatIndex + 1 >= beats.Count)
                {
                    if (!chooseNew || focus < 0) return false;
                    if (preview.Active == null) LockMain(focus, now);
                    else
                    {
                        int row = preview.GazeRow(cursor, now);
                        if (row < 0) return false;
                        Commit(mainIndex, Links(mainIndex)[row], now);
                    }
                    break;
                }
                var next = beats[beatIndex + 1];
                if (next.phase == Phase.Looking && next.main >= 0) LockMain(next.main, now);
                else if (next.phase == Phase.Gathering) Commit(next.main, next.tail, now);
                else if (next.phase == Phase.Interrupted)
                {
                    interrupted = true;
                    RequireNewFocus();
                    ChangePhase(Phase.Interrupted, now);
                }
                else return false;
                break;
            case Phase.Arrival:
                phaseStarted = now - SurveyFlightPath.VistaTime - DisperseSeconds - .002f;
                break;
            case Phase.Interrupted:
                phaseStarted = now - PassingThoughts.CampDuration - .002f;
                break;
            case Phase.Gathering:
                formationStarted = now - GatherSeconds - .002f;
                phaseStarted = formationStarted - PictureAt;
                break;
            case Phase.Forming:
                formationStarted = now - ShapeSeconds - .002f;
                break;
            default:
                return false;
        }
        return true;
    }

    internal bool RewindToPreviousBeat()
    {
        if (beatIndex <= 0) return false;
        EndDescent();
        var previous = beats[--beatIndex];
        preview.Clear();
        float now = PlaybackTime;
        if (phase == Phase.Result) StopResult();
        interrupted = previous.interrupted;

        // The formation is still live between these three beats. Seek its original timeline.
        if (previous.phase == Phase.Gathering || previous.phase == Phase.Forming)
        {
            formationStarted = previous.phase == Phase.Gathering ? now + PictureAt : now - GatherSeconds;
            ChangePhase(previous.phase, now, remember:false);
            return true;
        }

        ReleaseFormation();
        mainIndex = selectedTail = -1;
        ResetMainFocus();
        RequireNewFocus();
        if (previous.phase == Phase.Arrival)
        {
            if (!enterFromSorting) arrivalLandscape = new OpeningLandscape(arrivalRoute,GetComponent<MarketThoughtChat>(),arrivalProfile);
            began = selectionStarted = now;
        }
        else
        {
            // Restored words are immediately readable with a fresh dwell.
            selectionStarted = now - (MarketEntrance ? Mathf.Max(DisperseSeconds, ThoughtFringe.LastArrival) : DisperseSeconds);
        }
        ChangePhase(previous.phase, now, remember:false);
        if (previous.phase == Phase.Looking && previous.main >= 0)
            LockMain(previous.main, now, remember:false);
        return true;
    }

    private void RememberBeat()
    {
        var current = (phase, mainIndex, selectedTail, interrupted);
        int next = beatIndex + 1;
        if (next < beats.Count && !beats[next].Equals(current))
            beats.RemoveRange(next, beats.Count - next);
        if (next == beats.Count) beats.Add(current);
        beatIndex = next;
    }

    internal CampThoughtPuzzle ArrivingMemories { private get; set; }

    private float calibrationPauseAt = -1f, pausedTime;
    private float PlaybackTime => (calibrationPauseAt >= 0f ? calibrationPauseAt : Time.unscaledTime) - pausedTime;

    internal void SetCalibrationPaused(bool paused)
    {
        if (paused) CancelCampAssist();
        if (paused && calibrationPauseAt < 0f) calibrationPauseAt = Time.unscaledTime;
        else if (!paused && calibrationPauseAt >= 0f)
        {
            pausedTime += Time.unscaledTime - calibrationPauseAt;
            calibrationPauseAt = -1f;
        }
    }

    private void Update()
    {
        if (calibrationPauseAt >= 0f) return;
        float now = PlaybackTime;
        float age = now - phaseStarted;
        if (ArrivingMemories!=null)
        {
            if (phase==Phase.Arrival && age<CampThoughtPuzzle.ArrivalBlend)
                ArrivingMemories.PaintArrival(age);
            else { ArrivingMemories.Dispose(); ArrivingMemories=null; }
        }
        Mouse mouse = SuppressMouseForGaze ? null : Mouse.current;
        if (CompanionMode && IsChoosing) CampAssist(BranchAssist.ReadKey(true),now);
        int assisted=preview.Assist.Target;
        cursor = assisted<0 ? MousePosition(mouse) : preview.Active!=null ?
            preview.Active.CenterAt(assisted) : MainPosition(assisted);
        bool inside = cursor.x >= 0 && cursor.x <= 1 && cursor.y >= 0 && cursor.y <= 1;
        bool sculpture = (phase == Phase.Forming || phase == Phase.Result) && now - formationStarted > 2;
        gazeFlow.Update(CampUV(cursor),inside,Time.unscaledDeltaTime,sculpture);
        if (upperScene != null) gazeFlow.Bind(upperScene);
        if (HasWallFlight && FilmScreen && (phase == Phase.Forming || phase == Phase.Result))
            UpdateDescent(now - formationStarted);
        if (phase == Phase.Looking)
            MoveCampThoughts(now);
        switch (phase)
        {
            case Phase.Arrival:
                if (enterFromSorting)
                {
                    if (age >= PuzzleHandoff) ChangePhase(Phase.Looking, now);
                    break;
                }
                float release=age-SurveyFlightPath.VistaTime;
                arrivalLandscape.RenderReturn(projectionCamera,age,release,CampUV(cursor),inside);
                if (release >= DisperseSeconds)
                {
                    arrivalLandscape.Dispose();
                    arrivalLandscape = null;
                    selectionStarted = now;
                    ChangePhase(Phase.Looking, now);
                }
                break;
            case Phase.Looking:
                UpdateChoice(now, mouse != null && mouse.leftButton.wasPressedThisFrame);
                break;
            case Phase.Interrupted:
                if (age >= PassingThoughts.CampDuration)
                {
                    mainIndex = -1;
                    RequireNewFocus();
                    ChangePhase(Phase.Looking, now);
                }
                break;
            case Phase.Gathering:
                if (now-formationStarted >= GatherSeconds)
                {
                    campEntrance.Release();
                    ChangePhase(Phase.Forming, now);
                }
                break;
            case Phase.Forming:
                if (now - formationStarted >= ShapeSeconds)
                {
                    ChangePhase(Phase.Result, now);
                    PlayResult();
                }
                break;
        }
        if (upperScene || fieldInk)
        {
            float release = phase == Phase.Gathering ? Ease((now-phaseStarted)/PictureAt) :
                phase == Phase.Forming || phase == Phase.Result ? 1 : 0;
            float ink = fieldInk ? Ease((now-selectionStarted)/3f)*(1-Ease(release)) :
                phase == Phase.Arrival ? 0 : (1-release)*Ease(BackdropAge(now)/2f);
            fieldInkAmount=ink;
            if (upperScene) upperScene.SetFloat("_WeaveInk",fieldInkAmount);
            if (ink > .001f || WallPage)
            {
                campWeave.Render(now,gazeFlow,CampUV(cursor),inside,mainIndex,release,preview,arrivalProfile,
                    WallPage && phase!=Phase.Interrupted,WallPage);
                if (upperScene) upperScene.SetTexture("_WeaveMap",campWeave.Surface);
            }
        }
        UpdateChoiceField(now,inside);
        UpdateSceneMaterials(now);
    }

    private bool HasWallField => campWeave?.Scenery?.Aperture.Available==true && fieldMesh && fieldInk;
    internal bool WallChoice => (IsChoosing || phase==Phase.Interrupted) && FilmScreen &&
        FilmScreen.IsHolding && HasWallField;
    // Arrival already draws the future choices. Start dissolving the held
    // campsite on the full wall now, leaving dwell disabled until Looking.
    internal bool WallPage => WallChoice || (HasWallField &&
        ((MarketEntrance && phase==Phase.Arrival) || (phase==Phase.Gathering &&
        (PlaybackTime<formationStarted || colourFormation!=null))));
    // Keep formationStarted on the original result/film clock. Only the
    // projected shape and its light use the extended visual introduction.
    private float PictureAge(float now) => HasWallFlight
        ? ThoughtFringe.PictureAge(now-formationStarted,PictureAt) : now-formationStarted;
    internal bool WallFlight => colourFormation!=null && PictureAge(PlaybackTime)>=0 &&
        (phase==Phase.Gathering || phase==Phase.Forming) && campWeave?.Scenery?.Aperture.Available==true;

    private Vector2 MousePosition(Mouse mouse)
    {
        if (externalValid) return new Vector2(externalViewport.x, 1 - externalViewport.y);
        if (!useMouse || !Application.isFocused || mouse == null) return new Vector2(-1,-1);
        Vector2 position = mouse.position.ReadValue();
#if !UNITY_EDITOR
        Vector3 displayPosition = Display.RelativeMouseAt(position);
        if (displayPosition != Vector3.zero)
        {
            if ((int)displayPosition.z != upperDisplay) return new Vector2(-1,-1);
            position = displayPosition;
        }
#endif
        if(WallPage || WallFlight)
            return FlowRehearsal.WallPoint(position,out var point) ? new Vector2(point.x,1-point.y) : new Vector2(-1,-1);
        if (!projectionCamera.pixelRect.Contains(position)) return new Vector2(-1,-1);
        Vector3 viewport = projectionCamera.ScreenToViewportPoint(position);
        return new Vector2(viewport.x, 1 - viewport.y);
    }

    internal bool AssistingChoice => preview.Assist.Active;

    private void CancelCampAssist()
    {
        if (preview.CancelAssist()) ResetMainFocus();
    }

    private void CampAssist(Key key,float now)
    {
        if (key==Key.Backspace) { CancelCampAssist(); return; }
        if (key==Key.None || !IsChoosing) return;
        if (preview.Active!=null) { preview.AssistTail(key,now,true); return; }
        int main=BranchAssist.Main(key,true,focus);
        if ((uint)main>=mainHitSizes.Length || ChoiceAt(MainPosition(main),true)!=main) return;
        preview.Assist.Start(main,focus,focusAge,now,true,false);
    }

    private void UpdateChoice(float now, bool clicked)
    {
        if(WallChoice && campWeave.Scenery.OpenAmount<.86f && !preview.Assist.Active) return;
        // The open family is exclusive. Leaving a caption or looking at another
        // main cannot change the parent, trigger an interruption or pick a clip.
        if (preview.Active != null)
        {
            if (preview.ReadTail(cursor, now, out int row))
                Commit(mainIndex, Links(mainIndex)[row], now);
            return;
        }
        var assist=preview.Assist;
        if (assist.Active)
        {
            bool done=assist.Advance(now,ChoiceDwellSeconds);
            focus=assist.Target;
            focusAge=assist.Held;
            if (done) LockMain(focus,now);
            return;
        }
        float elapsed = now - selectionStarted;
        bool reading = focus >= 0;
        if (!interrupted && elapsed >= InterruptAt && !reading)
        {
            interrupted = true;
            ResetMainFocus();
            RequireNewFocus();
            ChangePhase(Phase.Interrupted, now);
            return;
        }

        if (waitForMovement)
        {
            // Resume after a passing thought with a fresh camera observation.
            if (FlowRehearsal.UsingEyes)
            {
                if (!FlowRehearsal.Current.FreshAfter(resumeCameraAfter)) return;
            }
            else if (!clicked && Vector2.SqrMagnitude(cursor - previousFocus) < .0016f)
                return;
            waitForMovement = false;
        }
        int target = ThoughtAt(cursor);
        if (FlowRehearsal.UsingEyes)
        {
            if (FlowRehearsal.Current.ReadMain(target, out focus, out focusAge) && focus >= 0)
                LockMain(focus, now);
            return;
        }
        if (target < 0 && focus >= 0 && now-lastSeen < .18f) return;
        if (target != focus)
        {
            focus = target;
            focusAge = 0;
        }
        else if (target >= 0 && now-lastSeen < .18f)
            focusAge += Mathf.Clamp(now-lastSeen, 0f, Time.unscaledDeltaTime);
        if (target < 0) return;
        lastSeen = now;
        if (focusAge >= ChoiceDwellSeconds) LockMain(target, now);
    }

    private void ResetMainFocus()
    {
        focus = -1;
        focusAge = 0;
        FlowRehearsal.Current?.ResetMain();
    }

    private void LockMain(int cluster, float now, bool remember = true)
    {
        mainIndex = focus = cluster;
        focusAge = ChoiceDwellSeconds;
        selectedTail = -1;
        waitForMovement = false;
        preview.Start(cluster, MakeFringe(cluster, now), now);
        if (remember) RememberBeat();
    }

    private ThoughtFringe MakeFringe(int target, float now)
    {
        int[] connections = Links(target);
        var words = new string[connections.Length];
        for (int i = 0; i < words.Length; i++) words[i] = CampThoughts.TailWords(target, connections[i]);
        var ids=new string[connections.Length];
        for(int i=0;i<ids.Length;i++) ids[i]=ThoughtWeave.CampLinkId(connections[i]);
        return new ThoughtFringe(dots,words,ids,MainBounds(target),tailMaterial,WallChoice);
    }

    private double resumeCameraAfter;
    private void RequireNewFocus()
    {
        resumeCameraAfter = Time.realtimeSinceStartupAsDouble;
        previousFocus = cursor;
        waitForMovement = true;
    }

    private Vector2 MainPosition(int i) => ChoiceCenters[i] + driftOffsets[i];

    private Rect MainBounds(int i) =>
        ThoughtFringe.Centered(MainPosition(i), mainHitSizes[i]);

    private readonly Rect[] choiceInk = new Rect[CampThoughts.Main.Length];
    private void MeasureChoices(bool eyes)
    {
        for(int i=0;i<mainHitSizes.Length;i++)
        {
            choiceInk[i]=eyes ? ThoughtFringe.Centered(MainPosition(i),mainHitSizes[i]-MainPadding) : MainBounds(i);
            if(WallChoice) choiceInk[i]=ThoughtFringe.OnWall(choiceInk[i]);
        }
    }

    private ThoughtFringe.MainTarget ChoiceTarget(int i,bool eyes)
    {
        float swell=eyes && i==focus ? preview.Inflation(focusAge/ChoiceDwellSeconds,PlaybackTime) : 0f;
        return new ThoughtFringe.MainTarget(choiceInk,i,swell,eyes,Vector2.zero);
    }
    // 12/17 사용자: 생각 근처 한곳에 1.2초 이상 머물면 가장 가까운 생각을 고름 (판정 범위를 넓히는 대신)
    readonly GazeDwellAssist campAssist = new();
    private int GazeThoughtAt(Vector2 pointer)
    {
        int hit=ChoiceAt(pointer,true);
        if (!(pointer.x>=0 && pointer.x<=1 && pointer.y>=0 && pointer.y<=1) || preview.Active!=null) { campAssist.Reset(); return hit; }
        float now=PlaybackTime;
        if (hit<0 && !OnBackgroundPhrase(pointer,now))   // 12/18: 풍경 질문처럼 가까운 생각 (칸 1.25배 안, 애매하면 안 셈)
            hit=GazeDwellAssist.Closest(choiceInk.Length,k=>ChoiceTarget(k,true).Area,k=>k!=mainIndex && choiceInk[k].width>0 &&
                (MarketEntrance ? now-selectionStarted>=BloomDelay(k)+(HasWallField ? ThoughtFringe.GatherSeconds : 2.85f) : ChoiceArrival(k)>.55f),
                pointer,focus);
        bool still=campAssist.Still(pointer,now,GazeDwellAssist.Tol(WallChoice || !projectionCamera ? new Vector2(Screen.width,Screen.height) : projectionCamera.pixelRect.size));
        if (hit<0 && still)
            hit=GazeDwellAssist.Nearest(choiceInk.Length,k=>choiceInk[k],k=>k!=mainIndex && choiceInk[k].width>0 &&
                (MarketEntrance ? now-selectionStarted>=BloomDelay(k)+(HasWallField ? ThoughtFringe.GatherSeconds : 2.85f) : ChoiceArrival(k)>.55f),
                campAssist.Center,FlowRehearsal.AssistRadius);
        return hit;
    }
    private bool OnBackgroundPhrase(Vector2 pointer,float now)
    {
        for(int j=0;j<backgroundSizes.Length;j++)
            if(ThoughtFringe.Centered(PhrasePosition(mainHitSizes.Length+j,now),backgroundSizes[j]+new Vector2(.012f,.024f)).Contains(pointer)) return true;
        return false;
    }
    private int ThoughtAt(Vector2 pointer) => FlowRehearsal.UsingEyes ? GazeThoughtAt(pointer) : ChoiceAt(pointer,false);

    private int ChoiceAt(Vector2 pointer,bool eyes)
    {
        if (!(pointer.x>=0 && pointer.x<=1 && pointer.y>=0 && pointer.y<=1) ||
            preview.Active!=null) return -1;
        float now=PlaybackTime;
        MeasureChoices(eyes);
        for(int i=0;i<choiceInk.Length;i++)
        {
            if(i==mainIndex || choiceInk[i].width<=0) continue;
            bool readable=MarketEntrance
                ? now-selectionStarted>=BloomDelay(i)+(HasWallField ? ThoughtFringe.GatherSeconds : 2.85f)
                : ChoiceArrival(i)>.55f;
            if(!readable || !ChoiceTarget(i,eyes).Contains(pointer)) continue;
            if(eyes && !choiceInk[i].Contains(pointer))
                for(int j=0;j<backgroundSizes.Length;j++)
                    if(ThoughtFringe.Centered(PhrasePosition(mainHitSizes.Length+j,now),
                        backgroundSizes[j]+new Vector2(.012f,.024f)).Contains(pointer)) return -1;
            return i;
        }
        return -1;
    }

    private Vector2 PhrasePosition(int index, float now)
    {
        if (index<CampThoughts.Main.Length) return MainPosition(index);
        int side=index-CampThoughts.Main.Length;
        return side<CampThoughts.Ambient.Length ? AmbientPosition(side,now) : PersonalCenter;
    }

    private void Commit(int cluster, int tail, float now)
    {
        if (cluster != mainIndex || preview.Active == null ||
            System.Array.IndexOf(Links(cluster), tail) < 0) return;
        preview.Clear();
        selectedTail = tail;
        CompanionMainSelected?.Invoke(cluster);
        CompanionCommitted?.Invoke(cluster, selectedTail);
        CampThoughts.Thought main = CampThoughts.Main[cluster];
        Vector2 source = ThoughtFringe.Hub;
        ThoughtPlate? plate = main.Motif switch
        {
            CampThoughts.Image.Family => ThoughtPlate.Family, CampThoughts.Image.Fire => ThoughtPlate.Fire,
            CampThoughts.Image.Smoke => ThoughtPlate.Smoke, CampThoughts.Image.Phone => ThoughtPlate.Calendar,
            CampThoughts.Image.Music => ThoughtPlate.Music, CampThoughts.Image.Table => ThoughtPlate.Table,
            CampThoughts.Image.Solitude => ThoughtPlate.Solitude, _ => null
        };
        float aspect = projectionCamera.pixelRect.width / Mathf.Max(1, projectionCamera.pixelRect.height);
        Vector2[] glyph = ThoughtFringe.Embers(aspect,paperScale/Reference.y);
        ReleaseFormation();
        bool inRoom=campWeave?.Scenery?.Aperture.Available==true;
        colourFormation = plate.HasValue ? ThoughtGrainFormation.Create(plate.Value, glyph, ADHD.Output.ExhibitionOutput.WallWidth, inRoom) : null;
        if (HasWallFlight && plate.HasValue)
            passage = ThoughtPassage.Create(plate.Value,ThoughtWeave.CampLinkId(tail),colourFormation.Surface,inRoom);
        if (colourFormation == null)
        {
            int neighbour = campAssociations.Neighbour(cluster);
            if (neighbour < 0) neighbour = cluster;
            var label = dots.Get(main.Words, mainEm[cluster], mainWidth);
            var echo = dots.Get(CampThoughts.Main[neighbour].Words, mainEm[neighbour], mainWidth);
            formation = new CampFormation(formationShader, main.Motif, cluster,
                source, label.Points, 1f,
                MainPosition(neighbour), echo.Points, gazeFlow);
        }
        gazeFlow?.Pulse(CampUV(source),.76f);
        formationStarted = now + PictureAt;
        ChangePhase(Phase.Gathering, now);
    }

    private void ChangePhase(Phase next, float now, bool remember = true)
    {
        if(next==Phase.Interrupted) ArrangeInterruption(now);
        phase = next;
        phaseStarted = now;
        focus = -1;
        focusAge = 0;
        if (remember) RememberBeat();
    }

    private void UpdateDescent(float age)
    {
        float progress = (age - ThoughtTiming.FlightSeconds)/ThoughtTiming.DropSeconds;
        if (progress < 0f) return;
        if (progress >= 1f)
        {
            EndDescent();
            return;
        }
        if (!fallingToFilm)
        {
            colourFormation.SetSurface(true);
            FilmScreen.ShowFallingInk(colourFormation.Surface);
            fallingToFilm = true;
        }
        // Render once before either display draws, so the two halves share a frame.
        if (passage?.DrawDescent(colourFormation.Surface,progress)!=true)
            colourFormation.RenderDescent(progress,Time.unscaledDeltaTime);
    }

    private void EndDescent()
    {
        if (!fallingToFilm) return;
        if (FilmScreen) FilmScreen.ShowFallingInk(null);
        fallingToFilm = false;
    }

    private void ReleaseFormation()
    {
        EndDescent();
        passage?.Dispose();
        passage = null;
        colourFormation?.Dispose();
        colourFormation = null;
        formation?.Dispose();
        formation = null;
    }

    private void StopResult()
    {
        if (resultProjection == null) return;
        resultProjection.gameObject.SetActive(false);
        Destroy(resultProjection.gameObject);
        resultProjection = null;
    }

    private void PlayResult()
    {
        CompanionResult?.Invoke(mainIndex, selectedTail);
        if (CompanionMode) return;
        resultProjection = ThoughtResultProjection.Play(transform, upperDisplay, GroupResultClip());
    }

    private VideoClip GroupResultClip()
    {
        int group = CampThoughts.VideoGroupFor(selectedTail);
        if (resultClips == null || group < 0) return null;
        if (resultClips.Length <= CampThoughts.VideoGroups.Length)
            return group < resultClips.Length ? resultClips[group] : null;

        // Preserve scenes serialized with the earlier per-thought video slots.
        if (selectedTail < resultClips.Length && resultClips[selectedTail] != null)
            return resultClips[selectedTail];
        foreach (int member in CampThoughts.VideoGroups[group])
            if (member < resultClips.Length && resultClips[member] != null)
                return resultClips[member];
        return null;
    }

    // The market and camp share the same projection shader, mesh generator and
    // stroke sampling. Only the page layout and the active story belong to camp.
    private Material fieldInk;
    private Mesh fieldMesh;
    private RenderTexture fieldPage;
    private const int FieldSlots = 14; // FlowFinalMarket's uniform array length
    private readonly Vector4[] fieldNodes = new Vector4[FieldSlots];
    private readonly Vector4[] fieldPeers = new Vector4[FieldSlots];
    private readonly Vector4[] fieldOffsets = new Vector4[FieldSlots];
    private readonly Vector4[] fieldBursts = new Vector4[FieldSlots];
    private readonly Vector2[] fieldHome = new Vector2[PhraseCount];
    private readonly Vector2[] fieldExtents = new Vector2[CampThoughts.Main.Length];
    private float fieldCharge, fieldInkAmount;
    private int chargedPhrase = -1;
    private Vector2 fieldEye;

    // Market reserves 0..7 for large thoughts and 8..12 for background text.
    // Never pass these rendering slots to the choice or film routing code.
    private static int FieldSlot(int i) => i < CampThoughts.Main.Length ? i : 8 + i - CampThoughts.Main.Length;
    private Vector2 FieldPoint(Vector2 topOrigin) =>
        Vector2.Scale(CampUV(topOrigin)-Vector2.one*.5f,Reference)/paperScale;

    private void BuildChoiceField()
    {
        if (!MarketEntrance) return;
        Material source = GetComponent<MeshRenderer>()?.sharedMaterial;
        if (!source || !source.shader.isSupported) return;
        var layout = campLettering.NewFieldLayout();
        var points = new List<Vector3>();
        int mainCount = CampThoughts.Main.Length;
        int[] peers = new int[FieldSlots];
        for (int i=0; i<PhraseCount; i++)
        {
            bool main = i<mainCount, personal = i==PhraseCount-1;
            int slot = FieldSlot(i);
            string text = main ? CampThoughts.Main[i].Words :
                personal ? personalThought : CampThoughts.Ambient[i-mainCount];
            Vector2 anchor = main ? ChoiceCenters[i] :
                personal ? PersonalCenter : CampThoughts.AmbientPositions[i-mainCount];
            fieldHome[i] = FieldPoint(anchor);
            float em = main ? mainEm[i]/paperScale : .285f;
            float width = main ? (mainWidth-8)/paperScale : (personal ? 552f : 460f)/paperScale;
            layout.Typeset(points,text,fieldHome[i],em,width,slot+1,linkWords:true);

            // Choose visual threads from the camp relationships only.
            float best = float.NegativeInfinity;
            for (int j=0; j<mainCount; j++)
            {
                if (j==i) continue;
                float score = (main ? campAssociations.Affinity(i,j) : 0)
                    - .25f*(anchor-ChoiceCenters[j]).sqrMagnitude;
                if (score>best) { best=score; peers[slot]=j; }
            }
        }
        fieldMesh = UpperProjectionParticles.CreateChoiceMesh(points,layout,peers);
        fieldInk = new Material(source) { hideFlags=HideFlags.DontSave };
        Vector2 half = Reference*(.5f/paperScale);
        fieldInk.SetVector("_OpeningFrame",new Vector4(-half.x,-half.y,half.x,half.y));
        fieldInk.SetFloat("_InkProgress",1);
        fieldInk.SetFloat("_WashPhase",1);
        fieldInk.SetFloat("_LocalMarketBloom",1);
        fieldInk.SetVector("_MarketHoverCue",new Vector4(-1,0,0,0));
    }

    private void UpdateChoiceField(float now,bool inside)
    {
        if (!fieldInk || phase==Phase.Forming || phase==Phase.Result) return;
        bool burst = phase==Phase.Gathering;
        bool focused = phase==Phase.Looking && focus>=0;
        float age = now-selectionStarted;
        float since = now-phaseStarted;
        float attention = focused ? Mathf.Clamp01(focusAge/ChoiceDwellSeconds) : 0;
        float settle = preview.Active==null ? 0 : Ease((now-preview.Since)/.36f);
        float emphasis = preview.LockBlend(now);
        float peak = 0;
        for (int i=0; i<PhraseCount; i++)
        {
            bool main = i<CampThoughts.Main.Length;
            int slot = FieldSlot(i);
            Vector2 at = burst && i==mainIndex ? ThoughtFringe.Hub : PhrasePosition(i,burst ? phaseStarted : now);
            Vector2 point = FieldPoint(at);
            Vector2 delta = point-fieldHome[i];
            float shade = 0;
            if (i==preview.Word) shade=-settle;
            else if (emphasis>0)
            {
                Rect box = main ? MainBounds(i) : ThoughtFringe.Centered(at,new Vector2(.29f,.07f));
                float remaining = preview.Active.Covers(box) ? .035f : main ? .60f : .51f;
                shade = (1-remaining)*emphasis;
            }
            fieldOffsets[slot] = new Vector4(delta.x,delta.y,0,shade);
            float memory = main ? campAssociations.Memory(i) : 0;
            float signal = main ? campAssociations.Signal(i) : 0;
            peak = Mathf.Max(peak,memory);
            fieldNodes[slot] = new Vector4(point.x,point.y,memory,signal);
            if (main)
            {
                Vector2 peer = FieldPoint(CampUV(campAssociations.Peer(i)));
                float strength = campAssociations.Affinity(i,campAssociations.Neighbour(i));
                fieldPeers[slot] = new Vector4(peer.x,peer.y,strength,Ease(age/3));
            }
            if (burst) fieldBursts[slot] = new Vector4(point.x,point.y,0,i==mainIndex ? 1 : 0);
        }
        gazeFlow.Bind(fieldInk);
        fieldInk.SetVectorArray("_ThoughtOffsets",fieldOffsets);
        fieldInk.SetVectorArray("_ThoughtNodes",fieldNodes);
        fieldInk.SetVectorArray("_ThoughtPeers",fieldPeers);
        fieldInk.SetFloat("_FocusPeak",peak);
        fieldInk.SetFloat("_ThoughtAge",age);
        fieldInk.SetFloat("_ReadMain",focused ? focus : -1);
        fieldInk.SetFloat("_TailBloomAge",preview.BloomAge(now));
        fieldInk.SetFloat("_ReadingHubScale",ThoughtFringe.HubScale);
        fieldInk.SetFloat("_ReadInflate",focused ? preview.Inflation(attention,now) : 0);
        fieldInk.SetFloat("_ReadBlur",focused ? preview.Defocus(attention) : 0);
        if (focused)
        {
            Vector2 home=fieldHome[focus], extent=fieldExtents[focus];
            fieldInk.SetVector("_ReadCenter",new Vector4(home.x,home.y,extent.x,extent.y));
        }
        fieldInk.SetFloat("_WeaveInk",fieldInkAmount);
        fieldInk.SetFloat("_RoomWall",campWeave.OnWall ? 1 : 0);
        if (fieldInkAmount>0) fieldInk.SetTexture("_WeaveMap",campWeave.Surface);
        if (campWeave.Room) fieldInk.SetTexture("_RoomLight",campWeave.Room);
        float interruption = phase==Phase.Interrupted ? Ease((since-.12f)/.46f)*(1-Ease((since-1.53f)/.66f)) : 0;
        fieldInk.SetFloat("_PassingShade",interruption);
        Vector2 pointer = FieldPoint(cursor);
        fieldInk.SetVector("_MarketPointer",new Vector4(pointer.x,pointer.y,inside ? 1 : 0,0));
        int charge = focused && preview.Active==null ? focus : -1;
        if (charge!=chargedPhrase) fieldCharge=0;
        chargedPhrase=charge;
        if (charge>=0 && inside) fieldEye=pointer;
        fieldCharge=Mathf.Lerp(fieldCharge,charge>=0 ? attention : 0,1-Mathf.Exp(-11*Time.unscaledDeltaTime));
        fieldInk.SetVector("_MarketGaze",new Vector4(fieldEye.x,fieldEye.y,fieldCharge,charge));
        if (burst) fieldInk.SetVectorArray("_WordBursts",fieldBursts);
        fieldInk.SetVector("_WordCascade",burst ? new Vector4(0,0,since,1) : Vector4.zero);
    }

    // Render into the upper page only. Even the outermost grains of the burst
    // are clipped here, before the 1920x1080 lower film is composited.
    private bool PaintChoiceField(Rect page,float opacity)
    {
        if (!fieldInk || !fieldMesh) return false;
        Rect viewport = projectionCamera.pixelRect;
        int width=Mathf.Max(1,Mathf.RoundToInt(viewport.width));
        int height=Mathf.Max(1,Mathf.RoundToInt(viewport.height));
        if (!fieldPage || fieldPage.width!=width || fieldPage.height!=height)
        {
            if (fieldPage) Destroy(fieldPage);
            fieldPage = new RenderTexture(width,height,0,RenderTextureFormat.ARGB32) {
                name="Camp thought field", hideFlags=HideFlags.DontSave, wrapMode=TextureWrapMode.Clamp
            };
        }
        var previous = RenderTexture.active;
        bool srgb = GL.sRGBWrite;
        GL.PushMatrix();
        try
        {
            RenderTexture.active = fieldPage;
            GL.sRGBWrite = fieldPage.sRGB;
            GL.Clear(false,true,Color.black);
            Vector2 half = Reference*(.5f/paperScale);
            GL.LoadPixelMatrix(-half.x,half.x,-half.y,half.y);
            if (!fieldInk.SetPass(0)) return false;
            Graphics.DrawMeshNow(fieldMesh,Matrix4x4.identity);
        }
        finally
        {
            GL.PopMatrix();
            RenderTexture.active = previous;
            GL.sRGBWrite = srgb;
        }
        GUI.color = new Color(1,1,1,opacity);
        GUI.DrawTexture(page,fieldPage,ScaleMode.StretchToFill,opacity<1);
        GUI.color = Color.white;
        return true;
    }


    private void UpdateSceneMaterials(float now)
    {
        float age = now - phaseStarted;
        float power = phase == Phase.Result ? 1 :
            phase == Phase.Forming ? Ease((now - formationStarted - 2f) / 3.9f) :
            phase == Phase.Arrival ? .22f * (1 - Ease((age - 2) / 3.5f)) : 0;
        if (upperScene != null)
            SetMaterial(upperScene,BackdropAge(now),power);
    }

    private void SetMaterial(Material material, float time, float power)
    {
        BindCampStreams(material);
        material.SetFloat("_UpperAspect",Reference.x/Reference.y);
        // Leave the shared sky's concentric shock and ripple channels off in FlowFinal.
        material.SetVector("_CampScene",new Vector4(time,power,0,0));
        if (mainIndex>=0)
            material.SetVector("_SculptureState",new Vector4(Mathf.Max(0,PlaybackTime-formationStarted),
                (int)CampThoughts.Main[mainIndex].Motif,0,0));
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        // LowerLink now composites the centred film and the asides. The legacy
        // upper pass clears half of the live picture before the aperture blends it.
        if (phase==Phase.Result && FilmScreen && FilmScreen.Centred) return;
        if (PlaybackTime >= formationStarted) formation?.Render(PlaybackTime - formationStarted, cursor);
        Matrix4x4 previousMatrix = GUI.matrix;
        Color previousColor = GUI.color;
        int previousDepth = GUI.depth;
        GUI.depth = -15;
        Rect viewport = projectionCamera.pixelRect;
        if(WallPage && campWeave.Scenery.Wall)
        {
            var room=campWeave.Scenery;
            room.Aperture.PaintWords(room,FilmScreen,fieldMesh,fieldInk,null,fieldInk.GetVector("_OpeningFrame"));
            GUI.matrix=FilmAperture.Layout(new Rect(0,0,Screen.width,Screen.height));
            if(phase==Phase.Looking) preview.Paint(PlaybackTime,true,room);
            else if(phase==Phase.Interrupted) passingThoughts.Paint(PlaybackTime-phaseStarted,true);
        }
        if(WallFlight)
        {
            var room=campWeave.Scenery;
            if(!fallingToFilm) RenderPlate(PlaybackTime,viewport);
            room.Aperture.PaintFlight(room,colourFormation.Surface,PictureAge(PlaybackTime),WallPage);
        }
        else if(!WallPage || !campWeave.Scenery.Wall)
        {
            GUI.matrix=FilmAperture.Layout(viewport);
            Paint();
        }
        GUI.matrix = previousMatrix;
        GUI.color = previousColor;
        GUI.depth = previousDepth;
    }

    private void RenderPlate(float now,Rect viewport)
    {
        Vector2 uv = ThoughtGrainFormation.PageUV(CampUV(cursor), viewport.width / Mathf.Max(1,viewport.height));
        bool inside = cursor.x >= 0 && cursor.x <= 1 && cursor.y >= 0 && cursor.y <= 1;
        if (!fallingToFilm)
        {
            colourFormation.SetSurface(false);
            float flight = PictureAge(now);
            // IMGUI enters Repaint with a different write state from the market
            // camera. Preserve the same linear-to-sRGB conversion for both passes.
            bool previousGamma = GL.sRGBWrite;
            try
            {
                if (passage!=null) GL.sRGBWrite = colourFormation.Surface.sRGB;
                colourFormation.Render(HasWallFlight ? ThoughtTiming.FlightAge(flight) : flight,
                    Time.unscaledDeltaTime, uv, inside);
                if (HasWallFlight) passage?.Draw(flight);
            }
            finally { GL.sRGBWrite = previousGamma; }
        }
    }

    private void Paint()
    {
        float now = PlaybackTime;
        float age = now - phaseStarted;
        Rect full = new(0,0,Reference.x,Reference.y);
        float arrivalMix=ArrivingMemories!=null ? Ease(age/CampThoughtPuzzle.ArrivalBlend) : 1;
        Fill(full, new Color(0,0,0,arrivalMix));
        if (phase == Phase.Arrival)
        {
            if (enterFromSorting)
            {
                if (!PaintChoiceField(full,arrivalMix))
                {
                    DrawAmbient(now);
                    DrawChoices();
                }
                return;
            }
            if (arrivalLandscape?.Texture != null)
            {
                float fade = 1-Ease((age-SurveyFlightPath.VistaTime-5f)/3f);
                GUI.color = new Color(1,1,1,fade*arrivalMix);
                GUI.DrawTexture(full,arrivalLandscape.Texture,ScaleMode.StretchToFill,true);
                GUI.color = Color.white;
            }
            if (ShowChoiceWave) campEntrance.Paint(projectionCamera,age-SurveyFlightPath.VistaTime);
            return;
        }
        float coverage = phase == Phase.Gathering ? ThoughtFringe.PictureOpacity(PictureAge(now)) : 1;
        // Keep the white dust behind the first amber grains until they cover the page.
        bool choosing = phase==Phase.Looking || phase==Phase.Interrupted || phase==Phase.Gathering;
        bool sharedField = choosing && PaintChoiceField(full,1);
        if (!sharedField && upperScene != null && (colourFormation == null || coverage < 1))
        {
            upperScene.SetFloat("_SculptureInk",formation?.Surface != null ? coverage : 0);
            if (formation?.Surface != null) upperScene.SetTexture("_SculptureMap",formation.Surface);
            Matrix4x4 layout = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            Rect viewport = projectionCamera.pixelRect;
            Graphics.DrawTexture(new Rect(viewport.x, Screen.height - viewport.yMax, viewport.width, viewport.height), Texture2D.whiteTexture, upperScene);
            GUI.matrix = layout;
        }
        if (colourFormation != null && PictureAge(now)>=0)
        {
            Rect viewport = projectionCamera.pixelRect;
            if (HasWallFlight && FilmScreen && !fallingToFilm && now-formationStarted>=ThoughtTiming.FlightSeconds) return;
            RenderPlate(now,viewport);
            Rect area = new(viewport.x, Screen.height - viewport.yMax, viewport.width, viewport.height);
            Matrix4x4 layout = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            GUI.color = new Color(1,1,1,coverage);
            if (fallingToFilm)
                GUI.DrawTextureWithTexCoords(area,colourFormation.Surface,new Rect(0,.5f,1,.5f),true);
            else GUI.DrawTexture(area, colourFormation.Surface, ScaleMode.ScaleToFit, true);
            GUI.color = Color.white;
            GUI.matrix = layout;
        }
        else if ((sharedField || upperScene == null) && formation?.Surface != null)
        {
            GUI.color = new Color(1,1,1,coverage);
            GUI.DrawTexture(full,formation.Surface,ScaleMode.StretchToFill,true);
            GUI.color = Color.white;
        }

        if (sharedField)
        {
            if (phase==Phase.Looking) preview.Paint(now);
            else if (phase==Phase.Interrupted) passingThoughts.Paint(age);
            return;
        }
        if (choosing)
        {
            float exit=phase==Phase.Gathering ? Ease(GatheringAge(now)) : 0;
            if (ShowChoiceWave) campEntrance.Paint(projectionCamera,DisperseSeconds+now-selectionStarted,exit,overThoughts:true);
        }

        switch (phase)
        {
            case Phase.Looking:
                DrawAmbient(now);
                DrawChoices();
                preview.Paint(now);
                break;
            case Phase.Interrupted:
                float burst = Ease((age - .12f) / .46f) * (1 - Ease((age - 1.53f) / .66f));
                float background = 1-.39f*burst;
                DrawAmbient(now,background);
                DrawChoices(background);
                passingThoughts.Paint(age);
                break;
            case Phase.Gathering:
                DrawAmbient(phaseStarted);
                DrawChoices();
                break;
        }
    }

    private void ArrangeInterruption(float now)
    {
        var occupied = new Rect[PhraseCount];
        int slot=0;
        for(int i=0;i<CampThoughts.Main.Length;i++)
            occupied[slot++]=ThoughtFringe.Centered(MainPosition(i),
                dots.Get(CampThoughts.Main[i].Words,mainEm[i],mainWidth).Size/Reference);
        for(int i=0;i<CampThoughts.Ambient.Length;i++)
            occupied[slot++]=ThoughtFringe.Centered(AmbientPosition(i,now),
                backgroundSizes[i]);
        occupied[slot]=ThoughtFringe.Centered(PersonalCenter,
            backgroundSizes[CampThoughts.Ambient.Length]);
        passingThoughts.Arrange(true,interruption,dots,occupied);
        CompanionInterruption?.Invoke(interruption);   // 12/15 소리용
    }

    // 12/15: 짧은 생각 (주변 글 방식 33/468 · α.74 · 깜빡임)과 마지막 일기 질문 (떠오름 → 5초 머묾 → 흩어짐)
    internal event System.Action<int> CompanionInterruption;
    private MarketLettering campLettering;
    private readonly List<(string text, Vector2 at, float start, float seconds)> asides = new();
    private string question;
    private float questionStart;
    private const float QuestionHold = 5f, QuestionScatter = 1.6f;

    // 결과 뒤에는 벽 전체 그림(LowerLink PaintWall, depth -60)이 이 장의 OnGUI(-15)를 덮어서, 그 위에서 따로 그림
    internal void PaintAsidesOverlay()
    {
        if (FilmScreen && FilmScreen.QuestionStageActive)
        {
            if (questionOrigin.width > 0f) FilmScreen.PaintQuestionFlight(questionOrigin);
            return;
        }
        questionOrigin = default;
        if (asides.Count == 0 && question == null) return;
        Matrix4x4 previousMatrix = GUI.matrix;
        Color previousColor = GUI.color;
        Rect viewport = projectionCamera.pixelRect;
        GUI.matrix = Matrix4x4.TRS(new Vector3(viewport.x, Screen.height - viewport.yMax, 0),
            Quaternion.identity, new Vector3(viewport.width / Reference.x, viewport.height / Reference.y, 1));
        PaintAsides(PlaybackTime);
        GUI.matrix = previousMatrix;
        GUI.color = previousColor;
    }

    internal void ShowAside(string text, Vector2 at, float seconds) => asides.Add((text, at, PlaybackTime, seconds));

    // Full-wall coordinates, measured from the visible handwritten glyphs.
    // The handoff shares the exact same letter geometry and animation clock.
    private Rect questionOrigin;
    internal void RiseQuestion(string text, Rect fromRect)
    {
        if (string.IsNullOrEmpty(text) || !FilmScreen || fromRect.width <= 0f) return;
        questionOrigin = fromRect;
        FilmScreen.TakeQuestion();
    }

    internal void RiseQuestion(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        campLettering?.Cache(text);
        question = text;
        questionStart = PlaybackTime;
    }

    private void PaintAsides(float now)
    {
        for (int i = asides.Count - 1; i >= 0; i--)
        {
            var a = asides[i];
            float t = now - a.start;
            if (t > a.seconds) { asides.RemoveAt(i); continue; }
            float shown = Ease(t / .47f) * (1 - Ease((t - (a.seconds - .81f)) / .81f));
            float flicker = Mathf.Pow(Mathf.Max(0, Mathf.Sin((now - began) * .71f + i * 2.1f)), 11);
            Vector2 at=a.at;
            if(FilmScreen && FilmScreen.Centred) at.y=at.y>.5f ? 1.90f : .10f;
            Write(a.text, at, 33, 468, .74f * shown, (.58f * flicker + .5f * (1 - shown)) * shown);
        }
        if (question == null) return;
        float q = now - questionStart;
        float rise = Ease((q - .24f) / .47f);
        float scatter = Ease((q - .71f - QuestionHold) / QuestionScatter);
        if (scatter >= 1) { question = null; return; }
        Write(question, new(.50f, FilmScreen && FilmScreen.Centred ? .26f : .470f), 76, 1500, rise * (1 - scatter),
            rise * (.50f + .60f * (1 - rise)) * (1 - scatter) + 1.4f * scatter * (1 - scatter * .6f));
    }

    private void DrawAmbient(float now, float brightness = 1)
    {
        float t = now - began;
        float blur = BackdropBlur(PlaybackTime);
        for (int i = 0; i < CampThoughts.Ambient.Length; i++)
        {
            float sway = Mathf.Sin(t * .49f + i * 2.26f);
            Vector2 place = AmbientPosition(i,now);
            float flicker = Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*.71f+i*2.1f)),11);
            float backing = AmbientVisibility(place, .27f,blur)*brightness;
            float arrival = MarketEntrance ? 1 : Ease((now-selectionStarted-i*.42f)/1.20f);
            Write(CampThoughts.Ambient[i],place,33,468,(.74f + .12f*sway) * backing * arrival,.58f*flicker * backing * arrival,phrase:CampThoughts.Main.Length+i,blur:blur);
        }
        Vector2 personal = PersonalCenter;
        float visibility = AmbientVisibility(personal, .33f,blur)*(MarketEntrance ? 1 : Ease((now-selectionStarted)/1.2f))*brightness;
        Write(personalThought,personal,32,560,.92f * visibility,
            .42f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*.64f)),10) * visibility,phrase:PhraseCount-1,blur:blur);
    }

    private float BackdropBlur(float now)
    {
        if (phase == Phase.Gathering) return 1-Ease((now-phaseStarted)/.65f);
        if (phase != Phase.Looking || focus < 0) return 0f;
        return preview.Defocus(focusAge/ChoiceDwellSeconds);
    }

    private float AmbientVisibility(Vector2 position, float width, float blur)
    {
        var shown=preview.Active;
        bool covered=shown!=null && shown.Covers(ThoughtFringe.Centered(position, new Vector2(width, .07f)));
        return Mathf.Lerp(1,covered ? 0f : .012f,blur);
    }

    private Vector2 AmbientPosition(int i, float now) => CampThoughts.AmbientPositions[i] +
        Vector2.Scale(ThoughtFringe.AirDrift(i+7,now-began),AmbientTravel);

    private float ChoiceArrival(int i) => Ease((PlaybackTime-selectionStarted-
        .63f*((i*3)%7))/(1.27f+.19f*(i%4)));

    private void DrawChoices(float brightness = 1)
    {
        float blur=BackdropBlur(PlaybackTime);
        for (int i = 0; i < ChoiceCenters.Length; i++)
        {
            float visible = MarketEntrance ? 1 : ChoiceArrival(i);
            float progress = focus == i ? Mathf.Clamp01(focusAge / ChoiceDwellSeconds) : 0;
            float swell = phase==Phase.Gathering && i==mainIndex ? 1-Ease((PlaybackTime-phaseStarted)/.40f) : focus==i ? preview.Inflation(progress,PlaybackTime) : 0;
            float soft = (i == mainIndex || i == focus) ? 0 : blur;
            float shade = Mathf.Lerp(1, preview.Active!=null && preview.Active.Covers(MainBounds(i)) ? 0 : .012f, soft);
            if (focus >= 0 && focus != i && MainBounds(focus).Overlaps(MainBounds(i)))
                shade *= 1-.55f*Ease(focusAge/.7f);
            float echo = campAssociations.Signal(i), memory = campAssociations.Memory(i);
            if (focus >= 0) shade *= 1-.36f*campAssociations.Memory(focus)*(1-Mathf.Clamp01(echo+memory));
            float transmitted = (.76f*echo+.24f*memory)*(1-progress);
            float drift = .82f*(1-visible);
            Write(CampThoughts.Main[i].Words,MainPosition(i),mainEm[i],mainWidth,
                brightness * shade * visible * (.91f + .09f * progress), drift * visible,progress,transmitted,i,soft,swell);
        }
    }

    private void Write(string words, Vector2 at, int size, int maxWidth, float alpha, float motion, float reading = 0, float transmitted = 0, int phrase=-1, float blur=0, float swell=0)
    {
        Vector4 flight=default;
        if (phase==Phase.Gathering && phrase>=0)
        {
            if (phrase!=mainIndex) return;
            float age=PlaybackTime-phaseStarted;
            if (age>=ThoughtFringe.SparkLife) return;
            if(age>=0) flight=new Vector4(paperScale,phrase,2,age);
        }
        // A late phrase may still be arriving when an early selection ignites.
        if (flight.z==0 && MarketEntrance && phrase>=0)
        {
            float localAge=PlaybackTime-selectionStarted-BloomDelay(phrase);
            if (localAge<=0) return;
            if (localAge<BloomSeconds) flight=new Vector4(paperScale,phrase,3,localAge);
        }
        if (alpha <= .002f && motion <= .002f) return;
        if (flight.z==0 && blur>0) flight=new Vector4(0,0,4,blur);
        if (flight.z==0 && swell>0) flight=new Vector4(0,0,5,swell);
        CampDotType.Label art = dots.Get(words,size,maxWidth);
        if (phrase>=0 && phrase==mainIndex)
        {
            if (phase==Phase.Gathering) at=ThoughtFringe.Hub;
            if (preview.Active!=null)
            {
                float seconds=PlaybackTime-preview.Since;
                float travel=Ease((seconds-.22f)/.74f);
                at=Vector2.Lerp(at,ThoughtFringe.Hub,travel);
                if (travel<1) flight=new Vector4(paperScale,phrase,2,2*seconds*(1-travel));
                swell=Mathf.Lerp(swell,(ThoughtFringe.HubScale-1)/MainSwell,
                    travel*(1-Ease(preview.ReturnProgress(PlaybackTime))));
            }
        }
        Vector2 center = Vector2.Scale(at,Reference);
        Rect image = ThoughtFringe.Centered(center,art.Size*((1+MainSwell*swell)*(1-.78f*blur)));
        float settle = 1-.46f*Mathf.Clamp01(motion);
        float buoyancy = phase==Phase.Arrival ? Ease((PlaybackTime-phaseStarted-1.15f)/.85f) :
            phase==Phase.Gathering ? 1-Ease(GatheringAge(PlaybackTime)) : 1;
        if (art.PaintFloating(image,settle,alpha,reading,transmitted,buoyancy,flight)) return;
        motion=Mathf.Max(motion,blur*.62f);
        if (flight.z==2) alpha*=1-Ease(flight.w/.62f);
        if (flight.z==3)
        {
            // The texture fallback follows the same entrance clock as the grain mesh.
            alpha*=Ease((flight.w-.7f)/1.5f);
            motion=Mathf.Max(motion,1-Ease(flight.w/BloomSeconds));
        }
        GUI.color = new Color(1,1,1,alpha);
        if ((motion > .04f || reading > 0 || transmitted > .025f) && tailMaterial != null)
        {
            GUI.color = Color.white;
            ThoughtFringe.PaintInk(tailMaterial,image,art.Texture,
                new Vector4(1-.46f*Mathf.Clamp01(motion),PlaybackTime-began,words.Length*.73f,reading),alpha,transmitted);
        }
        else GUI.DrawTexture(image,art.Texture);
        if (motion < .018f) return;

        float time = PlaybackTime - began;
        int increment = Mathf.Max(7,art.Points.Count / 85);
        float spread = 4 + motion*69;
        for (int index = 0; index < art.Points.Count; index += increment)
        {
            Vector3 point = art.Points[index];
            float phaseOffset = index*2.39996f;
            float brightness = .37f + .63f*Mathf.Pow(.5f+.5f*Mathf.Sin(phaseOffset+time*3.2f),3);
            float x = center.x + point.x + spread*Mathf.Sin(time*.66f + phaseOffset);
            float y = center.y - point.y + spread*.34f*Mathf.Cos(time*.81f + phaseOffset*1.2f);
            float thickness = 1.1f + brightness*.85f;
            Fill(new Rect(x,y,thickness,thickness),new Color(1,1,1,brightness*Mathf.Clamp01(motion)*.71f));
        }
    }

    private static void Fill(Rect r, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(r,Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private static float Ease(float t) => Mathf.SmoothStep(0,1,Mathf.Clamp01(t));

    private void OnDisable()
    {
        preview.Clear();
        passingThoughts.Dispose();
        ArrivingMemories?.Dispose(); ArrivingMemories=null;
        arrivalLandscape?.Dispose();
        arrivalLandscape = null;
        campEntrance.Release();
        StopResult();
        if (fieldInk) Destroy(fieldInk);
        if (fieldMesh) Destroy(fieldMesh);
        if (fieldPage) Destroy(fieldPage);
        if (upperScene != null) Destroy(upperScene);
        if (tailMaterial != null) Destroy(tailMaterial);
        campWeave?.Dispose();
        ReleaseFormation();
        dots?.Dispose();
    }
}
}
