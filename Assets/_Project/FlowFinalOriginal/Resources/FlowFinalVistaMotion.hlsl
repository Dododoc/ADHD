// Rooted plumes, caustics and hinged wings use separate wind responses.
// The time supplied here already reflects the visitor's chosen motion rate.
void GroveMotion(Grain g,float t,float eye,inout float3 p,inout float light)
{
    float kind=g.behaviour.x,flex=g.behaviour.y,phase=g.behaviour.w;
    float pace=_Formation.z<0?.5:saturate(_Formation.z);
    float z=mul(_HabitatVP,float4(g.position,1)).w;
    light*=smoothstep(1.38,3.72,z)*(1-smoothstep(16,38,z));
    if(kind==24)
    {
        // A passing front tips neighbouring heads in succession; individual
        // stems lag behind the front while their bases stay fixed.
        float wind=.40*g.position.x+.27*g.position.z-1.23*t;
        float bow=sin(wind+.39*sin(.58*wind+phase));
        float crest=smoothstep(-.38,.94,bow);
        float bend=(.11+.39*pace)*(.19+.68*crest+.26*sin(2.08*t+phase));
        float u=abs(flex);
        float swing=u*(bend+.18*eye);
        p.x+=swing;
        p.y+=(flex<0?1:-1)*swing*(.12+.18*bend);
        p.z+=u*.104*sin(.88*t+phase);
        light*=.74+.38*crest+.34*eye;
    }
    else if(kind==25)
    {
        float ripple=sin(p.x*1.13+p.z*1.37-1.36*t+.36*sin(p.z*.6+t*.49));
        if(flex< -1)
        {
            float haze=sin(.97*p.x+.55*p.y+.21*p.z-.77*t);
            p.x+=.22*sin(.55*t+.32*p.y+phase);
            p.y+=.14*ripple;
            p.z+=.19*cos(.48*t+.61*p.y);
            light*=smoothstep(3,8,z)*(.42+.72*haze*haze+.68*eye);
        }
        else if(flex>0)
        {
            p.y+=.038*ripple+.021*sin(p.z*3+p.x-.79*t);
            p.x+=.067*sin(.77*t+phase)+.09*eye;
            float glint=smoothstep(.28,1,ripple+.20*cos(phase+t*2));
            light*=.22+2.37*glint*glint+eye;
        }
        else
        {
            float gaps=.54*sin(.78*p.x+.31*p.z-.67*t)+.46*cos(1.11*p.z-.56*p.x-.49*t);
            light*=.21+1.65*smoothstep(-.14,.89,gaps)+.55*eye;
        }
    }
    else
    {
        float flight=t*(.66+.22*pace)+phase;
        float3 drift=float3(1.27*sin(flight)+.35*sin(1.73*flight),
                            .38*cos(1.68*flight)+.12*sin(2*flight+phase),
                            .79*cos(.74*flight+phase));
        if(flex<0)
        {
            float roll=2.19*t+phase;
            float2 petal=g.ellipse.zw;
            float st,ct;
            sincos(roll,st,ct);
            p+=float3(1.41*sin(flight),.52*cos(1.41*flight)+.18*sin(roll),.43*sin(flight+.65));
            p+=float3(ct*petal.x-st*petal.y,st*petal.x+ct*petal.y,.72*st*petal.y);
            light*=.38+.73*ct*ct;
        }
        else if(flex>0)
        {
            float2 wing=g.ellipse.zw;
            float flap=.29+.94*sin(15.8*t+phase+.76*sin(3.7*t+phase));
            float st,ct;
            sincos(flap,st,ct);
            float roll=.38*cos(flight)+.25*sin(1.72*flight);
            float sr,cr;
            sincos(roll,sr,cr);
            float2 blade=float2(ct*wing.x,.72*wing.y+.65*abs(wing.x)*st);
            p+=drift+float3(cr*blade.x-sr*blade.y,sr*blade.x+cr*blade.y,
                            .68*wing.y-.66*abs(wing.x)*st);
            light*=.67+.35*ct+.37*eye;
            light*=smoothstep(2.1,4.8,z);
        }
        else
        {
            float pulse=smoothstep(.15,.98,sin(t*1.98+phase+.59*cos(flight)));
            p+=.44*drift;
            light*=(.056+1.04*pulse*pulse+.42*eye)*(1-smoothstep(6,18,z));
        }
    }
}

