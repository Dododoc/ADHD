// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class ThoughtFringe
{
    // Keep the same 900-unit type grid vertically. Only the page width changes.
    internal const float WidthRatio = ADHD.Output.ExhibitionOutput.WallWidth / (float)ADHD.Output.ExhibitionOutput.FilmWidth;
    internal static readonly Vector2 CanvasSize = new(1600 * WidthRatio, 900);
    internal const float ExhibitionDwell = 4f;
    internal const float TailDwell = 1.15f;
    // Fallback scale for the GUI lettering when the shared shader is unavailable.
    internal const float MainSwell = .62f;
    private const float TailSwell = .18f;
    internal const float ShowAfter = ExhibitionDwell;
    internal const float ReturnSeconds = .72f;
    internal const float SparkLife = 3.30f;
    internal static float Echo(int rank) => .65f + rank * .53f;
    // The final origin ignites while its neighbours still have visible sparks.
    internal const float OverlapSeconds = 2.76f;
    internal static float PictureAt(int phrases) => Echo(phrases-2) + .03f;
    internal static float PictureOpacity(float age) =>
        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.32f, OverlapSeconds, age));

    // Sample the last bursts in picture coordinates. Use the same fan, drag and
    // gravity as MarketLetterBurst.hlsl so the picture grows out of the embers.
    internal static Vector2[] Embers(int count, Func<int,Vector2> center, Func<int,float> ignition,
        float aspect, float unitsPerHeight, float pictureAt)
    {
        var origins = new List<Vector2>(1024);
        var rng = new System.Random(216);
        float Sample() => (float)rng.NextDouble();
        float reveal = pictureAt + .84f;
        for (int i = 0; i < count; i++)
        {
            float age = reveal - ignition(i);
            if (age < 0 || age >= 2.85f) continue;
            var at = center(i);
            int rays = 15 + i%5;
            for (int j = 0; j < 256; j++)
            {
                float k=Sample(), t=Mathf.Max(0, age-.26f*k);
                float angle=2*Mathf.PI*(j%rays+.16f*k)/rays+.41f*i;
                float r=(1-Mathf.Exp(-1.12f*t))*(.35f+2.05f*Mathf.Sqrt(k));
                var delta = new Vector2(Mathf.Cos(angle)*r+(Sample()-.5f)*.55f,
                                        Mathf.Sin(angle)*r-.097f*t*t+(Sample()-.5f)*.22f);
                delta.x /= aspect;
                Vector2 uv = ThoughtGrainFormation.PageUV(at+delta*unitsPerHeight,aspect);
                if (Mathf.Abs(uv.x-.5f)<.5f*WidthRatio && uv.y>0 && uv.y<1) origins.Add(uv);
            }
        }
        return origins.ToArray();
    }
    private const int TypeSize = 29;
    private const int TypeWidth = 318;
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
    private int focus = -1;
    private float held;

    internal ThoughtFringe(CampDotType dots, IReadOnlyList<string> words, IReadOnlyList<string> ids,
        Rect original, Material dotMaterial)
    {
        linkIds = ids;
        drift = new Vector2[words.Count];
        ParentSize = original.size * 1.34f;
        this.dotMaterial = dotMaterial;
        labels = new CampDotType.Label[words.Count];
        bounds = new Rect[words.Count];
        starts = new float[words.Count];
        durations = new float[words.Count];
        // First the original letterburst. Start unfolding the new thoughts as
        // the central strokes re-form. Arrival also gates the hit test.
        float next = .65f;
        for (int i = 0; i < words.Count; i++)
        {
            CampDotType.Label label = Label(dots, words[i]);
            labels[i] = label;
            Vector2 size = new(label.Size.x / CanvasSize.x, label.Size.y / CanvasSize.y);
            bounds[i] = new Rect(Vector2.zero, size);
            float rhythm = Mathf.Repeat(words[i].Length*.137f + original.center.x*3.71f + i*.618f, 1);
            starts[i] = next;
            durations[i] = .72f + .12f * rhythm;
            // Keep the stagger, including on the six-line fire branch.
            next += Mathf.Min(.32f, 1.05f / Mathf.Max(1, words.Count-1)) + .04f * rhythm;
        }
        PlaceAroundHub(original);
    }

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
                Vector2 center=Hub+new Vector2(.343f*Mathf.Cos(a),.346f*Mathf.Sin(a));
                Vector2 size=labels[i].Size/CanvasSize;
                Rect reading=Centered(center,size*(1+TailSwell));
                candidates[i]=reading;
                cost+=Overlap(previous,reading)*36;
                cost+=Overlap(Padded(reading,.028f,.042f),parent)*32000;
                if(reading.xMin<Margin || reading.xMax>1-Margin ||
                    reading.yMin<Margin || reading.yMax>1-Margin) cost+=1000;
                for(int j=0;j<i;j++)cost+=Overlap(Padded(reading,.016f,.027f),candidates[j])*32000;
            }
            if(cost>=best)continue;
            best=cost;
            for(int i=0;i<Count;i++)bounds[i]=Centered(candidates[i].center,labels[i].Size/CanvasSize);
        }
    }

    internal static Rect Centered(Vector2 location, Vector2 size) => new(location - size * .5f, size);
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

    internal void ResetFocus()
    {
        focus = -1;
        held = 0;
    }

    internal int FocusedRow => focus;
    internal float FocusProgress => Mathf.Clamp01(held / TailDwell);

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
        internal int Word { get; private set; } = -1;
        internal ThoughtFringe Active { get; private set; }
        internal float Since { get; private set; }
        int selected = -1;
        float confirmedAt, previous;
        bool delivered, usingEyes;
        internal const int NearTail = -2;

        // The candidate is strictly inside a single, fully formed label.
        // The open parent never changes while exploring or briefly losing gaze.
        internal int GazeRow(Vector2 pointer, float now)
        {
            if (Active == null || Word < 0) return -1;
            int row=-1;
            bool near=false;
            for(int i=0;i<Active.Count;i++)
            {
                Rect box=Active.BoundsAt(i);
                near |= Padded(box,.012f,.018f).Contains(pointer);
                if(!box.Contains(pointer)) continue;
                if(row>=0 || Active.Arrival(i,now-Since)<1) return NearTail;
                row=i;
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
            if(selected>=0) return;
            Active?.ResetFocus();
            previous=-1;
            usingEyes=FlowRehearsal.UsingEyes;
            FlowRehearsal.Current?.ResetMain();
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
            int hit=GazeRow(pointer,now);
            if(hit<0)hit=-1;
            bool done;
            if(usingEyes)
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
                selected=Active.focus;
                confirmedAt=now;
            }
            return false;
        }
        internal void Paint(float now)
        {
            if(Active!=null) Active.Paint(now-Since,remaining:selected<0 ?
                float.PositiveInfinity : ReturnSeconds-(now-confirmedAt));
        }
        internal void Clear()
        {
            if(Active!=null) FlowRehearsal.Current?.ResetMain();
            Word=selected=-1;
            Active=null;
        }
    }

    internal void Paint(float age, float fade=1, float remaining=float.PositiveInfinity)
    {
        if (fade<=.001f) return;
        float collapse=Mathf.Clamp01(1-remaining/ReturnSeconds);
        Color previous = GUI.color;
        for (int i=0;i<Count;i++)
        {
            float assembly=Arrival(i,age);
            if (assembly<=0) continue;
            float progress=i==focus ? FocusProgress : 0;
            float swell=1+TailSwell*Mathf.SmoothStep(0,1,progress)*(1-collapse);
            float returning=i==focus ? collapse : 0;
            Vector2 offset=(Hub-CenterAt(i))*CanvasSize/swell;
            var flight=new Vector4(offset.x,-offset.y,1,returning);
            Rect image=Centered(CenterAt(i)*CanvasSize,labels[i].Size*swell);
            float opacity=fade*Mathf.Lerp(.9f,1,progress);
            if(focus>=0 && i!=focus)
                opacity*=(1-.88f*Mathf.SmoothStep(0,1,FocusProgress))*(1-Mathf.SmoothStep(0,1,collapse));
            GUI.color=Color.white;
            if (!labels[i].PaintFloating(image,assembly,opacity,progress,0,1,flight))
            {
                float u=Mathf.SmoothStep(0,1,returning);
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
