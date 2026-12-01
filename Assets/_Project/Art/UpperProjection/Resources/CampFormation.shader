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
            #include "../SculptureSpace.hlsl"

            float4 _Form;
            float _ImageDots;
            float4 _ImagePointer;
            struct VertexData
            {
                float4 origin : POSITION;
                float2 corner : TEXCOORD0;
                float3 target : TEXCOORD1;
                float4 detail : TEXCOORD2;
                float2 echo : TEXCOORD3;
            };

            struct Varying
            {
                float4 position : SV_POSITION;
                float2 corner : TEXCOORD0;
                float power : TEXCOORD1;
                float4 pearl : TEXCOORD2;
            };

            float AirKind()
            {
                return _Form.y==1 ? 8 : (_Form.y==0 ? 9 : (_Form.y==7 ? 15 : _Form.y+8));
            }

            float2 Rotate(float2 p,float a)
            {
                return mul(float2x2(cos(a),-sin(a),sin(a),cos(a)),p);
            }

            float2 FlyToTarget(VertexData v, float2 target, float elapsed, float arrive, float spiral)
            {
                if (arrive >= 1) return target;
                float seed = v.detail.z, second = v.detail.w;
                float2 origin = v.origin.xy;
                float2 scale = float2(_Form.z/_Form.w,1);
                float2 gaze = (_ImagePointer.xy-.5)*2*_ImagePointer.z;
                float2 sheet = .5+scale*BirthSheet(seed,second,_Form.y,elapsed,gaze,0);
                float advance = max(.33*smoothstep(0,1.9,elapsed),arrive);
                // A portion of the space is already dust. The rest leaves the actual selected glyph.
                origin = lerp(origin,sheet,.98*smoothstep(.67,.89,frac(second*17.31)));
                float2 pos = CarryGrain(origin,target,sheet,scale,advance,seed,second,0);
                float4 flow = ThoughtFlow(pos);
                return pos + flow.xy*(.48+.30*seed)*spiral;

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

            float4 CampImageSurface(VertexData v,float clock,float4 field,float2 gaze)
            {
                float2 uv = v.target.xy;
                float seed = v.detail.z, group = v.detail.w, kind = _Form.y;
                float3 p = float3(uv,0);
                float light = v.detail.x;
                float back = step(.84,seed);
                float shell = sqrt(saturate(v.detail.y))*(1-1.72*back);
                float yaw = .17*sin(clock*.38)+gaze.x*.20;
                if (kind < .5 || kind > 6.5)
                {
                    float smoke = step(6.5,kind);
                    float baseY = lerp(-.19,-.46,smoke);
                    float flame = smoothstep(baseY-.12,baseY+.06,uv.y);
                    float life = frac(seed*7.39 + clock*(.12+.13*group));
                    float height = saturate((uv.y-baseY)/(1-baseY-.45));
                    float billow = clock*(1.19+.34*smoke)-height*7.8+uv.x*7.1+.57*sin(group*2+clock*.82);
                    p.z = (.06+.105*flame)*shell + .049*height*cos(billow);
                    p.x += flame*height*(.038*sin(billow)+.030*sin(billow*1.71)+field.x*.93);
                    p.y += flame*(.027+.015*smoke)*sin(billow-uv.x*7)*height;
                    // A minority of grains leaves the photographed flame, rises and burns out before respawning.
                    float drifting = step(.77,seed)*flame;
                    float carried = (1-step(.001,light))*step(.79,seed);
                    float spark = max(drifting,carried);
                    p.x += spark*life*((group-.5)*.31+.096*sin(life*6.2+group*9)+field.x*1.25);
                    p.y += spark*life*(.25+.18*group);
                    p.z += spark*life*(group-.5)*.38;
                    float chamber = .5+.5*sin(clock*1.43-height*5+group*2);
                    p.z += flame*(group-.5)*(.19+.16*chamber);
                    p.x += flame*height*(field.x*1.19+field.z*.083)+spark*life*.08*cos(billow*.82);
                    p.y += spark*life*.15*chamber;
                    light = lerp(light,max(.34,light)*sin(life*3.141593),spark);
                    yaw *= .46;
                }
                else if (kind < 1.5 || (kind > 5.5 && kind < 6.5))
                {
                    // Assign coherent depths to the sitting bodies, bench and gaps between them.
                    float child = 1-smoothstep(.10,.22,abs(uv.x-.064));
                    float right = smoothstep(.12,.27,uv.x);
                    float support = smoothstep(.48,.63,abs(uv.x)) * (1-smoothstep(-.20,-.04,uv.y));
                    float person = lerp(-.095,.055,right)+child*.144;
                    float regionPhase = 2.3*right+4.1*child;
                    float breath = sin(clock*1.31+regionPhase)*.008;
                    p.z = lerp(person+.105*shell,-.15+.038*shell,support);
                    p.y += breath*smoothstep(-.23,.18,uv.y);
                    p.x += (.006*sin(clock*.63+regionPhase)+field.x*.095)*(1-support);
                    yaw += .09;
                }
                else if (kind > 4.5 && kind < 5.5)
                {
                    // A tilted tabletop and the two leg planes can be seen passing one another.
                    float deck = smoothstep(-.14,.08,uv.y+.17*uv.x);
                    float legs = lerp(-.16,.10,smoothstep(-.12,.06,uv.x));
                    p.z = lerp(legs,-.45*uv.y+.038*shell,deck)+.026*shell;
                    yaw += .078;
                }
                else
                {
                    float corner = smoothstep(-.29,.54,uv.x);
                    p.z = .061*shell + corner*.090*sin(uv.y*4-clock*.91);
                    if (kind==3)
                    {
                        // The binding stays planted as a page flexes across the calendar.
                        float flap = corner*corner*(.5+.5*sin(clock*.83-uv.y*4));
                        p.x -= .048*flap;
                        p.z += flap*(.15+.36*field.w);
                        p.y += .016*flap*cos(clock-uv.y*7);
                    }
                    if (kind > 3.5 && kind < 4.5)
                    {
                        float beat = pow(.5+.5*sin(clock*3.7-uv.x*7),5);
                        p.y += .029*beat*v.detail.y;
                        float ring = length(uv*float2(1.12,.94));
                        float cone = .5+.5*cos(ring*26-clock*5+field.z*2.7);
                        p.z += (.05+.065*cone)*beat + field.z*.12;
                    }
                }
                p.xz = Rotate(p.xz,yaw);
                p.yz = Rotate(p.yz,.072*sin(clock*.35)+gaze.y*.094);
                p.xy /= max(.78,1-.54*p.z);
                return float4(p,light);
            }

            Varying ImageVertex(VertexData v, float elapsed, float arrive, float spiral)
            {
                float seed = v.detail.z, second = v.detail.w;
                if (arrive >= 1 && v.detail.x < .001 &&
                    (seed < .79 || (_Form.y > .5 && _Form.y < 6.5)))
                    return DotVarying(float2(3,3),v.corner);
                float phase = second*6.283185;
                float clock = _Form.x;
                float height = .75;
                float2 aspect = float2(_Form.w/_Form.z,1);
                float2 viewOffset = (_ImagePointer.xy-.5)*2*_ImagePointer.z;
                float4 field = ThoughtFlow(.5+height*v.target.xy/aspect);
                float4 surface = CampImageSurface(v,clock,field,viewOffset);
                float view = .92+.11*smoothstep(1.6,5.5,clock)-.045*smoothstep(6.35,10,clock);
                float2 rest = .5+height*(surface.xy*view+surface.z*float2(.039*sin(clock*.33),.013))/aspect;
                float facing = smoothstep(.38,.70,arrive)*(1-smoothstep(.70,1,arrive));
                float2 rim = rest + float2(height*v.target.z/aspect.x,0)*facing*(.44+.38*seed);
                float2 pixel = FlyToTarget(v,rim,elapsed,arrive,spiral);
                if (_Form.y==1)
                {
                    // The selected family sentence passes through one shared,
                    // beating volume; the outer shells open onto the family portrait.
                    float3 shell = HeartShell(second,seed,frac(seed*37.41),clock);
                    float inner = frac(seed*37.41);
                    shell.xy *= 1+.056*field.z;
                    float2 axis = shell.xy/max(.84,1-shell.z*.31);
                    axis += shell.z*(viewOffset*.058+float2(.062*sin(clock*.41),.012));
                    float2 heart = .5+height*(axis+field.xy*.29)/aspect;
                    float birth = smoothstep(.26+.49*inner,2.20+.54*inner,elapsed);
                    float open = smoothstep(3.05+.62*inner,5.39+.35*second,elapsed);
                    pixel = lerp(FlyToTarget(v,heart,elapsed,birth,1-birth),rest,open);
                    pixel.x += sin(open*3.14159)*(inner-.5)*.14/aspect.x;
                }
                float settle = smoothstep(.79,1,arrive);
                float interior = smoothstep(.35,.98,v.detail.y);
                float2 idle = ImageDotIdle(clock,seed,phase);
                float2 offset = (rest-_ImagePointer.xy)*aspect;
                float2 gaze = ImageDotGaze(offset,height,clock,phase,idle)*_ImagePointer.z;
                float leave = smoothstep(6.35,8.5,clock)*smoothstep(.90,.99,second);
                float phaseOut = frac(.19*clock+.28*sin(seed*11)+seed);
                float arc = sin(phaseOut*3.141593)*leave;
                // On result, some grains keep circulating between the figure and the surrounding camp.
                float2 coast = float2(.067+.051*sin(phase+clock*.58),.052*cos(phaseOut*4+phase));
                coast *= (_Form.y < .5 || _Form.y > 6.5) ? .39 : 1;
                pixel += ((height*.003*idle+gaze)*interior+field.xy*(.047+.18*field.w))*settle/aspect;
                pixel += arc*(coast+field.xy*.7)/aspect;
                // A rolling erosion front sends parcels into two real sentence masks.
                // A held result keeps a living core while its words take shape around it.
                float skin = saturate(.48+.52*v.target.y-.28*v.target.x);
                float release = smoothstep(8.6+2.8*skin,13.4+3.8*skin,clock);
                float carry = release*smoothstep(.42,.58,second);
                float bend = sin(carry*3.141593);
                float buoyant = (_Form.y==0 || _Form.y==7) ? 1 : 0;
                pixel = lerp(pixel,v.echo,carry)+bend*(field.xy*.72+
                    float2((seed-.5)*.18,.06+.20*buoyant+.055*sin(phase+clock*.42)));
                float radius = height/_Form.w*lerp(.00066,.00115,v.detail.x)*lerp(.87,1.13,seed);
                if(_Form.y<.5 || _Form.y>6.5) radius *= 1.19+.15*saturate(surface.z*3);
                float3 response = RespondToAttention(pixel,seed,second,aspect.x,AirKind(),clock,
                    smoothstep(.16,.87,arrive)*(1-carry));
                Varying o = DotVarying(response.xy+v.corner*lerp(1.25,radius,arrive)*_Form.zw,v.corner);
                float brightness = ImageDotBrightness(clock,seed,phase,v.detail.y);
                float light = lerp(.35,.96,surface.w)*brightness*smoothstep(0,.11,surface.w)*lerp(1,.51,step(.84,seed))*saturate(.83+surface.z*1.14);
                light *= 1-.42*arc;
                float ink = lerp(light,.13+.20*seed,carry);
                float airborne = .23+.21*second;
                if (_Form.y==1) airborne *= .65+.35*HeartBeat(clock,seed);
                o.power = response.z*lerp(airborne,ink,arrive)*smoothstep(.04,.75,elapsed);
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
                if (_ImageDots > .5)
                {
                    if (_Form.y < .5 || _Form.y > 6.5) order = saturate(.45+.87*v.target.y);
                    else if (_Form.y < 1.5) order = saturate(.45+.51*v.target.x-.24*v.target.y);
                    else if (_Form.y > 4.5 && _Form.y < 5.5) order = saturate(.48+.52*v.target.y-.23*v.target.x);
                }
                if (_ImageDots > .5)
                    order = saturate(order*.49 + .48*v.detail.y);
                float arrive = smoothstep(1.58+order*1.52+seed*.35,4.72+order*1.32+second*.32,elapsed);
                float spiral = detach*(1-arrive);
                // A sparse layer leaves the lettering with the body, then floats around its silhouette.
                if (seed < .045)
                {
                    float depth = frac(second*71.3);
                    float2 aspect = float2(_Form.w/_Form.z,1);
                    float kind = AirKind();
                    float3 air = SculptureAir(kind,second,frac(seed*591.3),depth,t);
                    float2 look = (_ImagePointer.xy-.5)*2*_ImagePointer.z;
                    float2 target = .5+ProjectAir(air,t,look)/aspect;
                    float4 current = ThoughtFlow(target);
                    float surround = .5+.5*air.z;
                    target += current.xy*(.55+surround)+float2(.04,.059)*current.z;
                    float spread = length((target-.5)*aspect);
                    float crest = spread-(t-4.55)*.28;
                    float shock = exp2(-110*crest*crest);
                    target += (target-.5)*(shock*.16+.06*current.z);
                    if(kind==8) target = .5+(target-.5)*(1+.34*smoothstep(4.1,6.3,t));
                    float2 pos = FlyToTarget(v,target,elapsed,arrive,spiral);
                    float3 response = RespondToAttention(pos,seed*21.9,depth,aspect.x,kind,t,.78*arrive);
                    Varying halo = DotVarying(response.xy+v.corner*(.70+depth*1.05)*_Form.zw,v.corner);
                    halo.pearl = float4(1,1,1,0);
                    float exposure = .22+.32*depth+.23*shock+.18*abs(current.z);
                    if(kind==8) exposure *= .75+.54*HeartBeat(t,depth);
                    if(kind==9)
                    {
                        float life=frac(second+t*(.075+.013*floor(depth*5)));
                        exposure *= smoothstep(0,.12,life)*(1-smoothstep(.67,1,life));
                    }
                    halo.power = exposure*response.z*smoothstep(0,.68,elapsed);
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
                float3 response = RespondToAttention(pixel,seed,second,_Form.w/_Form.z,AirKind(),t,
                    smoothstep(.18,.89,arrive));
                float2 uv = response.xy + v.corner * radius * _Form.zw;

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
                o.power = response.z*lerp(.30+.26*second,body,arrive) * smoothstep(.04,.75,elapsed);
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
