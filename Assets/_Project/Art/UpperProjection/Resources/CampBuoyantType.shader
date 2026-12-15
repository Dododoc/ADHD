Shader "Hidden/Capstone/CampBuoyantType"
{
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            // Assembly, opacity, reading progress and attention from a nearby thought.
            // Survey only: the last component selects the wall style, negative for its underprint.
            float4 _Ink;
            float4 _Rhythm; // time, phrase phase, motion weight, release phase (-1 at rest)
            float _ScatterRadius;
            float _SurveyInk;
            float4 _ChoiceBounds; // entry rectangle in the label mesh's coordinates

            struct Grain
            {
                float4 position : POSITION;
                float2 corner : TEXCOORD0;
                float4 frame : TEXCOORD1; // glyph center, fitted em, syllable index
                float2 noise : TEXCOORD2;
            };
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 corner : TEXCOORD0;
                float opacity : TEXCOORD1;
                half3 color : COLOR;
            };

            Varyings Vert(Grain grain)
            {
                float t=_Rhythm.x, key=_Rhythm.y+grain.position.z*2.39996;
                float seed=grain.noise.x, angle=grain.noise.y*6.283185;
                float em=grain.frame.z, syllable=key+.74*grain.frame.w;
                float beat=t*(.90+.27*frac(key*.713))+key;
                float2 wordLift=float2(.066*sin(beat*.77+key),.146*(cos(beat)+.15*sin(beat*1.57-key)));
                float swell=t*(.93+.23*frac(syllable*.37))+syllable;
                float2 local=(grain.position.xy-grain.frame.xy)/em;
                float2 drift=float2(.029*sin(swell*.87),.078*cos(swell));
                drift+=float2(-local.y,local.x)*(.037*sin(swell*.83));

                // Only the outer grains leave the stroke. Their return occupies about half a second.
                float cycle=frac(t/(3.65+.60*frac(key*.31+.29))+frac(key*.38197)-.012*grain.frame.w-.017*seed);
                float pulse=smoothstep(.15,.25,cycle)*(1-smoothstep(.27,.39,cycle));
                float loose=smoothstep(.71,.94,frac(angle*9.37+seed*17.69));
                float curl=angle+t*(.63+.29*seed);
                drift+=float2(cos(curl),sin(curl*1.13+angle))*(.008+.014*loose);
                float turn=angle+pulse*(1.27+.39*sin(angle));
                float2 plume=float2(cos(turn),.82*sin(turn));
                drift+=(pulse+(_SurveyInk>.5 ? 0 : .20*_Ink.w))*loose*(1-.65*_Ink.z)*(plume*(.22+.14*seed)+local*.12);
                float landed=smoothstep(seed*.20,.70+.22*seed,_Ink.x);
                float2 xy=grain.position.xy+em*((wordLift+drift)*_Rhythm.z+plume*(1-landed)*(.24+.78*seed));
                float radius=clamp(em*.031,.65,1.85)*(.86+.29*seed);
                Varyings o;
                o.color=1;
                float fieldOpacity=1;
                if (_SurveyInk > .5)
                {
                    // A stable stroke remains legible while its outer grains follow short curved paths.
                    float fringe=smoothstep(.69,.90,seed);
                    float arc=(1-landed)*fringe;
                    float bend=turn+.72*arc;
                    float2 offset=float2(cos(bend),.76*sin(bend))*(.19+.30*seed)*arc;
                    float2 jitter=float2(cos(angle),sin(angle))*seed*.009;
                    xy=grain.position.xy+em*(jitter+offset+_Rhythm.z*(wordLift+drift));
                    radius=em*lerp(.014,.025,grain.noise.y);
                    o.color=lerp(half3(1,.98,.94),half3(.83,.65,.50),.12*seed+.76*arc);
                    if (_Ink.w < 0)
                    {
                        // Attenuate bright scenery directly behind the strokes.
                        // No field texture or rectangular backdrop.
                        radius=em*.114;
                        o.color=0;
                        fieldOpacity=.22;
                    }
                    else if (_ChoiceBounds.z > _ChoiceBounds.x && _ChoiceBounds.w > _ChoiceBounds.y)
                    {
                        // Keep a readable spine. The other grains drift in nested eddies,
                        // arriving in small waves rather than shrinking a rectangular grid.
                        float scatter=frac(37.73*seed+.17*grain.noise.y);
                        float entropy=frac(17.37*grain.noise.y+9.83*seed);
                        float pull=smoothstep(.14*entropy,.76+.23*scatter,_Ink.z);
                        float free=1-pull;
                        // Wall choices reserve a larger share of grains for the
                        // Hangul strokes, without moving the gaze target.
                        float clarity=saturate(_Ink.w);
                        float halo=smoothstep(.69+.17*clarity,.75+.20*clarity,seed);
                        float breeze=t*(.28+.38*entropy)+key;
                        float phase=angle+.39*sin(breeze+angle)+.17*cos(breeze*.59-angle);
                        float2 ray=float2(cos(phase),sin(phase));
                        float2 tangent=float2(-ray.y,ray.x);
                        // Decouple size from polar angle, so larger dots do not all sit below the word.
                        float sizeKey=frac(53.14*scatter+19.87*entropy);
                        radius=em*lerp(.017,.028,sizeKey)*(1+.11*pull+halo*free*(.22+.38*entropy));
                        float2 lo=_ChoiceBounds.xy+radius;
                        float2 hi=_ChoiceBounds.zw-radius;
                        float2 cloud=ray*(.23+.72*scatter)*(.91+.09*sin(1.73*breeze+angle));
                        cloud.x+=.135*sin(cloud.y*4.6+key+t*.45)*(1-abs(cloud.x));
                        cloud.y+=.085*cos(cloud.x*3.1-key+t*.32)*(1-abs(cloud.y));
                        cloud+=tangent*(.07*cos(breeze*1.17+angle)+.64*pull*free);
                        float mist=.51+.33*entropy+.14*sin(breeze*2+angle);
                        if (clarity>0)
                        {
                            // Small irregular arcs of amber drift at the perimeter.
                            // They light up in the visitor's gaze and flow into the
                            // word while its strokes retain their natural spacing.
                            float sweep=.5+.5*cos(2*phase-1.37*t+key+.59*sin(phase*3+.57*t));
                            float distanceToWord=.62+.28*scatter+.055*sin(breeze+3*phase);
                            float2 orbit=ray*distanceToWord+tangent*(.08*cos(breeze)+.55*pull*free);
                            float2 home=lerp(lo,hi,.5+.5*orbit);
                            xy=lerp(xy,home,halo*free);
                            float lit=(.24+.50*sweep*sweep)+.49*smoothstep(.02,.39,_Ink.z);
                            fieldOpacity=lerp(1,mist*lit,halo*free);
                            o.color=lerp(o.color,half3(1,.83,.54),halo*free*(.41+.43*sweep)+.23*pull);
                        }
                        else
                        {
                            float2 home=lerp(lo,hi,.5+.5*cloud);
                            xy=lerp(xy,home,halo*free);
                            mist*=.57+.43*smoothstep(.09,.46,abs(cloud.y));
                            fieldOpacity=lerp(1,mist,halo*free);
                            o.color=lerp(o.color,half3(1,.89,.68),pull*(.18+.35*halo));
                            xy=clamp(xy,lo,hi);
                        }

                        // After confirmation only. Compress the actual glyph, then release
                        // fast sparks and a slower core. The drawing never changes a hit test.
                        if (_Rhythm.w >= 0)
                        {
                            float u=saturate(_Rhythm.w);
                            float charge=smoothstep(.015,.19,u);
                            float flight=saturate((u-.17-.09*entropy)/.74);
                            float travel=1-pow(1-flight,3.4);
                            float glow=charge*(1-smoothstep(.21,.45,u));
                            float speed=.14+.81*scatter*scatter;
                            float heading=angle+.08*sin(angle*11+key);
                            float2 path=float2(cos(heading),sin(heading))*(speed*travel);
                            path+=tangent*(.12*travel*flight*(entropy-.5));
                            path.y-=.17*flight*flight;
                            xy=xy*(1-.84*charge)+path*_ScatterRadius;
                            radius*=1+.66*glow+.46*entropy-.63*flight;
                            fieldOpacity=(1-smoothstep(.23+.24*entropy,.80+.19*entropy,flight));
                            o.color=lerp(half3(1,.97,.88),half3(1,.62,.27),saturate(flight*1.35+.25*entropy));
                        }
                    }
                }
                o.pos=UnityObjectToClipPos(float4(xy+grain.corner*radius,0,1));
                o.corner=grain.corner;
                o.opacity=_Ink.y*smoothstep(0,.36,_Ink.x)*(.82+.18*seed)*fieldOpacity;
                return o;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float r=length(input.corner);
                if (_SurveyInk>.5 && _Ink.w<0)
                {
                    float fade=saturate(1-r*r);
                    return half4(0,0,0,input.opacity*fade*fade*fade);
                }
                float aa=clamp(fwidth(r)*.5,.07,.48);
                return half4(input.color,(1-smoothstep(.88-aa,.88+aa,r))*input.opacity);
            }
            ENDHLSL
        }
    }
}
