// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Video;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed partial class UpperProjectionParticles : MonoBehaviour
{
    [SerializeField, Tooltip("캠핑장 하단 결과 영상 C1~C6 순서")]
    private VideoClip[] campResultClips;
    [SerializeField, Tooltip("마트 하단 결과 영상. 생각별로 첫 번째로 지정된 영상을 사용합니다.")]
    private MarketResultRoute[] marketResultClips;
    [System.Serializable]
    private sealed class MarketResultRoute
    {
        [SerializeField] internal VideoClip[] clips;
    }
    private CampChapter campChapter;
    private CampChapter.VisitHistory savedCampHistory;
    private ThoughtResultProjection marketResult;

    [SerializeField] private Texture2D textMask;
    [SerializeField] private Texture2D relatedThoughts;
    [SerializeField] private Texture2D thoughtObjects;
    [SerializeField] private Texture2D runeAtlas;
    [SerializeField] private Camera projectionCamera;
    [SerializeField] private Material particleMaterial;
    [SerializeField] private bool useMouse = true;
    [SerializeField, Min(0.1f)] private float inkSeconds = 7.2f;
    [Tooltip("Standalone artwork only. FlowFinal uses the shared main thought dwell.")]
    [SerializeField, Min(0.1f)] private float dwellSeconds = .85f;
    [SerializeField, Min(0.01f)] private float dwellRadius = 0.13f;
    [SerializeField, Min(0.1f)] private float relatedSeconds = 2.8f;
    [SerializeField, Min(0.1f)] private float formationSeconds = 6.0f;
    [SerializeField, Min(0.1f)] private float displaySeconds = 3.4f;

    private const int DotCount = 72000;
    private const int OpeningDustPoints = 88000;
    private const int MaxSurfacePoints = 132000;
    private const float GlyphPixelSize = 8.4f / 1280f;
    private const float PaperHalfExtent = 80f;
    private const int BranchCount = 8;
    private const int BeerWord = 13;
    // Only semantic links for the background weave. The personalised 14th
    // phrase has its own story; the five common captions never trigger one.
    private static readonly int[] PeripheralBranches = { 5, 1, 7, 1, 2, 2 };
    private static int BranchForWord(int word) => word < BranchCount ? word : PeripheralBranches[word-BranchCount];
    internal static bool IsMarketChoice(int word) => (uint)word < BranchCount || word == 13;

    private static readonly int MaskProperty = Shader.PropertyToID("_ThoughtMask");
    private static readonly int MaskSizeProperty = Shader.PropertyToID("_MaskSize");
    private static readonly int InkProperty = Shader.PropertyToID("_InkProgress");
    private static readonly int ProgressProperty = Shader.PropertyToID("_MorphProgress");
    private static readonly int GlyphOpacityProperty = Shader.PropertyToID("_GlyphOpacity");
    private static readonly int RuneProperty = Shader.PropertyToID("_RuneAtlas");
    private static readonly int ColorProperty = Shader.PropertyToID("_ThoughtColor");
    private static readonly int RevealProperty = Shader.PropertyToID("_Reveal");
    private static readonly Vector4 MainColor = Vector4.one;
    private static readonly Vector4 RelatedColor = Vector4.one;
    private static readonly Vector2[] Corners = { new(-1, -1), new(1, -1), new(1, 1), new(-1, 1) };
    private static readonly RectInt[] Regions = { new(163,850,354,153), new(990,955,290,114), new(725,662,270,170), new(1520,760,260,123), new(183,441,245,122), new(1170,439,240,115), new(552,166,387,131), new(1471,138,378,154) };
    private enum Stage { Main, InkSpreading, Bursting, Forming, HoldingObject, CampPuzzle, FallingToFilm, BranchFilm, RestoringMain }
    private Stage stage;
    private MarketLettering lettering;
    private readonly ThoughtFringe.Preview marketPreview = new();
    private CampDotType marketType;
    private Material marketTailInk;
    private int marketEvent = -1;
    private const float MarketWashAt = 6.72f;
    private const int MarketStarCount = 1000;
    private const int MarketDistantStarCount = 5200;
    private const int MarketFormationStarCount = MarketStarCount + MarketDistantStarCount;
    private int burstPhrases = BranchCount+6;
    private float MarketPictureAt => ThoughtFringe.PictureAt(burstPhrases);
    private float MarketBurstSeconds => WordGatheringEnabled ? MarketPictureAt + ThoughtFringe.OverlapSeconds : 3.65f;
    private float FormSeconds => (formationSeconds + 2.2f) /
        (WordGatheringEnabled ? ThoughtTiming.FlightRate : 1f);
    private float SculptureHold => WordGatheringEnabled
        ? (picture is ProjectedGrainPicture grains && grains.UsesSpatialFlight
            ? Mathf.Max(0f, ThoughtTiming.FlightSeconds - FormSeconds) : 4.8f / ThoughtTiming.FlightRate)
        : Mathf.Max(15f, 4f * displaySeconds);
    private const float DescentSeconds = ThoughtTiming.DropSeconds;
    private float descentStarted;
    internal ADHD.Flow.LowerScreen FilmScreen { private get; set; }
    private MarketWordGathering branchFilm;
    private float filmClosingAt = -1f;
    private Vector2 starTarget, starBurstCenter;
    private float starCharge, starBurstStart = -1f;
    private int starGazeGroup = -1;
    private readonly Vector4[] wordBursts = new Vector4[BranchCount + 6];
    private CampThoughtPuzzle campPuzzle;
    private Vector2 cursorPosition, cursorVelocity;
    private bool cursorWasInside, suppressMouseForGaze;
    private float cursorVisibility;
    private float WashSeconds => Mathf.Max(5.8f,relatedSeconds);
    private Mesh mainMesh;
    private Mesh openingDustMesh;
    private const int CatPhotoBranch = 6;
    private const int RamenBranch = 4;
    private ProjectedMarketPicture picture;
    private Mesh branchMesh;
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private MaterialPropertyBlock properties;
    private Color32[] objectPixels;
    private int mainPointCount;
    private List<Vector3>[] mainGlyphs = new List<Vector3>[BranchCount];
    private readonly List<Vector3>[] peripheralGlyphs = new List<Vector3>[6];
    private readonly Bounds[] wordBounds = new Bounds[BranchCount];
    private readonly Bounds[] backgroundBounds = new Bounds[6];
    private readonly Vector4[] thoughtOffsets = new Vector4[BranchCount + 6];
    private readonly Vector2[] thoughtTravel = new Vector2[BranchCount + 6];
    private Vector2 externalViewport;
    private bool externalValid;
    private float dwellLastSeen;
    private float playbackOffset;
    private float calibrationPauseAt = -1f;
    private float PlaybackNow => (calibrationPauseAt >= 0f ? calibrationPauseAt : Time.unscaledTime) + playbackOffset;

    internal void SetCalibrationPaused(bool paused)
    {
        if (paused) CancelMarketAssist();
        if (paused && calibrationPauseAt < 0f) calibrationPauseAt = Time.unscaledTime;
        else if (!paused && calibrationPauseAt >= 0f)
        {
            playbackOffset -= Time.unscaledTime - calibrationPauseAt;
            calibrationPauseAt = -1f;
        }
        if (campChapter != null) campChapter.SetCalibrationPaused(paused);
    }
    private float inkStart = -1f;
    private float stageStart;
    private float dwellStart = -1f;
    // Last wall phrase settles at 9.26s. Leave the field readable until
    // the same 14s mark as the camp chapter, then wait for a gap in reading.
    private const float MarketInterruptAt = 14f;
    private const float MarketQuietSeconds = .7f;
    private float marketEventAge = -MarketInterruptAt;
    private readonly PassingThoughts passingThoughts = new();
    private int savedMarketWord = -1;
    private float releaseWorldAge;
    private int dwellWord = -1;
    private int lastWord = -1;


    internal void SetMouseSuppressedForGaze(bool suppress)
    {
        if (suppressMouseForGaze == suppress) return;
        CancelMarketAssist();
        suppressMouseForGaze = suppress;
        if (marketPreview.Active!=null) marketPreview.ResetTail();
        else { dwellWord=-1; dwellStart=-1f; }
        openingOption = -1;
        openingHold = 0f;
        cursorWasInside = false;
        lowerBeforeChoice.BreakFixation();
        lowerAfterChoice.BreakFixation();
        if (campChapter != null) campChapter.SuppressMouseForGaze = suppress;
    }

    public void SetExternalPointer(Vector2 lowerViewport, bool valid)
    {
        externalViewport = lowerViewport;
        externalValid = valid;
        if (campChapter != null) campChapter.SetExternalPointer(lowerViewport, valid);
    }

    public void Configure(Texture2D mask, Texture2D related, Texture2D objects,
        Texture2D runes, Camera cameraForProjection, Material material)
    {
        ReleaseMeshes();
        textMask = mask;
        relatedThoughts = related;
        thoughtObjects = objects;
        runeAtlas = runes;
        projectionCamera = cameraForProjection;
        particleMaterial = material;
        ResetSequence();
        Build();
    }

    private void OnEnable()
    {
        if (Application.isPlaying && lettering == null)
        {
            lettering = new MarketLettering(GetComponent<MarketThoughtChat>());
            CacheChoiceLetters();
        }
        ResetSequence();
        Build();
    }

    private void OnDisable()
    {
        passingThoughts.Dispose();
        campPuzzle?.Dispose();
        campPuzzle = null;
        if (campChapter != null)
        {
            campChapter.enabled = false;
            Destroy(campChapter);
            campChapter = null;
            meshRenderer.enabled = true;
        }

        if (marketResult != null) Destroy(marketResult.gameObject);
        marketResult = null;
        marketPreview.Clear();
        marketType?.Dispose();
        marketType = null;
        if (marketTailInk) Destroy(marketTailInk);
        marketTailInk = null;
        CloseWordGathering();
        CloseBranchFilm();
        lettering?.Dispose();
        lettering = null;
        marketEntrance.Release();
        gazeFlow.Dispose();
        ReleaseMeshes();

    }

    private void ResetSequence()
    {
        rehearsalBurst=default;
        marketPreview.Clear(); pendingTailWord=-1;
        stage = Stage.Main;
        playbackOffset = 0;
        inkStart = -1f;
        openingHold = 0f;
        openingRoute = -1;
        openingSurvey = new MindSpaceSurvey();
        openingOption = blockedOpeningOption = -1;
        nextOpeningPageAt = -1;
        openingActivatedAt = -1f;
        lowerStarted=false; lowerComplete=false; fieldReleaseAt=-1; focusSince=-1;
        openingWaiting = false;
        dwellStart = -1f;
        dwellWord = -1;
        lastWord = savedMarketWord = -1;
        SelectedMarketTail = null;
        savedCampHistory = null;
        releaseWorldAge = 0;
        starCharge = 0;
        starBurstStart = -1f;
        starGazeGroup = -1;
        cursorWasInside = false;
        pointerWake.Clear();
        cursorVisibility = 0f;
        cursorVelocity = Vector2.zero;
        ResetPassingThought();
        phoneCueStart = -1f;
    }

    private OpeningLandscape openingLandscape;
    private ThoughtWeave marketWeave;
    // Both chapters borrow this view. It belongs to this visit, not to a
    // static cache or the lower player. A rewind to the film retains it.
    private BranchLandscape selectedScenery;
    internal BranchLandscape VisitorLandscape => WordGatheringEnabled ? selectedScenery : null;
    // Keep the projector and all the other upper-only beats on their own
    // viewport. A pending photo is a movie even though the phase is mart/choose.
    internal bool WallChoice => campChapter ? campChapter.isActiveAndEnabled && campChapter.WallChoice :
        VisitorLandscape!=null && VisitorLandscape.Aperture.Available &&
        wordGathering==null && !openingDustMesh && CompanionMarketChoiceReady &&
        pendingTailWord<0 && FilmScreen && FilmScreen.IsHolding;
    // Keep the final bursts on the same wall during their overlap with the
    // picture. WallPage routes the pointer, WallChoice gates selection.
    bool WallMarketPage => WallChoice || (stage==Stage.Bursting && VisitorLandscape?.Aperture.Available==true);
    bool WallMarketFlight => VisitorLandscape?.Aperture.Available==true &&
        (stage is Stage.Bursting or Stage.Forming or Stage.HoldingObject or Stage.FallingToFilm) &&
        picture is MarketPicture image && image.Layer;
    internal bool WallPage => campChapter
        ? campChapter.isActiveAndEnabled && (campChapter.WallPage || campChapter.WallFlight)
        : WallMarketPage || WallMarketFlight;
    private void ClearScenery()
    {
        selectedScenery?.Dispose();
        selectedScenery=null;
        if (marketWeave!=null) marketWeave.Scenery=null;
    }

    private void FinishLandscape(bool intoFilm=false)
    {
        if (openingLandscape==null) return;
        ClearScenery();
        if (openingSurvey.Completed && marketWeave!=null)
        {
            selectedScenery=openingLandscape.TakeScenery();
            marketWeave.Scenery=selectedScenery;
            if(intoFilm && selectedScenery!=null)
            {
                selectedScenery.Aperture.Begin(openingLandscape.Texture,FilmScreen);
                selectedScenery.SetOpening(1);
                selectedScenery.Hold();
            }
        }
        openingLandscape.Dispose();
        openingLandscape=null;
    }
    private void ReleaseMeshes()
    {
        CloseWordGathering();
        CloseBranchFilm();
        ClosePicture();
        openingLandscape?.Dispose();
        openingLandscape = null;
        ClearScenery();
        marketWeave?.Dispose();
        marketWeave = null;
        if (meshFilter != null)
            meshFilter.sharedMesh = null;
        ReleaseMesh(mainMesh);
        ReleaseMesh(openingDustMesh);
        ReleaseMesh(branchMesh);
        mainMesh = null;
        openingDustMesh = null;
        branchMesh = null;
    }

    private static void ReleaseMesh(Mesh mesh)
    {
        if (mesh == null)
            return;
        if (Application.isPlaying)
            Destroy(mesh);
        else
            DestroyImmediate(mesh);
    }

    private static bool IsReadable(Texture2D texture) => texture != null && texture.isReadable;

    private void Build()
    {
        if (mainMesh != null || !IsReadable(textMask) || !IsReadable(relatedThoughts) ||
            !IsReadable(thoughtObjects) || runeAtlas == null || particleMaterial == null)
            return;

        int width = textMask.width;
        int height = textMask.height;
        Color32[] mainPixels = textMask.GetPixels32();
        objectPixels = thoughtObjects.GetPixels32();
        var allGlyphs = new List<Vector3>();
        for (int i = 0; i < BranchCount; i++)
        {
            var region = Regions[i];
            List<Vector3> glyphs = ReadGlyphs(mainPixels, width, region,
                new Vector2(width / 2f, height / 2f), GlyphPixelSize, i + 12, 3);
            if (glyphs.Count == 0)
                return;
            if (lettering != null) glyphs = lettering.MainWord(i);
            if (glyphs == null || glyphs.Count == 0) return;   // 12/17: 글꼴 그림판이 아직 비어 있으면 에러 없이 다음에 다시 (Update에서 0.5초마다)
            var bounds = new Bounds(glyphs[0], Vector3.zero);
            foreach (Vector3 point in glyphs)
                bounds.Encapsulate(point);
            bounds.Expand(new Vector3(0.34f, 0.29f, 0.25f));
            wordBounds[i] = bounds;
            mainGlyphs[i] = glyphs;
            foreach (Vector3 point in glyphs)
                allGlyphs.Add(new Vector3(point.x, point.y, i + 1));
        }
        if (lettering != null)
        {
            int backgroundStart = allGlyphs.Count;
            lettering.AddBackground(allGlyphs);
            var hasPoint = new bool[backgroundBounds.Length];
            for (int i = 0; i < peripheralGlyphs.Length; i++) peripheralGlyphs[i] = new List<Vector3>();
            for (int i = backgroundStart; i < allGlyphs.Count; i++)
            {
                Vector3 point = allGlyphs[i];
                int index = (int)point.z - (BranchCount + 1);
                if ((uint)index >= backgroundBounds.Length) continue;
                point.z = 0;
                peripheralGlyphs[index].Add(point);
                if (hasPoint[index]) backgroundBounds[index].Encapsulate(point);
                else
                {
                    backgroundBounds[index] = new Bounds(point, Vector3.zero);
                    hasPoint[index] = true;
                }
            }
        }
        else AddAmbientGlyphs(allGlyphs, mainPixels, width, height);
        if (projectionCamera != null)
        {
            Vector2 viewportOrigin = ThoughtViewport(Vector3.zero);
            float unitX = Mathf.Abs(ThoughtViewport(Vector3.right).x-viewportOrigin.x);
            float unitY = Mathf.Abs(ThoughtViewport(Vector3.up).y-viewportOrigin.y);
            for (int i = 0; i < thoughtTravel.Length; i++)
            {
                Bounds source = i < BranchCount ? wordBounds[i] : backgroundBounds[i-BranchCount];
                Rect area = ThoughtViewportBounds(source);
                float safeX = Mathf.Min(area.xMin,1-area.xMax)-.018f;
                float safeY = Mathf.Min(area.yMin,1-area.yMax)-.018f;
                thoughtTravel[i] = new Vector2(
                    Mathf.Clamp(safeX/Mathf.Max(unitX,.001f),0,1.65f),
                    Mathf.Clamp(safeY/Mathf.Max(unitY,.001f),0,i < BranchCount ? .73f : .32f));
            }
            // Reserve a clear strip between adjacent phrases before animating them.
            // The drift stays continuous because these limits never follow the cursor.
            for (int i = 0; i < thoughtTravel.Length; i++)
            for (int j = i+1; j < thoughtTravel.Length; j++)
            {
                Bounds a = FieldBounds(i), b = FieldBounds(j);
                if (a.size.x <= 0 || b.size.x <= 0) continue;
                Vector3 gap = a.center-b.center;
                bool choices=IsMarketChoice(i) && IsMarketChoice(j);
                float x = Mathf.Abs(gap.x)-a.extents.x-b.extents.x-
                    (choices ? .060f : .038f)/Mathf.Max(.001f,unitX);
                float y = Mathf.Abs(gap.y)-a.extents.y-b.extents.y-
                    (choices ? .095f : .055f)/Mathf.Max(.001f,unitY);
                Vector2 span = thoughtTravel[i]+thoughtTravel[j];
                if (x >= span.x || y >= span.y) continue;
                int axis = x/Mathf.Max(.001f,span.x) > y/Mathf.Max(.001f,span.y) ? 0 : 1;
                float fraction = Mathf.Clamp01((axis == 0 ? x : y)/Mathf.Max(.001f,span[axis]));
                thoughtTravel[i][axis] *= fraction;
                thoughtTravel[j][axis] *= fraction;
            }
        }
        BuildAssociations();
        if (Application.isPlaying && lettering != null && marketAssociations != null)
            marketWeave = new ThoughtWeave(marketAssociations,lettering,false);
        marketGlyphs = allGlyphs;
        mainPointCount = allGlyphs.Count;
        mainMesh = CreateMesh(allGlyphs, null, 29, lettering: lettering);
        if (lettering != null)
        {
            openingLandscape = new OpeningLandscape(lettering,liveArbor:true);
            openingDustMesh = CreateMesh(allGlyphs, null, 61, lettering: lettering, openingSources: openingLandscape.SurfaceGrains);
        }
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();
        meshFilter.sharedMesh = mainMesh;
        meshRenderer.sharedMaterial = particleMaterial;
        properties = new MaterialPropertyBlock();
        if (lettering != null)
            properties.SetTexture("_WordMasks",lettering.WordMasks);
        properties.SetTexture(MaskProperty, textMask);
        properties.SetTexture(RuneProperty, runeAtlas);
        properties.SetVector(MaskSizeProperty, new Vector4(width * GlyphPixelSize, height * GlyphPixelSize, 0f, 0f));
        properties.SetFloat(InkProperty, 0f);
        properties.SetFloat("_TraceSources", 0f);
        Apply(0f, 1f, MainColor, mainPointCount);
    }

    private float phoneCueStart = -1f;

    // Link a lower-screen Timeline signal or other playback cue to this method.
    public void TriggerPhoneVibration()
    {
        if (Application.isPlaying && stage == Stage.Main && properties != null &&
            properties.GetFloat(InkProperty) >= 1f)
            phoneCueStart = PlaybackNow;
    }

    private int preparedBranch = -1;
    private bool preparedImageDots;
    private List<Vector3> marketGlyphs;
    private float transferThoughtAge;
    private readonly ProjectionPointerWake pointerWake = new();
    private readonly UpperProjectionFlowField gazeFlow = new();

    private void PrepareBranch(int word)
    {
        int key=lastWord==BeerWord ? BeerWord : word;
        if (branchMesh != null && preparedBranch == key) return;
        ReleaseMesh(branchMesh);
        branchMesh = null;
        // The choice determines the picture. Every visible phrase supplies grains.
        var glyphs = new List<Vector3>(mainPointCount);
        foreach (Vector3 dot in marketGlyphs)
            glyphs.Add(new Vector3(dot.x, dot.y, dot.z / 16f));
        int objectWidth = thoughtObjects.width / 4;
        int objectHeight = thoughtObjects.height / 2;
        var objectTile = Tile(word, 4, 2, objectWidth, objectHeight);
        bool imageDots=false;
        List<Vector4> targets;
        if(key==BeerWord) targets=ThoughtObjectSurfaces.MemoryModel(MarketMemoryKind.Beer);
        else if (!ThoughtObjectSurfaces.TryBuild(word, out targets, out imageDots))
        {
            if (word == 4 || word == 6)
            {
                Debug.LogWarning($"The image-dot asset for branch {word} is missing or invalid.", this);
                Advance(Stage.RestoringMain, PlaybackNow);
                return;
            }
            targets = ReadObject(objectTile, word);
            GiveSurfaceDepth(targets, objectTile, word);
        }
        if (glyphs.Count == 0 || targets.Count == 0)
        {
            Advance(Stage.RestoringMain,PlaybackNow);
            return;
        }

        branchPointCount = glyphs.Count;
        branchMesh = CreateMesh(glyphs, targets, word + 41, lettering: lettering, imageDots: imageDots);
        preparedBranch = key;
        preparedImageDots = imageDots;
    }

    private void ClosePicture()
    {
        if (FilmScreen) FilmScreen.ShowFallingInk(null);
        picture?.Dispose();
        picture=null;
    }

    private void DrawPicture(float now,float release)
    {
        Vector2 uv=cursorWasInside ? (Vector2)projectionCamera.WorldToViewportPoint(
            transform.TransformPoint(cursorPosition)) : Vector2.zero;
        picture.Draw(now,uv,cursorWasInside,release);
    }

    // The same canvas persists through the last sparks, formation and descent.
    // Fade its opaque black backing together with its grains, above the live burst.
    private sealed class MarketPicture : ProjectedGrainPicture
    {
        readonly CanvasGroup arrival;
        readonly bool wall;
        readonly ThoughtPassage passage;
        readonly float cue;
        readonly UnityEngine.UI.RawImage pageView;
        internal RenderTexture Layer => pageView ? pageView.texture as RenderTexture : null;
        internal float Age { get; private set; }
        internal MarketPicture(Camera camera, Transform owner, float born, ThoughtPlate plate, Vector2[] source, bool blend, bool wall, string tail, bool inRoom, float cue)
            : base(camera, owner, born, plate, source, ADHD.Output.ExhibitionOutput.WallWidth, inRoom)
        {
            this.wall = wall;
            this.cue = cue;
            if (Ready && wall)
            {
                pageView = Page.GetComponent<UnityEngine.UI.RawImage>();
                if(inRoom) pageView.enabled=false; // Composited once, on the full wall.
                if(UsesSpatialFlight) passage = ThoughtPassage.Create(plate,tail,Layer,inRoom);
            }
            if (!Ready || !blend) return;
            arrival = Page.gameObject.AddComponent<CanvasGroup>();
            arrival.blocksRaycasts = false;
            arrival.alpha = 0;
        }
        protected override void Render(float age, float dt, Vector2 point, bool onImage,
            Vector2 eye, Vector2 look, float attention, float release)
        {
            if (wall && UsesSpatialFlight) age=ThoughtFringe.PictureAge(age,cue);
            Age=age;
            if (arrival) arrival.alpha = ThoughtFringe.PictureOpacity(age);
            if (Falling && pageView && passage?.DrawDescent(Layer,release)==true)
                return;
            // Opacity follows the actual word sparks. Only the flight is retimed.
            float stamp = !wall ? age : UsesSpatialFlight ? ThoughtTiming.FlightAge(age) : age * ThoughtTiming.FlightRate;
            base.Render(stamp,dt,point,onImage,eye,look,attention,release);
            if (release <= 0) passage?.Draw(age);
        }
        protected override void Release()
        {
            passage?.Dispose();
            base.Release();
        }
    }

    private void PreparePicture(int word, float born, bool blend)
    {
        ThoughtPlate motif = word switch
        {
            0 => ThoughtPlate.Meat, 1 => ThoughtPlate.Memo,
            2 => lastWord == 13 ? ThoughtPlate.Beer : ThoughtPlate.Bricks,
            3 => ThoughtPlate.Sale, RamenBranch => ThoughtPlate.Ramen, 5 => ThoughtPlate.Phone,
            CatPhotoBranch => ThoughtPlate.Feline, 7 => ThoughtPlate.Tent,
            _ => throw new System.ArgumentOutOfRangeException(nameof(word))
        };
        Vector2[] origins = null;
        if (WordGatheringEnabled && burstPhrases > 1)
        {
            float aspect = projectionCamera.pixelWidth / (float)Mathf.Max(1,projectionCamera.pixelHeight);
            Vector2 View(Vector2 point) => projectionCamera.WorldToViewportPoint(transform.TransformPoint(point));
            float unit = (View(Vector2.up)-View(Vector2.zero)).magnitude;
            origins = ThoughtFringe.Embers(aspect,unit);
        }
        picture = new MarketPicture(projectionCamera,transform,born,motif,
            origins == null || origins.Length == 0 ? MarketGlyphSource(lastWord) : origins,blend,WordGatheringEnabled,SelectedMarketTail,
            VisitorLandscape?.Aperture.Available==true,blend ? MarketPictureAt : 0);
    }

    private void ShowBranch(int word, float born)
    {
        marketEntrance.Release();
        if (picture == null) PreparePicture(word, born, false);
        if (picture.Ready)
        {
            meshFilter.sharedMesh = null;
            properties.SetFloat("_Branch", word);
            properties.SetFloat(ProgressProperty, 0);
            Advance(Stage.Forming, born);
            DrawPicture(PlaybackNow, 0);
            return;
        }
        ClosePicture();
        PrepareBranch(word);
        if (branchMesh == null) return;
        properties.SetFloat("_Branch",word);
        properties.SetFloat("_Route", Random.Range(1,950));
        properties.SetFloat("_ImageDotFormation",preparedImageDots ? 1f : 0f);
        transferThoughtAge = properties.GetFloat("_ThoughtAge");
        properties.SetFloat("_TransferThoughtAge",transferThoughtAge);
        meshFilter.sharedMesh = branchMesh;
        Advance(Stage.Forming, born);
        SetCascade(MarketBurstSeconds, true);
        properties.SetFloat("_RelatedBuild", 1f);
        properties.SetFloat("_SourceBlend",1);
        Apply(0f, 1f, RelatedColor, branchPointCount);
    }

    private Vector2[] MarketGlyphSource(int selected)
    {
        if ((uint)selected >= thoughtOffsets.Length) return null;
        var glyph = selected < BranchCount ? mainGlyphs[selected] : peripheralGlyphs[selected-BranchCount];
        if (glyph == null || glyph.Count == 0) return null;
        var source = new Vector2[Mathf.Min(1024, glyph.Count)];
        float aspect = projectionCamera.pixelRect.width / Mathf.Max(1, projectionCamera.pixelRect.height);
        for (int i = 0; i < source.Length; i++)
        {
            Vector3 p = glyph[i * glyph.Count / source.Length];
            Vector2 at = (Vector2)p + (Vector2)thoughtOffsets[selected];
            Vector2 viewport = projectionCamera.WorldToViewportPoint(transform.TransformPoint(at));
            source[i] = ThoughtGrainFormation.PageUV(viewport, aspect);
        }
        return source;
    }

    private Vector2 ThoughtViewport(Vector3 local)
    {
        Vector3 point = projectionCamera.WorldToViewportPoint(transform.TransformPoint(local));
        return new Vector2(point.x, 1 - point.y);
    }

    private Rect ThoughtViewportBounds(Bounds bounds)
    {
        Vector3 a = bounds.min, b = bounds.max;
        a.z = b.z = 0;
        Vector2 first = ThoughtViewport(a), last = ThoughtViewport(b);
        return Rect.MinMaxRect(Mathf.Min(first.x,last.x),Mathf.Min(first.y,last.y),
            Mathf.Max(first.x,last.x),Mathf.Max(first.y,last.y));
    }

    private void LockMarketMain(float now) => StartMarketPreview(now, fromFilm:false);

    private void StartMarketPreview(float now, bool fromFilm)
    {
        // A repeat key press must not skip a companion's photo sequence.
        if (pendingTailWord >= 0) return;
        int word=dwellWord;
        if(word<0 || marketLabels[word]==null || marketPreview.Active!=null)return;
        // MA-6 can take over the sound focus in this very frame.
        if (FilmScreen && CompanionTailGate!=null)
            FilmScreen.GazeFocus(word+1,ThoughtFringe.SoundLock);
        if(!fromFilm && CompanionTailGate!=null && !CompanionTailGate(word))
        {
            pendingTailWord=word;
            dwellStart=now-DwellDuration;
            FlowRehearsal.Current?.ResetMain();
            return;
        }
        dwellStart=now-DwellDuration;
        FlowRehearsal.Current?.ResetMain();
        EnsureMarketType();
        var fringe=new ThoughtFringe(marketType,marketLabels[word],marketTailIds[word],
            ThoughtViewportBounds(DriftingBounds(word)),marketTailInk,WallChoice,
            fromFilm:WallChoice && fromFilm);
        marketPreview.Start(word,fringe,now);
    }

    private void BeginWordBurst(int word, Vector2 anchor, float now, bool notify = true)
    {
        if (!IsMarketChoice(word)) return;
        marketPreview.Clear();
        if (savedMarketWord != word) savedCampHistory = null;
        lastWord = savedMarketWord = word;
        if (notify) CompanionMartSelected?.Invoke(word, BranchForWord(word));
        starBurstStart = now;
        starBurstCenter = anchor;
        Vector2 heading = new(-anchor.x * .16f,-1f);
        heading += Vector2.ClampMagnitude(cursorVelocity * .14f,.58f);
        properties.SetVector("_CascadeHeading",heading.normalized);
        starCharge = 0f;
        dwellWord = -1;
        dwellStart = -1;

        var pending = new List<int>(thoughtOffsets.Length);
        for (int i = 0; i < thoughtOffsets.Length; i++)
        {
            Bounds bounds = DriftingBounds(i);
            wordBursts[i] = new Vector4(bounds.center.x, bounds.center.y, 0f, 0f);
            if (i != word && bounds.size.x > 0f) pending.Add(i);
        }
        if (!WordGatheringEnabled) pending.Sort((a, b) =>
        {
            float Distance(int i) => ((Vector2)DriftingBounds(i).center - anchor).sqrMagnitude;
            float ArrivalCost(int i) => Mathf.Sqrt(Distance(i))/
                (1+1.45f*(marketAssociations?.Affinity(word,i) ?? 0)+.9f*(marketAssociations?.Signal(i) ?? 0));
            int order = ArrivalCost(a).CompareTo(ArrivalCost(b));
            return order == 0 ? a.CompareTo(b) : order;
        });
        burstPhrases = pending.Count + 1;
        wordBursts[word] = new Vector4(anchor.x, anchor.y, 0f, 1f);
        for (int rank = 0; !WordGatheringEnabled && rank < pending.Count; rank++)
        {
            int group = pending[rank];
            Vector4 burst = wordBursts[group];
            burst.z = .30f + rank * 2.65f / Mathf.Max(1, pending.Count - 1);
            burst.w = .68f;
            wordBursts[group] = burst;
        }
        properties.SetVectorArray("_WordBursts", wordBursts);
        properties.SetFloat("_LocalMarketBloom",WordGatheringEnabled ? 1 : 0);
        SetCascade(0f, true);
        Advance(Stage.Bursting, now);
    }

    private void SetCascade(float time, bool active)
        => properties.SetVector("_WordCascade", new Vector4(starBurstCenter.x, starBurstCenter.y, time, active ? 1f : 0f));

    private Bounds DriftingBounds(int word)
    {
        Bounds bounds = FieldBounds(word);
        bounds.center += (Vector3)thoughtOffsets[word];
        return bounds;
    }
    private Bounds FieldBounds(int index) =>
        index < BranchCount ? wordBounds[index] : backgroundBounds[index-BranchCount];

    private void PlayMarketResult()
    {
        CompanionMartResult?.Invoke(BranchForWord(lastWord));
        if (CompanionMode) return;
        int branch = BranchForWord(lastWord);
        if (marketResultClips == null || branch < 0 || branch >= marketResultClips.Length) return;
        VideoClip[] routes = marketResultClips[branch]?.clips;
        if (routes == null) return;
        foreach (VideoClip clip in routes)
        {
            if (clip == null) continue;
            marketResult = ThoughtResultProjection.Play(transform, projectionCamera.targetDisplay, clip);
            break;
        }
    }

    private int branchPointCount;

    // A two-pass distance to the silhouette yields a rounded, closed volume.
    private void GiveSurfaceDepth(List<Vector4> points, RectInt tile, int word)
    {
        int w = tile.width, h = tile.height;
        var distance = new int[w * h];
        for (int y = 1; y < h - 1; y++)
        for (int x = 1; x < w - 1; x++)
        {
            if (objectPixels[(tile.y+y)*thoughtObjects.width+tile.x+x].r == 0) continue;
            int i = y*w+x;
            distance[i] = 1 + Mathf.Min(distance[i-1],distance[i-w]);
        }
        for (int y=h-2; y>0; y--)
        for (int x=w-2; x>0; x--)
        {
            int i=y*w+x;
            distance[i]=Mathf.Min(distance[i],1+Mathf.Min(distance[i+1],distance[i+w]));
        }
        float scale=(word==6 ? 5.8f : 6.3f)/h;
        float thickness = word==1 || word==3 || word==5 ? .46f : 1.16f;
        int count=points.Count;
        points.Capacity = Mathf.Max(points.Capacity, 2*count);
        for(int i=0;i<count;i++)
        {
            var front=points[i];
            int x=Mathf.Clamp(Mathf.FloorToInt(front.x/scale+w*.5f),0,w-1);
            int y=Mathf.Clamp(Mathf.FloorToInt(front.y/scale+h*.5f),0,h-1);
            float shell=thickness*Mathf.Sqrt(Mathf.Clamp01(distance[y*w+x]*scale*1.7f));
            float relief=front.z*.33f;
            front.z=relief+shell;
            points[i]=front;
            var back=front;
            back.z=relief-shell;
            back.w*=.53f;
            points.Add(back);
        }
    }

    private static RectInt Tile(int index, int columns, int rows, int width, int height)
    {
        return new RectInt(index % columns * width, (rows - 1 - index / columns) * height, width, height);
    }

    private static List<Vector3> ReadGlyphs(Color32[] pixels, int textureWidth, RectInt region,
        Vector2 origin, float scale, int seed, int spacing = 4)
    {
        var random = new System.Random(seed);
        var points = new List<Vector3>();
        for (int y = region.yMin + 2; y < region.yMax - 2; y += spacing)
        {
            for (int x = region.xMin + 2; x < region.xMax - 2; x += spacing)
            {
                int sampleX = x + ((y - region.yMin) / spacing % 2);
                int sampleY = y;
                if (pixels[sampleY * textureWidth + sampleX].r < 135)
                    continue;
                points.Add(new Vector3((sampleX + 0.5f - origin.x) * scale,
                    (sampleY + 0.5f - origin.y) * scale, 0f));
            }
        }
        return points;
    }

    private static void AddAmbientGlyphs(List<Vector3> points, Color32[] pixels, int width, int height)
    {
        int tileHeight = height / 9;
        for (int row = 0; row < 4; row++)
        {
            float centerX = row % 2 == 0 ? -3.85f : 3.65f;
            float centerY = row < 2 ? 3.85f : -3.81f;
            float phraseWidth = row == 2 ? 6.6f : 6.3f;
            int top = (9 - row) * tileHeight - 1;
            // Each five-pixel cell in the atlas contains one baked dot.
            for (int y = 0; y < tileHeight; y += 5)
            {
                for (int x = (y / 5 % 2) * 2; x < width; x += 5)
                {
                    int mass = 0;
                    int sumX = 0;
                    int sumY = 0;
                    for (int dy = 0; dy < 5 && y + dy < tileHeight; dy++)
                    {
                        for (int dx = 0; dx < 5 && x + dx < width; dx++)
                        {
                            int blue = pixels[(top - y - dy) * width + x + dx].b;
                            if (blue < 110)
                                continue;
                            mass += blue;
                            sumX += blue * dx;
                            sumY += blue * dy;
                        }
                    }
                    if (mass == 0)
                        continue;
                    points.Add(new Vector3(
                        centerX + ((x + (float)sumX / mass + .5f) / width - .5f) * phraseWidth,
                        centerY + (.5f - (y + (float)sumY / mass + .5f) / tileHeight) * .48f,
                        BranchCount + row + 1));
                }
            }
        }
    }

    private List<Vector4> ReadObject(RectInt tile, int word)
    {
        var points = new List<Vector4>();
        float scale = 6.3f / tile.height;
        int textureWidth = thoughtObjects.width;
        Vector2 center = tile.center;
        for (int y = tile.yMin; y < tile.yMax; y++)
        {
            for (int x = tile.xMin; x < tile.xMax; x++)
            {
                Color32 pixel = objectPixels[y * textureWidth + x];
                if (pixel.r == 0)
                    continue;
                int left = Mathf.Max(tile.xMin, x - 1);
                int down = Mathf.Max(tile.yMin, y - 1);
                float edge = Mathf.Max(Mathf.Abs(pixel.r - objectPixels[y * textureWidth + left].r),
                    Mathf.Abs(pixel.r - objectPixels[down * textureWidth + x].r)) / 255f;
                float luminance = Mathf.Clamp01(pixel.r / 255f + .48f * edge);
                points.Add(new Vector4((x + 0.5f - center.x) * scale, (y + 0.5f - center.y) * scale,
                    0.55f - 1.2f * pixel.g / 255f, luminance));
            }
        }
        return points;
    }

    // Semantic bridges use the same stroke endpoints for the full network and its outgoing transfer.
    // Select points near the facing edges, so the inter-phrase threads emerge from the type.
    static Dictionary<Vector2,(Vector4 landing,Vector4 ports)> BuildPhraseBridges(
        List<Vector3> points, MarketLettering lettering, bool branch, int[] peers)
    {
        peers ??= new[] {4,3,6,1,0,6,7,0,5,1,7,3,6,2};
        var groups=new List<Vector2>[peers.Length];
        for(int i=0;i<groups.Length;i++) groups[i]=new List<Vector2>();
        foreach(var p in points)
        {
            int group=Mathf.RoundToInt(branch ? p.z*16 : p.z)-1;
            if((uint)group<groups.Length) groups[group].Add(p);
        }
        var bridges=new Dictionary<Vector2,(Vector4,Vector4)>();
        Vector2 Nearest(List<Vector2> bank,Vector2 to)
        {
            Vector2 nearest=bank[0];
            foreach(var p in bank) if((p-to).sqrMagnitude<(nearest-to).sqrMagnitude) nearest=p;
            return nearest;
        }
        for(int i=0;i<groups.Length;i++)
        {
            var from=groups[i]; var to=groups[peers[i]];
            if(from.Count==0 || to.Count==0) continue;
            var exit=Nearest(from,to[to.Count/2]);
            var entry=Nearest(to,exit);
            var ports=new Vector4(exit.x,exit.y,entry.x,entry.y);
            // Only grains belonging to the word at the mouth of this thread emigrate.
            var sourceWord=lettering.Routes[exit].landing.z;
            var targetWord=lettering.Routes[entry].landing.z;
            var tips=to.FindAll(q=>(q-entry).sqrMagnitude<.08f && lettering.Routes[q].landing.z==targetWord);
            for(int j=0;j<from.Count;j+=3)
            {
                if(lettering.Routes[from[j]].landing.z!=sourceWord) continue;
                Vector2 end=tips[(j*29)%tips.Count];
                bridges[from[j]]=(new Vector4(end.x,end.y,sourceWord,targetWord+16*(1+peers[i])),ports);
            }
        }
        return bridges;
    }

    internal static Mesh CreateChoiceMesh(List<Vector3> points, MarketLettering layout, int[] peers) =>
        CreateMesh(points,null,29,lettering:layout,fieldPeers:peers);

    private static Mesh CreateMesh(List<Vector3> glyphs, List<Vector4> targets, int seed,
        List<Vector3> grateGlyphs = null, List<Vector3> smokeGlyphs = null, MarketLettering lettering = null,
        List<Vector3> story = null, List<Vector2> openingSources = null, bool imageDots = false, int[] fieldPeers = null)
    {
        int shapeCount = targets == null ? glyphs.Count : Mathf.Clamp(targets.Count, DotCount, MaxSurfacePoints);
        bool openingDust = openingSources != null;
        if (openingDust) shapeCount = OpeningDustPoints;
        int dotCount = shapeCount + (story?.Count ?? 0);
        int firstDot = 1 + (lettering?.WordAreas.Length ?? 0);
        int starCount = targets != null ? MarketFormationStarCount :
            lettering != null && !openingDust ? MarketStarCount + MarketDistantStarCount : 0;
        int firstGlyph = firstDot + starCount;
        int quadCount = firstGlyph + dotCount;
        var vertices = new Vector3[quadCount * 4];
        var corners = new Vector2[vertices.Length];
        var appearance = new Vector4[vertices.Length];
        var destinations = new Vector4[vertices.Length];
        var sections = imageDots ? new ImageDotAsset.CrossSections(targets) : null;
        var contour = imageDots ? new Vector2[vertices.Length] : null;
        var carrierFlow = targets==null && lettering!=null ? new Vector4[vertices.Length] : null;
        bool linkWords = lettering != null && !openingDust;
        var bridges = linkWords ? BuildPhraseBridges(glyphs,lettering,targets != null,fieldPeers) : null;
        var wordLandings = linkWords ? new Vector4[vertices.Length] : null;
        var wordPorts = linkWords ? new Vector4[vertices.Length] : null;
        var glyphFrames = linkWords ? new Vector4[vertices.Length] : null;
        var indices = new int[quadCount * 6];

        for (int corner = 0; corner < 4; corner++)
        {
            vertices[corner] = (Vector3)(Corners[corner] * PaperHalfExtent);
            appearance[corner].x = -1f;
        }
        WriteQuad(indices, 0, 0);
        for (int group = 0; group < firstDot-1; group++)
        {
            Rect area = lettering.WordAreas[group];
            int vertex = (group+1)*4;
            for (int i = 0; i < 4; i++)
            {
                vertices[vertex+i] = area.center + Vector2.Scale(Corners[i],area.size*.5f);
                corners[vertex+i] = Corners[i];
                appearance[vertex+i] = new Vector4(-2,group,0,0);
            }
            WriteQuad(indices,(group+1)*6,vertex);
        }

        var random = new System.Random(seed);
        var grainRandom = new System.Random(29);
        for (int dot = 0; dot < dotCount; dot++)
        {
            Vector3 anchor = glyphs[dot % glyphs.Count];
            if (grateGlyphs != null)
            {
                // Two lanes keep their original glyph coordinates through the mesh swap.
                int lane = dot % 5;
                int ordinal = dot / 5;
                if (lane == 0)
                {
                    anchor = grateGlyphs[ordinal % grateGlyphs.Count];
                    anchor.z = -1f;
                }
                else if (lane == 1)
                {
                    anchor = smokeGlyphs[ordinal % smokeGlyphs.Count];
                    anchor.z = -2f;
                }
                else
                    anchor = glyphs[(ordinal * 3 + lane - 2) % glyphs.Count];
            }
            Vector4 target = Vector4.zero;
            if (imageDots)
            {
                int sample = dot < targets.Count ? dot : random.Next(targets.Count);
                target = targets[sample];
                // Keep the incoming cloud dense. Extra grains fade as the source dots settle.
                if (dot >= targets.Count) target.w = 0f;
            }
            else
            {
                if (targets != null)
                {
                    int sample = targets.Count >= shapeCount && dot < shapeCount
                        ? (int)((long)dot*targets.Count/shapeCount) : random.Next(targets.Count);
                    target = targets[sample];
                }
                float spread = targets != null && targets.Count >= shapeCount ? .0018f : .004f;
                target.x += Signed(random) * spread;
                target.y += Signed(random) * spread;
                target.z += Signed(random) * spread * 2f;
            }
            if (targets == null && Unit(random) < 0.11f)
            {
                target.z += Unit(random) * 0.9f;
                target.w *= 0.43f;
            }
            var detail = new Vector4(Mathf.Lerp(0.006f, 0.0125f, Unit(grainRandom)),
                Mathf.Lerp(0.55f, 1f, Unit(grainRandom)), Unit(grainRandom) * 2f * Mathf.PI, Unit(grainRandom));
            if (targets != null && dot >= glyphs.Count)
                detail.y = -detail.y;
            // Preserve neighbours from the sorted silk banks through the first sentence
            // and the shared carrier. Nearby grains then peel away in visible ribbons.
            float silkCoordinate = 0;
            Vector2 strokeTravel = Vector2.zero;
            if (targets == null && lettering != null && lettering.Opening.Count > 0)
            {
                int sheet = Mathf.FloorToInt(detail.z * (3f/(2*Mathf.PI)));
                silkCoordinate = Mathf.Repeat(detail.w*.83f + anchor.x*.031f + sheet*.19f,1);
                int destination = Mathf.Min(lettering.Opening.Count-1,(int)(silkCoordinate*lettering.Opening.Count));
                var (phrase, travel) = lettering.Opening[destination];
                strokeTravel = travel;
                // Only this first generation has the same identity on the incoming word mesh.
                target = new Vector4(phrase.x, phrase.y, phrase.z, dot < glyphs.Count ? 1f : 0f);
            }
            if (dot >= shapeCount)
            {
                Vector3 captionDot = story[dot - shapeCount];
                anchor.z = 0;
                target = new Vector4(captionDot.x, captionDot.y, 0, 64);
            }
            Vector2 landing = imageDots ? new Vector2(sections.ToEdge(target),0) : Vector2.zero;
            if (openingDust && dot%3==0 && openingSources.Count>0)
                landing=openingSources[Mathf.Min(openingSources.Count-1,(int)(silkCoordinate*openingSources.Count))];
            (Vector4 landing, Vector4 ports) route = default;
            if (linkWords && !bridges.TryGetValue((Vector2)anchor,out route))
                lettering.Routes.TryGetValue((Vector2)anchor,out route);
            Vector4 glyphFrame=Vector4.zero;
            if (linkWords) lettering.GlyphFrames.TryGetValue((Vector2)anchor,out glyphFrame);
            int quad = dot + firstGlyph;
            int vertex = quad * 4;
            for (int corner = 0; corner < 4; corner++)
            {
                vertices[vertex + corner] = anchor;
                corners[vertex + corner] = Corners[corner];
                appearance[vertex + corner] = detail;
                destinations[vertex + corner] = target;
                if (contour != null) contour[vertex+corner]=landing;
                if (carrierFlow != null) carrierFlow[vertex+corner]=new Vector4(landing.x,landing.y,strokeTravel.x,strokeTravel.y);
                if (linkWords)
                {
                    wordLandings[vertex+corner] = route.landing;
                    wordPorts[vertex+corner] = route.ports;
                    glyphFrames[vertex+corner] = glyphFrame;
                }
            }
            WriteQuad(indices, quad * 6, vertex);
        }
        random = new System.Random(293); // Identical ambient grains on both meshes.
        for (int i = 0; i < starCount; i++)
        {
            var uv = new Vector3(Unit(random),Unit(random),targets != null ? 1 : 0);
            float distant = i >= MarketStarCount ? 1f : 0f;
            var grain = new Vector4(-3,distant,Unit(random)*Mathf.PI*2,Unit(random));
            int quad = firstDot + i;
            for (int corner = 0; corner < 4; corner++)
            {
                int vertex = quad*4+corner;
                vertices[vertex] = uv;
                corners[vertex] = Corners[corner];
                appearance[vertex] = grain;
            }
            WriteQuad(indices,quad*6,quad*4);
        }

        var mesh = new Mesh { name = "Thought flow particles", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
        mesh.vertices = vertices;
        mesh.uv = corners;
        mesh.SetUVs(1, appearance);
        mesh.SetUVs(2, destinations);
        if (contour != null) mesh.SetUVs(3,contour);
        else if (carrierFlow != null) mesh.SetUVs(3,carrierFlow);
        if (linkWords)
        {
            mesh.SetUVs(4,wordLandings);
            mesh.SetUVs(5,wordPorts);
            mesh.SetUVs(6,glyphFrames);
        }
        mesh.SetIndices(indices, MeshTopology.Triangles, 0, false);
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(PaperHalfExtent * 2f, PaperHalfExtent * 2f, 18f));
        if (Application.isPlaying) mesh.UploadMeshData(true);
        return mesh;
    }

    private static void WriteQuad(int[] indices, int index, int vertex)
    {
        indices[index] = vertex;
        indices[index + 1] = vertex + 1;
        indices[index + 2] = vertex + 2;
        indices[index + 3] = vertex;
        indices[index + 4] = vertex + 2;
        indices[index + 5] = vertex + 3;
    }

    private const float OpeningRestPhase = .444f;
    // Give visitors time to see the wind or current before their hover becomes a choice.
    private float OpeningHoldSeconds => 2f;   // 12/17 사용자: 머묾 상자를 관객별로 넓힌 만큼 지나가는 시선이 안 잡히게 모든 질문 2초 (예전 1.15초 · 움직임 1.9초)
    private const float OpeningDrainSeconds = 8.6f;
    private const float OpeningTransitionSeconds = OpeningDrainSeconds;
    private readonly ChoiceWave marketEntrance = new();
    private const float OpeningPhrasePhase = .67f;
    private float fieldReleaseAt=-1, focusSince=-1;
    private bool lowerStarted,lowerComplete;
    internal bool WordGatheringEnabled { get; set; }
    private MarketWordGathering wordGathering;
    private float gatheringStartedAt, gatheringClosingAt = -1f;
    private const float LandscapeFadeSeconds = 1.65f;
    private float GatheringCloseSeconds => wordGathering.ClosingSeconds;

    internal void FinishOpeningVideo()
    {
        lowerComplete = true;
        // Apply the closing clock in UpdateWordGathering, after the last
        // LateUpdate fixation has been ingested by Paint.
    }

    private void BeginWordGathering(float now)
    {
        // Rewinding to the film does not grant a second interruption.
        if (marketEvent < 0) ResetPassingThought();
        else marketEventAge = PassingThoughts.MarketDuration;
        ResetMarketReads();
        meshFilter.sharedMesh = null;
        properties.SetTexture("_OpeningThreads", Texture2D.blackTexture);
        meshRenderer.SetPropertyBlock(properties);
        ReleaseMesh(openingDustMesh);
        openingDustMesh = null;
        FinishLandscape(true);
        wordGathering = new MarketWordGathering(projectionCamera, gameObject.layer, lettering, FilmScreen);
        gatheringStartedAt = now;
        gatheringClosingAt = -1f;
        lowerComplete = false;
        lowerStarted = true;
        CompanionOpeningActivated?.Invoke();
    }

    private void CloseWordGathering()
    {
        wordGathering?.Dispose();
        wordGathering = null;
        gatheringClosingAt = -1f;
    }

    private void UpdateWordGathering(float now)
    {
        float close = gatheringClosingAt < 0 ? 0f : (now - gatheringClosingAt) / GatheringCloseSeconds;
        if (close < 1f)
        {
            wordGathering.Paint(now - gatheringStartedAt, lowerBeforeChoice.Readings, close,
                scenery:VisitorLandscape);
            if (lowerComplete && gatheringClosingAt < 0)
                gatheringClosingAt = Mathf.Max(now, gatheringStartedAt + wordGathering.ReadyAt);
            return;
        }

        CloseWordGathering();
        RestoreMainMesh(now);
        properties.SetFloat("_WashPhase", 1f);
        properties.SetFloat(InkProperty, 1f);
        properties.SetFloat("_ThoughtAge", 0f);
        properties.SetFloat("_LocalMarketBloom",1f);
        BindMarketRoom();
        meshRenderer.SetPropertyBlock(properties);
        fieldReleaseAt = now - OpeningTransitionSeconds;
    }
    private void BindMarketRoom()
    {
        properties.SetFloat("_RoomWall",marketWeave!=null && marketWeave.OnWall ? 1 : 0);
        if (marketWeave?.Room) properties.SetTexture("_RoomLight",marketWeave.Room);
    }
    private MindSpaceSurvey openingSurvey;
    private int openingRoute = -1, openingOption = -1, blockedOpeningOption = -1;
    private float nextOpeningPageAt = -1;
    private float openingHold, openingActivatedAt = -1f;
    private bool openingWaiting;
    // 12/17: 풍경 질문(공간 고르기)도 분기처럼 응시 소리 — 지금 바라보는 답과 차오른 비율(0~1)
    internal bool SurveyFocus(out int option, out float t01)
    {
        option = openingOption; t01 = 0f;
        if (openingSurvey == null || option < 0) return false;
        t01 = Mathf.Clamp01(openingHold / Mathf.Max(.1f, OpeningHoldSeconds));
        return true;
    }

    global::SurveyWordBurst rehearsalBurst;
    internal bool RehearsalReleasing => rehearsalBurst.Active;
    internal bool RehearsalOpeningChoice => openingWaiting && openingLandscape!=null;
    // The first six words share the scenery's full viewport. Follow-up
    // questions are still drawn and selected in the upper projection.
    internal bool WallOpening => WordGatheringEnabled && openingLandscape != null &&
        openingDustMesh != null && campChapter == null && projectionCamera &&
        Mathf.Approximately(projectionCamera.rect.height, .5f);
    internal bool UsesWallPointer => WallPage || (WallOpening && openingSurvey.Page.GazePage.AcrossWall);
    bool cursorOnWall;
    Vector2 lowerWallGaze;
    bool lowerWallValid;
    internal void SetLowerWallGaze(Vector2 uv, bool valid)
    {
        lowerWallGaze = uv;
        lowerWallValid = valid;
    }

    bool WallPointer(ref Vector2 uv)
    {
        if (cursorWasInside)
        {
            if (!cursorOnWall) uv.y = .5f + .5f * uv.y;
            return true;
        }
        if (FlowRehearsal.UsingEyes)
        {
            uv = new Vector2(lowerWallGaze.x, .5f * lowerWallGaze.y);
            return lowerWallValid;
        }
        if (!useMouse || suppressMouseForGaze || !Application.isFocused || Mouse.current == null) return false;
        Vector2 p = Mouse.current.position.ReadValue();
        uv = new Vector2(p.x / Screen.width, p.y / Screen.height);
        return uv.x >= 0 && uv.x <= 1 && uv.y >= 0 && uv.y < .5f;
    }
    internal bool RehearsalCampChoice => campChapter && campChapter.IsChoosing;
    private void RehearsalQuestion(float now, float elapsed)
    {
        focusSince = -1; // A pointer takeover starts a new dwell, even on the same word.
        // Hold the selected page until the visible burst has finished. Gaze
        // during that time must neither move the selection nor seed the next.
        if(rehearsalBurst.Active)
        {
            openingOption=rehearsalBurst.Option;
            openingHold=OpeningHoldSeconds;
            if(!rehearsalBurst.Finished(now))return;
            var completed=rehearsalBurst;
            rehearsalBurst=default;
            ChooseOpeningAnswer(completed.Option,completed.Center,now);
            openingLandscape.SetAnswers(openingSurvey.Preview(openingOption),openingSurvey.Stage);
            FlowRehearsal.Note($"INTRO_BURST end option={completed.Option}");
            return;
        }
        if(now<nextOpeningPageAt) return;
        bool locked=FlowRehearsal.Current.ReadQuestion(openingSurvey.Page,OpeningHoldSeconds,out openingOption,out openingHold);
        if(openingOption>=0 && openingSurvey.ChoosingDestination)   // 12/18 사용자: 보는 답에 따라 공간 미리보기 바로 (예전 0.16초 뒤)
            openingLandscape.PreviewFamily(openingSurvey.Preview(openingOption),GetComponent<MarketThoughtChat>(),elapsed);
        if(locked)
        {
            rehearsalBurst=new global::SurveyWordBurst(openingOption,openingSurvey.Center(openingOption),now);
            FlowRehearsal.Note($"INTRO_BURST start stage={openingSurvey.Stage} option={openingOption}");
        }
        openingLandscape.SetAnswers(openingSurvey.Preview(openingOption), openingSurvey.Stage);
    }

    private float UpdateOpening(float now, float duration)
    {
        float elapsed = now-inkStart;
        float waitingTime = Mathf.Max(duration * OpeningRestPhase, OpeningLandscape.RevealTime);
        float phase = OpeningRestPhase * Mathf.Clamp01(elapsed / waitingTime);
        bool ready = phase >= OpeningRestPhase && openingActivatedAt < 0;
        Vector2 eye = cursorWasInside ? (Vector2)projectionCamera.WorldToViewportPoint(
            transform.TransformPoint(cursorPosition)) : new Vector2(-1,-1);
        bool wall = WallOpening;
        Vector2 viewEye = eye;
        bool inView = wall ? WallPointer(ref viewEye) : cursorWasInside;
        openingWaiting = ready;
        if (ready && openingLandscape != null && (FlowRehearsal.UsingEyes || RehearsalReleasing))
            RehearsalQuestion(now,elapsed);
        else if (ready && openingLandscape != null)
        {
            int option = cursorWasInside ? openingSurvey.Hit(eye, openingOption) : -1;
            if (option != blockedOpeningOption) blockedOpeningOption = -1;
            bool clicked = useMouse && !suppressMouseForGaze && !externalValid && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            if (now < nextOpeningPageAt || (!clicked && option == blockedOpeningOption)) option = -1;
            if (option != openingOption || option < 0 || focusSince < 0)
            {
                focusSince = option < 0 ? -1 : now;
                openingHold = 0;
            }
            openingOption = option;
            if (option >= 0)
            {
                openingHold = now - focusSince;
                if (openingSurvey.ChoosingDestination)   // 12/18: 바로 (예전 0.16초 뒤)
                    openingLandscape.PreviewFamily(openingSurvey.Preview(option), GetComponent<MarketThoughtChat>(), elapsed);
                if (clicked || openingHold >= OpeningHoldSeconds)
                {
                    ChooseOpeningAnswer(option, eye, now);
                }
            }
            openingLandscape.SetAnswers(openingSurvey.Preview(openingOption), openingSurvey.Stage);
        }
        // Hit-test the frame the visitor saw, then drift only the other words.
        if (ready) openingSurvey.Drift(Time.unscaledDeltaTime, openingOption);
        float worldAge=openingActivatedAt<0 ? -1 : now-openingActivatedAt;
        if(!WordGatheringEnabled && worldAge>=ThoughtHabitat.BuildTime && !lowerStarted){
            lowerStarted=true;
            CompanionOpeningActivated?.Invoke();
        }
        bool lowerFinished=CompanionMode ? lowerComplete : worldAge>=ThoughtHabitat.BuildTime+8f;
        bool releaseLandscape = WordGatheringEnabled ? worldAge >= ThoughtHabitat.BuildTime : lowerStarted && lowerFinished;
        if(fieldReleaseAt<0 && releaseLandscape && worldAge>=(openingLandscape?.MinimumTravelSeconds??0))
        {
            releaseWorldAge = worldAge;
            fieldReleaseAt = now;
        }
        float age=fieldReleaseAt<0 ? 0 : now-fieldReleaseAt;
        // The opening plate's ink fades out by 15 seconds on its material clock.
        // In the final cut this dissolve finishes before the first lower frame.
        if (WordGatheringEnabled) age *= 15f / LandscapeFadeSeconds;
        float drain = Mathf.Clamp01(age/OpeningDrainSeconds);
        if (openingActivatedAt >= 0)
            phase = Mathf.Lerp(OpeningRestPhase,OpeningPhrasePhase,drain);
        openingLandscape?.Render(projectionCamera,properties,elapsed,worldAge,
            viewEye,inView,openingWaiting ? openingOption : openingRoute,openingWaiting,Mathf.Clamp01(openingHold/OpeningHoldSeconds),
            fieldReleaseAt<0 || (wall && openingSurvey.Completed) ? -1 : age,
            wall ? (float)Screen.width/Screen.height : 0);
        UpdatePaperFrame();
        const float passage = 0f;
        properties.SetVector("_OpeningFlow",new Vector4(elapsed,age,projectionCamera.pixelRect.width/Mathf.Max(1,projectionCamera.pixelRect.height),passage));
        return phase;
    }

    private void ChooseOpeningAnswer(int option, Vector2 eye, float now)
    {
        if (openingSurvey.SavedAnswer != option)
        {
            savedMarketWord = -1;
            savedCampHistory = null;
        }
        // A stationary pointer must not select a follow-up under the same word.
        if (openingSurvey.Page.GazePage.AcrossWall) eye.y = 2f * eye.y - 1f;
        bool finished = openingSurvey.Choose(option);
        openingOption = -1;
        focusSince = -1;
        openingHold = 0;
        if (finished)
        {
            MindSpaceProfile profile = openingSurvey.Profile;
            openingRoute = profile.Route;
            openingLandscape.Select(openingRoute, GetComponent<MarketThoughtChat>(), profile);
            openingActivatedAt = now;
            openingWaiting = false;
            gazeFlow.Pulse(eye, -.8f);
        }
        else
        {
            blockedOpeningOption = openingSurvey.Hit(eye, -1);
            nextOpeningPageAt = now + .32f;
            openingLandscape.PreviewFamily(openingSurvey.Profile, GetComponent<MarketThoughtChat>(), now - inkStart);
        }
    }

    private float OpeningReadyAge => Mathf.Max(OpeningDuration * OpeningRestPhase, OpeningLandscape.RevealTime);
    private float OpeningDuration => Mathf.Max(24.5f, inkSeconds);

    // Advance this projection's clock only. Dwell and the lower player keep their
    // own real clocks, and the ordinary Update still emits each transition once.
    private bool SeekPlayback(float time)
    {
        float gap = time - PlaybackNow;
        if (gap <= 0) return false;
        playbackOffset += gap + .002f;
        return true;
    }

    internal bool SkipToNextBeat() => AdvanceNavigation(false);
    internal bool GoToNextBeat() => AdvanceNavigation(true);

    private bool AdvanceNavigation(bool replayChoice)
    {
        if (!isActiveAndEnabled || mainMesh == null || projectionCamera == null) return false;
        if (campChapter != null) return campChapter.SkipToNextBeat(replayChoice, WordGatheringEnabled);
        float now = PlaybackNow;
        if (inkStart < 0) inkStart = now;
        if (openingActivatedAt < 0)
        {
            // A locked answer will advance once when its grains finish releasing.
            if (RehearsalReleasing) return false;
            if (SeekPlayback(inkStart + OpeningReadyAge)) return true;
            if (!replayChoice || openingLandscape == null || now < nextOpeningPageAt) return false;
            int answer = openingSurvey.SavedAnswer;
            if (answer < 0)
            {
                if (!WordGatheringEnabled) return false;
                answer = Mathf.Max(0, openingOption);
            }
            ChooseOpeningAnswer(answer, openingSurvey.Center(answer), now);
            return true;
        }
        if (wordGathering != null)
            return gatheringClosingAt >= 0 && SeekPlayback(gatheringClosingAt + GatheringCloseSeconds);
        if (fieldReleaseAt < 0)
        {
            float minAge = CompanionMode ? ThoughtHabitat.BuildTime : ThoughtHabitat.BuildTime + 8f;
            return SeekPlayback(openingActivatedAt + Mathf.Max(minAge, openingLandscape?.MinimumTravelSeconds ?? 0));
        }
        if (WordGatheringEnabled && openingDustMesh != null)
            return SeekPlayback(fieldReleaseAt + LandscapeFadeSeconds);
        if (!WordGatheringEnabled && now < fieldReleaseAt + OpeningTransitionSeconds)
            return SeekPlayback(fieldReleaseAt + OpeningTransitionSeconds);

        switch (stage)
        {
            case Stage.Main:
                if (properties.GetFloat("_WashPhase") >= 1)
                {
                    if (!replayChoice || pendingTailWord >= 0) return false;
                    if(marketPreview.Active!=null)
                    {
                        if(!ReadPointer(out Vector3 at))return false;
                        int row=marketPreview.GazeRow(ThoughtViewport(at),now);
                        if(row<0)return false;
                        CommitMarketTail(row,now);
                        return true;
                    }
                    if(dwellWord>=0)
                    {
                        LockMarketMain(now);
                        return marketPreview.Active!=null;
                    }
                    int word=savedMarketWord;
                    if(!IsMarketChoice(word) || SelectedMarketTail==null)return false;
                    BeginWordBurst(word, DriftingBounds(word).center, now);
                    return true;
                }
                SeekPlayback(fieldReleaseAt + OpeningTransitionSeconds + MarketWashAt);
                BeginInkSpread(PlaybackNow);
                return SeekPlayback(stageStart + WashSeconds);
            case Stage.InkSpreading: return SeekPlayback(stageStart + WashSeconds);
            case Stage.Bursting: return SeekPlayback(stageStart + MarketBurstSeconds);
            case Stage.Forming: return SeekPlayback(stageStart + FormSeconds);
            case Stage.HoldingObject: return SeekPlayback(stageStart + SculptureHold);
            case Stage.FallingToFilm: return SeekPlayback(stageStart + DescentSeconds);
            case Stage.BranchFilm: return filmClosingAt >= 0 && SeekPlayback(filmClosingAt + branchFilm.ClosingSeconds);
            case Stage.RestoringMain: return SeekPlayback(stageStart + .65f);
            case Stage.CampPuzzle:
                BeginCampChapter();
                return true;
            default: return false;
        }
    }

    internal enum NavigationBeat
    {
        Intro, Survey, Landscape, DissolvingLandscape, MarketChoice, MarketBurst,
        MarketForming, MarketObject, MarketPuzzle, Camp, GatheringWords, MarketDescent, MarketFilm
    }

    internal NavigationBeat CurrentNavigationBeat
    {
        get
        {
            if (campChapter != null) return NavigationBeat.Camp;
            if (openingActivatedAt < 0)
                return inkStart < 0 || PlaybackNow - inkStart < OpeningReadyAge
                    ? NavigationBeat.Intro : NavigationBeat.Survey;
            if (wordGathering != null) return NavigationBeat.GatheringWords;
            if (fieldReleaseAt < 0) return NavigationBeat.Landscape;
            if (WordGatheringEnabled && openingDustMesh != null) return NavigationBeat.DissolvingLandscape;
            if (!WordGatheringEnabled && PlaybackNow - fieldReleaseAt < OpeningTransitionSeconds) return NavigationBeat.DissolvingLandscape;
            return stage switch
            {
                Stage.Bursting => NavigationBeat.MarketBurst,
                Stage.Forming => NavigationBeat.MarketForming,
                Stage.HoldingObject => NavigationBeat.MarketObject,
                Stage.FallingToFilm => NavigationBeat.MarketDescent,
                Stage.BranchFilm => NavigationBeat.MarketFilm,
                Stage.CampPuzzle => NavigationBeat.MarketPuzzle,
                _ => NavigationBeat.MarketChoice
            };
        }
    }

    private Vector2 CurrentOpeningEye()
    {
        if (!cursorWasInside) return new Vector2(-1, -1);
        Vector2 eye = projectionCamera.WorldToViewportPoint(transform.TransformPoint(cursorPosition));
        if (cursorOnWall != UsesWallPointer)
            eye.y = cursorOnWall ? 2f * eye.y - 1f : .5f + .5f * eye.y;
        return eye;
    }

    private void RestoreMainMesh(float now)
    {
        rehearsalBurst=default;
        marketPreview.Clear(); pendingTailWord=-1;
        FlowRehearsal.Current?.ResetMain();
        ClosePicture();
        if (marketResult != null) Destroy(marketResult.gameObject);
        marketResult = null;
        dwellStart = starBurstStart = phoneCueStart = -1;
        dwellWord = starGazeGroup = -1;
        starCharge = 0;
        properties.SetFloat("_PassingShade",0);
        properties.SetFloat("_PassingSettle",0);
        pointerWake.Clear();
        meshFilter.sharedMesh = mainMesh;
        properties.SetFloat("_RelatedBuild", 0);
        properties.SetFloat("_SourceBlend", 0);
        properties.SetFloat("_ImageDotFormation", 0);
        properties.SetFloat("_WeaveInk", 0);
        properties.SetVector("_MarketBurst", new Vector4(0, 0, 1, -1));
        SetCascade(0, false);
        Advance(Stage.Main, now);
        Apply(0, 1, MainColor, mainPointCount);
    }

    private void RestoreOpening(NavigationBeat beat, float now, bool rebuild = false)
    {
        CloseWordGathering();
        ResetMarketReads();
        RestoreMainMesh(now);
        if (rebuild || openingLandscape == null)
        {
            openingLandscape?.Dispose();
            openingLandscape = new OpeningLandscape(lettering, liveArbor:true);
        }
        if (openingDustMesh == null)
            openingDustMesh = CreateMesh(marketGlyphs, null, 61, lettering: lettering,
                openingSources: openingLandscape.SurfaceGrains);
        bool inWorld = beat == NavigationBeat.Landscape || beat == NavigationBeat.DissolvingLandscape;
        bool dissolving = beat == NavigationBeat.DissolvingLandscape;
        float elapsed = beat == NavigationBeat.Intro ? 0 : OpeningReadyAge + .01f;
        inkStart = now - elapsed;
        openingWaiting = beat == NavigationBeat.Survey;
        openingActivatedAt = inWorld ? now - (dissolving ? releaseWorldAge : 0) : -1;
        openingRoute = inWorld ? openingSurvey.Profile.Route : -1;
        lowerStarted = lowerComplete = dissolving;
        fieldReleaseAt = dissolving ? now : -1;
        openingOption = -1;
        blockedOpeningOption = openingSurvey.Hit(CurrentOpeningEye(), -1);
        focusSince = -1;
        openingHold = 0;
        nextOpeningPageAt = now + .32f;
        properties.SetFloat("_WashPhase", 0);
        properties.SetFloat("_ThoughtAge", -1);
        properties.SetFloat(InkProperty, beat == NavigationBeat.Intro ? 0 : OpeningRestPhase);
        if (inWorld)
        {
            openingLandscape.Select(openingRoute, GetComponent<MarketThoughtChat>(), openingSurvey.Profile);
            meshFilter.sharedMesh = openingDustMesh;
        }
        else if (openingWaiting && openingSurvey.Stage > 0)
            openingLandscape.PreviewFamily(openingSurvey.Profile, GetComponent<MarketThoughtChat>(), elapsed);
        openingLandscape.SetAnswers(openingSurvey.Profile, openingSurvey.Stage);
        meshRenderer.SetPropertyBlock(properties);
    }

    // Rebuild the same picture at the start of its hold, even after its plate dissolved.
    private void RestoreMarketObject(float now)
    {
        ClosePicture();
        ShowBranch(BranchForWord(lastWord), now - FormSeconds);
        if (stage != Stage.Forming) return;
        properties.SetFloat(ProgressProperty, 1);
        Advance(Stage.HoldingObject, now);
        if (!CompanionMode && marketResult == null) PlayMarketResult();
    }

    internal bool GoToPreviousBeat()
    {
        if (!isActiveAndEnabled || mainMesh == null || projectionCamera == null) return false;
        float now = PlaybackNow;
        switch (CurrentNavigationBeat)
        {
            case NavigationBeat.Intro:
                return false;
            case NavigationBeat.Survey:
                if (openingSurvey.MoveBack())
                    RestoreOpening(NavigationBeat.Survey, now, openingSurvey.Stage == 0);
                else RestoreOpening(NavigationBeat.Intro, now, true);
                break;
            case NavigationBeat.Landscape:
                openingSurvey.MoveBack();
                RestoreOpening(NavigationBeat.Survey, now, true);
                break;
            case NavigationBeat.DissolvingLandscape:
            case NavigationBeat.GatheringWords:
                RestoreOpening(NavigationBeat.Landscape, now);
                break;
            case NavigationBeat.MarketChoice:
                if (WordGatheringEnabled)
                {
                    RestoreMainMesh(now);
                    BeginWordGathering(now);
                }
                else RestoreOpening(NavigationBeat.DissolvingLandscape, now);
                break;
            case NavigationBeat.MarketBurst:
                RestoreMainMesh(now);
                lastWord = -1;
                properties.SetFloat("_WashPhase", 1);
                break;
            case NavigationBeat.MarketForming:
                RestoreMainMesh(now);
                BeginWordBurst(lastWord, starBurstCenter, now, notify:false);
                break;
            case NavigationBeat.MarketObject:
                RestoreMainMesh(now);
                ShowBranch(BranchForWord(lastWord), now);
                break;
            case NavigationBeat.MarketDescent:
                CloseBranchFilm();
                RestoreMarketObject(now);
                break;
            case NavigationBeat.MarketFilm:
                CloseBranchFilm();
                ForgetLowerBranch();
                RestoreMarketObject(now);
                BeginDescent(now);
                break;
            case NavigationBeat.MarketPuzzle:
                campPuzzle?.Dispose();
                campPuzzle = null;
                RestoreMarketObject(now);
                break;
            case NavigationBeat.Camp:
                if (campChapter.RewindToPreviousBeat()) return true;
                savedCampHistory = new CampChapter.VisitHistory(campChapter);
                campChapter.enabled = false;
                Destroy(campChapter);
                campChapter = null;
                meshRenderer.enabled = true;
                RestoreMarketObject(now);
                if (WordGatheringEnabled)
                {
                    ForgetLowerBranch();
                    BeginBranchFilm(now);
                }
                else BeginCampPuzzle(now);
                break;
        }
        return true;
    }
    float nextBuildTry; int rebuildLettering;
    readonly GazeDwellAssist marketAssist = new();   // 12/17 머무르면 가까운 생각
    bool EmptyMainWord() { for (int i = 0; i < BranchCount; i++) if (lettering.MainWord(i).Count == 0) return true; return false; }
    private void Update()
    {
        if (mainMesh == null && Application.isPlaying && Time.unscaledTime >= nextBuildTry)
        {   // 12/17: 처음 Build가 글꼴 준비 전이라 실패했으면 위 화면이 통째로 안 그려짐 → 준비될 때까지 다시 시도
            nextBuildTry = Time.unscaledTime + .5f;
            try
            {
                if (lettering != null && rebuildLettering < 6 && EmptyMainWord())
                {   // 12/17: 글꼴 그림판이 비었을 때 만든 글자 묶음은 끝까지 비어 있음 → 새 글꼴로 다시 만든다
                    lettering.Dispose();
                    rebuildLettering++;
                    lettering = new MarketLettering(GetComponent<MarketThoughtChat>());
                    CacheChoiceLetters();
                }
                Build();
            } catch (System.Exception e) { Debug.LogWarning("[위 화면] 다시 만들기 실패: " + e.Message); }
        }
        if (calibrationPauseAt >= 0f || !Application.isPlaying || mainMesh == null || projectionCamera == null) return;
        var keyboard = Keyboard.current;
        if (!CompanionMode && keyboard != null)
        {
            if (keyboard.leftArrowKey.wasPressedThisFrame) GoToPreviousBeat();
            else if (keyboard.rightArrowKey.wasPressedThisFrame) GoToNextBeat();
            else if (keyboard.spaceKey.wasPressedThisFrame) SkipToNextBeat();
        }
        if (campChapter != null) return;

        float now = PlaybackNow;
        if (inkStart < 0f)
            inkStart = now;
        float duration = OpeningDuration;
        if (CompanionMode && CompanionMarketChoiceReady && pendingTailWord<0)
            MarketAssist(BranchAssist.ReadKey(false),now);
        if (openingSurvey.Stage == 0 && WallOpening) openingSurvey.SpreadLandscapes();
        UpdateMarketPointer();
        if (stage == Stage.FallingToFilm)
        {
            float progress = Mathf.Clamp01((now-descentStarted)/DescentSeconds);
            branchFilm?.Paint(0f, System.Array.Empty<MarketMemory>(), currentAge: now-descentStarted,
                scenery:VisitorLandscape);
            if (picture != null) DrawPicture(now,progress);
            else Apply(1f,1f-progress,RelatedColor,branchPointCount);
            if (progress >= (picture != null ? ThoughtGrainFormation.FilmContact : 1f))
                BeginBranchFilm(now, picture != null && progress < 1f);
            return;
        }
        if (stage == Stage.BranchFilm)
        {
            if (picture != null)
            {
                float progress = (now-descentStarted)/DescentSeconds;
                if (progress >= 1f) ClosePicture();
                else DrawPicture(now,progress);
            }
            float close = filmClosingAt < 0 ? 0 : Mathf.Clamp01((now-filmClosingAt)/branchFilm.ClosingSeconds);
            // VisitMemories still owns the whole visit for the puzzle.
            // The result film receives only its own object fixations.
            branchFilm.Paint(now-stageStart,lowerAfterChoice.Readings,close,now-descentStarted,VisitorLandscape);
            if (CompanionCampAllowed && filmClosingAt < 0)
                filmClosingAt = Mathf.Max(now, stageStart + branchFilm.ReadyAt);
            if (close >= 1)
            {
                CloseBranchFilm();
                BeginCampChapter();
            }
            return;
        }
        if (stage == Stage.CampPuzzle)
        {
            Vector2 pointer = cursorWasInside ? ThoughtViewport(cursorPosition) : Vector2.zero;
            if(picture!=null)
            {
                float dissolve=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,1.45f,now-stageStart));
                if(dissolve>=1) ClosePicture();
                else DrawPicture(now,dissolve);
            }
            campPuzzle.Update(now,pointer,cursorWasInside);
            if (campPuzzle.IsReady(now)) BeginCampChapter(true);
            return;
        }
        if (WordGatheringEnabled && openingDustMesh != null && fieldReleaseAt >= 0
            && now - fieldReleaseAt >= LandscapeFadeSeconds)
            BeginWordGathering(now);
        if (wordGathering != null)
        {
            UpdateWordGathering(now);
            return;
        }
        if (openingDustMesh != null && fieldReleaseAt >= 0 && now-fieldReleaseAt >= OpeningTransitionSeconds)
        {
            properties.SetFloat("_WashPhase",1f);
            meshFilter.sharedMesh = mainMesh;
            ReleaseMesh(openingDustMesh);
            openingDustMesh = null;
            FinishLandscape();
        }
        if (fieldReleaseAt < 0 || (WordGatheringEnabled ? openingDustMesh != null : now-fieldReleaseAt < OpeningTransitionSeconds))
        {
            float ink = UpdateOpening(now,duration);
            if (openingDustMesh != null && openingActivatedAt >= 0 && meshFilter.sharedMesh != openingDustMesh)
                meshFilter.sharedMesh = openingDustMesh;
            properties.SetFloat(InkProperty, ink);
            Apply(0f, 1f, MainColor, mainPointCount);
            return;
        }
        properties.SetFloat(InkProperty, 1f);

        float thoughtAge = now-fieldReleaseAt-OpeningTransitionSeconds;
        bool thoughtField = stage == Stage.Main || stage == Stage.InkSpreading;
        bool showWords = thoughtField || stage == Stage.Bursting;
        properties.SetFloat("_ThoughtAge", showWords ? thoughtAge : -1f);
        if (thoughtField) MoveMarketThoughts(thoughtAge);
        bool interruption = UpdatePassingThought(CompanionMarketChoiceReady,Time.unscaledDeltaTime);
        meshRenderer.SetPropertyBlock(properties);
        float age = now - stageStart;
        switch (stage)
        {
            case Stage.Main:
                if (properties.GetFloat("_WashPhase") < 1)
                {
                    if (thoughtAge >= MarketWashAt) BeginInkSpread(now);
                    break;
                }
                if (interruption)
                {
                    dwellStart = -1;
                    dwellWord = -1;
                    break;
                }
                UpdateDwell(now);
                break;
            case Stage.InkSpreading:
                float wetPhase=Mathf.Clamp01(age/WashSeconds);
                SampleWash(wetPhase);
                properties.SetFloat("_WashPhase",wetPhase);
                meshRenderer.SetPropertyBlock(properties);
                if (age >= WashSeconds)
                    Advance(Stage.Main,now);
                break;
            case Stage.Bursting:
                SetCascade(Mathf.Min(age, MarketBurstSeconds), true);
                float born = stageStart + MarketPictureAt;
                if (WordGatheringEnabled && age >= ThoughtFringe.FirstGrains)
                {
                    if (picture == null) PreparePicture(BranchForWord(lastWord), born, true);
                    if (picture.Ready && age < MarketBurstSeconds) DrawPicture(now,0);
                }
                if (age >= MarketBurstSeconds)
                {
                    properties.SetVector("_MarketBurst", new Vector4(starBurstCenter.x, starBurstCenter.y, 1f, -1f));
                    ShowBranch(BranchForWord(lastWord), picture != null && picture.Ready ? born : now);
                }
                break;
            case Stage.Forming:
                float formation=Mathf.Clamp01(age/FormSeconds);
                if(picture!=null)
                {
                    properties.SetFloat(ProgressProperty,formation);
                    DrawPicture(now,0);
                }
                else
                {
                    SetCascade(MarketBurstSeconds+age,true);
                    properties.SetFloat("_TransferThoughtAge",transferThoughtAge+age);
                    Apply(formation,1f,RelatedColor,branchPointCount);
                }
                if (age >= FormSeconds)
                {
                    PlayMarketResult();
                    Advance(Stage.HoldingObject, stageStart + FormSeconds);
                }
                break;
            case Stage.HoldingObject:
                float hold = SculptureHold;
                if(picture!=null) DrawPicture(now,0);
                else
                {
                    SetCascade(MarketBurstSeconds+FormSeconds,true);
                    properties.SetFloat("_Shed",Mathf.Clamp01(age/hold));
                    Apply(1f,1f,RelatedColor,branchPointCount);
                }
                if (age >= hold && WordGatheringEnabled)
                    BeginDescent(now);
                else if (age >= hold && (!CompanionMode || CompanionCampAllowed))
                    BeginCampPuzzle(now);
                break;
            case Stage.RestoringMain:
                Apply(0f, Mathf.SmoothStep(0f, 1f, age / 0.65f), MainColor, mainPointCount);
                if (age >= 0.65f)
                    Advance(Stage.Main, now);
                break;
        }
        if (stage == Stage.Main || stage == Stage.Bursting) UpdateMarketStars(now);
        if (marketWeave != null)
        {
            float morph = properties.GetFloat(ProgressProperty);
            float release = stage switch {
                Stage.Bursting => Mathf.Clamp01((now-starBurstStart)/MarketBurstSeconds)*.73f,
                Stage.Forming => .73f+.27f*Mathf.Clamp01(morph/.35f),
                Stage.HoldingObject or Stage.CampPuzzle => 1, _ => 0
            };
            float ink = Mathf.SmoothStep(0,1,thoughtAge/3f)*(1-Mathf.SmoothStep(0,1,release));
            properties.SetFloat("_WeaveInk",ink);
            if (ink>.001f || WallMarketPage)
            {
                // Re-entering a chapter may create a fresh material block without
                // rendering the opening. Never sample four clamped corner pixels.
                UpdatePaperFrame();
                Vector2 eye = ThoughtViewport(cursorPosition);
                eye.y=1-eye.y;
                // The approach clip still runs inside mart/choose. Wait for the
                // actual tail page, including the pause on the last film frame.
                bool travel=WallMarketPage && !interruption;
                marketWeave.Render(now,gazeFlow,eye,cursorWasInside,lastWord,release,marketPreview,
                    openingSurvey != null && openingSurvey.Completed ? openingSurvey.Profile : default,travel,WallMarketPage);
                properties.SetTexture("_WeaveMap",marketWeave.Surface);
                BindMarketRoom();
            }
        }
        meshRenderer.SetPropertyBlock(properties);
    }

    private void Advance(Stage next, float now)
    {
        stage = next;
        if (next == Stage.RestoringMain)
        {
            properties.SetFloat("_WashPhase", 1f);
            SetCascade(0f, false);
        }
        if (next == Stage.Forming || next == Stage.Main) properties.SetFloat("_Shed", 0f);
        meshRenderer.SetPropertyBlock(properties);
        stageStart = now;
    }

    private void BeginDescent(float now)
    {
        descentStarted = now;
        if (picture is ProjectedGrainPicture grains && FilmScreen)
        {
            FilmScreen.ShowFallingInk(grains.StartDescent());
            // Open the current behind the falling picture without collecting
            // anything from the frozen frame or starting the film early.
            branchFilm = new MarketWordGathering(projectionCamera,gameObject.layer,lettering,FilmScreen,withObjects:true);
            DrawPicture(now,0);
        }
        Advance(Stage.FallingToFilm,now);
    }

    private void BeginBranchFilm(float now, bool finishDescent = false)
    {
        if (!finishDescent) ClosePicture();
        meshFilter.sharedMesh = null;
        if (branchFilm == null)
        {
            descentStarted = now;
            branchFilm = new MarketWordGathering(projectionCamera,gameObject.layer,lettering,FilmScreen,withObjects:true);
        }
        filmClosingAt = -1;
        CompanionCampAllowed = false;
        Advance(Stage.BranchFilm,now);
    }

    private void CloseBranchFilm()
    {
        branchFilm?.Dispose();
        branchFilm = null;
        filmClosingAt = -1;
    }

    private void BeginCampPuzzle(float now)
    {
        int branch = BranchForWord(lastWord);
        campPuzzle = new CampThoughtPuzzle(projectionCamera,gameObject.layer,lettering,
            lastWord,branch,VisitMemories(),now);
        meshFilter.sharedMesh=null;
        Advance(Stage.CampPuzzle,now);
    }

    private void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint) return;
        if (WallOpening && calibrationPauseAt < 0 && openingLandscape.Texture)
        {
            // Keep the last landscape visible right through the handoff.
            var saved = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),openingLandscape.Texture,ScaleMode.StretchToFill,false);
            GUI.color = saved;
        }
        if (campChapter == null && projectionCamera && WordGatheringEnabled && wordGathering == null &&
            (stage == Stage.Main || WallMarketPage) && fieldReleaseAt >= 0)
        {
            Rect view = projectionCamera.pixelRect;
            var oldMatrix = GUI.matrix;
            int depth = GUI.depth;
            try
            {
                GUI.depth = -15;
                bool full=WallMarketPage && VisitorLandscape.Wall;
                if(full)
                {
                    VisitorLandscape.Aperture.PaintWords(VisitorLandscape,FilmScreen,mainMesh,
                        particleMaterial,properties,properties.GetVector("_OpeningFrame"));
                    view=new Rect(0,0,Screen.width,Screen.height);
                }
                GUI.matrix=FilmAperture.Layout(view);
                if (CompanionMarketChoiceReady && marketEvent>=0) passingThoughts.Paint(marketEventAge,full);
                marketPreview.Paint(PlaybackNow,full,full ? VisitorLandscape : null);
            }
            finally { GUI.matrix = oldMatrix; GUI.depth = depth; }
        }
        if (campChapter==null && WallMarketFlight)
        {
            var image=(MarketPicture)picture;
            int depth=GUI.depth;
            GUI.depth=-15;
            try { VisitorLandscape.Aperture.PaintFlight(VisitorLandscape,image.Layer,image.Age,WallMarketPage); }
            finally { GUI.depth=depth; }
        }
        if (campChapter == null && fieldReleaseAt >= 0 &&
            !WordGatheringEnabled &&
            (stage == Stage.Main || stage == Stage.InkSpreading || stage == Stage.Bursting))
        {
            float now=PlaybackNow;
            float clock=now-fieldReleaseAt;
            float exit=stage==Stage.Bursting ? Mathf.SmoothStep(0,1,(now-stageStart)/MarketBurstSeconds) : 0;
            marketEntrance.Paint(projectionCamera,clock,exit,overThoughts:clock>=OpeningTransitionSeconds);
        }
        if(openingWaiting && projectionCamera!=null){
            if(FlowRehearsal.Current != null && (WallOpening || FlowRehearsal.UsingEyes || RehearsalReleasing))
            {
                FlowRehearsal.Current?.PaintQuestion(projectionCamera,openingSurvey,openingOption,
                    Mathf.Clamp01(openingHold/OpeningHoldSeconds),rehearsalBurst.Progress(PlaybackNow));
                return;
            }
            openingLandscape?.PaintQuestion(projectionCamera,openingSurvey,openingOption,Mathf.Clamp01(openingHold/OpeningHoldSeconds));
            return;
        }

    }

    private void BeginCampChapter(bool blendArrival=false)
    {
        ClosePicture();
        if (marketResult != null) Destroy(marketResult.gameObject);
        marketResult = null;
        var arriving = blendArrival ? campPuzzle : null;
        if (!blendArrival) campPuzzle?.Dispose();
        campPuzzle = null;
        campChapter = gameObject.AddComponent<CampChapter>();
        campChapter.ExhibitionLinks = campLinks;
        if (WordGatheringEnabled)
        {
            campChapter.FilmScreen = FilmScreen;
            campChapter.ChoiceDwellSeconds = ThoughtFringe.ExhibitionDwell;
            campChapter.ShowChoiceWave = false;
        }
        campChapter.Begin(GetComponent<MarketThoughtChat>()?.Answer(3), BranchForWord(lastWord), campResultClips,
            projectionCamera, lettering, useMouse, gazeFlow, openingRoute, openingSurvey.Profile,
            enterFromSorting:true,scenery:selectedScenery);
        campChapter.SuppressMouseForGaze = suppressMouseForGaze;
        campChapter.ArrivingMemories=arriving;
        savedCampHistory?.RestoreInto(campChapter);
        savedCampHistory = null;
        meshFilter.sharedMesh = mainMesh;
        ReleaseMesh(branchMesh);
        branchMesh = null;
        campChapter.SetExternalPointer(externalViewport, externalValid);
        CompanionCampStarted?.Invoke(campChapter);
        meshRenderer.enabled = false;
    }

    const int WashCapacity = 14;
    readonly Vector4[] washDrops = new Vector4[WashCapacity];
    int washCount;
    float lastDropPhase;
    Vector2 lastDrop;

    // Positions and birth phases are retained for the whole wash. Returning to
    // an earlier position adds wet pigment without moving the previous stain.
    private void SampleWash(float phase)
    {
        if(washCount>=WashCapacity) return;
        Vector2 point=cursorWasInside ? (Vector2)projectionCamera.WorldToViewportPoint(
            transform.TransformPoint(cursorPosition)) : new Vector2(.48f,.51f);
        if(washCount>0 && (!cursorWasInside || phase-lastDropPhase<.048f ||
            ((point-lastDrop).sqrMagnitude<.0029f && phase-lastDropPhase<.21f))) return;
        float variation=Mathf.Repeat(washCount*.618034f+.31f,1);
        washDrops[washCount++]=new Vector4(Mathf.Clamp01(point.x),Mathf.Clamp01(point.y),phase,variation);
        properties.SetVectorArray("_WashDrops",washDrops);
        properties.SetFloat("_WashCount",washCount);
        lastDrop=point;
        lastDropPhase=phase;
    }

    private void BeginInkSpread(float now)
    {
        dwellWord = -1;
        dwellStart = -1;
        washCount=0;
        SampleWash(0);
        Advance(Stage.InkSpreading, now);
    }

    private Vector2 MarketGazePoint(Rect word, Vector3 pointer)
    {
        Vector2 gaze = ThoughtViewport(pointer);
        var uv = new Vector2(Mathf.Clamp(gaze.x,word.xMin,word.xMax),
            1-Mathf.Clamp(gaze.y,word.yMin,word.yMax));
        return ViewportOnPaper(uv,out Vector3 anchor) ? (Vector2)anchor : (Vector2)pointer;
    }

    private void UpdateMarketPointer()
    {
        float dt = Mathf.Max(Time.unscaledDeltaTime, .001f);
        cursorOnWall = UsesWallPointer;
        bool inside = ReadPointer(out Vector3 pointer);
        Vector2 uv = inside ? (Vector2)projectionCamera.WorldToViewportPoint(transform.TransformPoint(pointer)) : Vector2.zero;
        bool sculpture = stage == Stage.HoldingObject ||
            (stage == Stage.Forming && properties.GetFloat(ProgressProperty) > .45f);
        gazeFlow.Update(uv,inside,dt,sculpture);
        gazeFlow.Bind(properties);
        Vector2 targetVelocity = inside && cursorWasInside
            ? Vector2.ClampMagnitude(((Vector2)pointer - cursorPosition) / dt, 24f)
            : Vector2.zero;
        if (inside) cursorPosition = pointer;
        cursorWasInside = inside;
        cursorVisibility = Mathf.Lerp(cursorVisibility, inside ? 1f : 0f, 1f - Mathf.Exp(-16f * dt));
        cursorVelocity = Vector2.Lerp(cursorVelocity, targetVelocity, 1f - Mathf.Exp(-13f * dt));
        properties.SetVector("_MarketPointer", new Vector4(cursorPosition.x, cursorPosition.y, cursorVisibility, 0f));
        properties.SetVector("_MarketCursorVelocity", cursorVelocity);
        properties.SetVectorArray("_PointerWake",pointerWake.Update(cursorPosition,inside,1.12f));
        properties.SetVectorArray("_PointerWakeDirection",pointerWake.Directions);
    }

    private void UpdateMarketStars(float now)
    {
        bool focused = stage==Stage.Main && dwellWord>=0;
        properties.SetFloat("_ReadMain",focused ? dwellWord : -1);
        properties.SetFloat("_TailBloomAge",marketPreview.BloomAge(now));
        properties.SetFloat("_ReadingHubScale",ThoughtFringe.HubScale);
        float reading=focused ? ReadingProgress(now) : 0;
        properties.SetFloat("_ReadInflate",focused ? marketPreview.Inflation(reading,now) : 0);
        properties.SetFloat("_ReadBlur",focused ? marketPreview.Defocus(reading) : 0);
        if (focused)
        {
            var paper=FieldBounds(dwellWord);
            properties.SetVector("_ReadCenter",new Vector4(paper.center.x,paper.center.y,paper.extents.x,paper.extents.y));
        }
        float phoneCue = phoneCueStart < 0f ? 0f : Mathf.Clamp01(1f - (now - phoneCueStart) / .55f);
        properties.SetFloat("_MarketPhoneCue", phoneCue);
        int focusGroup = marketPreview.Active==null ? dwellWord : -1;
        float progress = 0f;
        if (focusGroup >= 0)
        {
            if (cursorWasInside) starTarget = MarketGazePoint(ThoughtViewportBounds(DriftingBounds(dwellWord)), cursorPosition);
            progress = ReadingProgress(now);
        }
        if (focusGroup != starGazeGroup) starCharge = 0f;
        starGazeGroup = focusGroup;
        starCharge = Mathf.Lerp(starCharge, progress, 1f - Mathf.Exp(-11f * Time.unscaledDeltaTime));
        properties.SetVector("_MarketGaze", new Vector4(starTarget.x, starTarget.y, starCharge, focusGroup));
        float burst = stage == Stage.Bursting ? Mathf.Clamp01((now - starBurstStart) / MarketBurstSeconds) : 1f;
        properties.SetVector("_MarketBurst", new Vector4(starBurstCenter.x, starBurstCenter.y, burst, lastWord));
    }

    private void EnsureMarketType()
    {
        if(marketType!=null)return;
        marketType=new CampDotType(lettering,null);
        marketTailInk=ThoughtFringe.CreateMaterial();
    }

    private void ResetPassingThought()
    {
        marketEvent=-1;
        marketEventAge=-MarketInterruptAt;
    }

    private void ArrangeMarketEvent(int row)
    {
        EnsureMarketType();
        var occupied=new Rect[thoughtOffsets.Length];
        for(int i=0;i<occupied.Length;i++)
            occupied[i]=ThoughtViewportBounds(DriftingBounds(i));
        passingThoughts.Arrange(false,row,marketType,occupied);
    }

    private bool ReadingMarketThought()
    {
        if (dwellWord >= 0 || marketPreview.Active != null || marketPreview.Assist.Active) return true;
        // The event clock runs before UpdateDwell. Protect a new gaze landing
        // this frame too, including the five non-selectable captions.
        if (!cursorWasInside) return false;
        float margin = dwellRadius + .10f;
        for (int i = 0; i < thoughtOffsets.Length; i++)
        {
            Bounds bounds = DriftingBounds(i);
            if (bounds.size.x > 0 && bounds.SqrDistance(cursorPosition) <= margin * margin) return true;
        }
        return false;
    }

    private bool UpdatePassingThought(bool allowed,float delta)
    {
        if(allowed && marketEventAge<PassingThoughts.MarketDuration)
        {
            // A stall or application resume must not skip the opening or the quiet gap.
            marketEventAge=Mathf.Min(PassingThoughts.MarketDuration,marketEventAge+Mathf.Clamp(delta,0f,.1f));
            if(marketEvent<0 && marketEventAge > -MarketQuietSeconds && ReadingMarketThought())
                marketEventAge=-MarketQuietSeconds;
            if(marketEvent<0 && marketEventAge>=0 && lettering!=null)
            {
                marketEventAge=0f;
                marketEvent=PassingThoughts.TakeMarket();
                ArrangeMarketEvent(marketEvent);
                SignalInterruption(marketEvent);   // 12/15 소리
            }
        }
        float t=marketEventAge;
        bool active=allowed && marketEvent>=0 && t<PassingThoughts.MarketDuration;
        float shade=active ? Mathf.SmoothStep(0,1,t/.47f)*Mathf.SmoothStep(0,1,(PassingThoughts.MarketDuration-t)/1.06f) : 0;
        properties.SetFloat("_PassingShade",shade);
        properties.SetFloat("_PassingSettle",allowed ? Mathf.SmoothStep(0,1,(t+.57f)/1.31f) : 0);
        // Do not begin a new dwell in the few frames before the impact.
        return active && MarketImpact;
    }

    private bool MarketImpact => marketEvent>=0 && marketEventAge<(marketEvent==0 ? .82f : .18f)+1.48f;

    private float DwellDuration => WordGatheringEnabled ? ThoughtFringe.ExhibitionDwell : Mathf.Max(7.2f, dwellSeconds);
    private float ReadingProgress(float now) => dwellStart < 0 ? 0 : Mathf.Clamp01((now-dwellStart)/DwellDuration);

    private readonly Rect[] marketInk=new Rect[BranchCount+6];
    private void MeasureMarketChoices()
    {
        for(int i=0;i<marketInk.Length;i++)
        {
            marketInk[i]=IsMarketChoice(i) ? ThoughtViewportBounds(DriftingBounds(i)) : default;
            if(WallChoice) marketInk[i]=ThoughtFringe.OnWall(marketInk[i]);
        }
    }

    private ThoughtFringe.MainTarget MarketTarget(int i,bool eyes,float now)
    {
        float swell=eyes && i==dwellWord ? marketPreview.Inflation(ReadingProgress(now),now) : 0;
        float radius=dwellRadius+(i==dwellWord ? .22f : .10f);
        var mousePad=new Vector2(radius/Mathf.Max(.01f,uvRight.magnitude),radius/Mathf.Max(.01f,uvUp.magnitude));
        return new ThoughtFringe.MainTarget(marketInk,i,swell,eyes,mousePad);
    }

    internal bool AssistingChoice => campChapter ? campChapter.AssistingChoice : marketPreview.Assist.Active;

    private void CancelMarketAssist()
    {
        if (!marketPreview.CancelAssist()) return;
        dwellWord=-1;
        dwellStart=dwellLastSeen=-1;
    }

    private void MarketAssist(Key key,float now)
    {
        if (key==Key.Backspace) { CancelMarketAssist(); return; }
        if (key==Key.None || pendingTailWord>=0 || !CompanionMarketChoiceReady || MarketImpact) return;
        if (marketPreview.Active!=null) { marketPreview.AssistTail(key,now,false); return; }
        int word=BranchAssist.Main(key,false,dwellWord);
        if (!IsMarketChoice(word) || !MarketReadable(word) || marketLabels[word]==null) return;
        marketPreview.Assist.Start(word,dwellWord,ReadingProgress(now)*DwellDuration,now,false,false);
    }

    private void UpdateDwell(float now)
    {
        int word = -1;
        // All approach_first clips, including the cat photo, must clear before tails arrive.
        if(pendingTailWord>=0)
        {
            if(CompanionTailGate==null || CompanionTailGate(pendingTailWord))
            {
                dwellWord=pendingTailWord;
                pendingTailWord=-1;
                StartMarketPreview(now, fromFilm:true);
            }
            return;
        }
        if(WallChoice && VisitorLandscape.OpenAmount<.86f && !marketPreview.Assist.Active) return;
        bool inside = ReadPointer(out Vector3 position);
        if(marketPreview.Active!=null)
        {
            Vector2 at=inside ? ThoughtViewport(position) : new Vector2(-1,-1);
            if(marketPreview.ReadTail(at,now,out int row))
                CommitMarketTail(row,now);
            return;
        }
        var assist=marketPreview.Assist;
        if (assist.Active)
        {
            bool changed=dwellWord!=assist.Target;
            dwellWord=assist.Target;
            bool done=assist.Advance(now,DwellDuration);
            dwellStart=now-assist.Held;
            if (changed) CompanionMartHover?.Invoke(dwellWord,BranchForWord(dwellWord));
            if (done)
            {
                assist.Clear();
                LockMarketMain(now);
            }
            return;
        }
        // A readable caption takes priority over a nearby choice's padded hit area.
        if (inside && AmbientAt(position) < 0)
        {
            MeasureMarketChoices();
            Vector2 pointer=ThoughtViewport(position);
            for (int i = 0; i < marketInk.Length; i++)
            {
                if (marketInk[i].width<=0 || !MarketReadable(i)) continue;
                if (!MarketTarget(i,FlowRehearsal.UsingEyes,now).Contains(pointer)) continue;
                word=i;
                break;
            }
            // 12/17 사용자: 문구 근처 한곳에 1.2초 이상 머물면 가장 가까운 생각을 고름 (판정 범위를 넓히는 대신). 시선 모드만
            if (FlowRehearsal.UsingEyes && word<0)   // 12/18: 풍경 질문처럼 가까운 생각 (칸 1.25배 안, 애매하면 안 셈)
                word=GazeDwellAssist.Closest(marketInk.Length,k=>MarketTarget(k,true,now).Area,k=>marketInk[k].width>0 && MarketReadable(k) && IsMarketChoice(k),pointer,dwellWord);
            if (FlowRehearsal.UsingEyes)
            {
                bool still=marketAssist.Still(pointer,now,GazeDwellAssist.Tol(WallChoice ? new Vector2(Screen.width,Screen.height) : projectionCamera.pixelRect.size));
                if (word<0 && still)
                    word=GazeDwellAssist.Nearest(marketInk.Length,k=>marketInk[k],k=>marketInk[k].width>0 && MarketReadable(k) && IsMarketChoice(k),marketAssist.Center,FlowRehearsal.AssistRadius);   // 12/17 튄 점이 아니라 모인 곳 기준
            }
        }
        else marketAssist.Reset();

        if(FlowRehearsal.UsingEyes)
        {
            int old=dwellWord;
            bool locked=FlowRehearsal.Current.ReadMain(word==lastWord?-1:word,out dwellWord,out float held);
            dwellStart=dwellWord<0?-1:now-held;
            if(word<0 && dwellWord<0 && stage==Stage.Main)lastWord=-1;
            if(dwellWord>=0 && dwellWord!=old) CompanionMartHover?.Invoke(dwellWord,BranchForWord(dwellWord));
            if(locked && dwellWord>=0) LockMarketMain(now);
            return;
        }
        if (word < 0 || word == lastWord)
        {
            if (word < 0 && dwellStart >= 0f && now - dwellLastSeen < .18f)
            {
                dwellStart+=Mathf.Min(Time.unscaledDeltaTime,.18f);
                return;
            }
            dwellStart = -1f;
            dwellWord = -1;
            if (word < 0 && stage == Stage.Main)
                lastWord = -1;
            return;
        }

        if (dwellStart < 0f || word != dwellWord || now-dwellLastSeen>.25f)
        {
            dwellWord = word;
            dwellStart = now;
            CompanionMartHover?.Invoke(word, BranchForWord(word));
        }
        dwellLastSeen = now;
        if (ReadingProgress(now) >= 1f)
            LockMarketMain(now);
    }

    private void CommitMarketTail(int row,float now)
    {
        int word=marketPreview.Word;
        if(word<0 || (uint)row>=marketTailIds[word].Length) return;
        string id=marketTailIds[word][row];
        if(SelectedMarketTail!=id) savedCampHistory=null;
        SelectedMarketTail=id;
        BeginWordBurst(word,MarketPaper(ThoughtFringe.Hub),now);
    }

    private bool MarketReadable(int index)
    {
        float arrival = index < BranchCount ? .18f+3.95f*Mathf.Repeat(index*.618034f,1) : .22f+.79f*(index-BranchCount);
        if (WordGatheringEnabled) arrival = ThoughtFringe.Cue(index);
        if (WallChoice) return properties.GetFloat("_ThoughtAge") >= arrival + ThoughtFringe.GatherSeconds;
        return properties.GetFloat("_ThoughtAge") >= arrival + (WordGatheringEnabled ? 2.85f : 2.28f);
    }

    private int AmbientAt(Vector3 point)
    {
        if (lettering == null) return -1;
        // Both inputs follow the same five captions as they drift on the wider page.
        for (int i = 0; i < lettering.Ambient.Length; i++)
        {
            var box = DriftingBounds(BranchCount + i);
            if (box.size.x > 0 && Mathf.Abs(point.x-box.center.x) <= box.extents.x + .035f &&
                Mathf.Abs(point.y-box.center.y) <= (box.extents.y + .075f)*(WallChoice ? .5f : 1f) && MarketReadable(BranchCount+i)) return i;
        }
        return -1;
    }

    internal bool CanShowMarketMemory => CompanionMarketChoiceReady && lettering != null &&
        calibrationPauseAt < 0 && marketPreview.Active == null && dwellWord < 0 &&
        (marketEvent < 0 || marketEventAge >= PassingThoughts.MarketDuration);

    internal int HoveredMarketCaption() =>
        CanShowMarketMemory && ReadPointer(out Vector3 point) ? AmbientAt(point) : -1;

    internal Vector4 MemoryLayout(Vector4[] text)
    {
        for (int i = 0; i < thoughtOffsets.Length; i++)
        {
            Bounds b = DriftingBounds(i);
            text[i] = new Vector4(b.center.x,b.center.y,b.extents.x,b.extents.y);
        }
        // Derive the stage from the active camera even when entering by chapter skip.
        if (!ViewportOnPaper(Vector2.zero,out var bl) || !ViewportOnPaper(Vector2.one,out var tr))
            return properties.GetVector("_OpeningFrame");
        return new Vector4(bl.x,bl.y,tr.x,tr.y);
    }

    internal bool ReadPointer(out Vector3 position)
    {
        position = default;
        if (!projectionCamera) return false;
        if (marketPreview.Assist.Active)
        {
            int target=marketPreview.Assist.Target;
            if (marketPreview.Active==null) { position=DriftingBounds(target).center; return true; }
            Vector2 at=marketPreview.Active.CenterAt(target);
            return ViewportOnPaper(new Vector2(at.x,1-at.y),out position);
        }
        Vector2 viewport = externalViewport;
        if (!externalValid && useMouse && !suppressMouseForGaze)
        {
            if (!Application.isFocused || Mouse.current == null)
                return false;
            Vector2 pixel = Mouse.current.position.ReadValue();
            if(UsesWallPointer)
                return FlowRehearsal.WallPoint(pixel,out viewport) && ViewportOnPaper(viewport,out position);
            if (!projectionCamera.pixelRect.Contains(pixel))
                return false;
            viewport = (Vector2)projectionCamera.ScreenToViewportPoint(pixel);
        }
        else if (!externalValid || viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f)
        {
            return false;
        }

        return ViewportOnPaper(viewport,out position);
    }

    private void UpdatePaperFrame()
    {
        if (ViewportOnPaper(Vector2.zero,out var lo) && ViewportOnPaper(Vector2.one,out var hi)
            && hi.x>lo.x && hi.y>lo.y)
            properties.SetVector("_OpeningFrame",new Vector4(lo.x,lo.y,hi.x,hi.y));
    }

    private bool ViewportOnPaper(Vector2 viewport, out Vector3 position)
    {
        position = default;
        Ray ray = projectionCamera.ViewportPointToRay(viewport);
        var plane = new Plane(transform.forward, transform.position);
        if (!plane.Raycast(ray, out float distance))
            return false;
        position = transform.InverseTransformPoint(ray.GetPoint(distance));
        return true;
    }

    private void Apply(float progress, float visibility, Vector4 color, int pointCount)
    {
        properties.SetFloat("_MainStroke", meshFilter.sharedMesh == mainMesh ? visibility : 0f);
        properties.SetFloat(ProgressProperty, progress);
        float grains = meshFilter.sharedMesh == branchMesh
            ? branchMesh.vertexCount * .25f - 1f - MarketFormationStarCount - (lettering?.WordAreas.Length ?? 0)
            : DotCount;
        properties.SetFloat(GlyphOpacityProperty, 6.3f * pointCount / Mathf.Max(1f,grains));
        properties.SetFloat(RevealProperty, visibility);
        properties.SetVector(ColorProperty, color);
        meshRenderer.SetPropertyBlock(properties);
    }

    private static float Unit(System.Random random) => (float)random.NextDouble();
    private static float Signed(System.Random random) => Unit(random) * 2f - 1f;
}
}
