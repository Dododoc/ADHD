#ifndef THOUGHT_EVERYDAY_DETAILS_INCLUDED
#define THOUGHT_EVERYDAY_DETAILS_INCLUDED

float ToddlerX(float age)
{
    float pace = age / 6.4;
    return lerp(.58, 2.30, pace - .022 * sin(6.283185 * pace));
}

float ToddlerWalk(float2 p, float time, float intensity)
{
    const float gaitRate = 6.85;
    float age = fmod(time, 6.4);
    float show = intensity * smoothstep(0, .55, age) * (1 - smoothstep(5.38, 6.4, age));
    float gait = age * gaitRate;
    float stride = sin(gait);
    float2 q = (p - float2(ToddlerX(age), -3.60 + .035 * abs(stride))) / .87;
    float light = 0;

    if (abs(q.x) < .62)
    {
        float2 left = float2(-.094 + .17 * stride, .075 + .12 * max(0, cos(gait)));
        float2 right = float2(.097 - .17 * stride, .075 + .12 * max(0, -cos(gait)));
        float2 hipL = float2(-.081, .345), hipR = float2(.086, .345);
        float2 kneeL = lerp(hipL, left, .45) + float2(.056, .022);
        float2 kneeR = lerp(hipR, right, .46) + float2(.050, .026);
        float legs = min(min(Limb(q, hipL, kneeL, .072), Limb(q, kneeL, left, .047)),
            min(Limb(q, hipR, kneeR, .076), Limb(q, kneeR, right, .050)));

        float2 hands = float2(.10 * cos(gait), .044 * stride);
        float2 shoulder = float2(.097, .562);
        float wave = smoothstep(2.28, 2.75, age) * (1 - smoothstep(3.62, 4.35, age));
        float2 wrist = float2(.283, .516) + hands + float2(.026, .16) * wave;
        float2 elbow = lerp(shoulder, wrist, .52) + float2(-.011, -.061);
        float arms = min(min(Limb(q, shoulder, elbow, .057), Limb(q, elbow, wrist, .039)),
            Limb(q, float2(-.106, .545), float2(-.238, .43) - hands, .048));
        float torso = (length((q - float2(.025, .427)) / float2(.172, .205)) - 1) * .165;
        float neck = Limb(q, float2(.076, .566), float2(.102, .71), .069);
        float head = (length((q - float2(.052, .837)) / float2(.208, .187)) - 1) * .185;
        float cheek = (length((q - float2(.128, .754)) / float2(.133, .109)) - 1) * .107;
        float nose = length(q - float2(.245, .790)) - .020;
        float body = min(min(min(head, cheek), min(neck, nose)), min(torso, min(arms, legs)));

        float ear = abs(length((q - float2(-.023, .805)) * float2(1, 1.17)) - .038);
        float hair = abs(length((q - float2(.033, .865)) * float2(1, 1.16)) - .171)
            + (1 - smoothstep(.82, .94, q.y - .24 * q.x)) * .091;
        float seam = min(Limb(q, float2(.052, .548), float2(.111, .318), .006),
            Limb(q, float2(.060, .426), float2(.135, .403), .006));
        float fingers = min(Limb(q, wrist, wrist + float2(.036, .027), .008),
            Limb(q, wrist, wrist + float2(.045, -.002), .008));
        float details = .68 * (1 - smoothstep(.005, .023, min(min(ear, hair), min(abs(seam), abs(fingers)))));
        float shoes = 1 - smoothstep(.009, .032, min(
            Limb(q, left - float2(.039, .016), left + float2(.082, 0), .015),
            Limb(q, right - float2(.046, .015), right + float2(.087, 0), .018)));
        float eye = 1 - smoothstep(.010, .023, length(q - float2(.164, .841)));
        float edge = 1 - smoothstep(.009, .037, abs(body));
        float grain = InkHash(floor(q * 63));
        float fill = (1 - smoothstep(-.046, .012, body)) * step(.48, grain) * .63;
        float dots = Stipple(q - .010 * sin(float2(2.4, 3.9) * age + q.yx * 8), .21);
        light = max(max(edge, fill), max(details, shoes)) * dots * (1 - .85 * eye) * .92;
    }

    // Keep the marks on the ground where the heels landed.
    const float stepTime = 3.14159265 / gaitRate;
    float newest = floor(age / stepTime);
    [unroll] for (int i = 0; i < 4; i++)
    {
        float index = newest - i;
        float stampAge = index * stepTime;
        float lane = fmod(index, 2.0);
        float2 mark = Rotate(p - float2(ToddlerX(stampAge), -3.57 - .076 * lane), .20 - .37 * lane);
        float sole = abs(length(mark / float2(.081, .039)) - 1) * .037;
        float impression = (1 - smoothstep(.004, .017, sole)) * Stipple(p, .29) *
            step(0, stampAge) * (1 - smoothstep(.26, 1.65, age - stampAge));
        light = max(light, impression * .40);
    }
    return light * show;
}

float WalkMemory(float2 q, float age)
{
    float rim = abs(length(q - float2(.95, .63)) - .22);
    float ridge = abs(q.y - .18 - .09 * sin(q.x * 2.12) - .048 * sin(q.x * 5.32 + .5))
        + smoothstep(1.65, 2.55, abs(q.x)) * .16 + .025;
    float depth = saturate((.14 - q.y) / 1.21);
    float lane = lerp(.37, -.40, depth) + .26 * sin(depth * 5.45) * depth;
    float laneWidth = lerp(.039, .59, depth);
    float trail = abs(abs(q.x - lane) - laneWidth) + max(q.y - .15, 0) + .026;
    float distance = min(min(rim, ridge), trail);

    [unroll] for (int print = 0; print < 9; print++)
    {
        float d = .10 + print * .103;
        float offset = (fmod((float)print, 2.0) - .5) * d * .32;
        float px = lerp(.37, -.40, d) + .26 * sin(d * 5.45) * d + offset;
        float2 mark = Rotate(q - float2(px, .14 - 1.21 * d), .48 - .74 * d);
        float ellipse = abs(length(mark / (.39 + d)) - .045);
        float arrival = (1 - smoothstep(.10, .77, age - print * .27)) * .034;
        distance = min(distance, ellipse + arrival + (1 - step(print * .27, age)));
    }

    [unroll] for (int tree = 0; tree < 5; tree++)
    {
        float k = tree / 4.0;
        float2 basePoint = float2(-2.25 + k * 1.29, -.81 + .63 * k);
        float scale = 1.0 - .63 * k;
        float sway = .038 * sin(age * 1.22 + tree);
        float2 t = (q - basePoint) / scale;
        float bole = abs(Limb(t, float2(0, 0), float2(sway, 1.02), .026));
        float left = abs(Limb(t, float2(sway * .44, .43), float2(-.33 + sway, .78), .019));
        float right = abs(Limb(t, float2(sway * .65, .62), float2(.27 + sway, .91), .017));
        float2 foliage = t - float2(sway, .92);
        float crown = abs(length(foliage * float2(1, 1.12)) - .38
            - .075 * sin(6 * atan2(foliage.y, foliage.x + .001) + tree)) + .021;
        distance = min(distance, min(min(bole, left), min(right, crown)) * scale + .017);
    }
    return distance;
}

#endif
