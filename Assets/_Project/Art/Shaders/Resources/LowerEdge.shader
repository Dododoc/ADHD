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
                // 12/15 3차: 둥근 비네팅은 빼고(답답하고 한쪽 눈 같다는 메모) 위 화면과 이어지는 것만.
                // 위쪽 28%는 위 화면 바탕색으로 천천히 녹아들고, 양옆 · 아래는 경계선만 안 보이게 아주 얇게 페이드.
                // 12/15 4차: 둥근 모서리 뺌. 양옆은 폭 12%에 걸쳐 아주 천천히 녹아듦(경계가 모호하게), 아래는 4%
                float lx = min(i.uv.x, 1.0 - i.uv.x) / 0.12;
                float sx = saturate(lx); sx = sx * sx * (3.0 - 2.0 * sx); sx = pow(sx, 1.4);
                float sb = smoothstep(0.0, 0.04, i.uv.y);
                float t = saturate((1.0 - i.uv.y) / 0.28);
                float st = t * t * (3.0 - 2.0 * t);
                st = pow(st, 1.35);   // 12/15 점검: sqrt를 섞으면 맨 위 몇 줄에서 영상이 빨리 드러나 밝은 컷(S1-3)에서 경계가 선처럼 보였음 → 위쪽 끝은 더 천천히 드러나게
                float a = saturate(1.0 - sx * sb * st);
                return fixed4(_EdgeCol.rgb, a * i.color.a);
            }
            ENDCG
        }
    }
}
