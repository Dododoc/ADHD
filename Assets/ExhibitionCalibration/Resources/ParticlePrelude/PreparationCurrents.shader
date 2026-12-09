Shader "Hidden/ParticlePrelude/PreparationCurrents"
{
    SubShader
    {
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            float4x4 _PixelToClip;
            float4 _State; // cyclic time, observed readiness, handoff, opening
            float _UnitPixels, _ArrivalOpacity;

            struct Grain { float4 sampleData : POSITION; float2 corner : TEXCOORD0; float4 seed : COLOR; };
            struct Varyings { float4 pos : SV_POSITION; float2 corner : TEXCOORD0; float light : TEXCOORD1; };

            float2 rotate(float2 p, float a)
            {
                float s, c;
                sincos(a, s, c);
                return float2(c*p.x - s*p.y, s*p.x + c*p.y);
            }

            Varyings vert(Grain v)
            {
                const float tau = 6.283185307;
                float u = v.sampleData.x, layer = v.sampleData.y, t = _State.x;
                float ready = _State.y, handoff = _State.z, open = _State.w;
                float a = tau*u + 2.1*layer + (5.0 - 2.0*layer)*t;
                float2 circular = float2(cos(a), sin(a));
                // Each ribbon is a tilted ellipse, broken into fine, slightly wavy strands.
                float strand = .028*sin(3*a + tau*v.seed.b) + .07*(v.seed.r - .5);
                float radial = 1.0 - .12*layer + strand;
                float2 ring = float2(radial*circular.x, radial*(.37 + .07*layer)*circular.y);
                ring.y += .06*sin(2*a + 2*t + layer);
                ring = rotate(ring, -.49 + .94*layer + .12*sin(3*t + layer));
                ring += float2(.05*cos(layer*2 + t), .035*sin(2*t + layer));

                // Only readiness binds the floating dust to increasingly complete arcs.
                // Time alone keeps the dust breathing at the current stage.
                float progress = saturate((ready - .16*layer) / (1.0 - .16*layer));
                float tip = lerp(.18 - .055*layer, 1.065, progress);
                float bound = 1.0 - smoothstep(tip - .065, tip + .03, u);
                float wander = tau*v.seed.g + 3*t;
                float2 loose = ring * (.56 + .43*v.seed.a)
                    + (.08 + .22*v.seed.r)*float2(cos(wander), sin(wander + a));
                float2 path = lerp(loose, ring, bound);

                // A sphere of specks makes the opening and the arrival match the fixation point.
                float h = 2*v.seed.b - 1.0;
                float phi = tau*v.seed.g + .18*sin(6*t + h);
                float rr = sqrt(saturate(1.0 - h*h));
                float2 sphere = float2(rr*cos(phi), .83*h + .21*rr*sin(phi));
                float shell = open*(1.0 - handoff);
                float2 pos = lerp(sphere, path, shell);
                float depthLight = .64 + .36*(.5 + .5*circular.y);
                float ribbonLight = lerp(.10 + .15*v.seed.z, .64 + .32*v.seed.b, bound) * depthLight;
                float sphereLight = (.50 + .44*v.seed.r) * smoothstep(.59, .85, v.seed.a);
                float light = lerp(sphereLight, ribbonLight, shell);
                float pixelRadius = lerp(max(.85, _UnitPixels*(.013 + .015*v.seed.r)),
                    max(.85, _UnitPixels*(.0042 + .0036*v.seed.r)), shell);
                if (layer > 2.5)
                {
                    pos = 0;
                    light = lerp(1.0, .60, shell);
                    pixelRadius = max(1.2, _UnitPixels*lerp(.071, .008, shell));
                }
                Varyings o;
                o.pos = mul(_PixelToClip, float4(pos + v.corner*pixelRadius/_UnitPixels, 0, 1));
                o.corner = v.corner;
                o.light = light * _ArrivalOpacity;
                return o;
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                float d = length(i.corner);
                float aa = max(.16, fwidth(d)*.65);
                return fixed4(.94, .965, 1, i.light*(1.0 - smoothstep(.78-aa, .78+aa, d)));
            }
            ENDCG
        }
    }
}
