// 평소 재생 중인 컷에 붙는 속생각. 분기 단어와 시선 수집은 별도로 처리한다.
namespace FlowFinalOriginal
{
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;

public sealed partial class UpperProjectionParticles
{
    internal MarketLettering FlowLettering => lettering;
    internal Camera FlowCamera => projectionCamera;
}

public sealed partial class OriginalMediaArtFlow
{
    [Header("흐르는 생각")]
    [SerializeField] bool oneAtATime = true;
    [SerializeField, Min(0)] float minReadSeconds = 1.2f;
    [SerializeField, Min(0)] float maxDelaySeconds = 1.5f;
    [SerializeField, Min(0)] float gapSeconds = .4f;
    [SerializeField, Range(.1f,1)] float normalParticleScale = .7f;
    [SerializeField, Range(1,1.6f)] float mustScale = 1.2f;
    // 12/17 사용자: 생각 글씨가 잘 안 보임 → 크게 (예전 33 · 468 · 0.74)
    [SerializeField, Range(24,72)] int thoughtEm = 46;
    [SerializeField, Range(300,900)] int thoughtWidth = 640;
    [SerializeField, Range(.5f,1f)] float thoughtAlpha = .86f;
    const float Handoff = .3f;

    sealed class FlowCue
    {
        internal string text, side;
        internal bool must, chain, leadsRequiredChain;
        internal bool Priority => must || chain || leadsRequiredChain;
        internal float due, duration, start, fadeAt, end;
        internal Vector2 legacy;
        internal CampDotType.Label label;
        internal int width, em;
        internal float Gather => must ? .6f : .47f;
        internal void Release(float at, float seconds)
        {
            // Shorten a fade already in progress without bringing the ink back.
            if (at + seconds >= end) return;
            float elapsed = Mathf.InverseLerp(fadeAt, end, at);
            end = at + seconds;
            fadeAt = at - seconds * elapsed / Mathf.Max(.001f, 1 - elapsed);
        }
        internal float Shown(float now) => FlowEase((now - start) / Gather) *
            (1 - FlowEase(Mathf.InverseLerp(fadeAt, end, now)));
    }

    static readonly Vector2 ThoughtCanvas = ThoughtFringe.CanvasSize;
    readonly List<FlowCue> flowThoughts = new();
    readonly List<FlowCue> waitingThoughts = new();
    readonly HashSet<int> flowFired = new();
    string flowCut;
    float flowLast, thoughtTime, thoughtGapUntil;
    int flowSide;
    CampDotType flowDots;
    MarketLettering flowDotsLettering;

    static Vector2 FlowPlace(string pos, ref int side) => pos switch
    {
        "bl" => new Vector2(.30f, .86f), "br" => new Vector2(.70f, .86f),
        "tl" => new Vector2(.30f, .13f), "tr" => new Vector2(.70f, .13f),
        _ => (side++ & 1) == 0 ? new Vector2(.30f, .86f) : new Vector2(.70f, .86f)
    };

    void BeginThoughtCut(string cut)
    {
        flowCut = cut;
        flowLast = 0;
        flowFired.Clear();
        waitingThoughts.Clear();
        // Only pending cues expire at a cut. Visible words finish on the shared clock.
    }

    bool ThoughtsHidden => (lower && lower.QuestionStageActive) || Phase == null || Phase.EndsWith("/choose", System.StringComparison.Ordinal);

