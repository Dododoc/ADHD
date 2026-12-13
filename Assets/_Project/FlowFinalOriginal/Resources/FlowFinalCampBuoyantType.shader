Shader "Hidden/Capstone/FlowFinalCampBuoyantType"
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
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "../MarketLetterBurst.hlsl"

            // Assembly, opacity, reading progress and attention from a nearby thought.
            float4 _Ink;
            float4 _Rhythm; // time, phrase phase, motion weight, reserved
            float4 _Flight; // tail: offset to parent, mode 1, collapse. Main: scale, group, mode 2, age.
            float4 _Page;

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
                float glint : TEXCOORD2;
                float2 edge : TEXCOORD3;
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
                drift+=(pulse+.20*_Ink.w)*loose*(1-.65*_Ink.z)*(plume*(.22+.14*seed)+local*.12);
                float landed=smoothstep(seed*.20,.70+.22*seed,_Ink.x);
                float2 xy=grain.position.xy+em*((wordLift+drift)*_Rhythm.z+plume*(1-landed)*(.24+.78*seed));
                float radius=clamp(em*.031,.65,1.85)*(.86+.29*seed);
                float alpha=_Ink.y*smoothstep(0,.36,_Ink.x)*(.82+.18*seed);
                float glint=0;
                if (_Flight.z==1)
                {
                    float2 home=_Flight.xy;
                    float arrival=smoothstep(seed*.24,.68+.32*seed,_Ink.x);
                    float returning=smoothstep(seed*.25,1,_Flight.w);
                    float u=arrival*(1-returning);
                    float2 arc=float2(-home.y,home.x)*(.14+.26*grain.noise.y)*sin(angle+u*1.72);
                    xy=lerp(home+grain.position.xy*.08,xy,u)+arc*4*u*(1-u);
                    alpha*=lerp(.18,1,u);
                }
                if (_Flight.z==2 && _Flight.w>0)
                {
                    float units=_Flight.x;
                    float amount;
                    float2 glyph=grain.position.xy/units;
                    float2 dust=MarketLetterBurst(glyph,_Flight.y,float2(0,0),_Flight.w,amount);
                    xy+=units*(dust-glyph)-(xy-grain.position.xy)*amount;
                    glint=smoothstep(.972,.999,seed);
                    radius=lerp(radius,units*(.0049+.0075*seed+.010*glint),amount);
                    glint*=amount;
                    alpha=lerp(alpha,.19+.60*seed,amount)*MarketLetterFade(_Flight.w,seed);
                }
                float4 p=float4(xy+grain.corner*radius,0,1);
                float2 pixel=mul(unity_ObjectToWorld,p).xy;
                Varyings o;
                o.pos=UnityObjectToClipPos(p);
                o.edge=min(pixel-_Page.xy,_Page.zw-pixel);
                o.corner=grain.corner;
                o.opacity=alpha;
                o.glint=glint;
                return o;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                clip(min(input.edge.x,input.edge.y));
                float r=length(input.corner);
                float aa=clamp(fwidth(r)*.5,.07,.52);
                float edge=1-smoothstep(.83-aa,.83+aa,r);
                float halo=.78*exp2(-22*r*r)+.20*exp2(-4.8*r*r);
                edge=lerp(edge,halo*(1-smoothstep(.85,1,r)),input.glint);
                return half4(1,1,1,edge*saturate(1.18*input.opacity));
            }
            ENDHLSL
        }
    }
}
