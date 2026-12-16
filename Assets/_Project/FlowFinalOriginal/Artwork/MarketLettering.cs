// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System;
using System.Collections.Generic;
using UnityEngine;

// All visible Korean strokes, including the opening voices and the event atlas, come from this face.
internal sealed class MarketLettering : IDisposable
{
    const int Em = 64;
    const FontStyle Weight = FontStyle.Normal;
    readonly Dictionary<char, List<Vector2>> strokes = new Dictionary<char, List<Vector2>>();
    readonly Dictionary<char,List<Vector2>> fieldStrokes = new();
    readonly Dictionary<char, float> advances = new Dictionary<char, float>();
    readonly Dictionary<char, (int width, int height, int left, int bottom, byte[] ink)> glyphMasks = new();
    public Texture2D WordMasks { get; private set; }
    // Eight main thoughts, six peripheral thoughts and the three-line opening phrase.
    public readonly Rect[] WordAreas = new Rect[15];
    readonly Font font;
    public readonly List<(Vector3 home, Vector2 travel)> Opening = new();
    public readonly string[] Main, Ambient;
    public readonly string[][] Tails;
    internal static readonly string[] Interruptions = {
        "깜짝이야…\n뭐가 쏟아졌나?", "아, 큰일 날 뻔했다", "화장실 불 껐었나?",
        "아, 집에 보일러\n안 끄고 나왔다!", "옷에 실밥이…",
        "어제 다있소에서\n뭐 사려고 했더라…"
    };
    static readonly Vector2[] MainCenters = {
        new(-4.91f,2.27f),new(-.54f,2.49f),new(.52f,.28f),new(4.51f,2.27f),
        new(-4.48f,-.16f),new(4.92f,-.10f),new(-.64f,-2.02f),new(4.21f,-2.38f),new(-5.10f,-2.62f)
    };
    static readonly float[] MainEm = {.52f,.33f,.48f,.34f,.37f,.46f,.53f,.41f};
    const float MainWidth = 3.92f;
    internal static int ProjectedEm(int style,float pixelsPerUnit) => Mathf.RoundToInt(MainEm[style]*pixelsPerUnit);
    internal static int ProjectedWidth(float pixelsPerUnit) => Mathf.RoundToInt(MainWidth*pixelsPerUnit)+8;
    static readonly Vector2[] SideCenters = {new(-4.1f,3.81f),new(1.18f,3.77f),
        new(-4.0f,-3.85f),new(4.11f,-3.83f),new(.15f,-3.64f)};
    static MarketLettering()
    {
        // Re-space the anchors only. Typesetting, masks and interaction all use these centres.
        for (int i=0;i<MainCenters.Length;i++) MainCenters[i].x*=ThoughtFringe.WidthRatio;
        for (int i=0;i<SideCenters.Length;i++) SideCenters[i].x*=ThoughtFringe.WidthRatio;
    }
    // Unity owns the imported dynamic font. Callers own only their textures.
    static Font sharedFont;
    static float nextReload;
    // 글꼴 그림판과 글자 위치(UV)가 맞는지: 한 글자의 UV 폭 × 그림판 크기 ≈ 글자 픽셀 크기
    static bool AtlasMatches(Font f)
    {
        f.RequestCharactersInTexture("가", Em, FontStyle.Normal);
        var tx = f.material ? f.material.mainTexture : null;
        if (tx == null || tx.width <= 0 || tx.height <= 0) return false;
        if (!f.GetCharacterInfo('가', out CharacterInfo g, Em, FontStyle.Normal)) return true;
        float want = Mathf.Max(g.glyphWidth, g.glyphHeight);
        if (want < 4) return true;
        float have = Mathf.Max(Mathf.Abs(g.uvTopRight.x - g.uvBottomLeft.x) * tx.width,
                               Mathf.Abs(g.uvTopRight.y - g.uvBottomLeft.y) * tx.height);
        return have > want * .6f && have < want * 1.6f;
    }
    public static Font GetFont()
    {
        if (!sharedFont)
            sharedFont = Resources.Load<Font>("DancingPeoples") ??
                Font.CreateDynamicFontFromOSFont(new[] { "Gulim", "Malgun Gothic", "Apple SD Gothic Neo" }, Em);
        // 12/17: 보정 장면을 거쳐 오면 이 글꼴이 예전 그림판(256×512)을 가리킨 채 글자 위치는 다른 그림판 기준이 됨
        // → 글자 점이 비어 위 화면이 통째로 안 만들어짐(검은 화면). 맞지 않으면 글꼴을 메모리에서 내렸다 다시 불러온다.
        // (동적 글꼴 복제는 Unity가 막음)
        if (sharedFont && sharedFont.dynamic && !AtlasMatches(sharedFont) && Time.unscaledTime >= nextReload)
        {
            nextReload = Time.unscaledTime + 2f;
            try { Resources.UnloadAsset(sharedFont); } catch (Exception) { }
            sharedFont = Resources.Load<Font>("DancingPeoples") ?? sharedFont;
            Debug.Log("[위 화면] 글꼴 그림판이 맞지 않아 다시 불러옴 → " + (AtlasMatches(sharedFont) ? "맞음" : "아직 안 맞음"));
        }
        return sharedFont;
    }
    // Keyed by the original stroke sample, also used when building a branch transfer mesh.
    internal readonly Dictionary<Vector2,(Vector4 landing, Vector4 ports)> Routes = new();
    // Share the sampled face and carrier bank, but never write the camp's
    // glyph coordinates or visual threads into the market's stored routes.
    internal MarketLettering NewFieldLayout() => new MarketLettering(this);
    private MarketLettering(MarketLettering source)
    {
        font=source.font;
        fieldStrokes=source.fieldStrokes;
        advances=source.advances;
        Opening=source.Opening;
        WordAreas=Array.Empty<Rect>();
    }

