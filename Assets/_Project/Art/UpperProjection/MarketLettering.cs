using System;
using System.Collections.Generic;
using UnityEngine;

// All visible Korean strokes, including the rain and the event atlas, come from this face.
internal sealed class MarketLettering : IDisposable
{
    const int Em = 64;
    const FontStyle Weight = FontStyle.Bold;
    readonly Dictionary<char, List<Vector2>> strokes = new Dictionary<char, List<Vector2>>();
    readonly Dictionary<char, float> advances = new Dictionary<char, float>();
    readonly Dictionary<char, (int width, int height, int left, int bottom, byte[] ink)> glyphMasks = new();
    public Texture2D WordMasks { get; private set; }
    // Eight main thoughts, six peripheral thoughts and the three-line opening phrase.
    public readonly Rect[] WordAreas = new Rect[15];
    readonly Font font;
    public Texture2D Events { get; private set; }
    public Texture2D OpeningFloor { get; private set; }
    public Vector2 OpeningFloorLayout { get; private set; }
    public Texture2D OpeningRain { get; private set; }
    public Vector2 OpeningRainLayout { get; private set; }
    public const int OpeningRainCellSize = 64;
    public readonly List<Vector3> Opening = new List<Vector3>();
    public readonly string[] Main, Ambient;
    public readonly string[][] Tails;
    static readonly string[] OpeningLines = {
        "맞다 급하게 나오느라", "오늘 약을 못 먹었네.", "어쩔 수 없지…"
    };
    private static readonly string[][] OpeningLanguage =
    {
        new[] { "우리는 타인의 선택을 본다", "그 선택에 이르기까지의 과정도 알고 있는가",
            "한 사람이 진열대 앞에 멈춰 선다", "우리는 그 짧은 멈춤을 어떻게 읽는가",
            "발걸음을 돌리기 전 무슨 생각이 지나갔을까", "보이는 행동 뒤에서 작품의 질문이 시작된다" },
        new[] { "같은 시간에 두 사람이 마트에 들어온다", "한 사람은 목록에 적힌 순서대로 걷는다",
            "다른 사람은 익숙한 냄새에 걸음을 멈춘다", "누군가는 그 냄새에서 어제의 저녁을 떠올린다",
            "같은 통로에서 서로 다른 장면을 만난다", "서로 다른 경험과 선택이 작품의 일부가 된다" },
        new[] { "집중과 효율을 시간표로 재는 일상", "우리는 누군가를 몇 분이나 기다렸는지 기억한다",
            "그 사람이 시간을 어떻게 가늠했는지도 궁금하다", "끝낸 일의 수는 쉽게 셀 수 있다",
            "중간에 세운 계획은 밖에서 잘 보이지 않는다", "속도에 가려진 과정을 잠시 들여다본다" },
        new[] { "ADHD와 함께 사는 경험은 사람마다 다르다", "누군가는 하려던 일을 순서대로 놓기 어렵다",
            "누군가는 해야 할 일을 다시 떠올리는 데 시간을 쓴다", "과제와 환경에 따라 필요한 도움도 달라진다",
            "관심을 끄는 일에는 오래 머무는 사람도 있다", "한 가지 장면으로 한 사람의 주의를 설명할 수 있을까" },
        new[] { "카트 바퀴 소리가 통로를 가른다", "누군가는 말을 듣느라 그 소리를 지나친다",
            "누군가는 방금 하던 말을 잊고 고개를 돌린다", "빛과 소리와 기억이 한순간에 겹친다",
            "무엇이 먼저 들어오는지는 사람마다 다르다", "선택은 그날의 환경과도 관계가 있다" },
        new[] { "냉장 진열대 앞에서 목록을 다시 펼친다", "기억을 붙들기 위해 적어 두는 사람이 있다",
            "길을 익혀 두고 같은 순서로 걷는 사람도 있다", "한 가지 선택 뒤에는 각자의 방법이 숨어 있다",
            "누군가에게 쉬운 일이 다른 사람에게는 오래 걸린다", "서로 다른 방식으로 같은 일상에 참여한다" },
        new[] { "이 작품은 ADHD를 출발점으로 삼는다", "서로 다른 주의와 기억이 어떻게 선택으로 이어질까",
            "같은 상황을 나란히 놓고 생각이 움직이는 길을 따라간다", "겉으로 보이는 행동만으로 알 수 있는 것은 얼마나 될까",
            "상대가 무엇을 느끼고 떠올렸는지 물어볼 수 있다", "그 과정을 함께 보는 데서 이해와 공감이 시작된다" },
        new[] { "경험을 나눌지는 참여자가 정한다", "응답을 작품에 쓰기 전에 사용 범위를 설명한다",
            "공개되는 문장은 참여자의 동의를 얻어 사용한다", "이름과 개인을 알아볼 수 있는 단서를 걷어 낸다",
            "말해 준 사람의 맥락을 살려 문장을 다룬다", "여러 목소리가 서로 다른 채로 같은 공간에 놓인다" }
    };
    private static readonly string[] OpeningRainLanguage =
    {
        "같은 순간에 서로 다른 생각이 시작된다",
        "표시된 시간 뒤에 각자의 속도가 있다",
        "한 번의 선택에는 여러 감각이 겹친다",
        "카트 바퀴 소리에 걸음을 멈춘다",
        "소리 하나가 어제의 기억을 불러온다",
        "같은 자리에 서서 다른 곳을 바라본다",
        "시간표에 드러나지 않는 생각의 흐름",
        "누군가의 말이 글자가 되고 입자가 된다",
        "흩어진 글자가 모여 하나의 일상을 그린다",
        "잠시 그 사람의 생각이 지나간 자리에 선다",
        "보이는 행동 뒤에 지나간 생각은 무엇이었을까",
        "같은 통로에도 저마다 따라가는 길이 있다"
    };
    static readonly string[] Interruptions = {
        "와르르!  뭐지?", "악, 큰일 날 뻔했다", "화장실 불 껐었나?",
        "아, 집에 보일러 안 끄고 나왔다!", "옷에 실밥이…",
        "어제 다이소에서 뭐 사려고 했는데 뭐지…", "뭐지?"
    };
    static readonly Vector2[] MainCenters = {
        new Vector2(-4.66f,1.94f),new Vector2(.45f,2.48f),new Vector2(-1.0f,.76f),
        new Vector2(4.05f,1.62f),new Vector2(-4.95f,-.60f),new Vector2(2.40f,-.43f),
        new Vector2(-2.08f,-2.12f),new Vector2(4.64f,-2.16f),new Vector2(-4.37f,-3.00f)
    };
    static readonly Vector2[] SideCenters = {new Vector2(-3.85f,3.78f),new Vector2(3.65f,3.78f),
        new Vector2(-3.85f,-3.80f),new Vector2(3.65f,-3.80f),new Vector2(3.19f,-3.14f)};
    public static Font NewFont() => Font.CreateDynamicFontFromOSFont(
        new[] { "Malgun Gothic", "맑은 고딕", "Noto Sans CJK KR", "Apple SD Gothic Neo" }, Em);
    public MarketLettering(MarketThoughtChat chat)
    {
        string A(int i) => chat != null ? chat.Answer(i) : new[]{"치약","파워레인저","푸앙이","별 보기"}[i];
        Main = new[]{ "일단 고기\n담으러 가볼까", "아까 사려던 게\n뭐였더라", "오 레고 코너다",
            "저기 "+A(0)+"\n세일하네?", "와 라면 시식코너다\n하나만 먹고 갈까",
            "폰 진동…\n누구지?", "아까 주차장에서\n본 고양이 사진…", "지난번 캠핑\n진짜 재밌었는데", "어? "+A(2)+"다!" };
        Ambient = new[]{"심심한데 음악 들으면서 할까", "사람 너무 많다, 어지러워",
            "이렇게 놀러 나오는 게 얼마만이지", "계산대 줄 길겠다", "저기 지나가는 애기 귀엽다"};
        Tails = new string[][]{
            new[]{"와 이거 때깔 좋다","삼겹살 몇 근, 목살 몇 근?","잠깐만… 고기랑, 쌈이랑, 음료랑…","저번에 고기 좀 부족했으니까 넉넉히 담자"},
            new[]{"잠깐만… 사야 할 게 뭐였지?","고기랑, 쌈이랑, 음료랑…","코팡이 더 싸네, 장바구니에 담아 놔야겠다"},
            new[]{"어릴 땐 엄청 비싸 보였는데","요즘 애들은 뭐 갖고 노나",A(1)+" 아직도 나오네?"},
            new[]{"아 이거 담을까 말까","보냉백 콜라보네?","아 귀엽다… 맥주 살 겸 이걸로 하나 살까"},
            new[]{"아 라면 냄새 장난 아니다","이쪽으로 온 김에 라면 시식이나 하고 가자","맛있네. 이따 고기랑 같이 먹으면 괜찮겠는데?"},
            new[]{"언제 카톡이 이렇게 쌓였지","아 맞다 이번 주 과제…","팀플 단톡 답장해야 하는데","갑자기 웬 공지? 중간 성적은 언제 올라오지?"},
            new[]{"그때 사진 찍어 놓은 거 있었는데 어디 있지","오? 이 사진 진짜 오랜만이다ㅋㅋㅋ","이 인형 아까 봤던 고양이랑 똑같이 생겼네"},
            new[]{"그때 마시멜로 구워 먹었지","아 그때 사진 어디 있지?","캠핑 가면 "+A(3)+" 하고 싶었지"}
        };
        var alphabet = string.Concat(Main)+string.Concat(Ambient)+string.Concat(OpeningLines)
                      + string.Concat(Interruptions);
        foreach (var lane in OpeningLanguage) alphabet += string.Concat(lane);
        foreach(var lines in Tails) alphabet += string.Concat(lines);
        font = NewFont();
        Cache(alphabet + string.Concat(OpeningRainLanguage));
        OpeningFloor = BuildOpeningFloor();
        OpeningRain = BuildOpeningRain();
        for(int i=0;i<OpeningLines.Length;i++)
            Typeset(Opening,OpeningLines[i],new Vector2(0,(1-i)*1.12f),.86f,10.7f);
        Opening.Sort((a,b) => (a.x+.23f*a.y).CompareTo(b.x+.23f*b.y));
        BuildWordMasks();
        BuildEventAtlas();
    }
    public List<Vector3> Story(int word)
    {
        int[] rows = { 3, 0, 0, 1, 2, 2, 0, 0 };
        string text = Tails[word][rows[word]];
        if (text.Length > 18)
        {
            int split = text.LastIndexOf(' ', text.Length / 2 + 2);
            if (split > 4) text = text.Substring(0, split) + "\n" + text.Substring(split + 1);
        }
        var dots = new List<Vector3>();
        Typeset(dots, text, Vector2.zero, .43f, word == 5 ? 4.06f : 5.13f);
        return dots;
    }

