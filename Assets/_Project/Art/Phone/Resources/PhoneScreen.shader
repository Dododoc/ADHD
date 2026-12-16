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
        _VideoTex ("영상 (손가락 가리기용)", 2D) = "black" {}
        _VideoRect ("영상이 그려진 화면 자리 (픽셀 x0 y0 x1 y1)", Vector) = (0, 0, 0, 0)
        _SkinMask ("손가락 가리기 세기", Range(0, 1)) = 1
        _VisUV ("영상에서 보이는 부분 (uv x0 y0 x1 y1)", Vector) = (0, 0, 1, 1)
        _FilmOn ("필름 켬", Float) = 0
        _FGate ("필름 프레임 가장자리", Float) = 0
        _FGateRound ("필름 모서리", Float) = 0.04
        _FVig ("필름 램프 가장자리", Float) = 0
        _FilmFlicker ("필름 깜빡임", Float) = 1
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
            float _Aspect, _Radius, _Inset, _Soft, _Grain, _Sat, _Lift, _White, _SkinMask;
            sampler2D _VideoTex; float4 _VideoRect; float4 _VisUV; float _FilmOn, _FGate, _FGateRound, _FVig, _FilmFlicker;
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
                // 12/14 손가락 가리기: 같은 자리의 영상 색이 살색(주황 · 밝음)이면 화면을 그리지 않음 → 엄지가 화면 위로 보임.
                // 영상 속 폰 화면은 늘 검어서 살색과 잘 갈림. 폰 둘레를 넘친 부분(테이블 나무색 · 손바닥)도 같이 깎임
                if (_SkinMask > 0 && _VideoRect.z > _VideoRect.x)
                {
                    float2 vuv = (sp - _VideoRect.xy) / (_VideoRect.zw - _VideoRect.xy);
                    float3 v = tex2Dlod(_VideoTex, float4(vuv, 0, 0)).rgb;
                    float lum = dot(v, float3(0.299, 0.587, 0.114));
                    float skin = smoothstep(0.06, 0.16, v.r - v.b) * smoothstep(0.16, 0.28, lum);
                    a *= 1 - skin * _SkinMask;
                }
                // 12/16 밤 사용자: 마트에서 폰을 낮게 들면 켜진 화면이 아래 영상 밖(필름 가장자리 어둠 위)까지 그려졌음
                // → 보이는 영상 밖은 지우고, 영상과 같은 필름 램프 · 프레임 가장자리 어둠 · 깜빡임을 받음 (LowerLook filmColor와 같은 식)
                if (_VideoRect.z > _VideoRect.x)
                {
                    float2 vuv = (sp - _VideoRect.xy) / (_VideoRect.zw - _VideoRect.xy);
                    a *= step(_VisUV.x, vuv.x) * step(vuv.x, _VisUV.z) * step(_VisUV.y, vuv.y) * step(vuv.y, _VisUV.w);
                    if (_FilmOn > 0.5)
                    {
                        float asp = (_VideoRect.z - _VideoRect.x) / max(1, _VideoRect.w - _VideoRect.y);
                        float2 cc = (vuv - 0.5) * float2(asp, 1);
                        float dd = length(cc) / (0.5 * sqrt(asp * asp + 1));
                        c *= (1 - _FVig * 0.42 * smoothstep(0.3, 1.05, dd)) * _FilmFlicker;
                        float2 pg = abs(vuv - 0.5) * float2(asp, 1);
                        float2 qg = pg - (float2(asp, 1) * 0.5 - _FGateRound);
                        float sd = length(max(qg, 0)) + min(max(qg.x, qg.y), 0) - _FGateRound;
                        float gk = lerp(1, 1 - smoothstep(-0.03, 0.0, sd), _FGate);
                        c *= gk; a *= gk;   // 12/16 밤 2차: 색만 어둡게 하면 맨 아래 몇 줄이 영상(2)보다 밝게(23) 남음 → 투명도도 같이 빼서 영상의 어두운 가장자리가 비침
                    }
                }
                return fixed4(c * i.color.rgb, a * i.color.a);     // 12/14: 화면 켜짐 정도(검게 → 밝게)를 색으로 받음
            }
            ENDCG
        }
    }
}