    void TickFlowThoughts()
    {
        if (!lower || data?["upper_thoughts"] is not JObject table) return;
        thoughtTime += Time.unscaledDeltaTime * Mathf.Clamp(speed, .25f, 8f);
        var room = art ? art.VisitorLandscape : null;
        if (room != null) room.Aperture.ThoughtShade = 0;
        string cut = lower.CurrentCut;
        float t01 = lower.CutTime01;
        if (cut != flowCut || t01 < flowLast - .2f) BeginThoughtCut(cut);
        flowLast = t01;
        if (ThoughtsHidden)
        {
            flowThoughts.Clear();
            waitingThoughts.Clear();
            thoughtGapUntil = 0;
            return;
        }

        for (int i = flowThoughts.Count - 1; i >= 0; i--)
        {
            var active = flowThoughts[i];
            if (thoughtTime < active.end) continue;
            thoughtGapUntil = Mathf.Max(thoughtGapUntil, active.end + gapSeconds);
            flowThoughts.RemoveAt(i);
        }
        if (cut != null && !lower.IsHolding && table[cut] is JArray rows)
        {
            float seconds = t01 * lower.CutLengthSeconds * Mathf.Max(.1f, lower.Speed);
            bool approach = Phase == "mart/approach" || Phase == "camp/approach";
            for (int i = 0; i < rows.Count; i++)
            {
                if (flowFired.Contains(i) || rows[i] is not JObject row) continue;
                if (row["at"] != null ? t01 < (float)row["at"] : seconds < (float)(row["t"] ?? 0f)) continue;
                flowFired.Add(i);
                if (approach && (bool?)row["only_result"] == true) continue;
                if (!lower.EndingAllows((string)row["only_ending"], null)) continue;   // 12/18: "키친타월 키친타월…"은 E1로 갈 때만
                string text = ((string)row["text"] ?? "").Replace(" / ", "\n");
                if (text.Length == 0) continue;
                string side = (string)row["pos"];
                // A required continuation needs its setup. Give both the same queue
                // priority without changing the setup's lettering or authored duration.
                bool leadsRequiredChain = i + 1 < rows.Count && rows[i + 1] is JObject follow &&
                    (bool?)follow["chain"] == true && (bool?)follow["must"] == true &&
                    !(approach && (bool?)follow["only_result"] == true);
                var next = new FlowCue {
                    leadsRequiredChain = leadsRequiredChain,
                    text = text, side = side, legacy = FlowPlace(side, ref flowSide),
                    must = (bool?)row["must"] == true, chain = (bool?)row["chain"] == true,
                    due = thoughtTime, duration = (float?)row["dur"] ?? 2.4f
                };
                // Ordered within each priority, so two required lines never swap.
                if (next.Priority)
                {
                    int at = 0;
                    while (at < waitingThoughts.Count && waitingThoughts[at].Priority) at++;
                    waitingThoughts.Insert(at, next);
                }
                else waitingThoughts.Add(next);
            }
        }
        StartDueThoughts();
        if (room != null)
            foreach (var cue in flowThoughts)
                if (cue.must) room.Aperture.ThoughtShade = Mathf.Max(room.Aperture.ThoughtShade, .2f * cue.Shown(thoughtTime));
    }

    void StartDueThoughts()
    {
        while (waitingThoughts.Count > 0)
        {
            var next = waitingThoughts[0];
            if (oneAtATime)
            {
                if (!next.must && thoughtTime - next.due > maxDelaySeconds)
                {
                    waitingThoughts.RemoveAt(0);
                    continue;
                }
                if (flowThoughts.Count != 0)
                {
                    var front = flowThoughts[flowThoughts.Count - 1];
                    if (next.chain || (next.Priority && !front.must))
                    {
                        // A direct handoff skips the normal pause after the outgoing ink.
                        next.chain = true;
                        front.Release(thoughtTime, Handoff);
                    }
                    else if (!front.must)
                        front.Release(Mathf.Max(thoughtTime, front.start + front.Gather + minReadSeconds), .81f);
                    return;
                }
                if (!next.chain && thoughtTime < thoughtGapUntil) return;
            }
            waitingThoughts.RemoveAt(0);
            next.start = thoughtTime;
            if (oneAtATime) next.duration = Mathf.Max(next.duration, next.Gather + minReadSeconds + .05f);
            next.end = thoughtTime + next.duration;
            next.fadeAt = next.end - Mathf.Min(.81f, Mathf.Max(.05f, next.duration - next.Gather - minReadSeconds));
            flowThoughts.Add(next);
            Say("흐르는 생각: " + next.text.Replace('\n', ' '));
        }
    }

    // Pixel coordinates, top-left origin. Clamp the ink to a single free strip.
    static Rect ThoughtStrip(Vector4 window, Vector2 screen, string side, Vector2 legacy, out Vector2 center)
    {
        Rect movie = new Rect(window.x * screen.x, (1 - window.y - window.w) * screen.y,
                              window.z * screen.x, window.w * screen.y);
        bool left = side == "left", right = side == "right";
        if (left || right)
        {
            Rect strip = Rect.MinMaxRect(left ? 0 : movie.xMax, 0, left ? movie.xMin : screen.x, screen.y);
            center = new Vector2(strip.center.x, movie.yMin + .42f * movie.height);
            return strip;
        }
        bool above = side == "top" || (side != "bottom" && legacy.y < .5f);
        Rect band = Rect.MinMaxRect(0, above ? 0 : movie.yMax, screen.x, above ? movie.yMin : screen.y);
        center = new Vector2(side == "top" || side == "bottom" ? movie.center.x : legacy.x * screen.x, band.center.y);
        return band;
    }

