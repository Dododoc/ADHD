// A common moving front reaches the canopy, then the air and the forest floor.
void WoodlandMotion(Grain g,float t,float eye,inout float3 p,inout float light)
{
    float mode=g.behaviour.y, phase=g.behaviour.w;
    float2 local=g.ellipse.zw;
    float z=mul(_HabitatVP,float4(p,1)).w;
    float front=.66*p.x+.49*p.z-1.32*t+.23*p.y+.47*sin(.64*p.z-.31*t);
    float pulse=smoothstep(.21,.99,sin(front));
    float trace=.5+.5*cos(1.37*p.z-1.7*p.x+.47*t+sin(front));
    light*=smoothstep(1.65,3.94,z)*(1-smoothstep(16,37,z));
    if(mode==30)
    {
        float ripple=sin(3.2*p.z+.89*p.x-1.67*t+.49*cos(2*front));
        p.y+=local.x*.028*ripple;
        p.x+=local.x*.061*cos(front);
        float caustic=smoothstep(.72,.99,trace+.10*ripple);
        light*=.26+.67*trace+pulse*(.68+caustic*(1.21+local.x))+.54*eye;
    }
    else if(mode==31)
    {
        float bend=phase+.88*t-5.3*local.x;
        float eddy=.63*t+.38*p.z+.37*sin(bend);
        p+=float3(.34*sin(eddy)+.31*cos(bend),.46*sin(bend)+.21*sin(eddy),.49*cos(eddy));
        float spark=smoothstep(.66,1,sin(3.9*t+phase+g.behaviour.z*6.283));
        light*=(.22+.63*pulse+.36*trace+.43*eye)*(.64+1.63*spark);
    }
    else if(mode>=33 && mode<=35)
    {
        // Camera travel is toward +Z, while each riffle flows down the
        // shelves toward -Z. Fade both ends before its seed wraps around.
        if(mode==34)
        {
            float u=frac(g.behaviour.z+t*(.43+.18*phase));
            p+=float3(local,-phase)*u;
            light*=smoothstep(0,.23,u)*(1-smoothstep(.65,1,u));
        }
        else if(mode==33)
        {
            p.x+=.014*sin(phase+.83*t);
        }
        float wave=sin(3.2*p.z+.83*p.x+1.34*t+.36*sin(1.9*p.x+.53*t));
        float wake=sin(7.1*p.z-1.25*p.x+2.57*t);
        p.y+=.008*wave+.003*wake;
        float sheen=smoothstep(.18,1,.72*wave+.28*wake);
        light*=.73+.43*sheen+.12*eye;
    }
    else
    {
        float sway=.14+.34*sin(front+.26*sin(phase+t))+.084*sin(1.8*t+phase);
        float flex=abs(local.x);
        p.x+=flex*(sway+.13*eye);
        p.y-=local.x*.58*sway*sway;
        p.z+=flex*.14*cos(front+.46*phase);
        light*=.47+.50*trace+pulse*(.79+.63*local.y)+.45*eye;
    }
}
