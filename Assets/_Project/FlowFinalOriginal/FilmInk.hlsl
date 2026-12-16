// The held shot and the strokes share the same bottom-up wall coordinates.
// One seed per glyph grain, never a new noise sample per frame.
float FilmSettle(float2 p)
{
    float2 r=2*p-1;
    return .25+.33*saturate(.68*length(r))+.075*r.y+
        .059*sin(6.8*p.x+4.3*p.y)+.023*sin(12*p.y-9.3*p.x);
}

#ifdef FLOW_FILM_STROKES
sampler2D _ShotImage;
float4 _ShotWindow; // origin, size of the actual fitted player
float4 _ShotFlow;   // lens opening, inverse crop, film opacity, enabled

// Lift a patch of the image into a curved stream. Late phrases travel in
// separate loose ribbons until their own reading beat tightens the strokes.
void FilmStroke(float2 target, float2 hub, float2 random, float settleInk,
                out float2 at, out float3 tint, out float strength, out float scale)
{
    float2 p=.028+.944*random;
    float2 start=_ShotWindow.xy+p*_ShotWindow.zw;
    float origin=1-FilmSettle(p)-.053;
    float lag=frac(random.x*29.1+random.y*19.7);
    float lift=smoothstep(origin-.09,origin+.39+.19*lag,_ShotFlow.x);
    float land=settleInk*smoothstep(.42,.86,_ShotFlow.x);
    float2 delta=hub-start;
    float2 axis=normalize(hub-float2(.499,.487)+float2(.0004,.0002));
    float2 normal=float2(-axis.y,axis.x);
    float lane=(random.y-.5)*2;
    lane+=.17*(1-lane*lane)*sin(4.8*lane+_Time.y*1.7+lag);
    float twist=dot(hub,float2(9.4,6.8))+lane*2.4;
    float curl=sin(twist+lift*2.6+_Time.y*.94);
    float2 ribbon=hub+axis*(.125*lane-.038+.013*curl)
        +normal*(.034*curl+.032*(random.x-.5)+.008*(lag-.5));
    float2 bow=float2(-delta.y,delta.x)*(.19+.14*lane)*sin(3.141593*lift);
    at=lerp(lerp(start,ribbon,lift)+bow,target,land);
    float3 pigment=tex2Dlod(_ShotImage,float4(saturate(.5+(p-.5)*_ShotFlow.y),0,0)).rgb;
    float glow=smoothstep(.08,.9,lift);
    tint=lerp(pigment*.93+.055, float3(.96,.86,.71),.66*glow);
    tint=lerp(tint,1,land);
    float mass=smoothstep(origin-.245,origin+.05,_ShotFlow.x)*_ShotFlow.z;
    strength=lerp(mass*(.74-.48*glow)*(.62+.54*lag)*(1-.82*glow*smoothstep(.64,1,abs(lane))),1,land);
    scale=lerp((1.47+.52*lag)*(1-.32*glow),1,land);
}
#endif
