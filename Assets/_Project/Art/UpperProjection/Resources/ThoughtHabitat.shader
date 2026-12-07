Shader "Hidden/UpperProjection/ThoughtHabitat"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha One
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Walk, _Space, _Look, _Atmosphere, _Plate, _Impulse, _ThoughtWave;
            float _Place, _Gather;
            #define _Flight float4(_Walk.xy,_Space.x+.36,_Gather)
            #define WEATHER_GRAINS
            #include "WeatherVolume.cginc"
            struct Grain {float4 p:POSITION;float2 corner:TEXCOORD0;float4 data:TEXCOORD1;float3 axis:TEXCOORD2;float4 ink:COLOR;};
            struct Varying {float4 pos:SV_POSITION;float2 q:TEXCOORD0;float4 ink:COLOR;float kind:TEXCOORD1;};

            float path(float z){return (sin(z*.13)+.38*sin(z*.27+.7))*_Space.y*2.9;}
            // In the dual-projection scene this geometry is composited onto the still-live opening plate.
            float4 project(float3 p){
                if(_Plate.w<.5)return UnityObjectToClipPos(float4(p,1));
                float z=max(.07,p.z);
                float2 ndc=1.84*p.xy/float2(_Plate.x,1);
                #if UNITY_UV_STARTS_AT_TOP
                    ndc.y=-ndc.y;
                #endif
                #if UNITY_REVERSED_Z
                    return float4(ndc,.06,z);
                #else
                    return float4(ndc,z-.12,z);
                #endif
            }

            Varying vert(Grain v){
                float kind=v.data.z,seed=v.data.y,t=_Walk.y,w=_Walk.x;
                float3 site=v.p.xyz,p=site;
                float distant=step(3.5,kind);
                float z=lerp(frac((site.z-w+3)/64)*64-3,site.z-.045*w,distant);
                float phase=t*.52+site.z*.37+site.x*.61;
                float sway=sin(phase);
                float3 offset=float3(.012*sway,.016*cos(phase+seed*2),0);
                if(_Place==3)offset+=float3(.12*sin(t*.67+site.x*.31+site.z*.47)*saturate((site.y+.5)*.9),
                                             .058*sway,0);
                if(_Place==17)offset.y+=.10*sin(site.x*.57+site.z*.72-t*.76);
                if(_Place==10)offset.x+=.13*saturate(site.y)*sin(t*1.03+site.z*.51+site.x*.38);
                if(_Place==2)offset+=float3(.33*sin(t*.19+site.z*.17),.22*cos(t*.24+site.x*.29),0);
                float looseDust=0;
                float dustLight=1;
                if(_Plate.w>.5){
                    offset*=.64;
                    if(kind==0 && seed<.046){
                        float life=frac(seed*893.1+t*(.12+.04*v.data.w));
                        offset+=float3(.48,.19+.07*sway,.10*sin(site.z*.32))*(life-.5);
                        dustLight=.70*smoothstep(0,.15,life)*(1-smoothstep(.68,1,life));
                        looseDust=1;
                    }
                }
                p+=offset;
                float curve=path(w+z)-path(w)-(path(w+1)-path(w))*z*.75-.046*sin(w*2.1);
                p.x+=curve*(1-distant)*(_Place==2?0:1);
                p.y-=1.55+.03*sin(w*4.2);
                p.z=z;
                if(_Plate.w>.5)p.xy-=(_Look.xy-.5)*float2(.60,.32)*_Look.z;

                float reveal=smoothstep(.003,.46,_Gather+.11*smoothstep(3,34,z)-.51*seed);
                float loose=(1-reveal);
                p.xy+=loose*(.48+.058*max(0,z))*float2(sin(7*v.data.w+site.z*.32),cos(8*seed+site.x*.41));
                float4 centre=project(p);
                float2 normalized=centre.xy/max(.10,centre.w)*.5+.5;
                if(_Plate.w>.5){
                    #if UNITY_UV_STARTS_AT_TOP
                        normalized.y=1-normalized.y;
                    #endif
                }
                float aspect=_Plate.w>.5?_Plate.x:_ScreenParams.x/_ScreenParams.y;
                float2 eye=(normalized-_Look.xy)*float2(aspect,1);
                float gaze=exp(-13*dot(eye,eye))*_Look.z;
                float2 delta=(normalized-_Impulse.xy)*float2(aspect,1);
                float beat=exp(-100*pow(abs(length(delta)-_Impulse.z*.36),2))*exp(-1.2*_Impulse.z)*_Impulse.w;
                float story=exp(-36*pow(abs(length((normalized-_ThoughtWave.xy)*float2(aspect,1))-.32*_ThoughtWave.z),2))*_ThoughtWave.w;
                p.xy+=(beat+.59*story)*delta*(.21+.031*max(0,z));
                float release=smoothstep(.05+seed*1.15,6.8+seed,_Plate.z);
                p.xy+=release*(p.xy*.78+float2(-p.y,p.x)*sin(.35*_Plate.z+site.z*.11)*.57
                    +float2(3.4*sin(phase*.56),1.14*cos(phase)));
                centre=project(p);
                float height=_Plate.w>.5?_Plate.y:_ScreenParams.y;
                float2 resolution=float2(height*aspect,height);
                float radius=v.data.x*(.70+1.8/sqrt(max(1,z)))*height/720;
                radius=max(.46,radius)*lerp(1,.79,looseDust);
                if(kind==3)radius*=3.9;
                float2 mark=v.corner*radius;
                if(kind==1 || kind==2){
                    float4 tip=project(p+v.axis);
                    float2 extent=(tip.xy/max(.07,tip.w)-centre.xy/max(.07,centre.w))*resolution*.5;
                    float len=length(extent);
                    float2 dir=len>.001?extent/len:float2(1,0);
                    float width=kind==1?max(.48,radius*.52):radius*1.3;
                    mark=dir*v.corner.x*(radius+min(len,42*height/720))+float2(-dir.y,dir.x)*v.corner.y*width;
                }
                centre.xy+=mark*2/resolution*centre.w;
                float pulse=pow(.5+.5*sin(t*.94-site.z*.72-site.y*1.08+2*site.x),6);
                float fade=smoothstep(.18,1.52,z)*(1-smoothstep(49,65,z)*(1-distant));
                float density=smoothstep(seed-.08,seed+.08,lerp(.55,1.10,_Space.x));
                float endLight=exp(-abs(p.x)*.43)*smoothstep(0,28,z);
                float bendLight=exp(-abs(p.x-sin(site.z*.16)*3)*.45);
                float splitLight=pow(.5+.5*cos(p.x*1.43+.17*site.z),3);
                float lamp=lerp(endLight,bendLight,smoothstep(.12,.52,_Space.w));
                lamp=lerp(lamp,splitLight,smoothstep(.52,.92,_Space.w));
                float value=.63+.27*pulse+.31*lamp+.19*gaze+beat*.84+story*.28;
                float3 ink=v.ink.rgb*value;
                ink=lerp(ink,ink*float3(.92,.79,.88),_Atmosphere.x*.62);
                if(_Place==4)ink*=.88+.33*sin(seed*84+t*(.51+.53*seed));
                float depthInk=lerp(1.23,.69,smoothstep(2,39,z)*(1-distant));
                float alpha=fade*density*depthInk*(.22+.78*reveal)*(.62+.35*v.data.w);
                if(_Place==2){
                    float3 vaporSite=float3(p.x,site.y+offset.y,w+z);
                    float mass=vaporDensity(vaporSite);
                    float edge=smoothstep(.025,.18,mass)*(1-smoothstep(.28,.64,mass));
                    float shade=vaporDensity(vaporSite+float3(-.8,1.6,.65));
                    alpha*=edge*(.52+1.25*saturate(.95-2.3*shade))*exp(-.035*max(0,z));
                    ink*=lerp(float3(.58,.70,.89),float3(1.13,1.08,1),saturate(.98-2.4*shade));
                }else if(_Place==3)alpha*=exp(-.044*max(0,z));
                else if(_Place==4)alpha*=.89;
                alpha*=dustLight*(kind==3?.18:kind==2?.52:1);
                alpha*=1-smoothstep(7,12,_Plate.z);
                #ifndef UNITY_COLORSPACE_GAMMA
                    ink=GammaToLinearSpace(ink);
                #endif
                Varying o;o.pos=centre;o.ink=float4(ink,alpha);o.q=v.corner;o.kind=kind;return o;
            }
            half4 frag(Varying i):SV_Target{
                float2 q=i.q;
                float dotMask=1-smoothstep(.14,1,dot(q,q));
                float fibre=(1-smoothstep(.22,1,abs(q.y)))*(1-smoothstep(.71,1,abs(q.x)));
                float chip=(1-smoothstep(.76,1,abs(q.x)))*(1-smoothstep(.63,1,abs(q.y+.25*q.x)+.47*q.x));
                float mask=i.kind==1?fibre:i.kind==2?chip:i.kind==3?dotMask*dotMask:dotMask;
                return half4(i.ink.rgb,i.ink.a*mask);
            }
            ENDCG
        }
    }
}

