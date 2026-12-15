// Reconstruct positions at an arbitrary sample time, including earlier trail samples.
float4 _ThoughtFlight, _ThoughtFlightAnchor, _ThoughtRelease;
float _ThoughtLifetime, _ThoughtFlightAge, _ThoughtBurst;
float _WallFlightSeconds;
int _HorizonStart;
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

// Project fixed world points from a camera travelling in +Z. Remap the
// authored depths to a corridor long enough to clear the foreground first.
float wallCameraRun(float depth, float travel)
{
    float forward=travel+2.15*smoothstep(9.3,17.4,travel);
    return depth*forward/(7.8+.35*depth+3.6*smoothstep(30,37,depth));
}

// Successive exposures for the new reliefs, including the older foam rig.
float passingRelief(float rest,float time,float seed,float travel,inout float light)
{
    float layer=saturate((rest*48-17)/27);
    light*=smoothstep(1.9+layer*6.8,4.2+layer*6.8,time);
    float last=smoothstep(35,37,rest*48);
    float release=lerp(6.95+layer*5.05,12.32+.52*layer,last);
    return max(0,travel-flightTravel(release+seed*1.12));
}

float wallRelease(float depth,float edge,float seed,float travel)
{
    float layer=saturate((depth-8)/36);
    float deadline=5.82+6.25*layer+1.7*seed+.52*(1-edge);
    return max(releasedTravel(depth,edge,seed,travel),travel-flightTravel(deadline));
}

// Windblown grains behind the silhouettes. They pass the viewer at different
// depths, retaining their individual XY positions when gravity takes over.
float2 horizonGrain(float3 seed, float clock, out float brightness)
{
    float angle=seed.x*6.283185;
    float radius=sqrt(-log(max(.0001,1-seed.y)));
    float z=18.5+16*seed.z;
    float travel=flightTravel(clock);
    float relative=max(.02,1-travel/z);
    float2 ray=radius*float2(cos(angle)*.275,sin(angle)*.14);
    ray.y+=.066*sin(ray.x*10+seed.z*6+.14*clock)+.058*cos(10*seed.z);
    ray.x+=.04*sin(seed.z*11+.22*clock);
    brightness=(.24+.38*seed.y+.22*seed.z)*smoothstep(.055,.25,relative)
               *(.20+.80*smoothstep(6.5,14,clock));
    if (_Moment.z<.5) brightness*=1-smoothstep(_WallFlightSeconds,_WallFlightSeconds+.65,clock);
    return _ThoughtFlightAnchor.xy+ray/(aspect*relative);
}

float3 flyGrain(float2 home,float depth,float3 seed,float travel,float released,bool wall,float carry,
                out float age,out float visible)
{
    float speed=max(.25,1.38*_ThoughtFlight.x);
    age=released/speed;
    float3 position=0;
    visible=0;
    if(wall)
    {
        float2 axis = (_ThoughtFlightAnchor.xy-.5)*aspect/1.96;
        float2 ray = (home-_ThoughtFlightAnchor.xy)*aspect/1.96;
        float remaining=depth-travel;
        float loose=age*age/(age+.32);
        float run=loose*lerp(.84,1.16,seed.y)*(_ThoughtRelease.x/.48);
        // Release adds a small lateral drift, never a retreat down the ray.
        float z=max(.03*depth,remaining-.025*depth*run*seed.z);
        float2 xy=ray*depth;
        float turn=.022*sin(.72*travel)+.034*run;
        float s,c;
        sincos(turn,s,c);
        xy=float2(c*xy.x-s*xy.y,s*xy.x+c*xy.y);
        float2 d=float2(cos(6.283*seed.x),sin(6.283*seed.x));
        float flutter=loose/(loose+.44);
        xy+=flutter*_ThoughtBurst*lerp(.14,.71,seed.z)*d;
        xy+=float2(-d.y,d.x)*sin(1.7*run+6.28*seed.z)*flutter*.23*_ThoughtFlight.z;
        float life=_ThoughtLifetime*lerp(.9,1.34,seed.z);
        visible=(1-(1-carry)*smoothstep(life*(1-_ThoughtRelease.z),life,age))*smoothstep(.065,.28,z/depth);
        position=float3(axis*z+xy,z);
    }
    else
    {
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
        xy-=.70*advected*(_ThoughtFlightAnchor.xy-.5)*aspect/1.96;
        xy+=path*sway;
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
        position=float3(xy,z);
    }
    return position;
}