    public MarketLettering(MarketThoughtChat chat)
    {
        string A(int i) => MarketThoughtChat.NoSurveyAnswer(i);   // 12/16: 설문 답 · 설문 예시를 쓰지 않고 화면 속 물건으로 고정
        Main = new[]{ "일단 고기\n담으러 가볼까", "아까 사려던 게\n뭐였더라", "오 레고 코너다",
            "저기 "+A(0)+"\n행사하네?", "저기는 라면\n시식행사 중인가?",
            "뭐지,\n연락 왔나?", "아까 그 고양이\n사진 다시 볼까?", "지난번 캠핑\n진짜 재밌었는데", "어? "+A(2)+"다!" };   // 12/15 고양이 사진: 사진을 다시 보려는 마음으로 (사용자 메모 MA-6, Docs/COLLAB.md)
        Ambient = new[]{"심심한데 음악 들으면서 할까", "사람 너무 많다, 어지러워",
            "이렇게 놀러 나오는 게 얼마 만이지", "계산대 줄 길겠다", "저기 지나가는 애기 귀엽다"};
        Tails = new string[][]{
            new[]{"와 이거 때깔 좋다","몇 근 사기로 했더라? 삼겹살이었나, 목살이었나","잠깐만… 고기랑, 쌈이랑, 음료랑…","저번에 고기 좀 부족했으니까 넉넉히 담자"},
            new[]{"잠깐만… 사야 할 게 뭐였지?","고기랑, 쌈이랑, 음료랑…","코팡이 더 싸네, 장바구니에 담아 놔야겠다"},
            new[]{"어릴 때도 비쌌지만 여전히 비싸네","요즘 애들은 뭐 갖고 노나",A(1)+" 아직도 나오네?"},
            new[]{"아 이거 담을까 말까","맥주 사면 고양이 보냉백 주는 거야?","귀엽다… 캠핑 가서 마시면 딱이겠다"},
            new[]{"아 라면 냄새 장난 아니다","이쪽으로 온 김에 라면 시식이나 하고 가자","맛있네. 이따 고기랑 같이 먹으면 괜찮겠는데?"},
            new[]{"언제 카톡이 이렇게 쌓였지","아 맞다 이번 주 과제…","팀플 단톡 답장해야 하는데","갑자기 웬 공지? 중간 성적은 언제 올라오지?"},
            new[]{"그때 사진 찍어 놓은 거 있었는데 어디 있지","오? 이 사진 진짜 오랜만이다ㅋㅋㅋ","이런 고양이 인형 장난감 코너에 있으려나?"},
            new[]{"마시멜로 구워 먹었던 게 좋았지","아 그때 사진 어디 있지?","캠핑 가면 "+A(3)+" 하고 싶었지"},
            new[]{"맥주 사면 고양이 보냉백 주는 거야?","아 귀엽다…\n맥주 살 겸 이걸로 하나 살까","앞으로 D마트 올 일 없는데…\n오늘 아니면 못 사는데"}   // 12/15 M8 캔맥주 (flow m_bag · m_cute · m_dmart)
        };
        var alphabet = string.Concat(Main)+string.Concat(Ambient)
                      + string.Concat(Interruptions);
        foreach(var lines in Tails) alphabet += string.Concat(lines);
        font = GetFont();
        Cache(alphabet,field:true);
        BuildOpeningGrains();
        BuildWordMasks();
    }
    private void BuildOpeningGrains()
    {
        var random=new System.Random(1731);
        // The waterfall hands loose strands to the market words across the whole frame.
        for(int i=0;i<4096;i++)
        {
            float u=(float)random.NextDouble(), v=(float)random.NextDouble();
            int lane=i%5;
            float a=u*7+lane*.8f;
            var point=new Vector3((u-.5f)*13,(lane-2)*.88f+.54f*Mathf.Sin(a)+(v-.5f)*.6f,lane);
            Opening.Add((point,new Vector2(.08f,.025f*Mathf.Cos(a))));
        }
        Opening.Sort((a,b)=>(a.home.x+.23f*a.home.y).CompareTo(b.home.x+.23f*b.home.y));
    }

