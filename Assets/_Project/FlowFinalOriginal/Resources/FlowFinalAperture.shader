Shader "Hidden/FlowFinal/Aperture"
{
    Properties { _MainTex ("Living wall",2D)="black" {} }
    SubShader
    {
        ZWrite Off ZTest Always Cull Off ColorMask RGB
        HLSLINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex, _From, _Letters, _Film, _Previous;
        float4 _Size, _Stage, _Window, _PigmentUV, _Caption;
        float _ThoughtShade, _FilmClear;
        float _Header;   // 12/17: 시계 자리 볼록한 윗부분은 마트 안 컷에서만 (1), 나머지 0 — 카메라 모양처럼 보였음
        float4 _FilmLid;
        // Same geometry as LowerLook.LidAlpha, in the current shot's UVs.
        // The uncovered canvas can still contain the old upper lettering.
        float uncoveredFilm(float2 p)
        {
            if(_FilmLid.w<.5) return 1;
            float2 d=abs(2*p-1)*_PigmentUV.x;
            float edge=.5*(1-d.y)+_FilmLid.y*(1-d.x*d.x);
            return 1-smoothstep(edge,edge+max(1e-4,_FilmLid.z),_FilmLid.x);
        }
        float _OldView, _Collecting, _HasFilm, _Journal, _Aisle, _JournalFade;
        float hash(float2 p)
        {
            float3 q=frac(p.xyx*float3(.1031,.11369,.13787));
            q+=dot(q,q.yzx+19.19);
            return frac((q.x+q.y)*q.z);
        }
        float2 filmToWall(float2 p) { return _Window.xy+_Window.zw*p; }
        float2 wallToFilm(float2 uv) { return (uv-_Window.xy)/max(.0001,_Window.zw); }
        float3 sunlight()
        {
            // Olive gold, lagoon, indigo, pearly cloud, amethyst, straw.
            return _Size.w<.5 ? float3(.94,.84,.42) : _Size.w<1.5 ? float3(.39,.81,.98) :
                   _Size.w<2.5 ? float3(.63,.57,1) : _Size.w<3.5 ? float3(1,.91,.77) :
                   _Size.w<4.5 ? float3(.73,.70,1) : float3(.97,.81,.46);
        }
        float lightness(float3 c) { return dot(c,float3(.21,.72,.07)); }
        float3 pigment(float2 p)
        {
            float3 c=tex2Dlod(_Film,float4(saturate(.5+(p-.5)*_PigmentUV.x),0,0)).rgb;
            if(_PigmentUV.z>0)
                c=lerp(c,tex2Dlod(_Previous,float4(saturate(.5+(p-.5)*_PigmentUV.y),0,0)).rgb,_PigmentUV.z);
            return c;
        }
        float textClear(float2 p)
        {
            if(_PigmentUV.w<=0) return 0;
            float2 d=max(_Caption.xy-p,p-_Caption.zw);
            return _PigmentUV.w*(1-smoothstep(.001,.021,max(d.x,d.y)));
        }
        float3 shaft(float2 uv)
        {
            float t=_Stage.w;
            float2 q=uv-float2(.545,1.15);
            float s=q.x/(-q.y+.16);
            float light=.5+.5*sin(s*31+1.35*sin(s*7+t)+t*.32);
            float beam=pow(light,6)+.45*pow(.5+.5*sin(s*69-t*1.1),10);
            return sunlight()*beam*exp2(-s*s*5)*(.28+.72*uv.y);
        }
        // Distance measured inside the shot. Give all four corners a long,
        // continuous shoulder without stamping screen-space noise on the film.
        float aperture(float2 p,float l)
        {
            float2 d=min(p,1-p);
            float side=smoothstep(0,.212-.046*_Journal,d.x);
            float top=1-p.y;
            float base=smoothstep(0,lerp(.219,.09,_Journal),p.y);
            // Keep the market clock legible. The diary's dark upper margin
            // has room for a much longer transition above the page.
            float header=(1-smoothstep(.055,.23,abs(p.x-.535)))*_Header;
            float crown=smoothstep(0,lerp(.292-.164*header,.31,_Journal),top);
            float w=side*base*crown;
            return w+w*(1-w)*(.36*saturate(l*2.7)-.18);
        }

        // The floor recedes to the same vanishing point as the aisle. Let
        // the actual landscape transmit through low-chroma tile and plaster.
        // Keep high-contrast cart rails, merchandise and faces in the film.
        float through(float2 p,float3 c,float l)
        {
            float proximity=saturate((.57-p.y)*1.91);
            float width=.103+.41*proximity;
            float lane=1-smoothstep(.49*width,width,abs(p.x-.505));
            float tile=lane*smoothstep(.035,.215,proximity);
            float wall=smoothstep(.55,.73,p.y)*(1-smoothstep(.12,.37,abs(p.x-.5)));
            float clock=(1-smoothstep(.46,1.52,length((p-float2(.535,.885))/float2(.056,.052))))*(1-smoothstep(.04,.3,l));
            float chroma=max(c.r,max(c.g,c.b))-min(c.r,min(c.g,c.b));
            float diffuse=smoothstep(.023,.158,l)*(1-smoothstep(.21,.83,chroma/max(l,.17)));
            return diffuse*.71*tile+(.41+.22*diffuse)*wall*(1-.76*clock);
        }
        // Fixed in film space so the same grain and fragment meet regardless
        // of display size, time scale or camera pitch.
        #include "../FilmInk.hlsl"
        // Film and pigment share an irregular release front, measured in
        // normalised wall time. Detach the edges first and let the centre linger.
        float releaseAt(float2 p)
        {
            // A rounded inset crawls in from all four sides. Small, fixed
            // eddies break up the contour without opening holes in the middle.
            float2 q=abs(2*p-1);
            float2 q2=q*q;
            float inset=saturate(1-sqrt(sqrt(dot(q2,q2))));
            float curl=sin(17*p.x+6*p.y)*sin(13*p.y-3*p.x);
            return .105+.69*inset+.052*curl;
        }
        float reveal(float2 p)
        {
            float a=1-_Stage.x;
            if(a<=0 || a>=1) return a;
            if(_Stage.y>.5)
            {
                float phase=saturate(_Stage.x/_FilmClear);
                float threshold=releaseAt(p)+.09*(hash(floor(p*float2(560,315)))-.5);
                return 1-smoothstep(max(0,threshold-.17),min(1,threshold+.20),phase);
            }
            float mid=FilmSettle(p)+.053;
            float grain=hash(floor(p*float2(540,304)))-.5;
            float v=smoothstep(mid-.30,mid+.36,a+.052*grain);
            return lerp(a*.26,v,smoothstep(0,.09,a))*(1-smoothstep(.8,1,a))+smoothstep(.8,1,a);
        }
        struct Mote { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 colour:TEXCOORD1; };
        Mote particle(uint k,float2 at,float radius,float3 c,float focus)
        {
            Mote o;
            float2 q=float2(k==1||k==2||k==4 ? 1:-1,k==2||k==4||k==5 ? 1:-1);
            float2 offset=q*radius*(_Size.y/2160.)/_Size.xy;
            o.pos=float4((at+offset)*2-1,0,1);
            o.colour=half4(c*(_Size.z*(1-textClear(wallToFilm(at)))),focus);
            o.uv=q;
            return o;
        }
        half4 Glow(Mote i):SV_Target
        {
            float d=dot(i.uv,i.uv);
            half core=1-smoothstep(.04,.55,d);
            half haze=saturate(1-d);
            return half4(i.colour.rgb*lerp(haze*haze,.77*core+.23*haze*haze,i.colour.w),1);
        }
        ENDHLSL
        Pass
        {
            // The destination is the live film with its original phone, diary
            // and subtitles. At full opacity the centre is bit-identical.
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment Seam
            float4 Seam(v2f_img i):SV_Target
            {
                float2 uv=i.pos.xy/_Size.xy;
                #if UNITY_UV_STARTS_AT_TOP
                    uv.y=1-uv.y;
                #endif
                float2 p=wallToFilm(uv);
                float3 room=tex2D(_MainTex,uv).rgb*(1-_ThoughtShade);
                float open=_Stage.x;
                // _Letters includes the graph and the MA-6 parent caption.
                // No ink while any film remains. Airborne pigment spans both.
                if(_Stage.y>.5)
                {
                    float ink=smoothstep(_FilmClear,.95,open);
                    room=lerp(room,tex2D(_Letters,uv).rgb,ink);
                }
                if(_Stage.z>.5)
                {
                    room=lerp(room,tex2D(_From,uv).rgb,_OldView);
                    room+=shaft(uv)*(.18*open*(1-open));
                }
                if(_Collecting>.5)
                {
                    float3 ink=tex2D(_Letters,uv).rgb;
                    room=room*(1-saturate(ink.r*1.7))+ink*1.12;
                }
                if(_HasFilm<.5 || open>=1 || _Size.z<=0) return float4(room,1);
                if(any(p<=0) || any(p>=1)) return float4(room,1);
                float3 c=pigment(p);
                float l=lightness(c);
                float keep=aperture(p,l);
                float protect=textClear(p);
                // At full opacity there is no extra transmission in the
                // middle. The diary, phone closeups and other shots keep
                // the operator's setting throughout the reading area.
                // A path or seabed can carry the aisle farther. Leave more
                // tile visible above bright flowers, crystals and planets.
                float depth=_Aisle*saturate((1-_Size.z)*4)*through(p,c,l)*(_Size.w<1.5 ? 1 : .69);
                float amount=_Size.z*reveal(p)*uncoveredFilm(p);
                if (_JournalFade > 0)
                {
                    // Pull the physical page inwards. Only attenuate the film:
                    // the same landscape and the separate ink remain behind.
                    float2 edge=min(p,1-p);
                    float distanceToEdge=2*min(edge.x,edge.y);
                    float front=.56*distanceToEdge;
                    amount*=1-smoothstep(front,front+.44,_JournalFade);
                }
                float a=amount*lerp(keep*(1-depth),1,protect);
                float feather=4*keep*(1-keep);
                float3 reflected=room*(.14+.36*l)+sunlight()*(.012*l);
                float3 rim=(1-protect)*amount*(feather*reflected+room*(.19*depth*keep));
                return float4(room*(1-a)+rim,1-a);
            }
            ENDHLSL
        }
        Pass
        {
            Blend One One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Migration
            #pragma fragment Glow
            Mote Migration(uint k:SV_VertexID,uint n:SV_InstanceID)
            {
                float2 id=float2(n%256,n/256);
                float r=hash(id+.17),h=hash(id+24.72),b=hash(id+5.15);
                float2 p=(id+float2(r,h))/float2(256,192);
                float2 endUV=filmToWall(p);
                if(_Stage.y>.5)
                {
                    // Follow each patch of the held frame from the film plane
                    // into the landscape. Keep the first and last frames clean.
                    float start=_FilmClear*max(.02,releaseAt(p)+.09*(b-.5));
                    float t=smoothstep(max(0,start-.07),min(1,start+.48+.23*r),_Stage.x);
                    float2 d=p-.5;
                    float a=atan2(d.y,d.x)+.54*sin(12*p.y-5*p.x)+.96*(r-.5);
                    float2 axis=float2(cos(a),sin(a));
                    float2 current=float2(-axis.y,axis.x);
                    float depth=4*t*(1-t);
                    float2 drift=axis*(.18+.32*h)*float2(.94,1.18);
                    drift.y+=.053+(.045*b);
                    // Carry some pigment back to the canopy, reef or reeds.
                    // The rest sweeps wider and loses focus before the ink lands.
                    float2 bank,wind;
                    float3 light;
                    RoomSource(_Size.w,endUV,float2(r,h),bank,wind,light);
                    float affinity=smoothstep(.40,.86,b);
                    float2 heading=lerp(drift,bank-endUV,affinity);
                    float2 bend=current*(.078*sin(10*p.x+5*p.y+2.7*t)+.046*(b-.5));
                    float2 at=endUV+t*heading+depth*(bend-.46*affinity*wind);
                    float3 frame=pigment(p);
                    float3 wall=tex2Dlod(_MainTex,float4(saturate(at),0,0)).rgb;
                    float3 scatter=lerp(frame*.79+.067*sunlight(),.65*wall+.26*light,smoothstep(.04,.85,t));
                    float life=smoothstep(max(0,start-.12),start+.048,_Stage.x);
                    life*=1-smoothstep(.59,1,t)*(1-.35*affinity);
                    life*=aperture(p,lightness(frame))*smoothstep(0,.12,_Stage.x)*(1-smoothstep(_FilmClear,1,_Stage.x));
                    return particle(k,at,(1.58+2.18*r*r)*(1+.46*depth*b),scatter*life*uncoveredFilm(p)*(.44+.53*h),1-.58*depth*b);
                }
                // Sweep in from nearby scenery on shallow, staggered arcs.
                float a=1-_Stage.x;
                float latch=FilmSettle(p)+.17*(b-.5);
                float t=smoothstep(latch-.44,latch+.12,a);
                float2 ray=p-.5;
                float z=length(ray);
                float angle=atan2(ray.y,ray.x)+.42*sin(10*p.y+2*p.x)+.49*(h-.5);
                float2 axis=float2(cos(angle),sin(angle));
                float reach=.12+.21*h+.17*(1-saturate(1.72*z));
                float2 beginUV=clamp(endUV+axis*reach,float2(-.07,-.12),float2(1.07,1.12));
                float2 at=lerp(beginUV,endUV,t);
                float bend=sin(3.14159*t);
                at+=float2(-axis.y,axis.x)*bend*(.017+.087*(r-.5)+.053*sin(7*p.x-5*p.y+3*t));
                at+=bend*float2(.009*sin(9*t+15*r),.026*cos(6*t+11*b));
                float3 src=tex2Dlod(_MainTex,float4(saturate(beginUV),0,0)).rgb;
                float3 col=lerp(.7*src+sunlight()*(.12+.18*r),pigment(p)*.61+.041*sunlight(),smoothstep(.28,1,t));
                float mass=smoothstep(.0,.16,a)*(1-smoothstep(.82,1,a));
                float life=mass*(.18+.82*smoothstep(0,.4,t))*(1-smoothstep(latch-.014,latch+.26,a));
                // On arrival, let the moving grains settle before the image
                // becomes readable.
                life*=1-_Stage.z*smoothstep(.32,.91,t)*.86;
                float radius=(1.18+2.12*r*r)*(1+.68*bend*b);
                return particle(k,at,radius,col*life*uncoveredFilm(p)*(.34+.53*h),1-.7*bend*b);
            }
            ENDHLSL
        }
        Pass
        {
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment FlightLayer
            float4 _FlightLayer;
            float _PlateFocus;
            half4 FlightLayer(v2f_img i):SV_Target
            {
                float2 uv=i.pos.xy/_FlightLayer.xy;
                #if UNITY_UV_STARTS_AT_TOP
                    uv.y=1-uv.y;
                #endif
                // Flight and film share one full-wall UV space. Only the
                // luminous plate and a soft, centred focus veil cover the room.
                float4 plate=tex2D(_MainTex,uv);
                float weight=plate.a;
                float2 d=(uv-.5)*float2(1.44,1.72);
                float shade=.62*_PlateFocus*(1-smoothstep(.29,.88,length(d)));
                float3 c=plate.rgb*(weight*_FlightLayer.z);
                c+=_PlateFocus*.88*c*(1-c);
                return half4(c,lerp(shade,1,saturate(max(c.r,max(c.g,c.b)))));
            }
            ENDHLSL
        }
    }
}
