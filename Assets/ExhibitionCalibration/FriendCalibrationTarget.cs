#if UNITY_EDITOR
// Original particle atlas and flights from a513a500.
using System;
using UnityEngine;

// Centres and radii are in screen pixels, measured from the top left.
internal sealed class FriendCalibrationTarget : ICalibrationParticles
{
    public const float BurstDuration = .72f;
    public const float FlightDuration = 1.44f;
    const float IdlePeriod = 3.2f, IdleExtent = 1.12f;
    const int IdleFrames = 80, BurstFrames = 32, Columns = 8, Tile = 128, GrainCount = 240;
    const int AtlasWidth = Columns * Tile, AtlasHeight = IdleFrames / Columns * Tile;
    const int FlightWidth = 704, FlightHeight = 288;

    struct Grain
    {
        public float longitude, height, ring, size, light, speed, curl;
    }

    struct ReleasePose
    {
        public Vector2 origin, velocity, bend, lift;
        public float light, wake, launch, land;
    }

    readonly Grain[] grains = MakeGrains();
    readonly ReleasePose[] release = new ReleasePose[GrainCount];
    readonly Color32[] blank = new Color32[Tile * Tile], burstPixels = new Color32[Tile * Tile];
    readonly Texture2D idleAtlas, burstTile, firstPointHalo;
    readonly Texture2D horizontalFlight, verticalFlight;
    readonly Color32[] flightBlank = new Color32[FlightWidth * FlightHeight], flightPixels = new Color32[FlightWidth * FlightHeight];
    readonly System.Random flightRandom = new System.Random(7369);
    Texture2D flightTexture;
    Rect flightBounds;
    Vector2 flightSourceTexel, flightDelta, flightAxis, flightNormal;
    float flightScale, flightDistanceTexels;
    Vector2 burstCenter;
    Vector2? burstDestination;
    float burstRadius;
    double burstStarted = double.NegativeInfinity;
    int lastIdleFrame = -1, lastBurstFrame = -1;

    public FriendCalibrationTarget()
    {
        idleAtlas = Texture(AtlasWidth, AtlasHeight, "Calibration flowing grains");
        burstTile = Texture(Tile, Tile, "Calibration released grains");
        horizontalFlight = Texture(FlightWidth, FlightHeight, "Horizontal particle flight");
        verticalFlight = Texture(FlightHeight, FlightWidth, "Vertical particle flight");
        var white = new Color32(255, 255, 255, 0);
        var atlasPixels = new Color32[AtlasWidth * AtlasHeight];
        for (int i = 0; i < atlasPixels.Length; i++) atlasPixels[i] = white;
        for (int i = 0; i < blank.Length; i++) blank[i] = white;
        for (int i = 0; i < flightBlank.Length; i++) flightBlank[i] = white;

        // Reuse the whole motion loop across all nine locations. Holding gaze costs one quad.
        float scale = (Tile - 2f) / (2f * IdleExtent);
        for (int frame = 0; frame < IdleFrames; frame++)
        {
            float cycle = Phase(frame);
            int offset = frame % Columns * Tile + frame / Columns * Tile * AtlasWidth;
            foreach (var grain in grains)
            {
                var position = Pose(grain, cycle, out float light);
                Stamp(atlasPixels, AtlasWidth, offset, position * scale, Mathf.Max(.56f, grain.size * scale), light);
            }
            Stamp(atlasPixels, AtlasWidth, offset, Vector2.zero, .084f * scale, 1f);
        }
        idleAtlas.SetPixels32(atlasPixels);
        idleAtlas.Apply(false, true);
        firstPointHalo = Texture(Tile, Tile, "First point gathering grains");
        Array.Copy(blank, burstPixels, blank.Length);
        for (int arc = 0; arc < 3; arc++)
        {
            for (int i = 0; i < 20; i++)
            {
                float t = i / 19f;
                float angle = 2f * Mathf.PI * arc / 3f + 1.35f * t;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float spread = Mathf.Lerp(.78f, .90f, t);
                Stamp(burstPixels, Tile, 0, direction * (Tile * .5f * spread),
                    Mathf.Lerp(.58f, 1.22f, t), Mathf.Lerp(.45f, .95f, t));
            }
        }
        firstPointHalo.SetPixels32(burstPixels);
        firstPointHalo.Apply(false, true);
    }

    static Texture2D Texture(int width, int height, string name)
    {
        return new Texture2D(width, height, TextureFormat.RGBA32, false) {
            name = name, hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
        };
    }

