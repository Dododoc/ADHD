// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System;
using UnityEngine;

internal static partial class ThoughtObjectSurfaces
{
    private const int Context = 12;
    private const int Evidence = 13;

    private static void BuildGrill(Surface s)
    {
        Vector3 pan = new(-.85f, -.73f, .02f);
        s.RoundedWall(pan, 2.30f, .97f, .21f, -.33f, -.11f, 3400, 0, .68f);
        s.RoundedEdge(pan + Vector3.forward * .08f, 2.30f, .96f, .21f, 1400, 0, .82f);
        for (int row = 0; row < 15; row++)
        {
            float x = pan.x - 2.06f + row * .295f;
            s.Tube(t => new Vector3(x, pan.y + Mathf.Lerp(-.84f, .84f, t), .03f + .02f * Mathf.Sin(t * Mathf.PI)),
                t => .032f, 310, 0, .59f);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            float sign = side;
            s.Tube(t => new Vector3(pan.x + sign * (2.26f + .37f * Mathf.Sin(Mathf.PI * t)),
                pan.y + Mathf.Lerp(-.39f, .39f, t), -.05f), t => .044f, 480, 0, .70f);
        }

        for (int slice = 0; slice < 2; slice++)
        {
            Vector3 center = new(-1.83f + 1.62f * slice, -.24f + .29f * slice, .43f);
            float variation = slice * 1.87f;
            int part = slice + 1;
            Vector3 Steak(float u, float v)
            {
                float a = 2f * Mathf.PI * u;
                float radius = .89f + .115f * Mathf.Sin(3 * a + variation) + .07f * Mathf.Sin(5 * a - .64f);
                float r = Mathf.Sqrt(v) * radius;
                return center + new Vector3(.94f * r * Mathf.Cos(a) + .13f * r * Mathf.Sin(a),
                    .62f * r * Mathf.Sin(a), .09f * (1 - v) + .029f * Mathf.Sin(6 * a + 5 * v));
            }
            s.Patch(Steak, 7600, part, .65f, true, tone: (u,v) =>
            {
                Vector3 p = Steak(u,v) - center;
                float sear = Mathf.Abs(Mathf.Sin(27.9f*p.y - 4.2f*p.x + .31f*Mathf.Sin(9*p.x)));
                float grain = Mathf.Sin(54*p.x + 31*p.y + 1.9f*Mathf.Sin(14*p.y));
                float crust = Mathf.SmoothStep(.02f,.97f,Mathf.InverseLerp(.18f,.54f,sear));
                return (.76f+.24f*grain)*(.29f+.71f*crust);
            });
            for (int fat = 0; fat < 23; fat++)
            {
                float offset = Mathf.Repeat(fat * .618034f, 1f);
                float reach = .20f + .70f * Mathf.Repeat(fat * .414214f, 1f);
                s.Tube(t => Steak(offset + t * .051f, reach + .10f * Mathf.Sin(3.1f * t))
                    + Vector3.forward * .017f, t => .004f + .007f * Mathf.Sin(Mathf.PI * t),
                    84, part, .62f);
            }
            s.Tube(t => Steak(t, 1f), t => .043f + .009f * Mathf.Sin(17f * t), 1300, part, .94f);
            s.Patch((u,v) => Steak(u,1f) - Vector3.forward*(.115f*v),
                1600,part,.47f,true,tone:(u,v) => .72f+.28f*Mathf.Sin(u*81f+v*6f));
        }
        for (int ribbon = 0; ribbon < 5; ribbon++)
        {
            float lane = ribbon - 2;
            s.Tube(t => new Vector3(-.75f + .50f * lane + .31f * t * Mathf.Sin(t * 8f + lane),
                -.42f + 3.26f * t, .22f + .26f * lane + .36f * t),
                t => .023f + .12f * t * t, 300, 3, .43f);
        }
    }

