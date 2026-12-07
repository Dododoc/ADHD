Shader "Hidden/UpperProjection/PassageSurface"
{
    SubShader{
        Tags {"Queue"="Geometry" "RenderType"="Opaque"}
        Cull Off ZWrite On
        Pass{
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Place,_Gather,_Reading;float4 _Plate;
            float4 _Space,_Walk,_Atmosphere,_Look;
            #include "HabitatMaterials.cginc"
            struct Input{float4 pos:POSITION;float3 normal:NORMAL;float2 data:TEXCOORD1;float4 col:COLOR;float4 lift:TEXCOORD2;};
            struct V{float4 pos:SV_POSITION;float3 site:TEXCOORD0;float3 loc:TEXCOORD1;float3 n:TEXCOORD2;float band:TEXCOORD3;float4 lens:TEXCOORD4;float3 col:COLOR;float flake:TEXCOORD5;float bay:TEXCOORD6;};
            float path(float z){return (sin(z*.13)+.38*sin(z*.27+.7))*_Space.y*2.9;}
            V vert(Input a){
                V o;float3 site=a.pos.xyz,p=site;
                float flake=step(15.5,a.data.y);float band=a.data.y-flake*16;
                float centre=frac((a.data.x-_Walk.x+3)/64)*64-3;
                p.z=centre+site.z-a.data.x;
                if(band==8)p.z=site.z;
                float z=p.z,worldZ=_Walk.x+z;
                p.x+=path(worldZ)-path(_Walk.x)-(path(_Walk.x+1)-path(_Walk.x))*z*.75-.046*sin(_Walk.x*2.1);
                p.y-=1.55+.03*sin(_Walk.x*4.2);
                if(band==4)p.y+=.48*sin(site.z*.59+site.x*.22-_Walk.y*1.17)+.18*sin(site.x*.78-site.z*.25+_Walk.y*.92);
                if(band==10 && (_Place==3 || _Place==17))p.y+=waveHeight(site.xz,_Walk.y);
                if(band==14)p.x+=.17*max(0,site.y+.9)*sin(site.z*.52+_Walk.y*.76);
                if(band==11)p.x+=.085*max(0,site.y)*sin(site.z*.61+site.x*.47-_Walk.y*1.1);
                if(band==2)p.x+=.083*sin(worldZ*1.3+_Walk.y*.81)*saturate(site.y/3);
                // The horizon knits first. Near banks arrive as lifted, separated strata.
                float loose=1-smoothstep(.10,.96,_Gather+.17*smoothstep(4,45,z));
                float layer=sin(a.data.x*.37+band*1.31);
                p.x+=loose*layer*(1.15+.045*max(0,z));
                p.y+=loose*((band==4?.6:1.4)*layer+.49*sin(site.x*.22));
                float close=1-smoothstep(2.4,12.5,length(p));
                float flutter=.58+.42*sin(_Walk.y*.79+6.28*a.lift.w+dot(site,float3(.8,.61,.24)));
                float3 loosen=a.lift.xyz*(.018+.18*flutter);
                if(band==1)loosen+=float3(.012*sin(_Walk.y+site.z),.060*flutter,0);
                if(band==4){
                    float crest=saturate(.5+.5*sin(site.z*.59+site.x*.22-_Walk.y*1.17));
                    loosen=float3(.08*flutter,.04+.29*crest*flutter,-.12*crest);
                }
                if(band==3)loosen*=.67;
                p+=flake*close*close*loosen;
                o.flake=flake;o.bay=a.data.x;
                if(_Plate.w>.5){
                    p.xy-=(_Look.xy-.5)*float2(.60,.32)*_Look.z;
                    float2 ndc=1.84*p.xy/float2(_Plate.x,1);
                    #if UNITY_UV_STARTS_AT_TOP
                        ndc.y=-ndc.y;
                    #endif
                    #if UNITY_REVERSED_Z
                        o.pos=float4(ndc,.06,p.z);
                    #else
                        o.pos=float4(ndc,p.z-.12,p.z);
                    #endif
                }else o.pos=UnityObjectToClipPos(float4(p,1));o.lens=ComputeScreenPos(o.pos);o.site=site;o.loc=p;o.n=a.normal;o.band=band;o.col=a.col;return o;
            }
            float hash(float3 p){p=frac(p*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);}
            float noise(float3 p){
                float3 n=floor(p),f=frac(p);f=f*f*(3-2*f);
                float4 a=float4(hash(n),hash(n+float3(1,0,0)),hash(n+float3(0,1,0)),hash(n+float3(1,1,0)));
                float4 b=float4(hash(n+float3(0,0,1)),hash(n+float3(1,0,1)),hash(n+float3(0,1,1)),hash(n+1));
                float4 c=lerp(a,b,f.z);return lerp(lerp(c.x,c.y,f.x),lerp(c.z,c.w,f.x),f.y);
            }
            // Fixed in material space, so a visitor can pass a grain and see the surface behind it.
            float stipple(float2 uv,float pitch,float salt){
                float2 bent=uv+.016*float2(sin(uv.y*7.2+uv.x),cos(uv.x*4.4+uv.y*2.8));
                float2 plane=bent*pitch, cell=floor(plane), f=frac(plane);
                float seed=hash(float3(cell,salt));
                float2 centre=.5+.76*(float2(seed,hash(float3(cell.yx+11.9,salt+4)))-.5);
                float radius=.17+.20*seed;
                float footprint=max(fwidth(plane.x),fwidth(plane.y));
                float cover=1-smoothstep(radius-.065-.40*footprint,radius+.065+.40*footprint,length(f-centre));
                return lerp(cover,.23,smoothstep(.52,1.4,footprint));
            }
            half4 frag(V i):SV_Target{
                float band=floor(i.band+.5),depth=i.loc.z;
                clip(depth-.12);
                float3 p=i.site,n=normalize(i.n),view=normalize(i.loc);
                float close=1-smoothstep(3,25,depth);
                float3 normalAbs=abs(n);
                float2 uv=normalAbs.y>max(normalAbs.z,normalAbs.x)?p.xz:(normalAbs.x>normalAbs.z?p.zy:p.xy);
                float mass=noise(p*.69), stratum=noise(p*2.5+mass*1.7);
                float grit=stipple(uv,14+band*.30,band);
                float ink=stipple(uv+stratum*.019,6.4,band+2);
                float light=saturate(.39+.57*dot(n,normalize(float3(-.52,.80,-.35))));
                float reveal=_Gather+.15*smoothstep(2,43,depth)-.14*mass;
                float leave=smoothstep(.06,6.8,_Plate.z);
                clip(reveal-.08-.33*stratum-.93*leave);
                float islands=mass*.37+stratum*.63;
                float pattern=grit*.63+ink*.37;
                float transparency=(band==10?.25:band==15?.15:band==2?.48:band==12?.35:.27);
                clip(islands+pattern*.34-transparency-.12*close-.30*(1-saturate(reveal))-.15*leave);
                float3 pigment=i.col;
                float halo=pow(saturate(1-abs(dot(n,view))),2.5);
                float motif=pow(.5+.5*cos(.28*p.x+.35*p.z+2.8*mass),3);
                float3 lit=0, dust=0, distanceInk=0;
                if(_Place==3 || _Place==17){
                    bool shallow=_Place==17;
                    float net=caustic(p.xz,_Walk.y);
                    float sun=pow(saturate(dot(view,normalize(float3(-.34,.43,.85)))),12);
                    float ray=pow(.5+.5*cos(.50*(p.x+.44*p.y)+.25*p.z+1.2*mass),5);
                    if(band==10){
                        float wav=waveHeight(p.xz,_Walk.y);
                        float sheen=pow(.5+.5*sin(1.3*p.x+.69*p.z+18*wav+.9*sin(.8*p.z)),7);
                        float window=sun+.24*smoothstep(.20,.91,view.y);
                        lit=shallow?lerp(float3(.087,.21,.26),float3(.37,.52,.55),1-saturate(-view.y*1.8)):
                            lerp(float3(.038,.16,.245),float3(.49,.78,.80),saturate(window+.19*motif));
                        lit+=float3(.21,.28,.25)*sheen*(.22+.72*window)+float3(.16,.22,.18)*net*(.3+.7*window);
                        dust=float3(.35,.63,.67)*(sheen+.38*window);
                    }else{
                        if(band==15)pigment=float3(.42,.46,.36)*(.91+.09*sin(6.1*p.x+.82*p.z+3*mass));
                        if(band==14)pigment=lerp(float3(.065,.27,.20),float3(.30,.53,.28),stratum);
                        if(band==13)pigment=lerp(pigment*.70,pigment*1.38+.035,stratum);
                        if(band==3)pigment=lerp(float3(.07,.16,.21),float3(.18,.31,.33),mass);
                        lit=pigment*(.38+.58*light+.26*motif)+net*(.14+.49*ray)*float3(.26,.36,.26);
                        dust=pigment*.93+float3(.15,.25,.23)*(motif+halo*.39);
                    }
                    distanceInk=shallow?float3(.18,.32,.38):float3(.050,.255,.34);
                    lit=lerp(lit,distanceInk,1-exp(-max(0,depth-3)*.043));
                    dust*=exp(-max(0,depth-2)*.048);
                    if(!shallow){
                        // Forward scattering integrates the same broken patches of sunlight in front of the reef.
                        float beam=0, seg=min(26,length(i.loc))/8;
                        float3 dir=normalize(i.loc);
                        for(int j=0;j<8;j++){
                            float along=(j+.5)*seg;
                            float3 water=float3(0,1.55,_Walk.x)+dir*along;
                            float2 wavePatch=water.xz+float2(-.43,.54)*(5.25-water.y);
                            float crests=.54+.46*sin(wavePatch.x*2.4+.28*wavePatch.y+.56*sin(wavePatch.y*.43+.17*_Walk.y));
                            float sunGap=exp(-.13*abs(wavePatch.x+1.1))*pow(crests,7);
                            beam+=seg*exp(-along*.076)*sunGap;
                        }
                        float spill=beam*.057*(.32+.68*sun);
                        lit+=float3(.35,.76,.83)*spill;
                        lit=lerp(lit,float3(.058,.255,.34),smoothstep(29,62,depth)*.86);
                    }
                }else if(_Place==6){
                    if(band==9){
                        float tint=saturate(.48+.44*sin(i.bay*.66+2*n.x));
                        pigment=lerp(float3(.31,.19,.48),float3(.30,.57,.66),tint*tint);
                        lit=quartzLight(p,n,view,pigment,stratum,depth)*(.48+.54*light);
                        dust=pigment*(.55+1.3*halo)+float3(.26,.24,.36);
                    }else{
                        float strata=pow(.5+.5*sin(p.y*3.8+.61*p.z+3*mass),5);
                        lit=lerp(float3(.043,.041,.080),float3(.25,.173,.30),(.24+.69*light)*(.29+.71*stratum))+.05*strata;
                        dust=float3(.34,.26,.39)*(.44+strata);
                    }
                    distanceInk=float3(.077,.076,.14);
                }else if(_Place==0){
                    bool leaf=band==7||band==2;
                    pigment=leaf?lerp(float3(.11,.23,.15),float3(.43,.53,.21),stratum):
                        band==1?lerp(float3(.24,.16,.13),float3(.54,.41,.29),mass):lerp(float3(.12,.16,.12),float3(.29,.28,.17),stratum);
                    float dapple=pow(.5+.5*sin(.51*p.z-.65*p.x+4.5*mass),3.3);
                    float bark=band==1?.75+.25*noise(float3(10*p.x,1.4*p.y,10*p.z)):1;
                    lit=pigment*bark*(.32+.64*light+.30*dapple);
                    dust=lerp(pigment*.85,float3(.80,.74,.45),.42*dapple)*(leaf?1.19:.91);
                    distanceInk=float3(.076,.145,.145)+float3(.08,.065,.018)*motif;
                }else{
                    float rim=pow(saturate(1-abs(dot(n,view))),3.5);
                    float sunSide=saturate(dot(n,normalize(float3(-.61,.48,-.30))));
                    lit=pigment*(.048+.42*sunSide*sunSide)*(.69+.50*stratum);
                    dust=lerp(float3(.23,.29,.45),float3(.86,.56,.36),sunSide);
                    if(band==8){
                        lit*=.38+.62*sunSide;
                        dust*=.11+.30*sunSide;
                        lit+=rim*float3(.91,.55,.36)*(.16+.84*sunSide);
                    }
                    distanceInk=float3(.023,.025,.052);
                }
                float grainLight=(.30+grit*.82+ink*.43);
                float patina=smoothstep(.31,.72,stratum+.17*motif);
                float3 colour=lit*(.72+.28*islands)+dust*(.55*grit+.21*ink)*(.56+.44*patina)*(.81+.19*close);
                if(i.flake>.5){clip(close-.21);colour=lit*.61+dust*(.63+.53*grainLight);}
                if(_Place!=3 && _Place!=17)colour=lerp(colour,distanceInk,smoothstep(19,71,depth)*(_Place==4?.31:.68));
                float gaze=exp(-22*dot(i.lens.xy/i.lens.w-_Look.xy,i.lens.xy/i.lens.w-_Look.xy))*_Look.z;
                colour*=.94+.10*_Space.w+.07*gaze;
                colour*=1-.30*_Reading;
                colour=lerp(colour,colour*float3(.78,.70,.86),_Atmosphere.x);
                #ifndef UNITY_COLORSPACE_GAMMA
                    colour=GammaToLinearSpace(colour);
                #endif
                return half4(colour,1);
            }
            ENDCG
        }
    }
}
