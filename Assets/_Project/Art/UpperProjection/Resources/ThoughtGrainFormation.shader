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
            #pragma multi_compile_local __ TRACED_THOUGHT EXHIBITION_COMPOSITION
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "../ThoughtFormationInk.hlsl"

            StructuredBuffer<uint> _Grains;
            StructuredBuffer<float2> _Sources;
            int _SourceCount, _Plate, _GrainStride;
            sampler2D _RibbonChannels;
            int _BaseGrains;
            float4 _Moment, _Pointer, _Wake[6], _Travel[6];
            float _SheetScale, _FullWall;
            float _DropSeconds;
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
                uint plate=(uint)max(0,_Plate);
                float2 cell=float2(plate&3u,plate>>2);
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
            #include "ThoughtParticleFlight.hlsl"
            #if defined(EXHIBITION_COMPOSITION)
            float _ThoughtGradeGain;
// Packed motion vectors use screen UV units. Rotation is solved in the oblique
// plane of the wheel or record so its silhouette stays attached to the chassis.
// Joint animation happens in camera-space XYZ before the common fly-through.
float2 poseSolid(uint rig, float t, float3 seed, float2 home, inout float depth, out float ink)
{
    uint role=rig&255u;
    float2 joint=(float2((rig>>8)&4095u,(rig>>20)&4095u)-2048)/2047;
    float3 p=float3((home-.5)*aspect*depth/1.96,depth);
    float act=smoothstep(3.0,5.22,t);
    ink=1;
    if (role==150u) ink=1.17;
    if (role==149u || role==150u)
    {
        float sway=sin(3.14159*act);
        p+=joint.x*float3(-.72*act,1.12*(act-1),-.15*act);
        if (role==150u) p.x+=.075*sway*sin(5*joint.x)*(1-joint.x);
    }
    else if (role>=151u && role<=154u)
    {
        float turn=smoothstep(3.10,5.06,t);
        if (role==151u || role==152u)
        {
            float lengthBelow=max(0,joint.x)*2.40;
            float angle=turn*(2.97+.42*sin(3.14159*turn)*joint.x+.09*joint.y);
            p.y+=lengthBelow*(1-cos(angle));
            p.z-=lengthBelow*sin(angle);
            if (role==152u)
            {
                // Date ink lifts from the curling leaf on individual trajectories.
                float k=smoothstep(3.86+.46*seed.z,5.64+.35*seed.y,t);
                p+=k*float3(.19+.57*seed.x,.14+.78*seed.y,-.18-.61*seed.z);
                ink=1-smoothstep(.44,1,k);
            }
        }
        else ink=smoothstep(.06,.64,turn);
    }
    depth=p.z;
    return flightProjection(p);
}

