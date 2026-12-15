namespace FlowFinalOriginal
{
    // FlowFinal only. Play the entire depth path in less real time. The
    // shared shader still receives the original age for release and trails.
    internal static class ThoughtTiming
    {
        internal const float FlightSeconds = 13f;
        internal const float FlightRate = ThoughtGrainFormation.WallFlightSeconds / FlightSeconds;
        internal const float DropSeconds = 3.4f;
        internal const float FilmDelay = DropSeconds * ThoughtGrainFormation.FilmContact;
        internal const float FilmAt = FlightSeconds + FilmDelay;
        internal const float CollectionRate = 1.4f;

        // Match the first descending frame even when Update runs a frame late.
        internal static float FlightAge(float elapsed) =>
            UnityEngine.Mathf.Clamp(elapsed * FlightRate, 0f, ThoughtGrainFormation.WallFlightSeconds);
    }
}
