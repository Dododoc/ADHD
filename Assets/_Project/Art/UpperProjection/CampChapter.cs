using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

[DisallowMultipleComponent]
internal sealed partial class CampChapter : MonoBehaviour
{
    private enum Phase { Arrival, Looking, Following, Interrupted, Gathering, Forming, Result }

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
    private const float GatherSeconds = 1.65f;
    private const float ShapeSeconds = 6.35f;
    private static readonly Vector2 Reference = ThoughtFringe.CanvasSize;

    private readonly float[] thoughtTime = new float[CampThoughts.Main.Length];
    private readonly Vector2[] driftOffsets = new Vector2[CampThoughts.Main.Length];
    private readonly Vector2[] driftTravel = new Vector2[CampThoughts.Main.Length];
    private readonly float[,] tailTime = new float[CampThoughts.Main.Length, CampThoughts.Tail.Length];
    private Phase phase;
    // Checkpoints describe what the visitor actually saw, including switched words and interruptions.
    private readonly List<(Phase phase, int main, int tail, bool interrupted)> beats = new();
    private int beatIndex = -1, arrivalRoute;
    private MindSpaceProfile arrivalProfile;
    private bool enterFromSorting;
    internal int NavigationMain => mainIndex;
    internal int NavigationTail => selectedTail;
    internal bool NavigationResultReady => phase == Phase.Result;
    private float began, phaseStarted, selectionStarted, focusAge, formationStarted;
    private int mainIndex = -1, selectedTail = -1, selectedRow = -1, focus = -1, interruption;
    private bool interrupted, waitForMovement;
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
            focus = -1;
            focusAge = 0f;
            fringe?.ResetFocus();
        }
    }
    private float tailsOpened, outgoingOpened;
    private string personalThought;
    private Material upperScene, tailMaterial;
    private CampDotType dots;
    private CampFormation formation;
    private ThoughtGrainFormation colourFormation;
    private OpeningLandscape arrivalLandscape;
    private ThoughtWeave campWeave;
    private static readonly int[] MainEm = {43,51,45,37,50,42,38};
    private readonly Vector2[] mainHitSizes = new Vector2[CampThoughts.Main.Length];
    private UpperProjectionFlowField gazeFlow;
    private ThoughtFringe fringe, outgoingFringe;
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
        for (int i = 0; i < driftTravel.Length; i++)
        {
            Vector2 center = CampThoughts.MainPositions[i];
            Vector2 size = dots.Get(CampThoughts.Main[i].Words,MainEm[i],432).Size;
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
        dots.Get(CampThoughts.Interruptions[interruption],72,1000);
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
            case Phase.Following:
                if (!replayChoice) return false;
                if (beatIndex + 1 >= beats.Count)
                {
                    if (!chooseNew) return false;
                    if (phase == Phase.Looking) OpenMain(Mathf.Max(0,focus), now);
                    else Commit(mainIndex, CampThoughts.Main[mainIndex].Connections[0], now);
                    break;
                }
                var next = beats[beatIndex + 1];
                if (next.phase == Phase.Following) OpenMain(next.main, now);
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
                phaseStarted = now - 2.202f;
                break;
            case Phase.Gathering:
                phaseStarted = now - GatherSeconds - .002f;
                formationStarted = phaseStarted;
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
        var previous = beats[--beatIndex];
        float now = PlaybackTime;
        if (phase == Phase.Result) StopResult();
        interrupted = previous.interrupted;

        // The formation is still live between these three beats. Seek its original timeline.
        if (previous.phase == Phase.Gathering || previous.phase == Phase.Forming)
        {
            formationStarted = previous.phase == Phase.Gathering ? now : now - GatherSeconds;
            ChangePhase(previous.phase, now, remember:false);
            return true;
        }

        ReleaseFormation();
        mainIndex = selectedTail = selectedRow = -1;
        fringe = outgoingFringe = null;
        System.Array.Clear(thoughtTime, 0, thoughtTime.Length);
        System.Array.Clear(tailTime, 0, tailTime.Length);
        RequireNewFocus();
        if (previous.phase == Phase.Arrival)
        {
            if (!enterFromSorting) arrivalLandscape = new OpeningLandscape(arrivalRoute,GetComponent<MarketThoughtChat>(),arrivalProfile);
            began = selectionStarted = now;
        }
        else
        {
            // Restored words are immediately readable, with a fresh dwell and decision interval.
            selectionStarted = now - DisperseSeconds;
            if (previous.phase == Phase.Following)
            {
                OpenMain(previous.main, now, remember:false);
                return true;
            }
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
        if (phase == Phase.Looking || phase == Phase.Following)
            MoveCampThoughts(now);
        switch (phase)
        {
            case Phase.Arrival:
                if (enterFromSorting)
                {
                    if (age >= CampThoughtPuzzle.ArrivalBlend + 1f) ChangePhase(Phase.Looking, now);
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
            case Phase.Following:
                UpdateChoice(now, mouse != null && mouse.leftButton.wasPressedThisFrame);
                break;
            case Phase.Interrupted:
                if (age >= 2.2f)
                {
                    fringe = outgoingFringe = null;
                    mainIndex = -1;
                    RequireNewFocus();
                    ChangePhase(Phase.Looking, now);
                }
                break;
            case Phase.Gathering:
                if (age >= GatherSeconds)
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
            float release = phase == Phase.Gathering ? Ease((now-phaseStarted)/GatherSeconds) :
                phase == Phase.Forming || phase == Phase.Result ? 1 : 0;
            float ink = phase == Phase.Arrival ? 0 : (1-release)*Ease((now-selectionStarted)/2f);
            upperScene.SetFloat("_WeaveInk",ink);
            if (ink > .001f)
            {
                campWeave.Render(now,gazeFlow,CampUV(cursor),inside,mainIndex,release,fringe,now-tailsOpened);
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
        bool reading = focus >= 0 || (fringe != null && fringe.FocusedRow >= 0);
        if (!RequireExplicitChoice && elapsed >= DecisionSeconds && !reading)
        {
            ChooseMostWatched(now);
            return;
        }
        if (!interrupted && elapsed >= InterruptAt && !reading && fringe == null)
        {
            interrupted = true;
            fringe?.ResetFocus();
            outgoingFringe = null;
            RequireNewFocus();
            ChangePhase(Phase.Interrupted, now);
            CompanionInterruption?.Invoke(interruption);   // 12/15 소리용
            return;
        }

        if (RequireExplicitChoice)
        {
            ReadCampChoice(now);
            return;
        }
        if (waitForMovement)
        {
            if (!clicked && Vector2.SqrMagnitude(cursor - previousFocus) < .0016f)
                return;
            waitForMovement = false;
        }
        float dt = Mathf.Min(.10f, Time.unscaledDeltaTime);
        if (fringe != null)
        {
            int row = fringe.Track(cursor, now - tailsOpened, dt);
            if (row >= 0)
            {
                int tail = CampThoughts.Main[mainIndex].Connections[row];
                thoughtTime[mainIndex] += dt;
                tailTime[mainIndex, tail] += dt;
                focus = -1;
                focusAge = 0;
                if (fringe.Confirmed) Commit(mainIndex, tail, now);
                return;
            }
        }

        int target = ThoughtAt(cursor);
        if (target == mainIndex) target = -1;
        if (target != focus)
        {
            focus = target;
            focusAge = 0;
        }
        if (target < 0) return;

        focusAge += dt;
        thoughtTime[target] += dt;
        if (now - phaseStarted < .30f) return;
        if (focusAge < ChoiceDwellSeconds) return;

        OpenMain(target, now);
    }

    private void OpenMain(int target, float now, bool remember = true)
    {
        mainIndex = target;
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
        outgoingFringe = fringe;
        outgoingOpened = tailsOpened;
        tailsOpened = now;
        Vector2 center = MainPosition(target);
        var source = dots.Get(CampThoughts.Main[target].Words,MainEm[target],432).Points;
        var strokes = new System.Collections.Generic.List<Vector2>(source.Count);
        foreach (Vector3 dot in source)
            strokes.Add(center + new Vector2(dot.x/Reference.x,-dot.y/Reference.y));
        fringe = new ThoughtFringe(dots, words, center, nearby, tailMaterial, strokes, gazeFlow, keepNearbyClear:true, readSeconds:ChoiceDwellSeconds);
        RequireNewFocus();
        ChangePhase(Phase.Following, now, remember);
        if (!remember) return;
        gazeFlow?.Pulse(CampUV(center),-.56f);
        CompanionMainSelected?.Invoke(target);
    }

    private void RequireNewFocus()
    {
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
            if (i == mainIndex || ChoiceArrival(i) <= .55f || !MainBounds(i).Contains(pointer)) continue;
            if (i == focus) return i;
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
        int[] choices = CampThoughts.Main[cluster].Connections;
        int tail = choices[0];
        for (int i = 1; i < choices.Length; i++)
            if (tailTime[cluster, choices[i]] > tailTime[cluster, tail]) tail = choices[i];
        Commit(cluster, tail, now);
    }

    private void Commit(int cluster, int tail, float now)
    {
        selectedRow = mainIndex == cluster && fringe != null
            ? System.Array.IndexOf(CampThoughts.Main[cluster].Connections, tail) : -1;
        if (selectedRow < 0) fringe = null;
        mainIndex = cluster;
        selectedTail = tail;
        CompanionCommitted?.Invoke(cluster, tail);
        CampThoughts.Thought main = CampThoughts.Main[cluster];
        Vector2 source = selectedRow < 0 ? MainPosition(cluster) : fringe.CenterAt(selectedRow);
        var label = selectedRow < 0 ? dots.Get(main.Words, MainEm[cluster], 432) : fringe.LabelAt(selectedRow);
        float scale = selectedRow < 0 ? 1f : fringe.LabelScale;
        ThoughtPlate? plate = main.Motif switch
        {
            CampThoughts.Image.Family => ThoughtPlate.Family, CampThoughts.Image.Fire => ThoughtPlate.Fire,
            CampThoughts.Image.Smoke => ThoughtPlate.Smoke, CampThoughts.Image.Phone => ThoughtPlate.Calendar,
            CampThoughts.Image.Music => ThoughtPlate.Music, CampThoughts.Image.Table => ThoughtPlate.Table,
            CampThoughts.Image.Solitude => ThoughtPlate.Solitude, _ => null
        };
        float aspect = projectionCamera.pixelRect.width / Mathf.Max(1, projectionCamera.pixelRect.height);
        var glyph = new Vector2[Mathf.Min(1024, label.Points.Count)];
        for (int i = 0; i < glyph.Length; i++)
        {
            Vector3 p = label.Points[i * label.Points.Count / glyph.Length];
            Vector2 uv = CampUV(source) + new Vector2(p.x / Reference.x, p.y / Reference.y) * scale;
            glyph[i] = ThoughtGrainFormation.PageUV(uv, aspect);
        }
        ReleaseFormation();
        colourFormation = plate.HasValue ? ThoughtGrainFormation.Create(plate.Value, glyph) : null;
        if (colourFormation == null)
        {
            int neighbour = campAssociations.Neighbour(cluster);
            if (neighbour < 0) neighbour = cluster;
            var echo = dots.Get(CampThoughts.Main[neighbour].Words, MainEm[neighbour], 432);
            formation = new CampFormation(formationShader, main.Motif, cluster,
                source, label.Points, selectedRow < 0 ? 1f : fringe.LabelScale,
                MainPosition(neighbour), echo.Points, gazeFlow);
        }
        gazeFlow?.Pulse(CampUV(source),.76f);
        formationStarted = now;
        ChangePhase(Phase.Gathering, now);
    }

    private void ChangePhase(Phase next, float now, bool remember = true)
    {
        visitorChoice.Reset();
        phase = next;
        phaseStarted = now;
        focus = -1;
        focusAge = 0;
        if (remember) RememberBeat();
    }

    private void ReleaseFormation()
    {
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
        float shock = phase == Phase.Interrupted ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(age / 2.2f)) : 0;
        float wave = phase == Phase.Forming ? 1 - Mathf.Abs(.5f - Ease((now - formationStarted - 1f) / 5.4f)) * 2 : 0;
        if (upperScene != null)
            SetMaterial(upperScene,Mathf.Max(0,now-selectionStarted),power,shock,wave);
    }

    private void SetMaterial(Material material, float time, float power, float shock, float wave)
    {
        BindCampStreams(material);
        material.SetVector("_CampScene",new Vector4(time,power,shock,wave));
        if (mainIndex>=0)
            material.SetVector("_SculptureState",new Vector4(PlaybackTime-formationStarted,
                (int)CampThoughts.Main[mainIndex].Motif,0,0));
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        formation?.Render(PlaybackTime - formationStarted, cursor);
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
        PaintVisitorChoice();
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
                DrawChoices(age,false);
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
        float coverage = phase == Phase.Gathering ? Ease(age/GatherSeconds) : 1;
        if (colourFormation != null)
        {
            Rect viewport = projectionCamera.pixelRect;
            Vector2 uv = ThoughtGrainFormation.PageUV(CampUV(cursor), viewport.width / Mathf.Max(1,viewport.height));
            bool inside = cursor.x >= 0 && cursor.x <= 1 && cursor.y >= 0 && cursor.y <= 1;
            colourFormation.Render(now - formationStarted, Time.unscaledDeltaTime, uv, inside);
            Rect area = new(viewport.x, Screen.height - viewport.yMax, viewport.width, viewport.height);
            Matrix4x4 layout = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            GUI.color = new Color(1,1,1,coverage);
            GUI.DrawTexture(area, colourFormation.Surface, ScaleMode.ScaleToFit, true);
            GUI.color = Color.white;
            GUI.matrix = layout;
        }
        else if (upperScene != null)
        {
            upperScene.SetFloat("_SculptureInk",formation?.Surface != null ? coverage : 0);
            if (formation?.Surface != null) upperScene.SetTexture("_SculptureMap",formation.Surface);
            Matrix4x4 layout = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            Rect viewport = projectionCamera.pixelRect;
            Graphics.DrawTexture(new Rect(viewport.x, Screen.height - viewport.yMax, viewport.width, viewport.height), Texture2D.whiteTexture, upperScene);
            GUI.matrix = layout;
        }
        else if (formation?.Surface != null)
        {
            GUI.color = new Color(1,1,1,coverage);
            GUI.DrawTexture(full,formation.Surface,ScaleMode.StretchToFill,true);
            GUI.color = Color.white;
        }

        if (phase == Phase.Looking || phase == Phase.Following || phase == Phase.Interrupted || phase == Phase.Gathering)
        {
            float exit=phase==Phase.Gathering ? Ease(age/GatherSeconds) : 0;
            if (ShowChoiceWave) campEntrance.Paint(projectionCamera,DisperseSeconds+now-selectionStarted,exit,overThoughts:true);
        }

        switch (phase)
        {
            case Phase.Looking:
                DrawAmbient(now);
                DrawChoices(age, false);
                break;
            case Phase.Following:
                DrawAmbient(now);
                DrawChoices(age, true);
                outgoingFringe?.Paint(now - outgoingOpened, 1 - Ease(age / 1.48f));
                fringe?.Paint(now - tailsOpened);
                break;
            case Phase.Interrupted:
                float hush = 1 - Ease(age / .52f);
                DrawChoices(age, true, hush);
                fringe?.Paint(now - tailsOpened, hush);
                float burst = Ease((age - .24f) / .47f) * (1 - Ease((age - 1.39f) / .81f));
                Write(CampThoughts.Interruptions[interruption],new(.50f,.470f),72,1000,burst,
                    burst * (.50f + .60f * (1-burst)));
                break;
            case Phase.Gathering:
                float p = Ease(age / GatherSeconds);
                DrawChoices(age, true, 1 - p);
                fringe?.Paint(now - tailsOpened, 1 - p, selectedRow, 1 - p);
                break;
        }
        PaintAsides(now);
    }

    // 12/15: 짧은 생각 (주변 글 방식 33/468 · α.74 · 깜빡임)과 마지막 일기 질문 (끼어들기 점 글씨 72 → 5초 머묾 → 흩어짐)
    internal event System.Action<int> CompanionInterruption;
    private MarketLettering campLettering;
    private readonly List<(string text, Vector2 at, float start, float seconds)> asides = new();
    private string question;
    private float questionStart;
    private const float QuestionHold = 5f, QuestionScatter = 1.6f;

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
        Write(question, new(.50f, .470f), 72, 1000, rise * (1 - scatter),
            rise * (.50f + .60f * (1 - rise)) * (1 - scatter) + 1.4f * scatter * (1 - scatter * .6f));
    }

    private void DrawAmbient(float now)
    {
        float t = now - began;
        for (int i = 0; i < CampThoughts.Ambient.Length; i++)
        {
            float sway = Mathf.Sin(t * .49f + i * 2.26f);
            Vector2 place = AmbientPosition(i,now);
            float flicker = Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*.71f+i*2.1f)),11);
            float backing = AmbientVisibility(place, .27f);
            float arrival = Ease((now-selectionStarted-i*.42f)/1.20f);
            Write(CampThoughts.Ambient[i],place,33,468,(.74f + .12f*sway) * backing * arrival,.58f*flicker * backing * arrival);
        }
        Vector2 personal = new(.343f,.763f);
        float visibility = AmbientVisibility(personal, .33f)*Ease((now-selectionStarted)/1.2f);
        Write(personalThought,personal,32,560,.92f * visibility,
            .42f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*.64f)),10) * visibility);
    }

    private float AmbientVisibility(Vector2 position, float width)
    {
        if (fringe == null) return 1;
        return fringe.Covers(ThoughtFringe.Centered(position, new Vector2(width, .07f))) ? .035f : .51f;
    }

    private Vector2 AmbientPosition(int i, float now) => CampThoughts.AmbientPositions[i] +
        Vector2.Scale(ThoughtFringe.AirDrift(i+7,now-began),new Vector2(.042f,.019f));

    private float ChoiceArrival(int i) => Ease((PlaybackTime-selectionStarted-
        .63f*((i*3)%7))/(1.27f+.19f*(i%4)));

    private void DrawChoices(float age, bool following, float fade = 1)
    {
        for (int i = 0; i < CampThoughts.MainPositions.Length; i++)
        {
            float visible = ChoiceArrival(i);
            float delay = .59f*Mathf.Repeat(i*.618f,1);
            float exit = Ease((1-fade-delay)/(1-delay));
            float progress = focus == i ? Mathf.Clamp01(focusAge / ChoiceDwellSeconds) : 0;
            float shade = 1;
            if (following && i != mainIndex)
                shade = fringe != null && fringe.Covers(MainBounds(i)) ? .035f : .56f;
            if (focus >= 0 && focus != i && MainBounds(focus).Overlaps(MainBounds(i)))
                shade *= 1-.55f*Ease(focusAge/.7f);
            float unravel = following && i == mainIndex && fringe != null
                ? Ease((PlaybackTime-tailsOpened)/2.1f) : 0;
            float echo = campAssociations.Signal(i), memory = campAssociations.Memory(i);
            if (focus >= 0) shade *= 1-.36f*campAssociations.Memory(focus)*(1-Mathf.Clamp01(echo+memory));
            float transmitted = (.76f*echo+.24f*memory)*(1-progress);
            float drift = .82f*(1-visible) + .88f*unravel;
            if (following && i == mainIndex && fringe != null)
                shade *= 1 - .87f*unravel;
            Write(CampThoughts.Main[i].Words,MainPosition(i),MainEm[i],432,
                (1-exit) * shade * visible * (.91f + .09f * progress), (drift + .80f*exit) * visible * (1-exit),progress,transmitted);
            if (progress > 0) ThoughtFringe.PaintReading(MainBounds(i),progress);
        }
    }

    private void Write(string words, Vector2 at, int size, int maxWidth, float alpha, float motion, float reading = 0, float transmitted = 0)
    {
        if (alpha <= .002f && motion <= .002f) return;
        CampDotType.Label art = dots.Get(words,size,maxWidth);
        Vector2 center = Vector2.Scale(at,Reference);
        Vector2 start = center - art.Size * .5f;
        float settle = 1-.46f*Mathf.Clamp01(motion);
        float buoyancy = phase==Phase.Arrival ? Ease((PlaybackTime-phaseStarted-1.15f)/.85f) :
            phase==Phase.Gathering ? 1-Ease((PlaybackTime-phaseStarted)/GatherSeconds) : 1;
        if (art.PaintFloating(new Rect(start,art.Size),settle,alpha,reading,transmitted,buoyancy)) return;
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
        choiceOverlay.Grains.Dispose();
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
