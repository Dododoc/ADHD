using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

internal sealed class ThoughtFringe
{
    internal static readonly Vector2 CanvasSize = new(1600, 900);
    internal const float ReadSeconds = 7.2f;
    internal const int TypeSize = 29;
    private const int TypeWidth = 318;
    private const float Margin = .036f;
    private static readonly float[] ArcSpans = { 1, .79f, .63f, .50f };
    private readonly CampDotType.Label[] labels;
    private readonly Rect[] bounds;
    private readonly Vector2 anchor;
    private readonly IReadOnlyList<Vector2> parentInk;
    private readonly float[] starts, durations;
    private readonly Material dotMaterial;
    private readonly UpperProjectionFlowField field;
    private readonly Vector2[] drift;
    private int focus = -1;
    private float held;
    private readonly float readSeconds;

    internal ThoughtFringe(CampDotType dots, IReadOnlyList<string> words, Vector2 anchor,
        IReadOnlyList<Rect> nearby, Material dotMaterial, IReadOnlyList<Vector2> parentInk, UpperProjectionFlowField field = null, bool keepNearbyClear = false, float readSeconds = ReadSeconds)
    {
        this.anchor = anchor;
        this.readSeconds = readSeconds;
        this.parentInk = parentInk;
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
            durations[i] = 1.42f + .58f * rhythm;
            next += .47f + .48f * rhythm;
        }
        PlaceOnArc(nearby, largest, keepNearbyClear);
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
        dots.Get(SoftWrap(words), TypeSize, TypeWidth);

    private static string SoftWrap(string words)
    {
        var text = new StringBuilder(words.Length + 4);
        string[] rows = words.Split('\n');
        for (int row = 0; row < rows.Length; row++)
        {
            if (row > 0) text.Append('\n');
            int count = 0;
            foreach (string word in rows[row].Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (count > 0 && count + word.Length > 17)
                {
                    text.Append('\n');
                    count = 0;
                }
                else if (count > 0) text.Append(' ');
                text.Append(word);
                count += word.Length + 1;
            }
        }
        return text.ToString();
    }

