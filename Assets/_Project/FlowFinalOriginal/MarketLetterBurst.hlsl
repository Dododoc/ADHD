#ifndef FLOW_FINAL_MARKET_BURST
#define FLOW_FINAL_MARKET_BURST
// A travelling wave releases neighbouring pieces of ink together. The two
// per-grain samples are fixed in the glyph, so a drifting word never reseeds.
float2 MarketLetterBurst(float2 glyph, float2 center, float2 hub, float2 grain,
                         float age, out float amount)
{
    amount=0;
    if(age<=0) return glyph;
    float2 stroke=glyph-center;
    float2 inlet=hub-center;
    float wave=dot(stroke,float2(.23,.37))+.093*sin(stroke.x*2.7+stroke.y);
    float delay=.34*saturate(.48+wave)+.26*grain.x;
    float t=max(0,age-delay);
    amount=smoothstep(0,.83+.31*grain.y,t);
    // Analytic travel in Z. Spread the filaments sideways while they recede,
    // leaving space around the vanishing point instead of drawing a bright knot.
    float run=t*t/(t+.47);
    float depth=rcp(1+run*(.62+.65*grain.y));
    float2 tangent=float2(-inlet.y,inlet.x)*rsqrt(.52+dot(inlet,inlet));
    // Adjacent strokes catch the same draft. Independent grains leave
    // the edges of that stream with a tapered, round cross section.
    float lane=1.56*stroke.x+.93*stroke.y+.63*(grain.x-.5);
    float phase=.65*inlet.x-.38*inlet.y+lane;
    float eddy=sin(.91*phase+.99*run);
    float2 curl=float2(.78*eddy+.17,.42*sin(1.23*phase-1.02*run)+.46);
    float angle=6.283185*grain.y+.82*run;
    float2 loose=float2(cos(angle),sin(angle))*sqrt(saturate(grain.x))*(.09+.34*run);
    float2 current=curl+tangent*(.56+.25*eddy)+loose;
    return hub+(glyph-hub)*depth+amount*current*sqrt(depth);
}

float MarketLetterFade(float clock, float seed)
{
    return 1-smoothstep(.51+.38*seed,1.68+.57*seed,clock);
}
#endif
