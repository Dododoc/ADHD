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
            #define FLOWFINAL_FILTER_GRAINS 1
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
            float _CurrentOn, _SceneryOnly, _TrailLight;
            float4 _Vista, _TideEye, _TrailRoot;
            // Pigments attach to pigment grains in metres. Adjacent banks can
            // carry different hues without a screen-wide colour wash.
            float3 mineral(float3 ink,float3 pos,float family,float variant,float kind,float mode,float z)
            {
                float l=dot(ink,float3(.27,.62,.11));
                // The artwork already carries its own pigments. Leave the
                // brightest grains pearly even when several banks overlap.
                float chroma=family==3 && variant<2 ? .74 : family==5 ? .88 : 1.05;
                float3 pigment=max(0,lerp(l.xxx,ink,chroma));
                float depth=smoothstep(3,29,z);
                float group=.5+.5*sin(.43*pos.x+.16*pos.z+1.8*sin(.53*pos.y+.096*pos.z));
                float3 hue;
                if(family==0)
                {
                    // Keep the floor in cooler half-light. Warm tips belong to the canopy.
                    hue=lerp(float3(.49,.97,.87),float3(1.17,.95,.57),smoothstep(.23,.90,group));
                    if(kind==0 || (kind==25 && mode==0))
                        hue=lerp(float3(.51,.86,.81),float3(1.08,.94,.66),group);
                    if(kind==3) hue=lerp(float3(.94,.91,.82),float3(1.02,.94,.76),group);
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
                    hue=variant==1 ? lerp(float3(.81,.93,1.08),float3(1.05,1.01,.91),group):
                        variant==0 ? lerp(float3(.70,.88,1.10),float3(1.08,1.01,.92),group):
                        lerp(float3(.47,.87,1.19),float3(.89,.68,1.14),group);
                    if(kind==31 && mode==15) hue=float3(1.12,.87,.64);
                }
                else if(family==4)
                {
                    hue=variant==1 ? lerp(float3(.58,.89,1.08),float3(1.12,.83,.62),group):
                        lerp(float3(.27,1.11,1.32),float3(1.08,.37,1.29),group*(variant==2?.56:1));
                }
                else
                {
                    hue=variant==2 ? lerp(float3(1.31,.51,.76),float3(.69,.57,1.24),group):
                        lerp(float3(1.26,.75,.28),float3(1.22,.98,.75),group);
                    if(kind==6 || kind==21 || (kind==25 && variant==1)) hue=float3(.32,.96,1.24);
                    if(ink.g>ink.r && kind==1) hue=float3(.90,1.01,.87);
                    if(variant==2 && (kind==0 || kind==25)) hue=lerp(float3(.51,1,.93),float3(1,.92,.66),group);
                }
                // Preserve pearl tips, while bringing out the colour in the body.
                float shine=smoothstep(.72,1,l);
                float3 dye=lerp(hue,1,.12+.53*shine);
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
                    else if(kind<=29) TideMotion(g,t,eye,_TideEye.z,p,light);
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
                        if(f==0 && (kind==3 || kind==4))
                        {
                            // ProjectGrain adds a second wind response per fleck.
                            // Dampen that one so the crown follows the supporting
                            // bough, with just a little more give at the tips.
                            float canopy=smoothstep(-.78,5.75,p.y);
                            float pace=saturate(_Formation.z);
                            float lag=.23*p.y+.22*p.z+.34*p.x-.84*t;
                            float gust=.68*front+.32*sin(lag+.39*front);
                            float sway=(.070+.15*pace)*canopy*(gust+.20);
                            p+=float3(sway,-.31*sway*sway,.058*canopy*cos(lag));
                            g.behaviour.y*=kind==3 ? .20*canopy : .37;
                            light*=.92-.13*glint;
                            if(kind==4)
                            {
                                float ripple=sin(1.73*p.x+.88*p.z+.87*p.y-1.17*t+.79*gust);
                                float tip=canopy*(.014+.029*pace)*ripple;
                                p+=float3(tip,-tip*gust,.49*tip);
                                light*=.91+.46*smoothstep(.24,.99,ripple);
                                // The optical canopy contains very bright yellow
                                // tips. Leave warm flecks at sunlit edges only.
                                float luma=dot(g.ink.rgb,float3(.24,.66,.10));
                                g.ink.rgb=lerp(g.ink.rgb,luma*float3(.96,1,.79),.23-.14*glint);
                            }
                        }
                        // Soft pools of light on the ground. Slope the footprint in
                        // world space so it remains attached when the viewer advances.
                        if(f==0 && (kind==0 || kind==3 || kind==4))
                        {
                            float2 ground=p.xz+float2(variant==1?-.36:.33,.12)*p.y;
                            float dapple=sin(1.38*ground.x+.67*ground.y+.18*t)+
                                .72*sin(2.17*ground.y-.94*ground.x+.34*t+.6*front);
                            float through=smoothstep(.27,1.53,dapple+.21*sin(5.2*ground.x+.54*t));
                            light*=.92+.49*through;
                            g.ink.rgb=lerp(g.ink.rgb,g.ink.rgb*float3(1.12,1.06,.89),through);
                        }
                        if(f==5 && variant==2)
                        {
                            if(kind==0) light*=1.82+.62*glint;
                            if(kind==1) light*=lerp(.51,.88,smoothstep(1.5,5.8,z));
                        }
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
                    else if(f==3 && kind==10 && g.behaviour.y==.125)
                    {
                        // Convective cells drift as a whole. Keep their reach
                        // layer while suppressing per-grain wind and lift.
                        float phase=g.behaviour.w+.087*t;
                        float roll=sin(.35*p.x+.27*p.z+phase);
                        g.position.xy+=float2(.14*sin(phase)+.026*roll,.052*cos(phase)+.021*roll);
                        g.behaviour.x-=10;
                        light*=smoothstep(2.7,6.3,z)*(1-smoothstep(18,48,z));
                        light*=1.07+.045*roll;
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
                    // The authored falling blades (20) already move as a whole in
                    // ProjectGrain. A separate seed-dependent offset tears them.
                    float freeGrain=(kind==5 || kind==9 || (kind==20 && f!=0) || (kind==28 && mode<0)) ? 1 :
                        (kind==11 || kind==10 || kind==18 || (kind==30 && mode<0)) ? .53 :
                        (kind==31 && (mode==7 || mode==10 || mode==31)) ? .76 : 0;
                    if(f==3 && kind==10 && mode==.125) freeGrain=0;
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
                if(_Vista.z>.5 && (f==4 || (f==1 && variant<2)))
                {
                    float pearl=dot(g.ink.rgb,float3(.22,.69,.09));
                    g.ink.rgb=lerp(pearl.xxx,g.ink.rgb,f==4 ? .74 : .80);
                }
                if(_SceneryOnly>.5 && f==0 && variant==0)
                {
                    // Keep the existing low bank behind the fine ground cover.
                    if((kind==0 || kind==25) && g.ellipse.x>0)
                    {
                        g.ellipse.xy*=lerp(1,.62,_TrailLight);
                        g.ink.w*=1-.44*_TrailLight;
                    }
                    if(kind==3 || kind==4)
                    {
                        g.ink.w*=1+.42*_TrailLight;
                        if(g.ellipse.x>0) g.ellipse.xy*=1-.19*_TrailLight;
                    }
                }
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
                        o.ink.a*=1-smoothstep(7.38,9.13,_Vista.w);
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
                    o.ink.a*=1-smoothstep(6.85,9.12,_Vista.w)+smoothstep(18.7,21.8,_Vista.w);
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
            float _SceneryOnly, _TrailLight;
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
                    q-=at(float3(v==1?-46:52,v==2?83:78,182));
                    float fall=max(0,.065-q.y);
                    float slope=(q.x+(v==1?-.36:.33)*fall)/(.19+fall);
                    // The upper edge of a shaft stays at the skylight.
                    // Gradually sweep its foot, exposing a finer veil of
                    // sunlight through the gaps in the moving branches.
                    float canopy=.64*sin(.51*t)+.36*sin(1.18*t+.89);
                    slope+=_SceneryOnly*.087*canopy*smoothstep(0,.54,fall);
                    float gaps=folds(float2(4.7*slope+.055*t,.23+.074*t));
                    float slits=folds(float2(19*slope+.16*t,.7+.25*fall+.037*t));
                    float beam=smoothstep(.0,.10,fall)*exp(-2.55*slope*slope-1.57*fall);
                    beam*=(.22+.78*smoothstep(.17,.83,gaps))*(.53+.47*slits);
                    if(_SceneryOnly>.5)
                    {
                        float veilEdge=folds(float2(37*slope-.39*t+.47*canopy,.17*t));
                        beam*=.76+.85*veilEdge+.17*canopy;
                        if(v==0) beam*=lerp(1,smoothstep(-.44,.13,p.y),_TrailLight);
                    }
                    float3 sun=v==1?float3(.74,1,.90):float3(1,.93,.67);
                    // The visible break in the canopy is a luminous veil, with no
                    // particle source. Narrow shafts split as they descend.
                    float split=folds(float2(slope*39+.30*canopy,.06*t));
                    float broken=folds(float2(9.2*slope-.083*t,1.7*fall+.17*canopy));
                    float shafts=beam*(.42+.42*split+.54*broken);
                    float opening=exp(-length(q*float2(12,16)));
                    glow=sun*(.19*exp(-4.9*length(q))+.63*shafts*(.72+.43*veil)
                        +(.19+.24*veil)*opening);
                    glow+=float3(.33,.54,.49)*.17*exp(-length(p*float2(3.9,5.7)))*(.5+veil);
                    glow+=float3(.29,.63,.56)*(.045+.15*veil)*exp(-length(p*float2(2.6,8)));
                }
                else if(f==1 && v<2)
                {
                    q-=at(float3(v==0?22:-39,81,185));
                    float strands=column(q,t);
                    float3 sea=lerp(float3(.20,.39,1),v==0?float3(.14,.97,1):float3(.16,1,.73),
                        smoothstep(-.66,.04,q.y+.13*veil));
                    float2 lens=p-float2((v==0?.064:-.105)+.032*sin(.19*t),.397+.012*cos(.47*t));
                    float path=lens.x/(.37-lens.y);
                    float streak=folds(float2(28*path+.3*sin(.84*t+9*path),.28*t));
                    float beam=folds(float2(97*path+.43*sin(.35*t+14*path),.22*t));
                    float sun=length(lens*float2(1.7,2.9));
                    float shaft=saturate(.48+.48*streak+.33*beam)*exp(-1.68*abs(path))*
                        smoothstep(-.55,-.08,lens.y)*(1-smoothstep(.0,.15,lens.y));
                    glow=sea*(.068+exp(-1.9*length(q))*(.178+.38*strands+.074*veil));
                    glow+=float3(.39,.85,.97)*(.13*veil+.49*shaft)*exp(-2.13*length(lens));
                    glow+=float3(1,.97,.87)*(.64*exp(-14*sun)+.36*exp(-4.7*sun)*streak);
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
                    // Cool diffuse skylight in shadow, direct ivory at the
                    // opening and in the shafts that actually see the sun.
                    float3 tint=v==1 ? float3(.60,.73,.91) : v==0 ? float3(.63,.81,.98) : float3(.39,.67,1);
                    float3 direct=v==1 ? float3(1,.86,.59) : tint;
                    float fall=max(.013,-q.y);
                    float slope=(q.x-.13*fall)/(.078+fall);
                    float aperture=folds(float2(slope*5.6+.068*t,.7));
                    float ray=folds(float2(31*slope+.20*t,.9+.29*fall));
                    float shafts=(.23+.77*ray)*aperture*aperture*smoothstep(.01,.16,fall);
                    float scatter=exp(-1.47*abs(slope)-2.9*fall)*(.73+.59*veil)*(1-smoothstep(.0,.066,q.y));
                    float dusk=v==2?.36:v==1?1:.58;
                    glow=tint*((.21+.09*veil)*exp(-3.3*length(q))+.08*veil*exp(-abs(p.y)*5));
                    glow+=lerp(direct,float3(1,.93,.86),.39)*dusk*scatter*(.13+1.29*shafts);
                    if(v!=0) glow+=direct*((v==1?.52:.31)*exp(-19*length(q)));
                    if(v==1)
                    {
                        // Local aureole. Keep the undersides of the banks cool.
                        float halo=exp(-7.4*length(q*float2(1.13,1.48)));
                        glow+=float3(1,.80,.41)*(.35+.18*veil)*halo;
                    }
                    glow+=_Vista.z*(v==1?float3(.47,.57,.74):v==0?float3(.61,.74,.90):float3(.43,.26,.81))*
                        exp(-5.3*abs(p.y+.14*p.x+.15))*veil*.12;
                }
                else if(f==4)
                {
                    float3 tint=v==0?float3(.61,.43,1):v==1?float3(1,.76,.51):float3(.37,.87,.91);
                    float2 r=float2(p.x,.86*p.y+.027);
                    float bands=column(float2(p.x-.08,p.y-.6),t);
                    glow=tint*exp(-length(r*float2(2.91,4.8)))*(.085+.11*veil+.24*bands);
                    glow+=tint*exp(-abs(p.y+.066)*12)*.032*veil;
                    if(v==2)
                    {
                        float2 spring=p-at(float3(0,-1.3,132));
                        glow+=float3(.42,.94,1)*(.13+.16*veil)*exp(-length(spring*float2(9,19)));
                    }
                }
                else
                {
                    bool coast=f==1;
                    float2 sunset=coast?float2(.24-.094*(_Look.x-.5),.24+.065*(_Look.y-.5))*lerp(1,.62,_Vista.z)
                        :at(float3(v==1?-19:44,v==1?41:25,183));
                    float dip=coast ? .58*(tan(.177426)-tan(.177426-.523599*_Look.w)) : 0;
                    sunset.y-=dip;
                    q-=sunset;
                    float3 tint=coast?float3(.97,.69,.52):v==2?float3(.89,.59,.88):float3(1,.79,.51);
                    float horizon=coast ? .142*lerp(1,.62,_Vista.z)-dip : sunset.y-.108;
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
                    if(!coast)
                    {
                        // A diffuse horizon behind the dots separates near stems
                        // from the far hills without adding a solid sky plane.
                        float ridge=h-.02-.049*sin(5.1*p.x+.9)-.032*sin(9.7*p.x-.43);
                        float3 mist=v==2?float3(.71,.61,.86):float3(.55,.69,.78);
                        glow+=mist*(.08+.15*veil)*exp(-abs(6.8*ridge));
                        glow+=tint*.088*exp(-length(q*float2(3.9,7.3)));
                        float bank=ridge+.017*folds(float2(p.x*17,2));
                        float roll=h+.051+.037*sin(7*p.x-.9)+.016*sin(15*p.x);
                        float mistDots=pow(coin,8);
                        glow+=mistDots*(mist*.42*exp(-84*abs(bank))+tint*.54*exp(-80*abs(roll)));
                    }
                    glow*=.63+.37*smoothstep(hill-.008,hill+.003,h);
                    float crest=exp(-105*abs(h-hill));
                    glow+=.227*crest*tint*smoothstep(.73,1,coin);
                    float disc=length(q);
                    float core=coast?.034:v==1?.024:.021;
                    float veilSun=.72+.28*cos(187*q.y+.7*t+7*veil);
                    // Distant specks should stay stable as the sun moves across the wall.
                    float skyDust=pow(hashCell(floor((p+.5)*_Lens.y*.62)),155);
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
                        glow+=float3(1,.59,.40)*exp(-4.8*disc)*(.18+.33*veil);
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
                    float3 air=f==0?float3(.05,.41,.36):v==1?float3(.42,.38,.42):float3(.20,.43,.83);
                    glow+=air*bank*(.22+.38*veil)*(f==0?.46:.76)+air*.05*veil;
                }
                else if(f==2 || f==3 || f==5)
                {
                    float dusk=exp(-7*abs(p.y-.018+.09*sin(4*p.x+.13*t)));
                    float3 hue=f==2 ? float3(.32,.38,.76) : f==5 ? float3(.76,.54,.37) :
                        v==1 ? float3(.40,.50,.68) : v==0 ? float3(.42,.64,.83) : float3(.52,.48,.86);
                    glow+=hue*(.033+.23*dusk)*veil;
                }
                glow*=.90+.24*veil;
                if(f==4 || (f==1 && v<2))
                    glow=lerp(dot(glow,float3(.22,.69,.09)).xxx,glow,.78)*.94;
                else
                    glow=lerp(dot(glow,float3(.22,.69,.09)).xxx,glow,f==0?.94:.87);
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
        Pass
        {
            // Recycle a small volume around the lens. Depth fades hide both
            // ends of the volume. Weather and camera travel have separate clocks.
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex wander
            #pragma fragment fleck
            #include "UnityCG.cginc"
            float4x4 _HabitatVP;
            float4 _Lens, _Formation, _Vista, _AirEye, _Walk, _Look;
            float4 _LateralCurve;
            float3 _Reach;
            float _TrailLight;
            struct Drift
            {
                float4 pos:SV_POSITION;
                float2 uv:TEXCOORD0;
                float4 ink:TEXCOORD1;
                float2 focus:TEXCOORD2;
            };
            float seedAir(float i)
            {
                float3 p=frac(i*float3(.1031,.11369,.13787));
                p+=dot(p,p.yzx+19.19);
                return frac((p.x+p.y)*p.z);
            }
            // A blade is 96 grains, each projected separately. All grains on a
            // blade move around a shared stem in metres, including through a roll.
            Drift leafGrain(uint k,uint n)
            {
                uint j=n%96;
                float blade=n/96u;
                float id=blade+_Vista.y*67;
                float a=seedAir(id+11),b=seedAir(id+43),c=seedAir(id+121);
                float d=seedAir(id+251),e=seedAir(id+345);
                float t=_Lens.z;
                float pace=saturate(_Formation.z);
                // Stratify depth and fall times. Respawn out of focus, with
                // independent wind clocks even when the camera slows to a crawl.
                float band=frac((blade+d)/48.-_AirEye.z/16.);
                float depth=2.2+16*band;
                float life=frac(.618034*blade+.19*b+t*(.064+.042*c));
                float span=7.1+4.5*b;
                float z=_AirEye.z+depth;
                float x=(a-.5)*14.;
                float front=.38*x+.21*z-.74*t;
                float wind=sin(front+.58*sin(.19*z+.46*x+.17*t));
                float phase=t*(1.28+.53*e)+6.283*a+.41*wind;
                float swoop=sin(phase), bank=cos(phase);
                float glide=sin(3.14159*life);
                x+=glide*((.67+.61*pace)*wind+.61*swoop)+(life-.5)*(.92+1.12*pace);
                float y=span*(1-life)-1.92+glide*(.18*swoop*swoop+.084*sin(phase*.61));
                z+=glide*(.56*bank+.24*cos(front));
                float3 base=float3(x,y,z);

                // Pale central vein, interrupted rim and three pairs of veins.
                float seed=seedAir(n+47.5);
                float u, across;
                if(j<17) { u=(j+seed*.55)/17.; across=0; }
                else if(j<57) { u=(floor((j-17)/2.)+.18+.55*seed)/20.; across=(j%2)?1:-1; }
                else if(j<81)
                {
                    float s=((j-57)%4+.40+.49*seed)*.25;
                    u=.19+.21*floor((j-57)/8.)+.168*s;
                    across=(((j-57)/4)%2)?s:-s;
                }
                else { u=seed; across=2*seedAir(n+147)-1; }
                float breadth=sin(3.14159*u);
                float width=(.20+.105*e)*breadth*(1.26-.62*u);
                float3 bladePos=float3(across*width+.063*breadth,u-.5,
                    .113*breadth-.124*abs(across)*breadth+.067*across*(u-.5));
                float roll=.61*phase+4.5*d+.41*bank;
                float pitch=.38+.39*sin(phase*.69)+.22*wind;
                float angle=.83*bank+.32*wind+6.283*b;
                float sr,cr,sp,cp,sa,ca;
                sincos(roll,sr,cr);
                sincos(pitch,sp,cp);
                sincos(angle,sa,ca);
                bladePos.xz=float2(cr*bladePos.x-sr*bladePos.z,sr*bladePos.x+cr*bladePos.z);
                bladePos.yz=float2(cp*bladePos.y-sp*bladePos.z,sp*bladePos.y+cp*bladePos.z);
                bladePos.xy=float2(ca*bladePos.x-sa*bladePos.y,sa*bladePos.x+ca*bladePos.y);
                float size=.163+.163*d;
                float4 clipPos=mul(_HabitatVP,float4(base+size*bladePos,1));
                float2 q=float2(k==1||k==2||k==4?1:-1,k==2||k==4||k==5?1:-1);
                float sharp=smoothstep(2.6,5.4,depth);
                float radius=(.97+.70*seed+.47*(1-sharp))*(_Lens.y/1440);
                float coverage=min(1,radius/1.46);
                radius=max(1.46,radius);
                clipPos.xy+=q*radius*2*clipPos.w/(_Lens.y*float2(_Lens.x,1));
                float alpha=smoothstep(0,.10,band)*(1-smoothstep(.82,1,band));
                alpha*=smoothstep(.01,.16,life)*(1-smoothstep(.81,1,life));
                alpha*=_Formation.w*smoothstep(.43,.98,_Formation.x)*(1-smoothstep(0,3,_Lens.w));
                // A blade seen edge-on catches less light. Also compensate for
                // grains that converge into a single pixel in the distance.
                float face=abs(cr*cp);
                float sight=saturate(size*27/max(1,clipPos.w));
                float flank=smoothstep(.13,.67,abs(clipPos.x/max(.1,clipPos.w)));
                alpha*=(.32+.68*face)*(.29+.71*sharp)*(.34+.66*flank)*sight;
                alpha*=(.64+.29*wind+.22*seed)*(j<17?1.24:j<57?.93:.73);
                float3 hue=lerp(float3(.43,.73,.44),float3(1,.77,.31),smoothstep(.16,.88,e));
                Drift o;
                o.pos=clipPos;
                o.uv=q;
                o.ink=float4(lerp(hue,float3(1,.94,.68),j<17?.31:.07),alpha*coverage*coverage);
                o.focus=float2(1-sharp,radius);
                return o;
            }
            // World-space continuation of SurveyPointField.Floor. Recycle
            // behind the camera, never in the middle of the visible road.
            Drift footpath(uint k,uint n)
            {
                bool plant=n>=24576u;
                float id=plant ? (n-24576u)/(7u*128u) : n;
                float a=seedAir(id+3.14),b=seedAir(id+21.97),c=seedAir(id+47.17);
                float anchor=plant ? (id+.58*a)/12. : a;
                float z=_AirEye.z+3+18*frac(anchor-_AirEye.z/18);
                float axis=dot(_LateralCurve.xz,sin((z-_Reach.y)*_LateralCurve.yw));
                float side=plant ? (frac(id*.5)>.1?1:-1) : (b>.5?1:-1);
                float path=1.15+.21*sin(.84*z)+.075*sin(3.72*z);
                float x=abs(2*b-1);
                float offset=plant ? side*(path+.66+2.98*c)
                    : side*(n<12288u ? x*path : path+.04+4.65*x*x);
                x=axis+offset+.19*sin(.68*z);
                float y=-2.38+.24*sin(x*.51+z*.18)+.22*cos(z*.46)+.13*sin(x*.76-z*.23);
                float3 p=float3(x,y+.06*c,z);
                float lane=1-smoothstep(.71,1.14,abs(offset)/path);
                float t=_Lens.z;
                float sunPatch=.5+.5*sin(2.8*x+1.7*z+.25*t+1.35*sin(x*1.48-2.4*z));
                float3 gold=lerp(float3(.60,.32,.10),float3(1,.82,.39),c);
                float3 moss=lerp(float3(.046,.26,.15),float3(.52,.77,.21),sunPatch*c);
                float3 col=lerp(moss,gold,lane);
                float power=(.10+.77*sunPatch*sunPatch)*(.2+.8*c)*(.57+.43*lane);
                float radius=.76+1.11*c*c;
                if(plant)
                {
                    float frond=seedAir(floor(n/128.)+37.4);
                    float angle=6.283*frond+.11*sin(z+.39*t);
                    float len=.47+.84*b+.16*frond;
                    float u=(floor((n%128u)/8.)+.32+.36*seedAir(n+.61))/16;
                    float leaflet=((n%4u)+.12)/4.;
                    float blade=((n%8u)<4u?-1:1)*leaflet*sin(3.14159*u);
                    float2 forward=float2(cos(angle),sin(angle));
                    p.xz+=len*(forward*(u+.083*abs(blade))+.125*blade*float2(-forward.y,forward.x));
                    p.y+=len*(u*(1.53+.28*frond-1.21*u)+.056*abs(blade)+.035*u*sin(t+z));
                    col=lerp(float3(.09,.35,.18),float3(.77,.98,.46),u*(1-.56*leaflet));
                    power=(.15+.32*u)*(.40+.60*sunPatch);
                    radius=1.27-.32*leaflet;
                }
                float4 clipPos=mul(_HabitatVP,float4(p,1));
                float depth=z-_AirEye.z;
                float fade=smoothstep(3,5.2,depth)*(1-smoothstep(13.6,21,depth));
                float2 q=float2(k==1||k==2||k==4?1:-1,k==2||k==4||k==5?1:-1);
                float pixels=radius*clamp(7/max(1,clipPos.w),.66,1.34)*_Lens.y/720;
                // Thin ground strokes tend to vanish between scan lines first.
                float2 axes=float2(.99,plant?1:.51)*pixels;
                float2 filtered=max(1.46,axes);
                power*=axes.x*axes.y/(filtered.x*filtered.y);
                clipPos.xy+=q*filtered*2*clipPos.w/(_Lens.y*float2(_Lens.x,1));
                Drift o;
                o.pos=clipPos;
                o.uv=q;
                o.ink=float4(col,power*fade*_Formation.w*(.36+.64*_TrailLight));
                o.focus=float2(0,pixels);
                return o;
            }
            Drift wander(uint k:SV_VertexID,uint n:SV_InstanceID)
            {
                Drift o;
                float f=_Vista.x,t=_Lens.z,id=n+179*_Vista.y;
                if(f==0)
                {
                    if(n>=4608u) return footpath(k,n-4608u);
                    return leafGrain(k,n);
                }
                bool shore=f==1 && _Vista.y==2;
                bool bubble=f==1 && !shore;
                float a=seedAir(id+11), b=seedAir(id+43), c=seedAir(id+121);
                float group=bubble?floor(n/7.):id;
                float u=seedAir(group+251), v=seedAir(group+345);
                float zoom=shore?_Walk.x:_AirEye.z;
                float z=frac(u-zoom/19.+(bubble?.065*b:0));
                float depth=2.6+19*z;
                float alpha=smoothstep(0,.12,z)*(1-smoothstep(.84,1,z));
                float gust=.9*sin(.71*t+u*8)+.39*sin(t*1.31+7*v);
                float x=30*(v-.5)+gust;
                float drift=bubble?1.9:f==4?-2.2:f==5?.55:.24;
                float life=frac((bubble?(n%7+a*.68)/7.:a)+t*drift*(.8+.36*u)/40.);
                float y=(life-.5)*40+.4*cos(4*a+t);
                if(bubble)
                {
                    x+=.5*sin(.81*y+t*.52)+1.5*(b-.5)+.18*sin(2*t+17*c);
                    y+=.18*sin(2*t+33*c);
                }
                if(f==5 || f==3 || shore)
                    x+=3.6*sin(.34*t+v*25);
                if(shore) y=-.3*depth+(.5+1.6*b)*sin(life*3.14159);
                float4 clipPos=mul(_HabitatVP,float4(_AirEye.xyz+float3(x,y,depth),1));
                if(shore) clipPos=float4(1.16*x/_Lens.x,1.16*y-.63*_Look.w*depth,0,depth);
                else
                {
                    #if UNITY_UV_STARTS_AT_TOP
                        clipPos.y=-clipPos.y;
                    #endif
                }
                alpha*=smoothstep(.15,1.6,clipPos.w);
                float2 center=clipPos.xy/max(.05,clipPos.w);
                float2 q=float2(k==1||k==2||k==4?1:-1,k==2||k==4||k==5?1:-1);
                float2 offset=q;
                float radius=(.48+.81*c*c)*(bubble?.19:f==5?.141:.067);
                float3 color=lerp(float3(.32,.8,.56),float3(1,.63,.17),b);
                if(f==5)
                {
                    float angle=1.34*sin(9*a+.83*t)+.36*gust+8*b;
                    offset.x*=.12+.44*abs(cos(10*u+t*(1.1+a)));
                    offset=float2(dot(offset,float2(cos(angle),-sin(angle))),dot(offset,float2(sin(angle),cos(angle))));
                    color=lerp(float3(1,.34,.24),float3(1,.89,.47),b);
                }
                else if(bubble) color=lerp(float3(.21,.71,.98),float3(.83,1,.98),b);
                else if(shore) color=float3(1,.62,.28);
                else if(f==2) color=lerp(float3(.37,.29,1),float3(1,.75,.53),b);
                else if(f==3) color=float3(.93,.76,1);
                else {color=float3(.36,.73,1);offset.y*=2.7;}
                float blur=1-smoothstep(3,7,depth);
                float r=radius/max(.8,clipPos.w);
                float2 pos=center+offset*r*float2(1/_Lens.x,1);
                #if UNITY_UV_STARTS_AT_TOP
                    pos.y=-pos.y;
                #endif
                o.pos=float4(pos,0,1);
                o.uv=q;
                alpha*=smoothstep(0,.08,life)*(1-smoothstep(.92,1,life));
                alpha*=.5+.5*smoothstep(.15,.76,abs(center.x));
                alpha*=_Formation.w*smoothstep(.43,.98,_Formation.x)*(1-smoothstep(0,3,_Lens.w));
                o.ink=float4(color,alpha*(.66+.30*sin(28*c+t*1.4+gust*.38)));
                o.focus=float2(blur,max(.3,r*_Lens.y*.5));
                return o;
            }
            float4 fleck(Drift i):SV_Target
            {
                float2 p=i.uv;
                float d=length(p);
                float blur=i.focus.x,aa=min(.21,.78/i.focus.y)+.16*blur;
                float w=exp(-6*d*d);
                float f=_Vista.x;
                if(f==0)
                    w=pow(saturate(1-dot(p,p)),2);
                else if(f==5)
                {
                    float axis=abs(p.x-.22*(1-p.y*p.y));
                    float edge=.78*(1-p.y*p.y)-axis;
                    float shape=smoothstep(-aa,aa,edge);
                    float vein=abs(frac((p.y-axis*.53)*4+.5)-.5);
                    float grain=seedAir(dot(floor(p*float2(7,16)),float2(137,1))+3271);
                    float lines=exp(-axis*16)+.54*exp(-vein*15)+exp(-abs(edge)*19);
                    w=shape*(.058+.88*pow(grain,6)+.71*lines);
                }
                else if(f==1 && _Vista.y<2)
                {
                    float band=(d-.76)/(.041+aa);
                    float2 glint=p-float2(-.37,.54);
                    float light=exp(-dot(glint,glint)*31);
                    w=exp(-band*band)*(.31+.47*abs(p.y-p.x))+.07*exp(-5*d*d)+1.6*light;
                }
                else if(f==2) w+=.34*exp(-30*min(abs(p.x),abs(p.y))-2*d);
                return float4(i.ink.rgb,i.ink.a*lerp(w,.27*exp(-3*d*d),blur));
            }
            ENDCG
        }
    }
    Fallback Off
}
