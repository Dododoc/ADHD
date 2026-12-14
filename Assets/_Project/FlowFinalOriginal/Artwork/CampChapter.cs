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
    internal float ChoiceDwellSeconds { get; set; } = ThoughtFringe.ReadSeconds;
    private const float DecisionSeconds = 60f;
    private const float InterruptAt = 14f;
    private const float GatherSeconds = ThoughtFringe.OverlapSeconds;
    // Each initial thought and each peripheral phrase gets its own ignition.
    private static readonly int PhraseCount = CampThoughts.Main.Length + CampThoughts.Ambient.Length + 1;
    private readonly float[] ignitionAt = new float[PhraseCount];
    private static readonly float PictureAt = ThoughtFringe.PictureAt(PhraseCount);
    private float paperScale;
    private readonly ThoughtFringe.Preview preview = new();
    private float GatheringAge(float now) => (now-phaseStarted)/(PictureAt+GatherSeconds);
    internal bool WaitForFullFlight { get; set; }
    internal ADHD.Flow.LowerScreen FilmScreen { private get; set; }
    private bool fallingToFilm;
    private bool HasWallFlight => WaitForFullFlight && colourFormation != null && colourFormation.UsesSpatialFlight;
    private float ShapeSeconds => HasWallFlight
        ? (FilmScreen ? ThoughtGrainFormation.FilmAt : ThoughtGrainFormation.WallFlightSeconds) : 6.35f;
    private static readonly Vector2 Reference = ThoughtFringe.CanvasSize;

    private readonly float[] thoughtTime = new float[CampThoughts.Main.Length];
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
    private static float BloomDelay(int phrase) => .20f + (phrase*5 % 14)*.42f;
    private float BackdropAge(float now) => Mathf.Max(0,now-selectionStarted-(MarketEntrance ? PuzzleHandoff : 0));
    internal int NavigationMain => mainIndex;
    internal int NavigationTail => selectedTail;
    internal bool NavigationResultReady => phase == Phase.Result;
    internal float ResultFormationAge => phase == Phase.Result || phase == Phase.Forming
        ? PlaybackTime - formationStarted : 0f;
    private float began, phaseStarted, selectionStarted, focusAge, formationStarted;
    private int mainIndex = -1, selectedTail = -1, focus = -1, interruption;
    private float focusSince, lastSeen;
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
            suppressMouseForGaze = value;
            preview.Clear();
            focus = -1;
            focusAge = 0f;
        }
    }
    private string personalThought;
    private Material upperScene, tailMaterial;
    private CampDotType dots;
    private CampFormation formation;
    private ThoughtGrainFormation colourFormation;
    private OpeningLandscape arrivalLandscape;
    private ThoughtWeave campWeave;
    // Match market styles for equivalent short and long phrases.
    private static readonly int[] MarketStyle = { 1, 0, 7, 3, 6, 4, 5 };
    private readonly int[] mainEm = new int[CampThoughts.Main.Length];
    private int mainWidth;
    // Existing film links for family, fire, smoke, webtoon, music, table and solitude.
    private static readonly int[] FilmTail = { 2, 1, 10, 8, 16, 14, 4 };
    private readonly Vector2[] mainHitSizes = new Vector2[CampThoughts.Main.Length];
    private UpperProjectionFlowField gazeFlow;
    private Shader formationShader;
    private VideoClip[] resultClips;
    private ThoughtResultProjection resultProjection;
    private Camera projectionCamera;
    private int upperDisplay;

    internal void Begin(string wish, int previousThought, VideoClip[] clips, Camera upperCamera,
        MarketLettering lettering, bool allowMouse, UpperProjectionFlowField sharedFlow, int spaceRoute, MindSpaceProfile profile = default, bool enterFromSorting = false)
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
        dots = new CampDotType(lettering,alphabet.ToString());
        float distanceToPaper=projectionCamera.WorldToViewportPoint(transform.position).z;
        paperScale=.5f*Reference.y*Mathf.Abs(projectionCamera.projectionMatrix.m11)/
            (projectionCamera.orthographic ? 1 : Mathf.Max(.1f,distanceToPaper));
        mainWidth = MarketLettering.ProjectedWidth(paperScale);
        for (int i = 0; i < driftTravel.Length; i++)
        {
            mainEm[i] = MarketLettering.ProjectedEm(MarketStyle[i],paperScale);
            Vector2 center = CampThoughts.MainPositions[i];
            Vector2 size = dots.Get(CampThoughts.Main[i].Words,mainEm[i],mainWidth).Size;
            mainHitSizes[i] = new Vector2(size.x/Reference.x+.024f,size.y/Reference.y+.023f);
            float roomX = Mathf.Min(center.x,1-center.x)-size.x/(2*Reference.x)-.025f;
            float roomY = Mathf.Min(center.y,1-center.y)-size.y/(2*Reference.y)-.025f;
            driftTravel[i] = new Vector2(Mathf.Clamp(roomX,0,.106f),Mathf.Clamp(roomY,0,.079f));
        }
        // Reserve at least one separating axis between neighbouring selectable labels.
        for (int i=0;i<driftTravel.Length;i++)
        for (int j=0;j<i;j++)
        {
            Vector2 delta=CampThoughts.MainPositions[i]-CampThoughts.MainPositions[j];
            Vector2 clearance=new Vector2(Mathf.Abs(delta.x),Mathf.Abs(delta.y))
                -(mainHitSizes[i]+mainHitSizes[j])*.5f;
            Vector2 span=driftTravel[i]+driftTravel[j];
            if (clearance.x>=span.x || clearance.y>=span.y) continue;
            int axis=clearance.x/Mathf.Max(.001f,span.x)>clearance.y/Mathf.Max(.001f,span.y) ? 0 : 1;
            float scale=Mathf.Clamp01(clearance[axis]/Mathf.Max(.001f,span[axis]));
            driftTravel[i][axis]*=scale;
            driftTravel[j][axis]*=scale;
        }
        BuildCampAssociations();
        campWeave = new ThoughtWeave(campAssociations,lettering,true);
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

    internal bool SkipToNextBeat(bool replayChoice = false, bool chooseNew = false)
    {
        float now = PlaybackTime;
        switch (phase)
        {
            case Phase.Looking:
                if (!replayChoice) return false;
                if (beatIndex + 1 >= beats.Count)
                {
                    if (!chooseNew) return false;
                    Commit(Mathf.Max(0,focus), now);
                    break;
                }
                var next = beats[beatIndex + 1];
                if (next.phase == Phase.Gathering) Commit(next.main, now);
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
        System.Array.Clear(thoughtTime, 0, thoughtTime.Length);
        RequireNewFocus();
        if (previous.phase == Phase.Arrival)
        {
            if (!enterFromSorting) arrivalLandscape = new OpeningLandscape(arrivalRoute,GetComponent<MarketThoughtChat>(),arrivalProfile);
            began = selectionStarted = now;
        }
        else
        {
            // Restored words are immediately readable, with a fresh dwell and decision interval.
            selectionStarted = now - (MarketEntrance ? Mathf.Max(DisperseSeconds, .20f+13*.42f+BloomSeconds) : DisperseSeconds);
        }
        ChangePhase(previous.phase, now, remember:false);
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
        cursor = MousePosition(mouse);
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
                if (phase==Phase.Looking && preview.Needs(focus,focusAge,now))
                    preview.Start(focus,MakeFringe(focus,now),now);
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
        if (upperScene != null)
        {
            float release = phase == Phase.Gathering ? Ease((now-phaseStarted)/PictureAt) :
                phase == Phase.Forming || phase == Phase.Result ? 1 : 0;
            float ink = phase == Phase.Arrival ? 0 : (1-release)*Ease(BackdropAge(now)/2f);
            upperScene.SetFloat("_WeaveInk",ink);
            if (ink > .001f)
            {
                campWeave.Render(now,gazeFlow,CampUV(cursor),inside,mainIndex,release,
                    null,0f);
                upperScene.SetTexture("_WeaveMap",campWeave.Surface);
            }
        }
        UpdateSceneMaterials(now);
    }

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
        if (!projectionCamera.pixelRect.Contains(position)) return new Vector2(-1,-1);
        Vector3 viewport = projectionCamera.ScreenToViewportPoint(position);
        return new Vector2(viewport.x, 1 - viewport.y);
    }

    private void UpdateChoice(float now, bool clicked)
    {
        float elapsed = now - selectionStarted;
        bool reading = focus >= 0;
#if UNITY_EDITOR
        if (!FlowRehearsal.Enabled)
#endif
        if (elapsed >= DecisionSeconds && !reading)
        {
            ChooseMostWatched(now);
            return;
        }
        if (!interrupted && elapsed >= InterruptAt && !reading)
        {
            interrupted = true;
            preview.Clear();
            RequireNewFocus();
            ChangePhase(Phase.Interrupted, now);
            return;
        }

        if (waitForMovement)
        {
#if UNITY_EDITOR
            // Wait for a new observation after a passing thought, not an artificial eye movement.
            if (FlowRehearsal.UsingEyes)
            {
                if(!FlowRehearsal.Current.FreshAfter(resumeCameraAfter))return;
            }
            else
#endif
            if (!clicked && Vector2.SqrMagnitude(cursor - previousFocus) < .0016f)
                return;
            waitForMovement = false;
        }
        int target = ThoughtAt(cursor);
#if UNITY_EDITOR
        if(FlowRehearsal.UsingEyes)
        {
            bool commit=FlowRehearsal.Current.ReadThought(target,preview,cursor,
                now,ChoiceDwellSeconds,out focus,out focusAge);
            if(commit && focus>=0)Commit(focus,now);
            return;
        }
#endif
        if (preview.PauseForReading(focus,target,cursor,now,lastSeen,ref focusSince))
        {
            focusAge = Mathf.Max(0,now-focusSince);
            return;
        }
        if (target < 0 && focus >= 0 && now-lastSeen < .18f) return;
        if (target != focus)
        {
            focus = target;
            focusSince = now;
            focusAge = 0;
        }
        if (target < 0) return;
        lastSeen = now;
        focusAge = Mathf.Max(0, now-focusSince);
        thoughtTime[target] += Mathf.Min(.10f, Time.unscaledDeltaTime);
        if (focusAge >= ChoiceDwellSeconds) Commit(target, now);
    }

    private ThoughtFringe MakeFringe(int target, float now)
    {
        int[] connections = CampThoughts.Main[target].Connections;
        var words = new string[connections.Length];
        for (int i = 0; i < words.Length; i++) words[i] = CampThoughts.TailWords(target, connections[i]);
        var nearby = new Rect[CampThoughts.Main.Length + CampThoughts.Ambient.Length + 1];
        nearby[0] = MainBounds(target);
        int item = 1;
        for (int i = 0; i < CampThoughts.Main.Length; i++)
        {
            if (i != target) nearby[item++] = MainBounds(i);
        }
        for (int i = 0; i < CampThoughts.Ambient.Length; i++)
            nearby[item++] = ThoughtFringe.Centered(AmbientPosition(i,now), new Vector2(.26f,.070f));
        nearby[item] = ThoughtFringe.Centered(new Vector2(.343f,.763f), new Vector2(.31f,.068f));
        return new ThoughtFringe(dots,words,MainPosition(target),nearby,tailMaterial,gazeFlow,ChoiceDwellSeconds);
    }