    public List<Vector3> Story(int word)
    {
        int[] rows = { 3, 0, 0, 1, 2, 2, 0, 0, 0 };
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

    internal void Cache(string text,Font face=null,bool field=false)
    {
        var unique = new HashSet<char>(text);
        unique.Remove('\n');
        face=face!=null ? face : font;
        if (face == sharedFont) GetFont();   // 12/17: 그림판이 어긋나 있으면 다시 불러온 뒤 읽음
        face.RequestCharactersInTexture(string.Concat(unique),Em,Weight);
        var atlas = face.material.mainTexture;
        // 12/16 (COLLAB): 글꼴 그림판이 아직 0×0일 때가 있어 GetTemporary 예외 → 보정 뒤 위 화면이 멈춤. 한 번 더 요청, 그래도 0이면 넘어감
        if (atlas == null || atlas.width <= 0 || atlas.height <= 0) { face.RequestCharactersInTexture(string.Concat(unique),Em,Weight); atlas = face.material.mainTexture; }
        if (atlas == null || atlas.width <= 0 || atlas.height <= 0) { Debug.LogWarning("MarketLettering: font atlas is empty, glyph cache skipped"); return; }
        var temp = RenderTexture.GetTemporary(atlas.width,atlas.height,0,RenderTextureFormat.ARGB32);
        var old = RenderTexture.active;
        var readable = new Texture2D(atlas.width,atlas.height,TextureFormat.RGBA32,false,true);
        try {
            Graphics.Blit(atlas,temp); RenderTexture.active=temp;
            readable.ReadPixels(new Rect(0,0,atlas.width,atlas.height),0,0);
            var pixels=readable.GetPixels32();
            foreach(char c in unique)
            {
                if(!face.GetCharacterInfo(c,out CharacterInfo g,Em,Weight)) continue;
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
                var mask=glyphMasks[c].ink;
                void Sample(List<Vector2> samples,int stride)
                {
                    for(int y=1;y<g.glyphHeight;y+=stride)
                    for(int x=1+(y/stride)%2;x<g.glyphWidth;x+=stride)
                        if(mask[y*g.glyphWidth+x]>=100)
                            samples.Add(new Vector2((g.minX+x+.5f)/Em,(g.minY+y+.5f)/Em-.35f));
                }
                Sample(dots,3);
                if(field)
                {
                    var fine=new List<Vector2>();
                    Sample(fine,2);
                    fieldStrokes[c]=fine;
                }
            }
        } finally { RenderTexture.active=old;RenderTexture.ReleaseTemporary(temp); UnityEngine.Object.Destroy(readable); }
    }
    float Advance(char c) => advances.TryGetValue(c,out float advance) ? advance : .5f;
    // Wrap at the same advances used by Typeset so long Korean lines retain their em.
    internal string WrapAtSize(string text, int em, int maxWidth)
    {
        var result = new System.Text.StringBuilder(text.Length+6);
        float limit = maxWidth/(float)em, space = Advance(' ');
        foreach (var row in text.Split('\n'))
        {
            if (result.Length > 0) result.Append('\n');
            float used=0;
            foreach (var word in row.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                float run=0;
                foreach (char c in word) run+=Advance(c);
                if (used>0)
                {
                    if (used+space+run>limit) { result.Append('\n'); used=0; }
                    else { result.Append(' '); used+=space; }
                }
                foreach (char c in word)
                {
                    float step=Advance(c);
                    if (used>0 && used+step>limit) { result.Append('\n'); used=0; }
                    result.Append(c);
                    used+=step;
                }
            }
        }
        return result.ToString();
    }
    internal void Typeset(List<Vector3> output,string text,Vector2 center,float em,float maxWidth,int group=0,
        Action<char,float,float,float> stamp = null,bool tagWords=false,bool linkWords=false,List<Vector4> frames=null)
    {
        int glyphIndex=0;
        var rows=text.Split('\n');
        var words = linkWords ? new List<List<Vector2>>() : null;
        float max=0;
        foreach(string row in rows){float w=0;foreach(char c in row) w+=Advance(c);max=Mathf.Max(max,w);}
        em=Mathf.Min(em,maxWidth/Mathf.Max(.01f,max));
        for(int i=0;i<rows.Length;i++)
        {
            if (tagWords && i>0) group++;
            float width=0;foreach(char c in rows[i])width+=Advance(c);
            float x=center.x-.5f*width*em;
            float y=center.y+(.5f*(rows.Length-1)-i)*em*1.22f;
            List<Vector2> current = null;
            foreach(char c in rows[i])
            {
                if (char.IsWhiteSpace(c))
                {
                    if (tagWords) group++;
                    current = null;
                }
                stamp?.Invoke(c,x,y,em);
                if(output != null && (linkWords ? fieldStrokes : strokes).TryGetValue(c,out var dots))
                {
                    if (linkWords && current == null && dots.Count > 0)
                    {
                        current = new List<Vector2>();
                        words.Add(current);
                    }
                    // A shared local frame lets grains separate while the syllable stays in its word.
                    var frame=new Vector4(x+Advance(c)*em*.5f,y,em,glyphIndex++);
                    foreach (var d in dots)
                    {
                        var point = new Vector2(x+d.x*em,y+d.y*em);
                        output.Add(new Vector3(point.x,point.y,group));
                        frames?.Add(frame);
                        current?.Add(point);
                        if (linkWords) GlyphFrames[point]=frame;
                    }
                }
                x+=Advance(c)*em;
            }
        }
        if (linkWords) LinkWords(words);
    }

    internal readonly Dictionary<Vector2,Vector4> GlyphFrames = new();

    void LinkWords(List<List<Vector2>> words)
    {
        // A word hands grains to the next word in reading order, including line breaks.
        // Use a real point on either facing edge to bundle the routes into a fine thread.
        Vector2 FacingPoint(List<Vector2> samples, Vector2 toward)
        {
            Vector2 best = samples[0];
            foreach (var p in samples)
                if ((p-toward).sqrMagnitude < (best-toward).sqrMagnitude) best=p;
            return best;
        }
        for (int i=0; i<words.Count; i++)
        {
            int next = i+1 < words.Count ? i+1 : Mathf.Max(0,i-1);
            var source = words[i];
            var target = words[next];
            Vector2 exit = FacingPoint(source,target[target.Count/2]);
            Vector2 entry = FacingPoint(target,exit);
            var ports = new Vector4(exit.x,exit.y,entry.x,entry.y);
            for (int j=0; j<source.Count; j++)
            {
                Vector2 end = target[(j*97+17)%target.Count];
                Routes[source[j]] = (new Vector4(end.x,end.y,i,next),ports);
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
        Typeset(points,Main[index],MainCenters[index],MainEm[index],MainWidth,linkWords:true);
        return points;
    }
    public void AddBackground(List<Vector3> output)
    {
        for(int i=0;i<Ambient.Length;i++) Typeset(output,Ambient[i],SideCenters[i],.285f,5.7f,9+i,linkWords:true);
        Typeset(output,Main[8],MainCenters[8],.29f,3.8f,14,linkWords:true);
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
                if (i == 14) return;
            else if (i < 8) Typeset(points, Main[i], MainCenters[i], MainEm[i], MainWidth, 0, stamp);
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
    public void Dispose(){if(WordMasks!=null) UnityEngine.Object.Destroy(WordMasks);}
}
}
