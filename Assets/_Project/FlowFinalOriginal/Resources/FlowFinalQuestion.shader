Shader "Hidden/FlowFinal/DiaryQuestion"
{
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _Ink;
            float4 _Bounds; // centre, dimensions in wall pixels
            float4 _Flight; // scatter clock, age, exposure, em
            struct Stroke
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                float4 grain : TEXCOORD1; // corner, seed, reverse glyph order
            };
            struct Pixel
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 corner : TEXCOORD1;
                half4 tint : COLOR;
            };

            Pixel Vert(Stroke v)
            {
                float2 p = _Bounds.xy + (v.position.xy - .5) * _Bounds.zw;
                float3 tint = float3(1,.93,.79);
                float alpha = _Flight.z;
                if (abs(v.grain.x) > .5)
                {
                    float seed = v.grain.z;
                    float phase = 6.283185 * frac(seed * 53.21);
                    float drift = frac(seed * 17.3);
                    // Each syllable releases from the end of the sentence.
                    // Neighbouring grains linger together before the updraft.
                    float delay = .60 * v.grain.w + .09 * seed;
                    float u = saturate((_Flight.x - delay) / (.31 + .09 * (1 - seed)));
                    float lift = u * (.46 + .54 * u);
                    float2 curl = float2(sin(phase + 4 * u), cos(phase + 3.8 * u));
                    float outward = (v.position.x - .5) * (4 + 7 * seed) + 3.5 * (drift - .5);
                    p += _Flight.w * (float2(outward, -2 - 4.6 * drift) * lift + curl * (.82 * u));
                    float radius = _Flight.w * (.036 + .016 * seed) * (1 - .42 * lift);
                    p += v.grain.xy * radius;
                    alpha *= (.87 + .13 * seed) * (1 - smoothstep(.34, 1, u));
                    tint = lerp(tint, float3(.8,.96,1), (1 - seed) * u);
                }
                Pixel o;
                o.position = UnityObjectToClipPos(float4(p,0,1));
                o.uv = v.uv;
                o.corner = v.grain.xy;
                o.tint = half4(tint,alpha);
                return o;
            }

            half4 Frag(Pixel p) : SV_Target
            {
                float a = tex2D(_Ink, p.uv).a;
                float r = length(p.corner);
                float aa = clamp(.5 * fwidth(r), .07, .43);
                a *= 1 - smoothstep(.75 - aa, .75 + aa, r);
                return half4(p.tint.rgb, p.tint.a * a);
            }
            ENDHLSL
        }
    }
}
