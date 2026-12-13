// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System;
using System.Collections.Generic;
using UnityEngine;

internal static partial class ThoughtObjectSurfaces
{
    public static bool TryBuild(int word, out List<Vector4> points, out bool imageDots)
    {
        points = null;
        imageDots = false;
        if ((uint)word >= 8)
            return false;

        string imageResource = ImageDotResource(word);
        if (imageResource != null && ImageDotAsset.TryLoad(imageResource, out points))
        {
            imageDots = true;
            return true;
        }
        if (word == 4 || word == 6) return false;

        var surface = new Surface(word);
        for (int pass = 0; pass < 3; pass++)
        {
            BuildModel(surface, word);
            surface.AddMaterialDetails(word);
        }
        BuildSceneDetails(surface, word);
        surface.Shuffle();
        points = surface.Points;
        return true;
    }

    private static void BuildModel(Surface surface, int word)
    {
        switch (word)
        {
            case 0: BuildGrill(surface); break;
            case 1: BuildMemo(surface); break;
            case 2: BuildBrick(surface); break;
            case 3: BuildTag(surface); break;
            case 5: BuildPhone(surface); break;
            case 7: BuildTent(surface); break;
        }

    }

    private static void BuildBrick(Surface s)
    {
        Vector3 half = new(1.23f, .32f, .83f);
        s.Box(Vector3.zero, half, 11200);
        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
        {
            var stud = new Vector3(x * .56f, half.y, z * .39f);
            s.Revolve(stud, .235f, .116f, 950, 1, .86f, t => 1f);
            s.Revolve(stud + Vector3.up * .116f, .235f, 0, 600, 1, 1f, t => Mathf.Sqrt(t), true);
            s.Ring(stud + Vector3.up * .115f, .232f, .012f, 260, 1, 1f);
            s.Ring(stud + Vector3.up*.025f,.235f,.008f,200,1,.60f);
            s.Revolve(stud + Vector3.up*.115f,.17f,.008f,250,1,.58f,t => .85f+.15f*t, true);
            s.Ring(stud + Vector3.up*.119f,.145f,.005f,165,1,.45f);
        }

        for (int socket = -1; socket <= 1; socket++)
        {
            var underside = new Vector3(socket * .64f, -.34f, 0);
            s.Ring(underside, .247f, .019f, 450, 0, .69f);
            s.Ring(underside + Vector3.down * .038f, .177f, .012f, 315, 0, .48f);
            s.Revolve(underside+Vector3.down*.039f,.210f,.105f,440,0,.44f,t => 1f+.13f*t);
        }
    }

    private sealed partial class Surface
    {
        private readonly System.Random random;
        public readonly List<Vector4> Points = new(36000);

        public Surface(int seed) => random = new System.Random(407 + seed);
        private float Unit() => (float)random.NextDouble();
        private float Angle() => 2 * Mathf.PI * Unit();

        private void Add(Vector3 p, Vector3 normal, int part, float strength)
        {
            float facing = Mathf.Max(0, normal.z);
            float key = Mathf.Max(0, Vector3.Dot(normal, new Vector3(-.42f, .65f, .63f)));
            float grazing = Mathf.Clamp01(1f - Mathf.Abs(normal.z));
            float rim = grazing * grazing * Mathf.Clamp01(.52f + .48f * normal.x + .36f * normal.y);
            float specular = Mathf.Max(0, Vector3.Dot(normal, new Vector3(-.31f, .43f, .847f)));
            float tone = strength * (.065f + .21f * facing + .56f * key + .43f * rim
                + .28f * Mathf.Pow(specular, 11f)) * (.84f + .16f * Unit());
            float farFace = normal.z < -.38f ? 1f : 0f;
            Points.Add(new Vector4(p.x, p.y, p.z, part * 2 + farFace + Mathf.Clamp(tone, .045f, .98f)));
        }

        public void Ellipsoid(Vector3 center, Vector3 radius, int count, int part, float strength, bool face = false)
        {
            for (int i = 0; i < count; i++)
            {
                float y = 1 - 2 * Unit();
                float ring = Mathf.Sqrt(1 - y * y);
                float angle = Angle();
                var direction = new Vector3(ring * Mathf.Cos(angle), y, ring * Mathf.Sin(angle));
                Vector3 p = center + Vector3.Scale(direction, radius);
                float tone = strength;
                if (face && p.z > .40f)
                {
                    Vector2 eye = new((p.x - 1.28f) / .149f, (p.y - .56f) / .075f);
                    tone *= Mathf.Lerp(.24f, 1f, Mathf.SmoothStep(0, 1, (eye.sqrMagnitude - .55f) * 1.4f));
                }
                var normal = new Vector3(direction.x/radius.x,direction.y/radius.y,direction.z/radius.z).normalized;
                Add(p, normal, part, tone);
            }
        }

