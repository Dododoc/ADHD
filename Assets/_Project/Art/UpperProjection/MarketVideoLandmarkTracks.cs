using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

internal static partial class MarketVideoLandmarks
{
    internal const string FileName = "lower_landmarks.json";
    internal const string AssetPath = "_Project/Data/" + FileName;
    static Dictionary<string, Key[]> trackByCut;

    readonly struct Key
    {
        internal readonly float Time;
        internal readonly Patch[] Boxes;
        internal Key(float time, Patch[] boxes) { Time = time; Boxes = boxes; }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetTracks() => trackByCut = null;

    static Dictionary<string, Key[]> Tracks()
    {
        if (trackByCut != null) return trackByCut;
        string path = Application.isEditor ? Path.Combine(Application.dataPath, AssetPath)
            : Path.Combine(Application.streamingAssetsPath, FileName);
        return trackByCut = ReadTracks(path);
    }

    static Dictionary<string, Key[]> ReadTracks(string path)
    {
        var tracks = new Dictionary<string, Key[]>(StringComparer.Ordinal);
        if (!File.Exists(path)) return tracks;
        try
        {
            var root = JObject.Parse(File.ReadAllText(path));
            var cuts = root["cuts"] as JObject ?? root;
            foreach (var cut in cuts.Properties())
            {
                var keys = cut.Value as JArray ?? (cut.Value as JObject)?["keys"] as JArray;
                if (keys == null) continue;
                var parsed = new SortedDictionary<float, Patch[]>();
                foreach (var value in keys)
                {
                    if (value is not JObject key || !Number(key["t"], out float time) || key["boxes"] is not JArray boxes)
                        continue;
                    var patches = new List<Patch>(boxes.Count);
                    foreach (var candidate in boxes)
                    {
                        if (candidate is not JObject box || !TryParseBox(box, out var patch)) continue;
                        patches.Add(patch);
                    }
                    // An explicit empty key means the object is outside the frame.
                    if (boxes.Count == 0 || patches.Count > 0) parsed[Mathf.Clamp01(time)] = patches.ToArray();
                }
                if (parsed.Count == 0) continue;
                var track = new Key[parsed.Count];
                int index = 0;
                foreach (var key in parsed) track[index++] = new Key(key.Key, key.Value);
                tracks[cut.Name] = track;
            }
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is JsonException)
        {
            Debug.LogWarning($"하단 랜드마크 파일을 읽을 수 없습니다. 기존 랜드마크를 사용합니다. {error.Message}");
        }
        return tracks;
    }

    static bool Number(JToken token, out float value)
    {
        value = 0f;
        if (token?.Type != JTokenType.Float && token?.Type != JTokenType.Integer) return false;
        value = token.Value<float>();
        return float.IsFinite(value);
    }

    static bool TryParseBox(JObject box, out Patch patch)
    {
        patch = default;
        string label = (box["label"] as JValue)?.Value as string;
        if (string.IsNullOrWhiteSpace(label) ||
            !Enum.TryParse((box["kind"] as JValue)?.ToString(), true, out MarketMemoryKind kind) ||
            !Enum.IsDefined(typeof(MarketMemoryKind), kind) ||
            !Number(box["xMin"], out float x0) || !Number(box["xMax"], out float x1) ||
            !Number(box["yMin"], out float y0) || !Number(box["yMax"], out float y1)) return false;
        x0 = Mathf.Clamp01(x0);
        x1 = Mathf.Clamp01(x1);
        y0 = Mathf.Clamp01(y0);
        y1 = Mathf.Clamp01(y1);
        if (x1 <= x0 || y1 <= y0) return false;
        patch = new Patch(kind, label, x0, y0, x1, y1);
        return true;
    }

    internal static MarketMemory Hit(string cut, float t01, Vector2 videoUv, bool includeArrival = false,
        bool storyboardOverlap = false, bool unique = false)
    {
        if (string.IsNullOrEmpty(cut) || videoUv.x < 0 || videoUv.x > 1 || videoUv.y < 0 || videoUv.y > 1)
            return default;
        if (Tracks().TryGetValue(cut, out var track))
            return HitTrack(track, Mathf.Clamp01(t01), videoUv, unique);

        bool useEnd = t01 >= .5f;
        var hit = Hit(cut, useEnd, videoUv, includeArrival, unique);
        if (storyboardOverlap && t01 > .36f && t01 < .64f &&
            Hit(cut, !useEnd, videoUv, includeArrival, unique).Text != hit.Text) return default;
        return hit;
    }

    static MarketMemory HitTrack(Key[] track, float time, Vector2 uv, bool unique)
    {
        int right = 0;
        while (right < track.Length && track[right].Time < time) right++;
        int previous = Mathf.Max(0, right - 1);
        right = Mathf.Min(right, track.Length - 1);
        var a = track[previous];
        var b = track[right];
        float t = Mathf.InverseLerp(a.Time, b.Time, time);
        var visible = t < .5f ? a.Boxes : b.Boxes;
        var other = t < .5f ? b.Boxes : a.Boxes;
        float blend = t < .5f ? t : 1f - t;
        var selected = new VisiblePatch();
        for (int i = 0; i < visible.Length; i++)
        {
            var patch = visible[i];
            Rect bounds = patch.bounds;
            // Match equal labels/kinds by occurrence order within the same key,
            // so a second copy of the same prop does not follow the first one.
            int occurrence = 0;
            for (int earlier = 0; earlier < i; earlier++)
                if (SameMemory(visible[earlier], patch)) occurrence++;
            foreach (var candidate in other)
            {
                if (!SameMemory(candidate, patch) || occurrence-- != 0) continue;
                bounds = Rect.MinMaxRect(
                    Mathf.Lerp(bounds.xMin, candidate.bounds.xMin, blend),
                    Mathf.Lerp(bounds.yMin, candidate.bounds.yMin, blend),
                    Mathf.Lerp(bounds.xMax, candidate.bounds.xMax, blend),
                    Mathf.Lerp(bounds.yMax, candidate.bounds.yMax, blend));
                break;
            }
            if (!bounds.Contains(uv)) continue;
            if (!unique) return patch.memory;
            if (!selected.Include(patch.memory, bounds)) return default;
        }
        return selected.Memory;
    }

    static bool SameMemory(Patch a, Patch b) => a.memory.Kind == b.memory.Kind && a.memory.Text == b.memory.Text;
}

#if UNITY_EDITOR
internal sealed class LowerLandmarksBuild : UnityEditor.Build.BuildPlayerProcessor
{
    public override void PrepareForBuild(UnityEditor.Build.BuildPlayerContext context)
    {
        string path = Path.Combine(Application.dataPath, MarketVideoLandmarks.AssetPath);
        if (File.Exists(path))
            context.AddAdditionalPathToStreamingAssets(path, MarketVideoLandmarks.FileName);
    }
}
#endif
