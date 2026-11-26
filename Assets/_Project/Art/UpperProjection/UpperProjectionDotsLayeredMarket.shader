Shader "Capstone/Upper Projection Dots with Layered Market"
{
    Properties
    {
        [HideInInspector] _ThoughtMask ("Glyph and distance mask", 2D) = "black" {}
        [HideInInspector] _IntrusionAtlas ("Intrusion phrases", 2D) = "black" {}
        [HideInInspector] _RuneAtlas ("Symbol atlas", 2D) = "black" {}
        [HideInInspector] _MaskSize ("Mask size", Vector) = (13.44,7.56,0,0)
        [HideInInspector] _InkProgress ("Ink progress", Float) = 0
        [HideInInspector] _MorphProgress ("Morph progress", Float) = 0
        [HideInInspector] _GlyphOpacity ("Glyph opacity", Float) = 0.11
        [HideInInspector] _ThoughtColor ("Thought color", Vector) = (1,1,1,1)
        [HideInInspector] _Reveal ("Visibility", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_ThoughtMask);
            SAMPLER(sampler_ThoughtMask);
            TEXTURE2D(_IntrusionAtlas);
            SAMPLER(sampler_IntrusionAtlas);
            TEXTURE2D(_RuneAtlas);
            SAMPLER(sampler_RuneAtlas);
            CBUFFER_START(UnityPerMaterial)
                float4 _MaskSize;
                float _InkProgress;
                float _MorphProgress;
                float _GlyphOpacity;
                float4 _ThoughtColor;
                float _Reveal;
                float _ThoughtAge;
                float _MainStroke;
                float _Shed;
                float _Branch;
                float _Route;
                float _FocusWord, _FocusProgress, _TraceSources, _RelatedBuild;
                float4 _MarketHoverCue;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 corner : TEXCOORD0;
                float4 detail : TEXCOORD1;
                float4 destination : TEXCOORD2;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 corner : TEXCOORD0;
                half opacity : TEXCOORD1;
                nointerpolation uint isPaper : TEXCOORD2;
                nointerpolation float rune : TEXCOORD3;
                half3 tint : TEXCOORD4;
            };

            float4 Intrusion()
            {
                float clock = max(0,_ThoughtAge-3.8);
                float id = floor(clock/12.3);
                float age = fmod(clock,12.3);
                float side = fmod(id,2)*2-1;
                float row = fmod(id,6);
                float shockStart = row < .5 ? .82 : .18;
                float pulse = smoothstep(shockStart,shockStart+.11,age) *
                    (1-smoothstep(shockStart+.32,shockStart+1.08,age))*step(3.8,_ThoughtAge);
                return float4(age,row,side,pulse);
            }

            float DotPhrase(float2 local, float row, float width, float height)
            {
                float2 uv = local/float2(width,height)+.5;
                if (any(uv <= 0) || any(uv >= 1)) return 0;
                uv.y = (6-row+uv.y)/7;
                float mask = SAMPLE_TEXTURE2D(_IntrusionAtlas,sampler_IntrusionAtlas,uv).r;
                return smoothstep(.11,.72,mask);
            }

            Varyings ThoughtCurrent(Attributes input)
            {
                Varyings output;
                float2 anchor = input.positionOS.xy;
                float group = input.positionOS.z - 1;
                float ambient = step(8,group);
                float row = group - 8;
                float variation = frac(group * .618034);
                float seed = input.detail.w;


                float phase = input.detail.z;
                float age = (_InkProgress-.94)*7.2 + 1.35 + max(0,_ThoughtAge);
                float start = lerp(.48+1.02*variation,.18+.15*row,ambient);
                float localAge = age-start;

                // The peripheral thoughts keep returning on independent tides.
                float period = 8.8 + .93*max(0,row);
                float cycle = fmod(max(0,localAge),period);
                float release = smoothstep(period-1.30,period-.15,cycle);
                
                float arrival = lerp(localAge,cycle,ambient);
                float heading = group*2.399963;
                float2 axis = float2(cos(heading),sin(heading));
                float2 crossAxis = float2(-axis.y,axis.x);
                float mode = fmod(group,4);
                float2 center = ambient > 0 ? float2(fmod(row,2)<.5?-3.85:3.65,row<2?3.85:-3.81) :
                    float2(0,0);
                float2 local = anchor-center;
                float across = dot(local,axis);
                float order = mode < 1 ? saturate(.5+across*.15) :
                    (mode < 2 ? abs(frac(across*.30)-.5)*2 :
                    (mode < 3 ? saturate(.5-local.y*.3) : saturate(length(local)*.21)));
                float gather = smoothstep(.44+.66*order+.21*seed, 1.80+.68*order+.21*seed, arrival);
                float readableCore = step(.27,seed);
                float repeat = step(period-2.35,cycle) + (1-step(2.75,cycle))*step(period,localAge);
                float tide = max(release, (1-gather)*saturate(repeat));
                gather = lerp(gather, max(1-tide,readableCore), ambient*saturate(repeat));
                float remaining = 1-gather;
                float clock = age*.84;
                float wave = sin(anchor.x*.72+anchor.y*.43-clock);
                float swell = sin(anchor.x*.36-anchor.y*.83+clock*.67);
                float2 drift;
                if (mode < 1)
                    drift = axis*(.30+seed*.95) + crossAxis*(wave*.55+sin(phase)*.25);
                else if (mode < 2)
                    drift = axis*((step(.5,seed)*2-1)*(.35+seed*.85)) + crossAxis*swell*.44;
                else if (mode < 3)
                    drift = float2(.52*wave+.30*cos(phase),.48+.75*seed);
                else
                {
                    float arc = phase + .72*clock;
                    drift = float2(cos(arc),sin(arc))*(.38+seed*.76);
                }
                float2 flow = float2(.62*wave+.26*swell,.40*swell-.24*wave);
                float2 motion = remaining * (drift + flow*.57);
                // Keep the two peripheral pairs in their own margins.
                motion *= lerp(float2(1,1),float2(.80,.34),ambient);
                motion += float2(.075*sin(age*.69+group*1.5),.025*cos(age*.51+group))*gather;
                float handoff = smoothstep(.845,.999,_InkProgress+.025*seed);
                float angle = phase+handoff*(1.1+2.3*variation)*(step(.5,seed)*2-1);
                float burst = sin(handoff*3.141593);
                float2 opening = float2((frac(seed*23.171+phase*.84)-.5)*8.6,
                    (floor(frac(phase*.737+seed*11.23)*3)-1)*1.04);
                float2 transfer = float2(cos(angle),sin(angle))*(.32+2.2*seed)*burst;
                motion += (opening-anchor)*(1-handoff)+transfer;
                float star = step(.969,seed);
                float twinkle = pow(.5+.5*sin(phase+age*(1.54+2.7*seed)),3);
                float births = smoothstep(.05+.42*seed,.38+.51*seed,localAge);
                float entry = lerp((.06+.37*star)*(.3+.7*twinkle),.91+.09*seed,gather);
                float radius = lerp(.009+star*(.014+.008*twinkle),lerp(.0134,.0158,seed),gather);

                float active = ambient > 0 && _InkProgress >= 1 ? step(0,_ThoughtAge) : 1;
                float4 burstCue = Intrusion();
                float delay = saturate((1+burstCue.z*anchor.x*.17)*.42)*.19;
                float scatter = burstCue.w*(1-delay)*lerp(.34,1.0,seed);
                motion += scatter*float2(-burstCue.z*.46+cos(phase)*.46,sin(phase)*.55);
                float2 position = anchor + motion + input.corner*radius;
                output.positionCS = TransformObjectToHClip(float3(position,burst*(.5-seed)*2.8));
                output.corner = input.corner;
                float focus = 1-step(.25,abs(group-_FocusWord));
                float dim = step(0,_FocusWord)*_FocusProgress*(1-focus);
                float trace = _TraceSources * max(1-step(.25,abs(group)), 1-step(.25,abs(group-4)));
                output.opacity = births*entry*lerp(_Reveal,1,trace)*active*
                    smoothstep(.866,.997,_InkProgress)*(1-.30*dim)*(1-.68*burstCue.w);
                output.isPaper = 0;
                output.rune = -1;
                output.tint = half3(1,1,1);
                return output;
            }

            float4 GrillScene(float seed, float phase, float clock, float origin)
            {
                float u = seed;
                float v = frac(phase * .15915494);
                float jitter = frac(sin((u+v)*931.41)*43758.5453);
                float part = frac(phase*13.71+seed*29.16);
                if (origin < -1.5) part = .79;
                else if (origin < -.5) part = .30;
                else if (part < .35) part *= .62;
                else if (part < .91) part = lerp(.40,.739,(part-.35)/.56);
                else part = .97;
                float flipTime = frac(clock*.245);
                float lift = smoothstep(.15,.37,flipTime)*(1-smoothstep(.37,.59,flipTime));
                float light;
                float3 p;
                if (part < .22) // Bowl and rim.
                {
                    float angle = v*6.283185;
                    float rim = step(.82,u);
                    float band = lerp(u/.82,1,rim);
                    float radius = lerp(1.48,2.82,sqrt(saturate(band)));
                    p = float3(radius*cos(angle),-2.20+band*.78+.56*sin(angle),radius*sin(angle)*.32);
                    p.y += rim*.06*(jitter-.5);
                    light = lerp(.30,.97,rim)*(.74+.26*cos(angle));
                }
                else if (part < .40) // Parallel grate bars.
                {
                    float row = (floor(u*15)-7)/7.0;
                    float span = sqrt(saturate(1-row*row))*2.76;
                    p = float3((v*2-1)*span,-1.36+row*.58+.025*(jitter-.5), row*.88);
                    light = .44+.22*jitter;
                }
                else if (part < .66) // Two cuts with sear marks, one turning above the grate.
                {
                    float cut = step(.53,jitter);
                    float angle = v*6.283185;
                    float rim = step(.88,u);
                    float r = lerp(sqrt(u),1,rim);
                    float x = r*cos(angle)*(1.03+.16*cos(angle*3));
                    float y = r*sin(angle)*(.37+.06*sin(angle*4));
                    float turn = cut*smoothstep(.17,.56,flipTime)*3.141593;
                    p = float3(x+lerp(-.93,.92,cut),-1.22+cut*.33+y*cos(turn)+lift*cut*1.48,
                        cut*.48+y*sin(turn));
                    float marks = smoothstep(.61,.97,abs(sin(x*13+y*4)));
                    light = max(.53-.30*marks,.96*rim);
                }
                else if (part < .74) // A pair of tongs follows the rising cut.
                {
                    float prong = step(.5,v)*2-1;
                    float2 tip = float2(.99,-.87+1.48*lift);
                    float2 handle = float2(4.4,1.40+.40*lift);
                    p = float3(lerp(tip,handle,u)+float2(0,prong*(.10+.12*lift)*(1-u)),.75);
                    p.y += (jitter-.5)*.045;
                    light = (.52+.39*jitter)*smoothstep(.02,.14,flipTime)*(1-smoothstep(.57,.75,flipTime));
                }
                else if (part < .95) // Thin columns of rising smoke.
                {
                    float plume = floor(v*3)-1;
                    float thread = frac(v*3)-.5;
                    float rise = frac(u+clock*(.18+.022*plume));
                    float bend = sin(rise*7.8-clock*1.6+plume*2);
                    p = float3(plume*.89+bend*(.12+.77*rise)+thread*(.16+.43*rise),
                        -.95+rise*3.95,.24+.41*bend);
                    light = (.17+.40*jitter)*sin(rise*3.14159);
                }
                else
                {
                    float rise = frac(u+clock*.78);
                    p = float3((v*2-1)*(1.9+rise*.48),-1.43+rise*1.45,.62);
                    light = sin(rise*3.14159)*(.6+.4*jitter);
                }
                return float4(p,light);
            }

            float2 Rotate(float2 p, float angle)
            {
                float sn, cs;
                sincos(angle,sn,cs);
                return float2(cs*p.x-sn*p.y,sn*p.x+cs*p.y);
            }

            float4 PerformThought(float branch, float3 model, float light, float seed,
                float phase, float clock, float act, float beat, float member)
            {
                float odd = fmod(act,2);
                float time = beat*3.4;
                float angle = phase;
                float2 p = model.xy;
                float side = member-1;
                float part = frac(seed*27.81+phase*11.27);
                float depth = model.z;

                if (branch == 1) // Open the memo, then let its folded pages fan out.
                {
                    float card = step(.48,part);
                    float sheet = 1 + step(.76,part) + step(.90,part);
                    float unfold = smoothstep(.06,.32,beat);
                    if (card > 0)
                    {
                        float page = step(-.21,model.z);
                        p *= float2(.82,.72);
                        p = Rotate(p,unfold*(sheet-2)*(.23+.19*odd));
                        p += float2(1.33+(sheet-1)*.70, .94+sin(sheet+time*2)*.24)*unfold;
                        p.y += .28*sin(p.x*1.3-time*2)*unfold;
                        light *= lerp(.42,1,page);
                    }
                    else p.x -= 1.25*unfold;
                }
                else if (branch == 2) // Bricks arrive separately, click into a stack, then lift in reverse.
                {
                    float delay = member*.073;
                    float lockIn = smoothstep(.08+delay,.35+delay,beat);
                    float lift = smoothstep(.49+delay,.79+delay,beat);
                    float spread = odd*lift;
                    float2 origin = float2(side*(2.5+spread*.59),(2-member)*1.36+.65*spread);
                    float2 stack = float2(side*.32, (member-1)*.78-.35);
                    p *= .62;
                    p = Rotate(p,(1-lockIn)*side*.65+spread*side*.48);
                    p += lerp(origin,stack,lockIn*(1-.87*spread));
                    p.y -= .15*sin(saturate((beat-.33-delay)*6.5)*3.141593)*lockIn;
                    light *= 1+.27*exp(-abs(beat-.35-delay)*37);
                }
                else if (branch == 3) // Price tags flip around the cord in a chain.
                {
                    float flip = time*2.6 + member*1.26 + odd*2.4;
                    p *= .57;
                    p.x *= cos(flip);
                    depth += sin(flip)*model.x*.64;
                    p = Rotate(p,.26*sin(flip*.67)+side*.13);
                    p += float2(side*2.18,.44*sin(flip*.54)+.45*side);
                    light *= .65+.35*abs(cos(flip));
                }
                else if (branch == 4) // A bite lifts out while steam bends and curls upward.
                {
                    float upper = smoothstep(.67,1.28,model.y);
                    float scoop = smoothstep(.16,.44,beat)*(1-smoothstep(.61,.85,beat));
                    p.x -= .53;
                    if (part > .81)
                    {
                        float rise = frac(seed+time*.61);
                        p = float2(-.42+.86*cos(angle)*rise+.50*sin(rise*8-time*2),
                            .22+rise*2.35);
                        light *= sin(rise*3.141593)*.68;
                    }
                    else
                    {
                        p.y += upper*scoop*1.42;
                        p.x += upper*scoop*(odd>.5?-1.25:1.50);
                        p.x += upper*.13*sin(time*5+model.y*3);
                    }
                }
                else if (branch == 5) // A vibrating phone throws rings and notification cards.
                {
                    float pulse = pow(.5+.5*cos(time*5.9),7);
                    if (part > .80)
                    {
                        float radius = .75+2.5*frac(time*.82+floor(seed*3)/3);
                        p = float2(cos(angle),sin(angle)*.75)*radius;
                        light *= saturate((3.22-radius)*.50);
                    }
                    else if (part > .57 && model.z < -.32)
                    {
                        float pop = smoothstep(.19,.42,beat);
                        p = p*float2(.70,.51)+pop*float2(2.9,.69+sin(time*2)*.21);
                    }
                    else p.x += .17*pulse*sin(time*54);
                }
                else if (branch == 6) // Different cats walk, pause to groom, or spring off the ground.
                {
                    float gait = clock*(6.6+.4*member)+member*2.1;
                    float walk = 1-step(.5,odd)*step(.5,member);
                    float legs = 1-smoothstep(-1.15,-.35,model.y);
                    float stepPhase = gait + step(-.19,model.z)*3.141593 + step(-.75,model.x)*1.35;
                    p.x += legs*.32*sin(stepPhase)*walk;
                    p.y += legs*.23*max(0,cos(stepPhase))*walk;
                    float groom = odd*step(.5,member);
                    float head = smoothstep(.8,1.6,model.x)*smoothstep(.04,.72,model.y);
                    float paw = smoothstep(.45,1.05,model.x)*legs;
                    p.y += groom*(paw*(1.58+.12*sin(gait))-head*(.38+.15*sin(gait)));
                    float leap = step(.5,odd)*step(member,.1)*sin(smoothstep(.25,.60,beat)*3.141593);
                    p = Rotate(p,leap*.15);
                    p.y += leap*.99+.13*sin(gait*.75)*smoothstep(1.4,2.2,-model.x);
                    p *= member<.5?.76:(member<1.5?.52:.42);
                    p += float2(side*2.04 + walk*(2.45*beat-.99),side*.53+.25*sin(clock*1.25+member));
                }
                else if (branch == 7) // Wind ripples through pitched canvas. Embers detach and rise.
                {
                    float pitch = smoothstep(.03,.30,beat);
                    float fabric = smoothstep(-1.65,-.27,model.y);
                    float gust = sin(time*4-model.x*1.9+model.y*.52);
                    p.y *= lerp(.42,1,pitch);
                    p.x += fabric*(.14+.17*odd)*gust;
                    p.y += fabric*.26*sin(time*3.8-model.x*2.7)*pitch;
                    p.x -= .76;
                    if (part > .85)
                    {
                        float rise = frac(seed+time*(.42+.10*odd));
                        p = float2(2.06+rise*.93+.43*sin(angle)*(1-.44*rise),
                            -1.84+rise*3.8);
                        light *= sin(rise*3.141593)*(.42+.58*abs(cos(angle)));
                    }
                }

                return float4(p,depth,saturate(light));
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                if (input.detail.x < 0.0)
                {
                    output.positionCS = TransformObjectToHClip(input.positionOS);
                    output.corner = input.positionOS.xy;
                    output.opacity = 1.0;
                    output.isPaper = 1;
                    output.rune = -1.0;
                    output.tint = half3(1, 1, 1);
                    return output;
                }

                if (input.positionOS.z >= 1) return ThoughtCurrent(input);

                float phase = input.detail.z;
                float seed = input.detail.w;
                float origin = input.positionOS.z;
                float3 source = float3(input.positionOS.xy,0);
                float clock = _Time.y;
                float4 target = input.destination;
                float3 shape = target.xyz;
                float stream = source.y < 0.0 ? -1.0 : 1.0;
                float delay = 0.026 * seed + 0.052 * saturate(0.48 - source.y * 0.28);
                float t = saturate((_MorphProgress - delay) / (1.0 - delay));
                float release = smoothstep(0.0, 0.13, t);
                float gatherStart = 0.64 + 0.08 * saturate(shape.y * 0.30 + 0.5);
                float gather = smoothstep(gatherStart, 0.98, t);
                float theta = phase + stream * (1.6 * t + 3.5 * t * t);
                float wave = sin(phase * 3.0 + 13.0 * t);
                float burst = sin(saturate(t / 0.86) * 3.141593);
                float ring = 0.58 + (0.42 + 0.28 * wave) * seed;
                float3 cloud = source * (1.0 - release * 0.78) + float3(
                    cos(theta) * (1.9 + 7.7 * burst * ring) + stream * 1.05 * wave,
                    sin(theta) * (0.8 + 3.9 * burst * ring) + 1.75 * sin(t * 3.9),
                    sin(theta * 1.7 + t * 3.0) * (1.0 + 3.9 * seed));

                float braid = sin(source.x * 1.7 + source.y * 2.9 + t * 6.2);
                cloud.xy += float2(2.1 * braid + sin(cloud.y + t * 8.0),
                    1.15 * sin(source.x + 2.0 * braid + t * 5.0));
                cloud.xy += float2(sin(t*19+source.y*2.4),cos(t*15+source.x*1.7))*(.55+.5*seed);
                cloud.z += 1.3 * cos(braid + source.y + t * 5.7);
                cloud.xy += sin(3.14159*t) * float2(.8*sin(10*t + source.y*2 + braid), .62*cos(13*t + source.x + braid));
                float tailTurn = 0.072 * sin(clock * 0.67);
                shape.xz = float2(shape.x * cos(tailTurn) + shape.z * sin(tailTurn),
                                  shape.z * cos(tailTurn) - shape.x * sin(tailTurn));
                float3 overshoot = normalize(shape + float3(0.002, 0.001, 0.004)) *
                    sin(gather * 6.283185) * gather * (1.0 - gather) * (0.8 + seed);
                float3 dust = source + float3(float2(cos(phase), sin(phase)) * 0.46, 0.3 * wave);
                dust.y += 1.6 * seed;
                float3 released = lerp(dust, cloud, smoothstep(0.04, 0.33, t));
                float progress=min(_Shed*4,3.9999);
                float act=floor(progress);
                float beat=frac(progress);
                float quadrant=fmod(floor(_Route)+act*(fmod(floor(_Route),2)*2+1),4);
                float2 place=float2(quadrant<2 ? -1:1, (quadrant==0 || quadrant==3)?1:-1);
                place*=float2(3.3+.42*sin(_Route+act),1.55+.22*cos(_Route-act));
                float enter=act<.5?1:smoothstep(0,.29,beat-.07*seed);
                float exitFlow=smoothstep(.41+.22*seed,1.0,beat);
                float cohesion=enter*(1-exitFlow);
                float ensemble=frac(phase*73.751);
                float member=ensemble<.46 ? 0 : (ensemble<.75 ? 1 : 2);
                float gait = clock*(5.15+.28*member)+member*2.1;
                float2 anchor = act < .5 ? float2(0,0) : place*float2(.54,.58);
                if (_Branch == 0)
                {
                    if (fmod(act,2) < .5)
                    {
                        float4 grill = GrillScene(seed,phase,clock,origin);
                        shape = grill.xyz;
                        shape.xy += act < .5 ? float2(0,0) : place*float2(.43,.42);
                        target.w = grill.w;
                    }
                    else
                    {
                        shape.xy = Rotate(shape.xy,.14*sin(clock*1.4))*.76+anchor;
                    }
                }
                else
                {
                    float4 performance = PerformThought(_Branch,shape,target.w,seed,phase,clock,act,beat,member);
                    shape = performance.xyz;
                    shape.xy *= act < .5 ? 1 : .87;
                    shape.xy += anchor;
                    target.w = performance.w;
                }
                shape += float3(sin(clock*1.6+phase),cos(clock*1.3+phase),sin(clock+phase))*(.012+.023*seed);
                float3 loose=float3(5.4*cos(phase+clock*.21),3.2*sin(phase*1.7+clock*.28),2*sin(gait*.3+phase));
                float peel=(1-cohesion);
                shape=lerp(shape,loose,peel);
                // A small cohort lifts away continuously, even while the silhouette is readable.
                float floatAge = frac(clock*(.29+.15*seed)+phase*.159155);
                float floatLife = sin(floatAge*3.141593);
                float airborne = step(.80,frac(phase*14.77+seed*4.87));
                float2 eddy = float2(.72*cos(phase+floatAge*2.1),.38+sin(phase)*.42);
                eddy += float2(.68*floatAge,.83*floatAge);
                shape.xy += gather*airborne*floatLife*(eddy+float2(-.34,.18));
                shape.z += airborne*floatLife*.5*sin(phase);
                float3 position = lerp(lerp(source, released, release), shape + overshoot, gather);
                float traceFlight = 0;
                if (origin < -.5 && act < .5)
                {
                    // Follow a bend from each phrase to the corresponding part of the grill.
                    float smoke = step(1.5,-origin);
                    float front = lerp(.14,.05,smoke) + .065*seed + .038*sin(source.x*2.1);
                    float travel = smoothstep(front,lerp(.62,.54,smoke)+.10*seed,t);
                    float3 approach = lerp(float3(.85,1.95,0),float3(-4.0,-.28,0),smoke);
                    float3 toward = lerp(source,approach,travel);
                    float3 arriving = lerp(approach,shape,travel);
                    position = lerp(toward,arriving,travel);
                    traceFlight = sin(travel*3.141593);
                    position.y += traceFlight*(.19*sin(phase+travel*6)+smoke*.44);
                }
                float settle = smoothstep(.05+seed*.22,.76+seed*.22,_RelatedBuild);
                float assembling = (1-settle)*step(-.5,origin);
                float rowFlow = sign(source.y+.001);
                float2 approach = float2(rowFlow*(.8+seed*1.32), .30+sin(phase)*.74);
                approach.x += .34*sin(clock*2+source.y);
                approach.y += .31*sin(source.x*.9+clock*2.7);
                position.xy += assembling*approach;
                position.z += assembling*(seed-.5)*.65;
                float flight = origin < -.5 && act < .5 ? traceFlight : release * (1.0 - gather);
                float2 tangent = float2(-sin(theta), cos(theta));
                float cloudOpacity = 0.21 + 0.32 * seed + 0.12 * wave;
                if (_Branch == 0 && act < .5) cloudOpacity *= lerp(.27,1,smoothstep(.56,.80,t));
                float runeSeed = frac(sin(phase * 113.27 + seed * 37.13) * 18923.16);
                float runeWindow = smoothstep(0.11, 0.23, t) * (1.0 - smoothstep(0.49, 0.69, t));
                output.rune = -1.0;
                if (origin >= -.5 && runeSeed < (_Branch == 0 ? .0035 : .0105) && runeWindow > 0.015)
                {
                    float row = floor(frac(seed * 101.0) * 5.0) - 2.0;
                    float column = floor(frac(phase * 6.93) * 11.0) - 5.0;
                    float2 code = source.xy * 0.58 + float2(column * 0.12, row * 0.16);
                    code = round(code / float2(0.16, 0.19)) * float2(0.16, 0.19);
                    position.xy = lerp(code, position.xy, smoothstep(0.25, 0.55, t));
                    position.z *= smoothstep(0.30, 0.52, t);
                    position.xy += input.corner * float2(0.060, 0.072);
                    output.rune = floor(frac(phase * 17.91 + seed) * 16.0);
                    output.opacity = runeWindow * (0.36 + 0.47 * seed);
                }
                else
                {
                    position.xy += tangent * input.corner.x * input.detail.x * (origin < -.5 ? 1.8 : 4.0) * flight;
                    position.xy += float2(cos(phase), sin(phase)) * 0.0007 * (1.0 - release);
                    float glyphRadius = lerp(.013,.016,seed);
                    if (origin < -.5 && act < .5) release = max(flight, smoothstep(.34,.67,t));
                    float pointSize = frac(phase*6.31+seed*3.79);
                    float radius = lerp(glyphRadius,input.detail.x*1.45,release)*(1+.18*flight);
                    float objectRadius = lerp(.012,.024,pow(pointSize,1.55));
                    radius = lerp(radius,objectRadius,gather*(1-.45*peel));
                    radius *= 1+assembling*.44*step(.94,pointSize);
                    position.xy += input.corner * radius;
                    output.opacity = input.detail.y * lerp(lerp(1.16 * _GlyphOpacity, cloudOpacity, release),
                        saturate(1.22 * pow(target.w, .89)), gather);
                }
                if (origin < -.5 && act < .5)
                {
                    float lockIn = smoothstep(.44,.70,t);
                    float lettering = max(_GlyphOpacity, .26);
                    output.opacity = lerp(lerp(lettering,.16,smoothstep(0,.65,traceFlight)),target.w,lockIn);
                }
                output.positionCS = TransformObjectToHClip(position);
                output.corner = input.corner;
                output.isPaper = 0;
                float retention = max(step(lerp(.94,.64,target.w),frac(phase*29.73+seed*.67)), airborne*floatLife*.28);
                float sparkle = .24+.76*pow(.5+.5*sin(clock*6+phase),2);
                float sparseEntry = step(assembling*.78,frac(seed*19.43+phase*7.61));
                float incoming = lerp(sparkle,1,settle)*sparseEntry;
                output.opacity *= _Reveal * lerp(1,incoming,step(-.5,origin));
                output.opacity *= lerp(1,retention*(1-.57*peel),gather);
                output.tint = lerp(_ThoughtColor.rgb, half3(1, 1, 1), smoothstep(0.16, 0.77, t));
                return output;
            }

            float InkHash(float2 p)
            {
                p = frac(p * float2(0.1031, 0.11369));
                p += dot(p, p.yx + 19.19);
                return frac((p.x + p.y) * p.x);
            }

            float InkNoise(float2 p)
            {
                float2 cell = floor(p);
                float2 t = frac(p);
                t = t * t * (3.0 - 2.0 * t);
                return lerp(
                    lerp(InkHash(cell), InkHash(cell + float2(1, 0)), t.x),
                    lerp(InkHash(cell + float2(0, 1)), InkHash(cell + float2(1, 1)), t.x), t.y);
            }

            float InkBloom(float2 p, float2 origin, float start, float seed)
            {
                float age = _InkProgress*2.13-start;
                if (age < 0) return 20;
                float2 d = Rotate(p-origin,(seed-.5)*1.95);
                float angle = atan2(d.y,d.x+.00001);
                float tongue = .55*sin(angle*3+seed*14)+.28*cos(angle*5-seed*8)+.14*sin(angle*11+seed*22);
                float spread = .024+1.30*age+9.7*age*age;
                float radius = length(d*float2(.76,1.17));
                return radius-spread*(1+.24*tongue);
            }

            float Surround(float2 p)
            {
                float2 cell=floor(p*2.4);
                float id=InkHash(cell);
                float2 axis=normalize(p+float2(.001,.002));
                float2 local=frac(p*2.4)-.18-.64*float2(id,InkHash(cell+19));
                float along=dot(local,axis);
                float across=abs(dot(local,float2(-axis.y,axis.x)));
                float aa=max(.006,fwidth(p.x)*2.4);
                float dotLight=1-smoothstep(.012,.012+aa,length(local));
                float ray=(1-smoothstep(.002,.002+aa,across))*saturate(1-abs(along+.08)/.09);
                return step(.67,id)*smoothstep(2.5,3.9,length(p))* (.48*dotLight+.12*ray)
                    *smoothstep(.52,.94,_MorphProgress)*_Reveal;
            }

            float Stipple(float2 p, float size)
            {
                float2 grid = p*47;
                float2 cell = floor(grid);
                float2 offset = float2(InkHash(cell+13),InkHash(cell+67))-.5;
                float distance = length(frac(grid)-.5-offset*.71);
                return (1-smoothstep(size,size+.16,distance))*(.48+.52*InkHash(cell+31));
            }

            float Cascade(float2 p, float side, float age)
            {
                float ink = 0;
                [unroll] for (int i=0; i<4; i++)
                {
                    float actor = i;
                    float motion = saturate((age-actor*.097)/.84);
                    float bounce = sin(motion*3.141593);
                    float2 center = float2(side*(7.6-actor*.46-motion*(2.6+actor*.23)),
                        1.48+actor*.49+bounce*.34-motion*motion*(3.0+actor*.39));
                    float2 q = Rotate(p-center,side*motion*(1.4+actor*.71));
                    float2 halfSize = float2(.39+.035*actor,.36+.095*actor);
                    float rim = abs(max(abs(q.x)-halfSize.x,abs(q.y)-halfSize.y));
                    float marking = max(abs(q.y+.12)-.019,abs(q.x)-halfSize.x*.8);
                    ink = max(ink,max(1-smoothstep(.005,.050,rim),.52*(1-smoothstep(0,.045,marking))) *
                        Stipple(q,.25)*smoothstep(actor*.06,actor*.06+.12,age)*
                        (1-smoothstep(.84+actor*.10,1.38+actor*.11,age)));
                }
                float impact = max(0,age-.83);
                float2 d = (p-float2(side*4.39,-1.48))*float2(.77,1.17);
                float rays = .35+.65*pow(abs(sin(atan2(d.y,d.x+.0001)*8)),4);
                float pulse = 1-smoothstep(.17,.63,abs(length(d)-(.10+impact*4.6)));
                ink = max(ink,pulse*rays*Stipple(p,.19)*step(.83,age)*(1-smoothstep(.05,.50,impact)));
                return ink;
            }

            float RenderIntrusion(float2 p, float4 burstCue)
            {
                float age = burstCue.x;
                float side = burstCue.z;
                if (_ThoughtAge < 3.8 || age > 4.2) return 0;
                bool cascade = burstCue.y < .5;
                float onset = cascade ? .75 : .06;
                float enter = smoothstep(onset,onset+.30,age);
                float fade = 1-smoothstep(2.18,3.70,age);
                float2 center = float2(side*lerp(10.2,.19,enter),.30+.20*sin(age*3));
                float2 q = p-center;
                q.y += q.x*side*.037*(1-enter);
                float text = DotPhrase(q,burstCue.y,13.8,1.10)*enter*fade;
                if (!cascade) return text;

                float echoClock = age-1.04;
                float echoes = 0;
                [unroll] for (int k=0; k<5; k++)
                {
                    float id = k;
                    float beat = echoClock-id*.096;
                    float2 pos = float2((frac(id*.618)-.5)*11.4,(frac(id*.393+.23)-.5)*6.6);
                    float2 copy = Rotate(p-pos,(id-2)*.14);
                    float echo = DotPhrase(copy,6,6.0+id*.42,.64+id*.08);
                    echoes = max(echoes,echo*smoothstep(0,.075,beat)*
                        (1-smoothstep(.31,.93,beat))*.81);
                }
                return max(max(Cascade(p,side,age),text),echoes);
            }

            uint BabyCaptionRows(int glyph, int row)
            {
                // Two 16-bit dot rows per word, sampled from the caption's Hangul strokes.
                switch (glyph)
                {
                    case 0: return row < 8 ? uint4(0x30000000u,0x307031fcu,0x30503070u,0x3fd830d8u)[row >> 1] : uint4(0x318c3088u,0x3104318cu,0x30003000u,0x00000000u)[(row-8) >> 1];
                    case 1: return row < 8 ? uint4(0x18000000u,0x190019fcu,0x19001900u,0x19001900u)[row >> 1] : uint4(0x19001900u,0x19001900u,0x18001800u,0x00000000u)[(row-8) >> 1];
                    case 2: return row < 8 ? uint4(0x18000000u,0x187019fcu,0x18501870u,0x18d818d8u)[row >> 1] : uint4(0x198c1888u,0x1904198cu,0x18001800u,0x00000000u)[(row-8) >> 1];
                    case 3: return row < 8 ? uint4(0x06000000u,0x06040604u,0x06040604u,0x7e047e04u)[row >> 1] : uint4(0x06040604u,0x07fc0604u,0x06000600u,0x00000000u)[(row-8) >> 1];
                    case 4: return row < 8 ? uint4(0x06000000u,0x070007fcu,0x07000700u,0x7f007f00u)[row >> 1] : uint4(0x07000700u,0x07000700u,0x06000600u,0x00000000u)[(row-8) >> 1];
                    case 5: return row < 8 ? uint4(0x00080000u,0x00080008u,0x00080008u,0x00001ff8u)[row >> 1] : uint4(0x3ffc0000u,0x00100000u,0x00100010u,0x00001ff0u)[(row-8) >> 1];
                    case 6: return row < 8 ? uint4(0x32000000u,0x32f832f8u,0x338c338cu,0x3f8c3f8cu)[row >> 1] : uint4(0x338c338cu,0x32f832f8u,0x32003200u,0x00000000u)[(row-8) >> 1];
                    case 7: return row < 8 ? uint4(0x33fc0000u,0x32003200u,0x32003200u,0x32003200u)[row >> 1] : uint4(0x37fe3000u,0x30603060u,0x30603060u,0x00003000u)[(row-8) >> 1];
                    case 8: return row < 8 ? uint4(0x30000000u,0x3fdc30f8u,0x318c3f8cu,0x3fdc3f8cu)[row >> 1] : uint4(0x300030f8u,0x10101010u,0x10101ff0u,0x00001ff0u)[(row-8) >> 1];
                    case 9: return row < 8 ? uint4(0x06000000u,0x060407fcu,0x06040604u,0x7e047e04u)[row >> 1] : uint4(0x06040604u,0x07fc0604u,0x06000600u,0x00000000u)[(row-8) >> 1];
                    default: return 0u;
                }
            }

            float BabyCaption(float2 p, float appear)
            {
                const int letters[14] = { 0, 1, -1, 2, 3, 4, 5, -1, 6, 1, -1, 7, 8, 9 };
                float2 grid = (p - float2(3.19,-3.26)) / float2(.326,.44) + float2(7,.5);
                if (any(grid < 0) || grid.x >= 14 || grid.y >= 1) return 0;
                int letter = (int)floor(grid.x);
                float2 cell = float2(frac(grid.x),1-grid.y)*15.999;
                int row = (int)floor(cell.y);
                uint rows = BabyCaptionRows(letters[letter],row);
                uint bit = (rows >> ((row & 1)*16+(int)floor(cell.x))) & 1u;
                float2 grainCell = floor(cell)+float2(letter*23,0);
                float2 grain = float2(InkHash(grainCell+17),InkHash(grainCell+68))-.5;
                float bead = 1-smoothstep(.30,.52,length(frac(cell)-.5-grain*.27));
                return bit*bead*smoothstep(.02*letter,.26+.02*letter,appear);
            }

            float Limb(float2 p, float2 a, float2 b, float thickness)
            {
                float2 segment = b-a;
                return length(p-a-segment*saturate(dot(p-a,segment)/dot(segment,segment)))-thickness;
            }

            float PassingBaby(float2 p)
            {
                if (_ThoughtAge < 0 || p.y > -2.61 || p.y < -3.92) return 0;
                float label = BabyCaption(p,1)*.76*smoothstep(0,.55,_ThoughtAge);
                if (abs(_MarketHoverCue.x-4) > .2 || _MarketHoverCue.z <= 0) return label;
                float age = fmod(_MarketHoverCue.y,4.8);
                float show = _MarketHoverCue.z*smoothstep(0,.35,age)*(1-smoothstep(4.0,4.8,age));
                float gait = age*7.5;
                float stride = sin(gait);
                float bob = .04*abs(stride);
                float x = lerp(1.05,5.05,saturate(age/4.8));
                float2 q = (p-float2(x,-3.56+bob))/.76;
                if (abs(q.x) < .86)
                {
                    float2 left = float2(-.094+.17*stride,.075+.12*max(0,cos(gait)));
                    float2 right = float2(.097-.17*stride,.075+.12*max(0,-cos(gait)));
                    float2 hands = float2(.10*cos(gait),.06*sin(gait));
                    float legs = min(Limb(q,float2(-.09,.34),left,.052),
                        Limb(q,float2(.09,.34),right,.058));
                    float arms = min(Limb(q,float2(-.12,.57),float2(-.31,.56)-hands,.047),
                        Limb(q,float2(.13,.56),float2(.32,.65)+hands,.052));
                    float torso = (length((q-float2(.01,.43))/float2(.172,.20))-1)*.17;
                    float head = length(q-float2(.066,.81))-.198;
                    float nose = length(q-float2(.247,.786))-.046;
                    float body = min(min(min(head,nose),torso),min(arms,legs));
                    float breakup = (1-show)*.065;
                    float grain = InkHash(floor(q*47));
                    float bodyDots = Stipple(q-.024*sin(float2(2.4,3.9)*age+q.yx*8),.30);
                    float outline = 1-smoothstep(.008,.054,abs(body));
                    float fill = (1-smoothstep(-.06,.016,body))*step(.61,grain)*.58;
                    float dust = (1-smoothstep(.007,.12,abs(body-breakup))) *
                        step(.88,grain)*(.45+.55*sin(gait+grain*41));
                    float eye = 1-smoothstep(.013,.024,length(q-float2(.156,.85)));
                    float shoe = 1-smoothstep(.015,.052,min(length(q-left),length(q-right)));
                    float figure = max(max(max(outline,fill),dust),shoe)*bodyDots*(1-.92*eye);
                    if (figure > 0) return max(figure*show*.63,label);
                }
                return label;
            }

            float PersonOutline(float2 q)
            {
                return min(abs(length(q-float2(0,.165))-.09),
                    abs(length((q+float2(0,.08))*float2(1,.76))-.134));
            }

            float MarketReaction(float2 p)
            {
                float4 cue = _MarketHoverCue;
                if (_ThoughtAge < 0 || cue.z <= 0 || cue.x >= 3.5) return 0;
                float age = cue.y;
                const float2 centers[4] = {float2(-3.85,3.54),float2(3.65,3.51),
                    float2(-3.85,-3.52),float2(3.65,-3.51)};
                float2 center = centers[(int)clamp(cue.x,0,3)];
                float2 q = (p-center)/float2(1,.70);
                if (any(abs(q) > float2(2.65,1.05))) return 0;
                float distance = 8;
                if (cue.x < .5)
                {
                    float wave = sin(q.x*3.1-age*4);
                    float envelope = 1-smoothstep(.15,2.45,abs(q.x));
                    float core = q.y-.17*wave;
                    float strings = abs(frac((core+.33)*7.7)-.5)/7.7;
                    distance = strings+smoothstep(.23,.43,abs(core))+smoothstep(2.15,2.48,abs(q.x));
                    [unroll] for(int i=0;i<5;i++)
                    {
                        float x = 4.90*frac(age*.34+i/5.0)-2.45;
                        float2 n = Rotate(q-float2(x,.13+.32*sin(x*2.1-age*4)),.12*sin(x-age));
                        float note = max(0,length(n*float2(1,1.47))-.078);
                        float stem = Limb(n,float2(.054,0),float2(.054,.28),.018);
                        float flag = Limb(n,float2(.054,.28),float2(.173,.19),.017);
                        distance = min(distance,min(note,max(0,min(stem,flag))));
                    }
                    distance += (1-envelope)*.018;
                }
                else if (cue.x < 1.5)
                {
                    [unroll] for(int i=0;i<8;i++)
                    {
                        float angle = i*2.39996+age*(1.05+.095*i);
                        float orbit = .37+.61*frac(i*.618)+.16*sin(age*4+i);
                        float depth = .75+.27*sin(angle);
                        float2 n = (q-float2(cos(angle)*orbit*2.04,sin(angle)*orbit*.73))/depth;
                        float ripple = length(n-float2(0,-.26))-(.21+.20*frac(age*1.2+i*.18));
                        distance = min(distance,min(PersonOutline(n),abs(ripple)+.027)*depth);
                    }
                }
                else if (cue.x < 2.5)
                {
                    float2 sun = q-float2(.75,.29+.13*sin(age*2.1));
                    float sunRadius = length(sun);
                    float rays = abs(sin(atan2(sun.y,sun.x+.001)*7-age*.60));
                    float ray = .16*rays+max(0,max(.37-sunRadius,sunRadius-.57));
                    float path = abs(q.y+.32-.19*sin(q.x*1.8-age*2))*1.18+
                        smoothstep(.68,1.55,abs(q.x+.59));
                    float breeze = abs(q.y+.10+.085*sin(q.x*3.19-age*1.7))+
                        smoothstep(.24,1.16,abs(q.x+1.11));
                    distance = min(min(abs(sunRadius-.27),ray),min(path,breeze+.019));
                }
                else
                {
                    float stepTime = frac(age*.78);
                    float shuffle = smoothstep(.63,.86,stepTime);
                    [unroll] for(int i=0;i<5;i++)
                    {
                        float x = -.13+(i-2)*.67+.14*shuffle;
                        float2 n = q-float2(x,.03*sin(age*4+i));
                        float2 basket = n-float2(.20,-.30);
                        float cart = max(abs(basket.x)-.13,abs(basket.y)-.075);
                        float wheels = min(abs(length(basket+float2(.08,.12))-.032),
                            abs(length(basket+float2(-.08,.12))-.032));
                        float handle = Limb(basket,float2(-.125,.054),float2(-.218,.125),.017);
                        distance = min(distance,min(PersonOutline(n),min(abs(cart),min(wheels,abs(handle)))));
                    }
                    float2 till = abs(q-float2(1.94,-.15))-float2(.19,.24);
                    distance = min(distance,abs(max(till.x,till.y)));
                    float scanner = abs(q.y+.15-.33*frac(age*1.05))+
                        smoothstep(.14,.26,abs(q.x-1.94));
                    distance = min(distance,scanner+.012);
                }
                float glow = 1-smoothstep(.016,.059,distance);
                return glow*Stipple(q-.014*sin(float2(3,5)*age+q.yx*7),.29)*cue.z*.59;
            }

            uint OpeningRows(int glyph, int row)
            {
                int pair = (row >> 1) & 3;
                switch (glyph)
                {
                    case 0: return row < 8 ? uint4(0x06000000u,0x078607feu,0xff86ff86u,0x07860786u)[pair] : uint4(0x000007feu,0x3ff83ffcu,0x3c380ef0u,0x0000301cu)[pair];
                    case 1: return row < 8 ? uint4(0x06000000u,0x060607feu,0x06060606u,0xfe060606u)[pair] : uint4(0x06060606u,0x07fe0606u,0x06000600u,0x00000000u)[pair];
                    case 2: return row < 8 ? uint4(0x1ff80000u,0x10001000u,0x10001000u,0x00000000u)[pair] : uint4(0x00003ffcu,0x300c300cu,0x3ffc3ffcu,0x00003ffcu)[pair];
                    case 3: return row < 8 ? uint4(0x06000000u,0x06000678u,0x06fc07feu,0xfe780678u)[pair] : uint4(0x06780648u,0x06780678u,0x06000600u,0x00000000u)[pair];
                    case 4: return row < 8 ? uint4(0x48000000u,0x498049feu,0x49804980u,0x4f804980u)[pair] : uint4(0x49804980u,0x49804980u,0x48004800u,0x00000000u)[pair];
                    case 5: return row < 8 ? uint4(0x06000000u,0x06060606u,0x06060606u,0xfe060606u)[pair] : uint4(0x06060606u,0x07fe0606u,0x06000600u,0x00000000u)[pair];
                    case 6: return row < 8 ? uint4(0x07e00000u,0x18180ff0u,0x18181818u,0x0ff01818u)[pair] : uint4(0x018007e0u,0x3ffc0180u,0x00003ffcu,0x00000000u)[pair];
                    case 7: return row < 8 ? uint4(0x00080000u,0x00080008u,0x00080008u,0x00080008u)[pair] : uint4(0x00001ff8u,0x3ffc0000u,0x00000000u,0x00000000u)[pair];
                    case 8: return row < 8 ? uint4(0x06000000u,0x078007feu,0x07800780u,0xfe0607feu)[pair] : uint4(0x06060606u,0x07fe0606u,0x06000600u,0x00000000u)[pair];
                    case 9: return row < 8 ? uint4(0x00080000u,0x00080008u,0x1ff80008u,0x00000000u)[pair] : uint4(0x00003ffcu,0x3ff83ffcu,0x3ffc3ffcu,0x00003ffcu)[pair];
                    case 10: return row < 8 ? uint4(0x06000000u,0xfefc0678u,0xff86ff86u,0x06fcff86u)[pair] : uint4(0x00000678u,0x3ff83ffcu,0x30003000u,0x00003000u)[pair];
                    case 11: return row < 8 ? uint4(0x0ff00000u,0x18181ff8u,0x0ff01ff8u,0x00000000u)[pair] : uint4(0x00003ffcu,0x3ff83ffcu,0x3ffc3ffcu,0x00003ffcu)[pair];
                    case 12: return row < 8 ? uint4(0x1ff80000u,0x10081008u,0x1ff81008u,0x01800180u)[pair] : uint4(0x3ffc3ffcu,0x07e00180u,0x3c380e70u,0x0000300cu)[pair];
                    case 13: return row < 8 ? uint4(0x30000000u,0x318631feu,0x3f863f86u,0x31863186u)[pair] : uint4(0x000031feu,0x3ff83ffcu,0x30003000u,0x00003000u)[pair];
                    case 14: return row < 8 ? uint4(0x30000000u,0x30fc3078u,0x3f863f86u,0x30fc3186u)[pair] : uint4(0x00003078u,0x0e700c30u,0x33d81ef8u,0x0000338cu)[pair];
                    case 15: return row < 8 ? uint4(0x48000000u,0x48064806u,0x48064806u,0x4f064806u)[pair] : uint4(0x48064806u,0x49fe4806u,0x48004800u,0x00000000u)[pair];
                    case 16: return row < 8 ? uint4(0x30000000u,0x30fc3078u,0x318630ccu,0x3f863186u)[pair] : uint4(0x30cc3186u,0x307830fcu,0x30003000u,0x00000000u)[pair];
                    case 17: return row < 8 ? uint4(0x30000000u,0x30cc31feu,0x3ffc3ffcu,0x31fe30fcu)[pair] : uint4(0x000031b6u,0x3ff83ffcu,0x3ffc3ffcu,0x00003ffcu)[pair];
                    case 18: return row < 8 ? uint4(0x01800000u,0x03c003c0u,0x0e700660u,0x18180c30u)[pair] : uint4(0x00001818u,0x01803ffcu,0x01800180u,0x00000000u)[pair];
                    case 19: return row < 8 ? uint4(0x30000000u,0x30fc3078u,0x3f863f86u,0x30fc3186u)[pair] : uint4(0x00003078u,0x0f8c0d8cu,0x33fc1ffcu,0x000033fcu)[pair];
                    case 20: return row < 8 ? uint4(0x18000000u,0x183019feu,0x18781830u,0x18cc1878u)[pair] : uint4(0x18cc18ccu,0x19861986u,0x18001800u,0x00000000u)[pair];
                    case 21: return row < 8 ? uint4(0x00000000u,0x00000000u,0x00000000u,0x00000000u)[pair] : uint4(0x00000000u,0x00000000u,0x00001110u,0x00000000u)[pair];
                    default: return 0u;
                }
            }

            float OpeningPhrase(float2 p)
            {
                const int line1[11] = { 0, 1, -1, 2, 3, 4, -1, 5, 6, 7, 8 };
                const int line2[11] = { 6, 9, -1, 10, 11, -1, 12, -1, 13, 14, 15 };
                const int line3[8] = { 16, 17, -1, 18, -1, 19, 20, 21 };
                float2 grid = float2(p.x/.84,(1.72-p.y)/1.12);
                if (grid.y < 0 || grid.y >= 3) return 0;
                int lineIndex = (int)floor(grid.y);
                int count = lineIndex == 0 ? 11 : (lineIndex == 1 ? 11 : 8);
                grid.x += count*.5;
                if (grid.x < 0 || grid.x >= count) return 0;
                int index = (int)floor(grid.x);
                int glyph = -1;
                if (lineIndex == 0) glyph = line1[index];
                else if (lineIndex == 1) glyph = line2[index];
                else glyph = line3[index];
                float2 cell = frac(grid)*float2(16,19.5);
                if (cell.y >= 16) return 0;
                int row = (int)floor(cell.y);
                uint bit = (OpeningRows(glyph,row) >> ((row & 1)*16+(int)floor(cell.x))) & 1u;
                float2 grainCell = floor(cell)+float2(index*19,lineIndex*23);
                float2 grain = float2(InkHash(grainCell+17),InkHash(grainCell+68))-.5;
                return bit*(1-smoothstep(.30,.52,length(frac(cell)-.5-grain*.27)));
            }

            float CodeRain(float2 p, float phase, float depth)
            {
                float2 lane = p/(.19+.15*depth);
                lane.x += (phase-.5)*(.45+depth*.95);
                float column = floor(lane.x);
                float seed = InkHash(float2(column,31+depth));
                lane.y += phase*(23+16*seed+12*depth);
                float row = floor(lane.y);
                float streak = frac((row+seed*32)/14);
                float tail = smoothstep(.43,.98,streak);
                float gap = step(.34,seed)*step(.15,InkHash(float2(row,column)));
                float rune = floor(16*InkHash(float2(row+depth*7,column)));
                float2 tile = float2(fmod(rune,8),floor(rune/8));
                float2 uv = (tile+frac(lane)*.82+.09)/float2(8,2);
                float mark = SAMPLE_TEXTURE2D(_RuneAtlas,sampler_RuneAtlas,uv).r;
                return mark*gap*tail*(.11+.23*depth);
            }

            float OpeningThought(float2 p)
            {
                float phase = saturate((_InkProgress-.465)/.495);
                float rain = max(CodeRain(p+float2(.073,0),phase,.26),
                    max(CodeRain(p+float2(.18,.29),phase,.60),CodeRain(p,phase,1)));
                float arrive = smoothstep(.16,.45,phase);
                float depart = smoothstep(.65,.99,phase);
                float scale = lerp(.57,1,arrive);
                float2 perspective = float2(p.x/scale,p.y/(scale+.09*(1-arrive)));
                perspective.x += p.y*.21*(1-arrive);
                float2 island = floor(p*2.16);
                float id = InkHash(island);
                float tangent = id*6.283185+phase*(2.6+id*5.4);
                float2 jet = float2(cos(tangent),sin(tangent));
                float broken = smoothstep(.63+id*.12,.93+id*.05,phase);
                perspective += jet*((1-arrive)*.12+broken*(1.30+2.8*id));
                float caption = OpeningPhrase(perspective)*arrive*(1-smoothstep(.74,1,phase));
                float halo = OpeningPhrase(perspective*1.15+float2(.51,-.16))*(1-arrive)*.24;
                float grains = Stipple(p*.38-jet*broken, .15)*broken*(1-depart)*.65;
                return max(max(caption,halo),max(grains,rain*lerp(1,.36,arrive)))*
                    smoothstep(0,.105,phase)*(1-smoothstep(.89,1,phase));
            }

            half4 RenderInk(float2 position)
            {
                if (_InkProgress >= 1.0)
                {
                    float4 cue = Intrusion();
                    float baby = PassingBaby(position)*(1-.70*cue.w)*_Reveal;
                    float reaction = MarketReaction(position)*(1-.70*cue.w)*_Reveal;
                    float shade = max(max(RenderIntrusion(position,cue),baby),max(reaction,Surround(position)));
                    return half4(shade,shade,shade,1);
                }

                float2 p = position;
                float2 current = float2(InkNoise(p*.82+9),InkNoise(p*.89-7))-.5;
                float2 pigmentFlow = float2(InkNoise(p*2.96),InkNoise(p*2.35+15))-.5;
                float2 warped = p+current*.76+pigmentFlow*.28;
                float edge = 20;
                [unroll] for (int i=0; i<9; i++)
                {
                    float id = i;
                    float2 angle = float2(cos(id*2.40),sin(id*2.40));
                    float2 spot = angle*sqrt(id)*float2(2.41,1.46);
                    float birth = .023+.24*InkHash(float2(id,51));
                    edge = min(edge,InkBloom(warped,spot,birth,InkHash(float2(id,77))));
                }

                float paperFibre = InkNoise(float2(p.x*3+p.y*4,p.y*39-p.x*15));
                float pulp = InkNoise(p*19);
                float paper = .93+.034*(paperFibre-.5)+.026*(pulp-.5);
                float edgeDistance = edge+.055*(paperFibre-.5);
                float wetFringe = (1-smoothstep(0,.20,edgeDistance))*.19;
                float coverage = 1-smoothstep(-.025,.046,edgeDistance);
                float brightness = paper*(1-wetFringe)*(1-coverage);
                brightness *= 1-smoothstep(.39,.46,_InkProgress);
                brightness = max(brightness,OpeningThought(p));
                return half4(brightness,brightness*.994,brightness*.979,1);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                if (input.isPaper != 0)
                    return RenderInk(input.corner);

                if (input.rune >= 0.0)
                {
                    float2 tile = float2(fmod(input.rune, 8.0), floor(input.rune / 8.0));
                    float2 uv = (tile + input.corner * 0.47 + 0.5) / float2(8.0, 2.0);
                    half runeInk = SAMPLE_TEXTURE2D(_RuneAtlas, sampler_RuneAtlas, uv).r;
                    return half4(input.tint, runeInk * input.opacity);
                }

                float d = length(input.corner);
                float aa = clamp(fwidth(d)*0.5,0.07,0.52);
                half edge = 1.0 - smoothstep(0.83-aa,0.83+aa,d);
                return half4(input.tint, edge * input.opacity);
            }
            ENDHLSL
        }
    }
}
