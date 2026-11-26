using System.Collections.Generic;
using UnityEngine;

internal sealed class CampPointForms
{
    internal readonly struct Point
    {
        internal readonly Vector3 Position;
        internal readonly float Light, Motion;

        internal Point(Vector3 position, float light, float motion)
        {
            Position = position;
            Light = light;
            Motion = motion;
        }
    }

    private readonly System.Random random;
    private readonly List<Point> points = new(54000);
    private const float Turn = Mathf.PI * 2;

    private CampPointForms(int seed) => random = new System.Random(seed);
    private float Unit() => (float)random.NextDouble();

    internal static List<Point> Build(CampThoughts.Image image, int seed)
    {
        var form = new CampPointForms(113 + seed);
        for (int pass = 0; pass < 3; pass++)
            form.Sample(image);
        return form.points;
    }

    private void Sample(CampThoughts.Image image)
    {
        switch (image)
        {
            case CampThoughts.Image.Fire: Fire(); break;
            case CampThoughts.Image.Family:
                Person(new(-1.35f,-.53f,-.50f),1.03f,.84f,false,-.26f);
                Person(new(-.20f,-.75f,.43f),1.18f,.98f,true,.14f);
                Person(new(1.15f,-.85f,.15f),.73f,.84f,true,-.66f);
                break;
            case CampThoughts.Image.Sky: Sky(); break;
            case CampThoughts.Image.Phone: Phone(); break;
            case CampThoughts.Image.Music: Music(); break;
            case CampThoughts.Image.Table: Table(); break;
            case CampThoughts.Image.Smoke: Smoke(); break;
            case CampThoughts.Image.Solitude:
                Person(new(-.55f,-.79f,0),1.72f,.97f,true,-.28f);
                break;
        }
    }

    private void Add(Vector3 p, Vector3 normal, float light = 1, float motion = 0)
    {
        float key = Mathf.Max(0,Vector3.Dot(normal,new Vector3(-.34f,.66f,.67f)));
        float facing = Mathf.Max(0,normal.z);
        float edge = Mathf.Clamp01(1f - Mathf.Abs(normal.z));
        float rim = edge * edge * Mathf.Clamp01(.48f + .44f * normal.x + .36f * normal.y);
        float shade = (.095f + .61f * key + .23f * facing + .41f * rim) * (.85f + .15f * Unit());
        points.Add(new Point(p,light * shade,motion));
    }

