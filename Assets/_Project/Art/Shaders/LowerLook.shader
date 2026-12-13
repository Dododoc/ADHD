// 아래 화면(1인칭 영상) 후처리: 흑백 톤. 검정 바탕의 만화 풍으로, 밝기를 3~4단계로 끊고 단계 경계를 알갱이로 흩뜨리고 윤곽에 잉크 선을 긋는다.
// 위 화면(검정 바탕의 흰 점)과 맞추려는 것 (12/7 결정). 영상에 굽지 않고 여기서 얹으므로 실행 중에 세기를 바꿀 수 있다.
// _Mode 2 = 픽셀화 (비교용): 화면을 큰 칸으로 나누고, 칸마다 밝기와 색을 몇 단계로 끊어 단색 덩어리로 만든다.
Shader "ADHD/LowerLook"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Mode ("방식 (0 끔, 1 흑백 톤, 2 픽셀화)", Float) = 1
        _Contrast ("대비 (1 = 원본)", Range(0.5, 2.5)) = 1.3
        _Brightness ("밝기 (1 = 원본)", Range(0.3, 1.5)) = 1.1
        _Steps ("톤 단계 수", Range(2, 8)) = 4
        _Grain ("알갱이", Range(0, 0.4)) = 0.12
        _Line ("윤곽선 세기", Range(0, 1)) = 1
        _LineWidth ("윤곽선 굵기 (기준 화소)", Range(0.5, 4)) = 1.6
        _Accent ("따뜻한 색 남기기", Range(0, 1)) = 0
        _ColorAmt ("컬러 톤: 원래 색을 끊은 밝기에 얹기 (1 = 컬러, 0 = 흑백)", Range(0, 1)) = 0
        _RefWidth ("알갱이 기준 폭 (px)", Float) = 1664
        _PixelCols ("픽셀화: 가로 칸 수", Range(120, 480)) = 320
        _PixelSteps ("픽셀화: 밝기 단계 수", Range(3, 12)) = 5
        _PixelChroma ("픽셀화: 색 단계 수 (2 = 색 수가 적음, 4 = 원래 색에 가까움)", Range(2, 4)) = 3
        _PixelLine ("픽셀화: 윤곽선 세기 (0 = 없음)", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float2 local : TEXCOORD1; };
            float4 _ClipRect;

            sampler2D _MainTex; float4 _MainTex_TexelSize;
            float _Mode, _Contrast, _Brightness, _Steps, _Grain, _Line, _LineWidth, _Accent, _ColorAmt, _RefWidth, _PixelCols, _PixelSteps, _PixelChroma, _PixelLine;

            v2f vert(appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; o.local = v.vertex.xy; return o;
            }

            // 밝기 기준은 화면에 보이는 값(감마) 기준이라, 선형 색 공간에서는 감마로 바꿔 계산하고 끝에 되돌린다
            float3 toDisplay(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return LinearToGammaSpace(c);
            #endif
            }
            float3 fromDisplay(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return GammaToLinearSpace(c);
            #endif
            }

            float lum(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }
            float3 src(float2 uv) { return toDisplay(tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb); }
            float hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            // 따뜻한 색(주황 · 살구 · 빨강)인 정도
            float warmth(float3 c)
            {
                float mx = max(c.r, max(c.g, c.b)), mn = min(c.r, min(c.g, c.b));
                float sat = mx > 0 ? (mx - mn) / max(mx, 1e-5) : 0;
                return saturate((c.r - c.b) * 3) * step(c.g, c.r) * saturate(sat * 3);
            }

            // 윤곽: 색의 차이 (기준 화소 d 만큼 떨어진 네 곳). 밝기만 보면 밝기가 같은 주황 · 파랑 상자 사이에 선이 안 생긴다
            float edge(float2 uv, float2 ref, float d)
            {
                float2 o = d / ref;
                float3 gx = src(uv + float2(o.x, 0)) - src(uv - float2(o.x, 0));
                float3 gy = src(uv + float2(0, o.y)) - src(uv - float2(0, o.y));
                return sqrt(dot(gx, gx) + dot(gy, gy)) * 0.5;
            }

            // 픽셀화: 칸 하나의 평균 색 (칸 안의 네 곳. 한 곳만 읽으면 영상이 움직일 때 칸이 깜빡인다)
            float3 cell(float2 id, float2 grid)
            {
                float2 c = (id + 0.5) / grid, q = 0.25 / grid;
                return (src(c + float2(-q.x, -q.y)) + src(c + float2(q.x, -q.y)) + src(c + float2(-q.x, q.y)) + src(c + q)) * 0.25;
            }

            // 픽셀화: 밝기를 steps 단계로, 색(밝기에 대한 비율)을 1/chroma 간격으로 끊는다.
            // 색을 밝기에 대한 비율로 끊어야 어두운 남색이 쨍한 파랑으로 튀지 않는다
            float3 quant(float3 c, float steps, float chroma)
            {
                float k = max(1, floor(chroma + 0.5));
                float n = max(2, floor(steps + 0.5));
                float y = (c.r + 2 * c.g + c.b) * 0.25;
                float2 ch = float2((c.r - c.b) * 0.5, (2 * c.g - c.r - c.b) * 0.25) / max(y, 0.04);
                float yq = (min(floor(y * n), n - 1) + 0.5) / n;      // 단계의 가운데 값: 가장 어두운 단계도 새까맣지 않아 어두운 면에 검은 구멍이 안 생긴다
                ch = floor(ch * k + 0.5) / k * yq;
                return saturate(float3(yq + ch.x - ch.y, yq + ch.y, yq - ch.x - ch.y));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                #ifdef UNITY_UI_CLIP_RECT
                clip(UnityGet2DClipping(i.local,_ClipRect)-.5);
                #endif
                float3 raw = toDisplay(tex2D(_MainTex, i.uv).rgb);
                float aspect = _MainTex_TexelSize.z / max(1, _MainTex_TexelSize.w);
                float2 ref = float2(_RefWidth, _RefWidth / aspect);
                float2 px = i.uv * ref;                                      // 기준 폭에서의 화소 좌표
                float3 col = raw;

                if (_Mode > 1.5)
                {
                    float cols = max(1, floor(_PixelCols + 0.5));
                    float2 grid = float2(cols, max(1, floor(cols / aspect + 0.5)));
                    float2 id = floor(i.uv * grid);
                    float3 c = cell(id, grid);
                    col = quant(c, _PixelSteps, _PixelChroma);
                    if (_PixelLine > 0.001)      // 윤곽선: 오른쪽 · 아래 칸과 색이 크게 다르면 한 칸 굵기의 어두운 선
                    {
                        float3 dx = cell(id + float2(1, 0), grid) - c, dy = cell(id - float2(0, 1), grid) - c;
                        float e = step(0.3, sqrt(max(dot(dx, dx), dot(dy, dy))));
                        col = lerp(col, float3(0.03, 0.05, 0.1), e * _PixelLine);
                    }
                }
                else if (_Mode > 0.5)
                {
                    float l = saturate(((lum(raw) - 0.5) * _Contrast + 0.5) * _Brightness);
                    float n = hash(floor(px) + floor(_Time.y * 12) * 17.0) - 0.5;   // 초당 12번 바뀌는 알갱이 (멈춘 알갱이는 화면의 얼룩처럼 보임)
                    float steps = max(2, floor(_Steps + 0.5));
                    float q = min(floor(saturate(l + n * _Grain) * steps), steps - 1) / (steps - 1);
                    float3 ink = float3(0.012, 0.014, 0.02);
                    float3 mono = q * float3(0.95, 0.96, 0.98) + ink;
                    float3 tint = raw * (q / max(lum(raw), 0.05));            // 원래 색을 끊은 밝기에 맞춤
                    col = lerp(mono, saturate(tint), max(warmth(raw) * _Accent, _ColorAmt));
                    float e = saturate((edge(i.uv, ref, _LineWidth) - 0.06) * 10);
                    col = lerp(col, ink, e * _Line);
                }
                return fixed4(fromDisplay(col), 1) * i.color;
            }
            ENDCG
        }
    }
}
