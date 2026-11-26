#ifndef MARKET_INK_WASH_INCLUDED
#define MARKET_INK_WASH_INCLUDED

float PaperHash(float2 p)
{
    p = frac(p * float2(.1031,.11369));
    p += dot(p,p.yx+19.19);
    return frac((p.x+p.y)*p.x);
}

float PaperNoise(float2 p)
{
    float2 cell = floor(p), f = frac(p);
    f = f*f*(3-2*f);
    return lerp(lerp(PaperHash(cell),PaperHash(cell+float2(1,0)),f.x),
                lerp(PaperHash(cell+float2(0,1)),PaperHash(cell+1),f.x),f.y);
}

// Each drop crosses its lettering first. The full-page wash follows later.
float2 MarketInkWash(float2 local, float group, float phase, float aspect)
{
    if (phase <= 0) return float2(0,1);
    if (phase >= .54) return float2(0,0);
    float delay = .095*frac(group*.618034);
    float beat = saturate((phase-delay)/(.54-delay));
    float fall = saturate(beat/.12);
    float t = saturate((beat-.12)/.88);
    float2 p = local + .075*float2(sin(group*2.1),cos(group*3.7));
    float2 drop = p - float2(0,.90*(1-fall*fall));
    drop.x *= aspect;
    drop.y *= .65+.35*fall;
    float airborne = (1-smoothstep(.046,.077,length(drop)))*smoothstep(0,.17,fall)
                   *(1-smoothstep(.998,1,fall));
    float2 fibre = p*float2(13,6) + group*3.71;
    float noise = PaperNoise(fibre);
    float radius = length(p*float2(1,1.16)) + .15*(noise-.5)
                 + .28*(PaperNoise(fibre*.37)-.5);
    float front = 1.57*sqrt(t)*t;
    float wet = (1-smoothstep(-.035,.058,radius-front))*smoothstep(0,.045,t);
    float rim = exp(-17*abs(radius-front));
    float pool = wet*(.36+.22*rim+.24*noise+.40*exp(-4*abs(radius)));
    float edge = 1-smoothstep(.74,1,max(abs(local.x),abs(local.y)));
    float dry = 1-smoothstep(.49,.96,t);
    return float2(max(airborne,saturate(pool)*edge*dry),1-wet);
}

// A blurred silhouette expands ink around the actual Hangul strokes and
// preserves the gaps between separate words.
float MarketUnderprint(float coverage)
{
    return smoothstep(.008,.075,coverage);
}

// Each spot first wets a small area of the paper and then joins nearby spots.
float MarketInkOnPaper(float2 paper, float4 source, float phase, float fibre, float reach)
{
    float age = phase-source.z;
    if (age <= 0) return 0;
    float2 p = (paper-source.xy)*float2(.89+.15*source.w,1.04+.14*source.w);
    float radius = (.12+2.9*sqrt(age)*age+3.2*age)*lerp(.76,1.13,source.w);
    radius += reach*.21*smoothstep(.69,.98,phase);
    float branches = PaperNoise(p*float2(3.8,6.1)+source.w*13)-.5;
    float capillaries = PaperNoise(p*float2(26,19)+source.w*27)-.5;
    float edge = length(p)-radius+(branches*.58+.21*capillaries+.19*fibre)*min(1,radius*1.7);
    float margin = .033+.067*smoothstep(.08,.57,age);
    return (1-smoothstep(-margin*1.25,margin,edge))*smoothstep(0,.026,age);
}
#endif