    private Texture2D BuildOpeningFloor()
    {
        const int width = 1024, height = 384, columns = 4;
        int rows = Mathf.CeilToInt((float)OpeningLanguage.Length / columns);
        var positions = new List<Vector3>();
        for (int lane = 0; lane < OpeningLanguage.Length; lane++)
        {
            string[] lines = OpeningLanguage[lane];
            float x = (lane % columns + .5f) * width;
            float y = lane / columns * height;
            for (int row = 0; row < lines.Length; row++)
            {
                float baseline = y + (lines.Length - row - .5f) * height / lines.Length;
                Typeset(positions, lines[row], new Vector2(x, baseline), 44f, width - 88f);
            }
        }
        OpeningFloorLayout = new Vector2(columns, rows);
        return BakeOpeningDots(positions, width * columns, height * rows, 1.75f, "Opening thought phrases");
    }

    private Texture2D BuildOpeningRain()
    {
        const int size = OpeningRainCellSize;
        const int gap = 9;
        int columns = OpeningRainLanguage.Length;
        int rows = 0;
        foreach (string phrase in OpeningRainLanguage)
            rows = Mathf.Max(rows, phrase.Length + gap);

        var positions = new List<Vector3>();
        var glyphs = new Dictionary<char, List<Vector3>>();
        for (int column = 0; column < columns; column++)
        {
            string phrase = OpeningRainLanguage[column];
            for (int row = 0; row < phrase.Length; row++)
            {
                char letter = phrase[row];
                if (char.IsWhiteSpace(letter))
                    continue;
                if (!glyphs.TryGetValue(letter, out List<Vector3> glyph))
                {
                    glyph = new List<Vector3>();
                    Typeset(glyph, letter.ToString(), Vector2.zero, size, size);
                    if (glyph.Count != 0)
                    {
                        Rect outline = GlyphBounds(glyph);
                        float scale = (size - 12f) / Mathf.Max(1, outline.width, outline.height);
                        for (int i = 0; i < glyph.Count; i++)
                            glyph[i] = (Vector2)(glyph[i] - (Vector3)outline.center) * scale;
                    }
                    glyphs.Add(letter, glyph);
                }
                var center = new Vector2((column + .5f) * size, (rows - 1.5f - row) * size);
                foreach (Vector3 point in glyph)
                    positions.Add(point + (Vector3)center);
            }
        }

        OpeningRainLayout = new Vector2(columns, rows);
        return BakeOpeningDots(positions, columns * size, rows * size, 1.85f, "Opening thought rain");
    }