    private void Fire()
    {
        for (int log = 0; log < 4; log++)
        {
            float angle = .54f + log * 1.05f;
            var axis = new Vector3(Mathf.Cos(angle), .065f * (log - 1), Mathf.Sin(angle));
            Vector3 center = new(.13f * (log - 1), -1.37f + log * .085f, .10f * (log % 2));
            var cross = Vector3.Cross(axis, Vector3.up).normalized;
            float length = 1.07f + .098f * log;
            for (int i = 0; i < 720; i++)
            {
                float t = Unit(), turn = Unit() * Turn;
                Vector3 n = Mathf.Cos(turn) * Vector3.up + Mathf.Sin(turn) * cross;
                float ridge = Mathf.Sin(turn*13f+2.8f*t+1.2f*Mathf.Sin(t*8f+turn));
                float split = Mathf.Sin(turn*28f+t*7.0f+.4f*Mathf.Sin(t*24f));
                float bark = .93f + .11f*ridge + .046f*split;
                float fissure = Mathf.SmoothStep(.25f,.90f,Mathf.Abs(ridge));
                float grain = .27f+.51f*fissure+.14f*split;
                Add(center + axis * ((t * 2 - 1) * length) + n * (.17f * bark),
                    n, grain * (1 - .22f * Mathf.Sin(t * Mathf.PI)));
            }
            for (int end = -1; end <= 1; end += 2)
            for (int i = 0; i < 270; i++)
            {
                float turn = Unit() * Turn, radius = Mathf.Sqrt(Unit()) * .169f;
                float wood = Mathf.Pow(.5f+.5f*Mathf.Cos(radius*195f+1.3f*Mathf.Sin(turn*3)+.42f*Mathf.Sin(turn*7f)),3);
                float split = Mathf.SmoothStep(.07f,.46f,Mathf.Abs(Mathf.Sin(turn*2.5f+.26f*log)));
                float ring = (.37f+.55f*wood)*Mathf.Lerp(.38f,1f,split);
                Vector3 n = Mathf.Cos(turn) * Vector3.up + Mathf.Sin(turn) * cross;
                Add(center + axis * (end * length) + n * radius, axis * end, ring);
            }
        }
        for (int tongue = 0; tongue < 5; tongue++)
        for (int dot = 0; dot < 2150; dot++)
        {
            float height = Mathf.Pow(Unit(), 1.38f);
            float angle = Unit() * Turn;
            float reach = Mathf.Pow(1 - height, .72f);
            float fold = angle * 2f + height * 8.5f + tongue;
            float crest = .5f + .5f * Mathf.Cos(fold);
            float skin = (.36f + .11f * Mathf.Sin(fold) + .056f * Mathf.Sin(2f * fold - height * 6)
                + .055f * (Unit() - .5f)) * reach;
            float root = (tongue - 2f) * .31f;
            float extent = tongue == 2 ? 2.9f : 1.35f + .54f * Mathf.Sin(tongue * 1.03f);
            float lean = root * (.80f + .54f * height) + .39f * height * Mathf.Sin(height * 7f + tongue);
            var n = new Vector3(Mathf.Cos(angle), .25f, Mathf.Sin(angle));
            var point = new Vector3(lean + n.x * skin, -1.19f + extent * height,
                n.z * skin * .84f + .16f * Mathf.Sin(tongue * 3 + 5 * height));
            float grazing = 1f - Mathf.Abs(n.z);
            float edge = grazing * grazing;
            float light = (.22f + .67f * crest * crest + .82f * edge) * (.86f + .14f * Unit());
            points.Add(new Point(point, light, .18f + .77f * height));
        }
        for (int i = 0; i < 760; i++)
        {
            float height = Unit();
            var ember = new Vector3((Unit() - .5f) * (1.20f + height),
                -.72f + 2.72f * height, (Unit() - .5f) * (1.1f + height));
            Add(ember, Vector3.forward, .54f + .33f * Unit(), 1.15f + .8f * Unit());
        }
    }

    private void Sky()
    {
        for (int i = 0; i < 16200; i++)
        {
            float height = 2f*Unit()-1f, longitude = Unit()*Turn;
            float latitude = Mathf.Asin(height);
            float rim = Mathf.Sqrt(1f-height*height);
            var normal = new Vector3(rim*Mathf.Cos(longitude),height,rim*Mathf.Sin(longitude));
            float flow = .31f*Mathf.Sin(longitude*3f + latitude*8f) +
                .19f*Mathf.Sin(longitude*9f-latitude*4.0f)+.13f*Mathf.Sin(longitude*21f+latitude*17f);
            float cloudBend = latitude-.31f*Mathf.Sin(2f*longitude)+.10f*Mathf.Sin(5f*longitude);
            float stream = Mathf.Exp(-10f*Mathf.Abs(cloudBend+.12f*flow));
            float detail = Mathf.Clamp01(.38f+.29f*flow+.45f*stream);
            if (Unit() < .32f*(1f-detail)) continue;
            float radius = 1.374f+.019f*Unit()+.029f*stream*flow;
            Add(normal*radius,normal,.28f+.93f*detail);
        }
        for (int i = 0; i < 1470; i++)
        {
            float angle = Unit() * Turn;
            float lane = Unit();
            float gap = Mathf.Repeat(lane*3.8f,1f);
            if (gap > .90f) continue;
            float radius = 1.61f + .33f*lane;
            float height = (Unit()-.5f)*(.028f+.026f*lane) + .30f*Mathf.Sin(angle);
            var p = new Vector3(radius*Mathf.Cos(angle),height,radius*Mathf.Sin(angle));
            Add(p,Vector3.forward,.53f,.25f);
        }
    }

