// Motif choreography operates in the same top-left 1000 x 563 design frame as the role contours.
static const float2 designScale = float2(1000,-563);
float2 around(float2 p,float2 pivot,float angle)
{
    float sn,cs; sincos(angle,sn,cs);
    float2 r=p-pivot;
    return float2(cs*r.x-sn*r.y,sn*r.x+cs*r.y)-r;
}
float phrase(float clock,float onset,float end)
{
    return smoothstep(onset,onset+.30,clock)*(1-smoothstep(end,end+.48,clock));
}

// Each printed month occupies a separate grain sheet with its own binding coordinates.
void calendarLeaf(float2 p, uint rig, float time, inout float2 move, inout float light)
{
    uint role=rig&255u;
    if(role<20u || role>22u)return;
    float u=((rig>>16)&255u)/255.0, v=(rig>>24)/255.0;
    float clock=fmod(time,4.6);
    uint current=(uint)fmod(floor(time/4.6),3.0);
    uint sheet=role-20u;
    float f=smoothstep(0,1,(clock-2.82-.16*(1-u))/1.46);
    float angle=f*3.14159;
    float sn,cs; sincos(angle,sn,cs);
    if(sheet==current){
        float hinge=238-11*u;
        float h=p.y-hinge;
        // The lower-right corner lifts first. The outer edge arches and foreshortens.
        float curl=sin(3.14159*v)*sn;
        move+=float2(h*(.31*(1-cs)+.07*sn)+16*v*v*sn, h*(cs-1)-14*curl-7*v*sn);
        light*=(1-.38*sn)*(1-smoothstep(.72,.99,f));
    }else if(sheet==(current+1u)%3u){
        float edge=cs-.035*sn;
        light*=smoothstep(.008,.057,f)*smoothstep(edge-.025,edge+.021,v);
    }else light=0;
}

void familyTalk(float2 p, uint role, float t, inout float2 move)
{
    float s=fmod(t,8.6);
    float dad=phrase(s,.15,1.60)+.57*phrase(s,6.55,7.53);
    float boy=phrase(s,1.45,3.78);
    float girl=phrase(s,4.72,6.29);
    float mum=phrase(s,3.35,5.30)+.42*phrase(s,6.20,7.68);
    // Small alternating nods overlap the next speaker's listening gesture.
    if(role==1) move+=around(p,float2(357,347),dad*(.025+.055*sin(t*4.0))+.047*boy);
    if(role==2) move+=around(p,float2(360,399),-.24*phrase(s,.32,1.95)+.028*dad*sin(t*2.9));
    if(role==3) move+=around(p,float2(443,378),-.12*boy+.055*mum+.032*boy*sin(4.8*t));
    if(role==4) move+=around(p,float2(456,395),-.26*boy+.060*boy*sin(4.3*t));
    if(role==5) move+=around(p,float2(596,390),.070*girl*sin(t*4.1)-.044*boy);
    if(role==6) move+=around(p,float2(673,354),mum*(.081+.050*sin(3.7*t))-.042*boy);
    if(role==7) move+=around(p,float2(664,403),mum*(.17+.055*sin(t*4.1)));
}

// Paper centers and travel are in the same top-origin design space as the artwork.
static const float4 lakePaperPaths[7]={
    float4(141,124, 127,-32), float4(427,20, 68,31),
    float4(554,234, 91,-59), float4(931,204, -98,-36),
    float4(100,283, 76,-47), float4(908,354, -96,-59),
    float4(702,87, 43,-23)
};
static const float2 lakePaperSections[7]={
    float2(.52,64),float2(-.14,30),float2(-.11,38),float2(-.30,42),
    float2(.42,34),float2(-.59,48),float2(-.62,12)
};