    private void PlaceOnArc(IReadOnlyList<Rect> nearby, Vector2 largest, bool keepNearbyClear)
    {
        Rect parent = nearby[0];
        var candidates = new Rect[bounds.Length];
        float best = float.PositiveInfinity;
        int fits = keepNearbyClear ? 4 : 1;
        for (int fit = 0; fit < fits; fit++)
        for (int scale = 0; scale < 4; scale++)
        foreach (float arc in ArcSpans)
        for (int rotation = 0; rotation < 24; rotation++)
        {
            float sizeFactor = 1-.084f*fit;
            Vector2 radius = (parent.size + largest*sizeFactor)*.5f+new Vector2(.040f,.106f);
            float cost = (1 - arc) * .075f + scale * .047f + fit*.10f;
            for (int i = 0; i < bounds.Length; i++)
            {
                float step = arc == 1 ? (float)i / bounds.Length : ((float)i / Mathf.Max(1, bounds.Length - 1) - .5f) * arc;
                float angle = (rotation / 24f + step) * Mathf.PI * 2;
                Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 destination = anchor + Vector2.Scale(direction, radius) * (1 + scale * .16f);
                Vector2 size = (labels[i].Size / CanvasSize)*sizeFactor;
                Vector2 half = size*.5f;
                Vector2 center = new(Mathf.Clamp(destination.x, Margin + half.x, 1 - Margin - half.x),
                    Mathf.Clamp(destination.y, Margin + half.y, 1 - Margin - half.y));
                Rect box = Centered(center,size);
                candidates[i] = box;
                cost += Vector2.Distance(center, destination) * 3.8f;
                cost += Overlap(Padded(box, .018f, .025f), parent) * 5200;
                for (int j = 0; j < i; j++) cost += Overlap(Padded(box, .012f, .020f), candidates[j]) * 6400;
                for (int j = 1; j < nearby.Count; j++)
                    cost += Overlap(Padded(box,.010f,.015f),nearby[j])*(keepNearbyClear ? 5600 : 39);
            }
            if (cost >= best) continue;
            best = cost;
            LabelScale = sizeFactor;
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
        MoveUnfocused(dt);
        int next = -1;
        for (int i = 0; i < bounds.Length; i++)
        {
            if (age < starts[i] + durations[i]*.68f || !Padded(BoundsAt(i), .012f, .012f).Contains(pointer)) continue;
            next = i;
            break;
        }
        if (next != focus) held = 0;
        focus = next;
        if (focus >= 0) held += Mathf.Min(dt, .10f);
        return focus;
    }

    internal void MoveUnfocused(float dt)
    {
        if (field == null) return;
        for (int i = 0; i < bounds.Length; i++)
        {
            if (i == focus) continue;
            Vector2 rest = bounds[i].center;
            Vector4 flow = field.Sample(new Vector2(rest.x,1-rest.y));
            Vector2 offset = Vector2.ClampMagnitude(new Vector2(flow.x,-flow.y)*.13f,.010f);
            drift[i] = Vector2.Lerp(drift[i],offset,1-Mathf.Exp(-dt*1.3f));
        }
    }

    internal void SetVisitorFocus(int row, float seconds)
    {
        focus = row;
        held = row < 0 ? 0f : seconds;
    }

    internal bool Confirmed => focus >= 0 && held >= readSeconds;
    internal int FocusedRow => focus;
    internal float FocusProgress => Mathf.Clamp01(held / readSeconds);

    internal CampDotType.Label LabelAt(int row) => labels[row];
    internal int Count => labels.Length;
    internal float Arrival(int row,float age) => Mathf.Clamp01((age-starts[row])/durations[row]);
    internal float LabelScale { get; private set; } = 1;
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

    internal void Paint(float age, float fade = 1, int selected = -1, float selectedOpacity = 1, float wash = 0,
        bool readingBar = true)
    {
        if (fade < .002f && selected < 0) return;
        Color previous = GUI.color;
        bool paper = dotMaterial != null && dotMaterial.GetFloat("_Paper") > .5f;
        if (paper) dotMaterial.SetFloat("_WashPhase",wash);
        for (int i = 0; i < bounds.Length; i++)
        {
            float arrive = Mathf.Clamp01((age - starts[i]) / durations[i]);
            float delay = Mathf.Repeat(i*.38197f + durations[i],1)*.59f;
            float leave = Mathf.SmoothStep(0,1,Mathf.Clamp01((1-fade-delay)/(1-delay)));
            float assembly = arrive * (1-leave);
            // Hold the chosen lettering at its real coordinates for the formation mesh.
            if (i == selected) assembly = arrive;
            if (arrive <= 0 || (assembly < .004f && leave > .99f)) continue;
            float progress = readingBar && i == focus && selected < 0 ? FocusProgress : 0;
            Rect box = BoundsAt(i);
            Vector2 center = box.center;
            GUI.color = Color.white;
            Vector2 pixel = Vector2.Scale(center, CanvasSize);
            Vector2 size = labels[i].Size*LabelScale;
            Rect image = new(pixel-size*.5f,size);
            if (paper) image = Centered(pixel,labels[i].Size*new Vector2(1.3f,2.1f));

            float opacity=i==selected ? selectedOpacity : 1;
            if (!labels[i].PaintFloating(image,assembly,opacity,progress,0,i==selected ? selectedOpacity : 1))
                PaintInk(dotMaterial,image,labels[i].Texture,new Vector4(assembly,age,i*17.3f,progress),opacity);
            PaintGrains(arrive, center, i, i == selected ? 0 : leave,paper);
            if (progress > 0 && fade > .99f)
                PaintReading(box,progress,paper);
        }
        GUI.color = previous;
    }

    internal static void PaintReading(Rect box, float progress, bool paper = false)
    {
        if (progress <= 0) return;
        Color previous = GUI.color;
        Vector2 canvas = CanvasSize;
        float left = box.xMin*canvas.x, bottom = box.yMax*canvas.y + 7;
        float width = box.width*canvas.x;
        GUI.color = paper ? new Color(.1f,.1f,.1f,.22f) : new Color(.82f,.90f,1,.20f);
        GUI.DrawTexture(new Rect(left,bottom,width,1.5f),Texture2D.whiteTexture);
        GUI.color = paper ? new Color(.07f,.07f,.07f,.9f) : new Color(.89f,.95f,1,.85f);
        GUI.DrawTexture(new Rect(left,bottom,width*progress,2.1f),Texture2D.whiteTexture);
        GUI.color = previous;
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

    private void PaintGrains(float arrive, Vector2 center, int index, float leave, bool paper)
    {
        var ink = labels[index].Points;
        if ((arrive >= 1 && leave <= 0) || ink.Count == 0 || parentInk.Count == 0) return;
        Vector2 labelCenter = Vector2.Scale(center,CanvasSize);
        Vector2 tangent = Vector2.Scale(center-anchor,CanvasSize).normalized;
        Vector2 normal = new(-tangent.y,tangent.x);
        Vector2 mid = (center+anchor)*.5f;
        Vector4 current = field == null ? Vector4.zero : field.Sample(new Vector2(mid.x,1-mid.y));
        Vector2 carried = Vector2.Scale(new Vector2(current.x,-current.y),CanvasSize)*.60f;
        for (int grain = 0; grain < 84; grain++)
        {
            float seed = Mathf.Repeat(grain*.618034f+index*.37f,1);
            Vector2 from = Vector2.Scale(parentInk[(grain*137 + index*71)%parentInk.Count],CanvasSize);
            Vector3 dot = ink[(grain*193+index*13)%ink.Count];
            Vector2 to = labelCenter + new Vector2(dot.x,-dot.y)*LabelScale;
            float t = Mathf.SmoothStep(0,1,Mathf.Clamp01((arrive-.20f*seed)/.80f));
            float curve = Mathf.Sin(Mathf.PI*t);
            Vector2 p = Vector2.Lerp(from,to,t) + normal*(22+55*seed)*curve*Mathf.Sin(seed*6.28f+t*2);
            p += carried*curve*(.4f+.7f*seed) + normal*current.z*19*curve;
            p += leave*(tangent*(20+45*seed) + normal*(2*seed-1)*46);
            float brightness = Mathf.Max(curve,Mathf.Sin(Mathf.PI*leave));
            GUI.color = new Color(1,1,1,brightness*(.36f+.48f*seed));
            if (paper) GUI.color = new Color(0,0,0,GUI.color.a);
            float size = 1.4f + 1.1f*seed;
            GUI.DrawTexture(new Rect(p.x, p.y, size, size), Texture2D.whiteTexture);
        }
    }
}
