Shader "Hidden/FlowFinal/QuietSpace"
{
    Properties
    {
        [HideInInspector] _Scenery ("Chosen landscape", 2D) = "black" {}
        [HideInInspector] _NextScenery ("Next stretch", 2D) = "black" {}
        [HideInInspector] _Retained ("Has terrain", Float) = 0
    }
    SubShader { Pass {
        ZWrite Off ZTest Always Cull Off Blend Off
        HLSLPROGRAM
        #pragma target 3.5
        #pragma vertex Page
        #pragma fragment Glimmer
        #include "UnityCG.cginc"
        float4 _Realm, _Clearances[14];
        sampler2D _Scenery, _NextScenery;
        float _Retained, _SceneryBlend, _OpenAmount, _WallExposure;
        int _WordCount;
        struct Ink { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
        Ink Page(uint id:SV_VertexID)
        {
            Ink o;
            o.uv=float2((id<<1)&2,id&2);
            o.pos=float4(o.uv*2-1,0,1);
            #if UNITY_UV_STARTS_AT_TOP
                o.pos.y=-o.pos.y;
            #endif
            return o;
        }
        float hash(float2 p)
        {
            float3 q=frac(float3(p.xyx)*float3(.1031,.11369,.13787));
            q+=dot(q,q.yzx+19.19);
            return frac((q.x+q.y)*q.z);
        }
        float fog(float2 p)
        {
            float2 q=floor(p), a=frac(p);
            a=a*a*(3-2*a);
            return lerp(lerp(hash(q),hash(q+float2(1,0)),a.x),
                lerp(hash(q+float2(0,1)),hash(q+1),a.x),a.y);
        }
        float dust(float2 p,float t,float density)
        {
            float2 cell=floor(p);
            float r=hash(cell);
            float2 v=frac(p)-.19-.62*float2(hash(cell+35),hash(cell-7));
            return saturate((r-density)*17)*(1-smoothstep(0,.067,dot(v,v)))
                *(.73+.27*sin(t+r*43));
        }
        half4 Glimmer(Ink i):SV_Target
        {
            float f=_Realm.x, v=_Realm.y, t=_Realm.z, openness=_Realm.w;
            float2 p=(i.uv-.5)*float2(_Retained>.5 ? 1.1555556 : 2.31111,1);
            float x=p.x,y=p.y;
            float bank=abs(x);
            float2 advect=p+float2(.014*t,.007*t);
            float mist=fog(advect*3.3+v*9);
            float plume=.55*mist+.3*fog(advect*9+mist)+.15*fog(advect*24);
            float glint=dust(p*205+float2(.7*t,-1.8*t),t,.86);
            float salt=dust(p*121+float2(-2*t,.55*t),t*.7,.966);
            float3 a=0, b=0;
            float veil=0, edge=0;
            if (f==0)
            {
                // A break in the canopy, projected down through the trees.
                float arch=y-.56+bank*bank*(v==2?.32:.53)+.31*(plume-.4);
                float shaft=(x-.13-.18*mist)/(1.31-y);
                float rays=fog(float2(shaft*24,t*.08))*fog(float2(shaft*11,t*.04));
                a=float3(.12,.7,.51);
                b=v==1 ? float3(.39,1,.92) : float3(1,.76,.23);
                veil=.25*plume+1.5*rays*saturate(y+.49)+.44*smoothstep(-.19,.14,arch)*plume;
                edge=exp(-11*abs(arch))*(.43+mist);
                float bankY=-.468+abs(x)*.125+.048*sin(6*x+.27*t);
                edge+=.74*exp(-21*abs(y-bankY-.07*(plume-.5)));
            }
            else if (f==1)
            {
                a=v==2?float3(.40,.31,.34):float3(.10,.52,.78);
                b=v==2?float3(1,.67,.43):v==1?float3(.24,.91,.79):float3(.32,.85,.98);
                float z=v==2 ? -.34 : .39;
                float h=y-z+.039*sin(6*x+t*.49)+.015*sin(17*x-.77*t)+.045*(plume-.5);
                float waves=abs(h+.06*sin(x*6.8-.57*t+.7));
                edge=exp(-51*abs(h))+.68*exp(-34*waves)+.34*exp(-42*abs(h+.105+.07*mist));
                float beams=fog(float2((x-.24)/(1.31-y)*29,.11*t));
                veil=(v==2 ? .56*exp(-6*abs(h)) : (.17+.72*beams*beams)*saturate(y+.66))+.21*plume;
                if(v!=2) edge+=.38*exp(-35*abs(y+.48-.07*sin(5*x-.18*t)-.04*mist));
            }
            else if (f==2)
            {
                a=float3(.32,.22,.77);
                b=v==1?float3(1,.56,.37):v==2?float3(.23,.82,1):float3(.95,.48,.87);
                float lane=y-.39*x-.045*sin(x*4+.24*t)+.27*(plume-.5);
                float nebula=exp(-6*abs(lane))*(.26+plume*plume*2);
                if(v==1) lane=.48*length(float2(x+.64,(y-.17*x+.22)*2))-.43;
                veil=.21*plume+.66*nebula;
                edge=.26*nebula+exp(-16*abs(lane))*plume;
                salt*=1.65;
            }
            else if (f==3)
            {
                a=v==1?float3(.31,.43,.60):float3(.22,.32,.65);
                b=v==2?float3(.50,.69,1):v==0?float3(.85,.75,1):float3(1,.9,.72);
                float lip=abs(y)-.46+.34*(plume-.32)+.085*sin(4*x+.23*t);
                veil=.14*mist+smoothstep(-.21,.18,lip)*(.27+plume);
                edge=exp(-16*abs(lip))*(.32+plume);
            }
            else if (f==4)
            {
                a=v==1?float3(.43,.32,.29):float3(.24,.29,.67);
                b=v==0?float3(.75,.43,1):v==1?float3(.45,1,.85):float3(.15,.81,1);
                float contour=length(float2(x*.5,y))+.17*(plume-.5);
                float rim=abs(contour-.53-.046*sin(14*x+2*mist));
                veil=.16+.58*smoothstep(.28,.65,contour)*plume;
                edge=exp(-28*rim)+.25*exp(-27*abs(contour-.39));
                if(v==2 && y<-.26) edge=.47*fog(float2(x*9,y*126+t))*smoothstep(.26,.47,-y);
            }
            else
            {
                a=v==2?float3(.49,.14,.34):float3(.19,.49,.28);
                b=v==2?float3(1,.57,.76):float3(1,.71,.22);
                float hill=y+.355-.085*sin(3.8*x+.18*t+v)-.09*(mist-.5);
                float wind=hill+.068*sin(x*5.3-t*.43)-.043*(plume-.5);
                edge=exp(-24*abs(hill))+.67*exp(-34*abs(wind+.08));
                veil=.18*plume+(.43+.48*plume)*(1-smoothstep(-.23,.14,hill));
                edge+=.29*exp(-28*abs(y-.37-.14*sin(x*2+.19*t)));
            }
            // Preserve a diffuse elliptical reading area, never a dark panel.
            float d2=9;
            // A reading page uses the entire wall. Film captions use its top half.
            float2 page=i.uv;
            if (_Retained>.5 && _WordCount==0) page.y=2*page.y-1;
            [loop] for (int n=0;n<_WordCount;n++)
            {
                float2 d=(page-_Clearances[n].xy)/(_Clearances[n].zw*1.12+float2(.016,.029));
                d2=min(d2,dot(d,d));
            }
            float reading=1-smoothstep(.26,2.40,d2);
            float grains=dust(p*313+float2(-.17*t,1.4*t),t,.52);
            float3 light=a*(.021*veil+.078*edge*glint)+b*(edge*(.009+.123*glint)+.057*salt);
            light+=lerp(a,b,plume)*grains*(.036*veil+.089*edge);
            if (_Retained>.5)
            {
                // Each view is a new projection of the actual moving 3D point field.
                float3 scene=max(0,tex2D(_Scenery,i.uv).rgb);
                if(_SceneryBlend>0) scene=lerp(scene,tex2D(_NextScenery,i.uv).rgb,_SceneryBlend);
                // Lift the coloured midtones, with a shoulder for the brightest points.
                float exposure=f==1 && v!=2 ? 1.18 : f==3 ? 1.76 : f==2 ? 1.66 : 1.82;
                float peak=max(scene.r,max(scene.g,scene.b));
                float envelope=.93+.23*(plume-.46)+.12*sin(x*6.3+y*4.7+t*.62+mist);
                float rim=smoothstep(.13,.58,length(p*float2(.79,1.55)));
                float3 detail=scene*exposure/(1+peak*(exposure*2.65));
                light=detail*envelope*(.94+.29*rim)+light*.88;
                if(f==4 || (f==1 && v!=2))
                    light=lerp(dot(light,float3(.21,.72,.07)).xxx,light,.92);
                // Continuous light behind the movie, including its vignette.
                light*=1-.08*_OpenAmount;
                if(_WordCount==0)
                {
                    // The four film-caption positions share a soft highlight
                    // limit, so showing a caption never moves the still.
                    float2 lane=(abs(page-.5)-float2(.20,.365))/float2(.137,.105);
                    float under=1-smoothstep(.15,1.58,dot(lane,lane));
                    float brightest=max(light.r,max(light.g,light.b));
                    float high=max(0,brightest-.105);
                    light*=1-(high-high/(1+under*high*16))/max(.105,brightest);
                }
                light*=_WallExposure;
            }
            // Compress highlights near the strokes without stamping a dark
            // ellipse into an otherwise continuous sky or surface.
            float crest=max(light.r,max(light.g,light.b));
            light*=(.91+.17*openness)*lerp(1,.67/(1+6*crest),reading);
            return half4(min(light,.34),1);
        }
        ENDHLSL
    } }
}
