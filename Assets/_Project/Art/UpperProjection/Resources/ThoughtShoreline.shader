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
            float _Gather, _ShoreWidth;

            Pixel vert(Grain g)
            {
                float t=_HabitatAnswer.w, seed=g.style.z, kind=g.style.x;
                float3 p=g.position.xyz;
                float tide=sin(.67*t-.68*p.z+.72*sin(.33*p.z));
                float swell=sin(.73*p.x+.61*p.z-.89*t+.44*sin(.56*p.x-.38*p.z));
                float glimmer=1;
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
                else if(kind>=7){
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
                if (_HabitatAnswer.x >= 0 && (kind == 1 || kind == 2 || kind == 3 || kind >= 7)) {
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
                        float wash = kind == 2 || kind >= 7 ? 1 : .53;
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
                float3 rel=p-float3(.43*sin(eyeZ*.21)+.48*head.x,1.54+.25*head.y,eyeZ);
                float yaw=.049*head.x;
                rel.xz=float2(cos(yaw)*rel.x-sin(yaw)*rel.z,sin(yaw)*rel.x+cos(yaw)*rel.z);
                float pitch=.139626-.034*head.y;
                float depth=cos(pitch)*rel.z-sin(pitch)*rel.y;
                float up=sin(pitch)*rel.z+cos(pitch)*rel.y;
                float2 screen=float2(rel.x/max(.15,depth)/_Plate.x,up/max(.15,depth))/.534;
                float2 pointer=(_Look.xy-.5)*2;
                float2 d=(screen-pointer)*float2(_Plate.x,1);
                float nearEye=exp(-dot(d,d)*22)*_Look.z;
                if(kind==1 || kind==2 || kind>=7){
                    screen+=d*nearEye*.026;
                    float gazeGlint=nearEye*(.22+.13*sin(34*length(d)-t*2.1));
                    glimmer+=gazeGlint*(kind>=7 ? glimmer : 1);
                }
                float formed=smoothstep(-.17+.33*seed,.28+.64*seed,_Gather+.10);
                float leave=smoothstep(.12+seed*.92,6.8+seed,_Plate.z);
                screen+=leave*leave*(.33*screen+float2(sin(seed*35+p.z*.23),cos(seed*51))*.12);
                float height=_Plate.y;
                float radius=clamp(g.style.y*(.57+1.45*rsqrt(max(1,depth))),.65,2.05)*height/662;
                float2 clip=screen+g.corner*(2*max(.58,radius))/float2(height*_Plate.x,height);
                #if UNITY_UV_STARTS_AT_TOP
                    clip.y=-clip.y;
                #endif
                Pixel o;
                o.position=depth>.25?float4(clip,0,1):float4(3,3,0,1);
                float3 colour=g.ink.rgb;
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
