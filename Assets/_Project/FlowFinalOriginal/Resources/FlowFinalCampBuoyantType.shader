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
            #define FLOW_FILM_STROKES
            #include "../FilmInk.hlsl"

            // Assembly, opacity, reading progress and attention from a nearby thought.
            float4 _Ink;
            float4 _Rhythm; // time, phrase phase, motion weight, reserved
            float4 _Flight; // z: 1 tail, 2 burst, 3 entrance, 4 defocus, 5 reading lift. w: age or amount.
            float4 _Page;
            float4 _TailBrush; // tip xy, trailing displacement zw in label coordinates
            float _TailTouch;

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
                half defocus : TEXCOORD4;
                half3 tint : TEXCOORD5;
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
                if (_Flight.z==3)
                {
                    // Match FlowFinalMarket's local bloom and carrier handoff. Camp glyphs
                    // are drawn in label-local pixels, so reconstruct the common paper origin.
                    float units=max(_Flight.x,.001), age=_Flight.w, u=saturate(age/3.3);
                    float2 screenOrigin=mul(unity_ObjectToWorld,float4(0,0,0,1)).xy;
                    float pixelScale=max(.001,abs(unity_ObjectToWorld._m00));
                    float2 node=(screenOrigin-.5*(_Page.xy+_Page.zw))*float2(1,-1)/(pixelScale*units);
                    float2 glyph=grain.position.xy/units;
                    float2 direction=float2(cos(angle*2.17),sin(angle*2.17));
                    float2 bloom=glyph*smoothstep(0,.78,u)+direction*(.28+1.2*seed)*sin(3.14159*u);
                    xy=lerp(units*bloom,xy,smoothstep(.52,1,u));

                    // Seed the same five horizontal banks without creating a second particle mesh.
                    float sheet=floor(grain.noise.y*3);
                    float along=frac(seed*.83+(node.x+glyph.x)*.031+sheet*.19);
                    float lane=floor(5*frac(grain.noise.y*13.71+seed*2.37));
                    float2 carrier=float2((along-.5)*13,(lane-2)*.88+.54*sin(7*along+.8*lane)+.30*cos(angle));
                    float catchUp=smoothstep(.27+.22*seed,1.44+.27*seed,age);
                    float side=node.x+glyph.x<0 ? -1 : 1;
                    carrier+=float2(side*(.80+seed*1.4),.32*sin(angle+catchUp*4))*4*catchUp*(1-catchUp);
                    xy=lerp(units*(carrier-node),xy,catchUp);
                    float birth=smoothstep(.05+.42*seed,.38+.51*seed,age);
                    alpha*=birth*smoothstep(.32,.88,catchUp)*lerp(.26,1,smoothstep(0,.9,u));
                    radius=lerp(units*(.007+.004*seed),radius,catchUp);
                }
                float3 tint=1;
                if (_Flight.z==6)
                {
                    // IMGUI uses top-down pixels while the player is bottom-up.
                    float2 size=_Page.zw-_Page.xy;
                    float2 centre=mul(unity_ObjectToWorld,float4(0,0,0,1)).xy;
                    float2 target=mul(unity_ObjectToWorld,float4(xy,0,1)).xy;
                    float2 hub=(centre-_Page.xy)/size;
                    float2 uv=(target-_Page.xy)/size;
                    float mass,scale;
                    float2 flightUV;
                    float u=smoothstep(.17*seed,.78+.22*seed,_Ink.x);
                    FilmStroke(float2(uv.x,1-uv.y),float2(hub.x,1-hub.y),grain.noise,u,flightUV,tint,mass,scale);
                    float2 pixel=_Page.xy+float2(flightUV.x,1-flightUV.y)*size;
                    xy=mul(unity_WorldToObject,float4(pixel,0,1)).xy;
                    radius*=scale;
                    alpha=_Ink.y*(.82+.18*seed)*mass;
                }
                if (_Flight.z==1)
                {
                    // Bend the strokes around the swept segment. A minority of
                    // grains peel off and curl downstream, then return with the wake.
                    if (_TailTouch>.002)
                    {
                        float2 trail=_TailBrush.zw;
                        float2 delta=xy-_TailBrush.xy;
                        float along=saturate(dot(delta,trail)/max(1,dot(trail,trail)));
                        float2 offset=delta-trail*along;
                        float dist=length(offset)/em;
                        float speed=saturate(length(trail)/82);
                        float contact=(1-smoothstep(.12,1.95+1.15*speed,dist))
                            *(1-.48*along)*_TailTouch;
                        float2 radial=offset/max(em*.28,length(offset));
                        float2 tangent=float2(-radial.y,radial.x);
                        float wave=sin(dist*5-t*7+.28*syllable);
                        float2 flutter=float2(cos(angle+t*4.8),sin(angle-t*4.1));
                        float peel=smoothstep(.56,.96,seed);
                        float2 ripple=radial*(.095+.10*speed+.035*wave)
                            +tangent*(.057*wave)-trail*.0016;
                        float2 flurry=radial*(.28+.22*speed)+flutter*(.23+.17*speed)
                            +tangent*(.18*sin(curl))-trail*.0017;
                        xy+=em*contact*(ripple+flurry*peel);
                        radius*=1+.16*contact*peel;
                    }
                    float2 home=_Flight.xy;
                    float arrival=smoothstep(seed*.24,.68+.32*seed,_Ink.x);
                    float lane=grain.position.x/em*.36+grain.position.y/em*.54;
                    float lag=saturate(.44+.17*lane+.21*(seed-.5));
                    float returning=smoothstep(.28*lag,.77+.23*lag,_Flight.w);
                    float u=arrival*(1-returning);
                    float2 side=float2(-home.y,home.x);
                    float2 arc=side*(.065+.052*sin(lane+u*1.72));
                    arc+=em*(float2(.42*sin(lane+u*2.5),.47*cos(lane-u*2))
                        +.40*(grain.noise-.5));
                    // The chosen phrase drifts into the centre. Other echoes
                    // are carried part way in the same current as they fade.
                    float ripple=smoothstep(.18*lag,1,-_Flight.w);
                    u*=1-.23*ripple;
                    xy=lerp(home+grain.position.xy*.30,xy,u)+arc*4*u*(1-u);
                    alpha*=lerp(.12,1,u)*(1-smoothstep(.48,1,returning));
                    radius*=lerp(.64,1,u);
                    tint=lerp(float3(.98,.9,.78),1,u);
                }
                if (_Flight.z==2 && _Flight.w>0)
                {
                    float units=_Flight.x;
                    float amount;
                    float2 glyph=grain.position.xy/units;
                    float2 origin=mul(unity_ObjectToWorld,float4(0,0,0,1)).xy;
                    float2 hub=(.5*(_Page.xy+_Page.zw)-origin)*float2(1,-1)/
                        max(.001,abs(unity_ObjectToWorld._m00)*units);
                    float2 dust=MarketLetterBurst(glyph,float2(0,0),hub,grain.noise,_Flight.w,amount);
                    xy+=units*(dust-glyph)-(xy-grain.position.xy)*amount;
                    glint=smoothstep(.972,.999,seed);
                    radius=lerp(radius,units*(.0048+.0041*seed+.003*glint),amount);
                    glint*=amount;
                    alpha=lerp(alpha,.17+.39*seed,amount)*MarketLetterFade(_Flight.w,seed);
                    tint=lerp(1,float3(.98,.9,.78),amount);
                }
                if (_Flight.z==5)
                {
                    // The label's transform supplies the overall scale. Curve the
                    // strokes slightly at its centre without shifting the text.
                    float inflate=saturate(_Flight.w);
                    float2 arc=grain.position.xy*float2(.28,.58)/em;
                    float dome=exp2(-dot(arc,arc));
                    float breath=sin(t*2.15+.28*dome);
                    xy+=grain.position.xy*inflate*(.028*(dome-.64)+.009*breath);
                    alpha*=1+.08*inflate;
                }
                // Match the market grain's Gaussian footprint and energy at each
                // width. C# applies the separate fade for covered phrases.
                float blur=_Flight.z==4 ? saturate(_Flight.w) : 0;
                float spread=1+3.8*blur;
                float defocus=saturate(3*blur);
                radius*=spread;
                alpha/=spread*spread*lerp(1,.34,defocus);
                float4 p=float4(xy+grain.corner*radius,0,1);
                float2 pixel=mul(unity_ObjectToWorld,p).xy;
                Varyings o;
                o.pos=UnityObjectToClipPos(p);
                o.edge=min(pixel-_Page.xy,_Page.zw-pixel);
                o.corner=grain.corner;
                o.opacity=alpha;
                o.glint=glint;
                o.defocus=defocus;
                o.tint=tint;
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
                if (input.defocus>0)
                    edge=lerp(edge,exp2(-6*r*r)*(1-smoothstep(.84,1,r)),input.defocus);
                return half4(input.tint,edge*saturate(1.18*input.opacity));
            }
            ENDHLSL
        }
    }
}
