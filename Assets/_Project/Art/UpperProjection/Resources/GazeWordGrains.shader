Shader "Hidden/Capstone/GazeWordGrains"
{
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            float4 _OriginScale, _Dwell, _Crop;
            struct Grain { float4 at : POSITION; float2 corner : TEXCOORD0; float2 seed : TEXCOORD1; };
            struct Out { float4 pos : SV_POSITION; float2 corner : TEXCOORD0; float2 pixel : TEXCOORD1; half4 tint : COLOR; };
            Out Vert(Grain g)
            {
                float age = _Dwell.x;
                float travel = smoothstep(g.seed.x * .29, .62 + .36*g.seed.x, age);
                float loose = 1-travel;
                float angle = 6.283185*g.seed.y + loose*(.35 + .53*g.seed.x);
                float2 offset = float2(cos(angle), sin(angle)*.72) * (_Dwell.y*(.22+.55*g.seed.x)*loose);
                float radius = clamp(_Dwell.y*.036,.85,2.85)*(.82+.36*g.seed.y);
                Out o;
                o.pixel = _OriginScale.xy + g.at.xy * _OriginScale.zw + offset + g.corner*radius;
                o.pos = UnityObjectToClipPos(float4(o.pixel,0,1));
                o.corner = g.corner;
                o.tint.rgb = lerp(float3(.72,.49,.29),float3(1,.92,.77),travel*(.78+.22*g.seed.y));
                o.tint.a = _Dwell.z * smoothstep(0,.12,age) * (.5+.48*travel);
                return o;
            }
            half4 Frag(Out i) : SV_Target
            {
                clip(min(i.pixel-_Crop.xy, _Crop.zw-i.pixel));
                float r = length(i.corner);
                float aa = clamp(fwidth(r)*.5,.09,.50);
                return half4(i.tint.rgb, i.tint.a*(1-smoothstep(.86-aa,.86+aa,r)));
            }
            ENDHLSL
        }
    }
}
