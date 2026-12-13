Shader "Hidden/FlowFinal/DustLight"
{
    Properties { _MainTex("Dust",2D)="black"{} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        // The original plate supplies the distant haze and quiet core behind the moving dust.
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Fragment
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _Dust;
            float _Unfold;
            half4 Fragment(v2f_img i) : SV_Target
            {
                float k = _Dust.z * _MainTex_TexelSize.w / _MainTex_TexelSize.z;
                // Height-fit the original plate. Do not zoom in and crop its upper and lower folds.
                float2 p = (i.uv-.5)*float2(k,1);
                half3 col = tex2D(_MainTex,saturate(p+.5)).rgb
                    *(1-smoothstep(.465,.5,abs(p.x)))*(1-smoothstep(.46,.50,abs(p.y)));
                float2 d = (p-float2(.003,-.009))*float2(1.775,1);
                float u = length(d);
                float a = atan2(d.y+.00001,d.x);
                float veil = .5+.5*cos(2*a + 4.8*log(1+6*u) - .42*_Dust.x);
                float core = .53+.025*sin(.54*_Dust.x);
                float light = lerp(core,.105+.15*veil*veil,smoothstep(.025,.34,u));
                // Glow travels in along the folds; the luminous centre is last.
                float late=1-smoothstep(.025,.46,u);
                float arrival=.02+.17*late+.054*veil;
                float seen=smoothstep(arrival,.72+.26*late,_Unfold);
                return half4(col * light * _Dust.y * seen*seen,1);
            }
            ENDHLSL
        }
        // Flow along the silk folds, with perspective, breathing room and different depths.
        Pass
        {
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            float4 _Dust;
            float _Unfold;
            struct Dust { float4 pos : SV_POSITION; float2 corner : TEXCOORD0; float3 ink : TEXCOORD1; };

            // Integer seeds stay stable across frames and avoid stripes on long strands.
            float rand01(uint x)
            {
                x ^= x>>16; x *= 0x7feb352du; x ^= x>>15; x *= 0x846ca68bu; x ^= x>>16;
                return (x & 0xffffffu)*(1.0/16777216);
            }
            float2 curve(float2 a,float2 b,float2 c,float2 d,float u)
            {
                float h=1-u;
                return h*h*h*a + 3*u*h*(h*b+u*c) + u*u*u*d;
            }
            // Two continuous cubic spans for each ridge, in full plate coordinates.
            float2 fold(uint lane,float u)
            {
                float t=2*u;
                if(lane==0u) return t<1 ?
                    curve(float2(.117,1.15),float2(.018,.727),float2(.103,.505),float2(.245,.491),t) :
                    curve(float2(.245,.491),float2(.387,.477),float2(.441,.31),float2(.525,.475),t-1);
                if(lane==1u) return t<1 ?
                    curve(float2(.984,1.13),float2(.758,1.01),float2(.681,.877),float2(.57,.802),t) :
                    curve(float2(.57,.802),float2(.459,.727),float2(.348,.498),float2(.502,.473),t-1);
                if(lane==2u) return t<1 ?
                    curve(float2(-.08,.29),float2(.121,.454),float2(.195,.118),float2(.39,.165),t) :
                    curve(float2(.39,.165),float2(.585,.212),float2(.835,.25),float2(1.09,.605),t-1);
                if(lane==3u) return t<1 ?
                    curve(float2(.02,.008),float2(.261,.201),float2(.352,.069),float2(.52,.213),t) :
                    curve(float2(.52,.213),float2(.688,.357),float2(.687,.615),float2(.50,.495),t-1);
                return t<1 ?
                    curve(float2(1.08,.51),float2(.80,.78),float2(.746,.608),float2(.65,.63),t) :
                    curve(float2(.65,.63),float2(.554,.652),float2(.43,.546),float2(.493,.488),t-1);
            }

            Dust Vert(uint v : SV_VertexID)
            {
                uint id=v/6; v%=6;
                uint lane=id%5u;
                float2 corner=float2(v==1||v==2||v==4 ? 1 : -1, v==2||v==4||v==5 ? 1 : -1);
                float x=rand01(id*5u+1u), y=rand01(id*5u+2u), z=rand01(id*5u+3u);
                float glint=rand01(id*5u+4u);
                float time=_Dust.x, phase=lane*2.37;
                float nearLayer=pow(z,7);
                float speed=lerp(.025,.047,y)+.009*nearLayer;
                float u=frac(rand01(id*5u)+time*speed);
                float fade=smoothstep(0,.13,u)*smoothstep(0,.14,1-u);
                float2 anchor=float2(.503,.491);
                float2 aspect=float2(_Dust.z/_Dust.w,1);
                float2 ridge=(fold(lane,u)-anchor)*aspect;
                float radius=length(ridge);
                float2 along=normalize((fold(lane,u+.001)-fold(lane,u-.001))*aspect+float2(.000001,0));
                float2 side=float2(-along.y,along.x);

                // Thin near the light, broad and gently folding toward the perimeter.
                float envelope=smoothstep(.02,.44,radius);
                float width=(.006+.085*envelope)*(lane==2u ? 1.20 : 1);
                float roll=phase+8*u-.37*time+.47*sin(5*u+.31*time);
                float thread=2*x-1;
                float span=width*(thread*thread*thread + .065*(y-.5));
                float billow=.022*sin(phase+7.2*u-.49*time)+.012*sin(11*u+phase+.28*time);
                float depth=1.08+.18*cos(5*u+phase-.27*time);
                float3 pos=float3(ridge*depth,depth);
                pos.xy+=side*(billow*(.18+.82*envelope)+span*cos(roll));
                pos.z+=span*sin(roll)*1.12;
                pos.z-=nearLayer*(.11+.24*envelope);
                float twist=.28*sin(phase-.52*time+u*5)*(1-smoothstep(.02,.26,radius));
                float sn,cs; sincos(twist,sn,cs);
                pos.xy=float2(cs*pos.x-sn*pos.y,sn*pos.x+cs*pos.y);
                float2 xy=anchor+pos.xy/(pos.z*aspect);
                float size=(.00092+.00046*y+.00130*nearLayer)/pos.z;
                float2 pixel=corner*size*float2(1/_Dust.z,1);
                // Carry the free ends of the live strands out over the new margins.
                float2 page=(xy-.5)/float2(_Dust.w,1)+pixel;
                page.x+=sign(page.x)*max(0,1-1/_Dust.w)*.45*smoothstep(.29,.57,abs(xy.x-.5));
                fade*=1-smoothstep(.45,.50,abs(page.y));

                float tide=.5+.5*cos(phase+15*u-.83*time);
                float glow=(.018+.103*glint*glint+.25*pow(glint,24))*(.52+.68*tide);
                glow*=lerp(1,.25,nearLayer)*lerp(.30,1,smoothstep(.025,.29,radius));
                glow*=lane>=3u ? .55 : 1;
                float delay=.08*(1-envelope)+.14*x+.074*sin(phase+4*u)+.078;
                float seen=smoothstep(delay,delay+.64,_Unfold);
                glow*=seen*seen;
                Dust o;
                o.pos=float4(page*2,0,1);
                #if UNITY_UV_STARTS_AT_TOP
                    o.pos.y=-o.pos.y;
                #endif
                o.corner=corner;
                o.ink=lerp(float3(1,.315,.145),float3(1,.63,.38),glint)*(_Dust.y*fade*glow);
                return o;
            }
            half4 Frag(Dust i) : SV_Target
            {
                float r=saturate(1-dot(i.corner,i.corner));
                return half4(i.ink*r*r,1);
            }
            ENDHLSL
        }
        // Full-height wall ground. A common coordinate system through y=1080
        // keeps the side fields continuous. There are no glyphs or sprites here.
        Pass
        {
            Blend One OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment WallGround
            #include "UnityCG.cginc"
            float4 _Wall;
            float4 WallGround(v2f_img input) : SV_Target
            {
                float2 uv=input.pos.xy/_Wall.xy;
                #if !UNITY_UV_STARTS_AT_TOP
                    uv.y=1-uv.y;
                #endif
                // One continuous ground. Feather only *inside* the movie, keeping its
                // UVs and the two clear wings independent of the picture content.
                float inset=(.5-_Wall.z-abs(uv.x-.5))*_Wall.x;
                if (inset>_Wall.y*.09) discard;
                float2 p=(uv-.5)*float2(_Wall.x/_Wall.y,1);
                float extent=.061+.008*sin(15*p.y+4*p.x)+.003*cos(36*p.y-12*p.x);
                float film=smoothstep(0,extent,inset/_Wall.y);
                float top=smoothstep(.38,.5,uv.y);
                float turn=abs(p.x+.027*sin(8*p.y+1.4)+.018*cos(13*p.y))-.445;
                float cloud=exp2(-85*turn*turn)*(.65+.20*cos(23*turn-7*p.y)+.15*sin(53*turn+5*p.y));
                float wash=cloud*(1-smoothstep(.27,.53,abs(p.y)))*smoothstep(.36,.46,abs(p.x));
                float3 ink=wash*float3(.047,.032,.025);
                // Fade the upper corners into the same quiet ground above the wings.
                float cover=uv.y>=.5 ? 1-film : top*(1-smoothstep(-.07,.05,inset/_Wall.y));
                return float4(ink,cover);
            }
            ENDHLSL
        }
        // The closing current lies over the black sky and the last flying motes.
        Pass
        {
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment ClosingField
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 ClosingField(v2f_img i) : SV_Target
            {
                return half4(tex2D(_MainTex,i.uv).rgb,1);
            }
            ENDHLSL
        }
    }
}
