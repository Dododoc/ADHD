Shader "Hidden/Capstone/CampDusk"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _UpperAspect ("Upper camera aspect", Float) = 0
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
            #include "../ImageDotMotion.hlsl"
            #include "../UpperProjectionHorizon.hlsl"

            float4 _CampScene;
            float _UpperAspect;
            float PageAspect() { return _UpperAspect>0 ? _UpperAspect : 1.77778; }
            sampler2D _WeaveMap, _SculptureMap;
            float _SculptureInk;
            float4 _SculptureState;
            float _WeaveInk;
            float4 _CampStreamA[3], _CampStreamB[3];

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

            float ThoughtStream(float2 uv, float4 source, float4 target, float4 flow, float time)
            {
                if (source.z < .007) return 0;
                float2 metric = float2(PageAspect(),1);
                float2 chord = (target.xy-source.xy)*metric;
                float span = length(chord);
                float2 tangent = chord/max(.001,span);
                float2 relative = (uv-source.xy-flow.xy*.13)*metric;
                float along = dot(relative,tangent)/max(.001,span);
                if (along <= 0 || along >= 1) return 0;
                float side = dot(relative,float2(-tangent.y,tangent.x));
                float arch = sin(along*3.14159);
                float bend = arch*(.028*sin(source.w*2.4+target.w)+.019*sin(2.2*along+time*.32));
                side -= bend;
                float width = .006+arch*(.008+.007*source.z);
                if (abs(side) > width*4) return 0;
                // Three irregular strands peel off the same path; parcels drift along it.
                float2 grainSpace = float2(along*span-time*(.018+.014*source.z),side);
                float near = Dot(grainSpace*float2(387,580),.24);
                float far = Dot((grainSpace+float2(time*.009,0))*float2(572,792),.23);
                float woven = side/width + sin(along*13+time*.60+source.w)*.54;
                float thread = exp(-woven*woven*1.6) +
                    .43*exp(-abs(woven+1.35+.42*cos(along*17-time*.85))*2.2);
                float leadingEdge = smoothstep(along-.16,along+.19,source.z*1.65);
                // Leave air around the two readable texts.
                return source.z*leadingEdge*smoothstep(0,.19,arch)*thread*(near*.50+far*.31);
            }

            float Sediment(float2 uv,float4 flow,float time,float layer)
            {
                // Thin slices of one folded surface. Empty space opens between the near
                // and far banks instead of uniformly filling the sculpture's silhouette.
                float age=_SculptureState.x, kind=_SculptureState.y;
                float parallax=lerp(.21,.83,layer);
                float2 at=uv-flow.xy*parallax;
                float drift=time*(.09+.047*layer);
                float x=at.x*1.78-.89;
                float lift=sin(3.85*x+drift+.83*layer)*.083+
                           sin(7.12*x-drift*.53+layer*2.9)*.035;
                float thermal=(kind==0 || kind==7) ? 1 : 0;
                float travel=length(float2(x,at.y-.48))-(age-4.5)*.30;
                float arrival=exp2(-65*travel*travel);
                float fold=at.y-(.20+.50*layer)-lift+.19*x*(layer-.36);
                fold-=(flow.z*.039+.043*arrival)*cos(4*x+drift);
                fold-=thermal*.074*exp2(-12*x*x)*sin(time*.67-3*x);
                float width=.023+.050*pow(.5+.5*sin(4.8*x-drift+2.4*layer),2);
                float height=fold/width;
                float mask=exp2(-height*height*1.55);
                float rib=.5+.5*cos(height*21.8+3.3*x+drift);
                float2 cells=float2(x-time*(.006+.004*layer),fold)*lerp(496,721,layer);
                float grains=Dot(cells,.20+.053*layer);
                float aperture=smoothstep(.07,.65,abs(x)+.16*layer);
                return mask*grains*(.085+.34*pow(rib,5))*(.16+.84*aperture)*(1+.54*arrival);
            }

            float4 Fragment(v2f_img input) : SV_Target
            {
                float2 uv = input.uv;
                float time = _CampScene.x, depth = _CampScene.y, shock = _CampScene.z, scatter = _CampScene.w;
                float4 flow = ThoughtFlow(uv);
                float exhibition=0;
                if (_SculptureInk>0)
                {
                    float strata=Sediment(uv,flow,time,0)+Sediment(uv,flow,time,1);
                    float deep=Stars((uv-flow.xy*.11)*float2(187,109),time*.24,.958,.112);
                    exhibition=tex2D(_SculptureMap,uv).r+strata+.28*deep;
                    if (_SculptureInk>=.999) return float4(exhibition.xxx,1);
                }
                float2 plane = uv-flow.xy*.33;
                float2 p = (plane-float2(.369,.47))*float2(PageAspect(),1);
                float floorY = p.y + .15 + .012*sin(uv.x*9.2+time*.42);
                float density = exp(-abs(floorY)*8.2)*(1-smoothstep(.03,.40,floorY));
                float groundInk = Wisps(float2(uv.x,floorY),time)*density;
                groundInk *= .13 + .19*exp(-1.9*abs(p.x));

                float field = 0;
                if (depth > .005 || scatter > .005)
                {
                    float aspect = _UpperAspect>0 ? _UpperAspect : _ScreenParams.x/max(1,_ScreenParams.y);
                    float2 sky = uv*float2(aspect,1);
                    float outer = smoothstep(.13,.47,length((uv-float2(.50,.47))*float2(aspect,1)));
                    float nearby = Stars(sky*76,time,.920,.104);
                    float far = Stars(sky*117+float2(24.7,11.3),time,.907,.082);
                    field = (nearby*.49+far*.31)*lerp(.41,1,outer)*saturate(depth+.57*scatter);
                }

                float ring = abs(length(p) - fmod(time*.166,.69));
                float ripple = (1-smoothstep(.018,.058,ring))*Dot(uv*450,.23)*scatter;
                float disturbed = abs(length((uv-.50)*float2(PageAspect(),1)) - .67*shock);
                float disruption = Dot(uv*478,.24)*exp(-disturbed*45)*shock*.44;
                float arrival = smoothstep(.15,3.4,time);
                // An oblique back current and a broken near bank have different parallax.
                float back = Stars((uv-flow.xy*.11+float2(-time*.0020,time*.0007))*float2(174,98),
                    time*.36,.924,.14);
                float bank = plane.y-.32-.093*sin(plane.x*5.2+time*.16)-.11*plane.x;
                float bankMask = exp(-abs(bank)*14);
                float2 layer = float2(plane.x-time*.0049,bank+flow.z*.008);
                float near = Wisps(layer,time*.52)*bankMask;
                float echo = 0;
                [unroll] for (int i=0;i<3;i++)
                    echo = max(echo,ThoughtStream(uv,_CampStreamA[i],_CampStreamB[i],flow,time));
                float dust = arrival*(back*.25 + near*(.21+.22*flow.w)+echo);
                float white = saturate(.70*dust + depth*groundInk + field + ripple*.27 + disruption);
                if (_WeaveInk > .001) white=max(white,_WeaveInk*tex2D(_WeaveMap,uv).r);
                // This texture already contains integrated particle radiance.
                // Mixing its alpha a second time loses the dim interior and the far bank.
                white=lerp(white,exhibition,_SculptureInk);
                return float4(white,white,white,1);
            }
            ENDHLSL
        }
    }
}
