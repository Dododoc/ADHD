Shader "Hidden/UpperProjection/MemoryGrains"
{
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Pass
        {
            Cull Off ZTest LEqual ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            struct Grain { float3 origin; float radius; float3 destination; float value; };
            StructuredBuffer<Grain> _Grains;
            float4x4 _Frame, _Landing, _MemoryView, _MemoryProjection;
            float4 _Playback, _Lens;

            struct Dot { float4 position:SV_POSITION; float2 disk:TEXCOORD0; float2 ink:TEXCOORD1; };
            float Hash(uint n)
            {
                n ^= n >> 16; n *= 0x7feb352du; n ^= n >> 15; n *= 0x846ca68bu; n ^= n >> 16;
                return (n & 65535u)/65535.0;
            }
            Dot Vert(uint vertex:SV_VertexID, uint id:SV_InstanceID)
            {
                Grain g = _Grains[id];
                float3 seed=float3(Hash(id),Hash(id+317),Hash(id+1381));
                float t=_Playback.x;
                float3 p=g.origin;
                if (_Lens.y>.5)
                {
                    // A slow pressure wave travels along each suspended membrane.
                    float phase=p.x*.48+p.z*.24-t*.61;
                    p.y+=.11*sin(phase)+.055*cos(phase*1.76+p.y);
                    p.x+=.065*cos(p.z*.31-t*.34+p.y);
                }
                float dissolve=smoothstep(seed.y*.36,.73+seed.y*.27,_Playback.z);
                p+=dissolve*float3(2.2+2.1*seed.z,1.3*(seed.y-.43)+.8*sin(3*seed.x+t*.37),1.5*(seed.x-.5));
                float3 world=mul(_Frame,float4(p,1)).xyz;
                float merge=smoothstep(.29*seed.z,.75+.25*seed.y,_Playback.w);
                float3 target=mul(_Landing,float4(g.destination,1)).xyz;
                float3 arc=float3(.67*sin(seed.x*5+p.y),1.65*sin(seed.z*4+p.x*.22),1.3*seed.x);
                world=lerp(world,target,merge)+4*merge*(1-merge)*arc;
                float3 view=mul(_MemoryView,float4(world,1)).xyz;
                float depth=-view.z;
                float pixelsPerMetre=.5*_Lens.x*abs(_MemoryProjection._m11)/max(.4,depth);
                float radius=g.radius*pixelsPerMetre;
                float pixelRadius=clamp(radius,.69,_Lens.y>.5 ? 3.4 : 4.3);
                float2 corner=float2(vertex==1 || vertex==2 || vertex==4 ? 1 : -1,
                                     vertex==2 || vertex==4 || vertex==5 ? 1 : -1);
                view.xy+=corner*(pixelRadius/max(.01,pixelsPerMetre));
                float haze=exp(-max(0,depth-7)*.017);
                float tone=g.value*(.94+.06*sin(t*.64+seed.x*24))*haze;
                float alpha=_Playback.y*smoothstep(.6,2.5,depth)*(1-smoothstep(63,82,depth));
                alpha*=saturate(radius/.65+.18)*(1-.78*dissolve);
                Dot o;
                o.position=mul(_MemoryProjection,float4(view,1));
                o.disk=corner;
                o.ink=float2(tone,alpha);
                return o;
            }
            float4 Frag(Dot i):SV_Target
            {
                float r2=dot(i.disk,i.disk);
                float alpha=(1-smoothstep(.16,1,r2))*i.ink.y;
                clip(alpha-.035);
                float v=i.ink.x;
                #ifndef UNITY_COLORSPACE_GAMMA
                v=GammaToLinearSpaceExact(v);
                #endif
                return float4(v,v,v,alpha);
            }
            ENDHLSL
        }
    }
}