void carryLakePaper(float2 p,uint sheet,float t,inout float2 move,inout float light)
{
    float4 path=lakePaperPaths[sheet];
    float2 section=lakePaperSections[sheet];
    float phase=sheet*1.83+.2;
    float rate=.37+.065*sin(phase);
    float beat=t*rate;
    float ride=(1-cos(beat))*.5;
    float2 flight=.74*path.zw*ride;
    // An open elliptical path gives the return stroke a different height.
    flight+=float2(-path.w,path.z)*.13*sin(beat);
    flight.y+=3.2*(sin(t*.73+phase)-sin(phase));

    float2 axis=float2(cos(section.x),sin(section.x));
    float2 crossAxis=float2(-axis.y,axis.x);
    float2 local=p-path.xy;
    float longSide=dot(local,axis),shortSide=dot(local,crossAxis);
    float tip=clamp(longSide/section.y,-1,1);
    float onset=smoothstep(0,.85,t);
    float roll=onset*(.48*sin(t*1.03+phase+tip*.96)+.14*sin(t*1.49+phase));
    float curl=onset*(.094*section.y)*sin(t*1.02+phase-tip*2.10)*(.26+tip*tip);
    float2 shape=axis*longSide+crossAxis*(shortSide*cos(roll)+curl);
    float yaw=onset*(.13*sin(t*.84+phase)+.07*sin(beat+phase*.4));
    move+=flight+shape-local+around(path.xy+shape,path.xy,yaw);
    light*=1-onset*(.17*(1-cos(roll))+.09*sin(t*1.35+phase+tip));
}

void riseFromMug(float2 p,uint ribbon,float3 seed,float t,inout float2 move,inout float light)
{
    float lifetime=ribbon==0 ? 3.55 : 4.45;
    float f=frac(seed.z+t/lifetime*(.93+.14*seed.y));
    float height=(ribbon==0 ? 79 : 94)*f;
    float fold=7.4*f-.92*t+ribbon*1.91;
    float start=ribbon==0 ? 216.5 : 222.8;
    float radius=1.2+f*(ribbon==0 ? 8.2 : 12.0);
    float lane=(seed.x-.5)*2;
    float wind=13.8*f + (2.2+8.6*f)*sin(fold)+2.0*sin(fold*1.83+.65);
    float width=radius*(.50+.50*abs(cos(fold+.35)));
    float2 position=float2(start+wind+lane*width,426.1-height);
    position.y+=f*(lane*2.0*sin(fold)+2*(seed.y-.5));
    move+=position-p;
    float envelope=smoothstep(0,.07,f)*(1-smoothstep(.55,1,f));
    float ridge=1-.33*abs(lane-.22*sin(fold));
    light*=envelope*ridge*(ribbon==0 ? 1.10 : .77);
}

#include "ThoughtAirborne.hlsl"

// Each stream starts at a different imperfection on the bottom or wall of the glass.
// XY is the nucleation point, ZW the underside of the foam in the 1000 x 563 artwork.
static const float4 beerStream[8]={
    float4(435,436,420,296),float4(445,454,440,297),
    float4(456,448,451,296),float4(470,453,475,296),
    float4(482,450,482,295),float4(505,453,509,294),
    float4(517,434,530,294),float4(510,397,521,295)
};