    // Keep punctuation with the end of a word even on a narrow side strip.
    static string WrapThought(MarketLettering letters, string text, int em, int width)
    {
        var rows = letters.WrapAtSize(text, em, width).Split('\n');
        for (int i = 1; i < rows.Length; i++)
        {
            if (rows[i].Length == 0 || !System.Array.TrueForAll(rows[i].ToCharArray(), char.IsPunctuation)) continue;
            string previous = rows[i - 1];
            int end = previous.Length;
            while (end > 0 && char.IsPunctuation(previous[end - 1])) end--;
            for (int take = Mathf.Min(2, end - 1); take > 0; take--)
            {
                string tail = previous.Substring(end - take) + rows[i];
                if (letters.WrapAtSize(tail, em, width).Contains("\n")) continue;
                rows[i - 1] = previous.Substring(0, end - take).TrimEnd();
                rows[i] = tail;
                break;
            }
        }
        return string.Join("\n", rows);
    }

    void PaintFlowThoughts()
    {
        if (flowThoughts.Count == 0 || !art || ThoughtsHidden) return;
        var letters = art.FlowLettering;
        var cam = art.FlowCamera;
        if (letters == null || !cam) return;
        if (flowDots == null || flowDotsLettering != letters)
        {
            flowDots?.Dispose();
            var alphabet = new StringBuilder();
            if (data?["upper_thoughts"] is JObject table)
                foreach (var p in table.Properties())
                    foreach (var o in p.Value.Children<JObject>()) alphabet.Append((string)o["text"]);
            flowDots = new CampDotType(letters, alphabet.ToString());
            flowDotsLettering = letters;
            foreach (var cue in flowThoughts) cue.label = null;
        }
        Matrix4x4 previousMatrix = GUI.matrix;
        Color previousColor = GUI.color;
        try
        {
            Rect view = cam.pixelRect;
            Vector2 screen = new Vector2(Screen.width, Screen.height);
            bool centered = lower && lower.Centred;
            var window = centered ? lower.WallRect() : default;
            // Keep the 900-unit type grid even when the target spans both projectors.
            float scale = view.height / ThoughtCanvas.y;
            GUI.matrix = centered ? Matrix4x4.Scale(new Vector3(scale, scale, 1)) : FilmAperture.Layout(view);
            foreach (var cue in flowThoughts)
            {
                Vector2 at = Vector2.Scale(cue.legacy, ThoughtCanvas);
                Rect? clip = null;
                int em = Mathf.RoundToInt(thoughtEm * (cue.must ? mustScale : 1));
                int width = thoughtWidth;
                if (centered)
                {
                    string side = cue.side;
                    Rect strip = ThoughtStrip(window, screen, side, cue.legacy, out Vector2 px);
                    bool narrow = side == "left" || side == "right";
                    // A letterboxed preview may have no side margin at all.
                    if (narrow && strip.width * .8f < (em + 10) * scale)
                    {
                        strip = ThoughtStrip(window, screen, "top", cue.legacy, out px);
                        narrow = false;
                    }
                    if (strip.width <= 0 || strip.height <= 0) continue;
                    clip = strip;
                    at = px / scale;
                    int fit = Mathf.FloorToInt(.8f * strip.width / scale);
                    width = narrow ? fit : Mathf.Min(width, fit);
                }
                if (cue.label == null || cue.width != width || cue.em != em)
                {
                    cue.width = width;
                    cue.em = em;
                    string wrapped = centered ? WrapThought(letters, cue.text, em, width - 8) : cue.text;
                    cue.label = flowDots.Get(wrapped, em, width, cue.must ? 1 : normalParticleScale);
                }
                var label = cue.label;
                Vector2 size = label.Size;
                if (clip is Rect bounds)
                {
                    Vector2 room = bounds.size / scale;
                    size *= Mathf.Min(1, Mathf.Min(room.x/size.x, room.y/size.y));
                    Vector2 half = size * .5f;
                    at = Vector2.Max(bounds.min/scale + half, Vector2.Min(at, bounds.max/scale - half));
                }
                Rect image = ThoughtFringe.Centered(at, size);
                float shown = cue.Shown(thoughtTime);
                float motion = cue.must ? .5f : normalParticleScale;
                float flicker = Mathf.Pow(Mathf.Max(0, Mathf.Sin(thoughtTime * .71f + label.Phase)), 11);
                float alpha = (cue.must ? Mathf.Max(.9f, thoughtAlpha + .06f) : thoughtAlpha) * shown;
                float assembly = shown * (1 - .26f * flicker * motion);
                if (!label.PaintFloating(image, assembly, alpha, 0, 0, motion, clipPixels: clip))
                {
                    GUI.color = new Color(1, 1, 1, alpha);
                    GUI.DrawTexture(image, label.Texture);
                }
            }
        }
        finally
        {
            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
        }
    }

    static float FlowEase(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
}
}
