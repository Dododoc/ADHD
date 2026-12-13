// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using UnityEngine;

internal static partial class ThoughtObjectSurfaces
{
    private static string ImageDotResource(int word) => word switch
    {
        0 => "FormationDots/MarketGrill",
        1 => "FormationDots/MarketMemo",
        3 => "FormationDots/MarketTag",
        4 => "RamenBowlDots",
        5 => "FormationDots/MarketPhone",
        6 => "SeatedCatDots",
        _ => null
    };

    private sealed partial class Surface
    {
        public void AddMaterialDetails(int word)
        {
            if (word == 5)
            {
                for (int i = -5; i <= 5; i++)
                    RingXY(new(i * .034f,1.541f,.293f), .0065f, 26, 0, .75f);
                RingXY(new(.36f,1.54f,.295f), .027f, 176, 0, .89f);
                Ellipsoid(new(.369f,1.552f,.300f), new(.009f,.008f,.004f), 72, 0, .94f);
                Tube(t => new Vector3(-.88f + .71f * t,1.19f - .24f * t,.267f),
                    t => .005f + .011f * Mathf.Sin(Mathf.PI * t), 200, 0, .27f);
            }
        }
    }
}
}
