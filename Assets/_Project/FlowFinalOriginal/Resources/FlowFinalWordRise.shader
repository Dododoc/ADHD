Shader "Hidden/FlowFinal/WordRise"
{
    SubShader
    {
        Pass
        {
            Cull Off ZTest Always ZWrite Off Blend SrcAlpha One
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            struct Grain { float3 origin; float radius; float3 scatter; float value; };
            StructuredBuffer<Grain> _Grains;
            int _Count;
            float4 _Ends, _Pulse, _GlyphAxes;
            struct Varyings { float4 clip : SV_POSITION; float2 disk : TEXCOORD0; float4 color : COLOR; };

            float Hash(uint n)
            {
                n ^= n>>16; n *= 0x7feb352du; n ^= n>>15; n *= 0x846ca68bu; n ^= n>>16;
                return (n & 65535u)/65535.0;
            }
            Varyings Vert(uint vertex:SV_VertexID,uint index:SV_InstanceID)
            {
                uint id=index*(uint)_Count/min((uint)_Count,960u);
                Grain g=_Grains[id];
                float h=Hash(id+7u), k=Hash(id+197u), phase=_Pulse.y;
                float age=_Pulse.x;
                float t=saturate((age-.24*h)/(.64+.12*k));
                float travel=t*t*(3-2*t);
                float2 start=_Ends.xy, end=_Ends.zw;
                float2 path=end-start;
                float2 side=normalize(float2(path.y,-path.x)+.00001);
                float bell=sin(3.14159265*travel);
                float lane=(float)(index%3u)-1;
                // Leave nearly vertically, bow towards the sky, then settle
                // into the word. No text or dot cursor on the video itself.
                float2 p=lerp(start,end,float2(smoothstep(.10,.94,travel),travel));
                // Loose warm grains leave the object in three braided streams,
                // then fan out onto the actual lettering in the upper camera.
                float curl=sin(phase+travel*5.4+lane*.76);
                p+=side*bell*(curl*.025+.009*lane+.016*(k-.5));
                p+=g.scatter.xy*(.006+bell*.008)*(1-smoothstep(.64,1,travel));
                float fan=smoothstep(.66,.99,travel);
                p+=(g.origin.x*_GlyphAxes.xy+g.origin.y*_GlyphAxes.zw)*fan;
                float2 corner=float2(vertex==1 || vertex==2 || vertex==4 ? 1 : -1,
                                     vertex==2 || vertex==4 || vertex==5 ? 1 : -1);
                float size=max(.85,_Pulse.w*(.00050+.00057*k+.00041*bell));
                Varyings o;
                o.clip=float4(p*2-1+corner*size*2/_ScreenParams.xy,0,1);
                o.disk=corner;
                float alpha=smoothstep(0,.095,t)*(1-smoothstep(.84,1,t))*.72*g.value*_Pulse.z;
                o.color=float4(lerp(float3(.95,.56,.31),float3(1,.93,.82),.42*h+.58*travel),alpha);
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                return half4(i.color.rgb,i.color.a*(1-smoothstep(.08,1,dot(i.disk,i.disk))));
            }
            ENDHLSL
        }
    }
}
