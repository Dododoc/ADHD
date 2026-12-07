using UnityEngine;

namespace ProjectionHabitats
{
    // Values are also material IDs in the existing projection shaders.
    internal enum Place { Forest = 0, Sky = 2, Sea = 3, Cosmos = 4, Grotto = 6, Marsh = 10, City = 16, Shallows = 17 }

    internal struct SurfaceSite
    {
        internal Vector3 position, normal;
        internal Vector2 band;
        internal Color ink;
        internal bool traced;
        internal float grainSeed;
        internal Place environment;
    }
}