    private void Smoke()
    {
        for (int wisp = 0; wisp < 4; wisp++)
        for (int i = 0; i < 4250; i++)
        {
            float height = Mathf.Pow(Unit(), .78f);
            float turn = height * 8.3f + wisp * .85f;
            float angle = Unit() * Turn;
            float turbulence = Mathf.Sin(angle * 3 + turn) + .53f * Mathf.Sin(height * 32 - angle * 4);
            float spread = .09f + .65f * Mathf.Pow(height, 1.24f);
            float curl = spread * (.26f + .60f * Mathf.Sqrt(Unit()) + .15f * turbulence);
            var n = new Vector3(Mathf.Cos(angle), .42f, Mathf.Sin(angle));
            float side = (wisp - 1.5f) * (.075f + .18f * height);
            var p = new Vector3(side + .61f * height * Mathf.Sin(turn) + n.x * curl + .28f * height * height,
                -1.65f + (2.59f + wisp * .18f) * height + .20f * height * Mathf.Cos(angle + turn),
                .39f * height * Mathf.Cos(turn) + n.z * curl);
            float fold = Mathf.Sin(1.7f*turn-2*angle+.39f*Mathf.Sin(17f*height));
            float veil = Mathf.SmoothStep(.23f,1f,Mathf.Abs(fold));
            float density = (.36f+.43f*veil+.15f*turbulence)*(1-.73f*height*height);
            Add(p,n,Mathf.Max(.06f,density),.26f+.74f*height);
        }
    }

    private void Phone()
    {
        for (int i = 0; i < 4800; i++)
        {
            Vector2 edge = RoundedEdge(.77f, 1.42f, .196f, out Vector2 normal);
            float z = Mathf.Lerp(-.14f,.14f,Unit());
            var n = new Vector3(normal.x, normal.y, 0);
            float bevel = .026f * Mathf.SmoothStep(0,1,(Mathf.Abs(z) - .095f) / .045f);
            Add(new Vector3(edge.x, edge.y, z) - n * bevel,n,.66f + .33f * Unit());
            Add(new Vector3(edge.x * .966f, edge.y * .977f, .142f),Vector3.forward,.72f + .24f * Unit());
        }
        for (int i = 0; i < 4300; i++)
        {
            float x = (Unit() - .5f) * 1.40f, y = (Unit() - .5f) * 2.62f;
            float reflection = Mathf.Exp(-Mathf.Pow((x + y * .38f + .19f) * 4.8f, 2));
            Add(new Vector3(x,y,.145f),Vector3.forward,.15f + reflection * .42f);
        }
        for (int i = 0; i < 460; i++)
        {
            float angle = Unit() * Turn;
            float radius = .038f + .025f * Unit();
            Add(new Vector3(.43f + radius * Mathf.Cos(angle),1.24f + radius * Mathf.Sin(angle),.153f),
                Vector3.forward,.91f);
            Add(new Vector3((Unit() - .5f) * .32f,1.243f + (Unit() - .5f) * .024f,.153f),
                Vector3.forward,.77f);
        }
        Beam(new Vector3(.772f,.39f,.003f), new Vector3(.772f,.64f,.003f),.024f,490,.90f,0);
        Beam(new Vector3(-.772f,.48f,.003f), new Vector3(-.772f,.68f,.003f),.025f,410,.84f,0);
        for (int hole = -5; hole <= 5; hole++)
        {
            if (Mathf.Abs(hole)<2) continue;
            float x = hole*.088f;
            Oval(new Vector3(x,-1.407f,.017f),new Vector3(.015f,.012f,.029f),Quaternion.identity,44,.61f);
        }
        Beam(new Vector3(-.08f,-1.418f,.008f),new Vector3(.08f,-1.418f,.008f),.011f,250,.62f,0);
        for (int card = 0; card < 3; card++)
        for (int i = 0; i < 770; i++)
        {
            float x = (Unit() - .5f) * 1.08f;
            float y = .71f - card * .39f + (Unit() - .5f) * .22f;
            float dy = y-(.71f-card*.39f);
            float icon = Vector2.Distance(new Vector2(x,dy),new Vector2(-.40f,0));
            bool iconEdge = Mathf.Abs(icon-.065f)<.014f;
            bool label = x>-.27f && x<.25f && (Mathf.Abs(dy-.028f)<.011f ||
                (x<.12f && Mathf.Abs(dy+.027f)<.008f));
            float edge = Mathf.Min(.54f-Mathf.Abs(x),.11f-Mathf.Abs(dy));
            float brightness = iconEdge || label ? .70f : edge<.013f ? .42f : .17f+.12f*Unit();
            Add(new Vector3(x,y,.155f+card*.006f),Vector3.forward,brightness,.25f+.22f*card);
        }
    }

