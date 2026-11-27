Shader "Hidden/Capstone/CampFormation"
{
    Properties
    {
        _Form ("Age, motif, pixel size", Vector) = (0,0,.000625,.001111)
    }
    SubShader
    {
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "../ImageDotMotion.hlsl"

            float4 _Form;
            float _ImageDots;
            float4 _ImagePointer;
            struct VertexData
            {
                float4 origin : POSITION;
                float2 corner : TEXCOORD0;
                float3 target : TEXCOORD1;
                float4 detail : TEXCOORD2;
            };

            struct Varying
            {
                float4 position : SV_POSITION;
                float2 corner : TEXCOORD0;
                float power : TEXCOORD1;
                float4 pearl : TEXCOORD2;
            };

            float2 Rotate(float2 p,float a)
            {
                return mul(float2x2(cos(a),-sin(a),sin(a),cos(a)),p);
            }

            float2 FlyToTarget(VertexData v, float2 target, float elapsed, float arrive, float spiral)
            {
                float seed = v.detail.z, second = v.detail.w;
                float2 origin = v.origin.xy;
                float fallDistance = clamp(origin.y - .025, .16, .62);
                origin.y -= fallDistance * pow(saturate(elapsed / 1.48),1.39) * (1-arrive);
                float direction = 6.283185 * seed + elapsed*(.93+second) + sin(second*54.7)*.73;
                float2 sweep = float2(cos(direction)*.39,sin(direction)*.46);
                sweep += float2(.078*sin(direction*2.0+second*5),.11*cos(direction*1.31+seed*4));
                float fold = v.target.y*.93+v.target.x*.37+floor(second*3)*2.0944+elapsed*1.18;
                float2 foldedSheet = float2(.26*cos(fold)+v.target.x*.043,.18*sin(fold)+.047*sin(2*fold));
                sweep = lerp(foldedSheet,sweep,smoothstep(.72,.99,seed));
                float2 position = lerp(origin,target,arrive) + sweep * (.43+.57*second) * spiral;
                float2 aspect = float2(_Form.w/_Form.z,1);
                float2 offset = (position-_ImagePointer.xy)*aspect;
                float touch = ProjectionContact(length(offset),.21)*_ImagePointer.z;
                float2 lift = float2(offset.x*.38,.063+offset.y*.16)*touch/aspect;
                return position + (lift+ProjectionWake(position,aspect)*1.24)*saturate(spiral+arrive);
            }

            Varying DotVarying(float2 uv, float2 corner)
            {
                Varying o = (Varying)0;
                o.position = float4(uv*2-1,0,1);
                #if UNITY_UV_STARTS_AT_TOP
                o.position.y = -o.position.y;
                #endif
                o.corner = corner;
                return o;
            }

            Varying ImageVertex(VertexData v, float elapsed, float arrive, float spiral)
            {
                float seed = v.detail.z, second = v.detail.w;
                float phase = second*6.283185;
                float clock = _Form.x;
                float height = .75;
                float2 aspect = float2(_Form.w/_Form.z,1);
                float2 viewOffset = (_ImagePointer.xy-.5)*2*_ImagePointer.z;
                float3 volume = ImageDotVolume(v.target.xy,v.detail.y,v.detail.x,seed,clock,viewOffset);
                float2 rest = .5+height*volume.xy/aspect;
                float2 pixel = FlyToTarget(v,rest,elapsed,arrive,spiral);
                float settle = smoothstep(.79,1,arrive);
                float interior = smoothstep(.35,.98,v.detail.y);
                float2 idle = ImageDotIdle(clock,seed,phase);
                float2 offset = (rest-_ImagePointer.xy)*aspect;
                float2 gaze = ImageDotGaze(offset,height,clock,phase,idle)*_ImagePointer.z;
                pixel += (height*.0035*idle+gaze)*interior*settle/aspect;

                float radius = height/_Form.w*lerp(.00066,.00115,v.detail.x)*lerp(.87,1.13,seed);
                Varying o = DotVarying(pixel+v.corner*lerp(1.25,radius,arrive)*_Form.zw,v.corner);
                float brightness = ImageDotBrightness(clock,seed,phase,v.detail.y);
                float light = lerp(.43,.95,v.detail.x)*brightness*step(.001,v.detail.x)*lerp(1,.42,step(.90,seed))*saturate(.86+volume.z*.72);
                o.power = lerp(.23+.21*second,light,arrive)*smoothstep(.04,.75,elapsed);
                o.pearl = float4(1,1,1,0);
                return o;
            }

            Varying Vertex(VertexData v)
            {
                float t = _Form.x;
                float seed = v.detail.z, second = v.detail.w;
                float delay = .18 + .44 * seed;
                float elapsed = max(0,t-delay);
                float detach = smoothstep(0,1.46,elapsed);
                float order = saturate(.48-v.target.y*.20+.10*sin(v.target.x*2.4)-.14*v.detail.x);
                float arrive = smoothstep(1.58+order*1.52+seed*.35,4.72+order*1.32+second*.32,elapsed);
                float spiral = detach*(1-arrive);
                // A sparse layer leaves the lettering with the body, then floats around its silhouette.
                if (seed < .045)
                {
                    float depth = frac(second*71.3);
                    float angle = second*6.283185;
                    float2 aspect = float2(_Form.w/_Form.z,1);
                    float2 offset = float2(cos(angle),sin(angle))*(.17+.42*depth);
                    offset += (.009+.018*depth)*float2(sin(t*.53+angle),cos(t*.42+second*26));
                    float2 target = .5+offset/aspect;
                    float2 away = (target-_ImagePointer.xy)*aspect;
                    float force = (1-smoothstep(.01,.19,length(away)))*_ImagePointer.z;
                    target += force*.052*away/(.012+length(away))/aspect;
                    float2 pos = FlyToTarget(v,target,elapsed,arrive,spiral);
                    Varying halo = DotVarying(pos+v.corner*(.83+depth*1.12)*_Form.zw,v.corner);
                    halo.pearl = float4(.94,.96,1,.24);
                    halo.power = (.20+.22*depth+.20*force)*smoothstep(0,.68,elapsed);
                    return halo;
                }
                if (_ImageDots > .5) return ImageVertex(v,elapsed,arrive,spiral);

                float motion = v.detail.y;
                float3 shape = v.target;
                float kind = _Form.y;
                float localTime = max(0,t-1.8);
                if (kind < .5)
                {
                    float rise = smoothstep(0,.29,motion);
                    shape.x += rise * motion * (.22*sin(shape.y*2.8 + localTime*2.42) + .092*sin(shape.y*4.1-shape.z*3.6-localTime*3));
                    shape.y += .115*motion*sin(shape.x*3.8+shape.y*1.7+localTime*3);
                    shape.z += rise * motion * .22 * cos(localTime*2.74 + shape.y*4.9);
                    if (motion > 1.10)
                    {
                        float drift = frac(seed + localTime * (.15 + .12 * second));
                        shape.y += 1.05 * drift;
                        shape.x += drift * .37 * sin(second * 17.3 + localTime * 1.1);
                    }
                }
                if (kind > 3.5 && kind < 4.5)
                {
                    float beat = exp(-frac(localTime*1.44)*5.2);
                    shape.y += (.39+.45*beat)*motion*sin(shape.x*4.2-localTime*5.75);
                    shape.z += .38*motion*cos(shape.x*2.91-localTime*3.4);
                }
                if (kind > .5 && kind < 1.5 || kind > 5.5 && kind < 6.5)
                    shape.x += motion*.22*sin(localTime*1.85 + shape.y*2.82);
                if (kind > 6.5)
                {
                    float billow = smoothstep(-1.36,1.8,shape.y);
                    float drift = localTime * 1.18 - shape.y * 3.17;
                    shape.x += billow * (.25 * sin(drift + shape.z * 3.05) + .10 * cos(drift * 2.10 + seed * 6));
                    shape.z += billow * .28 * cos(drift + shape.x * 2.5);
                    shape.y += billow * .13 * sin(drift * .67 + shape.x * 2.9);
                }

                float yaw = .17 + .40*sin(localTime*.48+.8) + (_ImagePointer.x-.5)*.34*_ImagePointer.z;
                if (kind > 1.5 && kind < 2.5) yaw = .19*localTime;
                shape.xz = Rotate(shape.xz,yaw);
                shape.yz = Rotate(shape.yz,kind > 4.5 && kind < 5.5 ? -.40 : -.08);
                float lens = 1.0 / max(.69,1 - shape.z*.081);
                float2 frame = kind < .5 ? float2(.134,.192) : float2(.113,.192);
                float2 target = float2(.50+.024*sin(localTime*.29),.502) + shape.xy * frame * lens;
                float2 pixel = FlyToTarget(v,target,elapsed,arrive,spiral);
                pixel += arrive * float2(sin(t*2.2+seed*104),cos(t*2.5+seed*89)) * lerp(.0015,.00034,arrive);
                float formingRadius = lerp(.87,1.66,pow(second,2.2)) * .84;
                float settledRadius = lerp(.69,1.43,pow(second,2.4)) * lens;
                float glint = smoothstep(.966,.999,seed)*smoothstep(.22,.80,v.detail.x)*arrive;
                float radius = lerp(formingRadius,settledRadius,arrive) + glint*2.65;
                radius *= 1 + .43 * spiral;
                float2 uv = pixel + v.corner * radius * _Form.zw;

                Varying o = DotVarying(uv,v.corner);
                float warm = smoothstep(.17,.85,v.detail.x);
                if (kind < .5) warm = max(warm,saturate(motion));
                float3 tone = lerp(float3(.72,.80,.96),float3(1,.92,.80),warm);
                if (kind < .5 && motion > .1)
                    tone = lerp(float3(.90,.62,.40),float3(1,.95,.82),smoothstep(.25,.90,v.detail.x));
                o.pearl = float4(tone,glint);
                float flicker = lerp(.84+.16*sin(seed*271.0+localTime*(1.6+second*3)),1,arrive*(1-saturate(motion)));
                if (kind < .5)
                    flicker *= lerp(1.30,.80 + .20*sin(localTime*5.3+seed*7),smoothstep(.06,.52,motion));
                if (kind > 2.5 && kind < 3.5 && motion > .1)
                    flicker *= .42 + .58 * smoothstep(.2,.65,frac(localTime*.31 - motion));
                if (kind > 6.5)
                    flicker *= lerp(1,.48+.45*sin(localTime*1.47-shape.y*3.27+second*1.3),motion*.84);
                float back = lerp(.31,1,smoothstep(-1.62,.32,shape.z));
                float body = (.052+1.33*pow(v.detail.x,1.11))*flicker*back;
                o.power = lerp(.30+.26*second,body,arrive) * smoothstep(.04,.75,elapsed);
                return o;
            }

            float4 Fragment(Varying i) : SV_Target
            {
                float d = length(i.corner);
                float aa = clamp(.5*fwidth(d),.045,.56);
                float core = 1-smoothstep(.74-aa,.74+aa,d);
                float halo = (.79*exp2(-22*d*d)+.20*exp2(-4.8*d*d))*(1-smoothstep(.85,1,d));
                float energy = lerp(core,halo,i.pearl.a)*i.power;
                float light = dot(i.pearl.rgb,float3(.299,.587,.114))*energy*1.24;
                return float4(light.xxx,saturate(energy*2.2));
            }
            ENDHLSL
        }
    }
}
