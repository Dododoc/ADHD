using UnityEngine;

internal sealed class ProjectionPointerWake
{
    private const int SampleCount = 6;
    private const float Lifetime = .65f;
    private const float Interval = .075f;
    private readonly Vector4[] samples = new Vector4[SampleCount];
    private readonly Vector2[] starts = new Vector2[SampleCount];
    private readonly Vector4[] visible = new Vector4[SampleCount];
    internal Vector4[] Directions { get; } = new Vector4[SampleCount];
    private int next;
    private float nextSample;
    private Vector2 previous;
    private bool wasInside;

    internal Vector4[] Update(Vector2 point, bool inside, float radius)
    {
        float now = Time.unscaledTime;
        if (inside && !wasInside) previous = point;
        if (inside && now >= nextSample && (point - previous).sqrMagnitude > radius * radius * .0225f)
        {
            starts[next] = previous;
            samples[next] = new Vector4(point.x, point.y, now + Lifetime, radius);
            next = (next + 1) % SampleCount;
            nextSample = now + Interval;
            previous = point;
        }
        wasInside = inside;

        for (int i = 0; i < SampleCount; i++)
        {
            Vector4 sample = samples[i];
            sample.z = Mathf.Clamp01((sample.z - now) / Lifetime);
            visible[i] = sample;
            Vector2 travel = Vector2.ClampMagnitude(new Vector2(sample.x,sample.y) - starts[i], sample.w * 1.8f);
            Directions[i] = new Vector4(travel.x,travel.y,0,0);
        }
        return visible;
    }

    internal void Clear()
    {
        System.Array.Clear(samples, 0, samples.Length);
        next = 0;
        nextSample = 0;
        wasInside = false;
    }
}