void TideMotion(Grain g, float t, float eye, float cameraZ, inout float3 p, inout float light)
{
    float flex=g.behaviour.y, group=g.behaviour.w;
    float2 local=g.ellipse.zw;
    if (g.behaviour.x==27)
    {
        float size=abs(flex);
        float along=local.x;
        // Match each crossing to the camera's approach. A long dwell in
        // the questionnaire must not spend the school's entire traverse.
        float depth=g.position.z-cameraZ;
        float crossing=.42*(9.8-depth);
        float drift=3.28+crossing*rsqrt(1+.044*crossing*crossing);
        drift+=.34*sin(.57*t+group*.26);
        if (group>0)
        {
            float wing=abs(local.y);
            float stroke=t*1.55+group-.89*wing+.84*along;
            float lift=.15*sin(t*.81+group)+.047*sin(t*1.55+group);
            float bend=.19*sin(stroke)*wing*wing;
            p.y+=size*(lift+bend+.15*max(0,-along-1)*sin(stroke));
            p.z+=size*(.14*sin(.54*t+group)-.19*bend*sign(local.y));
            p.x+=sign(flex)*.48*drift;
            light*=.91+.29*cos(stroke+.52*wing)+.28*eye;
        }
        else
        {
            // Integrate the spine from shoulder to fork. The head leads
            // while each link turns a little later and keeps its length.
            float beat=t*(5.13+.72*sin(3.7*group))+3.1*group+.15*sin(.97*t+group);
            float turn=.22*cos(.77*t-group);
            float3 links=clamp(float3(.13,-.14,-.32)-along,0,float3(.27,.18,.26));
            float3 yaw=turn+float3(.066,.258,.52)*sin(beat-float3(.26,1.21,2.09));
            float3 sn,cs;
            sincos(yaw,sn,cs);
            float2 spine=max(.13,along)*float2(cos(turn),sin(turn))
                         -float2(dot(links,cs),dot(links,sn));
            // Pitch follows the rise of the school. Roll is gentle so the
            // tail strokes across the water, without bobbing the entire body.
            float pitch=.058*cos(.82*t-group);
            float roll=.12*sin(.77*t-group)+.046*sin(beat-.47);
            p.x+=sign(flex)*(.51*drift+size*(spine.x-along-pitch*local.y));
            p.y+=.24*sin(.82*t-group)+size*(pitch*spine.x-roll*spine.y);
            p.z+=.27*cos(.57*t-group)+size*(spine.y+roll*local.y);
            light*=(.87+.38*pow(.5+.5*cos(group+along*6+.95*t),5)+.21*eye)
                  *smoothstep(1.8,6.25,depth);
        }
    }
    else if (g.behaviour.x==28)
    {
        if (flex<0)
        {
            float u=frac(group*.159155+t*(.125+.032*sin(group)));
            p.y+=6.4*u;
            p.xz+=u*float2(.38*sin(t+group+u*7)+.67*u,.27*cos(t*.81+group));
            light*=smoothstep(0,.12,u)*(1-smoothstep(.66,1,u))*(.84+.42*eye);
        }
        else
        {
            float glint=pow(saturate(.5+.5*cos(1.8*t+group-4.9*flex)),12);
            light*=.57+1.23*glint+eye*(.32+.83*glint);
        }
    }
    else
    {
        // A high fall becomes a cascade of short-lived arcs at the lake;
        // individual drips arrive at the same phase as their expanding ring.
        bool cascade=group<0;
        float cycle=frac(abs(group)*.159155+t*(cascade ? .86 : .28));
        if (flex>0)
        {
            float u=cascade ? cycle : saturate((cycle-.68-.024*local.x)/.296);
            p.y+=flex*(1-u*u);
            p.x+=local.x*u*(cascade ? 1 : 0);
            p.z+=local.y*u*u;
            light*=cascade ? .77+.23*sin(t*4+group) : smoothstep(.62,.72,cycle);
            light*=1-smoothstep(.94,1,u);
        }
        else
        {
            float reach=-flex;
            p.xz+=local*reach*cycle;
            p.y+=cascade ? 1.27*reach*cycle*(1-cycle) : .022+.024*sin(6*cycle);
            light*=smoothstep(0,.06,cycle)*(1-smoothstep(.32,1,cycle));
        }
        light*=1+.31*eye;
    }
    float distanceToLens=mul(_HabitatVP,float4(p,1)).w;
    light*=smoothstep(1.3,4.6,distanceToLens)*(1-smoothstep(15,34,distanceToLens));
}

