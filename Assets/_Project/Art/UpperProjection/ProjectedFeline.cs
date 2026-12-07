using UnityEngine;

internal sealed class ProjectedFeline : ProjectedGrainPicture
{
    internal ProjectedFeline(Camera camera, Transform owner, float now, Vector2[] source)
        : base(camera, owner, now, ThoughtPlate.Feline, source) { }
}
