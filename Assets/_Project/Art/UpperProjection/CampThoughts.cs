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

    // 12/17 사용자 점검: 짧은 속말로 · 쉼표 마침표 없이 (예전 긴 글은 git 기록). 순서 = OriginalMediaArtFlow.CampTail
    internal static readonly string[] Tail = {
        "저 불이면\n고기 금방 익겠다",
        "저 장작 직접 패셨나?\n나도 해 보고 싶다",
        "우리 가족도…\n언제 또 이렇게 놀러 가려나",
        "벌써 날짜가…\n졸업 얼마 안 남았네",
        "앞으로 뭘 하며\n살아야 할까",
        "쟤네 정리는 안 하고\n뭐가 저렇게 웃기지?",
        "어릴 때 우리 가족도\n캠핑 갔었는데",
        "시험 기간에 듣던\n모닥불 ASMR 같네",
        "그 웹툰…\n제목 뭐였더라?",
        "내일 뭐 해야\n했더라…",
        "와 별 많다…\n저건 무슨 자리지?",
        "우주는\n끝이 있을까",
        "갑자기\n팝송 듣고 싶다",
        "아 맞다\n저장해 둔 거 있었는데",
        "이 테이블 괜찮네…\n어디 거지?",
        "아까 늦은 거…\n애들 화났으려나",
        "스피커\n어디 뒀더라?",
        "민수 뭐 찾나?\n저건가… 갖다주자"
    };

    internal const string Graduation = "졸업도 이제\n얼마 안 남았네";

    // 12/17: "다른 가족들도 많이 왔네" 뒤의 "저 불"은 옆 집 불이라 그렇게 적음
    internal const string NeighbourFire = "저 집 불 세다…\n고기 금방 익겠는데";
    internal static string TailWords(int main, int tail) =>
        tail == 3 && (Main[main].Motif == Image.Smoke || Main[main].Motif == Image.Solitude) ? Graduation
        : tail == 0 && Main[main].Motif == Image.Family ? NeighbourFire : Tail[tail];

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
