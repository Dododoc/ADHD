Shader "UpperProjection/ThoughtGrainFormation"
{
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend One One
            BlendOp Max
            ColorMask RGBA
            HLSLPROGRAM
            #pragma target 4.5
            #pragma multi_compile_local __ TRACED_THOUGHT
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            StructuredBuffer<uint> _Grains;
            StructuredBuffer<float2> _Sources;
            int _SourceCount, _Plate, _GrainStride;
            sampler2D _RibbonChannels;
            int _BaseGrains;
            float4 _Moment, _Pointer, _Wake[6], _Travel[6];
            static const float2 size = float2(1920,1080);
            static const float2 aspect = float2(1.7777778,1);
            static const float tau = 6.2831853;

            struct Dot { float4 pos : SV_POSITION; float2 disk : TEXCOORD0; float3 ink : TEXCOORD1; };

            uint mixBits(uint n)
            {
                n ^= n >> 16; n *= 0x7feb352du; n ^= n >> 15; n *= 0x846ca68bu; return n ^ (n >> 16);
            }
            float random01(uint n) { return (n & 0x00ffffffu) / 16777216.0; }
            float4 unpackBytes(uint v)
            {
                return float4(v & 255u, (v >> 8) & 255u, (v >> 16) & 255u, v >> 24) / 255.0;
            }

            // A stationary contour and a replenishing stream share the same material.
            void liftGrains(float2 uv, float m, float time, float3 seed, float speed, float height,
                float bend, inout float2 offset, inout float light)
            {
                float fold = sin(uv.y*13-time*speed*6.5+.5*sin(uv.x*9));
                offset.x += m*bend*.13*fold;
                offset.y += m*height*.026*sin(uv.y*16-time*speed*7);
                if (seed.x < .17 && m > .015)
                {
                    float p = frac(time*speed*(.68+.35*seed.y)+seed.z);
                    float alive = smoothstep(0,.15,p)*(1-smoothstep(.61,1,p));
                    offset.y += m*height*.73*p;
                    offset.x += m*bend*p*(.62*sin(p*tau+uv.y*5)+seed.y-.5);
                    light *= lerp(1,alive*.81,m);
                }
            }

            void animate(float2 uv, float4 mask, float3 seed, float t, inout float2 offset, inout float light)
            {
                float m=mask.x, a=mask.y, phase=tau*seed.z;
                light *= 1 + .023*sin(phase+t*(.47+.62*seed.y));

                if (_Plate == 8 || _Plate == 9) // campfire and coiling smoke
                {
                    bool fire = _Plate == 8;
                    liftGrains(uv,m,t,seed,fire ? .29 : .16,fire ? .095 : .15,fire ? .019 : .034,offset,light);
                    if (fire) light *= 1+m*(.053*sin(t*3.0+uv.y*16)+.032*sin(t*4.7+uv.x*26));
                    else offset += a * float2(.0009*sin(t*.51+uv.y*8),.0016*sin(t*.38+uv.x*9));
                }
                else if (_Plate == 4 || _Plate == 10 || _Plate == 12) // chimney, tea and soup
                {
                    liftGrains(uv,m,t,seed,.19,_Plate==4 ? .076 : .042,.008,offset,light);
                    if (_Plate != 4) light *= 1+a*(.07+.055*sin(t*1.6+uv.x*12));
                }
                else if (_Plate == 6) return; // Carbonation and the lamp have their own local rigs.
                else if (_Plate == 7) // lantern light and a small updraft
                {
                    liftGrains(uv,m,t,seed,.23,.036,.003,offset,light);
                    light *= 1 + a*.21*sin(t*2.5+sin(t*3.2));
                }
                else if (_Plate == 11) // speaker display and hovering notes
                {
                    float axis=.386+(uv.x-.34)*.23;
                    float beat=sin(floor(uv.x*67)*1.8+t*4.2);
                    offset.y += m*(uv.y-axis)*.24*beat + a*.010*sin(t*1.6+uv.x*13);
                    light *= 1 + m*.23*beat;
                }
                else if (_Plate == 13) // moon reflected on the water
                {
                    offset.x += m*.0016*sin(uv.y*90-t*.92);
                    light *= 1 + m*.105*sin(t*1.15+uv.y*106+uv.x*13);
                }
                else if (_Plate == 5) // Light at the wick stays inside the fixed lantern.
                    light *= 1+a*.038*sin(t*1.18+.4*sin(t*.73));
                else if (_Plate == 3) // short notification pulse
                {
                    float pulse=pow(saturate(.5+.5*cos(t*2)),9);
                    offset.x += m*pulse*.0032*sin(t*32);
                    light *= 1+a*pulse*.32;
                }
                else if (_Plate == 2) // signs pendulate from their chains
                    offset.x += (m*(.90-uv.y)+a*(.66-uv.y))*.011*sin(t*1.3+uv.x*1.1);
                else if (_Plate == 1) // pen glint, loose slips
                {
                    light *= 1+m*.36*pow(saturate(.5+.5*cos(uv.x*18-t*2.4)),7);
                    offset += a*float2(.004*sin(t*.8+uv.y*7),.010*sin(t*.73+uv.x*11));
                }
                else // reflections on the meat tray
                    light *= 1+m*.24*pow(saturate(.5+.5*cos(uv.x*15+uv.y*4-t*1.35)),10);
            }

            #include "ThoughtObjectActing.hlsl"

            // Each plate stores coverage, a centreline, and optical cross sections
            // of the exposed artwork. Hidden portions were woven between the visible
            // cross sections in strand coordinates, so furniture never enters the flow.
            float4 channelSample(float x,float y)
            {
                float2 cell=float2(_Plate%4,_Plate/4);
                float2 pixel=cell*float2(384,416)+float2(x,y);
                return tex2Dlod(_RibbonChannels,float4(pixel.x/1536,1-pixel.y/1664,0,0));
            }
            float4 channelAt(float2 uv)
            {
                return channelSample(clamp(uv.x*384,.5,383.5),clamp((1-uv.y)*216,.5,215.5));
            }
            float4 profile(float x,uint lane)
            {
                return channelSample(clamp(x*384,.5,383.5),217.5+2*lane);
            }
            float travelTime(float t)
            {
                float clock=max(0,t-.65);
                return clock-.88*(1-exp(-clock/.88));
            }
            void carryRibbon(float2 home,float4 mask,uint rig,float t,inout float light)
            {
                uint role=rig&255u;
                bool lakeRibbon=_Plate==13 && role>=15u && role<=17u;
                if(role!=0u && !lakeRibbon)return;
                float4 map=channelAt(home);
                float source=map.r*map.g;
                if(_Plate==9)source*=1-smoothstep(.055,.17,mask.r);
                if(lakeRibbon)source=1;
                light*=1-source*smoothstep(0,.071,travelTime(t)*.058);
            }
            void incomingFibre(uint id,float3 seed,float t,out float2 uv,out float4 ink,out float light)
            {
                uint lane=id/24576u, column=id%384u, row=(id/384u)%64u;
                float u=(column+.15+.70*seed.x)/384.0;
                float clock=travelTime(t);
                float rise=smoothstep(0,2.3,clock);
                // The grains drift with the current while the faster crest overtakes them.
                float drift=lane==1u ? .022 : (lane==2u ? .016 : .019);
                float along=u+drift*clock;
                float4 src=profile(u,lane);
                float4 fibre=channelSample(column+.5,224.5+64*lane+row);
                // A grain traces a small orbit while a crest passes through many
                // neighbouring grains. All rows keep a material coordinate and pigment.
                float family=(float)(row%3u)-1;
                float strand=(row+.5)/64.0-.5;
                float bias=.17*family+.13*strand;
                float phaseOffset=lane*1.91+_Plate*.63;
                float rate=lane==1u ? .084 : (lane==2u ? .069 : .078);
                float phase=12.56637*(along-rate*clock)+phaseOffset+bias;
                float swell=6.283185*(along-.059*clock)+.76*phaseOffset-.52*bias;
                float s,c,ls,lc;
                sincos(phase,s,c);
                sincos(swell,ls,lc);
                float amp=(lane==1u ? .027 : (lane==2u ? .022 : .030))*rise;
                float height=amp*(s+.12*sin(2*phase-.53)+.37*ls);
                float slope=amp*(12.56637*(c+.24*cos(2*phase-.53))+2.32478*lc);
                float2 normal=normalize(float2(-.5625*slope,1));
                float thickness=(fibre.r-.5)*.28*(1+rise*(.16*c+.055*lc));
                float orbit=rise*(.006*c+.0028*lc);
                float x=frac(along+orbit+.5625*normal.x*thickness);
                // The traced incline is linear. Reconstruct it from its endpoints
                // instead of translating 8-bit height steps across a projector.
                float base=lerp(profile(0,lane).g,profile(1,lane).g,x);
                float2 srcLeft=profile(u-.0104,lane).rg;
                float2 srcRight=profile(u+.0104,lane).rg;
                float2 smoothSource=.50*src.rg+.25*(srcLeft+srcRight);
                // Keep the picture's overall incline and gradually free the sheet
                // from the photographed stationary bends as the living swell forms.
                float top=base*1.7-.35+(smoothSource.x-smoothSource.y)*1.7*(1-.56*rise);
                top+=height+normal.y*thickness+.00053*(seed.y-.5);
                uv=float2(x,1-top);
                ink=float4(fibre.gba,.24+.41*seed.x);
                float open=channelAt(uv).a;
                // The low foreground sheet crosses the foot of the composition.
                // Closer to the subject the strand blends into its natural overlap.
                if(lane==1u && _Plate<14) open=lerp(open,1,smoothstep(.73,.88,top)*.88);
                light=smoothstep(0,.071,clock*.058)*open;
                light*=seed.z<src.b ? .98+.11*seed.y : 0;
            }
            #if defined(TRACED_THOUGHT)
            #include "ThoughtSoftCurrent.hlsl"
            #include "ThoughtSoftFeline.hlsl"
            #include "ThoughtSoftRamen.hlsl"
            #endif
            float2 perturb(float2 uv, float3 seed)
            {
                float2 delta=(uv-_Pointer.xy)*aspect;
                float distance=length(delta);
                float2 dilation=delta/max(distance,.004);
                float2 side=float2(-dilation.y,dilation.x);
                float envelope=1-smoothstep(0,_Pointer.w,distance);
                float2 push=(dilation*(.009+.011*seed.x)+side*(seed.y-.5)*.014)*envelope*_Pointer.z;
                [unroll] for (int i=0;i<6;i++)
                {
                    float2 travel=_Travel[i].xy*aspect;
                    float2 relative=(uv-_Wake[i].xy)*aspect;
                    float h=saturate(-dot(relative,travel)/max(.000001,dot(travel,travel)));
                    float2 nearest=relative+h*travel;
                    float wake=(1-smoothstep(0,max(.001,_Wake[i].w),length(nearest)))*_Wake[i].z;
                    push += wake*travel*.13*(.55+seed.y);
                }
                return push/aspect;
            }

            Dot vert(uint corner : SV_VertexID, uint id : SV_InstanceID)
            {
                uint bits=mixBits(id+17u);
                float3 seed=float3(random01(bits),random01(mixBits(bits+71u)),random01(mixBits(bits+131u)));
                float t=_Moment.x;
                float2 home,offset=0;
                float light=1, pointerWeight=1;
                float4 colour,mask=0;
                #if !defined(TRACED_THOUGHT)
                if(id>=(uint)_BaseGrains){
                    incomingFibre(id-(uint)_BaseGrains,seed,t,home,colour,light);
                    if(light<.001){
                        Dot hidden=(Dot)0; hidden.pos=float4(3,3,0,1); return hidden;
                    }
                }else
                #endif
                {
                    uint word=id*(uint)_GrainStride;
                    uint packed=_Grains[word];
                    home=float2(packed & 65535u,packed >> 16)/65535.0;
                    colour=unpackBytes(_Grains[word+1]);
                    mask=unpackBytes(_Grains[word+2]);
                    uint rig=0u;
                    if(_GrainStride==4)rig=_Grains[word+3];
                    uint role=rig&255u;
                    #if defined(TRACED_THOUGHT)
                    if (role>=128u && role<=143u) softCurrent(home,rig,seed,t,offset,light);
                    else if (_Plate==14) softFeline(home,rig,mask,seed,t,offset,light);
                    else softRamen(home,rig,mask,seed,t,offset,light);
                    #else
                    if(role<40u || role>=80u)animate(home,mask,seed,t,offset,light);
                    if(_GrainStride==4){
                        objectPerformance(home,rig,mask,seed,t,offset,light);
                        if(_Plate==13 && role==3u)pointerWeight-=((rig>>8)&255u)/255.0;
                    }
                    carryRibbon(home,mask,rig,t,light);
                    #endif
                }
                float2 destination=home+offset;
                float2 origin=_Sources[bits % (uint)_SourceCount];
                float start=.46*seed.y+.28*length((destination-origin)*aspect);
                float f=smoothstep(start,start+1.65+1.18*seed.x,t);
                float2 uv=lerp(origin,destination,f);
                float arc=4*f*(1-f);
                float2 dir=(destination-origin)*aspect;
                uv+=arc*float2(-dir.y,dir.x)/aspect*(.07+.16*(seed.z-.5));
                uv+=arc*.033*(seed.xy-.5);
                uv+=perturb(uv,seed)*smoothstep(.12,.83,f)*pointerWeight;
                float exit=smoothstep(0,1,_Moment.y);
                uv+=exit*exit*float2((seed.y-.5)*.028,.022+.025*seed.z);
                float reveal=smoothstep(.06,.62,f+.05*seed.z)*(1-exit);
                if (_Moment.z>.5)
                {
                    // Let the lowest particles leave first. The same coordinates continue
                    // across the seam onto the lower picture before its first moving frame.
                    float delay=.15*uv.y+.16*seed.z+.045*sin(7*uv.x);
                    float fall=saturate((_Moment.y-delay)/(.81-delay*.45));
                    float swing=sin(fall*3.14159);
                    uv.x+=swing*(.033*sin(8*uv.y+seed.x*4)+.017*(seed.z-.5));
                    uv.y-=fall*fall*(1.22+.27*seed.y);
                    reveal=smoothstep(.06,.62,f+.05*seed.z)*(1-smoothstep(.70,.99,fall));
                }
                float2 quad=float2(corner==1 || corner==2 || corner==4 ? 1 : -1,
                                    corner==2 || corner==4 || corner==5 ? 1 : -1);
                float radius=lerp(.91,2.45,colour.w)*(.92+.12*mask.w);
                #if defined(TRACED_THOUGHT)
                radius *= 2.15;
                #endif
                uv+=quad*radius/size;
                if (_Moment.z>.5) uv.y=.5+.5*uv.y;
                Dot o;
                o.pos=float4(uv*2-1,0,1);
                #if UNITY_UV_STARTS_AT_TOP
                    o.pos.y = -o.pos.y;
                #endif
                o.disk=quad;
                o.ink=saturate(colour.rgb*(.91+.18*seed.x)*light)*reveal;
                return o;
            }

            float4 frag(Dot i) : SV_Target
            {
                float r=length(i.disk);
                #if defined(TRACED_THOUGHT)
                float innerRadius=2.15*r;
                float core=1-smoothstep(.42,1,innerRadius);
                float glow=.24*pow(saturate(1-r),1.55);
                float3 c=i.ink*max(core,glow*float3(1,.83,.62));
                #else
                float coverage=1-smoothstep(.43,1,r);
                float3 c=i.ink*coverage;
                #endif
                #ifndef UNITY_COLORSPACE_GAMMA
                    c=GammaToLinearSpace(c);
                #endif
                return float4(c, _Moment.z>.5 ? saturate(max(c.r,max(c.g,c.b))*2.4) : 1);
            }
            ENDHLSL
        }
    }
}
