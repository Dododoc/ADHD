using UnityEngine;

[CreateAssetMenu(menuName = "Upper Projection/Particle Memory Trails")]
internal sealed class ThoughtFlightSettings : ScriptableObject
{
    [Tooltip("World units per second after the initial formation.")]
    [SerializeField, Range(.25f, 1.15f)] float speed = 1.05f;
    [Tooltip("Points on the outside of a shape start separating inside this camera distance.")]
    [SerializeField, Range(3f, 9f)] float separationDistance = 6.75f;
    [SerializeField, Range(0, 1.6f)] float driftStrength = .98f;
    [SerializeField, Range(0, 2.8f)] float burstStrength = DefaultBurst;
    [SerializeField, Range(.08f, 1f)] float trailSeconds = .29f;
    [SerializeField, Range(.2f,.9f)] float releasedSpeedRatio = .48f;
    [SerializeField, Range(.1f,3f)] float releaseDepthSpread = 1.6f;
    [SerializeField, Range(.2f,.9f)] float fadeFraction = .68f;
    internal Vector4 Release => new(releasedSpeedRatio,releaseDepthSpread,fadeFraction,0);
    internal static Vector4 DefaultRelease => new(.48f,1.6f,.68f,0);
    [SerializeField, Range(.5f, 6f)] float dissolveSeconds = DefaultLifetime;

    internal const int TrailSpacing = 13;
    internal const int TrailSamples = 3;
    internal const int SplinterSpacing = 2;
    internal const int SplintersPerGrain = 3;
    internal const float DefaultLifetime = 3.1f;
    internal const float DefaultBurst = 1.30f;
    internal static Vector4 DefaultMotion => new(1.05f, 6.75f, .98f, .29f);
    internal Vector4 Motion => new(speed, separationDistance, driftStrength, trailSeconds);
    internal float Lifetime => dissolveSeconds;
    internal float Burst => burstStrength;
}
