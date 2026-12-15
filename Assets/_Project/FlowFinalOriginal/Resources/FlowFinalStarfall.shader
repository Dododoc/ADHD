Shader "Hidden/FlowFinal/Starfall"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Blend One One
        BlendOp Max
        HLSLINCLUDE
        #include "UnityCG.cginc"

        sampler2D _Spiral;
        float4 _Frame; // width, one field height, descent and afterglow in seconds
        float _ToDrop, _Impact;
        struct Sheet { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
        struct Spark { float4 pos:SV_POSITION; float2 disc:TEXCOORD0; float4 col:COLOR0; };

        float4 clipPoint(float2 xy)
        {
            #if UNITY_UV_STARTS_AT_TOP
                xy.y=-xy.y;
            #endif
            return float4(xy,0,1);
        }
        Sheet full(uint v:SV_VertexID)
        {
            Sheet o;
            o.uv=float2((v<<1)&2,v&2);
            o.pos=clipPoint(2*o.uv-1);
            return o;
        }
        float3 tint(float3 c)
        {
            #ifndef UNITY_COLORSPACE_GAMMA
                return GammaToLinearSpace(saturate(c));
            #else
                return saturate(c);
            #endif
        }
        float3 grain(uint i)
        {
            uint3 v=i*uint3(545129,781501,986197)+uint3(7187,3123,11173);
            v=(v^(v>>16))*0x7feb352du;
            v=(v^(v>>15))*0x846ca68bu;
            return (v^(v>>16))*2.32830643654e-10;
        }
        float2 turn(float2 p,float a)
        {
            float s,c;
            sincos(a,s,c);
            return float2(c*p.x-s*p.y,s*p.x+c*p.y);
        }
        // The original 1448 x 1086 artwork has its light at (724,490).
        // Ease the outside folds into the wide field, keeping the core round.
        float2 skyUV(float2 p)
        {
            float r=length(p);
            float spin=.042*(12.5-_ToDrop)+.080*sin(4.8*r-.64*_ToDrop)
                +1.32*(1-smoothstep(.12,2.46,_ToDrop))/(.86+.78*r);
            float2 q=turn(p,spin/(1+.85*r));
            q*=float2(.395,.758)/(1+.07*r);
            return float2(.5,.549)+q;
        }
        // Match the bronze reliefs and the current that follows the cut.
        // Preserve the plate's tonal detail and give its two ribbons distinct hues.
        static const float3 Copper = float3(1,.63,.46);
        static const float3 Gold = float3(1,.837,.686);
        static const float3 Ivory = float3(1,.94,.84);

        float3 mist(float2 uv)
        {
            float2 edge=min(uv,1-uv);
            float frame=smoothstep(0,.068,min(edge.x,edge.y));
            float3 col=tex2Dlod(_Spiral,float4(saturate(uv),0,0)).rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
                col=LinearToGammaSpace(col);
            #endif
            float value=dot(col,float3(.2126,.7152,.0722));
            float3 hue=lerp(Copper,Gold,saturate(.34+2.6*(col.g-col.r)));
            hue=lerp(hue,Ivory,smoothstep(.52,.96,value));
            return hue*(value*frame/max(.01,dot(hue,float3(.2126,.7152,.0722))));
        }
        float reach()
        {
            return .01+.99*smoothstep(.04,2.68,_ToDrop);
        }
        float radiance(float2 p)
        {
            float r=length(p);
            float2 ray=abs(turn(p,.22));
            float crossLight=exp(-ray.x*550-ray.y*24)+exp(-ray.y*670-ray.x*16);
            return .16*exp(-r*9)+.67*exp(-r*50)+1.62*exp(-r*194)+.44*crossLight;
        }
        float4 sky(Sheet i):SV_Target
        {
            float2 p=(i.uv-.5)*float2(_Frame.x/_Frame.y,1);
            float converge=1-smoothstep(.08,2.62,_ToDrop);
            float2 plane=p/reach();
            float3 bg=mist(skyUV(plane));
            float power=(.53+.27*converge)*smoothstep(.07,.53,_ToDrop)*(1-smoothstep(10.48,12.50,_ToDrop));
            float core=radiance(p)*(1-smoothstep(.14,1.24,_ToDrop));
            return float4(tint(bg*power+core*Ivory),1);
        }

        Spark particle(uint v,float2 p,float2 halfSize,float2 dir,float4 col,float height)
        {
            Spark o;
            o.disc=float2(v==1u||v==2u||v==4u?1:-1,v==2u||v==4u||v==5u?1:-1);
            float2 xy=o.disc*halfSize;
            float2 offset=xy.x*dir+xy.y*float2(-dir.y,dir.x);
            o.pos=clipPoint((p+offset/_Frame.y)*float2(2*_Frame.y/_Frame.x,2/height));
            o.col=col;
            return o;
        }
        float4 spark(Spark i):SV_Target
        {
            float w=1-smoothstep(.06,1,dot(i.disc,i.disc));
            return float4(i.col.rgb*w,i.col.a*w);
        }
        // Billboards occupy different depths along the stream. They orbit and
        // recede independently while the silhouettes continue toward the viewer.
        Spark wake(uint v:SV_VertexID,uint id:SV_InstanceID)
        {
            float3 a=grain(id), b=grain(id+75973u);
            float collapse=1-smoothstep(.08,2.68,_ToDrop);
            float r=.02+1.52*a.x*a.x;
            float angle=(id%5u)*1.25664+2.22*log(.18+r)+.46*(a.y-.5)
                -.18*_ToDrop/(.62+r)+collapse*(2.35+.73*b.y);
            float3 volumePos=float3(turn(float2(r,0),angle),.94+.78*a.z+.22*sin(angle+b.x*6.28)+.55*collapse);
            volumePos.y*=.62;
            float2 p=volumePos.xy/volumePos.z;
            float3 slope=mist(skyUV(p));
            float size=(.55+1.34*b.z*b.z)*rsqrt(volumePos.z);
            float fly=smoothstep(.06,.69,_ToDrop)*(1-smoothstep(10.88,12.49,_ToDrop));
            float shimmer=.72+.28*sin(6.28*b.y-_ToDrop*2.4);
            float3 dust=lerp(Gold*.83,Copper*.79,b.x);
            float3 c=(.29*dust+.6*slope)*shimmer*fly*(.52+.72*b.y)*(.7+1.1*collapse);
            float2 tangent=float2(-sin(angle),cos(angle));
            float scale=lerp(reach(),sqrt(reach()),b.z*.68);
            return particle(v,p*scale,size*float2(1+2.7*collapse,1),tangent,float4(tint(c),1),1);
        }
        // Coordinates for the joined canvas are in upper-screen heights,
        // with y=0 on the seam. Contact and the branch change share one clock.
        float2 starAt(float u)
        {
            return float2(.047*sin(3.14159265*u)*u,.5*(1-u*u));
        }
        float4 meteor(Sheet i):SV_Target
        {
            float2 p=(i.uv-.5)*float2(_Frame.x/_Frame.y,2);
            float u=saturate(1+_Impact/_Frame.z);
            float2 head=starAt(u);
            float light=radiance(p-head)*(1-smoothstep(.015,.38,_Impact));
            float past=sqrt(saturate(1-2*p.y));
            float2 trace=starAt(past);
            float lag=u-past+max(_Impact,0)/_Frame.z;
            float width=.002+.006*saturate(3*lag);
            float wakeLight=exp(-abs(p.x-trace.x)/width-10*max(lag,0))
                *smoothstep(.002,.022,lag)*smoothstep(.015,.4,u)*smoothstep(-.003,.004,p.y)
                *(1-smoothstep(.45,.5,p.y));
            float flash=smoothstep(-.018,.034,_Impact)*(1-smoothstep(.04,.49,_Impact));
            float splash=flash*(1.74*exp(-length(p*float2(1,1.58))*8.4)+
                .55*exp(-abs(p.y)*70-abs(p.x)*3.2));
            float3 c=light*Ivory+wakeLight*Gold*.91+splash*Gold*.94;
            float opacity=saturate(3.9*(light+wakeLight+splash));
            return float4(tint(c),opacity);
        }
        Spark fountain(uint v:SV_VertexID,uint id:SV_InstanceID)
        {
            float3 a=grain(id+32521u), b=grain(id+87211u);
            if(id<1536u)
            {
                float t=1+_Impact/_Frame.z;
                if (t<=.04 || _Impact>=.26) return (Spark)0;
                float lag=a.x*a.x*.40;
                float u=saturate(t-lag);
                float2 p=starAt(u);
                p+=turn(float2((.003+.24*lag)*b.z,0),a.y*6.283);
                p.y+=lag*(.12+.27*b.x);
                float l=smoothstep(.04,.29,t)*(1-smoothstep(.01,.34,lag))
                    *(1-smoothstep(.01,.26,_Impact))*smoothstep(.0,.13,u);
                if (l<=.001) return (Spark)0;
                float3 c=lerp(Copper*.83,Ivory,b.y);
                return particle(v,p,float2(1+4*u,1)*(.58+1.13*a.z),float2(0,1),float4(tint(c),l),2);
            }

            float birth=.19*a.z*a.z;
            float t=_Impact-birth;
            if(t<0) return (Spark)0;
            // Narrow sprays mixed with a broad veil of fine, falling flecks.
            float3 fan=grain(413u+id%37u);
            float angle=(id%4u==0u ? (a.x-.5)*2.62 : (fan.x-.5)*2.54+(a.x-.5)*.105);
            float2 dir=turn(float2(0,1),angle);
            float speed=(.40+1.40*sqrt(a.y))*(.74+.52*fan.y);
            float dz=(b.y-.5)*.64;
            float z=1+t*dz;
            float gravity=.74+.56*b.x;
            float2 xy=dir*(speed*t);
            xy.y-=.5*gravity*t*t;
            xy.x+=.068*t*sin(7*t+fan.z*6.28);
            float2 vel=dir*speed-float2(0,gravity*t);
            float2 p=xy/z;
            float alpha=(1-smoothstep(.15,.98,t/(.59+1.25*b.z)))
                *(1-smoothstep(_Frame.w-.44,_Frame.w,_Impact))
                *smoothstep(-.08,.012,p.y);
            if (alpha<=.001) return (Spark)0;
            float3 c=lerp(Gold*.91,Copper*.91,fan.z);
            c=lerp(c,Ivory,.77*b.z*b.z);
            float brightness=(.66+.34*a.y)*(.89+.11*cos(11*t+a.x*6.28));
            float size=(.79+1.54*b.z*b.z)/sqrt(z);
            float streak=1+5*length(vel)*exp(-t*4.3);
            return particle(v,p,size*float2(streak,1),normalize(vel+float2(.0001,0)),
                float4(tint(c*brightness),alpha),2);
        }
        ENDHLSL
        Pass
        {
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex full
            #pragma fragment sky
            ENDHLSL
        }
        Pass
        {
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex wake
            #pragma fragment spark
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex full
            #pragma fragment meteor
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex fountain
            #pragma fragment spark
            ENDHLSL
        }
    }
    Fallback Off
}
