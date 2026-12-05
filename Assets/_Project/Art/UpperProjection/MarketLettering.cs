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
    public Texture2D Events { get; private set; }
    public readonly List<(Vector3 home, Vector2 travel)> Opening = new();
    public readonly string[] Main, Ambient;
    public readonly string[][] Tails;
    static readonly string[] OpeningLines = {
        "맞다 급하게 나오느라", "오늘 약을 못 먹었네.", "어쩔 수 없지…"
    };
    static readonly string[] Interruptions = {
        "와르르!  뭐지?", "악, 큰일 날 뻔했다", "화장실 불 껐었나?",
        "아, 집에 보일러 안 끄고 나왔다!", "옷에 실밥이…",
        "어제 다이소에서 뭐 사려고 했는데 뭐지…", "뭐지?"
    };
    static readonly Vector2[] MainCenters = {
        new(-4.78f,2.35f),new(-1.13f,2.05f),new(1.04f,.96f),new(4.53f,2.80f),
        new(-4.57f,-.08f),new(3.97f,-.50f),new(-1.67f,-1.93f),new(4.04f,-2.55f),new(-4.78f,-3.09f)
    };
    static readonly float[] MainEm = {.52f,.33f,.48f,.34f,.37f,.46f,.53f,.41f};
    static readonly Vector2[] SideCenters = {new(-4.1f,3.81f),new(1.18f,3.77f),
        new(-2.83f,-3.85f),new(2.57f,-3.83f),new(-.32f,-3.13f)};
    // Each caller owns its runtime font and may release it independently.
    public static Font NewFont()
    {
        var face = Resources.Load<Font>("DancingPeoples");
        return face != null ? UnityEngine.Object.Instantiate(face) :
            Font.CreateDynamicFontFromOSFont(new[] { "Gulim", "Malgun Gothic", "Apple SD Gothic Neo" }, Em);
    }
    // Keyed by the original stroke sample, also used when building a branch transfer mesh.
    internal readonly Dictionary<Vector2,(Vector4 landing, Vector4 ports)> Routes = new();
    public MarketLettering(MarketThoughtChat chat)
    {
        string A(int i) => chat != null ? chat.Answer(i) : new[]{"치약","파워레인저","푸앙이","별 보기"}[i];
        Main = new[]{ "일단 고기\n담으러 가볼까", "아까 사려던 게\n뭐였더라", "오 레고 코너다",
            "저기 "+A(0)+"\n세일하네?", "저기는 라면\n시식행사 중인가?",
            "폰 진동…\n누구지?", "아까 주차장에서\n본 고양이 사진…", "지난번 캠핑\n진짜 재밌었는데", "어? "+A(2)+"다!" };
        Ambient = new[]{"심심한데 음악 들으면서 할까", "사람 너무 많다, 어지러워",
            "이렇게 놀러 나오는 게 얼마만이지", "계산대 줄 길겠다", "저기 지나가는 애기 귀엽다"};
        Tails = new string[][]{
            new[]{"와 이거 때깔 좋다","삼겹살 몇 근, 목살 몇 근?","잠깐만… 고기랑, 쌈이랑, 음료랑…","저번에 고기 좀 부족했으니까 넉넉히 담자"},
            new[]{"잠깐만… 사야 할 게 뭐였지?","고기랑, 쌈이랑, 음료랑…","코팡이 더 싸네, 장바구니에 담아 놔야겠다"},
            new[]{"어릴 때도 비쌌지만 여전히 비싸네","요즘 애들은 뭐 갖고 노나",A(1)+" 아직도 나오네?"},
            new[]{"아 이거 담을까 말까","맥주 사면 ○○ 보냉백 주는 거야?","아 귀엽다… 맥주 살 겸 이걸로 하나 살까"},
            new[]{"아 라면 냄새 장난 아니다","이쪽으로 온 김에 라면 시식이나 하고 가자","맛있네. 이따 고기랑 같이 먹으면 괜찮겠는데?"},
            new[]{"언제 카톡이 이렇게 쌓였지","아 맞다 이번 주 과제…","팀플 단톡 답장해야 하는데","갑자기 웬 공지? 중간 성적은 언제 올라오지?"},
            new[]{"그때 사진 찍어 놓은 거 있었는데 어디 있지","오? 이 사진 진짜 오랜만이다ㅋㅋㅋ","이 인형 아까 봤던 고양이랑 똑같이 생겼네"},
            new[]{"마시멜로 구워먹었던 게 좋았지","아 그때 사진 어디 있지?","캠핑 가면 "+A(3)+" 하고 싶었지"}
        };
        var alphabet = string.Concat(Main)+string.Concat(Ambient)+string.Concat(OpeningLines)
                      + string.Concat(Interruptions);
        foreach(var lines in Tails) alphabet += string.Concat(lines);
        font = NewFont();
        Cache(alphabet,field:true);
        BuildOpeningGrains();
        BuildWordMasks();
        BuildEventAtlas();
    }
    private void BuildOpeningGrains()
    {
        var random=new System.Random(1731);
        for(int line=0;line<OpeningLines.Length;line++)
        {
            int word=line*8;
            Typeset(null,OpeningLines[line],new Vector2(0,(1-line)*1.12f),.86f,10.7f,stamp:(c,left,baseline,size)=>
            {
                if(char.IsWhiteSpace(c)) { word++; return; }
                if(!glyphMasks.TryGetValue(c,out var glyph)) return;
                float unit=size/Em;
                bool Inside(Vector2 p)
                {
                    int x=Mathf.FloorToInt(p.x),y=Mathf.FloorToInt(p.y);
                    return (uint)x<glyph.width && (uint)y<glyph.height && glyph.ink[y*glyph.width+x]>=96;
                }
                // Measure a short path that can be travelled in both directions inside this stroke.
                float Reach(Vector2 p,Vector2 dir)
                {
                    int steps=0;
                    while(steps<8 && Inside(p+(steps+1)*dir) && Inside(p+(steps+.5f)*dir)) steps++;
                    return steps;
                }
                for(int i=0;i<glyph.width*glyph.height/3;i++)
                {
                    var p=new Vector2((float)random.NextDouble()*glyph.width,(float)random.NextDouble()*glyph.height);
                    if(!Inside(p)) continue;
                    float angle=(float)random.NextDouble()*Mathf.PI;
                    var direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                    Vector2 best=Vector2.zero;
                    float longest=-1;
                    for(int k=0;k<3;k++)
                    {
                        float reach=Mathf.Min(Reach(p,direction),Reach(p,-direction));
                        if(reach>longest) { longest=reach; best=direction; }
                        direction=new Vector2(.5f*direction.x-.8660254f*direction.y,
                                              .8660254f*direction.x+.5f*direction.y);
                    }
                    var home=new Vector3(left+(glyph.left+p.x)*unit,
                        baseline+(glyph.bottom+p.y)*unit-.35f*size,word);
                    Opening.Add((home,best*((.20f+longest*.91f)*unit)));
                }
            });
        }
        Opening.Sort((a,b)=>(a.home.x+.23f*a.home.y).CompareTo(b.home.x+.23f*b.home.y));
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

    internal void Cache(string text,Font face=null,bool field=false)
    {
        var unique = new HashSet<char>(text);
        unique.Remove('\n');
        face=face!=null ? face : font;
        face.RequestCharactersInTexture(string.Concat(unique),Em,Weight);
        var atlas = face.material.mainTexture;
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
        Typeset(points,Main[index],MainCenters[index],MainEm[index],3.92f,linkWords:true);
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
                if (i == 14)
                {
                    for (int row = 0; row < OpeningLines.Length; row++)
                        Typeset(points,OpeningLines[row],new Vector2(0,(1-row)*1.12f),.86f,10.7f,0,stamp);
                }
                else if (i < 8) Typeset(points, Main[i], MainCenters[i], MainEm[i], 3.92f, 0, stamp);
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
