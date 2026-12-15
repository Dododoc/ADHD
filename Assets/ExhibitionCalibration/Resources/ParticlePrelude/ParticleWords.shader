Shader "Hidden/ParticlePrelude/ParticleWords"
{
    SubShader
    {
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always
            // The surface starts transparent white, so interpolation preserves soft silver edges.
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4x4 _PixelToClip;
            float4 _Layout, _Motion;
            struct Grain { float4 position : POSITION; float2 corner : TEXCOORD0; float4 seed : COLOR; };
            struct Varyings { float4 pos : SV_POSITION; float2 corner : TEXCOORD0; float light : TEXCOORD1; };

            Varyings vert(Grain v)
            {
                const float tau = 6.2831853;
                float width = _Layout.z;
                float visible = saturate((_Motion.y - .09 * v.seed.b) / (1.0 - .09 * v.seed.b));
                float2 drift = float2(sin(_Motion.x * .92 + tau * v.seed.r),
                                      cos(_Motion.x * .74 + tau * v.seed.b));
                float2 pos = _Layout.xy + width * (v.position.xy + drift * (.00025 + .0022 * (1.0 - visible)));
                // The entry captions gather out of loose dust. Keep the calibration
                // instruction and its fixed target completely still in screen space.
                float loose = _Motion.z * (1 - visible);
                pos += width * loose * loose * (.018 * drift + float2(0, -.006 * v.seed.a));
                float radius = max(.76, width * (.0011 + .00044 * v.seed.g));
                radius = lerp(radius, max(1.03, radius * 1.24), _Motion.z);
                Varyings o;
                o.pos = mul(_PixelToClip, float4(pos + radius * v.corner, 0, 1));
                o.corner = v.corner;
                o.light = (.82 + .16 * v.seed.a) * visible;
                o.light *= 1.0 + _Motion.z * .08 * sin(2.6 * _Motion.x + 8 * v.position.x + 3 * v.seed.g);
                return o;
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                float dist = length(i.corner);
                float aa = max(.16, fwidth(dist) * .7);
                return fixed4(.96, .975, 1, i.light * (1 - smoothstep(.76 - aa, .76 + aa, dist)));
            }
            ENDCG
        }
    }
}
