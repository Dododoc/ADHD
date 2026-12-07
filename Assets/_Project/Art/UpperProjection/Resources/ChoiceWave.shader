Shader "Hidden/UpperProjection/ChoiceWave"
{
    Properties
    {
        _MainTex ("Canvas", 2D) = "white" {}
        _Fibres ("Crest motion", 2D) = "black" {}
        [HideInInspector] _DstBlend ("Destination blend", Float) = 10
    }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha [_DstBlend]
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Fragment
            #include "UnityCG.cginc"
            sampler2D _Fibres;
            float4 _Fibres_TexelSize;
            float2 _ViewSize;
            float _Seconds, _Read, _Exit;

            float3 Frame(float index, float2 uv)
            {
                float2 cell = float2(fmod(index,8),7-floor(index/8));
                float2 inset = 4*_Fibres_TexelSize.xy;
                return tex2D(_Fibres,(cell+lerp(inset,1-inset,saturate(uv)))/8).rgb;
            }

            float3 Seeds(float2 cell)
            {
                float3 h=frac(float3(cell.xyx)*float3(.1031,.1030,.0973));
                h+=dot(h,h.yxz+33.33);
                return frac((h.xxy+h.yzz)*h.zyx);
            }

            // One independently placed point per occupied cell. The footprint is
            // integrated over a pixel so subpixel grains travel without blinking.
            float Grains(float2 cells, float fill, float radius)
            {
                float3 h=Seeds(floor(cells));
                float2 center=.20+.60*h.xy;
                float dist=length(frac(cells)-center);
                float aa=clamp(.47*max(length(ddx(cells)),length(ddy(cells))),.04,.25);
                float disk=1-smoothstep(radius-aa,radius+aa,dist);
                return disk*smoothstep(h.z-.055,h.z+.055,fill)*(.68+.32*h.x);
            }

            // Bottom-centre emission in the upper camera. The lane broadens and
            // bends towards the right as the grains enter the crest.
            half4 RisingGrains(float2 uv,float t)
            {
                float y=uv.y;
                float front=.18*smoothstep(1.48,3.76,t)+.50*smoothstep(3.56,6.28,t)
                    +.11*smoothstep(5.95,7.7,t);
                float born=smoothstep(1.45,2.28,t);
                float base=.47;
                float bend=.137*smoothstep(.07,.62,y)
                    +y*.037*sin(8*y-.85*t)+y*.020*sin(15*y+.8*t);
                float width=.108+.25*smoothstep(.02,.64,y);
                float lane=(uv.x-base-bend)/width;
                float plume=exp(-1.85*lane*lane);
                float strands=.44+.56*pow(.5+.5*cos(11.3*lane+4.2*y+.6*sin(7*y-t)),2);
                float frontVariation=.035*plume*sin(uv.x*34.0+4.0*y);
                float reach=1-smoothstep(front-.035,front+.040,y-frontVariation);
                float release=1-.90*smoothstep(5.0,10.6,t);
                float lift=born*reach*plume*release*(1-smoothstep(.52,.84,y));
                float2 p=float2((uv.x-bend)*_ViewSize.x/_ViewSize.y,y);
                float travel=max(0,t-1.40);
                float scale=min(387,_ViewSize.y/2.55);
                float fill=plume*(.19+.64*strands);
                float2 slow=(p-float2(.004,.137)*travel)*scale;
                float dust=Grains(slow,fill,.21);
                float2 fast=(p+float2(.010*sin(9*y-t),0)-float2(-.008,.214)*travel)*scale*.83+47;
                float sparks=Grains(fast,fill*.50,.235);
                // Discrete wakes a few pixels below just the faster, bright grains.
                float wake=Grains(fast+float2(0,.95),fill*.19,.15)*.21;
                float alpha=saturate((dust*.83+sparks*1.16+wake)*lift);
                float3 ember=lerp(float3(.62,.65,.73),float3(1,.53,.20),strands);
                return half4(lerp(ember,float3(1,.90,.75),saturate(sparks*1.42)),alpha);
            }

            half4 Over(float3 ground,float coverage,half4 grains)
            {
                float a=grains.a+(1-grains.a)*coverage;
                return half4((grains.rgb*grains.a+ground*coverage*(1-grains.a))/max(.0001,a),a);
            }

            half4 Fragment(v2f_img src) : SV_Target
            {
                float2 uv=src.uv;
                float t=_Seconds;
                half4 rising=RisingGrains(uv,min(t,18));
                rising.a*=1-_Exit;
                // The habitat has faded to pure black before the lift develops.
                float bed=smoothstep(0,1.62,t);
                float tail=1-exp(-max(0,t-10)*.11);
                float2 st=uv+tail*float2(.029+.006*sin(t*.21),.011*sin(uv.x*8+t*.30));
                float frame=min(63,t*(63.0/11.375));
                float3 guide=lerp(Frame(floor(frame),st),Frame(min(63,floor(frame)+1),st),frac(frame));
                float shape=saturate(guide.r*1.34+guide.b*.22);
                float life=lerp(1,.12,smoothstep(0,.95,_Read));
                // The two currents run at different speeds and bend in opposing arcs.
                float motion=min(t,22)+fmod(max(0,t-22),2048);
                float2 curl=float2(.019*sin(st.y*17+st.x*8+motion*.40),.012*sin(st.x*18-motion*.47));
                float2 count=_ViewSize/max(2.65,_ViewSize.y/360);
                float2 flow=st+curl+float2(.009*motion,.003*sin(motion*.5));
                float fill=saturate(.08+pow(shape,.76)*.89);
                float grains=Grains(flow*count,fill,.205+.080*shape);
                float2 fine=(st.yx+curl.yx*.52+float2(.002,.013)*motion)*count.yx*1.16;
                float silver=Grains(fine+83.7,fill*.68,.17+.063*shape);
                float edge=1-smoothstep(.85,.997,abs(2*st.x-1));
                float strength=life*edge*smoothstep(.01,.085,shape);
                float3 orange=float3(1,.48,.13), blue=float3(.33,.56,.93);
                float3 pigment=lerp(blue,orange,saturate(guide.g*1.12));
                float3 tips=lerp(float3(.68,.79,.96),float3(1,.88,.73),guide.g);
                float core=smoothstep(.18,.91,guide.r);
                float ridge=smoothstep(.024,.42,guide.b);
                float3 light=grains*pigment*(.32+core*1.50+ridge*.90)
                           +silver*tips*(.26+core*.88+ridge*1.14);
                // Fine intermittent white caps trace the original moving ridges.
                float2 thread=flow*count*float2(.86,1.15)+float2(43.2,19.6);
                float cap=Grains(thread,ridge*.85,.21+.055*ridge);
                light+=cap*lerp(float3(.73,.85,1),float3(1,.94,.81),guide.g)*1.48;
                // Leave dark space between points, even on the brightest crest.
                float3 rgb=strength*(light*(.78+.47*shape)+.037*shape*pigment);
                return Over(lerp(saturate(rgb),float3(0,0,0),_Exit),
                    max(bed,strength*saturate(grains+silver)),rising);
            }
            ENDCG
        }
    }
}
