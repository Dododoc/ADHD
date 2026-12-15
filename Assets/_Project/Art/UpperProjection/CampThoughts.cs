using UnityEngine;

internal static class CampThoughts
{
    internal enum Image { Fire, Family, Sky, Phone, Music, Table, Solitude, Smoke }

    internal readonly struct Thought
    {
        public readonly string Words;
        public readonly Image Motif;
        public readonly int[] Connections;

        public Thought(string words, Image motif, params int[] connections)
        {
            Words = words;
            Motif = motif;
            Connections = connections;
        }
    }

    internal static readonly Thought[] Main = {
        new("날씨가 좋아서 그런가\n다른 가족들도 많이 왔네", Image.Family, 0, 2, 5, 6),
        new("타닥타닥\n불 소리 좋다", Image.Fire, 0, 1, 4, 7),
        new("연기 엄청 나오네…", Image.Smoke, 3, 4, 10, 11),
        new("아, 오늘 웹툰 못 봤는데\n오늘 무슨 요일이더라?", Image.Phone, 3, 8, 9, 13),
        new("노래 좀 틀까?", Image.Music, 7, 8, 12, 16),
        new("테이블 세팅해 놓으니까\n캠핑 기분 나네", Image.Table, 2, 6, 14, 17),
        new("후… 하루하루\n쉽지 않네", Image.Solitude, 3, 4, 9, 12, 15)
    };

    internal static readonly string[] Tail = {
        "저 불에 고기 구우면\n바로 익겠는데",
        "장작 저거 직접 패신 건가…?\n나도 도끼질 한번 해 보고 싶다",
        "우리 가족도 나중에\n가족끼리 또 놀러 갈 수 있을까?",
        "벌써 날짜가…\n이제 졸업도 얼마 안 남았구나",
        "앞으로 뭘 하며 살아야 할까",
        "애들은 잘 정리하고 있나?\n왜 이리 웃음소리가 들리지",
        "어릴 때 가족들이랑\n캠핑 갔던 게 생각나네",
        "시험 기간에 모닥불 ASMR\n듣던 거 생각나네",
        "예전에 봤던 그 웹툰\n제목이 뭐였지?",
        "내일 해야 하는 게 뭐였더라…",
        "아, 별 많다.\n저 별자리 이름이 뭐지",
        "우주는 끝이 있을까",
        "아, 갑자기 팝송 듣고 싶다",
        "맞다, 전에 나중에 보려고\n저장해 놓은 거 있었는데",
        "캠핑 테이블 괜찮다.\n무슨 제품이지?",
        "아까 늦어서 애들\n화 많이 났을까?",
        "스피커가 어디 있지?",
        "민수 뭐 찾는 것 같은데 저건가?\n내가 갖다 줘야겠다"
    };

    internal const string Graduation = "졸업도 이제\n얼마 안 남았네";

    internal static string TailWords(int main, int tail) =>
        tail == 3 && (Main[main].Motif == Image.Smoke || Main[main].Motif == Image.Solitude)
            ? Graduation : Tail[tail];

    // C1–C6 contain only the video routes. The main thought supplies the sculpture.
    internal static readonly int[][] VideoGroups = {
        new[] { 0, 1, 2 }, new[] { 3, 4, 5 }, new[] { 6, 7, 8 },
        new[] { 9, 10, 11 }, new[] { 12, 13, 14 }, new[] { 15, 17, 16 }
    };

    internal static int VideoGroupFor(int tail)
    {
        for (int i = 0; i < VideoGroups.Length; i++)
            if (System.Array.IndexOf(VideoGroups[i], tail) >= 0) return i;
        return -1;
    }

    internal static readonly string[] Ambient = {
        "나오니까 좋다", "바람 시원하네", "내일 몇 시에 일어나지",
        "아, 결제하고 카드 잘 갖고 왔나?\n마트에 두고 온 거 아니겠지?"
    };

    // 12/15: 결과 · 탄 고기 · 엔딩 · 일기 동안 잠깐 뜨는 짧은 생각 (OriginalMediaArtFlow가 컷에 맞춰 띄움)
    internal static readonly string[] Asides = {
        "어? 내가 뭐 하고 있었지", "어디서 타는 냄새…", "아… 또 나만 딴생각했네",
        "왜 자꾸 이러지, 나…", "오늘 왜 이렇게 다 꼬였지...", "오늘 하루, 길었다",
        "근데 저 얼룩은 뭐지…\n언제 생긴 거지?"   // 6: E6-2 바닥 얼룩 (12/15)
    };

    internal static readonly string[] Interruptions = {
        "모기가 왜 이렇게 많아?",
        "저거? 아이고…\n휴지가 날아갔다",
        "앗,\n옷에 불붙을 뻔했네",
        "현관문 잠갔나?"
    };

    internal static readonly Vector2[] MainPositions = {
        new(.194f,.312f), new(.475f,.178f), new(.786f,.293f), new(.185f,.593f),
        new(.464f,.437f), new(.697f,.56f), new(.83f,.752f)
    };

    internal static readonly Vector2[] AmbientPositions = {
        new(.252f,.091f), new(.737f,.091f), new(.224f,.891f), new(.754f,.877f)
    };
}
