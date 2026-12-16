// Group phase is shared by neighbouring facets, strands and their reflections.
void KarstMotion(Grain g, float t, float eye, inout float3 p, inout float light)
{
    float mode=g.behaviour.y, phase=g.behaviour.w;
    float2 uv=g.ellipse.zw;
    float z=mul(_HabitatVP,float4(p,1)).w;
    if(mode==40)
    {
        // Only the light moves on a rigid calcite lip or prismatic face.
        float scan=5.8*uv.x+.43*uv.y+phase-1.62*t;
        float shine=smoothstep(.69,1,cos(scan+.39*sin(phase+.77*t)));
        light*=.72+shine*(.83+.46*eye);
    }
    else if(mode==41)
    {
        float crest=12.9*p.z+.7*p.x-2.33*t+.69*sin(3.11*p.x+.53*t);
        float band=sin(.47*p.z-.84*t+phase);
        p.y+=.017*cos(crest)+.023*band;
        float glint=smoothstep(.17,.99,cos(crest));
        light*=(.31+1.27*glint)*(.84+.17*band+.28*eye);
    }
    else if(mode==44)
    {
        // Reflect the tip in fine wind-driven crescents. The same world
        // crests break up the reflections from neighbouring strands.
        float fromTip=uv.x;
        float pulse=smoothstep(.43,1,sin(1.32*t+phase-2.1*(1-.52*fromTip)));
        float wave=15.4*p.z+.73*sin(3.9*p.x+.45*t)-1.72*t;
        float shine=smoothstep(.03,.98,cos(wave));
        p.y+=.011*sin(wave);
        p.x+=.043*uv.y*sin(.69*t+phase-.52)+.033*cos(.46*wave);
        light*=(.34+.9*pulse)*(.23+1.18*shine+.22*eye);
    }
    else if(mode==42)
    {
        // Short spillway. The speed increases below the rim, then the
        // individual grains dissolve into the next pool.
        float fall=frac(.97*t+uv.y+phase);
        p.y+=.338*(uv.y-fall*fall);
        light*=smoothstep(0,.15,fall)*(1-smoothstep(.79,1,fall));
    }
    else
    {
        float v=uv.x;
        float arc=v*v*uv.y;
        p.x+=.043*arc*sin(.69*t+phase-.52*v);
        p.z+=.029*arc*cos(.45*t+.75*phase-.72*v);
        float pulse=smoothstep(.43,1,sin(1.32*t+phase-2.1*v));
        light*=.63+.87*pulse+.37*eye;
    }
    // Keep the far chamber dark enough for the silhouettes to read.
    light*=smoothstep(1.4,3.4,z)*(1-smoothstep(13,35,z));
}
