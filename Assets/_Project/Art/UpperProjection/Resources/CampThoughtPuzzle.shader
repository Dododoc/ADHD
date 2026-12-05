Shader "Hidden/UpperProjection/CampThoughtPuzzle"
{
    SubShader
    {
        Cull Off
        HLSLINCLUDE
        #include "UnityCG.cginc"

        float4 _Centers[60],_Across[60],_Down[60];
        float4 _Paths[5],_Clocks[5],_Eye,_Gap,_Read,_TimeOnPage;
        static const float2 grid=float2(10,6), canvas=float2(1600,900);
        static const float3 cobalt=float3(.035,.075,.65), red=float3(.59,.064,.044);
        struct Grain
        {
            float3 origin:POSITION;
            float2 corner:TEXCOORD0;
            float4 print:TEXCOORD1;
            float4 end:TEXCOORD2;
            float4 memory:TEXCOORD3;
        };
        float hash(float2 p)
        {
            float3 q=frac(p.xyx*float3(.1031,.0997,.1099));
            q+=dot(q,q.yzx+33.33);
            return frac((q.x+q.y)*q.z);
        }
        float4 projectRelief(float3 p)
        {
            float w=max(.31,1-.47*p.z);
            float2 xy=(p.xy-.5)*float2(2,-2);
            #if UNITY_UV_STARTS_AT_TOP
            xy.y=-xy.y;
            #endif
            float depth=saturate(.54-p.z*.4);
            #if UNITY_REVERSED_Z
            depth=1-depth;
            #elif defined(SHADER_API_GLCORE) || defined(SHADER_API_GLES3)
            depth=depth*2-1;
            #endif
            return float4(xy,depth*w,w);
        }
        float2 uvCenter(int id)
        {
            return (float2(fmod((float)id,10.0),floor(id*.1))+.5)/grid;
        }
        int cell(float2 uv)
        {
            int2 i=(int2)clamp(floor(uv*grid),0,grid-1);
            return i.y*10+i.x;
        }
        float3 onCell(int id,float2 local)
        {
            return _Centers[id].xyz+local.x*_Across[id].xyz+local.y*_Down[id].xyz;
        }
        float3 letterWorld(float2 uv)
        {
            int i=cell(uv);
            return onCell(i,(uv-uvCenter(i))*grid);
        }
        float metric(float2 v) {return length(v*float2(1.48,1));}
        float fissure(float2 uv)
        {
            float2 d=uv-_Gap.xy;
            float spine=d.y+.07*sin(d.x*14+_TimeOnPage.x*.53)+d.x*.23;
            // A torn seam with hairline tributaries, wider around the last fixation.
            return exp(-d.x*d.x*31)*(.018+.035*exp(-d.x*d.x*130))-abs(spine);
        }

        struct PanelData
        {
            float4 pos:SV_POSITION;
            float4 uv:TEXCOORD0;
            float4 state:TEXCOORD1;
            float2 side:TEXCOORD2;
        };
        PanelData Panel(Grain g)
        {
            int id=(int)g.print.x;
            float3 world=onCell(id,g.origin.xy);
            world.z+=g.origin.z;
            float3 normal=normalize(cross(_Across[id].xyz,_Down[id].xyz));
            PanelData o;
            o.pos=projectRelief(world);
            o.uv=float4(uvCenter(id)+g.origin.xy/grid,g.origin.xy+.5);
            o.state=float4(_Across[id].w,_Down[id].w,_Centers[id].w,world.z);
            o.side=float2(g.print.y,saturate(dot(normal,normalize(float3(-.27,-.55,.92)))*.5+.5));
            return o;
        }
        half4 Stock(PanelData i):SV_Target
        {
            float2 uv=i.uv.xy;
            float grain=hash(floor(uv*canvas*.75));
            float2 mesh=uv*float2(440,255);
            float patch=hash(floor(mesh));
            float fibers=.5+.5*sin(uv.x*30+sin(uv.y*17)*2+uv.y*36);
            float edge=min(min(i.uv.z,1-i.uv.z),min(i.uv.w,1-i.uv.w));
            float scar=fissure(uv);
            float life=i.state.x*(1-i.state.y);
            // Stock assembles from stipple, then splits into strips before the face turns edge-on.
            clip(life-.06-.52*patch-.19*fibers-.08*(1-smoothstep(.01,.12,edge)));
            clip(-scar+.004*(patch-.5));
            float3 ivory=lerp(float3(.72,.73,.71),float3(.98,.947,.838),i.side.y);
            float emboss=smoothstep(.005,.037,edge);
            float3 shade=ivory*(.90+.08*i.state.z+.035*grain)*(.89+.11*emboss);
            float fissureInk=1-smoothstep(.001,.027,-scar);
            shade=lerp(shade,float3(.34,.38,.53),fissureInk*.58);
            // Fine engraved contours cross the plate and break into grains on the steep side.
            float elevation=sin(uv.x*9.4+uv.y*4.1-.47*_TimeOnPage.x)+.61*sin(uv.y*11-uv.x*5+.32*_TimeOnPage.x);
            float hatch=abs(frac(elevation*12+.15*sin(uv.x*47+uv.y*25))-.5);
            float etch=(1-smoothstep(.025,.12,hatch))*smoothstep(.65,1.24,elevation);
            shade=lerp(shade,float3(.26,.34,.53),etch*(.24+.33*grain));
            if(i.side.x>=0) shade=lerp(float3(.08,.11,.21),float3(.62,.64,.63),i.side.y*.72);
            return half4(shade,1);
        }

        float3 thread(int route,float u,float filament,float time)
        {
            float4 ends=_Paths[route];
            float3 a=letterWorld(ends.xy), b=letterWorld(ends.zw);
            float2 start=.5+(a.xy-.5)/(1-.47*a.z);
            float2 finish=.5+(b.xy-.5)/(1-.47*b.z);
            float2 d=finish-start;
            float2 side=float2(-d.y,d.x);
            float belly=sin(UNITY_PI*u);
            float phase=route*1.64+time*.59;
            float braid=sin(u*8+filament*3.9+phase);
            float2 paper=lerp(start,finish,u);
            paper+=side*belly*(.40*sin(phase)+.20*sin(u*6+phase)+.09*filament+.075*braid);
            paper.y-=belly*(.044+.028*filament);
            float z=lerp(a.z,b.z,u)+.055+belly*(.31+.13*filament+.036*braid);
            return float3(.5+(paper-.5)*(1-.47*z),z);
        }
        struct PointData
        {
            float4 pos:SV_POSITION;
            float2 corner:TEXCOORD0;
            half4 dye:TEXCOORD1;
            float2 back:TEXCOORD2;
        };
        PointData dotAt(Grain g,float3 p,float radius,float3 color,float opacity,float aspect)
        {
            PointData o;
            o.pos=projectRelief(p);
            float2 offset=g.corner*radius/canvas*2*float2(aspect,1);
            #if !UNITY_UV_STARTS_AT_TOP
            offset.y=-offset.y;
            #endif
            o.pos.xy+=offset;
            o.corner=g.corner;
            o.back=-1;
            o.dye=half4(color,saturate(opacity));
            return o;
        }

        // Deep suspended bands are made of point samples running along folds, with
        // broad areas of unprinted space between the fine fibres.
        PointData Horizon(Grain g)
        {
            if(g.print.y<0)
            {
                PointData baseLayer;
                baseLayer.back=g.corner*.5+.5;
                baseLayer.pos=projectRelief(float3(baseLayer.back,0));
                baseLayer.corner=0; baseLayer.dye=0;
                return baseLayer;
            }
            float2 uv=g.origin.xy;
            float t=_TimeOnPage.x, seed=g.print.w;
            float lane=floor(uv.y*57), family=floor(lane/19.0);
            float spread=(fmod(lane,19.0)-9)/9;
            float u=frac(uv.x+t*(.014+.003*family));
            float wave=sin(u*8.1-t*.38+family*.84);
            float y=family<1 ? .092 : (family<2 ? .51 : .927);
            y+=.051*wave+.031*sin(13*u+spread*.6+t*.4);
            y+=spread*(.012+.027*(.5+.5*wave))+(seed-.5)*.004;
            float3 p=float3(.5+(u*1.17-.085-.5)*1.27,.5+(y-.5)*1.27,-.58);
            p.xy-=(_Eye.xy-.5)*_Eye.z*.028;
            float3 color=lerp(float3(.17,.24,.47),float3(.90,.86,.68),seed*seed);
            float life=smoothstep(.17,1.28,t)*(1-smoothstep(.8,2.25,_TimeOnPage.y));
            return dotAt(g,p,g.print.z*1.44,color,life*(.52+.46*seed),1);
        }

        PointData Ink(Grain g)
        {
            int id=(int)g.print.x;
            float kind=g.print.y,seed=g.print.w,t=_TimeOnPage.x,exit=_TimeOnPage.y;
            float2 uv=g.origin.xy;
            float3 p=0;
            float radius=g.print.z, opacity=g.end.z, stretch=1;
            float3 color=cobalt;
            float flight=0;
            if(kind==6 || kind==7)
            {
                float age=t-_Clocks[id].x;
                float life=smoothstep(0,.25,age)*(1-smoothstep(2.1,5.8,age))*_Clocks[id].y;
                float u=kind==7 ? frac(uv.x+t*.24) : uv.x;
                float filament=uv.y-.5;
                p=thread(id,u,filament,t);
                float tip=saturate(age*1.23);
                opacity*=life*(1-smoothstep(tip-.035,tip+.02,u));
                opacity*=kind==7 ? pow(saturate(.5+.5*cos((u-age*.34)*33)),4) : (.48+.50*(1-uv.y));
                radius*=kind==7 ? 2.28 : 1.03;
                color=kind==7 ? float3(.12,.26,.98) : red;
                opacity*=1-smoothstep(.71,2.12,exit);
            }
            else if(kind==11)
            {
                // A thin bundle of air currents runs through the fissure. Individual
                // fibres peel off the stock and hang between the two banks of type.
                float u=frac(uv.x+t*.047);
                float lane=floor(uv.y*35)/34-.5;
                float angle=u*8.4-t*.62;
                float core=.50+.079*sin(angle)+.039*sin(u*16.3+t*.32);
                float width=.012+.055*pow(.5+.5*cos(angle+.55),2);
                float2 page=float2(u*1.23-.11,core+lane*width+.016*sin(u*11+lane*3+t*.42));
                float z=.22+.13*cos(angle)+lane*.10;
                p=float3(.5+(page-.5)*(1-.47*z),z);
                p.xy+=(_Eye.xy-.5)*_Eye.z*width*.38;
                p.y+=(seed-.5)*width*.13;
                float path=sin(u*8+lane*2+t*.57);
                color=lerp(float3(.15,.27,.66),float3(.82,.84,.81),saturate(.44+.48*path+.19*seed));
                opacity*=smoothstep(.45,1.63,t)*(.55+.40*seed);
                if(exit>=0)
                {
                    float curl=smoothstep(0,1.62+.22*seed,exit);
                    p=lerp(p,thread((int)_Eye.w,u,lane,t),curl);
                    opacity*=1-smoothstep(1.28,2.30,exit);
                }
            }
            else if(kind==10)
            {
                float u=frac(uv.x+t*.043);
                p=float3(u*1.34-.17,uv.y+.09*sin(u*6+t*.4+seed),.63+.16*seed);
                p.xy+=(_Eye.xy-.5)*_Eye.z*.066;
                radius*=1.1; stretch=seed>.92 ? 2.8 : 1;
                color=lerp(float3(.26,.34,.64),float3(.83,.82,.70),seed);
                opacity*=(.27+.4*seed)*smoothstep(.6,1.6,t)*(1-smoothstep(.28,1.75,exit));
            }
            else
            {
                p=letterWorld(uv);
                float shear=_Down[id].w, born=_Across[id].w;
                float2 screen=.5+(p.xy-.5)/(1-.47*p.z);
                float nearEye=(1-smoothstep(.035,.25,metric(screen-_Eye.xy)))*_Eye.z;
                float breath=.5+.5*sin(t*.91+uv.x*10+uv.y*6);
                float strand=sin(uv.x*17+uv.y*10+t*.72);
                float edge=saturate(1-abs(fissure(uv))*15);
                p.z+=.012;
                if(kind==9)
                {
                    // As the seam opens, small facets shear off into clouds.
                    float scatter=max(shear,(1-born)*.65);
                    float loosen=edge*(.26+.42*breath)+scatter;
                    float phase=frac(t*.14+seed);
                    float arc=sin(phase*UNITY_PI);
                    p.x+=arc*loosen*(.043+.081*seed);
                    p.y-=arc*loosen*(.035+.087*seed);
                    p.z+=arc*loosen*.34;
                    color=lerp(float3(.18,.23,.41),float3(.95,.91,.74),seed);
                    radius*=.63+loosen;
                    stretch=1+2.8*scatter*seed;
                    opacity*=saturate(loosen)*(.25+.72*seed)*smoothstep(.35,1.48,t);
                }
                else if(kind==3 || kind==4)
                {
                    float which=kind-3;
                    float seated=which==0 ? _Read.x : _Read.y;
                    float focus=(1-step(.1,abs(_Read.z-which)))*_Read.w;
                    float release=saturate(max(focus*1.55,smoothstep(-.87,-.1,t-seated)));
                    float build=max(1-step(.22,seed),smoothstep(seed*.20,.82+seed*.17,release));
                    float3 start=letterWorld(g.memory.zw);
                    p=lerp(start,p,build);
                    float lift=sin(build*UNITY_PI);
                    p.y-=lift*(.056+.073*seed);
                    p.z+=.028+lift*.31;
                    opacity*=lerp(.22,1,build);
                    color=lerp(cobalt,float3(.05,.065,.17),build);
                }
                else
                {
                    float mobile=smoothstep(.72,.99,seed);
                    float flow=(.16+.52*nearEye+.36*edge)*breath*mobile;
                    p.xy+=flow*float2(.034+.038*strand,-.058-.032*breath);
                    p.z+=flow*.28;
                    if(kind==2)
                    {
                        p.z+=.037+.019*strand;
                        color=float3(.10,.14,.34);
                    }
                    else color=lerp(cobalt,float3(.10,.24,.80),.34*breath);
                }

                float order=metric(uv-_Gap.xy);
                float detach=.08+.91*g.memory.x+.10*sin(g.memory.y*9)+seed*.10;
                float take=smoothstep(detach,detach+1.09+.22*uv.y,t);
                float3 printPoint=p;
                float3 source=float3(g.memory.xy,0);
                float3 destination=p-source;
                float2 normal=float2(-destination.y,destination.x);
                float arch=sin(UNITY_PI*take);
                p=lerp(source,p,take);
                p.xy+=arch*(normal*(.25+.21*sin(uv.y*11+uv.x*6)) +float2(.055,-.095));
                p.z+=arch*(.23+.07*strand);
                color=lerp(float3(.72,.73,.73),color,smoothstep(.12,.91,take));
                opacity*=lerp(.33+.52*seed,1,take);
                if(exit>=0)
                {
                    flight=smoothstep(.05+.40*order+.22*seed,2.26+.35*seed,exit);
                    float air=sin(flight*UNITY_PI);
                    float u=saturate(flight*1.24+.12*(uv.x-.5));
                    float3 rail=thread((int)_Eye.w,u,uv.y-.5,t);
                    float3 end=float3(g.end.xy,0);
                    // First join the living thread, then fan off to the assigned
                    // grain of the camping sentence. Both endpoints stay exact.
                    p=lerp(printPoint,end,flight);
                    p=lerp(p,rail,air*air*.89);
                    p.xy+=air*float2(.031*sin(seed*23+flight*7),-.038*strand);
                    p.xy+=air*(_Eye.xy-.5)*_Eye.z*.07;
                    p.z+=air*(.17+.09*strand);
                    radius=lerp(radius,.79+.48*seed,flight);
                    color=lerp(color,float3(.80,.82,.88),smoothstep(.1,.89,flight));
                    opacity*=lerp(1,.25+.49*seed,flight)*(1-smoothstep(2.47,3.25,exit));
                }
                if(kind<3 && take>.88 && exit<0)
                    color=lerp(color,float3(.75,.79,.96),smoothstep(-.002,.014,fissure(uv)));
            }
            return dotAt(g,p,radius,color,opacity,stretch);
        }
        half4 GrainInk(PointData p):SV_Target
        {
            if(p.back.x>=0)
            {
                float detach=.08+.91*p.back.x+.10*sin(p.back.y*9);
                float absorbed=smoothstep(detach,detach+.53,_TimeOnPage.x);
                return half4(0,0,0,absorbed*(1-smoothstep(0,1.55,_TimeOnPage.y)));
            }
            float r=length(p.corner);
            float aa=clamp(fwidth(r)*.48,.10,.53);
            return half4(p.dye.rgb,p.dye.a*(1-smoothstep(.84-aa,.84+aa,r)));
        }
        ENDHLSL
        Pass
        {
            ZTest Always ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Horizon
            #pragma fragment GrainInk
            ENDHLSL
        }
        Pass
        {
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Panel
            #pragma fragment Stock
            ENDHLSL
        }
        Pass
        {
            ZTest LEqual ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Ink
            #pragma fragment GrainInk
            ENDHLSL
        }
    }
}
