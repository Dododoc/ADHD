Shader "Hidden/FlowFinal/PassageDots"
{
    SubShader
    {
        Pass
        {
            Cull Off ZTest Always ZWrite Off
            Blend One One
            BlendOp Max
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "../../Art/UpperProjection/ThoughtFormationInk.hlsl"

            StructuredBuffer<uint2> _Reliefs;
            uint _GrainCount;
            float4 _View, _Path[7];
            float _Seconds, _TailSide, _Fields, _InRoom;
            struct Dot { float4 pos:SV_POSITION; float2 disc:TEXCOORD0; float4 ink:TEXCOORD1; };

            float3 noise3(uint id)
            {
                uint3 n = id * uint3(527017, 675011, 32833) + uint3(137,131071,1237);
                n = (n ^ (n >> 16)) * 0x7feb352du;
                n = (n ^ (n >> 15)) * 0x846ca68bu;
                return (n ^ (n >> 16)) * 2.32830643654e-10;
            }
            Dot vert(uint vertex : SV_VertexID, uint id : SV_InstanceID)
            {
                Dot o=(Dot)0;
                o.pos=float4(3,3,0,1);
                uint layer=id/_GrainCount;
                float4 path=_Path[layer];
                // Path stamps use a 13-unit clock. Dust continues in real seconds.
                float t=_Seconds*13/_View.w;
                float elapsed=t-path.w;
                if (elapsed < -3.65) return o;
                // A fraction of the actual object points part company with the
                // rest before the camera passes them. Their depth and drift are
                // analytic so the same remnants survive a seek or a target swap.
                float3 wind=noise3(id+575279u);
                bool ember=wind.x<.095;
                if (!ember && elapsed>1.45) return o;
                float since=max(0,elapsed-(.08+.48*wind.y));
                float driftAge=ember ? since : 0;
                float offsetTime=elapsed-driftAge+.17*(1-exp(-driftAge*5.88));

                uint2 sampleXYZ=_Reliefs[id];
                uint grain=sampleXYZ.x;
                float3 xyz=float3(grain&1023u, (grain>>10)&1023u, (grain>>20)&1023u)/1023.0-.5;
                float2 local=xyz.xy;
                float light=(sampleXYZ.y&255u)/255.0;
                float3 normal=float3((sampleXYZ.y>>8)&255u,(sampleXYZ.y>>16)&255u,sampleXYZ.y>>24)/127.5-1;
                float3 seed=noise3(id);
                float3 branch=noise3((uint)_View.z+547u);
                float3 phase=noise3((uint)_View.z*11u+layer);
                float side=layer>=4u ? -_TailSide : (branch.x>=.5 ? 1 : -1);
                float rise=layer==5u ? 1 : (branch.y<.5 ? -1 : 1);

                // Rotate positions and normals together. Local +Z faces the
                // viewer, while camera depth increases into the thought space.
                float yaw=side*.47*sin(.90*offsetTime+1.02+.44*(phase.x-.5));
                float pitch=.145*sin(.82*offsetTime+phase.y*6.283);
                float sy,cy,sr,cr;
                sincos(yaw,sy,cy);
                sincos(pitch,sr,cr);
                float3 right=float3(cy,0,sy);
                float3 up=float3(sr*sy,cr,-sr*cy);
                float3 toward=float3(-sy*cr,sr,cy*cr);
                float3 p=float3(dot(xyz,right),dot(xyz,up),-dot(xyz,toward));
                float3 n=float3(dot(normal,right),dot(normal,up),dot(normal,toward));
                p*=path.z;
                float2 axis=path.xy*float2(side,rise);
                // Open the supporting studies above and below the central figure.
                // Scale is isotropic in both the single and double-height layouts.
                if (_InRoom>.5)
                    axis.y=rise*(layer==6u ? -.42 : sign(path.y)*(.38+.9*abs(path.y)));
                else if (layer==5u) axis.y+=.065;
                if (layer==6u) axis.x+=.065*_TailSide;
                axis+=float2(.077*(phase.x-.5),.11*(phase.z-.5));
                axis+=float2(.058*sin(.76*t+branch.z*6.28),.04*cos(.92*t+phase.y*6.28));
                // Keep the studies off the face of the primary sculpture as
                // it comes into focus. As the viewer passes, the final tail
                // retains its original, more central course.
                if (layer<4u || layer==5u)
                {
                    axis.x+=sign(axis.x)*(.12+lerp(.30,.065,_InRoom)*max(0,-offsetTime));
                    axis.y+=sign(axis.y)*.035;
                }
                if (_InRoom>.5 && layer<6u)
                {
                    // Leave room to read both sides of the object before it
                    // crosses the side edge. Keep the centre open for the hero.
                    axis.x*=layer<4u ? .73 : .85;
                    axis.y*=layer<4u ? 1.10 : 1;
                }
                // The kitten reaches across the lower left of this plate.
                // Send the seated study through the open canopy above its ears.
                bool felineRoom=_InRoom>.5 && _View.z==14;
                if (felineRoom && layer==1u) axis.y=.814+.027*sin(.77*t);
                p.xy+=axis;
                p.z+=1-offsetTime*(layer==6u?.51:.61);

                // Outer flecks slip into the wake first. A scattered seam
                // breaks the contour without moving any point back to centre.
                float drift=smoothstep(.09,1.19,offsetTime+.38*(seed.y-.5)+.13*length(local));
                float3 dust=seed-.5;
                float approach=1-smoothstep(-3.60,-2.45,offsetTime+.42*seed.x);
                float loosen=drift*(.11+.18*seed.z)+.035*approach;
                p.xy+=dust.xy*loosen;
                p.xy+=.00065*sin(t*1.5+seed.yx*6.28+local*5.7);
                p.xy+=drift*(.17*axis+.24*float2(-local.y,local.x));
                p.z+=dust.z*.34*loosen;
                float floatOff=smoothstep(0,.83,driftAge);
                if (ember)
                {
                    // The near-plane velocity damps out into a slow, curved
                    // current. Keep separate depths instead of a flat trail.
                    float windPhase=wind.z*6.283+.43*t+.8*axis.x;
                    float2 curl=float2(.085*cos(windPhase),.051*sin(windPhase+axis.x*2));
                    p.xy+=floatOff*(curl+.14*(seed.xy-.5));
                    p.z+=floatOff*(.30+.67*wind.z)+.047*driftAge;
                    // Ease into the depth current without turning the whole field.
                    float pull=smoothstep(-2.10,.26,_Seconds-_View.w+(.5-wind.y)*.68);
                    p.z+=floatOff*pull*(.24+1.15*wind.z*wind.z);
                    p.y+=floatOff*pull*(seed.y-.5)*.095;
                }
                if (p.z<.15) return o;
                float2 view=p.xy/p.z;
                view.x*=_View.y/_View.x;
                float fieldLimit=.5+.5*_InRoom;
                if (abs(view.x)>.51 || abs(view.y)>fieldLimit+.01) return o;

                float reveal=smoothstep(-3.28,-1.32,offsetTime+.44*seed.x)
                             *smoothstep(.5,1.9,t)*(1-smoothstep(12.1,13,t));
                if (felineRoom)
                {
                    // Wait for the previous silhouette to clear the landing
                    // area, including the curling string below the cat tree.
                    if (layer==1u) reveal*=smoothstep(-1.56,-.61,offsetTime);
                    if (layer==2u || layer==3u) reveal*=smoothstep(-1.57,-.67,offsetTime);
                }
                float clear=(1-smoothstep(.38,1.42,offsetTime+.32*seed.y))*smoothstep(.15,.62,p.z);
                float nearLight=lerp(.74,1.0,smoothstep(-2.6,0,offsetTime));
                float key=saturate(dot(n,float3(-.43,.68,.59)));
                float rim=1-smoothstep(.015,.47,abs(n.z));
                float facing=smoothstep(-.45,.35,n.z);
                float tone=saturate(light*(1.02+.35*key-.18*light)+.13*rim);
                float ridge=max(.78*rim,smoothstep(.24,.77,tone));
                float keep=formationStipple(tone,ridge,wind.z);
                float grade=(layer==6u ? 1.14 : 1.06)*lerp(.11,1,facing);
                float level=(.76+.34*seed.x)*nearLight*reveal*clear*grade*(1-.57*drift)*keep;
                float3 ink=formationShoulder(formationInk(tone)*level);
                float radius=formationRadius(ridge,seed.y)*clamp(rsqrt(p.z),.70,1.44)*(.78+.22*keep);
                if (ember)
                {
                    float emberLight=(.145+.37*light)*(.72+.28*sin(2.32*t+6.283*seed.x));
                    float fade=(1-smoothstep(2.3,8.8,driftAge))*(1-smoothstep(13.85,16.28,_Seconds));
                    fade*=1-.51*smoothstep(-1.05,.20,_Seconds-_View.w);
                    ink=lerp(ink,float3(1,.837,.686)*emberLight*fade,floatOff);
                    radius=lerp(radius,.86+.94*seed.z,floatOff);
                }
                if (ink.r<.006) return o;
                o.ink=float4(ink,saturate(ink.r*7));
                o.disc=float2(vertex==1u||vertex==2u||vertex==4u?1:-1,vertex==2u||vertex==4u||vertex==5u?1:-1);
                view.y=(view.y+.5*(_Fields-1)*(1-_InRoom))/_Fields;
                o.pos=float4(2*(view+o.disc*radius/float2(_View.x,_View.y*_Fields)),0,1);
                #if UNITY_UV_STARTS_AT_TOP
                    o.pos.y=-o.pos.y;
                #endif
                return o;
            }
            float4 frag(Dot dotIn) : SV_Target
            {
                float falloff=formationDisc(dotIn.disc);
                float3 colour=dotIn.ink.rgb*falloff;
                #ifndef UNITY_COLORSPACE_GAMMA
                    colour=GammaToLinearSpace(colour);
                #endif
                return float4(colour,falloff*dotIn.ink.a);
            }
            ENDHLSL
        }
        // Only the primary image is on the target at this point. Some relief
        // plates have delayed trails even at the final authored flight stamp.
        Pass
        {
            Cull Off ZTest Always ZWrite Off
            ColorMask RGB
            Blend Zero OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex fadePlane
            #pragma fragment fadeHero
            float _Seconds;
            float4 _View;
            float4 fadePlane(uint v:SV_VertexID):SV_POSITION
            {
                if (_Seconds <= _View.w-.84) return float4(3,3,0,1);
                return float4(2*float2((v<<1)&2,v&2)-1,0,1);
            }
            float4 fadeHero():SV_Target
            {
                return float4(0,0,0,smoothstep(-.84,0,_Seconds-_View.w));
            }
            ENDHLSL
        }
    }
}
