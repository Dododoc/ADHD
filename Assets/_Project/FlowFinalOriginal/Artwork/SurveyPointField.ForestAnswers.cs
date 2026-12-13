// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using ProjectionHabitats;
using UnityEngine;

internal sealed partial class SurveyPointField
{
    // Light lands on the same moss, creek shelves or trail floor as the surrounding habitat.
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
            float centre = SurveyFlightPath.At(Place.Forest, z).x;
            int hand = station % 3 == 1 ? -1 : 1;
            float x = centre + hand * Range(.65f, 1.4f);
            float phase = Range(0, Tau);
            int start = grains.Count;

            // A single enclosed patch of dappled light between the existing trees.
            ForestDapple(variant, spread, x, z, 1.35f, 1.7f, phase, .70f);
            MarkReach(start, ReachLayer.Loop);

            start = grains.Count;
            ForestLightLane(variant, spread, x, z, .94f, phase, 0);
            ForestAnswerTree(variant, spread, z + Range(1.1f, 2.9f), -hand, Range(3f, 4.6f));
            MarkReach(start, ReachLayer.Connected);

            // Two more openings on the flanks, set back at different depths. Trees are
            // clustered beside the openings, leaving a view through the middle of each habitat.
            start = grains.Count;
            for (int flank = -1; flank <= 1; flank += 2)
            {
                float depth = z + (flank < 0 ? Range(-1.3f, .65f) : Range(3.0f, 5.0f));
                float sideX = SurveyFlightPath.At(Place.Forest, depth).x + flank * Range(2.7f, 4.1f);
                ForestLightLane(variant, spread, sideX, depth, Range(.55f, .79f), phase + 1.8f * flank, flank);
                ForestAnswerTree(variant, spread, depth + Range(-1.2f, 1.7f), flank, Range(3.3f, 5.7f));
            }
            MarkReach(start, ReachLayer.Branch);
        }
    }

    void ForestLightLane(int variant, float spread, float x, float z, float weight, float phase, int flank)
    {
        float ground = ForestAnswerFloor(variant, spread, x, z);
        Vector3 foot = new Vector3(x, ground, z);
        Vector3 opening = foot + new Vector3(-2.65f - .55f * flank, Range(5.3f, 6.8f), -1.8f + .8f * flank);
        Color light = Color.Lerp(Silk, FernSilver, variant == 1 ? .56f : .30f);
        for (int i = 0; i < 1300; i++)
        {
            float u = R();
            Vector3 p = Vector3.Lerp(opening, foot, u);
            float radius = (.14f + .34f * u) * weight;
            float cross = Bell(), along = Bell();
            p.x += radius * cross;
            p.z += radius * (.5f * cross + 1.45f * along);
            float gap = .70f + .26f * S(4.4f * along + .63f * cross + phase);
            float density = (.16f + .25f * u) * gap * weight;
            Fleck(p, light, density, Motion.Shaft, phase, 0, .72f);
        }
        ForestDapple(variant, spread, x, z, .76f * weight, 1.33f * weight, phase, .94f * weight);
    }

    void ForestDapple(int variant, float spread, float x, float z, float width, float length, float phase, float weight)
    {
        Color hue = Color.Lerp(SunMoss, Silk, .51f);
        if (variant == 1) hue = Color.Lerp(hue, Brook, .25f);
        for (int i = 0; i < 830; i++)
        {
            float a = Range(0, Tau), r = Mathf.Sqrt(R());
            float xx = x + width * C(a) * r;
            float zz = z + length * S(a) * r + .25f * (xx - x);
            float leaf = Mathf.PerlinNoise(xx * 2.1f + 32f, zz * 1.8f + 17f);
            float penumbra = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.28f, 1f, r));
            float brightness = (.11f + .91f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, .70f, leaf))) * penumbra;
            Fleck(new Vector3(xx, ForestAnswerFloor(variant, spread, xx, zz) + .045f, zz),
                hue, brightness * weight, Motion.Shaft, phase, 0, .83f);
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
        Vector3 lean = new Vector3(.14f * C(phase), 1, .07f * S(phase)) * height;
        Vector3 tip = root + lean;
        Color bark = Color.Lerp(Bark, Birch, .38f);
        // A thin lit rim and tapered trunk keep these mid-storey trees readable
        // among the taller authored crowns. Blades and twigs move with one crown phase.
        for (int i = 0; i < 480; i++)
        {
            float u = R(), a = Range(0, Tau);
            float radius = height * (.005f + .019f * (1 - u) + .014f * Mathf.Exp(-22 * u));
            Vector3 p = root + Vector3.up * (height * u) + new Vector3(lean.x, 0, lean.z) * (u * u);
            p += new Vector3(C(a), 0, S(a)) * radius;
            Fleck(p, bark, .23f + .49f * Mathf.Pow(.5f + .5f * C(a + .8f), 2), Motion.Wood, phase, 0, .85f);
        }
        for (int branch = 0; branch < 8; branch++)
        {
            float u = .31f + branch * .076f, a = phase + branch * 2.40f + Range(-.25f, .25f);
            Vector3 stem = Vector3.Lerp(root, tip, u);
            stem -= new Vector3(lean.x, 0, lean.z) * (u * (1 - u));
            Vector3 outward = new Vector3(C(a), 0, S(a));
            Vector3 lateral = new Vector3(-outward.z, 0, outward.x);
            float span = height * Range(.24f, .39f) * (1.24f - .64f * u);
            Vector3 shoulder = stem + (outward * .48f + Vector3.up * .10f) * span;
            Vector3 end = stem + (outward + Vector3.up * .38f) * span;
            Fibre(stem, shoulder, end, 37, bark, .61f, Motion.Wood, phase);
            for (int twig = 0; twig < 4; twig++)
            {
                float t = .24f + .16f * twig;
                int sign = twig % 2 == 0 ? 1 : -1;
                Vector3 baseP = Vector3.Lerp(Vector3.Lerp(stem, shoulder, t), Vector3.Lerp(shoulder, end, t), t);
                Vector3 twigAxis = (outward * .38f + lateral * (.29f * sign) + Vector3.up * .20f) * span;
                Fibre(baseP, baseP + twigAxis * .5f, baseP + twigAxis, 13, SunMoss, .45f, Motion.Leaf, phase, .32f);
                for (int leaf = 0; leaf < 8; leaf++)
                {
                    Vector3 leafRoot = baseP + twigAxis * ((leaf + 1f) / 8f);
                    float hand = leaf % 2 == 0 ? 1f : -1f;
                    Vector3 axis = (outward * .35f + lateral * hand - Vector3.up * Range(.08f, .43f)).normalized;
                    float len = height * Range(.023f, .043f);
                    Color tint = Color.Lerp(FernGreen, SunMoss, Range(.09f, .75f));
                    for (int k = 0; k < 5; k++)
                    {
                        float v = (k + R()) * .2f;
                        Vector3 mid = leafRoot + axis * (v * len) + Vector3.up * (S(Mathf.PI * v) * .09f * len);
                        Fleck(mid + outward * (hand * Signed() * .20f * len * S(Mathf.PI * v)),
                            tint, Range(.52f, .83f), Motion.Leaf, phase, .44f, .84f);
                    }
                }
            }
        }
    }
}
}
