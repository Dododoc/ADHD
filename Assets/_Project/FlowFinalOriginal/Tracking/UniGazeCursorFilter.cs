// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System;
using UnityEngine;

/// <summary>Stabilizes valid viewport observations for interaction, independently of calibration.</summary>
public sealed class UniGazeCursorFilter
{
    // Distances are fractions of the shorter screen dimension, so motion is isotropic in pixels.
    const float QuietRadius = .035f;
    const float FastRadius = .14f;
    const float ConfirmationRadius = .075f;
    const double RestartSeconds = .45;
    readonly double shortHistorySeconds;

    public UniGazeCursorFilter() : this(.18) { }

    // A slower source can still take the median of three recent camera observations.
    public UniGazeCursorFilter(double shortHistorySeconds)
    {
        this.shortHistorySeconds = shortHistorySeconds;
    }

    Vector2 display, newest, older;
    double newestTime, olderTime;
    bool hasObservation, hasDisplay;

    public void Reset()
    {
        hasObservation = hasDisplay = false;
    }

    public Vector2? Step(Vector2 observation, double time, int width, int height)
    {
        if (!double.IsFinite(time) || width <= 0 || height <= 0 ||
            !float.IsFinite(observation.x) || !float.IsFinite(observation.y) ||
            observation.x < 0 || observation.x > 1 || observation.y < 0 || observation.y > 1)
            return null;

        double gap = time - newestTime;
        if (!hasObservation || gap <= 0 || gap > RestartSeconds)
        {
            Reset();
            Remember(observation, time);
            return null;
        }

        if (!hasDisplay)
        {
            bool consistent = Distance(observation, newest, width, height) <= ConfirmationRadius;
            display = (observation + newest) * .5f;
            Remember(observation, time);
            hasDisplay = consistent;
            return consistent ? display : (Vector2?)null;
        }

        Vector2 target;
        if (time - olderTime <= shortHistorySeconds)
        {
            target = new Vector2(Median(older.x, newest.x, observation.x),
                                 Median(older.y, newest.y, observation.y));
        }
        else if (Distance(observation, display, width, height) <= ConfirmationRadius)
        {
            target = observation;
        }
        else if (Distance(observation, newest, width, height) <= ConfirmationRadius)
        {
            // Two nearby, recent readings support the user's move after a short dropout.
            target = (observation + newest) * .5f;
        }
        else
        {
            Remember(observation, time);
            return null;
        }

        float distance = Distance(target, display, width, height);
        float move = Mathf.InverseLerp(QuietRadius, FastRadius, distance);
        // Alpha stays small during fixation and rises when successive samples support a saccade.
        double tau = .24 + (.055 - .24) * move * move * (3 - 2 * move);
        double dt = Math.Min(gap, .075);
        display = Vector2.Lerp(display, target, (float)(1 - Math.Exp(-dt / tau)));
        Remember(observation, time);
        return display;
    }

    void Remember(Vector2 point, double time)
    {
        olderTime = hasObservation ? newestTime : double.NegativeInfinity;
        older = newest;
        newest = point;
        newestTime = time;
        hasObservation = true;
    }

    static float Distance(Vector2 a, Vector2 b, int width, int height)
    {
        Vector2 delta = a - b;
        return new Vector2(delta.x * width, delta.y * height).magnitude / Math.Min(width, height);
    }

    static float Median(float a, float b, float c) =>
        Mathf.Max(Mathf.Min(a, b), Mathf.Min(Mathf.Max(a, b), c));
}
}
