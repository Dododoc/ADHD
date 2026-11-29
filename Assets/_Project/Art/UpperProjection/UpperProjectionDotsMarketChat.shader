Shader "Capstone/Upper Projection Dots with Market Chat"
{
    Properties
    {
        [HideInInspector] _ThoughtProfileAtlas ("Typed thoughts", 2D) = "black" {}
        [HideInInspector] _ThoughtMask ("Glyph and distance mask", 2D) = "black" {}
        [HideInInspector] _IntrusionAtlas ("Intrusion phrases", 2D) = "black" {}
        [HideInInspector] _RuneAtlas ("Symbol atlas", 2D) = "black" {}
        [HideInInspector] _OpeningThreads ("Opening cursor threads", 2D) = "black" {}
        [HideInInspector] _OpeningFloor ("Opening thought phrases", 2D) = "black" {}
        [HideInInspector] _OpeningHorizon ("Opening horizon", Float) = 2.35
        [HideInInspector] _WordMasks ("Korean word silhouettes", 2D) = "black" {}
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
            #include "MarketInkWash.hlsl"
            #include "ImageDotMotion.hlsl"
            #include "SculptureSpace.hlsl"
            #include "UpperProjectionHorizon.hlsl"

            TEXTURE2D(_WeaveMap);
            SAMPLER(sampler_WeaveMap);
            float _WeaveInk, _FocusPeak;
            TEXTURE2D(_ThoughtMask);
            SAMPLER(sampler_ThoughtMask);
            TEXTURE2D(_IntrusionAtlas);
            SAMPLER(sampler_IntrusionAtlas);
            TEXTURE2D(_ThoughtProfileAtlas);
            SAMPLER(sampler_ThoughtProfileAtlas);
            TEXTURE2D(_RuneAtlas);
            SAMPLER(sampler_RuneAtlas);
            TEXTURE2D(_OpeningThreads);
            SAMPLER(sampler_OpeningThreads);
            TEXTURE2D(_OpeningFloor);
            SAMPLER(sampler_OpeningFloor);
            TEXTURE2D(_WordMasks);
            SAMPLER(sampler_WordMasks);
            CBUFFER_START(UnityPerMaterial)
                float4 _MaskSize;
                float _InkProgress;
                float _MorphProgress;
                float _GlyphOpacity;
                float4 _ThoughtColor;
                float _Reveal;
                float _ThoughtAge, _TransferThoughtAge;
                float _MainStroke;
                float _WashPhase;
                float4 _WashSources[14];
                float _WashReach, _WashReverse;
                float4 _WordCascade;
                float2 _CascadeHeading;
                float _CascadeReturn;
                float4 _WordBursts[14];
                float4 _MarketPointer, _MarketGaze, _MarketBurst;
                float2 _MarketCursorVelocity;
                float _Shed;
                float _Branch;
                float _ImageDotFormation;
                float _Route;
                float _MarketPhoneCue, _TraceSources, _RelatedBuild;
                float4 _MarketHoverCue;
                float _ThoughtProfileReady;
            float4 _OpeningFloorLayout;
            float _OpeningHorizon;
            float4 _OpeningFocus, _OpeningBasin, _OpeningFrame;
            float4 _OpeningFlow;
            float4 _ThoughtOffsets[14], _ThoughtNodes[14], _ThoughtPeers[14];
            float _IntrusionAge, _SourceBlend;
            CBUFFER_END

            static const float OpeningPhraseStart = .67;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 corner : TEXCOORD0;
                float4 detail : TEXCOORD1;
                float4 destination : TEXCOORD2;
                float2 contour : TEXCOORD3;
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
                float clock = max(0,_IntrusionAge-3.8);
                float id = floor(clock/12.3);
                float age = fmod(clock,12.3);
                float side = fmod(id,2)*2-1;
                float row = fmod(id,6);
                float shockStart = row < .5 ? .82 : .18;
                float pulse = smoothstep(shockStart,shockStart+.11,age) *
                    (1-smoothstep(shockStart+.32,shockStart+1.08,age))*step(3.8,_IntrusionAge);
                return float4(age,row,side,pulse);
            }

            float DotPhrase(float2 local, float row, float width, float height)
            {
                float2 uv = local/float2(width,height)+.5;
                if (any(uv <= 0) || any(uv >= 1)) return 0;
                uv.y = (6-row+uv.y)/7;
                float2 mask = SAMPLE_TEXTURE2D(_IntrusionAtlas,sampler_IntrusionAtlas,uv).rg;
                float lettering = smoothstep(.11,.72,mask.g);
                if (_WashPhase > 0) return lettering;
                float2 grain = local/.041;
                float2 cell = floor(grain);
                float2 jitter = float2(PaperHash(cell),PaperHash(cell+31.1))-.5;
                float d = length(frac(grain)-.5-.30*jitter);
                float aa = clamp(fwidth(d)*.5,.045,.19);
                float fleck = 1-smoothstep(.34-aa,.34+aa,d);
                return mask.r*(1-lettering*fleck);
            }

            float CampBank(float2 uv);

            float2 Lens(float3 p)
            {
                return p.xy * (12.0 / max(6.0, 12.0 - p.z));
            }

            #include "OpeningFloorProjection.hlsl"

            float2 TurnOnFloor(float2 v, float a)
            {
                float s,c;
                sincos(a,s,c);
                return float2(c*v.x-s*v.y,s*v.x+c*v.y);
            }

            float2 ProjectGround(float2 ground)
            {
                float zoom = rcp(1+7.2*ground.y);
                return float2(MatrixVanishingX+ground.x*2.16*zoom, _OpeningHorizon-7.66*zoom);
            }

            float2 FrameUV(float2 paper)
            {
                return (paper-_OpeningFrame.xy)/max(.001,_OpeningFrame.zw-_OpeningFrame.xy);
            }

            float2 CurrentOnPaper(float4 flow)
            {
                return flow.xy*(_OpeningFrame.zw-_OpeningFrame.xy);
            }

            // Both meshes evaluate this identical carrier path at the opening/market seam.
            // Neighbouring grains ride a common fold; the seed only controls their stratum.
            float2 CarrierPosition(Attributes input)
            {
                float seed = input.detail.w;
                float across = input.detail.z*.159155;
                float sheet = floor(across*3);
                float fibre = frac(across*3)-.5;
                float u = frac(seed*.83+input.positionOS.x*.031+sheet*.19);
                float x = lerp(-.09,1.09,u);
                float clock = _Time.y;
                float ridge = .37+.21*sin(x*4.9+clock*.23)+.064*sin(x*9.2-clock*.37);
                float lift = x-.48;
                // Three cross sections of a folded sheet. The fibres bunch at the
                // crests and open into wider pockets on the lee side of each fold.
                float angle = x*(4.3+sheet*.91)+sheet*2.16+clock*(.23-.09*sheet);
                float thick = .035+.12*pow(.5+.5*cos(angle),2);
                float y = ridge+(sheet-1)*(.068+.31*lift*lift)+sin(angle)*(.085+.13*lift);
                y += fibre*thick*(1+.62*sin(fibre*8.9+x*4+sheet));
                float z = .52*sin(angle+.8)+fibre*.65;
                float2 uv = .5+(float2(x+fibre*.076*sin(angle),y)-.5)/(1-.14*z);
                float4 flow = ThoughtFlow(uv);
                uv += flow.xy*(1.12+.46*z);
                uv.y += flow.z*.044 + (frac(seed*57.83)-.5)*(.019+.015*abs(z));
                return lerp(_OpeningFrame.xy,_OpeningFrame.zw,uv);
            }

            static const float DrainThroatHeight = -.55;

            float2 OpeningThroat()
            {
                return _OpeningBasin.xy+float2(0,DrainThroatHeight*_OpeningBasin.w);
            }

            // Neighbouring streaks share the same bank. The near sheet folds over the
            // far sheet and both turn at a narrow seam along the bottom of the screen.
            float2 DrainMouth(float bank, float stratum)
            {
                float2 span = _OpeningFrame.zw-_OpeningFrame.xy;
                return OpeningThroat()+span*float2(.067*bank+.030*(stratum-.5),
                    .011*sin(bank*3.4)+.009*(stratum-.5));
            }

            float2 ProjectDrainGrain(float2 source, float time, float bank, float stratum,
                                     out float radius, out float front)
            {
                float scale = _OpeningBasin.w;
                float2 mouth = DrainMouth(bank,stratum);
                float2 delta = source-mouth;
                radius = length(delta)/scale;
                front = saturate(.62*stratum+.38*(1-FrameUV(source).y));
                float fall = smoothstep(0,1,time);
                float arch = 4*fall*(1-fall);
                float2 inward = delta*(1-fall);
                inward.x += scale*arch*(1.20*bank + sin(fall*4.8+bank*2.1)*.60);
                inward.y += scale*arch*(.30*(1-front) - 1.04*front);
                float depth = lerp(-5.2,4.8,front)*arch-3.4*fall;
                return mouth+Lens(float3(inward,depth));
            }

            float OpeningThreads(float2 paper)
            {
                float2 uv = FrameUV(paper);
                if (any(uv < 0) || any(uv > 1)) return 0;
                return SAMPLE_TEXTURE2D_LOD(_OpeningThreads,sampler_OpeningThreads,uv,0).r;
            }

            float OpeningBreakup(float2 position, float phase)
            {
                float2 cell = position/_OpeningBasin.w;
                float stagger = .011+.165*PaperNoise(cell*1.90);
                return smoothstep(stagger,stagger+.178,phase);
            }

            half4 WithMatrixFloor(half4 paper, float2 screen)
            {
                float phase = _InkProgress;
                float p = _OpeningBasin.z;
                if (phase >= OpeningPhraseStart || p >= .49) return paper;
                float arrival = smoothstep(0,.12,phase);
                float2 source = screen;
                float2 planeUV;
                float light;
                float2 uv = FloorTypeUV(source,planeUV,light);
                float glyph = SAMPLE_TEXTURE2D_GRAD(_OpeningFloor,sampler_OpeningFloor,uv,ddx(planeUV),ddy(planeUV)).r;
                float2 cell = floor(screen/_OpeningBasin.w*77);
                float threshold = lerp(.05,.92,PaperHash(cell));
                float release = OpeningBreakup(screen,p);
                float surviving = (1-smoothstep(threshold-.07,threshold+.07,release))*(1-smoothstep(.22,.49,p));
                float floorInk = light*glyph*.38;
                float threads = OpeningThreads(screen);
                paper.rgb = arrival*surviving*max(floorInk,threads);
                return paper;
            }

            Varyings OpeningCurrent(Attributes input)
            {
                Varyings o = (Varyings)0;
                o.rune = -1;
                o.positionCS = float4(2,2,0,1);
                float p = _OpeningFlow.w;
                if (p <= .009) return o;
                float seed = input.detail.w;
                float2 sampleAt = float2(seed,input.detail.z/6.283185);
                float2 lo = _OpeningFrame.xy, hi = _OpeningFrame.zw;
                float2 span = hi-lo;
                // Sample beyond every viewport corner with a soft radial boundary.
                float azimuth = sampleAt.x*6.283185;
                float radial = sqrt(sampleAt.y);
                float2 source = (lo+hi)*.5 + span*.94*radial*float2(cos(azimuth),sin(azimuth));
                float2 planeUV;
                float light;
                float2 uv = FloorTypeUV(source,planeUV,light);
                float coverage = SAMPLE_TEXTURE2D_LOD(_OpeningFloor,sampler_OpeningFloor,uv,0).r*sqrt(light);
                coverage = max(coverage,OpeningThreads(source));
                float flick = frac(seed*91.7+sampleAt.y*.37);
                float speedVariation = frac(sampleAt.y*79.13+seed*61.7);
                float visibility = smoothstep(.025,.30,coverage)*(1-smoothstep(.83,1,radial));
                float relay = smoothstep(.90,.995,_InkProgress)*input.destination.w;
                if (max(visibility,relay) < .005) return o;
                float bank = sin(source.x*.59+source.y*.31)+.23*sin(source.y*1.16-source.x*.24);
                float stratum = saturate(.70*frac(sampleAt.y*4)+.30*speedVariation);
                float2 throat = DrainMouth(bank,stratum);
                float reach = length((source-throat)/_OpeningBasin.w);
                // A back bank keeps descending while the first bank has already turned below.
                float delayedBank = smoothstep(.19,.87,stratum)*smoothstep(-.59,.79,bank);
                float crossing = .72+.21*saturate(reach/7)+.10*speedVariation+.25*delayedBank;
                if (p >= crossing)
                {
                    // Stagger each grain along an upward path into its typeset position.
                    float2 ink = input.destination.xy;
                    float rise = saturate((p-crossing)/lerp(.35,.56,flick));
                    float travel = smoothstep(0,1,rise);
                    float bend = travel*(1-travel)*4;
                    float2 lift = lerp(throat,ink,travel);
                    float bankCross = bank*(1.24+.32*stratum);
                    lift.x += bend*(bankCross+sin(3.3*travel+bank)*.54);
                    lift.y += bend*lerp(-.52,.68,stratum);
                    float depth = -3.4*(1-travel)+bend*lerp(-3.0,3.8,stratum);
                    float2 tip = ink+Lens(float3(lift-ink,depth*travel));
                    float4 current = ThoughtFlow(FrameUV(tip));
                    tip += CurrentOnPaper(current)*lerp(1.05,.19,travel)+float2(0,.16*current.z)*bend;
                    float depart = smoothstep(.884+.037*stratum,.999,_InkProgress);
                    if (depart > 0)
                    {
                        float2 next = CarrierPosition(input);
                        float roll = 4*depart*(1-depart);
                        tip = lerp(tip,next,depart)+float2(bankCross*.43,.57*stratum)*roll;
                    }
                    float size = lerp(lerp(.006,.017,travel)*lerp(.75,1.24,flick),
                                      .009+.004*seed,depart);
                    o.positionCS = TransformObjectToHClip(float3(tip+input.corner*size,0));
                    o.corner = input.corner;
                    float inkOpacity = visibility*lerp(.12,.94,smoothstep(0,.45,rise));
                    o.opacity = lerp(inkOpacity,input.destination.w*(.25+.38*seed),depart);
                    o.tint = .96;
                    return o;
                }

                float release = OpeningBreakup(source,p);
                visibility *= smoothstep(.02+.24*flick,.39+.31*flick,release);
                if (visibility < .005) return o;
                float dustAngle = input.detail.z+1.9*p;
                float2 drift = float2(cos(dustAngle),sin(dustAngle))*(.042+.15*flick*flick);
                source += drift*release*_OpeningBasin.w;
                float start = .031+.12*PaperNoise(source/_OpeningBasin.w*1.90)+.08*speedVariation
                            + .24*delayedBank;
                float time = pow(saturate((p-start)/(crossing-start)),1.46);
                float radius = 0, front = 0;
                float4 field = ThoughtFlow(FrameUV(source));
                float2 transport = CurrentOnPaper(field)*(1-time)*release;
                source += transport*(.47+stratum)+float2(0,field.z*.25*release);
                float2 tip = ProjectDrainGrain(source,time,bank,stratum,radius,front);
                float foreground = front*smoothstep(1.05,3.90,radius);
                float streakMix = smoothstep(.24,.68,time);
                float shutter = lerp(.0018,.008,flick*flick)*lerp(1,1.48,foreground)*streakMix;
                float earlierRadius, earlierFront;
                float2 tail = tip;
                if (shutter > 0) tail = ProjectDrainGrain(source,max(0,time-shutter),bank,stratum,earlierRadius,earlierFront);
                float2 path = tip-tail;
                float speed = length(path);
                float2 tangent = speed > .0001 ? path/speed : float2(1,0);
                float2 normal = float2(-tangent.y,tangent.x);
                float width = lerp(.006,.021,flick*flick)*lerp(.68,1.75,front)*_OpeningBasin.w;
                float tailFade = 1-smoothstep(.58,.90,time);
                // Short exposures keep individual grains visible through the densest bend.
                float trail = width+min(lerp(.011,.047,foreground)*_OpeningBasin.w,speed*.31)*tailFade;
                float2 pos = tip-path*min(.45,trail/max(.0001,speed))
                           + tangent*(input.corner.x*trail)+normal*(input.corner.y*width);
                o.positionCS = TransformObjectToHClip(float3(pos,0));
                o.corner = input.corner;
                o.isPaper = 3;
                o.rune = streakMix;
                float entering = lerp(1,.12,smoothstep(.40,.96,time));
                float thinning = lerp(1,smoothstep(.60*foreground-.07,.60*foreground+.07,flick),foreground);
                o.opacity = visibility*entering*thinning*lerp(.44,1.20,front)*lerp(.65,1.0,frac(seed*187));
                o.tint = .96;
                return o;
            }

            float MarketPaperArrival()
            {
                return smoothstep(0,2.8,_ThoughtAge);
            }

            float MarketWordAge(float group)
            {
                float delay = group < 8 ? .18+3.95*frac(group*.618034) : .22+.79*(group-8);
                return _ThoughtAge-delay;
            }

            float MarketStrokeAmount(float age)
            {
                return smoothstep(1.76,2.52,age);
            }

            float2 MarketCursorRipple(float2 position, float phase, float seed, float strength)
            {
                float2 fromCursor = position - _MarketPointer.xy;
                float2 trail = -_MarketCursorVelocity*.052;
                float follow = saturate(dot(fromCursor,trail)/max(dot(trail,trail),.001));
                float2 offset = fromCursor - trail*follow;
                float distance = length(offset);
                float speed = length(_MarketCursorVelocity);
                float range = lerp(.36,.72,saturate(speed*.09));
                if (distance > range || _MarketPointer.z < .001) return 0;
                float force = _MarketPointer.z*(1-smoothstep(.075,range,distance));
                float2 apart = offset/max(.065,distance);
                float2 sideways = float2(-apart.y,apart.x);
                float time = _Time.y;
                float wave = sin(distance*17-time*8+phase*.21);
                float puff = .34+.66*saturate(speed*.10);
                float2 flutter = float2(cos(phase+time*4.8),sin(phase-time*4.1));
                return strength*force*(apart*(.09+.21*puff+.052*wave)*lerp(.43,1.2,seed)
                    + sideways*.065*puff*wave + flutter*(.089+.12*puff)*seed
                    + _MarketCursorVelocity*.011*follow);
            }

            float2 CascadeGlyph(float2 glyph, float group, out float amount)
            {
                amount = 0;
                if (_WordCascade.w < .5) return glyph;
                float4 cue = _WordBursts[(int)clamp(group,0,13)];
                if (cue.w <= 0 || _WordCascade.z <= cue.z) return glyph;

                float h = frac(sin(dot(glyph,float2(97.17,43.91))+group*61.7)*43758.5453);
                float k = frac(sin(dot(glyph,float2(31.71,96.22))+group*28.3)*37183.741);
                float age = _WordCascade.z-cue.z;
                float2 axis = _CascadeHeading;
                float2 side = float2(-axis.y,axis.x);
                float2 local = glyph-cue.xy;
                float across = dot(local,side);
                float along = dot(local,axis);
                // One strip of a stroke peels at a time. Some original grains
                // linger at their exact letter positions as the next sheet moves.
                float fold = sin(across*3.2+along*.64+group*1.73);
                float linger = smoothstep(.70,.91,h);
                float releaseAt = .04+.16*(.5+.5*fold)+linger*.64;
                float clock = max(0,age-releaseAt);
                amount = smoothstep(0,.45+.17*k,clock);
                float cohort = floor(saturate(.5+.49*fold)*3);
                float bend = cohort-1;
                float stretch = sin(3.141593*saturate(clock/.98));
                float2 scatter = cue.xy + side*(across*(1-.36*stretch)+bend*.65*stretch)
                    + axis*(along*(1+1.14*stretch)+stretch*(.6+.38*bend));
                float flight = smoothstep(.20,1.18+.20*linger,clock);
                float2 fromSelection = glyph-_WordCascade.xy;
                float depth = .55*bend+.32*sin(across*1.27+group);
                float2 air = _WordCascade.xy + axis*(1.53+.81*cohort+.82*k)
                    + side*(dot(fromSelection,side)*.52+bend*1.18);
                float driftAge = max(0,clock-.45);
                air += side*(.56*sin(driftAge*1.12+group*.65+bend)
                    + .26*sin(across*2.8-driftAge*.73))+axis*.25*sin(driftAge+along);
                air += (air-_WordCascade.xy)*depth*.12;
                float2 middle = (_OpeningFrame.xy+_OpeningFrame.zw)*.5;
                float2 span = max(.01,(_OpeningFrame.zw-_OpeningFrame.xy)*.51);
                air = middle+span*tanh((air-middle)/span);
                float4 field = ThoughtFlow(FrameUV(glyph));
                // Returning thoughts approach along a low cross-current in successive banks.
                float sideBank = dot(fromSelection,side);
                float2 lowPass = cue.xy + side*(sin(sideBank*.72+k)*1.24)
                               + axis*(1.18+.38*sin(group+h));
                air = lerp(air,lowPass,_CascadeReturn*smoothstep(.12,.96,flight));
                float2 dust = lerp(scatter,air,flight*.87);
                dust += CurrentOnPaper(field)*(.44+.9*h)*flight
                    + side*(field.z*.27+field.w*.17)*flight;
                return lerp(glyph,dust,amount);
            }

            Varyings ThoughtCurrent(Attributes input, float thoughtAge)
            {
                if (_InkProgress < 1.0) return OpeningCurrent(input);
                Varyings output = (Varyings)0;
                float2 anchor = input.positionOS.xy;
                float group = input.positionOS.z - 1;
                float ambient = step(8,group);
                float row = group - 8;
                float variation = frac(group * .618034);
                float seed = input.detail.w;


                float phase = input.detail.z;
                float age = max(0,thoughtAge);
                float localAge = MarketWordAge(group)+thoughtAge-_ThoughtAge;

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
                float gather = smoothstep(.44+.66*order+.21*seed,1.95+.72*order+.34*seed+.48*variation,arrival);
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
                motion += _ThoughtOffsets[(int)clamp(group,0,13)].xy;
                float leave = smoothstep(.57*variation,.88+.12*variation,1-_Reveal);
                motion += leave*float2(cos(phase+age*.36),sin(phase+age*.38))*(.25+.68*seed);
                float star = step(.969,seed);
                float twinkle = pow(.5+.5*sin(phase+age*(1.54+2.7*seed)),3);
                float births = smoothstep(.05+.42*seed,.38+.51*seed,localAge);
                float entry = lerp((.06+.37*star)*(.3+.7*twinkle),.91+.09*seed,gather);
                float radius = lerp(.009+star*(.014+.008*twinkle),lerp(.0080,.0110,seed),gather);

                float4 burstCue = Intrusion();
                float delay = saturate((1+burstCue.z*anchor.x*.17)*.42)*.19;
                float scatter = burstCue.w*(1-delay)*lerp(.34,1.0,seed);
                motion += scatter*float2(-burstCue.z*.46+cos(phase)*.46,sin(phase)*.55);
                float2 grainJitter = float2(cos(phase),sin(phase))*(seed-.5)*.009*gather;
                float2 glyph = anchor + _ThoughtOffsets[(int)clamp(group,0,13)].xy;
                // Short relays of actual grains carry one thought across its neighbour.
                // Keep an unbroken core of strokes for dwell selection, including on paper.
                int word = (int)clamp(group,0,13);
                float4 node = _ThoughtNodes[word], peer = _ThoughtPeers[word];
                float activation = saturate(node.z + .86*node.w)*gather*peer.z*peer.w;
                float cohort = step(.76,seed)*step(seed,.95);
                if (cohort > 0 && activation > .004)
                {
                    float2 chord = peer.xy-node.xy;
                    float2 side = float2(-chord.y,chord.x)/max(.16,length(chord));
                    float lane = frac(phase*.38197+group*.19);
                    float beat = .5-.5*cos(6.283185*frac(age*(.12+.03*lane)+lane));
                    float travel = smoothstep(.12,.96,beat)*activation;
                    float bow = sin(travel*3.14159)*(.17+.56*lane)*sin(group*2.399+lane);
                    motion += chord*travel + side*bow;
                }
                float dispersal;
                float2 dust = CascadeGlyph(glyph,group,dispersal);
                float2 position = dust + (motion+anchor-glyph+grainJitter)*(1-dispersal);
                float hover = smoothstep(.75,2.15,localAge)*lerp(.83,1.85,dispersal);
                position += MarketCursorRipple(position,phase,seed,hover)
                    + ProjectionWake(position,1)*lerp(.75,1.65,dispersal);
                float glint = smoothstep(.972,.999,seed);
                radius = lerp(radius,.0049+.0075*seed+.010*glint,dispersal);
                output.positionCS = TransformObjectToHClip(float3(position+input.corner*radius,0));
                output.corner = input.corner;
                output.opacity = births*entry*(1-leave)*(1-.68*burstCue.w);
                output.opacity *= 1-.36*_FocusPeak*(1-saturate(node.z+node.w))*(1-dispersal);
                output.opacity *= 1+.23*_MarketPhoneCue*(1-step(.25,abs(group-5)));
                output.opacity = lerp(output.opacity,.19+.60*seed,dispersal)*_Reveal;
                output.isPaper = 4;
                output.rune = glint*dispersal;
                float settled = smoothstep(.70,.95,gather)*MarketStrokeAmount(localAge);
                float paperWash = max(step(.001,_WashPhase),_WashReverse);
                float openingGlow = 1-MarketPaperArrival();
                output.tint = lerp(.012,1,max(max(settled,paperWash),openingGlow));
                output.tint = lerp(output.tint,.86,dispersal*.66);
                return output;
            }

            Varyings MarketStar(Attributes input)
            {
                Varyings star = (Varyings)0;
                star.positionCS = float4(2,2,0,1);
                float night = _WashReverse > .5 ? 1-smoothstep(.13,.60,_WashPhase) : smoothstep(.77,1,_WashPhase);
                if (_InkProgress < 1 || night <= .001) return star;

                float depth = input.detail.y;
                float seed = input.detail.w;
                float angle = input.detail.z;
                bool formation = input.positionOS.z > .5;
                float2 direction = float2(cos(angle),sin(angle));
                float time = _Time.y;
                float2 uv = input.positionOS.xy;
                float clock = time*lerp(.43,.13,depth);
                float band = floor(uv.y*4);
                float stream = .12+.23*band+.082*sin(uv.x*5.4+clock+band*1.7)
                             + .041*cos(uv.x*10.7-clock*.72+band);
                // Only some grains join the banks. Pockets of still air remain between them.
                float bank = smoothstep(.16,.91,seed)*(1-smoothstep(.10,.38,abs(uv.y-stream)));
                uv.y = lerp(uv.y,stream,bank*lerp(.84,.49,depth));
                uv.x += lerp(.057,.018,depth)*sin(clock+uv.y*7.6);
                float4 flow = ThoughtFlow(uv);
                uv += flow.xy*lerp(1.45,.36,depth);
                uv.y += flow.z*lerp(.049,.016,depth);
                float2 basePoint = lerp(_OpeningFrame.xy,_OpeningFrame.zw,uv);
                int neighbourhood = min(13,(int)floor(angle*2.22817));
                float4 node = _ThoughtNodes[neighbourhood];
                float2 pull = node.xy-basePoint;
                float catchment = 1-smoothstep(.38,4.2,length(pull));
                float association = saturate(node.z+.76*node.w)*catchment*(.36+.51*seed);
                basePoint += pull*association+float2(-pull.y,pull.x)*association*.31;
                // Attention recruits existing background dots onto the path
                // between related phrases. Near and far parcels arrive out of phase.
                float4 peer = _ThoughtPeers[neighbourhood];
                float relay = smoothstep(.09,.73,node.z+node.w*.57)*peer.z*peer.w;
                if (relay > .001)
                {
                    float2 chord = peer.xy-node.xy;
                    float2 tangent = chord/max(.01,length(chord));
                    float2 normal = float2(-tangent.y,tangent.x);
                    float progress = .5-.5*cos(time*lerp(.91,.53,depth)+seed*6.2832);
                    float bow = sin(progress*3.14159);
                    float2 strand = node.xy+chord*progress + normal*bow*
                        ((seed-.5)*.75+.37*sin(progress*5+time*.41+neighbourhood));
                    strand += CurrentOnPaper(flow)*(depth*.24+.23)*bow;
                    basePoint = lerp(basePoint,strand,relay*smoothstep(.38,.86,seed));
                }
                float2 hover = basePoint-_MarketPointer.xy;
                float response =
                    (1-smoothstep(.12,1.55,length(hover)))*_MarketPointer.z*lerp(1,.55,depth);
                float2 position = basePoint + response*(.24*hover+.13*direction*sin(time*2.2+angle));

                float pulse = sin(angle+time*(.67+.91*seed));
                float glimmer = lerp(.76+.24*pulse,.86+.14*pulse,depth);
                float light = lerp(lerp(.19,.83,seed*seed),lerp(.25,.59,seed*seed),depth)*glimmer*(1-.48*_WeaveInk);
                float radius = lerp(lerp(.010,.028,seed*seed),lerp(.007,.016,seed*seed),depth);
                light *= .86+.26*bank+.28*flow.w+min(.29,abs(flow.z));
                star.tint = 1;
                float charge = smoothstep(.02,.98,_MarketGaze.z);
                float2 center = _MarketGaze.xy;
                float influence = 1-smoothstep(.65,3.55,length(basePoint-center));
                float2 core = center+direction*(.035+.18*seed);
                position = lerp(position,core,charge*influence);
                float age = _MarketBurst.z;
                if (_WordCascade.w > .5 && age < 1)
                {
                    center = _MarketBurst.xy;
                    influence = 1-smoothstep(.65,3.55,length(basePoint-center));
                    float expansion = 1-exp(-7*age);
                    float2 flight = center+direction*(.035+.18*seed+expansion*(.55+2.75*seed));
                    flight += _CascadeHeading*expansion*(.25+seed*1.2);
                    position = lerp(position,flight,influence*(1-smoothstep(.32,.96,age)));
                }
                if (formation)
                {
                    float amount = smoothstep(.015,.92,_MorphProgress);
                    float2 extent = _OpeningFrame.zw-_OpeningFrame.xy;
                    float2 midpoint = (_OpeningFrame.xy+_OpeningFrame.zw)*.5;
                    float2 gaze = (_MarketPointer.xy-midpoint)/extent*_MarketPointer.z;
                    float u = input.positionOS.x;
                    float v = input.positionOS.y;
                    float3 parcel = SculptureAir(_Branch,u,seed,v,time);
                    float depthBand = frac(v*29.17+u*7.51);
                    float2 rest = midpoint+extent.y*ProjectAir(parcel,time,gaze);
                    float4 air = ThoughtFlow(FrameUV(rest));
                    float phaseFront = amount*1.8 + min(.9,_Shed*3);
                    float shore = length((rest-midpoint)/extent.y);
                    float resonance = exp2(-70*pow(abs(shore-phaseFront+.94),2));
                    float engage = smoothstep(.20,.86,amount);
                    // The final seat of the object sends a travelling front through the outlying banks.
                    rest += (rest-midpoint)*(.12*resonance+.075*air.z)*engage;
                    rest += CurrentOnPaper(air)*(.59+.75*depthBand)+float2(0,air.w*.14);
                    float banks = smoothstep(.13,.24,seed);
                    position = lerp(position,rest,amount*banks);
                    position += MarketCursorRipple(position,angle,seed,amount*.62);
                    float front = smoothstep(.74,1,depthBand);
                    radius *= lerp(1,.66+.76*front+.22*resonance,amount);
                    float weight = .27+.37*front+.27*resonance+.35*air.w;
                    if (_Branch==0 || _Branch==4)
                    {
                        float life = frac(u+time*(.075+.013*floor(v*5)));
                        weight *= .18+.82*smoothstep(0,.14,life)*(1-smoothstep(.57,1,life));
                    }
                    light *= lerp(1,weight,amount);
                }
                position += ProjectionWake(position,1)*lerp(.55,1.25,seed);
                star.positionCS = TransformObjectToHClip(float3(position+input.corner*radius,0));
                star.corner = input.corner;
                star.opacity = light*_Reveal*night;
                return star;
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

            #include "ThoughtObjectPerformance.hlsl"

            Varyings StoryVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                float2 center = StoryCenter(_Branch);
                float seed = input.detail.w;
                float age = saturate(_Shed);
                float lane = saturate(.50 + input.destination.x * .15);
                float arrives = StoryArrival(_Branch) + .065 * lane;
                float gather = smoothstep(arrives-.055,arrives+.075,age);
                float2 word = center + input.destination.xy;
                float wind = sin(gather * 3.141593);
                float2 p = lerp(StorySource(_Branch),word,gather);
                p += wind * float2(sin(input.detail.z), .67+.27*cos(input.detail.z)) * (.38+.34*seed);
                p += input.corner * lerp(.008,.017,gather);
                output.positionCS = TransformObjectToHClip(float3(p,0));
                output.opacity = _Reveal * gather * (.90+.10*seed);
                output.corner = input.corner;
                output.isPaper = 0;
                output.rune = -1;
                output.tint = half3(1,1,1);
                return output;
            }

            float2 SurfaceAnchor(float beat)
            {
                float quadrant = fmod(floor(_Route),4);
                float2 place = float2(quadrant < 2 ? -1 : 1,(quadrant == 0 || quadrant == 3) ? 1 : -1);
                float relocation = smoothstep(.63,.94,beat);
                return place*float2(.61,.24)*relocation + float2(0,.15*sin(relocation*3.141593));
            }

            float3 FormationView(float3 p, float clock, float progress, bool modeled, float depth)
            {
                float volume = smoothstep(.48,.94,progress);
                float stable = modeled ? smoothstep(.75,.99,progress) : 0;
                float yaw = volume*lerp(.34*sin(clock*.83)+.22*cos(clock*.39)+.21,
                    .22+.28*sin(clock*.49)+clamp(_MarketPointer.x*.04,-.22,.22)*_MarketPointer.z,stable);
                float tilt = volume*lerp(.10+.13*sin(clock*.59),.14+.11*sin(clock*.61),stable);
                p.xz = Rotate(p.xz,yaw);
                p.yz = Rotate(p.yz,tilt);
                p.z += depth;
                p.xy *= 12.0/max(6.0,12.0-p.z);
                return p;
            }

            float2 FormationSource(float3 anchor)
            {
                if (anchor.z <= .001) return anchor.xy;
                float dispersal;
                int group = (int)floor(anchor.z*16+.5)-1;
                return CascadeGlyph(anchor.xy+_ThoughtOffsets[group].xy,group,dispersal);
            }

            float2 MaterialInlet(float u,float seed,float clock,float2 gaze,float leaving)
            {
                float band = frac(29.73*seed+u*.47)*5;
                float bank = floor(band);
                float grain = frac(band)-.5;
                float side = bank<2 ? -1 : 1;
                float3 lane;
                if (_Branch==6)
                {
                    // Downwind strokes feed cheek, bib and haunch from opposite sides.
                    float twist=u*5.9+.67*bank+clock*.26;
                    lane=float3(side*(.087+u*1.04),.22-.081*bank+u*(.15+.19*sin(twist)),
                        (bank-2)*.18+.27*sin(twist));
                    lane.y+=grain*(.021+.068*u);
                }
                else
                {
                    // Incoming sheets cup the bowl. During erosion their trajectories tip upwards.
                    float curl=u*4.9+.83*bank+clock*.23;
                    lane=float3((bank-2)*(.068+.29*u)+.11*u*cos(curl),
                        -.19+u*(.16+.31*sin(curl)+.55*leaving),.32*cos(curl)+(bank-2)*.11);
                    lane.x+=grain*(.032+.063*u);
                }
                return ProjectAir(lane,clock,gaze);
            }

            Varyings ImageDotVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                float phase = input.detail.z;
                float seed = input.detail.w;
                float clock = _Time.y;
                float4 particle = input.destination;
                if (_MorphProgress >= 1 && particle.w < .001)
                {
                    output.positionCS = float4(3,3,0,1);
                    return output;
                }
                float2 extent = max(_OpeningFrame.zw-_OpeningFrame.xy,float2(.01,.01));
                float height = min(extent.y*.75,extent.x*.94);
                float2 center = (_OpeningFrame.xy+_OpeningFrame.zw)*.5;
                float2 gaze = clamp((_MarketPointer.xy-center)/extent*2,-1,1)*_MarketPointer.z;
                float4 current = MarketFormField(center+height*particle.xy);
                float3 volume = PhotoSurface(_Branch,particle,seed,phase,clock,gaze,current);
                float approach = smoothstep(.16,.95,_MorphProgress);
                float frameScale = .89+.14*approach-.054*smoothstep(.32,.84,_Shed);
                float2 truck = float2(.028*sin(clock*.21),.012*cos(clock*.24));
                float2 rest = center+height*(volume.xy*frameScale+volume.z*truck);
                float interior = smoothstep(.35,.98,particle.z);
                float departing = smoothstep(.92,.99,_Shed);
                float headward = saturate(particle.y+.50);
                float order = _Branch == 6 ? lerp(headward,1-headward,departing) :
                    saturate(.50+.41*particle.x-.27*particle.y+.14*sin(phase));
                float fill = smoothstep(.19,.91,particle.z);
                order = saturate(.63*order+.37*fill);
                float gather = smoothstep(.025+.22*order,.69+.19*order+.10*seed,_MorphProgress);
                float settled = smoothstep(.78,.994,_MorphProgress);
                float2 source = rest;
                [branch] if (_MorphProgress < 1) source = FormationSource(input.positionOS);
                float2 position = rest;
                [branch] if (gather<1)
                {
                    float u = frac(phase*.15915494);
                    float2 sheet = center+extent.y*BirthSheet(seed,u,_Branch,clock,gaze,departing);
                    if (_Branch==6 || _Branch==4 || _Branch==0)
                    {
                        float2 inlet=center+extent.y*MaterialInlet(u,seed,clock,gaze,departing);
                        sheet=lerp(sheet,inlet,.92-.34*smoothstep(.87,.99,seed));
                    }
                    // Auxiliary dust enters from the reservoir as the printed glyphs lift.
                    if (input.detail.y<0) source=sheet;
                    float outline=smoothstep(.31,.65,gather)*(1-smoothstep(.66,.99,gather));
                    float2 shoulder=rest+float2(height*input.contour.x,0)*outline*(.61+.27*seed);
                    position = CarryGrain(source,shoulder,sheet,extent.yy,gather,seed,u,departing);
                    float open = 4*gather*(1-gather);
                    // Wind separates the coat sideways, heat carries the food grains upwards.
                    float2 drift = _Branch==6 ? float2(sign(particle.x-.035)*.11,-.052)
                        : float2(.10*sin(u*6+clock*.42),.19);
                    position += height*open*departing*drift;
                }

                // Interior grains drift more freely than the contours.
                float2 idle = ImageDotIdle(clock,seed,phase);
                position += idle*(height*.0035*interior*settled);

                float2 offset = rest-(_MarketPointer.xy-_MarketCursorVelocity*.016);
                position += ImageDotGaze(offset,height,clock,phase,idle)*interior*settled*_MarketPointer.z;

                float touch = ProjectionContact(length(offset),height*.17)*_MarketPointer.z;
                float2 passing = current.xy;
                // Switch back to the local material sample as the grain comes to rest.
                [branch] if (_MorphProgress < .96)
                    passing = lerp(MarketFormField(position).xy,current.xy,smoothstep(.65,.96,_MorphProgress));
                position += passing*height*lerp(.78,.08,gather);
                position += MarketCursorRipple(position,phase,seed,lerp(.71,.19,gather));
                position += idle*(height*.018*touch*interior*settled);
                float brightness = ImageDotBrightness(clock,seed,phase,particle.z);
                float imageAlpha = lerp(.43,.95,particle.w)*brightness*lerp(1,.43,step(.83,seed))*saturate(.81+volume.z*1.47);
                float radius = height*lerp(.00066,.00115,particle.w)*lerp(.87,1.13,seed);
                float face = _Branch==6 ? smoothstep(.14,.28,particle.y) : 0;
                float vessel = (_Branch==0 || _Branch==4) ? 1 : 0;
                radius *= 1.09+.28*vessel+.10*face+.14*saturate(volume.z*3);
                imageAlpha *= 1+.30*vessel+.18*face;
                radius = lerp(.006+.006*seed,radius,gather);
                float supply = input.detail.y>=0 ? input.detail.y :
                    abs(input.detail.y)*.44*smoothstep(0,.26,gather);
                float sourceAlpha = (.19+.60*seed)*supply;
                float tone = lerp(sourceAlpha,imageAlpha,gather)*(1+.44*touch*settled);
                float present = lerp(1,step(.001,particle.w),gather);

                output.positionCS = TransformObjectToHClip(float3(position+input.corner*radius,0));
                output.corner = input.corner;
                output.opacity = tone*present*_Reveal*_SourceBlend;
                output.tint = 1;
                return output;
            }

            Varyings SceneVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                if (input.detail.x < -2.5) return MarketStar(input);
                if (input.detail.x < -1.5)
                {
                    int group = (int)input.detail.y;
                    float2 pos = input.positionOS.xy;
                    float visible;
                    if (group == 14)
                        visible = 0;
                    else
                    {
                        pos += _ThoughtOffsets[group].xy;
                        visible = step(1,_InkProgress)*MarketStrokeAmount(MarketWordAge(group));
                        visible *= 1-.68*Intrusion().w;
                        if (_WordCascade.w > .5 && _WordBursts[group].w > 0)
                            visible *= 1-smoothstep(.03,.36,_WordCascade.z-_WordBursts[group].z);
                    }
                    output.positionCS = TransformObjectToHClip(float3(pos,0));
                    output.corner = input.corner;
                    output.opacity = visible*_Reveal;
                    output.isPaper = 2;
                    output.rune = group;
                    output.tint = 0;
                    return output;
                }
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

                if (input.positionOS.z >= 1) return ThoughtCurrent(input,_ThoughtAge);
                if (input.destination.w >= 64) return StoryVertex(input);
                if (_ImageDotFormation > .5) return ImageDotVertex(input);

                float phase = input.detail.z;
                float seed = input.detail.w;
                float origin = input.positionOS.z;
                float3 source = float3(input.positionOS.xy,0);
                [branch] if (_MorphProgress < 1 || origin <= 0 || _RelatedBuild < 1)
                    source.xy = FormationSource(input.positionOS);
                float fromCascade = step(.001,origin)*_WordCascade.w;
                float clock = _Time.y;
                float4 target = input.destination;
                bool modeled = _Branch >= 0 && _Branch < 8;
                float partGroup = modeled ? floor(target.w * .5) : 0;
                if (modeled)
                {
                    target.w -= 2 * partGroup;
                    float farFace = step(1,target.w);
                    target.w = (target.w - farFace) * (1 - .95*farFace);
                }
                float3 shape = target.xyz;
                float stream = source.y < 0.0 ? -1.0 : 1.0;
                float delay = 0.026 * seed + 0.052 * saturate(0.48 - source.y * 0.28);
                float t = saturate((_MorphProgress - delay) / (1.0 - delay));
                float release = smoothstep(.025,.19,t);
                float gatherStart = 0.37 + 0.18 * saturate(shape.y * 0.30 + 0.5);
                if (modeled)
                    gatherStart = .30+.22*saturate(.5-shape.y*.21)+.061*sin(shape.x*1.23+partGroup*.74)
                                -.085*saturate(target.w)+.043*seed;
                float gatherEnd = modeled ? gatherStart+.35+.095*(1-saturate(target.w)) : .88;
                float gather = smoothstep(gatherStart,gatherEnd,t);
                float theta = phase + stream * (1.6 * t + 3.5 * t * t);
                float wave = sin(phase * 3.0 + 13.0 * t);
                shape.xz = Rotate(shape.xz,-.072*sin(clock*.67));
                float beat = saturate(_Shed);
                float act = 0;
                float quadrant = fmod(floor(_Route),4);
                float2 place = float2(quadrant < 2 ? -1 : 1, (quadrant == 0 || quadrant == 3) ? 1 : -1);
                float2 anchor = SurfaceAnchor(beat);
                float cohesion = 1 - smoothstep(1.02,1.90,_Shed) * step(.93,frac(phase*14.77+seed*4.87));
                float ensemble=frac(phase*73.751);
                float member=ensemble<.46 ? 0 : (ensemble<.75 ? 1 : 2);
                if (modeled)
                {
                    float4 surface = PerformSurface(_Branch, shape, target.w, partGroup, seed, phase, clock, beat);
                    shape = surface.xyz;
                    target.w = surface.w;
                }
                else
                {
                    float4 performance = PerformThought(_Branch,shape,target.w,seed,phase,clock,act,beat,member);
                    shape = performance.xyz;
                    target.w = performance.w;
                }
                shape.xy += anchor * (1 - step(11.5,partGroup));
                float tremor = modeled ? .001+.003*seed : .002+.008*seed;
                shape += float3(sin(clock*1.6+phase),cos(clock*1.3+phase),sin(clock+phase))*tremor;
                float peel=(1-cohesion);
                shape += peel * float3(place.x * (.32+seed*.76), .24 + .38*sin(phase), .4 * cos(phase));
                // A thin layer of sparks stays close to the finished surface.
                float floatAge = frac(clock*(.29+.15*seed)+phase*.159155);
                float floatLife = sin(floatAge*3.141593);
                float airborne = step(.987,frac(phase*14.77+seed*4.87)) * (1 - step(11.5,partGroup));
                float2 eddy = float2(.72*cos(phase+floatAge*2.1),.38+sin(phase)*.42);
                eddy += float2(.68*floatAge,.83*floatAge);
                shape.xy += gather * airborne * floatLife * eddy * .22;
                shape.z += airborne * floatLife * .16 * sin(phase);
                float3 position;
                if (modeled)
                {
                    position = StructuralPath(_Branch,source,shape,target.xyz,partGroup,phase,seed,t,
                        smoothstep(.92,.99,_Shed));
                }
                else
                {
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
                    float3 overshoot = normalize(shape + float3(0.002, 0.001, 0.004)) *
                        sin(gather * 6.283185) * gather * (1.0 - gather) * (.24 + .38 * seed);
                    float3 dust = source + float3(float2(cos(phase), sin(phase)) * 0.46, 0.3 * wave);
                    dust.y += 1.6 * seed;
                    float3 released = lerp(dust, cloud, smoothstep(0.04, 0.33, t));
                    float band = floor(frac(phase*.31831+seed*7.41)*3);
                    float travelWave = smoothstep(.25+band*.035,.76+band*.024,t);
                    float orbitLife = sin(travelWave*3.141593);
                    float orbitAngle = phase*.48+band*2.0944+travelWave*(4.7+band*.61);
                    float3 orbit = float3(cos(orbitAngle)*(2.7+seed*1.8),
                        sin(orbitAngle)*1.72, sin(orbitAngle+.79)*3.85);
                    position = lerp(lerp(source, released, release), shape + overshoot, gather);
                    position += orbit*orbitLife*lerp(.12,.55,step(.86,seed));
                }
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
                float cloudOpacity = .21+.32*seed+.12*wave;
                if (modeled)
                {
                    float ridge = .5+.5*cos(target.x*2.3+target.y*1.1+target.z*1.8+t*7);
                    cloudOpacity *= .31+.70*ridge*ridge;
                }
                float pearl = modeled ? smoothstep(.968,.999,frac(phase*17.13+seed*2.59))
                    *smoothstep(.22,.78,target.w)*gather : 0;
                output.rune = pearl;
                {
                    position.xy += float2(cos(phase), sin(phase)) * 0.0007 * (1.0 - release);
                    float glyphRadius = lerp(lerp(.008,.011,seed),.005+.008*seed,fromCascade);
                    if (origin < -.5 && act < .5) release = max(flight, smoothstep(.34,.67,t));
                    float pointSize = frac(phase*6.31+seed*3.79);
                    float radius = lerp(glyphRadius,input.detail.x*1.45,release)*(1+.18*flight);
                    float objectRadius = modeled ? lerp(.0068,.013,pow(pointSize,2.0))+.030*pearl : lerp(.012,.023,pow(pointSize,1.55));
                    radius = lerp(radius,objectRadius,gather*(1-.45*peel));
                    radius *= 1+assembling*.44*step(.94,pointSize);
                    position.xy += input.corner * radius;
                    float surfaceTone = modeled ? saturate(1.42*pow(max(0,target.w),1.12))
                        : saturate(1.42*pow(max(0,target.w),.71));
                    float sourceLight = lerp(1.16*_GlyphOpacity,.25+.61*seed,fromCascade);
                    output.opacity = input.detail.y * lerp(lerp(sourceLight, cloudOpacity, release),surfaceTone,gather);
                }
                if (origin < -.5 && act < .5)
                {
                    float lockIn = smoothstep(.44,.70,t);
                    float lettering = max(_GlyphOpacity, .26);
                    output.opacity = lerp(lerp(lettering,.16,smoothstep(0,.65,traceFlight)),target.w,lockIn);
                }
                // Yaw exposes the far surface. A second, shallower tilt reveals the top plane.
                float volume = smoothstep(.48,.94,t);
                float push = sin(t*3.141593);
                float depth = push*(1.50*sin(theta+.8)+.42*cos(theta*2.0));
                position = FormationView(position,clock,t,modeled,depth);
                // Free grains follow the pointer; seated bricks and fixed cloth anchors stay coherent.
                float loose = modeled ? 1-gather : 1-.42*gather;
                if (loose > 0) position.xy += loose*MarketCursorRipple(position.xy,phase,seed,.92);
                output.opacity *= lerp(1,clamp(.79+.25*position.z,.30,1.23),max(push,volume));
                output.positionCS = TransformObjectToHClip(float3(position.xy,0));
                output.corner = input.corner;
                output.isPaper = modeled ? 4 : 0;
                float retention = max(step(lerp(.88,.49,target.w),frac(phase*29.73+seed*.67)), airborne*floatLife*.28);
                if (modeled)
                    retention = lerp(.56,1,smoothstep(.03,.65,target.w));
                float sparkle = .24+.76*pow(.5+.5*sin(clock*6+phase),2);
                float sparseEntry = step(assembling*.78,frac(seed*19.43+phase*7.61));
                float incoming = lerp(sparkle,1,settle)*sparseEntry;
                output.opacity *= _Reveal * _SourceBlend * lerp(1,incoming,step(-.5,origin));
                output.opacity *= lerp(1,retention*(1-.57*peel),gather);
                float3 surfaceColor = 1;
                if (modeled)
                {
                    float key = smoothstep(.18,.87,target.w);
                    surfaceColor = lerp(float3(.69,.77,.91),float3(1,.94,.85),key);
                    float leadingEdge = gather*(1-gather)*4;
                    output.opacity *= 1+.62*leadingEdge+.45*pearl;
                }
                output.tint = lerp(_ThoughtColor.rgb,surfaceColor,smoothstep(.16,.77,t));
                return output;
            }

            Varyings Vert(Attributes input)
            {
                float tag = input.positionOS.z;
                bool formation = input.detail.x > 0 && tag > 0 && tag < 1;
                if (!formation)
                {
                    Varyings scene = SceneVertex(input);
                    if (input.detail.x > 0 && tag >= 1 && _InkProgress >= 1 && _ThoughtAge < 8 && _ThoughtAge >= 0)
                    {
                        float localAge = MarketWordAge(tag-1);
                        float catchUp = smoothstep(.38+.30*input.detail.w,2.25+.32*input.detail.w,localAge);
                        float size = .009+.004*input.detail.w;
                        float2 carrier = CarrierPosition(input)+input.corner*size;
                        scene.positionCS = lerp(TransformObjectToHClip(float3(carrier,0)),scene.positionCS,catchUp);
                        scene.opacity = lerp(.25+.38*input.detail.w,scene.opacity,catchUp);
                        scene.tint = lerp(lerp(.96,.12,MarketPaperArrival()),scene.tint,catchUp);
                    }
                    if (input.detail.x >= -2 && _WashReverse > .5 && _WashPhase > .48)
                        scene.opacity *= 1-CampBank(FrameUV(input.positionOS.xy));
                    return scene;
                }

                bool extra = input.detail.y < 0;
                input.detail.y = abs(input.detail.y);
                float blend = smoothstep(0,.24,_MorphProgress);
                Varyings output = SceneVertex(input);
                output.tint = dot(output.tint,float3(.299,.587,.114));
                if (extra)
                {
                    output.opacity *= blend;
                    return output;
                }
                if (blend < 1)
                {
                    input.positionOS.z = round(tag*16);
                    Varyings source = ThoughtCurrent(input,_TransferThoughtAge);
                    output.positionCS = lerp(source.positionCS,output.positionCS,blend);
                    output.opacity = lerp(source.opacity,output.opacity,blend);
                    output.tint = lerp(source.tint,output.tint,blend);
                    output.isPaper = 4;
                    output.rune = lerp(source.rune,output.rune,blend);
                }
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
                float age = _InkProgress*3.08-start;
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
                if (_IntrusionAge < 3.8 || age > 4.2) return 0;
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

            #include "ThoughtEverydayDetails.hlsl"

            float PassingBaby(float2 p)
            {
                if (_ThoughtAge < 0 || p.y > -2.61 || p.y < -3.92) return 0;
                if (abs(_MarketHoverCue.x-4) > .2 || _MarketHoverCue.z <= 0) return 0;
                return ToddlerWalk(p, _MarketHoverCue.y, _MarketHoverCue.z);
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
                    distance = WalkMemory(q, age);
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

            float ProfileDotPhrase(float2 local, float row, float2 size)
            {
                float2 uv = local/size+.5;
                if (any(uv <= 0) || any(uv >= 1)) return 0;
                float2 grid = uv*float2(288,26);
                float2 sampleUV = (floor(grid)+.5)/float2(288,26);
                float mask = SAMPLE_TEXTURE2D(_ThoughtProfileAtlas,sampler_ThoughtProfileAtlas,
                    float2(sampleUV.x,(row+sampleUV.y)/8)).r;
                float bead = 1-smoothstep(.26,.56,length(frac(grid)-.5));
                return smoothstep(.11,.71,mask)*bead;
            }

            float PersonalizedThoughts(float2 p)
            {
                if (_ThoughtProfileReady < .5) return 0;
                if (_ThoughtAge >= 0)
                {
                    float enter = smoothstep(0,.48,_ThoughtAge)
                        *(1-_WordCascade.w*smoothstep(0,.65,_WordCascade.z));
                    float sale = ProfileDotPhrase(p-float2(4.05,1.63),0,float2(4.8,.65));
                    float character = ProfileDotPhrase(p-float2(-3.76,-3.08),2,float2(4.9,.58));
                    return max(sale,character*.69)*enter;
                }
                float caption = 0;
                if (_Branch == 2) caption = ProfileDotPhrase(p-float2(.12,-3.02),1,float2(6.4,.63));
                if (_Branch == 7) caption = ProfileDotPhrase(p-float2(.12,-3.02),3,float2(6.4,.63));
                return caption*.72*_RelatedBuild*(1-smoothstep(.01,.24,_MorphProgress));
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
                if (_ThoughtProfileReady > .5)
                {
                    float thought = floor(4*seed);
                    float cell = fmod(abs(row+floor(seed*71)),16);
                    float2 profileUV = float2((cell+frac(lane.x))/16,
                        (4+thought+frac(lane.y))/8);
                    float typed = SAMPLE_TEXTURE2D(_ThoughtProfileAtlas,sampler_ThoughtProfileAtlas,profileUV).r;
                    mark = lerp(typed,mark,step(.88,seed)*.55);
                }
                return mark*gap*tail*(.11+.23*depth);
            }

            float OpeningThought(float2 p)
            {
                float phase = saturate((_InkProgress-.335)/.645);
                float rain = max(CodeRain(p+float2(.073,0),phase,.26),
                    max(CodeRain(p+float2(.18,.29),phase,.60),CodeRain(p,phase,1)));
                float arrive = smoothstep(.32,.53,phase);
                float depart = smoothstep(.63,.985,phase);
                float scale = lerp(.57,1,arrive);
                float2 perspective = float2(p.x/scale,p.y/(scale+.09*(1-arrive)));
                perspective.x += p.y*.21*(1-arrive);
                float2 island = floor(p*2.16);
                float id = InkHash(island);
                float tangent = id*6.283185+phase*(2.6+id*5.4);
                float2 jet = float2(cos(tangent),sin(tangent));
                float broken = smoothstep(.62+id*.10,.92+id*.05,phase);
                perspective += jet*((1-arrive)*.12+broken*(1.30+2.8*id));
                float caption = OpeningPhrase(perspective)*arrive*(1-smoothstep(.74,1,phase));
                float halo = OpeningPhrase(perspective*1.15+float2(.51,-.16))*(1-arrive)*.24;
                float fallApart = smoothstep(.23+id*.14,.45+id*.12,phase);
                float grains = Stipple(p*.34-jet*(broken+fallApart*.43), .16)*
                    max(broken,fallApart*(1-arrive)*.80)*(1-depart)*.74;
                return max(max(caption,halo),max(grains,rain*lerp(1,.36,arrive)))*
                    smoothstep(0,.105,phase)*(1-smoothstep(.89,1,phase));
            }

            half4 RenderInk(float2 position)
            {
                if (_InkProgress >= 1.0)
                {
                    float4 cue = Intrusion();
                    float profile = PersonalizedThoughts(position)*(1-.70*cue.w)*_Reveal;
                    float shade = max(RenderIntrusion(position,cue),
                        max(Surround(position),profile));
                    if (_WeaveInk > .001)
                        shade = max(shade,_WeaveInk*SAMPLE_TEXTURE2D(_WeaveMap,sampler_WeaveMap,FrameUV(position)).r);
                    float scene = smoothstep(.66,.99,_MorphProgress);
                    if (scene > .001 && _Branch >= 0 && _Branch < 8)
                        shade = lerp(shade, _ImageDotFormation > .5 ? 0 : _Reveal *
                            SceneBackdrop(position,_Branch,saturate(_Shed),_Time.y),scene);
                    return half4(shade.xxx,1);
                }

                return WithMatrixFloor(half4(0,0,0,1),position);
            }

            half4 WordImpression(Varyings input)
            {
                float group = input.rune;
                float2 tile = float2(fmod(group,4),floor(group*.25));
                float2 uv = (tile + input.corner*.5 + .5)*.25;
                if (group < 14)
                {
                    float stroke = SAMPLE_TEXTURE2D(_WordMasks,sampler_WordMasks,uv).r;
                    return half4(0,0,0,input.opacity*stroke);
                }
                float2 dx = float2(max(fwidth(uv.x)*.48,.00026),0);
                float2 dy = float2(0,max(fwidth(uv.y)*.48,.00050));
                float a = SAMPLE_TEXTURE2D(_WordMasks,sampler_WordMasks,uv+dx).r;
                float b = SAMPLE_TEXTURE2D(_WordMasks,sampler_WordMasks,uv-dx).r;
                float c = SAMPLE_TEXTURE2D(_WordMasks,sampler_WordMasks,uv+dy).r;
                float d = SAMPLE_TEXTURE2D(_WordMasks,sampler_WordMasks,uv-dy).r;
                float outline = saturate(max(max(a,b),max(c,d))-min(min(a,b),min(c,d)));
                outline = 1-(1-outline)*(1-outline);
                return half4(0,0,0,input.opacity*outline);
            }

            float CampBank(float2 uv)
            {
                float order = .63*uv.x+.29*uv.y+.061*sin(uv.x*7.7-uv.y*2.3);
                float4 flow = ThoughtFlow(uv);
                order += flow.z*.031;
                return smoothstep(order-.095,order+.095,(_WashPhase-.49)*2.3-.12);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                if (input.isPaper == 2) return WordImpression(input);
                if (input.isPaper == 3)
                {
                    float along = input.corner.x*.5+.5;
                    float taper = lerp(1,lerp(.40,.99,sqrt(along)),input.rune);
                    float edge = length(float2(input.corner.x,input.corner.y/taper));
                    float aa = clamp(.5*fwidth(edge),.06,.52);
                    float streak = (1-smoothstep(.88-aa,.88+aa,edge))*lerp(1,lerp(.39,1,along),input.rune);
                    return half4(input.tint,streak*saturate(input.opacity));
                }
                if (input.isPaper == 1)
                {
                    float3 pigment = saturate(RenderInk(input.corner).rgb);
                    if (_InkProgress < 1)
                    {
                        return half4(pigment,1);
                    }
                    if (_WashPhase >= 1)
                    {
                        if (_WashReverse < .5) return half4(pigment,1);
                        half sky = PassageDots(FrameUV(input.corner),_Time.y);
                        return half4(sky.xxx,1);
                    }
                    float density = max(pigment.r,max(pigment.g,pigment.b));
                    half paper = pow(1-density,3.4);
                    if (_WashPhase > 0)
                    {
                        float fibre = PaperNoise(input.corner*2.4)+.34*PaperNoise(input.corner*11.8)-.67;
                        float wet = 0;
                        [loop] for (int i=0;i<14;i++)
                            wet = max(wet,MarketInkOnPaper(input.corner,_WashSources[i],_WashPhase,fibre,_WashReach));
                        paper = _WashReverse > .5 ? lerp(pigment.r,1,wet) : lerp(paper,pigment.r,wet);
                    }
                    if (_WashReverse > .5 && _WashPhase <= 0) return half4(pigment,1);
                    if (_WashPhase <= 0 && _WashReverse < .5)
                        paper *= MarketPaperArrival();
                    if (_WashReverse > .5 && _WashPhase > .48)
                    {
                        float2 uv = FrameUV(input.corner);
                        paper = lerp(paper,PassageDots(uv,_Time.y),CampBank(uv));
                    }
                    return half4(paper,paper,paper,1);
                }
                float d = length(input.corner);
                float aa = clamp(fwidth(d)*0.5,0.07,0.52);
                half edge = 1.0 - smoothstep(0.83-aa,0.83+aa,d);
                if (input.isPaper == 4 && input.rune > .001)
                {
                    // Only the rare large grains have a pearl core and a wider, faint halo.
                    float halo = .78*exp2(-22*d*d) + .20*exp2(-4.8*d*d);
                    edge = lerp(edge,halo*(1-smoothstep(.85,1,d)),input.rune);
                }
                return half4(input.tint,edge * saturate(input.opacity*1.18));
            }
            ENDHLSL
        }
    }
}
