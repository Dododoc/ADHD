// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System;
using UnityEngine;

/// <summary>Filters measured head rotations before they are used as a relative drag reference.</summary>
public sealed class UniGazeHeadFilter
{
    const double TrackingGap = .25;
    const float QuietDegrees = .4f;
    const float RestAgreement = .45f;
    Quaternion older, previous, output;
    double lastTime = double.NegativeInfinity;
    double previousInterval;
    bool previousTurn;
    Quaternion suspect;
    double suspectInterval;

    public void Reset() => lastTime = double.NegativeInfinity;

    public Quaternion Step(Quaternion orientation, double captureTime)
    {
        double elapsed = captureTime - lastTime;
        if (elapsed == 0) return output;
        lastTime = captureTime;
        if (elapsed < 0 || elapsed > TrackingGap)
        {
            older = previous = output = orientation;
            previousInterval = 0;
            previousTurn = false;
            suspectInterval = 0;
            return output;
        }

        // Keep an implausible jump out of the turn history until the next capture.
        // While waiting, we can catch up to the last observed turn position.
        double interval = elapsed;
        if (suspectInterval > 0)
        {
            if (IsLargeJump(previous, orientation, elapsed + suspectInterval))
            {
                older = previous;
                previous = suspect;
                previousInterval = suspectInterval;
                previousTurn = false;
            }
            else interval += suspectInterval;
            suspectInterval = 0;
        }
        else if (previousTurn && IsLargeJump(previous, orientation, elapsed))
        {
            suspect = orientation;
            suspectInterval = elapsed;
            return Follow(previous, elapsed, .025, 110);
        }

        // Pick the observed orientation with the shortest total distance to the other two.
        // This respects quaternion sign equivalence and suppresses a single PnP pose flip.
        float oldToPrevious = Quaternion.Angle(older, previous);
        float oldToNew = Quaternion.Angle(older, orientation);
        float previousToNew = Quaternion.Angle(previous, orientation);
        Quaternion target = previous;
        if (oldToPrevious >= oldToNew && oldToPrevious >= previousToNew) target = orientation;
        else if (previousToNew >= oldToNew) target = older;

        // Three successive turns in a common direction can use the latest measured pose.
        // Requiring comparable angular speeds keeps a single spike during a turn out.
        double oldSpeed = previousInterval > 0 ? oldToPrevious / previousInterval : 0;
        double newSpeed = previousToNew / interval;
        bool turning = oldToPrevious >= QuietDegrees && previousToNew >= QuietDegrees &&
                       oldToNew >= .95f * (oldToPrevious + previousToNew) &&
                       newSpeed >= .5 * oldSpeed && newSpeed <= 2 * oldSpeed &&
                       Math.Max(oldSpeed, newSpeed) <= 100;
        bool atRest = previousToNew <= RestAgreement && (previousTurn || oldToPrevious <= RestAgreement);
        bool corroborated = (previousTurn && turning) || atRest;
        if (corroborated) target = orientation;

        previousTurn = turning;
        previousInterval = interval;
        older = previous;
        previous = orientation;

        double timeConstant = atRest ? .045 : corroborated ? .05 : .15;
        return Follow(target, elapsed, timeConstant, corroborated ? 110 : 55);
    }

    static bool IsLargeJump(Quaternion from, Quaternion to, double interval)
        => Quaternion.Angle(from, to) > Math.Max(8, 130 * interval);

    Quaternion Follow(Quaternion target, double elapsed, double timeConstant, float maxSpeed)
    {
        float distance = Quaternion.Angle(output, target);
        float angle = Mathf.Max(0, distance - QuietDegrees) * (float)(1 - Math.Exp(-elapsed / timeConstant));
        angle = Mathf.Min(angle, maxSpeed * (float)elapsed);
        if (angle > 0) output = Quaternion.RotateTowards(output, target, angle);
        return output;
    }
}
}
