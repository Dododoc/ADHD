// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class UpperProjectionParticles
{
    internal int ReadingWord => dwellWord;
    internal float ReadingSeconds => ReadingProgress(PlaybackNow) * DwellDuration;
}

internal sealed partial class CampChapter
{
    internal int ReadingWord => focus;
    internal float ReadingSeconds => focusAge;
}

public sealed partial class OriginalMediaArtFlow
{
    // Only the two upper thought fields have a score. Reading a side thought
    // can pause the dwell clock without committing the word.
    internal int SoundFocus(out float age)
    {
        age = 0;
        if (!gatherWordsAfterLandscape || CalibrationPaused || !art || !lower || !lower.IsHolding || playingCuts)
            return 0;
        if (Phase == "mart/choose" && art.CompanionMarketChoiceReady && art.HasMarketChoiceFocus)
        {
            age = art.ReadingSeconds;
            return art.ReadingWord + 1;
        }
        if (Phase == "camp/choose" && camp && camp.IsChoosing && camp.HasChoiceFocus)
        {
            age = camp.ReadingSeconds;
            return -(camp.ReadingWord + 1);
        }
        return 0;
    }

    // Positive keys belong to the market, negative keys to camp. Both clips
    // are five seconds long, with their release inside the original dwell.
    AudioClip marketGlass, campEmbers;
    AudioSource wordSound;
    int soundingWord;
    float previousAge;
    bool readingPaused;

    void StopWordSound()
    {
        if (soundingWord != 0 && wordSound) wordSound.Stop();
        soundingWord = 0;
        readingPaused = false;
    }

    void UpdateWordSound()
    {
        int word = SoundFocus(out float age);
        if (word == 0 || !wordSound) { StopWordSound(); return; }
        if (word != soundingWord || age < previousAge - .08f)
        {
            StopWordSound();
            wordSound.clip = word > 0 ? marketGlass : campEmbers;
            if (!wordSound.clip) return;
            soundingWord = word;
            previousAge = age;
            wordSound.time = Mathf.Min(age, wordSound.clip.length - .01f);
            wordSound.volume = 1f;
            wordSound.Play();
            return;
        }

        // Don't play the closing accent while the visitor explores a tail.
        bool reading = age <= previousAge;
        previousAge = age;
        if (reading)
        {
            wordSound.volume = Mathf.MoveTowards(wordSound.volume, 0f, Time.unscaledDeltaTime * 24f);
            if (wordSound.volume == 0 && !readingPaused)
            {
                wordSound.Pause();
                readingPaused = true;
            }
            return;
        }
        if (readingPaused)
        {
            wordSound.time = Mathf.Min(age, wordSound.clip.length - .01f);
            wordSound.UnPause();
            readingPaused = false;
        }
        wordSound.volume = Mathf.MoveTowards(wordSound.volume, 1f, Time.unscaledDeltaTime * 18f);
    }

    void OnDisable() => StopWordSound();

    [Min(0f)]
    [SerializeField] float branchIdleSeconds = 25f;

    bool showLowerLink, trackingBranchIdle, hadBranchPointer;
    Vector3 lastBranchPointer;
    float branchIdleAge;
    GUIStyle lowerLinkStyle;
    Material wall;

    // Limit zooms, cut dissolves and captions to the same 16:9 rectangle as gaze input.
    void Awake()
    {
        if (!lower) return;
        if (gatherWordsAfterLandscape)
        {
            lower.HideDevelopmentLabels();
            marketGlass = Resources.Load<AudioClip>("FlowFinalMarketGlass");
            campEmbers = Resources.Load<AudioClip>("FlowFinalCampEmbers");
            wordSound = gameObject.AddComponent<AudioSource>();
            wordSound.playOnAwake = false;
            wordSound.loop = false;
            wordSound.spatialBlend = 0f;
        }
        if (!lower.TryGetComponent<UnityEngine.UI.RectMask2D>(out _))
            lower.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
        var shader = Resources.Load<Shader>("FlowFinalDustLight");
        if (shader && shader.isSupported) wall = new Material(shader) { hideFlags=HideFlags.DontSave };
    }

