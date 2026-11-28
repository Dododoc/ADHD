Shader "Hidden/Capstone/ThoughtFringeDots"
{
    Properties
    {
        _MainTex ("Glyph dots", 2D) = "white" {}
        _Assemble ("Arrival, time, seed, focus", Vector) = (1,0,0,0)
        _StrokeOpacity ("Stroke opacity", Float) = 1
        _Paper ("Ink on white", Float) = 0
        _WashPhase ("Ink wash", Float) = 0
    }

    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Fragment
            #include "UnityCG.cginc"
            #include "../MarketInkWash.hlsl"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Assemble;
            float _StrokeOpacity, _TransmittedAttention;
            float _Paper, _WashPhase;

            float Grain(float2 cell)
            {
                return frac(sin(dot(cell,float2(127.1,311.7)) + _Assemble.z) * 43758.5453);
            }

            float4 Fragment(v2f_img input) : SV_Target
            {
                float2 uv = input.uv;
                if (_Paper > .5) uv = (uv-.5)*float2(1.3,2.1)+.5;
                float2 cellSize = max(float2(1,1), _MainTex_TexelSize.zw * .12);
                float2 cell = floor(uv * cellSize);
                float seed = Grain(cell);
                float reveal = smoothstep(.48 * seed,.48 * seed + .45,_Assemble.x);
                float scatter = sin(saturate(_Assemble.x) * UNITY_PI);
                float angle = seed * 6.283185 + _Assemble.y * .73;
                float2 shift = float2(cos(angle), sin(angle)) * _MainTex_TexelSize.xy;
                // A wave folds neighbouring strokes together before individual grains separate.
                float fold = sin(uv.x*10 + uv.y*3 + _Assemble.z + _Assemble.y*2);
                float2 curl = float2(fold, sin(uv.x*6 - uv.y*8 + fold));
                float2 warp = (curl*_MainTex_TexelSize.xy*9 + shift*(3+10*seed))*scatter;
                // Received attention travels across the strokes as a shallow surface wave.
                // Readable cores stay in place, broken outer grains respond on the passing crest.
                float crest = .5+.5*cos(uv.x*9.1+uv.y*3.2-_Assemble.y*2.8+_Assemble.z);
                warp += _MainTex_TexelSize.xy*float2(-1.4,3.9)*crest*crest*
                    _TransmittedAttention*smoothstep(.35,.87,seed);
                float ink = tex2D(_MainTex, saturate(uv + warp)).a;
                float sparkle = .91 + .09 * sin(_Assemble.y * 2.1 + seed * 26);
                float scan = exp(-abs(uv.x-_Assemble.w)*23)*smoothstep(0,.08,_Assemble.w);
                float alpha = saturate((1.36+.25*scan)*ink) * reveal * lerp(sparkle, 1, _Assemble.w);
                if (_Paper > .5)
                {
                    float2 sampleUV = uv+warp;
                    float2 dx = float2(max(fwidth(uv.x)*.48,_MainTex_TexelSize.x*.8),0);
                    float2 dy = float2(0,max(fwidth(uv.y)*.48,abs(_MainTex_TexelSize.y)*.8));
                    float a = tex2D(_MainTex,sampleUV+dx).r, b = tex2D(_MainTex,sampleUV-dx).r;
                    float c = tex2D(_MainTex,sampleUV+dy).r, d = tex2D(_MainTex,sampleUV-dy).r;
                    float contour = max(max(a,b),max(c,d))-min(min(a,b),min(c,d));
                    contour = 1-(1-contour)*(1-contour);
                    float aspect = max(.0001,fwidth(input.uv.y))/max(.0001,fwidth(input.uv.x));
                    float2 wash = MarketInkWash(input.uv*2-1,_Assemble.z+2,_WashPhase,aspect);
                    float baseInk = max(wash.x,contour*wash.y*reveal);
                    if (_WashPhase > 0)
                    {
                        float silhouette = tex2Dlod(_MainTex,float4(sampleUV,0,3.0)).r;
                        float2 border = min(sampleUV,1-sampleUV)*_MainTex_TexelSize.zw;
                        float inside = smoothstep(0,1.5,min(border.x,border.y));
                        baseInk = max(baseInk,inside*MarketUnderprint(silhouette)*(1-wash.y));
                        alpha = saturate(alpha*lerp(1.55,1,wash.y));
                    }
                    // Composite the round grains over their black underprint in one GUI draw.
                    float coverage = alpha + baseInk*(1-alpha);
                    float value = lerp(1,.006,wash.y)*alpha/max(.0001,coverage);
                    return float4(value,value,value,coverage*_StrokeOpacity);
                }
                return float4(1-.16*scan, 1-.045*scan, 1, alpha*_StrokeOpacity);
            }
            ENDHLSL
        }
    }
}
