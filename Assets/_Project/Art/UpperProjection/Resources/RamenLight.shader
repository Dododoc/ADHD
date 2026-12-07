Shader "UpperProjection/Ramen Light"
{
    Properties
    {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        _GoldRibbonBackground ("Ribbon background", 2D) = "black" {}
        _Grains ("Grain layer", Float) = 0
        _Motion ("Time, formation, release, attention", Vector) = (0,0,0,0)
        _Gaze ("Pointer in artwork", Vector) = (.5,.5,0,0)
        _SourceSize ("Source pixel dimensions", Vector) = (342,192,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "../ThoughtGold.hlsl"
            sampler2D _MainTex, _GoldRibbonBackground;
            float4 _Motion, _Gaze, _SourceSize, _ChopPose, _LagPose;
            float _Grains;

            float gaussian(float2 p) { return exp(-dot(p,p)); }
            float noiseAt(float2 p) { return frac(sin(dot(p, float2(12.9898,78.233))) * 4375.5453); }
            float noodle(float2 uv)
            {
                float column = .536 + .035 * (uv.y - .55) + .015 * sin(uv.y*22.);
                return gaussian(float2((uv.x-column)/.054, (uv.y-.626)/.154));
            }
            // Coordinates measured on the original 342 x 192 plate, bottom-left origin.
            static const float2 artSize = float2(342,192);
            static const float2 handle = float2(278,168);
            static const float2 grip = float2(185,144);
            static const float2 lowerEnd = float2(282,163);
            static const float2 upperEnd = float2(278,174);

            float2 rotatePair(float2 p, float2 cs)
            {
                return float2(cs.x*p.x-cs.y*p.y, cs.y*p.x+cs.x*p.y);
            }
            float2 movedStick(float2 p, float4 pose)
            {
                return handle + rotatePair(p-handle,pose.xy) + pose.zw;
            }
            float2 originalStick(float2 p)
            {
                return handle + rotatePair(p-handle-_ChopPose.zw, _ChopPose.xy*float2(1,-1));
            }
            float shaftDistance(float2 p, float2 start, float2 end)
            {
                float2 axis = end-start;
                float t = saturate(dot(p-start,axis)/dot(axis,axis));
                return length(p-start-axis*t);
            }
            float shafts(float2 p)
            {
                float lower = shaftDistance(p,grip-float2(0,2),lowerEnd);
                float upper = shaftDistance(p,grip,upperEnd);
                // The first few pixels are wrapped in noodles and ride with the pinched tuft.
                return (1-smoothstep(2.8,5.4,min(lower,upper)))*smoothstep(184,195,p.x);
            }

            float exterior(float2 uv)
            {
                float r = length((uv-float2(.493,.451))/float2(.223,.320));
                return smoothstep(1.02,1.34,r);
            }
            float2 current(float2 uv, float t)
            {
                float wave = 13.5*uv.x + 4.3*uv.y - 1.55*t;
                float eddy = 8.2*uv.y - 5.7*uv.x + .82*t;
                return float2(6.5*sin(wave*.59)+2.7*cos(eddy),
                              6.4*sin(wave)+2.2*sin(eddy+wave*.48));
            }
            float2 surfaceDrift(float2 uv)
            {
                float t = _Motion.x;
                float2 p = uv*artSize;
                float focus = _Motion.w * gaussian((uv-_Gaze.xy)*float2(4.3,3.3));
                float2 inlet = (p-float2(182,140))/float2(18,16);
                float tuft = 1-smoothstep(.37,1.55,length(inlet));
                float hanging = noodle(uv) * smoothstep(88.,119.,p.y);
                float follow = max(tuft,hanging);
                float tension = smoothstep(94.,142.,p.y);
                float2 tip = movedStick(grip,_ChopPose)-grip;
                float2 delayedTip = movedStick(grip,_LagPose)-grip;
                float2 fibre = follow*lerp(delayedTip,tip,tension);
                fibre.x += hanging*(1-tension)*4.2*sin(t*1.8+p.y*.09);
                float2 brothPoint = (uv-float2(.495,.438))*float2(5.5,5.8);
                float broth = 1-smoothstep(.65,1.,length(brothPoint));
                float2 ripple = float2(1.2*sin(23.*length(brothPoint)-t*1.72),.85*cos(uv.x*40.+t*1.21));
                float2 stream = exterior(uv)*current(uv,t)*(1+.32*focus);
                // Keep the normal component inside the texture at the frame edges.
                // The tangential current continues to carry the highlights past the frame.
                float2 edge = min(uv,1-uv)*artSize;
                stream *= smoothstep(0.,16.,edge);
                return (fibre + stream + broth*ripple*(1+.35*focus))/artSize;
            }
            // Reconstruct just the narrow area uncovered when the two shafts swing away.
            float3 underSticks(float2 uv)
            {
                float3 original = tex2D(_MainTex,uv).rgb;
                float2 p = uv*artSize;
                float cover = shafts(p);
                if (cover < .001) return original;
                float y0 = grip.y-2 + (p.x-grip.x)*(lowerEnd.y-grip.y+2)/(lowerEnd.x-grip.x)-6;
                float y1 = grip.y + (p.x-grip.x)*(upperEnd.y-grip.y)/(upperEnd.x-grip.x)+6;
                float3 below = tex2D(_MainTex,float2(uv.x,y0/artSize.y)).rgb;
                float3 above = tex2D(_MainTex,float2(uv.x,y1/artSize.y)).rgb;
                return lerp(original,lerp(below,above,saturate((p.y-y0)/(y1-y0))),cover);
            }

            // Four routes follow the lower current, the returning eddy and two rising wisps.
            void streamGrain(float route, float seed, out float2 uv, out float2 tangent, out float envelope)
            {
                float2 a,b,c,d;
                if(route<1.5) { a=float2(-.06,.42); b=float2(.17,-.03); c=float2(.65,-.10); d=float2(1.07,.42); }
                else if(route<2.5) { a=float2(1.07,.64); b=float2(.84,.61); c=float2(.80,.06); d=float2(.52,-.08); }
                else if(route<3.5) { a=float2(-.04,1.03); b=float2(.19,.68); c=float2(.27,1.08); d=float2(.52,.77); }
                else { a=float2(.57,.77); b=float2(.66,.84); c=float2(.57,.96); d=float2(.71,1.07); }
                float speed = lerp(.085,.17,seed);
                float t = frac(seed*48.713 + _Motion.x*speed);
                float s = 1-t;
                uv = s*s*s*a + 3*s*s*t*b + 3*s*t*t*c + t*t*t*d;
                tangent = normalize(artSize*(s*s*(b-a)+2*s*t*(c-b)+t*t*(d-c)));
                float2 normal = float2(-tangent.y,tangent.x);
                float spread = 3.2*sin(t*10.+seed*37.)+1.45*sin(t*21.+seed*7.-_Motion.x*.8);
                uv += (normal*spread + current(uv,_Motion.x)*.83)/artSize;
                envelope = smoothstep(0,.13,t)*(1-smoothstep(.84,1.,t));
            }

            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 home:TEXCOORD1; fixed4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float4 tint:COLOR; };
            v2f vert(appdata v)
            {
                v2f o;
                o.uv = v.uv;
                o.tint = 1;
                if (_Grains > .5)
                {
                    if (v.home.z > .5)
                    {
                        float seed = v.home.w;
                        float2 uv, tangent;
                        float envelope;
                        streamGrain(v.home.z,seed,uv,tangent,envelope);
                        float3 rgb = lerp(float3(.53,.46,.85),float3(.94,.87,1),seed*seed);
                        #ifndef UNITY_COLORSPACE_GAMMA
                        rgb = GammaToLinearSpace(rgb);
                        #endif
                        float2 normal = float2(-tangent.y,tangent.x);
                        float2 k = 2*v.uv-1;
                        float2 bead = tangent*k.x*(.65+2.15*seed*seed) + normal*k.y*(.30+.32*seed);
                        v.vertex.xy += (uv-.5)*_SourceSize.xy + bead;
                        float wake = .69+.31*sin(_Motion.x*2.1+seed*32.);
                        o.tint = float4(rgb,envelope*wake*(.23+.58*seed)*smoothstep(.15,.90,_Motion.y)*(1-_Motion.z));
                        o.vertex = UnityObjectToClipPos(v.vertex);
                        return o;
                    }
                    float2 uv = v.home.xy / _SourceSize.xy + .5;
                    float seed = noiseAt(floor(uv*_SourceSize.xy));
                    float reveal = smoothstep(seed*.32,.70+seed*.29,_Motion.y);
                    float travel = 1-reveal;
                    float2 p = uv*artSize;
                    float2 delta = lerp(surfaceDrift(uv), (movedStick(p,_ChopPose)-p)/artSize, shafts(p));
                    delta += travel * float2(-.30-.47*seed, .18*sin(seed*25.+uv.x*13.+reveal*6.)+.10*(.5-uv.y));
                    delta += _Motion.z * float2(.30+.49*seed, .19*sin(uv.x*9.+seed*17.+_Motion.z*4.));
                    float lift = frac(_Motion.x*(.19+.08*seed)+seed*7.);
                    float steam = noodle(uv)*smoothstep(.72,.96,seed)*reveal;
                    delta += steam*lift*float2(.032*sin(lift*6.+_Motion.x+seed*21.),.28);
                    float radius = lerp(.24,.70,seed)*(1+.20*travel);
                    v.vertex.xy += delta*_SourceSize.xy + (2*v.uv-1)*radius;
                    o.tint = v.color;
                    o.tint.rgb = lerp(o.tint.rgb,float3(.94,.85,1),.25+travel*.35);
                    #ifndef UNITY_COLORSPACE_GAMMA
                    o.tint.rgb = GammaToLinearSpace(o.tint.rgb);
                    #endif
                    o.tint.a = saturate((.36+.64*travel+steam*.44)*(1-_Motion.z)*smoothstep(0,.09,_Motion.y));
                }
                o.vertex = UnityObjectToClipPos(v.vertex);
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                if (_Grains > .5)
                {
                    float r = length(i.uv*2-1);
                    return float4(ThoughtGold(i.tint.rgb), i.tint.a*(1-smoothstep(.20,1.,r)));
                }
                float2 uv = i.uv;
                // Inverse-warp the fibres, then lay the rigid pair down at its new pose.
                float2 source = uv-surfaceDrift(uv);
                source = uv-surfaceDrift(source);
                if (uv.x>.43 && uv.x<.64 && uv.y>.55 && uv.y<.91)
                    source = uv-surfaceDrift(source);
                source = saturate(source);
                float3 ink = underSticks(source);
                float t = _Motion.x;
                float pulse = .5+.5*cos(source.x*17.5-source.y*8.-t*2.8);
                float crest = pulse*pulse*pulse;
                float glint = exterior(source)*(.65*crest-.10);
                glint += .18*noodle(source)*sin(source.y*38.-t*3.8);
                ink *= 1+glint;
                float2 rod = originalStick(uv*artSize);
                float coverage = shafts(rod);
                if (coverage>.001)
                    ink = lerp(ink, tex2D(_MainTex,rod/artSize).rgb,coverage);
                float arrival = .10+.30*uv.x+.085*sin(uv.y*16.+uv.x*6.);
                float assembled = smoothstep(arrival,arrival+.51,_Motion.y);
                float opacity=assembled*(1-smoothstep(0,.85,_Motion.z));
                float3 ribbon=tex2D(_GoldRibbonBackground,uv).rgb;
                float3 foreground=ThoughtGold(ink)*opacity;
                float rearAlpha=saturate(max(ribbon.r,max(ribbon.g,ribbon.b)));
                float alpha=opacity+(1-opacity)*rearAlpha;
                return float4(BehindGold(foreground,ribbon)/max(.0001,alpha),alpha);
            }
            ENDCG
        }
    }
}