    private static void BuildMemo(Surface s)
    {
        for (int sheet = 0; sheet < 3; sheet++)
        {
            float order = sheet;
            int part = sheet + 1;
            Vector3 Paper(float u, float v)
            {
                float x = (u - .5f) * 2.42f;
                float y = (v - .5f) * 3.13f - order*.044f;
                float fold = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.60f, 1.99f, u + v));
                float curl = .092f * Mathf.Sin(v * 4.6f + order * .76f) * u * u;
                return new Vector3(x - .86f + order * .06f, y + .17f,
                    .13f * Mathf.Sin(Mathf.PI * u) * Mathf.Sin(Mathf.PI * v) + fold * .43f + curl - order * .08f);
            }
            s.Patch(Paper, sheet == 0 ? 5850 : 2800, part, sheet == 0 ? .38f : .17f, true,
                tone:(u,v) =>
                {
                    float fibre = Mathf.Sin(u*213f + Mathf.Sin(46f*v+31f*u)) * Mathf.Sin(v*123f);
                    float ruled = Mathf.Pow(.5f+.5f*Mathf.Cos((v-.20f)*74f),24f);
                    return .64f+.16f*fibre+(order == 0 ? .25f*ruled : 0f);
                });
            s.Tube(t => Paper(t, 0), t => .014f, 400, part, .85f);
            s.Tube(t => Paper(t, 1), t => .014f, 400, part, .86f);
            s.Tube(t => Paper(0, t), t => .013f, 390, part, .80f);
            s.Tube(t => Paper(1, t), t => .013f, 390, part, .80f);
            if (sheet != 0) continue;
            for (int crease = 0; crease < 3; crease++)
            {
                float lift = crease * .035f;
                s.Tube(t => Paper(.67f + .29f * t, .961f - .29f * t - lift + .016f * Mathf.Sin(5.8f * t))
                    + Vector3.forward * .011f, t => .004f, 155, part, .52f);
            }
            for (int row = 0; row < 8; row++)
            {
                float v = .20f + row * .085f;
                s.Tube(t => Paper(.12f + t * .76f, v) + Vector3.forward * .018f,
                    t => .0052f, 200, part, row == 6 ? .63f : .35f);
                if (row % 2 == 0)
                    s.RingXY(Paper(.073f, v) + Vector3.forward * .020f, .038f, 100, part, .73f);
            }
            s.Tube(t => Paper(.59f + .40f * t, 1 - .39f * t), t => .013f, 320, part, .86f);
        }
        Vector3 pencil = new(1.45f, -.57f, .57f);
        Vector3 shaft = new(.53f,1.29f,.06f);
        Vector3 side = Vector3.Cross(shaft,Vector3.forward).normalized;
        Vector3 Pencil(float t,float u,float radius)
        {
            float angle = u*2*Mathf.PI;
            float flat = Mathf.Cos(Mathf.Repeat(angle,Mathf.PI/3)-Mathf.PI/6);
            return pencil+shaft*t + (side*Mathf.Cos(angle)+Vector3.forward*Mathf.Sin(angle))*radius/flat;
        }
        s.Patch((u,t) => Pencil(t,u,.053f),2450,4,.75f,true,
            tone:(u,t) => .69f+.31f*Mathf.Sin(u*6.28f)+.17f*Mathf.Sin(u*195f+t*11f));
        s.Patch((u,t) => Pencil(-.30f*t,u,Mathf.Lerp(.053f,.002f,t)),700,4,.68f,true,
            tone:(u,t) => t > .77f ? .23f : .76f+.24f*Mathf.Sin(u*189f));
        s.Patch((u,t) => Pencil(.92f+.08f*t,u,.056f),510,4,.73f,true,
            tone:(u,t) => .68f+.32f*Mathf.Sin(32f*t));
    }

    private static void BuildTag(Surface s)
    {
        for (int tag = 0; tag < 3; tag++)
        {
            float index = tag;
            int part = tag + 1;
            Vector3 Tag(float u, float v)
            {
                float shoulder = Mathf.Lerp(1f, .54f, Mathf.SmoothStep(0, 1, (v - .69f) / .31f));
                return new Vector3(index * 1.20f - .09f + (u - .5f) * 1.58f * shoulder,
                    1.89f * v - 1.26f - index * .22f, .18f - index * .25f + .055f * Mathf.Sin(u * Mathf.PI));
            }
            s.Patch(Tag, 4500, part, .43f, true,
                (u,v) => Mathf.Pow((u-.50f)/.074f,2)+Mathf.Pow((v-.85f)/.043f,2) > 1f,
                (u,v) => .79f+.14f*Mathf.Sin(186f*u+2.8f*Mathf.Sin(74f*v))+.11f*Mathf.Sin(119f*v));
            s.Tube(t => Tag(t, 1), t => .015f, 350, part, .87f);
            s.Tube(t => Tag(t, 0), t => .015f, 350, part, .87f);
            s.Tube(t => Tag(0, t), t => .015f, 360, part, .87f);
            s.Tube(t => Tag(1, t), t => .015f, 360, part, .87f);
            s.Patch((u,v) =>
            {
                float angle = u*2f*Mathf.PI;
                float bevel = 1f+.16f*Mathf.Sin(Mathf.PI*v);
                return Tag(.50f+.074f*bevel*Mathf.Cos(angle),.85f+.043f*bevel*Mathf.Sin(angle))
                    + Vector3.forward*Mathf.Lerp(-.020f,.017f,v);
            },650,part,.72f,true);
            for (int bar = 0; bar < 15; bar++)
            {
                float u = .12f + bar * .052f;
                s.Tube(t => Tag(u, .15f + t * .25f) + Vector3.forward * .024f,
                    t => bar % 4 == 0 ? .015f : .007f, 84, part, .88f);
            }
            for (int fold = 0; fold < 3; fold++)
            {
                float offset = fold * .024f;
                s.Tube(t => Tag(.14f + .65f * t,.66f + offset + .022f * Mathf.Sin(4.5f * t))
                    + Vector3.forward * .013f, t => .006f, 142, part, .49f);
            }
            s.Tube(t => Tag(.5f, .89f) + new Vector3((.33f + .14f * index) * Mathf.Sin(4 * t), 1.45f * t,
                .16f * Mathf.Sin(3 * t)), t => .012f + .002f*Mathf.Sin(142f*t), 710, part, .65f);
        }
    }

    private static void BuildPhone(Surface s)
    {
        Vector3 body = new(0, -.12f, 0);
        s.RoundedWall(body, 1.18f, 1.93f, .235f, -.22f, .24f, 9800, 0, .70f);
        s.RoundedEdge(body + Vector3.forward * .255f, 1.14f, 1.89f, .213f, 2400, 0, .90f);
        s.RoundedEdge(body + Vector3.forward * .271f, 1.052f, 1.78f, .187f, 1550, 0, .51f);
        s.RoundedEdge(body - Vector3.forward * .206f, 1.15f, 1.90f, .217f, 1700, 0, .48f);
        s.Patch((u,v) => body + new Vector3((u-.5f)*2.08f, (v-.5f)*3.51f, .265f),
            2950,0,.28f,true,tone:(u,v) =>
            {
                float reflection = Mathf.Exp(-Mathf.Pow((u+v*.65f-.84f)*8.2f,2));
                return .21f+.65f*reflection+.14f*Mathf.Exp(-18f*(1f-u));
            });
        s.RoundedWall(body,1.064f,1.80f,.184f,.235f,.271f,2350,0,.52f);
        s.RoundedWall(body,1.177f,1.925f,.226f,-.047f,-.032f,820,0,.37f);
        s.RoundedEdge(new Vector3(0,-2.043f,.008f),.139f,.028f,.024f,260,0,.52f);
        s.RoundedEdge(new Vector3(0, 1.54f, .28f), .27f, .061f, .052f, 540, 0, .77f);
        s.RingXY(new Vector3(.36f,1.54f,.285f), .050f, 320, 0, .88f);
        s.Line(new Vector3(-.24f,-1.74f,.281f), new Vector3(.24f,-1.74f,.281f), 440, .68f);
        s.Tube(t => new Vector3(1.18f,.37f+.39f*t,.085f), t => .041f, 420, 0, .84f);
        s.Tube(t => new Vector3(-1.18f,.31f+.26f*t,.085f), t => .037f, 375, 0, .82f);
        s.Tube(t => new Vector3(-1.18f,.72f+.23f*t,.085f), t => .034f, 330, 0, .81f);
        for (int i = -3; i <= 3; i++)
            s.RingXY(new Vector3(i * .105f, -1.99f, .06f), .020f, 70, 0, .62f);
        s.RoundedEdge(new Vector3(0,.72f,.28f), .90f, .34f, .11f, 950, 1, .83f);
        for (int line = 0; line < 3; line++)
        {
            float y = .58f + line * .14f;
            s.Tube(t => new Vector3(-.45f + t * (.92f + .12f * line), y, .285f),
                t => .010f, 220, 1, .68f);
        }
    }

    private static void BuildTent(Surface s)
    {
        const float bottom = -1.59f;
        Vector3 Cloth(float u, float v, float side)
        {
            float z = Mathf.Lerp(1.19f,-1.49f,v);
            float ridge = 1.89f - .32f * v;
            float edge = 2.28f - .46f * v;
            float drape = Mathf.Sin(u * Mathf.PI);
            float pleat = Mathf.Sin(v * 34f + 5f * u + 1.7f * Mathf.Sin(8f * v - 3f * u));
            float tension = drape * (.115f + .058f * Mathf.Sin(v * 15 + u * 8)
                + .063f * pleat * (.28f + .72f * u));
            return new Vector3(.65f + side * (edge * u + tension),
                Mathf.Lerp(ridge, bottom, u) - .17f * Mathf.Sin(Mathf.PI * u) + .077f * Mathf.Sin(v * 11) * u,
                z);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            int panel = side;
            int part = side == 1 ? 1 : 2;
            for (int stitch = 0; stitch < 34; stitch++)
            {
                float start = .04f + .026f * stitch;
                s.Tube(t => Cloth(.985f, start + .013f * t, panel) + Vector3.up * .024f,
                    t => .0045f, 43, part, .59f);
            }
            s.Tube(t => Cloth(.88f + .10f * t,.08f + .80f * t,panel) + Vector3.up * .021f,
                t => Mathf.Lerp(.010f,.004f,t), 310, part, .40f);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            float sign = side;
            int part = side == 1 ? 1 : 2;
            s.Patch((u,v) => Cloth(u,v,sign), 11000,part,side == 1 ? .65f : .79f,true,
                tone:(u,v) => .77f+.14f*Mathf.Sin(132f*u+3.6f*v)*Mathf.Sin(178f*v)+.12f*Mathf.Sin(v*62f+u*17f));
            s.Tube(t => Cloth(t,0,sign), t => .022f, 950, part, 1f);
            s.Tube(t => Cloth(1,t,sign), t => .026f, 670, part, .70f);
            for (int seam = 1; seam <= 3; seam++)
            {
                float v = seam * .22f;
                s.Tube(t => Cloth(t,v,sign) + Vector3.forward * .009f, t => .009f, 360, part, .46f);
            }
            Vector3 Door(float u, float height)
            {
                float edge = height * 2.27f;
                float open = 1.11f * Mathf.Pow(height, .88f);
                return new Vector3(.65f + sign * Mathf.Lerp(open,edge,u), Mathf.Lerp(1.88f,bottom,height),
                    1.21f + .13f * Mathf.Sin(Mathf.PI * u) * height);
            }
            s.Patch(Door, 3850, 3, .66f, true);
            s.Tube(t => Door(0,t), t => .019f, 800, 3, 1f);
            s.Tube(t => Door(.092f,t) + Vector3.forward * .013f, t => .010f, 375, 3, .43f);
            for (int tooth = 0; tooth < 31; tooth++)
            {
                float v = .16f + .025f*tooth;
                s.Tube(t => Door(.027f+.041f*t,v+.0045f*t)+Vector3.forward*.019f,
                    t => .0045f,31,3,.68f);
            }
            s.RingXY(Door(.072f,.68f)+Vector3.forward*.034f,.041f,145,3,.81f);
            Vector3 tie = Cloth(.62f,.09f,sign);
            var peg = new Vector3(.65f + sign * 4.63f,-1.96f,1.75f);
            s.Tube(t => Vector3.Lerp(tie,peg,t) - Vector3.up * (.06f*Mathf.Sin(t*Mathf.PI)),
                t => .010f, 830, 4, .75f);
            s.Tube(t => peg + new Vector3(-sign*.12f*t,.29f*t,.036f*t), t => .026f, 290, 4, .81f);
        }
        s.Tube(t => Cloth(0,t,1), t => .032f, 900, 1, .95f);
        s.Patch((u,v) => new Vector3(.65f + (u-.5f)*(1.98f-.56f*v), bottom + .08f * v, 1.18f - 2.63f*v),
            2600, 0, .43f, true);
        s.Patch((u,v) => new Vector3(.65f + (u-.5f)*2.11f*(1-v), Mathf.Lerp(bottom,.69f,v), -.96f),
            1850, 0, .29f, true);
    }

    private static void BuildSceneDetails(Surface s, int word)
    {
        float heroX = word == 3 || word == 7 ? 1.9f : -1.35f;
        if (word == 0) heroX = -.9f;
        Vector3 center = new(heroX, -2.52f, .53f);
        s.Patch((u,v) =>
        {
            float a = u * Mathf.PI * 2;
            float r = Mathf.Sqrt(v);
            return center + new Vector3(5.85f * r * Mathf.Cos(a),
                .24f * r * Mathf.Sin(a), 2.25f * r * Mathf.Sin(a));
        }, 2700, Context, .32f, true);

        if (word == 5)
        {
            Vector3 card = new(3.23f,.58f,.68f);
            s.RoundedEdge(card, 2.68f, .72f, .17f, 2150, Evidence, .76f);
            s.RoundedWall(card, 2.68f, .72f, .17f, -.14f, 0, 720, Evidence, .35f);
            s.RingXY(card + new Vector3(-2.33f,.33f,.015f), .101f, 215, Evidence, .95f);
            for (int line = 0; line < 3; line++)
            {
                float y = .34f - .15f * line;
                s.Tube(t => card + new Vector3(1.68f + (.37f - .07f*line) * t, y, .025f),
                    t => .010f, 135, Evidence, .59f);
            }
            return;
        }
        if (word == 7)
        {
            Vector3 fire = new(-3.74f,-1.48f,.67f);
            s.Tube(t => fire + new Vector3(-.60f + t*1.26f,-.17f+.12f*t,.14f), t => .082f, 780, Context, .60f);
            s.Tube(t => fire + new Vector3(.62f - t*1.25f,-.04f-.16f*t,.28f), t => .080f, 780, Context, .64f);
            for (int i=0; i<7; i++)
            {
                float lane = i - 3;
                s.Tube(t => fire + new Vector3(.19f * lane * (1-t) + .14f * Mathf.Sin(6*t+lane),
                    t * (1.53f + .11f * lane), .05f*lane + .12f*Mathf.Cos(t*7+lane)),
                    t => Mathf.Lerp(.052f,.011f,t), 248, Evidence, .72f);
            }
            return;
        }
        for (int line = 0; line < 3; line++)
        {
            float offset = line * .32f;
            s.Tube(t => new Vector3(0.36f + 4.95f*t, -.77f - offset + .17f*Mathf.Sin(4.3f*t+offset),
                -.55f - offset), t => .010f, 210, Evidence, .36f);
        }
    }

    private sealed partial class Surface
    {
        public void Patch(Func<float,float,Vector3> map, int count, int part, float strength,
            bool front, Func<float,float,bool> contains = null, Func<float,float,float> tone = null)
        {
            const float delta = .0025f;
            for (int i = 0; i < count; i++)
            {
                float u = .004f + Unit() * .99f, v = .004f + Unit() * .99f;
                if (contains != null && !contains(u,v)) continue;
                Vector3 p = map(u,v);
                Vector3 normal = Vector3.Cross(map(u+delta,v)-p, map(u,v+delta)-p).normalized;
                if (front && normal.z < 0) normal = -normal;
                Add(p, normal, part, strength*(tone?.Invoke(u,v) ?? 1f));
            }
        }

        private static Vector2 RoundedContour(float t, float hx, float hy, float corner)
        {
            float angle = t * Mathf.PI * 2;
            Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 outer = direction / Mathf.Max(Mathf.Abs(direction.x) / hx, Mathf.Abs(direction.y) / hy);
            Vector2 inner = new(Mathf.Clamp(outer.x, -hx+corner, hx-corner), Mathf.Clamp(outer.y, -hy+corner, hy-corner));
            return inner + (outer - inner).normalized * corner;
        }

        public void RoundedWall(Vector3 center, float hx, float hy, float corner, float back,
            float front, int count, int part, float light)
        {
            for (int i = 0; i < count; i++)
            {
                float t = Unit(), v = Unit();
                Vector2 edge = RoundedContour(t, hx, hy, corner);
                Vector2 tangent = RoundedContour(t + .0009f, hx, hy, corner) - edge;
                Vector2 outward = new Vector2(tangent.y, -tangent.x).normalized;
                float normalZ = Mathf.SmoothStep(0, 1, (Mathf.Abs(v-.5f)-.36f)*7f) * (v > .5f ? 1 : -1);
                float bevel = Mathf.Abs(normalZ) * .035f;
                Vector3 p = center + new Vector3(edge.x-outward.x*bevel, edge.y-outward.y*bevel, Mathf.Lerp(back,front,v));
                Add(p, new Vector3(outward.x,outward.y,normalZ).normalized, part, light);
            }
        }

        public void RoundedEdge(Vector3 center, float hx, float hy, float corner, int count, int part, float light)
        {
            Tube(t => center + (Vector3)RoundedContour(t,hx,hy,corner), t => .013f, count, part, light);
        }

        public void RingXY(Vector3 center, float size, int count, int part, float light)
        {
            Tube(t => center + new Vector3(size * Mathf.Cos(t*2*Mathf.PI),size * Mathf.Sin(t*2*Mathf.PI),0),
                t => .009f, count, part, light);
        }
    }
}
}