void beerPerformance(float2 p,uint rig,float time,inout float2 move,inout float lum)
{
    uint role=rig&255u;
    if(role==1u){
        // Give the moving bubbles room against the darker liquid, between bright glass rims.
        float core=(1-smoothstep(37,56,abs(p.x-476)))*smoothstep(296,318,p.y)*(1-smoothstep(438,455,p.y));
        lum*=1-.38*core;
    }else if(role==8u || role==9u){
        uint lane=(rig>>16)&7u;
        float phase=(rig>>24)/256.0;
        float4 track=beerStream[lane];
        float rate=.228+.040*sin(lane*2.3)+.045*phase;
        float cycle=frac(phase+rate*time);
        float lift=cycle*(.72+.28*cycle);
        float2 centre=lerp(track.xy,track.zw,lift);
        float turn=phase*6.28318+lane;
        centre.x+=(1.2+.92*lane*.17)*sin(turn+lift*8.3)*smoothstep(0,.2,lift);
        centre.x+=.72*sin(turn*.71+lift*15.4)*lift+(phase-.5)*4.5;
        float2 relative=p-track.xy;
        if(role==8u){
            float radius=lerp(.38,1.21,smoothstep(0,.94,lift));
            float2 shape=relative*radius;
            shape.x*=1+.045*sin(turn+cycle*10.3);
            shape.y*=1-.22*smoothstep(.91,1,cycle);
            move+=centre+shape-p;
            lum*=smoothstep(.012,.12,cycle)*(1-smoothstep(.958,1,cycle))*1.08;
        }else{
            // The last moment of a bubble's ascent lifts a short arc at the foam line.
            float touch=smoothstep(.92,.972,cycle)*(1-smoothstep(.979,1,cycle));
            float spread=smoothstep(.92,1,cycle);
            move+=float2(centre.x,track.w-1.4*spread)+relative*float2(.78+.68*spread,.72)-p;
            lum*=touch*.87;
        }
    }else if(role==10u || role==11u){
        // An occasional warm swell in the globe, with a quieter echo on the metal rim.
        float clock=time*.142+.035*sin(.74*time)+.035;
        float phase=frac(clock);
        float glow=smoothstep(.09,.305,phase)*(1-smoothstep(.36,.66,phase));
        float2 dist=(p-float2(171.5,383.5))/float2(22,27);
        float glass=exp2(-.94*dot(dist,dist));
        if(role==10u) lum*=.96-.28*glass+(.07+1.35*glass)*glow;
        else lum*=.015+.91*glow*glass;
    }
}

