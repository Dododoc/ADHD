// Cats keep their seats and eye-lines; each chest breathes on its own slow beat.
float2 softFelinePaperCenter(uint role)
{
    if(role==21u) return float2(.078,.828);
    if(role==22u) return float2(.319,.900);
    if(role==23u) return float2(.481,.548);
    if(role==24u) return float2(.698,.365);
    if(role==25u) return float2(.400,.121);
    return float2(.674,.089);
}
void softFeline(float2 home, uint rig, float4 mask, float3 seed, float t,
                inout float2 offset, inout float light)
{
    uint role=rig&255u;
    if(role>=128u) return;
    float settle=smoothstep(.25,2.10,t);
    if(role==1u || role==2u)
    {
        float side=role==1u ? 1 : -1;
        float breath=sin(t*(role==1u ? 1.18 : .99)+(role==1u ? .30 : 2.39));
        float billow=mask.r*(.74*breath+.18*sin(2.0*t+.70+role));
        offset+=settle*billow*float2(side*.00175,.00180);
        // A small ear response decays before it reaches the eye or muzzle.
        float flick=pow(saturate(.5+.5*cos(t*.87+role*2.53)),14.0)*sin(t*4.5+role);
        offset+=settle*mask.g*flick*float2(side*.00165,.00065);
        light*=1+.014*mask.r*breath;
    }
    else if(role==3u || role==4u)
    {
        float root=role==3u ? .221 : .767;
        float tip=saturate(abs(home.x-root)/.079);
        float s=sin(t*1.13+.60*role+home.y*13);
        offset.y+=settle*tip*tip*.00165*s;
    }
    else if(role>=21u && role<=26u)
    {
        float phase=(float)(role-20u)*1.71;
        float2 pivot=softFelinePaperCenter(role);
        float2 delta=(home-pivot)*float2(1.7777778,1);
        float t1=t*(.45+.047*(role-21u));
        float angle=.065*sin(t1+phase)+.026*sin(t1*1.79-.4*phase);
        float cs,sn; sincos(angle,sn,cs);
        float2 turn=float2(cs*delta.x-sn*delta.y,sn*delta.x+cs*delta.y);
        float curl=.00076*sin(delta.x*48+t1+phase)*(delta.x/.07);
        offset+=settle*((turn-delta)/float2(1.7777778,1)+float2(
            .0062*sin(t1+phase)+.0015*sin(t*.95+phase),
            .0067*sin(t1*.82+phase+1.1)+curl));
        light*=1+.035*sin(t1+phase+delta.x*18);
    }
    else
    {
        // Free dust drifts only in the air outside the body.
        float w=mask.b;
        offset+=settle*w*float2(.0017*sin(.38*t+6.283*seed.x),
                                 .0015*sin(.42*t+6.283*seed.y));
        light*=1+.032*w*sin(t*(.66+.3*seed.z)+6.283*seed.x);
    }
}
