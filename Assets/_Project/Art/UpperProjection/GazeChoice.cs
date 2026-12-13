using System;
using UnityEngine;

[Serializable]
internal sealed class GazeChoiceSettings
{
    [Min(.25f)] public float confirmationSeconds = 1f;
    [Min(.1f)] public float readBackSeconds = .20f;
    [Range(3, 30)] public int minimumSamples = 8;
    [Range(.05f, .5f)] public float maximumSampleAge = .25f;
    [Range(.05f, .5f)] public float maximumGap = .25f;
    [Min(.25f)] public float releaseAfter = .72f;
    [Range(.01f, .2f)] public float stableWidth = .065f;
    [Range(.02f, .4f)] public float stableHeight = .14f;
}

// Coordinates and times belong to the actual acquisition, independent of the artwork clock.
internal readonly struct GazeChoiceSample
{
    internal readonly Vector2 Position;
    internal readonly double Time;
    internal readonly bool Valid;
    internal GazeChoiceSample(Vector2 position, bool valid, double time)
    { Position = position; Valid = valid; Time = time; }
}

internal struct GazeChoiceHit
{
    int count, id;
    Vector2 offset;
    internal bool InCurrentMargin { get; private set; }
    internal int Id => count == 1 ? id : -1;
    internal Vector2 Offset => offset;

    internal void Include(int option, Vector2 point, Rect core, Vector2 margin, int current)
    {
        if (core.Contains(point))
        {
            count++;
            id = option;
            offset = point - core.center;
        }
        if (option == current && Mathf.Abs(point.x - core.center.x) <= core.width * .5f + margin.x &&
            Mathf.Abs(point.y - core.center.y) <= core.height * .5f + margin.y) InCurrentMargin = true;
    }
}

internal sealed class GazeChoice
{
    internal static readonly Rect Centre = new Rect(.39f, .27f, .22f, .46f);
    internal static readonly Rect Cancel = new Rect(.055f, .29f, .26f, .34f);
    internal static readonly Rect Confirm = new Rect(.685f, .29f, .26f, .34f);
    readonly Vector2[] recent = new Vector2[5];
    int next, windowCount, samples, action = -1;
    int pendingOption = -1;
    double pendingTime;
    Vector2 pendingOffset;
    double consumed = double.NegativeInfinity, previous = double.NaN, lastInside, lastValid;
    float held, actionHeld;
    bool armed;
    internal int Option { get; private set; } = -1;
    internal int Locked { get; private set; } = -1;
    internal float Seconds => held;
    internal bool Armed => armed;
    internal int Action => action;
    internal float ActionSeconds => actionHeld;
    internal string Status => Locked >= 0 ? (armed ? "확인 또는 취소 대기" : "선택 단어 확인 대기") :
        Option >= 0 ? "단어 응시 중" : "응시 대기";

    internal void Reset()
    {
        Option = Locked = action = pendingOption = -1;
        held = actionHeld = 0;
        samples = next = windowCount = 0;
        previous = double.NaN;
        armed = false;
    }

    void BreakContinuity()
    {
        previous = double.NaN;
        next = windowCount = 0;
    }

    bool Stable(Vector2 position, GazeChoiceSettings settings)
    {
        recent[next] = position;
        next = (next + 1) % recent.Length;
        windowCount = Mathf.Min(windowCount + 1, recent.Length);
        Vector2 lo = position, hi = position;
        for (int i = 0; i < windowCount; i++)
        {
            lo = Vector2.Min(lo, recent[i]);
            hi = Vector2.Max(hi, recent[i]);
        }
        return hi.x - lo.x <= settings.stableWidth && hi.y - lo.y <= settings.stableHeight;
    }

