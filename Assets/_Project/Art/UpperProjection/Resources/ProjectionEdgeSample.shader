Shader "Hidden/Projection/Edge Sample"
{
    Properties { _MainTex ("Art", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment sampleEdge
            #include "UnityCG.cginc"
            sampler2D _MainTex, _FilmStart, _FilmEnd;
            float4 _FilmMap, _ArtMap, _Film, _Dim;

            float3 samplePicture(float2 coord)
            {
                float height = (coord.y*2-1)*_Film.w;
                if (height >= 0)
                {
                    float2 uv = (float2(coord.x,height)-.5)*_ArtMap.xy+.5;
                    if (any(uv<0) || any(uv>1)) return 0;
                    uv.y = _ArtMap.z + uv.y*_ArtMap.w;
                    return tex2D(_MainTex,uv).rgb;
                }
                float2 frame = float2(coord.x,height)*_FilmMap.xy+_FilmMap.zw;
                float2 uv = (frame-.5)/max(.001,_Film.x)+.5;
                float3 back = float3(.043,.051,.078);
                #ifndef UNITY_COLORSPACE_GAMMA
                back = GammaToLinearSpace(back);
                #endif
                if (any(frame<0) || any(frame>1) || any(uv<0) || any(uv>1)) return back;
                float3 film = lerp(back, tex2D(_FilmStart,uv).rgb,_Film.y);
                film = lerp(film,tex2D(_FilmEnd,uv).rgb,_Film.z);
                if (all(frame>=0) && all(frame<=1)) film=lerp(film,_Dim.rgb,_Dim.a);
                return film;
            }

            half4 sampleEdge(v2f_img i) : SV_Target
            {
                // Four subpixels integrate the sparse gold flecks before reducing the strip.
                float2 r=float2(.25/384,.25/64);
                float3 c = samplePicture(i.uv-r)+samplePicture(i.uv+r)
                         + samplePicture(i.uv+float2(r.x,-r.y))+samplePicture(i.uv+float2(-r.x,r.y));
                return half4(c*.25,1);
            }
            ENDCG
        }
    }
}