    private Vector2 RoundedEdge(float width, float height, float corner, out Vector2 normal)
    {
        bool horizontal = Unit() < .38f;
        float xSign = Unit() < .5f ? -1 : 1, ySign = Unit() < .5f ? -1 : 1;
        if (Unit() < .24f)
        {
            float turn = Unit() * Mathf.PI * .5f;
            normal = new Vector2(xSign * Mathf.Cos(turn), ySign * Mathf.Sin(turn));
            return new Vector2(xSign * (width - corner), ySign * (height - corner)) + normal * corner;
        }
        normal = horizontal ? new Vector2(0,ySign) : new Vector2(xSign,0);
        float along = 2 * Unit() - 1;
        return horizontal ? new Vector2(along * (width - corner),ySign * height) :
            new Vector2(xSign * width,along * (height - corner));
    }

    private void Music()
    {
        for (int i = 0; i < 8500; i++)
        {
            float x = (Unit() - .5f) * 4.38f;
            float lane = (Unit() - .5f) * 2f;
            float swell = Mathf.Exp(-x*x*.58f);
            float y = .46f * Mathf.Sin(x*3.8f) * swell + lane * (.11f + .39f * swell);
            float z = .36f * Mathf.Sin(2.6f*x + lane*2.5f) + (Unit()-.5f)*.16f;
            Add(new Vector3(x,y,z-.22f),Vector3.forward,.25f + .44f * (1 - lane*lane),.38f + .62f*swell);
        }
        for (int i = 0; i < 3100; i++)
        {
            Vector2 edge = RoundedEdge(.62f, .97f, .19f, out Vector2 normal);
            Add(new Vector3(edge.x,edge.y,Mathf.Lerp(-.23f,.38f,Unit())),
                new Vector3(normal.x,normal.y,.18f),.48f + .40f * Unit());
        }
        for (int i = 0; i < 3500; i++)
        {
            float angle = Unit() * Turn;
            bool bass = i < 2600;
            float radius = (bass ? .45f : .19f) * Mathf.Sqrt(Unit());
            var radial = new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
            float contour = .46f + .49f * Mathf.Pow(.5f + .5f * Mathf.Sin(radius * (bass ? 51 : 94)), 3);
            var p = new Vector3(0,bass ? -.26f : .49f,.28f + radius * .31f) + radial * radius;
            float cone = 1f-Mathf.Clamp01(radius/(bass ? .45f : .19f));
            float cap = Mathf.Exp(-radius*radius*(bass ? 125f : 540f));
            p.z += (cone*.11f+cap*.086f);
            var normal = new Vector3(-.45f*radial.x,-.45f*radial.y,1f).normalized;
            Add(p,normal,.74f*contour+.20f*cap,.085f);
        }
        for (int ring = 0; ring < 3; ring++)
        for (int i = 0; i < 550; i++)
        {
            float a = Unit() * Turn;
            float radius = 1.06f + ring * .36f + .032f * Unit();
            var p = new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius*.62f,-.12f - ring * .14f);
            Add(p,Vector3.forward,.35f + .05f * ring,.28f);
        }
    }

    private void Table()
    {
        for (int i = 0; i < 5700; i++)
        {
            float x = (Unit() - .5f) * 3.74f;
            int strip = random.Next(7);
            float z = -.87f + strip * .29f + Unit() * .257f;
            float knots = Mathf.Exp(-6f*Mathf.Abs(x+.77f))*Mathf.Sin(z*84f+4.1f*strip);
            float grain = .50f + .48f*Mathf.Pow(.5f+.5f*Mathf.Sin(z*135f+2.1f*Mathf.Sin(x*3+z*6)+3f*knots),4f);
            Add(new Vector3(x,.36f + .011f * Mathf.Sin(x*9+z*16),z),Vector3.up,grain);
        }
        for (int end = -1; end <= 1; end += 2)
        for (int side = -1; side <= 1; side += 2)
        {
            float x = end * 1.55f, z = side * .65f;
            var edge = new Vector3(x,.31f,z);
            var foot = new Vector3(x + end * .14f,-1.20f,z + side * .12f);
            Beam(edge,foot,.044f,560,.83f,0);
            Beam(Vector3.Lerp(foot,edge,.01f),Vector3.Lerp(foot,edge,.17f),.061f,210,.87f,0);
            Beam(edge,new Vector3(x - end * .58f,-.32f,z),.032f,320,.64f,0);
            if (end < 0)
                Beam(new Vector3(-1.81f,.287f,z),new Vector3(1.81f,.287f,z),.052f,610,.77f,0);
        }
        for (int i = 0; i < 2200; i++)
        {
            float a = Unit()*Turn, height = Unit()*.48f;
            var n = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            float rim = .134f + .08f * height;
            Add(new Vector3(-.80f,.37f + height,.12f)+n*rim,n,
                height > .43f ? .98f : .69f);
            float plateRadius = .37f * Mathf.Sqrt(Unit());
            float plateLip = .071f * Mathf.SmoothStep(0,1,(plateRadius-.23f)/.13f);
            Add(new Vector3(.57f + n.x * plateRadius,.37f + plateLip,.19f + n.z * plateRadius),
                Vector3.up,plateRadius > .32f ? .94f : .63f);
        }
        for (int i = 0; i < 820; i++)
        {
            float turn = Unit()*Turn, across = Unit();
            var normal = new Vector3(Mathf.Cos(turn),0,Mathf.Sin(turn));
            float rim = .172f - .088f*across;
            float y = .852f-.28f*Mathf.Pow(across,1.28f);
            Add(new Vector3(-.80f,y,.12f)+normal*rim,across < .13f ? Vector3.up : -normal,
                Mathf.Lerp(.84f,.21f,across));
        }
        for (int i = 0; i < 750; i++)
        {
            float a = (.15f + .70f * Unit()) * Turn;
            float turn = Unit() * Turn;
            Vector3 radial = new(Mathf.Sin(a),Mathf.Cos(a),0);
            var n = radial * Mathf.Cos(turn) + Vector3.forward * Mathf.Sin(turn);
            Add(new Vector3(-.965f,.62f,.12f)+radial*.111f+n*.026f,n,.90f);
        }
        Beam(new Vector3(.12f,.38f,-.45f),new Vector3(1.10f,.44f,-.40f),.031f,450,.69f,0);
        Beam(new Vector3(.19f,.39f,-.54f),new Vector3(1.18f,.44f,-.48f),.028f,440,.72f,0);
    }

    private void Person(Vector3 position, float scale, float light, bool hunched, float yaw)
    {
        Quaternion facing = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0);
        Vector3 At(Vector3 p) => position + facing * (p * scale);
        float shoulder = hunched ? .64f : .85f;
        float lean = hunched ? .34f : .07f;
        for (int i = 0; i < 3420; i++)
        {
            float rise = Unit(), angle = Unit() * Turn;
            float waist = .89f - .20f * Mathf.Exp(-Mathf.Pow((rise - .36f) * 5, 2));
            float taper = Mathf.Lerp(.92f,1.10f,Mathf.Sin(rise * Mathf.PI)) *
                Mathf.Lerp(1,.49f,Mathf.SmoothStep(0,1,(rise-.83f)/.17f));
            var n = new Vector3(Mathf.Cos(angle),.12f,Mathf.Sin(angle));
            float fold = .018f * Mathf.Sin(angle * 9 + rise * 33) * Mathf.Sin(rise * Mathf.PI);
            var torso = new Vector3((.33f * waist * taper + fold) * n.x + lean * rise * rise,
                shoulder * rise,(.234f * taper + fold) * n.z + .038f * rise);
            bool seam = Mathf.Abs(n.x) < .083f && n.z > .8f;
            float thread = rise < .075f || seam ? 1.04f : .78f + .13f * Mathf.Sin(angle * 15 + rise * 25);
            Add(At(torso),facing * n,light * thread,.22f);
        }

        var head = new Vector3(lean + .045f,shoulder + .273f,.067f);
        Beam(At(head - Vector3.up * .26f),At(head - Vector3.up * .13f),.109f * scale,380,light*.83f,0);
        for (int i = 0; i < 2250; i++)
        {
            float y = 2 * Unit() - 1, a = Unit() * Turn, radial = Mathf.Sqrt(Mathf.Max(0,1-y*y));
            var n = new Vector3(radial * Mathf.Cos(a), y, radial * Mathf.Sin(a));
            float jaw = Mathf.Lerp(.78f,1.05f,Mathf.SmoothStep(0,1,(y + .84f) / .8f));
            float cheek = Mathf.Exp(-Mathf.Pow((y + .10f) * 5f,2));
            float nose = Mathf.Exp(-n.x * n.x * 64 - (y + .03f) * (y + .03f) * 36) * Mathf.Max(0,n.z);
            var shape = new Vector3(n.x * (.190f * jaw + .025f * cheek),
                n.y * .235f, n.z * (.171f + .049f * nose));
            float front = Mathf.Max(0,n.z);
            float eye = Mathf.Exp(-Mathf.Pow((Mathf.Abs(n.x)-.36f)*8.4f,2)
                -Mathf.Pow((y-.125f)*12.3f,2))*front;
            float lip = Mathf.Exp(-Mathf.Pow(y*18f+6.4f,2)-n.x*n.x*13f)*front;
            float cheekbone = Mathf.Exp(-Mathf.Pow(y*5f+1.15f,2)-Mathf.Pow((Mathf.Abs(n.x)-.64f)*6f,2))*front;
            shape.z += -.028f*eye + .013f*cheekbone + .009f*lip;
            float hairline = y+.12f*Mathf.Sin(a*2+.4f)+.035f*Mathf.Sin(a*13f);
            float cap = Mathf.InverseLerp(.37f,.52f,hairline+.27f*Mathf.Max(0,-n.z));
            float hair = .47f+.22f*Mathf.Sin(a*29f+y*37f);
            shape += n*(cap*(.011f+.006f*Mathf.Sin(a*31f+y*21f)));
            float tone = Mathf.Lerp(.83f+.21f*cheekbone,hair,cap)*(1f-.66f*eye-.45f*lip);
            Add(At(head+shape),facing*n,light*tone,.16f);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            var ear = head + new Vector3(side * .190f,-.015f,-.015f);
            Oval(At(ear),new Vector3(.037f,.068f,.035f)*scale,facing,140,light*.84f);
            var collar = new Vector3(lean + side * .225f,shoulder * .83f,.035f);
            var elbow = hunched ? new Vector3(lean + side*.26f,.26f,.30f) :
                new Vector3(lean + side*.33f,.36f,.09f);
            var hand = hunched ? new Vector3(lean + side*.16f,.19f,.59f) :
                new Vector3(lean + side*.30f,.12f,.17f);
            ClothingLimb(At(collar),At(elbow),At(hand),.109f*scale,.058f*scale,1200,light,.15f);
            Vector3 palm = hand + (hand-elbow).normalized*.028f;
            Oval(At(palm),new Vector3(.068f,.090f,.058f)*scale,facing,225,light*.84f);
            Oval(At(palm-new Vector3(side*.040f,.016f,-.026f)),new Vector3(.033f,.049f,.039f)*scale,
                facing,100,light*.75f);

            var hip = new Vector3(side*.14f,.05f,.010f);
            var knee = hunched ? new Vector3(side*.20f,.063f,.52f) :
                new Vector3(side*.17f,-.34f,side*.028f);
            var heel = hunched ? new Vector3(side*.21f,-.36f,.67f) :
                new Vector3(side*.204f,-.74f,side*.025f);
            ClothingLimb(At(hip),At(knee),At(heel),.135f*scale,.078f*scale,1550,light*.86f,.06f);
            Oval(At(heel + new Vector3(.01f,-.021f,.091f)),new Vector3(.096f,.073f,.166f)*scale,
                facing,310,light*.89f);
        }
    }

    private void ClothingLimb(Vector3 start,Vector3 knee,Vector3 end,float upper,float cuff,int count,float light,float motion)
    {
        Vector3 bend = 2f*knee-.5f*(start+end);
        Vector3 Middle(float t) => Vector3.Lerp(Vector3.Lerp(start,bend,t),Vector3.Lerp(bend,end,t),t);
        for (int i = 0; i < count; i++)
        {
            float t = Unit(), turn = Unit()*Turn;
            Vector3 center = Middle(t);
            Vector3 axis = (Vector3.Lerp(bend,end,t)-Vector3.Lerp(start,bend,t)).normalized;
            Vector3 u = Vector3.Cross(axis,Mathf.Abs(axis.z)>.84f ? Vector3.up : Vector3.forward).normalized;
            Vector3 n = u*Mathf.Cos(turn)+Vector3.Cross(axis,u)*Mathf.Sin(turn);
            float layer = Mathf.Lerp(upper,cuff,t);
            float crease = Mathf.Exp(-Mathf.Pow((t-.50f)*8f,2))*Mathf.Sin(44f*t+turn*3.2f);
            float hem = Mathf.Exp(-Mathf.Pow((t-.90f)*34f,2));
            layer *= 1+.085f*crease+.082f*hem;
            Add(center+n*layer,n,light*(.76f+.13f*crease+.31f*hem),motion);
        }
    }

    private void Oval(Vector3 center, Vector3 radii, Quaternion rotation, int count, float light)
    {
        for (int i = 0; i < count; i++)
        {
            float y = 2 * Unit() - 1, turn = Unit() * Turn;
            float width = Mathf.Sqrt(Mathf.Max(0,1-y*y));
            var n = new Vector3(width*Mathf.Cos(turn),y,width*Mathf.Sin(turn));
            Add(center + rotation * Vector3.Scale(radii,n),rotation * n,light,.05f);
        }
    }

    private void Beam(Vector3 a, Vector3 b, float radius, int count, float light, float motion)
    {
        Vector3 axis = (b-a).normalized;
        Vector3 u = Vector3.Cross(axis,Mathf.Abs(axis.y) > .93f ? Vector3.forward : Vector3.up).normalized;
        Vector3 v = Vector3.Cross(axis,u);
        for (int i = 0; i < count; i++)
        {
            float t = Unit(), angle = Unit()*Turn;
            Vector3 n = Mathf.Cos(angle)*u + Mathf.Sin(angle)*v;
            float rough = .91f + .09f*Mathf.Sin(angle*13+t*17) + .06f*Unit();
            float cap = Mathf.SmoothStep(.40f,1,Mathf.Min(t,1-t)*8f);
            Add(Vector3.Lerp(a,b,t)+n*(radius*rough*cap),n,light,motion);
        }
    }
}
