#ifndef IMAGE_DOT_MOTION_INCLUDED
#define IMAGE_DOT_MOTION_INCLUDED

float2 ImageDotIdle(float clock, float seed, float phase)
{
    float tempo = .52 + 1.01*seed;
    return float2(sin(clock*tempo+phase),cos(clock*tempo*.82+phase));
}

float2 ImageDotGaze(float2 offset, float height, float clock, float phase, float2 idle)
{
    float distance = length(offset);
    float influence = 1-smoothstep(height*.022,height*.123,distance);
    float2 radial = offset/max(height*.012,distance);
    float2 tangent = float2(-radial.y,radial.x);
    float2 sweep = radial*.37 + tangent*(.42+.26*sin(phase+clock*1.2)) + idle*.13;
    return height*.0048*influence*sweep;
}

float ImageDotBrightness(float clock, float seed, float phase, float mask)
{
    float brightness = .94+.06*sin(clock*(.73+seed*1.17)+phase);
    float rareRim = step(.963,seed)*(1-smoothstep(.04,.28,mask));
    float flicker = pow(.5+.5*sin(clock*(.85+seed*.82)+phase*2.7),10);
    return brightness*(1-rareRim*.37*flicker);
}

#endif