    private static Texture2D BakeOpeningDots(List<Vector3> positions, int width, int height, float radius, string label)
    {
        var pixels = new Color32[width * height];
        foreach (Vector3 position in positions)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(position.x) - 1);
            int y0 = Mathf.Max(0, Mathf.FloorToInt(position.y) - 1);
            int x1 = Mathf.Min(width - 1, Mathf.CeilToInt(position.x) + 1);
            int y1 = Mathf.Min(height - 1, Mathf.CeilToInt(position.y) + 1);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float distance = Vector2.Distance(position, new Vector2(x + .5f, y + .5f));
                byte ink = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01((radius - distance) / 1.2f));
                int index = y * width + x;
                if (ink > pixels[index].r)
                    pixels[index] = new Color32(ink, ink, ink, 255);
            }
        }

        var surface = new Texture2D(width, height, TextureFormat.RGBA32, true, true)
        {
            name = label,
            filterMode = FilterMode.Trilinear,
            wrapMode = TextureWrapMode.Repeat,
            anisoLevel = 4,
        };
        surface.SetPixels32(pixels);
        surface.Apply(true, true);
        return surface;
    }

    internal void Cache(string text)
    {
        var unique = new HashSet<char>(text);
        unique.Remove('\n');
        font.RequestCharactersInTexture(string.Concat(unique),Em,Weight);
        var atlas = font.material.mainTexture;
        var temp = RenderTexture.GetTemporary(atlas.width,atlas.height,0,RenderTextureFormat.ARGB32);
        var old = RenderTexture.active;
        var readable = new Texture2D(atlas.width,atlas.height,TextureFormat.RGBA32,false,true);
        try {
            Graphics.Blit(atlas,temp); RenderTexture.active=temp;
            readable.ReadPixels(new Rect(0,0,atlas.width,atlas.height),0,0);
            var pixels=readable.GetPixels32();
            foreach(char c in unique)
            {
                if(!font.GetCharacterInfo(c,out CharacterInfo g,Em,Weight)) continue;
                advances[c]=(float)g.advance/Em;
                if (!glyphMasks.ContainsKey(c))
                {
                    var ink = new byte[g.glyphWidth * g.glyphHeight];
                    for (int y = 0; y < g.glyphHeight; y++)
                    {
                        float v = (y + .5f) / g.glyphHeight;
                        Vector2 left = Vector2.Lerp(g.uvBottomLeft,g.uvTopLeft,v);
                        Vector2 right = Vector2.Lerp(g.uvBottomRight,g.uvTopRight,v);
                        for (int x = 0; x < g.glyphWidth; x++)
                        {
                            Vector2 uv = Vector2.Lerp(left,right,(x+.5f)/g.glyphWidth);
                            int sx = Mathf.Clamp((int)(uv.x*atlas.width),0,atlas.width-1);
                            int sy = Mathf.Clamp((int)(uv.y*atlas.height),0,atlas.height-1);
                            ink[y*g.glyphWidth+x] = pixels[sy*atlas.width+sx].a;
                        }
                    }
                    glyphMasks[c] = (g.glyphWidth,g.glyphHeight,g.minX,g.minY,ink);
                }
                var dots = new List<Vector2>();
                strokes[c]=dots;
                for(int y=1;y<g.glyphHeight;y+=3)
                    for(int x=1+(y/3)%2;x<g.glyphWidth;x+=3)
                    {
                        Vector2 left=Vector2.Lerp(g.uvBottomLeft,g.uvTopLeft,(y+.5f)/g.glyphHeight);
                        Vector2 right=Vector2.Lerp(g.uvBottomRight,g.uvTopRight,(y+.5f)/g.glyphHeight);
                        var uv=Vector2.Lerp(left,right,(x+.5f)/g.glyphWidth);
                        int sx=Mathf.Clamp((int)(uv.x*atlas.width),0,atlas.width-1);
                        int sy=Mathf.Clamp((int)(uv.y*atlas.height),0,atlas.height-1);
                        if(pixels[sy*atlas.width+sx].a>=100)
                            dots.Add(new Vector2((g.minX+x+.5f)/Em,(g.minY+y+.5f)/Em-.35f));
                    }
            }
        } finally { RenderTexture.active=old;RenderTexture.ReleaseTemporary(temp); UnityEngine.Object.Destroy(readable); }
    }
    float Advance(char c) => advances.TryGetValue(c,out float advance) ? advance : .5f;
    internal void Typeset(List<Vector3> output,string text,Vector2 center,float em,float maxWidth,int group=0,
        Action<char,float,float,float> stamp = null)
    {
        var rows=text.Split('\n');
        float max=0;
        foreach(string row in rows){float w=0;foreach(char c in row) w+=Advance(c);max=Mathf.Max(max,w);}
        em=Mathf.Min(em,maxWidth/Mathf.Max(.01f,max));
        for(int i=0;i<rows.Length;i++)
        {
            float width=0;foreach(char c in rows[i])width+=Advance(c);
            float x=center.x-.5f*width*em;
            float y=center.y+(.5f*(rows.Length-1)-i)*em*1.22f;
            foreach(char c in rows[i])
            {
                stamp?.Invoke(c,x,y,em);
                if(output != null && strokes.TryGetValue(c,out var dots))
                    foreach(var d in dots) output.Add(new Vector3(x+d.x*em,y+d.y*em,group));
                x+=Advance(c)*em;
            }
        }
    }

    private static Rect GlyphBounds(List<Vector3> dots)
    {
        Vector2 min = dots[0], max = dots[0];
        for (int i = 1; i < dots.Count; i++)
        {
            min = Vector2.Min(min,dots[i]);
            max = Vector2.Max(max,dots[i]);
        }
        return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
    }
    public List<Vector3> MainWord(int index)
    {
        var points=new List<Vector3>();
        Typeset(points,Main[index],MainCenters[index],.40f,3.95f);
        return points;
    }
    public void AddBackground(List<Vector3> output)
    {
        for(int i=0;i<Ambient.Length;i++) Typeset(output,Ambient[i],SideCenters[i],.285f,5.7f,9+i);
        Typeset(output,Main[8],MainCenters[8],.29f,3.8f,14);
    }

    private void BuildWordMasks()
    {
        const int width = 512, height = 192, stride = 4 * width;
        byte[] atlas = new byte[stride * height * 4];
        // Keep an empty border in the scratch tile so the distance sweeps cannot
        // pick up strokes from a neighbouring phrase in the atlas.
        var distance = new float[(width+2)*(height+2)];
        Array.Fill(distance,float.PositiveInfinity);
        for (int i = 0; i < WordAreas.Length; i++)
        {
            void Layout(List<Vector3> points, Action<char,float,float,float> stamp = null)
            {
                if (i == 14)
                {
                    for (int row = 0; row < OpeningLines.Length; row++)
                        Typeset(points,OpeningLines[row],new Vector2(0,(1-row)*1.12f),.86f,10.7f,0,stamp);
                }
                else if (i < 8) Typeset(points, Main[i], MainCenters[i], .40f, 3.95f, 0, stamp);
                else if (i == 13) Typeset(points, Main[8], MainCenters[8], .29f, 3.8f, 0, stamp);
                else Typeset(points, Ambient[i-8], SideCenters[i-8], .285f, 5.7f, 0, stamp);
            }
            var points = new List<Vector3>();
            Layout(points);
            if (points.Count == 0) continue;
            Rect area = GlyphBounds(points);
            area = Rect.MinMaxRect(area.xMin-.38f,area.yMin-.46f,area.xMax+.38f,area.yMax+.46f);
            WordAreas[i] = area;
            int offset = i % 4 * width + i / 4 * height * stride;
            Layout(null, (c,x,y,em) =>
            {
                StampGlyph(atlas,offset,stride,width,height,area,c,x,y,em);
            });
            if (i < 14)
                ExpandStroke(atlas,offset,stride,width,height,area,i < 8 ? .083f : .059f,distance);
        }
        WordMasks = new Texture2D(stride,height*4,TextureFormat.R8,true,true)
            { name = "Market thought silhouettes", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        WordMasks.SetPixelData(atlas,0);
        WordMasks.Apply(true,true);
        glyphMasks.Clear();
    }
    private static void ExpandStroke(byte[] atlas, int offset, int stride, int width, int height,
        Rect area, float radius, float[] distance)
    {
        int pitch = width+2;
        float dx = area.width/width, dy = area.height/height;
        float diagonal = Mathf.Sqrt(dx*dx+dy*dy);
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int p = (y+1)*pitch+x+1;
            float axial = Mathf.Min(distance[p-1]+dx,distance[p-pitch]+dy);
            float corner = Mathf.Min(distance[p-pitch-1],distance[p-pitch+1])+diagonal;
            distance[p] = atlas[offset+y*stride+x] >= 96 ? 0 : Mathf.Min(axial,corner);
        }
        for (int y = height-1; y >= 0; y--)
        for (int x = width-1; x >= 0; x--)
        {
            int p = (y+1)*pitch+x+1;
            float axial = Mathf.Min(distance[p+1]+dx,distance[p+pitch]+dy);
            float corner = Mathf.Min(distance[p+pitch-1],distance[p+pitch+1])+diagonal;
            distance[p] = Mathf.Min(distance[p],Mathf.Min(axial,corner));
            float coverage = Mathf.Clamp01(.5f+(radius-distance[p])/Mathf.Max(dx,dy));
            atlas[offset+y*stride+x] = (byte)Mathf.RoundToInt(255*coverage);
        }
    }
    internal void StampGlyph(byte[] atlas, int offset, int stride, int width, int height,
        Rect area, char c, float x, float y, float em)
    {
        if (!glyphMasks.TryGetValue(c,out var g) || g.ink.Length == 0) return;
        float unit = em / Em;
        float left = x + g.left*unit, bottom = y + g.bottom*unit - .35f*em;
        float dx = area.width/width, dy = area.height/height;
        int x0 = Mathf.Max(0,Mathf.FloorToInt((left-area.xMin)/dx));
        int y0 = Mathf.Max(0,Mathf.FloorToInt((bottom-area.yMin)/dy));
        int x1 = Mathf.Min(width,Mathf.CeilToInt((left+g.width*unit-area.xMin)/dx));
        int y1 = Mathf.Min(height,Mathf.CeilToInt((bottom+g.height*unit-area.yMin)/dy));
        for (int py = y0; py < y1; py++)
        for (int px = x0; px < x1; px++)
        {
            int gx = Mathf.FloorToInt((area.xMin+(px+.5f)*dx-left)/unit);
            int gy = Mathf.FloorToInt((area.yMin+(py+.5f)*dy-bottom)/unit);
            if ((uint)gx >= g.width || (uint)gy >= g.height) continue;
            int pixel = offset + py*stride + px;
            atlas[pixel] = Math.Max(atlas[pixel],g.ink[gy*g.width+gx]);
        }
    }

    public List<Vector3> Related(int word)
    {
        var r=new List<Vector3>();
        var lines=Tails[word];
        float[] xs={-2.4f,2.35f,-1.50f,1.95f};
        for(int i=0;i<lines.Length;i++)
        {
            float x=xs[(i+word)%4];
            Typeset(r,lines[i],new Vector2(x,Mathf.Lerp(2.62f,-2.54f,(float)i/(lines.Length-1))),.43f,9.5f-Mathf.Abs(x)*.58f);
        }
        return r;
    }
    void BuildEventAtlas()
    {
        const int w=1280,h=96;
        Color32[] px=new Color32[w*h*7];
        var silhouette = new byte[w*h];
        var distance = new float[(w+2)*(h+2)];
        Array.Fill(distance,float.PositiveInfinity);
        var area = new Rect(-6.9f,-.55f,13.8f,1.10f);
        for(int row=0;row<7;row++)
        {
            Array.Clear(silhouette,0,silhouette.Length);
            int start = (6-row)*h*w;
            var points=new List<Vector3>();
            Typeset(points,Interruptions[row],Vector2.zero,.70f,12.6f);
            foreach(var p in points)
            {
                int x=Mathf.RoundToInt((p.x/13.8f+.5f)*w), y=Mathf.RoundToInt((p.y/1.10f+.5f)*h);
                for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                    if(x+dx>=0 && x+dx<w && y+dy>=0 && y+dy<h)
                        silhouette[(y+dy)*w+x+dx]=255;
            }
            for (int i=0; i<silhouette.Length; i++) px[start+i].g = silhouette[i];
            ExpandStroke(silhouette,0,w,w,h,area,.09f,distance);
            for (int i=0; i<silhouette.Length; i++) px[start+i].r = silhouette[i];
        }
        Events=new Texture2D(w,7*h,TextureFormat.RGBA32,true,true);
        Events.wrapMode=TextureWrapMode.Clamp;Events.SetPixels32(px);Events.Apply(true,true);
    }
    public void Dispose(){if(WordMasks!=null) UnityEngine.Object.Destroy(WordMasks);if(Events!=null) UnityEngine.Object.Destroy(Events);if(font!=null) UnityEngine.Object.Destroy(font);}
}
