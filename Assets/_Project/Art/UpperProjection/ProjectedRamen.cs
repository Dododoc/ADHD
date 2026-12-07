using UnityEngine;

internal sealed class ProjectedRamen : ProjectedGrainPicture
{
    internal ProjectedRamen(Camera camera, Transform owner, float now, Vector2[] source)
        : base(camera, owner, now, ThoughtPlate.Ramen, source) { }
}
