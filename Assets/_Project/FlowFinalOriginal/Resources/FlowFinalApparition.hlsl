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
    if(k==0 || k==10)
    {
        float side=k==0 ? .03 : 0;
        float wing=q.x-side;
        float beat=(k==0?5.7:7.5)*t-1.56*abs(wing);
        float bend=(k==0?1.03:.81)*sin(beat);
        q.x=side+wing*cos(bend);
        q.z+=abs(wing)*sin(bend);
        q.y+=abs(wing)*sin(beat+.46)*(k==0?.21:.55);
        roll=.35*c+(k==0?-.25:.14);
        centre+=float2(.093*sin(.46*t),.052*b)+float2(k==10?.14:-.06,.065)*travel;
    }
    else if(k==1)
    {
        bool late=_Specimen.x>.7;
        float4 path=JellyPath(age,t,late);
        float trailing=saturate((.73-uv.y)/.66);
        float bell=smoothstep(.61,.736,uv.y);
        float phase=2.59*t-4*trailing;
        float pulse=sin(phase);
        // Convex bell, contracting rim and trailing filaments with phase lag.
        q.x*=.667;
        float2 dome=float2(q.x,(uv.y-.693)*1.08);
        float wall=sqrt(max(0,.083-dot(dome,dome)));
        float stroke=.5+.5*pulse;
        q.z+=bell*wall*lerp(-.49,.99,smoothstep(.664,.76,uv.y));
        q.xz*=1.06-.215*stroke*(1-smoothstep(.78,.96,uv.y));
        q.y+=.052*stroke*(uv.y-.70)+.024*sin(phase-.74);
        float linePhase=1.56*t+8*uv.y+4*uv.x;
        q.x+=trailing*(.086*sin(linePhase)+.12*cos(.7*t-3*trailing));
        q.z+=trailing*.16*cos(linePhase+.8);
        q.xz=bank(q.xz,.21*sin(.55*t));
        centre=path.xy;
        size=path.z;
        roll=.16*sin(t*.47)-.13;
        power=path.w*(.77+.36*stroke+.93*trailing);
        colour=lerp(float3(.29,.80,1),float3(.95,.55,.98),.12+.83*trailing);
        colour=lerp(colour,float3(.93,1,.87),bell*l*l);
    }
    else if(k==18)
    {
        float4 path=TurtlePath(age,t);
        float swim=smoothstep(17.3,25.2,age);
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
        colour=lerp(_Hue.rgb*(k==3?float3(.87,.51,.36):float3(.46,.52,.84)),
            k==3?float3(1,.86,.65):float3(.82,.88,1),saturate(l*.92+sunlight*.24));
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
    else if(k==5 || k==19)
    {
        roll=.75*sin(t*.83);
        q.x+=.046*sin(uv.y*5.3+2*t);
        q.z+=q.y*.23*c;
        centre+=float2(.13*b,.084*c-.075*travel);
        if(k==19) { centre.y-=.29*travel; q.xz=bank(q.xz,.58*b); }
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
        float tail=smoothstep(.42,.985,uv.x);
        float stroke=TailStroke(uv.x,beat);
        float spine=.515+.13*(1-smoothstep(.0,.423,uv.x))+.032*smoothstep(.83,.995,uv.x);
        float girth=.029+.073*smoothstep(.04,.23,uv.x)*(1-smoothstep(.36,.78,uv.x));
        float radial=(uv.y-spine)/girth;
        float depth=sqrt(saturate(1-radial*radial));
        // The arch of the ribs stays rigid, with genuine depth across the
        // flank. Keep the edge sharp even as it passes the side of the lens.
        q.z=q.z*.24-girth*.65*depth;
        q.y+=stroke;
        q.x-=tail*.012*pow(abs(sin(beat-3.25*(uv.x-.43))),2);
        q.z+=.041*tail*cos(beat-3.25*(uv.x-.43));
        // The near flipper sweeps from its root, not as a sliding band
        // across the belly. The shorter far flipper follows in counterphase.
        float fin=(1-smoothstep(.374,.449,uv.y))*smoothstep(.33,.409,uv.x);
        float farFin=(1-smoothstep(.391,.447,uv.y))*(1-smoothstep(.316,.366,uv.x));
        float2 hinge=float2(-.139,-.055);
        q.xy=hinge+bank(q.xy-hinge,fin*(.135*sin(beat-.84)-.07))+float2(0,.009*farFin*sin(beat+.69));
        q.yz=bank(q.yz-float2(hinge.y,0),fin*(.39*cos(beat-.77)+.27))+float2(hinge.y,0);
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
        q.xy+=float2(1,.6)*frac(.81*t+r)*.093*smoothstep(-.4,.38,q.x);
        q.z+=.15*q.y;
        power=smoothstep(0,.15,drift)*(1-smoothstep(.82,1,drift));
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
    float loose=smoothstep(.67,.995,rand1(i+313u));
    float wisp=loose*drift*drift;
    float3 air=float3(.68*sin(9*r+drift*3+t*.22),.31+.28*cos(h*12+drift*4),.8*cos(7*r));
    float above=grounded ? smoothstep(.10,.51,uv.y) : 1;
    q+=wisp*air*(grounded ? .19*above : k==7 ? .075 : k==18 ? .093 : ocean ? .34 : clouds ? .36 : .73);
    power*=1-loose*smoothstep(.58,.97,drift);
    q+=d*(.29*(1-arrive)+1.47*leave+(k==7||k==18?.005:.012)*(1-l));
    q.xy=bank(q.xy,roll);
    float3 pos=float3((centre-.5)*metric+size*q.xy,1+q.z*size);
    if(!ocean) pos.z-=travel*(k==16 ? .042 : .177);
    float2 aim=(_Look.xy-.5)*metric;
    pos.xy-=aim*(ocean?size*(.018+q.z*.039):(.041+q.z*.31));
    float2 projected=pos.xy/max(.46,pos.z);
    if(k==7 || k==18)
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
        power*=.28+.26*slope;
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
    else if(clouds) grainScale=1.44;
    float2 delta=projected-aim;
    float response=exp(-90*dot(delta,delta))*_Look.z;
    projected+=delta*.083*response*above;
    projected+=(grounded?.00048:ocean?.00063:.0014)*above*float2(sin(t*1.7+6.28*r),cos(t*1.47+6.28*h));
    float radius=lerp(.74,1.63,h)*lerp(.87,1.27,l)*_Travel.y/1450;
    radius*=grainScale*(1+(grounded?.73:k==7||k==18?.56:2.5)*loose*drift);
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
