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
        float4 _Frame; // width, one field height, fall and afterglow in seconds
        float _Fields, _Impact, _Hold, _InRoom;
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
            // The fold contours stay registered to the wall throughout.
            return float2(.5,.549)+p*float2(.395,.758)/(1+.07*r);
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

        // Work in screen heights from the seam. Both targets see the same
        // trajectory. A little lateral sway dies away at both ends.
        float2 starAt(float u)
        {
            float a=3.14159265*saturate(u);
            float drift=sin(a)*(.012+.046*sin(2*a+.35))-.008*sin(4*a)*sin(a);
            // Both the vanishing point and the incoming film are at the
            // middle of the wall. A small arc returns to that same point.
            if (_InRoom>.5) return float2(.48*drift,.046*sin(a)*sin(a));
            return float2(drift,.25*(1+cos(a)));
        }
        float radiance(float2 p)
        {
            float r=length(p);
            float2 ray=abs(turn(p,.32));
            float shine=exp(-ray.x*680-ray.y*43)+exp(-ray.y*780-ray.x*26);
            return .125*exp(-r*13)+.62*exp(-r*59)+1.4*exp(-r*190)+.22*shine;
        }
        float4 sky(Sheet i):SV_Target
        {
            float2 p=float2((i.uv.x-.5)*_Frame.x/_Frame.y,1+(i.uv.y-1)*_Fields);
            float u=saturate(1+_Impact/_Frame.z);
            float2 head=starAt(u);
            // Local time zero marks the end of the last solid form.
            float beat=_Impact+_Frame.z+_Hold;
            float gather=smoothstep(-2.45,.12,beat);
            float awake=smoothstep(-14,-11.99,_Impact);
            float3 air=0;
            if (_InRoom>.5 || p.y>0)
            {
                float2 field=p-float2(0,.5*(1-_InRoom));
                float r=length(field);
                float3 bg=mist(skyUV(field));
                // Light runs along stationary folds from the outer reaches
                // inward. Keep their silhouette fixed, even at peak draw.
                float depth=r+.14*field.x-.19*field.y+.055*sin(6*field.x+4*field.y);
                float crest=depth+.49*beat;
                float stream=exp(-crest*crest*10)*gather;
                float breath=.035*sin(5*depth+1.06*_Impact)*(.9-.8*gather);
                float leave=smoothstep(0,1.14,beat-_Hold);
                float quiet=smoothstep(-1.66,.19,crest);
                float weight=(.53+breath+.18*stream-.20*quiet)
                    *(1-leave*lerp(.97,.31,smoothstep(0,.54,r)));
                float halo=exp(-r*(8+9*gather))*gather*(1-leave);
                air=(bg*weight*(1-.92*_InRoom)+.19*halo*Gold)
                    *awake*(1-smoothstep(-1.1,.89,_Impact))*smoothstep(.00,.09,p.y+_InRoom);
            }
            float ignite=smoothstep(-.98,.08,beat);
            float approach=1+_InRoom*.55*u*u;
            float light=radiance((p-head)/approach)*ignite*(1-smoothstep(.03,.38,_Impact));
            // A brief glint and a spreading pearl glow at the film's centre.
            float2 delta=p;
            float d=length(delta);
            float swell=smoothstep(-.26,.013,_Impact)*(1-smoothstep(.015,.46,_Impact));
            float flare=smoothstep(-.02,.045,_Impact)*(1-smoothstep(.045,.43,_Impact));
            float glow=swell*.47*exp(-d*17)+flare*(.98*exp(-d*8.2)+
                       .25*exp(-abs(delta.y)*122-abs(delta.x)*6.1));
            // The two UI layers sample straight alpha. Do not darken the film
            // a second time at the edge of a soft glow.
            float3 c=tint(air+light*Ivory+glow*lerp(Gold,Ivory,exp(-d*18)));
            float coverage=smoothstep(0,.08,p.y+1.1*_InRoom)*(1-smoothstep(-.70,.76,_Impact));
            float opacity=max(coverage,max(c.r,max(c.g,c.b)));
            return float4(saturate(c/max(.012,opacity)),opacity);
        }

        Spark particle(uint v,float2 p,float2 halfSize,float2 dir,float4 col)
        {
            Spark o;
            o.disc=float2(v==1u||v==2u||v==4u?1:-1,v==2u||v==4u||v==5u?1:-1);
            float2 xy=o.disc*halfSize;
            float2 offset=xy.x*dir+xy.y*float2(-dir.y,dir.x);
            p.y+=.5*_Fields-1;
            o.pos=clipPoint((p+offset/_Frame.y)*float2(2*_Frame.y/_Frame.x,2/_Fields));
            o.col=col;
            return o;
        }
        float4 spark(Spark i):SV_Target
        {
            float w=1-smoothstep(.06,1,dot(i.disc,i.disc));
            return float4(i.col.rgb*w,i.col.a*w);
        }

        // Follow separate, gently bowed paths in depth. A quiet minority
        // stays suspended in the ribbons while the faster motes settle.
        Spark wake(uint v:SV_VertexID,uint id:SV_InstanceID)
        {
            float3 a=grain(id), b=grain(id+75973u), w=grain(id+136927u);
            float beat=_Impact+_Frame.z+_Hold;
            float2 origin=(a.xy-.5)*float2(2.65,1.26+1.04*_InRoom);
            float3 slope=mist(skyUV(origin));
            float depth=.88+.68*a.z;
            float radius=length(origin);
            float delay=beat+1.64+.65*(b.y-.5)+.19*radius;
            float duration=1.22+.52*w.x+.16*radius;
            bool afloat=w.z<.26;
            float u=afloat ? 0 : saturate(delay/duration);
            float travel=u*u*(2-u);
            float life=1-smoothstep(.79,1,u);
            float fly=smoothstep(-14,-12.39,_Impact)*(1-smoothstep(-.54,1.03,_Impact));
            if (life*fly<.002) return (Spark)0;

            // Perspective recedes continuously. Vary curvature across the
            // field, with no common angular velocity or central pinwheel.
            float phase=b.x*6.283+_Impact*(.41+.35*w.y);
            float2 wind=float2(.023*sin(phase),.013*cos(phase+2.4*a.x));
            float2 arc=float2(.084*sin(6*origin.y+origin.x),.119*sin(5*origin.x+2*origin.y));
            arc+=(w.xy-.5)*float2(.09,.14);
            float2 start=origin+wind;
            float z=depth+travel*(.48+.96*b.x);
            float2 p=(start+travel*arc)*(1-travel)*depth/z;
            float2 inward=-start+arc*(1-2*travel);
            float speed=4*u*(1-u);
            float2 dir=inward*rsqrt(max(1e-7,dot(inward,inward)));
            float size=(.69+1.38*b.z*b.z)*rsqrt(z);
            float shimmer=.77+.23*sin(6.28*b.y+_Impact*1.63);
            float3 dust=lerp(Gold*.83,Copper*.79,b.x);
            float visible=smoothstep(.009,.102,length(p))*smoothstep(.0,.10,p.y+.5+.5*_InRoom);
            float alpha=life*fly*visible*(1-.63*_InRoom);
            if (alpha<.002) return (Spark)0;
            float3 c=(.30*dust+1.25*slope)*shimmer*(.52+.75*w.y)*(.78+.51*speed);
            p.y+=.5*(1-_InRoom);
            return particle(v,p,size*float2(1+speed*(.56+1.12*radius),1),dir,
                            float4(tint(c*alpha),alpha));
        }

        Spark fountain(uint v:SV_VertexID,uint id:SV_InstanceID)
        {
            float3 a=grain(id+32521u), b=grain(id+87211u);
            if(id<1536u)
            {
                // Short floating crumbs follow the curved path, then peel
                // sideways and fade instead of forming a vertical jet.
                float lag=.018+.96*a.x*a.x;
                float u=1+(_Impact-lag)/_Frame.z;
                if (u<=0 || u>=1) return (Spark)0;
                float2 p=starAt(u);
                float breeze=6.283*a.y+2.15*_Impact;
                p+=turn(float2((.003+.090*lag)*b.z,0),breeze);
                p.x+=.018*lag*sin(8*u+4*b.y);
                p.y-=.07*lag*lag;
                float l=smoothstep(.00,.18,u)*(1-smoothstep(.02,.82,lag))
                    *(1-smoothstep(-.06,.28,_Impact))*(.22+.73*a.z);
                if (l<=.003) return (Spark)0;
                float3 c=lerp(Copper*.79,Ivory,b.y);
                float size=.61+1.21*b.x;
                return particle(v,p,float2(1,1.26)*size,float2(1,0),float4(tint(c),l));
            }

            // First bloom in all directions, then long arching streams
            // rising through it. Air drag slows the ends into floating dust.
            bool petal=id<7232u;
            float3 fan=grain(413u+id%(petal ? 47u : 33u));
            float birth=petal ? .066*a.z*a.z : .035+.18*fan.y+.06*a.z;
            float t=_Impact-birth;
            if(t<=0) return (Spark)0;
            float angle=petal ? 6.283*((id%47u)/47.0+.009*(b.y-.5)+.011*fan.y)
                               : (fan.x-.5)*2.24+(b.y-.5)*.125;
            if (id%4u==0u) angle=(a.x-.5)*(petal ? 6.283 : 2.36);
            float speed=petal ? lerp(1.4,2.92,fan.z) : lerp(2.14,3.69,fan.z);
            speed*=.30+.73*sqrt(a.y);
            float drag=petal ? 5.2 : 1.85;
            float gravity=petal ? .34 : .62;
            float traveled=(1-exp(-drag*t))/drag;
            float dz=(b.x-.5)*(petal ? 1.53 : .68);
            float z=1+traveled*dz;
            float curve=(petal?.73:.58)*(fan.y-.5);
            float2 dir=turn(float2(0,1),angle+curve*t);
            float2 xy=dir*(speed*traveled);
            float2 vel=dir*(speed*exp(-drag*t))+curve*float2(-xy.y,xy.x);
            xy.y-=.5*gravity*t*t;
            vel.y-=gravity*t;
            float2 p=xy/z;
            float life=petal ? .50+.75*b.z : .83+1.02*b.z;
            float alpha=(1-smoothstep(.20,1,t/life))*(1-smoothstep(_Frame.w-.44,_Frame.w,_Impact));
            alpha*=1-smoothstep(.86,.99,abs(p.y));
            if (alpha<.003) return (Spark)0;
            float3 c=lerp(Gold,Copper,fan.z);
            c=lerp(c,Ivory,.82*b.z*b.z);
            float glow=(.66+.34*a.y)*(.82+.18*cos(13*t+a.x*6.28));
            float size=(.91+1.78*b.z*b.z)/sqrt(z);
            float streak=1+1.61*length(vel)*exp(-t*4.7);
            return particle(v,p,size*float2(streak,1),normalize(vel+float2(.0001,0)),
                            float4(tint(c*glow),alpha));
        }
        ENDHLSL
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex full
            #pragma fragment sky
            ENDHLSL
        }
        Pass
        {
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
            #pragma vertex fountain
            #pragma fragment spark
            ENDHLSL
        }
    }
    Fallback Off
}
