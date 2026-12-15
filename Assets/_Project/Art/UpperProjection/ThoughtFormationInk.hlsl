#ifndef THOUGHT_FORMATION_INK_INCLUDED
#define THOUGHT_FORMATION_INK_INCLUDED

// All three point formats feed this brush in display space. Quantize the
// source study, never the animation envelope. A dissolving grain must fade
// continuously even when its base tone sits right on an ink boundary.
float3 formationInk(float value)
{
    float tone = saturate(value);
    float body = smoothstep(.035, .24, tone);
    float outline = smoothstep(.28, .56, tone);
    float gleam = smoothstep(.64, .96, tone);
    float exposure = .39 * tone + .21 * body + .18 * outline + .16 * gleam;
    float3 tint = lerp(float3(1,.77,.59), float3(1,.865,.72), body);
    tint = lerp(tint, float3(1,.933,.84), gleam);
    return exposure * tint;
}

// Thin shaded interiors while retaining the rim and the fine light strokes.
// The seed belongs to the grain, so the gaps travel with the moving subject.
float formationStipple(float tone, float ridge, float seed)
{
    float fill = .57 + .37 * ridge + .17 * smoothstep(.27,.68,tone);
    return lerp(.13, 1, smoothstep(seed-.095, seed+.095, fill));
}

float3 formationShoulder(float3 ink)
{
    // Retain warm highlights on bright foam, calendar text and stove flames.
    float excess = max(0, ink.r-.72);
    return ink * ((.72 + .28*excess/(.28+excess)) / max(.72,ink.r));
}

float formationRadius(float ridge, float seed)
{
    return 1.06 + .41 * ridge + .38 * seed;
}

float formationDisc(float2 disk)
{
    return 1 - smoothstep(.1849,1,dot(disk,disk));
}

#endif
