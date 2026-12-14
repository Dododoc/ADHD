// 12/14 아래 화면 가장자리: 사람 시야 같은 비네팅(모서리 · 양옆이 둥글게 어두워짐) + 위쪽 띠는 흐려지며 어두워져 위 화면과 이어짐.
// _MainTex = 지금 화면을 작게 줄인 그림 (늘리면 흐림). LowerScreenEdge.cs가 매 프레임 채움.
Shader "ADHD/LowerEdge"
{
    Properties
    {
        [PerRendererData] _MainTex ("흐린 화면", 2D) = "black" {}
        _Vig ("비네팅 세기", Range(0, 1)) = 0.7
        _Inner ("어두워지기 시작 (가운데 0 ~ 모서리 1.4)", Range(0, 1.5)) = 0.55
        _Outer ("가장 어두운 곳", Range(0.3, 2)) = 1.45
        _YScale ("세로 비율 (작을수록 양옆만 어두움)", Range(0.3, 1.5)) = 0.8
        _TopBand ("위쪽 흐림 띠 높이 (화면 비율)", Range(0, 0.5)) = 0.16
        _TopDark ("위쪽 끝 어둡게", Range(0, 1)) = 0.85
        _BlurOn ("흐림 섞기", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_TexelSize;
            float _Aspect;
            float _Vig, _Inner, _Outer, _YScale, _TopBand, _TopDark, _BlurOn;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                // 12/15: 네모로 보이던 것 → 화면 비율을 보정한 둥근 타원. 모서리 = 1.41 근처가 되게 맞춤 (예전 값 _Inner · _Outer 그대로)
                float2 q = (i.uv - 0.5) * 2.0;
                float ys = 1.0 / lerp(1.0, max(1.0, _Aspect), 0.6);           // 화면 비율을 60% 보정 → 둥근 타원 (완전 원이면 위아래가 너무 밝음)
                float d = length(float2(q.x, q.y * ys)) * 1.41421 / length(float2(1.0, ys));   // 모서리 = 1.41 (예전과 같은 _Inner · _Outer)
                float vig = _Vig * smoothstep(_Inner, _Outer, d);
                float band = _TopBand > 0.001 ? smoothstep(1.0 - _TopBand, 1.0, i.uv.y) : 0;
                band = band * band * (3.0 - 2.0 * band);         // 경계를 한 번 더 부드럽게
                float wb = band * _BlurOn;                       // 흐린 화면을 섞는 정도
                float dark = max(vig, band * band * _TopDark);   // 위로 갈수록 더 어둡게
                float a = 1.0 - (1.0 - wb) * (1.0 - dark);
                // 12/15: 작은 그림을 그냥 늘리면 픽셀이 깨져 보임 → 가우시안 여러 탭 (흐림 띠 안에서만)
                float3 blur = 0;
                if (wb > 0.001)
                {
                    float3 acc = 0; float ws = 0;
                    float2 st = _MainTex_TexelSize.xy * 1.5;
                    [unroll] for (int y = -3; y <= 3; y++)
                    [unroll] for (int x = -3; x <= 3; x++)
                    {
                        float w = exp(-(x * x + y * y) / 5.0);
                        acc += tex2Dlod(_MainTex, float4(i.uv + float2(x, y) * st, 0, 0)).rgb * w; ws += w;
                    }
                    blur = acc / ws;
                }
                float3 rgb = a > 1e-4 ? blur * wb * (1.0 - dark) / a : 0;
                return fixed4(rgb, a * i.color.a);
            }
            ENDCG
        }
    }
}
