// 12/16 필름 영사: 아래 화면 둘레의 빛 (Docs/FILM_PROJECTION_1216.md). LowerScreenFilm.cs가 RawImage 네 장에 씀.
// _Kind 0 = 빛 번짐(영상 둘레로 영상 색 빛이 번짐, 더하기) · 1 = 빛줄기(위 생각 공간에서 영상으로 내려오는 영사 빛, 더하기)
//       2 = 리더(시작 카운트다운 판, 덮기) · 3 = 램프(필름 없이 빈 빛, 덮기 — 시작 · 끝)
Shader "ADHD/LowerFilmLight"
{
    Properties
    {
        [PerRendererData] _MainTex ("영상을 작게 줄인 그림 (빛 번짐 색)", 2D) = "black" {}
        _Kind ("종류", Float) = 0
        _Amt ("세기", Float) = 0
        _Flicker ("깜빡임 곱", Float) = 1
        _Margin ("빛 번짐: 둘레 여백 (프레임 높이 비율, 가로 · 세로)", Vector) = (0.3, 0.3, 0, 0)
        _Falloff ("빛 번짐: 줄어드는 거리", Float) = 0.12
        _Aspect ("프레임 가로/세로", Float) = 1.7778
        _Seed ("프레임 번호", Float) = 0
        _LeaderT ("리더: 한 숫자 안 진행 0~1", Float) = 0
        _Col ("빛 색", Color) = (1, 0.93, 0.8, 1)
        _Src ("빛줄기: 렌즈 폭 (빛줄기 판 폭 비율)", Float) = 0.04
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Pass
        {
            Blend One OneMinusSrcAlpha     // 더하기(알파 0) · 덮기(알파 1)를 한 판에서 (색은 미리 곱해 둠)
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Kind, _Amt, _Flicker, _Falloff, _Aspect, _Seed, _LeaderT, _Src;
            float4 _Margin; fixed4 _Col;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            float hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            float vnoise(float x) { float i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(hash(float2(i, 3.1)), hash(float2(i + 1, 3.1)), f); }
            // 리더 · 램프 판 가장자리: 영상의 가장자리 녹임(LowerEdge: 옆 12% · 아래 4% · 위 28%)과 비슷하게 부드럽게
            float edgeMask(float2 uv)
            {
                return smoothstep(0.0, 0.1, uv.x) * smoothstep(0.0, 0.1, 1 - uv.x) * smoothstep(0.0, 0.04, uv.y) * smoothstep(0.0, 0.22, 1 - uv.y);
            }
            float3 lin(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return GammaToLinearSpace(c);
            #endif
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float a = i.color.a;
                if (_Kind < 0.5)
                {
                    // 판 = 프레임을 둘레 여백만큼 넓힌 것. p = 프레임 안 좌표 (0~1이 영상)
                    float2 m = _Margin.xy / float2(_Aspect, 1);
                    float2 p = i.uv * (1 + 2 * m) - m;
                    float dx = max(0, max(-p.x, p.x - 1)) * _Aspect, dy = max(0, max(-p.y, p.y - 1));
                    float d = length(float2(dx, dy));
                    if (d <= 0) return 0;
                    // 가장 가까운 영상 가장자리 쪽 색(아주 흐린 8×5 그림, 가장자리에서 조금 안쪽)과 전체 평균을 반씩 → 막대 모양이 안 생기게
                    float3 c = lerp(tex2Dlod(_MainTex, float4(clamp(p, 0.15, 0.85), 0, 0)).rgb, tex2Dlod(_MainTex, float4(0.5, 0.5, 0, 0)).rgb, 0.5);
                    float dm = min(_Margin.x, _Margin.y);
                    // 12/16 점검: 경계에서 바로 가장 밝으면 어두운 가장자리 띠 바깥에 빛 막대가 붙어 보였음 → 조금 떨어져서 차오르고, 판 끝에서 0
                    float g = exp(-d / max(_Falloff, 0.01)) * smoothstep(0.0, 0.06, d) * smoothstep(dm, dm * 0.55, d);
                    return float4(c * g * _Amt * _Flicker * a, 0);
                }
                if (_Kind < 1.5)
                {
                    // 빛줄기: 위(렌즈, v=1)에서 아래(영상, v=0)로 넓어지는 원뿔. 결이 있는 빛살 + 떠다니는 먼지
                    float v = i.uv.y, u = i.uv.x - 0.5;
                    float halfW = lerp(0.5, _Src * 0.5, v);
                    float inBeam = smoothstep(halfW, halfW * 0.55, abs(u));
                    float ang = u / max(halfW, 1e-3);
                    float rays = 0.65 + 0.35 * vnoise(ang * 9 + _Time.y * 0.07) * vnoise(ang * 23 - _Time.y * 0.04 + 7);
                    float along = smoothstep(0, 0.18, v) * smoothstep(1, 0.88, v) * (0.45 + 0.55 * v);
                    float b = inBeam * rays * along;
                    // 먼지: 칸마다 하나, 천천히 떠다니고 빛 안에서만 반짝임
                    float2 q = float2(i.uv.x * _Aspect, i.uv.y) * 26 + float2(0, _Time.y * 0.12);
                    float2 id = floor(q), f = frac(q) - 0.5;
                    float2 o = float2(hash(id), hash(id + 9.1)) - 0.5;
                    o += 0.25 * float2(sin(_Time.y * 0.5 + hash(id) * 6.28), cos(_Time.y * 0.37 + hash(id + 2) * 6.28));
                    float mote = smoothstep(0.07, 0.0, length(f - o * 0.7)) * step(0.72, hash(id + 4.7));
                    mote *= 0.5 + 0.5 * sin(_Time.y * (1.5 + hash(id + 1.3) * 2) + hash(id) * 6.28);
                    float3 c = lin(_Col.rgb) * (b + mote * inBeam * 1.6);
                    return float4(c * _Amt * _Flicker * a, 0);
                }
                if (_Kind < 2.5)
                {
                    // 리더 판: 따뜻한 회색 바탕 · 두 동그라미 · 십자 · 시계 방향으로 도는 어두운 부채꼴. 숫자는 위에 얹은 글자
                    float2 c = (i.uv - 0.5) * float2(_Aspect, 1);
                    float r = length(c);
                    float3 col = float3(0.62, 0.6, 0.56);
                    float ang = atan2(c.x, c.y) / 6.2832 + 0.5;               // 위에서 시계 방향 0~1
                    col *= lerp(1, 0.55, step(ang, _LeaderT) * step(r, 0.47));
                    float ring = smoothstep(0.006, 0.0, abs(r - 0.36)) + smoothstep(0.006, 0.0, abs(r - 0.42));
                    float cross_ = smoothstep(0.003, 0.0, abs(c.x)) + smoothstep(0.003, 0.0, abs(c.y));
                    col = lerp(col, float3(0.1, 0.09, 0.08), saturate(ring + cross_) * 0.85);
                    col *= 1 - 0.45 * smoothstep(0.35, 0.95, r);
                    col += (hash(floor(i.uv * float2(900, 500)) + _Seed * 13.3) - 0.5) * 0.09;
                    col *= _Flicker;
                    float3 lc = lin(saturate(col));
                    float e = edgeMask(i.uv);
                    return float4(lc * _Amt * a * e, _Amt * a * e);
                }
                {
                    // 램프: 필름 없이 영사기 빛만 (가운데 밝고 가장자리 어두움, 먼지 낀 렌즈의 얼룩)
                    float2 c = (i.uv - 0.5) * float2(_Aspect, 1);
                    float d = length(c) / (0.5 * sqrt(_Aspect * _Aspect + 1));
                    float3 col = lin(_Col.rgb) * (1.0 - 0.55 * smoothstep(0.1, 1.0, d));
                    col *= 0.92 + 0.08 * vnoise(i.uv.x * 7 + _Seed * 0.3) * vnoise(i.uv.y * 5 - _Seed * 0.2 + 4);
                    col *= _Flicker;
                    float e = edgeMask(i.uv);
                    return float4(col * _Amt * a * e, _Amt * a * e);
                }
            }
            ENDCG
        }
    }
}