    // One continuous ground for the entire wall. The upper projection is light
    // drawn on black, so its radiance adds to the ground in the same pass.
    internal static void PaintWall(Material baseLight, int width, int height)
    {
        const float inset = ADHD.Output.ExhibitionOutput.FilmInset;
        float feather = 128f * height / ADHD.Output.ExhibitionOutput.WallHeight;
        float strip = Mathf.Min(.5f * width, Mathf.Ceil(width * inset + feather));
        // Both strips use absolute wall coordinates. Skip the fully transparent
        // middle of the overlay without changing the camera or movie rectangle.
        baseLight.SetVector("_Wall",new Vector4(width,height,inset,feather));
        Graphics.DrawTexture(new Rect(0,0,strip,height),Texture2D.whiteTexture,baseLight,2);
        Graphics.DrawTexture(new Rect(width-strip,0,strip,height),Texture2D.whiteTexture,baseLight,2);
    }

    partial void NotifyLowerCutComplete(string cutId);

    void WaitScreen(string cutId)
    {
        lower.Hold(cutId);
        lower.SetDim(true);
    }

    void PreloadMarketApproach(int word, int branch)
    {
        if (Phase == "mart/choose") lower.Preload(Items(MarketInitialFor(word, branch)["approach"]));
    }

    void BreakLowerFixation(string cutId)
    {
        StopWordSound();
        if (!art) return;
        if(gatherWordsAfterLandscape && Phase=="mart/result" && (cutId=="C0-1" || cutId=="C0-2"))
        {
            lower.ClearLand();
            art.CampArrivalFilm?.EnterCamp();
        }
        art.CampArrivalFilm?.CampTrail.BreakFixation();
        campFilmWords?.CampTrail.BreakFixation();
        art.ObserveLower(default, Phase == "mart/approach" || Phase == "mart/result");
    }

    void ResetBranchIdle()
    {
        trackingBranchIdle = hadBranchPointer = false;
        branchIdleAge = 0f;
    }

    void UpdateBranchIdle()
    {
#if UNITY_EDITOR
        if (FlowRehearsal.Enabled) { ResetBranchIdle(); return; }
#endif
        if (!art || AutoPilot || branchIdleSeconds <= 0f) { ResetBranchIdle(); return; }
        bool market = Phase == "mart/choose" && art.CurrentNavigationBeat == UpperProjectionParticles.NavigationBeat.MarketChoice
            && art.CompanionMarketChoiceReady;
        bool camping = (Phase == "camp/choose" || Phase == "camp/approach") &&
            !playingCuts && camp && camp.IsChoosing;
        if (!market && !camping) { ResetBranchIdle(); return; }

        bool onUpper = art.ReadPointer(out Vector3 pointer);
        bool repeated = trackingBranchIdle && onUpper == hadBranchPointer;
        bool holdingAChoice = market ? art.HasMarketChoiceFocus : camp.HasChoiceFocus;
        if (!repeated || holdingAChoice ||
            (onUpper && (pointer - lastBranchPointer).sqrMagnitude > .0036f))
        {
            lastBranchPointer = pointer;
            branchIdleAge = 0f;
        }
        else branchIdleAge += Time.unscaledDeltaTime;
        trackingBranchIdle = true;
        hadBranchPointer = onUpper;
        if (branchIdleAge < branchIdleSeconds) return;
        ResetBranchIdle();
        if (market) art.CompanionChooseIdleMarket();
        else camp.CompanionChooseIdleCamp();
    }

    Texture2D endingDust;
    RenderTexture endingField;
    CommandBuffer endingDraw;
    float currentAge, currentLight;

