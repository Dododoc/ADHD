Shader "UI/Projection Neighbour Colour"
{
    Properties
    {
        [PerRendererData] _MainTex ("Picture", 2D) = "white" {}
        _Palette ("Edge colours", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            sampler2D _MainTex, _Palette;
            float4 _Panel, _Grade, _ClipRect;
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 canvas:TEXCOORD1; half4 tint:COLOR; };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy;
                o.canvas=v.vertex.xy; o.tint=v.color;
                return o;
            }
            float3 displayRGB(float3 rgb)
            {
                #ifndef UNITY_COLORSPACE_GAMMA
                return LinearToGammaSpace(rgb);
                #else
                return rgb;
                #endif
            }
            half4 frag(Varyings i):SV_Target
            {
                // Image detail always comes from this pixel of its original, full-resolution plate.
                half4 source=tex2D(_MainTex,i.uv)*i.tint;
                #ifdef UNITY_UI_CLIP_RECT
                source.a*=UnityGet2DClipping(i.canvas,_ClipRect);
                #endif
                float2 panel=i.uv*_Panel.xy+_Panel.zw;
                float reach=max(.001,_Grade.y);
                if (abs(panel.y)>=reach || _Grade.x<=0) return source;
                float3 art=displayRGB(tex2Dlod(_Palette,float4(panel.x,.70,0,3.5)).rgb);
                float3 film=displayRGB(tex2Dlod(_Palette,float4(panel.x,.30,0,3.5)).rgb);
                float3 own=lerp(film,art,_Grade.z);
                float3 common=lerp(art,film,.31);
                float3 luma=float3(.2126,.7152,.0722);
                float ownY=dot(own,luma), commonY=dot(common,luma);
                float3 pixel=displayRGB(source.rgb);
                float y=dot(pixel,luma);
                float falloff=1-smoothstep(0,reach,abs(panel.y));
                float amount=falloff*falloff*_Grade.x;
                float gain=clamp(pow((commonY+.04)/(ownY+.04),.76),.43,1.24);
                // Relative exposure keeps black spaces open. Tint follows the local palette,
                // with less influence on the brightest grain and lettering highlights.
                float3 chroma=(common-commonY)-(own-ownY);
                float influence=saturate(3*y)*(1-.64*smoothstep(.63,1,y));
                // Anchor the two exposure curves at a common shadow tone, while preserving
                // the original difference between neighbouring source pixels.
                float pedestal=clamp(commonY-ownY*gain,-.07,.085);
                float3 shadowTint=clamp(common/(commonY+.001),.70,1.35);
                float3 graded=saturate(pixel*gain+pedestal*shadowTint*(1-.65*smoothstep(.25,.85,y))
                                       +chroma*1.28*influence);
                float3 result=lerp(pixel,graded,amount);
                #ifndef UNITY_COLORSPACE_GAMMA
                result=GammaToLinearSpace(result);
                #endif
                return half4(result,source.a);
            }
            ENDCG
        }
    }
}
