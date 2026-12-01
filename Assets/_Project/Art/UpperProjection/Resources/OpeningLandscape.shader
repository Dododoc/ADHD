Shader "Hidden/UpperProjection/OpeningLandscape"
{
    SubShader { Pass {
        Cull Off ZWrite Off ZTest Always
        Blend One One
        BlendOp Max
        HLSLPROGRAM
        #pragma target 3.5
        #pragma vertex Vert
        #pragma fragment Frag
        #include "UnityCG.cginc"

        float4 _Seed, _Passage, _Voices, _Reach, _Eye, _Sweep;
        float _Bearings[16];
        struct Grain {
            float3 p:POSITION;
            float2 corner:TEXCOORD0;
            float4 branch:TEXCOORD1;
            float4 grain:TEXCOORD2;
        };
        struct Ink {
            float4 pos:SV_POSITION;
            float2 corner:TEXCOORD0;
            float light:TEXCOORD1;
            nointerpolation float filament:TEXCOORD2;
        };

        Ink Vert(Grain g)
        {
            float t=_Passage.x, release=_Passage.y;
            int layer=(int)g.branch.x, route=(int)g.branch.y;
            float age=max(0,t-1.25);
            float birth=g.branch.z, shade=g.branch.w, grain=g.grain.y;
            float attention=_Voices[route], explored=_Reach[route];
            float2 metric=float2(_Eye.w,1);
            float3 p=g.p;
            float extent=length(p.xy);
            // The growth front reaches a fork at exactly its parent's material age.
            float polar=frac(atan2(p.y,p.x+1e-7)*.15915494+1)*16;
            int sector=(int)floor(polar);
            float watered=lerp(_Bearings[sector],_Bearings[(sector+1)%16],frac(polar));
            float front=(.12*smoothstep(0,9.4,age)+.64*watered*smoothstep(0,2.4,age))
                       +.84*smoothstep(.03,2.1,release);
            float gather=smoothstep(birth-.095,birth+.050+.028*grain,front);
            float wake=smoothstep(birth-.13,birth-.065,front)*smoothstep(0,.85,age);
            // Loose grains travel around the local tangent before settling into the fibre.
            float orbit=grain*37.2+g.grain.z*17.6;
            float2 radial=p.xy/max(.001,extent);
            float2 tangent=float2(-radial.y,radial.x);
            float loose=1-gather;
            if(layer>0 && layer<5)
            {
                p.xy+=loose*((.022+.083*grain)*float2(cos(orbit+t*.47),sin(orbit+t*.51))
                           -radial*min(extent*.56,.095))
                      +tangent*sin(gather*3.14159)*(.016+.024*grain);
                p.z+=loose*.073*sin(orbit);
                wake*=lerp(.22,1,gather);
            }
            float tip=exp2(-380*(front-birth)*(front-birth));
            float3 drift=float3(sin(p.y*12+p.x*5+t*.41),cos(p.x*8-p.z*4+t*.33),sin(t*.24+p.x*6));
            float bend=sin(extent*9.3-t*.72+route*.70);
            p.xy+=drift.xy*extent*(.018+.019*attention);
            float2 eyeDelta=(_Eye.xy-_Seed.xy)*metric;

            p.z+=extent*(.052*bend+.068*attention);
            if(layer==2)
            {
                p.xy+=float2(-p.y,p.x)*(.19*sin(t*.29+extent*6+grain*2)+.26*(1-wake));
                p.z+=.040*sin(8*grain+extent*12+t*.43)*wake;
            }
            if(layer==3)
            {
                p.y+=.051*sin(p.x*4.1+t*.34+grain*2)+.036*bend;
                p.z+=.076*sin(p.x*4+grain*3-t*.27);
                wake*=smoothstep(4.8,10.4,age+.65*explored);
            }
            float yaw=.075*sin(t*.18);
            float cs=cos(yaw),sn=sin(yaw);
            p.xz=float2(p.x*cs+p.z*sn,-p.x*sn+p.z*cs);
            float retreat=lerp(1.51,.94,smoothstep(2,13,t));
            float lens=retreat/(1-.41*p.z);
            float2 uv=_Seed.xy+p.xy*lens/metric;
            float2 gap=(uv-_Eye.xy)*metric;
            float nearby=(1-smoothstep(.015,.29,length(gap)))*_Eye.z;
            uv+=nearby*(float2(-gap.y,gap.x)*.085+_Sweep.xy*.009)/metric;
            if(layer==3)
            {
                float opening=exp2(-18*gap.x*gap.x)*(.045+.115*attention)*_Eye.z;
                uv.y+=(grain>.51 ? 1 : -1)*opening;
            }

            float carry=smoothstep(.48+birth*.85,4.13+.76*grain,release);
            // A crest travels along each fold; its loose filaments spill over the
            // lip at staggered times. Grain identity persists into the vertical fall.
            float2 to=g.grain.zw;
            float id=frac(sin(dot(g.p.xy,float2(71.39,24.73))+grain*32.7)*4375.613);
            float fold=to.y-.48;
            float roll=release*1.30-to.x*8.4+fold*8;
            float surge=smoothstep(.4,3.2,release);
            to.y+=surge*(.109*sin(roll)+.043*sin(roll*1.82+to.x*2));
            to.x+=surge*(.035*cos(roll)+.019*sin(roll*.72+fold*7));
            float spill=smoothstep(3.25+1.35*id,6.65+1.1*id,release);
            float density=id>.74 ? 166 : 107;
            float lane=floor(g.grain.z*density+.5);
            float knot=frac(sin(lane*7.19)*659.73);
            // First fall starts from the lip, before continuous recycling begins.
            float clock=max(0,release-3.55-id*1.44)*(.43+.17*knot+.039*id)+.015*id;
            float drop=frac(clock), depth=frac(lane*.412+grain*.76);
            float lip=.85+.125*sin(lane*.069+release*.63)+.065*fold;
            float flood=smoothstep(6.65,13.9,release);
            float floorY=max(.052+.102*depth+.021*sin(lane*.13),lerp(-.21,1.17,flood)-.095);
            float stream=(lane+.52*(knot-.5)+.24*sin(lane*.37+release*.47)) / density;
            float spread=(id-.5)*(.003+.012*drop*drop);
            float linger=lerp(.13,.31,knot);
            float travel=saturate(drop/(1-linger));
            float splash=saturate((drop-1+linger)/linger);
            float2 falling=float2(stream+spread+.013*sin(lane*.07+drop*4.1)*drop,
                lerp(lip,min(lip,floorY),travel*travel));
            // Flecks lose momentum and run sideways on striking the receiving bed.
            falling.x+=splash*(id-.5)*(.046+.061*knot);
            falling.y+=sin(splash*3.14159)*(.009+.038*knot);
            to=lerp(to,falling,spill);
            float2 arc=4*carry*(1-carry)*float2((to.x-.50)*.20,(grain-.5)*.23+.08*bend);
            float light=shade*(.50+.56*saturate(.5+p.z))*(.92+.50*attention+.52*tip);
            if(layer==2) light*=.75+.25*cos(extent*16+grain*5-t*.41);
            if(layer==3) light*=.60+.5*nearby;
            if(layer==5) light*=1-carry;
            else
            {
                uv=lerp(uv,to,carry)+arc;
                light=lerp(light,(.18+.53*grain)*lerp(1,.46+.67*depth,spill),carry);
                // Dim new grains at the top and at impact when a column recycles.
                float cycleEdge=smoothstep(0,.06,drop)*(1-smoothstep(.95,1,drop));
                light*=lerp(1,(.13+.87*cycleEdge)*(.89+.52*sin(splash*3.14159)),spill);
            }
            light*=wake;
            float radius=.00101*g.grain.x*lens*(1+.22*nearby);
            if(layer==0)
            {
                uv=_Seed.xy;
                radius=lerp(.0108,.0024,smoothstep(1.35,4.3,t))*(1+.055*sin(t*2.1));
                light=smoothstep(0,.46,t)*(1-smoothstep(1.55,3.6,release));
            }
            if(layer==5) {radius*=.73; light*=gather*gather;}
            float2 footprint=radius.xx;
            if(layer>0 && layer<5)
            {
                footprint.y*=1+spill*(.65+4.2*travel*travel)*(1-smoothstep(0,.22,splash))*step(.66,id);
                footprint.x*=1-.17*spill;
            }
            if(layer==6)
            {
                float settle=smoothstep(birth-.04,birth+.73+.28*grain,t);
                float2 incoming=float2(cos(orbit+t*.39),sin(orbit+t*.46))*(.022+.041*grain);
                uv=_Seed.xy+(g.p.xy+incoming*(1-settle))/metric;
                footprint=(g.grain.x*.00119).xx;
                light=shade*lerp(.16,1,settle)*smoothstep(birth-.06,birth+.16,t)*(1-smoothstep(.2,3.1,release));
            }
            uv+=g.corner*footprint/metric;
            Ink o;
            o.pos=float4(uv*2-1,0,1);
            #if UNITY_UV_STARTS_AT_TOP
                o.pos.y=-o.pos.y;
            #endif
            o.corner=g.corner;
            o.light=saturate(light); o.filament=layer==5;
            return o;
        }
        half4 Frag(Ink i):SV_Target
        {
            half result=i.light*(i.filament>.5 ? 1 : 1-smoothstep(.38,1,length(i.corner)));
            return half4(result.xxx,1);
        }
        ENDHLSL
    } }
}
