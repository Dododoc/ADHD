// Each strand keeps its own photographed centreline. Particles move along it
// while longer, faster waves pass through their material coordinates.
sampler2D _LaneHeights, _LaneVisibility;

float softCentre(float x, uint lane)
{
    float2 uv = float2(saturate(x), 1.0 - (lane + .5) / 16.0);
    float2 bytes = tex2Dlod(_LaneHeights, float4(uv,0,0)).rg;
    return dot(bytes, float2(256.0, 1.0)) / 257.0;
}

void softCurrent(float2 home, uint rig, float3 seed, float t, inout float2 offset, inout float light)
{
    uint lane = (rig & 255u) - 128u;
    float centre = softCentre(home.x,lane);
    float depth = saturate(1.0 - centre);
    float clock = travelTime(t);
    float ramp = smoothstep(0,1.65,clock);
    float spread = home.y - centre;
    float drag = lerp(.0155,.0225,depth);
    // Material is replenished in overlapping, staggered strands. Each point
    // travels right through its visible life; the crest travels independently.
    float duration = lerp(2.3,2.85,depth);
    // Neighbours on a filament share their launch time, so the optical
    // weave stays continuous. A sparse core rides the crest throughout.
    float cohort = floor(seed.x*2)*.5;
    float launch = cohort + 10.0*spread + .12*sin(home.x*tau + lane*.83) + .018*seed.y;
    float life = frac(clock/duration + launch);
    float visible = smoothstep(0,.115,life) * (1-smoothstep(.84,1,life));
    float along = home.x + (life-.5)*duration*drag*ramp;
    if (seed.z < .23) along=home.x;
    else light *= lerp(1,visible,ramp);
    float phase = lane*1.59 + (_Plate == 14 ? .7 : 2.3) + clamp(spread*3.8,-.24,.24);
    float fast = 12.56637*(along-(.072+.009*depth)*clock)+phase;
    float slow = tau*(along-.052*clock)+.71*phase;
    float s,c,ls,lc;
    sincos(fast,s,c);
    sincos(slow,ls,lc);
    float x = frac(along+ramp*(.0027*c+.0012*lc));
    float crest = (.013+.008*depth)*(s+.15*sin(2*fast-.52)+.34*ls);
    float y = softCentre(x,lane) + spread*(1+ramp*.09*c) + ramp*crest;
    offset = float2(x,y)-home;
    if ((rig & 0x80000000u) == 0u)
        light *= tex2Dlod(_LaneVisibility,float4(x,y,0,0)).r;
}