        public void Tube(Func<float, Vector3> curve, Func<float, float> radius, int count, int part, float strength)
        {
            const int steps = 112;
            var centers = new Vector3[steps + 2];
            for (int step = 0; step < centers.Length; step++)
                centers[step] = curve(Mathf.Clamp01((float)step / steps));

            for (int i = 0; i < count; i++)
            {
                float step = Unit() * steps;
                int from = (int)step;
                Vector3 center = Vector3.Lerp(centers[from], centers[from + 1], step - from);
                Vector3 direction = (centers[from + 1] - centers[Mathf.Max(0, from - 1)]).normalized;
                Vector3 axis = Mathf.Abs(direction.z) > .95f ? Vector3.up : Vector3.forward;
                Vector3 cross = Vector3.Cross(direction, axis).normalized;
                float angle = Angle();
                Vector3 normal = Mathf.Cos(angle) * cross + Mathf.Sin(angle) * Vector3.Cross(direction, cross);
                Add(center + radius(step / steps) * normal, normal, part, strength);
            }
        }

        public void Revolve(Vector3 center, float radius, float height, int count, int part, float strength,
            Func<float, float> profile, bool top = false)
        {
            for (int i = 0; i < count; i++)
            {
                float t = Unit();
                float angle = Angle();
                var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Vector3 p = center + radial * (radius * profile(t)) + Vector3.up * (height * t);
                float lo = Mathf.Max(0, t - .004f), hi = Mathf.Min(1, t + .004f);
                Vector3 normal = top ? Vector3.up : (radial * (height * (hi - lo))
                    - Vector3.up * (radius * (profile(hi) - profile(lo)))).normalized;
                Add(p, normal, part, strength);
            }
        }

        public void Ring(Vector3 center, float radius, float thickness, int count, int part, float strength)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = Angle(), tube = Angle();
                var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Vector3 normal = radial * Mathf.Cos(tube) + Vector3.up * Mathf.Sin(tube);
                Add(center + radial * radius + normal * thickness, normal, part, strength);
            }
        }

        public void Box(Vector3 center, Vector3 half, int count)
        {
            float sideArea = half.y * half.z;
            float deckArea = half.x * half.z;
            float frontArea = half.x * half.y;

            for (int i = 0; i < count; i++)
            {
                float face = Unit() * (sideArea + deckArea + frontArea);
                int axis = face < sideArea ? 0 : face < sideArea + deckArea ? 1 : 2;
                float sign = Unit() < .5f ? -1 : 1;
                var p = new Vector3(Unit() * 2 - 1, Unit() * 2 - 1, Unit() * 2 - 1);
                p[axis] = sign;
                Vector3 sharp = Vector3.Scale(p, half);
                float bevel = Mathf.Min(.068f, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * .42f);
                Vector3 inset = half - bevel * Vector3.one;
                var inner = new Vector3(Mathf.Clamp(sharp.x,-inset.x,inset.x),
                    Mathf.Clamp(sharp.y,-inset.y,inset.y), Mathf.Clamp(sharp.z,-inset.z,inset.z));
                Vector3 normal = (sharp - inner).normalized;
                float seam = Mathf.SmoothStep(.73f, .94f, Mathf.Clamp01(Mathf.Abs(sharp.y + half.y * .72f) / .049f));
                Add(center + inner + normal * bevel, normal, 0, seam);
            }
        }

        public void Line(Vector3 start, Vector3 end, int count, float strength) =>
            Tube(t => Vector3.Lerp(start, end, t), t => .012f, count, 0, strength);

        private void Triangle(Vector3 a, Vector3 b, Vector3 c, int count, int part, float strength)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            if (normal.z < 0) normal = -normal;
            for (int i = 0; i < count; i++)
            {
                float r = Mathf.Sqrt(Unit());
                Add(Vector3.Lerp(a, Vector3.Lerp(b, c, Unit()), r), normal, part, strength);
            }
        }

        public void Ear(Vector3 left, Vector3 tip, Vector3 right, int part)
        {
            Vector3 center = (left + tip + right) / 3;
            Vector3 inside = Vector3.forward * .018f;
            Triangle(left, tip, right, 930, part, .72f);
            Triangle(center + .62f * (left - center) + inside, center + .62f * (tip - center) + inside,
                center + .62f * (right - center) + inside, 330, part, .36f);
            Tube(t => Vector3.Lerp(left, tip, t), t => .026f, 260, part, .91f);
            Tube(t => Vector3.Lerp(tip, right, t), t => .025f, 260, part, .91f);
        }

        public void Shuffle()
        {
            for (int i = Points.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (Points[i], Points[j]) = (Points[j], Points[i]);
            }
        }
    }
}
}
