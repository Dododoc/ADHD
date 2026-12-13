// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using ProjectionHabitats;
using UnityEngine;

internal sealed partial class SurveyPointField
{
    void LandAnswers(Place place, int variant, float spread)
    {
        if (place == Place.Cosmos)
        {
            StellarDustAnswers(variant, spread);
            return;
        }

        // Each station has one sheltered patch, or a continuous growth line with
        // two optional forks. The common stem stays put while the side shoots appear.
        float end = SurveyFlightPath.DistanceAt(place, 32) + 12;
        float spacing = place == Place.Marsh ? 13.5f : 16f;
        for (float station = 7f; station < end; station += spacing)
        {
            float side = S(station * .27f) >= 0 ? 1f : -1f;
            for (int strand = 0; strand < 4; strand++)
            {
                int start = grains.Count;
                int samples = place == Place.Marsh ? 13 : 11;
                float phase = Range(0, Tau);
                for (int k = 0; k < samples; k++)
                {
                    float t = (k + .2f + .6f * R()) / samples;
                    float x, z;
                    if (strand == 0)
                    {
                        // An incomplete, uneven sweep around a hummock or outcrop.
                        float a = .42f + 5.27f * t;
                        x = side * (2.2f + 1.2f * C(a)) + .15f * S(3 * a);
                        z = station + 1.62f * S(a);
                    }
                    else
                    {
                        float u = strand == 1 ? t : .32f + .68f * t;
                        z = station - 4.3f + spacing * u;
                        x = .96f + 1.58f * S(z * .24f + .2f) + .31f * C(.35f * z);
                        if (strand > 1)
                        {
                            float fork = strand == 2 ? -1f : 1f;
                            x += fork * (4.15f + .62f * C(station)) * t * t;
                            z -= t * (.55f + 1.15f * t);
                        }
                    }
                    x += SurveyFlightPath.At(place, z).x;
                    if (place == Place.Marsh)
                        MeadowWindPatch(variant, x, z, side, strand, phase);
                    else
                        MineralPatch(variant, x, z, k, strand, phase, spread);
                }
                MarkReach(start, strand == 0 ? ReachLayer.Loop :
                                 strand == 1 ? ReachLayer.Connected : ReachLayer.Branch);
            }
        }
    }

    void MeadowWindPatch(int variant, float x, float z, float side, int strand, float phase)
    {
        float height = Range(.73f, 1.42f);
        float ground = Floor(x, z);
        if (variant == 1)
        {
            // Reeds grow on the banks. A second bank catches the wind as it fans out.
            float bankSide = strand == 0 ? side : strand == 2 ? -1f : 1f;
            x = WaterCourse(z) + bankSide * (2.62f + .33f * Mathf.Abs(x - WaterCourse(z)));
            ground = -1.68f;
            if (R() < .51f)
                Reed(new Vector3(x, ground, z), height * 2.04f, phase);
        }
        else if (variant == 2)
        {
            ground = FlowerSlope(x, z);
            var bloom = strand == 2 ? PetalPink : PetalCream;
            for (int n = 0; n < 2; n++)
            {
                float px = x + .34f * Signed(), pz = z + .32f * Signed();
                Flower(new Vector3(px, FlowerSlope(px, pz), pz), height * Range(.62f, .95f),
                       bloom, phase + n * .78f);
            }
        }
        else
        {
            // Each oat spike has an anchored culm and awns that lean together.
            for (int n = 0; n < 2; n++)
            {
                var root = new Vector3(x + .35f * Signed(), ground, z + .31f * Signed());
                float h = height * Range(.72f, 1.23f);
                var head = root + new Vector3(.24f * h, h, .16f * h);
                Fibre(root, Vector3.Lerp(root, head, .57f) + Vector3.left * .09f,
                      head, 15, Olive, .48f, Motion.Blade, phase, .74f);
                for (int awn = 0; awn < 6; awn++)
                {
                    float u = awn / 6f;
                    Vector3 joint = head + new Vector3(u * .34f, .17f * S(2.4f * u), 0) * h;
                    var tip = joint + new Vector3(.15f, Range(-.075f, .065f), .08f * Signed()) * h;
                    Fibre(joint, Vector3.Lerp(joint, tip, .5f) + Vector3.up * .025f,
                          tip, 5, Silk, .71f, Motion.Blade, phase, .84f);
                }
            }
        }

        // Loose seeds rise only a little above the parent growth.
        for (int n = 0; n < 9; n++)
        {
            float h = variant == 1 ? 2.1f : 1f;
            var p = new Vector3(x + .6f * Bell(), ground + height * h + Range(.04f, .38f), z + .36f * Bell());
            Fleck(p, Silk, .56f, Motion.Seed, phase, .65f, Range(.57f, .95f));
        }
    }

