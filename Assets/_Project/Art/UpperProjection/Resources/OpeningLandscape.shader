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

        float4 _Passage, _Voices, _Eye;
        float _UpperMind, _FlowArbor;
        float4 _MindResponse; // pace, spread, number of completed answers, continuous pulse clock
        float3 _TravelEye, _TravelRight, _TravelUp, _TravelForward;
        float4 _RootTrail[25], _Growth, _ShootRoot;
        float3 _ShootAxis, _ShootSide;
        float _HabitatReveal, _RadialArbor, _RadialPixel, _RadialFront[24], _WholeWall;
        float2 PathOffset(float z)
        {
            float f=saturate(z/_Growth.z)*_Growth.w;
            int i=(int)f;
            return lerp(_RootTrail[i].xy,_RootTrail[min(i+1,24)].xy,frac(f))
                *(1-smoothstep(_Growth.z,2.72,z));
        }
        // A stable tint per deposited grain keeps a growing limb in the same colour family.
        float3 MindPigment(int layer,int route,float grain)
        {
            float3 umber=float3(55,48,42), copper=float3(119,99,82);
            float3 amber=float3(182,147,116), honey=float3(211,187,160);
            float3 linen=float3(226,220,209);
            float3 pigment;
            if(layer==0)
                pigment=lerp(honey,linen,grain);
            else if(layer==3)
                pigment=lerp(umber,copper,grain*.67);
            else
            {
                float family=frac(route*.381966+.17);
                if(family<.42) pigment=lerp(umber,copper,.22+.72*grain);
                else if(family<.80) pigment=lerp(copper,amber,.26+.74*grain);
                else pigment=lerp(amber,linen,.12+.76*grain);
            }
            float3 srgb=.94*pigment/255.0;
            #if defined(UNITY_COLORSPACE_GAMMA)
                return srgb;
            #else
                return GammaToLinearSpace(srgb);
            #endif
        }
        float3 OpeningPigment(int layer,int route,float grain)
        {
            float3 deep=float3(12,26,44);       // #0c1a2c
            float3 navy=float3(20,40,65);       // #142841
            float3 night=float3(41,58,83);      // #293a53
            float3 blue=float3(71,91,124);      // #475b7c
            float3 slate=float3(92,99,119);     // #5c6377
            float3 mauve=float3(143,130,134);   // #8f8286
            float3 rose=float3(212,184,178);    // #d4b8b2
            float3 brick=float3(178,75,52);     // #b24b34
            float3 orange=float3(248,139,50);   // #f88b32
            float3 apricot=float3(233,158,108); // #e99e6c
            float3 peach=float3(234,197,182);   // #eac5b6
            float3 spark=float3(247,247,246);   // #f7f7f6

            float family=frac(route*.381966+.17);
            float3 pigment;
            if(layer==0)        // The original central point is the lightest landmark.
                pigment=grain>.89 ? spark : lerp(apricot,peach,grain);
            else if(layer==3)   // Receding loose dust.
                pigment=grain<.36 ? deep : (grain<.77 ? navy : slate);
            else if(family<.46)
                pigment=grain<.17 ? night : (grain<.76 ? blue : slate);
            else if(family<.66)
                pigment=grain<.68 ? mauve : rose;
            else
                pigment=grain<.22 ? brick : (grain<.66 ? orange : (grain<.91 ? apricot : peach));

            float3 srgb=pigment/255.0;
            #if defined(UNITY_COLORSPACE_GAMMA)
                return srgb;
            #else
                return GammaToLinearSpace(srgb);
            #endif
        }

        struct Grain {
            float3 p:POSITION;
            float2 corner:TEXCOORD0;
            float4 branch:TEXCOORD1;
            float4 grain:TEXCOORD2;
            float3 travel:TEXCOORD3;
        };
        struct Ink {
            float4 pos:SV_POSITION;
            float2 corner:TEXCOORD0;
            float3 light:TEXCOORD1;
            float softness:TEXCOORD2;
        };

        Ink Vert(Grain g)
        {
            float t=_Passage.x, release=_Passage.y;
            int layer=(int)g.branch.x, route=(int)g.branch.y;
            float birth=g.branch.z, shade=g.branch.w, grain=g.grain.y;
            float2 metric=float2(_Eye.w,1);
            float3 p=g.p;
            if(layer==6)
            {
                float3 normal=cross(normalize(_ShootAxis),_ShootSide);
                float fan=lerp(.76,1.18,frac(_ShootRoot.w*7.13));
                p=_ShootRoot.xyz+g.p.x*_ShootAxis+g.p.y*_ShootSide*fan+g.p.z*normal;
                birth+=_ShootRoot.w;
            }
            else if(_RadialArbor<.5) p.xy+=PathOffset(p.z);
            // Both sides of a joint see the same deformation. Close thoughts gather
            // into a narrower clearing; spreading thoughts leave air between the folds.
            if(_UpperMind>.5 && _MindResponse.z>=1 && layer!=4)
            {
                float spread=2*_MindResponse.y-1;
                float reach=smoothstep(.05,1.15,length(p));
                p.xy*=1+spread*reach*float2(.26,.17);
            }
            float orbit=6.283*grain;
            // Project from the travelling eye before applying attention, so a gaze touches the visible fibre.
            float3 ray=p-_TravelEye;
            float z=dot(ray,_TravelForward);
            float2 plane=float2(dot(ray,_TravelRight),dot(ray,_TravelUp));
            float focal=.89*lerp(1,.68,_WholeWall);
            float2 guess=.5+focal*plane/(max(.16,z)*metric);
            float2 gap=(guess-_Eye.xy)*metric;
            float nearby=(1-smoothstep(.025,.37,length(gap)))*_Eye.z*step(.1,z);
            bool radialLimb=layer==5 && _RadialArbor>.5;
            float attention=_Voices[route%3];
            float age=t-birth+nearby*attention*1.05;
            // The old passage unfolds only after the viewer has seen the shoot take direction.
            if(layer>=1 && layer<=3) age=t-(3.75+.68*birth)+nearby*attention*.42;
            if(layer>=4) age=t-birth;
            if(radialLimb) age=(_RadialFront[clamp(route,0,23)]-birth)*3.2;
            // Unborn grains are invisible until wake starts. Once released they
            // can join the waterfall regardless of age, so keep that path intact.
            [branch] if(_FlowArbor>.5 && release<0 && layer!=4 && age<=(radialLimb ? -.035 : -.55))
            {
                Ink hidden=(Ink)0;
                hidden.pos=float4(2,2,0,1);
                return hidden;
            }
            float settle=smoothstep(-.2,.85,age);
            float wake=smoothstep(-.55,.28,age);
            if(layer==6 || radialLimb) { wake=smoothstep(-.035,.085,age); settle=smoothstep(-.05,.16,age); }
            float beat=.5+.5*cos(8*p.z-2.2*t+route*.8);
            if(_UpperMind>.5 && layer!=4)
            {
                // Follow the fibre out from the shared nucleus. Integrating this
                // clock across choices keeps each moving glint on its own strand.
                float travel=radialLimb ? length(g.p)*4.6 : g.p.z*6.8;
                beat=.5+.5*cos(travel-2.2*_MindResponse.w+route*.53);
            }
            float pulse=beat*beat*beat;
            if(layer==4)
            {
                // Keep each word in the volume, facing the traveller; offset its anchor, never its strokes.
                // Typeset after projection so a line stays readable while the eye passes its anchor.
            }
            else if(radialLimb)
            {
                // Newly deposited fibres stay joined at their forks as the grain breathes.
                float rooted=smoothstep(0,.105,length(g.p));
                p+=rooted*(.0022*g.travel*sin(orbit+t*.71)
                    +.0018*float3(sin(p.y*7+t*.45),cos(p.z*6-t*.38),0));
            }
            else if(layer!=6 && !(_RadialArbor>.5 && layer==0))
            {
                float3 eddy=float3(cos(orbit+t*.46),sin(orbit*2+t*.36),sin(orbit-t*.53));
                p+=(1-settle)*(.025+.09*grain)*eddy*(layer==0 ? .14 : 1);
                float speed=lerp(.45,1.35,grain);
                float drift=sin(orbit+speed*t);
                p+=g.travel*((layer==3 ? .14 : .013)*drift+.018*pulse*(layer==1));
                p+=.006*float3(sin(p.y*7+t*.45),cos(p.z*6-t*.38),sin(p.x*5+t*.4));
                if(layer==1)
                {
                    float extension=nearby*attention*(.16*(1-settle)+.055*pulse);
                    p+=g.travel*extension;
                    p-=(_TravelRight*gap.x+_TravelUp*gap.y)*max(.1,z)*nearby*attention*.18;
                }
            }
            if(layer==5)
            {
                // Loose grains stream towards the moving tip before settling into its fork.
                float arrive=1-smoothstep(-.30,.20,age);
                p.z-=.13*arrive;
                p.xy+=arrive*.045*float2(cos(orbit+t*2),sin(orbit+t*2));
            }
            ray=p-_TravelEye;
            z=dot(ray,_TravelForward);
            float lens=focal/max(.12,z);
            float2 uv=.5+lens*float2(dot(ray,_TravelRight),dot(ray,_TravelUp))/metric;
            if(layer==4)
            {
                // Keep the inscription near its fibre; soft bounds leave room for both lines.
                float2 label=.5+float2(.17,.24)*clamp((uv-.5)*2,-1,1);
                label.y-=.15*smoothstep(12,16,t);
                uv=label+float2(g.travel.x/metric.x,g.travel.y+.003*sin(t*.75+birth));
            }
            float depthInk=smoothstep(.10,.28,z)*lerp(1,.42,smoothstep(1.8,6,z));
            float light=shade*depthInk*wake*(.76+.47*pulse+.28*nearby);
            if(_UpperMind>.5 && layer!=4)
                light*=1+(_MindResponse.x-.5)*(.72*pulse-.14);
            if(layer==2) light*=1+.68*smoothstep(9,15,t);
            if(layer==5) light*=1+.6*exp(-7*abs(age));
            if(layer==0) light*=1-smoothstep(1.3,3.2,release);
            if(layer==4) light=.90*smoothstep(0,.38,age)*(birth>14 ? 1 : 1-smoothstep(3.18,3.78,age));
            float radius=clamp(.00131*g.grain.x*lens,.00066,.0055);
            if(layer==4) radius=.043*g.travel.z;
            if(layer==2) radius*=1+.38*smoothstep(10,15,t);
            if(layer==5 || layer==6 || layer==1)
                radius=clamp(.00126*g.grain.x*lens,.00043,.00275);
            if(radialLimb){
                float rootDistance=length(g.p.xy);
                float taper=1+.31*(1-smoothstep(.08,.7,rootDistance));
                radius=max(.72*_RadialPixel,clamp(.00195*g.grain.x*lens*taper,.00058,.0032));
                light*=1.12;
                if(_FlowArbor>.5)
                {
                    float stem=smoothstep(.002,.042,rootDistance);
                    radius*=lerp(.52,1,stem);
                    light*=lerp(.38,1,stem);
                }
            }
            float softness=1-smoothstep(.18,.63,z);
            // During the survey there is no flow into the lower plate yet.
            [branch] if(release<0 && _FlowArbor>.5 && layer!=4)
            {
                uv=clamp(uv,-.4,1.4)+g.corner*radius/metric;
                Ink early;
                early.pos=float4(uv*2-1,0,1);
                #if UNITY_UV_STARTS_AT_TOP
                    early.pos.y=-early.pos.y;
                #endif
                early.corner=g.corner;
                early.light=MindPigment(layer,route,grain)*saturate(light)*(1-_HabitatReveal);
                early.softness=softness;
                return early;
            }
            // Only material approaching the far knot survives the dive; its grains carry the flow onward.
            float distanceToKnot=distance(g.p,float3(.19,.08,2.72));
            float carry=smoothstep(2.0+.28*grain,4.55+.38*grain,release);
            float handoff=(1-smoothstep(.28,1.6,distanceToKnot));
            float bend=sin(p.z*3+orbit+t*.35);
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
            float surfaceLight=(.18+.53*grain)*lerp(1,.46+.67*depth,spill);
            float cycleEdge=smoothstep(0,.06,drop)*(1-smoothstep(.95,1,drop));
            surfaceLight*=lerp(1,(.13+.87*cycleEdge)*(.89+.52*sin(splash*3.14159)),spill);
            if(layer==4)
            {
                light*=1-smoothstep(1.6,3.4,release);
            }
            else
            {
                // Far and behind-camera grains join after the gathering flow has crossed the lens.
                // Bound their departure point to avoid full-screen jumps across the near plane.
                uv=lerp(clamp(uv,-.4,1.4),to,carry)+arc;
                light=lerp(light*(1-carry*(1-handoff)),surfaceLight,carry*(handoff+(1-handoff)*carry));
                radius=lerp(radius,.00091*g.grain.x,carry);
            }
            float2 footprint=radius.xx;
            footprint.y*=1+spill*(.65+4.2*travel*travel)*(1-smoothstep(0,.22,splash))*step(.66,id);
            uv+=g.corner*footprint/metric;
            Ink o;
            o.pos=float4(uv*2-1,0,1);
            #if UNITY_UV_STARTS_AT_TOP
                o.pos.y=-o.pos.y;
            #endif
            o.corner=g.corner;
            float3 pigment=1;
            if(_RadialArbor>.5 && layer!=4)
                pigment=_UpperMind>.5 ? MindPigment(layer,route,grain) : OpeningPigment(layer,route,grain);
            o.light=pigment*saturate(light)*(1-_HabitatReveal);
            o.softness=softness*(1-carry);
            return o;
        }
        half4 Frag(Ink i):SV_Target
        {
            half3 result=i.light*(1-smoothstep(lerp(.40,.09,i.softness),1,length(i.corner)));
            return half4(result,1);
        }
        ENDHLSL
    } }
}