void objectPerformance(float2 uv, uint rig, float4 mask, float3 seed, float age, inout float2 offset, inout float light)
{
    uint role=rig&255u;
    float weight=((rig>>8)&255u)/255.0;
    float2 p=float2(uv.x*1000,(1-uv.y)*563);
    // Begin the first beat as the last grains of the silhouette settle.
    float t=max(0,age-2.15);
    float2 m=0;
    float lum=1;
    if (_Plate==0) // A reflection crosses the marbling and polished tray rim.
    {
        if(role==1)
        {
            float streak=(p.x-240)/550+.11*(p.y-300)/200;
            float sweep=frac(t*.145+.05)*1.64-.30;
            float ridge=exp2(-85*(streak-sweep)*(streak-sweep));
            lum+=.22*ridge;
        }
        if(role==2 || role==3)
            m+=around(p,float2(role==2?814:901,24),.041*sin(t*(.96+.045*role)+role));
    }
    else if (_Plate==1) // reset the nib, then trace the last line from left to right
    {
        float cycle=fmod(t,7.3);
        float reach=smoothstep(.12,1.48,cycle);
        float stroke=smoothstep(1.68,4.16,cycle);
        float nib=reach*(1-stroke);
        if(role==1)
        {
            float lifted=sin(3.14159*reach);
            m+=float2(-135,27)*nib+float2(0,-11*lifted);
            m+=around(p,float2(603,337),-.073*nib+.022*sin(2.1*cycle)*lifted);
            m.y+=1.65*sin(19*stroke)*sin(3.14159*stroke);
        }
        if(role==3) lum*=smoothstep(.02,.14,nib+.12*sin(3.14159*reach));
        if(role==2)
        {
            float along=saturate((p.x-469)/135);
            float written=smoothstep(along-.03,along+.03,stroke);
            lum=lerp(1,lerp(.09,1.19,written),reach);
        }
    }
    else if (_Plate==2 && role>=1 && role<=4)
    {
        float top=role==1 ? -16 : (role==2 ? 109 : (role==3 ? 79 : 246));
        float x=role==1 ? 494 : (role==2 ? 255 : (role==3 ? 671 : 453));
        float beat=t*(.79+.12*role)+role*1.37;
        float angle=(role==1?.039:.059)*(sin(beat)+.16*sin(1.72*beat+.35));
        offset*=1-weight;
        m+=around(p,float2(x,top),angle);
    }
    else if (_Plate==3)
    {
        float s=fmod(t,3.8);
        float pulse=sin(3.14159*saturate((s-.12)/.45))+.78*sin(3.14159*saturate((s-.91)/.40));
        if(role==1 || role==2)
        {
            offset*=1-weight;
            m+=float2(2.8*sin(t*47),.92*cos(t*43))*pulse;
            m+=around(p,float2(507,275),.007*pulse*sin(t*40));
            if(role==2) m+=around(p,float2(535,208),.20*pulse*sin(t*23));
        }
        else
        {
            float r=length((p-float2(515,240))*float2(1,1.25));
            float rings=smoothstep(118,164,r)*(1-smoothstep(311,352,r))*(1-smoothstep(96,144,abs(p.y-240)));
            float wave=saturate(1-abs(r-(123+fmod(t,1.9)*135))/40);
            light*=1+rings*wave*.82;
            offset+=(p-float2(515,240))/max(1,r)*rings*wave*5/designScale;
        }
    }
    else if (_Plate==4 && role>=1 && role<=3)
    {
        // One trajectory per loose brick. The centre of rotation follows the brick.
        float phase=1.63*role;
        float beat=t*(.61+.08*role)+phase;
        float slow=t*(.36+.043*role)+.7*phase;
        float2 pivot=role==1 ? float2(202,201) : (role==2 ? float2(879,250) : float2(886,357));
        float2 drift=float2(10.8*sin(slow)+3.1*sin(1.53*beat),-11.5*cos(beat)-2.5*sin(slow));
        float tilt=.10*sin(beat+.63)+.025*cos(1.38*slow);
        float depth=1+.018*cos(slow-.36);
        float onset=smoothstep(0,1.45,t);
        offset*=1-weight;
        m+=onset*(drift+(p-pivot)*(depth-1)+around(p,pivot,tilt)*depth);
    }
    else if (_Plate==5 && role==1u)
    {
        // The fly seam is fixed. Cord, handle, glass and foot swing as one below its tie.
        const float2 tie=float2(593.6,175.6);
        float beat=t*1.38+.16*sin(.29*t);
        float angle=(.156+.017*sin(.43*t))*sin(beat)*smoothstep(0,1.12,t);
        offset*=1-weight;
        m+=around(p,tie,angle);
    }
    else if (_Plate==6) beerPerformance(p,rig,t,m,lum);
    else if (_Plate==7) familyTalk(p,role,t,m);
    else if (_Plate==8)
    {
        if (role==8)
        {
            float f=frac(seed.x+t*(.22+.23*seed.y));
            m+=float2((seed.z-.46)*86*f+sin(f*5.1+p.x*.026)*16*f,-(114+140*seed.y)*f);
            lum*=sin(3.14159*f)*(.63+.37*seed.z);
        }
        else offset+=mask.x*float2(2.6*sin(t*2.2+p.y*.032),-2.8*sin(t*1.9+p.x*.023))*saturate((395-p.y)/240)/designScale;
    }
    else if (_Plate==9)
    {
        float height=saturate((505-p.y)/440);
        offset+=float2((1.8+4.1*height)*sin(p.y*.021+t*.75+.52*sin(t*.36)),-2.2*cos(p.y*.019+t*.71))*height*mask.x/designScale;
        offset+=float2(2.1*sin(t*.61+p.x*.02),-2.3*sin(t*.68+p.y*.018))*mask.y/designScale;
    }
    else if (_Plate==10) calendarLeaf(p,rig,t,m,lum);
    else if (_Plate==11)
    {
        if(role>=1 && role<=3)
        {
            float beat=t*(.87+.12*role)+role*1.94;
            float2 pivot=role==1?float2(250,124):(role==2?float2(762,77):float2(836,295));
            float onset=smoothstep(0,1.22,t);
            float orbit=.64*beat+.76*role;
            offset*=1-weight;
            m+=onset*(float2(11.5*sin(orbit)+1.9*sin(beat),-15*sin(beat)-2.9*cos(1.73*beat))+
                around(p,pivot,.116*cos(orbit+.25)+.024*sin(beat)));
        }
        else
        {
            float mid=352-(p.x-342)*.167;
            float eq=smoothstep(335,366,p.x)*(1-smoothstep(694,723,p.x))*(1-smoothstep(42,66,abs(p.y-mid)));
            float amplitude=sin(floor(p.x/9)*.95+5.7*t)+.5*sin(t*8-p.x*.06);
            offset.y-=(p.y-mid)*eq*.33*amplitude/563;
        }
    }
    else if (_Plate==12)
    {
        float s=fmod(t,5.35);
        float boil=phrase(s,.68,2.62);
        if(role==1){
            float lift=boil*(.63+.37*cos(t*8.3));
            m+=float2(.48*lift,-2.5*lift)+around(p,float2(659,228),-.019*lift);
        }
        if(role==2) m+=around(p,float2(863,37),.047*sin(t*1.15+.34));
        if(role==3) m+=around(p,float2(320,426),-.061*phrase(s,2.9,4.3));
        if(role==8)
        {
            float f=frac(t*(.40+seed.x*.18)+seed.z);
            m+=float2(10*sin(f*6+p.x*.12)+8*f,-85*f);
            lum*=(.38+.62*boil)*sin(3.14159*f)*.62;
        }
    }
    else if (_Plate==13)
    {
        // The sitter rests throughout. A single meteor crosses the sky, then its echo spreads across the lake.
        if(role==2)
        {
            float shoulder=1-smoothstep(24,107,distance(p,float2(304,251)));
            float breath=sin(t*1.26)*shoulder;
            m+=float2(-.32,-1.38)*breath;
        }
        else if(role==3)
        {
            // Ground the handle, frame and glass. Only the light at the wick changes.
            float wick=1-smoothstep(.12,1,length((p-float2(556,437))/float2(14,18)));
            offset*=1-weight;
            light=lerp(light,1+wick*(.038*sin(t*1.39)+.015*sin(t*2.11+.7)),weight);
        }
        else if(role==4)
        {
            float progress=(t-2.00)/1.55;
            float along=(p.x-526)/184;
            float lag=progress-along;
            float trail=exp(-max(0,lag)*15);
            float front=smoothstep(-.018,.007,lag);
            float glow=smoothstep(-.045,.13,progress)*(1-smoothstep(1.02,1.27,progress));
            lum=1.23*trail*front*glow;
            m+=saturate(lag*3)*float2((seed.y-.5)*3,seed.x*2.4);
        }
        else if(role>=5 && role<=7)
        {
            float f=(t-3.69-(role-5)*.53)/2.24;
            float rise=saturate(f);
            float scale=lerp(.12,1.14,1-pow(1-rise,1.42));
            float2 center=float2(787,367);
            m+=(p-center)*(scale-1);
            m.y+=rise*2.5;
            lum=.84*smoothstep(0,.16,f)*(1-smoothstep(.52,1,f));
        }
        else if(role>=8 && role<=14)
        {
            offset*=1-weight;
            carryLakePaper(p,role-8,t,m,lum);
        }
        else if(role==18 || role==19)
        {
            offset=0;
            riseFromMug(p,role-18,seed,t,m,lum);
        }
    }
    if(role>=40u && role<80u){
        // Airborne grains move with their own slip or leaf, independent of the object behind it.
        offset*=1-weight;
        light=lerp(light,1,weight);
        m=0;
        lum=1;
        airbornePerformance(p,rig,seed,t,m,lum);
    }
    offset+=m*weight/designScale;
    light*=lerp(1,lum,weight);
}

