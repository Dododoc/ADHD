Shader "Hidden/FlowFinal/Living Vista"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend SrcAlpha One
        Pass
        {
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "../../Art/UpperProjection/SurveyHabitatGrain.hlsl"
            #include "FlowFinalVistaMotion.hlsl"
            #include "FlowFinalCelestial.hlsl"
            #include "FlowFinalPelagic.hlsl"
            #include "FlowFinalTideLife.hlsl"
            #include "FlowFinalWoodland.hlsl"
            #include "FlowFinalKarst.hlsl"
            #include "FlowFinalSwim.hlsl"
            StructuredBuffer<Grain> _Grains;
            Texture2D<float4> _VistaVelocity;
            SamplerState sampler_VistaVelocity;
            float _CurrentOn, _SceneryOnly;
            float4 _Vista, _TideEye, _TrailRoot;
            // Pigments attach to pigment grains in metres. Adjacent banks can
            // carry different hues without a screen-wide colour wash.
            float3 mineral(float3 ink,float3 pos,float family,float variant,float kind,float mode,float z)
            {
                float l=dot(ink,float3(.27,.62,.11));
                float3 pigment=max(0,ink*1.35-l*.35);
                float depth=smoothstep(3,29,z);
                float group=.5+.5*sin(.43*pos.x+.16*pos.z+1.8*sin(.53*pos.y+.096*pos.z));
                float3 hue;
                if(family==0)
                {
                    // Keep the floor in cooler half-light. Warm tips belong to the canopy.
                    hue=lerp(float3(.49,.97,.87),float3(1.17,.95,.57),smoothstep(.23,.90,group));
                    if(kind==0 || (kind==25 && mode==0))
                        hue=lerp(float3(.51,.86,.81),float3(1.08,.94,.66),group);
                    if(kind==3) hue=float3(1.07,.85,.65);
                    if(kind==21 || (kind==25 && variant==1)) hue=float3(.34,1.12,1.33);
                    if(kind==26) hue=float3(1.30,.71,.30);
                }
                else if(family==1)
                {
                    hue=lerp(float3(.25,.56,1.23),float3(.26,1.18,1.10),.55*group+.45*depth);
                    if(kind==8 || (kind==27 && variant==1))
                        hue=ink.r>ink.g ? float3(1.13,.77,.72):float3(.58,1.04,.96);
                    if(kind==16 || (kind==31 && mode==8)) hue=float3(.95,.61,1.27);
                    if(kind==31 && mode==6) hue=lerp(float3(.32,.67,1),float3(.45,1.16,.89),group);
                }
                else if(family==2)
                {
                    hue=lerp(float3(.52,1.03,1.32),float3(1.19,.64,1.07),group);
                    if(kind==19 || kind==22 || kind==23) hue=lerp(float3(.58,.73,1.19),float3(1.14,.78,.48),group);
                    if(kind==31 && mode==11) hue=float3(.53,.91,1.25);
                }
                else if(family==3)
                {
                    hue=variant==1 ? lerp(float3(1.16,.66,.55),float3(1.21,.98,.69),group):
                        lerp(float3(.47,.87,1.19),float3(.89,.68,1.14),group);
                    if(kind==31 && mode==15) hue=float3(1.27,.57,.24);
                }
                else if(family==4)
                {
                    hue=variant==1 ? lerp(float3(.44,.96,.99),float3(1.3,.71,.34),group):
                        lerp(float3(.27,1.11,1.32),float3(1.08,.37,1.29),group*(variant==2?.56:1));
                }
                else
                {
                    hue=variant==2 ? lerp(float3(1.31,.51,.76),float3(.69,.57,1.24),group):
                        lerp(float3(1.26,.75,.28),float3(1.22,.98,.75),group);
                    if(kind==6 || kind==21 || (kind==25 && variant==1)) hue=float3(.32,.96,1.24);
                    if(ink.g>ink.r && kind==1) hue=float3(.63,1.11,.62);
                }
                // Preserve pearl tips, while bringing out the colour in the body.
                float shine=smoothstep(.72,1,l);
                float3 dye=lerp(hue,1,.42*shine);
                return clamp(lerp(pigment,pigment*dye+.11*l*dye,.83),0,1.18);
            }
            Vary vert(uint index:SV_VertexID,uint instance:SV_InstanceID)
            {
                static const float2 corners[6]={float2(-1,-1),float2(-1,1),float2(1,1),float2(-1,-1),float2(1,1),float2(1,-1)};
                Grain g=_Grains[instance];
                float kind=(g.behaviour.x-32*floor(g.behaviour.x/32));
                float f=_Vista.x, variant=_Vista.y, t=_Lens.z;
                float3 p=g.position;
                float z=mul(_HabitatVP,float4(p,1)).w;
                float light=1;
                // The branch backdrop uses the same habitat without animals or the balloon.
                if(_SceneryOnly>.5 && (kind==15 || kind==16 || kind==26 || kind==27 ||
                    (f==3 && ((kind==30 && g.behaviour.y>=0) || (kind==31 && g.behaviour.y==15))) ||
                    (f==1 && ((kind==28 && g.behaviour.y>=0) || kind==29 ||
                        (kind==31 && (g.behaviour.y==8 || g.behaviour.y>=20))))))
                {
                    Vary absent=(Vary)0;
                    absent.pos=float4(2,2,2,1);
                    return absent;
                }
                if(kind>=24)
                {
                    float2 delta=(viewport(mul(_HabitatVP,float4(p,1)))-_Attention.xy)*float2(_Lens.x,1);
                    float eye=_Formation.y*exp(-dot(delta,delta)*48);
                    if(kind<=26) GroveMotion(g,t,eye,p,light);
                    else if(kind<=29) TideMotion(g,t,eye,p,light);
                    else if(kind==31 && g.behaviour.y>=40) KarstMotion(g,t,eye,p,light);
                    else if(kind==31 && g.behaviour.y>=30) WoodlandMotion(g,t,eye,p,light);
                    else if(kind==31 && g.behaviour.y>=20)
                    {
                        if(f==1 && variant==0 && _Vista.z>.5 && g.behaviour.y<24)
                        {
                            // The wall uses the articulated swimmer cloud instead.
                            light=0;
                        }
                        TideLifeMotion(g,t,eye,p,light);
                    }
                    else if(kind==31 && g.behaviour.y>=10) CelestialMotion(g,t,eye,p,light);
                    else if(kind==31 && g.behaviour.y>=5) PelagicMotion(g,t,eye,p,light);
                    else HaloMotion(g,t,eye,p,light);
                    g.position=p;
                    if (kind==30 && g.behaviour.y<0) light*=variant==2 ? 1.93 : 1.26;
                    else if(kind==26) light*=1.42;
                    else if(kind==29) light*=1.58;
                    else light*=1.12;
                }
                else
                {
                    // A travelling patch of light crosses neighbouring surfaces.
                    // Do not move the painted entrance, the horizon or the lens.
                    if(f==0 || f==5)
                    {
                        float x=.38*p.x+.21*p.z-.74*t;
                        float front=sin(x+.58*sin(.19*p.z+.46*p.x+.17*t));
                        float glint=smoothstep(.32,1,front);
                        if(kind==1 || kind==2)
                        {
                            float stem=saturate(g.behaviour.y);
                            p.x+=stem*stem*(.09+.24*saturate(_Formation.z))*front;
                            p.y-=.051*stem*stem*front*front;
                            light*=1+.49*glint*stem;
                        }
                        else if(kind==0)
                            light*=.97+.34*glint*glint;
                        else if(kind==3 || kind==4)
                            light*=.94+.50*glint*glint;
                        if(f==5 && variant==1 && kind==6) light*=2.12+1.14*glint;
                        if(f==5 && variant==1 && kind==1) light*=lerp(.56,1,smoothstep(3,6,z));
                        g.position=p;
                    }
                    else if(f==1)
                    {
                        float weave=cos(p.x*1.12+.57*p.z-t*.8)+.65*sin(1.75*p.z+.35*p.x-.67*t);
                        light*=1.14+.71*smoothstep(.72,1.58,weave);
                        if (kind==8) light*=smoothstep(1.35,3.42,z);
                    }
                    else if(f==4)
                    {
                        float flash=pow(saturate(.5+.5*sin(.94*p.y+.25*p.z-1.87*t)),6);
                        if(kind==13) light*=1.21+1.08*flash;
                        if(kind==14) light*=variant==2 ? 2.31+.81*flash : variant==1?.88:1.29;
                        if(variant==1) light*=lerp(.32,1,smoothstep(2.2,5.9,z));
                    }
                    else if(f==3 && (kind==10 || kind==17 || kind==18))
                        light*=variant==0 ? 1.06 : 1.45;
                    // Resolve a near reed tip before it sweeps across the eye.
                    if(f!=2 && f!=3)
                    {
                        // Tiny near-field sand, moss and bank grains hold their contrast
                        // as the lens opens vertically. Blades keep the softer near fade.
                        bool bed=kind==0 || (kind==6 && f!=1) || (f==4 && kind==14);
                        light*=bed ? lerp(.66,1,smoothstep(.72,2.92,z)) :
                                     lerp(.21,1,smoothstep(.84,3.19,z));
                    }
                }
                // Sample the same current at different depths. Only loose
                // pigment drifts. Rooted geometry and gaze targets stay fixed.
                if(_CurrentOn>.5 && z>1 && z<55 && light>.001)
                {
                    float mode=g.behaviour.y;
                    float freeGrain=(kind==5 || kind==9 || kind==20 || (kind==28 && mode<0)) ? 1 :
                        (kind==11 || kind==10 || kind==18 || (kind==30 && mode<0)) ? .53 :
                        (kind==31 && (mode==7 || mode==10 || mode==31)) ? .76 : 0;
                    float reflectance=(kind==6 || kind==21 || (kind==31 && mode>=5 && mode<=6)) ? 1 : 0;
                    if(freeGrain+reflectance>0)
                    {
                        float2 uv=viewport(mul(_HabitatVP,float4(g.position,1)));
                        float2 velocity=_VistaVelocity.SampleLevel(sampler_VistaVelocity,saturate(uv),0).xy;
                        float current=length(velocity);
                        float gain=(.054+.040*g.behaviour.z)*smoothstep(1,4,z)*(1-smoothstep(22,55,z));
                        g.position.xy+=freeGrain*gain*velocity/(1+.06*current);
                        g.position.y+=reflectance*.004*velocity.y;
                        light*=1+min(.78,current*(.046*reflectance+.026*freeGrain));
                    }
                }
                g.ink.w*=light;
                if(_Vista.z>.5 && !(kind==31 && (g.behaviour.y>=18 || g.behaviour.y==9)))
                    g.ink.rgb=mineral(g.ink.rgb,g.position,f,variant,kind,g.behaviour.y,z);
                float dotScale = _Vista.z > .5 && g.ellipse.x <= 0 ? .66 : 1;
                Vary o = ProjectGrain(g,corners[index]*dotScale);
                if(_SceneryOnly<.5 && _Vista.z>.5 && ((f==0 && variant<2) || (f==5 && variant==0)) && o.pos.w>.2)
                {
                    // A pocket of shade behind the silhouette, in metre space.
                    // Keep nearby blades and the contact surface in front.
                    float4 root=mul(_HabitatVP,float4(_TrailRoot.xyz,1));
                    if(root.w>1.7 && root.w<30)
                    {
                        float2 local=(viewport(o.pos)-viewport(root))*float2(_Lens.x,1)*root.w/(.586*_TrailRoot.w);
                        float2 centre=f==5 ? float2(0,.33) : float2(-.033,.46);
                        float2 taper=(local-centre)*(f==5?float2(1.38,1.71):float2(1.63,1.27));
                        float shade=exp(-2.1*dot(taper,taper));
                        if(f==0 && variant==0)
                        {
                            float2 crown=(local-float2(.15,.733))*float2(2.85,2.58);
                            shade=max(shade,exp(-dot(crown,crown)));
                        }
                        float soft=(f==0 && variant==0)
                            ? smoothstep(7.5,9.5,_Vista.w)*smoothstep(4.9,7.2,root.w)*(1-smoothstep(15,22,root.w))
                            : smoothstep(2.1,4.9,root.w)*(1-smoothstep(15,27,root.w));
                        o.ink.a*=1-.94*shade*soft*smoothstep(.0,.29,local.y);
                    }
                }
                if(_SceneryOnly<.5 && f==1 && variant==0 && _Vista.z>.5)
                {
                    float present=WhaleVisibility(_Vista.w);
                    // Clear the reef first, then the rays, then leave open water.
                    float reef=1-smoothstep(7.02,8.95,_Vista.w);
                    if(kind==27 || kind==15) o.ink.a*=1-smoothstep(7.9,9.06,_Vista.w);
                    if(kind==16 || (kind==31 && g.behaviour.y>=24))
                        o.ink.a*=1-smoothstep(8.24,9.23,_Vista.w);
                    if(kind==8 || kind==7 || (kind==31 && g.behaviour.y==9))
                        o.ink.a*=max(reef,.69*smoothstep(21.5,24.3,_Vista.w));
                    if(present>0 && o.pos.w>.1)
                    {
                        float2 uv=viewport(o.pos);
                        float shade=WhaleShadow(uv,_Lens.x,WhalePath(_Vista.w,t),WhaleBeat(_Vista.w,t));
                        o.ink.a*=1-.997*present*shade;
                    }
                }
                if(f==1 && variant==1 && _Vista.z>.5 && (kind==16 || (kind==31 && g.behaviour.y>=24)))
                    o.ink.a*=1-smoothstep(7,8.45,_Vista.w)+smoothstep(19.9,21.4,_Vista.w);
                if(_SceneryOnly<.5 && f==1 && _Vista.z>.5 && o.pos.w>.1 && (variant==1 || (variant==0 && _Vista.w>17.3)))
                {
                    float2 v=viewport(o.pos);
                    float2 metric=float2(_Lens.x,1);
                    if(variant==0)
                    {
                        float4 turtle=TurtlePath(_Vista.w,t);
                        float2 q=(v-turtle.xy)*metric/turtle.z;
                        float2 shell=(q-float2(0,.048))*float2(1.78,3.31);
                        o.ink.a*=1-.96*turtle.w*(1-smoothstep(.44,1.29,length(shell)));
                    }
                    float4 jelly=JellyPath(_Vista.w,t,variant==0);
                    float2 local=(v-jelly.xy)*metric/jelly.z;
                    float dome=length((local-float2(0,.241))*float2(2.46,3.14));
                    float trails=length((local+float2(.028,.082))*float2(2.91,1.98));
                    float veil=1-smoothstep(.47,1.24,min(dome,trails));
                    o.ink.a*=1-.957*jelly.w*veil;
                }
                o.corner = corners[index];
                return o;
            }
            ENDCG
        }
        // A low, luminous atmosphere behind the grains. The daylight disc,
        // moon and ring planet use the same projection as their point clouds.
        Pass
        {
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex plane
            #pragma fragment sky
            #include "UnityCG.cginc"
            float4x4 _HabitatVP;
            float4 _Lens, _Formation, _Vista, _RingGlobe;
            float3 _CloudLuminary;
            float4 _Look;
            struct Sheet {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
            Sheet plane(uint index:SV_VertexID)
            {
                Sheet o;
                o.uv=float2((index<<1)&2,index&2);
                o.pos=float4(2*o.uv-1,0,1);
                #if UNITY_UV_STARTS_AT_TOP
                    o.pos.y=-o.pos.y;
                #endif
                return o;
            }
            float2 at(float3 p)
            {
                float4 v=mul(_HabitatVP,float4(p,1));
                #if UNITY_UV_STARTS_AT_TOP
                    v.y=-v.y;
                #endif
                return .5*float2(_Lens.x,1)*v.xy/max(.1,v.w);
            }
            float hashCell(float2 cell)
            {
                float3 d=frac(cell.xyx*float3(.1031,.1030,.0973));
                d+=dot(d,d.yzx+33.33);
                return frac((d.x+d.y)*d.z);
            }
            float folds(float2 p)
            {
                float2 q=floor(p), u=frac(p);
                u=u*u*(3-2*u);
                return lerp(lerp(hashCell(q),hashCell(q+float2(1,0)),u.x),
                    lerp(hashCell(q+float2(0,1)),hashCell(q+1),u.x),u.y);
            }
            float gauze(float2 p)
            {
                float m=folds(p);
                m+=.47*folds(p*2.48+8.7);
                m+=.21*folds(p*5.26-4.3);
                return m*.595;
            }
            float column(float2 p,float t)
            {
                float along=p.x/max(.32,.56-.51*p.y);
                float veil=gauze(float2(8*along+.14*t,.44*p.y+.18*t));
                float slots=folds(float2(43*along-.21*t,.22*t));
                return (.28+.72*slots)*veil*veil;
            }
            float4 sky(Sheet i):SV_Target
            {
                float f=_Vista.x, v=_Vista.y, t=_Lens.z;
                float2 p=(i.uv-.5)*float2(_Lens.x,1);
                float2 q=p;
                float3 glow=0;
                float veil=gauze(p*float2(3.5,6.2)+float2(-.066*t,.023*t));
                if(f==0)
                {
                    // A canopy opening projected with the camera. Filter on
                    // the angle from the opening to keep the beams continuous.
                    q-=at(float3(v==1?-31:26,v==2?54:48,182));
                    float fall=max(0,.065-q.y);
                    float slope=(q.x+(v==1?-.36:.33)*fall)/(.19+fall);
                    float gaps=folds(float2(4.7*slope+.055*t,.23+.074*t));
                    float slits=folds(float2(19*slope+.16*t,.7+.25*fall+.037*t));
                    float beam=smoothstep(.0,.13,fall)*exp(-2.76*slope*slope-1.63*fall);
                    beam*=(.22+.78*smoothstep(.17,.83,gaps))*(.53+.47*slits);
                    float3 sun=v==1?float3(.74,1,.90):float3(1,.93,.67);
                    glow=sun*(.21*exp(-5.6*length(q))+.57*beam*(.77+.43*veil));
                    glow+=float3(.29,.63,.56)*(.045+.15*veil)*exp(-length(p*float2(2.6,8)));
                }
                else if(f==1 && v<2)
                {
                    q-=at(float3(v==0?22:-39,81,185));
                    float strands=column(q,t);
                    float3 sea=lerp(float3(.20,.39,1),v==0?float3(.14,.97,1):float3(.16,1,.73),
                        smoothstep(-.66,.04,q.y+.13*veil));
                    float2 lens=p-float2(.047+.046*sin(.19*t),.391+.018*cos(.5*t));
                    float path=lens.x/(.37-lens.y);
                    float streak=folds(float2(28*path+.3*sin(.84*t+9*path),.28*t));
                    float beam=folds(float2(97*path+.43*sin(.35*t+14*path),.22*t));
                    float sun=length(lens*float2(1.7,2.9));
                    float shaft=saturate(.48+.48*streak+.33*beam)*exp(-1.68*abs(path))*
                        smoothstep(-.55,-.08,lens.y)*(1-smoothstep(.0,.15,lens.y));
                    glow=sea*(.068+exp(-1.9*length(q))*(.178+.38*strands+.074*veil));
                    glow+=float3(.18,.88,1)*(.18*veil+.52*shaft)*exp(-2.13*length(lens));
                    glow+=float3(1,.88,.60)*(.71*exp(-14*sun)+.34*exp(-4.7*sun)*streak);
                    glow+=float3(.018,.24,.45)*exp(-6.7*abs(p.y+.34-.058*sin(9*p.x+.29*t)))*(.35+.65*veil);
                }
                else if(f==2)
                {
                    // A second, closer fold slips across the distant galactic plane.
                    float2 w=p+float2(.014*t,.047*sin(4.8*p.x-.12*t));
                    float dust=gauze(w*float2(5.2,8.6)+3.1*veil);
                    float ribbon=p.y-.31*p.x+.143*sin(3.74*p.x+.11*t)+.21-.18*dust;
                    float halo=exp(-5.8*abs(ribbon))*(.16+.84*veil);
                    float fringe=exp(-18*abs(ribbon+.073*dust))*dust*dust;
                    float3 silk=lerp(float3(.18,.60,.88),float3(.66,.33,.87),saturate(.5+p.x+.22*dust));
                    if(v==1)
                    {
                        q-=at(_RingGlobe.xyz);
                        float band=abs(q.y-.25*q.x+.12*sin(3*q.x-.04*t));
                        glow=float3(.32,.46,.82)*(.111*exp(-3.2*length(q))+.23*veil*veil*exp(-5*band));
                    }
                    else
                    {
                        float y=p.y-.32*p.x-.09*sin(3.8*p.x+.084*t)-.07;
                        glow=float3(.62,.49,1)*.31*veil*veil*exp(-4*abs(y));
                        glow+=float3(.24,.69,1)*.082*veil*exp(-6*abs(y-.17));
                    }
                    glow+=_Vista.z*silk*(.39*halo+.63*fringe);
                    glow+=_Vista.z*float3(.59,.11,.49)*.26*veil*veil*exp(-6*abs(ribbon+.15));
                    if(v==0)
                    {
                        float2 dv=p-at(float3(-14,7,145));
                        float beam=length(float2(dv.x,(dv.y-.30*dv.x)*3.4));
                        glow+=_Vista.z*float3(1,.75,.55)*(.36*exp(-41*beam)+.095*exp(-9*beam));
                    }
                    if(v==1)
                    {
                        float r=length(q);
                        float haloRadius=.5*abs(_HabitatVP[1][1])*_RingGlobe.w /
                            max(.1,mul(_HabitatVP,float4(_RingGlobe.xyz,1)).w);
                        glow+=_Vista.z*float3(.30,.72,.93)*.24*exp(-42*abs(r-haloRadius))*smoothstep(-.13,.21,q.y-q.x);
                    }
                }
                else if(f==3)
                {
                    q-=v==0?at(float3(-38,26,179)):at(_CloudLuminary);
                    float3 tint=v==1 ? float3(1,.65,.34) : v==0 ? float3(.67,.78,1) : float3(.39,.67,1);
                    float fall=max(.013,-q.y);
                    float slope=(q.x-.13*fall)/(.078+fall);
                    float aperture=folds(float2(slope*5.6+.068*t,.7));
                    float ray=folds(float2(31*slope+.20*t,.9+.29*fall));
                    float shafts=(.23+.77*ray)*aperture*aperture*smoothstep(.01,.16,fall);
                    float scatter=exp(-1.47*abs(slope)-2.9*fall)*(.73+.59*veil);
                    float dusk=v==2?.36:v==1?1:.58;
                    glow=tint*((.21+.09*veil)*exp(-3.3*length(q))+.08*veil*exp(-abs(p.y)*5));
                    glow+=lerp(tint,float3(1,.93,.86),.39)*dusk*scatter*(.13+1.29*shafts);
                    if(v!=0) glow+=tint*((v==1?.52:.31)*exp(-19*length(q)));
                    glow+=_Vista.z*(v==1?float3(.92,.28,.32):float3(.43,.26,.81))*
                        exp(-5.3*abs(p.y+.14*p.x+.15))*veil*.12;
                }
                else if(f==4)
                {
                    float3 tint=v==0?float3(.61,.43,1):v==1?float3(1,.76,.51):float3(.37,.87,.91);
                    float2 r=float2(p.x,.86*p.y+.027);
                    float bands=column(float2(p.x-.08,p.y-.6),t);
                    glow=tint*exp(-length(r*float2(2.91,4.8)))*(.085+.11*veil+.24*bands);
                    glow+=tint*exp(-abs(p.y+.066)*12)*.032*veil;
                }
                else
                {
                    bool coast=f==1;
                    float2 sunset=coast?float2(.24-.094*(_Look.x-.5),.24+.065*(_Look.y-.5))*lerp(1,.62,_Vista.z)
                        :at(float3(v==1?-19:44,v==1?41:25,183));
                    q-=sunset;
                    float3 tint=coast?float3(.97,.69,.52):v==2?float3(.89,.59,.88):float3(1,.79,.51);
                    float horizon=coast ? .142*lerp(1,.62,_Vista.z) : sunset.y-.108;
                    float h=p.y-horizon;
                    float fog=exp(-5.1*abs(h)-.93*abs(q.x));
                    glow=tint*(.065+.165*veil)*fog;
                    float filament=gauze(float2(3*q.x-.054*t,52*q.y+.17*sin(6*p.x+.41*t)));
                    glow+=float3(1,.74,.58)*.17*pow(filament,3)*exp(-abs(6*q.y));
                    glow+=float3(.26,.45,.67)*.082*exp(-abs(5*h))*veil;
                    glow+=tint*exp(-10*length(q))*.19;
                    // Far ridges consist of pinpricks, with sky showing
                    // through the eroded edges. The shore reflects the light.
                    float hill=.064*folds(float2(5*q.x,4))+.021*folds(float2(17*q.x,5));
                    float2 grain=i.uv*_Lens.y*float2(_Lens.x,1);
                    float coin=hashCell(floor(grain.xy*.85));
                    glow*=.63+.37*smoothstep(hill-.008,hill+.003,h);
                    float crest=exp(-105*abs(h-hill));
                    glow+=.227*crest*tint*smoothstep(.73,1,coin);
                    float disc=length(q);
                    float core=coast?.034:v==1?.024:.021;
                    float veilSun=.72+.28*cos(187*q.y+.7*t+7*veil);
                    float skyDust=pow(hashCell(floor((q+.5)*_Lens.y*.62)),155);
                    glow+=float3(.94,.88,.73)*skyDust*smoothstep(.07,.25,h)*(.18+.13*sin(35*q.x+.85*t));
                    if(!coast && v==2)
                    {
                        float wave=q.y+.056*sin(4.8*q.x+.11*t);
                        glow+=float3(.53,.44,.92)*veil*.15*exp(-abs(8*wave));
                        veilSun*=.15;
                    }
                    glow+=tint*veilSun*(.74*exp(-58*disc)+(.22+.75*coin)*(1-smoothstep(core-.002,core+.002,disc)));
                    if(coast)
                    {
                        glow+=float3(1,.43,.29)*exp(-4.3*disc)*(.18+.35*veil);
                        glow+=float3(.74,.38,.72)*.13*veil*exp(-8*abs(h-.13-.05*sin(7*p.x+.12*t)));
                        glow+=float3(.05,.24,.41)*exp(-7*abs(h+.22))*(.2+.44*veil);
                    }
                    if(coast && h<0)
                    {
                        float water=folds(float2(18*p.x+sin(.73*t),420*h+.64*t));
                        float reflection=exp(-5.25*abs(h))*exp(-10*abs(q.x-.15*water+.07));
                        glow+=tint*(.085+1.37*smoothstep(.47,1,water)*coin)*reflection;
                    }
                }
                float alpha=_Formation.w*smoothstep(.13,.93,_Formation.x)*(1-smoothstep(.00,5.0,_Lens.w));
                if(f==0 || f==4)
                {
                    float bank=exp(-6.3*abs(p.y+.14+.046*sin(5*p.x+.27*t)));
                    float3 air=f==0?float3(.05,.41,.36):v==1?float3(.64,.32,.18):float3(.20,.43,.83);
                    glow+=air*bank*(.22+.38*veil)*(f==0?.46:.76)+air*.05*veil;
                }
                else if(f==2 || f==3 || f==5)
                {
                    float dusk=exp(-7*abs(p.y-.018+.09*sin(4*p.x+.13*t)));
                    float3 hue=f==2 ? float3(.28,.34,.82) : f==3 && v!=1 ?
                        float3(.54,.41,.91) : float3(.97,.39,.24);
                    glow+=hue*(.033+.23*dusk)*veil;
                }
                glow*=.90+.24*veil;
                #ifndef UNITY_COLORSPACE_GAMMA
                    glow=GammaToLinearSpace(glow);
                #endif
                return float4(glow,alpha);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex specimen
            #pragma fragment stipple
            #include "UnityCG.cginc"
            #include "FlowFinalApparition.hlsl"
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex crest
            #pragma fragment refractPoint
            #include "UnityCG.cginc"
            #include "FlowFinalSurf.hlsl"
            ENDCG
        }
        Pass
        {
            // The first strips put the water in shadow under the boat.
            // The remaining instances add luminous, individually lit grains.
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex sailGrain
            #pragma fragment sailLight
            #include "UnityCG.cginc"
            #include "FlowFinalSail.hlsl"
            ENDCG
        }
    }
    Fallback Off
}
