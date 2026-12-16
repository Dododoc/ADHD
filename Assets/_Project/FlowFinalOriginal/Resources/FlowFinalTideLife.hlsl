// Motion 31, modes 20..25. Each animal carries a world-space anchor plus
// an unprojected body coordinate (ellipse.zw and behaviour.w).
float2 TideLifeRotate(float2 v,float a)
{
    float sn,cs;
    sincos(a,sn,cs);
    return float2(cs*v.x-sn*v.y,sn*v.x+cs*v.y);
}

void TideLifeMotion(Grain g,float t,float eye,inout float3 p,inout float light)
{
    float mode=g.behaviour.y;
    float3 q=float3(g.ellipse.zw,g.behaviour.w);
    float depth=mul(_HabitatVP,float4(p,1)).w;
    float station=g.position.z;
    if(mode<24)
    {
        float first=station<45?1:0;
        float cycle=t*(1.67+.21*first)+station*.487;
        float fin=abs(q.z);
        if(mode>=22)
        {
            // Fold around the actual pectoral or pelvic joint. The blade tip
            // follows the shoulder and twists on recovery, losing drag.
            bool front=mode==22;
            float joint=front?.434:.36;
            float span=max(0,fin-joint);
            float u=saturate(span/(front?1.24:.41));
            float phase=cycle-.79*u+(front?0:1.75)+.11*sign(q.z);
            float beat=sin(phase)+.17*sin(2*phase+.41);
            float slope=front?-.06+.67*beat:-.20+.37*beat;
            float sweep=front?.225*cos(phase):.094*cos(phase);
            q.x+=span*sweep;
            q.y+=span*sin(slope)+.058*u*cos(phase)*sin(7*q.x);
            q.z=sign(q.z)*(joint+span*cos(slope)*cos(sweep));
            light*=lerp(.72,1.21,.5+.5*cos(phase));
        }
        else if(mode==21)
        {
            float neck=saturate((-q.x-.8)*1.6);
            q.y+=.047*neck*sin(.53*t+station);
            q.z+=.064*neck*cos(.72*t+station);
        }
        float sun=pow(saturate(.5+.5*cos(5.4*q.x+2.8*q.z+1.21*t)),8);
        light*=(.93+.56*sun+.41*eye)*lerp(1,.57,smoothstep(.05,.92,q.z));
        // Bank to show the plated back. Counter-roll by a few degrees as
        // the front limbs push down. Each pass keeps its own heading.
        q.yz=TideLifeRotate(q.yz,-.64+.19*first+.13*sin(.53*t+station)-.055*cos(cycle));
        q.xz=TideLifeRotate(q.xz,.29-.17*first+.14*cos(.6*t+station));
        q.xy=TideLifeRotate(q.xy,-.153+.06*sin(.49*t+station));
        float passing=t-(first>.5?10.8:18.4);
        float glide=passing*rsqrt(1+.0625*passing*passing);
        p+=q*(1.06+.08*first)+float3(-.21*glide,.51+.17*sin(.64*t+station)-.069*cos(cycle),
                                     .29*cos(.44*t+station));
        light*=smoothstep(1.7,4.1,depth)*(1-smoothstep(11.5,21,depth));
    }
    else
    {
        // Pulse and wake share a phase at the rim, including the attachment
        // points of the filaments. Only the free ends trail the current.
        float phase=t*(1.57+.23*sin(station))+station*1.63;
        float lengthDown=max(0,-q.y-.036);
        float lag=phase-1.92*lengthDown;
        float squeeze=.5+.5*sin(lag+.39*sin(lag));
        float jet=sin(phase-.74);
        float radius=length(q.xz);
        float skirt=smoothstep(.03,.35,radius)*(1-smoothstep(.04,.60,q.y));
        float slack=smoothstep(0,1.81,lengthDown);
        // The skirt tucks in further than the crown. The crown rises
        // before the rim follows, then settles as water fills the bell.
        q.xz*=1-squeeze*(.046+.178*skirt)*(1-.67*slack);
        q.y+=max(0,q.y)*.148*squeeze-.037*skirt*(1-slack)*cos(lag);
        q.x+=slack*(.17*sin(lag+.79*q.z)+.31*cos(.49*t+station-.81*lengthDown));
        q.z+=slack*.16*cos(lag+.86*q.x);
        q.y+=slack*(.072*sin(lag)-.056*jet);
        q.xy=TideLifeRotate(q.xy,.153*sin(.46*t+station)+.16*cos(station));
        float drift=.32*sin(.47*t+station);
        // Distant bells drift up past the lens instead of blinking off
        // over the reef as their anchor reaches the near plane.
        float rise=1.63*(1-smoothstep(3,16,depth));
        p+=q+float3(drift,rise+.079*jet+.17*cos(.49*t+station),.29*cos(station-.53*t));
        light*=(.99+.30*squeeze+.48*eye)*smoothstep(1.95,6.8,depth)*(1-smoothstep(12,24,depth));
    }
}
