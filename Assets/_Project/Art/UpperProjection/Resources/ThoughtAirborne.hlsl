#ifndef THOUGHT_AIRBORNE_INCLUDED
#define THOUGHT_AIRBORNE_INCLUDED

// Points in a loose sheet share one centre, clock and path. Keep the printed
// edge intact while letting perspective change as the sheet rolls through air.
void airbornePerformance(float2 p, uint rig, float3 seed, float t, inout float2 move, inout float lum)
{
    uint role=rig&255u;
    float2 centre=float2((rig>>16)&255u,rig>>24)*float2(1000,563)/255.0;
    float2 local=p-centre;
    float key=role*5.723+_Plate*2.641;
    float depth=frac(sin(key*.86)*725.37);
    float phase=frac(sin(key*1.18)*413.25)*6.28318;
    move=0;
    lum=1;
    if(role>=64u){
        // Detachment from separate branch tips. The blank interval between
        // arrivals includes the wrap, so no leaf pops back up into its branch.
        float period=9.2+4.4*depth;
        float cycle=frac(t/period+frac(key*.217));
        float descent=cycle/.64;
        float air=descent*5.1+phase;
        float reach=110+80*depth;
        float2 flight=float2((27+28*depth)*descent+16*(sin(air)-sin(phase)),
            reach*descent+5*(sin(air*.92)-sin(phase*.92)));
        float angle=.51*sin(air*1.14)+.31*sin(descent*12+phase);
        float sn,cs; sincos(angle,sn,cs);
        float2 curled=local;
        curled.y*=.69+.31*cos(descent*10.4+phase);
        curled.y+=local.x*.11*sin(descent*8+phase);
        move=flight+float2(cs*curled.x-sn*curled.y,sn*curled.x+cs*curled.y)-local;
        float visible=smoothstep(.01,.075,descent)*(1-smoothstep(.77,1,descent));
        lum=visible*smoothstep(.1,.80,t)*(.88+.11*cos(air*1.8));
    }else{
        float rate=.48+.24*depth;
        float clock=t*rate;
        float side=sin(clock+phase);
        float lift=sin(clock*.83+phase+.8);
        float2 flight=float2((18+14*depth)*(side-sin(phase))+
            5.2*(sin(clock*1.71+phase)-sin(phase)),
            (8+8*depth)*(lift-sin(phase+.8))+3*(cos(clock*1.64+phase)-cos(phase)));
        float onset=smoothstep(0,.95,t);
        float roll=onset*(.81*sin(clock*1.72+phase)+.15*sin(clock*3.05+phase));
        float pitch=onset*.40*cos(clock*1.28+phase);
        float yaw=onset*(.12*sin(clock*1.37+phase)+.08*side);
        float wing=clamp(local.x*.025,-1.5,1.5);
        float curl=onset*(sin(clock*1.85+phase+wing*.91)-sin(clock*1.85+phase));
        float2 page=float2(local.x*cos(pitch)+local.y*.12*sin(roll),
            local.y*cos(roll)+3.4*curl);
        float sn,cs; sincos(yaw,sn,cs);
        float perspective=1+.045*onset*sin(clock*.9+phase);
        move=flight+perspective*float2(cs*page.x-sn*page.y,sn*page.x+cs*page.y)-local;
        lum=1-.19*abs(sin(roll))+.05*onset*cos(clock*1.72+phase+wing*.8);
    }
}
#endif
