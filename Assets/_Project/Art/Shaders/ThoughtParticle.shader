// 위 화면 입자 그리기: 부드러운 점, 빠를수록 움직이는 방향으로 늘어난 잔상. 더하기 합성.
Shader "ADHD/ThoughtParticle"
{
    Properties
    {
        _Color ("Color", Color) = (0.96, 0.95, 0.92, 1)
        _Size ("Size (world)", Float) = 0.016
        _Tint ("Warm tint (rgb, w = 비율)", Vector) = (0.95, 0.65, 0.35, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One One
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct P { float4 pos; float4 vel; float4 tgt; float4 attr; };
            StructuredBuffer<P> _P;
            float4 _Origin; float4 _Color; float _Size; float4 _Tint; float _DepthRange; float _FormSize; float _FormGain;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 col : TEXCOORD1; };

            v2f vert(uint vid : SV_VertexID, uint iid : SV_InstanceID)
            {
                P p = _P[iid];
                const float2 corners[6] = { float2(0,0), float2(1,0), float2(1,1), float2(0,0), float2(1,1), float2(0,1) };
                float2 c = corners[vid] * 2.0 - 1.0;
                float depth = saturate(p.pos.z / max(_DepthRange, 1e-3) + 0.5);       // 0 뒤 · 1 앞
                float s = _Size * p.attr.w * lerp(0.7, 1.9, depth);
                if (p.attr.x > -0.5 && p.attr.x < 8.5) s *= _FormSize;   // 글자 · 파편을 이루는 입자는 작고 또렷하게 (점 사이 빈틈)
                float2 v = p.vel.xy; float sp = length(v);
                float2 dir = sp > 1e-4 ? v / sp : float2(1, 0);
                float2 perp = float2(-dir.y, dir.x);
                float along = 1.0 + min(sp * 0.35, 5.0);
                float2 off = dir * c.x * s * along + perp * c.y * s;
                float3 w = _Origin.xyz + float3(p.pos.xy + off, 0);
                v2f o;
                o.pos = TransformWorldToHClip(w);
                o.uv = c;
                float a = p.pos.w * lerp(0.75, 0.55, depth) / sqrt(along);
                if (p.attr.x > -0.5 && p.attr.x < 8.5) a *= _FormGain;
                float3 base = (p.attr.y > 1.0 - _Tint.w) ? _Tint.rgb : _Color.rgb;
                o.col = base * a;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float d = length(i.uv);
                float k = saturate(1.0 - d); k *= k;
                return float4(i.col * k, 0);
            }
            ENDHLSL
        }
    }
}
