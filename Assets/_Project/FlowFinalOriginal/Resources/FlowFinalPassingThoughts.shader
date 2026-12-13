Shader "Hidden/FlowFinal/PassingThoughts"
{
    SubShader
    {
        HLSLINCLUDE
        float4 _Footprint; // offset xy, travel scale, dot scale
        float2 ProjectGrain(float2 center,float2 edge)
        {
            return (_Footprint.xy+center*_Footprint.z+edge*_Footprint.w)*2/float2(2080,900);
        }
        ENDHLSL
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            Blend One One
            BlendOp Max
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            StructuredBuffer<float4> _Sparks;
            struct Varying {float4 clip : SV_POSITION; float2 disc : TEXCOORD0; float ink : TEXCOORD1;};
            Varying vert(uint vertex : SV_VertexID, uint id : SV_InstanceID)
            {
                float4 d = _Sparks[id];
                float2 corner=float2(vertex==1 || vertex==2 || vertex==4 ? 1 : -1,
                                     vertex==2 || vertex==4 || vertex==5 ? 1 : -1);
                float2 ndc=ProjectGrain(d.xy,corner*d.z);
                #if !UNITY_UV_STARTS_AT_TOP
                    ndc.y=-ndc.y;
                #endif
                Varying o;
                o.clip=float4(ndc,0,1);o.disc=corner;o.ink=d.w;
                return o;
            }
            float4 frag(Varying i):SV_Target
            {
                return float4(1,1,1,i.ink*(1-smoothstep(.26,1,length(i.disc))));
            }
            ENDHLSL
        }
        // The sheets are density and edge references. Only individual
        // point sprites are rendered, never the source rectangles.
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            Blend One One
            BlendOp Max
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex form
            #pragma fragment grain
            #include "UnityCG.cginc"
            sampler2D _Plate;
            float4 _Place, _Print, _Motion;
            struct Output { float4 pos:SV_POSITION; float2 corner:TEXCOORD0; float a:TEXCOORD1; };
            float noise1(uint z)
            {
                z ^= z>>16; z*=0x7feb352du; z ^= z>>15; z*=0x846ca68bu; z ^= z>>16;
                return (z&65535u)/65535.0;
            }
            float2 Turn(float2 v,float a)
            {
                float s,c; sincos(a,s,c);
                return float2(c*v.x-s*v.y,s*v.x+c*v.y);
            }
            float value(float2 uv){ return tex2Dlod(_Plate,float4(uv,0,0)).r; }
            Output form(uint vertex:SV_VertexID,uint id:SV_InstanceID)
            {
                Output o=(Output)0;
                uint kind=(uint)_Print.x, index=kind%6u;
                if(kind==1)index=(uint)_Motion.y;
                uint n=(uint)_Print.y;
                float2 rand=float2(noise1(id+315),noise1(id+791));
                float h=noise1(id+46),m=noise1(id+738);
                float2 uv=(float2(id%n,id/n)+.5+(rand-.5)*.98)/n;
                float2 lookup=uv;
                float2 knob=float2(.414,.462);
                float2 local=uv-knob;
                if(kind==10 && length(local)<.268)
                {
                    float2 handle=Turn(local,-_Motion.y*1.5707963);
                    float thumb=length(max(abs(handle)-float2(.049,.199),0))-.039;
                    // Continuing brushed steel is visible under the turning handle.
                    if(thumb<0)lookup=knob+handle;
                    else if(abs(local.x)<.107)lookup.x=knob.x+(.113+.22*abs(local.x))*(local.x<0?-1:1);
                }
                // Average over a physical patch on the form. Clothing weave and
                // facial shading fall away, while the outer contour stays legible.
                float2 tex=(float2(index%3u,index/3u)+clamp(lookup,.017,.983))/float2(3,2);
                tex.y=1-tex.y;
                bool fine=kind==6||kind==2||kind==5||kind==10;
                float2 dUV=(fine?2.8:5.8)/float2(1536,1024);
                float2 dx=float2(dUV.x,0),dy=float2(0,dUV.y);
                float4 sides=float4(value(tex-dx),value(tex+dx),value(tex-dy),value(tex+dy));
                float center=value(tex);
                float fill=lerp(dot(sides,float4(.25,.25,.25,.25)),center,fine?.58:.31);
                float rim=max(abs(sides.x-sides.y),abs(sides.z-sides.w));
                float l=saturate(.91*fill+.28*rim);
                // Preserve one identifying contour per hard surface, leaving
                // broad dark bands around it instead of showing fine print.
                if(kind==0){
                    float lid=length((uv-float2(.50,.24))*float2(1,2.34))-.274;
                    float base=abs(length((uv-float2(.50,.77))*float2(1,2.37))-.263);
                    float lip=min(abs(lid),uv.y>.77?base:1);
                    l*=lerp(.33,.91,smoothstep(.017,.103,lid));
                    l=max(l,.94*(1-smoothstep(.004,.025,lip)));
                }
                if(kind==3){
                    float dial=length((uv-float2(.407,.52))*float2(1.09,1))-.117;
                    l*=lerp(.30,1,smoothstep(.025,.075,abs(dial)));
                    l=max(l,.81*(1-smoothstep(.003,.012,abs(dial))));
                }
                if(kind==7)l*=.45+.55*smoothstep(.28,.69,fill);
                if(kind==10){
                    // Preserve the thin moving border between the turn and its backplate.
                    float2 handle=Turn(local,-_Motion.y*1.5707963);
                    float dist=length(max(abs(handle)-float2(.049,.199),0))-.039;
                    float disk=abs(length(local*float2(1.05,1))-.307);
                    l*=lerp(.41,1,smoothstep(.017,.11,abs(dist)));
                    l=max(l,.78*(1-smoothstep(.001,.012,min(abs(dist),disk))));
                }
                if(kind==9)l=lerp(.245,l,max(_Motion.y,smoothstep(.048,.071,length(uv-float2(.536,.444)))));
                float strength=smoothstep(.048,.48,l);
                float density=.31+.31*strength+.28*rim+.15*l;
                if(fine||kind==1)density+=.10;
                float coverage=smoothstep(h-.065,h+.065,density)*smoothstep(.023,.112,l);
                if(coverage<.005){o.pos=float4(2,2,1,1);return o;}
                float t=_Motion.x, a=_Motion.y;
                float2 p=uv-.5;
                float z=.045*(m-.5)+.026*l;
                float light=1;
                float edge=min(.5-abs(p.x),.5-abs(p.y));
                if(kind==2) // glass filament and a pool of light in the bulb
                {
                    float d=length((uv-float2(.5,.68))*float2(1,.86));
                    light=lerp(1,lerp(.035,1,a),1-smoothstep(.11,.19,d));
                }
                if(kind==3) // the thermostat panel
                {
                    float2 q=uv-float2(.47,.27);
                    if(abs(q.x)<.14 && abs(q.y)<.071) light=1+.47*sin(a*6);
                    light*=1-.68*smoothstep(.21,.34,abs(p.x-.017));
                }
                if(kind==4)
                {
                    light=smoothstep(.008,.16,min(uv.x,uv.y))*(1-smoothstep(.892,.96,uv.y));
                    p.y-=.012*a*smoothstep(.7,.92,uv.x);
                }
                if(kind==6) // lift the veined wings from the thorax
                {
                    float2 pivot=float2(.43,.39);
                    if(uv.x>pivot.x && uv.y<pivot.y-.012){
                        float2 arm=uv-pivot;
                        float flap=.58*sin(43*a)+.26*sin(27*a);
                        float lift=saturate(arm.x*6);
                        z+=flap*length(arm)*.52*lift;
                        p.y-=.29*flap*length(arm)*lift;
                        light*=.92+flap*.16;
                    }
                }
                if(kind==7) // folds travel diagonally along the paper
                {
                    float phase=8*p.x+5*p.y-8*a;
                    z+=.137*sin(phase)+.45*p.y*sin(5*a);
                    p.x+=z*.16; p.y+=z*.13;
                    light*=.89+.17*cos(phase);
                }
                if(kind==8)
                {
                    float fire=1-smoothstep(.38,.6,uv.y);
                    p.x+=fire*(.046*sin(8*a+13*uv.y)+.018*cos(22*uv.x+14*a));
                    p.y+=fire*.024*sin(12*a+uv.x*26);
                    light*=1+fire*.26*sin(26*uv.x+7*uv.y+14*a);
                }
                if(kind==9)
                {
                    float d=length(uv-float2(.536,.444));
                    light=smoothstep(.032,.19,edge);
                    light*=1+(.15+2.35*a)*(1-smoothstep(.035,.093,d));
                    light*=.13+.87*smoothstep(.0,.46,t);
                }
                if(kind==10)
                {
                    if(length(local)<.268 && abs(Turn(local,-a*1.5707963).x)<.088)light=1.13;
                    if(uv.x>.827 && uv.y>.378 && uv.y<.575){
                        p.x-=(1-saturate(a))*.105;
                        light*=smoothstep(.828,.832,p.x+.5);
                    }
                    light*=smoothstep(.023,.18,min(uv.x,.5-abs(uv.y-.5)));
                }
                float scatter=saturate(_Motion.w*(.65+1.06*m)+_Motion.z*(.45+h));
                p.x*=_Print.w;
                p=Turn(p,_Place.w);
                float2 s=_Place.xy+_Place.z*p/(1-z);
                float2 axis=float2(cos(m*6.283),sin(m*6.283));
                // A stable core breathes gently. A second population lifts off
                // in travelling gusts, fading to zero before each new cycle.
                float seed=noise1(id+4912u);
                float drift=noise1(id+9845u);
                float life=frac(t*(.45+.29*seed)+drift);
                float sail=step((kind==0||kind==3)?.757:.702,noise1(id+622u));
                float swirl=uv.y*8+uv.x*4-2.84*t;
                float wind=(kind==1||kind==7)?-1:(_Place.x>0?1:-1);
                float2 current=float2(wind*(.84+.31*cos(swirl)),-.39+.29*sin(swirl));
                if(kind==8||kind==3||kind==2)current=float2(.35*sin(swirl),-.92);
                if(kind==0)current=float2(-.53+.42*sin(swirl),.74);
                float2 bend=float2(-current.y,current.x);
                float flight=life*(.63+.37*life)*sail;
                float reach=clamp(_Place.z*.43,68,216);
                s+=axis*(1.45+1.11*sin(t*2.3+uv.y*6+m*5));
                s+=current*(flight*reach*(.48+.62*seed)+2.65*sin(swirl));
                s+=bend*flight*reach*(.40*sin(life*5+uv.y*6)+.39*(m-.5));
                s+=scatter*(.4+.6*scatter)*(axis*(43+rand.x*152)+current*155);
                s.x-=kind==1?_Motion.z*105:0;
                float visibility=lerp(1,smoothstep(0,.13,life)*(1-smoothstep(.53,1,life)),sail);
                float2 q=float2(vertex==1||vertex==2||vertex==4?1:-1,vertex==2||vertex==4||vertex==5?1:-1);
                float radius=lerp(1.41,2.84,noise1(id+357u))*(.86+.22*l);
                radius*=lerp(.76,1,smoothstep(130,410,_Place.z))*(1-.19*flight);
                float2 ndc=ProjectGrain(s,q*radius);
                #if !UNITY_UV_STARTS_AT_TOP
                    ndc.y=-ndc.y;
                #endif
                o.pos=float4(ndc,0,1);o.corner=q;
                float ink=.26+.47*strength+.17*smoothstep(.2,.75,l)+.28*rim;
                o.a=saturate(ink*light*_Print.z*(.69+.46*m))*coverage*visibility*(1-.48*scatter);
                return o;
            }
            float4 grain(Output i):SV_Target
            {
                return float4(1,1,1,i.a*(1-smoothstep(.48,1,length(i.corner))));
            }
            ENDHLSL
        }
    }
}
