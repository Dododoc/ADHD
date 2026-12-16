// A sparse, depth-resolved figure shares the room's motion clock and gaze.
// Each seed travels independently. No source image is drawn at runtime.
#include "FlowFinalSwim.hlsl"
StructuredBuffer<uint> _Samples;
float4 _Specimen, _Travel, _Look, _Hue;
float4 _Foot, _FootSlope;
float4x4 _TrailVP;
float _ExitAge;
struct Speck { float4 pos:SV_POSITION; half4 ink:COLOR0; float2 uv:TEXCOORD0; };
float rand1(uint i)
{
    i^=i>>16; i*=0x7feb352du; i^=i>>15; i*=0x846ca68bu; i^=i>>16;
    return (i & 0x00ffffffu)*(1.0/16777216);
}
float2 bank(float2 p,float a)
{
    float s,c; sincos(a,s,c);
    return float2(p.x*c-p.y*s,p.y*c+p.x*s);
}
Speck specimen(uint vertex:SV_VertexID,uint i:SV_InstanceID)
{
    static const float2 corners[6]={float2(-1,-1),float2(-1,1),float2(1,1),float2(-1,-1),float2(1,1),float2(1,-1)};
    uint record=_Samples[i];
    float2 corner=corners[vertex];
    int k=(int)_Specimen.w;
    bool rock=(k==4 || k==23);
    bool hanging=(k==23 || k==25);
    bool grounded=(k==6 || k==11 || k==12 || rock || k==16 || k==17 || k==20 || k==21 || k==22 || k==25);
    bool clouds=(k==3 || k==9 || k==15);
    float age=_Travel.z,t=_Travel.w, aspect=_Travel.x;
    float r=rand1(i+91u), h=rand1(i+97u), j=rand1(i+227u);
    float l=(record>>24)/255.;
    float2 uv=float2(record&4095u,(record>>12)&4095u)/4095.;
    bool ocean=(k==1 || k==7 || k==18);
    float3 q=float3(uv-.5+.004*(float2(h,j)-.5),(.5-r)*(.032+.058*(1-l)));
    float2 centre=_Specimen.xy;
    float size=_Specimen.z, power=1, roll=0;
    float3 colour=_Hue.rgb;
    float travel=smoothstep(5,24,age);
    float b=sin(.66*t), c=cos(.54*t);
    // Fold each pair of wings about the thorax. Downstrokes propagate to the tips.
    if(k==0)
    {
        // In the dorsal plate the thorax sits above centre. Bank about it,
        // leaving the antennae on the head, with a delayed hindwing stroke.
        float width=abs(q.x), side=sign(q.x);
        float joint=.018+.022*smoothstep(.58,.78,uv.y);
        float wing=smoothstep(joint,joint+.03,width)*(1-smoothstep(.849,.892,uv.y));
        float tail=1-smoothstep(.09,.44,uv.y);
        float aft=1-smoothstep(.53,.72,uv.y+.14*width);
        float beat=6.35*t+.49*sin(1.61*t)-.52*aft-1.74*tail;
        float span=max(0,width-joint);
        float bend=(.28+.73*sin(beat-.87*span))*wing;
        float2 arc=bank(float2(span,.083*span*sin(7*span)),bend);
        q.x+=side*(arc.x-span)*wing;
        q.z=q.z*.12+arc.y*wing-.031*(1-wing)*smoothstep(.50,.63,uv.y);
        q.x+=side*.037*tail*sin(beat-.7);
        q.y+=.078*span*wing*sin(beat+.61)-.205;
        q.yz=bank(q.yz,.61+.14*sin(.86*t));
        float path=.42*t+.29*sin(.61*t);
        centre+=float2(.16*sin(path),.069*sin(path*1.72)+.010*cos(beat+.47*aft+1.74*tail));
        roll=.36*cos(path)-.11;
        size*=.95+.22*sin(.39*t+.53);
        colour=lerp(float3(.44,.89,.74),_Hue.rgb,smoothstep(.31,.77,l));
        power*=.76+.42*l;
    }
    else if(k==10)
    {
        float wing=q.x;
        float beat=7.5*t-1.56*abs(wing);
        float bend=.81*sin(beat);
        q.x=wing*cos(bend);
        q.z+=abs(wing)*sin(bend);
        q.y+=abs(wing)*sin(beat+.46)*.55;
        roll=.35*c+.14;
        centre+=float2(.093*sin(.46*t),.052*b)+float2(.14,.065)*travel;
    }
    else if(k==1)
    {
        bool late=_Specimen.x>.7;
        float4 path=JellyPath(age,t,late);
        float trailing=saturate((.675-uv.y)/.61);
        float bell=smoothstep(.61,.736,uv.y);
        float phase=JellyBeat(age,t,late);
        float lag=phase-3.67*trailing;
        float stroke=.5+.5*sin(lag+.39*sin(lag));
        // The bell contracts from its skirt. Keep the oral arms attached
        // through both the short propulsive stroke and the longer refill.
        q.x*=.667;
        float2 dome=float2(q.x,(uv.y-.693)*1.08);
        float wall=sqrt(max(0,.083-dot(dome,dome)));
        q.z=q.z*.19+bell*wall*lerp(-.49,.94,smoothstep(.664,.76,uv.y));
        float slack=trailing*trailing*(3-2*trailing);
        float skirt=(1-smoothstep(.714,.95,uv.y))*(1-.74*slack);
        q.xz*=1.04-(.041+.189*skirt)*stroke;
        q.y+=.133*stroke*max(0,uv.y-.70)-.018*skirt*cos(lag);
        // Nearby threads travel together. The wake bends on its way down
        // and turns gradually in depth instead of shaking individual seeds.
        float current=.73*t+1.72*uv.x-2.41*trailing;
        q.x+=slack*(.054*sin(lag+1.37*uv.x)+.097*cos(current));
        q.z+=slack*(.091*cos(lag+1.75*uv.x)+.043*sin(current));
        q.y+=slack*(.021*sin(lag)-.019*sin(phase-.74));
        q.xz=bank(q.xz,.17*sin(.55*t));
        centre=path.xy;
        size=path.z;
        roll=(late?.125:.23)+.086*sin(t*.47);
        power=path.w*(.77+.36*stroke+.93*trailing);
        colour=lerp(float3(.29,.80,1),float3(.95,.55,.98),.12+.83*trailing);
        colour=lerp(colour,float3(.93,1,.87),bell*l*l);
    }
    else if(k==18)
    {
        float4 path=TurtlePath(age,t);
        float swim=smoothstep(17.86,25.8,age);
        // The neck, far foreflipper and near foreflipper meet in a narrow
        // strip on the original study. Do not pull the brow into the stroke.
        q.z*=.21;
        float nearWing=(1-smoothstep(.361,.411,uv.x))*(1-smoothstep(.425,.509,uv.y));
        float farWing=(1-smoothstep(.257,.334,uv.x))*smoothstep(.653,.705,uv.y);
        float wing=max(nearWing,farWing);
        float2 axis=lerp(float2(.296,.65),float2(.344,.49),nearWing);
        float2 arm=uv-axis;
        float cycle=1.11*age+.54*t;
        float stroke=cycle-2.05*length(arm)+.13*farWing;
        float beat=sin(stroke+.17*sin(stroke));
        float sweep=(nearWing-farWing)*(.161+.27*cos(stroke));
        float2 blade=bank(arm,sweep);
        float2 span=bank(float2(blade.y,q.z),.49+.37*beat);
        q.xy+=wing*(float2(blade.x,span.x)-arm);
        q.z+=wing*(span.y-q.z);
        // Steering paddles follow the stroke with a delay and a smaller arc.
        float paddle=smoothstep(.745,.916,uv.x);
        q.y+=paddle*.017*sin(cycle-1.17+2.1*uv.y);
        q.z+=paddle*.064*sin(cycle-1.51);
        float head=(1-smoothstep(.192,.301,uv.x))*(1-wing);
        float2 shell=(uv-float2(.536,.565))/float2(.262,.148);
        float carapace=saturate(1-dot(shell,shell))*(1-wing);
        q.z-=.090*sqrt(carapace)+head*.03;
        q.y+=.009*b*head;
        q.xz=bank(q.xz,-.16+.24*swim+.045*sin(.5*t));
        size=path.z;
        centre=path.xy;
        roll=-.043+.037*b-.016*cos(cycle);
        // The seams of five dorsal scutes curve down towards the rim. Only
        // the sun glides across them, never the pattern itself.
        float sy=shell.y+.31*shell.x*shell.x-.06*shell.x;
        float cell=abs(frac(2.5*shell.x+.5+.22*sy)-.5);
        float ridge=abs(abs(sy-.22)-(.41-.36*cell));
        float seam=min(ridge,.49-cell+.6*smoothstep(.6,.73,abs(sy-.22)));
        float filigree=smoothstep(.064,.18,carapace)*(1-smoothstep(.02,.078,seam));
        float fleck=.5+.5*cos(26*q.x+7*q.y-1.36*t+2.1*sin(18*q.y+.81*t));
        float iris=length((uv-float2(.139,.617))*float2(1,1.27));
        float gleam=1-smoothstep(.012,.021,abs(iris-.023)+.012);
        colour=lerp(float3(.15,.59,.83),float3(.39,.91,.80),smoothstep(.38,.69,uv.y));
        colour=lerp(colour,float3(1,.85,.51),saturate(.53*fleck*fleck*l+.49*filigree+.69*gleam));
        power=path.w*(.52+.27*fleck+.27*l+.62*filigree+.36*gleam);
        power*=smoothstep(.007,.019,iris)*(1-.52*head)*(1-.24*farWing);
    }
    else if(clouds)
    {
        // A slowly rising bank, with different velocities along each billow.
        float lift=sin(9*q.x+11*q.y+.29*t);
        q.z+=.088*(r-.5)+.082*lift;
        q.x+=.039*sin(.24*t+5*q.y+3*q.z)+.048*q.z;
        q.y=.81*q.y+.017*lift+.086*q.z+.013*cos(12*q.x-.22*t);
        centre.x+=.049*sin(.16*t+k);
        float sunlight=.5+.5*sin(7*q.x-3*q.y+.37*t);
        float rim=saturate(l*.92+sunlight*.24);
        colour=k==3 ? lerp(_Hue.rgb,float3(1,.90,.73),rim*rim)
                    : lerp(_Hue.rgb*float3(.46,.52,.84),float3(.82,.88,1),rim);
        power=(.90+sunlight*.47)*smoothstep(0,.24,min(uv.x,1-uv.x));
    }
    else if(k==24)
    {
        float radius=length(q.xy);
        float orbit=sin(t*.14+radius*11);
        q.xy=bank(q.xy,.059*orbit);
        q.z+=q.y*.39+.056*(j-.5);
        colour=lerp(float3(1,.74,.43),float3(.53,.71,1),smoothstep(.04,.32,radius));
        power=(.43+.19*orbit)*(.32+.68*smoothstep(.008,.13,radius));
    }
    else if(k==2)
    {
        // A filament has thickness and a slower, independently drifting core.
        q.z+=.27*sin(6*q.x+4*q.y+.18*t)+.29*(j-.5);
        q.xy+=.024*float2(sin(6*q.y+.22*t+q.z),cos(q.x*8+.24*t))*q.z*3;
        colour=lerp(float3(.26,.77,1),float3(.98,.55,.94),saturate(.4+q.x+q.y));
        power=.49+.18*sin(.59*t+q.y*11);
        roll=-.32+.065*b;
    }
    else if(k==4 || k==12 || k==17)
    {
        q.z+=.35*q.x*q.x+.10*q.y;
        q.x+=uv.y*uv.y*(k==4 ? 0 : k==12 ? .026 : .10)*sin(1.3*t+uv.y);
        power=(k==12?.77:1.04)+1.27*pow(saturate(.5+.5*sin(9*uv.y-1.47*t+2*q.x)),6);
        if(k==17) q.y+=.026*cos(7*uv.x+1.4*t);
        if(k==4)colour=lerp(colour,float3(.84,.56,1),uv.y);
    }
    else if(k==19)
    {
        // A curved rachis carries paired rows of barbs. Keep the individual
        // filaments in register as the vane twists on its way down.
        bool shaft=(i%7u)==0u;
        float side=h<.5 ? -1 : 1;
        float row=shaft ? r : .125+.867*(floor(66*r)+.11*frac(h*2))/66;
        float along=shaft ? 0 : j;
        float breadth=pow(saturate(sin(3.141593*(row-.12)/.88)),.73);
        float reach=along*breadth*(.134+.026*side)*(1-.31*row);
        float u=row+.91*reach;
        float twist=.51*sin(.93*t+2.7*u)+.46*b;
        float mid=.16*u*u-.057*u+.014*sin(4.3*u+1.2*t);
        q=float3(mid+side*reach*cos(twist),u-.5,.034*sin(4*u)+side*reach*sin(twist));
        if(shaft) q.x+=(h-.5)*(.015-.011*u);
        l=shaft ? .94 : .39+.34*along+.18*frac(3.73*floor(66*r));
        roll=-.51+.55*sin(.84*t)+.22*sin(1.37*t+.63);
        centre+=float2(.094*b-.05*travel,.035*c-.29*travel);
        size*=.94;
        power=1.14;
    }
    else if(k==5)
    {
        roll=.75*sin(t*.83);
        q.x+=.046*sin(uv.y*5.3+2*t);
        q.z+=q.y*.23*c;
        centre+=float2(.13*b,.084*c-.075*travel);
    }
    else if(k==6)
    {
        // The stag stands still. Lift the muzzle about the shoulder and
        // turn the antlers with the skull, leaving the legs planted.
        float neck=smoothstep(.47,.665,uv.y)*smoothstep(.407,.56,uv.x);
        float lift=smoothstep(9.6,12.88,age)-.59*smoothstep(13.4,16.31,age);
        float2 pivot=float2(.061,.011);
        q.xy=pivot+bank(q.xy-pivot,neck*(-.154+.225*lift+.018*sin(1.27*age)));
        q.xz=bank(q.xz-float2(.12,0),neck*(.17-.47*lift))+float2(.12,0);
        float rib=smoothstep(.33,.48,uv.y)*(1-smoothstep(.53,.71,uv.y));
        q.y+=.005*rib*sin(2.13*age+.27*t);
        q.z+=.059*rib*sin(uv.x*3.14);
        // The two far hooves were painted slightly higher on the study.
        float farHoof=smoothstep(.24,.35,uv.x)-smoothstep(.42,.52,uv.x)+smoothstep(.61,.665,uv.x);
        float ankle=1-smoothstep(.19,.35,uv.y);
        q.y-=ankle*(.006+.013*farHoof);
        q.z+=ankle*(.083*farHoof-.035);
        power*=smoothstep(7.5,9.5,age);
    }
    else if(k==7)
    {
        float4 path=WhalePath(age,t);
        float beat=WhaleBeat(age,t);
        // The flippers have separate roots in this point set. Feather the
        // blend only where a blade joins the shoulder, above the free edge.
        float finTop=max(.416,.446-.82*(uv.x-.431));
        float fin=(1-smoothstep(finTop-.019,finTop+.02,uv.y))*smoothstep(.317,.364,uv.x);
        float farFin=(1-smoothstep(.425,.463,uv.y))*(1-smoothstep(.315,.344,uv.x));
        float spine=.515+.13*(1-smoothstep(.0,.423,uv.x))+.017*smoothstep(.80,.946,uv.x);
        float girth=.026+.076*smoothstep(.04,.23,uv.x)*(1-smoothstep(.36,.78,uv.x));
        float radial=(uv.y-spine)/girth;
        q.z=q.z*.19-girth*.65*sqrt(saturate(1-radial*radial));
        // Turn each rib with the local tangent of the travelling wave.
        // The two lobes rotate together about the end of the peduncle.
        float u=min(.818,uv.x);
        float tail=smoothstep(.43,.818,u)*(1-fin);
        float stroke=TailStroke(u,beat);
        float slope=(TailStroke(u+.034,beat)-TailStroke(u-.034,beat))/.068;
        float inv=rsqrt(1+slope*slope);
        float2 section=float2(max(0,uv.x-u),uv.y-spine);
        float2 bent=inv*float2(section.x-slope*section.y,section.y+slope*section.x);
        q.xy+=(1-fin)*(bent-section+float2(0,stroke));
        q.x-=tail*(.003+.005*sin(beat-1.21)*sin(beat-1.21));
        q.z+=.022*tail*cos(beat-1.39);
        float fluke=smoothstep(.739,.838,uv.x);
        float2 pivot=float2(.014+stroke,.022*cos(beat-1.39));
        q.yz=pivot+bank(q.yz-pivot,fluke*(.14+.28*sin(beat-1.83)));
        // Rotate both blades in depth around their own attachments. The
        // near fin lags the chest, with a much smaller far-side correction.
        float3 hinge=float3(-.146,-.016,-.041);
        float3 blade=q-hinge;
        blade.xy=bank(blade.xy,fin*(.158*sin(beat-.88)-.04));
        blade.yz=bank(blade.yz,fin*(.31+.39*cos(beat-.87)));
        q=hinge+blade;
        float2 other=float2(-.233,-.046);
        q.xy=other+bank(q.xy-other,farFin*(.18*sin(beat+.66)));
        q.z+=farFin*(.027+.014*cos(beat+.38));
        q.x=-q.x;
        roll=path.w;
        centre=path.xy;
        size=path.z;
        float back=smoothstep(.46,.64,uv.y+.14*(uv.x-.28));
        colour=lerp(float3(.34,.83,1),float3(1,.87,.60),back*smoothstep(.27,.86,l));
        // A backlit ridge catches the caustics. The belly stays in the water's shadow.
        float caustic=.5+.5*cos(24*q.x+11*q.y-1.36*t+1.15*sin(14*q.y+.73*t));
        colour=lerp(float3(.14,.58,.77),colour,.39+.52*back);
        float silver=smoothstep(.75,.97,caustic)*(1-.53*fin);
        colour=lerp(colour,float3(.65,.94,1),silver*.38);
        power=(.96+.45*l)*(.93+.29*back+.43*silver)*WhaleVisibility(age);
    }
    else if(k==8)
    {
        float drift=frac(.039*t+.14);
        centre+=float2(.355,-.005)-float2(.68,.119)*drift;
        float spark=frac(.81*t+r);
        float tail=smoothstep(-.4,.38,q.x);
        q.xy+=float2(1,.6)*spark*.093*tail;
        q.z+=.15*q.y;
        power=smoothstep(0,.15,drift)*(1-smoothstep(.82,1,drift));
        power*=lerp(1,smoothstep(0,.085,min(spark,1-spark)),smoothstep(0,.05,tail));
    }
    else if(k==11)
    {
        float ear=smoothstep(.55,.92,uv.y);
        q.x+=ear*.041*sin(2*t+.75*sin(7*t));
        q.z+=.081*ear*cos(1.28*t);
        q.y+=.012*sin(2.21*t)*smoothstep(.17,.54,uv.y);
    }
    else if(k==14)
    {
        float2 radial=q.xy-float2(-.012,.049);
        float radius=length(radial);
        float flare=saturate((radius-.214)*6);
        q.xy+=radial*(.15*flare*sin(.97*t+6*radial.y+7*radial.x)+.015*b);
        q.z+=.42*flare*(r-.5);
        power=.74+.33*sin(3.4*t+uv.x*8+uv.y*6);
    }
    else if(k==20 || k==21 || k==22 || k==25)
    {
        float leaf=k==25?1-uv.y:uv.y;
        float gust=sin(.88*t+leaf*2.6+q.x*3)+.29*cos(2.1*t+leaf*8);
        q.x+=leaf*leaf*gust*(k==21?.029:k==22?.118:.066);
        q.z+=.16*sin(10*q.x+leaf*3.2)+.1*leaf*cos(t*.67+leaf*3);
        q.y-=.025*abs(gust)*leaf;
    }
    else if(k==23)
    {
        q.z+=.093*sin(21*q.x)+.07*q.y;
    }
    else if(k==16)
    {
        float flow=smoothstep(.05,.25,uv.y)*(1-smoothstep(.77,.96,uv.y));
        q.y-=flow*.108*frac(1.45*t+r);
        q.x+=.015*flow*sin(43*q.y+1.1*t);
        power=.78+.26*sin(33*uv.y+5.5*t);
        q.z+=.16*q.y;
    }
    float2 metric=float2(aspect,1);
    float arrive=smoothstep(3.9+.64*r,5.65+.46*r,age);
    float leave=smoothstep(.7+1.75*r,5.3+1.6*j,_ExitAge);
    float3 d=float3(j-.5,h-.5,r-.5);
    // A fraction of the grains shed into slow eddies around each silhouette.
    // They fade at the far end of their flight before returning to the surface.
    float drift=frac(t*(.12+.09*h)+r);
    float rank=rand1(i+313u);
    float loose=smoothstep(.70,.995,rank);
    // Fractional wisps used to snap back while still luminous. Let the
    // displaced sample go dark at the seam and reform on its surface.
    float wisp=loose*drift*drift;
    float3 air=float3(.68*sin(9*r+drift*3+t*.22),.31+.28*cos(h*12+drift*4),.8*cos(7*r));
    float above=grounded ? smoothstep(.10,.51,uv.y) : 1;
    q+=wisp*air*(grounded ? .19*above : k==7 ? .075 : k==18 ? .093 : (k==0 || k==19) ? .067 : ocean ? .085 : clouds ? .36 : .73);
    float detached=smoothstep(.68,.70,rank);
    power*=1-detached*(1-smoothstep(0,.11,drift)*(1-smoothstep(.62,.985,drift)));
    q+=d*(.29*(1-arrive)+1.47*leave+(ocean || k==0 || k==19?.005:.012)*(1-l));
    q.xy=bank(q.xy,roll);
    float3 pos=float3((centre-.5)*metric+size*q.xy,1+q.z*size);
    if(!ocean) pos.z-=travel*(k==16 ? .042 : .177);
    float2 aim=(_Look.xy-.5)*metric;
    pos.xy-=aim*(ocean?size*(.018+q.z*.039):(.041+q.z*.31));
    float2 projected=pos.xy/max(.46,pos.z);
    if(ocean)
    {
        // Local perspective about each body, separate from its lateral path.
        // Random seed depth cannot pull the far flipper across the frame.
        float2 origin=(centre-.5)*metric;
        projected=origin+(pos.xy-origin)/max(.64,pos.z);
    }
    float grainScale=1;
    if(grounded)
    {
        // Same view-projection, ground elevation and bands of canopy light
        // as the surrounding foliage. Pin the bases even while looking around.
        float baseY=k==6?.142:k==11?.132:k==12?.154:k==16?.207:k==21?.128:.081;
        float elevation=hanging?q.y-.44:max(-.05,q.y+.5-baseY);
        float3 world=_Foot.xyz+_Foot.w*float3(q.x,elevation,q.z-.24*q.x);
        if(!hanging)
            world.y+=dot(world.xz-_Foot.xz,_FootSlope.xy)*(1-smoothstep(.015,.32,elevation));
        float4 clip=mul(_TrailVP,float4(world,1));
        projected=.5*metric*clip.xy/max(.1,clip.w);
        #if UNITY_UV_STARTS_AT_TOP
            projected.y=-projected.y;
        #endif
        float sweep=.38*world.x+.21*world.z-.74*t;
        float sun=smoothstep(.32,1,sin(sweep+.58*sin(.19*world.z+.46*world.x+.17*t)));
        float rim=smoothstep(.49,.94,uv.y)*(.36+.64*l);
        float3 shade=k==12 ? float3(.14,.42,.34) : float3(.43,.47,.20);
        bool terrain=k==6 || k==11 || k==12 || k==20 || k==22;
        colour=lerp(terrain?shade:_Hue.rgb*.51,colour,.24+.55*above+.21*sun);
        colour=lerp(colour,terrain?(k==12?float3(.62,.87,.68):float3(1,.82,.46)):
            lerp(_Hue.rgb,1,.6),rim*(.53+.47*sun));
        float span=.586*_Foot.w/max(1,clip.w);
        // Fixed sample counts would add into a white patch at a distance.
        // Thin by projected area with a stable, softly gated per-grain rank.
        float fill=saturate(span*span*(k==11?118:k==12?79:k==4?23:rock||k==16?11:k==21||k==22?22:43));
        float alive=1-smoothstep(fill*.75,fill*1.25+.001,rand1(i+937u));
        power*=alive*(.52+.31*sun+.34*rim)*(.65+.35*above);
        power*=k==11?1.44:k==6?.74:k==16?2.14:rock?1.68:k==17?1.83:k==25?.58:k==20?1.34:1;
        if (k==23 || k==25) power*=1-smoothstep(.77,.98,uv.y);
        if (k==4 || k==17 || k==20 || k==21) power*=smoothstep(.05,.19,uv.y);
        float haze=smoothstep(6,24,clip.w);
        colour=lerp(colour,terrain?float3(.28,.44,.36):_Hue.rgb*.48,haze*.53);
        power*=k==6 ? smoothstep(4.9,7.2,clip.w)*(1-smoothstep(15,22,clip.w)) :
            smoothstep(2.12,3.19,clip.w)*(1-smoothstep(13,27,clip.w));
        if (clip.w<.2) power=0;
        grainScale=lerp(.82,1.2,smoothstep(.08,.24,span));
        if (rock || k==16 || k==17) grainScale*=1.16;
    }
    else if(k==0 || k==5 || k==10 || k==19)
    {
        float slope=.5+.5*sin(t*.71+uv.x*2.8-uv.y*4.2);
        power*=k==0 ? .55+.23*slope : .28+.26*slope;
        grainScale=.86;
    }
    else if(ocean)
    {
        float span=k==7?.63:k==1?.42:.43;
        float area=saturate(size*size/(span*span));
        power*=1-smoothstep(area*.73,area*1.27+.001,rand1(i+937u));
        grainScale=k==7 ? lerp(1.25,1.44,saturate((size-1)/.2)) :
            k==18 ? lerp(.77,.95,smoothstep(.28,.50,size)) : lerp(.74,1.01,smoothstep(.06,span*1.35,size));
        if(k==1) power*=.88;
    }
    else if(clouds)
    {
        // This close bank is drawn after the airborne objects. Keep its
        // illuminated edge down in the valley under the balloon route.
        if(k==3)
        {
            float crest=projected.y-.035*sin(8*projected.x+.18*t);
            power*=.70*(1-smoothstep(-.34,-.19,crest));
        }
        grainScale=k==3 ? 1.08 : 1.25;
    }
    float2 delta=projected-aim;
    float response=exp(-90*dot(delta,delta))*_Look.z;
    projected+=delta*.083*response*above;
    projected+=(grounded?.00048:ocean || k==0 || k==19?.00019:.0014)*above*float2(sin(t*1.7+6.28*r),cos(t*1.47+6.28*h));
    float radius=lerp(.74,1.63,h)*lerp(.87,1.27,l)*_Travel.y/1450;
    radius*=grainScale*(1+(grounded?.73:ocean?.56:clouds?.85:1.35)*loose*drift);
    float coverage=min(1,radius/1.48);
    power*=coverage*coverage;
    radius=max(1.48,radius);
    float2 xy=2*(projected+corner*radius/_Travel.y)/metric;
    #if UNITY_UV_STARTS_AT_TOP
        xy.y=-xy.y;
    #endif
    float light=power*(.11+.74*l)*(.83+.17*sin(1.63*t+19*r))*(1+.61*response);
    light*=_Look.w*arrive*(1-leave)/(1+7*wisp);
    colour=lerp(colour,1,l*(grounded?.13:k==7?.20:.26));
    #ifndef UNITY_COLORSPACE_GAMMA
        colour=GammaToLinearSpace(colour);
    #endif
    Speck o; o.pos=float4(xy,0,1);o.uv=corner;o.ink=half4(colour,light);return o;
}
half4 stipple(Speck i):SV_Target
{
    return half4(i.ink.rgb,i.ink.a*(1-smoothstep(.045,1,dot(i.uv,i.uv))));
}
