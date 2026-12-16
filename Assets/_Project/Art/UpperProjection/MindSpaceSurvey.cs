using System.Collections.Generic;
using UnityEngine;

internal struct MindSpaceProfile
{
    internal readonly int Family, Variant;
    internal readonly float Pace, Spread;
    internal readonly bool Valid;

    internal MindSpaceProfile(int family, int variant, float pace, float spread)
    {
        Family = family;
        Variant = variant;
        Pace = pace;
        Spread = spread;
        Valid = family >= 0 && family < 6 && variant >= 0 && variant < 3;
    }

    // Keep both quiet answers below ordinary speed. Curves share the same live
    // clock so leaves, currents and shafts keep their phase as an answer changes.
    internal static float MotionRate(float pace)
    {
        float p = Mathf.Clamp01(pace);
        return .28f + .56f*p + .68f*p*p;
    }

    internal static float TravelAge(float age, float pace)
    {
        // All rooms leave the questionnaire from the same entrance. Ease into the
        // chosen walking speed and allow a lingering visitor to see a nearer vista.
        float time = Mathf.Max(0, age - 6.7f);
        float ramp = time - 1.3f * (1f - Mathf.Exp(-time / 1.3f));
        return age + (Mathf.Lerp(.44f, 1.14f, pace) - 1f) * ramp;
    }

    // The shallows already have a dedicated landscape in the original seven-route installation.
    internal int Route => Valid ? (Family == 1 && Variant == 2 ? 6 : Family) : -1;
}

internal sealed class MindSpaceSurvey
{
    internal sealed class Question
    {
        internal readonly string Prompt;
        internal readonly string[] Options;
        internal readonly bool Wall;
        // Only the first FlowFinal question spans both projectors. The renderer
        // and both input paths read the same six positions for the whole frame.
        readonly Vector2[] wallCenters;
        internal bool AcrossWall => wallCenters != null;
        internal float PromptY => AcrossWall ? .825f : Wall ? .56f : .74f;
        float RowY => Wall ? .17f : .42f;

        internal Question(string prompt, params string[] options) : this(prompt, options, false) {}
        internal Question(string prompt, string[] options, bool wall, Vector2[] wallCenters = null)
        {
            Prompt = prompt;
            Options = options;
            Wall = wall;
            this.wallCenters = wallCenters;
        }

        // Preserve the original upper-only layout in the standalone survey.
        bool SingleRowOfSix(bool gaze) => (Wall || gaze) && Options.Length == 6;
        float Spacing(bool gaze) => SingleRowOfSix(gaze) ? .158f : .31f;
        internal Vector2 GazeMargin => new Vector2(Spacing(true) * .10f, AcrossWall ? .0135f : .027f);

        internal Vector2 Center(int i, bool gaze = false)
        {
            if (i < 0 || i >= Options.Length) return new Vector2(-1f, -1f);
            if (AcrossWall) return wallCenters[i];
            if (SingleRowOfSix(gaze)) return new Vector2(.105f + .158f * i, RowY);
            float y = Options.Length == 6 ? (i < 3 ? .51f : .32f) : RowY;
            return new Vector2(.19f + .31f * (i % 3), y);
        }

        internal Rect EntryRegion(int i, bool gaze, bool reviewed)
        {
            Vector2 center = Center(i, gaze);
            if (AcrossWall)
                return ThoughtFringe.Centered(center, new Vector2(.13f, .14f));
            if (gaze && !reviewed)
            {
                float radius = Options.Length == 6 ? .076f : .15f;
                return new Rect(center.x - radius, 0f, radius * 2f, 1f);
            }
            // The exhibition uses one row, with space on either side for an
            // unambiguous release even including the .10 spacing hold margin.
            if (Wall && gaze && reviewed)
                return ThoughtFringe.Centered(center, new Vector2(Spacing(true) * .72f, .28f));
            float height = Options.Length == 6 && !SingleRowOfSix(gaze) ? .12f : .22f;
            return ThoughtFringe.Centered(center, new Vector2(Spacing(gaze) * .60f, height));
        }
    }

    static readonly Question landscapes = new Question("지금 마음을 풍경으로 그리면 어디에 가까울까요?",
        "숲", "바다", "우주", "구름", "동굴", "들판");