#if UNITY_EDITOR
    private double resumeCameraAfter;
#endif
    private void RequireNewFocus()
    {
#if UNITY_EDITOR
        resumeCameraAfter=Time.realtimeSinceStartupAsDouble;
#endif
        previousFocus = cursor;
        waitForMovement = true;
    }

    private Vector2 MainPosition(int i) => CampThoughts.MainPositions[i] + driftOffsets[i];

    private Rect MainBounds(int i) =>
        ThoughtFringe.Centered(MainPosition(i), mainHitSizes[i]);

    private int ThoughtAt(Vector2 pointer)
    {
        int nearest = -1;
        float best = float.PositiveInfinity;
        for (int i = 0; i < CampThoughts.Main.Length; i++)
        {
            bool readable=MarketEntrance ? PlaybackTime-selectionStarted>=BloomDelay(i)+2.85f : ChoiceArrival(i)>.55f;
            if (i == mainIndex || !readable || !MainBounds(i).Contains(pointer)) continue;
#if UNITY_EDITOR
            if (FlowRehearsal.UsingEyes)
            {
                if (i!=focus && preview.Active!=null && preview.Active.Covers(MainBounds(i))) continue;
                if (nearest>=0) return -1;
                nearest=i;
                continue;
            }
#endif
            if (i == focus) return i;
            if (preview.Active != null && preview.Active.Covers(MainBounds(i))) continue;
            float distance = (pointer-MainPosition(i)).sqrMagnitude;
            if (distance >= best) continue;
            best = distance;
            nearest = i;
        }
        return nearest;
    }

    private void ChooseMostWatched(float now)
    {
        int cluster = mainIndex >= 0 ? mainIndex : 1;
        for (int i = 0; i < thoughtTime.Length; i++)
            if (thoughtTime[i] > thoughtTime[cluster]) cluster = i;
        Commit(cluster, now);
    }

    private Vector2 PhrasePosition(int index, float now)
    {
        if (index<CampThoughts.Main.Length) return MainPosition(index);
        int side=index-CampThoughts.Main.Length;
        return side<CampThoughts.Ambient.Length ? AmbientPosition(side,now) : new Vector2(.343f,.763f);
    }

    private void PlanFireworks(int cluster, float now)
    {
        Vector2 origin=MainPosition(cluster);
        var rest=new List<int>(PhraseCount-1);
        for (int i=0;i<PhraseCount;i++) if (i!=cluster) rest.Add(i);
        float Cost(int i)
        {
            float distance=Vector2.Scale(PhrasePosition(i,now)-origin,Reference).magnitude;
            if (i>=CampThoughts.Main.Length) return distance;
            return distance/(1+1.45f*campAssociations.Affinity(cluster,i)+.9f*campAssociations.Signal(i));
        }
        rest.Sort((a,b)=>{int order=Cost(a).CompareTo(Cost(b)); return order==0 ? a.CompareTo(b) : order;});
        ignitionAt[cluster]=0;
        for (int rank=0;rank<rest.Count;rank++)
            ignitionAt[rest[rank]]=ThoughtFringe.Echo(rank);
    }

    private void Commit(int cluster, float now)
    {
        preview.Clear();
        PlanFireworks(cluster,now);
        mainIndex = cluster;
        selectedTail = FilmTail[cluster];
        CompanionMainSelected?.Invoke(cluster);
        CompanionCommitted?.Invoke(cluster, selectedTail);
        CampThoughts.Thought main = CampThoughts.Main[cluster];
        Vector2 source = MainPosition(cluster);
        ThoughtPlate? plate = main.Motif switch
        {
            CampThoughts.Image.Family => ThoughtPlate.Family, CampThoughts.Image.Fire => ThoughtPlate.Fire,
            CampThoughts.Image.Smoke => ThoughtPlate.Smoke, CampThoughts.Image.Phone => ThoughtPlate.Calendar,
            CampThoughts.Image.Music => ThoughtPlate.Music, CampThoughts.Image.Table => ThoughtPlate.Table,
            CampThoughts.Image.Solitude => ThoughtPlate.Solitude, _ => null
        };
        float aspect = projectionCamera.pixelRect.width / Mathf.Max(1, projectionCamera.pixelRect.height);
        Vector2[] glyph = ThoughtFringe.Embers(PhraseCount, i => CampUV(PhrasePosition(i,now)),
            i => ignitionAt[i], aspect, paperScale/Reference.y, PictureAt);
        ReleaseFormation();
        colourFormation = plate.HasValue ? ThoughtGrainFormation.Create(plate.Value, glyph, ADHD.Output.ExhibitionOutput.WallWidth) : null;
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
        float progress = (age - ThoughtGrainFormation.WallFlightSeconds)/ThoughtGrainFormation.DropSeconds;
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
        if (PlaybackTime >= formationStarted) formation?.Render(PlaybackTime - formationStarted, cursor);
        Matrix4x4 previousMatrix = GUI.matrix;
        Color previousColor = GUI.color;
        int previousDepth = GUI.depth;
        GUI.depth = -15;
        Rect viewport = projectionCamera.pixelRect;
        GUI.matrix = Matrix4x4.TRS(new Vector3(viewport.x, Screen.height - viewport.yMax, 0),
            Quaternion.identity, new Vector3(viewport.width / Reference.x, viewport.height / Reference.y, 1));
        Paint();
        GUI.matrix = previousMatrix;
        GUI.color = previousColor;
        GUI.depth = previousDepth;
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
                DrawAmbient(now);
                DrawChoices();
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
        float coverage = phase == Phase.Gathering ? ThoughtFringe.PictureOpacity(now-formationStarted) : 1;
        // Keep the white dust behind the first amber grains until they cover the page.
        if (upperScene != null && (colourFormation == null || coverage < 1))
        {
            upperScene.SetFloat("_SculptureInk",formation?.Surface != null ? coverage : 0);
            if (formation?.Surface != null) upperScene.SetTexture("_SculptureMap",formation.Surface);
            Matrix4x4 layout = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            Rect viewport = projectionCamera.pixelRect;
            Graphics.DrawTexture(new Rect(viewport.x, Screen.height - viewport.yMax, viewport.width, viewport.height), Texture2D.whiteTexture, upperScene);
            GUI.matrix = layout;
        }
        if (colourFormation != null && now>=formationStarted)
        {
            Rect viewport = projectionCamera.pixelRect;
            Vector2 uv = ThoughtGrainFormation.PageUV(CampUV(cursor), viewport.width / Mathf.Max(1,viewport.height));
            bool inside = cursor.x >= 0 && cursor.x <= 1 && cursor.y >= 0 && cursor.y <= 1;
            if (!fallingToFilm)
            {
                if (HasWallFlight && FilmScreen && now - formationStarted >= ThoughtGrainFormation.WallFlightSeconds)
                    return;
                colourFormation.SetSurface(false);
                colourFormation.Render(now - formationStarted, Time.unscaledDeltaTime, uv, inside);
            }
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
        else if (upperScene == null && formation?.Surface != null)
        {
            GUI.color = new Color(1,1,1,coverage);
            GUI.DrawTexture(full,formation.Surface,ScaleMode.StretchToFill,true);
            GUI.color = Color.white;
        }

        if (phase == Phase.Looking || phase == Phase.Interrupted || phase == Phase.Gathering)
        {
            float exit=phase==Phase.Gathering ? Ease(GatheringAge(now)) : 0;
            if (ShowChoiceWave) campEntrance.Paint(projectionCamera,DisperseSeconds+now-selectionStarted,exit,overThoughts:true);
        }

        switch (phase)
        {
            case Phase.Looking:
                DrawAmbient(now);
                DrawChoices();
                preview.Paint(now, ChoiceDwellSeconds-focusAge);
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
                dots.Get(CampThoughts.Ambient[i],33,468).Size/Reference);
        occupied[slot]=ThoughtFringe.Centered(new Vector2(.343f,.763f),
            dots.Get(personalThought,32,560).Size/Reference);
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
            Write(a.text, a.at, 33, 468, .74f * shown, (.58f * flicker + .5f * (1 - shown)) * shown);
        }
        if (question == null) return;
        float q = now - questionStart;
        float rise = Ease((q - .24f) / .47f);
        float scatter = Ease((q - .71f - QuestionHold) / QuestionScatter);
        if (scatter >= 1) { question = null; return; }
        Write(question, new(.50f, .470f), 56, 1300, rise * (1 - scatter),
            rise * (.50f + .60f * (1 - rise)) * (1 - scatter) + 1.4f * scatter * (1 - scatter * .6f));
    }

    private void DrawAmbient(float now, float brightness = 1)
    {
        float t = now - began;
        for (int i = 0; i < CampThoughts.Ambient.Length; i++)
        {
            float sway = Mathf.Sin(t * .49f + i * 2.26f);
            Vector2 place = AmbientPosition(i,now);
            float flicker = Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*.71f+i*2.1f)),11);
            float backing = AmbientVisibility(place, .27f)*brightness;
            float arrival = MarketEntrance ? 1 : Ease((now-selectionStarted-i*.42f)/1.20f);
            Write(CampThoughts.Ambient[i],place,33,468,(.74f + .12f*sway) * backing * arrival,.58f*flicker * backing * arrival,phrase:CampThoughts.Main.Length+i);
        }
        Vector2 personal = new(.343f,.763f);
        float visibility = AmbientVisibility(personal, .33f)*(MarketEntrance ? 1 : Ease((now-selectionStarted)/1.2f))*brightness;
        Write(personalThought,personal,32,560,.92f * visibility,
            .42f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*.64f)),10) * visibility,phrase:PhraseCount-1);
    }

    private float TailReturn => Ease(1f-(ChoiceDwellSeconds-focusAge)/ThoughtFringe.ReturnSeconds);

    private float AmbientVisibility(Vector2 position, float width)
    {
        var shown=preview.Active;
        if (shown == null) return 1;
        float back=shown.Covers(ThoughtFringe.Centered(position, new Vector2(width, .07f))) ? .035f : .51f;
        return Mathf.Lerp(back,1,TailReturn);
    }

    private Vector2 AmbientPosition(int i, float now) => CampThoughts.AmbientPositions[i] +
        Vector2.Scale(ThoughtFringe.AirDrift(i+7,now-began),new Vector2(.042f,.019f));

    private float ChoiceArrival(int i) => Ease((PlaybackTime-selectionStarted-
        .63f*((i*3)%7))/(1.27f+.19f*(i%4)));

    private void DrawChoices(float brightness = 1)
    {
        for (int i = 0; i < CampThoughts.MainPositions.Length; i++)
        {
            float visible = MarketEntrance ? 1 : ChoiceArrival(i);
            float progress = focus == i ? Mathf.Clamp01(focusAge / ChoiceDwellSeconds) : 0;
            float shade = 1;
            var shown=preview.Active;
            if (shown!=null && i!=mainIndex && i!=focus)
                shade=shown.Covers(MainBounds(i)) ? .035f : .60f;
            if (focus >= 0 && focus != i && MainBounds(focus).Overlaps(MainBounds(i)))
                shade *= 1-.55f*Ease(focusAge/.7f);
            float echo = campAssociations.Signal(i), memory = campAssociations.Memory(i);
            if (focus >= 0) shade *= 1-.36f*campAssociations.Memory(focus)*(1-Mathf.Clamp01(echo+memory));
            if (shown!=null) shade=Mathf.Lerp(shade,1,TailReturn);
            float transmitted = (.76f*echo+.24f*memory)*(1-progress);
            float drift = .82f*(1-visible);
            Write(CampThoughts.Main[i].Words,MainPosition(i),mainEm[i],mainWidth,
                brightness * shade * visible * (.91f + .09f * progress), drift * visible,progress,transmitted,i);
        }
    }

    private void Write(string words, Vector2 at, int size, int maxWidth, float alpha, float motion, float reading = 0, float transmitted = 0, int phrase=-1)
    {
        Vector4 flight=default;
        if (phase==Phase.Gathering && phrase>=0)
        {
            float age=PlaybackTime-phaseStarted-ignitionAt[phrase];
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
        CampDotType.Label art = dots.Get(words,size,maxWidth);
        Vector2 center = Vector2.Scale(at,Reference);
        Vector2 start = center - art.Size * .5f;
        float settle = 1-.46f*Mathf.Clamp01(motion);
        float buoyancy = phase==Phase.Arrival ? Ease((PlaybackTime-phaseStarted-1.15f)/.85f) :
            phase==Phase.Gathering ? 1-Ease(GatheringAge(PlaybackTime)) : 1;
        if (art.PaintFloating(new Rect(start,art.Size),settle,alpha,reading,transmitted,buoyancy,flight)) return;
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
            ThoughtFringe.PaintInk(tailMaterial,new Rect(start,art.Size),art.Texture,
                new Vector4(1-.46f*Mathf.Clamp01(motion),PlaybackTime-began,words.Length*.73f,reading),alpha,transmitted);
        }
        else GUI.DrawTexture(new Rect(start,art.Size),art.Texture);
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
        passingThoughts.Dispose();
        ArrivingMemories?.Dispose(); ArrivingMemories=null;
        arrivalLandscape?.Dispose();
        arrivalLandscape = null;
        campEntrance.Release();
        StopResult();
        if (upperScene != null) Destroy(upperScene);
        if (tailMaterial != null) Destroy(tailMaterial);
        campWeave?.Dispose();
        ReleaseFormation();
        dots?.Dispose();
    }
}
}
