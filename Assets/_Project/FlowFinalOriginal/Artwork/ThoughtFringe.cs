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
    internal const float ReadSeconds = 7.2f;
    internal const float ExhibitionDwell = 5f;
    internal const float ShowAfter = .70f;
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
    private static readonly float[] ArcSpans = { 1, .79f, .63f, .50f };
    private readonly CampDotType.Label[] labels;
    private readonly Rect[] bounds;
    private readonly Vector2 anchor;
    private readonly float[] starts, durations;
    private readonly Material dotMaterial;
    private readonly UpperProjectionFlowField field;
    private readonly Vector2[] drift;
    private int focus = -1;
    private float held;
    private readonly float readSeconds;

    internal ThoughtFringe(CampDotType dots, IReadOnlyList<string> words, Vector2 anchor,
        IReadOnlyList<Rect> nearby, Material dotMaterial, UpperProjectionFlowField field = null, float readSeconds = ReadSeconds)
    {
        this.anchor = anchor;
        this.readSeconds = readSeconds;
        this.dotMaterial = dotMaterial;
        this.field = field;
        drift = new Vector2[words.Count];
        labels = new CampDotType.Label[words.Count];
        bounds = new Rect[words.Count];
        starts = new float[words.Count];
        durations = new float[words.Count];
        float next = 0;
        Vector2 largest = Vector2.zero;
        for (int i = 0; i < words.Count; i++)
        {
            CampDotType.Label label = Label(dots, words[i]);
            labels[i] = label;
            Vector2 size = new(label.Size.x / CanvasSize.x, label.Size.y / CanvasSize.y);
            bounds[i] = new Rect(Vector2.zero, size);
            largest = Vector2.Max(largest, size);
            float rhythm = Mathf.Repeat(words[i].Length*.137f + anchor.x*3.71f + i*.618f, 1);
            starts[i] = next;
            durations[i] = .91f + .14f * rhythm;
            next += .56f + .10f * rhythm;
        }
        PlaceOnArc(nearby, largest);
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

    private void PlaceOnArc(IReadOnlyList<Rect> nearby, Vector2 largest)
    {
        Rect parent = nearby[0];
        var candidates = new Rect[bounds.Length];
        float best = float.PositiveInfinity;
        for (int scale = 0; scale < 6; scale++)
        foreach (float arc in ArcSpans)
        for (int rotation = 0; rotation < 24; rotation++)
        {
            Vector2 radius = (parent.size + largest)*.5f+new Vector2(.040f/WidthRatio,.106f);
            // Both chapters move the captions and dim background words instead of shrinking type.
            float cost = (1 - arc) * .075f + scale * .047f;
            for (int i = 0; i < bounds.Length; i++)
            {
                float step = arc == 1 ? (float)i / bounds.Length : ((float)i / Mathf.Max(1, bounds.Length - 1) - .5f) * arc;
                float angle = (rotation / 24f + step) * Mathf.PI * 2;
                Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 destination = anchor + Vector2.Scale(direction, radius) * (1 + scale * .16f);
                Vector2 size = labels[i].Size / CanvasSize;
                Vector2 half = size*.5f;
                Vector2 center = new(Mathf.Clamp(destination.x, Margin + half.x, 1 - Margin - half.x),
                    Mathf.Clamp(destination.y, Margin + half.y, 1 - Margin - half.y));
                Rect box = Centered(center,size);
                candidates[i] = box;
                cost += Vector2.Distance(center, destination) * 3.8f;
                cost += Overlap(Padded(box, .018f, .025f), parent) * 32000;
                for (int j = 0; j < i; j++) cost += Overlap(Padded(box, .012f, .020f), candidates[j]) * 32000;
                for (int j = 1; j < nearby.Count; j++)
                    cost += Overlap(Padded(box,.010f,.015f),nearby[j])*280;
            }
            if (cost >= best) continue;
            best = cost;
            Array.Copy(candidates, bounds, bounds.Length);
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

    internal int Track(Vector2 pointer, float age, float dt)
    {
        int next = -1;
        for (int i = 0; i < bounds.Length; i++)
        {
            if (i != focus && field != null)
            {
                Vector2 rest = bounds[i].center;
                Vector4 flow = field.Sample(new Vector2(rest.x,1-rest.y));
                Vector2 offset = Vector2.ClampMagnitude(new Vector2(flow.x,-flow.y)*.13f,.010f);
                drift[i] = Vector2.Lerp(drift[i],offset,1-Mathf.Exp(-dt*1.3f));
            }
            // Follow the ink as it becomes visible. This margin retains a preview only.
            if (age < starts[i] + durations[i]*.18f || !Padded(BoundsAt(i), .012f, .018f).Contains(pointer)) continue;
            next = i;
            break;
        }
        if (next != focus) held = 0;
        focus = next;
        if (focus >= 0) held += Mathf.Min(dt, .10f);
        return focus;
    }

    internal bool Confirmed => focus >= 0 && held >= readSeconds;
    internal int FocusedRow => focus;
    internal float FocusProgress => Mathf.Clamp01(held / readSeconds);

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

    // Both chapters share the positions used for drawing and reading a preview.
    internal sealed class Preview
    {
        internal int Word { get; private set; } = -1;
        internal ThoughtFringe Active { get; private set; }
        internal float Since { get; private set; }
        private ThoughtFringe fading;
        private float stopped, ageAtStop;
        private float pausedAt = -1, lastTail = -1;

#if UNITY_EDITOR
        internal const int NearTail = -2;
        // The padded hover region can hold the layout open, never earn dwell.
        internal int GazeRow(Vector2 pointer, float now)
        {
            if (Active == null || Word < 0) return -1;
            float age = now - Since;
            int hover = Active.Track(pointer, age, Time.unscaledDeltaTime);
            if (hover < 0) return -1;
            int row = -1;
            for (int i=0; i<Active.Count; i++)
            {
                if (!Active.BoundsAt(i).Contains(pointer)) continue;
                if (row >= 0 || Active.Arrival(i,age) < 1) return NearTail;
                row = i;
            }
            return row < 0 ? NearTail : row;
        }
#endif

        // A glance from a sentence to its satellites suspends only the parent clock.
        // The preview's own timeline keeps running so later lines can still arrive.
        internal bool PauseForReading(int owner, int hit, Vector2 pointer, float now,
            float lastParent, ref float started)
        {
            if (Active == null || owner != Word) return false;
            bool onTail = Active.Track(pointer,now-Since,Time.unscaledDeltaTime) >= 0;
            if (onTail) lastTail = now;
            float away = now - Mathf.Max(lastParent,lastTail);
            bool crossing = hit != owner && away <= (hit < 0 ? .46f : .22f);
            if (onTail || crossing)
            {
                started += Mathf.Max(0,now-(pausedAt >= 0 ? pausedAt : lastParent));
                // A late glance can reopen the dots. Leave time for the return animation.
                if (onTail) started = Mathf.Max(started,now-Active.readSeconds+ReturnSeconds);
                pausedAt = now;
                return true;
            }
            if (pausedAt >= 0 && hit == owner) started += Mathf.Max(0,now-pausedAt);
            pausedAt = -1;
            return false;
        }

        internal bool Needs(int word, float heldFor, float now)
        {
            if (word != Word && Active != null)
            {
                fading = Active;
                ageAtStop = now-Since;
                stopped = now;
                Active = null;
                Word = -1;
            }
            return word >= 0 && heldFor >= ShowAfter && Active == null;
        }
        internal void Start(int word, ThoughtFringe value, float now)
        {
            pausedAt = lastTail = -1;
            Word = word;
            Active = value;
            Since = now;
        }
        internal void Paint(float now, float remaining = float.PositiveInfinity)
        {
            if (fading != null)
            {
                float left = 1-Mathf.SmoothStep(0,1,(now-stopped)/.34f);
                if (left > .001f) fading.Paint(ageAtStop,left);
                else fading = null;
            }
            Active?.Paint(now-Since,remaining:remaining);
        }
        internal void Clear()
        {
            pausedAt = lastTail = -1;
            Word = -1;
            Active = fading = null;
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
            Vector2 offset=(anchor-CenterAt(i))*CanvasSize;
            var flight=new Vector4(offset.x,-offset.y,1,collapse);
            Rect image=Centered(CenterAt(i)*CanvasSize,labels[i].Size);
            float opacity=fade*Mathf.Lerp(.84f,1,progress);
            GUI.color=Color.white;
            if (!labels[i].PaintFloating(image,assembly,opacity,progress,0,1,flight))
            {
                float u=Mathf.SmoothStep(0,1,collapse);
                image.center=Vector2.Lerp(image.center,anchor*CanvasSize,u);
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