    static int IdleFrame(double now) => (int)(now % IdlePeriod / IdlePeriod * IdleFrames);
    static float Phase(int frame) => 2f * Mathf.PI * frame / IdleFrames;

    // The latitude bands shear past each other. Depth softly modulates their light,
    // while a separate grain at the exact calibration coordinate stays still.
    static Vector2 Pose(Grain grain, float cycle, out float light)
    {
        float angle = grain.longitude + .30f * Mathf.Sin(cycle + 1.7f * grain.height)
            + .08f * Mathf.Sin(2f * cycle - grain.longitude + grain.height);
        float x = grain.ring * Mathf.Cos(angle);
        float depth = grain.ring * Mathf.Sin(angle);
        float y = grain.height * .84f + depth * .26f + .065f * Mathf.Sin(2f * angle + grain.height - cycle);
        float breath = 1f + .025f * Mathf.Sin(cycle);
        light = grain.light * Mathf.Lerp(.56f, 1f, (depth + 1f) * .5f);
        return new Vector2(x - .12f * y, y + .12f * x) * breath;
    }

    public void DrawTarget(Vector2 center, float radius, float progress, float opacity = 1f)
    {
        if (Event.current.type != EventType.Repaint) return;
        lastIdleFrame = IdleFrame(Time.realtimeSinceStartupAsDouble);
        var uv = new Rect((float)(lastIdleFrame % Columns) / Columns,
            (float)(lastIdleFrame / Columns * Tile) / AtlasHeight, 1f / Columns, (float)Tile / AtlasHeight);
        Draw(idleAtlas, uv, center, radius * IdleExtent, Mathf.Clamp01(opacity) * Mathf.Lerp(.91f, 1f, Mathf.Clamp01(progress)));
    }

    // Preview the first location with three strands folding in around its fixed centre.
    public void DrawFirstPointCue(Vector2 center, float radius, float elapsed, float duration)
    {
        if (Event.current.type != EventType.Repaint || elapsed <= 0f || elapsed >= duration) return;
        float t = elapsed / duration;
        float extent = Mathf.Lerp(2.9f, 1.35f, Mathf.SmoothStep(0f, 1f, t));
        float opacity = .84f * Mathf.SmoothStep(0f, 1f, t / .12f)
            * (1f - Mathf.SmoothStep(0f, 1f, (t - .65f) / .35f));
        Draw(firstPointHalo, new Rect(0f, 0f, 1f, 1f), center, radius * extent, opacity);
    }

    public void Burst(Vector2 center, float radius) => Burst(center, radius, null);

    public void Burst(Vector2 center, float radius, Vector2? nextCenter)
    {
        if (radius <= 0f)
        {
            burstStarted = double.NegativeInfinity;
            return;
        }
        burstCenter = center;
        burstDestination = nextCenter;
        burstRadius = radius;
        burstStarted = Time.realtimeSinceStartupAsDouble;
        lastBurstFrame = -1;
        // Release each grain from the position the visitor actually saw before acceptance.
        float cycle = Phase(lastIdleFrame >= 0 ? lastIdleFrame : IdleFrame(burstStarted));
        if (nextCenter.HasValue) LayoutFlight(center, nextCenter.Value, radius);
        for (int i = 0; i < grains.Length; i++)
        {
            var grain = grains[i];
            var origin = Pose(grain, cycle, out float light);
            var direction = origin.sqrMagnitude > .001f ? origin.normalized : Vector2.up;
            release[i] = new ReleasePose {
                origin = origin, velocity = direction * grain.speed + Vector2.up * .5f,
                bend = new Vector2(-direction.y, direction.x) * grain.curl, light = light
            };
            if (nextCenter.HasValue)
            {
                ref var p = ref release[i];
                // A gust catches exposed grains first. Stagger the neighbouring grains as well.
                float order = Mathf.Clamp01(.5f - .36f * Vector2.Dot(origin, flightAxis) + (SampleFlight() - .5f) * .58f);
                p.launch = .008f + .27f * order;
                p.land = .70f + .28f * order + (SampleFlight() - .5f) * .035f;
                p.wake = .22f * p.launch * SampleFlight();
                float angle = 2f * Mathf.PI * SampleFlight();
                p.lift = direction * Mathf.Lerp(.26f, .75f, SampleFlight())
                    + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * .36f + .18f * flightAxis;
            }
        }
    }

    float SampleFlight() => (float)flightRandom.NextDouble();