    // Returns a target only after a distinct confirmation. A missing or repeated frame earns zero time.
    internal int Step(GazeChoiceSample sample, GazeChoiceHit hit, float targetSeconds, bool mouse,
        bool pressed, double now, GazeChoiceSettings settings)
    {
        if ((Locked >= 0 && now - lastValid > settings.releaseAfter) ||
            (Locked < 0 && Option >= 0 && now - lastInside > settings.releaseAfter)) Reset();

        if (!sample.Valid || !double.IsFinite(sample.Time) || sample.Time > now ||
            now - sample.Time > settings.maximumSampleAge)
        {
            pendingOption = -1;
            BreakContinuity();
            if (Locked >= 0) { action = -1; actionHeld = 0; samples = 0; }
            return -1;
        }
        if (sample.Time <= consumed) return -1;
        consumed = sample.Time;
        lastValid = sample.Time;

        if (Locked >= 0)
            return Review(sample, mouse, pressed, settings);

        if (hit.Id < 0)
        {
            pendingOption = -1;
            BreakContinuity();
            if (hit.InCurrentMargin) lastInside = sample.Time;
            return -1;
        }

        if (Option != hit.Id)
        {
            // An isolated jump to a neighbour must not erase an established fixation.
            // Accept the new core only on a second, spatially consistent camera frame.
            if (!mouse && (pendingOption != hit.Id || sample.Time - pendingTime > settings.maximumGap ||
                Mathf.Abs(hit.Offset.x - pendingOffset.x) > settings.stableWidth ||
                Mathf.Abs(hit.Offset.y - pendingOffset.y) > settings.stableHeight))
            {
                pendingOption = hit.Id;
                pendingTime = sample.Time;
                pendingOffset = hit.Offset;
                BreakContinuity();
                return -1;
            }
            Reset();
            Option = hit.Id;
            if (!mouse) Accumulate(ref held, pendingTime, pendingOffset, settings);
        }
        pendingOption = -1;
        lastInside = sample.Time;
        bool stable = Accumulate(ref held, sample.Time, hit.Offset, settings);
        if ((stable && held >= targetSeconds && samples >= settings.minimumSamples) || (mouse && pressed))
        {
            Locked = Option;
            BreakContinuity();
            samples = 0;
        }
        return -1;
    }

    int Review(GazeChoiceSample sample, bool mouse, bool pressed, GazeChoiceSettings settings)
    {
        // Moving away from the old selection is required even when a control appears under the gaze.
        if (!armed)
        {
            if (!mouse && !Centre.Contains(sample.Position))
            {
                actionHeld = 0;
                samples = 0;
                BreakContinuity();
                return -1;
            }
            bool reading = mouse || Accumulate(ref actionHeld, sample.Time, sample.Position, settings);
            if (mouse || (reading && actionHeld >= settings.readBackSeconds && samples >= 3))
            {
                armed = true;
                actionHeld = 0;
                samples = 0;
                BreakContinuity();
            }
            return -1;
        }
        int hit = Cancel.Contains(sample.Position) ? 0 : Confirm.Contains(sample.Position) ? 1 : -1;
        if (hit != action || hit < 0)
        {
            action = hit;
            actionHeld = 0;
            samples = 0;
            BreakContinuity();
        }
        if (hit < 0) return -1;
        bool stable = Accumulate(ref actionHeld, sample.Time, sample.Position, settings);
        if (mouse ? !pressed : !stable || actionHeld < settings.confirmationSeconds || samples < settings.minimumSamples)
            return -1;
        int result = hit == 1 ? Locked : -1;
        Reset();
        return result;
    }

    bool Accumulate(ref float seconds, double time, Vector2 offset, GazeChoiceSettings settings)
    {
        double delta = time - previous;
        if (delta > settings.maximumGap)
        {
            if (Locked >= 0) { seconds = 0; samples = 0; }
            BreakContinuity();
        }
        if (!Stable(offset, settings))
        {
            BreakContinuity();
            return false;
        }
        if (double.IsFinite(previous) && delta > 0d) seconds += (float)delta;
        previous = time;
        samples++;
        return true;
    }
}
