// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using ProjectionHabitats;
using UnityEngine;

internal sealed partial class SurveyPointField
{
    // Root every tree in the moss, creek banks or trail floor of its habitat.
    // Geometry is built once at neutral width; the landscape renderer controls its reach.
    static float ForestAnswerFloor(int variant, float spread, float x, float z)
    {
        if (variant == 0) return Floor(x, z);
        if (variant == 2) return GladeGround(x, z);
        float offset = x - CreekPath(z);
        return Mathf.Abs(offset) <= CreekWidth(z, spread) ? CreekLevel(offset, z) : CreekBank(x, z, spread);
    }

    void ForestAnswers(int variant, float spread)
    {
        float last = SurveyFlightPath.DistanceAt(Place.Forest, 35) + 28f;
        int station = 0;
        for (float z = 9.7f; z < last; z += Range(16.5f, 20.5f), station++)
        {
            int hand = station % 3 == 1 ? -1 : 1;
            int start = grains.Count;

            // The response layers are vegetation. Canopy light is continuous in the sky pass.
            ForestAnswerTree(variant, spread, z, hand, Range(4.2f, 5.6f));
            MarkReach(start, ReachLayer.Loop);

            start = grains.Count;
            ForestAnswerTree(variant, spread, z + Range(1.1f, 2.9f), -hand, Range(3f, 4.6f));
            MarkReach(start, ReachLayer.Connected);

            start = grains.Count;
            for (int flank = -1; flank <= 1; flank += 2)
            {
                float depth = z + (flank < 0 ? Range(-2.9f, -1.3f) : Range(3.7f, 5.0f));
                ForestAnswerTree(variant, spread, depth, flank, Range(3.3f, 5.7f));
            }
            MarkReach(start, ReachLayer.Branch);
        }
    }

    void ForestAnswerTree(int variant, float spread, float z, int side, float offset)
    {
        float centre = SurveyFlightPath.At(Place.Forest, z).x;
        float x = centre + side * offset;
        if (variant == 1)
        {
            float bank = CreekPath(z) + side * (CreekWidth(z, spread) + .58f);
            x = side > 0 ? Mathf.Max(bank, x) : Mathf.Min(bank, x);
        }
        var root = new Vector3(x, ForestAnswerFloor(variant, spread, x, z), z);
        float height = Range(3.25f, 4.95f), phase = Range(0, Tau);
        // Both the bark and each joint follow one bent spine. Derive extra
        // variation from phase to keep later trees and landmarks on their seed.
        Vector3 lean = new Vector3(.18f * C(phase), 0, .13f * S(phase));
        Vector3 bend = new Vector3(.055f * S(phase), 0, -.048f * C(phase));
        Vector3 Spine(float h) => root + height * (Vector3.up * h + lean * (h * h) +
            bend * (S(5.8f*h) + .22f*S(12.7f*h)));
        Color bark = Color.Lerp(Bark, Birch, .24f);
        for (int i = 0; i < 480; i++)
        {
            float u = R(), a = Range(0, Tau);
            float radius = height * (.002f + .019f * (1 - u) + (.026f+.014f*C(5*a+phase))*Mathf.Exp(-19*u));
            Vector3 p = Spine(u);
            p += new Vector3(C(a), 0, S(a)) * radius;
            Fleck(p, bark, .18f + .39f * Mathf.Pow(.5f + .5f * C(a + .8f), 2), Motion.Wood, phase, 0, .85f);
        }
        for (int branch = 0; branch < 8; branch++)
        {
            float u = .32f + branch*.09f + .043f*S(phase+branch*2.47f);
            float a = phase + branch*2.40f + Range(-.52f, .52f);
            Vector3 stem = Spine(u);
            Vector3 outward = new Vector3(C(a), 0, S(a));
            Vector3 lateral = new Vector3(-outward.z, 0, outward.x);
            float span = height * Range(.25f,.42f) * (1.31f - .78f*u);
            float lift = .48f + .36f*u + .30f*S(1.64f*a);
            Vector3 shoulder = stem + (outward*.43f + lateral*(.23f*C(a)) +
                Vector3.up*(.38f*lift-.18f*C(2.7f*a)))*span;
            Vector3 end = stem + (outward*(1.17f-.51f*u) + Vector3.up*lift)*span;
            Fibre(stem, shoulder, end, 37, bark, .50f, Motion.Wood, phase);
            for (int twig = 0; twig < 4; twig++)
            {
                float angle = a*2.12f + twig*2.66f;
                float t = .36f + .19f*twig + .062f*S(angle);
                int sign = twig % 2 == 0 ? 1 : -1;
                Vector3 baseP = FernArc(stem, shoulder, end, t);
                Vector3 twigAxis = (outward*(.18f+.14f*S(angle)) + lateral*(sign*(.27f+.16f*C(angle))) +
                    Vector3.up*(.18f+.27f*S(1.68f*angle))) * span;
                Vector3 arch = baseP + twigAxis*.51f + Vector3.up*(span*(.13f+.05f*C(angle)));
                Vector3 tip = baseP+twigAxis;
                Fibre(baseP, arch, tip, 13, SunMoss, .33f, Motion.Leaf, phase, .32f);
                for (int leaf = 0; leaf < 8; leaf++)
                {
                    float turn = angle + leaf*2.40f;
                    float node = .30f + .09f*leaf + .056f*S(turn);
                    Vector3 leafRoot = FernArc(baseP, arch, tip, node);
                    Vector3 axis = (outward*C(turn) + lateral*S(turn) + .59f*twigAxis.normalized -
                        Vector3.up*Range(.08f,.75f)).normalized;
                    Vector3 across = Vector3.Cross(axis,Vector3.up).normalized;
                    float len = height*Range(.043f,.084f);
                    Color tint = Color.Lerp(FernGreen, SunMoss, Range(.16f,.80f));
                    float light = .71f+.22f*C(turn)+.15f*node;
                    for (int k = 0; k < 5; k++)
                    {
                        float v = (k + R()) * .2f;
                        float bow = S(Mathf.PI*v)*len;
                        Vector3 mid = leafRoot + axis*(v*len) + Vector3.up*(bow*.18f);
                        Fleck(mid + across*(Signed()*.30f*bow),tint,light*Range(.48f,.79f),
                            Motion.Leaf, phase, .32f*node+.10f*v, .83f);
                        // Lace a second spray through the gaps, with the same
                        // wind phase and no extra draws from the scene random stream.
                        Grain shade=grains[grains.Count-1];
                        float curl=turn+phase;
                        shade.position=leafRoot+len*(v*(across*C(curl)+axis*.52f+
                            twigAxis.normalized*.63f)+Vector3.up*(.28f*S(v*Mathf.PI)-v*v*.65f));
                        shade.ink.w*=.62f;
                        shade.ink.x*=1.21f;
                        shade.ellipse.x*=.85f;
                        shade.ellipse.y*=.85f;
                        grains.Add(shade);
                    }
                }
            }
        }
    }
}
}
