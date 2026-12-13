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
        internal readonly string Prompt;
        internal readonly string[] Options;

        internal Question(string prompt, params string[] options)
        {
            Prompt = prompt;
            Options = options;
        }

        // All positions, including the hit regions, are local to the upper camera's viewport.
        internal Vector2 Center(int i)
        {
            if (i < 0 || i >= Options.Length) return new Vector2(-1f, -1f);
#if UNITY_EDITOR
            if (FlowRehearsal.UsingEyes && Options.Length==6) return new Vector2(.105f+.158f*i,.42f);
#endif
            float y = Options.Length == 6 ? (i < 3 ? .51f : .32f) : .42f;
            return new Vector2(.19f + .31f * (i % 3), y);
        }
    }

    static readonly Question landscapes = new Question("지금 마음을 풍경으로 그리면 어디에 가까울까요?",
        "숲", "바다", "우주", "구름", "동굴", "들판");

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

    internal const string Instruction = "마음이 가는 답 위에 커서를 잠시 두세요";
    internal const string PreviewInstruction = "답 위에 커서를 올려 풍경을 살펴보세요. 그대로 머물면 선택돼요";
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
        0 => landscapes,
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
}
