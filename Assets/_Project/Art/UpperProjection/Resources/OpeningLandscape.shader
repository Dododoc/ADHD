Shader "Hidden/UpperProjection/OpeningLandscape"
{
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend One One
            BlendOp Max
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Segments[24], _StrokeTimes[24];
            float4 _Page; // aspect, top of floor, width and height in pixels
            float _BrushTime;
            float4 _OpeningFrame, _OpeningFloorLayout, _OpeningFlow;
            float _OpeningHorizon;
            TEXTURE2D(_OpeningFloor); SAMPLER(sampler_OpeningFloor);
            #include "../OpeningFloorProjection.hlsl"
            struct Input { float3 root : POSITION; float2 corner : TEXCOORD0; };
            struct Strand {
                float4 positionCS : SV_POSITION;
                float2 pixel : TEXCOORD0;
                float4 tip : TEXCOORD1;
                float3 fragmentSource : TEXCOORD2;
            };

            Strand Vert(Input v)
            {
                float depth = v.root.y, seed = frac(v.root.z);
                bool fragment = v.root.z>1;
                float2 root = float2(v.root.x,lerp(-.015,_Page.y,depth));
                float2 metric = float2(_Page.x,1);
                float lift = 0;
                [loop] for (int i=0;i<24;i++)
                {
                    float4 stamp = _StrokeTimes[i];
                    if (stamp.z<=0 || _BrushTime-stamp.y>1.10) continue;
                    float2 along = (_Segments[i].zw-_Segments[i].xy)*metric;
                    float2 from = (root-_Segments[i].xy)*metric;
                    float u = saturate(dot(from,along)/max(.000001,dot(along,along)));
                    float radius = length(from-u*along)/stamp.w;
                    float age = _BrushTime-lerp(stamp.x,stamp.y,u)-radius*.14-.035*seed;
                    float envelope = smoothstep(0,.105,age)*(1-smoothstep(.16,1.02,age));
                    lift = max(lift,stamp.z*(1-smoothstep(.09,1,radius))*envelope);
                }
                Strand o = (Strand)0;
                if (lift<.009) { o.positionCS=float4(2,2,0,1); return o; }

                float near = 1-depth;
                float tall = .055+.50*seed*seed;
                float lengthPx = _Page.w*lift*tall*lerp(.52,1.16,near);
                float pitch = clamp(_Page.w/950,.58,1.60);
                float head = pitch*lerp(.78,2.18,seed)*lerp(.83,1.08,near);
                float halfWidth = head+1.3;
                float2 local = float2(v.corner.x*halfWidth,lerp(-1,lengthPx+halfWidth,v.corner.y));
                float2 uv = root+local/_Page.zw;
                if (fragment)
                {
                    float2 wing = float2(v.corner.x,v.corner.y*2-1);
                    float2 size = pitch*lerp(float2(7,2.6),float2(31,6),near);
                    float2 flat = wing*size/_Page.zw;
                    o.fragmentSource = float3(lerp(_OpeningFrame.xy,_OpeningFrame.zw,root+flat),1);
                    float2 lifted = flat*float2(1,1+1.9*lift);
                    lifted.y += flat.x*(seed-.5)*.65*lift;
                    uv = root+lifted+float2((seed-.5)*.031*lift,lengthPx/_Page.w);
                    local=wing;
                }
                float2 ndc = uv*2-1;
                #if UNITY_UV_STARTS_AT_TOP
                    ndc.y = -ndc.y;
                #endif
                o.positionCS=float4(ndc,0,1);
                o.pixel=local;
                o.tip=float4(lengthPx,head,pitch*(.44+.31*near),smoothstep(.01,.22,lift));
                return o;
            }

            half4 Frag(Strand i) : SV_Target
            {
                if (i.fragmentSource.z>.5)
                {
                    float2 plane; float light;
                    float2 tile = FloorTypeUV(i.fragmentSource.xy,plane,light);
                    float ink = SAMPLE_TEXTURE2D_GRAD(_OpeningFloor,sampler_OpeningFloor,tile,ddx(plane),ddy(plane)).r;
                    float edge = 1-smoothstep(.72,1,max(abs(i.pixel.x),abs(i.pixel.y)));
                    return half4((ink*edge*(.38+.44*light)*i.tip.w).xxx,1);
                }
                float along = saturate(i.pixel.y/max(1,i.tip.x));
                float core = saturate(i.tip.z+.52-abs(i.pixel.x));
                float stem = core*(.18+.25*along)*smoothstep(-1,1,i.pixel.y)
                             *(1-smoothstep(i.tip.x,i.tip.x+1,i.pixel.y));
                float distance = length(float2(i.pixel.x,i.pixel.y-i.tip.x));
                float pin = saturate(i.tip.y+.5-distance);
                float value = max(stem,pin*.93)*i.tip.w;
                return half4(value,value,value,1);
            }
            ENDHLSL
        }
    }
}