    void LayoutFlight(Vector2 start, Vector2 end, float radius)
    {
        var delta = end - start;
        flightTexture = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y) ? horizontalFlight : verticalFlight;
        // Work in units of the dot radius, with texture Y pointing up.
        flightDelta = new Vector2(delta.x, -delta.y) / radius;
        flightAxis = flightDelta.normalized;
        flightNormal = new Vector2(-flightAxis.y, flightAxis.x);
        float margin = 2.5f * radius;
        float pixelsToTexels = Mathf.Min(flightTexture.width / (Mathf.Abs(delta.x) + 2f * margin),
            flightTexture.height / (Mathf.Abs(delta.y) + 2f * margin));
        var size = new Vector2(flightTexture.width, flightTexture.height) / pixelsToTexels;
        flightBounds = new Rect((start + end - size) * .5f, size);
        flightScale = pixelsToTexels * radius;
        flightDistanceTexels = delta.magnitude * pixelsToTexels;
        flightSourceTexel = new Vector2(start.x - flightBounds.xMin, flightBounds.yMax - start.y) * pixelsToTexels
            - Vector2.one * .5f;
    }

    public void DrawBursts()
    {
        if (Event.current.type != EventType.Repaint) return;
        double age = Time.realtimeSinceStartupAsDouble - burstStarted;
        if (burstDestination.HasValue)
        {
            if (age >= 0 && age < FlightDuration) DrawFlight((float)(age / FlightDuration));
            return;
        }
        if (age < 0 || age >= BurstDuration) return;
        float elapsed = (float)(age / BurstDuration);
        int frame = Mathf.RoundToInt(elapsed * (BurstFrames - 1));
        float t = frame / (float)(BurstFrames - 1);
        float spread = Mathf.Sin(t * Mathf.PI);
        float travel = 1f - Mathf.Pow(1f - t, 1.45f);
        float extent = IdleExtent + 3.45f * travel;
        if (frame != lastBurstFrame)
        {
            float scale = (Tile - 2f) / (2f * extent);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, t);
            Array.Copy(blank, burstPixels, blank.Length);
            for (int i = 0; i < grains.Length; i++)
            {
                var p = release[i];
                var position = p.origin + p.velocity * travel + p.bend * spread;
                Stamp(burstPixels, Tile, 0, position * scale, Mathf.Max(.56f, grains[i].size * scale), p.light * fade);
            }
            float coreLight = 1f - Mathf.SmoothStep(0f, 1f, t * 5);
            Stamp(burstPixels, Tile, 0, Vector2.zero, .084f * scale, coreLight);
            burstTile.SetPixels32(burstPixels);
            burstTile.Apply(false, false);
            lastBurstFrame = frame;
        }
        Draw(burstTile, new Rect(0, 0, 1, 1), burstCenter, burstRadius * extent, 1f);
    }

    void DrawFlight(float elapsed)
    {
        int frame = Time.frameCount;
        if (frame != lastBurstFrame)
        {
            float cycle = Phase(IdleFrame(burstStarted + elapsed * FlightDuration));
            int width = flightTexture.width, height = flightTexture.height;
            Array.Copy(flightBlank, flightPixels, flightBlank.Length);
            for (int i = 0; i < grains.Length; i++)
            {
                var p = release[i];
                float u = Mathf.InverseLerp(p.launch, p.land, elapsed);
                float travel = u * u * (3f - 2f * u);
                float speed = 4f * u * (1f - u);
                float lift = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.wake, p.launch + .09f, elapsed))
                    * (1f - Mathf.SmoothStep(0f, 1f, travel / .38f));

                // Carry each grain straight to its own place in the live destination cloud.
                var arrival = Pose(grains[i], cycle, out float arrivalLight);
                var offset = Vector2.Lerp(p.origin, arrival, travel);
                offset -= flightNormal * (Vector2.Dot(offset, flightNormal) * .56f * speed * speed);
                var head = flightSourceTexel + (flightDelta * travel + offset + p.lift * lift) * flightScale;
                float light = Mathf.Lerp(p.light, .91f * arrivalLight, travel);
                float size = Mathf.Max(.54f, grains[i].size * flightScale);

                // A short exposure softens fast grains and disappears as they settle.
                float velocity = 1.5f * speed * flightDistanceTexels / ((p.land - p.launch) * FlightDuration);
                float trail = Mathf.Min(.12f * flightScale, velocity / 200f);
                if (trail > .4f)
                {
                    StampAt(flightPixels, 0, width, width, height, head - flightAxis * trail, size * .82f, light * .16f * speed);
                    StampAt(flightPixels, 0, width, width, height, head - flightAxis * (.5f * trail), size, light * .29f * speed);
                }
                StampAt(flightPixels, 0, width, width, height, head, size, light * (1f - .12f * speed));
            }
            flightTexture.SetPixels32(flightPixels);
            flightTexture.Apply(false, false);
            lastBurstFrame = frame;
        }

        // Blend into the sharp stationary target only at the ends of the flight.
        float leaving = 1f - Mathf.SmoothStep(0f, 1f, elapsed / .085f);
        float arriving = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.91f, 1f, elapsed));
        if (leaving > 0f) DrawTarget(burstCenter, burstRadius, 1f, leaving);
        if (arriving > 0f) DrawTarget(burstDestination.Value, burstRadius, 0f, arriving);
        var previousColor = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 1f - leaving - arriving);
        GUI.DrawTextureWithTexCoords(flightBounds, flightTexture, new Rect(0, 0, 1, 1));
        GUI.color = previousColor;
    }

    static void Draw(Texture2D texture, Rect uv, Vector2 center, float halfSize, float opacity)
    {
        if (!texture || halfSize <= 0) return;
        var bounds = new Rect(center.x - halfSize, center.y - halfSize, halfSize * 2f, halfSize * 2f);
        var previousColor = GUI.color;
        GUI.color = new Color(1, 1, 1, opacity);
        GUI.DrawTextureWithTexCoords(bounds, texture, uv);
        GUI.color = previousColor;
    }

    static Grain[] MakeGrains()
    {
        var random = new System.Random(9217);
        float Sample() => (float)random.NextDouble();
        var result = new Grain[GrainCount];
        for (int i = 0; i < result.Length; i++)
        {
            float angle = Sample() * Mathf.PI * 2f;
            float height = Mathf.Clamp((i % 8 - 3.5f) * .235f + (Sample() - .5f) * .15f, -.96f, .96f);
            result[i] = new Grain {
                longitude = angle, height = height, ring = Mathf.Sqrt(1f - height * height) * (.85f + .13f * Sample()),
                speed = .45f + 1.8f * Sample(), curl = (.28f + .5f * Sample()) * Mathf.Sin(angle * 3f + height),
                size = .012f + .025f * Sample(), light = .55f + .43f * Sample()
            };
        }
        return result;
    }

    static void Stamp(Color32[] pixels, int stride, int offset, Vector2 position, float radius, float opacity)
    {
        Vector2 center = position + Vector2.one * ((Tile - 1) * .5f);
        StampAt(pixels, offset, stride, Tile, Tile, center, radius, opacity);
    }

    static void StampAt(Color32[] pixels, int offset, int stride, int width, int height,
        Vector2 center, float radius, float opacity)
    {
        if (opacity <= 0) return;
        int x0 = Mathf.Max(1, Mathf.FloorToInt(center.x - radius - .5f));
        int x1 = Mathf.Min(width - 2, Mathf.CeilToInt(center.x + radius + .5f));
        int y0 = Mathf.Max(1, Mathf.FloorToInt(center.y - radius - .5f));
        int y1 = Mathf.Min(height - 2, Mathf.CeilToInt(center.y + radius + .5f));
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                float dx = x - center.x, dy = y - center.y;
                float coverage = Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy));
                int index = offset + y * stride + x;
                byte alpha = pixels[index].a;
                pixels[index].a = (byte)Mathf.RoundToInt(alpha + (255 - alpha) * opacity * coverage);
            }
        }
    }

    public void Dispose()
    {
        if (Application.isPlaying)
        {
            UnityEngine.Object.Destroy(idleAtlas);
            UnityEngine.Object.Destroy(burstTile);
            UnityEngine.Object.Destroy(firstPointHalo);
            UnityEngine.Object.Destroy(horizontalFlight);
            UnityEngine.Object.Destroy(verticalFlight);
        }
        else
        {
            UnityEngine.Object.DestroyImmediate(idleAtlas);
            UnityEngine.Object.DestroyImmediate(burstTile);
            UnityEngine.Object.DestroyImmediate(firstPointHalo);
            UnityEngine.Object.DestroyImmediate(horizontalFlight);
            UnityEngine.Object.DestroyImmediate(verticalFlight);
        }
    }
}

#endif

internal interface ICalibrationParticles : System.IDisposable
{
    void DrawTarget(UnityEngine.Vector2 center, float radius, float progress, float opacity = 1f);
    void DrawFirstPointCue(UnityEngine.Vector2 center, float radius, float elapsed, float duration);
    void Burst(UnityEngine.Vector2 center, float radius, UnityEngine.Vector2? nextCenter);
    void DrawBursts();
}
