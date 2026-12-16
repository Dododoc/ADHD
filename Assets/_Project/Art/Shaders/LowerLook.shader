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
        // 12/16 필름 영사 (Docs/FILM_PROJECTION_1216.md). 값은 LowerScreenFilm.cs가 매 프레임 넣음. _FilmOn 0이면 아래는 전부 건너뜀
        _FilmOn ("필름: 켜기", Float) = 0
        _DustTex ("필름: 먼지 · 머리카락 그림 (R)", 2D) = "black" {}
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
            // 12/17 투명 눈꺼풀: 감는 부분은 영상이 투명해져 뒤 생각 공간이 보임 (LowerScreenCutFx.SetLids가 값을 넣음)
            float4 _LidRect; float _LidOn, _LidH, _LidArc, _LidFe, _Dip;
            float LidAlpha(float2 local)
            {
                if (_LidOn < 0.5) return 0;
                float2 f = (local - _LidRect.xy) / max(_LidRect.zw - _LidRect.xy, 1e-4);
                float u = f.x * 2 - 1, B = max(_LidArc + _LidFe, 1e-4);
                float edge = (_LidArc / B) * (1 - u * u), fe = max(_LidFe / B, 1e-4);
                float at = smoothstep(0, 1, saturate(((_LidH - (1 - f.y)) / B - edge) / fe));
                float ab = smoothstep(0, 1, saturate(((_LidH - f.y) / B - edge) / fe));
                return max(at, ab);
            }
            float4 _ClipRect;

            sampler2D _MainTex; float4 _MainTex_TexelSize;
            float _Mode, _Contrast, _Brightness, _Steps, _Grain, _Line, _LineWidth, _Accent, _ColorAmt, _RefWidth, _PixelCols, _PixelSteps, _PixelChroma, _PixelLine;
            // 12/16 필름 영사
            sampler2D _DustTex;
            float _FilmOn, _FilmSeed, _FilmFlicker, _FilmZoom;
            float _FGrain, _FGrainSize, _FDust, _FDustSign, _FHal, _FHalRadius, _FPrint, _FVig, _FHot, _FGate, _FGateRound;
            float _FFlash, _FSlip, _FSplice, _FSplicePos;
            float4 _FShift, _FScratch, _FDustST;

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

            // ---- 12/16 필름 영사: 화면 안 그림에 거는 것 (켜고 끄기 · 세기는 LowerScreenFilm.cs) ----
            // 필름 위치: 아주 조금 확대(가장자리가 비지 않게) + 프레임 흔들림(gate weave) + 장면 바뀔 때 프레임 미끄러짐(slip)
            float2 filmUV(float2 uv)
            {
                uv = (uv - 0.5) / max(_FilmZoom, 0.5) + 0.5 + _FShift.xy;
                uv.y = uv.y + _FSlip;
                return float2(uv.x, frac(uv.y));
            }

            float3 filmColor(float3 col, float2 uv, float2 uv0, float2 ref, float aspect)
            {
                float2 px = uv0 * ref;
                // 할레이션: 밝은 곳 둘레가 붉게 번짐 (필름 뒤에서 빛이 되비침). 둘레 12곳만 읽음
                if (_FHal > 0.001)
                {
                    float3 h = 0;
                    float2 r = _FHalRadius / ref;
                    [unroll] for (int k = 0; k < 6; k++)
                    {
                        float a = k * 1.0472 + 0.3;
                        float2 d = float2(cos(a), sin(a));
                        h += max(src(uv + d * r) - 0.62, 0);
                        h += 0.6 * max(src(uv + d * r * 2.2) - 0.62, 0);
                    }
                    h /= 9.6;
                    col += dot(h, float3(0.33, 0.34, 0.33)) * float3(1.0, 0.42, 0.22) * _FHal * 2.2;
                }
                // 인화 필름 색: 살짝 바랜 채도 · 따뜻한 색 · 검정이 들뜸 · 밝은 곳 부드럽게
                if (_FPrint > 0.001)
                {
                    float l = lum(col);
                    col = lerp(col, l.xxx, 0.16 * _FPrint);
                    col *= lerp(float3(1, 1, 1), float3(1.045, 1.0, 0.89), _FPrint);
                    col = col * (1 - 0.07 * _FPrint) + float3(0.05, 0.036, 0.022) * _FPrint;
                    float3 over = max(col - 0.8, 0);
                    col -= over * over * 1.6 * _FPrint;
                }
                // 영사기 램프: 가운데가 조금 밝고(hot spot) 가장자리로 떨어짐 + 깜빡임
                float2 c = (uv0 - 0.5) * float2(aspect, 1);
                float d = length(c) / (0.5 * sqrt(aspect * aspect + 1));
                col *= 1 + _FHot * 0.1 * (1 - d * d) - _FVig * 0.42 * smoothstep(0.3, 1.05, d);
                col *= _FilmFlicker;
                // 알갱이: 초당 24번 바뀜, 중간 밝기에서 가장 셈 (기준 폭 1664에서 _FGrainSize 화소 크기)
                if (_FGrain > 0.001)
                {
                    float2 gp = floor(px / max(_FGrainSize, 0.5));
                    float g = (hash(gp + _FilmSeed * 37.1) + hash(gp + float2(17.3, 5.1) + _FilmSeed * 11.7)) * 0.5 - 0.5;
                    float l = saturate(lum(col));
                    col += g * _FGrain * (0.35 + 2.6 * l * (1 - l)) * 0.55;
                }
                // 먼지 · 머리카락: 그림 한 장을 매 프레임 다른 자리 · 크기로 (프레임마다 먼지가 다름). 대부분 검은 점, 가끔 흰 점
                if (_FDust > 0.001)
                {
                    float dm = tex2D(_DustTex, uv0 * _FDustST.xy + _FDustST.zw).r;
                    float3 dc = _FDustSign > 0 ? float3(0.92, 0.9, 0.84) : float3(0.03, 0.025, 0.02);
                    col = lerp(col, dc, saturate(dm * _FDust));
                }
                // 세로 긁힘: 두 줄까지, 위아래로 끊기며 밝게
                [unroll] for (int s = 0; s < 2; s++)
                {
                    float sx = s == 0 ? _FScratch.x : _FScratch.y, sa = s == 0 ? _FScratch.z : _FScratch.w;
                    if (sa > 0.001)
                    {
                        float dx = (uv0.x - sx) * ref.x;
                        float brk = step(0.25, hash(float2(floor(uv0.y * 23 + _FilmSeed * 3), s + 1)));
                        col = lerp(col, float3(0.85, 0.83, 0.78), exp(-dx * dx * 0.6) * sa * brk);
                    }
                }
                // 프레임 가장자리: 둥근 모서리로 부드럽게 어두워짐 (영사창 모양)
                if (_FGate > 0.001)
                {
                    float2 p = abs(uv0 - 0.5) * float2(aspect, 1);
                    float2 half_ = float2(aspect, 1) * 0.5;
                    float rr = _FGateRound;
                    float2 q = p - (half_ - rr);
                    float sd = length(max(q, 0)) + min(max(q.x, q.y), 0) - rr;     // 0 = 가장자리, 안쪽은 음수
                    col *= lerp(1, 1 - smoothstep(-0.03, 0.0, sd), _FGate);
                }
                // 장면 바뀜: 이음매 띠(splice) · 노출이 튐(flash)
                if (_FSplice > 0.001)
                {
                    float b = abs(uv0.y - _FSplicePos);
                    col = lerp(col, float3(0.9, 0.88, 0.82), smoothstep(0.012, 0.004, b) * _FSplice);
                    col *= 1 - 0.5 * _FSplice * smoothstep(0.02, 0.012, b) * step(0.012, b);
                }
                col = lerp(col, float3(1.0, 0.96, 0.86), saturate(_FFlash));
                return col;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                #ifdef UNITY_UI_CLIP_RECT
                clip(UnityGet2DClipping(i.local,_ClipRect)-.5);
                #endif
                float2 uv0 = i.uv;
                bool film = _FilmOn > 0.5;
                if (film) i.uv = filmUV(i.uv);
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
                if (film)
                {
                    float wrapLine = 1 - (1 - smoothstep(0.0, 0.03, i.uv.y)) * step(0.0005, abs(_FSlip));   // 미끄러질 때 프레임 사이 검은 줄
                    wrapLine *= 1 - (1 - smoothstep(1.0, 0.97, i.uv.y)) * step(0.0005, abs(_FSlip));
                    col = filmColor(col, i.uv, uv0, ref, aspect) * wrapLine;
                }
                return fixed4(fromDisplay(saturate(col)), (1 - LidAlpha(i.local)) * (1 - saturate(_Dip))) * i.color;
            }
            ENDCG
        }
    }
}
