// Reconstruct positions at an arbitrary sample time, including earlier trail samples.
float4 _ThoughtFlight, _ThoughtFlightAnchor, _ThoughtRelease;
float _ThoughtLifetime, _ThoughtFlightAge, _ThoughtBurst;
int _ThoughtTrailSpacing, _ThoughtTrailSamples, _ThoughtTrailCount;
int _ThoughtSplinterSpacing, _ThoughtSplintersPerGrain;

float flightTravel(float time)
{
    float elapsed = max(0, time - 1.70);
    float deeper = max(0, elapsed - 2.65);
    return _ThoughtFlight.x * (elapsed - .60*(1-exp(-elapsed/.60))
        + .38*(deeper-.76*(1-exp(-deeper/.76))));
}

float2 flightProjection(float3 position)
{
    return .5 + 1.96*position.xy/(aspect*max(.43,position.z));
}

float releasedTravel(float depth,float edge,float seed,float travel)
{
    // Thin contours release first. The actor has time for one complete gesture.
    float start = _ThoughtFlight.y + _ThoughtRelease.y*(edge-.48+.28*(seed-.5));
    // Stagger the gesture gate too: nearby grains must not all detach on the same frame.
    float gate = 5.58+1.22*(1-edge)+.46*seed;
    return max(0,travel-max(depth-start,flightTravel(gate)));
}

// The full exhibition wall has a much longer handoff than the original sheet.
// Advance along the optical axis *before* the grains come loose. Integrating
// a fractional depth velocity keeps distant scenery moving and avoids a
// camera-plane cut through near props as their individual gestures finish.
float wallCameraRun(float depth, float travel, float loose)
{
    float away = max(0,travel-3.25);
    float brake = away-1.6*(1-exp(-away/1.6));
    float logDepth = (.023+.40/(depth+6))*travel + .043*brake;
    float approach = depth*(1-exp(-logDepth));
    // Blend in the grain's forward momentum, never switch coordinate systems.
    return approach + loose - .72*(1-exp(-loose/.72));
}

float wallRelease(float depth, float edge, float seed, float travel)
{
    float layer = saturate((depth-8)/34);
    float deadline = 6.0+7.75*layer+1.48*smoothstep(.58,1,layer)+1.36*seed+.57*(1-edge);
    return max(releasedTravel(depth,edge,seed,travel),travel-flightTravel(deadline));
}

float3 flyGrain(float2 home,float depth,float3 seed,float travel,float released,bool wall,
                out float age,out float visible)
{
    float speed=max(.25,1.38*_ThoughtFlight.x);
    age=released/speed;
    // Continuous at release: decelerate into a separate, slower forward drift.
    float ratio=_ThoughtRelease.x*lerp(.88,1.12,seed.y);
    float slip=(1-ratio)*(released-.32*(1-exp(-released/.32)));
    float advected=travel-slip;
    float2 xy=(home-.5)*aspect*(depth/1.96);
    float path=smoothstep(0,3,advected);
    float angle=path*(.028*sin(.49*advected)+.012*sin(.91*advected));
    float s,c;
    sincos(angle,s,c);
    xy=float2(c*xy.x-s*xy.y,s*xy.x+c*xy.y);
    float2 sway=float2(.25*sin(.29*advected)-.016*advected,.12*sin(.435*advected));
    xy-=(wall ? 1.0 : .70)*advected*(_ThoughtFlightAnchor.xy-.5)*aspect/1.96;
    xy+=path*sway*(wall ? .36 : 1.0);
    float2 tangent=float2(cos(6.283*seed.x),sin(6.283*seed.x));
    float2 side=float2(-tangent.y,tangent.x);
    float spread=(1-exp(-.92*age))*_ThoughtBurst;
    xy+=spread*(tangent*lerp(.28,.84,seed.z)+side*.25*sin(.95*age+6*seed.y));
    xy+=_ThoughtFlight.z*(age- .55*(1-exp(-age/.55)))*.17*tangent;
    float z=depth-advected + (seed.y-.5)*1.22*spread;
    xy+=spread*.15*float2(sin(2.2*home.y+age),cos(3.2*home.x+.64*age));
    float life=_ThoughtLifetime*lerp(.78,1.28,seed.z);
    // A sparse longer-lived group crosses the near plane as the next layer arrives.
    life=lerp(life,max(life,(_ThoughtFlight.y-.5)/(speed*ratio)),smoothstep(.78,.99,seed.y));
    visible=(1-smoothstep(life*(1-_ThoughtRelease.z),life,age))*smoothstep(.42,1.0,z);
    return float3(xy,z);
}
