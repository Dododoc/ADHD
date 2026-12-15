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
        // A short squeeze expels water. Recovery is slower, and fluid
        // displacement reaches the ends of the oral arms a little later.
        float phase=t*(1.57+.23*sin(station))+station*1.63;
        float lengthDown=max(0,-q.y);
        float lag=phase-1.72*lengthDown;
        float pulse=.5+.5*sin(lag+.28*sin(lag));
        float squeeze=pulse*pulse;
        float jet=sin(phase-.74);
        float r=length(q.xz);
        q.xz*=1-.196*squeeze*saturate(1.3*r+.25);
        q.y+=max(0,q.y)*.14*squeeze;
        float slack=smoothstep(.02,1.92,lengthDown);
        q.x+=slack*(.27*sin(lag+.21*q.z)+.30*cos(.49*t+station));
        q.z+=slack*.18*cos(lag+.8*q.x);
        q.y+=slack*(.086*sin(lag)-.034*jet);
        q.xy=TideLifeRotate(q.xy,.25*sin(.46*t+station)+.19*cos(station));
        float drift=.32*sin(.47*t+station);
        p+=q+float3(drift,.137*jet+.28*cos(.64*t+station),.29*cos(station-.53*t));
        light*=(.94+.61*squeeze+.48*eye)*smoothstep(1.61,3.9,depth)*(1-smoothstep(10,20,depth));
    }
}
