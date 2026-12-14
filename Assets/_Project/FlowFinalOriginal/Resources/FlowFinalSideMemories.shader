Shader "Hidden/FlowFinal/SideMemories"
{
    SubShader
    {
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            Blend One One
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Grain
            #pragma fragment Light
            #include "UnityCG.cginc"
            StructuredBuffer<float4> _Points;
            float4 _Words[14];       // centres and half extents in the moving page
            float4 _Box;             // centre and size of the miniature stage
            float4 _Life;            // time, openness, cloud index, points per cloud
            struct Varying { float4 vertex:SV_POSITION; float2 corner:TEXCOORD0; float power:TEXCOORD1; };

            Varying Grain(uint vertex:SV_VertexID)
            {
                uint id=vertex/6;
                uint tri=vertex%6;
                float2 corner=float2(tri==1||tri==2||tri==4 ? 1:-1,tri==2||tri==4||tri==5 ? 1:-1);
                float4 samplePoint=_Points[(uint)(_Life.z*_Life.w)+id];
                float3 p=samplePoint.xyz;
                float time=_Life.x;
                float2 random=frac(float2(.61803399,.75487767)*(id+1));
                float phase=6.28318*random.y;
                float open=smoothstep(.05+.31*random.x,.93,_Life.y);
                // Slight parallax around a curved volume. Most grains stay legible
                // while a few peel away and return along slower individual paths.
                float yaw=.115*sin(time*.74+_Life.z*1.7);
                p.xz=float2(p.x*cos(yaw)+p.z*sin(yaw),p.z*cos(yaw)-p.x*sin(yaw));
                p.xy*=.86/(1-.32*p.z);
                float breath=frac(random.x+time*.13);
                float release=smoothstep(.71,1,breath)*step(.89,random.y);
                float scale=(1-open)*.125+release*.066;
                p.xy+=float2(cos(phase+time*.36),sin(phase+time*.36))*scale;
                p.xy+=.0025*float2(sin(time+phase),cos(time*.83+phase));
                // Give each memory its own quiet rhythm.
                if (_Life.z<.5) p.xy*=1+.016*sin(4.6*time);
                else if (_Life.z<1.5) p.x+=.009*sin(12*p.y+time*1.6);
                else if (_Life.z<2.5) p.y+=.004*sin(3.2*time+p.x*3);
                else if (_Life.z<3.5) p.x+=.006*sin(time*1.6+p.x*6);
                else p.xy+=float2(.019*sin(time*1.5),.009*abs(sin(time*3)));

                float2 at=_Box.xy+p.xy*_Box.z;
                float room=1;
                [unroll] for (int i=0;i<14;i++)
                {
                    float2 delta=abs(at-_Words[i].xy)-_Words[i].zw;
                    room=min(room,max(delta.x,delta.y));
                }
                float border=max(abs(p.x),abs(p.y));
                float visible=smoothstep(.13,.26,room)*(1-smoothstep(.455,.50,border));
                Varying o;
                o.power=(.09+.63*samplePoint.w)*(.68+.32*random.x)*visible*(1-release)*(.32+.68*open);
                o.corner=corner;
                float radius=(1.12+random.y*.72+.29*samplePoint.w)/384;
                o.vertex=float4((p.xy+corner*radius)*2,0,1);
                #if UNITY_UV_STARTS_AT_TOP
                    o.vertex.y=-o.vertex.y;
                #endif
                return o;
            }
            half4 Light(Varying i):SV_Target
            {
                float a=saturate(1-dot(i.corner,i.corner));
                return half4(i.power*a*a,0,0,1);
            }
            ENDHLSL
        }
    }
}
