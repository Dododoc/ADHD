using UnityEngine;

// 1€ filter for artwork motion. Selection uses the measured coordinates separately.
[System.Serializable]
internal sealed class GazeVisualFilter
{
    [SerializeField, Min(.01f)] float minimumCutoffHz = 1.6f;
    [SerializeField, Min(0f)] float speedCoefficient = 3.0f;
    [SerializeField, Min(.01f)] float derivativeCutoffHz = 1f;

    double previousTime = double.NaN;
    Vector2 previousRaw, filtered, velocity;

    internal void Reset()
    {
        previousTime = double.NaN;
        velocity = Vector2.zero;
    }

    internal Vector2 Step(Vector2 measured, double captureTime)
    {
        if (!double.IsFinite(captureTime) || !float.IsFinite(measured.x) || !float.IsFinite(measured.y))
            return filtered;
        if (captureTime <= previousTime) return filtered;

        float dt = (float)(captureTime - previousTime);
        if (!float.IsFinite(dt) || dt > .25f)
        {
            filtered = measured;
            velocity = Vector2.zero;
        }
        else
        {
            Vector2 rawVelocity = (measured - previousRaw) / dt;
            velocity = Vector2.Lerp(velocity, rawVelocity, Alpha(derivativeCutoffHz, dt));
            float cutoffHz = minimumCutoffHz + speedCoefficient * velocity.magnitude;
            filtered = Vector2.Lerp(filtered, measured, Alpha(cutoffHz, dt));
        }
        previousTime = captureTime;
        previousRaw = measured;
        return filtered;
    }

    static float Alpha(float frequency, float seconds)
    {
        float value = 2f * Mathf.PI * Mathf.Max(.01f, frequency) * seconds;
        return value / (value + 1f);
    }
}