    // Each row follows the same quiet / flowing / lively scale in its own landscape.
    static readonly Question[] rhythms =
    {
        new Question("지금 생각은 어떤 바람을 닮았나요?", "잎 끝에 머무는 바람", "가지를 흔드는 산들바람", "숲을 훑고 가는 돌풍"),
        new Question("지금 생각은 어떤 물결을 닮았나요?", "가만히 일렁이는 물", "천천히 밀려오는 너울", "연달아 밀려오는 파도"),
        new Question("지금 생각이 별빛이라면 어떻게 빛날까요?", "고요히 빛나요", "천천히 번져요", "연달아 반짝여요"),
        new Question("지금 생각이 구름이라면 어떻게 움직일까요?", "하늘에 머물러요", "바람을 타고 흘러요", "빠르게 밀려가요"),
        new Question("지금 생각이 동굴을 비춘다면 빛은 어떨까요?", "은은히 머물러요", "암벽을 천천히 훑어요", "빠르게 스쳐 가요"),
        new Question("지금 생각이 바람이라면 풀잎이 어떻게 흔들릴까요?", "끝만 살짝 떨려요", "천천히 살랑여요", "바람에 크게 누워요")
    };

    static readonly Question reach = new Question("떠오른 생각 하나를 따라가면 어디로 향하나요?",
        "같은 곳을 맴돌아요", "한 줄기로 이어져요", "여러 갈래로 번져요");
    static readonly Question[] destinations =
    {
        new Question("숲에서 잠시 발을 멈춘다면 어디가 좋을까요?", "나무 사이 오솔길", "이끼 낀 숲계곡", "둥근 숲속 공터"),
        new Question("물결을 따라 어디에 머물고 싶나요?", "햇살 드는 바닷속", "산호 정원", "끝없는 얕은 물가"),
        new Question("별빛 사이로 무엇을 더 가까이 보고 싶나요?", "은하수", "고리 행성", "별무리"),
        new Question("어떤 구름 사이에 머물고 싶나요?", "겹겹이 쌓인 구름", "햇살이 스미는 구름", "달빛 어린 먹구름"),
        new Question("동굴 안에서 무엇에 눈길이 머무나요?", "수정 동굴", "종유석 회랑", "지하 호수"),
        new Question("들판을 걷다가 어디에서 쉬고 싶나요?", "바람 부는 풀밭", "갈대밭", "들꽃 언덕")
    };

    internal static string Instruction(bool gaze, bool preview) => (gaze, preview) switch
    {
        (true, false) => "마음이 가는 답을 잠시 바라보세요",
        (true, true) => "답을 바라보며 풍경을 살펴보세요. 시선을 그대로 두면 선택돼요",
        (false, false) => "마음이 가는 답 위에 커서를 잠시 두세요",
        _ => "답 위에 커서를 올려 풍경을 살펴보세요. 그대로 머물면 선택돼요"
    };
    internal bool ReviewRequired { get; set; }
    internal static string ReviewInstruction(bool gaze) => gaze ? "마음이 가는 답에 머문 뒤 선택을 확인하세요" :
        "마음이 가는 답을 누른 뒤 선택을 확인하세요";
    internal static IEnumerable<Question> Questions
    {
        get
        {
            yield return landscapes;
            foreach (Question rhythm in rhythms) yield return rhythm;
            yield return reach;
            foreach (Question destination in destinations) yield return destination;
        }
    }

    readonly int[] answers = { -1, -1, -1, -1 };
    internal int SavedAnswer => answers[Stage];

    internal bool MoveBack()
    {
        if (Completed) Completed = false;
        else if (Stage > 0) Stage--;
        else return false;
        return true;
    }

    int family => answers[0];
    int variant => answers[3] < 0 ? 0 : answers[3];
    float pace => answers[1] < 0 ? .5f : .5f * answers[1];
    float spread => answers[2] < 0 ? .5f : .5f * answers[2];
    internal int Stage { get; private set; }
    internal bool Completed { get; private set; }
    internal Question Page => Stage switch
    {
        0 => landscapes,
        1 => rhythms[family],
        2 => reach,
        _ => destinations[family]
    };
    internal string Prompt => Page.Prompt;
    internal string[] Options => Page.Options;
    internal int Count => Options.Length;
    internal Vector2 Center(int i) => Page.Center(i);
    internal MindSpaceProfile Profile => new MindSpaceProfile(family, variant, pace, spread);