    void MineralPatch(int variant, float x, float z, int index, int strand, float phase, float spread)
    {
        if (variant == 2)
        {
            // Small reflected wavelets lie on the underground lake's existing water level.
            for (int row = 0; row < 5; row++)
            {
                float distance = Range(.16f, .50f), dz = Range(-.26f, .27f);
                for (int k = 0; k < 22; k++)
                {
                    float u = (k + R()) / 11f - 1;
                    var p = new Vector3(x + u * distance, LakeLevel + .027f,
                        z + dz + .045f * C(2.5f * u + phase));
                    LakeRipple(p, PoolLight, (.64f - .41f * u * u) * Range(.6f, 1), 1.9f);
                }
            }
            return;
        }

        if (index % 3 != 0) return;
        if (variant == 1)
        {
            // Trace the attachment to the scalloped roof; the straws grow downwards.
            float local = x - SurveyFlightPath.At(Place.Grotto, z).x;
            float roof = VaultCeiling(local, z, VaultWidth(z, spread));
            float y = SurveyFlightPath.At(Place.Grotto, z).y + roof;
            var root = new Vector3(x, y, z);
            Flowstone(root, Range(.70f, 1.67f), Range(.14f, .32f), -1, CreamCalcite, Pearl, 245);
            Flowstone(root + new Vector3(.19f, 0, .14f), Range(.34f, .69f), .10f, -1, CreamCalcite, Pearl, 78);
        }
        else
        {
            // Compact quartz twins, softly lit from their different face normals.
            Vector3 root = new Vector3(x, Floor(x, z), z);
            Color tint = strand == 2 ? Lilac : Teal;
            QuartzShard(root, Range(.79f, 1.51f), tint, phase);
            QuartzShard(root + new Vector3(.21f, 0, .10f), Range(.38f, .69f), tint, phase + .71f);
        }
    }

    void QuartzShard(Vector3 root, float h, Color tint, float phase)
    {
        Vector3 axis = new Vector3(.13f * C(phase), 1, .12f * S(phase));
        Vector3 shoulder = root + axis * (.72f * h), tip = root + axis * h;
        float radius = h * Range(.13f, .21f);
        int count = 7 + Mathf.CeilToInt(5 * h);
        for (int face = 0; face < 6; face++)
        {
            float a = phase + Tau * face / 6f, b = a + Tau / 6;
            var v = new Vector3(C(a), 0, S(a)) * radius;
            var w = new Vector3(C(b), 0, S(b)) * radius;
            float value = .40f + .39f * Mathf.Abs(C(a - .4f));
            for (int n = 0; n < count; n++)
            {
                float t = (n + R()) / count;
                Fleck(Vector3.Lerp(root + v, shoulder + .77f * v, t), tint, value, Motion.Facet, phase, t, .83f);
                Fleck(Vector3.Lerp(shoulder + .77f * v, tip, t), Ice, value, Motion.Facet, phase, t, .68f);
                Vector3 cross = Vector3.Lerp(v, w, R());
                Fleck(Vector3.Lerp(root + cross, shoulder + .77f * cross, t),
                      tint, value * .32f, Motion.Facet, phase, t, .74f);
            }
        }
    }

    // The survey answers relight grains that belong to the native stellar structures.
    // Positions, ellipses and phases come from the same dust: no extra track can
    // appear in empty sky, and even the narrow divisions in a planetary ring survive.
    void StellarDustAnswers(int variant, float spread)
    {
        Vector4 globe = RingGlobe(spread);
        int count = grains.Count;
        for (int i = 0; i < count; i++)
        {
            Grain grain = grains[i];
            var kind = (Motion)(int)grain.behaviour.x;
            Vector3 weights;
            if (variant == 1)
            {
                if (kind != Motion.OrbitGrain) continue;
                weights = RingIceWeights(grain, globe);
            }
            else if (variant == 2)
            {
                // Distant field stars are shared by all answers. The aggregate has
                // world-size grains and a naturally uneven halo of actual members.
                if (kind != Motion.Star || grain.radius >= 0) continue;
                weights = ClusterLightWeights(grain.position);
            }
            else
            {
                if (kind != Motion.Nebula) continue;
                weights = GalacticLightWeights(grain.position);
            }

            // Increase the sheen of a few native grains rather than duplicating
            // their full emission. A source grain stays visible at every reach.
            float chance = R();
            if (chance < .40f * weights.x)
                AddStellarGlint(grain, ReachLayer.Loop, weights.x);
            if (chance > 1f - .36f * weights.y)
                AddStellarGlint(grain, ReachLayer.Connected, weights.y);
            if (Mathf.Abs(chance - .51f) < .21f * weights.z)
                AddStellarGlint(grain, ReachLayer.Branch, weights.z);
        }
    }