// FlowFinal cloud banks, birds and celestial dust. Local .zw coordinates
// keep neighbouring grains anchored to a moving wing or orbital stream.
void HaloMotion(Grain g,float t,float eye,inout float3 p,inout float light)
{
    float mode=g.behaviour.y;
    float group=g.behaviour.w;
    float2 local=g.ellipse.zw;
    float depth=mul(_HabitatVP,float4(p,1)).w;
    if(g.behaviour.x==30)
    {
        if(mode<0)
        {
            float wind=3.8*local.x+group-.37*t;
            float curl=sin(wind+.55*sin(wind*1.4+.23*t));
            float curtain=mode<-1.5 ? 1 : 0;
            float sweep=sin(2*wind+3.1*local.y-.46*t);
            p.x+=1.42*curl+.53*local.y*sweep;
            p.y+=.43*cos(wind)+(.09+.37*curtain)*local.y*sweep;
            p.z+=.64*sin(.57*wind+group);
            float glimmer=.5+.5*cos(5.2*wind+.83*curl+1.2*local.y);
            light*=(.63+.72*glimmer+.22*eye)*smoothstep(3,12,depth)
                *(1-.78*smoothstep(36,84,depth));
        }
        else
        {
            float course=1.83*mode+.24*t;
            float span=abs(local.x);
            float outer=smoothstep(.23,.74,span);
            float glide=smoothstep(-.55,.77,cos(t*.77+group*.39));
            float cycle=t*(4.63+.24*sin(group))+group;
            float flap=.078+glide*(.43*sin(cycle-.75*outer)-.22*outer*cos(cycle));
            float pitch=.18+.08*sin(course+group);
            float bank=.27*sin(course+.17*group);
            float bend=flap+sign(local.x)*bank;
            float x=local.x*cos(bend), z=local.y-.15*span*sin(flap);
            float yaw=.76*cos(course)+.19*sin(.4*t+group);
            float sn,cs;
            sincos(yaw,sn,cs);
            p.x+=3.33*sin(course)+x*cs+z*sn;
            p.y+=span*sin(bend)+pitch*z+.54*cos(course)+.12*sin(course+group)-.039*glide*sin(cycle);
            p.z+=1.28*sin(.21*t+mode)+z*cs-x*sn;
            float rangeFade=1-smoothstep(14,32,depth);
            light*=smoothstep(5,11,depth)*rangeFade*(.72+.07*cos(cycle)+.12*eye);
        }
    }
    else if(mode==3)
    {
        float a=local.x*6.4+group+local.y*.82-.33*t;
        p.y+=1.42*sin(a)+.60*cos(2.5*a-.30*t);
        p.z+=1.18*cos(a+local.y);
        float ripple=pow(saturate(.5+.5*sin(3.1*a+.61*t)),5);
        light*=(.62+1.18*ripple+.75*eye)*smoothstep(5,13,depth)*(1-smoothstep(28,54,depth));
    }
    else if(mode<0)
    {
        // Each tail samples past positions of one head. Taper both ends
        // before the next pass so a meteor never jumps back into view.
        float life=frac(.3743*group+t*(.138+.021*sin(group)));
        float u=life-.16*local.x;
        p+=float3(-local.y*21,-7.5,5.3)*(u-.5);
        p.y+=1.4*u*(1-u);
        light*=smoothstep(0,.21,u)*(1-smoothstep(.70,.97,life))
            *smoothstep(4,16,depth)*(1-smoothstep(44,78,depth));
    }
    else if(mode<.5)
    {
        // Differential orbital drift is strongest near the nucleus.
        float phase=.28*sin(.27*t)/(1+.26*length(local));
        float sn,cs;
        sincos(phase,sn,cs);
        float2 shift=float2(cs*local.x-sn*local.y,sn*local.x+cs*local.y)-local;
        p+=float3(shift.x,.30*shift.x+.38*shift.y,shift.y);
        light*= (.90+.22*cos(3*group-.84*t)+.37*eye)*lerp(.74,1.28,smoothstep(42,118,depth));
    }
    else if(mode<1.5)
    {
        float ribbon=5*group+.65*sin(11*group-.61*t)-.73*t;
        float ray=.5+.5*cos(ribbon+.46*sin(2*ribbon));
        float3 normal=normalize(p-_RingGlobe.xyz);
        p+=normal*(local.x*(.11+.85*local.y)*ray);
        p+=cross(_RingPole,normal)*(.27*sin(.62*t+group*3));
        light*=.19+.77*ray+.43*eye;
    }
    else
    {
        float u=local.x;
        float a=local.y;
        float phase=group+.52*t+2*u;
        float pulse=.5+.5*cos(5*u-.79*t+group*2.4);
        p+=float3(-sin(a),.58*cos(a),.54)*(.55*sin(phase));
        light*= (1.42+1.83*pulse+.36*eye)*smoothstep(2.7,7,depth)*(1-smoothstep(22,48,depth));
    }
}
