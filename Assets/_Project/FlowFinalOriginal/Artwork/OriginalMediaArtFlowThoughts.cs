// 12/15: 평소 재생 중 위 화면에 흐르는 주인공 속생각 (flow.json upper_thoughts, Tools/build_flow.py UPPER_THOUGHTS).
// 아래 영상의 컷 시간(초 t 또는 비율 at)에 맞춰 짧은 생각(CampChapter 주변 글 방식 33/468 · α.74 · 깜빡임)으로 그림.
// 마트처럼 캠핑 장이 없을 때도 그리도록 위 그림의 글자판을 빌려 따로 그림. 문구: Docs/UPPER_FLOW_THOUGHTS_1215.md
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
    static readonly Vector2 ThoughtCanvas = ThoughtFringe.CanvasSize;
    readonly List<(string text, Vector2 at, float start, float seconds)> flowThoughts = new();
    readonly HashSet<int> flowFired = new();
    string flowCut;
    float flowLast;
    int flowSide;
    CampDotType flowDots;
    MarketLettering flowDotsLettering;

    static Vector2 FlowPlace(string pos, ref int side) => pos switch
    {
        "bl" => new Vector2(.30f, .86f), "br" => new Vector2(.70f, .86f),
        "tl" => new Vector2(.30f, .13f), "tr" => new Vector2(.70f, .13f),
        _ => (side++ & 1) == 0 ? new Vector2(.30f, .86f) : new Vector2(.70f, .86f)
    };

    void TickFlowThoughts()
    {
        if (!lower || data?["upper_thoughts"] is not JObject table) return;
        string cut = lower.CurrentCut;
        float t01 = lower.CutTime01;
        if (cut != flowCut || t01 < flowLast - .2f) { flowCut = cut; flowFired.Clear(); }
        flowLast = t01;
        if (cut == null || lower.IsHolding || Phase == null || Phase.EndsWith("choose")) return;
        if (table[cut] is not JArray list) return;
        float seconds = t01 * lower.CutLengthSeconds * Mathf.Max(.1f, lower.Speed);
        for (int i = 0; i < list.Count; i++)
        {
            if (flowFired.Contains(i) || list[i] is not JObject o) continue;
            bool due = o["at"] != null ? t01 >= (float)o["at"] : seconds >= (float)(o["t"] ?? 0f);
            if (!due) continue;
            flowFired.Add(i);
            string text = ((string)o["text"] ?? "").Replace(" / ", "\n");
            if (text.Length == 0) continue;
            flowThoughts.Add((text, FlowPlace((string)o["pos"], ref flowSide), Time.unscaledTime,
                (float)(o["dur"] ?? 2.4f) / Mathf.Clamp(speed, .25f, 8f)));
            Say("흐르는 생각: " + text.Replace('\n', ' '));
        }
    }

    void PaintFlowThoughts()
    {
        if (flowThoughts.Count == 0 || !art) return;
        var letters = art.FlowLettering;
        var cam = art.FlowCamera;
        if (letters == null || cam == null) return;
        if (flowDots == null || flowDotsLettering != letters)
        {
            var alphabet = new StringBuilder();
            if (data?["upper_thoughts"] is JObject table)
                foreach (var p in table.Properties())
                    foreach (var o in p.Value.Children<JObject>()) alphabet.Append((string)o["text"]);
            flowDots = new CampDotType(letters, alphabet.ToString());
            flowDotsLettering = letters;
        }
        Matrix4x4 previousMatrix = GUI.matrix;
        Color previousColor = GUI.color;
        Rect viewport = cam.pixelRect;
        GUI.matrix = Matrix4x4.TRS(new Vector3(viewport.x, Screen.height - viewport.yMax, 0),
            Quaternion.identity, new Vector3(viewport.width / ThoughtCanvas.x, viewport.height / ThoughtCanvas.y, 1));
        float now = Time.unscaledTime;
        for (int i = flowThoughts.Count - 1; i >= 0; i--)
        {
            var a = flowThoughts[i];
            float t = now - a.start;
            if (t > a.seconds) { flowThoughts.RemoveAt(i); continue; }
            float shown = FlowEase(t / .47f) * (1 - FlowEase((t - (a.seconds - .81f)) / .81f));
            float flicker = Mathf.Pow(Mathf.Max(0, Mathf.Sin(now * .71f + i * 2.1f)), 11);
            float alpha = .74f * shown, motion = (.58f * flicker + .5f * (1 - shown)) * shown;
            var label = flowDots.Get(a.text, 33, 468);
            Vector2 at=a.at;
            if(lower && lower.Centred) at.y=at.y>.5f ? 1.90f : .10f;
            Rect image = ThoughtFringe.Centered(Vector2.Scale(at, ThoughtCanvas), label.Size);
            if (!label.PaintFloating(image, 1 - .46f * Mathf.Clamp01(motion), alpha, 0, 0, 1))
            {
                GUI.color = new Color(1, 1, 1, alpha);
                GUI.DrawTexture(image, label.Texture);
            }
        }
        GUI.matrix = previousMatrix;
        GUI.color = previousColor;
    }

    static float FlowEase(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
}
}
