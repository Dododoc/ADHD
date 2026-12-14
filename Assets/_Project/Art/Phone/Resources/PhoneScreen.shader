// 폰 화면 (12/14): 따로 그린 아이폰 화면(렌더 텍스처)을 영상 속 폰 자리에 붙일 때 쓰는 셰이더.
// 둥근 모서리로 자르고, 살짝 흐리게(밉 바이어스) · 흰색은 조금 낮추고 검정은 조금 띄우고 · 알갱이를 얹어 영상과 어울리게 한다.
// _Sat 0 = 흑백 톤(아래 화면 F5 흑백일 때).
Shader "ADHD/PhoneScreen"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Aspect ("화면 높이/폭", Float) = 2.168
        _Radius ("모서리 반지름 (폭 비율)", Float) = 0.13
        _Inset ("안쪽으로 줄이기 (폭 비율)", Float) = 0.0
        _Soft ("흐림 (밉 바이어스)", Range(0, 3)) = 0.6
        _Grain ("알갱이", Range(0, 0.2)) = 0.035
        _Sat ("채도", Range(0, 1.2)) = 1
        _Lift ("검정 띄우기", Range(0, 0.1)) = 0.03
        _White ("흰색 낮추기", Range(0.8, 1)) = 0.94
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
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 scr : TEXCOORD1; };
            sampler2D _MainTex;
            float _Aspect, _Radius, _Inset, _Soft, _Grain, _Sat, _Lift, _White;
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; o.scr = ComputeScreenPos(o.pos); return o; }
            float hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            fixed4 frag(v2f i) : SV_Target
            {
                // 둥근 모서리: 폭을 1로 둔 좌표에서 잼
                float2 p = (i.uv - 0.5) * float2(1, _Aspect);
                float2 h = float2(0.5, 0.5 * _Aspect) - _Inset;
                float r = _Radius;
                float2 q = abs(p) - h + r;
                float d = length(max(q, 0)) + min(max(q.x, q.y), 0) - r;
                float aa = fwidth(d) * 1.2 + 1e-5;
                float a = saturate(0.5 - d / aa);
                float3 c = tex2Dbias(_MainTex, float4(i.uv, 0, _Soft)).rgb;
                float g = dot(c, float3(0.299, 0.587, 0.114));
                c = lerp(g.xxx, c, _Sat);
                c = c * (_White - _Lift) + _Lift;
                float2 sp = i.scr.xy / max(i.scr.w, 1e-5) * _ScreenParams.xy;
                c += (hash(floor(sp) + frac(_Time.y * 24.0) * 91.7) - 0.5) * _Grain;
                return fixed4(c * i.color.rgb, a * i.color.a);     // 12/14: 화면 켜짐 정도(검게 → 밝게)를 색으로 받음
            }
            ENDCG
        }
    }
}
