Shader "Hidden/UpperProjection/PassageAir"
{
    SubShader {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        CGINCLUDE
        #include "UnityCG.cginc"
        float _Evening,_Place,_Reading;
        float4 _Look,_Plate;
        #include "WeatherVolume.cginc"
        struct SkyRay {float4 pos:SV_POSITION;float3 ray:TEXCOORD0;};
        half4 atmosphere(SkyRay i):SV_Target{
            float3 ray=normalize(mul((float3x3)_ToHabitat,i.ray));
            float horizon=exp(-5.1*abs(ray.y-.02));
            float3 tone=float3(.014,.019,.034)+horizon*float3(.027,.034,.044);
            if(_Place==2)tone=cloudFlight(ray,i.pos.xy);
            else if(_Place==3)tone=aquaticSky(ray,false);
            else if(_Place==17)tone=aquaticSky(ray,true);
            else if(_Place==4)tone=deepSky(ray);
            else if(_Place==0)tone=float3(.039,.083,.091)+horizon*float3(.10,.16,.12);
            else if(_Place==6)tone=float3(.060,.047,.093)+horizon*float3(.05,.072,.085);
            else if(_Place==10)tone=float3(.020,.027,.047)+horizon*float3(.032,.045,.053);
            else if(_Place==7||_Place==9)tone+=horizon*float3(.094,.074,.061);
            else if(_Place==1||_Place==5||_Place==11)tone+=horizon*float3(.043,.062,.061);
            else tone+=horizon*float3(.052,.039,.065);
            tone*=lerp(float3(1,1,1),float3(.76,.71,.86),_Evening);
            tone*=1-.40*_Reading;
            float fade=smoothstep(0,.52,_Flight.w)*(1-smoothstep(.1,7,_Plate.z));
            #ifndef UNITY_COLORSPACE_GAMMA
                tone=GammaToLinearSpace(tone);
            #endif
            return half4(tone,fade);
        }
        ENDCG
        Pass {
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex skyVertex
            #pragma fragment atmosphere
            SkyRay skyVertex(float4 vertex:POSITION){SkyRay o;o.pos=UnityObjectToClipPos(vertex);o.ray=vertex.xyz;return o;}
            ENDCG
        }
        Pass {
            ZTest Always Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex plateVertex
            #pragma fragment plateAir
            half4 plateAir(SkyRay i):SV_Target{clip(_Plate.w-.5);return atmosphere(i);}
            SkyRay plateVertex(uint id:SV_VertexID){
                SkyRay o;float2 q=float2((id<<1)&2,id&2)*2-1;
                o.pos=_Plate.w>.5?float4(q,0,1):float4(0,0,0,1);
                #if UNITY_UV_STARTS_AT_TOP
                    q.y=-q.y;
                #endif
                o.ray=float3(q*float2(_Plate.x,1)/1.84,1);return o;
            }
            ENDCG
        }
    }
}
