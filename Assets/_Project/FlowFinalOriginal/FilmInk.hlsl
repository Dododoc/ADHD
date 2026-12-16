// The held shot and the strokes share the same bottom-up wall coordinates.
// One seed per glyph grain, never a new noise sample per frame.
float FilmSettle(float2 p)
{
    float2 r=2*p-1;
    return .25+.33*saturate(.68*length(r))+.075*r.y+
        .059*sin(6.8*p.x+4.3*p.y)+.023*sin(12*p.y-9.3*p.x);
}

// A few neighbouring currents per phrase. Film grains drifting outwards
// and type gathering inwards meet along these same banks in wall space.
void RoomSource(float f, float2 hub, float2 seed,
                out float2 source, out float2 wind, out float3 light)
{
    float band=floor(3*seed.x)-1;
    float u=frac(3*seed.x)-.5;
    float v=seed.y-.5;
    // A centre caption can drift across x=.5 without switching banks.
    float side=2*smoothstep(.40,.60,hub.x)-1;
    float x=.5+.63*(hub.x-.5)+.115*band+.083*u;
    // Crown, reef and reeds have an open corridor in the middle.
    float bank=.5+side*(.14+.33*abs(hub.x-.5))+.105*band+.068*u;
    bank+=.11*band*(1-abs(side));
    if(f<.5) // forest: down from two tiers of the canopy
    {
        source=float2(bank,.85-.33*abs(bank-.5)+.12*v+.07*sin(bank*14));
        wind=float2(.075*side,-.10);
        light=lerp(float3(.38,.81,.50),float3(1,.81,.41),seed.x);
    }
    else if(f<1.5) // sea: branching reefs on both sides of the seabed
    {
        source=float2(bank,.53-.41*abs(bank-.5)+.081*v+.036*sin(22*bank));
        wind=float2(.063*sin(15*bank),.136);
        light=lerp(float3(.29,.85,.97),float3(1,.63,.47),smoothstep(.69,.98,seed.x));
    }
    else if(f<2.5) // space: the tilted stellar belt
    {
        source=float2(x,.50+.40*(x-.5)+.115*v+.055*sin(8*x));
        wind=float2(.115*side,-.062*side);
        light=lerp(float3(.58,.65,1),float3(.98,.75,.93),seed.x);
    }
    else if(f<3.5) // cloud: shallow curl along the banks
    {
        source=float2(x,.48+.14*sin(8*x)+.13*band+.089*v);
        wind=float2(.13,.045);
        light=lerp(float3(.58,.75,1),float3(1,.93,.76),seed.x);
    }
    else if(f<4.5) // cave: crystal seams along the walls
    {
        source=float2(.5+side*(.36+.068*u-.09*band),.45+.21*band+.13*v);
        wind=float2(-.085*side,.074);
        light=lerp(float3(.43,.86,1),float3(.88,.64,1),seed.x);
    }
    else // meadow: follow the tips of wind-bent reeds
    {
        source=float2(bank+.028*v,.45+.057*sin(17*bank)+.09*v+.22*abs(bank-.5));
        wind=float2(.112,.12);
        light=lerp(float3(.68,.85,.39),float3(1,.77,.37),seed.x);
    }
    source=clamp(source,.025,.975);
}

#ifdef FLOW_FILM_STROKES
sampler2D _StrokeRoom;
float4 _StrokeFlow; // wall opening, landscape family, gathering seconds, film-clear seconds (0 when disabled)

void RoomStroke(float2 target, float2 hub, float2 seed, float progress,
                out float2 at, out float3 tint, out float strength, out float scale)
{
    at=target; tint=1; strength=0; scale=1;
    if(progress<=0) return;
    float2 source,wind;
    float3 light;
    RoomSource(_StrokeFlow.y,hub,seed,source,wind,light);
    float band=floor(3*seed.x)-1;
    float u=frac(3*seed.x)-.5;
    float v=seed.y-.5;
    float lag=frac(13.21*seed.x+29.73*seed.y);
    float3 room=tex2Dlod(_StrokeRoom,float4(source,0,0)).rgb;
    float bright=max(room.r,max(room.g,room.b));
    float3 reflected=lerp(light,room/max(.035,bright),.72*smoothstep(.012,.19,bright));

    // Stagger departure along the bank. Individual paths terminate at the
    // actual grain, preserving the word's width throughout the last bend.
    float offset=.090+.32*lag+.044*band+.045*v;
    float t=smoothstep(offset,.735+.259*lag,progress);
    float2 reach=hub-source;
    float2 normal=float2(-reach.y,reach.x);
    float bend=4*t*(1-t);
    float sway=sin(5.4*t+2.1*band+5*hub.y);
    float2 thread=lerp(source,hub,t)+bend*(wind*(1-t)+normal*(.19*band+.089*sway)+
        float2(.018*sway+.012*u,.024*v+.009*sin(7.2*t+u*5)));
    // Unfurl along the width of the caption before resolving the fine
    // vertical strokes. Never pool thousands of grains on a single point.
    float2 shape=float2(smoothstep(.31,.93,t),smoothstep(.61,.98,t));
    at=thread+shape*(target-hub);
    float letter=smoothstep(.73,1,t);
    tint=lerp(reflected,1,letter);
    float emit=smoothstep(offset-.06,offset+.14,progress)*smoothstep(.12,.60,_StrokeFlow.x);
    float glow=.155+.23*smoothstep(.022,.22,bright);
    strength=lerp(emit*glow*(.54+.80*seed.y),1,letter);
    scale=lerp(1.27+.61*seed.x,1,letter);
}
#endif
