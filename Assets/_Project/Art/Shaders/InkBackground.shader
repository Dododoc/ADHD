// 위 화면 바탕: 종이색 위에 생각 글자를 감싼 검은 덩어리(테두리) → 생각마다 떨어지는 먹물 방울이 섬유처럼 번져 전체가 검게.
// 검은 덩어리는 글자 텍스처의 흐린 밉맵에서 만든다 (글자 모양을 따라 감쌈).
Shader "ADHD/InkBackground"
{
    Properties
    {
        _Paper ("Paper", Color) = (0.914, 0.894, 0.855, 1)
        _Ink ("Ink", Color) = (0.043, 0.051, 0.078, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Background" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Paper, _Ink;
            float4 _Drops[16]; int _DropCount; float _InkT; float _InkFull;   // _Drops: xy 위치, z 떨어진 시각, w 최대 반경
            float4 _WorldSize;
            float4 _BlobRect[3]; float4 _BlobOn;                             // 글자 구역과 덩어리 세기(0~1)
            float4 _Halo;                                                    // xy 시선, z 반경, w 세기
            TEXTURE2D(_B0); TEXTURE2D(_B1); TEXTURE2D(_B2);

            struct a2v { float3 pos : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(a2v v) { v2f o; o.pos = TransformObjectToHClip(v.pos); o.uv = v.uv; return o; }

            float hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y); }
            float fbm(float2 p) { float s = 0, a = 0.5; for (int k = 0; k < 4; k++) { s += a * noise(p); p *= 2.03; a *= 0.5; } return s; }

            float blobAt(TEXTURE2D_PARAM(tex, smp), float4 rect, float on, float2 w, float wob)
            {
                float2 uv = (w - rect.xy) / rect.zw;
                if (on <= 0 || uv.x < -0.2 || uv.x > 1.2 || uv.y < -0.3 || uv.y > 1.3) return 0;
                float b = SAMPLE_TEXTURE2D_LOD(tex, smp, uv, 4.3).r;
                return smoothstep(0.035 + wob, 0.085 + wob, b * on);
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 w = i.uv * _WorldSize.xy;
                float m = _InkFull;
                for (int k = 0; k < _DropCount; k++)
                {
                    float4 d = _Drops[k]; float age = _InkT - d.z;
                    if (age <= 0) continue;
                    float r = d.w * (1.0 - exp(-age * 1.15));
                    float2 v = w - d.xy; float L = length(v);
                    float ang = atan2(v.y, v.x);
                    float n = fbm(float2(ang * 2.2 + d.x, L * 1.7 + d.y)) + 0.35 * fbm(w * 6.0);   // 종이에 스미는 섬유 같은 가장자리
                    float edge = r * (0.7 + 0.6 * n);
                    m = max(m, smoothstep(edge + 0.07, edge - 0.07, L));
                }
                float wob = (fbm(w * 3.0) - 0.5) * 0.03;
                float blob = blobAt(TEXTURE2D_ARGS(_B0, sampler_LinearClamp), _BlobRect[0], _BlobOn.x, w, wob);
                blob = max(blob, blobAt(TEXTURE2D_ARGS(_B1, sampler_LinearClamp), _BlobRect[1], _BlobOn.y, w, wob));
                blob = max(blob, blobAt(TEXTURE2D_ARGS(_B2, sampler_LinearClamp), _BlobRect[2], _BlobOn.z, w, wob));
                float black = max(saturate(m), blob);
                float3 col = lerp(_Paper.rgb, _Ink.rgb, black);
                float h = saturate(1.0 - distance(w, _Halo.xy) / max(_Halo.z, 1e-3));   // 시선 자리의 은은한 빛 무리 (검은 화면에서만)
                col += h * h * _Halo.w * black;
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}