    void AddStellarGlint(Grain grain, ReachLayer layer, float strength)
    {
        grain.ink.w *= .32f + .64f * Mathf.Clamp01(strength);
        grains.Add(WithReach(grain, layer));
    }

    static float SoftDustBand(float value) => Mathf.Exp(-value * value);

    static Vector3 GalacticLightWeights(Vector3 p)
    {
        float width = 1.05f + Mathf.Min(4.2f, .068f * Mathf.Max(0, p.z));
        float along = p.x + .15f * p.z, turn = .42f * S(along * .29f);
        float cross = (p.y - .35f * p.x + .038f * p.z) / width - turn;
        float cloud = .68f + .23f * C(.49f * along + .62f * S(.36f * p.z));
        float knot = SoftDustBand(cross * .60f - .19f)
                   * (.27f + .73f * Mathf.Pow(.5f + .5f * C(.36f * along - .12f * p.z), 2));
        float stem = SoftDustBand(cross * 1.02f + .22f * S(.42f * along));
        float opening = .34f + .95f * (.5f + .5f * S(.14f * along));
        float fringes = SoftDustBand((Mathf.Abs(cross) - opening) * 1.12f);
        return cloud * new Vector3(knot, stem, fringes);
    }

    static Vector3 ClusterLightWeights(Vector3 p)
    {
        int index = Mathf.Max(0, Mathf.RoundToInt((p.z - 13f) / 10.8f));
        float z = 13f + 10.8f * index, side = index % 2 == 0 ? -1f : 1f;
        Vector3 offset = p - SurveyFlightPath.At(Place.Cosmos, z)
                         - new Vector3(side * 4.52f, 2.3f * C(index * 2.48f) - .15f, 0);
        // The bright core is permanent. Different reaches pick up its immediate
        // companions or diffuse groups in the off-centre tidal envelope.
        float fringe = .16f + .84f * Mathf.SmoothStep(0, 1,
                            Mathf.InverseLerp(.38f, 2.4f, offset.magnitude));
        float across = offset.y - .27f * offset.x - .18f * offset.z;
        float along = offset.x + .39f * offset.z;
        float knot = SoftDustBand((along - side * .83f) / 1.8f) * SoftDustBand((across + .31f) / 1.38f);
        float stem = SoftDustBand((across + .35f * S(along * .92f)) / 1.05f);
        float opening = .35f + .90f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-1.0f, 2.1f, along));
        float fringes = SoftDustBand((Mathf.Abs(across) - opening) / .91f);
        return new Vector3(knot, stem, fringes) * fringe;
    }

    static Vector3 RingIceWeights(Grain grain, Vector4 globe)
    {
        float a = grain.behaviour.w;

        Vector3 relative = grain.position - new Vector3(globe.x, globe.y, globe.z);
        float lane = (relative.magnitude / globe.w - 1.19f) / .88f;
        float leading = C(a - 3.54f + .24f * S(2 * a));
        float patch = SoftDustBand((lane - .46f - .07f * S(a)) / .23f)
                    * (.22f + .78f * Mathf.Pow(.5f + .5f * leading, 3));
        // Several neighbouring ice lanes brighten progressively. Both inner and
        // outer lanes are complete orbits and retain the unlit Cassini-like gap.
        float mainLane = SoftDustBand((lane - .45f - .041f * S(2 * a)) / .15f);
        float outer = SoftDustBand((lane - .79f - .027f * C(2 * a + .33f)) / .11f);
        float inner = SoftDustBand((lane - .25f - .032f * S(3 * a)) / .105f);
        float scattering = .72f + .22f * C(a + .61f * S(3 * a + lane));
        return new Vector3(patch, scattering * mainLane, scattering * Mathf.Max(outer, inner * .82f));
    }
}
}