float2 actOnGrain(float2 home, uint rig, float t)
{
    uint role=rig&255u;
    float2 v=(float2((rig>>8)&4095u,(rig>>20)&4095u)-2048)/8192;
    float act=smoothstep(2.95,5.17,t);
    float reach=sin(act*3.141593);
    float2 p=home;
    if (role==146u) p+=act*float2(.067,.014);
    if (_Plate==4) p.x+=.20*(act-.48);
    if (role==133u || role==137u || role==139u || role==141u)
    {
        float flatten=role==133u ? .63 : (role==137u ? 3.3 : 1);
        float angle=role==133u ? -7.35*act : (role==137u ? -6.28*act :
                    (role==139u ? .52*reach : -.36*reach));
        float s,c;
        sincos(angle,s,c);
        p+=float2(v.x*(c-1)-v.y*flatten*s/aspect.x,
                  v.y*(c-1)+v.x*aspect.x*s/flatten);
    }
    else if(role==134u) p+=v*(act-1); // lift from the soup up to the sampled position
    else if(role==135u) p+=v*act+reach*.009*float2(sin(9*act),cos(9*act));
    else if(role==136u) p+=v*sin(18*act)*reach;
    else if(role==138u) p+=v*reach;
    else if(role==140u) p+=v*float2(sin(29*act)*reach,reach);
    else if(role==142u) p+=v*float2(sin(4.4*act+home.y*8)*act,act);
    else if(role==143u || role==144u) p+=v*reach;
    else if(role==145u) p+=v*act;
    return p;
}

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

            // The source files stop at their 16:9 borders. Let those last rows
            // of points come loose on separate paths, in the added side space.
            void featherContour(float2 home, float3 seed, float clock,
                                inout float2 target, inout float brightness)
            {
                float2 margin=(.5-abs(home-.5))*aspect;
                float edge=min(margin.x,margin.y);
                float width=.064+.024*seed.z+.013*sin(dot(home,float2(16,19)));
                float loose=1-smoothstep(0,width,edge);
                if (loose<=0) return;
                float angle=seed.x*tau+.26*sin(clock*.81+seed.y*5);
                float2 direction=float2(cos(angle),sin(angle));
                float2 normal=margin.x<margin.y ? float2(sign(home.x-.5),0) : float2(0,sign(home.y-.5));
                target+=loose*(direction*(.007+.084*seed.y*seed.y)+normal*.048*seed.z)/aspect;
                brightness*=1-loose*(.38+.43*seed.x);
            }

            Dot vert(uint corner : SV_VertexID, uint id : SV_InstanceID)
            {
                float lag = 0;
                bool trail = false;
                bool horizon = id >= (uint)_HorizonStart;
                #if defined(EXHIBITION_COMPOSITION)
                uint splinterStart = (uint)(_BaseGrains+_ThoughtTrailCount);
                bool splinter = !horizon && id >= splinterStart;
                trail = !horizon && id >= (uint)_BaseGrains && !splinter;
                float splinterSeed = 0;
                if (trail)
                {
                    uint extra = id - (uint)_BaseGrains;
                    uint group = extra / (uint)_ThoughtTrailSamples;
                    uint pick = mixBits(group+491u) % (uint)_ThoughtTrailSpacing;
                    id = min(group*(uint)_ThoughtTrailSpacing + pick,(uint)(_BaseGrains-1));
                    float stamp = (float)(extra % (uint)_ThoughtTrailSamples);
                    lag = _ThoughtFlight.w*(stamp+.46+.34*random01(mixBits(group)))/(float)_ThoughtTrailSamples;
                }
                else if (splinter)
                {
                    uint extra = id-splinterStart;
                    uint group = extra/(uint)_ThoughtSplintersPerGrain;
                    uint pick = mixBits(group+193u) % (uint)_ThoughtSplinterSpacing;
                    id = min(group*(uint)_ThoughtSplinterSpacing + pick,(uint)(_BaseGrains-1));
                    splinterSeed = random01(mixBits(extra+727u));
                }
                #endif
                uint bits=mixBits(id+17u);
                float3 seed=float3(random01(bits),random01(mixBits(bits+71u)),random01(mixBits(bits+131u)));
                float t=_Moment.x;
                bool wide=_SheetScale>0 && _SheetScale<.999;
                uint objectRole=256u; // moving ribbon, outside the packed object buffer
                float2 home,offset=0;
                float light=1, pointerWeight=1, flightVisibility=1, flightSize=1;
                float carry=0;
                float4 colour,mask=0;
                if (horizon)
                {
                    home=horizonGrain(seed,_ThoughtFlightAge,light);
                    colour=float4(1,.81,.61,.22+.28*seed.x);
                    pointerWeight=0;
                    #if defined(EXHIBITION_COMPOSITION)
                    light/=max(.5,_ThoughtGradeGain);
                    #endif
                }
                else
                #if !defined(TRACED_THOUGHT) && !defined(EXHIBITION_COMPOSITION)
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
                    objectRole=role;
                    // A portion of the farthest relief crosses both displays.
                    // Short-lived fragments and historical echoes never drop twice.
                    if (wide && role==156u && mask.x>.75 && !trail)
                        carry=smoothstep(.38,.95,seed.y);
                    #if defined(EXHIBITION_COMPOSITION)
                    if (splinter) carry=0;
                    if (_ThoughtFlight.x > 0)
                    {
                        float depthSpan = (rig & 128u) != 0u ? 48.0 : 22.0;
                        float depth = 4 + depthSpan*((_Grains[word+2] >> 8) & 65535u)/65535.0;
                        // GRN3 encodes the cropped horizon as a rigid shell at
                        // rest depth 38/48. Its highlights are now free grains.
                        if(wide && role==128u && (_Grains[word+2]&255u)==202u)
                        {
                            Dot hidden=(Dot)0; hidden.pos=float4(3,3,0,1); return hidden;
                        }
                        // The two traced scenes use a shallower authored backdrop.
                        // Extend only their distant layer, preserving the original
                        // projection and leaving the foreground rigs untouched.
                        if(wide && (_Plate==2 || _Plate==15) && role==128u)
                            depth+=7.4*smoothstep(20,35,depth);
                        float separated, visible;
                        float stampTime = _ThoughtFlightAge-lag;
                        float travel = flightTravel(stampTime);
                        float solidInk=1;
                        bool solid=role>=149u && role<=154u;
                        float2 posed=solid ? poseSolid(rig,stampTime,seed,home,depth,solidInk) : home;
                        light*=solidInk;
                        float released = wide ? wallRelease(depth,mask.w,seed.z,travel)
                                              : releasedTravel(depth,mask.w,seed.z,travel);
                        if (role==156u)
                        {
                            if (!wide) { Dot hidden=(Dot)0; hidden.pos=float4(3,3,0,1); return hidden; }
                            // Reveal distant reliefs behind the passing foreground,
                            // never all at once or as a rectangular source image.
                            light/=max(.6,_ThoughtGradeGain);
                            released=passingRelief(mask.x,stampTime,seed.z,travel,light);
                        }
                        if (splinter && released <= 0)
                        {
                            Dot hidden = (Dot)0;
                            hidden.pos = float4(3,3,0,1);
                            return hidden;
                        }
                        if (role >= 129u && role <= 145u) light /= max(.5,_ThoughtGradeGain);
                        if (_Plate == 14 && (role == 129u || role == 130u))
                        {
                            float weight = ((rig >> 8) & 255u)/255.0;
                            float beat = 6.283185*smoothstep(2.1,4.62,stampTime);
                            if (role == 129u)
                            {
                                // Rotate around the kitten's shoulder. The pads
                                // reach forward and turn back with the paw.
                                float rest=.5+.5*cos(beat);
                                float2 pivot=float2(.351,.477);
                                float2 arm=(posed-pivot)*aspect;
                                float sw,cw;
                                sincos(-.26*rest*weight,sw,cw);
                                posed=pivot+float2(cw*arm.x-sw*arm.y,sw*arm.x+cw*arm.y)/aspect;
                                depth+=weight*.33*rest;
                                float chest=1-smoothstep(.024,.104,length((home-float2(.295,.416))*float2(1,.56)));
                                posed.y+=.0036*chest*sin(3.14*stampTime);
                                float2 normal=float2((rig>>16)&255u,rig>>24)/127.5-1;
                                light*=1.1+.16*dot(normal,float2(sin(.75*travel),.55));
                            }
                            else
                                posed += weight*pow(saturate(.5-.5*cos(beat-.48)),3)*float2(.022,.005);
                        }
                        else if (role >= 132u && role!=156u && !solid)
                            posed=actOnGrain(home,rig,stampTime);
                        // Move gently while each layer is legible. Passing through a
                        // still-intact prop used to cut it off before it could separate.
                        float cameraRun=wide ? wallCameraRun(depth,travel) : travel;
                        float3 position=flyGrain(posed,depth,seed,cameraRun,released,wide,carry,separated,visible);
                        // A slight change of viewing angle reveals the two sides of relief props.
                        float shellOrigin=mask.x*48;
                        if ((rig & 128u) != 0u && shellOrigin>.1)
                            position.x+=(depth-shellOrigin)*.21*sin(.47*travel)*smoothstep(0,1.5,travel);
                        if (wide && position.z <= .066*depth)
                        {
                            Dot hidden=(Dot)0; hidden.pos=float4(3,3,0,1); return hidden;
                        }
                        if (trail)
                        {
                            // Only a sparse set of released grains leaves individual snapshots.
                            // Each snapshot is evaluated on that grain's path at an older time.
                            float onset = smoothstep(.016,.085,separated);
                            float fading = 1-smoothstep(0,_ThoughtFlight.w,lag);
                            visible *= onset*fading*.72;
                        }
                        else if (splinter)
                        {
                            // Each short-lived fragment inherits its original dot's colour and breakup time.
                            float lifetime = _ThoughtLifetime*lerp(.66,1.10,splinterSeed);
                            float pulse = smoothstep(.02,.32,separated)
                                * (1-smoothstep(.26*lifetime,lifetime,separated));
                            float angle = splinterSeed*tau;
                            float2 direction = float2(cos(angle),sin(angle));
                            float fling = _ThoughtBurst*(1-exp(-.85*separated))*lerp(.33,.79,seed.y);
                            position.xy += (wide ? .48 : 1)*fling*direction;
                            position.z += .12*fling*(splinterSeed-.5);
                            visible = pulse*lerp(.46,.86,seed.x)*smoothstep(.43,.97,position.z)
                                    *(wide ? .52*sqrt(saturate(depth/position.z)) : 1);
                        }
                        if (visible < .013)
                        {
                            Dot hidden = (Dot)0;
                            hidden.pos = float4(3,3,0,1);
                            return hidden;
                        }
                        offset = flightProjection(position)-home;
                        flightVisibility = visible;
                        flightSize = clamp(pow(depth/max(.61,position.z),.24),.84,1.65);
                    }
                    #elif defined(TRACED_THOUGHT)
                    if (role>=128u && role<=143u) softCurrent(home,rig,seed,t,offset,light);
                    else if (_Plate==14) softFeline(home,rig,mask,seed,t,offset,light);
                    else softRamen(home,rig,mask,seed,t,offset,light);
                    #else
                    if (role==156u)
                    {
                        if (!wide) { Dot hidden=(Dot)0; hidden.pos=float4(3,3,0,1); return hidden; }
                    }
                    else
                    {
                        if(role<40u || role>=80u)animate(home,mask,seed,t,offset,light);
                        if(_GrainStride==4){
                            objectPerformance(home,rig,mask,seed,t,offset,light);
                            if(_Plate==13 && role==3u)pointerWeight-=((rig>>8)&255u)/255.0;
                        }
                        carryRibbon(home,mask,rig,t,light);
                    }
                    #endif
                }
                float2 destination=home+offset;
                if (wide && !horizon)
                {
                    featherContour(home,seed,_Moment.w,destination,light);
                    #if !defined(EXHIBITION_COMPOSITION)
                    if (_Plate==6 && _ThoughtFlight.x>0)
                    {
                        // Retain the authored foam, lamp and moving ribbons. Assign
                        // depth in rest coordinates, so bubbles stay in their glass.
                        float z = 45-12*saturate(length((home-.5)*aspect));
                        float table = 1-smoothstep(.20,.43,home.y);
                        z = lerp(z,8+12*home.y,table);
                        float bottle = (1-smoothstep(.050,.074,abs(home.x-.616))) *
                                       (1-smoothstep(.69,.77,home.y));
                        z = lerp(z,13.4,bottle);
                        if (objectRole==1u || objectRole==8u || objectRole==9u) z=10.6;
                        if (objectRole==10u || objectRole==11u) z=14.4;
                        if (objectRole==256u) z=16+26*home.y;
                        float travel=flightTravel(_ThoughtFlightAge);
                        // This still has no secondary splinter buffer. Keep a
                        // sprinkling of the far tent visible through the handoff.
                        float loose=wallRelease(z,.5,seed.z,travel);
                        if (objectRole==156u)
                        {
                            z=4+48*(mask.y+256*mask.z)/257;
                            loose=passingRelief(mask.x,_ThoughtFlightAge,seed.z,travel,light);
                        }
                        float separated;
                        float3 p=flyGrain(destination,z,seed,wallCameraRun(z,travel),loose,
                                          true,carry,separated,flightVisibility);
                        destination=flightProjection(p);
                        flightSize=clamp(pow(z/max(.61,p.z),.24),.84,1.65);
                    }
                    #endif
                    if (_ThoughtFlight.x > 0)
                    {
                        // Fade each passing layer in place. Keep the perspective
                        // motion intact until the last visible point clears frame.
                        float remaining=_WallFlightSeconds-(_ThoughtFlightAge-lag);
                        flightVisibility*=lerp(smoothstep(.03,1.02+.96*seed.z,remaining),1,carry);
                    }
                }
                float2 origin=_Sources[bits % (uint)_SourceCount];
                if (_FullWall>.5) origin.y=.5+2*(origin.y-.5);
                float start=.46*seed.y+.28*length((destination-origin)*aspect);
                if (wide) start=min(start,1.1);
                float f=smoothstep(start,start+1.65+1.18*seed.x,t);
                float2 uv=lerp(origin,destination,f);
                float arc=4*f*(1-f);
                float2 dir=(destination-origin)*aspect;
                uv+=arc*float2(-dir.y,dir.x)/aspect*(.07+.16*(seed.z-.5));
                uv+=arc*.033*(seed.xy-.5);
                uv+=perturb(uv,seed)*smoothstep(.12,.83,f)*pointerWeight;
                float exit=smoothstep(0,1,_Moment.y);
                if (!horizon && _Moment.z<.5) uv+=exit*exit*float2((seed.y-.5)*.028,.022+.025*seed.z);
                float reveal=smoothstep(.06,.62,f+.05*seed.z)*(1-exit)*flightVisibility;
                float fallingLight=0;
                float flake=0;
                if (_Moment.z>.5)
                {
                    // Drag replaces the flight with a fall in wall units.
                    // Use fresh seeds: screen position must not dictate speed.
                    float3 wind=float3(random01(mixBits(bits+197u)),random01(mixBits(bits+311u)),
                                       random01(mixBits(bits+389u)));
                    float clock=_Moment.y*_DropSeconds;
                    float2 startUV=uv;
                    float lane=sin(8.7*uv.x+1.8*uv.y+.8*sin(6*uv.y));
                    float release=.06+.52*wind.y+.22*saturate(uv.y)+.12*lane;
                    float elapsed=max(0,clock-max(0,release));
                    float column=16.7*uv.x+1.8*uv.y+1.14*sin(4.5*uv.y+3.2*uv.x);
                    float speed=lerp(.32,.61,wind.x)+.056*sin(column+.8);
                    float drag=lerp(.40,.78,wind.z);
                    float fall=elapsed-drag*(1-exp(-elapsed/drag));
                    float depth=speed*fall;
                    float drift=1-exp(-1.12*fall);
                    float arcPhase=wind.y*tau;
                    float side=.031*sin(4.9*startUV.y+3.8*uv.x+.94*elapsed)
                              +.019*sin(8.4*uv.x-1.34*elapsed+lane)
                              +.013*sin(arcPhase+elapsed*2.4);
                    // Neighbours ride a shared curved draft. Unequal drag opens
                    // gaps in the folds again as they settle onto the picture.
                    float fold=.051*sin(column+.74*sin(1.23*clock)+.32*wind.y);
                    uv.x+=drift*(side+.028*lane+fold)+.012*fall*(wind.z-.5);
                    uv.y-=depth+drift*(.011*sin(arcPhase+1.4*elapsed)+.046*cos(column));
                    // A few deeper grains linger, but the film clears as they settle.
                    float edge=.5+.5*_FullWall-abs(startUV.y-.5);
                    float alive=smoothstep(0,.057,edge);
                    float dissolve=lerp(.37,.85,wind.z);
                    alive*=1-smoothstep(.01,dissolve,-uv.y-.5*_FullWall);
                    alive*=1-smoothstep(.66+.15*wind.x,1,_Moment.y);
                    fallingLight=smoothstep(0,.96,elapsed);
                    float shimmer=.89+.11*sin(arcPhase+elapsed*(1.15+wind.z));
                    float glimmer=lerp(.61,.91,wind.x)*shimmer;
                    flake=fallingLight*smoothstep(.77,.995,wind.z)*shimmer;
                    float sheen=fallingLight*(1-smoothstep(.02,.48,-uv.y));
                    light=lerp(light,glimmer,sheen*.80*smoothstep(.07,.32,light));
                    reveal=smoothstep(.06,.62,f+.05*seed.z)*flightVisibility*alive;
                }
                if (wide)
                {
                    // Keep the top and bottom of fast foreground objects from cutting
                    // off as a single line when the camera moves through them.
                    // The entire wall is centred on the flight axis. Only the old
                    // two-camera drop is centred on the bottom of the upper page.
                    float2 centre=float2(.5,_Moment.z>.5 && _FullWall<.5 ? 0 : .5);
                    float2 halfPage=float2(.5/_SheetScale,max(_FullWall,_Moment.z)>.5 ? 1 : .5);
                    float2 safe=(halfPage-abs(uv-centre))*aspect;
                    float border=min(safe.x,safe.y);
                    float edge=1-smoothstep(0,.055+.033*seed.y,border);
                    uv+=edge*.045*(seed.xy-.5)/aspect;
                    safe=(halfPage-abs(uv-centre))*aspect;
                    reveal*=smoothstep(0,.040+.025*seed.z,min(safe.x,safe.y));
                }
                float2 quad=float2(corner==1 || corner==2 || corner==4 ? 1 : -1,
                                    corner==2 || corner==4 || corner==5 ? 1 : -1);
                float2 disk=quad;
                float radius=lerp(.91,2.45,colour.w)*(.92+.12*mask.w);
                #if defined(TRACED_THOUGHT)
                radius *= 2.15;
                #elif defined(EXHIBITION_COMPOSITION)
                radius = lerp(.79,2.46,colour.w)*flightSize*(splinter ? .67 : (trail ? .67 : .88));
                #else
                radius *= flightSize;
                #endif
                // The gallery beer rig stores animation weights in the same
                // channel as the GRN3 rim. Derive its stroke from light instead.
                float3 ink=colour.rgb;
                bool stippled=false;
                #if defined(EXHIBITION_COMPOSITION)
                    float gain=_ThoughtGradeGain;
                    stippled=wide && gain>0;
                    bool illustration=!horizon && !trail && !splinter;
                #else
                    float gain=.78;
                    stippled=wide && _Plate==6;
                    bool illustration=!horizon && objectRole!=256u;
                #endif
                if(stippled)
                {
                    float value=dot(ink,float3(.2126,.7152,.0722));
                    float ridge=smoothstep(.065,.68,mask.w);
                    if(_Plate==6 && objectRole!=156u) ridge=smoothstep(.17,.74,value);
                    if(illustration)
                    {
                        float keep=formationStipple(value,ridge,random01(mixBits(bits+1861u)));
                        light*=keep*(.99+.27*ridge);
                        radius=lerp(radius,formationRadius(ridge,seed.y)*flightSize,.64);
                        radius*=.78+.22*keep;
                    }
                    ink=formationInk(value*(1.20*gain));
                }
                if(wide && _ThoughtFlight.x>0){
                    // Leave some black paper between the light grains, including
                    // on very dense silhouettes and lit glass.
                    radius*=.90+.105*seed.y;
                    light*=.77+.39*seed.z;
                    radius*=1+fallingLight*(.16+.22*seed.z*seed.z)+.48*flake;
                    // A few passing motes catch the light. Their short exposure
                    // follows the outward ray, turning downward only over the film.
                    float glint=smoothstep(.91,.998,seed.x);
                    float rush=horizon ? smoothstep(8,15,_ThoughtFlightAge) : smoothstep(1.22,1.64,flightSize);
                    float2 ray=(uv-_ThoughtFlightAnchor.xy)*aspect;
                    float2 axis=lerp(ray,float2(.06*sin(13*seed.z),-.61),fallingLight);
                    float streak=glint*lerp(rush,.14,fallingLight);
                    float elongation=streak*min(1.8,2.5*length(axis));
                    quad+=axis*(elongation*dot(axis,quad)/max(.0001,dot(axis,axis)));
                    light*=1+streak*(horizon ? 1.14 : .53)+.58*flake;
                    radius*=1+.34*streak;
                }
                uv+=quad*radius/size;
                if (_FullWall>.5) uv.y=.5+.5*(uv.y-.5);
                else if (_Moment.z>.5) uv.y=.5+.5*uv.y;
                Dot o;
                o.pos=float4(uv*2-1,0,1);
                o.pos.x *= _SheetScale > 0 ? _SheetScale : 1;
                #if UNITY_UV_STARTS_AT_TOP
                    o.pos.y = -o.pos.y;
                #endif
                o.disk=disk;
                ink*=max(0,(.91+.18*seed.x)*light);
                o.ink=(stippled ? formationShoulder(ink) : saturate(ink))*reveal;
                return o;
            }

            float3 gradeThought(float3 colour, float gain)
            {
                const float3 luma = float3(.2126,.7152,.0722);
                float luminance = dot(colour,luma);
                float exposed = luminance*gain;
                // Soft highlight shoulder preserves contrast in the brighter reference plates.
                const float knee = .73;
                const float shoulder = .23;
                float mapped = min(exposed,knee) + shoulder*(1-exp(-max(0,exposed-knee)/shoulder));
                float3 warm = lerp(float3(1,.85,.70),float3(1,.91,.80),smoothstep(.32,.88,exposed));
                float3 chroma = lerp(colour/max(luminance,.001),warm/dot(warm,luma),
                                     _SheetScale>0 && _SheetScale<.999 ? .94 : .76);
                return saturate(mapped*chroma);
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
                float coverage=_SheetScale>0 && _SheetScale<.999 ? formationDisc(i.disk) : 1-smoothstep(.43,1,r);
                float3 c=i.ink*coverage;
                #endif
                #if defined(EXHIBITION_COMPOSITION)
                    if (_ThoughtGradeGain > 0 && !(_SheetScale>0 && _SheetScale<.999))
                        c=gradeThought(c,_ThoughtGradeGain);
                #endif
                #ifndef UNITY_COLORSPACE_GAMMA
                    c=GammaToLinearSpace(c);
                #endif
                // The former sky was drawn on black. Match its radiance when
                // opening the transparent two-panel surface, including dim dust.
                float alpha=saturate(max(c.r,max(c.g,c.b))*2.6);
                return float4(c, _Moment.z>.5 ? lerp(1,alpha,smoothstep(0,.20,_Moment.y)) : 1);
            }
            ENDHLSL
        }
    }
}
