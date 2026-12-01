// Positions are measured in picture heights. Seed identifies a grain and u
// its place along a filament; the depth survives until the final projection.
#ifndef UPPER_SCULPTURE_SPACE
#define UPPER_SCULPTURE_SPACE
static const float SculptureTau = 6.2831853;
// Shared lower-left viewport coordinates for the market camera and camp render texture.
float4 _AttentionFocus, _AttentionOffshoot, _AttentionSweep;

float3 RespondToAttention(float2 uv, float seed, float stratum, float aspect,
                         float kind, float clock, float weight)
{
    if (weight < .001 || (_AttentionFocus.w + _AttentionOffshoot.z + _AttentionOffshoot.w) < .002)
        return float3(uv,1);
    float2 metric = float2(aspect,1);
    float2 d = (uv-_AttentionFocus.xy)*metric;
    float distance = length(d);
    float2 normal = d/max(.007,distance);
    float2 tangent = float2(-normal.y,normal.x);
    float dwell = _AttentionFocus.z*_AttentionFocus.w;
    float near = 1-smoothstep(.01,.25,distance);
    float band = saturate(stratum);
    float3 result = float3(uv,1);
    if (near > 0)
    {
        float rim = distance-(.035+.13*dwell);
        float ridge = exp2(-rim*rim*1050);
        float angle = atan2(normal.y,normal.x+.00001);
        float fold = .5+.5*cos(5*angle+band*1.8+clock*.41);
        float rigid = kind==2 ? 1 : 0;
        // Fine grains first draw in; five folds turn outwards from the denser core.
        float gather = -distance*.44*(1-smoothstep(.17,.68,dwell));
        float opening = (.020+.069*fold*fold)*ridge*smoothstep(.19,.84,dwell);
        float2 shift = dwell*(normal*(gather+opening)+tangent*(.019+.027*band)*ridge);
        shift += _AttentionSweep.xy*metric*(.093+.074*band)*_AttentionFocus.w;
        if (kind==4 || kind==0 || kind==9 || kind==15) shift.y += .055*dwell*ridge;
        shift = lerp(shift,float2(shift.x*.45,shift.y*.56),rigid);
        result.xy += shift*near*weight/metric;
        result.z += weight*near*dwell*(.83*ridge+.32*fold);
    }
    // A few real grains leave first. Following that call draws a larger slice
    // of the original volume across the gap, retaining its silhouette in miniature.
    float cohort = frac(seed*53.17+band*7.31);
    if (cohort < .22 && (_AttentionOffshoot.z+_AttentionOffshoot.w) > .001)
    {
        float scouts = 1-smoothstep(.025,.039,cohort);
        float promise = _AttentionOffshoot.z*scouts;
        float answer = _AttentionOffshoot.w;
        float travel = smoothstep(cohort*.84,.81+cohort*.85,max(promise,answer))*weight;
        float2 copy = (uv-.5)*lerp(.13,.44,answer);
        float a = seed*SculptureTau*7+clock*.86;
        float2 knot = float2(cos(a),sin(a))*(.012+.027*band)/metric;
        float2 end = _AttentionOffshoot.xy+lerp(knot,copy,smoothstep(.04,.86,answer));
        float2 chord = (end-uv)*metric;
        float2 side = float2(-chord.y,chord.x)/max(.04,length(chord));
        float arc = 4*travel*(1-travel);
        result.xy = lerp(result.xy,end,travel)+side*arc*(.052+.065*sin(seed*6.28+band))/metric;
        result.z += travel*(.71+.35*scouts);
    }
    return result;
}


float HeartBeat(float t, float distanceFromCore)
{
    float phase = frac(t*.68-distanceFromCore*.19);
    float first = (phase-.19)*12, second = (phase-.38)*17;
    return exp2(-first*first)+.43*exp2(-second*second);
}

float3 HeartShell(float u,float seed,float depth,float clock)
{
    float a = u*SculptureTau;
    float s = sin(a), c = cos(a);
    float2 contour = float2(s*s*s,(13*c-5*cos(2*a)-2*cos(3*a)-cos(4*a))/16+.13);
    // Continuous tunnel with denser seams and porous walls between the seams.
    float cut = min(floor(depth*5),4);
    float along = frac(depth*5);
    float wall = smoothstep(.55,.77,frac(seed*13.13+u*.91));
    // Most grains cling to the lip of a section. The rest fill its wall and the cavity.
    float section = (cut+lerp(.035*(along-.5),along,wall))/4.8;
    float radius = .125+.38*section+.006*sin(a*3-section*4+clock*.27);
    float beat = HeartBeat(clock,section);
    radius *= (1+.082*beat)*(1-.12*wall*(1-along));
    float3 p = float3(contour*radius,lerp(-.38,.25,section)+.025*sin(a));
    // Keep the lobes registered as the viewpoint travels along the axis of the tunnel.
    p.x += p.z*(.065+.052*sin(clock*.43));
    p.y += p.z*.028;
    return p;
}

