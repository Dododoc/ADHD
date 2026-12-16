Shader "Hidden/UpperProjection/Shallow Shore"
{
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always Blend SrcAlpha One
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Grain {float4 position:POSITION; float4 ink:COLOR; float2 corner:TEXCOORD0; float4 style:TEXCOORD1;};
            struct Pixel {float4 position:SV_POSITION; half4 ink:COLOR; float2 disk:TEXCOORD0;};
            float4 _Plate, _Walk, _Look, _HabitatAnswer;
            float _WallShore;
            float _SceneryOnly;
            float _Gather, _ShoreWidth, _ShoreLift;

            Pixel vert(Grain g)
            {
                float t=_HabitatAnswer.w, seed=g.style.z, kind=g.style.x;
                float3 p=g.position.xyz;
                float tide=sin(.67*t-.68*p.z+.72*sin(.33*p.z));
                float swell=sin(.73*p.x+.61*p.z-.89*t+.44*sin(.56*p.x-.38*p.z));
                float glimmer=1;
                bool channel=kind>=7 && kind<=9;
                bool spray=kind==11;
                if(kind==2){
                    // The incoming wash spreads over sand and gathers back at its edge.
                    p.x+=(.30+.085*sin(p.z*1.17))*(.72*tide+.28*sin(t*.41-.36*p.z))*(1-.21*saturate(g.style.w));
                    p.y+=.028*(1+tide);
                    glimmer=.78+.26*tide+.12*swell;
                }else if(kind==1){
                    p.y+=.045*swell+.018*sin(.93*p.x+p.z*.71-t*.45);
                    p.z+=.12*sin(t*.57+p.x*.37);
                    glimmer=.67+.60*pow(.5+.5*swell,2);
                }else if(kind==6){
                    p.x+=.095*sin(.92*t-.81*p.z+.51*sin(p.x*1.48));
                    p.z+=.076*cos(.71*t+p.x*.91+p.z*.47);
                    glimmer=.71+.42*pow(.5+.5*swell,2);
                }else if(kind==3){
                    p.x+=g.style.w*.081*sin(t*.94+p.z*.51);
                }
                else if(kind==10){
                    float bird=floor(g.style.w);
                    float wing=(frac(g.style.w)-.5)/.30;
                    float beat=t*(4.68+.28*sin(1.49*bird))+bird*2.39;
                    float glide=smoothstep(-.59,.87,cos(.72*t+2.57*bird));
                    float tip=smoothstep(.43,1.32,abs(wing));
                    float flap=.08+glide*(.47*sin(beat-.86*tip)-.16*tip*cos(beat));
                    float bank=.21*sin(.44*t+bird);
                    float angle=flap+sign(wing)*bank;
                    float heading=.52+.16*sin(.29*t+bird);
                    p.x+=wing*(cos(angle)*cos(heading)-1)+8.7*sin(.104*t-1.36)+.71*sin(.44*t+bird);
                    p.y+=abs(wing)*sin(angle)-.08*sin(beat)*glide+.53*sin(.48*t+.93*bird);
                    p.z+=2.19*cos(.21*t+bird)+wing*sin(heading)*cos(angle)-.16*abs(wing)*sin(angle);
                    glimmer=_SceneryOnly>.5 ? 0 : .91+.13*cos(beat+1.14);
                }
                else if(spray){
                    // Match the waterline, then fall back into the foam.
                    float lifetime=frac(.56*t-.17*p.z+.95*seed);
                    p.x+=(.30+.085*sin(p.z*1.17))*(.72*tide+.28*sin(t*.41-.36*p.z))-.34*lifetime;
                    p.y+=.028*(1+tide)+4*lifetime*(1-lifetime)*g.style.w;
                    p.z+=.17*lifetime*sin(37*seed);
                    glimmer=smoothstep(.0,.18,lifetime)*(1-smoothstep(.56,1,lifetime))*
                        smoothstep(-.31,.89,tide+.4*swell)*(.53+.64*seed);
                }
                else if(channel){
                    float reach=saturate(_HabitatAnswer.y);
                    float joined=smoothstep(0,.5,reach);
                    float branches=smoothstep(.5,1,reach);
                    float weight=kind==7 ? 1-joined : (kind==8 ? joined : branches);
                    float travelPhase=6.2832*g.style.w-.62*t+.21*p.z;
                    float breathe=sin(travelPhase);
                    p.x+=.052*breathe+.025*sin(.54*p.z-.43*t);
                    p.y+=.014*swell;
                    p.z+=.062*cos(travelPhase);
                    glimmer=weight*(.79+.27*breathe);
                }
                if (_HabitatAnswer.x >= 0 && (kind == 1 || kind == 2 || kind == 3 || channel || spray)) {
                    // Waves curl in towards shore. Their crests are broad and nearly
                    // flat at rest; in stronger weather a second, broken crest follows.
                    float stream = smoothstep(0,.5,_HabitatAnswer.x);
                    float gust = smoothstep(.5,1,_HabitatAnswer.x);
                    float shorePhase = .59*g.position.x + .37*g.position.z - 1.42*t
                                     + .68*sin(.40*g.position.z-.19*g.position.x);
                    float roller = sin(shorePhase);
                    float crest = smoothstep(-.24,.89,roller);
                    float backwash = smoothstep(.14,.96,sin(2.05*shorePhase+.87*swell));
                    if (kind == 3) {
                        float tip = saturate(g.style.w);
                        p.x += tip*(stream*(.19+.09*roller) + gust*(.16+.42*crest));
                        p.y -= tip*(.04*stream + .11*gust*crest);
                    } else {
                        float wash = kind == 2 || channel || spray ? 1 : .53;
                        float surge = stream*(.29+.21*roller) + gust*(.30+.73*crest);
                        p.x -= wash*surge;
                        p.y += (.043*stream + .13*gust)*roller + .047*gust*backwash;
                        float foam = .64 + stream*(.19+.53*crest) + gust*(.81*backwash+.34*crest-.18);
                        glimmer *= lerp(1,foam,wash);
                    }
                }
                // Forward travel eases into a held vista for an indefinitely open selection.
                float travel=clamp(_Walk.y,0,26)+(1-exp(-max(0,_Walk.y-26)*.12))/.12;
                float eyeZ=-3+.83*travel;
                float2 head=2*(_Look.xy-.5);
                p.x*=_ShoreWidth;
                float3 rel=p-float3(.43*sin(eyeZ*.21)+.48*head.x,1.54+_ShoreLift+.25*head.y,eyeZ);
                float yaw=.049*head.x;
                rel.xz=float2(cos(yaw)*rel.x-sin(yaw)*rel.z,sin(yaw)*rel.x+cos(yaw)*rel.z);
                float pitch=.139626+.070*_ShoreLift-.034*head.y-.523599*_Look.w;
                float depth=cos(pitch)*rel.z-sin(pitch)*rel.y;
                float up=sin(pitch)*rel.z+cos(pitch)*rel.y;
                float2 screen=float2(rel.x/max(.15,depth)/_Plate.x,up/max(.15,depth))/.534;
                screen*=lerp(1,.62,_WallShore);
                float2 pointer=(_Look.xy-.5)*2;
                float2 d=(screen-pointer)*float2(_Plate.x,1);
                float nearEye=exp(-dot(d,d)*22)*_Look.z;
                if(kind==1 || kind==2 || channel || spray){
                    screen+=d*nearEye*.026;
                    float gazeGlint=nearEye*(.22+.13*sin(34*length(d)-t*2.1));
                    glimmer+=gazeGlint*((channel || spray) ? glimmer : 1);
                }
                // Low sun on rolling crests and glints slipping along the ripples.
                if (_ShoreLift>0 && (kind==1 || kind==2 || kind==6 || channel || spray))
                {
                    float cap=sin(2.9*p.z+.57*p.x-1.34*t+.72*sin(.86*p.x-.27*t));
                    float broken=.5+.5*cos(12*p.z+.9*p.x-.52*t+2.4*swell);
                    float path=screen.x*_Plate.x-.48*lerp(1,.62,_WallShore)+.066*swell;
                    float sun=exp(-path*path*5.5);
                    glimmer*=.89+.52*broken+sun*(1.15+4.7*smoothstep(.61,1,cap)*broken);
                }
                float formed=smoothstep(-.17+.33*seed,.28+.64*seed,_Gather+.10);
                float leave=smoothstep(.12+seed*.92,6.8+seed,_Plate.z);
                screen+=leave*leave*(.33*screen+float2(sin(seed*35+p.z*.23),cos(seed*51))*.12);
                float height=_Plate.y;
                float radius=clamp(g.style.y*(.57+1.45*rsqrt(max(1,depth))),.65,2.05)*height/662;
                radius*=lerp(1,.66,_WallShore);
                float2 clip=screen+g.corner*(2*max(.58,radius))/float2(height*_Plate.x,height);
                #if UNITY_UV_STARTS_AT_TOP
                    clip.y=-clip.y;
                #endif
                Pixel o;
                o.position=depth>.25?float4(clip,0,1):float4(3,3,0,1);
                float3 colour=g.ink.rgb;
                if(_WallShore>.5)
                {
                    float3 apricot=float3(1.17,.76,.47);
                    float3 seaGlass=float3(.34,1.02,1.21);
                    float warmth=kind==0 || kind==3 || kind==10 ? 1 :
                        .78*exp(-.32*abs(p.x-.43*eyeZ-3.1))*(.5+.5*swell);
                    colour*=lerp(seaGlass,apricot,warmth);
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                    colour=GammaToLinearSpace(colour);
                #endif
                float distant=kind==5?.60:rcp(1+.0038*depth*depth);
                o.ink=half4(colour,_HabitatAnswer.z*g.ink.a*glimmer*formed*distant*smoothstep(.32,1.5,depth)*(1-smoothstep(4,10,_Plate.z)));
                o.disk=g.corner;
                return o;
            }
            half4 frag(Pixel i):SV_Target
            {
                half r=dot(i.disk,i.disk);
                return half4(i.ink.rgb,i.ink.a*(1-smoothstep(.07,1,r)));
            }
            ENDCG
        }
    }
}
