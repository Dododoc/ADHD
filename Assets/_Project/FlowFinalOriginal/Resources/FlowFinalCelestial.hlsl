// Motion 31, subtypes 10..19. All offsets are in the path's world metres.
void CelestialMotion(Grain g,float t,float eye,inout float3 p,inout float light)
{
    float mode=g.behaviour.y, group=g.behaviour.w;
    float2 pointUV=g.ellipse.zw;
    float z=mul(_HabitatVP,float4(p,1)).w;
    float nearFade=smoothstep(1.18,4.1,z);
    float farFade=1-smoothstep(15,34,z);
    float weather=sin(group+.48*t);
    if(mode==18)
    {
        float a=abs(group)+pointUV.x*11.7-.52*t;
        float crest=.5+.5*cos(a-.36*t+.53*pointUV.y);
        float sn,cs;
        sincos(a+.45*pointUV.y,sn,cs);
        float reach=group<0 ? .56 : .33;
        p+=reach*float3(.55*cs,sn,.71*cs);
        float sheen=pow(saturate(crest),8);
        float spark=smoothstep(.95,1,g.behaviour.z)*sheen;
        light*=(.65+.46*sheen+1.2*spark+.48*eye)*smoothstep(0,.16,min(pointUV.x,1-pointUV.x));
        nearFade=smoothstep(1.84,5.9,z);
        farFade=group<0 ? 1 : 1-smoothstep(19,33,z);
    }
    else if(mode==19)
    {
        // The near face rolls underneath the slowly drifting crown.
        float wind=abs(group)+pointUV.x*6.3-.22*t;
        float phase=wind*2.13-.14*t+pointUV.y*2.5;
        float wave=sin(wind+.34*sin(phase));
        float curl=sin(phase+.63*wave);
        p+=float3(.58*sin(.19*t+.31*group)+(.12+.29*pointUV.y)*curl,
                  .23*wave+.072*curl,.37*cos(wind)+.28*pointUV.y*wave);
        float rift=.5+.5*cos(wind-.17*t+.38*curl);
        float silver=rift*rift/(1+14*pointUV.y);
        light*=(.74+.35*rift+.65*silver*smoothstep(.88,1,g.behaviour.z)+.18*eye)
            *smoothstep(0,.17,min(pointUV.x,1-pointUV.x));
        nearFade=smoothstep(2.4,8.2,z);
        farFade=1-smoothstep(14,36,z);
    }
    else if(mode==10)
    {
        float turn=pointUV.x;
        float tide=.54*sin(.32*t+turn)+.19*sin(.46*t+2*turn);
        float crest=.5+.5*cos(2*turn-.96*t+.22*sin(.72*p.z));
        p.x+=tide;
        p.y+=.18*cos(.45*t+turn+.38*pointUV.y);
        p.z+=.79*weather;
        light*=(.67+1.16*crest*crest+.41*eye)*smoothstep(1.7,4.8,z);
    }
    else if(mode==11)
    {
        float sn,cs;
        sincos(.23*t+.11*weather,sn,cs);
        p.xz+=float2(cs*pointUV.x-sn*pointUV.y,sn*pointUV.x+cs*pointUV.y)-pointUV;
        p+=float3(.72*weather,.25*cos(group+.32*t),.49*cos(group+.27*t));
        light*=.62+.29*weather+.46*eye;
    }
    else if(mode==12)
    {
        float a=group-.36*t;
        float sheen=pow(saturate(.5+.5*cos(3*a+.69*pointUV.x)),6);
        p.x+=.95*sin(a);
        p.y+=.19*sin(a)+.15*cos(a+.62*pointUV.x);
        p.z+=.51*cos(a);
        light*=.28+.98*sheen+.62*eye;
    }
    else if(mode==13)
    {
        float wave=.5+.5*cos(1.24*pointUV.x-.88*t+group);
        float pulse=wave*wave*wave;
        float node=pointUV.y;
        p.y+=.27*weather;
        p.x+=.47*cos(.37*t+group);
        light*=lerp(.43+.87*pulse,.88+.74*pulse,node)+.56*eye;
        farFade=1-smoothstep(11,23,z);
    }
    else if(mode==14)
    {
        float wind=3*pointUV.x+group-.61*t;
        float phase=pointUV.y+.67*wind;
        float crest=.5+.5*cos(wind+.63*sin(phase));
        p+=float3(.68*sin(wind)+.41*cos(phase),.37*sin(phase)+.39*crest,.42*cos(wind));
        light*=.64+.76*crest*crest+.31*eye;
    }
    else if(mode==15)
    {
        float wind=group+.32*t;
        float sn,cs;
        sincos(.083*sin(wind),sn,cs);
        p.xy+=float2(cs*pointUV.x-sn*pointUV.y,sn*pointUV.x+cs*pointUV.y)-pointUV;
        p+=float3(1.13*sin(wind),.57*cos(.49*t+group),.63*sin(wind*.63));
        float fire=pow(saturate(.5+.5*sin(1.52*t+group)),9);
        light*=.71+1.72*fire*saturate(.59-.55*pointUV.y)+.39*eye;
        // Leave a clear sun. The next basket should only emerge off the
        // axis of the previous one, after it has left the foreground.
        farFade=1-smoothstep(10,18,z);
    }
    else
    {
        // One slow rolling discharge. No full-screen flash or sharp cut.
        float surge=.5+.5*cos(.97*t+group);
        if(mode==16)
        {
            float trace=.5+.5*cos(.97*t+group-.49*pointUV.x);
            light*=(.025+1.29*pow(saturate(trace),10))*(1+.54*eye);
        }
        else
        {
            float life=frac(pointUV.y+t*(.24+.093*g.behaviour.z));
            p+=float3(-1.41*life+.55*weather,-10.7*life,.34*life);
            light*=smoothstep(0,.17,life)*(1-smoothstep(.58,1,life))*(.45+1.31*surge*surge+.38*eye);
        }
    }
    light*=nearFade*farFade;
}
