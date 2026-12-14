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
        _BlurOn ("흐림 섞기 (안 씀)", Range(0, 1)) = 0
        _EdgeCol ("가장자리 색 (위 화면 바탕)", Color) = (0.02, 0.012, 0.01, 1)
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
            fixed4 _EdgeCol;
            fixed4 frag(v2f i) : SV_Target
            {
                // 12/15 2차: 사람 시야처럼 살짝 가로로 긴 타원 비네팅 → 가장자리 · 모서리는 완전히 검게.
                // 위쪽은 흐린 영상을 섞지 않고(분기 때 어둡게 한 화면 위로 하얀 흐림이 떠 보였음) 위 화면 바탕색으로 녹아듦
                float2 q = (i.uv - 0.5) * 2.0;
                float d = length(float2(q.x * 0.92, q.y * _YScale));        // _YScale < 1 = 가로로 긴 타원
                float vig = _Vig * smoothstep(_Inner, _Outer, d);
                float sx = smoothstep(0.0, 0.07, i.uv.x) * smoothstep(0.0, 0.07, 1.0 - i.uv.x);
                float sb = smoothstep(0.0, 0.05, i.uv.y);
                float st = _TopBand > 0.001 ? smoothstep(0.0, _TopBand, 1.0 - i.uv.y) : 1.0;
                st = st * st * (3.0 - 2.0 * st);
                float edge = 1.0 - sx * sb * lerp(1.0, st, _TopDark);
                float a = saturate(max(vig, edge));
                return fixed4(_EdgeCol.rgb, a * i.color.a);
            }
            ENDCG
        }
    }
}
