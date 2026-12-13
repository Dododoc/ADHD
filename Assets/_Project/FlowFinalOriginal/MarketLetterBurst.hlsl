#ifndef FLOW_FINAL_MARKET_BURST
#define FLOW_FINAL_MARKET_BURST
// Exact CascadeGlyph motion from the original market. Inputs are in market paper units.
float2 MarketLetterBurst(float2 glyph, float group, float2 center, float age, out float amount)
{
    amount = 0;
    if (age <= 0) return glyph;
    float h = frac(sin(dot(glyph,float2(97.17,43.91))+group*61.7)*43758.5453);
    float k = frac(sin(dot(glyph,float2(31.71,96.22))+group*28.3)*37183.741);
    float time=max(0,age-.26*k);
    float rays=15+fmod(group,5);
    float angle=6.28318*(floor(h*rays)+.16*k)/rays+.41*group;
    float2 radial=float2(cos(angle),sin(angle));
    float travel=(1-exp(-1.12*time))*(.35+2.05*sqrt(k));
    amount=smoothstep(0,1.05,time);
    float2 launch=lerp(glyph,center,.67*amount);
    return launch+radial*travel+float2(.11*sin(time+h*6)*amount,-.097*time*time);
}

float MarketLetterFade(float clock, float seed)
{
    return 1-smoothstep(1.15,2.75+.55*seed,clock);
}
#endif
