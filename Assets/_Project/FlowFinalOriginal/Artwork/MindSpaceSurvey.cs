// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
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

    // Keep the quiet answer below ordinary speed. Curves share the same live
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
        // The printed word, its two-axis gaze region and the burst share this page.
        // The artwork still supplies its own prompts, order and answers.
        internal readonly global::MindSpaceSurvey.Question GazePage;
        internal string Prompt => GazePage.Prompt;
        internal string[] Options => GazePage.Options;

        internal Question(string prompt, params string[] options) : this(prompt, options, null) {}

        internal Question(string prompt, string[] options, Vector2[] centers)
        {
            GazePage = new global::MindSpaceSurvey.Question(prompt, options, wall: true, wallCenters: centers);
        }

        internal Vector2 Center(int i) => GazePage.Center(i, gaze: true);
    }

    static readonly Question landscapes = new Question("지금 마음을 풍경으로 그리면 어디에 가까울까요?",
        "숲", "바다", "우주", "구름", "동굴", "들판");

    // Give each visitor one layout. A rewind or a switch between eyes and
    // mouse reuses the very same page, including its answer identities.
    Question firstPage = landscapes;
    Vector2[] anchors, centers;
    float[] phases;
    const float DriftX = .017f, DriftY = .019f;

    internal void SpreadLandscapes()
    {
        if (firstPage != landscapes) return;
        var random = new System.Random(System.Guid.NewGuid().GetHashCode());
        centers = new Vector2[landscapes.Options.Length];
        anchors = new Vector2[centers.Length];
        phases = new float[centers.Length];
        firstPage = new Question(landscapes.Prompt, landscapes.Options, centers);
        var page = firstPage.GazePage;
        // Reserve the complete hold region and the full excursion of BOTH
        // words, even when one freezes at the near end of its orbit.
        Vector2 space = page.EntryRegion(0, true, true).size +
            2f * (page.GazeMargin + new Vector2(DriftX, DriftY)) + Vector2.one * .022f;
        bool placed = false;
        for (int n = 0; n < 192 && !placed; n++)
            placed = TryScatter(random, space);
        if (!placed)
            anchors = new[] { new Vector2(.18f,.54f), new Vector2(.42f,.675f),
                new Vector2(.79f,.61f), new Vector2(.32f,.225f),
                new Vector2(.57f,.415f), new Vector2(.81f,.265f) };

        for (int i = 0; i < anchors.Length; i++)
        {
            int j = random.Next(i, anchors.Length);
            (anchors[i], anchors[j]) = (anchors[j], anchors[i]);
            phases[i] = (float)random.NextDouble() * 20f;
        }
        Drift(0f, -1);
    }

    bool TryScatter(System.Random random, Vector2 space)
    {
        Vector2 lo = Vector2.one, hi = Vector2.zero;
        int upper = 0, lower = 0, alignedPairs = 0;
        for (int i = 0; i < anchors.Length; i++)
        {
            bool placed = false;
            for (int attempt = 0; attempt < 24; attempt++)
            {
                var p = new Vector2(.16f + .68f * (float)random.NextDouble(),
                                    .185f + .50f * (float)random.NextDouble());
                // Avoid corner fixations and accidental rows or columns.
                if (Mathf.Abs(p.x - .5f) + Mathf.Abs(p.y - .435f) > .53f) continue;
                int pairs = alignedPairs;
                bool clear = true;
                for (int j = 0; j < i; j++)
                {
                    Vector2 d = p - anchors[j];
                    if (Mathf.Abs(d.x) < .055f || Mathf.Abs(d.y) < .055f) pairs++;
                    if ((Mathf.Abs(d.x) < space.x && Mathf.Abs(d.y) < space.y) ||
                        d.sqrMagnitude < .23f * .23f) { clear = false; break; }
                }
                if (!clear || pairs > 2) continue;
                alignedPairs = pairs;
                placed = true;
                anchors[i] = p;
                lo = Vector2.Min(lo, p);
                hi = Vector2.Max(hi, p);
                if (p.y > .51f) upper++;
                if (p.y < .385f) lower++;
                break;
            }
            if (!placed) return false;
        }
        return upper >= 2 && lower >= 2 && hi.x - lo.x >= .55f && hi.y - lo.y >= .39f;
    }

    internal void Drift(float delta, int focused)
    {
        if (Stage != 0 || centers == null) return;
        for (int i = 0; i < centers.Length; i++)
        {
            if (i != focused) phases[i] += Mathf.Clamp(delta, 0f, .08f);
            float t = phases[i];
            centers[i] = anchors[i] + new Vector2(
                DriftX * Mathf.Sin(t * (.41f + .026f * i)),
                DriftY * Mathf.Cos(t * (.57f - .023f * i) + i));
        }
    }

    // One gesture describes both the rhythm and the path of a thought.
    static readonly Question[] movements =
    {
        new Question("지금 생각이 숲속 바람이라면 어떻게 불까요?", "잎 끝에서 맴돌아요", "오솔길을 따라 불어요", "숲 곳곳으로 휘몰아쳐요"),
        new Question("지금 생각이 물결이라면 어떻게 흐를까요?", "한곳에서 잔잔히 맴돌아요", "한 줄기로 천천히 밀려와요", "여러 갈래로 힘차게 퍼져요"),
        new Question("지금 생각이 별빛이라면 어떻게 빛날까요?", "한자리에서 은은히 빛나요", "한 줄로 반짝이며 이어져요", "온 하늘에 쏟아져요"),
        new Question("지금 생각이 구름이라면 어떻게 움직일까요?", "한자리에 머물러요", "바람을 따라 흘러요", "사방으로 빠르게 흩어져요"),
        new Question("지금 생각이 동굴 속 빛이라면 어디로 향할까요?", "한곳을 은은히 비춰요", "암벽을 따라 흘러요", "사방으로 반짝이며 번져요"),
        new Question("지금 생각이 바람이라면 풀잎이 어떻게 흔들릴까요?", "한 포기만 살짝 떨려요", "한 줄로 살랑임이 이어져요", "온 들판이 크게 출렁여요")
    };

    static readonly Question[] destinations =
    {
        new Question("숲에서 잠시 발을 멈춘다면 어디가 좋을까요?", "나무 사이 오솔길", "이끼 낀 숲계곡", "둥근 숲속 공터"),
        new Question("물결을 따라 어디에 머물고 싶나요?", "햇살 드는 바닷속", "산호 정원", "끝없는 얕은 물가"),
        new Question("별빛 사이로 무엇을 더 가까이 보고 싶나요?", "은하수", "고리 행성", "별무리"),
        new Question("어떤 구름 사이에 머물고 싶나요?", "겹겹이 쌓인 구름", "햇살이 스미는 구름", "달빛 어린 먹구름"),
        new Question("동굴 안에서 무엇에 눈길이 머무나요?", "수정 동굴", "종유석 회랑", "지하 호수"),
        new Question("들판을 걷다가 어디에서 쉬고 싶나요?", "바람 부는 풀밭", "갈대밭", "들꽃 언덕")
    };

    internal static IEnumerable<Question> Questions
    {
        get
        {
            yield return landscapes;
            foreach (Question movement in movements) yield return movement;
            foreach (Question destination in destinations) yield return destination;
        }
    }

    const int Movement = 1, Destination = 2;
    readonly int[] answers = { -1, -1, -1 };
    internal int SavedAnswer => answers[Stage];

    internal bool MoveBack()
    {
        if (Completed) Completed = false;
        else if (Stage > 0) Stage--;
        else return false;
        return true;
    }

    int family => answers[0];
    internal int Stage { get; private set; }
    internal bool ChoosingMovement => Stage == Movement;
    internal bool ChoosingDestination => Stage == Destination;
    internal bool Completed { get; private set; }
    internal Question Page => Stage switch
    {
        0 => firstPage,
        Movement => movements[family],
        _ => destinations[family]
    };
    internal string Prompt => Page.Prompt;
    internal string[] Options => Page.Options;
    internal int Count => Options.Length;
    internal Vector2 Center(int i) => Page.Center(i);
    internal MindSpaceProfile Profile => Preview(-1);

    internal MindSpaceProfile Preview(int hover)
    {
        bool preview = !Completed && hover >= 0 && hover < Count;
        int Answer(int step) => preview && Stage == step ? hover : answers[step];
        int movement = Answer(Movement);
        float flow = movement < 0 ? .5f : .5f * movement;
        return new MindSpaceProfile(Answer(0), Mathf.Max(0, Answer(Destination)), flow, flow);
    }

    internal bool Choose(int i)
    {
        if (Completed || i < 0 || i >= Count) return false;
        if (answers[Stage] != i)
        {
            answers[Stage] = i;
            for (int later = Stage + 1; later < answers.Length; later++) answers[later] = -1;
        }
        if (Stage < answers.Length - 1) Stage++;
        else Completed = true;
        return Completed;
    }

    internal int Hit(Vector2 cursor, int previous)
    {
        if (Completed) return -1;
        // Keep the same entry and stay regions through an input handoff.
        var page = Page.GazePage;
        var hit = default(global::GazeChoiceHit);
        for (int i = 0; i < Count; i++)
            hit.Include(i, cursor, page.EntryRegion(i, gaze: true, reviewed: true), page.GazeMargin, previous);
        return hit.InCurrentMargin ? previous : hit.Id;
    }
}
}