    internal MindSpaceProfile Preview(int hover)
    {
        if (Completed || hover < 0 || hover >= Count) return Profile;
        return new MindSpaceProfile(Stage == 0 ? hover : family, Stage == 3 ? hover : variant,
            Stage == 1 ? .5f * hover : pace, Stage == 2 ? .5f * hover : spread);
    }

    internal bool Choose(int i)
    {
        if (Completed || i < 0 || i >= Count) return false;
        if (answers[Stage] != i)
        {
            answers[Stage] = i;
            for (int later = Stage + 1; later < answers.Length; later++) answers[later] = -1;
        }
        if (Stage < 3) Stage++;
        else Completed = true;
        return Completed;
    }

    // Vertical drift can exceed the distance between the two original rows.
    // Only a fresh sample on the upper projection can drive the dwell timer.
    internal int GazeHit(Vector2 eye, int current)
    {
        if (Completed || eye.y < 0f || eye.y > 1f) return -1;
        float stay = Count == 6 ? .094f : .175f;
        if (current >= 0 && current < Count && Mathf.Abs(eye.x - Page.Center(current, true).x) <= stay)
            return current;
        for (int i = 0; i < Count; i++)
        {
            Rect region = Page.EntryRegion(i, true, false);
            if (eye.x >= region.xMin && eye.x <= region.xMax) return i;
        }
        return -1;
    }

    internal GazeChoiceHit ChoiceAt(Vector2 point, int current, bool gaze)
    {
        var hit = default(GazeChoiceHit);
        if (Completed) return hit;
        float spacing = gaze && Count == 6 ? .158f : .31f;
        for (int i = 0; i < Count; i++)
        {
            Rect core = Page.EntryRegion(i, gaze, true);
            hit.Include(i,point,core,new Vector2(spacing*.10f,.027f),current);
        }
        return hit;
    }

    internal int Hit(Vector2 cursor, int previous)
    {
        if (Completed) return -1;
        for (int i = 0; i < Count; i++)
        {
            Vector2 delta = cursor - Center(i);
            float margin = previous == i ? .014f : 0f;
            if (Mathf.Abs(delta.x) <= .135f + margin && Mathf.Abs(delta.y) <= .059f + margin)
                return i;
        }
        return -1;
    }
}

// Evidence is accumulated once per camera observation, independently of
// rendering speed. Brief dropouts keep the preview, but cannot finish a choice.
internal sealed class SurveyGazeDwell
{
    const float Grace = .72f;
    int candidate = -1;
    float lastSeen, lastTick, candidateSince;
    double lastSample = double.NegativeInfinity;
    internal int Option { get; private set; } = -1;
    internal float Seconds { get; private set; }

    internal void Reset()
    {
        Option = candidate = -1;
        lastSample = double.NegativeInfinity;
        Seconds = 0f;
    }

    internal bool Step(int hit, float now, double sampleTime)
    {
        if (now < lastTick || now - lastTick > Grace ||
            (Option >= 0 && now - lastSeen > Grace)) Reset();
        lastTick = now;
        if (hit < 0 || !double.IsFinite(sampleTime) || sampleTime <= lastSample) return false;
        lastSample = sampleTime;
        if (hit == Option)
        {
            // Credit at most a short interval bracketed by matching samples.
            // Looking at another answer must not contribute to this choice.
            if (candidate < 0) Seconds += Mathf.Clamp(now - lastSeen, 0f, .24f);
            lastSeen = now;
            candidate = -1;
            return true;
        }

        if (candidate != hit || now - candidateSince > .52f)
        {
            candidate = hit;
            candidateSince = now;
            return false;
        }
        float span = now - candidateSince;
        if (span < (Option < 0 ? .09f : .18f)) return false;
        Option = hit;
        Seconds = Mathf.Min(span, .24f);
        lastSeen = now;
        candidate = -1;
        return true;
    }
}
