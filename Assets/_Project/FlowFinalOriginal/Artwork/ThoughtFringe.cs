// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

internal sealed class ThoughtFringe
{
    // Keep the same 900-unit type grid vertically. Only the page width changes.
    internal const float WidthRatio = ADHD.Output.ExhibitionOutput.WallWidth / (float)ADHD.Output.ExhibitionOutput.FilmWidth;
    internal static readonly Vector2 CanvasSize = new(1600 * WidthRatio, 900);
    internal const float ExhibitionDwell = 2.5f;   // 12/18 사용자: 풍경 질문(2초)과 비슷하게 (예전 3.3초). 되돌리기: 3.3f
    // Seconds since each phrase's cue, shared by both wall shaders and hit tests.
    internal const float GatherSeconds = 4.95f;
    const float FirstCue = .20f, CueStep = .42f;
    internal static float Cue(int slot) => FirstCue + (slot*5 % 14)*CueStep;
    internal const float LastArrival = FirstCue + 13*CueStep + GatherSeconds;
    // LowerScreenSound plays at native speed and detects the end of its four-second cue.
    internal const float SoundLock = 4f;
    internal static float SoundTime(float held) =>
        SoundLock - ExhibitionDwell + Mathf.Clamp(held,0,ExhibitionDwell);
    internal const float TailDwell = ExhibitionDwell;   // 12/17 사용자: 꼬리 생각 고르는 시간이 짧음 → 메인 생각과 같게 (예전 1.15초)
    // Fallback scale for the GUI lettering when the shared shader is unavailable.
    internal const float MainSwell = .62f;
    private const float TailSwell = .18f;          // 자리 배치용 (꼬리 생각끼리 위치는 예전 그대로)
    // 12/17 사용자: 꼬리 생각도 메인처럼 커지게 → 바라보는 동안 메인과 같은 크기 · 같은 곡선
    private const float TailReadSwell = MainSwell;
    static float TailInflate(float t) { t = Mathf.Clamp01(t); return Mathf.Lerp(t, Mathf.SmoothStep(0, 1, t), .5f); }
    internal const float ShowAfter = ExhibitionDwell;
    internal const float ReturnSeconds = .72f;
    internal const float SparkLife = 3.30f;
    // Keep the authored chapter markers for sound, seeks and the next film.
    // The picture can now begin while the selected word is still dissolving.
    internal const float OverlapSeconds = 2.76f;
    internal const float FirstGrains = 1.08f;
    internal static float PictureAt(int phrases) => .68f + Mathf.Max(0,phrases-2)*.53f;
    internal static float PictureAge(float age,float cue)
    {
        // Age is relative to the original picture marker. Ease into a long,
        // readable silhouette and rejoin the camera with unit velocity.
        const float meet = 5.25f;
        if (age>=meet || cue<=FirstGrains) return age;
        float span=meet+cue-FirstGrains;
        float u=1+(age-meet)/span;
        if (u<=0) return age+cue-FirstGrains;
        return u*u*(3-2*u)*meet + u*(1-u)*span*(.80f*(1-u)-u);
    }
    internal static float PictureOpacity(float age) =>
        Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.10f,1.95f,age));

    // The only visible ink at commitment is the central caption. Sample
    // its current once, before the silhouette opens across the room.
    internal static Vector2[] Embers(float aspect,float unitsPerHeight)
    {
        var origins=new List<Vector2>(768);
        var rng=new System.Random(216);
        float Sample() => (float)rng.NextDouble();
        const float age=FirstGrains+.64f;
        for(int j=0;j<768;j++)
        {
            Vector2 grain = new(Sample(),Sample());
            Vector2 stroke = new((Sample()-.5f)*2.18f,(Sample()-.5f)*.50f);
            float wave=.23f*stroke.x+.37f*stroke.y+.093f*Mathf.Sin(stroke.x*2.7f+stroke.y);
            float delay=.34f*Mathf.Clamp01(.48f+wave)+.26f*grain.x;
            float t=Mathf.Max(0,age-delay);
            float amount=Mathf.SmoothStep(0,1,t/(.83f+.31f*grain.y));
            float run=t*t/(t+.47f);
            float depth=1/(1+run*(.62f+.65f*grain.y));
            // Mirror the reading hub's stream in MarketLetterBurst.hlsl.
            float phase=1.56f*stroke.x+.93f*stroke.y+.63f*(grain.x-.5f);
            float eddy=Mathf.Sin(.91f*phase+.99f*run);
            Vector2 curl=new(.78f*eddy+.17f,.42f*Mathf.Sin(1.23f*phase-1.02f*run)+.46f);
            float angle=2*Mathf.PI*grain.y+.82f*run;
            Vector2 current=curl+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*Mathf.Sqrt(grain.x)*(.09f+.34f*run);
            Vector2 delta=stroke*depth+amount*current*Mathf.Sqrt(depth);
            delta.x /= aspect;
            Vector2 uv = ThoughtGrainFormation.PageUV(Hub+delta*unitsPerHeight,aspect);
            if (Mathf.Abs(uv.x-.5f)<.5f*WidthRatio && uv.y>0 && uv.y<1) origins.Add(uv);
        }
        return origins.ToArray();
    }
    // The hub is a reminder; the surrounding dots are the readable choices.
    internal const float HubScale = .64f;
    private const int TypeSize = 40;
    private const int TypeWidth = 430;
    private const float Margin = .036f;
    internal static readonly Vector2 Hub = new(.5f,.5f);
    internal readonly Vector2 ParentSize;
    private readonly IReadOnlyList<string> linkIds;
    internal string LinkId(int row) => linkIds[row];
    private readonly CampDotType.Label[] labels;
    private readonly Rect[] bounds;
    private readonly float[] starts, durations;
    private readonly Material dotMaterial;
    private readonly Vector2[] drift;
    private readonly Stroke[] strokes;
    private float sampledAt = -1;
    private int focus = -1;
    private float held;

    internal ThoughtFringe(CampDotType dots, IReadOnlyList<string> words, IReadOnlyList<string> ids,
        Rect original, Material dotMaterial, bool wall=false, bool fromFilm=false)
    {
        linkIds = ids;
        drift = new Vector2[words.Count];
        strokes = new Stroke[words.Count];
        ParentSize = original.size * (HubScale + .05f);
        this.dotMaterial = dotMaterial;
        labels = new CampDotType.Label[words.Count];
        bounds = new Rect[words.Count];
        starts = new float[words.Count];
        durations = new float[words.Count];
        // The approach cut still occupies the wall when its tails are created.
        // Delay the same clock used by painting, connectors and hit testing.
        float next = fromFilm ? BranchLandscape.FilmClearSeconds : wall ? .72f : .65f;
        for (int i = 0; i < words.Count; i++)
        {
            CampDotType.Label label = Label(dots, words[i]);
            labels[i] = label;
            Vector2 size = new(label.Size.x / CanvasSize.x, label.Size.y / CanvasSize.y);
            bounds[i] = new Rect(Vector2.zero, size);
            float rhythm = Mathf.Repeat(words[i].Length*.137f + original.center.x*3.71f + i*.618f, 1);
            starts[i] = next;
            durations[i] = (fromFilm ? 2.12f : wall ? 1.68f : .72f) + .12f * rhythm;
            // Keep the stagger, including on the six-line fire branch.
            next += Mathf.Min(.32f, 1.05f / Mathf.Max(1, words.Count-1)) + .04f * rhythm;
        }
        PlaceAroundHub(original);
        // Preserve the authored direction and key for each thought, then
        // measure its actual type on the taller page. Padding stays in gaze UVs.
        if(wall)
        {
            ParentSize=new Vector2(ParentSize.x,ParentSize.y*.5f);
            for(int i=0;i<Count;i++) bounds[i]=OnWall(bounds[i]);
        }
    }

    internal static Rect OnWall(Rect box) =>
        Centered(box.center,new Vector2(box.width,.5f*box.height));

    internal static Material CreateMaterial(bool paper = false)
    {
        Shader shader = Resources.Load<Shader>("ThoughtFringeDots");
        if (shader == null || !shader.isSupported) return null;
        var material = new Material(shader) { hideFlags = HideFlags.DontSave };
        material.SetFloat("_Paper",paper ? 1 : 0);
        return material;
    }

    internal static void Warm(CampDotType dots, IEnumerable<string> words)
    {
        foreach (string wordsInThought in words) Label(dots, wordsInThought);
    }

    private static CampDotType.Label Label(CampDotType dots, string words) =>
        dots.Get(dots.WrapAtSize(words, TypeSize, TypeWidth), TypeSize, TypeWidth);

    private void PlaceAroundHub(Rect original)
    {
        // Choose the orientation once, avoiding a new tail at the old fixation.
        // Row order, label sizes and gaze rectangles are shared by both chapters.
        Rect parent=Centered(Hub,ParentSize);
        Rect previous=Padded(original,.022f,.035f);
        var candidates=new Rect[Count];
        float best=float.PositiveInfinity;
        for(int r=0;r<24;r++)
        {
            float turn=2*Mathf.PI/Count;
            float angle=(Count%2==1 ? -Mathf.PI*.5f : Count==4 ? turn*.5f : 0)+r*turn/24;
            float cost=.005f*Mathf.Min(r,24-r);
            for(int i=0;i<Count;i++)
            {
                float a=angle+i*turn;
                Vector2 center=Hub+new Vector2(.336f*Mathf.Cos(a),.341f*Mathf.Sin(a));
                Vector2 size=labels[i].Size/CanvasSize;
                Rect reading=Centered(center,size*(1+TailSwell));
                candidates[i]=reading;
                cost+=Overlap(previous,reading)*36;
                cost+=Overlap(Padded(reading,.028f,.042f),parent)*32000;
                if(reading.xMin<Margin || reading.xMax>1-Margin ||
                    reading.yMin<Margin || reading.yMax>1-Margin) cost+=1000;
                for(int j=0;j<i;j++)cost+=Overlap(Padded(reading,.086f,.137f),candidates[j])*32000;
            }
            if(cost>=best)continue;
            best=cost;
            for(int i=0;i<Count;i++)bounds[i]=Centered(candidates[i].center,labels[i].Size/CanvasSize);
        }
    }

    internal static Rect Centered(Vector2 location, Vector2 size) => new(location - size * .5f, size);
    // Compute the same dividing line from either side, using the two unstressed
    // labels. Inflation, tracking tolerance and arrival timing cannot move it.
    // Both sides give up half the clearance. Keep the gap even for mouse input.
    internal static Rect Exclusive(Rect area, Rect[] ink, int index)
    {
        Rect own=ink[index];
        Vector2 lo=Vector2.Max(area.min,Vector2.zero), hi=Vector2.Min(area.max,Vector2.one);
        for(int i=0;i<ink.Length;i++)
        {
            if(i==index || ink[i].width<=0) continue;
            var other=ink[i];
            Vector2 d=other.center-own.center;
            if(d.sqrMagnitude<1e-8f) return default;
            Vector2 space=new Vector2(Mathf.Abs(d.x),Mathf.Abs(d.y))-(own.size+other.size)*.5f;
            int axis=space.x*CanvasSize.x>=space.y*CanvasSize.y ? 0 : 1;
            if(Mathf.Abs(d[axis])<.0001f) axis=1-axis;
            float width=Mathf.Abs(d[axis]);
            // Clamp for extraordinarily long phrases, so each centre remains reachable.
            float clearance=Mathf.Min(16f/CanvasSize[axis],width*.13f);
            float mid=(own.center[axis]+other.center[axis])*.5f;
            float bias=Mathf.Clamp((own.size[axis]-other.size[axis])*.25f,-width*.28f,width*.28f);
            if(d[axis]>0) hi[axis]=Mathf.Min(hi[axis],mid+bias-clearance);
            else lo[axis]=Mathf.Max(lo[axis],mid-bias+clearance);
        }
        return Rect.MinMaxRect(lo.x,lo.y,Mathf.Max(lo.x,hi.x),Mathf.Max(lo.y,hi.y));
    }

    internal readonly struct MainTarget
    {
        internal readonly Rect Area;
        private readonly Vector2 center, half, pad;
        internal MainTarget(Rect[] ink,int index,float swell,bool eyes,Vector2 mousePad)
        {
            center=ink[index].center;
            half=Vector2.Scale(ink[index].size*.5f,Vector2.one+new Vector2(.45f,.51f)*swell);
            // Reserve a little more height for vertical gaze noise. The rounded
            // corners and physical separators stay in effect while following a word.
            pad=eyes ? Vector2.Scale(Vector2.Max(new Vector2(.026f,.042f),new Vector2(.080f,.083f)-half)
                +new Vector2(.009f,.014f)*Mathf.Clamp01(swell*5),FlowRehearsal.ChoiceHitScale) : mousePad;   // 12/17 관람객별 여유 100~125% (여유만, 이웃과는 Exclusive로 잘림)
            Area=Exclusive(Centered(center,(half+pad)*2),ink,index);
        }
        internal bool Contains(Vector2 point)
        {
            if(!Area.Contains(point)) return false;
            if(pad.x<=0 || pad.y<=0) return true;
            Vector2 d=point-center;
            var outside=Vector2.Max(Vector2.zero,new Vector2(Mathf.Abs(d.x),Mathf.Abs(d.y))-half);
            return (outside/pad).sqrMagnitude<=1;
        }
    }

    private static Rect Padded(Rect box, float x, float y) =>
        Rect.MinMaxRect(box.xMin - x, box.yMin - y, box.xMax + x, box.yMax + y);

    private static float Overlap(Rect a, Rect b) =>
        Mathf.Max(0, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin)) *
        Mathf.Max(0, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin));

    internal bool Covers(Rect area)
    {
        for (int i = 0; i < bounds.Length; i++)
            if (Overlap(Padded(BoundsAt(i), .022f, .031f), area) > .00025f) return true;
        return false;
    }

    static float Border(Vector2 half, Vector2 axis) =>
        Mathf.Min(half.x/Mathf.Max(.001f,Mathf.Abs(axis.x)),half.y/Mathf.Max(.001f,Mathf.Abs(axis.y)));

    // Shared drawing and exclusion geometry, in bottom-origin paper coordinates.
    internal (Vector2 a,Vector2 b,Vector2 knot,float bend,float turn) Link(int row,float age)
    {
        Vector2 hub=Hub*CanvasSize;
        Rect box=VisibleBounds(row);
        Vector2 end=new Vector2(box.center.x,1-box.center.y)*CanvasSize;
        Vector2 axis=(end-hub).normalized;
        Vector2 normal=new(-axis.y,axis.x);
        Vector2 a=hub+axis*(Border(ParentSize*CanvasSize*.5f,axis)+10);
        Vector2 b=end-axis*(Border(box.size*CanvasSize*.5f,axis)+9);
        float bend=Mathf.Min(44,(b-a).magnitude*.14f);
        float turn=Mathf.Sin(2.39996f*row+age*.35f)*.48f+(row%2==0 ? .64f : -.64f);
        return (a,b,Vector2.Lerp(a,b,.48f)+normal*(turn*bend),bend,turn);
    }

    internal void ResetFocus()
    {
        focus = -1;
        held = 0;
        sampledAt = -1;
        Array.Clear(strokes,0,strokes.Length);
    }

    // Render-only fingertip and wake. Keeping one per caption lets the first
    // phrase settle even if the eye jumps straight to a different phrase.
    private struct Stroke
    {
        public Vector2 tip, wake;
        public float strength;

        public void Sample(Vector2 point, bool near, float dt, bool eyes)
        {
            if (near)
            {
                if (strength < .003f || (point-tip).sqrMagnitude > 260*260)
                {
                    tip = wake = point;
                    strength = 0;
                }
                Vector2 last = tip;
                tip = Vector2.Lerp(tip,point,1-Mathf.Exp(-dt*(eyes ? 19f : 44f)));
                wake = Vector2.Lerp(wake,last,1-Mathf.Exp(-dt*9f));
            }
            strength = Mathf.Lerp(strength,near ? 1 : 0,1-Mathf.Exp(-dt*(near ? 20 : 8)));
        }
    }

    private void SampleStrokes(Vector2 pointer, float now, bool eyes)
    {
        float dt = sampledAt<0 ? 0 : Mathf.Clamp(now-sampledAt,0,.1f);
        sampledAt = now;
        bool valid = pointer.x>=0 && pointer.x<=1 && pointer.y>=0 && pointer.y<=1;
        for (int i=0;i<Count;i++)
        {
            Rect box = VisibleBounds(i);
            Vector2 point = (pointer-box.center)*CanvasSize;
            Vector2 reach = box.size*CanvasSize*.5f + Vector2.one*154;
            bool near = valid && Mathf.Abs(point.x)<reach.x && Mathf.Abs(point.y)<reach.y;
            strokes[i].Sample(point,near,dt,eyes);
        }
    }

    internal int FocusedRow => focus;
    internal float FocusProgress => Mathf.Clamp01(held / TailDwell);

    internal Rect VisibleBounds(int row) => Centered(CenterAt(row),
        bounds[row].size*(1+TailReadSwell*(row==focus ? TailInflate(FocusProgress) : 0)));

    // Keep the target fixed in the same coordinates as the glyphs. Allow for
    // vertical tracking noise and for the dots moving past the edge of the ink.
    internal Rect Target(int row, bool eyes)
    {
        Rect ink=VisibleBounds(row);
        if (!eyes) return Exclusive(ink,bounds,row);
        bool following = row==focus && held>0;
        Vector2 pad = FlowRehearsal.ChoiceHitScale;   // 12/17 관람객별 여유 100~125%
        Vector2 size = Vector2.Max(ink.size+Vector2.Scale(new Vector2(.052f,.082f),pad),Vector2.Max(ink.size,Vector2.Scale(new Vector2(.153f,.163f),pad)));
        if (following) size+=Vector2.Scale(new Vector2(.024f,.034f),pad);
        return Exclusive(Centered(ink.center,size),bounds,row);
    }

    internal CampDotType.Label LabelAt(int row) => labels[row];
    internal int Count => labels.Length;
    internal float Arrival(int row,float age) => Mathf.Clamp01((age-starts[row])/durations[row]);
    internal Rect BoundsAt(int row) => Centered(CenterAt(row),bounds[row].size);
    internal Vector2 CenterAt(int row) => bounds[row].center+drift[row];

    // Long and short currents overlap. Neither axis reflects off a boundary.
    internal static Vector2 AirDrift(int index, float time)
    {
        float a = index * 2.39996f, t = time * (.135f + .015f*(index%5));
        return new Vector2(.61f*Mathf.Sin(t+a+.72f*Mathf.Sin(.51f*t+a))
            + .27f*Mathf.Cos(.59f*t-1.7f*a) + .12f*Mathf.Sin(1.83f*t),
            .61f*Mathf.Cos(.79f*t+1.17f*a) + .30f*Mathf.Sin(.39f*t-a) + .09f*Mathf.Cos(1.48f*t+a));
    }

    // Both chapters share one set of fixed reading targets until a tail is chosen.
    internal sealed class Preview
    {
        // 12/17 사용자: 꼬리 생각을 볼 때도 응시 소리. 꼬리 단계인지 · 지금 보는 꼬리와 쌓인 초 (읽기만)
        internal bool TailStage => Active != null && selected < 0;
        internal bool TailFocus(out int row, out float held)
        {
            row = -1; held = 0f;
            if (Active == null || selected >= 0 || Active.focus < 0 || Active.held <= 0f) return false;
            row = Active.focus; held = Active.held; return true;
        }
        internal readonly BranchAssist Assist = new();
        internal int Word { get; private set; } = -1;
        internal ThoughtFringe Active { get; private set; }
        internal float Since { get; private set; }
        int selected = -1;
        float confirmedAt, previous;
        bool delivered, usingEyes;
        internal const int NearTail = -2;

        // 12/17 사용자: 꼬리 생각도 근처 한곳에 1.2초 이상 머물면 가장 가까운 꼬리를 고름 (시선 모드, 가운데 원래 생각 칸은 제외)
        readonly GazeDwellAssist tailAssist = new();
        internal int GazeRow(Vector2 pointer, float now)
        {
            int row=PickRow(pointer,now,FlowRehearsal.UsingEyes);
            if (!FlowRehearsal.UsingEyes || Active==null || Word<0) { tailAssist.Reset(); return row; }
            if (row==-1 && !Padded(Centered(Hub,Active.ParentSize),.020f,.035f).Contains(pointer))
            {   // 12/18: 풍경 질문처럼 가까운 꼬리 (칸 1.25배 안, 애매하면 안 셈, 가운데 원래 생각 칸은 제외)
                var act=Active; float age=now-Since;
                int near=GazeDwellAssist.Closest(act.Count,k=>act.Target(k,true),k=>act.Arrival(k,age)>=1,pointer,act.focus);
                if (near>=0) row=near;
            }
            bool still=tailAssist.Still(pointer,now,GazeDwellAssist.Tol(new Vector2(Screen.width,Screen.height*.75f)));
            if (row==-1 && still &&!Padded(Centered(Hub,Active.ParentSize),.020f,.035f).Contains(pointer))
            {
                var act=Active; float age=now-Since;
                row=GazeDwellAssist.Nearest(act.Count,k=>act.Target(k,true),k=>act.Arrival(k,age)>=1,tailAssist.Center,FlowRehearsal.AssistRadius*.8f);   // 12/17 모인 곳 기준
            }
            return row;
        }

        internal int PickRow(Vector2 pointer, float now, bool eyes)
        {
            if (Active==null || Word<0 || !float.IsFinite(pointer.x) || !float.IsFinite(pointer.y)
                || pointer.x<0 || pointer.x>1 || pointer.y<0 || pointer.y>1) return -1;
            if (Padded(Centered(Hub,Active.ParentSize),.020f,.035f).Contains(pointer)) return -1;
            int row=-1;
            bool near=false;
            for (int i=0;i<Active.Count;i++)
            {
                Rect box = Active.Target(i,eyes);
                if (!box.Contains(pointer))
                {
                    // Preserve the neutral margin around mouse targets: this
                    // is still reading space, but never a confirmed answer.
                    if (!eyes && Padded(box,.012f,.018f).Contains(pointer)) near=true;
                    continue;
                }
                if (row>=0 || Active.Arrival(i,now-Since)<1) return NearTail;
                row=i;
            }
            // A relationship caption is a reading aid, never a selectable word.
            if (eyes && row>=0)
            {
                Vector2 axis=Active.CenterAt(row)-Hub;
                if (Vector2.Dot(pointer-Hub,axis)<.54f*axis.sqrMagnitude &&
                    !Active.VisibleBounds(row).Contains(pointer)) return NearTail;
                Vector2 point=new Vector2(pointer.x,1-pointer.y)*CanvasSize;
                for(int i=0;i<Active.Count;i++)
                {
                    Vector2 delta=point-Active.Link(i,now-Since).knot;
                    if(Mathf.Abs(delta.x)<43 && Mathf.Abs(delta.y)<19) return NearTail;
                }
            }
            return row<0 && near ? NearTail : row;
        }

        internal float ReturnProgress(float now) => selected<0 ? 0 :
            Mathf.Clamp01((now-confirmedAt)/ReturnSeconds);

        // Local visual cue only. Never advance the chapter for the first burst.
        internal float BloomAge(float now) => Active==null ? -1f : Mathf.Max(0,now-Since);

        internal float LockBlend(float now) => Active == null ? 0 :
            Mathf.SmoothStep(0,1,(now-Since)/.55f) * (selected<0 ? 1 :
            1-Mathf.SmoothStep(0,1,(now-confirmedAt)/ReturnSeconds));

        // Defocus is held through the return: as the parent exhales, only
        // the selected tail travels back, with no flash of the other labels.
        internal float Defocus(float progress) => Active!=null ? 1 :
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(.07f,.98f,progress));
        internal float Inflation(float progress,float now)
        {
            if (Active!=null)
                return selected<0 ? 1 : 1-Mathf.SmoothStep(0,1,(now-confirmedAt)/ReturnSeconds);
            float t=Mathf.Clamp01(progress);
            return Mathf.Lerp(t,Mathf.SmoothStep(0,1,t),.50f);
        }

        internal void Start(int word, ThoughtFringe value, float now)
        {
            Word=word;
            Active=value;
            Since=now;
            selected=-1;
            delivered=false;
            ResetTail();
        }

        internal void ResetTail()
        {
            Assist.Clear();
            if(selected>=0) return;
            Active?.ResetFocus();
            previous=-1;
            usingEyes=FlowRehearsal.UsingEyes;
            FlowRehearsal.Current?.ResetMain();
        }

        internal int TailForKey(Key key,float now)
        {
            if (Active==null || selected>=0 || delivered) return -1;
            int match=-1;
            for (int i=0;i<Active.Count;i++)
            {
                if (key==Key.Enter ? Active.focus!=i : BranchAssist.Direction(Active.bounds[i].center)!=key) continue;
                // Never resolve a collision or an empty direction to a different answer.
                if (match>=0 || Active.Arrival(i,now-Since)<1) return -1;
                match=i;
            }
            return match;
        }

        // Returns true only when the caller also needs to release its main word.
        internal bool CancelAssist()
        {
            if (!Assist.Active) return false;
            Assist.Clear();
            FlowRehearsal.Current?.ResetMain();
            if (Active==null) return true;
            ResetTail();
            return false;
        }

        internal void AssistTail(Key key,float now,bool camp)
        {
            int row=TailForKey(key,now);
            if (row>=0) Assist.Start(row,Active.focus,Active.held,now,camp,true);
        }

        internal bool ReadTail(Vector2 pointer,float now,out int row)
        {
            row=-1;
            if(Active==null || delivered) return false;
            if(selected>=0)
            {
                if(now-confirmedAt<ReturnSeconds) return false;
                row=selected;
                delivered=true;
                return true;
            }
            if(usingEyes!=FlowRehearsal.UsingEyes) ResetTail();
            Active.SampleStrokes(pointer,now,usingEyes);
            int hit=GazeRow(pointer,now);
            if(hit<0)hit=-1;
            bool done;
            if(Assist.Active)
            {
                done=Assist.Advance(now,TailDwell);
                Active.focus=Assist.Target;
                Active.held=Assist.Held;
            }
            else if(usingEyes)
            {
                done=FlowRehearsal.Current.ReadTail(hit,out Active.focus,out Active.held);
            }
            else
            {
                float dt=now-previous;
                if(hit<0 || hit!=Active.focus || dt<0 || dt>.25f)Active.held=0;
                else Active.held+=Mathf.Min(.1f,dt);
                Active.focus=hit;
                previous=now;
                done=hit>=0 && Active.held>=TailDwell;
            }
            if(done && Active.focus>=0)
            {
                Assist.Clear();
                selected=Active.focus;
                confirmedAt=now;
            }
            return false;
        }
        internal void Paint(float now,bool wall=false,BranchLandscape room=null)
        {
            if(Active!=null) Active.Paint(now-Since,remaining:selected<0 ?
                float.PositiveInfinity : ReturnSeconds-(now-confirmedAt),wall:wall,room:room);
        }
        internal void Clear()
        {
            Assist.Clear();
            if(Active!=null) FlowRehearsal.Current?.ResetMain();
            Word=selected=-1;
            Active=null;
        }
    }

    internal void Paint(float age, float fade=1, float remaining=float.PositiveInfinity,bool wall=false,
        BranchLandscape room=null)
    {
        if (fade<=.001f) return;
        float collapse=Mathf.Clamp01(1-remaining/ReturnSeconds);
        Color previous = GUI.color;
        for (int i=0;i<Count;i++)
        {
            float assembly=Arrival(i,age);
            if (assembly<=0) continue;
            // Match the main field's sources. A return still follows the
            // original links into the reading hub.
            var ink=labels[i].Ink;
            bool gathering=room!=null && assembly<1 && collapse==0 && ink && labels[i].Grains &&
                FilmAperture.BindStrokeSource(ink,room);
            float progress=i==focus ? FocusProgress : 0;
            float swell=1+TailReadSwell*TailInflate(progress)*(1-collapse);
            float returning=i==focus ? collapse : -collapse;
            Vector2 offset=(Hub-CenterAt(i))*CanvasSize/swell;
            float sy=wall ? 2f : 1f;
            var flight=new Vector4(offset.x,-offset.y*sy,gathering ? 6 : 1,returning);
            var size=labels[i].Size*swell;
            size.y/=sy;
            Rect image=Centered(CenterAt(i)*CanvasSize,size);
            float opacity=fade*Mathf.Lerp(.9f,1,progress);
            if(focus>=0 && i!=focus)
                opacity*=(1-.88f*Mathf.SmoothStep(0,1,FocusProgress))*(1-Mathf.SmoothStep(0,1,collapse));
            GUI.color=Color.white;
            // The mesh is y-up in unswollen glyph units. Only move its ink,
            // leaving the link anchors and dwell rectangles on the paper.
            Stroke stroke=strokes[i];
            Vector2 tip=stroke.tip/swell;
            Vector2 wake=Vector2.ClampMagnitude((stroke.wake-stroke.tip)/swell,130);
            tip.y*=sy; wake.y*=sy;
            float touch=stroke.strength*Mathf.SmoothStep(0,1,(assembly-.68f)/.32f)
                *(1-Mathf.SmoothStep(0,1,collapse*3))*(1-.82f*Mathf.SmoothStep(0,1,progress));
            if (labels[i].Ink!=null)
            {
                labels[i].Ink.SetVector("_TailBrush",new Vector4(tip.x,-tip.y,wake.x,-wake.y));
                labels[i].Ink.SetFloat("_TailTouch",touch);
            }
            bool painted;
            try { painted=labels[i].PaintFloating(image,assembly,opacity,progress,0,1,flight); }
            finally { if(gathering) FilmAperture.UnbindStrokeSource(ink); }
            if (!painted)
            {
                float u=Mathf.SmoothStep(0,1,returning);
                image.center-=Vector2.ClampMagnitude(wake*.10f+tip*.018f,7)*touch;
                image.center=Vector2.Lerp(image.center,Hub*CanvasSize,u);
                PaintInk(dotMaterial,image,labels[i].Texture,new Vector4(assembly,age,i*17.3f,progress),opacity*(1-u));
            }
        }
        GUI.color=previous;
    }

    internal static void PaintInk(Material material, Rect image, Texture texture, Vector4 assemble, float opacity, float transmitted = 0)
    {
        if (material == null)
        {
            GUI.color = new Color(1,1,1,assemble.x*opacity);
            GUI.DrawTexture(image,texture);
            return;
        }
        Matrix4x4 layout = GUI.matrix;
        Vector2 origin = layout.MultiplyPoint3x4(image.min), end = layout.MultiplyPoint3x4(image.max);
        GUI.matrix = Matrix4x4.identity;
        material.SetFloat("_StrokeOpacity",opacity);
        material.SetFloat("_TransmittedAttention",transmitted);
        material.SetVector("_Assemble",assemble);
        Graphics.DrawTexture(new Rect(origin,end-origin),texture,material);
        GUI.matrix = layout;
    }

}
}