    void UpdateEndingCurrent()
    {
        // Keep the same quiet current across the change from held hub to film.
        bool dissolving = camp && (Phase == "camp/choose" || Phase == "camp/approach" || Phase == "camp/result")
            && camp.ResultFormationAge >= ThoughtGrainFormation.WallFlightSeconds;
        if (!dissolving && Phase != "ending" && Phase != "diary")
        {
            if (endingField) ReleaseEndingField();
            currentAge = currentLight = 0f;
            return;
        }
        // One animation clock across the paused shot, contact, film and diary.
        currentAge = dissolving ? camp.ResultFormationAge - ThoughtGrainFormation.WallFlightSeconds
                                : currentAge + Time.deltaTime;
        float light = Phase == "diary" ? .09f : .43f;
        currentLight = Mathf.MoveTowards(currentLight, light, Time.deltaTime * .4f);
    }

    void ReleaseEndingField()
    {
        endingDraw?.Release();
        endingDraw = null;
        if (!endingField) return;
        endingField.Release();
        Destroy(endingField);
        endingField = null;
    }

    void DrawEndingCurrent()
    {
        if (!wall || currentAge <= 0f) return;
        int width = Screen.width, height = Screen.height/2;
        if (!endingField || endingField.width != width || endingField.height != height)
        {
            ReleaseEndingField();
            if (!endingDust) endingDust = Resources.Load<Texture2D>("FlowFinalDust");
            if (!endingDust) return;
            endingDraw = new CommandBuffer { name = "Closing thought" };
            endingField = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { name = "Closing thought", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            endingField.Create();
        }
        endingDraw.Clear();
        MarketWordGathering.DrawCurrent(endingDraw, endingField, endingDust, wall, currentAge, currentLight, true);
        campFilmWords?.AppendCampWords(endingDraw,endingField,campWordAge,1f-Mathf.SmoothStep(0,1,campFade));
        var previousTarget = RenderTexture.active;
        bool previousGamma = GL.sRGBWrite;
        GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
        Graphics.ExecuteCommandBuffer(endingDraw);
        RenderTexture.active = previousTarget;
        GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
        var previous = GUI.color;
        // Keep the air transparent over the falling grains. After contact
        // ease back to the original GUI exposure used by the ending and diary.
        float blend = Mathf.SmoothStep(0,1,Mathf.InverseLerp(ThoughtGrainFormation.FilmDelay,
            MarketWordGathering.UnfoldSeconds,currentAge));
        var area = new Rect(0,0,width,height);
        if (blend < 1f)
        {
            GUI.color = Color.white;
            Graphics.DrawTexture(area,endingField,wall,3);
        }
        if (blend > 0f)
        {
            GUI.color = new Color(1,1,1,blend);
            GUI.DrawTexture(area,endingField);
        }
        GL.sRGBWrite = previousGamma;
        GUI.color = previous;
    }

    void OnGUI()
    {
        if (!lower || CalibrationPaused) return;
        GUI.depth = -60;
        if (Event.current.type == EventType.Repaint)
        {
            DrawEndingCurrent();
            if (wall) PaintWall(wall,Screen.width,Screen.height);
            if (camp) camp.PaintAsidesOverlay();   // 12/15 짧은 생각 · 마지막 질문 (벽 그림 위)
        }
        if (!showLowerLink) return;
        string landmark = lower.TryMouseInFrame(out var uv) ? LandmarkAt(uv).Text : null;
        float pad = Screen.width * ADHD.Output.ExhibitionOutput.FilmInset;
        var block = new Rect(pad+8, Screen.height - 48, Mathf.Min(550, Screen.width-2*pad-16), 40);
        string cut = lower.CurrentCut ?? "—";
        string source = lower.IsVideo ? "MP4" : "Storyboard";
        string state = lower.IsHolding ? "  HOLD" : "";
        if (lowerLinkStyle == null)
        {
            lowerLinkStyle = new GUIStyle(GUI.skin.box) { font = MarketLettering.GetFont(), alignment = TextAnchor.MiddleCenter };
        }
        GUI.Box(block, $"{cut}    {lower.CutTime01:P0}    {lower.CutLengthSeconds:F1}s    {source}{state}    {landmark ?? "—"}", lowerLinkStyle);
    }

    void OnDestroy()
    {
        CloseCampWords();
        if (wordSound) Destroy(wordSound);
        ReleaseEndingField();
        if (wall) Destroy(wall);
        if (lower) lower.CutStarted -= BreakLowerFixation;
    }
}
}
