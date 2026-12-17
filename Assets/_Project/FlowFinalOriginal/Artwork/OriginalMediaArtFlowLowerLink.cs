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
        // 12/17 사용자: 꼬리 생각을 고를 때 응시 소리가 안 났음 → 꼬리 단계에서는 보는 꼬리를 따로 잡아(200 + 줄) 0부터 차오르게.
        // 꼬리를 안 보면 0 (정해진 주 생각을 다시 잡아 소리가 남지 않게)
        if (Phase == "mart/choose" && art.MarketTailStage)
        {
            if (!art.MarketTailFocus(out int row, out float held)) return 0;
            age = held; return 200 + row;
        }
        if (Phase == "camp/choose" && camp && camp.TailStage)
        {
            if (!camp.TailFocus(out int row, out float held)) return 0;
            age = held; return -(200 + row);
        }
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
        // 12/17 사용자: 보정 · 공간 고르기(풍경 질문) 때도 분기처럼 소리 — 바탕 판을 깔고, 바라보는 동안 응시 소리가 차오름
        bool survey = Phase != null && Phase.StartsWith("survey");
        if (lower) lower.PadExtra = survey || Phase == "diary";
        if (lower) lower.PadScene = survey || Phase == null ? "intro" : Phase.StartsWith("camp") ? "camp" : Phase == "diary" ? (EndWaiting ? "end" : "diary") : "mart";   // 12/17 장면별 생각 공간 바탕 (amb_think 구간)   // 12/17: 일기장부터 끝(생각 공간만 남음)까지도 미디어아트 바탕 판, 방 소리는 빠짐
        if (survey && art && lower)
        {
            if (art.SurveyFocus(out int option, out float t01)) lower.GazeFocus(5000 + option, 4f * t01);
            else lower.GazeFocus(0, 0f);
            StopWordSound();
            return;
        }
        int word = SoundFocus(out float age);
        if (lower) lower.GazeFocus(word, word==0 ? 0 : ThoughtFringe.SoundTime(age));   // 12/15 (아래 화면 담당): 응시 소리는 LowerScreenSound가 틂. 원래 소리는 Awake에서 끔 (파일은 그대로)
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

    bool showLowerLink;
    GUIStyle lowerLinkStyle;
    Material wall;

    // Limit zooms, cut dissolves and captions to the same 16:9 rectangle as gaze input.
    void Awake()
    {
        if (!lower) return;
        if (gatherWordsAfterLandscape)
        {
            lower.HideDevelopmentLabels();
            // 12/15 (아래 화면 담당, 사용자 결정): 원래 응시 소리 끔. 되살리려면 아래 두 줄의 // 를 지움
            // marketGlass = Resources.Load<AudioClip>("FlowFinalMarketGlass");
            // campEmbers = Resources.Load<AudioClip>("FlowFinalCampEmbers");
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
    internal static void PaintWall(Material baseLight, int width, int height, RenderTexture scenery=null)
    {
        const float inset = ADHD.Output.ExhibitionOutput.FilmInset;
        if(scenery)
        {
            // Two windows into the same projection. No texture draw crosses
            // into the lower player's 16:9 rectangle, even at preview sizes.
            float wing=Mathf.Floor(width*inset);
            float half=height/2;
            float bottom=height-half;
            var previous=GUI.color;
            GUI.color=Color.white;
            float u=wing/width;
            GUI.DrawTextureWithTexCoords(new Rect(0,half,wing,bottom),scenery,new Rect(0,0,u,.5f),false);
            GUI.DrawTextureWithTexCoords(new Rect(width-wing,half,wing,bottom),scenery,new Rect(1-u,0,u,.5f),false);
            GUI.color=previous;
            return;
        }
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
        BeginThoughtCut(cutId);
        StopWordSound();
        if (!art) return;
        if(gatherWordsAfterLandscape && Phase=="mart/result" && (cutId=="C0-1" || cutId=="C0-2"))
        {
            lower.ClearLand();
        }
        art.CampArrivalFilm?.CampTrail.BreakFixation();
        campFilmWords?.CampTrail.BreakFixation();
        art.ObserveLower(default, Phase == "mart/approach" || Phase == "mart/result");
    }

    Texture2D endingDust;
    RenderTexture endingField;
    CommandBuffer endingDraw;
    float currentAge, currentLight;

    void UpdateEndingCurrent()
    {
        // Keep the same quiet current across the change from held hub to film.
        bool dissolving = camp && (Phase == "camp/choose" || Phase == "camp/approach" || Phase == "camp/result")
            && camp.ResultFormationAge >= ThoughtTiming.FlightSeconds;
        if (!dissolving && Phase != "ending" && Phase != "diary")
        {
            if (endingField || endingDraw!=null) ReleaseEndingField();
            currentAge = currentLight = 0f;
            return;
        }
        // One animation clock across the paused shot, contact, film and diary.
        currentAge = dissolving ? camp.ResultFormationAge - ThoughtTiming.FlightSeconds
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
        var room=art ? art.VisitorLandscape : null;
        if(lower.Centred && room!=null)
        {
            // Composite the same collection layer for camp, ending and diary.
            bool gamma=GL.sRGBWrite;
            var previousTargetWall=RenderTexture.active;
            try
            {
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                room.Hold(Mathf.SmoothStep(0,1,currentAge/ThoughtTiming.FilmDelay),lower.QuestionMotionRate);
                if(campFilmWords!=null)
                {
                    endingDraw ??= new CommandBuffer { name="FlowFinal | campsite memories" };
                    endingDraw.Clear();
                    campFilmWords.AppendCampWords(endingDraw,null,campWordAge,1f-Mathf.SmoothStep(0,1,campFade),room.Aperture);
                    Graphics.ExecuteCommandBuffer(endingDraw);
                }
            }
            finally {RenderTexture.active=previousTargetWall; GL.sRGBWrite=gamma;}
            return;
        }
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
        var scenery=art ? art.VisitorLandscape?.Hold(Mathf.SmoothStep(0,1,currentAge/ThoughtTiming.FilmDelay)) : null;
        MarketWordGathering.DrawCurrent(endingDraw, endingField, endingDust, wall, currentAge, currentLight, true, scenery);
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
        float blend = Mathf.SmoothStep(0,1,Mathf.InverseLerp(ThoughtTiming.FilmDelay,
            MarketWordGathering.UnfoldSeconds,currentAge));
        var area = new Rect(0,0,width,height);
        if (blend < 1f)
        {
            GUI.color = Color.white;
            Graphics.DrawTexture(area,endingField,wall,3);
        }
        if (blend > 0f)
        {
            if(scenery) GL.sRGBWrite=previousGamma;
            GUI.color = new Color(1,1,1,blend);
            GUI.DrawTexture(area,endingField);
        }
        GL.sRGBWrite = previousGamma;
        GUI.color = previous;
    }

    // 12/17 진단: 빌드에서만 보이는 검은 판 — 이 프레임 벽을 어떤 경로로 그렸는지 (LowerScreen 깜빡임 사진 기록이 읽음)
    internal static string DiagPaint = "-";
    void OnGUI()
    {
        if (!lower || CalibrationPaused) return;
        GUI.depth = -60;
        if (Event.current.type == EventType.Repaint)
        {
            if(!art || !art.WallPage) DrawEndingCurrent();
            if(wall && !(art && (art.WallOpening || art.WallPage)) && Phase!="survey/intro")
            {
                var room=art ? art.VisitorLandscape : null;
                if(room!=null && room.Wall && room.Aperture.Available)
                { room.Aperture.Paint(room,lower); DiagPaint="합성"; }
                else { PaintWall(wall,Screen.width,Screen.height,room?.Wall); DiagPaint=$"단순벽(room={(room!=null)} wall={(room!=null && room.Wall)} avail={(room!=null && room.Aperture.Available)})"; }
            }
            else DiagPaint=$"건너뜀(wallOpening={(art && art.WallOpening)} wallPage={(art && art.WallPage)} phase={Phase})";
            if(art)
            {
                art.OpeningFilm?.DrawRises();
                art.CampArrivalFilm?.DrawRises();
            }
            campFilmWords?.DrawRises();
            if (camp) camp.PaintAsidesOverlay();   // 12/15 짧은 생각 · 마지막 질문 (벽 그림 위)
            PaintFlowThoughts();   // 12/15 흐르는 생각 (OriginalMediaArtFlowThoughts.cs)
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
        flowDots?.Dispose();
        CloseCampWords();
        if (wordSound) Destroy(wordSound);
        ReleaseEndingField();
        if (wall) Destroy(wall);
        if (lower) lower.CutStarted -= BreakLowerFixation;
    }
}
}
