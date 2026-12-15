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
        // The target changes at FlightSeconds, partway through the fall. Keep
        // the film cue fixed and leave a quiet beat after the last silhouette.
        internal const float StarFallSeconds = 2.80f;
        internal const float StarHoldSeconds = .75f;
        internal const float SubjectEnd = FilmAt - StarFallSeconds - StarHoldSeconds;
        internal const float CollectionRate = 1.4f;

        // Fit the whole authored Z path before the pause, including after a seek.
        internal static float FlightAge(float elapsed) =>
            UnityEngine.Mathf.Clamp(elapsed * (ThoughtGrainFormation.WallFlightSeconds / SubjectEnd), 0f, ThoughtGrainFormation.WallFlightSeconds);
    }
}
