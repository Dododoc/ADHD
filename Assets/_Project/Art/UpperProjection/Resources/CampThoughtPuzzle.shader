Shader "Hidden/UpperProjection/MemoryGrains"
{
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Pass
        {
            Cull Off ZTest LEqual ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            struct Grain { float3 origin; float radius; float3 destination; float value; };
            StructuredBuffer<Grain> _Grains;
            float4x4 _Frame, _Landing, _MemoryView, _MemoryProjection;
            float4 _Playback, _Lens;

            struct Dot
            {
                float4 position : SV_POSITION;
                float2 disk : TEXCOORD0;
                float4 ink : COLOR;
                float coverageCut : TEXCOORD1;
            };

            float Hash(uint n)
            {
                n ^= n >> 16; n *= 0x7feb352du; n ^= n >> 15; n *= 0x846ca68bu; n ^= n >> 16;
                return (n & 65535u)/65535.0;
            }

            Dot Vert(uint vertex:SV_VertexID, uint id:SV_InstanceID)
            {
                Grain g = _Grains[id];
                bool field = _Lens.y>.5;
                bool deepOpening = field && g.destination.z>.5;
                bool coreLight = deepOpening && g.destination.z>1.5;
                Dot o;
                if(field && !deepOpening && (g.origin.z-_Lens.z < -.1 || g.origin.z-_Lens.z > 132))
                {
                    o.position=float4(2,2,2,1); o.disk=0; o.ink=0; o.coverageCut=1;
                    return o;
                }

                float t = _Playback.x;
                float3 p=g.origin;
                float seed=Hash(id);
                float dissolve=0;
                float3 world;
                if(field)
                {
                    if(deepOpening)
                    {
                        // Dust illuminated at the deep opening beyond the passing sheets.
                        float a=.28*sin(_Lens.z*.026)+.23*sin(t*.14);
                        float2 local=p.xy-float2(-1.75,-.45);
                        p.xy=float2(cos(a)*local.x-sin(a)*local.y,sin(a)*local.x+cos(a)*local.y)
                            +float2(-1.75+.25*sin(_Lens.z*.031),-.45+.19*cos(_Lens.z*.039));
                        p.z+=_Lens.z;
                    }
                    else
                    {
                        float phase=p.z*.135-t*.61;
                        float a=.068*sin(phase*.43)+.025*sin(p.z*.081+t*.22+p.y*.19);
                        p.xy+=a*float2(-p.y,p.x);
                        p.y+=.105*sin(phase+p.x*.42);
                    }
                    world=mul(_Frame,float4(p,1)).xyz;
                }
                else
                {
                    float jitter=Hash(id+317), scatter=Hash(id+1381);
                    dissolve=smoothstep(jitter*.36,.73+jitter*.27,_Playback.z);
                    p+=dissolve*float3(2.2+2.1*scatter,1.3*(jitter-.43)+.8*sin(3*seed+t*.37),1.5*(seed-.5));
                    world=mul(_Frame,float4(p,1)).xyz;
                    float merge=smoothstep(.29*scatter,.75+.25*jitter,_Playback.w);
                    float3 target=mul(_Landing,float4(g.destination,1)).xyz;
                    float3 arc=float3(.67*sin(seed*5+p.y),1.65*sin(scatter*4+p.x*.22),1.3*seed);
                    world=lerp(world,target,merge)+4*merge*(1-merge)*arc;
                }

                float3 view=mul(_MemoryView,float4(world,1)).xyz;
                float depth=-view.z;
                float pixelsPerMetre=.5*_Lens.x*abs(_MemoryProjection._m11)/max(.4,depth);
                float radius=g.radius*pixelsPerMetre;
                bool crest=field && g.destination.z>.1 && !deepOpening;
                bool dust=field && g.destination.z<-.8;
                bool prop=_Lens.y<-.5;
                float fieldLimit=crest ? 2.75 : lerp(1.62,2.9,smoothstep(.72,.98,g.value));
                float pixelRadius=field ? clamp(radius,.59,deepOpening ? 3.2 : fieldLimit) :
                    clamp(radius*(prop ? 1.12 : 1.08),prop ? .86 : 1.02,4.1);
                float2 corner=float2(vertex==1 || vertex==2 || vertex==4 ? 1 : -1,
                                     vertex==2 || vertex==4 || vertex==5 ? 1 : -1);
                if(coreLight) pixelRadius=radius;
                float2 offset=corner*pixelRadius;
                if(field && !deepOpening)
                {
                    // Exposure follows actual projected forward velocity. As the room
                    // brakes the elongated foreground sparks become round again.
                    float2 pxVelocity=(view.xy*(_Lens.w/max(1,depth))
                        +float2(-view.y,view.x)*(.019*_Lens.w))*pixelsPerMetre;
                    float pxSpeed=length(pxVelocity);
                    float2 axis=pxVelocity/max(.0001,pxSpeed);
                    float trail=min(.009*_Lens.x,pxSpeed*.014*g.destination.y);
                    // Preserve a round cross-section while the shutter follows this grain.
                    if(trail>.001) offset=axis*(corner.x*(pixelRadius+trail)-.35*trail)
                        +float2(-axis.y,axis.x)*corner.y*pixelRadius;
                }
                view.xy+=offset/max(.01,pixelsPerMetre);
                float brighten=.963+.037*sin(t*.63+seed*22);
                float alpha=_Playback.y*smoothstep(.5,2.6,depth);
                float3 color;
                if(field)
                {
                    float heat=saturate(g.destination.x);
                    // The same fold alternates between cool blush in the recess and
                    // champagne on a turning lip. Clip insubstantial dust before it
                    // can write depth across a foreground letter.
                    float3 recess=lerp(float3(.63,.36,.43),float3(.78,.47,.35),heat);
                    float3 silk=lerp(float3(.99,.70,.77),float3(1,.79,.62),heat);
                    float tone=saturate(g.value);
                    color=lerp(recess,silk,smoothstep(.10,.50,tone))*pow(max(.001,tone),.57);
                    color=lerp(color,float3(1,.925,.824),smoothstep(.61,.96,tone)*(crest ? .92 : .64));
                    if(coreLight)
                    {
                        color=lerp(float3(.99,.52,.39),float3(1,.92,.76),tone);
                        alpha*=(.38+.54*tone);
                        o.coverageCut=-1;
                    }
                    else if(deepOpening)
                    {
                        float inner=saturate((1-length(g.origin.xy-float2(-1.75,-.45))*.36));
                        float glow=saturate(.23+.70*tone+.20*inner);
                        color=lerp(float3(.83,.48,.35),float3(1,.959,.866),glow)*lerp(.48,1,glow);
                        alpha*=lerp(.76,1,glow)*saturate(.58+radius/.66);
                        o.coverageCut=.034;
                    }
                    else
                    {
                        float distanceFall=1-smoothstep(102,132,depth);
                        float legibility=lerp(.66,1.0,smoothstep(.08,.65,tone));
                        alpha*=distanceFall*saturate(.30+radius/.62)*legibility;
                        if(crest)
                        {
                            color=lerp(color,float3(1,.90,.79),smoothstep(.49,.94,tone)*.49);
                            alpha*=1.17;
                        }
                        if(dust) alpha*=lerp(.45,.91,smoothstep(.54,.92,tone));
                        o.coverageCut=dust ? .105 : .046;
                    }
                }
                else
                {
                    // Keep letterforms ivory. The additional warm/value range on
                    // keepsakes lets a phone bezel read separately from its screen.
                    float mid=1-.15*smoothstep(14,88,depth);
                    float value=saturate(g.value);
                    float tone=prop ? .33+.66*sqrt(value) : .80+.19*value;
                    float3 surface=lerp(float3(.80,.58,.42),float3(1,.90,.72),smoothstep(.20,.83,value));
                    color=(prop ? surface : float3(1,.962,.892))*tone*mid;
                    alpha*=saturate((prop ? .51 : .72)+radius/.62)*(1-.78*dissolve)*(1-smoothstep(105,145,depth));
                    o.coverageCut=.038;
                }
                color=saturate(color*brighten);
                #ifndef UNITY_COLORSPACE_GAMMA
                color=GammaToLinearSpace(color);
                #endif
                o.position=mul(_MemoryProjection,float4(view,1));
                o.disk=corner;
                o.ink=float4(color,alpha);
                return o;
            }

            float4 Frag(Dot i):SV_Target
            {
                float r2=dot(i.disk,i.disk);
                float alpha=(1-smoothstep(.12,1,r2))*i.ink.a;
                if(i.coverageCut<0)
                {
                    alpha=exp(-4.8*r2)*(1-smoothstep(.65,1,r2))*i.ink.a;
                    clip(alpha-.002);
                    return float4(i.ink.rgb,alpha);
                }
                clip(alpha-i.coverageCut);
                return float4(i.ink.rgb,alpha);
            }
            ENDHLSL
        }
    }
}

