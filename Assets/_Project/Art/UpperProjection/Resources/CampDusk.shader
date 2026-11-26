Shader "Hidden/Capstone/CampDusk"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _CampScene ("Time, depth, interruption, scattering", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Overlay" }
        Pass
        {
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Fragment
            #pragma target 3.5
            #include "UnityCG.cginc"

            float4 _CampScene;

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * .1031);
                q += dot(q,q.yzx + 33.33);
                return frac((q.x+q.y)*q.z);
            }

            float Dot(float2 position, float radius)
            {
                float2 cell = floor(position);
                float2 seed = float2(Hash(cell),Hash(cell+47.1));
                float distance = length(frac(position) - (.20+.60*seed));
                return 1-smoothstep(radius*.40,radius+.05,distance);
            }

            float Wisps(float2 p, float t)
            {
                float2 cell = p*514;
                float light = Hash(floor(cell)+12);
                float stream = sin(p.x*34-t*.35 + sin(p.y*45)*.58);
                stream += .44*sin(p.x*79+p.y*32-t*.21);
                return Dot(cell,.19+.17*light) * smoothstep(.02,.76,stream) *
                    (.55+.45*sin(t*(.9+light)+light*51));
            }

            float Stars(float2 coordinate, float time, float threshold, float size)
            {
                float seed = Hash(floor(coordinate)+9.2);
                float light = .69+.31*sin(time*(.8+seed)+seed*975);
                return Dot(coordinate,size*(.68+.55*seed))*step(threshold,seed)*light;
            }

            float4 Fragment(v2f_img input) : SV_Target
            {
                float2 uv = input.uv;
                float time = _CampScene.x, depth = _CampScene.y, shock = _CampScene.z, scatter = _CampScene.w;
                float2 p = (uv-float2(.369,.47))*float2(1.77778,1);
                float floorY = p.y + .15 + .012*sin(uv.x*9.2+time*.42);
                float density = exp(-abs(floorY)*8.2)*(1-smoothstep(.03,.40,floorY));
                float groundInk = Wisps(float2(uv.x,floorY),time)*density;
                groundInk *= .13 + .19*exp(-1.9*abs(p.x));

                float field = 0;
                if (depth > .005 || scatter > .005)
                {
                    float aspect = _ScreenParams.x/max(1,_ScreenParams.y);
                    float2 sky = uv*float2(aspect,1);
                    float outer = smoothstep(.13,.47,length((uv-float2(.50,.47))*float2(aspect,1)));
                    float nearby = Stars(sky*76,time,.920,.104);
                    float far = Stars(sky*117+float2(24.7,11.3),time,.907,.082);
                    field = (nearby*.49+far*.31)*lerp(.41,1,outer)*saturate(depth+.57*scatter);
                }

                float ring = abs(length(p) - fmod(time*.166,.69));
                float ripple = (1-smoothstep(.018,.058,ring))*Dot(uv*450,.23)*scatter;
                float disturbed = abs(length((uv-.50)*float2(1.77778,1)) - .67*shock);
                float disruption = Dot(uv*478,.24)*exp(-disturbed*45)*shock*.44;
                float white = saturate(depth*groundInk + field + ripple*.27 + disruption);
                return float4(white,white,white,1);
            }
            ENDHLSL
        }
    }
}