float3 SculptureAir(float kind,float u,float seed,float v,float t)
{
    float bank = floor(v*5);
    float grain = frac(v*5)-.5;
    float width = .016+.048*seed*seed;
    float drift = t*.17+bank*1.27;
    float x = (u-.5)*2.04;
    float z = (bank-2)*.24+grain*.18;
    float3 p;
    if(kind==6) // Long downwind wisps feed a much finer coat near the cheek.
    {
        float side = bank<2 ? -1 : 1;
        float yaw = .14*sin(t*.77+2*u)+.052*sin(drift+u*6.8);
        float nearHead = .12+.16*sin(bank*2.2);
        float curl = u*(.19*sin(u*7.4+drift)+.13*sin(u*3.1-bank));
        float lift = bank<2 ? .13*u : -.16*u;
        p = float3(side*(.09+.98*u),nearHead+yaw*u+lift+curl+grain*width*(1+3*u),z+.18*sin(u*4+drift));
    }
    else if(kind==4 || kind==0 || kind==9)
    {
        // Crooked thermal columns open and braid in the colder air above the rim.
        float life = frac(u+t*(.075+.013*bank));
        float w = life*life;
        float sway = sin(life*7.2-drift)+.42*sin(life*12.7+drift);
        p = float3((bank-2)*.096+sway*(.016+.16*w)+grain*(.035+.16*life),
                   -.03+.99*life, z*.48+.18*life*cos(life*6+drift));
        if(kind==9) {p.x += .09*sin(life*9+t*.69)*life; p.y -= .21;}
        // Return the packet behind the stage as new grains enter at its root.
        p.z -= 1.25*smoothstep(.72,1,life);
    }
    else if(kind==2) // Separated rows of sockets: the gaps close block by block.
    {
        float piece = floor(u*8);
        float local = frac(u*8)-.5;
        float seat = smoothstep(.26,.82,.5+.5*sin(t*.49-piece*.76-bank*.46));
        p = float3(x+(1-seat)*.048*sign(piece-3.5),
            -.26+.066*bank+.06*floor(piece*.55)+.096*(1-seat)+grain*.032,
            z+local*.21);
        p.y += .035*local;
    }
    else if(kind==7) // Two banks of wind pass the anchored roof and open in its lee.
    {
        float lee = smoothstep(-.47,.31,x);
        float cross = sin(x*4-drift);
        p = float3(x,-.24+.061*bank+.28*exp2(-12*(x+.17)*(x+.17))
                 +lee*(.075+.04*bank)*cross+grain*width*(1+3*lee),z+.19*cos(x*3+drift));
    }
    else if(kind==15) // smoke folds back on itself along the top of the plume
    {
        float curl = u*6.9-drift*.8;
        p = float3(.12*sin(curl)+u*.25+(bank-2)*.057+grain*width,
            -.20+u*.93+.087*sin(curl*1.6)*u,z*.58+.24*u*cos(curl));
    }
    else if(kind==12) // folds in the air spread away from the speaker
    {
        float r = frac(u+t*.077);
        float angle = (bank*.59+grain*.86);
        p = float3(sin(angle)*r,cos(angle)*r*.31-.16,z*.75+r*.34);
    }
    else if(kind==11 || kind==13 || kind==14)
    {
        float crease = sin(x*3.7-drift);
        float spread = kind==13 ? .25 : .64;
        p=float3(x,-.24+bank*.063+crease*spread*(.22+.14*u)+grain*width,
                 z+.23*crease+grain*.14);
        if(kind==11) p.y+=smoothstep(.15,.87,x)*(.36+.12*cos(drift));
        if(kind==14) p.xy+=float2(.16*bank-.25,.078*bank);
    }
    else if(kind==8) p = HeartShell(u,seed,v,t);
    else p = float3(x,.12*sin(3*x+drift)+(bank-2)*.093+grain*.10,z);
    return p;
}

float2 ProjectAir(float3 p,float t,float2 gaze)
{
    float yaw = .19*sin(t*.21)+.13*gaze.x;
    float s, c;
    sincos(yaw,s,c);
    p.xz = float2(c*p.x+s*p.z,c*p.z-s*p.x);
    p.y += p.z*(.075*sin(t*.28)+.07*gaze.y);
    return p.xy/max(.72,1-p.z*.28);
}
// One material coordinate per grain, in picture heights. Sheets cross at
// different depths; cohort members share a bend before they take their own seats.
float2 BirthSheet(float seed,float u,float motif,float time,float2 gaze,float outgoing)
{
    float stratum = frac(29.73*seed+u*.47);
    float lane = floor(stratum*4);
    float crossLane = frac(stratum*4)-.5;
    float sweep = (2*u-1)*1.08;
    float fold = sin(4.7*u+lane*1.81+time*.23+motif*.37);
    float3 p = float3(sweep,(lane-1.5)*.145+.19*fold+crossLane*(.04+.14*u),
                      (lane-1.5)*.35+.28*cos(u*4.8-lane)+crossLane*.23);
    p.xy += outgoing*float2(-.17*fold,.21*(1-u));
    return ProjectAir(p,time,gaze);
}

float2 CarryGrain(float2 origin,float2 rest,float2 sheet,float2 scale,float progress,
                  float seed,float u,float outgoing)
{
    float cohort = floor(frac(seed*29.73+u*.47)*4);
    float lift = smoothstep(0,.29+cohort*.023,progress);
    float collect = smoothstep(.21+cohort*.042,.81+.125*seed,progress);
    float2 position = lerp(lerp(origin,sheet,lift),rest,collect);
    float arch = 4*collect*(1-collect);
    float side = cohort<2 ? -1 : 1;
    float2 bow = float2(side*(.11+.045*cohort)*cos(collect*2.8),
                        .17*sin(collect*3.8+cohort*.91));
    return position+scale*arch*bow*(1-.56*outgoing);
}
#endif
